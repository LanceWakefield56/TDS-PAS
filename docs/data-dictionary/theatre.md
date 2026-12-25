# Schema `theatre`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## theatre.Appointments

A clinic appointment that is not a theatre case: consultation, follow-up, phone call or pre-admission visit.

Patient information: **Yes**. Class `Appointment` in [Theatre.cs](../../src/Modules/BrightPAS.Modules.Theatre/Theatre.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Date | date | No | The date. |
| StartTime | time | No | Start time. |
| DurationMinutes | int | No | Length in minutes. |
| Kind | nvarchar(20) | No | Consultation/FollowUp/PhoneCall/PreAdmission/Other. Values: Consultation, FollowUp, PhoneCall, PreAdmission, Other. |
| ClinicianId | uniqueidentifier | No | Clinician seen (core.Clinicians). |
| LocationId | uniqueidentifier | Yes | The room or location (core.Locations). |
| NoCharge | bit | No | True when it is free. |
| IsTentative | bit | No | True until it is confirmed. |
| Status | nvarchar(20) | No | Booked/Confirmed/Arrived/Completed/Cancelled/DidNotAttend. Values: Booked, Confirmed, Arrived, Completed, Cancelled, DidNotAttend. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |

- Index: ClinicianId, Date
- Index: Date
- Index: LocationId
- Index: PatientId

**Rules and history.** Clinic appointment: PatientId, Date, StartTime, DurationMinutes, Kind (Consultation/FollowUp/PhoneCall/PreAdmission/Other), Clinician, LocationId, NoCharge, IsTentative, Status (Booked/Confirmed/Arrived/Completed/Cancelled/DidNotAttend), CancelReason, Notes, CreatedAt/By.

## theatre.BookingChecks

A completed pre-booking check for a booking (normalised from the old comma-separated list, 0.10.1).

Patient information: **Yes**. Class `BookingCheck` in [Theatre.cs](../../src/Modules/BrightPAS.Modules.Theatre/Theatre.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **BookingId** (key) | uniqueidentifier | No | The theatre booking this belongs to (theatre.Bookings). |
| **ItemKey** (key) | nvarchar(30) | No | Which item on the booking checklist. |
| CheckedAt | datetimeoffset | No | When it was checked. |
| CheckedBy | nvarchar(100) | No | Replaces Bookings.Checklist (comma-separated. |

**Rules and history.** **theatre.BookingChecks** (BookingId, ItemKey) PK; CheckedAt, CheckedBy – replaces Bookings.Checklist (comma-separated). I

## theatre.Bookings

A patient's place on a theatre list.

Patient information: **Yes**. Class `TheatreBooking` in [Theatre.cs](../../src/Modules/BrightPAS.Modules.Theatre/Theatre.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| SessionId | uniqueidentifier | No | Link to theatre.Sessions. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Order | int | No | Position in the list, lowest first. |
| Procedure | nvarchar(300) | No | Procedure name. |
| Laterality | nvarchar(20) | No | NotApplicable/Left/Right/Bilateral. Values: NotApplicable, Left, Right, Bilateral. |
| DurationMinutes | int | No | 5–720. |
| Anaesthetic | nvarchar(20) | No | General/Sedation/Regional/Local/None. Values: General, Sedation, Regional, Local, None. |
| Status | nvarchar(20) | No | Booked → Confirmed → Arrived → InTheatre → Recovery → Discharged; Cancelled/DidNotAttend. Values: Booked, Confirmed, Arrived, InTheatre, Recovery, Discharged, Cancelled, DidNotAttend. |
| StatusAt | datetimeoffset | No | When the status last changed. |
| CancelReason | nvarchar(300) | Yes | Required to cancel. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| IsTentative | bit | No | Booked but not yet confirmed (shown striped on the calendar). |
| Payment | nvarchar(20) | No | NotSet/SelfFunded/Insurer/Acc/HealthNz/NoCharge. Values: NotSet, SelfFunded, Insurer, Acc, HealthNz, NoCharge. |
| DepositNote | nvarchar(200) | Yes | Deposit required (insurance shortfall or self-funding) – amount or note. |
| BilledExternally | bit | No | Office only: entered in the external billing systems (e.g. Incisive and Xero). |
| TheatreIn | time | Yes | When the patient entered theatre. |
| TheatreOut | time | Yes | When the patient left theatre. |
| TraysNeeded | nvarchar(500) | Yes | Instrument trays needed. |
| TraysUsed | nvarchar(500) | Yes | Instrument trays used. |
| LoanItems | nvarchar(500) | Yes | Equipment to borrow. |
| ScopeId | nvarchar(50) | Yes | Endoscope used (traceability). |

- Index: PatientId
- Index: ScopeId
- Index: SessionId

**Rules and history.** SessionId, PatientId, Order, Procedure, Laterality (NotApplicable/Left/Right/Bilateral), DurationMinutes (5–720), Anaesthetic (General/Sedation/Regional/Local/None), Status (Booked → Confirmed → Arrived → InTheatre → Recovery → Discharged; Cancelled/DidNotAttend), StatusAt, CancelReason (required to cancel), Notes, CreatedAt/By. Planned times are calculated (list start + durations + 10-minute turnover).

(0.9.0 additions). IsTentative, Payment (NotSet/SelfFunded/Insurer/Acc/HealthNz/NoCharge), DepositNote, Checklist (comma list: consent, form, estimate, approval, tests, anaesthetic, adult), BilledExternally, TheatreIn, TheatreOut, TraysNeeded, TraysUsed, LoanItems, ScopeId.

## theatre.Sessions

A theatre list: one theatre or procedure room, one date, a time window and the lead clinician.

Patient information: **No link**. Class `TheatreSession` in [Theatre.cs](../../src/Modules/BrightPAS.Modules.Theatre/Theatre.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| LocationId | uniqueidentifier | No | Core.Locations – active Theatre/ProcedureRoom only. → core.Locations. |
| Date | date | No | The date. |
| StartTime | time | No | Start time. |
| EndTime | time | No | End time. |
| Type | nvarchar(20) | No | Surgical/Endoscopy/Mixed. Values: Surgical, Endoscopy, Mixed. |
| SurgeonId | uniqueidentifier | No | Surgeon or endoscopist (core.Clinicians). |
| AnaesthetistId | uniqueidentifier | Yes | Anaesthetist (core.Clinicians), if any. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| IsCancelled | bit | No | True when the list was cancelled. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |

- Index: AnaesthetistId
- Index: Date, LocationId
- Index: LocationId
- Index: SurgeonId, Date

**Rules and history.** Theatre list: LocationId (core.Locations – active Theatre/ProcedureRoom only), LocationName, Date, StartTime, EndTime, Type (Surgical/Endoscopy/Mixed), Surgeon, Anaesthetist, Notes, IsCancelled, CreatedAt/By. No overlapping lists in one room.

## theatre.Templates

A recurring theatre list, e.g. "Dr Hall, Theatre 1, Tuesday 08:00–12:30, every week". Lists are generated from templates for a date range.

Patient information: **No link**. Class `SessionTemplate` in [Theatre.cs](../../src/Modules/BrightPAS.Modules.Theatre/Theatre.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| LocationId | uniqueidentifier | No | The room or location (core.Locations). |
| DayOfWeek | nvarchar(10) | No | Day of the week. Values: Sunday, Monday, Tuesday, Wednesday, Thursday, Friday, Saturday. |
| StartTime | time | No | Start time. |
| EndTime | time | No | End time. |
| Type | nvarchar(20) | No | Surgery, endoscopy or mixed. Values: Surgical, Endoscopy, Mixed. |
| SurgeonId | uniqueidentifier | No | Link to core.Clinicians. |
| AnaesthetistId | uniqueidentifier | Yes | Link to core.Clinicians. |
| EveryWeeks | int | No | 1 = every week, 2 = every second week, … counted from StartsOn. |
| StartsOn | date | No | First date. |
| EndsOn | date | Yes | Last date. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |

- Index: AnaesthetistId
- Index: LocationId
- Index: SurgeonId

**Rules and history.** Recurring list: LocationId, DayOfWeek, StartTime, EndTime, Type, Surgeon, Anaesthetist, EveryWeeks (1–8, counted from StartsOn), StartsOn, EndsOn, IsActive, CreatedAt/By.
