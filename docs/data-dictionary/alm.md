# Schema `alm`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## alm.Alarms

An alarm from a monitor, pump, nurse call or other device, and who has been told.

Patient information: **Yes**. Class `Alarm` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(200) | No link | Reference number shown to users. |
| Source | nvarchar(30) | No link | Where it came from. Values: NurseCall, Pump, Monitor, Bed, Other. |
| Type | nvarchar(200) | No link | Alarm type as the device named it. |
| Ward | nvarchar(200) | No link | Ward name. |
| Bed | nvarchar(200) | Yes | Bed name. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| Device | nvarchar(200) | Yes | Device name. |
| Message | nvarchar(500) | Yes | Message text. |
| Priority | nvarchar(30) | No link | How urgent it is. Values: High, Medium, Low. |
| RuleId | uniqueidentifier | Yes | The routing rule that was used. |
| Level | int | No link | Escalation step reached. |
| SentTo | nvarchar(200) | Yes | Role or user it was last sent to. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Sent, Acknowledged, Escalated, Cleared, NoRoute. |
| RaisedAt | datetimeoffset | No link | When it was raised. |
| LevelAt | datetimeoffset | Yes | When this escalation step began. |
| AckAt | datetimeoffset | Yes | When someone accepted the alarm. |
| AckBy | nvarchar(200) | Yes | User who accepted the alarm. |
| ClearedAt | datetimeoffset | Yes | When it was cleared. |
| ClearedBy | nvarchar(200) | Yes | User who cleared it. |

- Index: Status, RaisedAt
- Unique: Number

**Rules and history.** Number AL000001, Source, Type, Ward, Bed, PatientId, Device, Message, Priority, RuleId, Level, SentTo, Status Sent/Acknowledged/Escalated/Cleared/NoRoute, RaisedAt, LevelAt, AckAt/By, ClearedAt/By

## alm.Counter

The next reference number of the Alarm routing module (one row).

Patient information: **No link**. Class `AlmCounter` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |

## alm.Deliveries

One message sent for an alarm, for the escalation history.

Patient information: **Yes**. Class `AlarmDelivery` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| AlarmId | uniqueidentifier | No link | The alarm. |
| Level | int | No link | Escalation step it was sent at. |
| To | nvarchar(200) | No link | End of the period, or the value after the change. |
| At | datetimeoffset | No link | When it happened. |

- Index: AlarmId

**Rules and history.** AlarmId, Level, To, At

## alm.Rules

Who is told about which alarms, and how quickly it escalates.

Patient information: **No link**. Class `AlarmRule` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| Source | nvarchar(30) | No link | Where it came from. Values: NurseCall, Pump, Monitor, Bed, Other. |
| TypeContains | nvarchar(200) | Yes | Words that must appear in the alarm type (blank = any). |
| Ward | nvarchar(200) | Yes | Ward name (blank = every ward). |
| Priority | nvarchar(30) | No link | How urgent it is. Values: High, Medium, Low. |
| First | nvarchar(200) | No link | Who gets it first, then second, then third: a role name or "user:&lt;user name>". |
| Second | nvarchar(200) | Yes | Told next when the first person does not accept in time. |
| Third | nvarchar(200) | Yes | Role or user:name. |
| EscalateAfterSeconds | int | No link | Seconds to wait before telling the next person. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

**Rules and history.** Name, Source NurseCall/Pump/Monitor/Bed/Other, TypeContains, Ward, Priority High/Medium/Low, First, Second, Third – role or user:name, EscalateAfterSeconds, IsActive, UpdatedAt
