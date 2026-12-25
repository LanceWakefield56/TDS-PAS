# BrightPAS.Modules.Lis

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Laboratory information system (0.59.0, ADR 0076) for a hospital's own laboratory. A test list (department, specimen, container, units, reference and critical limits, turnaround), orders with one or more tests, specimen collection, receipt in the lab (or rejection with a reason), results entered on the bench or imported from an analyser file, high/low and critical flags, daily quality control with Westgard limits, authorisation by a scientist (a critical result must say who was told), amendments with a reason, and figures. When the laboratory results module is licensed, authorised results file into its results inbox for acknowledgement.

## [LisModel.cs](../../src/Modules/BrightPAS.Modules.Lis/LisModel.cs)

| Name | Kind | Note |
|---|---|---|
| LisModule | class | Laboratory information system (0.59.0, ADR 0076) for a hospital's own laboratory. A test list (department, specimen, container, units, reference and critical limits, turnaround), orders with one or more tests, specimen collection, receipt in the lab (or rejection with a reason), results entered on the bench or imported from an analyser file, high/low and critical flags, daily quality control with Westgard limits, authorisation by a scientist (a critical result must say who was told), amendments with a reason, and figures. When the laboratory results module is licensed, authorised results file into its results inbox for acknowledgement. |
| LisPriority | enum | Choices for LisOrder.Priority and LisOrderInput.Priority. |
| LisSource | enum | Choices for LisOrder.Source and LisOrderInput.Source. |
| LisStatus | enum | Requested → Collected → Received (in the lab) → Resulted (all results in) → Authorised; or Rejected (specimen not usable) / Cancelled. |
| QcOutcome | enum | Choices for LisQc.Outcome. |
| LisTest | class | A test the laboratory does. |
| LisRange | class | 0.80: reference range for a sex and age band; the most specific match wins, otherwise the test's own range. |
| LisPanel | class | 0.80: a test panel (e.g. LFT, FBC + CRP) ordered with one tick. |
| LisOrder | class | A laboratory order from request to result. |
| LisResult | class | One result of a laboratory order. |
| LisQc | class | A quality control measurement on a laboratory test. |
| LisSettings | class | Settings and next numbers for the laboratory (one row). |
| LisDbContext | class | Database tables of the Laboratory (LIS) module and how they are stored (keys, lengths, indexes). |
| LisDbContextFactory | class | Lets the dotnet ef tool create LisDbContext when a migration is made. Not used when BrightPAS runs. |

## [LisService.cs](../../src/Modules/BrightPAS.Modules.Lis/LisService.cs)

| Name | Kind | Note |
|---|---|---|
| TestInput | record | Request body for POST /api/lis/tests. |
| LisOrderInput | record | Request body for POST /api/lis/orders. |
| RangeInput | record | Input to LisService.SaveRangesAsync. |
| PanelInput | record | Request body for POST /api/lis/panels. |
| ResultEntry | record | Input to LisService.EnterAsync. |
| AuthoriseInput | record | Request body for POST /api/lis/orders/{id:guid}/authorise. |
| AmendInput | record | Request body for POST /api/lis/orders/{id:guid}/amend. |
| QcInput | record | Request body for POST /api/lis/qc. |
| LisSettingsInput | record | Request body for PUT /api/lis/settings. |
| ResultRow | record | Input to LisService.LisOrderRow. |
| LisOrderRow | record | Returned by LisService.ListAsync, LisService.ForPatientAsync and others. |
| QcRow | record | Returned by LisService.RecordQcAsync, LisService.QcAsync and others. |
| ImportResult | record | Returned by LisService.ImportAsync. |
| LisStats | record | Returned by LisService.StatsAsync. |
| LisService | class | In-house laboratory from order to authorised result (0.59.0, ADR 0076). |

## Tables

- [lis.Orders](../data-dictionary/lis.md#lisorders)
- [lis.Panels](../data-dictionary/lis.md#lispanels)
- [lis.Qc](../data-dictionary/lis.md#lisqc)
- [lis.Ranges](../data-dictionary/lis.md#lisranges)
- [lis.Results](../data-dictionary/lis.md#lisresults)
- [lis.Settings](../data-dictionary/lis.md#lissettings)
- [lis.Tests](../data-dictionary/lis.md#listests)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/lis/import` | LisTest | LisModule.Id | LisService.ImportAsync |
| GET `/api/lis/meta` | LisAny | LisModule.Id | LisService.SettingsAsync, LisService.TestsAsync, LisService.PanelsAsync |
| GET `/api/lis/orders` | LisAny | LisModule.Id | LisService.ListAsync |
| POST `/api/lis/orders` | LisRequest | LisModule.Id | LisService.OrderAsync |
| GET `/api/lis/orders/{id:guid}` | LisAny | LisModule.Id | LisService.RowAsync |
| POST `/api/lis/orders/{id:guid}/amend` | LisAuthorise | LisModule.Id | LisService.AmendAsync, LisLabsLink.AfterAuthorisedAsync |
| POST `/api/lis/orders/{id:guid}/authorise` | LisAuthorise | LisModule.Id | LisService.AuthoriseAsync, LisLabsLink.AfterAuthorisedAsync |
| POST `/api/lis/orders/{id:guid}/cancel` | AnyOf(LisRequest, LisCollect, LisTest) | LisModule.Id | LisService.CancelAsync |
| POST `/api/lis/orders/{id:guid}/collect` | LisCollect | LisModule.Id | LisService.CollectAsync |
| POST `/api/lis/orders/{id:guid}/receive` | LisTest | LisModule.Id | LisService.ReceiveAsync |
| POST `/api/lis/orders/{id:guid}/reject` | LisTest | LisModule.Id | LisService.RejectAsync |
| POST `/api/lis/orders/{id:guid}/results` | AnyOf(LisTest, LisAuthorise) | LisModule.Id | LisService.EnterAsync |
| GET `/api/lis/panels` | LisAny | LisModule.Id | LisService.PanelsAsync |
| POST `/api/lis/panels` | LisManage | LisModule.Id | LisService.SavePanelAsync |
| GET `/api/lis/patient/{patientId:guid}` | LisAny | LisModule.Id | LisService.ForPatientAsync |
| GET `/api/lis/qc` | AnyOf(LisTest, LisAuthorise, LisManage) | LisModule.Id | LisService.QcAsync |
| POST `/api/lis/qc` | LisTest | LisModule.Id | LisService.RecordQcAsync |
| GET `/api/lis/settings` | LisManage | LisModule.Id | LisService.SettingsAsync |
| PUT `/api/lis/settings` | LisManage | LisModule.Id | LisService.SaveSettingsAsync |
| GET `/api/lis/stats` | LisAny | LisModule.Id | LisService.StatsAsync |
| GET `/api/lis/tests` | LisManage | LisModule.Id | LisService.TestsAsync |
| POST `/api/lis/tests` | LisManage | LisModule.Id | LisService.SaveTestAsync |
| PUT `/api/lis/tests/{id:guid}/delta` | LisManage | LisModule.Id | LisService.SetDeltaAsync |
| GET `/api/lis/tests/{id:guid}/ranges` | LisAny | LisModule.Id | LisService.RangesAsync |
| PUT `/api/lis/tests/{id:guid}/ranges` | LisManage | LisModule.Id | LisService.SaveRangesAsync |
