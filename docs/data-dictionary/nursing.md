# Schema `nursing`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## nursing.CareInterventions

One contact (intervention): who, what, how long, consumables used, or why it could not be done. A group session has no single patient.

Patient information: **Yes**. Class `CareIntervention` in [CareTeamModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/CareTeamModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ServiceId | uniqueidentifier | No link | Link to nursing.CareServices. |
| ReferralId | uniqueidentifier | Yes | Link to nursing.CareReferrals. |
| PatientId | uniqueidentifier | Yes | Blank for a group. → patients.Patients. |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| SiteId | uniqueidentifier | Yes | The hospital or site (core.Sites). |
| Date | date | No link | The date. |
| Activity | nvarchar(80) | No link | What was done. |
| Minutes | int | No link | How many minutes. |
| GroupSize | int | No link | Patients seen together. |
| Completed | bit | No link | True when it was done. |
| NotDoneReason | nvarchar(200) | Yes | Why it was not done. |
| Consumables | nvarchar(300) | Yes | Items used. |
| ConsumablesCost | decimal(10,2) | Yes | Cost of the items used. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| Clinician | nvarchar(100) | No link | Clinician name. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |

- Index: BookingId
- Index: Date
- Index: PatientId
- Index: ReferralId
- Index: ServiceId, Date
- Index: SiteId

**Rules and history.** Contacts (interventions). Id, ServiceId, ReferralId → CareReferrals, PatientId (blank for a group), BookingId, SiteId → core.Sites, Date, Activity, Minutes, GroupSize, Completed, NotDoneReason, Consumables, ConsumablesCost, Notes, Clinician, RecordedAt

## nursing.CareReferrals

A patient referred to a service (optionally for one episode). Waiting → being seen → closed (or declined with a reason).

Patient information: **Yes**. Class `CareReferral` in [CareTeamModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/CareTeamModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ServiceId | uniqueidentifier | No link | Link to nursing.CareServices. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| Priority | nvarchar(20) | No link | Routine/Soon/Urgent. Values: Routine, Soon, Urgent. |
| Reason | nvarchar(1000) | No link | Reason given by the user. |
| ReferredAt | datetimeoffset | No link | When it was referred. |
| ReferredBy | nvarchar(100) | No link | User who referred it. |
| Status | nvarchar(20) | No link | Waiting/Seeing/Closed/Declined. Values: Waiting, Seeing, Closed, Declined. |
| AssignedTo | nvarchar(100) | Yes | Staff member it is assigned to. |
| ClosedAt | datetimeoffset | Yes | When it was closed. |
| ClosedBy | nvarchar(100) | Yes | User who closed it. |
| Outcome | nvarchar(500) | Yes | What the result was. |

- Index: BookingId
- Index: PatientId
- Index: ServiceId, Status

**Rules and history.** Referrals to a service. Id, ServiceId → CareServices, PatientId → patients.Patients, BookingId → theatre.Bookings, Priority (Routine/Soon/Urgent), Reason, ReferredAt/By, Status (Waiting/Seeing/Closed/Declined), AssignedTo, ClosedAt/By, Outcome

## nursing.CareServices

A service patients are referred to: physiotherapy, occupational therapy, dietitian, social work (allied health); stoma, wound care, pain, diabetes, infection prevention (specialist nurses). SiteId blank = every campus.

Patient information: **No link**. Class `CareService` in [CareTeamModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/CareTeamModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(80) | No link | Unique. |
| Discipline | nvarchar(20) | No link | AlliedHealth/SpecialistNurse. Values: AlliedHealth, SpecialistNurse. |
| Activities | nvarchar(500) | Yes | Kinds of contact recorded, comma separated (e.g. "Assessment,Treatment,Education,Review,Group session"). |
| SiteId | uniqueidentifier | Yes | The hospital or site (core.Sites). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: SiteId
- Unique: Name

**Rules and history.** Allied health and specialist nurse services. Id, Name (unique), Discipline (AlliedHealth/SpecialistNurse), Activities, SiteId → core.Sites (blank = all), IsActive

## nursing.Diets

Food and drink after the procedure, for the kitchen sheet. Allergies come from the patient's alerts, never typed here.

Patient information: **Yes**. Class `DietOrder` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| BookingId | uniqueidentifier | No link | Unique. → theatre.Bookings. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Diet | nvarchar(60) | No link | Kind of diet. |
| Extras | nvarchar(300) | Yes | Extra needs, comma separated (e.g. "Gluten free,Dairy free"). |
| Drink | nvarchar(100) | Yes | Kind of fluids. |
| NilByMouth | bit | No link | Nothing by mouth until told (overrides the order until cleared). |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| OrderedAt | datetimeoffset | No link | When it was ordered. |
| OrderedBy | nvarchar(100) | No link | User who ordered it. |
| ServedAt | datetimeoffset | Yes | When it was served. |
| ServedBy | nvarchar(100) | Yes | User who served it. |

- Index: PatientId
- Unique: BookingId

**Rules and history.** Food and drink order per booking. Id, BookingId (unique) → theatre.Bookings, PatientId → patients.Patients, Diet, Extras, Drink, NilByMouth, Notes, OrderedAt/By, ServedAt/By

## nursing.Discharges

Expected discharge time set by the nurse (otherwise worked out from the list) and, if late, why.

Patient information: **Yes**. Class `DischargePlan` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| BookingId | uniqueidentifier | No link | Unique. → theatre.Bookings. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| ExpectedAt | datetimeoffset | Yes | When it was expected. |
| ExtraCare | bit | No link | Nurse marks the patient as needing extra care (counts more in the staffing numbers). |
| DelayReason | nvarchar(60) | Yes | Why the discharge is delayed; see the values. |
| DelayNote | nvarchar(500) | Yes | More about the delay. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Index: PatientId
- Unique: BookingId

**Rules and history.** Expected home time and delay reason per booking. Id, BookingId (unique) → theatre.Bookings, PatientId, ExpectedAt, ExtraCare, DelayReason, DelayNote, UpdatedAt/By

## nursing.Entries

One mark against a step (or an added action when StepId is empty). Append-only: the latest mark for a step counts.

Patient information: **Yes**. Class `PathwayEntry` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientPathwayId | uniqueidentifier | No link | Link to nursing.Pathways. |
| StepId | uniqueidentifier | Yes | The pathway step. |
| AddedText | nvarchar(500) | Yes | Wording of a step added for this patient. |
| Outcome | nvarchar(20) | No link | Done/NotDone/NotApplicable. Values: Done, NotDone, NotApplicable. |
| VarianceCause | nvarchar(60) | Yes | Why the step was not met. |
| Note | nvarchar(1000) | Yes | Free-text note. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: PatientPathwayId

**Rules and history.** A pathway in use for a booking; each step marked. Id, BookingId → theatre.Bookings, PatientId → patients.Patients, TemplateId, TemplateName, Version, Status (Active/Completed/Stopped), StopReason, StartedAt/By, EndedAt/By; Entries: PatientPathwayId, StepId, AddedText, Outcome (Done/NotDone/NotApplicable), VarianceCause, Note, At, By

## nursing.Handover

One handover entry in ISBAR form. Patient entries belong to a patient (and usually the day's booking); shift entries (no patient) are for the whole unit. "Ongoing" entries show on every later sheet until ended. Entries are never edited or deleted – a correction is a new entry.

Patient information: **Yes**. Class `HandoverNote` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| SiteId | uniqueidentifier | Yes | Campus of a note about the whole unit (patient notes follow the patient's list). → core.Sites. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| Date | date | No link | The date. |
| Area | nvarchar(20) | No link | Ward or area. Values: Admission, Theatre, Recovery, Ward, Discharge, Shift. |
| Priority | nvarchar(20) | No link | Routine/Watch/Urgent. Values: Routine, Watch, Urgent. |
| Situation | nvarchar(2000) | No link | ISBAR: situation. |
| Background | nvarchar(2000) | Yes | ISBAR: background. |
| Assessment | nvarchar(2000) | Yes | ISBAR: assessment. |
| Recommendation | nvarchar(2000) | Yes | ISBAR: recommendation. |
| Ongoing | bit | No link | True when it stays for the next shift. |
| WrittenAt | datetimeoffset | No link | When it was written. |
| WrittenBy | nvarchar(100) | No link | User who wrote it. |
| AcknowledgedAt | datetimeoffset | Yes | When it was acknowledged. |
| AcknowledgedBy | nvarchar(100) | Yes | User who acknowledged it. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |

- Index: BookingId
- Index: Date
- Index: PatientId
- Index: SiteId

**Rules and history.** Handover notes (ISBAR). Id, PatientId → patients.Patients, BookingId → theatre.Bookings, Date, Area, Priority (Routine/Watch/Urgent), Situation, Background, Assessment, Recommendation, Ongoing, WrittenAt/By, AcknowledgedAt/By, EndedAt/By

## nursing.ItemTypes

A kind of staff record kept: APC, BLS, ALS, sedation competency, annual review… RequiredFor lists the roster roles that must hold it.

Patient information: **No link**. Class `StaffItemType` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(120) | No link | Name shown on screen. |
| Category | nvarchar(20) | No link | Group it is listed under. Values: Registration, Training, Competency, Review, Indemnity, Other. |
| RenewMonths | int | Yes | Months until it must be renewed (blank = does not expire). |
| RequiredFor | nvarchar(200) | Yes | Roster roles that must hold it, comma separated (e.g. "Nurse,AnaestheticTechnician"). |
| Skill | nvarchar(60) | Yes | A skill this shows (e.g. "Recovery", "Sedation", "Endoscopy") – used for "who on shift can do it". |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Name

**Rules and history.** Kinds of staff record and each person's records. Name, Category, RenewMonths, RequiredFor (roles), Skill, IsActive; StaffItems: StaffId → roster.Staff, TypeId, AchievedOn, ExpiresOn, Reference, Hours, Cost, Notes, IsActive, RecordedAt/By

## nursing.LoanItems

Equipment TDS lends to patients to take home (crutches, cold therapy unit, sling, shower chair…).

Patient information: **No link**. Class `LoanItem` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(120) | No link | Name shown on screen. |
| Category | nvarchar(60) | Yes | Group it is listed under. |
| AssetTag | nvarchar(40) | No link | Number on the item. |
| Status | nvarchar(20) | No link | Available/OnLoan/Withdrawn. Values: Available, OnLoan, Withdrawn. |
| SiteId | uniqueidentifier | Yes | Campus that holds the item (blank = not set). → core.Sites. |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| WithdrawnReason | nvarchar(300) | Yes | Why it was withdrawn. |
| WithdrawnAt | datetimeoffset | Yes | When it was withdrawn. |
| WithdrawnBy | nvarchar(100) | Yes | User who withdrawn it. |

- Index: SiteId
- Unique: AssetTag

**Rules and history.** Equipment lent to patients. Name, Category, AssetTag (unique), Status (Available/OnLoan/Withdrawn), Notes, Withdrawn*; Loans: ItemId, PatientId → patients.Patients, BookingId → theatre.Bookings, LoanedAt/By, DueBack, ReturnedAt/By, ReturnCondition, Notes

## nursing.Loans

An item lent to a patient to take home.

Patient information: **Yes**. Class `PatientLoan` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ItemId | uniqueidentifier | No link | Link to nursing.LoanItems. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| LoanedAt | datetimeoffset | No link | When it was loaned. |
| LoanedBy | nvarchar(100) | No link | User who loaned it. |
| DueBack | date | Yes | Date it is due back. |
| ReturnedAt | datetimeoffset | Yes | When it was returned. |
| ReturnedBy | nvarchar(100) | Yes | User who returned it. |
| ReturnCondition | nvarchar(300) | Yes | Condition when it came back. |
| Notes | nvarchar(500) | Yes | Free-text notes. |

- Index: BookingId
- Index: ItemId
- Index: PatientId

**Rules and history.** Equipment lent to patients. Name, Category, AssetTag (unique), Status (Available/OnLoan/Withdrawn), Notes, Withdrawn*; Loans: ItemId, PatientId → patients.Patients, BookingId → theatre.Bookings, LoanedAt/By, DueBack, ReturnedAt/By, ReturnCondition, Notes

## nursing.Pathways

A pathway in use for one patient's episode (booking). Keeps the template version it started on.

Patient information: **Yes**. Class `PatientPathway` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| BookingId | uniqueidentifier | No link | The theatre booking this belongs to (theatre.Bookings). |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| TemplateId | uniqueidentifier | No link | Link to nursing.Templates. |
| TemplateName | nvarchar(120) | No link | Pathway followed. |
| Version | int | No link | Version number, starting at 1. |
| Status | nvarchar(20) | No link | Active/Completed/Stopped. Values: Active, Completed, Stopped. |
| StopReason | nvarchar(500) | Yes | Why it was stopped. |
| StartedAt | datetimeoffset | No link | When it started. |
| StartedBy | nvarchar(100) | No link | User who started it. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |

- Index: BookingId
- Index: PatientId
- Index: TemplateId

**Rules and history.** A pathway in use for a booking; each step marked. Id, BookingId → theatre.Bookings, PatientId → patients.Patients, TemplateId, TemplateName, Version, Status (Active/Completed/Stopped), StopReason, StartedAt/By, EndedAt/By; Entries: PatientPathwayId, StepId, AddedText, Outcome (Done/NotDone/NotApplicable), VarianceCause, Note, At, By

## nursing.Settings

Staffing rules and ward settings (one row). Defaults suit a small NZ day-surgery unit; TDS sets its own.

Patient information: **No link**. Class `NursingSettings` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| SiteId | uniqueidentifier | Yes | Campus these rules are for; blank = the default for every campus without its own (row 1). → core.Sites. |
| TheatreNurses | int | No link | Nurses needed in each running theatre or endoscopy room (scrub + circulating). |
| AnaestheticTechnicians | int | No link | Anaesthetic technicians needed in each room while an anaesthetist is on the list. |
| Stage1PatientsPerNurse | decimal(10,2) | No link | Stage 1 (first-stage recovery) patients one nurse can care for after a general or regional anaesthetic. |
| SedationPatientsPerNurse | decimal(10,2) | No link | Stage 1 patients one nurse can care for after sedation. |
| WardPatientsPerNurse | decimal(10,2) | No link | Stage 2 (ward, second-stage recovery and admission) patients per nurse. |
| AdmitMinutesBefore | int | No link | Minutes before surgery that admission starts. |
| Stage1MinutesGeneral | int | No link | First-stage recovery after a general anaesthetic, in minutes. |
| Stage1MinutesRegional | int | No link | First-stage recovery after a regional anaesthetic, in minutes. |
| Stage1MinutesSedation | int | No link | First-stage recovery after sedation, in minutes. |
| Stage1MinutesLocal | int | No link | First-stage recovery after a local anaesthetic, in minutes. |
| Stage2MinutesGeneral | int | No link | Second-stage recovery after a general anaesthetic, in minutes. |
| Stage2MinutesRegional | int | No link | Second-stage recovery after a regional anaesthetic, in minutes. |
| Stage2MinutesSedation | int | No link | Second-stage recovery after sedation, in minutes. |
| Stage2MinutesLocal | int | No link | Second-stage recovery after a local anaesthetic, in minutes. |
| ExtraCareAge | int | No link | Patients this age or older count as needing extra care (workload × ExtraCareFactor). |
| ExtraCareFactor | decimal(10,2) | No link | Multiplies the nursing time for patients who need extra care. |
| MinimumNurses | int | No link | Nurses on site whenever a patient is in the unit, whatever the workload. |
| WardPlaces | int | No link | Recliners and beds for admission and stage 2. |
| LateDischargeMinutes | int | No link | A discharge this many minutes after the expected time counts as late. |
| DietOrderRequired | bit | No link | Show a warning on the day list when a patient has no food and drink order (off by default). |
| DueSoonDays | int | No link | A required item is "due soon" this many days before it expires. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

- Unique: SiteId (only rows where [SiteId] IS NOT NULL)

**Rules and history.** One row: staffing ratios and times. TheatreNurses, AnaestheticTechnicians, Stage1PatientsPerNurse, SedationPatientsPerNurse, WardPatientsPerNurse, AdmitMinutesBefore, Stage1Minutes*/Stage2Minutes* (General/Regional/Sedation/Local), ExtraCareAge, ExtraCareFactor, MinimumNurses, WardPlaces, LateDischargeMinutes, DietOrderRequired, DueSoonDays

## nursing.StaffHealth

Confidential staff health record (separate permission; every read is audited).

Patient information: **No link**. Class `StaffHealthEntry` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StaffId | uniqueidentifier | No link | Link to roster.Staff. |
| Kind | nvarchar(20) | No link | Which kind it is; see the values. Values: Immunisation, Allergy, Condition, Injury, Exposure, ReturnToWork, Screening, Note. |
| Date | date | No link | The date. |
| Details | nvarchar(2000) | No link | More detail. |
| FollowUpOn | date | Yes | Date to follow up. |
| ClosedOn | date | Yes | Date it was closed. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |

- Index: StaffId

**Rules and history.** Confidential staff health (own permission; reads audited). Id, StaffId → roster.Staff, Kind, Date, Details, FollowUpOn, ClosedOn, RecordedAt/By

## nursing.StaffItems

A record that a staff member achieved or holds an item (certificate number, course, review…).

Patient information: **No link**. Class `StaffItem` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StaffId | uniqueidentifier | No link | Link to roster.Staff. |
| TypeId | uniqueidentifier | No link | Link to nursing.ItemTypes. |
| AchievedOn | date | No link | Date it was achieved. |
| ExpiresOn | date | Yes | Date it stops being valid. |
| Reference | nvarchar(100) | Yes | Reference given by the other party. |
| Hours | decimal(10,2) | Yes | Hours claimed or used. |
| Cost | decimal(10,2) | Yes | Cost. |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |

- Index: StaffId
- Index: TypeId

**Rules and history.** Kinds of staff record and each person's records. Name, Category, RenewMonths, RequiredFor (roles), Skill, IsActive; StaffItems: StaffId → roster.Staff, TypeId, AchievedOn, ExpiresOn, Reference, Hours, Cost, Notes, IsActive, RecordedAt/By

## nursing.Steps

One step of a care pathway template.

Patient information: **No link**. Class `PathwayStep` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| TemplateId | uniqueidentifier | No link | Link to nursing.Templates. |
| Phase | nvarchar(20) | No link | Part of the stay it belongs to. Values: PreAdmission, Admission, Theatre, Recovery, Ward, Discharge, FollowUp. |
| Order | int | No link | Position in the list, lowest first. |
| Text | nvarchar(500) | No link | The wording. |
| Required | bit | No link | True when leaving it out needs a reason. |
| PatientText | nvarchar(500) | Yes | Plain words for the patient's copy (blank = not shown to the patient). |
| PolicyLink | nvarchar(500) | Yes | Link to the policy or procedure in TDS's document system. |

- Index: TemplateId

**Rules and history.** Versioned nursing pathways and their steps. Id, Name, Match, Version, Status (Draft/Approved/Retired), Notes, CreatedAt/By, ApprovedAt/By; Steps: TemplateId, Phase, Order, Text, Required, PatientText, PolicyLink

## nursing.Templates

A nursing pathway (care plan) for a procedure or group of procedures. Only drafts can be changed; approving retires the previous version.

Patient information: **No link**. Class `PathwayTemplate` in [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(120) | No link | Name shown on screen. |
| Match | nvarchar(300) | Yes | Words that suggest this pathway for a booking's procedure, comma separated (e.g. "colonoscopy,gastroscopy"). |
| Version | int | No link | Version number, starting at 1. |
| Status | nvarchar(20) | No link | Draft/Approved/Retired. Values: Draft, Approved, Retired. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| ApprovedAt | datetimeoffset | Yes | When it was approved. |
| ApprovedBy | nvarchar(100) | Yes | User who approved it. |

- Unique: Name, Version

**Rules and history.** Versioned nursing pathways and their steps. Id, Name, Match, Version, Status (Draft/Approved/Retired), Notes, CreatedAt/By, ApprovedAt/By; Steps: TemplateId, Phase, Order, Text, Required, PatientText, PolicyLink
