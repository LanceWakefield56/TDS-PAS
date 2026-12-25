# BrightPAS.Modules.Services

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Supply and support services (0.65.0, ADR 0082). Ward stores with par levels, counts and requisitions to the central store; porter and cleaning requests with response times (a bed left for cleaning in bed management becomes a cleaning job, and finishing it frees the bed); diet orders with texture and fluid levels and the kitchen's meal list; patient transport bookings and ambulance handovers. Off unless licensed.

## [DietService.cs](../../src/Modules/BrightPAS.Modules.Services/DietService.cs)

| Name | Kind | Note |
|---|---|---|
| DietInput | record | Request body for POST /api/services/diets. |
| DietRow | record | Returned by DietService.CurrentAsync, DietService.ForPatientAsync and others. |
| DietService | class | Diet orders (0.65.0, ADR 0082): one current order per patient, with IDDSI food (3–7) and drink (0–4) levels, allergies from the nurse, and the kitchen's meal list by ward. Allergies typed here are for the kitchen only; the patient's alert list stays the clinical record. |

## [JobService.cs](../../src/Modules/BrightPAS.Modules.Services/JobService.cs)

| Name | Kind | Note |
|---|---|---|
| SvcSettingsInput | record | Request body for PUT /api/services/settings. |
| JobInput | record | Request body for POST /api/services/jobs. |
| JobRow | record | Returned by JobService.ListAsync. |
| JobStats | record | Returned by JobService.StatsAsync. |
| JobService | class | Porter and cleaning jobs (0.65.0, ADR 0082): requested, assigned, started, done; response time is request to start, against the target in settings. Cleaning jobs made from bed management carry the bed; finishing one frees the bed (see Web/Integration/BedCleaningLink.cs). |

## [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs)

| Name | Kind | Note |
|---|---|---|
| ServicesModule | class | Supply and support services (0.65.0, ADR 0082). Ward stores with par levels, counts and requisitions to the central store; porter and cleaning requests with response times (a bed left for cleaning in bed management becomes a cleaning job, and finishing it frees the bed); diet orders with texture and fluid levels and the kitchen's meal list; patient transport bookings and ambulance handovers. Off unless licensed. |
| RequisitionStatus | enum | Choices for SvcRequisition.Status. |
| JobKind | enum | Choices for JobInput.Kind and SvcJob.Kind. |
| JobPriority | enum | Choices for JobInput.Priority and SvcJob.Priority. |
| JobStatus | enum | Choices for SvcJob.Status. |
| TransportMode | enum | Choices for SvcTransport.Mode and TransportInput.Mode. |
| TransportStatus | enum | Choices for SvcTransport.Status. |
| SvcStore | class | A store: the central store or a ward's imprest cupboard. |
| SvcItem | class | An item supplied to wards. |
| SvcPar | class | How many of an item a store should hold (par) and how many it held at the last count. |
| SvcRequisition | class | A ward's request for supplies. |
| SvcRequisitionLine | class | One item on a supply requisition. |
| SvcJob | class | A porter or cleaning job. |
| SvcDiet | class | A patient's diet order (current until ended). |
| SvcTransport | class | A patient transport booking. |
| SvcHandover | class | An ambulance crew handing a patient over (ISBAR), with the time from arrival to handover. |
| SvcSettings | class | Settings and last numbers for support services (one row). |
| SvcDbContext | class | Database tables of the Supply and support services module and how they are stored (keys, lengths, indexes). |
| SvcDbContextFactory | class | Lets the dotnet ef tool create SvcDbContext when a migration is made. Not used when BrightPAS runs. |

## [SupplyService.cs](../../src/Modules/BrightPAS.Modules.Services/SupplyService.cs)

| Name | Kind | Note |
|---|---|---|
| StoreInput | record | Request body for PUT /api/services/stores. |
| ItemInput | record | Request body for PUT /api/services/items. |
| ParInput | record | Request body for PUT /api/services/pars. |
| CountLine | record | Input to SupplyService.CountAsync. |
| ReqLineInput | record | Part of RequisitionInput.Lines. |
| RequisitionInput | record | Request body for POST /api/services/requisitions. |
| PickLine | record | Input to SupplyService.PickAsync. |
| ParRow | record | Returned by SupplyService.ParsAsync. |
| ReqLineRow | record | Part of RequisitionRow.Lines. |
| RequisitionRow | record | Returned by SupplyService.RequisitionsAsync. |
| PatientBrief | record | Returned by Svc.PatientsAsync. |
| Svc | class | Shared helpers for the support services. |
| SupplyService | class | Ward stores (0.65.0, ADR 0082): items and par levels per store, counts that make a top-up requisition to the central store, then pick and deliver. Counts set the store's on-hand figure; delivery adds what was supplied. |

## [TransportService.cs](../../src/Modules/BrightPAS.Modules.Services/TransportService.cs)

| Name | Kind | Note |
|---|---|---|
| TransportInput | record | Request body for POST /api/services/transport. |
| BookInput | record | Request body for POST /api/services/transport/{id:guid}/book. |
| TransportRow | record | Returned by TransportService.ListAsync. |
| HandoverInput | record | Request body for POST /api/services/handovers. |
| HandoverRow | record | Returned by TransportService.HandoversAsync. |
| TransportService | class | Patient transport and ambulance handover (0.65.0, ADR 0082): bookings to and from other places (requested, booked with the provider's reference, collected, arrived) and ambulance arrivals with an ISBAR summary and the time from arrival to handover against the target. |

## Tables

- [svc.Diets](../data-dictionary/svc.md#svcdiets)
- [svc.Handovers](../data-dictionary/svc.md#svchandovers)
- [svc.Items](../data-dictionary/svc.md#svcitems)
- [svc.Jobs](../data-dictionary/svc.md#svcjobs)
- [svc.Pars](../data-dictionary/svc.md#svcpars)
- [svc.RequisitionLines](../data-dictionary/svc.md#svcrequisitionlines)
- [svc.Requisitions](../data-dictionary/svc.md#svcrequisitions)
- [svc.Settings](../data-dictionary/svc.md#svcsettings)
- [svc.Stores](../data-dictionary/svc.md#svcstores)
- [svc.Transports](../data-dictionary/svc.md#svctransports)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/services/diets` | SvcAny | ServicesModule.Id | DietService.ForPatientAsync, DietService.CurrentAsync |
| POST `/api/services/diets` | ask | ServicesModule.Id | DietService.OrderAsync |
| POST `/api/services/diets/meallist` | SvcAny | ServicesModule.Id | SecureExportService.ExportAsync, DietService.MealListCsvAsync |
| POST `/api/services/diets/{id:guid}/end` | ask | ServicesModule.Id | DietService.EndAsync |
| GET `/api/services/handovers` | SvcAny | ServicesModule.Id | TransportService.HandoversAsync |
| POST `/api/services/handovers` | ask | ServicesModule.Id | TransportService.ArriveAsync |
| POST `/api/services/handovers/{id:guid}/done` | ask | ServicesModule.Id | TransportService.HandedOverAsync |
| GET `/api/services/items` | SvcAny | ServicesModule.Id | SupplyService.ItemsAsync |
| PUT `/api/services/items` | SvcManage | ServicesModule.Id | SupplyService.SaveItemAsync |
| POST `/api/services/items/import` | SvcManage | ServicesModule.Id | SupplyService.ImportItemsAsync |
| GET `/api/services/jobs` | SvcAny | ServicesModule.Id | BedCleaningLink.SyncAsync, JobService.ListAsync |
| POST `/api/services/jobs` | either | ServicesModule.Id | JobService.RequestAsync |
| GET `/api/services/jobs/stats` | SvcAny | ServicesModule.Id | JobService.StatsAsync |
| POST `/api/services/jobs/{id:guid}/assign` | work | ServicesModule.Id | JobService.AssignAsync |
| POST `/api/services/jobs/{id:guid}/cancel` | either | ServicesModule.Id | JobService.CancelAsync |
| POST `/api/services/jobs/{id:guid}/done` | work | ServicesModule.Id | JobService.DoneAsync, BedCleaningLink.AfterDoneAsync |
| POST `/api/services/jobs/{id:guid}/start` | work | ServicesModule.Id | JobService.StartAsync |
| GET `/api/services/meta` | SvcAny | ServicesModule.Id | JobService.SettingsAsync, SupplyService.StoresAsync |
| PUT `/api/services/pars` | SvcManage | ServicesModule.Id | SupplyService.SetParAsync |
| GET `/api/services/requisitions` | SvcAny | ServicesModule.Id | SupplyService.RequisitionsAsync |
| POST `/api/services/requisitions` | either | ServicesModule.Id | SupplyService.RequestAsync |
| POST `/api/services/requisitions/picklist` | work | ServicesModule.Id | SecureExportService.ExportAsync, SupplyService.PickListCsvAsync |
| POST `/api/services/requisitions/{id:guid}/cancel` | either | ServicesModule.Id | SupplyService.CancelAsync |
| POST `/api/services/requisitions/{id:guid}/deliver` | work | ServicesModule.Id | SupplyService.DeliverAsync |
| POST `/api/services/requisitions/{id:guid}/pick` | work | ServicesModule.Id | SupplyService.PickAsync |
| PUT `/api/services/settings` | SvcManage | ServicesModule.Id | JobService.SaveSettingsAsync |
| PUT `/api/services/stores` | SvcManage | ServicesModule.Id | SupplyService.SaveStoreAsync |
| POST `/api/services/stores/{id:guid}/count` | either | ServicesModule.Id | SupplyService.CountAsync |
| GET `/api/services/stores/{id:guid}/pars` | SvcAny | ServicesModule.Id | SupplyService.ParsAsync |
| GET `/api/services/transport` | SvcAny | ServicesModule.Id | TransportService.ListAsync |
| POST `/api/services/transport` | ask | ServicesModule.Id | TransportService.RequestAsync |
| POST `/api/services/transport/{id:guid}/arrived` | either | ServicesModule.Id | TransportService.MoveAsync |
| POST `/api/services/transport/{id:guid}/book` | either | ServicesModule.Id | TransportService.BookAsync |
| POST `/api/services/transport/{id:guid}/cancel` | either | ServicesModule.Id | TransportService.CancelAsync |
| POST `/api/services/transport/{id:guid}/collected` | either | ServicesModule.Id | TransportService.MoveAsync |
