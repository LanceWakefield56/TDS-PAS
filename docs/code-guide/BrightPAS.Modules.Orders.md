# BrightPAS.Modules.Orders

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Orders and decision support (0.69.0, ADR 0086): one place to order tests, imaging, medicines and care (sent on to the laboratory, radiology and pharmacy modules when licensed), order sets, care pathways with variance, and scored assessments for VTE, falls, sepsis and readmission risk that raise alerts. BrightPAS suggests; clinicians decide.

## [DecisionRules.cs](../../src/Modules/BrightPAS.Modules.Orders/DecisionRules.cs)

| Name | Kind | Note |
|---|---|---|
| Question | record | One question on an assessment: a tick box (yes/no) or a number. |
| RuleResult | record | Returned by DecisionRules.Score. |
| DecisionRules | class | The scored assessments (0.69.0, ADR 0086). Simplified from published tools – NICE NG89 VTE risk, the NICE CG161 multifactorial falls screen, NICE NG51 / qSOFA sepsis red flags and the LACE readmission index – so each organisation must check them against its own policy before use. They suggest; the clinician decides. |

## [DecisionService.cs](../../src/Modules/BrightPAS.Modules.Orders/DecisionService.cs)

| Name | Kind | Note |
|---|---|---|
| AssessInput | record | Request body for POST /api/orders/assess. |
| DecisionService | class | Scored assessments and the alerts they raise (0.69.0, ADR 0086). Suggestions only: a clinician acknowledges each alert. |

## [OrderService.cs](../../src/Modules/BrightPAS.Modules.Orders/OrderService.cs)

| Name | Kind | Note |
|---|---|---|
| SetItemInput | record | Part of SetInput.Items. |
| SetInput | record | Request body for POST /api/orders/sets. |
| OrderLine | record | Part of PlaceInput.Lines. |
| PlaceInput | record | Request body for POST /api/orders/place. |
| StepInput | record | Part of PathwayInput.Steps. |
| PathwayInput | record | Request body for POST /api/orders/pathways. |
| StartPathwayInput | record | Request body for POST /api/orders/pathways/start. |
| StepRecordInput | record | Request body for POST /api/orders/patient-pathways/{id:guid}/steps. |
| OrdSettingsInput | record | Request body for PUT /api/orders/settings. |
| OrderService | class | Order sets, orders and care pathways (0.69.0, ADR 0086). Sending on to other modules is done by the web layer (OrdersLink). |

## [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs)

| Name | Kind | Note |
|---|---|---|
| OrdersModule | class | Orders and decision support (0.69.0, ADR 0086): one place to order tests, imaging, medicines and care (sent on to the laboratory, radiology and pharmacy modules when licensed), order sets, care pathways with variance, and scored assessments for VTE, falls, sepsis and readmission risk that raise alerts. BrightPAS suggests; clinicians decide. |
| OrderKind | enum | Choices for SetItemInput.Kind, OrderLine.Kind, OrdSetItem.Kind and others. |
| OrderPriority | enum | Choices for OrderLine.Priority and OrdOrder.Priority. |
| OrderStatus | enum | Choices for OrdOrder.Status. |
| PathwayStatus | enum | Choices for OrdPatientPathway.Status. |
| AssessmentKind | enum | Choices for DecisionRules.Questions, AssessInput.Kind, OrdAssessment.Kind and others. |
| RiskLevel | enum | Choices for RuleResult.Level, OrdAssessment.Level, OrdAlert.Level. |
| OrdSet | class | A named group of orders chosen together, e.g. "Colonoscopy pre-assessment". |
| OrdSetItem | class | One order in an order set. |
| OrdOrder | class | One order for a patient. |
| OrdPathway | class | A care pathway: steps by day, e.g. "Day surgery hip arthroscopy" day 0 mobilise, day 1 phone call. |
| OrdPathwayStep | class | One step of a care pathway. |
| OrdPatientPathway | class | A patient on a pathway. |
| OrdStepRecord | class | A step done, or not done as planned (a variance, with the reason). |
| OrdAssessment | class | A scored risk assessment (VTE, falls, sepsis screen, readmission). |
| OrdAlert | class | A decision-support alert for a patient, until a clinician acknowledges it. |
| OrdSettings | class | Settings and next numbers for orders (one row). |
| OrdDbContext | class | Database tables of the Orders and decision support module and how they are stored (keys, lengths, indexes). |
| OrdDbContextFactory | class | Lets the dotnet ef tool create OrdDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [ord.Alerts](../data-dictionary/ord.md#ordalerts)
- [ord.Assessments](../data-dictionary/ord.md#ordassessments)
- [ord.Orders](../data-dictionary/ord.md#ordorders)
- [ord.PathwaySteps](../data-dictionary/ord.md#ordpathwaysteps)
- [ord.Pathways](../data-dictionary/ord.md#ordpathways)
- [ord.PatientPathways](../data-dictionary/ord.md#ordpatientpathways)
- [ord.SetItems](../data-dictionary/ord.md#ordsetitems)
- [ord.Sets](../data-dictionary/ord.md#ordsets)
- [ord.Settings](../data-dictionary/ord.md#ordsettings)
- [ord.StepRecords](../data-dictionary/ord.md#ordsteprecords)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/orders/alerts` | any | OrdersModule.Id | DecisionService.OpenAlertsAsync |
| POST `/api/orders/alerts/{id:guid}/ack` | OrdAssess | OrdersModule.Id | DecisionService.AcknowledgeAsync |
| POST `/api/orders/assess` | OrdAssess | OrdersModule.Id | DecisionService.AssessAsync |
| GET `/api/orders/assess/prefill` | OrdAssess | OrdersModule.Id | DecisionService.PrefillAsync |
| GET `/api/orders/due` | any | OrdersModule.Id | OrderService.SettingsAsync, DecisionService.LatestAsync |
| GET `/api/orders/meta` | any | OrdersModule.Id | OrderService.SettingsAsync |
| GET `/api/orders/open` | any | OrdersModule.Id | OrderService.OpenAsync |
| GET `/api/orders/pathways` | any | OrdersModule.Id | OrderService.PathwaysAsync |
| POST `/api/orders/pathways` | OrdManage | OrdersModule.Id | OrderService.SavePathwayAsync |
| POST `/api/orders/pathways/start` | OrdOrder | OrdersModule.Id | OrderService.StartPathwayAsync |
| POST `/api/orders/patient-pathways/{id:guid}/complete` | OrdOrder | OrdersModule.Id | OrderService.EndPathwayAsync |
| POST `/api/orders/patient-pathways/{id:guid}/steps` | OrdOrder | OrdersModule.Id | OrderService.RecordStepAsync |
| POST `/api/orders/patient-pathways/{id:guid}/stop` | OrdOrder | OrdersModule.Id | OrderService.EndPathwayAsync |
| GET `/api/orders/patients/{id:guid}` | any | OrdersModule.Id | OrderService.ForPatientAsync, OrderService.PatientPathwaysAsync, DecisionService.AssessmentsAsync |
| POST `/api/orders/place` | OrdOrder | OrdersModule.Id | OrderService.PlaceAsync, OrdersLink.SendAsync, OrderService.ForPatientAsync |
| GET `/api/orders/sets` | any | OrdersModule.Id | OrderService.SetsAsync |
| POST `/api/orders/sets` | OrdManage | OrdersModule.Id | OrderService.SaveSetAsync |
| PUT `/api/orders/settings` | OrdManage | OrdersModule.Id | OrderService.SaveSettingsAsync |
| POST `/api/orders/{id:guid}/cancel` | OrdOrder | OrdersModule.Id | OrderService.EndAsync |
| POST `/api/orders/{id:guid}/done` | OrdOrder | OrdersModule.Id | OrderService.EndAsync |
| GET `/api/prescribing/episodes/{id:guid}/orders` | RxAny | PrescribingModule.Id | OrderService.ForEpisodeAsync |
| POST `/api/prescribing/episodes/{id:guid}/orders` | RxPrescribe | PrescribingModule.Id | OrderService.PrescribeAsync |
| POST `/api/prescribing/orders/{id:guid}/stop` | RxPrescribe | PrescribingModule.Id | OrderService.StopAsync |
