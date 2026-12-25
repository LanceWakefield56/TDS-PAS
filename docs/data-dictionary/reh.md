# Schema `reh`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## reh.Counter

Single row with the next episode number (RH00001).

Patient information: **No link**. Class `RehCounter` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Next | int | No | The next reference number to hand out. |

## reh.Episodes

One period of rehabilitation. A patient has at most one active episode.

Patient information: **Yes**. Class `RehabEpisode` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | Reference number shown to users. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Setting | nvarchar(30) | No | Inpatient, day or home; see the values. Values: Inpatient, DayProgramme, Community. |
| Condition | nvarchar(30) | No | Main reason for rehabilitation. Values: Stroke, BrainInjury, SpinalCord, Neurological, Amputation, Fracture, JointReplacement, Cardiac, Respiratory, Pain, Reconditioning, Other. |
| Diagnosis | nvarchar(200) | Yes | Diagnosis. |
| OnsetOn | date | Yes | Date the illness or injury happened. |
| ReferredOn | date | Yes | Date it was referred. |
| StartedOn | date | No | Date it was started. |
| PlannedEnd | date | Yes | Planned end date. |
| LeadClinician | nvarchar(200) | No | Clinician in charge. |
| Funder | nvarchar(30) | No | Who pays; see the values. Values: HealthNz, Acc, Insurer, Private, Other. |
| FunderReference | nvarchar(60) | Yes | The funder's reference. |
| LivedBefore | nvarchar(30) | No | Where the patient lived before. Values: OwnHome, WithFamily, RetirementVillage, RestHome, AgedCareHospital, OtherHospital, Other, Died. |
| WeeklyMinutes | int | No | Therapy minutes planned for a week, all disciplines together (0 = no target). |
| Status | nvarchar(30) | No | Where the record is in its life; see the values. Values: Active, Ended. |
| EndedOn | date | Yes | Date it was ended. |
| WentTo | nvarchar(30) | Yes | Where the patient went afterwards. Values: OwnHome, WithFamily, RetirementVillage, RestHome, AgedCareHospital, OtherHospital, Other, Died. |
| EndSummary | nvarchar(2000) | Yes | Summary at the end. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No | User who last changed the row. |

- Index: PatientId
- Index: Status, EndedOn
- Unique: Number

**Rules and history.** Number, PatientId, Setting Inpatient/DayProgramme/Community, Condition, Diagnosis, OnsetOn, ReferredOn, StartedOn, PlannedEnd, LeadClinician, Funder, FunderReference, LivedBefore, WeeklyMinutes – 0 = no target, Status Active/Ended, EndedOn, WentTo, EndSummary

## reh.GoalScores

Every score given to a goal, kept as history.

Patient information: **Yes**. Class `GoalScore` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| GoalId | uniqueidentifier | No | Link to reh.Goals. |
| On | date | No | The date it happened. |
| Score | int | No | Goal attainment score, −2 to +2. |
| Note | nvarchar(500) | Yes | Free-text note. |
| ScoredBy | nvarchar(200) | No | User who scored it. |

- Index: GoalId, On

**Rules and history.** GoalId, On, Score, Note, ScoredBy

## reh.Goals

A goal in an episode. Current and ScoredOn repeat the newest GoalScore, so lists need no extra query.

Patient information: **Yes**. Class `RehabGoal` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| EpisodeId | uniqueidentifier | No | The episode of care this belongs to. → reh.Episodes. |
| Area | nvarchar(30) | No | Part of life it is about. Values: Moving, SelfCare, Communication, ThinkingAndMemory, HomeAndCommunity, WorkOrStudy, WellbeingAndCulture, Other. |
| OwnWords | nvarchar(500) | No | What matters, in the patient's own words. |
| Goal | nvarchar(500) | No | The goal the team agreed: specific, measurable and dated. |
| TargetOn | date | No | Date to reach it by. |
| Lead | nvarchar(30) | No | Therapist responsible. Values: Physiotherapy, OccupationalTherapy, SpeechLanguage, Nursing, Medical, SocialWork, Psychology, Dietetics, Prosthetics, KaiawhinaOrAide. |
| Importance | int | No | 0 to 3. Weight = importance × difficulty; when either is 0 the goal counts as 1. |
| Difficulty | int | No | How hard it is, used as a weight. |
| Baseline | int | No | Goal attainment scale: −2 (much less than expected) to +2 (much more than expected); 0 is the expected level. |
| Current | int | Yes | Latest score. |
| ScoredOn | date | Yes | Date it was scored. |
| Stopped | bit | No | True when the goal was given up. |
| StopReason | nvarchar(500) | Yes | Why it was given up. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No | User who last changed the row. |

- Index: EpisodeId

**Rules and history.** EpisodeId, Area, OwnWords, Goal, TargetOn, Lead, Importance 0–3, Difficulty 0–3, Baseline, Current −2 to +2, ScoredOn, Stopped, StopReason

## reh.Measures

One outcome measure value. Allowed ranges and units are in RehabService.Range.

Patient information: **Yes**. Class `RehabMeasure` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| EpisodeId | uniqueidentifier | No | The episode of care this belongs to. → reh.Episodes. |
| Kind | nvarchar(30) | No | FIM as totals only. Values: FimMotorTotal, FimCognitiveTotal, TimedUpAndGo, TenMetreWalk, SixMinuteWalk, GripStrength, PainScore. |
| Point | nvarchar(30) | No | Start, middle or end; see the values. Values: Start, Progress, End. |
| On | date | No | The date it happened. |
| Value | decimal(8,2) | No | The value. |
| Assessor | nvarchar(200) | No | Person who did the measure. |
| RecordedAt | datetimeoffset | No | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No | User who recorded this. |

- Index: EpisodeId, Kind, On

**Rules and history.** EpisodeId, Kind – FIM as totals only, Point Start/Progress/End, On, Value, Assessor

## reh.Meetings

A team or family meeting and what was decided.

Patient information: **Yes**. Class `TeamMeeting` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| EpisodeId | uniqueidentifier | No | The episode of care this belongs to. → reh.Episodes. |
| On | date | No | The date it happened. |
| WithFamily | bit | No | True when family or whānau took part. |
| Present | nvarchar(500) | No | Who was there. |
| Notes | nvarchar(4000) | No | Free-text notes. |
| NextOn | date | Yes | Date of the next meeting. |
| RecordedAt | datetimeoffset | No | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No | User who recorded this. |

- Index: EpisodeId, On

**Rules and history.** EpisodeId, On, WithFamily, Present, Notes, NextOn

## reh.Sessions

One therapy session, or the reason it did not happen (Minutes is then 0).

Patient information: **Yes**. Class `TherapySession` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| EpisodeId | uniqueidentifier | No | The episode of care this belongs to. → reh.Episodes. |
| On | date | No | The date it happened. |
| Discipline | nvarchar(30) | No | Profession; see the values. Values: Physiotherapy, OccupationalTherapy, SpeechLanguage, Nursing, Medical, SocialWork, Psychology, Dietetics, Prosthetics, KaiawhinaOrAide. |
| Minutes | int | No | How many minutes. |
| Outcome | nvarchar(30) | No | What the result was. Values: Done, PatientUnwell, PatientDeclined, NoTherapist, Other. |
| Note | nvarchar(1000) | Yes | Free-text note. |
| RecordedAt | datetimeoffset | No | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No | User who recorded this. |

- Index: EpisodeId, On

**Rules and history.** EpisodeId, On, Discipline, Minutes, Outcome, Note

## reh.Settings

Settings as key and value. Not used yet; kept so a first setting needs no migration.

Patient information: **No link**. Class `RehSetting` in [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(60) | No | Name of the setting. |
| Value | nvarchar(500) | No | The value. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(200) | Yes | User who last changed the row. |
