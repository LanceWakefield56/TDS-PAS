# BrightPAS.Modules.Insight

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Report builder module. Build your own reports from BrightPAS data: pick a dataset, columns, filters and totals; save, share and export them. The Data warehouse and BI module. Daily facts loaded from every licensed module into one place, ready for Power BI, Tableau or Excel. The Data governance module. A catalogue of your data: owner, classification and how long it is kept, with access requests for restricted data. The Government returns (other countries) module. Admitted patient returns in Australian, UK and US layouts: build, check, download and record when they were sent.

## [InsightModel.cs](../../src/Modules/BrightPAS.Modules.Insight/InsightModel.cs)

| Name | Kind | Note |
|---|---|---|
| ReportsModule | class | The Report builder module. Build your own reports from BrightPAS data: pick a dataset, columns, filters and totals; save, share and export them. |
| WarehouseModule | class | The Data warehouse and BI module. Daily facts loaded from every licensed module into one place, ready for Power BI, Tableau or Excel. |
| GovernanceModule | class | The Data governance module. A catalogue of your data: owner, classification and how long it is kept, with access requests for restricted data. |
| ReturnsModule | class | The Government returns (other countries) module. Admitted patient returns in Australian, UK and US layouts: build, check, download and record when they were sent. |
| SavedReport | class | A report built by a user. |
| ReportRun | class | One run of a report, kept for audit. |
| RptDbContext | class | Database tables of the Report builder module and how they are stored (keys, lengths, indexes). |
| WarehouseSettings | class | One row (Id 1). The nightly load is off by default; "Load now" works either way. |
| Fact | class | A daily fact: how many rows of a dataset fell on a day for one member of a dimension (e.g. ED arrivals, triage category 3). |
| WarehouseLoad | class | One load of the reporting warehouse. |
| DwDbContext | class | Database tables of the Data warehouse and BI module and how they are stored (keys, lengths, indexes). |
| Classification | enum | Choices for CatalogueEntry.Classification and CatalogueInput.Classification. |
| AccessStatus | enum | Choices for AccessRequest.Status. |
| CatalogueEntry | class | What the organisation records about one dataset. Without an entry a dataset is Confidential if it shows patient details, Internal otherwise. |
| AccessRequest | class | A request to use a data set, and the decision. |
| GovDbContext | class | Database tables of the Data governance module and how they are stored (keys, lengths, indexes). |
| ReturnStatus | enum | Choices for GovReturn.Status. |
| GovReturn | class | A return prepared for a government agency. |
| RetDbContext | class | Database tables of the Government returns (other countries) module and how they are stored (keys, lengths, indexes). |
| InsightDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| RptDbContextFactory | class | Lets the dotnet ef tool create RptDbContext when a migration is made. Not used when BrightPAS runs. |
| DwDbContextFactory | class | Lets the dotnet ef tool create DwDbContext when a migration is made. Not used when BrightPAS runs. |
| GovDbContextFactory | class | Lets the dotnet ef tool create GovDbContext when a migration is made. Not used when BrightPAS runs. |
| RetDbContextFactory | class | Lets the dotnet ef tool create RetDbContext when a migration is made. Not used when BrightPAS runs. |

## [InsightServices.cs](../../src/Modules/BrightPAS.Modules.Insight/InsightServices.cs)

| Name | Kind | Note |
|---|---|---|
| ReportInput | record | Request body for POST /api/reports/saved. |
| ReportService | class | Saved reports and the run log (0.76.0). Running happens in the web host, which loads the dataset and checks governance. |
| WarehouseSettingsInput | record | Request body for PUT /api/warehouse/settings. |
| LoadResult | record | Returned by WarehouseService.LoadAsync and WarehouseService.NightlyAsync. |
| FactRow | record | Returned by WarehouseService.FactsAsync. |
| WarehouseService | class | The data warehouse (0.76.0): one table of daily facts – for each dataset, day and dimension member, how many rows and their money total. A load replaces the facts for the days it covers, so loading again is safe. BI tools read dw.Facts (see the connection files). |
| CatalogueInput | record | Request body for PUT /api/governance/catalogue. |
| AccessInput | record | Request body for POST /api/governance/requests. |
| DecisionInput | record | Request body for POST /api/governance/requests/{id:guid}/decide. |
| GovernanceService | class | Data governance (0.76.0): what each dataset is, who owns it, how sensitive it is and how long it is kept. Restricted datasets need an approved, unexpired access request (decided by someone other than the requester) before the report builder will run them. |
| ReturnField | record | One field of a government return. |
| ReturnFormat | record | Returned by ReturnsService.Format, and passed to ReturnsService.Build. |
| ReturnsService | class | Government returns for other countries (0.76.0): admitted patient records in Australian, UK and US layouts, built from bed management admissions. These are demonstration layouts based on the public specifications – check them against the current official specification (and your state or commissioner's extra fields) before sending anything. New Zealand's NMDS stays in Coding and statutory reporting. |

## [ReportEngine.cs](../../src/Modules/BrightPAS.Modules.Insight/ReportEngine.cs)

| Name | Kind | Note |
|---|---|---|
| ColType | enum | Choices for ReportColumn.Type. |
| ReportColumn | record | One column that a report can show. |
| DatasetInfo | record | One data set that reports can read, with its columns. |
| IReportData | interface | The datasets the web host can load. A dataset is listed only while its module is licensed. Values: string, decimal or DateOnly (or null). |
| ReportFilter | record | One filter of a report: column, comparison and value. |
| ReportDefinition | record | A report as the user built it: data set, columns, filters, grouping and order. |
| ReportResult | record | Returned by ReportEngine.Run, and passed to ReportEngine.Csv. |
| ReportEngine | class | Runs a report definition over a dataset's rows in memory: filter, then either pick columns or group with a count/sum/average, then sort and cut. |

## Tables

- [dw.Facts](../data-dictionary/dw.md#dwfacts)
- [dw.Loads](../data-dictionary/dw.md#dwloads)
- [dw.Settings](../data-dictionary/dw.md#dwsettings)
- [gov.Catalogue](../data-dictionary/gov.md#govcatalogue)
- [gov.Requests](../data-dictionary/gov.md#govrequests)
- [ret.Returns](../data-dictionary/ret.md#retreturns)
- [rpt.Reports](../data-dictionary/rpt.md#rptreports)
- [rpt.Runs](../data-dictionary/rpt.md#rptruns)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/governance/catalogue` | any | GovernanceModule.Id | GovernanceService.CatalogueAsync |
| PUT `/api/governance/catalogue` | GovManage | GovernanceModule.Id | GovernanceService.SaveAsync |
| GET `/api/governance/requests` | any | GovernanceModule.Id | GovernanceService.RequestsAsync |
| POST `/api/governance/requests` | GovRequestAny | GovernanceModule.Id | GovernanceService.RequestAsync |
| POST `/api/governance/requests/{id:guid}/decide` | GovManage | GovernanceModule.Id | GovernanceService.DecideAsync |
| POST `/api/governance/requests/{id:guid}/withdraw` | GovRequestAny | GovernanceModule.Id | GovernanceService.WithdrawAsync |
| POST `/api/reports/export` | any | ReportsModule.Id | ReportService.LogAsync, SecureExportService.ExportAsync |
| POST `/api/reports/run` | any | ReportsModule.Id | ReportService.LogAsync |
| GET `/api/reports/runs` | RptManage | ReportsModule.Id | ReportService.RunsAsync |
| GET `/api/reports/saved` | any | ReportsModule.Id | ReportService.ListAsync |
| POST `/api/reports/saved` | any | ReportsModule.Id | ReportService.SaveAsync |
| DELETE `/api/reports/saved/{id:guid}` | any | ReportsModule.Id | ReportService.DeleteAsync |
| GET `/api/returns/` | any | ReturnsModule.Id | ReturnsService.ListAsync |
| POST `/api/returns/` | RetPrepare | ReturnsModule.Id | ReturnsService.CreateAsync |
| POST `/api/returns/{id:guid}/download` | RetPrepare | ReturnsModule.Id | ReturnsService.GetAsync, SecureExportService.ExportAsync |
| POST `/api/returns/{id:guid}/submitted` | RetSubmit | ReturnsModule.Id | ReturnsService.MarkSubmittedAsync |
| POST `/api/returns/{id:guid}/withdraw` | RetPrepare | ReturnsModule.Id | ReturnsService.WithdrawAsync |
| GET `/api/warehouse/` | any | WarehouseModule.Id | WarehouseService.SettingsAsync, WarehouseService.SummaryAsync, WarehouseService.LoadsAsync |
| GET `/api/warehouse/facts` | any | WarehouseModule.Id | WarehouseService.FactsAsync |
| POST `/api/warehouse/load` | DwManage | WarehouseModule.Id | WarehouseService.LoadAsync |
| PUT `/api/warehouse/settings` | DwManage | WarehouseModule.Id | WarehouseService.SaveSettingsAsync |
