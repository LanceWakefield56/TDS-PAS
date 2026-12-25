# Schema `sbk`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## sbk.Bookings

An appointment a patient or rooms booked online.

Patient information: **Yes**. Class `OnlineBooking` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| AppointmentId | uniqueidentifier | No link | The appointment made. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Via | nvarchar(10) | No link | "patient" or "rooms". |
| By | nvarchar(100) | No link | User who did it. |
| At | datetimeoffset | No link | When it happened. |

- Index: At

**Rules and history.** AppointmentId, PatientId, Via patient/rooms, By, At

## sbk.Offers

An offer of a free time to a patient on the short-notice list.

Patient information: **Yes**. Class `SlotOffer` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EntryId | uniqueidentifier | No link | The short-notice entry. |
| Slot | nvarchar(200) | No link | The time offered, as shown to the patient. |
| SessionId | uniqueidentifier | Yes | The clinic session. |
| Time | time | Yes | The time offered. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |
| Outcome | nvarchar(10) | No link | What the result was. Values: Waiting, Accepted, Declined, NoAnswer. |
| AppointmentId | uniqueidentifier | Yes | The appointment made when accepted. |

- Index: EntryId

**Rules and history.** EntryId, Slot, SessionId, Time, By/At, Outcome, AppointmentId

## sbk.OnlineClinics

A clinic opened for online booking.

Patient information: **No link**. Class `OnlineClinic` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **ClinicId** (key) | uniqueidentifier | No link | The clinic. |
| ForPatients | bit | No link | True when patients can book. |
| ForRooms | bit | No link | True when specialists' rooms can book. |
| NewPatients | bit | No link | New patients may book (follow-ups always may). |
| DaysAhead | int | No link | How many days ahead can be booked. |
| MinNoticeHours | int | No link | Shortest notice in hours. |
| Note | nvarchar(300) | Yes | Free-text note. |

**Rules and history.** ClinicId, ForPatients, ForRooms, NewPatients, DaysAhead, MinNoticeHours, Note

## sbk.Settings

Settings for online booking (one row).

Patient information: **No link**. Class `SbkSettings` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| PatientsOn | bit | No link | Patients book from the portal (off by default). |
| RoomsOn | bit | No link | Specialists' rooms book directly (off by default). |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** one row: PatientsOn, RoomsOn – both off by default

## sbk.ShortNotice

A patient who can come at short notice.

Patient information: **Yes**. Class `ShortNoticeEntry` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(10) | No link | Which kind it is; see the values. Values: Clinic, Theatre. |
| ClinicId | uniqueidentifier | Yes | The clinic. |
| Surgeon | nvarchar(150) | Yes | Surgeon name. |
| Procedure | nvarchar(200) | Yes | Procedure name. |
| Minutes | int | No link | How many minutes. |
| NoticeHours | int | No link | How much notice the patient needs (hours). |
| Days | nvarchar(7) | No link | Days they can come: digits 1 (Mon) to 7 (Sun). |
| Note | nvarchar(500) | Yes | Free-text note. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Waiting, Offered, Booked, Removed. |
| AddedAt | datetimeoffset | No link | When it was added. |
| AddedBy | nvarchar(100) | No link | User who added it. |
| LastOfferAt | datetimeoffset | Yes | When they were last offered a time. |

- Index: PatientId
- Index: Status, Kind

**Rules and history.** PatientId, Kind Clinic/Theatre, ClinicId, Surgeon, Procedure, Minutes, NoticeHours, Days – weekday digits, Note, Status, AddedBy/At, LastOfferAt
