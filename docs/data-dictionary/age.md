# Schema `age`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## age.AssessmentResults

One result as the licensed system reported it: a scale and its score, or an area flagged for the care plan.

Patient information: **Yes**. Class `AssessmentResult` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| AssessmentId | uniqueidentifier | No | Link to age.Assessments. |
| Name | nvarchar(120) | No | Name shown on screen. |
| Score | nvarchar(40) | Yes | Score exactly as the licensed system reported it. |
| Flagged | bit | No | The licensed system flagged this area, so the care plan should cover it. |

- Index: AssessmentId

**Rules and history.** AssessmentId, Name, Score, Flagged – as reported by the licensed system

## age.Assessments

One interRAI assessment of a resident: date, assessor and the results reported by the licensed system. No interRAI questions or scoring are stored.

Patient information: **Yes**. Class `Assessment` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ResidentId | uniqueidentifier | No | Link to age.Residents. |
| Kind | nvarchar(30) | No | Instrument name only. Values: LongTermCare, HomeCare, ContactAssessment, CommunityHealth, PalliativeCare. |
| Reason | nvarchar(30) | No | Reason given by the user. Values: Admission, Routine, ChangeInCondition, Leaving, BeforeAdmission. |
| AssessedOn | date | No | Date it was assessed. |
| Assessor | nvarchar(200) | No | Person who did the assessment. |
| Reference | nvarchar(60) | Yes | The assessment's own reference in the licensed interRAI system. |
| Summary | nvarchar(2000) | Yes | Short summary written by the assessor. |
| Imported | bit | No | True when it came from a file, false when typed. |
| RecordedAt | datetimeoffset | No | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No | User who recorded this. |

- Index: ResidentId, AssessedOn

**Rules and history.** ResidentId, Kind – instrument name only, Reason, AssessedOn, Assessor, Reference in the licensed system, Summary, Imported

## age.CarePlanItems

One need in a resident's care plan with its goal and the support to give.

Patient information: **Yes**. Class `CarePlanItem` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PlanId | uniqueidentifier | No | Link to age.CarePlans. |
| Order | int | No | Position in the list, lowest first. |
| Need | nvarchar(500) | No | What the resident needs. |
| Goal | nvarchar(500) | No | What the plan aims for. |
| Support | nvarchar(2000) | No | What staff do to help. |
| FromResult | nvarchar(120) | Yes | The flagged assessment result this answers, if any. |

- Index: PlanId

**Rules and history.** PlanId, Order, Need, Goal, Support, FromResult

## age.CarePlans

A version of a resident's care plan. A new version replaces the signed one; signed versions are never edited.

Patient information: **Yes**. Class `CarePlan` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ResidentId | uniqueidentifier | No | Link to age.Residents. |
| Kind | nvarchar(30) | No | Which kind it is; see the values. Values: Initial, LongTerm. |
| Version | int | No | Version number, starting at 1. |
| Status | nvarchar(30) | No | Where the record is in its life; see the values. Values: Draft, Active, Replaced. |
| AssessmentId | uniqueidentifier | Yes | The assessment the plan is based on. |
| AboutMe | nvarchar(2000) | Yes | What matters to the resident, in their words. |
| FamilyInvolved | nvarchar(500) | Yes | Family or whānau who took part. |
| SignedOn | date | Yes | Date it was signed. |
| SignedBy | nvarchar(200) | Yes | User who signed it. |
| ReviewDue | date | Yes | Date the next review is due. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No | User who last changed the row. |

- Unique: ResidentId, Version

**Rules and history.** ResidentId, Version, Kind Initial/LongTerm, Status Draft/Active/Replaced, AssessmentId, AboutMe, FamilyInvolved, SignedOn/By, ReviewDue

## age.Counter

The next reference number of the Aged care module (one row).

Patient information: **No link**. Class `AgeCounter` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Next | int | No | The next reference number to hand out. |

## age.LevelChanges

A resident's move from one level of care to another.

Patient information: **Yes**. Class `LevelChange` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ResidentId | uniqueidentifier | No | Link to age.Residents. |
| From | nvarchar(30) | No | Start of the period, or the value before the change. Values: RestHome, Hospital, Dementia, Psychogeriatric, ShortStay. |
| To | nvarchar(30) | No | End of the period, or the value after the change. Values: RestHome, Hospital, Dementia, Psychogeriatric, ShortStay. |
| On | date | No | The date it happened. |
| NascReference | nvarchar(60) | Yes | Reference from the needs assessment service (NASC). |
| Reason | nvarchar(500) | No | Reason given by the user. |
| RecordedAt | datetimeoffset | No | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No | User who recorded this. |

- Index: ResidentId

**Rules and history.** ResidentId, From, To, On, NascReference, Reason

## age.PlanReviews

A review of a care plan and when the next is due.

Patient information: **Yes**. Class `PlanReview` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PlanId | uniqueidentifier | No | Link to age.CarePlans. |
| On | date | No | The date it happened. |
| Outcome | nvarchar(2000) | No | What the result was. |
| FamilyInvolved | nvarchar(500) | Yes | Family or whānau who took part. |
| NextDue | date | No | Next date it is due. |
| RecordedAt | datetimeoffset | No | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No | User who recorded this. |

- Index: PlanId

**Rules and history.** PlanId, On, Outcome, FamilyInvolved, NextDue

## age.Residents

A person living in aged residential care, with the level of care and who pays.

Patient information: **Yes**. Class `Resident` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | Reference number shown to users. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Room | nvarchar(40) | Yes | Room name or number. |
| Level | nvarchar(30) | No | Level of care; see the values. Values: RestHome, Hospital, Dementia, Psychogeriatric, ShortStay. |
| Funding | nvarchar(30) | No | Who pays; see the values. Values: Subsidised, Private, Acc, YoungerDisabled, Respite, Other. |
| NascReference | nvarchar(60) | Yes | Reference from the needs assessment service (NASC). |
| AdmittedOn | date | No | Date it was admitted. |
| AgreementSignedOn | date | Yes | Date the admission agreement was signed. |
| Doctor | nvarchar(200) | Yes | Usual doctor. |
| Attorney | nvarchar(200) | Yes | Enduring power of attorney or welfare guardian, and whether it is in force. |
| AttorneyActive | bit | No | True when the enduring power of attorney is in force. |
| Status | nvarchar(30) | No | Where the record is in its life; see the values. Values: Current, Left. |
| LeftOn | date | Yes | Date the patient left. |
| LeftReason | nvarchar(30) | Yes | Why the resident left. Values: Home, OtherFacility, PublicHospital, Died, Other. |
| ChangeOn | date | Yes | A significant change in condition, waiting for a new assessment. |
| ChangeNote | nvarchar(500) | Yes | A change in condition waiting for an assessment. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No | User who last changed the row. |

- Index: PatientId
- Index: Status
- Unique: Number

**Rules and history.** Number AC00001, PatientId, Room, Level RestHome/Hospital/Dementia/Psychogeriatric/ShortStay, Funding, NascReference, AdmittedOn, AgreementSignedOn, Doctor, Attorney, AttorneyActive, Status Current/Left, LeftOn, LeftReason, ChangeOn, ChangeNote – a change in condition waiting for an assessment

## age.Settings

One setting of the Aged care module: a name and its value.

Patient information: **No link**. Class `AgeSetting` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(60) | No | Name of the setting. |
| Value | nvarchar(500) | No | The value. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(200) | Yes | User who last changed the row. |

**Rules and history.** firstDays, routineMonths, changeDays, planDays, planReviewMonths, preAdmissionMonths, warnDays
