# Schema `stv`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## stv.Schedule

One visit in a study's protocol schedule: day N after enrolment, with a window either side.

Patient information: **No link**. Class `ScheduleVisit` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StudyId | uniqueidentifier | No link | The study. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Day | int | No link | The day. |
| WindowBefore | int | No link | Days early that are allowed. |
| WindowAfter | int | No link | Days late that are allowed. |

- Index: StudyId, Day

**Rules and history.** StudyId, Name, Day after enrolment, WindowBefore, WindowAfter

## stv.ScheduleItems

One thing done at a study visit and who pays.

Patient information: **No link**. Class `ScheduleItem` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ScheduleVisitId | uniqueidentifier | No link | Link to stv.Schedule. |
| Item | nvarchar(200) | No link | What is done. |
| PaidBy | nvarchar(30) | No link | User who paid it. Values: Sponsor, Hospital. |
| Price | decimal(12,2) | No link | Price to the sponsor. |

- Index: ScheduleVisitId

**Rules and history.** ScheduleVisitId, Item, PaidBy Sponsor/Hospital, Price

## stv.VisitItems

The tests and procedures of a visit, copied from the schedule so later protocol changes don't rewrite history.

Patient information: **Yes**. Class `StudyVisitItem` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| VisitId | uniqueidentifier | No link | Link to stv.Visits. |
| Item | nvarchar(200) | No link | What is done. |
| PaidBy | nvarchar(30) | No link | User who paid it. Values: Sponsor, Hospital. |
| Price | decimal(12,2) | No link | Price to the sponsor. |
| Done | bit | No link | Copied from the schedule. |

- Index: VisitId

**Rules and history.** VisitId, Item, PaidBy, Price, Done – copied from the schedule

## stv.Visits

A participant's visit under the study schedule.

Patient information: **Yes**. Class `StudyVisit` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StudyId | uniqueidentifier | No link | The study. |
| ParticipantId | uniqueidentifier | No link | The participant. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| ScheduleVisitId | uniqueidentifier | Yes | The visit in the schedule. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Due | date | No link | Date it is due. |
| WindowFrom | date | No link | Earliest date allowed. |
| WindowTo | date | No link | Latest date allowed. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Due, Done, Missed, Cancelled. |
| DoneOn | date | Yes | Date it was done. |
| DoneBy | nvarchar(200) | Yes | User who done it. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |

- Index: ParticipantId
- Index: PatientId, Due
- Index: StudyId, Due

**Rules and history.** StudyId, ParticipantId, PatientId, ScheduleVisitId, Name, Due, WindowFrom, WindowTo, Status Due/Done/Missed/Cancelled, DoneOn, DoneBy, Notes
