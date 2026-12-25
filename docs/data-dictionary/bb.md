# Schema `bb`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## bb.Groups

A group and screen sample result (valid 72 hours by default).

Patient information: **Yes**. Class `BbGroup` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BloodGroup | nvarchar(8) | No link | ABO and RhD, e.g. O Pos, AB Neg. |
| AntibodiesFound | bit | No link | True when the antibody screen was positive. |
| Antibodies | nvarchar(200) | Yes | Antibodies found. |
| SampleAt | datetimeoffset | No link | When the sample was taken. |
| ValidUntil | datetimeoffset | No link | +72 h. |
| SpecialRequirements | nvarchar(200) | Yes | For example irradiated or CMV negative. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: PatientId, SampleAt

**Rules and history.** **bb.Groups:** PatientId, BloodGroup (e.g. O Neg), AntibodiesFound, Antibodies, SampleAt, ValidUntil (+72 h), SpecialRequirements, At, By.

## bb.Observations

Observations taken during a transfusion.

Patient information: **Yes**. Class `BbObservation` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| TransfusionId | uniqueidentifier | No link | Link to bb.Transfusions. |
| At | datetimeoffset | No link | When it happened. |
| Stage | nvarchar(12) | No link | Before, 15 minutes, end. |
| Temperature | decimal(4,1) | Yes | Temperature in °C. |
| Pulse | int | Yes | Heart rate per minute. |
| Systolic | int | Yes | Systolic blood pressure in mmHg. |
| RespRate | int | Yes | Breaths per minute. |
| Warnings | nvarchar(300) | Yes | Changes that may mean a reaction. |
| By | nvarchar(100) | No link | User who did it. |

- Index: TransfusionId

**Rules and history.** **bb.Observations:** TransfusionId, At, Stage (Before/15 minutes/Hourly/End), Temperature, Pulse, Systolic, RespRate, Warnings, By.

## bb.Transfusions

One unit of blood given to a patient, with the two-person check.

Patient information: **Yes**. Class `BbTransfusion` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| UnitId | uniqueidentifier | No link | The blood unit. |
| UnitNumber | nvarchar(30) | No link | Donation number on the bag. |
| Product | nvarchar(16) | No link | Blood product, for example red cells. Values: RedCells, Plasma, Platelets, Cryoprecipitate. |
| Indication | nvarchar(300) | No link | Why it was requested or given. |
| Status | nvarchar(10) | No link | Issued/Started/Completed/Stopped/Returned. Values: Issued, Started, Completed, Stopped, Returned. |
| IssuedAt | datetimeoffset | No link | When it was issued. |
| IssuedBy | nvarchar(100) | No link | User who issued it. |
| CheckedBy | nvarchar(100) | Yes | Bedside check: two different staff confirm patient identity against the unit. |
| SecondCheckBy | nvarchar(100) | Yes | Second person who checked patient and unit. |
| StartedAt | datetimeoffset | Yes | When it started. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| VolumeMl | int | Yes | Volume given in mL. |
| Reaction | nvarchar(500) | Yes | Reaction, if any; see the values. |
| Note | nvarchar(500) | Yes | Free-text note. |

- Index: PatientId, IssuedAt
- Index: Status
- Index: UnitId

**Rules and history.** **bb.Transfusions:** PatientId, UnitId, UnitNumber, Product, Indication, Status (Issued/Started/Completed/Stopped/Returned), IssuedAt/By, CheckedBy, SecondCheckBy, StartedAt, EndedAt, VolumeMl, Reaction, Note.

## bb.Units

A unit of blood held in the blood fridge.

Patient information: **Yes**. Class `BbUnit` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| UnitNumber | nvarchar(30) | No link | Donation number from the blood service label (ISBT 128 or local). |
| Product | nvarchar(16) | No link | RedCells/Plasma/Platelets/Cryoprecipitate. Values: RedCells, Plasma, Platelets, Cryoprecipitate. |
| BloodGroup | nvarchar(8) | No link | ABO and RhD group on the bag. |
| Expires | date | No link | When it can no longer be given. |
| Status | nvarchar(12) | No link | Available/Reserved/Issued/Transfused/Returned/Discarded. Values: Available, Reserved, Issued, Transfused, Returned, Discarded. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| Note | nvarchar(300) | Yes | Free-text note. |
| ReceivedAt | datetimeoffset | No link | When BrightPAS received it. |
| ReceivedBy | nvarchar(100) | No link | User who received it. |

- Index: PatientId
- Index: Status, Product
- Unique: UnitNumber

**Rules and history.** **bb.Units:** UnitNumber (unique), Product (RedCells/Plasma/Platelets/Cryoprecipitate), BloodGroup, Expires, Status (Available/Reserved/Issued/Transfused/Returned/Discarded), PatientId, Note, ReceivedAt/By.
