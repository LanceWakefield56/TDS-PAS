# Schema `patients`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## patients.Alerts

An alert or allergy shown on the patient's banner.

Patient information: **Yes**. Class `PatientAlert` in [PatientModel.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key |
| PatientId | uniqueidentifier | No | FK → Patients → patients.Patients. |
| Type | nvarchar(20) | No | Allergy, Infection, Clinical, Safety, Administrative Values: Allergy, Infection, Clinical, Safety, Administrative. |
| Severity | nvarchar(20) | No | Information, Warning, Critical Values: Information, Warning, Critical. |
| Description | nvarchar(500) | No | Alert text |
| IsActive | bit | No | Current alert |
| RecordedBy | nvarchar(100) | No | User who recorded this. |
| RecordedAt | datetimeoffset | No | When this was recorded in BrightPAS. |

- Index: PatientId

## patients.Corrections

A requested change to a patient's identity (name, date of birth, sex, NHI). Applied only after a second person approves.

Patient information: **Yes**. Class `IdentityCorrection` in [PatientRecords.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientRecords.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| NewFamilyName | nvarchar(100) | Yes | Corrected family name. |
| NewGivenNames | nvarchar(150) | Yes | Corrected given names. |
| NewDateOfBirth | date | Yes | Corrected date of birth. |
| NewSex | nvarchar(15) | Yes | Corrected sex. Values: Unknown, Female, Male, Indeterminate. |
| NewNhi | nvarchar(7) | Yes | Corrected NHI number. |
| ClearNhi | bit | No | True when the NHI number is to be removed. |
| Before | nvarchar(400) | No | Summary of the values before the change (for the audit trail and the approver). |
| Reason | nvarchar(500) | No | Reason given by the user. |
| Evidence | nvarchar(200) | Yes | Evidence seen, e.g. "Passport", "Driver licence", "NHI service". |
| Status | nvarchar(15) | No | Pending/Approved/Rejected/Cancelled. Values: Pending, Approved, Rejected, Cancelled. |
| RequestedAt | datetimeoffset | No | When it was requested. |
| RequestedBy | nvarchar(100) | No | User who requested it. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |
| DecisionNote | nvarchar(300) | Yes | Note written with the decision. |

- Index: PatientId
- Index: Status, PatientId

**Rules and history.** Requested identity change: PatientId, New* fields, ClearNhi, Before (summary), Reason, Evidence, Status (Pending/Approved/Rejected/Cancelled), RequestedAt/By, DecidedAt/By, DecisionNote. **R**

## patients.DocumentTexts

Searchable text of a document (text layer or OCR), encrypted like the document itself.

Patient information: **Yes**. Class `DocumentText` in [PatientRecords.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientRecords.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **DocumentId** (key) | uniqueidentifier | No | PK and FK → patients.Documents (cascade) |
| Status | nvarchar(10) | No | Pending, Done, NoText, Failed (indexed) Values: Pending, Done, NoText, Failed. |
| Method | nvarchar(10) | Yes | "text" (PDF text layer) or "ocr" (Tesseract). |
| Content | varbinary(max) | Yes | Extracted text, **encrypted** (Data Protection) |
| CharCount | int | No | Number of characters of text. |
| Attempts | int | No | How many times it has been tried. |
| Message | nvarchar(300) | Yes | Last problem |
| ProcessedAt | datetimeoffset | Yes | When last read |

- Index: Status

**Rules and history.** (0.11.0).

## patients.Documents

A document filed on a patient's record, stored encrypted.

Patient information: **Yes**. Class `PatientDocument` in [PatientRecords.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientRecords.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| Category | nvarchar(20) | No | Group it is listed under. Values: Referral, Consent, Clinical, Correspondence, Identity, Insurance, Results, Imaging, Other. |
| Title | nvarchar(150) | No | Title shown on screen. |
| FileName | nvarchar(130) | No | Name of the file as it was given. |
| ContentType | nvarchar(40) | No | File type, for example application/pdf. |
| SizeBytes | bigint | No | Size in bytes. |
| Sha256 | nvarchar(64) | No | SHA-256 of the original (unencrypted) file, hex – proves the file has not changed. |
| Content | varbinary(max) | No | Encrypted file contents (see IDocumentCipher). |
| Source | nvarchar(10) | No | Where it came from. Values: Upload, Scan, Portal. |
| UploadedAt | datetimeoffset | No | When it was uploaded. |
| UploadedBy | nvarchar(100) | No | User who uploaded it. |
| IsDeleted | bit | No | True when removed from view; the row is kept. |
| DeletedReason | nvarchar(300) | Yes | Why it was removed. |
| DeletedBy | nvarchar(100) | Yes | User who deleted it. |
| DeletedAt | datetimeoffset | Yes | When it was deleted. |

- Index: BookingId
- Index: PatientId, IsDeleted

## patients.Merges

Merging a duplicate record into the surviving record. Everything recorded against the duplicate moves to the survivor.

Patient information: **Yes**. Class `PatientMerge` in [PatientRecords.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientRecords.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| SurvivorId | uniqueidentifier | No | Link to patients.Patients. |
| DuplicateId | uniqueidentifier | No | Link to patients.Patients. |
| DuplicateSummary | nvarchar(400) | No | Details of the duplicate record at the time of the merge. |
| Reason | nvarchar(500) | No | Reason given by the user. |
| Status | nvarchar(15) | No | Where the record is in its life; see the values. Values: Pending, Approved, Rejected, Cancelled. |
| RequestedAt | datetimeoffset | No | When it was requested. |
| RequestedBy | nvarchar(100) | No | User who requested it. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |
| DecisionNote | nvarchar(300) | Yes | Note written with the decision. |
| CompletedAt | datetimeoffset | Yes | Set when every module has moved its records (merges are re-runnable until then). |
| Result | nvarchar(1000) | Yes | What moved. |

- Index: DuplicateId
- Index: Status
- Index: SurvivorId

**Rules and history.** SurvivorId, DuplicateId, DuplicateSummary, Reason, Status, RequestedAt/By, DecidedAt/By, DecisionNote, CompletedAt, Result (what moved). **R**

## patients.MrnCounter

Single-row counter for MRN allocation.

Patient information: **No link**. Class `MrnCounter` in [PatientModel.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| NextValue | bigint | No | The next hospital number. |

**Rules and history.** (single row).

## patients.PatientEthnicities

Up to six ethnicities per patient, HISO 10001 level-4 (5-digit) codes, in the order given.

Patient information: **Yes**. Class `PatientEthnicity` in [PatientModel.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **PatientId** (key) | uniqueidentifier | No | FK → Patients (part of key) → patients.Patients. |
| **Order** (key) | int | No | 1–6, order given by the patient (part of key) |
| Code | nvarchar(5) | No | HISO 10001:2017 level-4 ethnicity code |

## patients.Patients

A registered patient. Identity fields follow HISO 10046; ethnicity follows HISO 10001.

Patient information: **Yes**. Class `Patient` in [PatientModel.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key |
| Mrn | nvarchar(20) | No | TDS medical record number, e.g. TDS0000123. |
| Nhi | nchar(7) | Yes | National Health Index number (validated, upper case). Optional until confirmed with the NHI service. |
| NationalId | nvarchar(20) | Yes | 0.45.0: the national health number outside New Zealand (Medicare/IHI, NHS number, MBI), stored without spaces. |
| Language | nvarchar(16) | Yes | 0.46.0: preferred language (e.g. es-MX); patient documents print in it when switched on. |
| FamilyName | nvarchar(100) | No | Family name. |
| GivenNames | nvarchar(150) | No | Given names. |
| PreferredName | nvarchar(100) | Yes | Name the patient likes to be called. |
| FamilyNameSearch | nvarchar(100) | No | Upper-case, macron-free search keys so "Māori" and "Maori" match. |
| GivenNamesSearch | nvarchar(150) | No | Given names without accents, for searching. |
| DateOfBirth | date | No | Date of birth |
| Sex | nvarchar(15) | No | Unknown, Female, Male, Indeterminate Values: Unknown, Female, Male, Indeterminate. |
| Gender | nvarchar(50) | Yes | Gender as stated by the patient (free text/code until the HISO gender code set is configured). |
| MobilePhone | nvarchar(30) | Yes | Mobile phone number. |
| HomePhone | nvarchar(30) | Yes | Home phone number. |
| Email | nvarchar(200) | Yes | Email address. |
| AddressLine1 | nvarchar(200) | Yes | First line of the address. |
| AddressLine2 | nvarchar(200) | Yes | Second line of the address. |
| Suburb | nvarchar(100) | Yes | Suburb. |
| City | nvarchar(100) | Yes | City or town. |
| Postcode | nvarchar(10) | Yes | Postcode. |
| GpPracticeHpiFacilityId | nvarchar(20) | Yes | HPI facility id of the enrolled GP practice. |
| IsTestPatient | bit | No | True for test NHIs (Z…) – excluded from reporting |
| MergedIntoId | uniqueidentifier | Yes | Set when this record was merged into another (the survivor); merged records are hidden from search. → patients.Patients. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |

- Index: DateOfBirth
- Index: FamilyNameSearch, GivenNamesSearch, DateOfBirth
- Index: GpPracticeHpiFacilityId
- Index: MergedIntoId
- Unique: Mrn
- Unique: NationalId (only rows where [NationalId] IS NOT NULL)
- Unique: Nhi (only rows where [Nhi] IS NOT NULL)

**Rules and history.** Planned: NHI, contact and address columns encrypted with SQL Server Always Encrypted (spec 5).

(new column).

## patients.PrintLocations

Builds ZPL for Zebra wristband and label printers and sends it to the printer (raw TCP 9100).

Patient information: **No link**. Class `PrintLocation` in [PatientRecords.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientRecords.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Code | nvarchar(20) | No | Short code that identifies the row to users. |
| Name | nvarchar(80) | No | Name shown on screen. |
| IpRanges | nvarchar(500) | No | Comma-separated IPv4/IPv6 ranges in CIDR form (e.g. 10.1.20.0/24), or single addresses. Empty = chosen by hand only. |
| WristbandPrinterId | uniqueidentifier | Yes | Printer for wristbands. |
| LabelPrinterId | uniqueidentifier | Yes | Printer for labels. |
| DocumentPrinter | nvarchar(200) | Yes | Windows/Citrix printer name for documents (shown to staff; the browser prints documents). |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Unique: Code

## patients.Printers

A label or wristband printer.

Patient information: **No link**. Class `LabelPrinter` in [PatientRecords.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientRecords.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Name | nvarchar(80) | No | Name shown on screen. |
| Kind | nvarchar(15) | No | Wristband/Label. Values: Wristband, Label. |
| Language | nvarchar(10) | No | Zpl/Dymo. Values: Zpl, Dymo. |
| MediaCode | nvarchar(20) | Yes | DYMO label stock (e.g. 99012); null for Zebra. |
| Host | nvarchar(100) | No | Printer IP address or host name on the TDS network (Zebra raw printing, port 9100). Empty for DYMO. |
| Port | int | No | Network port. |
| Dpi | int | No | Dots per inch. |
| WidthMm | int | No | Label width in mm. |
| LengthMm | int | No | Label length in mm. |
| IsDefault | bit | No | True when used unless another is chosen. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |

- Unique: Name

**Rules and history.** Name, Kind (Wristband/Label), Host, Port, Dpi, WidthMm, LengthMm, IsDefault, IsActive. **P**

**patients.Printers**: + Language (Zpl/Dymo), MediaCode (DYMO stock). P

## patients.Transfers

A patient transferred to another hospital.

Patient information: **Yes**. Class `TransferRecord` in [PatientRecords.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientRecords.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| ReceivingFacility | nvarchar(150) | No | Hospital the patient went to. |
| Reason | nvarchar(500) | No | Reason given by the user. |
| Situation | nvarchar(1000) | Yes | SBAR handover. |
| Background | nvarchar(2000) | Yes | ISBAR: background. |
| Assessment | nvarchar(2000) | Yes | ISBAR: assessment. |
| Recommendation | nvarchar(1000) | Yes | ISBAR: recommendation. |
| Escort | nvarchar(150) | Yes | Who went with the patient. |
| TransportMode | nvarchar(50) | Yes | Ambulance, private car and so on. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |

- Index: BookingId
- Index: PatientId

**Rules and history.** PatientId, BookingId, ReceivingFacility, Reason, Situation, Background, Assessment, Recommendation, Escort, TransportMode, CreatedAt/By. **R**
