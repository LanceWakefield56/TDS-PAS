# Schema `sapp`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## sapp.Conversations

A message thread between staff.

Patient information: **Yes**. Class `Conversation` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Subject | nvarchar(200) | No | Subject line. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| LastAt | datetimeoffset | No | When the last message was sent. |

- Index: LastAt
- Index: PatientId

**Rules and history.** **sapp.Conversations:** Subject, PatientId, CreatedAt/By, LastAt. **sapp.Members:** ConversationId, UserName (unique per conversation), LastReadAt. **sapp.Messages:** ConversationId, At, By, Text. **R**

## sapp.Members

A person in a staff conversation.

Patient information: **Yes**. Class `ConversationMember` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ConversationId | uniqueidentifier | No | Link to sapp.Conversations. |
| UserName | nvarchar(100) | No | Unique per conversation. |
| LastReadAt | datetimeoffset | Yes | When they last read it. |

- Index: UserName
- Unique: ConversationId, UserName

**Rules and history.** **sapp.Conversations:** Subject, PatientId, CreatedAt/By, LastAt. **sapp.Members:** ConversationId, UserName (unique per conversation), LastReadAt. **sapp.Messages:** ConversationId, At, By, Text. **R**

## sapp.Messages

One message in a staff conversation.

Patient information: **Yes**. Class `StaffMessage` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ConversationId | uniqueidentifier | No | Link to sapp.Conversations. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |
| Text | nvarchar(2000) | No | The wording. |

- Index: ConversationId, At

**Rules and history.** **sapp.Conversations:** Subject, PatientId, CreatedAt/By, LastAt. **sapp.Members:** ConversationId, UserName (unique per conversation), LastReadAt. **sapp.Messages:** ConversationId, At, By, Text. **R**

## sapp.OnCall

Who is on call for a team on a date (with a backup for escalation).

Patient information: **No link**. Class `OnCall` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Team | nvarchar(60) | No | Team on call. |
| Date | date | No | Unique per team. |
| UserName | nvarchar(100) | No | Sign-in name of the staff member. |
| Backup | nvarchar(100) | Yes | Second person to call. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Index: Date
- Unique: Team, Date

**Rules and history.** **sapp.OnCall:** Team, Date (unique per team), UserName, Backup, UpdatedAt/By. **I**

## sapp.Pages

A page sent to a person or on-call team.

Patient information: **Yes**. Class `Page` in [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Team | nvarchar(60) | No | Team paged. |
| To | nvarchar(100) | No | End of the period, or the value after the change. |
| Priority | nvarchar(12) | No | Routine/Urgent/Emergency. Values: Routine, Urgent, Emergency. |
| Message | nvarchar(500) | No | Message text. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| CallBack | nvarchar(40) | Yes | Number to ring. |
| Status | nvarchar(14) | No | Sent/Acknowledged/Escalated/Cancelled. Values: Sent, Acknowledged, Escalated, Cancelled. |
| SentAt | datetimeoffset | No | When it was sent. |
| SentBy | nvarchar(100) | No | User who sent it. |
| AckAt | datetimeoffset | Yes | When it was accepted. |
| AckBy | nvarchar(100) | Yes | User who accepted it. |
| EscalatedTo | nvarchar(100) | Yes | Who was paged next. |
| EscalatedAt | datetimeoffset | Yes | When it was escalated. |

- Index: PatientId
- Index: Status, SentAt
- Index: To, Status

**Rules and history.** **sapp.Pages:** Team, To, Priority (Routine/Urgent/Emergency), Message, PatientId, CallBack, Status (Sent/Acknowledged/Escalated/Cancelled), SentAt/By, AckAt/By, EscalatedTo/At. **R**
