# Schema `dw`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## dw.Facts

A daily fact: how many rows of a dataset fell on a day for one member of a dimension (e.g. ED arrivals, triage category 3).

Patient information: **No link**. Class `Fact` in [InsightModel.cs](../../src/Modules/BrightPAS.Modules.Insight/InsightModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | bigint | No | Primary key. |
| Day | date | No | The day. |
| Dataset | nvarchar(40) | No | Data set the fact belongs to. |
| Dimension | nvarchar(40) | No | What it is broken down by. |
| Member | nvarchar(100) | No | Unique together. |
| Count | int | No | How many. |
| Amount | decimal(14,2) | Yes | Aggregates, no patient detail. |

- Index: Day
- Unique: Dataset, Dimension, Day, Member

**Rules and history.** **dw.Settings** (one row): NightlyLoad (default off), DaysBack (7), LoadHour (2), LastLoadedFor. **C** · **dw.Facts:** Day, Dataset, Dimension, Member (unique together), Count, Amount (aggregates, no patient detail). **C** · **dw.Loads:** FromDay, ToDay, Facts, StartedAt, FinishedAt, By, Problems. **C**

## dw.Loads

One load of the reporting warehouse.

Patient information: **No link**. Class `WarehouseLoad` in [InsightModel.cs](../../src/Modules/BrightPAS.Modules.Insight/InsightModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| FromDay | date | No | First day covered. |
| ToDay | date | No | Last day covered. |
| Facts | int | No | Number of facts written. |
| StartedAt | datetimeoffset | No | When it started. |
| FinishedAt | datetimeoffset | No | When it finished. |
| By | nvarchar(100) | No | User who did it. |
| Problems | nvarchar(2000) | Yes | Problems found while loading. |

- Index: StartedAt

**Rules and history.** **dw.Settings** (one row): NightlyLoad (default off), DaysBack (7), LoadHour (2), LastLoadedFor. **C** · **dw.Facts:** Day, Dataset, Dimension, Member (unique together), Count, Amount (aggregates, no patient detail). **C** · **dw.Loads:** FromDay, ToDay, Facts, StartedAt, FinishedAt, By, Problems. **C**

## dw.Settings

One row (Id 1). The nightly load is off by default; "Load now" works either way.

Patient information: **No link**. Class `WarehouseSettings` in [InsightModel.cs](../../src/Modules/BrightPAS.Modules.Insight/InsightModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| NightlyLoad | bit | No | Default off. |
| DaysBack | int | No | Days reloaded each night (late changes are picked up). |
| LoadHour | int | No | NZ hour the nightly load runs from. |
| LastLoadedFor | date | Yes | Last day loaded. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

**Rules and history.** **dw.Settings** (one row): NightlyLoad (default off), DaysBack (7), LoadHour (2), LastLoadedFor. **C** · **dw.Facts:** Day, Dataset, Dimension, Member (unique together), Count, Amount (aggregates, no patient detail). **C** · **dw.Loads:** FromDay, ToDay, Facts, StartedAt, FinishedAt, By, Problems. **C**
