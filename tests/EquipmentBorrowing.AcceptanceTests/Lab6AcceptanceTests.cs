using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipmentBorrowing.Desktop.ApiClient;
using EquipmentBorrowing.Domain;
using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace EquipmentBorrowing.AcceptanceTests;

internal sealed class Lab6FixedTimeProvider(DateTime utcNow) : TimeProvider { public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc)); }

[CollectionDefinition(Lab6Collection.Name, DisableParallelization = true)]
public sealed class Lab6Collection : ICollectionFixture<Lab6ApiFixture>
{
    public const string Name = "Activity 6 isolated PostgreSQL";
}

public sealed class Lab6ApiFixture : IAsyncLifetime
{
    public static readonly DateOnly D = new(2030, 1, 1);
    private readonly string _connectionString;
    private WebApplicationFactory<Program> _factory;
    public HttpClient Client { get; private set; }

    public Lab6ApiFixture()
    {
        _connectionString = Environment.GetEnvironmentVariable("LAB6_TEST_CONNECTION_STRING")
            ?? throw new InvalidOperationException("Set LAB6_TEST_CONNECTION_STRING to a disposable PostgreSQL database ending in _lab6_test.");
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", _connectionString);
        var database = new NpgsqlConnectionStringBuilder(_connectionString).Database ?? string.Empty;
        if (!database.EndsWith("_lab6_test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Activity 6 tests refuse to run unless the PostgreSQL database name ends in _lab6_test.");
        _factory = BuildFactory();
        Client = _factory.CreateClient();
    }

    private WebApplicationFactory<Program> BuildFactory() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.ConfigureTestServices(services => services.RemoveAll<TimeProvider>());
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new Lab6FixedTimeProvider(D.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))));
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = _connectionString }));
    });

    public async Task RestartApiHostAsync()
    {
        Client.Dispose();
        await _factory.DisposeAsync();
        _factory = BuildFactory();
        Client = _factory.CreateClient();
    }
    public async Task InitializeAsync() => await ResetAsync();
    public Task DisposeAsync() { Client.Dispose(); _factory.Dispose(); return Task.CompletedTask; }

    public async Task ResetAsync()
    {
        using var response = await Client.PostAsync("/api/v1/dev/reset-database", null);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Dataset reset failed ({(int)response.StatusCode}): {await response.Content.ReadAsStringAsync()}");
    }

    public EquipmentBorrowingDbContext FreshDb() => new(new DbContextOptionsBuilder<EquipmentBorrowingDbContext>()
        .UseNpgsql(_connectionString).Options);

    public HttpMessageHandler CreateHandler() => _factory.Server.CreateHandler();
    public static string Date(int offset) => D.AddDays(offset).ToString("yyyy-MM-dd");
}

[Collection(Lab6Collection.Name)]
public sealed class Lab6AcceptanceTests(Lab6ApiFixture fixture)
{
    private async Task<List<JsonElement>> GetList(string path)
    {
        using var response = await fixture.Client.GetAsync(path);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Dataset reset failed ({(int)response.StatusCode}): {await response.Content.ReadAsStringAsync()}");
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.EnumerateArray().Select(x => x.Clone()).ToList();
    }

    private static int Id(JsonElement row) => row.GetProperty("id").GetInt32();
    private static int IdBy(JsonElement rows, string property, string value) => rows.EnumerateArray()
        .Single(x => x.GetProperty(property).GetString() == value).GetProperty("id").GetInt32();
    private async Task<(int s1, int s2, int s3, int s4, int e1, int e2, int e3, int e4, int e5, int e6, int e7)> Ids()
    {
        var students = await GetList("/api/v1/students"); var eq = await GetList("/api/v1/equipment");
        return (IdBy(ToArray(students), "studentNumber", "ST-100"), IdBy(ToArray(students), "studentNumber", "ST-200"), IdBy(ToArray(students), "studentNumber", "ST-300"), IdBy(ToArray(students), "studentNumber", "ST-400"),
            IdBy(ToArray(eq), "equipmentCode", "EQ-001"), IdBy(ToArray(eq), "equipmentCode", "EQ-002"), IdBy(ToArray(eq), "equipmentCode", "EQ-003"), IdBy(ToArray(eq), "equipmentCode", "EQ-004"), IdBy(ToArray(eq), "equipmentCode", "EQ-005"), IdBy(ToArray(eq), "equipmentCode", "EQ-006"), IdBy(ToArray(eq), "equipmentCode", "EQ-007"));
    }
    private static JsonElement ToArray(List<JsonElement> rows) { using var d = JsonDocument.Parse(JsonSerializer.Serialize(rows)); return d.RootElement.Clone(); }
    private async Task<JsonElement> GetObject(string path)
    {
        using var response = await fixture.Client.GetAsync(path); response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); return doc.RootElement.Clone();
    }

    [Fact]
    public async Task TC6_U01_Catalog()
    {
        await fixture.ResetAsync(); var rows = await GetList("/api/v1/equipment");
        Assert.Equal(7, rows.Count); Assert.Equal("Camera", rows[0].GetProperty("name").GetString());
        Assert.Equal("EQ-007", rows[^1].GetProperty("equipmentCode").GetString());
        Assert.False(rows[0].GetProperty("isAvailable").GetBoolean()); Assert.True(rows[1].GetProperty("isAvailable").GetBoolean());
        Assert.Empty(await GetList("/api/v1/students?search=no-such-student"));
        await using var db = fixture.FreshDb(); db.Borrowings.RemoveRange(await db.Borrowings.ToListAsync()); await db.SaveChangesAsync();
        db.Equipment.RemoveRange(await db.Equipment.ToListAsync()); await db.SaveChangesAsync();
        Assert.Empty(await GetList("/api/v1/equipment"));
    }

    [Fact]
    public async Task TC6_U02_AvailableFiltering()
    {
        await fixture.ResetAsync(); var rows = await GetList("/api/v1/equipment?available=true");
        Assert.Equal(new[] { "EQ-002", "EQ-003", "EQ-006", "EQ-007" }, rows.Select(x => x.GetProperty("equipmentCode").GetString()).OrderBy(x => x));
        Assert.DoesNotContain(rows, x => new[] { "EQ-001", "EQ-004", "EQ-005" }.Contains(x.GetProperty("equipmentCode").GetString()));
        await using var db = fixture.FreshDb(); db.Borrowings.RemoveRange(await db.Borrowings.ToListAsync()); await db.SaveChangesAsync(); db.Equipment.RemoveRange(await db.Equipment.ToListAsync()); await db.SaveChangesAsync();
        Assert.Empty(await GetList("/api/v1/equipment?available=true"));
    }

    [Fact]
    public async Task TC6_U03_SingleBorrowingAndLocation()
    {
        await fixture.ResetAsync(); var ids = await Ids(); using var r = await fixture.Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = ids.s4, equipmentId = ids.e2, expectedReturnDate = Lab6ApiFixture.Date(2) });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode); Assert.NotNull(r.Headers.Location); var body = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;
        var id = body.GetProperty("id").GetInt32(); Assert.Equal(Lab6ApiFixture.Date(2), body.GetProperty("expectedReturnDate").GetString());
        using var get = await fixture.Client.GetAsync(r.Headers.Location); Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        await using var db = fixture.FreshDb(); var row = await db.Borrowings.AsNoTracking().SingleAsync(x => x.Id == id); Assert.Equal(ids.s4, row.StudentId); Assert.Equal(ids.e2, row.EquipmentId);
        Assert.False((await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == ids.e2)).IsAvailable);
    }

    [Fact]
    public async Task TC6_U04_ActiveBorrowings()
    {
        await fixture.ResetAsync(); var rows = await GetList("/api/v1/borrowings?status=Active");
        Assert.Equal(3, rows.Count); Assert.Contains(rows, x => x.GetProperty("equipmentCode").GetString() == "EQ-001" && x.GetProperty("studentNumber").GetString() == "ST-100");
        Assert.Contains(rows, x => x.GetProperty("equipmentCode").GetString() == "EQ-004" && x.GetProperty("studentNumber").GetString() == "ST-300"); Assert.Contains(rows, x => x.GetProperty("equipmentCode").GetString() == "EQ-005" && x.GetProperty("studentNumber").GetString() == "ST-300");
        Assert.DoesNotContain(rows, x => x.GetProperty("equipmentCode").GetString() == "EQ-003");
    }

    [Fact]
    public async Task TC6_U05_ReturnAndHistory()
    {
        await fixture.ResetAsync(); var ids = await Ids(); var active = (await GetList($"/api/v1/equipment/{ids.e1}/borrowings")).Single(); var id = Id(active);
        using var r = await fixture.Client.PostAsync($"/api/v1/borrowings/{id}/return", JsonContent.Create(new { })); Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var returned = await GetObject($"/api/v1/borrowings/{id}"); Assert.Equal("Returned", returned.GetProperty("status").GetString()); Assert.Equal(Lab6ApiFixture.Date(0), returned.GetProperty("actualReturnDate").GetString());
        using var again = await fixture.Client.PostAsync($"/api/v1/borrowings/{id}/return", JsonContent.Create(new { })); Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        await using var db = fixture.FreshDb(); Assert.Equal(BorrowingStatus.Returned, (await db.Borrowings.AsNoTracking().SingleAsync(x => x.Id == id)).Status); Assert.True((await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == ids.e1)).IsAvailable);
    }

    [Fact]
    public async Task TC6_U06_AtomicMultiItemSuccess()
    {
        await fixture.ResetAsync(); var ids = await Ids(); using var r = await fixture.Client.PostAsJsonAsync("/api/v1/checkout-requests", new { studentId = ids.s4, equipmentIds = new[] { ids.e2, ids.e6 }, expectedReturnDate = Lab6ApiFixture.Date(2) });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode); using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync()); var rows = doc.RootElement.GetProperty("borrowings").EnumerateArray().ToArray();
        Assert.Equal(2, rows.Length); Assert.All(rows, x => Assert.Equal("Active", x.GetProperty("status").GetString()));
        await using var db = fixture.FreshDb(); Assert.Equal(2, await db.Borrowings.AsNoTracking().CountAsync(x => x.StudentId == ids.s4)); Assert.False((await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == ids.e2)).IsAvailable); Assert.False((await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == ids.e6)).IsAvailable);
    }

    [Fact]
    public async Task TC6_U07_StudentHistory()
    {
        await fixture.ResetAsync(); var ids = await Ids(); var rows = await GetList($"/api/v1/students/{ids.s1}/borrowings");
        Assert.Equal(2, rows.Count); Assert.Contains(rows, x => x.GetProperty("equipmentCode").GetString() == "EQ-001" && x.GetProperty("status").GetString() == "Active");
        Assert.Contains(rows, x => x.GetProperty("equipmentCode").GetString() == "EQ-003" && x.GetProperty("status").GetString() == "Returned");
        Assert.Empty(await GetList($"/api/v1/students/{ids.s4}/borrowings")); using var missing = await fixture.Client.GetAsync("/api/v1/students/99999/borrowings"); Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task TC6_U08_EquipmentHistory()
    {
        await fixture.ResetAsync(); var ids = await Ids(); var rows = await GetList($"/api/v1/equipment/{ids.e3}/borrowings");
        var row = Assert.Single(rows); Assert.Equal("ST-100", row.GetProperty("studentNumber").GetString()); Assert.Equal("Returned", row.GetProperty("status").GetString());
        Assert.Empty(await GetList($"/api/v1/equipment/{ids.e2}/borrowings")); using var missing = await fixture.Client.GetAsync("/api/v1/equipment/99999/borrowings"); Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task TC6_U09_SearchFilterAndSort()
    {
        await fixture.ResetAsync(); Assert.Equal(2, (await GetList("/api/v1/borrowings?search=aDa")).Count); Assert.Single(await GetList("/api/v1/borrowings?search=Projector"));
        Assert.Equal(3, (await GetList("/api/v1/borrowings?status=Active")).Count); Assert.Single(await GetList("/api/v1/borrowings?status=Returned"));
        var sorted = await GetList("/api/v1/borrowings?sort=expectedReturnDate&direction=desc"); Assert.Equal(4, sorted.Count);
        Assert.True(string.CompareOrdinal(sorted[0].GetProperty("expectedReturnDate").GetString(), sorted[^1].GetProperty("expectedReturnDate").GetString()) >= 0);
        Assert.Empty(await GetList("/api/v1/borrowings?search=missing"));
    }

    [Fact]
    public async Task TC6_U12_RegisterStudent()
    {
        await fixture.ResetAsync(); using var r = await fixture.Client.PostAsJsonAsync("/api/v1/students", new { studentNumber = "ST-612", fullName = "Taylor Test", contact = (string?)null });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode); Assert.NotNull(r.Headers.Location); var created = await GetObject(r.Headers.Location!.ToString()); Assert.Equal("ST-612", created.GetProperty("studentNumber").GetString()); Assert.Null(created.GetProperty("contact").GetString());
        await using var db = fixture.FreshDb(); Assert.True(await db.Students.AsNoTracking().AnyAsync(x => x.StudentNumber == "ST-612"));
    }

    [Fact]
    public async Task TC6_U13_UpdateStudentAndHistory()
    {
        await fixture.ResetAsync(); var ids = await Ids(); using var r = await fixture.Client.PutAsJsonAsync($"/api/v1/students/{ids.s1}", new { studentNumber = "ST-100", fullName = "Ada Cruz Updated", contact = (string?)null });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode); var student = await GetObject($"/api/v1/students/{ids.s1}"); Assert.Equal("Ada Cruz Updated", student.GetProperty("fullName").GetString()); Assert.Null(student.GetProperty("contact").GetString());
        Assert.Equal(2, (await GetList($"/api/v1/students/{ids.s1}/borrowings")).Count);
    }

    [Fact]
    public async Task TC6_U14_EligibilityReturnAndBorrow()
    {
        await fixture.ResetAsync(); var ids = await Ids(); using var r = await fixture.Client.PatchAsJsonAsync($"/api/v1/students/{ids.s1}/eligibility", new { isEligible = false }); Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        using var blocked = await fixture.Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = ids.s1, equipmentId = ids.e2, expectedReturnDate = Lab6ApiFixture.Date(2) }); Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        var active = (await GetList($"/api/v1/equipment/{ids.e1}/borrowings")).Single(); using var ret = await fixture.Client.PostAsync($"/api/v1/borrowings/{Id(active)}/return", JsonContent.Create(new { })); Assert.Equal(HttpStatusCode.OK, ret.StatusCode);
        using var enable = await fixture.Client.PatchAsJsonAsync($"/api/v1/students/{ids.s1}/eligibility", new { isEligible = true }); Assert.Equal(HttpStatusCode.OK, enable.StatusCode);
        using var ok = await fixture.Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = ids.s1, equipmentId = ids.e2, expectedReturnDate = Lab6ApiFixture.Date(2) }); Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
    }

    [Fact]
    public async Task TC6_U15_RegisterEquipment()
    {
        await fixture.ResetAsync(); using var r = await fixture.Client.PostAsJsonAsync("/api/v1/equipment", new { equipmentCode = "EQ-612", name = "Lab Camera", description = (string?)null });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode); Assert.NotNull(r.Headers.Location); var created = await GetObject(r.Headers.Location!.ToString()); Assert.True(created.GetProperty("isAvailable").GetBoolean());
        await using var db = fixture.FreshDb(); Assert.True(await db.Equipment.AsNoTracking().AnyAsync(x => x.Identifier == "EQ-612" && x.IsAvailable));
    }

    [Fact]
    public async Task TC6_U16_UpdateEquipmentProtectedAvailability()
    {
        await fixture.ResetAsync(); var ids = await Ids(); using var r = await fixture.Client.PutAsJsonAsync($"/api/v1/equipment/{ids.e1}", new { equipmentCode = "EQ-001", name = "Camera Revised", description = "Revised" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode); Assert.Equal("Camera Revised", (await GetObject($"/api/v1/equipment/{ids.e1}")).GetProperty("name").GetString());
        await using var db = fixture.FreshDb(); Assert.False((await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == ids.e1)).IsAvailable);
    }

    [Fact]
    public async Task TC6_E01_InvalidDuplicateAndConstraints()
    {
        await fixture.ResetAsync(); var ids = await Ids();
        Assert.Equal(HttpStatusCode.BadRequest, (await fixture.Client.PostAsJsonAsync("/api/v1/students", new { studentNumber = "ST-611", fullName = "  ", contact = (string?)null })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await fixture.Client.PostAsJsonAsync("/api/v1/students", new { studentNumber = " st-100 ", fullName = "Dup", contact = (string?)null })).StatusCode); Assert.Equal(HttpStatusCode.Conflict, (await fixture.Client.PostAsJsonAsync("/api/v1/equipment", new { equipmentCode = " eq-001 ", name = "Duplicate", description = (string?)null })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await fixture.Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = ids.s4, equipmentId = ids.e2, expectedReturnDate = Lab6ApiFixture.Date(-1) })).StatusCode);
        await using var db = fixture.FreshDb(); db.Students.Add(new Student("ST-100", "Duplicate DB", null, true)); await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()); await using var eqDb = fixture.FreshDb(); eqDb.Equipment.Add(new Equipment("EQ-001", "Duplicate DB", null, true)); await Assert.ThrowsAsync<DbUpdateException>(() => eqDb.SaveChangesAsync());
    }

    [Fact]
    public async Task TC6_E02_BorrowingLimitBoundaries()
    {
        await fixture.ResetAsync(); var ids = await Ids();
        Assert.Equal(HttpStatusCode.Created, (await fixture.Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = ids.s3, equipmentId = ids.e2, expectedReturnDate = Lab6ApiFixture.Date(2) })).StatusCode);
        await fixture.ResetAsync(); ids = await Ids(); Assert.Equal(HttpStatusCode.Created, (await fixture.Client.PostAsJsonAsync("/api/v1/checkout-requests", new { studentId = ids.s1, equipmentIds = new[] { ids.e2, ids.e6 }, expectedReturnDate = Lab6ApiFixture.Date(2) })).StatusCode);
        await fixture.ResetAsync(); ids = await Ids(); Assert.Equal(HttpStatusCode.Conflict, (await fixture.Client.PostAsJsonAsync("/api/v1/checkout-requests", new { studentId = ids.s3, equipmentIds = new[] { ids.e2, ids.e6 }, expectedReturnDate = Lab6ApiFixture.Date(2) })).StatusCode);
    }

    [Fact]
    public async Task TC6_E03_ProtocolAndMalformedRequests()
    {
        await fixture.ResetAsync(); Assert.Equal(HttpStatusCode.NotFound, (await fixture.Client.GetAsync("/api/v1/no-such-route")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await fixture.Client.DeleteAsync("/api/v1/equipment")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await fixture.Client.GetAsync("/api/v1/equipment?available=not-bool")).StatusCode);
        using var malformed = new StringContent("{bad json", System.Text.Encoding.UTF8, "application/json"); Assert.Equal(HttpStatusCode.BadRequest, (await fixture.Client.PostAsync("/api/v1/students", malformed)).StatusCode);
    }

    [Fact]
    public async Task TC6_E04_PostgreSqlRollbackAfterWriteAttempt()
    {
        await fixture.ResetAsync(); var ids = await Ids(); using var r = await fixture.Client.PostAsJsonAsync("/api/v1/checkout-requests?simulateFault=true", new { studentId = ids.s4, equipmentIds = new[] { ids.e2, ids.e6 }, expectedReturnDate = Lab6ApiFixture.Date(2) });
        Assert.Equal(HttpStatusCode.InternalServerError, r.StatusCode); using var err = JsonDocument.Parse(await r.Content.ReadAsStringAsync()); Assert.Equal("SERVER_ERROR", err.RootElement.GetProperty("code").GetString());
        await using var db = fixture.FreshDb(); Assert.Equal(4, await db.Borrowings.AsNoTracking().CountAsync()); Assert.True((await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == ids.e2)).IsAvailable); Assert.True((await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == ids.e6)).IsAvailable);
    }

    [Fact]
    public async Task TC6_E05_StaleConflictAndDatabaseIndex()
    {
        await fixture.ResetAsync(); var ids = await Ids(); Assert.True((await GetObject($"/api/v1/equipment/{ids.e2}")).GetProperty("isAvailable").GetBoolean());
        Assert.Equal(HttpStatusCode.Created, (await fixture.Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = ids.s4, equipmentId = ids.e2, expectedReturnDate = Lab6ApiFixture.Date(2) })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await fixture.Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId = ids.s1, equipmentId = ids.e2, expectedReturnDate = Lab6ApiFixture.Date(2) })).StatusCode);
        await using var db = fixture.FreshDb(); var active = await db.Borrowings.AsNoTracking().CountAsync(x => x.EquipmentId == ids.e2 && x.Status == BorrowingStatus.Active); Assert.Equal(1, active);
        await using var direct = fixture.FreshDb(); direct.Borrowings.Add(new Borrowing(ids.s1, ids.e2, DateTime.UtcNow, DateTime.UtcNow.AddDays(2)) { Status = BorrowingStatus.Active }); await Assert.ThrowsAsync<DbUpdateException>(() => direct.SaveChangesAsync());
    }

    [Fact]
    public async Task TC6_E06_OptionalAndProtectedFields()
    {
        await fixture.ResetAsync(); var ids = await Ids();
        Assert.Equal(HttpStatusCode.OK, (await fixture.Client.PutAsJsonAsync($"/api/v1/students/{ids.s1}", new { studentNumber = "ST-100", fullName = "Ada Cruz", contact = (string?)null })).StatusCode);
        using var protectedEdit = await fixture.Client.PutAsync($"/api/v1/equipment/{ids.e1}", new StringContent("{\"equipmentCode\":\"EQ-001\",\"name\":\"Camera\",\"isAvailable\":true}", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, protectedEdit.StatusCode); await using var db = fixture.FreshDb(); Assert.False((await db.Equipment.AsNoTracking().SingleAsync(x => x.Id == ids.e1)).IsAvailable);
    }

    [Fact]
    public async Task TC6_E07_TransportServerErrorAndUnknownCommit()
    {
        await fixture.ResetAsync(); using var dead = new HttpClient(new ThrowingHandler()) { BaseAddress = new Uri("http://localhost/") }; var api = new BorrowingApiClient(dead);
        var offline = await api.GetEquipmentAsync(); Assert.False(offline.Success); Assert.True(offline.IsConnectionError); Assert.Null(offline.StatusCode);
        var ids = await Ids(); var received500 = await new BorrowingApiClient(fixture.Client).MultiItemCheckoutAsync(ids.s4, new List<int> { ids.e2, ids.e6 }, Lab6ApiFixture.Date(2), simulateFault: true); Assert.False(received500.Success); Assert.True(received500.IsServerError); Assert.Equal(500, received500.StatusCode); Assert.DoesNotContain(" at ", received500.Message); using var drop = new CommitAckLostHandler(fixture.CreateHandler()); using var http = new HttpClient(drop) { BaseAddress = fixture.Client.BaseAddress }; var commitClient = new BorrowingApiClient(http);
        var lost = await commitClient.CreateBorrowingAsync(ids.s4, ids.e2, Lab6ApiFixture.Date(2)); Assert.False(lost.Success); Assert.Contains("UNKNOWN", lost.Message); Assert.Equal(1, drop.RequestCount);
        await using var db = fixture.FreshDb(); Assert.Single(await db.Borrowings.AsNoTracking().Where(x => x.StudentId == ids.s4 && x.EquipmentId == ids.e2).ToListAsync());
    }

    [Fact]
    public async Task TC6_E08_FreshConnectionsAndApiHostRestart()
    {
        await fixture.ResetAsync();
        using var studentResponse = await fixture.Client.PostAsJsonAsync("/api/v1/students", new { studentNumber = "ST-608", fullName = "Restart Check", contact = (string?)null });
        Assert.Equal(HttpStatusCode.Created, studentResponse.StatusCode);
        var createdStudent = await studentResponse.Content.ReadFromJsonAsync<JsonElement>();
        var studentId = createdStudent.GetProperty("id").GetInt32();
        using var equipmentResponse = await fixture.Client.PostAsJsonAsync("/api/v1/equipment", new { equipmentCode = "EQ-608", name = "Restart Check Item", description = (string?)null });
        Assert.Equal(HttpStatusCode.Created, equipmentResponse.StatusCode);
        var createdEquipment = await equipmentResponse.Content.ReadFromJsonAsync<JsonElement>();
        var equipmentId = createdEquipment.GetProperty("id").GetInt32();
        using var borrowResponse = await fixture.Client.PostAsJsonAsync("/api/v1/borrowings", new { studentId, equipmentId, expectedReturnDate = Lab6ApiFixture.Date(2) });
        Assert.Equal(HttpStatusCode.Created, borrowResponse.StatusCode);
        var borrowBody = await borrowResponse.Content.ReadFromJsonAsync<JsonElement>();
        var borrowingId = borrowBody.GetProperty("id").GetInt32();
        await using (var first = fixture.FreshDb())
        {
            Assert.True(await first.Students.AsNoTracking().AnyAsync(x => x.Id == studentId && x.StudentNumber == "ST-608"));
            Assert.True(await first.Equipment.AsNoTracking().AnyAsync(x => x.Id == equipmentId && x.Identifier == "EQ-608"));
            Assert.True(await first.Borrowings.AsNoTracking().AnyAsync(x => x.Id == borrowingId && x.StudentId == studentId && x.EquipmentId == equipmentId));
        }
        using var ret = await fixture.Client.PostAsync($"/api/v1/borrowings/{borrowingId}/return", JsonContent.Create(new { }));
        Assert.Equal(HttpStatusCode.OK, ret.StatusCode);
        await using (var second = fixture.FreshDb())
        {
            Assert.Equal(BorrowingStatus.Returned, (await second.Borrowings.AsNoTracking().SingleAsync(x => x.Id == borrowingId)).Status);
            Assert.True((await second.Equipment.AsNoTracking().SingleAsync(x => x.Id == equipmentId)).IsAvailable);
        }
        await fixture.RestartApiHostAsync();
        using var after = await fixture.Client.GetAsync($"/api/v1/borrowings/{borrowingId}");
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
        var persisted = await after.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Returned", persisted.GetProperty("status").GetString());
        Assert.Equal("ST-608", persisted.GetProperty("studentNumber").GetString());
        Assert.Equal("EQ-608", persisted.GetProperty("equipmentCode").GetString());
    }

    private sealed class ThrowingHandler : HttpMessageHandler { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken c) => Task.FromException<HttpResponseMessage>(new HttpRequestException("simulated offline")); }
    private sealed class CommitAckLostHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        public int RequestCount { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++; using var response = await base.SendAsync(request, cancellationToken); throw new HttpRequestException("simulated lost acknowledgement after server commit");
        }
    }
}














