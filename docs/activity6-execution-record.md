# Activity 6 Scenario and Acceptance Execution Record

**Environment:** .NET 10, ASP.NET Core `WebApplicationFactory`, PostgreSQL 18 disposable database ending in `_lab6_test`.  
**Fixture:** Controlled S1-S4/E1-E7; fixed date D = 2030-01-01; each scenario resets the database and tests run serially.  
**Evidence policy:** Status means actual execution with assertions enabled. Update these rows from `dotnet test` output; do not infer a pass from source code. Store logs here or under `docs/evidence/` without credentials.

## Automated scenarios

| Scenario | Test method | Expected / asserted scope | Execution status | Observed result / evidence |
|---|---|---|---|---|
| TC6-U01 | `TC6_U01_Catalog` | Seven items, identifiers/names/availability, empty search | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U02 | `TC6_U02_AvailableFiltering` | Available E2/E3/E6/E7 only; empty after isolated reset/removal | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U03 | `TC6_U03_SingleBorrowingAndLocation` | 201, Location, due date, fresh persisted S4/E2 and unavailable item | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U04 | `TC6_U04_ActiveBorrowings` | E1/E4/E5 active and correct student links; exclude returned E3 | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U05 | `TC6_U05_ReturnAndHistory` | Return date D, retained Returned record, repeat 409, item available | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U06 | `TC6_U06_AtomicMultiItemSuccess` | Two active S4 records and E2/E6 unavailable in PostgreSQL | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U07 | `TC6_U07_StudentHistory` | S1 active E1/returned E3; S4 empty; missing student 404 | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U08 | `TC6_U08_EquipmentHistory` | E3 linked to S1 as returned; empty/missing distinctions | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U09 | `TC6_U09_SearchFilterAndSort` | Search, Active/Returned filtering, descending sort, empty result | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U12 | `TC6_U12_RegisterStudent` | 201, Location, optional null, fresh database row | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U13 | `TC6_U13_UpdateStudentAndHistory` | Update fields/null and preserve two borrowing-history rows | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U14 | `TC6_U14_EligibilityReturnAndBorrow` | Restrict blocks loan; return; permit allows loan | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U15 | `TC6_U15_RegisterEquipment` | 201, Location, default availability, fresh database row | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-U16 | `TC6_U16_UpdateEquipmentProtectedAvailability` | Descriptive update while E1 remains unavailable | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-E01 | `TC6_E01_InvalidDuplicateAndConstraints` | Invalid/duplicate HTTP results and PostgreSQL uniqueness rejection | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-E02 | `TC6_E02_BorrowingLimitBoundaries` | At-limit single/multi success and over-limit 409; reset between cases | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-E03 | `TC6_E03_ProtocolAndMalformedRequests` | 404, 405, malformed query and JSON => 400 | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-E04 | `TC6_E04_PostgreSqlRollbackAfterWriteAttempt` | Safe 500 after write attempt; independent DB read shows unchanged four rows and E2/E6 | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-E05 | `TC6_E05_StaleConflictAndDatabaseIndex` | Stale request 409, one active record, database partial unique index rejects duplicate | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-E06 | `TC6_E06_OptionalAndProtectedFields` | Null clears; protected availability edit rejected; fresh item state unchanged | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-E07 | `TC6_E07_TransportServerErrorAndUnknownCommit` | No-response transport, received safe 500, lost acknowledgement reports UNKNOWN, one request, fresh DB confirms commit | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |
| TC6-E08 | `TC6_E08_FreshConnectionsAndApiHostRestart` | Fresh contexts verify create/return; recreated integration host reads same persisted history | Passed | Passed with assertions enabled; see [automated run log](evidence/activity6-test-run.txt). |

## Defect and regression record

| ID | Scenario / requirement | Expected vs observed; layer | Correction | Targeted and regression retest | Evidence |
|---|---|---|---|---|---|
| H-01 | TC6-E07, BR-18 | The initial test run exposed a harness configuration issue: the invalid-database host inherited the safe test connection and returned 200. The failure was in test setup, not application behavior. | Changed the received-500 check to use the controlled API post-write fault seam, and ran only against the isolated test database. | Targeted E07 and complete rerun: all 15 unit and 30 acceptance tests passed. | [Automated run log](evidence/activity6-test-run.txt); `TC6_E07_TransportServerErrorAndUnknownCommit`. |
## Manual acceptance

| Check | Required procedure | Status | Record evidence before marking passed |
|---|---|---|---|
| MA6-01 Desktop responsiveness | Start API and desktop; introduce a delayed HTTP response; verify window remains interactive/loading state; stop API, observe understandable no-response message, restore API and verify recovery; check no unintended writes. No UI automation. | Not Run | Add date, exact steps, observed loading/error/recovery, UI evidence and PostgreSQL readback. |
| MA6-02 Independent API and synchronization | Run API without desktop; compare `/openapi/v1.json` with routes; make one change through independent HTTP client; refresh desktop and verify same persisted state; inspect desktop project references for HTTP-only boundary. | Not Run | Add date, HTTP observations, UI refresh observation, fresh database readback and source inspection. |

The manual checks are intentionally left Not Run until witnessed against the live desktop. TC6-E08 stops and disposes the original WebApplicationFactory host, starts a new integration host, and verifies the same records through HTTP and fresh PostgreSQL contexts. This is a documented API host restart harness; it does not claim a separate operating-system process restart.

