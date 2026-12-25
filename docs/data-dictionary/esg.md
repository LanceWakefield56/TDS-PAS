# Schema `esg`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## esg.Counter

The next reference number of the E-signature module (one row).

Patient information: **No link**. Class `EsgCounter` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |

## esg.Requests

A document waiting for one or more signatures.

Patient information: **Yes**. Class `SignRequest` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Reference number shown to users. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| DocumentId | uniqueidentifier | No link | The patient document (PDF) being signed. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| DocumentSha256 | nvarchar(64) | No link | SHA-256 of the document when the request was made – signing is refused if the document changed. |
| Status | nvarchar(12) | No link | Where the record is in its life; see the values. Values: Waiting, Signed, Cancelled. |
| SignedDocumentId | uniqueidentifier | Yes | The signed copy in patient documents. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CompletedAt | datetimeoffset | Yes | When it was finished. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |

- Index: PatientId
- Index: Status, CreatedAt
- Unique: Number

**Rules and history.** Number ES000001, PatientId, DocumentId, Title, Status Waiting/Signed/Cancelled, SignedDocumentId, CreatedAt/By, CompletedAt, CancelReason

## esg.Signers

A person asked to sign, and their signature.

Patient information: **Yes**. Class `Signer` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RequestId | uniqueidentifier | No link | The signature request. |
| Order | int | No link | Position in the list, lowest first. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Role | nvarchar(12) | No link | Role of the person. Values: Patient, Staff, Witness, Interpreter, Guardian. |
| Via | nvarchar(10) | No link | How they sign: in person or by portal. Values: InPerson, Portal. |
| TokenHash | nvarchar(64) | Yes | For portal signing: SHA-256 of the one-off link token. |
| TokenExpiresAt | datetimeoffset | Yes | 14 days. |
| SignedAt | datetimeoffset | Yes | When it was signed. |
| TypedName | nvarchar(150) | Yes | Name typed when signing. |
| SignaturePng | varbinary(max) | Yes | Picture of the signature. |
| SignatureSha256 | nvarchar(64) | Yes | SHA-256 of the signature picture. |
| Workstation | nvarchar(100) | Yes | Computer it was done on. |
| RecordedBy | nvarchar(100) | Yes | Staff user who witnessed in-person signing, or who signed (staff). |
| FailedAttempts | int | No link | Wrong dates of birth on the signing link; locks for 30 minutes after 5. |
| LockedUntil | datetimeoffset | Yes | Locked until this time after too many wrong tries. |

- Index: RequestId
- Unique: TokenHash (only rows where [TokenHash] IS NOT NULL)

**Rules and history.** RequestId, Order, Name, Role Patient/Staff/Witness/Interpreter/Guardian, Via InPerson/Portal, TokenHash, TokenExpiresAt – 14 days, SignedAt, TypedName, Workstation, RecordedBy, FailedAttempts, LockedUntil
