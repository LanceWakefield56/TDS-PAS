# Schema `analytics`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## analytics.Dashboards

A dashboard built by a user.

Patient information: **No link**. Class `AnalyticsDashboard` in [AnalyticsModel.cs](../../src/Modules/BrightPAS.Modules.Analytics/AnalyticsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Measures | nvarchar(1000) | No link | Measure keys in display order, comma separated. |
| Owner | nvarchar(100) | No link | User who built it. |
| IsShared | bit | No link | True when others can open it. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |

- Index: Owner

**Rules and history.** **analytics.Dashboards:** Name, Measures (keys in order, comma separated), Owner, IsShared, CreatedAt, UpdatedAt.

## analytics.Settings

Settings for analytics (one row).

Patient information: **No link**. Class `AnalyticsSettings` in [AnalyticsModel.cs](../../src/Modules/BrightPAS.Modules.Analytics/AnalyticsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| SnapshotHour | int | No link | NZ hour (0–23) after which last night's figures are taken. |
| KeepDays | int | No link | Days of daily figures kept. |
| LastRunAt | datetimeoffset | Yes | When it last ran. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **analytics.Settings** (one row): SnapshotHour (2), KeepDays (1095), LastRunAt, UpdatedAt/By.

## analytics.Snapshots

One measure's value for one day.

Patient information: **No link**. Class `AnalyticsSnapshot` in [AnalyticsModel.cs](../../src/Modules/BrightPAS.Modules.Analytics/AnalyticsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| MeasureKey | nvarchar(40) | No link | Key of the measure in the measure catalogue. |
| Day | date | No link | NZ date. |
| Value | decimal(18,2) | No link | 18,2. |
| TakenAt | datetimeoffset | No link | When it was taken. |

- Index: Day
- Unique: MeasureKey, Day

**Rules and history.** **analytics.Snapshots:** MeasureKey, Day (NZ date), Value (18,2), TakenAt; unique per measure and day. Numbers only, no patient details.

## analytics.Targets

Goal for a measure. With a warning level, values between the two are amber.

Patient information: **No link**. Class `AnalyticsTarget` in [AnalyticsModel.cs](../../src/Modules/BrightPAS.Modules.Analytics/AnalyticsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **MeasureKey** (key) | nvarchar(40) | No link | Key. |
| Goal | decimal(18,2) | No link | The value to reach. |
| Warn | decimal(18,2) | Yes | Optional warning level. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **analytics.Targets:** MeasureKey (key), Goal, Warn (optional warning level), UpdatedAt/By.
