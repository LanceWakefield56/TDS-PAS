# Schema `lreq`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## lreq.Copies

A copy of a result to be sent to another clinician.

Patient information: **Yes**. Class `ResultCopy` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RequestId | uniqueidentifier | No link | The laboratory request. |
| ReportId | uniqueidentifier | No link | The laboratory report. |
| ToName | nvarchar(150) | No link | Who receives the copy. |
| ToHpi | nvarchar(10) | Yes | Their HPI number. |
| ToEdi | nvarchar(40) | Yes | Their HealthLink address. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Waiting, Sent, Print. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| FileName | nvarchar(200) | Yes | Name of the file as it was given. |

- Index: Status
- Unique: ReportId, ToName

**Rules and history.** RequestId, ReportId, ToName, ToHpi, ToEdi, Status, CreatedAt, SentAt, FileName

## lreq.Destinations

A laboratory that requests are sent to, and how.

Patient information: **No link**. Class `LabDestination` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Short code that identifies the row to users. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Kind | nvarchar(20) | No link | Which kind it is; see the values. Values: Print, Hl7File, HealthLink, OwnLab. |
| Folder | nvarchar(400) | Yes | Drop folder for HL7 files / the HealthLink outbox (a share on the network). |
| ReceivingApp | nvarchar(60) | Yes | Application name in the message. |
| ReceivingFacility | nvarchar(60) | Yes | Facility name in the message. |
| AckFolder | nvarchar(400) | Yes | Folder the laboratory's acknowledgements (HL7 ACK / ORR) come back to – the HealthLink inbox (0.90). Empty = no acknowledgements read. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

**Rules and history.** Code, Name, Kind Print/Hl7File/OwnLab, Folder, ReceivingApp, ReceivingFacility, IsActive

## lreq.Releases

A result a clinician has released for the patient to see in the portal.

Patient information: **Yes**. Class `ResultRelease` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ReportId | uniqueidentifier | No link | The laboratory report. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| ReleasedAt | datetimeoffset | No link | When it was released. |
| ReleasedBy | nvarchar(100) | No link | User who released it. |
| Note | nvarchar(1000) | Yes | A plain-language note for the patient. |

- Index: PatientId
- Unique: ReportId

**Rules and history.** ReportId, PatientId, ReleasedBy/At, Note – what the patient sees in the portal

## lreq.Requests

A request for blood or other tests.

Patient information: **Yes**. Class `LabRequest` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | RQ000001 – printed as a barcode on the form and tubes and sent as the placer order number. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| DestinationId | uniqueidentifier | Yes | The laboratory. |
| SheetId | uniqueidentifier | Yes | The request sheet used. |
| TestsJson | nvarchar(max) | No link | JSON list of SheetItem (what was ticked). |
| Priority | nvarchar(10) | No link | How urgent it is. Values: Routine, Urgent. |
| Fasting | bit | No link | True when the patient must fast. |
| Funding | nvarchar(10) | No link | Who pays; see the values. Values: Public, Private, Acc, Insurer, Overseas. |
| AccClaim | nvarchar(20) | Yes | ACC claim number. |
| InsurerRef | nvarchar(40) | Yes | Insurer's reference. |
| ClinicalNotes | nvarchar(1000) | Yes | Clinical information for the person doing the work. |
| RequesterName | nvarchar(150) | No link | Clinician who asked. |
| RequesterHpi | nvarchar(10) | Yes | Health practitioner index (CPN) of the requester. |
| CopiesJson | nvarchar(max) | No link | JSON list of CopyTo – who else gets the results. |
| Status | nvarchar(12) | No link | Where the record is in its life; see the values. Values: Ready, Sent, Resulted, Cancelled. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| SentFile | nvarchar(200) | Yes | Name of the message file sent. |
| StandingOrderId | uniqueidentifier | Yes | The standing order that made it. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |
| ControlId | nvarchar(40) | Yes | HL7 message control id of the last order sent (MSH-10) – the laboratory's acknowledgement names it (MSA-2). |
| Ack | nvarchar(10) | No link | The laboratory's answer; see the values. Values: None, Accepted, Rejected, Error. |
| AckAt | datetimeoffset | Yes | When the laboratory answered. |
| AckText | nvarchar(500) | Yes | Text of the laboratory's answer. |

- Index: ControlId
- Index: PatientId
- Index: Status, CreatedAt
- Unique: Number

**Rules and history.** Number RQ000001 – also the barcode and HL7 placer number, PatientId, DestinationId, SheetId, TestsJson, Priority, Fasting, Funding Public/Private/Acc/Insurer/Overseas, AccClaim, InsurerRef, ClinicalNotes, RequesterName, RequesterHpi, CopiesJson (up to 5), Status, CreatedBy/At, SentAt, SentFile, StandingOrderId, CancelReason

## lreq.Settings

Settings and next number for laboratory requests (one row).

Patient information: **No link**. Class `LreqSettings` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| NextNumber | int | No link | The next reference number to hand out. |
| Facility | nvarchar(40) | No link | Sending facility code in HL7 messages (e.g. the HealthLink EDI account). |
| DefaultDestinationId | uniqueidentifier | Yes | Laboratory chosen first. |
| MakeDaysAhead | int | No link | Make standing-order requests this many days before they are due. |
| CopiesFolder | nvarchar(400) | Yes | Folder (share) where result copies for GPs are written as HL7 files for HealthLink to deliver; empty = print them. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** one row: NextNumber, Facility, DefaultDestinationId, MakeDaysAhead, CopiesFolder

## lreq.Sheets

A laboratory's own request sheet, imported from a list of tick boxes (section, code, name, tube).

Patient information: **No link**. Class `RequestSheet` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| DestinationId | uniqueidentifier | Yes | The laboratory it belongs to. |
| ItemsJson | nvarchar(max) | No link | JSON list of SheetItem. |
| ImportedFrom | nvarchar(200) | Yes | File it was imported from. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** Code, Name, DestinationId, ItemsJson – section/code/name/tube per test, ImportedFrom, IsActive, UpdatedBy/At

## lreq.StandingOrders

Standing (repeat) order: a request made again every so many days, with a recall when it is due.

Patient information: **Yes**. Class `StandingOrder` in [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Title | nvarchar(150) | No link | Title shown on screen. |
| TestsJson | nvarchar(max) | No link | The tests to repeat (JSON). |
| DestinationId | uniqueidentifier | Yes | The laboratory. |
| EveryDays | int | No link | Days between requests. |
| Remaining | int | No link | How many more times; 0 = until the end date or stopped. |
| NextDue | date | No link | Next date it is due. |
| EndsOn | date | Yes | Last date. |
| Reason | nvarchar(500) | Yes | Reason given by the user. |
| RequesterName | nvarchar(150) | No link | Clinician who asked. |
| RequesterHpi | nvarchar(10) | Yes | The clinician's HPI number. |
| Active | bit | No link | False when no longer used; kept for history and hidden from new work. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| LastMade | date | Yes | Date the last request was made. |

- Index: Active, NextDue
- Index: PatientId

**Rules and history.** Number, PatientId, TestsJson, DestinationId, EveryDays, Remaining, NextDue, EndsOn, Reason, requester, Active, CreatedBy/At, LastMade
