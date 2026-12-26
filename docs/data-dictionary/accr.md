# Schema `accr`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## accr.Clauses

One clause of a standard, by number, with the hospital's own assessment.

Patient information: **No link**. Class `Clause` in [AccreditationModel.cs](../../src/Modules/BrightPAS.Modules.Quality/AccreditationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| StandardId | uniqueidentifier | No | Link to accr.Standards. |
| Number | nvarchar(20) | No | Clause number as printed in the standard, e.g. "7.1.5" or "A.5.1"; unique in the standard. |
| Order | int | No | Place in the list (clause numbers sorted as numbers, so 10 comes after 9). |
| Description | nvarchar(300) | No | A short description in our own or the hospital's words – never the standard's text. |
| Applies | bit | No | False when the clause doesn't apply to this hospital. |
| NotApplicableReason | nvarchar(500) | Yes | Why it doesn't apply (auditors ask for this). |
| Owner | nvarchar(100) | Yes | Person responsible. |
| Assessment | nvarchar(12) | No | The hospital's own assessment. Values: NotAssessed, Met, PartlyMet, NotMet. |
| AssessedOn | date | Yes | NZ date of the assessment; it counts as out of date after 12 months. |
| AssessedBy | nvarchar(100) | Yes | User who assessed it. |
| Note | nvarchar(2000) | Yes | How the clause is met, or what is missing. |

- Unique: StandardId, Number

## accr.Evidence

One thing that proves a clause: a policy in the register, an uploaded file, a link or a note.

Patient information: **No link**. Class `Evidence` in [AccreditationModel.cs](../../src/Modules/BrightPAS.Modules.Quality/AccreditationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ClauseId | uniqueidentifier | No | Link to accr.Clauses. |
| Kind | nvarchar(10) | No | What sort of evidence; decides which of PolicyId, FileId, Link and Note is filled in. Values: Policy, File, Link, Note. |
| PolicyId | uniqueidentifier | Yes | The policy (quality.Policies). Always its current version, so evidence follows new versions by itself. |
| FileId | uniqueidentifier | Yes | Link to accr.Files. |
| Link | nvarchar(500) | Yes | Web address, or a BrightPAS page starting with "/". |
| Note | nvarchar(1000) | Yes | What it shows; the whole evidence when Kind is Note. |
| AddedAt | datetimeoffset | No | When it was added. |
| AddedBy | nvarchar(100) | No | User who added it. |

- Index: ClauseId
- Index: FileId
- Index: PolicyId

## accr.Files

An evidence file that isn't a policy, e.g. a certificate, audit report or training record. One file can prove several clauses.

Patient information: **No link**. Class `EvidenceFile` in [AccreditationModel.cs](../../src/Modules/BrightPAS.Modules.Quality/AccreditationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Title | nvarchar(200) | No | Title shown on screen. |
| ValidUntil | date | Yes | Date it runs out, e.g. a calibration certificate; empty when it doesn't. |
| FileName | nvarchar(150) | No | Name of the file as it was given. |
| ContentType | nvarchar(100) | No | File type found from the contents, not from the name. |
| SizeBytes | bigint | No | Size in bytes. |
| Sha256 | nvarchar(64) | No | SHA-256 of the original file, hex. Checked each time the file is opened. |
| Content | varbinary(max) | No | Encrypted file contents (IDocumentCipher). |
| UploadedAt | datetimeoffset | No | When it was uploaded. |
| UploadedBy | nvarchar(100) | No | User who uploaded it. |

- Index: ValidUntil

## accr.Standards

A standard the hospital works to, e.g. Ngā Paerewa or ISO 9001.

Patient information: **No link**. Class `Standard` in [AccreditationModel.cs](../../src/Modules/BrightPAS.Modules.Quality/AccreditationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Code | nvarchar(40) | No | Short code with the edition, e.g. "ISO 9001:2015"; unique. |
| Name | nvarchar(200) | No | Name shown on screen. |
| Owner | nvarchar(100) | No | Person responsible. |
| Auditor | nvarchar(150) | Yes | Certification body or designated auditing agency. |
| CertificateNumber | nvarchar(60) | Yes | Certificate number, when certified. |
| CertifiedUntil | date | Yes | Date the certificate runs out. |
| NextAuditOn | date | Yes | Date of the next audit. |
| OwnCopy | nvarchar(300) | Yes | Where the hospital keeps its own bought copy of the standard. BrightPAS never holds the wording. |
| IsActive | bit | No | False when no longer worked to; hidden from the gap list. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Unique: Code
