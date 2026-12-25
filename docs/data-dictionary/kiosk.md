# Schema `kiosk`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## kiosk.CheckIns

A patient's check-in at a kiosk.

Patient information: **Yes**. Class `CheckIn` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| At | datetimeoffset | No | When it happened. |
| Kiosk | nvarchar(100) | No | Name of the kiosk. |
| Detail | nvarchar(300) | No | What was checked in (e.g. "Orthopaedic clinic 10:30"), or why not. |
| Arrived | bit | No | True when the appointment was marked as arrived. |
| PlaceName | nvarchar(100) | Yes | Where the patient was told to go. |

- Index: At
- Index: PatientId, At

**Rules and history.** **kiosk.Places:** Name (unique), Directions, Match (clinic name text), IsActive. **P** · **kiosk.CheckIns:** PatientId, At, Kiosk, Detail, Arrived, PlaceName. **R** · **kiosk.Interpreters:** PatientId, Language, NeededAt, Minutes, For, InPerson, Status (Requested/Booked/Done/Cancelled), Interpreter. **R**

## kiosk.Interpreters

An interpreter booked for a patient.

Patient information: **Yes**. Class `InterpreterBooking` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Language | nvarchar(60) | No | Language. |
| NeededAt | datetimeoffset | No | When it was needed. |
| Minutes | int | No | How many minutes. |
| For | nvarchar(200) | No | What it is for. |
| InPerson | bit | No | True in person, false by phone or video. |
| Status | nvarchar(12) | No | Requested/Booked/Done/Cancelled. Values: Requested, Booked, Done, Cancelled. |
| Interpreter | nvarchar(100) | Yes | Name of the interpreter. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Index: PatientId
- Index: Status, NeededAt

**Rules and history.** **kiosk.Places:** Name (unique), Directions, Match (clinic name text), IsActive. **P** · **kiosk.CheckIns:** PatientId, At, Kiosk, Detail, Arrived, PlaceName. **R** · **kiosk.Interpreters:** PatientId, Language, NeededAt, Minutes, For, InPerson, Status (Requested/Booked/Done/Cancelled), Interpreter. **R**

## kiosk.Places

A place patients can be sent to, with plain directions; Match is part of a clinic name that sends people here.

Patient information: **No link**. Class `Place` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Name | nvarchar(100) | No | Unique. |
| Directions | nvarchar(500) | No | How to get there. |
| Match | nvarchar(100) | Yes | Clinic name text. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Unique: Name

**Rules and history.** **kiosk.Places:** Name (unique), Directions, Match (clinic name text), IsActive. **P** · **kiosk.CheckIns:** PatientId, At, Kiosk, Detail, Arrived, PlaceName. **R** · **kiosk.Interpreters:** PatientId, Language, NeededAt, Minutes, For, InPerson, Status (Requested/Booked/Done/Cancelled), Interpreter. **R**
