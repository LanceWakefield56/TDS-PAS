# Schema `quality`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## quality.Complaints

A complaint and how it was answered.

Patient information: **Yes**. Class `Complaint` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | Unique. |
| ReceivedOn | date | No | Date it was received. |
| ReceivedVia | nvarchar(40) | No | How it was received. |
| Complainant | nvarchar(150) | No | Person who complained. |
| Contact | nvarchar(200) | Yes | How to reach them. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| Summary | nvarchar(4000) | No | What it is about. |
| Category | nvarchar(60) | No | Group it is listed under. |
| Status | nvarchar(15) | No | Received, Acknowledged, Investigating, Responded, Closed. Values: Received, Acknowledged, Investigating, Responded, Closed. |
| AcknowledgeBy | date | No | Right 10(6): written acknowledgement within 5 working days. |
| AcknowledgedOn | date | Yes | Date it was acknowledged. |
| DecideBy | date | Yes | Right 10(7): decide within 10 working days of acknowledging (or tell the complainant more time is needed, and why). |
| ExtensionNotifiedOn | date | Yes | Date they were told more time is needed. |
| ExtensionReason | nvarchar(500) | Yes | Why more time is needed. |
| RespondedOn | date | Yes | Date it was responded. |
| Outcome | nvarchar(15) | Yes | Upheld, PartlyUpheld, NotUpheld, Withdrawn. Values: Upheld, PartlyUpheld, NotUpheld, Withdrawn. |
| Response | nvarchar(4000) | Yes | The answer given. |
| HdcReferral | bit | No | True when it went to the Health and Disability Commissioner. |
| AdvocacyInvolved | bit | No | True when an advocate is helping. |
| IncidentId | uniqueidentifier | Yes | Link to quality.Incidents. |
| Owner | nvarchar(100) | No | Person responsible. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |

- Index: IncidentId
- Index: PatientId
- Index: ReceivedOn
- Index: Status, AcknowledgeBy
- Unique: Number

**Rules and history.** **quality.Complaints**: Number (unique), ReceivedOn, ReceivedVia, Complainant, Contact, PatientId, Summary, Category, Status (Received, Acknowledged, Investigating, Responded, Closed), AcknowledgeBy, AcknowledgedOn, DecideBy, ExtensionNotifiedOn, ExtensionReason, RespondedOn, Outcome (Upheld, PartlyUpheld, NotUpheld, Withdrawn), Response, HdcReferral, AdvocacyInvolved, IncidentId, Owner, CreatedAt/By.

## quality.Compliments

A compliment from a patient or family.

Patient information: **No link**. Class `Compliment` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ReceivedOn | date | No | Date it was received. |
| From | nvarchar(150) | No | Start of the period, or the value before the change. |
| StaffNamed | nvarchar(300) | Yes | Staff they mentioned. |
| Text | nvarchar(2000) | No | The wording. |
| SharedAt | datetimeoffset | Yes | When it was shared. |
| CreatedBy | nvarchar(100) | No | User who created the row. |

- Index: ReceivedOn

**Rules and history.** **quality.Compliments**: ReceivedOn, From, StaffNamed, Text, SharedAt, CreatedBy.

## quality.CorrectiveActions

An action to put a problem right.

Patient information: **No link**. Class `CorrectiveAction` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | Unique. |
| Source | nvarchar(15) | No | Incident, Complaint, InternalAudit, DaaAudit, Risk, Feedback, Other. Values: Incident, Complaint, InternalAudit, DaaAudit, Risk, Feedback, Other. |
| SourceId | uniqueidentifier | Yes | The incident, complaint or risk it came from (when from one of those). |
| SourceRef | nvarchar(40) | Yes | Number of the incident, complaint, audit or risk it came from. |
| Title | nvarchar(200) | No | Title shown on screen. |
| Detail | nvarchar(4000) | Yes | More detail. |
| Owner | nvarchar(100) | No | Person responsible. |
| DueOn | date | No | Date it is due. |
| Status | nvarchar(10) | No | Open, Done, Verified. Values: Open, Done, Verified. |
| Evidence | nvarchar(4000) | Yes | Proof that it was done. |
| DoneAt | datetimeoffset | Yes | When it was done. |
| DoneBy | nvarchar(100) | Yes | User who done it. |
| VerifiedAt | datetimeoffset | Yes | Closure sign-off by a second person (not the one who did it). |
| VerifiedBy | nvarchar(100) | Yes | User who verified it. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |

- Index: Source, SourceId
- Index: Status, DueOn
- Unique: Number

**Rules and history.** **quality.CorrectiveActions**: Number (unique), Source (Incident, Complaint, InternalAudit, DaaAudit, Risk, Feedback, Other), SourceId, SourceRef, Title, Detail, Owner, DueOn, Status (Open, Done, Verified), Evidence, DoneAt/By, VerifiedAt/By (must differ from DoneBy), CreatedAt/By.

## quality.Disclosures

Open disclosure: who was told, when, by whom, how, and the follow-up.

Patient information: **Yes**. Class `Disclosure` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| IncidentId | uniqueidentifier | No | Link to quality.Incidents. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |
| PersonTold | nvarchar(150) | No | Who was told. |
| Method | nvarchar(60) | No | How they were told. |
| Notes | nvarchar(2000) | Yes | Free-text notes. |

- Index: IncidentId, At

**Rules and history.** **quality.Disclosures** (IncidentId): At, By, PersonTold, Method, Notes. **quality.Notifications** (IncidentId, Agency – unique together): NotifiedAt/By, Reference. Agency: Hqsc, AccTreatmentInjury, Medsafe, Hdc, HealthNz, WorkSafe, PrivacyCommissioner, Coroner.

## quality.Incidents

An incident or near miss, its investigation and result.

Patient information: **Yes**. Class `Incident` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | INC-yyyy-nnnn. |
| ReportedAt | datetimeoffset | No | When it was reported. |
| ReportedBy | nvarchar(100) | Yes | Null when reported anonymously – the reporter is not stored anywhere (the audit records "anonymous"). |
| OccurredAt | datetimeoffset | No | When it was occurred. |
| Location | nvarchar(100) | No | Place, as text. |
| Category | nvarchar(30) | No | Fall, Medication, ClinicalCare, SurgicalProcedural, Anaesthetic, Infection, EquipmentDevice, InformationPrivacy, Staff…. Values: Fall, Medication, ClinicalCare, SurgicalProcedural, Anaesthetic, Infection, EquipmentDevice, InformationPrivacy, StaffInjury, Security, PressureInjury, Other. |
| Description | nvarchar(4000) | No | Longer description shown to users. |
| ImmediateAction | nvarchar(2000) | Yes | What was done straight away. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| EquipmentId | uniqueidentifier | Yes | Link to assets.Equipment. |
| StaffInvolved | nvarchar(300) | Yes | Staff involved. |
| Harm | nvarchar(12) | No | Harm as the reporter saw it; confirmed at triage. Values: None, Minor, Moderate, Severe, Death. |
| Sac | int | Yes | HQSC Severity Assessment Code 1 (most severe) – 4, set at triage. |
| AlwaysReport | bit | No | On the HQSC "Always Report and Review" list. |
| Status | nvarchar(15) | No | Reported, Triaged, Investigating, Actions, Closed. Values: Reported, Triaged, Investigating, Actions, Closed. |
| Investigator | nvarchar(100) | Yes | Person investigating. |
| TriagedBy | nvarchar(100) | Yes | User who triaged it. |
| TriagedAt | datetimeoffset | Yes | When it was triaged. |
| EscalatedAt | datetimeoffset | Yes | Set when SAC 1–2 or Always Report and Review – the GM and Clinical Governance were alerted. |
| Findings | nvarchar(max) | Yes | What the investigation found. |
| ContributingFactors | nvarchar(4000) | Yes | What contributed. |
| LearningSummary | nvarchar(4000) | Yes | Shared with staff – no names or identifying details. |
| ClosedBy | nvarchar(100) | Yes | User who closed it. |
| ClosedAt | datetimeoffset | Yes | When it was closed. |

- Index: BookingId
- Index: EquipmentId
- Index: OccurredAt
- Index: PatientId
- Index: Status, ReportedAt
- Unique: Number

**Rules and history.** **quality.Incidents**: Number (unique, INC-yyyy-nnnn), ReportedAt/By, OccurredAt, Location, Category (Fall, Medication, ClinicalCare, SurgicalProcedural, Anaesthetic, Infection, EquipmentDevice, InformationPrivacy, Staff…), Description, ImmediateAction, PatientId, BookingId, EquipmentId, StaffInvolved, Harm (None–Death), Sac (1–4, null until triaged), AlwaysReport, Status (Reported, Triaged, Investigating, Actions, Closed), Investigator, TriagedBy/At, EscalatedAt, Findings, ContributingFactors, LearningSummary, ClosedBy/At.

## quality.IndicatorValues

Monthly figures for a manually entered indicator (e.g. patient satisfaction from an external survey).

Patient information: **No link**. Class `IndicatorValue` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| IndicatorId | uniqueidentifier | No | Link to quality.Indicators. |
| Month | date | No | First day of the month. |
| NumeratorValue | decimal(12,2) | No | Top number. |
| DenominatorValue | decimal(12,2) | Yes | Bottom number. |
| EnteredBy | nvarchar(100) | No | User who entered it. |
| EnteredAt | datetimeoffset | No | When it was entered. |

- Unique: IndicatorId, Month

**Rules and history.** **quality.Indicators**: Code (unique), Name, Definition, Numerator, Denominator, Calculator (built-in code or null = manual), Scale (100 = %, 1000 = per 1,000), Direction, Target, AlertAt, Owner, Source, IsActive, Sort. **quality.IndicatorValues**: IndicatorId, Month (unique together), NumeratorValue, DenominatorValue, EnteredBy/At.

## quality.Indicators

A quality indicator: definition, target and where its numbers come from (a built-in calculation or monthly manual entry).

Patient information: **No link**. Class `Indicator` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Code | nvarchar(20) | No | Unique. |
| Name | nvarchar(150) | No | Name shown on screen. |
| Definition | nvarchar(2000) | No | What it measures. |
| Numerator | nvarchar(500) | No | What the top number counts. |
| Denominator | nvarchar(500) | No | What the bottom number counts. |
| Calculator | nvarchar(30) | Yes | Key of the built-in calculation (see IndicatorCalculators), or null for monthly manual entry. |
| Scale | int | No | Rate shown per this many (100 = %, 1000 = per 1,000 episodes; 1 = a count). |
| Direction | nvarchar(15) | No | Whether higher or lower is better. Values: LowerIsBetter, HigherIsBetter. |
| Target | decimal(9,2) | Yes | Value to reach. |
| AlertAt | decimal(9,2) | Yes | Amber band: between the target and this value; beyond it is red. |
| Owner | nvarchar(100) | No | Person responsible. |
| Source | nvarchar(200) | Yes | Where it came from. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |
| Sort | int | No | Position in lists, lowest first. |

- Unique: Code

**Rules and history.** **quality.Indicators**: Code (unique), Name, Definition, Numerator, Denominator, Calculator (built-in code or null = manual), Scale (100 = %, 1000 = per 1,000), Direction, Target, AlertAt, Owner, Source, IsActive, Sort. **quality.IndicatorValues**: IndicatorId, Month (unique together), NumeratorValue, DenominatorValue, EnteredBy/At.

## quality.Notifications

An external notification the incident needs (or has had).

Patient information: **Yes**. Class `Notification` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| IncidentId | uniqueidentifier | No | Link to quality.Incidents. |
| Agency | nvarchar(25) | No | Unique together. Values: Hqsc, AccTreatmentInjury, Medsafe, Hdc, HealthNz, WorkSafe, PrivacyCommissioner, Coroner. |
| NotifiedAt | datetimeoffset | Yes | When it was notified. |
| NotifiedBy | nvarchar(100) | Yes | User who notified it. |
| Reference | nvarchar(100) | Yes | Reference given by the other party. |

- Unique: IncidentId, Agency

**Rules and history.** **quality.Disclosures** (IncidentId): At, By, PersonTold, Method, Notes. **quality.Notifications** (IncidentId, Agency – unique together): NotifiedAt/By, Reference. Agency: Hqsc, AccTreatmentInjury, Medsafe, Hdc, HealthNz, WorkSafe, PrivacyCommissioner, Coroner.

## quality.Policies

A policy or procedure document in the register. The file itself is in PolicyVersion (0.92.0), or stays elsewhere and is linked.

Patient information: **No link**. Class `PolicyDocument` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Code | nvarchar(30) | No | Unique. |
| Title | nvarchar(200) | No | Title shown on screen. |
| Version | nvarchar(20) | No | Version number, starting at 1. |
| Owner | nvarchar(100) | No | Person responsible. |
| Kind | nvarchar(20) | No | What sort of document it is. Values: Policy, Procedure, Guideline, WorkInstruction, Form, Manual, Plan, Other. |
| Area | nvarchar(100) | Yes | Part of the hospital or subject it belongs to, e.g. "Infection prevention" (free text, used to filter the list). |
| ReviewMonths | int | No | Months between reviews; the next review date is worked out from this when a version is approved or reviewed. |
| ManagersOnly | bit | No | True when only quality managers, governance and approvers may see it (e.g. an audit report). Hidden from every staff list and from search. |
| CurrentVersionId | uniqueidentifier | Yes | The approved PolicyVersion staff read; null when the document is only a link. Also the concurrency check, so two people can't approve at once. |
| Link | nvarchar(500) | Yes | Where the document lives when it is not uploaded (e.g. SharePoint). |
| ReviewBy | date | No | Date it must be reviewed by. |
| RequiresAcknowledgement | bit | No | Staff must read and acknowledge the current version (training evidence). |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Index: ReviewBy
- Unique: Code

**Rules and history.** **quality.Policies**: Code (unique), Title, Version, Owner, Link, ReviewBy, RequiresAcknowledgement, IsActive, UpdatedAt/By; 0.92.0: Kind, Area, ReviewMonths, ManagersOnly, CurrentVersionId (null = the document is only a link; checked on save so two approvals can't both win). **quality.PolicyVersions** (0.92.0): DocumentId, Version, Status (Waiting, Current, Superseded, Returned, Withdrawn), the encrypted file and its encrypted search text, who uploaded and decided; rows are never deleted. **quality.PolicyReviews** (0.92.0): one row per review. **quality.PolicyAcknowledgements**: DocumentId, Version, UserName (unique together), At.

## quality.PolicyAcknowledgements

A staff member's confirmation that they read a version of a policy.

Patient information: **No link**. Class `PolicyAcknowledgement` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| DocumentId | uniqueidentifier | No | Link to quality.Policies. |
| Version | nvarchar(20) | No | Version number, starting at 1. |
| UserName | nvarchar(100) | No | Unique together. |
| At | datetimeoffset | No | When it happened. |

- Unique: DocumentId, Version, UserName

**Rules and history.** **quality.Policies**: Code (unique), Title, Version, Owner, Link, ReviewBy, RequiresAcknowledgement, IsActive, UpdatedAt/By; 0.92.0: Kind, Area, ReviewMonths, ManagersOnly, CurrentVersionId (null = the document is only a link; checked on save so two approvals can't both win). **quality.PolicyVersions** (0.92.0): DocumentId, Version, Status (Waiting, Current, Superseded, Returned, Withdrawn), the encrypted file and its encrypted search text, who uploaded and decided; rows are never deleted. **quality.PolicyReviews** (0.92.0): one row per review. **quality.PolicyAcknowledgements**: DocumentId, Version, UserName (unique together), At.

## quality.PolicyReviews

A review that found the current version still right, or in need of a new version.

Patient information: **No link**. Class `PolicyReview` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| DocumentId | uniqueidentifier | No | Link to quality.Policies. |
| Version | nvarchar(20) | No | Version that was reviewed. |
| On | date | No | NZ date of the review. |
| By | nvarchar(100) | No | User who did it. |
| NeedsChange | bit | No | True when it needs a new version; the review date then stays as it is until one is approved. |
| Note | nvarchar(1000) | Yes | Free-text note. |
| NextReviewBy | date | No | Next review date set by this review. |

- Index: DocumentId, On

**Rules and history.** **quality.Policies**: Code (unique), Title, Version, Owner, Link, ReviewBy, RequiresAcknowledgement, IsActive, UpdatedAt/By; 0.92.0: Kind, Area, ReviewMonths, ManagersOnly, CurrentVersionId (null = the document is only a link; checked on save so two approvals can't both win). **quality.PolicyVersions** (0.92.0): DocumentId, Version, Status (Waiting, Current, Superseded, Returned, Withdrawn), the encrypted file and its encrypted search text, who uploaded and decided; rows are never deleted. **quality.PolicyReviews** (0.92.0): one row per review. **quality.PolicyAcknowledgements**: DocumentId, Version, UserName (unique together), At.

## quality.PolicyVersions

One uploaded file of a policy document. Rows are never deleted, so an auditor can see every version and who approved it.

Patient information: **No link**. Class `PolicyVersion` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| DocumentId | uniqueidentifier | No | Link to quality.Policies. |
| Version | nvarchar(20) | No | Version label, e.g. "2.1"; unique within the document except for returned and withdrawn files. |
| Status | nvarchar(12) | No | Waiting, Current, Superseded, Returned, Withdrawn. Values: Waiting, Current, Superseded, Returned, Withdrawn. |
| FileName | nvarchar(150) | No | Name of the file as it was given. |
| ContentType | nvarchar(100) | No | File type found from the contents, not from the name. |
| SizeBytes | bigint | No | Size in bytes. |
| Sha256 | nvarchar(64) | No | SHA-256 of the original file, hex. Checked each time the file is opened. |
| Content | varbinary(max) | No | Encrypted file contents (IDocumentCipher). |
| SearchText | varbinary(max) | Yes | Encrypted words of the file, for searching. |
| TextStatus | nvarchar(10) | No | Whether the words have been read from the file. Values: Pending, Done, NoText, Failed. |
| TextAttempts | int | No | Times the background worker tried to read the words (stops at 3). |
| ChangeNote | nvarchar(1000) | Yes | What changed since the last version. |
| UploadedAt | datetimeoffset | No | When it was uploaded. |
| UploadedBy | nvarchar(100) | No | User who uploaded it. |
| ApprovedBy | nvarchar(100) | Yes | Who approved it: a BrightPAS user, or the name typed in when it was approved before BrightPAS. |
| ApprovedOn | date | Yes | NZ date it was approved. |
| ApprovedBefore | bit | No | True when it was already approved before it was brought into BrightPAS (no second person checked it here). |
| DecidedBy | nvarchar(100) | Yes | User who approved, returned or withdrew it here. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| DecisionNote | nvarchar(1000) | Yes | Approval comment, or why it was returned. |

- Index: DocumentId, Status
- Index: TextStatus

**Rules and history.** **quality.Policies**: Code (unique), Title, Version, Owner, Link, ReviewBy, RequiresAcknowledgement, IsActive, UpdatedAt/By; 0.92.0: Kind, Area, ReviewMonths, ManagersOnly, CurrentVersionId (null = the document is only a link; checked on save so two approvals can't both win). **quality.PolicyVersions** (0.92.0): DocumentId, Version, Status (Waiting, Current, Superseded, Returned, Withdrawn), the encrypted file and its encrypted search text, who uploaded and decided; rows are never deleted. **quality.PolicyReviews** (0.92.0): one row per review. **quality.PolicyAcknowledgements**: DocumentId, Version, UserName (unique together), At.

## quality.Risks

A risk on the risk register.

Patient information: **No link**. Class `Risk` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | Unique. |
| IsHazard | bit | No | Hazard register entry (Health and Safety at Work Act 2015) rather than an organisational risk. |
| Title | nvarchar(200) | No | Title shown on screen. |
| Category | nvarchar(25) | No | Group it is listed under. Values: Clinical, Operational, Financial, InformationTechnology, People, Compliance, HealthAndSafety. |
| Description | nvarchar(4000) | No | Longer description shown to users. |
| Owner | nvarchar(100) | No | Person responsible. |
| Likelihood | int | No | 1 rare – 5 almost certain. |
| Consequence | int | No | 1 minimal – 5 catastrophic. |
| Controls | nvarchar(4000) | Yes | What is in place to reduce it. |
| ResidualLikelihood | int | Yes | Likelihood with the controls in place. |
| ResidualConsequence | int | Yes | Consequence with the controls in place. |
| Location | nvarchar(100) | Yes | Place, as text. |
| EquipmentId | uniqueidentifier | Yes | Link to assets.Equipment. |
| ReviewBy | date | No | Date it must be reviewed by. |
| Status | nvarchar(12) | No | Open, Monitoring, Closed. Values: Open, Monitoring, Closed. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Index: EquipmentId
- Index: IsHazard, Status
- Index: ReviewBy
- Unique: Number

**Rules and history.** **quality.Risks**: Number (unique), IsHazard, Title, Category, Description, Owner, Likelihood, Consequence (1–5), Controls, ResidualLikelihood, ResidualConsequence, Location, EquipmentId, ReviewBy, Status (Open, Monitoring, Closed), UpdatedAt/By.

## quality.Sequences

Running numbers per register and year (INC-2026-0001 …).

Patient information: **No link**. Class `Sequence` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(20) | No | Name of the setting. |
| Next | int | No | The next reference number to hand out. |

**Rules and history.** **quality.Settings** (single row): EscalateTo, ExtraNonWorkingDays, UpdatedAt/By. **quality.Sequences**: Key, Next.

## quality.Settings

Settings and next numbers for quality (one row).

Patient information: **No link**. Class `QualitySettings` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| EscalateTo | nvarchar(300) | No | Who is alerted about SAC 1–2 and Always Report and Review events (names or roles; shown on the incident). |
| ExtraNonWorkingDays | nvarchar(1000) | Yes | Extra non-working days for complaint timeframes (e.g. Nelson Anniversary, TDS closure days), ISO dates separated by commas. |
| PolicyReminderDays | int | No | Days before a policy's review date that it shows as due (0.92.0). |
| PolicyReminderEmail | nvarchar(200) | Yes | Email address that gets the weekly list of policies due for review or waiting for approval; empty = no email. |
| PolicyReminderSentOn | date | Yes | NZ date the last list was emailed. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

**Rules and history.** **quality.Settings** (single row): EscalateTo, ExtraNonWorkingDays, UpdatedAt/By. **quality.Sequences**: Key, Next.
