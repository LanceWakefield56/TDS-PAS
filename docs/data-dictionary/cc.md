# Schema `cc`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## cc.Calls

A phone call taken or made by the contact centre.

Patient information: **Yes**. Class `Call` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Reference number shown to users. |
| Direction | nvarchar(10) | No link | Incoming or outgoing. Values: Inbound, Outbound. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| CallerName | nvarchar(150) | No link | Name of the caller. |
| Phone | nvarchar(30) | Yes | Phone number. |
| Reason | nvarchar(15) | No link | Reason given by the user. Values: Booking, Results, Billing, Clinical, Prescription, Complaint, General. |
| Notes | nvarchar(2000) | No link | Free-text notes. |
| Outcome | nvarchar(500) | Yes | What the result was. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Open, CallBack, Done. |
| CallBackBy | datetimeoffset | Yes | Time the caller must be rung back by. |
| AssignedTo | nvarchar(100) | Yes | Staff member it is assigned to. |
| Seconds | int | Yes | Length of the call in seconds. |
| At | datetimeoffset | No link | When it happened. |
| TakenBy | nvarchar(100) | No link | User who taken it. |
| ClosedAt | datetimeoffset | Yes | When it was closed. |
| ClosedBy | nvarchar(100) | Yes | User who closed it. |

- Index: PatientId
- Index: Status, At
- Unique: Number

**Rules and history.** Number, Direction, PatientId, CallerName, Phone, Reason Booking/Results/Billing/Clinical/Prescription/Complaint/General, Notes, Outcome, Status Open/CallBack/Done, CallBackBy, AssignedTo, Seconds, At, TakenBy, ClosedAt/By

## cc.CampaignTargets

One person in a message campaign and whether it was sent.

Patient information: **Yes**. Class `CampaignTarget` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| CampaignId | uniqueidentifier | No link | The campaign. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| To | nvarchar(200) | Yes | End of the period, or the value after the change. |
| Status | nvarchar(12) | No link | Waiting, Sent, NoContact, OptedOut, Failed. |
| At | datetimeoffset | Yes | When it happened. |

- Index: CampaignId

**Rules and history.** CampaignId, PatientId, To, Status, At

## cc.Campaigns

A message sent to a group of patients.

Patient information: **No link**. Class `Campaign` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Channel | nvarchar(10) | No link | SMS or email. Values: Sms, Email. |
| Message | nvarchar(1000) | No link | Message text; {name} is replaced by the patient's preferred or first name. |
| Audience | nvarchar(500) | No link | Which patients receive it. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Draft, Sent. |
| Targets | int | No link | Number of patients chosen. |
| Sent | int | No link | Number sent. |
| Skipped | int | No link | Number not sent, for example because they opted out. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| SentBy | nvarchar(100) | Yes | User who sent it. |

**Rules and history.** Name, Channel Sms/Email, Message, Audience, Status Draft/Sent, Targets, Sent, Skipped, CreatedAt/By, SentAt/By

## cc.ChatMessages

One message in a web chat with a patient.

Patient information: **Yes**. Class `ChatMessage` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ThreadId | uniqueidentifier | No link | The chat. |
| FromPatient | bit | No link | True when the patient wrote it, false for staff. |
| By | nvarchar(150) | No link | User who did it. |
| Text | nvarchar(2000) | No link | The wording. |
| At | datetimeoffset | No link | When it happened. |

- Index: ThreadId, At

**Rules and history.** ThreadId, FromPatient, By, Text, At

## cc.Chats

A web chat between a patient and the contact centre.

Patient information: **Yes**. Class `ChatThread` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| StartedBy | nvarchar(150) | No link | Who wrote from the portal: the patient or a proxy (by name). |
| Topic | nvarchar(150) | No link | What the patient chose as the topic. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Waiting, Open, Closed. |
| AssignedTo | nvarchar(100) | Yes | Staff member it is assigned to. |
| StartedAt | datetimeoffset | No link | When it started. |
| LastAt | datetimeoffset | No link | When the last message was sent. |
| ClosedAt | datetimeoffset | Yes | When it was closed. |

- Index: PatientId
- Index: Status, LastAt

**Rules and history.** PatientId, StartedBy, Topic, Status Waiting/Open/Closed, AssignedTo, StartedAt, LastAt, ClosedAt

## cc.Counter

The next reference number of the Patient contact centre module (one row).

Patient information: **No link**. Class `CcCounter` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |
