# Schema `quality`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## quality.Complaints

A complaint and how it was answered.

Patient information: **Yes**. Class `Complaint` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique. |
| ReceivedOn | date | No link | Date it was received. |
| ReceivedVia | nvarchar(40) | No link | How it was received. |
| Complainant | nvarchar(150) | No link | Person who complained. |
| Contact | nvarchar(200) | Yes | How to reach them. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| Summary | nvarchar(4000) | No link | What it is about. |
| Category | nvarchar(60) | No link | Group it is listed under. |
| Status | nvarchar(15) | No link | Received, Acknowledged, Investigating, Responded, Closed. Values: Received, Acknowledged, Investigating, Responded, Closed. |
| AcknowledgeBy | date | No link | Right 10(6): written acknowledgement within 5 working days. |
| AcknowledgedOn | date | Yes | Date it was acknowledged. |
| DecideBy | date | Yes | Right 10(7): decide within 10 working days of acknowledging (or tell the complainant more time is needed, and why). |
| ExtensionNotifiedOn | date | Yes | Date they were told more time is needed. |
| ExtensionReason | nvarchar(500) | Yes | Why more time is needed. |
| RespondedOn | date | Yes | Date it was responded. |
| Outcome | nvarchar(15) | Yes | Upheld, PartlyUpheld, NotUpheld, Withdrawn. Values: Upheld, PartlyUpheld, NotUpheld, Withdrawn. |
| Response | nvarchar(4000) | Yes | The answer given. |
| HdcReferral | bit | No link | True when it went to the Health and Disability Commissioner. |
| AdvocacyInvolved | bit | No link | True when an advocate is helping. |
| IncidentId | uniqueidentifier | Yes | Link to quality.Incidents. |
| Owner | nvarchar(100) | No link | Person responsible. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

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
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ReceivedOn | date | No link | Date it was received. |
| From | nvarchar(150) | No link | Start of the period, or the value before the change. |
| StaffNamed | nvarchar(300) | Yes | Staff they mentioned. |
| Text | nvarchar(2000) | No link | The wording. |
| SharedAt | datetimeoffset | Yes | When it was shared. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: ReceivedOn

**Rules and history.** **quality.Compliments**: ReceivedOn, From, StaffNamed, Text, SharedAt, CreatedBy.

## quality.CorrectiveActions

An action to put a problem right.

Patient information: **No link**. Class `CorrectiveAction` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique. |
| Source | nvarchar(15) | No link | Incident, Complaint, InternalAudit, DaaAudit, Risk, Feedback, Other. Values: Incident, Complaint, InternalAudit, DaaAudit, Risk, Feedback, Other. |
| SourceId | uniqueidentifier | Yes | The incident, complaint or risk it came from (when from one of those). |
| SourceRef | nvarchar(40) | Yes | Number of the incident, complaint, audit or risk it came from. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| Detail | nvarchar(4000) | Yes | More detail. |
| Owner | nvarchar(100) | No link | Person responsible. |
| DueOn | date | No link | Date it is due. |
| Status | nvarchar(10) | No link | Open, Done, Verified. Values: Open, Done, Verified. |
| Evidence | nvarchar(4000) | Yes | Proof that it was done. |
| DoneAt | datetimeoffset | Yes | When it was done. |
| DoneBy | nvarchar(100) | Yes | User who done it. |
| VerifiedAt | datetimeoffset | Yes | Closure sign-off by a second person (not the one who did it). |
| VerifiedBy | nvarchar(100) | Yes | User who verified it. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: Source, SourceId
- Index: Status, DueOn
- Unique: Number

**Rules and history.** **quality.CorrectiveActions**: Number (unique), Source (Incident, Complaint, InternalAudit, DaaAudit, Risk, Feedback, Other), SourceId, SourceRef, Title, Detail, Owner, DueOn, Status (Open, Done, Verified), Evidence, DoneAt/By, VerifiedAt/By (must differ from DoneBy), CreatedAt/By.

## quality.Disclosures

Open disclosure: who was told, when, by whom, how, and the follow-up.

Patient information: **Yes**. Class `Disclosure` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| IncidentId | uniqueidentifier | No link | Link to quality.Incidents. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |
| PersonTold | nvarchar(150) | No link | Who was told. |
| Method | nvarchar(60) | No link | How they were told. |
| Notes | nvarchar(2000) | Yes | Free-text notes. |

- Index: IncidentId, At

**Rules and history.** **quality.Disclosures** (IncidentId): At, By, PersonTold, Method, Notes. **quality.Notifications** (IncidentId, Agency – unique together): NotifiedAt/By, Reference. Agency: Hqsc, AccTreatmentInjury, Medsafe, Hdc, HealthNz, WorkSafe, PrivacyCommissioner, Coroner.

## quality.Incidents

An incident or near miss, its investigation and result.

Patient information: **Yes**. Class `Incident` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | INC-yyyy-nnnn. |
| ReportedAt | datetimeoffset | No link | When it was reported. |
| ReportedBy | nvarchar(100) | Yes | Null when reported anonymously – the reporter is not stored anywhere (the audit records "anonymous"). |
| OccurredAt | datetimeoffset | No link | When it was occurred. |
| Location | nvarchar(100) | No link | Place, as text. |
| Category | nvarchar(30) | No link | Fall, Medication, ClinicalCare, SurgicalProcedural, Anaesthetic, Infection, EquipmentDevice, InformationPrivacy, Staff…. Values: Fall, Medication, ClinicalCare, SurgicalProcedural, Anaesthetic, Infection, EquipmentDevice, InformationPrivacy, StaffInjury, Security, PressureInjury, Other. |
| Description | nvarchar(4000) | No link | Longer description shown to users. |
| ImmediateAction | nvarchar(2000) | Yes | What was done straight away. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| EquipmentId | uniqueidentifier | Yes | Link to assets.Equipment. |
| StaffInvolved | nvarchar(300) | Yes | Staff involved. |
| Harm | nvarchar(12) | No link | Harm as the reporter saw it; confirmed at triage. Values: None, Minor, Moderate, Severe, Death. |
| Sac | int | Yes | HQSC Severity Assessment Code 1 (most severe) – 4, set at triage. |
| AlwaysReport | bit | No link | On the HQSC "Always Report and Review" list. |
| Status | nvarchar(15) | No link | Reported, Triaged, Investigating, Actions, Closed. Values: Reported, Triaged, Investigating, Actions, Closed. |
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
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| IndicatorId | uniqueidentifier | No link | Link to quality.Indicators. |
| Month | date | No link | First day of the month. |
| NumeratorValue | decimal(12,2) | No link | Top number. |
| DenominatorValue | decimal(12,2) | Yes | Bottom number. |
| EnteredBy | nvarchar(100) | No link | User who entered it. |
| EnteredAt | datetimeoffset | No link | When it was entered. |

- Unique: IndicatorId, Month

**Rules and history.** **quality.Indicators**: Code (unique), Name, Definition, Numerator, Denominator, Calculator (built-in code or null = manual), Scale (100 = %, 1000 = per 1,000), Direction, Target, AlertAt, Owner, Source, IsActive, Sort. **quality.IndicatorValues**: IndicatorId, Month (unique together), NumeratorValue, DenominatorValue, EnteredBy/At.

## quality.Indicators

A quality indicator: definition, target and where its numbers come from (a built-in calculation or monthly manual entry).

Patient information: **No link**. Class `Indicator` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Definition | nvarchar(2000) | No link | What it measures. |
| Numerator | nvarchar(500) | No link | What the top number counts. |
| Denominator | nvarchar(500) | No link | What the bottom number counts. |
| Calculator | nvarchar(30) | Yes | Key of the built-in calculation (see IndicatorCalculators), or null for monthly manual entry. |
| Scale | int | No link | Rate shown per this many (100 = %, 1000 = per 1,000 episodes; 1 = a count). |
| Direction | nvarchar(15) | No link | Whether higher or lower is better. Values: LowerIsBetter, HigherIsBetter. |
| Target | decimal(9,2) | Yes | Value to reach. |
| AlertAt | decimal(9,2) | Yes | Amber band: between the target and this value; beyond it is red. |
| Owner | nvarchar(100) | No link | Person responsible. |
| Source | nvarchar(200) | Yes | Where it came from. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| Sort | int | No link | Position in lists, lowest first. |

- Unique: Code

**Rules and history.** **quality.Indicators**: Code (unique), Name, Definition, Numerator, Denominator, Calculator (built-in code or null = manual), Scale (100 = %, 1000 = per 1,000), Direction, Target, AlertAt, Owner, Source, IsActive, Sort. **quality.IndicatorValues**: IndicatorId, Month (unique together), NumeratorValue, DenominatorValue, EnteredBy/At.

## quality.Notifications

An external notification the incident needs (or has had).

Patient information: **Yes**. Class `Notification` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| IncidentId | uniqueidentifier | No link | Link to quality.Incidents. |
| Agency | nvarchar(25) | No link | Unique together. Values: Hqsc, AccTreatmentInjury, Medsafe, Hdc, HealthNz, WorkSafe, PrivacyCommissioner, Coroner. |
| NotifiedAt | datetimeoffset | Yes | When it was notified. |
| NotifiedBy | nvarchar(100) | Yes | User who notified it. |
| Reference | nvarchar(100) | Yes | Reference given by the other party. |

- Unique: IncidentId, Agency

**Rules and history.** **quality.Disclosures** (IncidentId): At, By, PersonTold, Method, Notes. **quality.Notifications** (IncidentId, Agency – unique together): NotifiedAt/By, Reference. Agency: Hqsc, AccTreatmentInjury, Medsafe, Hdc, HealthNz, WorkSafe, PrivacyCommissioner, Coroner.

## quality.Policies

A policy or procedure document in the register.

Patient information: **No link**. Class `PolicyDocument` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(30) | No link | Unique. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| Version | nvarchar(20) | No link | Version number, starting at 1. |
| Owner | nvarchar(100) | No link | Person responsible. |
| Link | nvarchar(500) | Yes | Where the document lives (e.g. TDS SharePoint) – BrightPAS keeps the register, not the file. |
| ReviewBy | date | No link | Date it must be reviewed by. |
| RequiresAcknowledgement | bit | No link | Staff must read and acknowledge the current version (training evidence). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Index: ReviewBy
- Unique: Code

**Rules and history.** **quality.Policies**: Code (unique), Title, Version, Owner, Link, ReviewBy, RequiresAcknowledgement, IsActive, UpdatedAt/By. **quality.PolicyAcknowledgements**: DocumentId, Version, UserName (unique together), At.

## quality.PolicyAcknowledgements

A staff member's confirmation that they read a version of a policy.

Patient information: **No link**. Class `PolicyAcknowledgement` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| DocumentId | uniqueidentifier | No link | Link to quality.Policies. |
| Version | nvarchar(20) | No link | Version number, starting at 1. |
| UserName | nvarchar(100) | No link | Unique together. |
| At | datetimeoffset | No link | When it happened. |

- Unique: DocumentId, Version, UserName

**Rules and history.** **quality.Policies**: Code (unique), Title, Version, Owner, Link, ReviewBy, RequiresAcknowledgement, IsActive, UpdatedAt/By. **quality.PolicyAcknowledgements**: DocumentId, Version, UserName (unique together), At.

## quality.Risks

A risk on the risk register.

Patient information: **No link**. Class `Risk` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique. |
| IsHazard | bit | No link | Hazard register entry (Health and Safety at Work Act 2015) rather than an organisational risk. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| Category | nvarchar(25) | No link | Group it is listed under. Values: Clinical, Operational, Financial, InformationTechnology, People, Compliance, HealthAndSafety. |
| Description | nvarchar(4000) | No link | Longer description shown to users. |
| Owner | nvarchar(100) | No link | Person responsible. |
| Likelihood | int | No link | 1 rare – 5 almost certain. |
| Consequence | int | No link | 1 minimal – 5 catastrophic. |
| Controls | nvarchar(4000) | Yes | What is in place to reduce it. |
| ResidualLikelihood | int | Yes | Likelihood with the controls in place. |
| ResidualConsequence | int | Yes | Consequence with the controls in place. |
| Location | nvarchar(100) | Yes | Place, as text. |
| EquipmentId | uniqueidentifier | Yes | Link to assets.Equipment. |
| ReviewBy | date | No link | Date it must be reviewed by. |
| Status | nvarchar(12) | No link | Open, Monitoring, Closed. Values: Open, Monitoring, Closed. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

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
| **Key** (key) | nvarchar(20) | No link | Name of the setting. |
| Next | int | No link | The next reference number to hand out. |

**Rules and history.** **quality.Settings** (single row): EscalateTo, ExtraNonWorkingDays, UpdatedAt/By. **quality.Sequences**: Key, Next.

## quality.Settings

Settings and next numbers for quality (one row).

Patient information: **No link**. Class `QualitySettings` in [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| EscalateTo | nvarchar(300) | No link | Who is alerted about SAC 1–2 and Always Report and Review events (names or roles; shown on the incident). |
| ExtraNonWorkingDays | nvarchar(1000) | Yes | Extra non-working days for complaint timeframes (e.g. Nelson Anniversary, TDS closure days), ISO dates separated by commas. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** **quality.Settings** (single row): EscalateTo, ExtraNonWorkingDays, UpdatedAt/By. **quality.Sequences**: Key, Next.
