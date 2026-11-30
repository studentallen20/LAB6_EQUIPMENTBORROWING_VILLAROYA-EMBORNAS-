# Activity 6 Traceability Matrix

Test methods are named after the required scenario IDs in `Lab6AcceptanceTests.cs`. All listed automated scenarios exercise the real ASP.NET Core HTTP pipeline. PostgreSQL state claims use fresh `EquipmentBorrowingDbContext` instances. A passed result is recorded only after execution; see the execution record.

## Use case to test traceability

| UC | BR | API | TC6 scenarios | Actual test method |
|---|---|---|---|---|
| UC-01 | BR-05-07,10,19 | API-01 | U01, E07 | `TC6_U01_Catalog`, `TC6_E07_TransportServerErrorAndUnknownCommit` |
| UC-02 | BR-10,19 | API-01 | U02 | `TC6_U02_AvailableFiltering` |
| UC-03 | BR-08-11,14-16,19 | API-10,13 | U03, E02-E05, E07-E08 | `TC6_U03_SingleBorrowingAndLocation`, `TC6_E02_BorrowingLimitBoundaries`, `TC6_E04_PostgreSqlRollbackAfterWriteAttempt`, `TC6_E05_StaleConflictAndDatabaseIndex`, `TC6_E07_TransportServerErrorAndUnknownCommit`, `TC6_E08_FreshConnectionsAndApiHostRestart` |
| UC-04 | BR-14,19 | API-14 | U04,U09 | `TC6_U04_ActiveBorrowings`, `TC6_U09_SearchFilterAndSort` |
| UC-05 | BR-10,13-14,19 | API-12,13 | U05,U14,E08 | `TC6_U05_ReturnAndHistory`, `TC6_U14_EligibilityReturnAndBorrow`, `TC6_E08_FreshConnectionsAndApiHostRestart` |
| UC-06 | BR-08-12,14-16,19 | API-11 | U06,E02-E05,E07 | `TC6_U06_AtomicMultiItemSuccess`, `TC6_E02_BorrowingLimitBoundaries`, `TC6_E04_PostgreSqlRollbackAfterWriteAttempt`, `TC6_E05_StaleConflictAndDatabaseIndex`, `TC6_E07_TransportServerErrorAndUnknownCommit` |
| UC-07 | BR-14,19 | API-03,15 | U07 | `TC6_U07_StudentHistory` |
| UC-08 | BR-14,19 | API-07,16 | U08,U16 | `TC6_U08_EquipmentHistory`, `TC6_U16_UpdateEquipmentProtectedAvailability` |
| UC-09 | BR-17,19 | API-14 | U09,E03 | `TC6_U09_SearchFilterAndSort`, `TC6_E03_ProtocolAndMalformedRequests` |
| UC-12 | BR-01-02,16,19 | API-03,04 | U12,E01,E08 | `TC6_U12_RegisterStudent`, `TC6_E01_InvalidDuplicateAndConstraints`, `TC6_E08_FreshConnectionsAndApiHostRestart` |
| UC-13 | BR-01-03,14,16,19 | API-02,03,05,15 | U13,E01,E06 | `TC6_U13_UpdateStudentAndHistory`, `TC6_E01_InvalidDuplicateAndConstraints`, `TC6_E06_OptionalAndProtectedFields` |
| UC-14 | BR-04,08,13-14,19 | API-06,10,12 | U14 | `TC6_U14_EligibilityReturnAndBorrow` |
| UC-15 | BR-05-06,10,16,19 | API-07,08 | U15,E01,E08 | `TC6_U15_RegisterEquipment`, `TC6_E01_InvalidDuplicateAndConstraints`, `TC6_E08_FreshConnectionsAndApiHostRestart` |
| UC-16 | BR-05-07,10,14,16,19 | API-07,09,16 | U16,E01,E06 | `TC6_U16_UpdateEquipmentProtectedAvailability`, `TC6_E01_InvalidDuplicateAndConstraints`, `TC6_E06_OptionalAndProtectedFields` |

## API contract coverage

| API | Required scenario | Actual test implementation |
|---|---|---|
| API-01 | U01,U02 | `TC6_U01_Catalog`, `TC6_U02_AvailableFiltering` |
| API-02 | U13 | `TC6_U13_UpdateStudentAndHistory` (searches for the updated student and asserts the matching result) |
| API-03 | U07,U12,U13 | `TC6_U07_StudentHistory`, `TC6_U12_RegisterStudent`, `TC6_U13_UpdateStudentAndHistory` |
| API-04 | U12,E01 | `TC6_U12_RegisterStudent`, `TC6_E01_InvalidDuplicateAndConstraints` |
| API-05 | U13,E01,E06 | `TC6_U13_UpdateStudentAndHistory`, `TC6_E06_OptionalAndProtectedFields` |
| API-06 | U14 | `TC6_U14_EligibilityReturnAndBorrow` |
| API-07 | U08,U15,U16 | `TC6_U08_EquipmentHistory`, `TC6_U15_RegisterEquipment`, `TC6_U16_UpdateEquipmentProtectedAvailability` |
| API-08 | U15,E01 | `TC6_U15_RegisterEquipment`, `TC6_E01_InvalidDuplicateAndConstraints` |
| API-09 | U16,E01,E06 | `TC6_U16_UpdateEquipmentProtectedAvailability`, `TC6_E06_OptionalAndProtectedFields` |
| API-10 | U03,U14,E02,E03,E05,E07,E08 | Listed methods exercise create, validation, conflicts, or returned-state persistence. |
| API-11 | U06,E02-E05,E07 | `TC6_U06_AtomicMultiItemSuccess`, `TC6_E02_BorrowingLimitBoundaries`, `TC6_E04_PostgreSqlRollbackAfterWriteAttempt`, `TC6_E07_TransportServerErrorAndUnknownCommit` |
| API-12 | U05,U14,E08 | `TC6_U05_ReturnAndHistory`, `TC6_U14_EligibilityReturnAndBorrow`, `TC6_E08_FreshConnectionsAndApiHostRestart` |
| API-13 | U03,U05,E08 | `TC6_U03_SingleBorrowingAndLocation`, `TC6_U05_ReturnAndHistory`, `TC6_E08_FreshConnectionsAndApiHostRestart` |
| API-14 | U04,U09,E03 | `TC6_U04_ActiveBorrowings`, `TC6_U09_SearchFilterAndSort`, `TC6_E03_ProtocolAndMalformedRequests` |
| API-15 | U07,U13 | `TC6_U07_StudentHistory`, `TC6_U13_UpdateStudentAndHistory` |
| API-16 | U08,U16 | `TC6_U08_EquipmentHistory`, `TC6_U16_UpdateEquipmentProtectedAvailability` |

All 22 Activity 6 objectives executed successfully in the recorded full run. See [the scenario execution record](activity6-execution-record.md) and [the saved test output](evidence/activity6-test-run.txt).

