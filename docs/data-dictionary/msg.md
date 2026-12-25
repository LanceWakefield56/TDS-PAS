# Schema `msg`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## msg.Alerts

A warning about an interface that needs attention.

Patient information: **No link**. Class `Alert` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| InterfaceId | uniqueidentifier | No link | Link to msg.Interfaces. |
| Kind | nvarchar(12) | No link | Which kind it is; see the values. Values: Failures, Silent, Stopped, DeadLetter. |
| Detail | nvarchar(500) | No link | More detail. |
| RaisedAt | datetimeoffset | No link | When it was raised. |
| NotifiedAt | datetimeoffset | Yes | When it was notified. |
| ClearedAt | datetimeoffset | Yes | When it was cleared. |
| ClearedBy | nvarchar(100) | Yes | User who cleared it. |

- Index: InterfaceId, ClearedAt

## msg.AllowedClients

A system or device allowed to connect to a listener: IP address, and for DICOM its AE title (both must match).

Patient information: **No link**. Class `AllowedClient` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| InterfaceId | uniqueidentifier | No link | Link to msg.Interfaces. |
| Address | nvarchar(45) | No link | Postal address. |
| AeTitle | nvarchar(16) | Yes | DICOM name of the sender. |
| Description | nvarchar(100) | Yes | Longer description shown to users. |

- Unique: InterfaceId, Address

## msg.BatchJobs

0.52.0 (ADR 0069): a scheduled batch job (extract–transform–load, like an SSIS package): read rows from another database (SQL SELECT) or from spreadsheet/CSV files dropped in a folder, transform each row with a live mapping, and send them to any outbound interface – one message per row, or all rows as one CSV/Excel file.

Patient information: **No link**. Class `BatchJob` in [BatchJobs.cs](../../src/Modules/BrightPAS.Modules.Messaging/BatchJobs.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| SourceKind | nvarchar(10) | No link | "sql" or "folder". |
| ConnectionInterfaceId | uniqueidentifier | Yes | SQL: the interface whose database connection is used (a SQL query or SQL write interface). |
| SqlText | nvarchar(4000) | Yes | The read-only query to run. |
| FolderPath | nvarchar(400) | Yes | Folder for the file. |
| FileFormat | nvarchar(10) | No link | Format of the file. Values: Hl7v2, Json, Fhir, Text, Dicom, Xml, X12, Csv, Xlsx, Docx, Pdf. |
| MappingId | uniqueidentifier | Yes | Optional live mapping from JSON (each row) to the destination's format. |
| DestinationInterfaceId | uniqueidentifier | No link | Interface the rows are sent to. |
| OneFile | bit | No link | Collect all rows into one CSV/Excel message instead of one message per row. |
| EveryMinutes | int | Yes | Minutes between runs. |
| DailyAt | nvarchar(5) | Yes | Daily run time "HH:mm" in the organisation's time zone (when EveryMinutes is empty). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| NextRunAt | datetimeoffset | Yes | When it runs next. |
| LastRunAt | datetimeoffset | Yes | When it last ran. |
| LastStatus | nvarchar(200) | Yes | Result of the last run. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: IsActive, NextRunAt

## msg.BatchRuns

One run of a batch job: rows read, sent and rejected (with the first reasons).

Patient information: **No link**. Class `BatchRun` in [BatchJobs.cs](../../src/Modules/BrightPAS.Modules.Messaging/BatchJobs.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| JobId | uniqueidentifier | No link | The batch job. |
| StartedAt | datetimeoffset | No link | When it started. |
| FinishedAt | datetimeoffset | Yes | When it finished. |
| RowsRead | int | No link | Rows read. |
| RowsSent | int | No link | Rows sent. |
| RowsRejected | int | No link | Rows rejected. |
| Status | nvarchar(20) | No link | Where the record is in its life; see the values. |
| Detail | nvarchar(2000) | Yes | More detail. |
| StartedBy | nvarchar(100) | No link | User who started it. |

- Index: JobId, StartedAt

## msg.Conditions

One condition on a workflow step.

Patient information: **No link**. Class `FlowCondition` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| NodeId | uniqueidentifier | No link | Link to msg.Nodes. |
| Sequence | int | No link | Position in the list, lowest first. |
| Source | nvarchar(100) | No link | Where it came from. |
| Operator | nvarchar(12) | No link | How the values are compared; see the values. Values: Equals, NotEquals, Contains, StartsWith, IsEmpty, NotEmpty, In. |
| Value | nvarchar(200) | Yes | The value. |

- Index: NodeId, Sequence

## msg.Edges

A line from one workflow step to the next.

Patient information: **No link**. Class `FlowEdge` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| FlowId | uniqueidentifier | No link | Link to msg.Flows. |
| FromNodeId | uniqueidentifier | No link | Link to msg.Nodes. |
| ToNodeId | uniqueidentifier | No link | Link to msg.Nodes. |
| Branch | nvarchar(4) | No link | Which answer follows this line, for example yes or no. Values: Next, Yes, No. |

- Index: FlowId
- Index: FromNodeId, Branch
- Index: ToNodeId

## msg.Entries

One code and what it becomes.

Patient information: **No link**. Class `TranslationEntry` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| TableId | uniqueidentifier | No link | Link to msg.Tables. |
| FromCode | nvarchar(100) | No link | Code received. |
| ToCode | nvarchar(200) | No link | Code used instead. |
| Description | nvarchar(200) | Yes | Longer description shown to users. |

- Unique: TableId, FromCode

## msg.Events

Each step a message went through (received, matched, routed, sent, retried…).

Patient information: **Yes**. Class `MessageEvent` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| MessageId | uniqueidentifier | No link | Link to msg.Messages. |
| At | datetimeoffset | No link | When it happened. |
| Step | nvarchar(30) | No link | Step that was reached. |
| Detail | nvarchar(500) | Yes | More detail. |

- Index: MessageId, At

## msg.Filters

The message is only passed on when every filter matches (e.g. MSH-9.1 Equals ORU).

Patient information: **No link**. Class `FilterRule` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| VersionId | uniqueidentifier | No link | Link to msg.Versions. |
| Sequence | int | No link | Position in the list, lowest first. |
| Source | nvarchar(100) | No link | Where it came from. |
| Operator | nvarchar(12) | No link | How the values are compared; see the values. Values: Equals, NotEquals, Contains, StartsWith, IsEmpty, NotEmpty, In. |
| Value | nvarchar(200) | Yes | The value. |

- Index: VersionId, Sequence

## msg.FlowWaits

A message held by a flow's Wait step (0.35.0); the engine carries on from the step after it when the time is up.

Patient information: **Yes**. Class `FlowWait` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| FlowId | uniqueidentifier | No link | Link to msg.Flows. |
| MessageId | uniqueidentifier | No link | Link to msg.Messages. |
| NodeKey | nvarchar(40) | No link | The workflow step that is waiting. |
| Content | nvarchar(max) | No link | The message being held. |
| Format | nvarchar(10) | No link | Format of the message. Values: Hl7v2, Json, Fhir, Text, Dicom, Xml, X12, Csv, Xlsx, Docx, Pdf. |
| DueAt | datetimeoffset | No link | When it is due. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Waiting, Released, Failed. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| ReleasedAt | datetimeoffset | Yes | When it was released. |

- Index: FlowId
- Index: MessageId
- Index: Status, DueAt

## msg.Flows

A message flow drawn on the designer canvas (like a Rhapsody route): an input communication point, then filters, decisions and mappers, ending at one or more output communication points. Messages arriving on the input interface run through every active flow that starts there.

Patient information: **No link**. Class `Flow` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Description | nvarchar(300) | Yes | Longer description shown to users. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Unique: Name

## msg.Interfaces

A connection to or from another system.

Patient information: **No link**. Class `Interface` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(40) | No link | Short unique code used by other modules and in logs (e.g. "labs-in"). |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Direction | nvarchar(10) | No link | In or out. Values: Inbound, Outbound. |
| Transport | nvarchar(15) | No link | How messages travel; see the values. Values: MllpListen, MllpSend, FolderWatch, FolderWrite, HttpPost, Monitored, DicomListen, HttpReceive, SqlQuery, SqlWrite. |
| Format | nvarchar(10) | No link | Message format; see the values. Values: Hl7v2, Json, Fhir, Text, Dicom, Xml, X12, Csv, Xlsx, Docx, Pdf. |
| Handler | nvarchar(20) | No link | What BrightPAS does with the message. Values: None, LabResults, DeviceObservations, AnaesthesiaRecord. |
| Host | nvarchar(255) | Yes | Name or address of the other system. |
| Port | int | Yes | Network port. |
| FolderPath | nvarchar(260) | Yes | Folder for files. |
| Url | nvarchar(500) | Yes | Web address. |
| AeTitle | nvarchar(16) | Yes | DICOM: BrightPAS's own AE title on this listener (called AE). |
| SqlText | nvarchar(4000) | Yes | SQL: the SELECT (inbound) or INSERT/UPDATE/EXEC (outbound) statement. Values only ever go in as @parameters. The connection string is the encrypted Secret. |
| PollSeconds | int | Yes | SQL inbound: how often to run the query. |
| WatermarkColumn | nvarchar(128) | Yes | SQL inbound: column whose highest value is remembered and passed back as @watermark, so each row is read once. |
| Secret | varbinary(max) | Yes | HttpPost: Authorization header value sent. HttpReceive: the key callers must send (X-BrightPAS-Key). Encrypted. |
| SystemKey | nvarchar(20) | Yes | For Monitored interfaces: which module records here ("healthlink", "sms", "email"). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UseTls | bit | No link | MLLP and DICOM: encrypt the link with TLS 1.2/1.3 (0.35.0). |
| CertificateThumbprint | nvarchar(64) | Yes | TLS: BrightPAS's certificate (thumbprint in the Windows store) – needed for listeners; optional client certificate when sending. |
| PeerThumbprint | nvarchar(64) | Yes | TLS: the partner's certificate thumbprint. Listener: the partner must present it. Sender: only this receiver certificate is accepted (for self-signed devices). |
| AlertAfterFailures | int | No link | Raise an alert after this many failures in a row. |
| SilentAlertHours | int | Yes | Raise an alert when nothing has been received/sent for this many hours (blank = never). |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Unique: Code
- Unique: SystemKey (only rows where [SystemKey] IS NOT NULL)

## msg.Mappings

A named mapping (e.g. "Awanui ORU → PAS FHIR"). Its versions hold the rules; only the Live version is used.

Patient information: **No link**. Class `Mapping` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| SourceFormat | nvarchar(10) | No link | Format received. Values: Hl7v2, Json, Fhir, Text, Dicom, Xml, X12, Csv, Xlsx, Docx, Pdf. |
| TargetFormat | nvarchar(10) | No link | Format made. Values: Hl7v2, Json, Fhir, Text, Dicom, Xml, X12, Csv, Xlsx, Docx, Pdf. |
| Description | nvarchar(300) | Yes | Longer description shown to users. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Unique: Name

## msg.McpClients

An AI tool or agent allowed to query the engine over MCP (read-only; never message content). Only the token's SHA-256 is stored.

Patient information: **No link**. Class `McpClient` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| TokenHash | nvarchar(64) | No link | SHA-256 of the secret link; the link itself is never stored. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| ExpiresAt | datetimeoffset | Yes | When it stops being valid. |
| LastUsedAt | datetimeoffset | Yes | When it was last used. |

- Unique: TokenHash

## msg.Messages

One message in or out. Content is encrypted; the SHA-256 is of the plain text.

Patient information: **Yes**. Class `Message` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| InterfaceId | uniqueidentifier | No link | Link to msg.Interfaces. |
| Direction | nvarchar(10) | No link | In or out. Values: Inbound, Outbound. |
| Status | nvarchar(12) | No link | Where the record is in its life; see the values. Values: Received, Processed, Queued, Sending, Sent, Failed, DeadLetter, Filtered, Recorded, Rejected. |
| MessageType | nvarchar(40) | Yes | Message type, for example ORU^R01. |
| ControlId | nvarchar(64) | Yes | Sender's message id. |
| Reference | nvarchar(64) | Yes | Accession / order / letter number for searching. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| Nhi | nvarchar(10) | Yes | NHI number found in the message. |
| Content | varbinary(max) | No link | The message. |
| Sha256 | nvarchar(64) | No link | SHA-256 of the content, to prove that it has not changed. |
| SizeBytes | int | No link | Size in bytes. |
| Attempts | int | No link | How many times it has been tried. |
| NextAttemptAt | datetimeoffset | Yes | When it is tried again. |
| LastError | nvarchar(500) | Yes | Error message from the last failure. |
| AckCode | nvarchar(4) | Yes | Answer code from the other system. |
| AckText | nvarchar(300) | Yes | Answer text from the other system. |
| ParentId | uniqueidentifier | Yes | The message this one was routed, replayed or resent from. → msg.Messages. |
| FlowId | uniqueidentifier | Yes | The flow that produced this outbound message. → msg.Flows. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CompletedAt | datetimeoffset | Yes | When it was finished. |

- Index: ControlId
- Index: FlowId
- Index: InterfaceId, CreatedAt
- Index: Nhi
- Index: ParentId
- Index: PatientId
- Index: Reference
- Index: Status, NextAttemptAt

## msg.Nodes

One step in a workflow drawing.

Patient information: **No link**. Class `FlowNode` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| FlowId | uniqueidentifier | No link | Link to msg.Flows. |
| Kind | nvarchar(10) | No link | Which kind it is; see the values. Values: Input, Filter, Decision, Mapper, Output, Task, Wait. |
| Label | nvarchar(60) | No link | Label shown on screen. |
| X | int | No link | Left position in the drawing. |
| Y | int | No link | Top position in the drawing. |
| InterfaceId | uniqueidentifier | Yes | Link to msg.Interfaces. |
| MappingId | uniqueidentifier | Yes | Link to msg.Mappings. |
| Match | nvarchar(4) | No link | Whether all or any conditions must be met. Values: All, Any. |
| TaskTitle | nvarchar(200) | Yes | Title of the task made for staff. |
| TaskRole | nvarchar(60) | Yes | Role the task goes to. |
| DueMinutes | int | Yes | Minutes until the task is due. |
| EscalateToRole | nvarchar(60) | Yes | Role told when the task is late. |
| WaitMinutes | int | Yes | Minutes to wait. |

- Index: FlowId
- Index: InterfaceId, Kind
- Index: MappingId

## msg.Rules

Sets one target field. Source paths: HL7 "PID-5.1", "OBX[*]-5"; JSON "patient.name[0].family". Join takes several sources separated by " + ".

Patient information: **No link**. Class `MappingRule` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| VersionId | uniqueidentifier | No link | Link to msg.Versions. |
| Sequence | int | No link | Position in the list, lowest first. |
| Target | nvarchar(100) | No link | Field to fill in. |
| Source | nvarchar(300) | Yes | Where it came from. |
| Function | nvarchar(12) | No link | How the value is changed; see the values. Values: Copy, Constant, Translate, Upper, Lower, Date, Join, Split, Default, Substring, Clear. |
| Argument | nvarchar(300) | Yes | Extra value for the function. |
| TranslationTableId | uniqueidentifier | Yes | Link to msg.Tables. |
| ConditionSource | nvarchar(100) | Yes | Field to test. |
| ConditionOperator | nvarchar(12) | Yes | How the values are compared. Values: Equals, NotEquals, Contains, StartsWith, IsEmpty, NotEmpty, In. |
| ConditionValue | nvarchar(200) | Yes | Value to compare with. |

- Index: TranslationTableId
- Index: VersionId, Sequence

## msg.Settings

Settings for the messaging engine (one row).

Patient information: **No link**. Class `MsgSettings` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| MaxAttempts | int | No link | Outbound attempts before a message goes to the dead-letter list. |
| AlertEmail | nvarchar(254) | Yes | Support contact emailed when an alert is raised (needs the Reminders email sender). |
| RequireSecondApprover | bit | No link | A second person must approve a mapping version before it goes live. |
| AiEnabled | bit | No link | AI troubleshooting assistant (off by default). Only de-identified summaries are sent; switching it on records who approved it and the privacy reference. |
| AiEndpoint | nvarchar(300) | Yes | Web address of the AI service used to suggest mappings. |
| AiModel | nvarchar(100) | Yes | Model name. |
| AiKey | varbinary(max) | Yes | Key for the AI service, encrypted. |
| AiPrivacyReference | nvarchar(300) | Yes | Reference of the privacy assessment. |
| AiApprovedBy | nvarchar(100) | Yes | User who approved AI use. |
| AiApprovedAt | datetimeoffset | Yes | When AI use was approved. |
| NextTaskNumber | int | No link | Tasks T000001… (0.35.0). |

## msg.States

Where a polling interface is up to (SQL watermark).

Patient information: **No link**. Class `InterfaceState` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **InterfaceId** (key) | uniqueidentifier | No link | Link to msg.Interfaces. |
| Watermark | nvarchar(200) | Yes | Last row or time read, so nothing is read twice. |
| LastPolledAt | datetimeoffset | Yes | When it last looked for data. |
| LastRows | int | No link | Rows found last time. |
| LastError | nvarchar(500) | Yes | Error message from the last failure. |

## msg.Tables

Translates codes between systems (sex codes, ethnicity, procedure names, funder codes…).

Patient information: **No link**. Class `TranslationTable` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(80) | No link | Name shown on screen. |
| Description | nvarchar(300) | Yes | Longer description shown to users. |
| WhenMissing | nvarchar(12) | No link | What to do with a code that is not in the table. Values: PassThrough, Blank, UseDefault, Reject. |
| DefaultValue | nvarchar(200) | Yes | Value used when the code is missing. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Unique: Name

## msg.Tasks

A job for a person (0.35.0): made by a flow's Task step or by staff. Shown to everyone with the role; escalates to another role when overdue.

Patient information: **Yes**. Class `WorkTask` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(10) | No link | Reference number shown to users. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| Detail | nvarchar(2000) | Yes | More detail. |
| Role | nvarchar(60) | No link | Role of the person. |
| AssignedTo | nvarchar(100) | Yes | Staff member it is assigned to. |
| Priority | nvarchar(10) | No link | How urgent it is. Values: Normal, Urgent. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Open, Done, Cancelled. |
| DueAt | datetimeoffset | Yes | When it is due. |
| EscalateToRole | nvarchar(60) | Yes | Role told when it is late. |
| EscalatedAt | datetimeoffset | Yes | When it was escalated. |
| EscalatedFrom | nvarchar(60) | Yes | Role it was first given to. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| MessageId | uniqueidentifier | Yes | Link to msg.Messages. |
| FlowId | uniqueidentifier | Yes | Link to msg.Flows. |
| Source | nvarchar(20) | No link | Where it came from. |
| Outcome | nvarchar(500) | Yes | What the result was. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| DoneAt | datetimeoffset | Yes | When it was done. |
| DoneBy | nvarchar(100) | Yes | User who done it. |

- Index: DueAt
- Index: FlowId
- Index: MessageId
- Index: PatientId
- Index: Status, Role
- Unique: Number

## msg.Versions

A saved version of a message mapping.

Patient information: **No link**. Class `MappingVersion` in [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| MappingId | uniqueidentifier | No link | Link to msg.Mappings. |
| Number | int | No link | Reference number shown to users. |
| Status | nvarchar(16) | No link | Where the record is in its life; see the values. Values: Draft, AwaitingApproval, Live, Retired. |
| StartFrom | nvarchar(12) | No link | Whether the output starts empty, from the input or from a template. Values: CopySource, Template. |
| Template | nvarchar(max) | Yes | Starting text of the output. |
| SampleInput | nvarchar(max) | Yes | Synthetic sample message used for the live preview (never real patient data). |
| ChangeNote | nvarchar(300) | Yes | What was changed. |
| EditedBy | nvarchar(100) | No link | User who edited it. |
| EditedAt | datetimeoffset | No link | When it was edited. |
| SubmittedBy | nvarchar(100) | Yes | User who submitted it. |
| SubmittedAt | datetimeoffset | Yes | When it was submitted. |
| ApprovedBy | nvarchar(100) | Yes | User who approved it. |
| ApprovedAt | datetimeoffset | Yes | When it was approved. |

- Index: MappingId, Status
- Unique: MappingId, Number
