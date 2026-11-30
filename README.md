# Campus Equipment Borrowing System - Laboratory Activity 6

**Course:** ITSD81 - Desktop Application Development  
**Activity:** Automated Verification and Regression Testing of the Lab 4/5 API-driven application  
**Architecture:** Avalonia desktop client -> REST API -> application services/repositories -> PostgreSQL

Activity 6 continues the existing Campus Equipment Borrowing System. It adds deterministic PostgreSQL-backed xUnit checks for all 22 TC6-U/E objectives, contract checks through the real ASP.NET Core pipeline, fresh-connection persistence assertions, and a restart check using a recreated API integration host. The Activity 5 acceptance suite remains available as regression coverage.

## Safe test setup

1. Install .NET 10 SDK and PostgreSQL 18.
2. Create a disposable database named `equipment_borrowing_activity6_lab6_test`. The tests refuse any database whose name does not end in `_lab6_test`; never point this variable at course, production, or personal data.
3. Set the connection string in the current PowerShell session (keep the password local):

   ```powershell
   $env:LAB6_TEST_CONNECTION_STRING = 'Host=localhost;Port=5432;Database=equipment_borrowing_activity6_lab6_test;Username=postgres;Password=<local-password>'
   ```

4. From this folder, run all acceptance scenarios:

   ```powershell
   dotnet test EquipmentBorrowing.sln
   ```

   To run only the new Activity 6 scenarios:

   ```powershell
   dotnet test EquipmentBorrowing.sln --filter FullyQualifiedName~Lab6AcceptanceTests
   ```

Each case resets the disposable database to S1-S4 and E1-E7 before exercising its procedure. Tests are serialized to prevent fixture races. The API test host applies EF migrations at startup. Scenario `D` is fixed at 2030-01-01; a `TimeProvider` override supplies that date for checkout and return behavior. No EF InMemory or SQLite database is used.

## Run API and desktop separately

Set `ConnectionStrings__DefaultConnection` locally before launching `dotnet run --project src/EquipmentBorrowing.Api`. The checked-in appsettings file contains a password-free test-database default. Start the desktop separately with `dotnet run --project src/EquipmentBorrowing.Desktop`; set `API_BASE_URL` or edit the local `src/EquipmentBorrowing.Desktop/appsettings.json` to point it to `http://localhost:5050`.

## What the suite verifies

- All 14 required use cases and all 16 API routes are linked in [the Activity 6 traceability matrix](docs/activity6-traceability-matrix.md).
- Tests `TC6-U01` through `TC6-U09`, `TC6-U12` through `TC6-U16`, and `TC6-E01` through `TC6-E08` use the actual HTTP pipeline. PostgreSQL is read through new contexts for persisted-state and rollback claims.
- `TC6-E07` distinguishes an offline transport failure from a received server error and simulates a lost commit acknowledgement after the API has committed. It verifies one request, the client's unknown-outcome guidance, and the committed state via a fresh connection.
- `TC6-E08` verifies persistence after disposing a context and recreating the API integration host.
- Manual UI acceptance records are in [the Activity 6 execution record](docs/activity6-execution-record.md). Do not mark them passed until the live desktop observations are recorded.
- The test doubles in `TC6-E07` prove client transport/error handling only; they do not prove database behavior. PostgreSQL assertions cover committed and rolled-back state.

## Revision history and submission identity

The Lab 5 baseline tag and commit are recorded in [the baseline record](docs/activity6-baseline-record.md). The Activity 6 working copy initially had no Git commits; the final revision reference must be the actual local commit created after these changes. Do not fabricate a Lab 5 history or tag. Add the student's full name and student ID to the private course submission comment as required by the handout; those details were not present in the supplied files.

## Documents

- [Activity 6 baseline and revision record](docs/activity6-baseline-record.md)
- [Activity 6 traceability matrix](docs/activity6-traceability-matrix.md)
- [Activity 6 scenario and manual execution record](docs/activity6-execution-record.md)
- [Automated run output](docs/evidence/activity6-test-run.txt)
- [OpenAPI specification](docs/openapi.json)
- [Lab 5 acceptance evidence retained as baseline context](docs/acceptance-evidence.md)

