# Schema `wa`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## wa.Actions

Something to fix after a ward audit.

Patient information: **No link**. Class `AuditAction` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RunId | uniqueidentifier | No link | Link to wa.Runs. |
| Text | nvarchar(200) | No link | The wording. |
| Owner | nvarchar(200) | No link | Person responsible. |
| DueOn | date | No link | Date it is due. |
| DoneAt | datetimeoffset | Yes | When it was done. |
| DoneBy | nvarchar(200) | Yes | User who done it. |

- Index: DueOn
- Index: RunId

**Rules and history.** RunId, Text, Owner, DueOn, DoneAt/By

## wa.Counter

The next reference number of the Ward audits module (one row).

Patient information: **No link**. Class `WaCounter` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |

## wa.HandHygiene

One hand hygiene moment seen in an audit.

Patient information: **No link**. Class `HhObservation` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RunId | uniqueidentifier | No link | Link to wa.Runs. |
| Moment | int | No link | Which of the 5 moments. |
| Role | nvarchar(30) | No link | Role of the person. Values: Nurse, Doctor, AlliedHealth, HealthcareAssistant, Other. |
| Action | nvarchar(30) | No link | Rub, wash or missed. Values: Rub, Wash, Missed. |
| Gloves | bit | No link | True when gloves were worn. |

- Index: RunId

**Rules and history.** RunId, Moment 1–5, Role, Action Rub/Wash/Missed, Gloves

## wa.Responses

One answer in a ward audit.

Patient information: **No link**. Class `AuditResponse` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RunId | uniqueidentifier | No link | Link to wa.Runs. |
| QuestionKey | nvarchar(200) | No link | Which question. |
| Answer | nvarchar(30) | No link | Yes, no or not applicable. Values: Yes, No, NotApplicable. |
| Comment | nvarchar(200) | Yes | Free-text comment. |

- Index: RunId

**Rules and history.** RunId, Question, Answer Yes/No/NotApplicable, Comment

## wa.Runs

One ward audit done with a template.

Patient information: **No link**. Class `AuditRun` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(200) | No link | Reference number shown to users. |
| TemplateKey | nvarchar(200) | No link | Which audit. |
| Ward | nvarchar(200) | No link | Ward name. |
| Auditor | nvarchar(200) | No link | Person who did it. |
| StartedAt | datetimeoffset | No link | When it started. |
| FinishedAt | datetimeoffset | Yes | When it finished. |
| Score | int | No link | Points scored. |
| Possible | int | No link | Points possible. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |

- Index: Ward, StartedAt
- Unique: Number

**Rules and history.** Number WA000001, Template handhygiene/chart/environment, Ward, StartedAt, FinishedAt, Score, Possible, Auditor, Notes
