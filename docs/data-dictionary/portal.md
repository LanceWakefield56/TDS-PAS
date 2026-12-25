# Schema `portal`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## portal.Access

A patient's secure portal link (the token is only ever stored as a SHA-256 hash). The patient also confirms their date of birth.

Patient information: **Yes**. Class `PortalAccess` in [Portal.cs](../../src/Modules/BrightPAS.Modules.Portal/Portal.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| TokenHash | nvarchar(64) | No link | SHA-256; token never stored. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| ExpiresAt | datetimeoffset | No link | When it stops being valid. |
| RevokedAt | datetimeoffset | Yes | When it was revoked. |
| RevokedBy | nvarchar(100) | Yes | User who revoked it. |
| FailedAttempts | int | No link | Wrong tries since the last success. |
| LockedUntil | datetimeoffset | Yes | Locked until this time after too many wrong tries. |
| LastUsedAt | datetimeoffset | Yes | When it was last used. |
| UploadsToday | int | No link | Files uploaded today. |
| UploadDay | date | Yes | The day the count is for. |

- Index: PatientId
- Unique: TokenHash

**Rules and history.** / portal.Requests / portal.Delegates. Access: PatientId, TokenHash (SHA-256; token never stored), CreatedAt/By, ExpiresAt, RevokedAt/By, FailedAttempts, LockedUntil, LastUsedAt, UploadsToday, UploadDay (R). Requests: PatientId, AccessId, Kind, BookingId, Message, Status, CreatedAt, HandledAt/By, Response (R). Delegates: UserName (PA), ClinicianId, CreatedAt/By (I).

## portal.Delegates

A practice assistant (user account) working for a specialist (clinician register) – sees that specialist's patients in the portal.

Patient information: **No link**. Class `Delegate` in [Portal.cs](../../src/Modules/BrightPAS.Modules.Portal/Portal.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| UserName | nvarchar(100) | No link | Sign-in name of the staff member. |
| ClinicianId | uniqueidentifier | No link | The clinician (core.Clinicians). |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: ClinicianId
- Unique: UserName, ClinicianId

## portal.Requests

A request a patient made through the portal.

Patient information: **Yes**. Class `PortalRequest` in [Portal.cs](../../src/Modules/BrightPAS.Modules.Portal/Portal.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| AccessId | uniqueidentifier | No link | Link to portal.Access. |
| Kind | nvarchar(20) | No link | Which kind it is; see the values. Values: ChangeAppointment, Cancel, UpdateDetails, Question, EstimateAccepted. |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| Message | nvarchar(1000) | No link | Message text. |
| Status | nvarchar(15) | No link | Where the record is in its life; see the values. Values: Open, Done, Declined. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| HandledAt | datetimeoffset | Yes | When it was handled. |
| HandledBy | nvarchar(100) | Yes | User who handled it. |
| Response | nvarchar(1000) | Yes | Reply shown to the patient in the portal. |

- Index: AccessId
- Index: BookingId
- Index: PatientId
- Index: Status, CreatedAt
