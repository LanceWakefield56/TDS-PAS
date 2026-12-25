# Schema `beds`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## beds.Admissions

A patient's stay on a ward, from planned to discharged.

Patient information: **Yes**. Class `Admission` in [BedsModel.cs](../../src/Modules/BrightPAS.Modules.Beds/BedsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | AD000001…, unique. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Source | nvarchar(20) | No link | Emergency/Elective/Theatre/Clinic/Transfer/Direct. Values: Emergency, Elective, Theatre, Clinic, Transfer, Direct. |
| EdAttendanceId | uniqueidentifier | Yes | ED visit the request came from (Emergency department module), if any. → ed.Attendances. |
| Specialty | nvarchar(100) | No link | Clinical specialty. |
| Consultant | nvarchar(150) | Yes | Specialist in charge. |
| Reason | nvarchar(300) | Yes | Reason given by the user. |
| Needs | nvarchar(200) | Yes | Special needs that affect which bed suits. |
| Status | nvarchar(20) | No link | Requested/Admitted/Discharged/Cancelled. Values: Requested, Admitted, Discharged, Cancelled. |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| WardId | uniqueidentifier | Yes | Link to beds.Wards. |
| BedId | uniqueidentifier | Yes | Link to beds.Beds. |
| AdmittedAt | datetimeoffset | Yes | When it was admitted. |
| AdmittedBy | nvarchar(100) | Yes | User who admitted it. |
| ExpectedDischarge | date | Yes | Date. |
| DischargedAt | datetimeoffset | Yes | When it was discharged. |
| DischargedBy | nvarchar(100) | Yes | User who discharged it. |
| Destination | nvarchar(20) | Yes | Home/OtherHospital/CareFacility/Hospice/SelfDischarge/Died/Other. Values: Home, OtherHospital, CareFacility, Hospice, SelfDischarge, Died, Other. |
| DischargeNote | nvarchar(1000) | Yes | Note written at discharge. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |

- Index: AdmittedAt
- Index: BedId
- Index: DischargedAt
- Index: EdAttendanceId
- Index: PatientId
- Index: Status, RequestedAt
- Index: WardId
- Unique: Number

**Rules and history.** **beds.Admissions:** Number (AD000001…, unique), PatientId, Source (Emergency/Elective/Theatre/Clinic/Transfer/Direct), EdAttendanceId (ED visit, optional), Specialty, Consultant, Reason, Needs, Status (Requested/Admitted/Discharged/Cancelled), RequestedAt/By, WardId, BedId, AdmittedAt/By, ExpectedDischarge (date), DischargedAt/By, Destination (Home/OtherHospital/CareFacility/Hospice/SelfDischarge/Died/Other), DischargeNote, CancelReason.

## beds.Beds

A bed and its state now.

Patient information: **No link**. Class `Bed` in [BedsModel.cs](../../src/Modules/BrightPAS.Modules.Beds/BedsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| WardId | uniqueidentifier | No link | Link to beds.Wards. |
| Code | nvarchar(20) | No link | Unique per ward. |
| Features | nvarchar(200) | Yes | e.g. "Single room, Isolation, Bariatric". |
| State | nvarchar(20) | No link | Available/Occupied/Cleaning/Closed. Values: Available, Occupied, Cleaning, Closed. |
| ClosedReason | nvarchar(200) | Yes | Why the bed is closed. |
| StateSince | datetimeoffset | Yes | When it entered this state. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| SortOrder | int | No link | Position in lists, lowest first. |

- Unique: WardId, Code

**Rules and history.** **beds.Beds:** WardId, Code (unique per ward), Features, State (Available/Occupied/Cleaning/Closed), ClosedReason, StateSince, IsActive, SortOrder.

## beds.Moves

Each time a patient goes into a bed (admission or move) – the ADT history.

Patient information: **Yes**. Class `BedMove` in [BedsModel.cs](../../src/Modules/BrightPAS.Modules.Beds/BedsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| AdmissionId | uniqueidentifier | No link | Link to beds.Admissions. |
| FromBedId | uniqueidentifier | Yes | Null on admission. → beds.Beds. |
| ToBedId | uniqueidentifier | No link | Link to beds.Beds. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |
| Reason | nvarchar(300) | Yes | The ADT history. |

- Index: AdmissionId
- Index: FromBedId
- Index: ToBedId

**Rules and history.** **beds.Moves:** AdmissionId, FromBedId (null on admission), ToBedId, At, By, Reason – the ADT history.

## beds.Settings

Settings and next admission number for bed management (one row).

Patient information: **No link**. Class `BedsSettings` in [BedsModel.cs](../../src/Modules/BrightPAS.Modules.Beds/BedsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| NextNumber | int | No link | The next reference number to hand out. |
| RequestWaitHours | int | No link | A bed request waiting longer than this is flagged on the board. |
| OccupancyWarnPercent | int | No link | Occupancy at or above this percent is shown as a warning (85 % is the usual safe level). |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **beds.Settings** (one row): NextNumber, RequestWaitHours (default 4), OccupancyWarnPercent (default 85), UpdatedAt/By.

## beds.Wards

A ward with its beds.

Patient information: **No link**. Class `Ward` in [BedsModel.cs](../../src/Modules/BrightPAS.Modules.Beds/BedsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique, upper case. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| SiteId | uniqueidentifier | Yes | Optional. → core.Sites. |
| Specialty | nvarchar(100) | Yes | Clinical specialty. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| SortOrder | int | No link | Position in lists, lowest first. |

- Index: SiteId
- Unique: Code

**Rules and history.** **beds.Wards:** Code (unique, upper case), Name, SiteId (optional), Specialty, IsActive, SortOrder.
