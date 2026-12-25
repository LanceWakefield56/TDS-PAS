# Schema `roster`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## roster.Leave

Leave taken by a staff member.

Patient information: **No link**. Class `Leave` in [Rostering.cs](../../src/Modules/BrightPAS.Modules.Rostering/Rostering.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StaffId | uniqueidentifier | No link | Link to roster.Staff. |
| From | date | No link | Start of the period, or the value before the change. |
| To | date | No link | End of the period, or the value after the change. |
| Type | nvarchar(20) | No link | Annual/Sick/Training/Parental/Other. Values: Annual, Sick, Training, Parental, Other. |
| Status | nvarchar(20) | No link | Requested/Approved/Declined/Cancelled. Values: Requested, Approved, Declined, Cancelled. |
| Note | nvarchar(300) | Yes | Free-text note. |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |

- Index: StaffId, From

**Rules and history.** StaffId, From, To, Type (Annual/Sick/Training/Parental/Other), Status (Requested/Approved/Declined/Cancelled), Note, RequestedAt/By, DecidedAt/By.

## roster.Roles

0.40.0: the job someone does on a shift (Scrub Nurse, Circulating Nurse, Recovery Nurse…). Admin-editable; seeded with common roles. A roster role never grants access – what a person can see comes only from their account's permissions.

Patient information: **No link**. Class `RosterRole` in [Rostering.cs](../../src/Modules/BrightPAS.Modules.Rostering/Rostering.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(60) | No link | 60, unique. |
| SortOrder | int | No link | Position in lists, lowest first. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Name

**Rules and history.** (0.40.0). Roster roles – the job on a shift (Scrub Nurse, Circulating Nurse, Recovery Nurse…). Admin-editable; seeded with fixed ids (6f1d1a10-0400-4000-8000-0000000000NN). Never grants access.
Columns: Id (PK), Name (60, unique), SortOrder, IsActive. Referenced by roster.Staff.DefaultRosterRoleId, roster.Shifts.RosterRoleId and roster.Templates.RosterRoleId (FK, restrict; indexed).

## roster.Shifts

A shift, or an all-day entry (e.g. office day, study day). Tentative shifts are shown striped.

Patient information: **No link**. Class `Shift` in [Rostering.cs](../../src/Modules/BrightPAS.Modules.Rostering/Rostering.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StaffId | uniqueidentifier | No link | Link to roster.Staff. |
| Date | date | No link | The date. |
| AllDay | bit | No link | True when it covers the whole day. |
| Start | time | Yes | Start time. |
| End | time | Yes | End time. |
| BreakMinutes | int | No link | Unpaid break in minutes. |
| Area | nvarchar(50) | Yes | Where or what: Theatre, Recovery, Endoscopy, CSSD, Reception, Office… |
| SiteId | uniqueidentifier | Yes | Campus the shift is at (blank = the only campus, or not set). → core.Sites. |
| RosterRoleId | uniqueidentifier | Yes | 0.40.0: the job on this shift (null = not set). → roster.Roles. |
| IsTentative | bit | No link | True until the shift is confirmed. |
| Note | nvarchar(300) | Yes | Free-text note. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: Date, StaffId
- Index: RosterRoleId
- Index: SiteId
- Index: StaffId

**Rules and history.** StaffId, Date, AllDay, Start, End, BreakMinutes, Area, IsTentative, Note, CreatedAt/By. No overlapping timed shifts per person.

## roster.Staff

A staff member who can be put on the roster.

Patient information: **No link**. Class `StaffMember` in [Rostering.cs](../../src/Modules/BrightPAS.Modules.Rostering/Rostering.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Unique. |
| Role | nvarchar(30) | No link | Role of the person. Values: Nurse, AnaestheticTechnician, HealthCareAssistant, Reception, Cssd, Administration, Manager, Other. |
| UserName | nvarchar(100) | Yes | Optional link to a BrightPAS account (so staff can see their own shifts and request leave). |
| Colour | int | No link | 0–11. |
| ContractedHours | decimal(5,2) | Yes | Per week. |
| Phone | nvarchar(30) | Yes | Phone number. |
| PayrollCode | nvarchar(50) | Yes | Employee identifier used by payroll (Xero employee / payroll number). |
| EarningsRate | nvarchar(80) | Yes | Xero earnings rate name for rostered hours (default "Ordinary Hours"). |
| DefaultRosterRoleId | uniqueidentifier | Yes | 0.40.0: the roster role new shifts get unless another is chosen. → roster.Roles. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: DefaultRosterRoleId
- Unique: Name

**Rules and history.** Name (unique), Role, UserName (link to BrightPAS account), Colour (0–11), ContractedHours (per week), Phone, IsActive.

(new columns) / roster.Swaps. PayrollCode, EarningsRate (I). Swaps: ShiftId, FromStaffId, ToStaffId, OfferedShiftId, Status (Requested/Accepted/Approved/Declined/Cancelled), Note, RequestedAt/By, AcceptedAt/By, DecidedAt/By, DecisionNote (I).

## roster.Swaps

A shift swap or give-away: requested by the rostered person, accepted by a colleague, approved by the roster manager.

Patient information: **No link**. Class `SwapRequest` in [Rostering.cs](../../src/Modules/BrightPAS.Modules.Rostering/Rostering.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ShiftId | uniqueidentifier | No link | Link to roster.Shifts. |
| FromStaffId | uniqueidentifier | No link | Link to roster.Staff. |
| ToStaffId | uniqueidentifier | Yes | Colleague asked to take the shift; null = offered to anyone. → roster.Staff. |
| OfferedShiftId | uniqueidentifier | Yes | For a straight swap: the colleague's shift that comes back in exchange. → roster.Shifts. |
| Status | nvarchar(15) | No link | Where the record is in its life; see the values. Values: Requested, Accepted, Approved, Declined, Cancelled. |
| Note | nvarchar(300) | Yes | Free-text note. |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| AcceptedAt | datetimeoffset | Yes | When it was accepted. |
| AcceptedBy | nvarchar(100) | Yes | User who accepted it. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |
| DecisionNote | nvarchar(300) | Yes | Note written with the decision. |

- Index: FromStaffId
- Index: OfferedShiftId
- Index: ShiftId
- Index: Status, ShiftId
- Index: ToStaffId

## roster.Templates

A shift that repeats.

Patient information: **No link**. Class `ShiftTemplate` in [Rostering.cs](../../src/Modules/BrightPAS.Modules.Rostering/Rostering.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StaffId | uniqueidentifier | No link | Link to roster.Staff. |
| DayOfWeek | nvarchar(10) | No link | Day of the week. Values: Sunday, Monday, Tuesday, Wednesday, Thursday, Friday, Saturday. |
| AllDay | bit | No link | True when it covers the whole day. |
| Start | time | Yes | Start time. |
| End | time | Yes | End time. |
| BreakMinutes | int | No link | Unpaid break in minutes. |
| Area | nvarchar(50) | Yes | Ward or area. |
| SiteId | uniqueidentifier | Yes | The hospital or site (core.Sites). |
| RosterRoleId | uniqueidentifier | Yes | Link to roster.Roles. |
| EveryWeeks | int | No link | Repeats every this many weeks. |
| StartsOn | date | No link | First date. |
| EndsOn | date | Yes | Last date. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: RosterRoleId
- Index: SiteId
- Index: StaffId

**Rules and history.** Regular shift: StaffId, DayOfWeek, AllDay, Start, End, BreakMinutes, Area, EveryWeeks, StartsOn, EndsOn, IsActive.
