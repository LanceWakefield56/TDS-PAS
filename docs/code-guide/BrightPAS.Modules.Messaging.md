# BrightPAS.Modules.Messaging

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

TDS's own messaging engine (spec 6.2, ADR 0021): every interface, one encrypted message store, queues with retry and dead letters, routes with versioned mappings and translation tables, monitoring and alerts. Built so it can later run on its own server (PAS-INT).

## [Assist.cs](../../src/Modules/BrightPAS.Modules.Messaging/Assist.cs)

| Name | Kind | Note |
|---|---|---|
| SqlSafety | class | Rules that keep the SQL connector to safe, parameterised statements. |
| Redactor | class | Removes patient details before anything is shown to an AI tool: values become shapes (A(4), 9(8)), NHIs and numbers are masked. |
| Finding | record | Returned by Explainer.Explain. |
| Explainer | class | Plain-English explanations of common interface failures. Runs entirely inside BrightPAS (nothing is sent anywhere). |
| McpService | class | MCP access tokens for AI tools (read-only engine status; never message content). |
| AiSettingsEdit | record | Request body for PUT /api/messaging/ai. |
| AiSettingsView | record | Returned by AiAssistService.SettingsAsync. |
| AiAssistService | class | Settings and the de-identified payload for the AI troubleshooting assistant (the HTTP call is made by the web host). |

## [BatchJobs.cs](../../src/Modules/BrightPAS.Modules.Messaging/BatchJobs.cs)

| Name | Kind | Note |
|---|---|---|
| BatchJob | class | 0.52.0 (ADR 0069): a scheduled batch job (extract–transform–load, like an SSIS package): read rows from another database (SQL SELECT) or from spreadsheet/CSV files dropped in a folder, transform each row with a live mapping, and send them to any outbound interface – one message per row, or all rows as one CSV/Excel file. |
| BatchRun | class | One run of a batch job: rows read, sent and rejected (with the first reasons). |
| BatchJobEdit | record | Request body for POST /api/messaging/batch/. |
| BatchJobService | class | Creates, checks and runs scheduled batch jobs. Queries are read-only. |

## [DicomDoc.cs](../../src/Modules/BrightPAS.Modules.Messaging/DicomDoc.cs)

| Name | Kind | Note |
|---|---|---|
| DicomDoc | class | DICOM header as the DICOM JSON model (PS3.18 F). Paths use keywords or tags: PatientName, (0010,0010), 00100010, RequestAttributesSequence[0].RequestedProcedureID or ScheduledProcedureStepSequence[*].Modality. Pixel data is never kept here. |
| DicomConvert | class | Converts between DICOM Part 10 files and the stored DICOM JSON (pixel data and other bulk data are dropped). |

## [FlowService.cs](../../src/Modules/BrightPAS.Modules.Messaging/FlowService.cs)

| Name | Kind | Note |
|---|---|---|
| NodeEdit | record | Input to FlowService.CheckAsync, FlowService.Name and others. |
| EdgeEdit | record | Input to FlowService.CheckAsync and FlowService.Graph. |
| FlowEdit | record | Request body for POST /api/messaging/flows and POST /api/messaging/flows/check. |
| FlowRow | record | Returned by FlowService.FlowsAsync. |
| FlowView | record | Returned by FlowService.FlowAsync, and passed to ModuleSetupService.new. |
| FlowStep | record | One step of a flow run, shown on the canvas in the test harness. |
| FlowOutput | record | Part of FlowRunResult.Outputs. |
| FlowTaskRequest | record | Part of FlowRunResult.Tasks. |
| FlowWaitRequest | record | Part of FlowRunResult.Waits. |
| FlowRunResult | record | Returned by FlowService.TestAsync and FlowService.RunAsync, and passed to FlowService.ApplyAsync. |
| FlowService | class | Visual message flows: build, check, run live and dry-run in the test harness. |
| FlowService.Graph | record | Returned by FlowService.GraphAsync, and passed to FlowService.RunAsync. |

## [MappingEngine.cs](../../src/Modules/BrightPAS.Modules.Messaging/MappingEngine.cs)

| Name | Kind | Note |
|---|---|---|
| IMessageDoc | interface | A message the mapping engine can read and change by path. |
| DocNode | record | Returned by DicomDoc.Tree, DicomDoc.Nodes and others, and passed to Redactor.Walk. |
| MessageDocs | class | Reads and writes messages of every supported format as one kind of document, so mappings work the same way for all. |
| Hl7Doc | class | HL7 v2 message as segments of fields. Paths: SEG-f, SEG-f.c, SEG-f.c.s, SEG[n]-f (nth occurrence, 1-based) or SEG[*]-f. |
| JsonDoc | class | JSON / FHIR document. Paths: a.b.c, a.list[0].b (0-based) or a.list[*].b. |
| TextDoc | class | A message with no structure, handled as plain text. |
| MappingException | class | A mapping rule that cannot be carried out; the text is shown to the user. |
| Translation | record | A translation table in memory for one run. |
| MappingResult | record | Returned by MappingEngine.Run. |
| MappingEngine | class | Runs filters and rules against a message (used for live messages and the designer preview). |
| Hl7Fields | class | Standard names for common HL7 v2.4 segments and fields so the designer shows "PID-5 Patient name" rather than raw positions. |

## [MappingService.cs](../../src/Modules/BrightPAS.Modules.Messaging/MappingService.cs)

| Name | Kind | Note |
|---|---|---|
| EntryEdit | record | Returned by MappingService.ParseCsv, and passed to MappingService.ToCsv. |
| TableEdit | record | Request body for POST /api/messaging/tables. |
| TableRow | record | Returned by MappingService.TablesAsync. |
| TableView | record | Returned by MappingService.TableAsync. |
| NewMappingEdit | record | Request body for POST /api/messaging/mappings. |
| RuleEdit | record | Part of VersionEdit.Rules and VersionView.Rules. |
| FilterEdit | record | Part of NodeEdit.Conditions, VersionEdit.Filters and others. |
| VersionEdit | record | Request body for POST /api/messaging/versions/{id:guid}/draft. |
| MappingRow | record | Returned by MappingService.MappingsAsync. |
| VersionHeader | record | Part of MappingView.Versions. |
| VersionView | record | Returned by MappingService.ViewAsync. |
| MappingView | record | Returned by MappingService.MappingAsync. |
| PreviewResult | record | Returned by MappingService.PreviewAsync. |
| LiveMapping | record | Returned by FlowService.MappingForRunAsync and MappingService.LiveAsync. |
| MappingService | class | Translation tables and versioned mappings (draft → submitted → approved by a second person → live; instant rollback). |

## [MessagingModel.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingModel.cs)

| Name | Kind | Note |
|---|---|---|
| MessagingModule | class | TDS's own messaging engine (spec 6.2, ADR 0021): every interface, one encrypted message store, queues with retry and dead letters, routes with versioned mappings and translation tables, monitoring and alerts. Built so it can later run on its own server (PAS-INT). |
| InterfaceDirection | enum | Choices for Interface.Direction, Message.Direction, InterfaceEdit.Direction. |
| Transport | enum | How messages arrive or leave. Monitored = traffic another BrightPAS module sends itself (HealthLink, SMS, email), recorded here for one view. |
| MessageFormat | enum | Dicom messages are stored as the DICOM JSON model (PS3.18 Annex F) without pixel data. |
| InboundHandler | enum | What BrightPAS does with an inbound message before routing it on. |
| Interface | class | A connection to or from another system. |
| AllowedClient | class | A system or device allowed to connect to a listener: IP address, and for DICOM its AE title (both must match). |
| Flow | class | A message flow drawn on the designer canvas (like a Rhapsody route): an input communication point, then filters, decisions and mappers, ending at one or more output communication points. Messages arriving on the input interface run through every active flow that starts there. |
| NodeKind | enum | Filter = stop unless the conditions match; Decision = Yes/No branches; Mapper = run a mapping; Output = send on an interface; Task = give a person a job to do (0.35.0); Wait = hold the message for a time before the next step (0.35.0). |
| MatchMode | enum | Choices for NodeEdit.Match and FlowNode.Match. |
| FlowNode | class | One step in a workflow drawing. |
| WorkTaskStatus | enum | Choices for WorkTask.Status. |
| WorkTaskPriority | enum | Choices for WorkTask.Priority and TaskEdit.Priority. |
| WorkTask | class | A job for a person (0.35.0): made by a flow's Task step or by staff. Shown to everyone with the role; escalates to another role when overdue. |
| WaitStatus | enum | Choices for FlowWait.Status. |
| FlowWait | class | A message held by a flow's Wait step (0.35.0); the engine carries on from the step after it when the time is up. |
| FlowCondition | class | One condition on a workflow step. |
| EdgeBranch | enum | Choices for EdgeEdit.Branch and FlowEdge.Branch. |
| FlowEdge | class | A line from one workflow step to the next. |
| InterfaceState | class | Where a polling interface is up to (SQL watermark). |
| McpClient | class | An AI tool or agent allowed to query the engine over MCP (read-only; never message content). Only the token's SHA-256 is stored. |
| MessageStatus | enum | Choices for Message.Status. |
| Message | class | One message in or out. Content is encrypted; the SHA-256 is of the plain text. |
| MessageEvent | class | Each step a message went through (received, matched, routed, sent, retried…). |
| MissingCode | enum | Choices for Translation.WhenMissing, TableEdit.WhenMissing, TranslationTable.WhenMissing. |
| TranslationTable | class | Translates codes between systems (sex codes, ethnicity, procedure names, funder codes…). |
| TranslationEntry | class | One code and what it becomes. |
| Mapping | class | A named mapping (e.g. "Awanui ORU → PAS FHIR"). Its versions hold the rules; only the Live version is used. |
| VersionStatus | enum | Choices for MappingVersion.Status. |
| StartFrom | enum | How the output starts: a copy of the input (change only what the rules say) or the template text. |
| MappingVersion | class | A saved version of a message mapping. |
| RuleFunction | enum | Choices for RuleEdit.Function and MappingRule.Function. |
| ConditionOperator | enum | Choices for RuleEdit.ConditionOperator, FilterEdit.Operator, FlowCondition.Operator and others. |
| MappingRule | class | Sets one target field. Source paths: HL7 "PID-5.1", "OBX[*]-5"; JSON "patient.name[0].family". Join takes several sources separated by " + ". |
| FilterRule | class | The message is only passed on when every filter matches (e.g. MSH-9.1 Equals ORU). |
| AlertKind | enum | Choices for Alert.Kind. |
| Alert | class | A warning about an interface that needs attention. |
| MsgSettings | class | Settings for the messaging engine (one row). |
| MsgDbContext | class | Database tables of the Messaging & workflow engine module and how they are stored (keys, lengths, indexes). |
| MsgDbContextFactory | class | Lets the dotnet ef tool create MsgDbContext when a migration is made. Not used when BrightPAS runs. |

## [MessagingService.cs](../../src/Modules/BrightPAS.Modules.Messaging/MessagingService.cs)

| Name | Kind | Note |
|---|---|---|
| ClientEdit | record | Part of InterfaceEdit.AllowedClients and InterfaceRow.AllowedClients. |
| InterfaceEdit | record | Request body for POST /api/messaging/interfaces. |
| InterfaceRow | record | Returned by MessagingService.InterfacesAsync. |
| MessageQuery | record | Input to MessagingService.SearchAsync. |
| MessageRow | record | Returned by MessagingService.SearchAsync, MessagingService.RowsAsync and others, and passed to Explainer.Explain. |
| MessageDetail | record | Returned by MessagingService.GetAsync. |
| AlertRow | record | Returned by MessagingService.AlertsAsync and MessagingService.EvaluateAlertsAsync. |
| SettingsEdit | record | Request body for PUT /api/messaging/settings. |
| MessagingService | class | Interfaces, the message store, routing, the outbound queue, replay, monitoring and alerts. |
| MessageStoreTap | class | Records other modules' traffic in the message store; never throws (recording must not stop a letter or SMS). |

## [TableAndOfficeDocs.cs](../../src/Modules/BrightPAS.Modules.Messaging/TableAndOfficeDocs.cs)

| Name | Kind | Note |
|---|---|---|
| TableDoc | class | 0.51.0 (ADR 0068): rows and columns – CSV/TXT (comma, tab, pipe or semicolon, found from the header line) and Excel sheets (held as CSV text once read). Paths: row[*].Column name (header text, any case) or row[2].#3 (third column); row[*] counts rows. Setting a row or column that does not exist yet adds it. |
| OfficeDocs | class | 0.51.0 (ADR 0068): Excel (.xlsx), Word (.docx) and PDF files in and out of the messaging engine. Files are turned into text when they arrive (Excel → CSV of the first sheet, Word → its text with table cells separated by tabs, PDF → its text layer) and back into a file when sent. Only the .NET zip and XML classes are used – no Office needed on the server. PDF reading and writing are supplied by the web application (PDFsharp/MigraDoc). |

## [TlsSupport.cs](../../src/Modules/BrightPAS.Modules.Messaging/TlsSupport.cs)

| Name | Kind | Note |
|---|---|---|
| TlsSupport | class | TLS for MLLP and DICOM links (0.35.0, ADR 0048). TLS 1.2 or 1.3 only. BrightPAS's own certificate is found by thumbprint in the Windows certificate store (Local Machine › Personal, then Current User › Personal). A partner's certificate can be pinned by thumbprint – needed for self-signed device certificates; otherwise the normal Windows trust check applies. |

## [WorkflowService.cs](../../src/Modules/BrightPAS.Modules.Messaging/WorkflowService.cs)

| Name | Kind | Note |
|---|---|---|
| TaskEdit | record | Request body for POST /api/messaging/tasks. |
| TaskCounts | record | Returned by WorkflowService.CountsAsync. |
| WorkflowService | class | People's tasks (0.35.0, ADR 0048): made by a flow's Task step or by staff. Everyone with the task's role sees it; one person can take it; when it is overdue it moves to the escalation role (once) and is marked escalated. Done and cancelled tasks are kept with who and when. |

## [XmlX12Docs.cs](../../src/Modules/BrightPAS.Modules.Messaging/XmlX12Docs.cs)

| Name | Kind | Note |
|---|---|---|
| XmlDoc | class | XML / HL7 CDA document. Paths are slash-separated element names (namespaces ignored), with [n] (1-based) or [*], and an optional final @attribute: ClinicalDocument/recordTarget/patientRole/id[1]/@extension or component/structuredBody/component[*]/section/title. |
| X12Doc | class | ASC X12 EDI interchange (e.g. 837 claims, 835 remittances). Separators come from the ISA segment. Paths like HL7: NM1-3, NM1[2]-3, CLM-5.1, SV1[*]-2. |

## Tables

- [msg.Alerts](../data-dictionary/msg.md#msgalerts)
- [msg.AllowedClients](../data-dictionary/msg.md#msgallowedclients)
- [msg.BatchJobs](../data-dictionary/msg.md#msgbatchjobs)
- [msg.BatchRuns](../data-dictionary/msg.md#msgbatchruns)
- [msg.Conditions](../data-dictionary/msg.md#msgconditions)
- [msg.Edges](../data-dictionary/msg.md#msgedges)
- [msg.Entries](../data-dictionary/msg.md#msgentries)
- [msg.Events](../data-dictionary/msg.md#msgevents)
- [msg.Filters](../data-dictionary/msg.md#msgfilters)
- [msg.FlowWaits](../data-dictionary/msg.md#msgflowwaits)
- [msg.Flows](../data-dictionary/msg.md#msgflows)
- [msg.Interfaces](../data-dictionary/msg.md#msginterfaces)
- [msg.Mappings](../data-dictionary/msg.md#msgmappings)
- [msg.McpClients](../data-dictionary/msg.md#msgmcpclients)
- [msg.Messages](../data-dictionary/msg.md#msgmessages)
- [msg.Nodes](../data-dictionary/msg.md#msgnodes)
- [msg.Rules](../data-dictionary/msg.md#msgrules)
- [msg.Settings](../data-dictionary/msg.md#msgsettings)
- [msg.States](../data-dictionary/msg.md#msgstates)
- [msg.Tables](../data-dictionary/msg.md#msgtables)
- [msg.Tasks](../data-dictionary/msg.md#msgtasks)
- [msg.Versions](../data-dictionary/msg.md#msgversions)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/devices/records/{id:guid}/file` | DevicesManage | DevicesModule.Id | MessagingService.ContentOf, AnaesthesiaService.FileToEpisodeAsync |
| GET `/api/flow/history` | FlowAny | FlowModule.Id | FlowService.HistoryAsync |
| POST `/api/flow/level` | FlowManage | FlowModule.Id | FlowService.SetAsync |
| POST `/api/integration/in/{code}` | public | MessagingModule.Id | MessagingService.InterfaceByCodeAsync, MessagingService.SecretOf |
| POST `/api/mcp` | public | MessagingModule.Id | McpService.AuthenticateAsync, FlowService.FlowsAsync |
| GET `/api/messaging/ai` | IntegrationManage | MessagingModule.Id | AiAssistService.SettingsAsync |
| PUT `/api/messaging/ai` | IntegrationManage | MessagingModule.Id | AiAssistService.SaveAsync |
| GET `/api/messaging/alerts` | View | MessagingModule.Id | MessagingService.AlertsAsync |
| POST `/api/messaging/alerts/{id:guid}/clear` | Manage | MessagingModule.Id | MessagingService.ClearAlertAsync |
| POST `/api/messaging/batch/` | IntegrationManage | MessagingModule.Id | BatchJobService.SaveAsync |
| POST `/api/messaging/batch/{id:guid}/run` | IntegrationManage | MessagingModule.Id | BatchJobService.RunAsync |
| GET `/api/messaging/dashboard` | View | MessagingModule.Id | MessagingService.InterfacesAsync, MessagingService.AlertsAsync, MessagingService.SearchAsync |
| GET `/api/messaging/flows` | View | MessagingModule.Id | FlowService.FlowsAsync |
| POST `/api/messaging/flows` | Manage | MessagingModule.Id | FlowService.SaveAsync |
| POST `/api/messaging/flows/check` | View | MessagingModule.Id | FlowService.CheckAsync |
| POST `/api/messaging/flows/test` | View | MessagingModule.Id | FlowService.TestAsync |
| GET `/api/messaging/flows/{id:guid}` | View | MessagingModule.Id | FlowService.FlowAsync |
| POST `/api/messaging/flows/{id:guid}/delete` | Manage | MessagingModule.Id | FlowService.DeleteAsync |
| GET `/api/messaging/interfaces` | View | MessagingModule.Id | MessagingService.InterfacesAsync |
| POST `/api/messaging/interfaces` | Manage | MessagingModule.Id | MessagingService.SaveInterfaceAsync |
| POST `/api/messaging/interfaces/{id:guid}/import` | IntegrationManage | MessagingModule.Id | MessagingService.InterfaceAsync, FileImportService.ImportToInterfaceAsync |
| POST `/api/messaging/interfaces/{id:guid}/inject` | Manage | MessagingModule.Id | MessagingService.InterfaceAsync |
| POST `/api/messaging/interfaces/{id:guid}/test` | Manage | MessagingModule.Id | MessagingService.InterfaceAsync |
| GET `/api/messaging/mappings` | View | MessagingModule.Id | MappingService.MappingsAsync |
| POST `/api/messaging/mappings` | Manage | MessagingModule.Id | MappingService.CreateMappingAsync |
| GET `/api/messaging/mappings/{id:guid}` | View | MessagingModule.Id | MappingService.MappingAsync |
| POST `/api/messaging/mappings/{id:guid}/new-draft` | Manage | MessagingModule.Id | MappingService.NewDraftAsync |
| GET `/api/messaging/mcp-clients` | IntegrationManage | MessagingModule.Id | McpService.ClientsAsync |
| POST `/api/messaging/mcp-clients` | IntegrationManage | MessagingModule.Id | McpService.CreateAsync |
| POST `/api/messaging/mcp-clients/{id:guid}/revoke` | IntegrationManage | MessagingModule.Id | McpService.RevokeAsync |
| GET `/api/messaging/messages` | View | MessagingModule.Id | MessagingService.SearchAsync |
| GET `/api/messaging/messages/{id:guid}` | View | MessagingModule.Id | MessagingService.GetAsync |
| POST `/api/messaging/messages/{id:guid}/ai` | IntegrationManage | MessagingModule.Id | AiAssistService.ConnectionAsync, AiAssistService.PayloadAsync, AiAssistService.LogAsync |
| GET `/api/messaging/messages/{id:guid}/ai-preview` | IntegrationManage | MessagingModule.Id | AiAssistService.PayloadAsync, AiAssistService.SettingsAsync |
| GET `/api/messaging/messages/{id:guid}/explain` | MessagingView | MessagingModule.Id | MessagingService.RowAsync, MessagingService.InterfaceAsync |
| POST `/api/messaging/messages/{id:guid}/replay` | Manage | MessagingModule.Id | MessagingService.ReplayAsync, MessagingService.InterfaceAsync, MessagingService.ContentOf |
| POST `/api/messaging/preview` | View | MessagingModule.Id | MappingService.PreviewAsync |
| GET `/api/messaging/settings` | Manage | MessagingModule.Id | MessagingService.SettingsAsync |
| PUT `/api/messaging/settings` | Manage | MessagingModule.Id | MessagingService.SaveSettingsAsync |
| GET `/api/messaging/tables` | View | MessagingModule.Id | MappingService.TablesAsync |
| POST `/api/messaging/tables` | Manage | MessagingModule.Id | MappingService.SaveTableAsync |
| GET `/api/messaging/tables/{id:guid}` | View | MessagingModule.Id | MappingService.TableAsync |
| GET `/api/messaging/tables/{id:guid}/csv` | View | MessagingModule.Id | MappingService.TableAsync |
| POST `/api/messaging/tables/{id:guid}/delete` | Manage | MessagingModule.Id | MappingService.DeleteTableAsync |
| GET `/api/messaging/tasks` | TasksWork | MessagingModule.Id | WorkflowService.ListAsync |
| POST `/api/messaging/tasks` | TasksWork | MessagingModule.Id | UserAdminService.RolesAsync, WorkflowService.CreateAsync |
| GET `/api/messaging/tasks/counts` | TasksWork | MessagingModule.Id | WorkflowService.CountsAsync |
| POST `/api/messaging/tasks/{id:guid}/cancel` | TasksWork | MessagingModule.Id | WorkflowService.FinishAsync |
| POST `/api/messaging/tasks/{id:guid}/done` | TasksWork | MessagingModule.Id | WorkflowService.FinishAsync |
| POST `/api/messaging/tasks/{id:guid}/release` | TasksWork | MessagingModule.Id | WorkflowService.TakeAsync |
| POST `/api/messaging/tasks/{id:guid}/take` | TasksWork | MessagingModule.Id | WorkflowService.TakeAsync |
| POST `/api/messaging/versions/{id:guid}/approve` | Manage | MessagingModule.Id | MappingService.ApproveAsync, MessagingService.SettingsAsync |
| POST `/api/messaging/versions/{id:guid}/draft` | Manage | MessagingModule.Id | MappingService.SaveDraftAsync |
| POST `/api/messaging/versions/{id:guid}/reject` | Manage | MessagingModule.Id | MappingService.RejectAsync |
| POST `/api/messaging/versions/{id:guid}/rollback` | Manage | MessagingModule.Id | MappingService.RollbackAsync |
| POST `/api/messaging/versions/{id:guid}/submit` | Manage | MessagingModule.Id | MappingService.SubmitAsync |
