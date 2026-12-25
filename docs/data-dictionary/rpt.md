# Schema `rpt`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## rpt.Reports

A report built by a user.

Patient information: **No link**. Class `SavedReport` in [InsightModel.cs](../../src/Modules/BrightPAS.Modules.Insight/InsightModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(120) | No link | Name shown on screen. |
| Dataset | nvarchar(40) | No link | Data set it reads. |
| Definition | nvarchar(4000) | No link | The ReportDefinition as JSON. |
| Owner | nvarchar(100) | No link | User who built it. |
| Shared | bit | No link | Everyone who can use the report builder can see and run it. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

- Index: Owner, Name

**Rules and history.** **rpt.Reports:** Name, Dataset, Definition (JSON), Owner, Shared, CreatedAt, UpdatedAt. **C** · **rpt.Runs:** ReportId, Dataset, Rows, Exported, At, By. **C**

## rpt.Runs

One run of a report, kept for audit.

Patient information: **No link**. Class `ReportRun` in [InsightModel.cs](../../src/Modules/BrightPAS.Modules.Insight/InsightModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ReportId | uniqueidentifier | Yes | The report. |
| Dataset | nvarchar(40) | No link | Data set read. |
| Rows | int | No link | Rows returned. |
| Exported | bit | No link | True when the result was downloaded. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: At

**Rules and history.** **rpt.Reports:** Name, Dataset, Definition (JSON), Owner, Shared, CreatedAt, UpdatedAt. **C** · **rpt.Runs:** ReportId, Dataset, Rows, Exported, At, By. **C**
