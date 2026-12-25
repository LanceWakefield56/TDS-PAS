# Schema `cost`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## cost.Rates

The cost of one unit of an activity, for example a theatre minute.

Patient information: **No link**. Class `CostRate` in [PerformanceModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PerformanceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Code | nvarchar(20) | No | Unique. |
| Name | nvarchar(100) | No | Name shown on screen. |
| Driver | nvarchar(20) | No | TheatreMinute/TheatreCase/BedDay/Admission/EdAttendance/EdHour. Values: TheatreMinute, TheatreCase, BedDay, Admission, EdAttendance, EdHour. |
| Rate | decimal(12,2) | No | Cost of one unit. |
| Pool | nvarchar(100) | No | Cost pool the rate comes from (e.g. "Theatre staff", "Theatre overheads"). |
| Active | bit | No | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Unique: Code

**Rules and history.** **cost.Rates:** Code (unique), Name, Driver (TheatreMinute/TheatreCase/BedDay/Admission/EdAttendance/EdHour), Rate, Pool, Active, UpdatedAt/By. **C** · **cost.Runs:** FromDay, ToDay, Events, Cost, Revenue, At, By. **C** · **cost.Results:** RunId, PatientId, Kind (Theatre/Admission/Emergency), Reference, Day, Label, Lines, Cost, Revenue. **R**

## cost.Results

One costed patient event: what it cost (line by line) and, for theatre cases, what was invoiced.

Patient information: **Yes**. Class `CostResult` in [PerformanceModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PerformanceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| RunId | uniqueidentifier | No | The costing run. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Kind | nvarchar(12) | No | Theatre/Admission/Emergency. Values: Theatre, Admission, Emergency. |
| Reference | nvarchar(40) | No | Reference given by the other party. |
| Day | date | No | The day. |
| Label | nvarchar(200) | No | Procedure, specialty or "ED triage 3". |
| Lines | nvarchar(1000) | No | How the cost is made up (JSON). |
| Cost | decimal(12,2) | No | Total cost. |
| Revenue | decimal(12,2) | Yes | Total income. |

- Index: PatientId
- Index: RunId, Kind

**Rules and history.** **cost.Rates:** Code (unique), Name, Driver (TheatreMinute/TheatreCase/BedDay/Admission/EdAttendance/EdHour), Rate, Pool, Active, UpdatedAt/By. **C** · **cost.Runs:** FromDay, ToDay, Events, Cost, Revenue, At, By. **C** · **cost.Results:** RunId, PatientId, Kind (Theatre/Admission/Emergency), Reference, Day, Label, Lines, Cost, Revenue. **R**

## cost.Runs

One costing calculation over a period.

Patient information: **No link**. Class `CostRun` in [PerformanceModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PerformanceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| FromDay | date | No | First day covered. |
| ToDay | date | No | Last day covered. |
| Events | int | No | Number of patient events costed. |
| Cost | decimal(14,2) | No | Total cost. |
| Revenue | decimal(14,2) | No | Total income. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |

- Index: At

**Rules and history.** **cost.Rates:** Code (unique), Name, Driver (TheatreMinute/TheatreCase/BedDay/Admission/EdAttendance/EdHour), Rate, Pool, Active, UpdatedAt/By. **C** · **cost.Runs:** FromDay, ToDay, Events, Cost, Revenue, At, By. **C** · **cost.Results:** RunId, PatientId, Kind (Theatre/Admission/Emergency), Reference, Day, Label, Lines, Cost, Revenue. **R**
