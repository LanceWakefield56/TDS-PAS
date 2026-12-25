# Schema `mig`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## mig.Batches

One file of old records checked and brought in.

Patient information: **No link**. Class `MigBatch` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Kind | nvarchar(20) | No | Which kind it is; see the values. |
| FileName | nvarchar(260) | No | Name of the file as it was given. |
| Status | nvarchar(10) | No | Where the record is in its life; see the values. Values: Checked, Imported, Undone. |
| Rows | int | No | Rows in the file. |
| Ready | int | No | Rows ready to import. |
| Duplicates | int | No | Rows that match a patient already here. |
| Errors | int | No | Rows with errors. |
| Imported | int | No | Rows imported. |
| Problems | nvarchar(max) | No | Up to 200 problems: "row 12: date of birth not a date". |
| Content | nvarchar(max) | Yes | The checked file, kept only until it is imported or abandoned (then cleared). |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| ImportedAt | datetimeoffset | Yes | When it was imported. |
| ImportedBy | nvarchar(100) | Yes | User who imported it. |
| UndoneAt | datetimeoffset | Yes | When the import was undone. |
| UndoneBy | nvarchar(100) | Yes | User who undid the import. |

- Index: CreatedAt

**Rules and history.** FileName, Status Checked/Imported/Undone, Rows, Ready, Duplicates, Errors, Imported, Problems, Content – cleared after import, CheckedBy/At, ImportedBy/At

## mig.Rows

A patient created by an import, so it can be undone.

Patient information: **Yes**. Class `MigRow` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| BatchId | uniqueidentifier | No | The import. |
| RowNumber | int | No | Row in the file. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Mrn | nvarchar(20) | No | Hospital number given. |
| OldId | nvarchar(50) | Yes | Number in the old system. |

- Index: BatchId
- Index: PatientId

**Rules and history.** BatchId, PatientId, Mrn, OldId
