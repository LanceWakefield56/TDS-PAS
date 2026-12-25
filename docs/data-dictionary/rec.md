# Schema `rec`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## rec.CoverSheets

A printed cover sheet: put on top of the paper before scanning; its code files the scan.

Patient information: **Yes**. Class `RecCoverSheet` in [RecordsModel.cs](../../src/Modules/BrightPAS.Modules.Records/RecordsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(12) | No link | "BP-" and 8 letters/digits without look-alikes, e.g. BP-7K3QX9MD. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Category | nvarchar(20) | No link | Patients.DocumentCategory name. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| UsedByItemId | uniqueidentifier | Yes | The scanned item it was used for. |

- Index: PatientId
- Unique: Code

**Rules and history.** **rec.CoverSheets:** Code (BP- + 8, unique), PatientId, Category, Title, CreatedAt/By, UsedByItemId.

## rec.Downtimes

A period when BrightPAS was not available and paper was used.

Patient information: **No link**. Class `RecDowntime` in [RecordsModel.cs](../../src/Modules/BrightPAS.Modules.Records/RecordsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(10) | No link | Planned/Unplanned. Values: Planned, Unplanned. |
| Reason | nvarchar(300) | No link | Reason given by the user. |
| ReadOnly | bit | No link | While on, BrightPAS refuses changes (except signing in and downtime itself). |
| StartedAt | datetimeoffset | No link | When it started. |
| StartedBy | nvarchar(100) | No link | User who started it. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |

- Index: StartedAt

**Rules and history.** **rec.Downtimes:** Kind (Planned/Unplanned), Reason, ReadOnly, StartedAt/By, EndedAt/By, Notes.

## rec.RecoveryItems

Something done on paper during downtime that must be entered into BrightPAS afterwards.

Patient information: **Yes**. Class `RecRecoveryItem` in [RecordsModel.cs](../../src/Modules/BrightPAS.Modules.Records/RecordsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| DowntimeId | uniqueidentifier | No link | Link to rec.Downtimes. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| What | nvarchar(300) | No link | Kind of paper record to enter. |
| AddedAt | datetimeoffset | No link | When it was added. |
| AddedBy | nvarchar(100) | No link | User who added it. |
| DoneAt | datetimeoffset | Yes | When it was done. |
| DoneBy | nvarchar(100) | Yes | User who done it. |

- Index: DowntimeId
- Index: PatientId

**Rules and history.** **rec.RecoveryItems:** DowntimeId, PatientId, What, AddedAt/By, DoneAt/By.

## rec.Reviews

One patient's retention review: when the record may go, and what was decided.

Patient information: **Yes**. Class `RecReview` in [RecordsModel.cs](../../src/Modules/BrightPAS.Modules.Records/RecordsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique. → patients.Patients. |
| LastContact | date | No link | Date of the patient's last contact. |
| DueOn | date | No link | Date it is due. |
| Rule | nvarchar(100) | No link | Retention rule that applies. |
| Status | nvarchar(16) | No link | Due/Keep/Archived/DestroyRequested/Destroyed. Values: Due, Keep, Archived, DestroyRequested, Destroyed. |
| Reason | nvarchar(300) | Yes | Reason given by the user. |
| KeepUntil | date | Yes | Date the record must be kept until. |
| ArchiveSha256 | nvarchar(64) | Yes | SHA-256 of the archive file. |
| ArchivedAt | datetimeoffset | Yes | When it was archived. |
| ArchivedBy | nvarchar(100) | Yes | User who archived it. |
| RequestedAt | datetimeoffset | Yes | When it was requested. |
| RequestedBy | nvarchar(100) | Yes | User who requested it. |
| ApprovedAt | datetimeoffset | Yes | When it was approved. |
| ApprovedBy | nvarchar(100) | Yes | User who approved it. |
| DestroyedAt | datetimeoffset | Yes | When it was destroyed. |
| Register | nvarchar(100) | Yes | MRN and initials kept for the destruction register after the record is de-identified. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Index: Status
- Unique: PatientId

**Rules and history.** **rec.Reviews:** PatientId (unique), LastContact, DueOn, Rule, Status (Due/Keep/Archived/DestroyRequested/Destroyed), Reason, KeepUntil, ArchivedAt/By, RequestedAt/By, ApprovedAt/By, DestroyedAt, Register (MRN, initials, birth year), UpdatedAt.

## rec.Rules

How long a kind of record must be kept.

Patient information: **No link**. Class `RecRetentionRule` in [RecordsModel.cs](../../src/Modules/BrightPAS.Modules.Records/RecordsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Country | nvarchar(2) | No link | Country. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Basis | nvarchar(12) | No link | Law or standard it comes from. Values: LastContact, UntilAge. |
| Years | int | No link | Years after the last contact (LastContact) or the age the person must reach (UntilAge). |
| Source | nvarchar(200) | Yes | Where it came from. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: Country

**Rules and history.** **rec.Rules:** Country, Name, Basis (LastContact/UntilAge), Years, Source, IsActive.

## rec.ScanItems

A scanned file waiting in the inbox (from upload or the scan folder), until filed to a patient or rejected.

Patient information: **Yes**. Class `RecScanItem` in [RecordsModel.cs](../../src/Modules/BrightPAS.Modules.Records/RecordsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| FileName | nvarchar(255) | No link | Name of the file as it was given. |
| ContentType | nvarchar(100) | No link | File type, for example application/pdf. |
| SizeBytes | bigint | No link | Size in bytes. |
| Sha256 | nvarchar(64) | No link | Unique. |
| Content | varbinary(max) | No link | Encrypted contents (IDocumentCipher); cleared once filed or rejected. |
| Source | nvarchar(20) | No link | Upload/folder. |
| Status | nvarchar(10) | No link | Waiting/Filed/Rejected. Values: Waiting, Filed, Rejected. |
| CoverCode | nvarchar(12) | Yes | Code of the cover sheet found on the scan. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| DocumentId | uniqueidentifier | Yes | Documents. |
| Note | nvarchar(300) | Yes | Free-text note. |
| ReceivedAt | datetimeoffset | No link | When BrightPAS received it. |
| ReceivedBy | nvarchar(100) | No link | User who received it. |
| DoneAt | datetimeoffset | Yes | When it was done. |
| DoneBy | nvarchar(100) | Yes | User who done it. |

- Index: PatientId
- Index: Sha256
- Index: Status

**Rules and history.** **rec.ScanItems:** FileName, ContentType, SizeBytes, Sha256 (unique), Source (upload/folder), Content (**Restricted:** encrypted), Status (Waiting/Filed/Rejected), CoverCode, PatientId, DocumentId (documents), Note, ReceivedAt/By, DoneAt/By.

## rec.Settings

Settings and next numbers for records (one row).

Patient information: **No link**. Class `RecSettings` in [RecordsModel.cs](../../src/Modules/BrightPAS.Modules.Records/RecordsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| ScanFolder | nvarchar(400) | Yes | Folder the scanner saves to (read every minute; files moved to "done" or "rejected" subfolders). Empty = upload only. |
| PackMinutes | int | No link | Minutes between downtime packs (0 = off). |
| PackFolder | nvarchar(400) | Yes | Folder for the downtime pack. |
| PackKeep | int | No link | How many downtime packs to keep. |
| PackPassword | varbinary(max) | Yes | Downtime pack password, encrypted with IDocumentCipher. |
| LastPackAt | datetimeoffset | Yes | When the last downtime pack was made. |
| LastPackFile | nvarchar(255) | Yes | Name of the last downtime pack. |
| LastPackError | nvarchar(500) | Yes | Error from the last downtime pack. |
| DestructionAllowed | bit | No link | Gate (default off): records past retention may be destroyed after archive and a second person's approval. |
| LastReviewAt | datetimeoffset | Yes | When retention was last reviewed. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **rec.Settings** (one row): ScanFolder, PackMinutes (0 = off), PackFolder, PackKeep (24), PackPassword (**Restricted:** encrypted), LastPackAt/File/Error, DestructionAllowed (off), LastReviewAt, UpdatedAt/By.
