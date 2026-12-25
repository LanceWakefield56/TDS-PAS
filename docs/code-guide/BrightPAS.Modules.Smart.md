# BrightPAS.Modules.Smart

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The AI assistant module. Summarises a patient's record, answers questions about it with the sources shown, and drafts notes and orders for a clinician to check. Works without any AI (built-in summary), with an on-site model, or with a cloud model that only sees de-identified text. The Smart infusion pumps module. A drug library with soft and hard limits, infusion orders worked out to a rate, sent to the pump (HL7 or file) and checked against the library, and pump events read back. The Alarm routing module. Routes alarms from nurse call, pumps and monitors to the right nurse's phone by ward and priority, escalates when nobody answers, and keeps a record of every alarm. The Dispensing cabinets module. Automated dispensing cabinets and pharmacy robots (Omnicell, Pyxis): stock by pocket, removals, returns, waste with a witness, overrides, count discrepancies and refill lists; cabinet files in and patient lists out.

## [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs)

| Name | Kind | Note |
|---|---|---|
| AiAssistModule | class | The AI assistant module. Summarises a patient's record, answers questions about it with the sources shown, and drafts notes and orders for a clinician to check. Works without any AI (built-in summary), with an on-site model, or with a cloud model that only sees de-identified text. |
| PumpsModule | class | The Smart infusion pumps module. A drug library with soft and hard limits, infusion orders worked out to a rate, sent to the pump (HL7 or file) and checked against the library, and pump events read back. |
| AlarmsModule | class | The Alarm routing module. Routes alarms from nurse call, pumps and monitors to the right nurse's phone by ward and priority, escalates when nobody answers, and keeps a record of every alarm. |
| CabinetsModule | class | The Dispensing cabinets module. Automated dispensing cabinets and pharmacy robots (Omnicell, Pyxis): stock by pocket, removals, returns, waste with a witness, overrides, count discrepancies and refill lists; cabinet files in and patient lists out. |
| AssistKind | enum | Choices for AssistRequest.Kind and AssistAsk.Kind. |
| AssistMode | enum | Choices for AssistRequest.Mode, EngineConfig.Mode, AssistSettingsView.Mode and others. |
| AssistStatus | enum | Choices for AssistRequest.Status. |
| AssistRequest | class | One request to the AI assistant with its draft answer and what the clinician decided. Nothing is used until a clinician accepts it. |
| AiaSetting | class | One setting of the AI assistant module: a name and its value. |
| AiaCounter | class | The next reference number of the AI assistant module (one row). |
| AiaDbContext | class | Database tables of the AI assistant module and how they are stored (keys, lengths, indexes). |
| DoseUnit | enum | Choices for DrugEntry.Unit, PumpOrder.Unit, DrugEdit.Unit. |
| PumpOrderStatus | enum | Choices for PumpOrder.Status. |
| DrugEntry | class | A medicine in the pump drug library with its rate limits. |
| PumpDevice | class | An infusion pump. |
| PumpOrder | class | An infusion order sent to a pump. |
| PumpEvent | class | A message from an infusion pump. |
| PumpCounter | class | The next reference number of the Smart infusion pumps module (one row). |
| PumpDbContext | class | Database tables of the Smart infusion pumps module and how they are stored (keys, lengths, indexes). |
| AlarmSource | enum | Choices for AlarmRule.Source, Alarm.Source, AlarmIn.Source and others. |
| AlarmPriority | enum | Choices for AlarmRule.Priority, Alarm.Priority, AlarmIn.Priority and others. |
| AlarmStatus | enum | Choices for Alarm.Status. |
| AlarmRule | class | Who is told about which alarms, and how quickly it escalates. |
| Alarm | class | An alarm from a monitor, pump, nurse call or other device, and who has been told. |
| AlarmDelivery | class | One message sent for an alarm, for the escalation history. |
| AlmCounter | class | The next reference number of the Alarm routing module (one row). |
| AlmDbContext | class | Database tables of the Alarm routing module and how they are stored (keys, lengths, indexes). |
| CabinetVendor | enum | Choices for Cabinet.Vendor and CabinetEdit.Vendor. |
| CabinetAction | enum | Choices for CabinetTransaction.Action and CabinetUse.Action. |
| Cabinet | class | An automated dispensing cabinet on a ward or in theatre. |
| CabinetPocket | class | One pocket or drawer of a cabinet: the medicine it holds and how much. |
| CabinetTransaction | class | One movement at a cabinet: taken, returned, refilled, wasted or counted. |
| AdcDbContext | class | Database tables of the Dispensing cabinets module and how they are stored (keys, lengths, indexes). |
| SmtDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| AiaDbContextFactory | class | Lets the dotnet ef tool create AiaDbContext when a migration is made. Not used when BrightPAS runs. |
| PumpDbContextFactory | class | Lets the dotnet ef tool create PumpDbContext when a migration is made. Not used when BrightPAS runs. |
| AlmDbContextFactory | class | Lets the dotnet ef tool create AlmDbContext when a migration is made. Not used when BrightPAS runs. |
| AdcDbContextFactory | class | Lets the dotnet ef tool create AdcDbContext when a migration is made. Not used when BrightPAS runs. |

## [SmartServices.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartServices.cs)

| Name | Kind | Note |
|---|---|---|
| Sm | class | Small helpers for this project: trimmed text, reference numbers and CSV lines. |
| RecordFact | record | One numbered item from the patient's record that an answer can point to. |
| CatalogueItem | record | Returned by RecordDigest.CatalogueAsync, and passed to IAssistEngine.AskAsync. |
| AssistAsk | record | Input to AiAssistantService.AskAsync. |
| EngineConfig | record | Returned by AiAssistantService.ConfigAsync, and passed to IAssistEngine.AskAsync. |
| EngineAnswer | record | Returned by IAssistEngine.AskAsync and NoAssistEngine.AskAsync. |
| AssistSettingsView | record | Returned by AiAssistantService.SettingsAsync. |
| AssistSettingsEdit | record | Request body for PUT /api/aiassist/settings. |
| AssistDecision | record | Request body for POST /api/aiassist/requests/{id:guid}/decide. |
| IAssistEngine | interface | Sends the record and the ask to an on-site or cloud language model. The web host supplies the real one (it de-identifies for the cloud). |
| NoAssistEngine | class | Used when no AI engine is set up: the assistant answers from built-in rules only. |
| AiAssistantService | class | AI assistant (0.83.0, ADR 0100). Every answer is a draft that points to the record items it rests on ([n]); a clinician accepts, edits or rejects it, and every request is kept. The built-in engine uses no AI at all: it sorts and quotes the record. On-site and cloud engines get the same numbered record; the cloud only ever sees de-identified text (done by the web host before sending). |
| AiAssistantService.Usage | record | Returned by AiAssistantService.UsageAsync. |
| DrugEdit | record | Request body for POST /api/pumps/library. |
| PumpEdit | record | Request body for POST /api/pumps/devices. |
| PumpOrderEdit | record | Request body for POST /api/pumps/orders. |
| PumpCheck | record | Returned by PumpService.Check. |
| AlarmIn | record | Request body for POST /api/alarms/raise. |
| IAlarmSink | interface | Where pump alarms go: the alarm routing module when it is licensed, otherwise nowhere. |
| NoAlarmSink | class | Used when no other module listens for alarms: does nothing. |
| PumpService | class | Smart infusion pumps (0.83.0, ADR 0100). Orders are worked out to a rate from the drug library entry (concentration and dose unit) and checked against its limits: past a hard limit the order is refused; past a soft limit it needs a reason and a second person's check. "Send" makes the HL7 programming message (IHE PCD-03 style) for the pump gateway, or a file; pump events come back as HL7 lines or a file and are checked against the order (a different rate raises an alarm). |
| AlarmRuleEdit | record | Request body for POST /api/alarms/rules. |
| AlarmService | class | Alarm routing (0.83.0, ADR 0100). An alarm from nurse call, a pump, a monitor or a bed is matched to the most specific rule (source, ward, words in the alarm type) and sent to the first person or role; if nobody acknowledges in time it goes to the second, then the third. Alarms with no rule show on the ward board as "No route". Phones get alarms through the staff app's "My alarms" list. |
| AlarmService.Stat | record | Returned by AlarmService.StatsAsync. |
| CabinetEdit | record | Request body for POST /api/cabinets. |
| PocketEdit | record | Request body for POST /api/cabinets/pockets. |
| CabinetUse | record | Request body for POST /api/cabinets/use. |
| CabinetService | class | Automated dispensing cabinets and pharmacy robots (0.83.0, ADR 0100). Stock is kept per pocket. Removals are for a patient; an override (taking a medicine before pharmacy has checked the order) needs a reason and is reviewed by pharmacy. Waste of a controlled drug needs a witness who is someone else. A count that doesn't match is a discrepancy for pharmacy to resolve. Cabinet transaction files are read in (duplicates skipped) and a patient medicines list goes out to the cabinet. |

## Tables

- [adc.Cabinets](../data-dictionary/adc.md#adccabinets)
- [adc.Pockets](../data-dictionary/adc.md#adcpockets)
- [adc.Transactions](../data-dictionary/adc.md#adctransactions)
- [aia.Counter](../data-dictionary/aia.md#aiacounter)
- [aia.Requests](../data-dictionary/aia.md#aiarequests)
- [aia.Settings](../data-dictionary/aia.md#aiasettings)
- [alm.Alarms](../data-dictionary/alm.md#almalarms)
- [alm.Counter](../data-dictionary/alm.md#almcounter)
- [alm.Deliveries](../data-dictionary/alm.md#almdeliveries)
- [alm.Rules](../data-dictionary/alm.md#almrules)
- [pump.Counter](../data-dictionary/pump.md#pumpcounter)
- [pump.Events](../data-dictionary/pump.md#pumpevents)
- [pump.Library](../data-dictionary/pump.md#pumplibrary)
- [pump.Orders](../data-dictionary/pump.md#pumporders)
- [pump.Pumps](../data-dictionary/pump.md#pumppumps)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/aiassist/ask` | AiaUse | AiAssistModule.Id | AiAssistantService.AskAsync |
| GET `/api/aiassist/patients/{id:guid}` | AiaUse | AiAssistModule.Id | AiAssistantService.ForPatientAsync |
| POST `/api/aiassist/requests/{id:guid}/decide` | AiaUse | AiAssistModule.Id | AiAssistantService.DecideAsync |
| GET `/api/aiassist/settings` | AiaManage | AiAssistModule.Id | AiAssistantService.SettingsAsync |
| PUT `/api/aiassist/settings` | AiaManage | AiAssistModule.Id | AiAssistantService.SaveSettingsAsync |
| GET `/api/aiassist/status` | AiaAny | AiAssistModule.Id | AiAssistantService.SettingsAsync |
| GET `/api/aiassist/usage` | AiaManage | AiAssistModule.Id | AiAssistantService.UsageAsync |
| GET `/api/alarms/board` | AlmBoard | AlarmsModule.Id | AlarmService.BoardAsync |
| POST `/api/alarms/escalate` | AlmManage | AlarmsModule.Id | AlarmService.EscalateDueAsync |
| POST `/api/alarms/import` | AlmManage | AlarmsModule.Id | AlarmService.ImportAsync |
| GET `/api/alarms/mine` | AlmAny | AlarmsModule.Id | AlarmService.MineAsync |
| POST `/api/alarms/raise` | AlmManage | AlarmsModule.Id | AlarmService.RaiseAsync |
| GET `/api/alarms/rules` | AlmAny | AlarmsModule.Id | AlarmService.RulesAsync |
| POST `/api/alarms/rules` | AlmManage | AlarmsModule.Id | AlarmService.SaveRuleAsync |
| GET `/api/alarms/stats` | AlmBoard | AlarmsModule.Id | AlarmService.StatsAsync |
| POST `/api/alarms/{id:guid}/ack` | AlmAny | AlarmsModule.Id | AlarmService.AckAsync |
| POST `/api/alarms/{id:guid}/clear` | AlmAny | AlarmsModule.Id | AlarmService.ClearAsync |
| GET `/api/alarms/{id:guid}/deliveries` | AlmBoard | AlarmsModule.Id | AlarmService.DeliveriesAsync |
| GET `/api/cabinets` | AdcAny | CabinetsModule.Id | CabinetService.CabinetsAsync |
| POST `/api/cabinets` | AdcManage | CabinetsModule.Id | CabinetService.SaveCabinetAsync |
| GET `/api/cabinets/exceptions` | AdcManage | CabinetsModule.Id | CabinetService.ExceptionsAsync |
| POST `/api/cabinets/import` | AdcManage | CabinetsModule.Id | CabinetService.ImportAsync |
| POST `/api/cabinets/pockets` | AdcManage | CabinetsModule.Id | CabinetService.SavePocketAsync |
| GET `/api/cabinets/refill` | AdcAny | CabinetsModule.Id | CabinetService.RefillAsync |
| POST `/api/cabinets/transactions/{id:guid}/review` | AdcManage | CabinetsModule.Id | CabinetService.ReviewAsync |
| POST `/api/cabinets/use` | AdcUse | CabinetsModule.Id | CabinetService.RecordAsync |
| GET `/api/cabinets/{id:guid}/history` | AdcAny | CabinetsModule.Id | CabinetService.HistoryAsync |
| GET `/api/cabinets/{id:guid}/pockets` | AdcAny | CabinetsModule.Id | CabinetService.PocketsAsync |
| GET `/api/pumps/devices` | PumpAny | PumpsModule.Id | PumpService.PumpsAsync |
| POST `/api/pumps/devices` | PumpManage | PumpsModule.Id | PumpService.SavePumpAsync |
| POST `/api/pumps/events/import` | PumpManage | PumpsModule.Id | PumpService.ImportEventsAsync |
| GET `/api/pumps/library` | PumpAny | PumpsModule.Id | PumpService.LibraryAsync |
| POST `/api/pumps/library` | PumpManage | PumpsModule.Id | PumpService.SaveDrugAsync |
| POST `/api/pumps/library/import` | PumpManage | PumpsModule.Id | PumpService.ImportLibraryAsync |
| GET `/api/pumps/orders` | PumpAny | PumpsModule.Id | PumpService.OrdersAsync |
| POST `/api/pumps/orders` | PumpOrder | PumpsModule.Id | PumpService.OrderAsync |
| POST `/api/pumps/orders/check` | PumpOrder | PumpsModule.Id | PumpService.LibraryAsync |
| POST `/api/pumps/orders/{id:guid}/end` | PumpRun | PumpsModule.Id | PumpService.EndAsync |
| GET `/api/pumps/orders/{id:guid}/events` | PumpAny | PumpsModule.Id | PumpService.EventsAsync |
| POST `/api/pumps/orders/{id:guid}/send` | PumpRun | PumpsModule.Id | PumpService.SendAsync |
