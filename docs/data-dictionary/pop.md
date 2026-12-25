# Schema `pop`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## pop.Done

A programme done elsewhere (e.g. a GP smear), recorded so the patient is not called again.

Patient information: **Yes**. Class `PopDone` in [PopulationModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PopulationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique together. → patients.Patients. |
| Programme | nvarchar(20) | No link | Screening or recall programme. |
| Day | date | No link | The day. |
| Where | nvarchar(100) | Yes | Where it was done. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: PatientId, Programme

**Rules and history.** **pop.Programmes:** Code (unique), Name, Kind (Screening/FollowUp/Vaccine), Sex (Female/Male/null), MinAge, MaxAge, IntervalMonths, DoneWords, AfterWords, IsActive, UpdatedAt/By. **C** · **pop.Done:** PatientId, Programme, Day, Where, At, By. **R** · **pop.Needs:** PatientId, Need (Housing/Food/Transport/Money/Isolation/Safety/Caring/Other), Status (Open/Referred/Resolved), ReferredTo, Notes, CreatedAt/By, UpdatedAt/By. **R** · **pop.Lists:** Name, Programme, CreatedAt/By. **C** · **pop.Items:** ListId, PatientId (unique together), Reason, Status (ToContact/Contacted/Booked/Declined/Unreachable), Attempts, Notes, UpdatedAt/By. **R**

## pop.Items

One patient on an outreach list and what happened.

Patient information: **Yes**. Class `PopOutreachItem` in [PopulationModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PopulationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ListId | uniqueidentifier | No link | Link to pop.Lists. |
| PatientId | uniqueidentifier | No link | Unique together. → patients.Patients. |
| Reason | nvarchar(200) | Yes | Reason given by the user. |
| Status | nvarchar(12) | No link | Open/Referred/Resolved. Values: ToContact, Contacted, Booked, Declined, Unreachable. |
| Attempts | int | No link | How many times it has been tried. |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

- Index: PatientId
- Unique: ListId, PatientId

**Rules and history.** **pop.Programmes:** Code (unique), Name, Kind (Screening/FollowUp/Vaccine), Sex (Female/Male/null), MinAge, MaxAge, IntervalMonths, DoneWords, AfterWords, IsActive, UpdatedAt/By. **C** · **pop.Done:** PatientId, Programme, Day, Where, At, By. **R** · **pop.Needs:** PatientId, Need (Housing/Food/Transport/Money/Isolation/Safety/Caring/Other), Status (Open/Referred/Resolved), ReferredTo, Notes, CreatedAt/By, UpdatedAt/By. **R** · **pop.Lists:** Name, Programme, CreatedAt/By. **C** · **pop.Items:** ListId, PatientId (unique together), Reason, Status (ToContact/Contacted/Booked/Declined/Unreachable), Attempts, Notes, UpdatedAt/By. **R**

## pop.Lists

A list of patients to contact for a programme.

Patient information: **No link**. Class `PopOutreachList` in [PopulationModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PopulationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Programme | nvarchar(20) | Yes | Screening or recall programme. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

**Rules and history.** **pop.Programmes:** Code (unique), Name, Kind (Screening/FollowUp/Vaccine), Sex (Female/Male/null), MinAge, MaxAge, IntervalMonths, DoneWords, AfterWords, IsActive, UpdatedAt/By. **C** · **pop.Done:** PatientId, Programme, Day, Where, At, By. **R** · **pop.Needs:** PatientId, Need (Housing/Food/Transport/Money/Isolation/Safety/Caring/Other), Status (Open/Referred/Resolved), ReferredTo, Notes, CreatedAt/By, UpdatedAt/By. **R** · **pop.Lists:** Name, Programme, CreatedAt/By. **C** · **pop.Items:** ListId, PatientId (unique together), Reason, Status (ToContact/Contacted/Booked/Declined/Unreachable), Attempts, Notes, UpdatedAt/By. **R**

## pop.Needs

A social need (housing, food, transport…) and what was done about it.

Patient information: **Yes**. Class `PopNeed` in [PopulationModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PopulationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique together. → patients.Patients. |
| Need | nvarchar(20) | No link | Housing/Food/Transport/Money/Isolation/Safety/Caring/Other. |
| Status | nvarchar(10) | No link | Open/Referred/Resolved. Values: Open, Referred, Resolved. |
| ReferredTo | nvarchar(150) | Yes | Service the patient was referred to. |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

- Index: PatientId, Status

**Rules and history.** **pop.Programmes:** Code (unique), Name, Kind (Screening/FollowUp/Vaccine), Sex (Female/Male/null), MinAge, MaxAge, IntervalMonths, DoneWords, AfterWords, IsActive, UpdatedAt/By. **C** · **pop.Done:** PatientId, Programme, Day, Where, At, By. **R** · **pop.Needs:** PatientId, Need (Housing/Food/Transport/Money/Isolation/Safety/Caring/Other), Status (Open/Referred/Resolved), ReferredTo, Notes, CreatedAt/By, UpdatedAt/By. **R** · **pop.Lists:** Name, Programme, CreatedAt/By. **C** · **pop.Items:** ListId, PatientId (unique together), Reason, Status (ToContact/Contacted/Booked/Declined/Unreachable), Attempts, Notes, UpdatedAt/By. **R**

## pop.Programmes

A screening, follow-up or vaccine programme: who it is for and how often.

Patient information: **No link**. Class `PopProgramme` in [PopulationModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PopulationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Kind | nvarchar(10) | No link | Screening/FollowUp/Vaccine. Values: Screening, FollowUp, Vaccine. |
| Sex | nvarchar(10) | Yes | Female, Male or null for everyone. |
| MinAge | int | No link | Youngest age. |
| MaxAge | int | No link | Oldest age. |
| IntervalMonths | int | No link | Months between checks. |
| DoneWords | nvarchar(300) | No link | Words in a procedure, test or vaccine name that count as "done" (comma separated). |
| AfterWords | nvarchar(300) | Yes | Follow-up only: words in a procedure that start the clock (e.g. "polypectomy"). Empty = everyone in the age range. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

- Unique: Code

**Rules and history.** **pop.Programmes:** Code (unique), Name, Kind (Screening/FollowUp/Vaccine), Sex (Female/Male/null), MinAge, MaxAge, IntervalMonths, DoneWords, AfterWords, IsActive, UpdatedAt/By. **C** · **pop.Done:** PatientId, Programme, Day, Where, At, By. **R** · **pop.Needs:** PatientId, Need (Housing/Food/Transport/Money/Isolation/Safety/Caring/Other), Status (Open/Referred/Resolved), ReferredTo, Notes, CreatedAt/By, UpdatedAt/By. **R** · **pop.Lists:** Name, Programme, CreatedAt/By. **C** · **pop.Items:** ListId, PatientId (unique together), Reason, Status (ToContact/Contacted/Booked/Declined/Unreachable), Attempts, Notes, UpdatedAt/By. **R**
