# Schema `mig`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## mig.Batches

One file of old records checked and brought in.

Patient information: **No link**. Class `MigBatch` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(20) | No link | Which kind it is; see the values. |
| FileName | nvarchar(260) | No link | Name of the file as it was given. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Checked, Imported, Undone. |
| Rows | int | No link | Rows in the file. |
| Ready | int | No link | Rows ready to import. |
| Duplicates | int | No link | Rows that match a patient already here. |
| Errors | int | No link | Rows with errors. |
| Imported | int | No link | Rows imported. |
| Problems | nvarchar(max) | No link | Up to 200 problems: "row 12: date of birth not a date". |
| Content | nvarchar(max) | Yes | The checked file, kept only until it is imported or abandoned (then cleared). |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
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
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| BatchId | uniqueidentifier | No link | The import. |
| RowNumber | int | No link | Row in the file. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Mrn | nvarchar(20) | No link | Hospital number given. |
| OldId | nvarchar(50) | Yes | Number in the old system. |

- Index: BatchId
- Index: PatientId

**Rules and history.** BatchId, PatientId, Mrn, OldId
