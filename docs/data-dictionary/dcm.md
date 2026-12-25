# Schema `dcm`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## dcm.Activity

One DICOM conversation (in or out), kept 90 days for support and audit.

Patient information: **No link**. Class `DcmActivity` in [DicomModel.cs](../../src/Modules/BrightPAS.Modules.Dicom/DicomModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | bigint | No link | Primary key. |
| At | datetimeoffset | No link | When it happened. |
| Direction | nvarchar(3) | No link | In/Out. Values: In, Out. |
| Operation | nvarchar(20) | No link | DICOM operation, for example C-STORE. |
| Party | nvarchar(100) | No link | AE and address or user. |
| Ok | bit | No link | True when it worked. |
| Count | int | No link | Number of objects. |
| Detail | nvarchar(500) | Yes | More detail. |

- Index: At

**Rules and history.** **dcm.Activity:** At, Direction (In/Out), Operation, Party (AE and address or user), Ok, Count, Detail. Kept 90 days.

## dcm.Mpps

A performed procedure step a modality reported (N-CREATE in progress; N-SET completed or discontinued).

Patient information: **Yes**. Class `DcmMpps` in [DicomModel.cs](../../src/Modules/BrightPAS.Modules.Dicom/DicomModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| SopInstanceUid | nvarchar(64) | No link | Unique. |
| AccessionNumber | nvarchar(16) | Yes | Accession number linking images to the request. |
| StudyInstanceUid | nvarchar(64) | Yes | DICOM id of the study. |
| Modality | nvarchar(16) | Yes | DICOM modality code. |
| PatientId | nvarchar(64) | Yes | DICOM patient ID text. |
| Description | nvarchar(200) | Yes | Longer description shown to users. |
| Station | nvarchar(16) | No link | Scanner that did the exam. |
| Status | nvarchar(12) | No link | InProgress/Completed/Discontinued. Values: InProgress, Completed, Discontinued. |
| StartedAt | datetimeoffset | No link | When it started. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| Images | int | No link | Number of images. |
| Reason | nvarchar(200) | Yes | Reason given by the user. |
| RequestId | uniqueidentifier | Yes | Imaging.Requests. → imaging.Requests. |

- Index: AccessionNumber
- Index: RequestId
- Index: StartedAt
- Unique: SopInstanceUid

**Rules and history.** **dcm.Mpps:** SopInstanceUid (unique), AccessionNumber, StudyInstanceUid, Modality, PatientId (DICOM patient ID text), Description, Station (AE), Status (InProgress/Completed/Discontinued), StartedAt, EndedAt, Images, Reason, RequestId (imaging.Requests).

## dcm.Nodes

Another DICOM system BrightPAS talks to: a modality, a PACS, a viewing station or a reporting system.

Patient information: **No link**. Class `DcmNode` in [DicomModel.cs](../../src/Modules/BrightPAS.Modules.Dicom/DicomModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| AeTitle | nvarchar(16) | No link | Its application entity title (1–16 characters, upper case). |
| Host | nvarchar(255) | No link | IP address or host name. Calls in must come from this address. |
| Port | int | No link | Network port. |
| UseTls | bit | No link | True when the link is encrypted. |
| MaySend | bit | No link | May send pictures to BrightPAS (C-STORE) and report performed steps (MPPS). |
| MayQuery | bit | No link | May query BrightPAS (C-FIND, including the worklist). |
| MayRetrieve | bit | No link | May retrieve pictures from BrightPAS (C-MOVE to a registered node, C-GET). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| LastEchoAt | datetimeoffset | Yes | When the link was last tested. |
| LastEchoOk | bit | Yes | True when the last test worked. |
| LastEchoMessage | nvarchar(300) | Yes | Result of the last test. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Unique: AeTitle

**Rules and history.** **dcm.Nodes:** Name, AeTitle (unique, 16), Host, Port, UseTls, MaySend, MayQuery, MayRetrieve, IsActive, LastEchoAt/Ok/Message, UpdatedAt/By.

## dcm.Settings

Node settings (one row). Off until switched on.

Patient information: **No link**. Class `DcmSettings` in [DicomModel.cs](../../src/Modules/BrightPAS.Modules.Dicom/DicomModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Enabled | bit | No link | Off. |
| AeTitle | nvarchar(16) | No link | BRIGHTPAS. |
| Port | int | No link | 11113. |
| Tls | bit | No link | True when incoming links must be encrypted. |
| Certificate | nvarchar(200) | Yes | Thumbprint or subject of the server certificate in the Windows store (TLS). |
| DicomWeb | bit | No link | Off. |
| WorklistModalities | nvarchar(100) | Yes | Worklist modalities served (comma separated; empty = all). |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **dcm.Settings** (one row): Enabled (off), AeTitle (BRIGHTPAS), Port (11113), Tls, Certificate, DicomWeb (off), WorklistModalities, UpdatedAt/By.
