# Schema `pump`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## pump.Counter

The next reference number of the Smart infusion pumps module (one row).

Patient information: **No link**. Class `PumpCounter` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |

## pump.Events

A message from an infusion pump.

Patient information: **Yes**. Class `PumpEvent` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| OrderId | uniqueidentifier | Yes | The infusion order. |
| PumpSerial | nvarchar(200) | No link | Serial number of the pump. |
| At | datetimeoffset | No link | When it happened. |
| Kind | nvarchar(200) | No link | Which kind it is; see the values. |
| Rate | decimal(12,4) | Yes | Rate in mL per hour. |
| VolumeInfused | decimal(12,4) | Yes | Volume given so far, in mL. |
| Message | nvarchar(500) | Yes | Message text. |
| Mismatch | bit | No link | True when the pump setting differs from the order. |

- Index: OrderId
- Index: PumpSerial, At

**Rules and history.** OrderId, PumpSerial, At, Kind, Rate, VolumeInfused, Message, Mismatch

## pump.Library

A medicine in the pump drug library with its rate limits.

Patient information: **No link**. Class `DrugEntry` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Drug | nvarchar(200) | No link | Medicine name. |
| CareArea | nvarchar(200) | No link | Area the limits are for. |
| Concentration | decimal(12,4) | No link | Amount per mL in the dose unit's mass (mcg, mg or units); for mL/h entries the concentration is 1. |
| ConcentrationText | nvarchar(200) | No link | Concentration as printed on the bag. |
| Unit | nvarchar(30) | No link | Unit of measure. Values: MlPerHour, McgPerKgPerMin, MgPerHour, UnitsPerHour, McgPerMin, MgPerKgPerHour. |
| SoftMin | decimal(12,4) | Yes | Warn below this rate. |
| SoftMax | decimal(12,4) | Yes | Warn above this rate. |
| HardMin | decimal(12,4) | Yes | Never below this rate. |
| HardMax | decimal(12,4) | Yes | Never above this rate. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | Yes | User who last changed the row. |

- Index: Drug, CareArea, ConcentrationText

**Rules and history.** Drug, CareArea, Concentration per mL, ConcentrationText, Unit MlPerHour/McgPerKgPerMin/MgPerHour/UnitsPerHour/McgPerMin/MgPerKgPerHour, SoftMin, SoftMax, HardMin, HardMax, IsActive, UpdatedAt/By

## pump.Orders

An infusion order sent to a pump.

Patient information: **Yes**. Class `PumpOrder` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(200) | No link | Reference number shown to users. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| DrugId | uniqueidentifier | No link | The drug library entry. |
| Drug | nvarchar(200) | No link | Medicine name. |
| ConcentrationText | nvarchar(200) | No link | Concentration. |
| Dose | decimal(12,4) | No link | Dose as written, with its unit. |
| Unit | nvarchar(30) | No link | Unit of measure. Values: MlPerHour, McgPerKgPerMin, MgPerHour, UnitsPerHour, McgPerMin, MgPerKgPerHour. |
| WeightKg | decimal(12,4) | Yes | Patient's weight in kg. |
| RateMlPerHour | decimal(12,4) | No link | Rate in mL per hour. |
| VolumeMl | decimal(12,4) | No link | Volume to give, in mL. |
| Ward | nvarchar(200) | No link | Ward name. |
| PumpSerial | nvarchar(200) | Yes | Serial number of the pump. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Ordered, Sent, Running, Paused, Stopped, Completed, Cancelled. |
| LimitWarning | nvarchar(500) | Yes | Which limit was passed. |
| OverrideReason | nvarchar(500) | Yes | Why a warning was overridden. |
| CheckedBy | nvarchar(200) | Yes | User who checked it. |
| VolumeInfused | decimal(12,4) | No link | Volume given so far, in mL. |
| OrderedAt | datetimeoffset | No link | When it was ordered. |
| OrderedBy | nvarchar(200) | No link | User who ordered it. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| EndedAt | datetimeoffset | Yes | When it ended. |

- Index: PatientId, Status
- Index: PumpSerial
- Unique: Number

**Rules and history.** Number PO000001, PatientId, DrugId, Drug, ConcentrationText, Dose, Unit, WeightKg, RateMlPerHour, VolumeMl, Ward, PumpSerial, Status Ordered/Sent/Running/Paused/Stopped/Completed/Cancelled, LimitWarning, OverrideReason, CheckedBy, VolumeInfused, OrderedAt/By, SentAt, EndedAt

## pump.Pumps

An infusion pump.

Patient information: **No link**. Class `PumpDevice` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Serial | nvarchar(200) | No link | Serial number. |
| Model | nvarchar(200) | No link | Model name. |
| Ward | nvarchar(200) | No link | Ward name. |
| Bed | nvarchar(200) | Yes | Bed name. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| LastSeenAt | datetimeoffset | Yes | When the pump last sent anything. |

- Unique: Serial

**Rules and history.** Serial, Model, Ward, Bed, IsActive, LastSeenAt
