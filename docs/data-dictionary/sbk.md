# Schema `sbk`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## sbk.Bookings

An appointment a patient or rooms booked online.

Patient information: **Yes**. Class `OnlineBooking` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| AppointmentId | uniqueidentifier | No | The appointment made. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Via | nvarchar(10) | No | "patient" or "rooms". |
| By | nvarchar(100) | No | User who did it. |
| At | datetimeoffset | No | When it happened. |

- Index: At

**Rules and history.** AppointmentId, PatientId, Via patient/rooms, By, At

## sbk.Offers

An offer of a free time to a patient on the short-notice list.

Patient information: **Yes**. Class `SlotOffer` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| EntryId | uniqueidentifier | No | The short-notice entry. |
| Slot | nvarchar(200) | No | The time offered, as shown to the patient. |
| SessionId | uniqueidentifier | Yes | The clinic session. |
| Time | time | Yes | The time offered. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |
| Outcome | nvarchar(10) | No | What the result was. Values: Waiting, Accepted, Declined, NoAnswer. |
| AppointmentId | uniqueidentifier | Yes | The appointment made when accepted. |

- Index: EntryId

**Rules and history.** EntryId, Slot, SessionId, Time, By/At, Outcome, AppointmentId

## sbk.OnlineClinics

A clinic opened for online booking.

Patient information: **No link**. Class `OnlineClinic` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **ClinicId** (key) | uniqueidentifier | No | The clinic. |
| ForPatients | bit | No | True when patients can book. |
| ForRooms | bit | No | True when specialists' rooms can book. |
| NewPatients | bit | No | New patients may book (follow-ups always may). |
| DaysAhead | int | No | How many days ahead can be booked. |
| MinNoticeHours | int | No | Shortest notice in hours. |
| Note | nvarchar(300) | Yes | Free-text note. |

**Rules and history.** ClinicId, ForPatients, ForRooms, NewPatients, DaysAhead, MinNoticeHours, Note

## sbk.Settings

Settings for online booking (one row).

Patient information: **No link**. Class `SbkSettings` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| PatientsOn | bit | No | Patients book from the portal (off by default). |
| RoomsOn | bit | No | Specialists' rooms book directly (off by default). |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** one row: PatientsOn, RoomsOn – both off by default

## sbk.ShortNotice

A patient who can come at short notice.

Patient information: **Yes**. Class `ShortNoticeEntry` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Kind | nvarchar(10) | No | Which kind it is; see the values. Values: Clinic, Theatre. |
| ClinicId | uniqueidentifier | Yes | The clinic. |
| Surgeon | nvarchar(150) | Yes | Surgeon name. |
| Procedure | nvarchar(200) | Yes | Procedure name. |
| Minutes | int | No | How many minutes. |
| NoticeHours | int | No | How much notice the patient needs (hours). |
| Days | nvarchar(7) | No | Days they can come: digits 1 (Mon) to 7 (Sun). |
| Note | nvarchar(500) | Yes | Free-text note. |
| Status | nvarchar(10) | No | Where the record is in its life; see the values. Values: Waiting, Offered, Booked, Removed. |
| AddedAt | datetimeoffset | No | When it was added. |
| AddedBy | nvarchar(100) | No | User who added it. |
| LastOfferAt | datetimeoffset | Yes | When they were last offered a time. |

- Index: PatientId
- Index: Status, Kind

**Rules and history.** PatientId, Kind Clinic/Theatre, ClinicId, Surgeon, Procedure, Minutes, NoticeHours, Days – weekday digits, Note, Status, AddedBy/At, LastOfferAt
