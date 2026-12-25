# Schema `flow`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## flow.Escalations

A capacity escalation: the level the hospital is at, why, and what was done.

Patient information: **No link**. Class `Escalation` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Level | nvarchar(10) | No | Normal/Busy/Pressure/Critical. Values: Normal, Busy, Pressure, Critical. |
| Reason | nvarchar(500) | No | Reason given by the user. |
| Actions | nvarchar(1000) | Yes | What was done about it. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |

- Index: At

**Rules and history.** **flow.Escalations:** Level (Normal/Busy/Pressure/Critical), Reason, Actions, At, By. The newest row is the current level. **I**
