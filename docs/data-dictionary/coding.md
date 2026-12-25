# Schema `coding`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## coding.Advice

Coding advice library. IHACPA advice published for Thirteenth Edition (July 2025 on) does not apply in NZ until Health NZ reviews it; AppliesToNz records that review. Advice is linked to code prefixes and shown to the coder when one of them is used.

Patient information: **No link**. Class `CodingAdvice` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Reference | nvarchar(40) | No link | IHACPA reference (Q3725) or the ACS / convention it relates to. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| Source | nvarchar(20) | No link | IhacpaRule, IhacpaFaq, NzConvention, NmdsRequirement, Local. Values: IhacpaRule, IhacpaFaq, NzConvention, NmdsRequirement, Local. |
| Edition | nvarchar(60) | No link | Classification edition the advice applies to. |
| AppliesToNz | bit | No link | True when it applies in New Zealand. |
| ReviewedOn | date | Yes | Date it was reviewed. |
| CodePrefixes | nvarchar(400) | No link | Space-separated code prefixes the advice concerns (K635, 92509, S, U50-Y98 ranges as "U5 V W X Y"). |
| Summary | nvarchar(2000) | No link | Summary in TDS's own words; the published text stays with its publisher (link). |
| Link | nvarchar(400) | Yes | Web address of the advice. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

- Index: Reference

**Rules and history.** **coding.Advice**: Reference, Title, Source (IhacpaRule, IhacpaFaq, NzConvention, NmdsRequirement, Local), Edition, AppliesToNz, ReviewedOn, CodePrefixes, Summary, Link, IsActive, UpdatedAt/By.

## coding.Codes

One clinical code from the Health NZ clinical code table (ICD-10-AM diagnoses, external causes and morphology; ACHI procedures). Imported by an administrator from the file Health NZ supplies (the classification is licensed – BrightPAS does not ship it).

Patient information: **No link**. Class `ClinicalCode` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| System | nvarchar(2) | No link | Clinical coding system id, e.g. "16" = ICD-10-AM/ACHI Twelfth Edition. |
| Code | nvarchar(8) | No link | Code without the dot (K635, 32090-00 stored as 3209000). |
| Type | nvarchar(1) | No link | A diagnosis, B injury, E external cause, M morphology, O procedure (NMDS clinical code type). |
| Description | nvarchar(250) | No link | Longer description shown to users. |
| Sex | nvarchar(1) | Yes | "M" or "F" when the code is valid for one sex only. |
| AgeFromYears | int | Yes | Youngest age the code is valid for. |
| AgeToYears | int | Yes | Oldest age the code is valid for. |
| NeverAssign | bit | No link | ACS 0049 (Twelfth Edition): a code that must never be assigned. |
| NotPrincipal | bit | No link | Not acceptable as principal diagnosis (e.g. most Z codes in some contexts, external causes). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: Description
- Unique: System, Code, Type

**Rules and history.** **coding.Codes**: System (2, e.g. 16), Code (8, no punctuation), Type (A diagnosis, B injury, E external cause, M morphology, O procedure, V supplementary) – unique together; Description, Sex (M/F), AgeFromYears, AgeToYears, NeverAssign (ACS 0049), NotPrincipal, IsActive.

## coding.Episodes

One hospital event (an eMR episode) to be coded and reported.

Patient information: **Yes**. Class `CodedEpisode` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | Unique. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | No link | The theatre booking this belongs to (theatre.Bookings). |
| AdmissionDate | date | No link | Date of admission. |
| DischargeDate | date | No link | Date of discharge. |
| PurchaserCode | nvarchar(2) | No link | NMDS purchaser code (from the booking's payment type through the settings). |
| AdmissionSource | nvarchar(1) | No link | R routine, T transferred from another facility. |
| EventEndType | nvarchar(2) | No link | NMDS event end type (DR ended routinely, DA discharge to acute facility, DD died …). |
| Status | nvarchar(15) | No link | ToCode, InProgress, Coded, Submitted, Rejected, NotReportable. Values: ToCode, InProgress, Coded, Submitted, Rejected, NotReportable. |
| NotReportableReason | nvarchar(300) | Yes | Why the event is not reported by TDS (e.g. contracted event the District reports – NZ convention on ACS 0029). |
| CodedBy | nvarchar(100) | Yes | User who coded it. |
| CodedAt | datetimeoffset | Yes | When it was coded. |
| CoderNote | nvarchar(2000) | Yes | Note from the clinical coder. |
| SubmissionId | uniqueidentifier | Yes | The last NMDS file the event was sent in. |
| HealthNzError | nvarchar(1000) | Yes | Error reported back by Health NZ (entered from their error report) – the event goes in the next file once corrected. |
| Version | int | No link | Concurrency. |
| CreatedAt | datetimeoffset | No link | When the row was created. |

- Index: PatientId
- Index: Status, DischargeDate
- Index: SubmissionId
- Unique: EpisodeId

**Rules and history.** **coding.Episodes**: EpisodeId (unique), PatientId, BookingId, AdmissionDate, DischargeDate, PurchaserCode (2), AdmissionSource (R/T), EventEndType (2), Status (ToCode, InProgress, Coded, Submitted, Rejected, NotReportable), NotReportableReason, CodedBy/At, CoderNote, SubmissionId, HealthNzError, Version (concurrency), CreatedAt. **coding.Items**: CodedEpisodeId + Sequence (unique), DiagnosisType (A/B/O/E/M), Code, Description (≤ 50, free text), Date.

## coding.Items

A = principal diagnosis, B = other diagnosis, O = procedure, E = external cause (NMDS diagnosis type).

Patient information: **Yes**. Class `CodedItem` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| CodedEpisodeId | uniqueidentifier | No link | Link to coding.Episodes. |
| Sequence | int | No link | Unique. |
| DiagnosisType | nvarchar(1) | No link | A/B/O/E/M. |
| Code | nvarchar(8) | No link | Short code that identifies the row to users. |
| Description | nvarchar(50) | No link | Free text from the clinical record (NZ NMDS requirement: free text rather than the classification description). |
| Date | date | Yes | The date. |

- Unique: CodedEpisodeId, Sequence

**Rules and history.** **coding.Episodes**: EpisodeId (unique), PatientId, BookingId, AdmissionDate, DischargeDate, PurchaserCode (2), AdmissionSource (R/T), EventEndType (2), Status (ToCode, InProgress, Coded, Submitted, Rejected, NotReportable), NotReportableReason, CodedBy/At, CoderNote, SubmissionId, HealthNzError, Version (concurrency), CreatedAt. **coding.Items**: CodedEpisodeId + Sequence (unique), DiagnosisType (A/B/O/E/M), Code, Description (≤ 50, free text), Date.

## coding.NbrsBatches

A file sent to the National Booking Reporting System (NBRS).

Patient information: **No link**. Class `NbrsBatch` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Environment | nvarchar(4) | No link | CMPL (compliance testing) or PROD. |
| Number | int | No link | Unique. |
| FileName | nvarchar(20) | No link | Name of the file as it was given. |
| Records | int | No link | Number of records. |
| Content | varbinary(max) | No link | The file as sent. |
| Status | nvarchar(15) | No link | Where the record is in its life; see the values. Values: Created, Sent, Accepted, Errors, Replaced. |
| Accepted | int | No link | Number accepted. |
| Rejected | int | No link | Number rejected. |
| Warnings | int | No link | Number with warnings. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| AcknowledgedAt | datetimeoffset | Yes | When it was acknowledged. |

- Unique: Environment, Number

**Rules and history.** **coding.NbrsEntries**: FacilityCode + LocalId (unique), PatientId, WaitlistEntryId, BookingSource, ReferralDate, FirstAssessmentDate, CpacDate, CpacScore, CpacSystem, PurchaserCode, HealthSpecialty, ClinicalCode, ClinicalCodeType, DomicileCode, ProfessionalGroup, ResponsibilityCode, AssessorCode, AssessorGroup, StagedFlag, CreatedAt/By. **coding.NbrsEvents**: EntryId, Action (A/C/D/E), StatusCode, StatusDate, CertaintyDate, BookingMadeDate, BookedForDate, DeferredBy, ExitDate, ExitCategory, ContractAgency, TreatmentFacility, ClientSystemId, EventLocalId, BatchId, LineNumber, Result (Pending, Sent, Accepted, Rejected), Messages, CreatedAt/By. **coding.NbrsBatches**: Environment + Number (unique), FileName, Records, Content, Status, Accepted, Rejected, Warnings, CreatedAt/By, AcknowledgedAt.

## coding.NbrsEntries

A booking system entry reported to NBRS (publicly funded elective outsourced to TDS).

Patient information: **Yes**. Class `NbrsEntry` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| LocalId | nvarchar(14) | No link | Local booking system entry identifier (max 14), unique within the facility. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| WaitlistEntryId | uniqueidentifier | Yes | The waitlist entry reported. |
| FacilityCode | nvarchar(4) | No link | Health NZ facility code. |
| BookingSource | nvarchar(1) | No link | Booking source code (NBRS data dictionary, e.g. 2 public specialist, 4 primary care). |
| ReferralDate | date | Yes | Date the referral was received. |
| FirstAssessmentDate | date | Yes | Date of the first specialist assessment. |
| CpacDate | date | Yes | Date the priority score was given. |
| CpacScore | nvarchar(5) | Yes | Priority score (CPAC). |
| CpacSystem | nvarchar(4) | Yes | Which priority scoring tool was used. |
| PurchaserCode | nvarchar(2) | No link | Health NZ purchaser code. |
| HealthSpecialty | nvarchar(3) | No link | Health NZ specialty code. |
| ClinicalCode | nvarchar(8) | No link | Planned procedure code. |
| ClinicalCodeType | nvarchar(1) | No link | Classification the code belongs to. |
| DomicileCode | nvarchar(4) | Yes | Area where the patient lives (domicile code). |
| ProfessionalGroup | nvarchar(2) | Yes | Professional group of the responsible clinician. |
| ResponsibilityCode | nvarchar(10) | Yes | Registration number of the responsible clinician. |
| AssessorCode | nvarchar(10) | Yes | Registration number of the assessing clinician. |
| AssessorGroup | nvarchar(2) | Yes | Professional group of the assessing clinician. |
| StagedFlag | nvarchar(1) | Yes | 1 normal, 2 staged, 3 planned, 4 surveillance. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |

- Index: PatientId
- Index: WaitlistEntryId
- Unique: FacilityCode, LocalId

**Rules and history.** **coding.NbrsEntries**: FacilityCode + LocalId (unique), PatientId, WaitlistEntryId, BookingSource, ReferralDate, FirstAssessmentDate, CpacDate, CpacScore, CpacSystem, PurchaserCode, HealthSpecialty, ClinicalCode, ClinicalCodeType, DomicileCode, ProfessionalGroup, ResponsibilityCode, AssessorCode, AssessorGroup, StagedFlag, CreatedAt/By. **coding.NbrsEvents**: EntryId, Action (A/C/D/E), StatusCode, StatusDate, CertaintyDate, BookingMadeDate, BookedForDate, DeferredBy, ExitDate, ExitCategory, ContractAgency, TreatmentFacility, ClientSystemId, EventLocalId, BatchId, LineNumber, Result (Pending, Sent, Accepted, Rejected), Messages, CreatedAt/By. **coding.NbrsBatches**: Environment + Number (unique), FileName, Records, Content, Status, Accepted, Rejected, Warnings, CreatedAt/By, AcknowledgedAt.

## coding.NbrsEvents

One BE record: a status change (01 booked, 20 exited …) or a data change / delete / erase.

Patient information: **Yes**. Class `NbrsEvent` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EntryId | uniqueidentifier | No link | Link to coding.NbrsEntries. |
| Action | nvarchar(1) | No link | A add, C change, D delete, E erase. |
| StatusCode | nvarchar(2) | Yes | NBRS booking status code. |
| StatusDate | date | Yes | Date the status applies from. |
| CertaintyDate | date | Yes | Date the patient was given certainty of treatment. |
| BookingMadeDate | date | Yes | Date the booking was made. |
| BookedForDate | date | Yes | Date the patient is booked for. |
| DeferredBy | nvarchar(1) | Yes | User who deferred it. |
| ExitDate | date | Yes | Date the patient left the waitlist. |
| ExitCategory | nvarchar(2) | Yes | NBRS code for why the patient left. |
| ContractAgency | nvarchar(4) | Yes | Agency code holding the contract. |
| TreatmentFacility | nvarchar(4) | Yes | Facility code where treatment happens. |
| ClientSystemId | nvarchar(14) | Yes | Our id for the entry in the NBRS file. |
| EventLocalId | int | No link | Our id for the event in the NBRS file. |
| BatchId | uniqueidentifier | Yes | Link to coding.NbrsBatches. |
| LineNumber | int | Yes | Line in the file. |
| Result | nvarchar(10) | No link | Pending, Sent, Accepted, Rejected. Values: Pending, Sent, Accepted, Rejected. |
| Messages | nvarchar(2000) | Yes | Errors and warnings returned. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |

- Index: BatchId
- Index: EntryId
- Index: Result, CreatedAt

**Rules and history.** **coding.NbrsEntries**: FacilityCode + LocalId (unique), PatientId, WaitlistEntryId, BookingSource, ReferralDate, FirstAssessmentDate, CpacDate, CpacScore, CpacSystem, PurchaserCode, HealthSpecialty, ClinicalCode, ClinicalCodeType, DomicileCode, ProfessionalGroup, ResponsibilityCode, AssessorCode, AssessorGroup, StagedFlag, CreatedAt/By. **coding.NbrsEvents**: EntryId, Action (A/C/D/E), StatusCode, StatusDate, CertaintyDate, BookingMadeDate, BookedForDate, DeferredBy, ExitDate, ExitCategory, ContractAgency, TreatmentFacility, ClientSystemId, EventLocalId, BatchId, LineNumber, Result (Pending, Sent, Accepted, Rejected), Messages, CreatedAt/By. **coding.NbrsBatches**: Environment + Number (unique), FileName, Records, Content, Status, Accepted, Rejected, Warnings, CreatedAt/By, AcknowledgedAt.

## coding.ProcedureMaps

Surgeon-friendly term → codes (the theatre procedure list maps through its code).

Patient information: **No link**. Class `ProcedureMap` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Term | nvarchar(60) | No link | The theatre procedure list code (Organisation › Procedures), or a free term. |
| Label | nvarchar(150) | No link | Label shown on screen. |
| ProcedureCodes | nvarchar(200) | No link | Space-separated ACHI procedure codes (formatted, e.g. "32090-00 92515-99"). |
| DiagnosisCode | nvarchar(10) | Yes | Usual principal diagnosis code to offer (the coder confirms against the record). |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

- Unique: Term

**Rules and history.** **coding.ProcedureMaps**: Term (unique – theatre procedure code or name), Label, ProcedureCodes (formatted, space-separated), DiagnosisCode, UpdatedAt/By.

## coding.Registrations

Medical Council (or other board) registration for NBRS clinical responsibility and assessor codes.

Patient information: **No link**. Class `ClinicianRegistration` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **ClinicianId** (key) | uniqueidentifier | No link | The clinician (core.Clinicians). |
| ProfessionalGroup | nvarchar(2) | No link | NBRS professional group code: MC Medical Council of NZ, HB District. |
| RegistrationNumber | nvarchar(10) | No link | Registration number with the professional body. |

**Rules and history.** **coding.Registrations** (ClinicianId key): ProfessionalGroup (MC…), RegistrationNumber.

## coding.Settings

Clinical coding and national collection settings (one row).

Patient information: **No link**. Class `CodingSettings` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| CodingSystem | nvarchar(2) | No link | Clinical coding system id in use (16 = ICD-10-AM/ACHI/ACS Twelfth Edition, NZ from 1 July 2023). |
| EditionName | nvarchar(80) | No link | Classification edition in use. |
| HealthAgencyCode | nvarchar(4) | Yes | NMDS health agency code and health agency facility (HAF) code allocated by Health NZ. |
| FacilityCode | nvarchar(4) | Yes | Health NZ facility code. |
| FileAcronym | nvarchar(3) | Yes | Three-letter file acronym allocated by Health NZ (NMDS and NBRS). |
| PurchaserSelfFunded | nvarchar(2) | Yes | Purchaser code for self-funded patients. |
| PurchaserInsurer | nvarchar(2) | Yes | Purchaser code for insured patients. |
| PurchaserAcc | nvarchar(2) | Yes | Purchaser code for ACC. |
| PurchaserHealthNz | nvarchar(2) | Yes | Purchaser code for Health NZ contracts. |
| PurchaserNoCharge | nvarchar(2) | Yes | Purchaser code when there is no charge. |
| TdsReportsContractedEvents | bit | No link | NZ convention on ACS 0029: only one hospital reports a contracted event, preferably the public hospital – the contract says which. When false, Health NZ funded events are marked not reportable by TDS. |
| ReportWithinDays | int | No link | NMDS reporting requirement: events reported within 21 days of discharge. |
| NbrsAgencyCode | nvarchar(4) | Yes | NBRS agency code. |
| NbrsEnvironment | nvarchar(4) | No link | Test or live NBRS. |
| NextNbrsBatchCmpl | int | No link | Next batch number for the NBRS compliance (test) system. |
| NextNbrsBatchProd | int | No link | Next batch number for the live NBRS system. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |

**Rules and history.** **coding.Settings** (single row): CodingSystem, EditionName, HealthAgencyCode, FacilityCode, FileAcronym, purchaser code per payment type, TdsReportsContractedEvents, ReportWithinDays, NbrsAgencyCode, NbrsEnvironment, NextNbrsBatchCmpl/Prod, UpdatedAt/By.

## coding.SubmissionEvents

One coded episode included in an NMDS file.

Patient information: **Yes**. Class `NmdsSubmissionEvent` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **SubmissionId** (key) | uniqueidentifier | No link | Link to coding.Submissions. |
| **CodedEpisodeId** (key) | uniqueidentifier | No link | Link to coding.Episodes. |
| RecordId | nvarchar(14) | No link | Record id used in the file. |

- Index: CodedEpisodeId

**Rules and history.** **coding.Submissions** (NMDS files): FileName, PeriodTo, Records, Content (the CSV), Status (Created, Sent, Accepted, Errors), IsResubmission, CreatedBy/At, SentBy/At, Notes. **coding.SubmissionEvents**: SubmissionId + CodedEpisodeId, RecordId.

## coding.Submissions

An NMDS load file (AAA0YYMM.CSV) and its history.

Patient information: **No link**. Class `NmdsSubmission` in [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| FileName | nvarchar(20) | No link | Name of the file as it was given. |
| PeriodTo | date | No link | Last day covered. |
| Records | int | No link | Number of records. |
| Content | varbinary(max) | No link | The CSV. |
| Status | nvarchar(15) | No link | Created, Sent, Accepted, Errors. Values: Created, Sent, Accepted, Errors, Replaced. |
| IsResubmission | bit | No link | True when it corrects an earlier file. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| SentBy | nvarchar(100) | Yes | User who sent it. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |

- Index: CreatedAt

**Rules and history.** **coding.Submissions** (NMDS files): FileName, PeriodTo, Records, Content (the CSV), Status (Created, Sent, Accepted, Errors), IsResubmission, CreatedBy/At, SentBy/At, Notes. **coding.SubmissionEvents**: SubmissionId + CodedEpisodeId, RecordId.
