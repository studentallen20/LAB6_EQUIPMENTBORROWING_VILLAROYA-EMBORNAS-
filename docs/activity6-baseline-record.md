# Activity 6 Baseline and Revision Record

| Field | Record |
|---|---|
| Authentic Lab 5 submitted revision | The existing `lab5-submitted` tag in `NEWLAB/ACTIVITY5` resolves to authentic submitted revision `2f4f5c0a6deca6d1f10cc9b9757d1bd2afb979b2`. Verified from that repository tag and history before Activity 6 edits. |
| Lab 5 baseline limitation | `NEWLAB/ACTIVITY6` was supplied as a fresh working copy with no commits or tags (`git log` reported no commits). The Lab 5 baseline is therefore referenced from the sibling Activity 5 repository; no historical commits were fabricated in this copy. |
| Activity 6 final revision | `lab6-submitted` tag on the final Activity 6 commit. Verify with `git rev-parse lab6-submitted`; the tag is created only after the final code, execution record, and evidence are committed. |
| Test project | `tests/EquipmentBorrowing.AcceptanceTests`; Lab 5 T01-T08 and Activity 6 TC6 U/E scenarios. |
| Isolated PostgreSQL setup | Set `LAB6_TEST_CONNECTION_STRING` to the disposable database `equipment_borrowing_activity6_lab6_test` (or another name ending `_lab6_test`). Test fixture refuses any other database name. |
| Fixture and controlled date | Development reset endpoint seeds S1-S4 and E1-E7. Tests serialize resets. Fixed `D = 2030-01-01`; `TimeProvider` controls checkout/return dates in Activity 6 tests. |
| Reproducible command | `dotnet test EquipmentBorrowing.sln`; see README for PostgreSQL setup and connection configuration. |
| Credentials | Removed from checked-in Activity 6 appsettings; supply local connection settings through the environment. |
| Student identity | Full name and student ID are not in the supplied workspace; add them to the private course submission comment before submitting. |


