# Schema `xchg`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## xchg.OptOuts

A patient who does not want their record shared with other providers.

Patient information: **Yes**. Class `OptOut` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique. → patients.Patients. |
| Reason | nvarchar(300) | No link | Reason given by the user. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Unique: PatientId

**Rules and history.** **xchg.Settings** (one row): Network (NzHie/AuMyHealthRecord/UkGpConnect/UsTefca/Other), Endpoint (https), Enabled (default off). **C** · **xchg.OptOuts:** PatientId (unique), Reason, At, By. **R**

## xchg.Received

A record received from another provider.

Patient information: **Yes**. Class `Received` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | Yes | When matched. → patients.Patients. |
| MatchedBy | nvarchar(20) | No link | NHI/National number/Manual/None. |
| Source | nvarchar(200) | No link | Where it came from. |
| Document | nvarchar(max) | No link | The document as received. |
| Summary | nvarchar(4000) | No link | Plain lines read from the document (allergies, medicines, problems) for a clinician to review. |
| Status | nvarchar(10) | No link | New/Reviewed/Rejected. Values: New, Reviewed, Rejected. |
| ReceivedAt | datetimeoffset | No link | When BrightPAS received it. |
| ReceivedBy | nvarchar(100) | No link | User who received it. |
| ReviewedAt | datetimeoffset | Yes | When it was reviewed. |
| ReviewedBy | nvarchar(100) | Yes | User who reviewed it. |
| Note | nvarchar(1000) | Yes | Free-text note. |

- Index: PatientId
- Index: Status, ReceivedAt

**Rules and history.** **xchg.Received:** PatientId (when matched), MatchedBy (NHI/National number/Manual/None), Source, Document, Summary (plain lines), Status (New/Reviewed/Rejected), ReceivedAt/By, ReviewedAt/By, Note. **R**

## xchg.Settings

One row (Id 1). Off by default: shares are made as files to download until an endpoint is set and switched on.

Patient information: **No link**. Class `ExchangeSettings` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Network | nvarchar(20) | No link | NzHie/AuMyHealthRecord/UkGpConnect/UsTefca/Other. Values: NzHie, AuMyHealthRecord, UkGpConnect, UsTefca, Other. |
| Endpoint | nvarchar(400) | Yes | Https. |
| Enabled | bit | No link | Default off. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** **xchg.Settings** (one row): Network (NzHie/AuMyHealthRecord/UkGpConnect/UsTefca/Other), Endpoint (https), Enabled (default off). **C** · **xchg.OptOuts:** PatientId (unique), Reason, At, By. **R**

## xchg.Shares

A record shared with another provider.

Patient information: **Yes**. Class `Share` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(10) | No link | Summary/Discharge. Values: Summary, Discharge. |
| Destination | nvarchar(100) | No link | Who received it. |
| Document | nvarchar(max) | No link | FHIR Bundle JSON. |
| Status | nvarchar(10) | No link | Ready/Sent/Failed/Withdrawn. Values: Ready, Sent, Failed, Withdrawn. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| Error | nvarchar(500) | Yes | Error message, if it failed. |

- Index: PatientId, CreatedAt
- Index: Status, CreatedAt

**Rules and history.** **xchg.Shares:** PatientId, Kind (Summary/Discharge), Destination, Document (FHIR Bundle JSON), Status (Ready/Sent/Failed/Withdrawn), CreatedAt/By, SentAt, Error. **R**
