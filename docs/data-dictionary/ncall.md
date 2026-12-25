# Schema `ncall`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## ncall.Calls

A nurse call from a bed, and when it was answered.

Patient information: **No link**. Class `NurseCall` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Location | nvarchar(60) | No link | Place, as text. |
| Kind | nvarchar(14) | No link | Call/Bathroom/StaffAssist/Emergency. Values: Call, Bathroom, StaffAssist, Emergency. |
| RaisedAt | datetimeoffset | No link | When it was raised. |
| AnsweredAt | datetimeoffset | Yes | When it was answered. |
| AnsweredBy | nvarchar(100) | Yes | User who answered it. |
| Source | nvarchar(20) | No link | Where it came from. |

- Index: AnsweredAt
- Index: RaisedAt

**Rules and history.** **ncall.Calls:** Location, Kind (Call/Bathroom/StaffAssist/Emergency), RaisedAt, AnsweredAt/By, Source. **I** · **ncall.Tags:** Code (unique), Kind (Staff/Patient/Equipment), Label, PatientId, IsActive, Zone, SeenAt. **I** · **ncall.Sightings:** TagId, Zone, At. **I** · **ncall.Readings:** PatientId, Kind (HeartRate/SpO2/Temperature/RespRate), Value, At, Device, Warning. **R**

## ncall.Readings

A measurement sent by a connected device.

Patient information: **Yes**. Class `Reading` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(20) | No link | Call/Bathroom/StaffAssist/Emergency. |
| Value | decimal(6,1) | No link | The value. |
| At | datetimeoffset | No link | When it happened. |
| Device | nvarchar(60) | Yes | Device name. |
| Warning | nvarchar(200) | Yes | Set when the reading is outside its limits. |

- Index: At
- Index: PatientId, At

**Rules and history.** **ncall.Calls:** Location, Kind (Call/Bathroom/StaffAssist/Emergency), RaisedAt, AnsweredAt/By, Source. **I** · **ncall.Tags:** Code (unique), Kind (Staff/Patient/Equipment), Label, PatientId, IsActive, Zone, SeenAt. **I** · **ncall.Sightings:** TagId, Zone, At. **I** · **ncall.Readings:** PatientId, Kind (HeartRate/SpO2/Temperature/RespRate), Value, At, Device, Warning. **R**

## ncall.Sightings

Where a tracked tag was last seen.

Patient information: **Yes**. Class `Sighting` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | bigint | No link | Primary key. |
| TagId | uniqueidentifier | No link | Link to ncall.Tags. |
| Zone | nvarchar(60) | No link | Area of the building. |
| At | datetimeoffset | No link | When it happened. |

- Index: At
- Index: TagId, At

**Rules and history.** **ncall.Calls:** Location, Kind (Call/Bathroom/StaffAssist/Emergency), RaisedAt, AnsweredAt/By, Source. **I** · **ncall.Tags:** Code (unique), Kind (Staff/Patient/Equipment), Label, PatientId, IsActive, Zone, SeenAt. **I** · **ncall.Sightings:** TagId, Zone, At. **I** · **ncall.Readings:** PatientId, Kind (HeartRate/SpO2/Temperature/RespRate), Value, At, Device, Warning. **R**

## ncall.Tags

A tracking tag on equipment or a person.

Patient information: **Yes**. Class `Tag` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(40) | No link | Unique. |
| Kind | nvarchar(12) | No link | Call/Bathroom/StaffAssist/Emergency. Values: Staff, Patient, Equipment. |
| Label | nvarchar(100) | No link | Label shown on screen. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| Zone | nvarchar(60) | Yes | Area where it was last seen. |
| SeenAt | datetimeoffset | Yes | When the patient was seen. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Index: PatientId
- Unique: Code

**Rules and history.** **ncall.Calls:** Location, Kind (Call/Bathroom/StaffAssist/Emergency), RaisedAt, AnsweredAt/By, Source. **I** · **ncall.Tags:** Code (unique), Kind (Staff/Patient/Equipment), Label, PatientId, IsActive, Zone, SeenAt. **I** · **ncall.Sightings:** TagId, Zone, At. **I** · **ncall.Readings:** PatientId, Kind (HeartRate/SpO2/Temperature/RespRate), Value, At, Device, Warning. **R**
