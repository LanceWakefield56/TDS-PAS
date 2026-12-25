# Schema `reg`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## reg.Submissions

A case reported to a clinical registry.

Patient information: **Yes**. Class `RegistrySubmission` in [PerformanceModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PerformanceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Registry | nvarchar(20) | No link | JOINT/HERNIA/ENDO. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| Procedure | nvarchar(200) | No link | Procedure name. |
| OperationDate | date | No link | Date of the operation. |
| Answers | nvarchar(2000) | No link | The registry questions' answers as JSON (key → value). |
| Status | nvarchar(10) | No link | Draft/Ready/Sent/Excluded. Values: Draft, Ready, Sent, Excluded. |
| Problems | nvarchar(1000) | Yes | Missing or wrong data. |
| ExcludedReason | nvarchar(300) | Yes | Why the case is not reported. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| SentBy | nvarchar(100) | Yes | User who sent it. |
| Batch | nvarchar(40) | Yes | File it was sent in. |

- Index: PatientId
- Index: Registry, BookingId
- Index: Registry, Status

**Rules and history.** **reg.Submissions:** Registry (JOINT/HERNIA/ENDO), PatientId, BookingId, Procedure, OperationDate, Answers (JSON), Status (Draft/Ready/Sent/Excluded), Problems, ExcludedReason, CreatedAt/By, UpdatedAt/By, SentAt/By, Batch. **R**
