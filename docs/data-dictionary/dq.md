# Schema `dq`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## dq.Results

The result of one data quality rule in one run.

Patient information: **No link**. Class `DqResult` in [PerformanceModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PerformanceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| RunId | uniqueidentifier | No | The run. |
| Dataset | nvarchar(40) | No | Data checked. |
| Rule | nvarchar(40) | No | Key of the rule. |
| Name | nvarchar(200) | No | Name shown on screen. |
| Kind | nvarchar(20) | No | Complete/Valid/Consistent. |
| Checked | int | No | Rows checked. |
| Failed | int | No | Rows that failed. |
| Score | decimal(5,1) | No | Percentage that passed. |
| Examples | nvarchar(1000) | No | Up to 10 record references (admission, attendance or invoice number, or patient number) to fix. |

- Index: RunId, Dataset

**Rules and history.** **dq.Runs:** FromDay, ToDay, Score, Checked, Failed, At, By. **C** · **dq.Results:** RunId, Dataset, Rule, Name, Kind (Complete/Valid/Consistent), Checked, Failed, Score, Examples (record numbers to fix). **R**

## dq.Runs

One run of all the data quality rules.

Patient information: **No link**. Class `DqRun` in [PerformanceModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PerformanceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| FromDay | date | No | First day covered. |
| ToDay | date | No | Last day covered. |
| Score | decimal(5,1) | No | Overall percentage that passed. |
| Checked | int | No | Rows checked. |
| Failed | int | No | Rows that failed. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |

- Index: At

**Rules and history.** **dq.Runs:** FromDay, ToDay, Score, Checked, Failed, At, By. **C** · **dq.Results:** RunId, Dataset, Rule, Name, Kind (Complete/Valid/Consistent), Checked, Failed, Score, Examples (record numbers to fix). **R**
