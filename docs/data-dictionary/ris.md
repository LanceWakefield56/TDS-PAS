# Schema `ris`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## ris.Exams

An examination radiology offers.

Patient information: **No link**. Class `RisExam` in [RadiologyModel.cs](../../src/Modules/BrightPAS.Modules.Radiology/RadiologyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Modality | nvarchar(4) | No link | X-ray, CT and so on. |
| BodyPart | nvarchar(64) | Yes | Part of the body. |
| Minutes | int | No link | Room time. |
| UsesContrast | bit | No link | True when contrast may be used. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

**Rules and history.** **ris.Exams:** Code (unique), Name, Modality, BodyPart, Minutes (room time), UsesContrast, IsActive.

## ris.Orders

A radiology order from request to report.

Patient information: **Yes**. Class `RisOrder` in [RadiologyModel.cs](../../src/Modules/BrightPAS.Modules.Radiology/RadiologyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Accession number (RA000001…). |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| ExamId | uniqueidentifier | No link | Link to ris.Exams. |
| Priority | nvarchar(20) | No link | Routine/Urgent/Stat. Values: Routine, Urgent, Stat. |
| Source | nvarchar(20) | No link | Inpatient/Outpatient/Emergency/Theatre/External. Values: Inpatient, Outpatient, Emergency, Theatre, External. |
| ClinicalQuestion | nvarchar(1000) | No link | Question for the radiologist. |
| Referrer | nvarchar(150) | Yes | Clinician who asked. |
| Status | nvarchar(20) | No link | Requested/Vetted/Booked/Arrived/Performed/Reported/Rejected/Cancelled. Values: Requested, Vetted, Booked, Arrived, Performed, Reported, Rejected, Cancelled. |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| VettedAt | datetimeoffset | Yes | When it was vetted. |
| VettedBy | nvarchar(100) | Yes | User who vetted it. |
| Protocol | nvarchar(500) | Yes | How the exam is to be done. |
| RejectReason | nvarchar(500) | Yes | Why it was refused. |
| RoomId | uniqueidentifier | Yes | Link to ris.Rooms. |
| BookedFor | datetimeoffset | Yes | Date and time booked. |
| Minutes | int | Yes | How many minutes. |
| ArrivedAt | datetimeoffset | Yes | When it was arrived. |
| PerformedAt | datetimeoffset | Yes | When it was performed. |
| PerformedBy | nvarchar(100) | Yes | User who performed it. |
| Dose | decimal(12,2) | Yes | Dose as written, with its unit. |
| DoseUnit | nvarchar(20) | Yes | Unit of the radiation dose. |
| ContrastGiven | bit | No link | True when contrast was given. |
| Pregnancy | nvarchar(20) | No link | NotNeeded/NotPregnant/PregnantAgreed. Values: NotNeeded, NotPregnant, PregnantAgreed. |
| PerformNote | nvarchar(500) | Yes | Note from the person who did the exam. |
| Findings | nvarchar(max) | Yes | Findings in the report. |
| Conclusion | nvarchar(2000) | Yes | Conclusion of the report. |
| Critical | bit | No link | True when the finding is urgent and must be phoned. |
| CriticalToldTo | nvarchar(150) | Yes | Who was told. |
| CriticalToldAt | datetimeoffset | Yes | When they were told. |
| ReportedAt | datetimeoffset | Yes | When it was reported. |
| ReportedBy | nvarchar(100) | Yes | User who reported it. |
| Addenda | nvarchar(max) | Yes | Time-stamped lines. |
| AddendumAt | datetimeoffset | Yes | When the addendum was added. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |
| ImagingAccession | nvarchar(20) | Yes | The imaging (PACS) request made for this order, when that module is licensed. |

- Index: BookedFor
- Index: ExamId
- Index: PatientId
- Index: RoomId
- Index: Status, RequestedAt
- Unique: Number

**Rules and history.** **ris.Orders:** Number (accession RA000001…, unique), PatientId, ExamId, Priority (Routine/Urgent/Stat), Source (Inpatient/Outpatient/Emergency/Theatre/External), ClinicalQuestion, Referrer, Status (Requested/Vetted/Booked/Arrived/Performed/Reported/Rejected/Cancelled), RequestedAt/By, VettedAt/By, Protocol, RejectReason, RoomId, BookedFor, Minutes, ArrivedAt, PerformedAt/By, Dose, DoseUnit, ContrastGiven, Pregnancy (NotNeeded/NotPregnant/PregnantAgreed), PerformNote, Findings, Conclusion, Critical, CriticalToldTo, CriticalToldAt, ReportedAt/By, Addenda (time-stamped lines), AddendumAt, CancelReason, ImagingAccession (PACS request made at booking).

## ris.Rooms

A radiology room.

Patient information: **No link**. Class `RisRoom` in [RadiologyModel.cs](../../src/Modules/BrightPAS.Modules.Radiology/RadiologyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Modality | nvarchar(4) | No link | DICOM code. |
| SiteId | uniqueidentifier | Yes | Optional. → core.Sites. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: SiteId
- Unique: Code

**Rules and history.** **ris.Rooms:** Code (unique), Name, Modality (DICOM code), SiteId (optional), IsActive.

## ris.Settings

Settings and next number for radiology (one row).

Patient information: **No link**. Class `RisSettings` in [RadiologyModel.cs](../../src/Modules/BrightPAS.Modules.Radiology/RadiologyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| NextNumber | int | No link | The next reference number to hand out. |
| RequireVetting | bit | No link | A radiologist vets each order before it can be booked. |
| RequirePregnancyCheck | bit | No link | Ask for a pregnancy check before ionising examinations for people of birth sex female aged 12–55. |
| RoutineReportHours | int | No link | Target hours to report routine exams. |
| UrgentReportHours | int | No link | Target hours to report urgent exams. |
| StatReportHours | int | No link | Target hours to report stat exams. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **ris.Settings** (one row): NextNumber, RequireVetting (default on), RequirePregnancyCheck (default on), RoutineReportHours (48), UrgentReportHours (4), StatReportHours (1), UpdatedAt/By.
