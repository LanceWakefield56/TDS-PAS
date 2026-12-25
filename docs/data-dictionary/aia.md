# Schema `aia`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## aia.Counter

The next reference number of the AI assistant module (one row).

Patient information: **No link**. Class `AiaCounter` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |

## aia.Requests

One request to the AI assistant with its draft answer and what the clinician decided. Nothing is used until a clinician accepts it.

Patient information: **Yes**. Class `AssistRequest` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(200) | No link | Reference number shown to users. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(30) | No link | Which kind it is; see the values. Values: Summary, Question, DraftNote, DraftOrders. |
| Question | nvarchar(1000) | Yes | What the user asked. |
| Answer | nvarchar(max) | No link | The draft the assistant produced. |
| Sources | nvarchar(max) | Yes | The record items the answer rests on, as "kind\|date\|text" lines. |
| Unsupported | int | No link | Statements in the answer that the record does not back up. |
| Engine | nvarchar(200) | No link | Engine or model that answered. |
| Mode | nvarchar(30) | No link | Where it ran; see the values. Values: BuiltIn, OnSite, Cloud. |
| DeIdentified | bit | No link | True when names and identifiers were removed before sending. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Draft, Accepted, Rejected. |
| FinalText | nvarchar(max) | Yes | Text the clinician accepted, after any edits. |
| Feedback | nvarchar(1000) | Yes | The clinician's comment on the draft. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(200) | No link | User who did it. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| DecidedBy | nvarchar(200) | Yes | User who decided it. |

- Index: PatientId, At
- Unique: Number

**Rules and history.** Number AI000001, PatientId, Kind Summary/Question/DraftNote/DraftOrders, Question, Answer, Sources – "n|kind|date|text" lines, Unsupported, Engine, Mode BuiltIn/OnSite/Cloud, DeIdentified, Status Draft/Accepted/Rejected, FinalText, Feedback, At, By, DecidedAt/By

## aia.Settings

One setting of the AI assistant module: a name and its value.

Patient information: **No link**. Class `AiaSetting` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(60) | No link | Name of the setting. |
| Value | nvarchar(2000) | No link | The value. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | Yes | User who last changed the row. |

**Rules and history.** mode, url, model, key – encrypted, privacy, kind.*
