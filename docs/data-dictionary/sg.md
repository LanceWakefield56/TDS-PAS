# Schema `sg`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## sg.Checks

A check on a patient in restraint or seclusion.

Patient information: **Yes**. Class `RestraintCheck` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| EventId | uniqueidentifier | No | Link to sg.Restraints. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(200) | No | User who did it. |
| Breathing | bit | No | True when breathing was fine. |
| Circulation | bit | No | True when circulation was fine. |
| Comfort | bit | No | True when food, drink, toilet and comfort were looked after. |
| Note | nvarchar(500) | Yes | Free-text note. |

- Index: EventId

**Rules and history.** EventId, At, By, Breathing, Circulation, Comfort, Note

## sg.Counter

The next reference number of the Safeguarding module (one row).

Patient information: **No link**. Class `SgCounter` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Next | int | No | The next reference number to hand out. |

## sg.Restraints

A use of restraint or seclusion.

Patient information: **Yes**. Class `RestraintEvent` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(200) | No | Reference number shown to users. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Kind | nvarchar(30) | No | Which kind it is; see the values. Values: Physical, Mechanical, Environmental, Seclusion. |
| Ward | nvarchar(200) | No | Ward name. |
| Reason | nvarchar(1000) | No | Reason given by the user. |
| LessRestrictiveTried | nvarchar(1000) | No | What was tried first. |
| AuthorisedBy | nvarchar(200) | No | User who authorised it. |
| StartedAt | datetimeoffset | No | When it started. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndNote | nvarchar(1000) | Yes | Note at the end. |
| DebriefAt | datetimeoffset | Yes | When the debrief was held. |
| Debrief | nvarchar(2000) | Yes | What was learned. |
| DebriefBy | nvarchar(200) | Yes | User who recorded the debrief. |
| Injury | bit | No | True when someone was hurt. |
| StartedBy | nvarchar(200) | No | User who started it. |

- Index: StartedAt
- Unique: Number

**Rules and history.** Number RS000001, PatientId, Kind Physical/Mechanical/Environmental/Seclusion, Ward, Reason, LessRestrictiveTried, AuthorisedBy, StartedAt/By, EndedAt, EndNote, Injury, DebriefAt/By, Debrief

## sg.Screenings

A family violence or child protection screen. Notes are encrypted.

Patient information: **Yes**. Class `Screening` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Kind | nvarchar(30) | No | Which kind it is; see the values. Values: FamilyViolence, ChildProtection. |
| Asked | bit | No | True when the questions were asked. |
| NotAsked | nvarchar(30) | Yes | Why they were not asked. Values: NotAlone, Declined, TooUnwell, NeedsInterpreter, Other. |
| Disclosed | bit | No | True when harm was disclosed. |
| Risk | nvarchar(30) | No | Level of risk; see the values. Values: None, Low, Medium, High. |
| Actions | nvarchar(500) | Yes | Actions taken, comma separated (safety plan, social work, police, Oranga Tamariki, specialist service, information given). |
| NotesCipher | varbinary(max) | Yes | Private notes, encrypted. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(200) | No | User who did it. |

- Index: PatientId, At

**Rules and history.** PatientId, Kind FamilyViolence/ChildProtection, Asked, NotAsked NotAlone/Declined/TooUnwell/NeedsInterpreter/Other, Disclosed, Risk None/Low/Medium/High, Actions, NotesCipher – encrypted, At, By

## sg.Settings

One setting of the Safeguarding module: a name and its value.

Patient information: **No link**. Class `SgSetting` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(60) | No | Name of the setting. |
| Value | nvarchar(500) | No | The value. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(200) | Yes | User who last changed the row. |

**Rules and history.** minAge, rescreenMonths, checkMinutes
