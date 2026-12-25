# Schema `opd`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## opd.Appointments

An outpatient appointment.

Patient information: **Yes**. Class `Appointment` in [OutpatientsModel.cs](../../src/Modules/BrightPAS.Modules.Outpatients/OutpatientsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | OP000001…, unique. |
| SessionId | uniqueidentifier | No | Link to opd.Sessions. |
| ClinicId | uniqueidentifier | No | Link to opd.Clinics. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| StartsAt | datetimeoffset | No | When it starts. |
| Minutes | int | No | How many minutes. |
| Kind | nvarchar(20) | No | New/FollowUp/Procedure. Values: New, FollowUp, Procedure. |
| Mode | nvarchar(20) | No | In person, video or phone. Values: InPerson, Video, Phone. |
| Reason | nvarchar(300) | Yes | Reason given by the user. |
| VideoRoom | nvarchar(64) | Yes | Random room name for a video visit (put into the organisation's video link template). |
| Status | nvarchar(20) | No | Booked/Arrived/InConsult/Completed/DidNotAttend/Cancelled. Values: Booked, Arrived, InConsult, Completed, DidNotAttend, Cancelled. |
| ArrivedAt | datetimeoffset | Yes | When it was arrived. |
| SeenAt | datetimeoffset | Yes | When the patient was seen. |
| SeenBy | nvarchar(100) | Yes | User who the patient was seen it. |
| CompletedAt | datetimeoffset | Yes | When it was finished. |
| CompletedBy | nvarchar(100) | Yes | User who finished it. |
| Outcome | nvarchar(30) | Yes | Discharged/FollowUp/AddedToWaitingList/AdmissionRequested/ReferredOn. Values: Discharged, FollowUp, AddedToWaitingList, AdmissionRequested, ReferredOn. |
| FollowUpWeeks | int | Yes | Weeks until the next visit. |
| OutcomeNote | nvarchar(1000) | Yes | Note about the outcome. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

- Index: ClinicId
- Index: PatientId
- Index: SessionId
- Index: StartsAt
- Index: Status, CompletedAt
- Unique: Number

**Rules and history.** **opd.Appointments:** Number (OP000001…, unique), SessionId, ClinicId, PatientId, StartsAt, Minutes, Kind (New/FollowUp/Procedure), Mode, Reason, VideoRoom, Status (Booked/Arrived/InConsult/Completed/DidNotAttend/Cancelled), ArrivedAt, SeenAt/By, CompletedAt/By, Outcome (Discharged/FollowUp/AddedToWaitingList/AdmissionRequested/ReferredOn), FollowUpWeeks, OutcomeNote, CancelReason, CreatedAt/By, UpdatedAt/By.

## opd.Clinics

An outpatient clinic.

Patient information: **No link**. Class `Clinic` in [OutpatientsModel.cs](../../src/Modules/BrightPAS.Modules.Outpatients/OutpatientsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Code | nvarchar(20) | No | Unique, upper case. |
| Name | nvarchar(100) | No | Name shown on screen. |
| Specialty | nvarchar(100) | No | Clinical specialty. |
| Clinician | nvarchar(150) | Yes | Clinician name. |
| Location | nvarchar(100) | Yes | Place, as text. |
| SiteId | uniqueidentifier | Yes | Optional. → core.Sites. |
| DefaultMode | nvarchar(20) | No | InPerson/Video/Phone. Values: InPerson, Video, Phone. |
| NewMinutes | int | No | Default 30. |
| FollowUpMinutes | int | No | Default 15. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |

- Index: SiteId
- Unique: Code

**Rules and history.** **opd.Clinics:** Code (unique, upper case), Name, Specialty, Clinician, Location, SiteId (optional), DefaultMode (InPerson/Video/Phone), NewMinutes (default 30), FollowUpMinutes (default 15), IsActive.

## opd.Sessions

One clinic on one day.

Patient information: **No link**. Class `ClinicSession` in [OutpatientsModel.cs](../../src/Modules/BrightPAS.Modules.Outpatients/OutpatientsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ClinicId | uniqueidentifier | No | Link to opd.Clinics. |
| Date | date | No | The date. |
| Start | time | No | Start time. |
| End | time | No | End time. |
| Clinician | nvarchar(150) | Yes | Clinician name. |
| Status | nvarchar(20) | No | Open/Cancelled. Values: Open, Cancelled. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |

- Index: ClinicId, Date
- Index: Date

**Rules and history.** **opd.Sessions:** ClinicId, Date, Start, End, Clinician, Status (Open/Cancelled), CancelReason, CreatedAt/By.

## opd.Settings

Settings and next number for outpatients (one row).

Patient information: **No link**. Class `OpdSettings` in [OutpatientsModel.cs](../../src/Modules/BrightPAS.Modules.Outpatients/OutpatientsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| NextNumber | int | No | The next reference number to hand out. |
| VideoUrlTemplate | nvarchar(300) | Yes | The organisation's video service link with {room} where the room name goes, e.g. https://video.example.org/{room}. Empty = video visits can be booked but no link is shown. |
| FollowUpLookAheadDays | int | No | Follow-ups due within this many days are listed (overdue ones always are). |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **opd.Settings** (one row): NextNumber, VideoUrlTemplate (https, contains {room}), FollowUpLookAheadDays (default 28), UpdatedAt/By.
