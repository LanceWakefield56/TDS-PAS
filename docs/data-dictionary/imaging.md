# Schema `imaging`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## imaging.Images

One DICOM object (SOP instance). The original file is kept exactly as received; the viewer renders it on request.

Patient information: **Yes**. Class `Image` in [ImagingModel.cs](../../src/Modules/BrightPAS.Modules.Pacs/ImagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| StudyId | uniqueidentifier | No | The study. |
| SeriesId | uniqueidentifier | No | Link to imaging.Series. |
| SopInstanceUid | nvarchar(64) | No | Unique. |
| SopClassUid | nvarchar(64) | No | DICOM kind of image. |
| InstanceNumber | int | Yes | Number of the image in its series. |
| Rows | int | No | Height in pixels. |
| Columns | int | No | Width in pixels. |
| Frames | int | No | Number of frames. |
| Photometric | nvarchar(20) | Yes | How pixel values become grey or colour. |
| TransferSyntax | nvarchar(64) | No | DICOM encoding of the file. |
| Viewable | bit | No | False when BrightPAS cannot draw it (e.g. a compression it has no decoder for, or a report object); it can still be downloaded. |
| WindowCentre | float | Yes | Suggested brightness. |
| WindowWidth | float | Yes | Suggested contrast. |
| PixelSpacing | nvarchar(40) | Yes | Millimetres per pixel (row, column) when the file says, for future measuring. |
| FileName | nvarchar(260) | No | Name of the file as it was given. |
| Bytes | bigint | No | Size in bytes. |
| Sha256 | nvarchar(64) | No | SHA-256 of the content, to prove that it has not changed. |
| ReceivedAt | datetimeoffset | No | When BrightPAS received it. |

- Index: SeriesId
- Index: StudyId
- Unique: SopInstanceUid

**Rules and history.** One DICOM object; the original file is in the imaging folder. Id, StudyId, SeriesId → Series, SopInstanceUid (unique), SopClassUid, InstanceNumber, Rows, Columns, Frames, Photometric, TransferSyntax, Viewable, WindowCentre, WindowWidth, PixelSpacing, FileName, Bytes, Sha256, ReceivedAt

## imaging.Requests

An imaging request (order) made in BrightPAS. It gives an accession number (X + yyMMdd + 4 digits) and a study UID: written on the request form or entered at the modality, they file the pictures to the right patient and episode automatically. A later Modality Worklist serves these.

Patient information: **Yes**. Class `ImagingRequest` in [ImagingModel.cs](../../src/Modules/BrightPAS.Modules.Pacs/ImagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The episode (theatre booking) the imaging is for, if any. → theatre.Bookings. |
| AccessionNumber | nvarchar(16) | No | Unique, X + yyMMdd + 4 digits. |
| StudyInstanceUid | nvarchar(64) | No | DICOM id given to the study. |
| Modality | nvarchar(4) | No | DICOM modality code: CR, DX, CT, MR, US, XA, RF, MG, OT. |
| Examination | nvarchar(200) | No | Examination asked for. |
| BodyPart | nvarchar(64) | Yes | Part of the body. |
| ClinicalNotes | nvarchar(2000) | Yes | Clinical information for the person doing the work. |
| WantedOn | date | Yes | Date it was wanted. |
| Status | nvarchar(20) | No | Requested/Done/Cancelled. Values: Requested, Done, Cancelled. |
| StudyId | uniqueidentifier | Yes | The study that answered the request. |
| RequestedAt | datetimeoffset | No | When it was requested. |
| RequestedBy | nvarchar(100) | No | User who requested it. |
| CancelledAt | datetimeoffset | Yes | When it was cancelled. |
| CancelledBy | nvarchar(100) | Yes | User who cancelled it. |

- Index: BookingId
- Index: PatientId
- Index: StudyInstanceUid
- Unique: AccessionNumber

**Rules and history.** Imaging requests made in BrightPAS (accession numbers for the radiology form or a later worklist). Id, PatientId → patients.Patients, BookingId → theatre.Bookings, AccessionNumber (unique, X + yyMMdd + 4 digits), StudyInstanceUid, Modality, Examination, BodyPart, ClinicalNotes, WantedOn, Status (Requested/Done/Cancelled), StudyId, RequestedAt/By, CancelledAt/By

## imaging.Series

One series of images in a study.

Patient information: **Yes**. Class `Series` in [ImagingModel.cs](../../src/Modules/BrightPAS.Modules.Pacs/ImagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| StudyId | uniqueidentifier | No | Link to imaging.Studies. |
| SeriesInstanceUid | nvarchar(64) | No | Unique. |
| Modality | nvarchar(16) | No | DICOM modality code. |
| SeriesNumber | int | Yes | Number of the series in the study. |
| Description | nvarchar(200) | Yes | Longer description shown to users. |
| BodyPart | nvarchar(64) | Yes | Part of the body. |
| ImageCount | int | No | Number of images. |

- Index: StudyId
- Unique: SeriesInstanceUid

**Rules and history.** DICOM series in a study. Id, StudyId → Studies, SeriesInstanceUid (unique), Modality, SeriesNumber, Description, BodyPart, ImageCount

## imaging.Studies

One imaging study (DICOM Study Instance UID): a set of series and images taken together.

Patient information: **Yes**. Class `Study` in [ImagingModel.cs](../../src/Modules/BrightPAS.Modules.Pacs/ImagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| StudyInstanceUid | nvarchar(64) | No | Unique. |
| Status | nvarchar(20) | No | Unmatched/Filed/Deleted. Values: Unmatched, Filed, Deleted. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The episode (theatre booking) the study belongs to, if any. → theatre.Bookings. |
| RequestId | uniqueidentifier | Yes | The imaging request it answers. |
| MatchedBy | nvarchar(30) | Yes | Accession/PatientIdAndBirthDate/Person. Values: Accession, PatientIdAndBirthDate, Person. |
| AccessionNumber | nvarchar(16) | Yes | Accession number linking it to the request. |
| StudyDate | date | Yes | Date in the image files. |
| StudyTime | nvarchar(16) | Yes | Time in the image files. |
| Description | nvarchar(200) | Yes | Longer description shown to users. |
| Modalities | nvarchar(60) | No | Modalities in the study, comma separated (e.g. "CR" or "CT,SR"). |
| BodyPart | nvarchar(64) | Yes | Part of the body. |
| ReferringPhysician | nvarchar(200) | Yes | Referrer in the image files. |
| Institution | nvarchar(200) | Yes | Where the images were taken. |
| FilePatientId | nvarchar(64) | Yes | Patient id in the image files. |
| FilePatientName | nvarchar(200) | Yes | Patient name in the image files. |
| FileBirthDate | date | Yes | Date of birth in the image files. |
| FileSex | nvarchar(16) | Yes | Sex in the image files. |
| Source | nvarchar(20) | No | Upload/Folder/Network/Demo. Values: Upload, Folder, Network, Demo. |
| ReceivedAt | datetimeoffset | No | When BrightPAS received it. |
| ReceivedBy | nvarchar(200) | No | User who received it. |
| FiledAt | datetimeoffset | Yes | When it was filed. |
| FiledBy | nvarchar(100) | Yes | User who filed it. |
| ImageCount | int | No | Number of images. |
| Bytes | bigint | No | Size in bytes. |
| Report | nvarchar(max) | Yes | Radiology report or clinician's note on the images (free text). |
| ReportAt | datetimeoffset | Yes | When the report was written. |
| ReportBy | nvarchar(100) | Yes | User who wrote the report. |
| DeletedAt | datetimeoffset | Yes | When it was deleted. |
| DeletedBy | nvarchar(100) | Yes | User who deleted it. |
| DeletedReason | nvarchar(500) | Yes | Why it was deleted. |

- Index: AccessionNumber
- Index: BookingId
- Index: PatientId, Status
- Index: Status
- Unique: StudyInstanceUid

**Rules and history.** One DICOM study. Id, StudyInstanceUid (unique), Status (Unmatched/Filed/Deleted), PatientId → patients.Patients, BookingId → theatre.Bookings, RequestId → Requests, MatchedBy (Accession/PatientIdAndBirthDate/Person), AccessionNumber, StudyDate, Description, Modalities, BodyPart, ReferringPhysician, Institution, FilePatientId/Name/BirthDate/Sex (as in the images), Source (Upload/Folder/Network/Demo), ReceivedAt/By, FiledAt/By, ImageCount, Bytes, Report, ReportAt/By, DeletedAt/By/Reason
