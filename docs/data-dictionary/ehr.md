# Schema `ehr`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## ehr.Compositions

An openEHR composition: one clinical document in the openEHR record.

Patient information: **Yes**. Class `Composition` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique. → patients.Patients. |
| Template | nvarchar(100) | No link | openEHR template used. |
| Json | nvarchar(max) | No link | FLAT. |
| Status | nvarchar(10) | No link | Ready/Sent/Failed. Values: Ready, Sent, Failed. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| Uid | nvarchar(200) | Yes | openEHR version id. |
| Error | nvarchar(500) | Yes | Error message, if it failed. |

- Index: PatientId, CreatedAt
- Index: Status, CreatedAt

**Rules and history.** **ehr.Settings** (one row): CdrUrl (https), Enabled (default off), SystemId. **C** · **ehr.Ehrs:** PatientId (unique), EhrId (unique). **R** · **ehr.Compositions:** PatientId, Template, Json (FLAT), Status (Ready/Sent/Failed), CreatedAt/By, SentAt, Uid, Error. **R**

## ehr.Ehrs

The openEHR record of one patient.

Patient information: **Yes**. Class `EhrRecord` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique. → patients.Patients. |
| EhrId | uniqueidentifier | No link | Unique. |
| CreatedAt | datetimeoffset | No link | When the row was created. |

- Unique: EhrId
- Unique: PatientId

**Rules and history.** **ehr.Settings** (one row): CdrUrl (https), Enabled (default off), SystemId. **C** · **ehr.Ehrs:** PatientId (unique), EhrId (unique). **R** · **ehr.Compositions:** PatientId, Template, Json (FLAT), Status (Ready/Sent/Failed), CreatedAt/By, SentAt, Uid, Error. **R**

## ehr.Settings

One row (Id 1). Off by default: compositions are kept as files until a repository address is set and switched on.

Patient information: **No link**. Class `EhrSettings` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| CdrUrl | nvarchar(400) | Yes | Https. |
| Enabled | bit | No link | Default off. |
| SystemId | nvarchar(60) | No link | Name of this system inside openEHR ids. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** **ehr.Settings** (one row): CdrUrl (https), Enabled (default off), SystemId. **C** · **ehr.Ehrs:** PatientId (unique), EhrId (unique). **R** · **ehr.Compositions:** PatientId, Template, Json (FLAT), Status (Ready/Sent/Failed), CreatedAt/By, SentAt, Uid, Error. **R**
