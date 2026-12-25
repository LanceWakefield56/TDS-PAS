# Schema `age`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## age.AssessmentResults

One result as the licensed system reported it: a scale and its score, or an area flagged for the care plan.

Patient information: **Yes**. Class `AssessmentResult` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| AssessmentId | uniqueidentifier | No link | Link to age.Assessments. |
| Name | nvarchar(120) | No link | Name shown on screen. |
| Score | nvarchar(40) | Yes | Score exactly as the licensed system reported it. |
| Flagged | bit | No link | The licensed system flagged this area, so the care plan should cover it. |

- Index: AssessmentId

**Rules and history.** AssessmentId, Name, Score, Flagged – as reported by the licensed system

## age.Assessments

One interRAI assessment, done in the licensed system. Never add questions or answers here: see ADR 0108.

Patient information: **Yes**. Class `Assessment` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ResidentId | uniqueidentifier | No link | Link to age.Residents. |
| Kind | nvarchar(30) | No link | Instrument name only. Values: LongTermCare, HomeCare, ContactAssessment, CommunityHealth, PalliativeCare. |
| Reason | nvarchar(30) | No link | Reason given by the user. Values: Admission, Routine, ChangeInCondition, Leaving, BeforeAdmission. |
| AssessedOn | date | No link | Date it was assessed. |
| Assessor | nvarchar(200) | No link | Person who did the assessment. |
| Reference | nvarchar(60) | Yes | The assessment's own reference in the licensed interRAI system. |
| Summary | nvarchar(2000) | Yes | Short summary written by the assessor. |
| Imported | bit | No link | True when it came from a file, false when typed. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No link | User who recorded this. |

- Index: ResidentId, AssessedOn

**Rules and history.** ResidentId, Kind – instrument name only, Reason, AssessedOn, Assessor, Reference in the licensed system, Summary, Imported

## age.CarePlanItems

One line of a care plan: the need, the goal and the support to give.

Patient information: **Yes**. Class `CarePlanItem` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PlanId | uniqueidentifier | No link | Link to age.CarePlans. |
| Order | int | No link | Position in the list, lowest first. |
| Need | nvarchar(500) | No link | What the resident needs. |
| Goal | nvarchar(500) | No link | What the plan aims for. |
| Support | nvarchar(2000) | No link | What staff do to help. |
| FromResult | nvarchar(120) | Yes | The flagged assessment result this answers, if any. |

- Index: PlanId

**Rules and history.** PlanId, Order, Need, Goal, Support, FromResult

## age.CarePlans

One version of a care plan. Version counts up for each resident.

Patient information: **Yes**. Class `CarePlan` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ResidentId | uniqueidentifier | No link | Link to age.Residents. |
| Kind | nvarchar(30) | No link | Which kind it is; see the values. Values: Initial, LongTerm. |
| Version | int | No link | Version number, starting at 1. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Draft, Active, Replaced. |
| AssessmentId | uniqueidentifier | Yes | The assessment the plan is based on. |
| AboutMe | nvarchar(2000) | Yes | What matters to the resident, in their words. |
| FamilyInvolved | nvarchar(500) | Yes | Family or whānau who took part. |
| SignedOn | date | Yes | Date it was signed. |
| SignedBy | nvarchar(200) | Yes | User who signed it. |
| ReviewDue | date | Yes | Date the next review is due. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No link | User who last changed the row. |

- Unique: ResidentId, Version

**Rules and history.** ResidentId, Version, Kind Initial/LongTerm, Status Draft/Active/Replaced, AssessmentId, AboutMe, FamilyInvolved, SignedOn/By, ReviewDue

## age.Counter

Single row with the next resident number (AC00001). It is changed in the same save as the new resident.

Patient information: **No link**. Class `AgeCounter` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |

## age.LevelChanges

History of the level of care. The current level is on the resident.

Patient information: **Yes**. Class `LevelChange` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ResidentId | uniqueidentifier | No link | Link to age.Residents. |
| From | nvarchar(30) | No link | Start of the period, or the value before the change. Values: RestHome, Hospital, Dementia, Psychogeriatric, ShortStay. |
| To | nvarchar(30) | No link | End of the period, or the value after the change. Values: RestHome, Hospital, Dementia, Psychogeriatric, ShortStay. |
| On | date | No link | The date it happened. |
| NascReference | nvarchar(60) | Yes | Reference from the needs assessment service (NASC). |
| Reason | nvarchar(500) | No link | Reason given by the user. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No link | User who recorded this. |

- Index: ResidentId

**Rules and history.** ResidentId, From, To, On, NascReference, Reason

## age.PlanReviews

A review of the plan in use. NextDue is copied to CarePlan.ReviewDue when it is later.

Patient information: **Yes**. Class `PlanReview` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PlanId | uniqueidentifier | No link | Link to age.CarePlans. |
| On | date | No link | The date it happened. |
| Outcome | nvarchar(2000) | No link | What the result was. |
| FamilyInvolved | nvarchar(500) | Yes | Family or whānau who took part. |
| NextDue | date | No link | Next date it is due. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No link | User who recorded this. |

- Index: PlanId

**Rules and history.** PlanId, On, Outcome, FamilyInvolved, NextDue

## age.Residents

One stay in the aged care home. The person is the patient in the Patients module (PatientId, checked by the service; there is no database foreign key).

Patient information: **Yes**. Class `Resident` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Reference number shown to users. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Room | nvarchar(40) | Yes | Room name or number. |
| Level | nvarchar(30) | No link | Level of care; see the values. Values: RestHome, Hospital, Dementia, Psychogeriatric, ShortStay. |
| Funding | nvarchar(30) | No link | Who pays; see the values. Values: Subsidised, Private, Acc, YoungerDisabled, Respite, Other. |
| NascReference | nvarchar(60) | Yes | Reference from the needs assessment service (NASC). |
| AdmittedOn | date | No link | Date it was admitted. |
| AgreementSignedOn | date | Yes | Date the admission agreement was signed. |
| Doctor | nvarchar(200) | Yes | Usual doctor. |
| Attorney | nvarchar(200) | Yes | Enduring power of attorney or welfare guardian, and whether it is in force. |
| AttorneyActive | bit | No link | True when the enduring power of attorney is in force. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Current, Left. |
| LeftOn | date | Yes | Date the patient left. |
| LeftReason | nvarchar(30) | Yes | Why the resident left. Values: Home, OtherFacility, PublicHospital, Died, Other. |
| ChangeOn | date | Yes | A significant change in condition, waiting for a new assessment. |
| ChangeNote | nvarchar(500) | Yes | A change in condition waiting for an assessment. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No link | User who last changed the row. |

- Index: PatientId
- Index: Status
- Unique: Number

**Rules and history.** Number AC00001, PatientId, Room, Level RestHome/Hospital/Dementia/Psychogeriatric/ShortStay, Funding, NascReference, AdmittedOn, AgreementSignedOn, Doctor, Attorney, AttorneyActive, Status Current/Left, LeftOn, LeftReason, ChangeOn, ChangeNote – a change in condition waiting for an assessment

## age.Settings

Periods as key and value. Keys and defaults are in AgedCareService.SettingsAsync; a missing key means the default.

Patient information: **No link**. Class `AgeSetting` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(60) | No link | Name of the setting. |
| Value | nvarchar(500) | No link | The value. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | Yes | User who last changed the row. |

**Rules and history.** firstDays, routineMonths, changeDays, planDays, planReviewMonths, preAdmissionMonths, warnDays
