# Schema `mh`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## mh.Episodes

An episode of mental health care.

Patient information: **Yes**. Class `MhEpisode` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| StartedOn | date | No link | Date it was started. |
| Team | nvarchar(100) | No link | Team caring for the patient. |
| LegalStatus | nvarchar(100) | No link | "Voluntary", or the section of the local mental health act, e.g. "Section 30 (CTO)". |
| LegalReviewDue | date | Yes | When the legal status must next be reviewed (null when voluntary). |
| Observation | nvarchar(14) | No link | General/Intermittent/Continuous. Values: General, Intermittent, Continuous. |
| KeyWorker | nvarchar(100) | Yes | Key worker. |
| Status | nvarchar(8) | No link | Open/Closed. Values: Open, Closed. |
| ClosedAt | datetimeoffset | Yes | When it was closed. |
| CloseReason | nvarchar(300) | Yes | Why it was closed. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: LegalReviewDue
- Index: PatientId, Status

**Rules and history.** **mh.Episodes:** PatientId, StartedOn, Team, LegalStatus, LegalReviewDue, Observation (General/Intermittent/Continuous), KeyWorker, Status (Open/Closed), ClosedAt, CloseReason, CreatedAt/By.

## mh.Honos

A HoNOS outcome score at one point in a mental health episode.

Patient information: **Yes**. Class `MhHonos` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → mh.Episodes. |
| Items | nvarchar(40) | No link | 12 item scores 0–4, comma separated (9 = not known). |
| Total | int | No link | Total amount. |
| Stage | nvarchar(20) | No link | Admission/Review/Discharge. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: EpisodeId

**Rules and history.** **mh.Honos:** EpisodeId, Items (12 scores, comma list), Total, Stage (Admission/Review/Discharge), At, By.

## mh.Leave

Leave from a mental health ward.

Patient information: **Yes**. Class `MhLeave` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → mh.Episodes. |
| From | datetimeoffset | No link | Start of the period, or the value before the change. |
| Until | datetimeoffset | No link | When the patient is due back. |
| Conditions | nvarchar(500) | No link | Conditions of the leave. |
| ApprovedBy | nvarchar(100) | No link | User who approved it. |
| ReturnedAt | datetimeoffset | Yes | When it was returned. |
| ReturnNote | nvarchar(300) | Yes | Note on return. |

- Index: EpisodeId

**Rules and history.** **mh.Leave:** EpisodeId, From, Until, Conditions, ApprovedBy, ReturnedAt, ReturnNote.

## mh.Risks

A mental health risk assessment.

Patient information: **Yes**. Class `MhRisk` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → mh.Episodes. |
| SelfHarm | nvarchar(6) | No link | Low/Medium/High for self-harm, harm to others and vulnerability. |
| Others | nvarchar(6) | No link | Risk to other people. |
| Vulnerability | nvarchar(6) | No link | Low/Medium/High. |
| Plan | nvarchar(1000) | Yes | Plan to keep people safe. |
| ReviewBy | date | No link | When it must be reviewed. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: EpisodeId

**Rules and history.** **mh.Risks:** EpisodeId, SelfHarm, Others, Vulnerability (Low/Medium/High), Plan, ReviewBy, At, By.
