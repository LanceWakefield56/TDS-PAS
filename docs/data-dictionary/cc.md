# Schema `cc`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## cc.Calls

A phone call taken or made by the contact centre.

Patient information: **Yes**. Class `Call` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | Reference number shown to users. |
| Direction | nvarchar(10) | No | Incoming or outgoing. Values: Inbound, Outbound. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| CallerName | nvarchar(150) | No | Name of the caller. |
| Phone | nvarchar(30) | Yes | Phone number. |
| Reason | nvarchar(15) | No | Reason given by the user. Values: Booking, Results, Billing, Clinical, Prescription, Complaint, General. |
| Notes | nvarchar(2000) | No | Free-text notes. |
| Outcome | nvarchar(500) | Yes | What the result was. |
| Status | nvarchar(10) | No | Where the record is in its life; see the values. Values: Open, CallBack, Done. |
| CallBackBy | datetimeoffset | Yes | Time the caller must be rung back by. |
| AssignedTo | nvarchar(100) | Yes | Staff member it is assigned to. |
| Seconds | int | Yes | Length of the call in seconds. |
| At | datetimeoffset | No | When it happened. |
| TakenBy | nvarchar(100) | No | User who taken it. |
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
| **Id** (key) | uniqueidentifier | No | Primary key. |
| CampaignId | uniqueidentifier | No | The campaign. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| To | nvarchar(200) | Yes | End of the period, or the value after the change. |
| Status | nvarchar(12) | No | Waiting, Sent, NoContact, OptedOut, Failed. |
| At | datetimeoffset | Yes | When it happened. |

- Index: CampaignId

**Rules and history.** CampaignId, PatientId, To, Status, At

## cc.Campaigns

A message sent to a group of patients.

Patient information: **No link**. Class `Campaign` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Name | nvarchar(150) | No | Name shown on screen. |
| Channel | nvarchar(10) | No | SMS or email. Values: Sms, Email. |
| Message | nvarchar(1000) | No | Message text; {name} is replaced by the patient's preferred or first name. |
| Audience | nvarchar(500) | No | Which patients receive it. |
| Status | nvarchar(10) | No | Where the record is in its life; see the values. Values: Draft, Sent. |
| Targets | int | No | Number of patients chosen. |
| Sent | int | No | Number sent. |
| Skipped | int | No | Number not sent, for example because they opted out. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| SentBy | nvarchar(100) | Yes | User who sent it. |

**Rules and history.** Name, Channel Sms/Email, Message, Audience, Status Draft/Sent, Targets, Sent, Skipped, CreatedAt/By, SentAt/By

## cc.ChatMessages

One message in a web chat with a patient.

Patient information: **Yes**. Class `ChatMessage` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ThreadId | uniqueidentifier | No | The chat. |
| FromPatient | bit | No | True when the patient wrote it, false for staff. |
| By | nvarchar(150) | No | User who did it. |
| Text | nvarchar(2000) | No | The wording. |
| At | datetimeoffset | No | When it happened. |

- Index: ThreadId, At

**Rules and history.** ThreadId, FromPatient, By, Text, At

## cc.Chats

A web chat between a patient and the contact centre.

Patient information: **Yes**. Class `ChatThread` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| StartedBy | nvarchar(150) | No | Who wrote from the portal: the patient or a proxy (by name). |
| Topic | nvarchar(150) | No | What the patient chose as the topic. |
| Status | nvarchar(10) | No | Where the record is in its life; see the values. Values: Waiting, Open, Closed. |
| AssignedTo | nvarchar(100) | Yes | Staff member it is assigned to. |
| StartedAt | datetimeoffset | No | When it started. |
| LastAt | datetimeoffset | No | When the last message was sent. |
| ClosedAt | datetimeoffset | Yes | When it was closed. |

- Index: PatientId
- Index: Status, LastAt

**Rules and history.** PatientId, StartedBy, Topic, Status Waiting/Open/Closed, AssignedTo, StartedAt, LastAt, ClosedAt

## cc.Counter

The next reference number of the Patient contact centre module (one row).

Patient information: **No link**. Class `CcCounter` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Next | int | No | The next reference number to hand out. |
