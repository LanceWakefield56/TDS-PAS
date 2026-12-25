# BrightPAS.Modules.Performance

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Data quality module. Checks every dataset for missing, invalid and inconsistent values and scores it, with the records to fix. The Benchmarking module. Compare your clinical indicators with peer and national figures loaded from files. The Patient-level costing module. Cost each theatre case, ward stay and ED visit from your cost rates, and compare cost with what was charged. The Registry submissions module. Find cases for clinical registries (joint replacement, hernia, colonoscopy), complete the registry questions and send them as checked files. The Population health module. Who is overdue for screening or follow-up, who is at highest risk, social needs, and outreach lists to contact them.

## [PerformanceModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PerformanceModel.cs)

| Name | Kind | Note |
|---|---|---|
| DataQualityModule | class | The Data quality module. Checks every dataset for missing, invalid and inconsistent values and scores it, with the records to fix. |
| BenchmarkingModule | class | The Benchmarking module. Compare your clinical indicators with peer and national figures loaded from files. |
| CostingModule | class | The Patient-level costing module. Cost each theatre case, ward stay and ED visit from your cost rates, and compare cost with what was charged. |
| RegistriesModule | class | The Registry submissions module. Find cases for clinical registries (joint replacement, hernia, colonoscopy), complete the registry questions and send them as checked files. |
| DqRun | class | One run of all the data quality rules. |
| DqResult | class | The result of one data quality rule in one run. |
| DqDbContext | class | Database tables of the Data quality module and how they are stored (keys, lengths, indexes). |
| Better | enum | Choices for Benchmark.Better. |
| Benchmark | class | A peer or national figure for one indicator over a period (loaded from a file). |
| BenchDbContext | class | Database tables of the Benchmarking module and how they are stored (keys, lengths, indexes). |
| CostDriver | enum | Choices for CostRate.Driver, RateInput.Driver, CostEvent.Use. |
| CostKind | enum | Choices for CostResult.Kind and CostEvent.Kind. |
| CostRate | class | The cost of one unit of an activity, for example a theatre minute. |
| CostRun | class | One costing calculation over a period. |
| CostResult | class | One costed patient event: what it cost (line by line) and, for theatre cases, what was invoiced. |
| CostDbContext | class | Database tables of the Patient-level costing module and how they are stored (keys, lengths, indexes). |
| SubmissionStatus | enum | Choices for RegistrySubmission.Status. |
| RegistrySubmission | class | A case reported to a clinical registry. |
| RegDbContext | class | Database tables of the Registry submissions module and how they are stored (keys, lengths, indexes). |
| PerfDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| DqDbContextFactory | class | Lets the dotnet ef tool create DqDbContext when a migration is made. Not used when BrightPAS runs. |
| BenchDbContextFactory | class | Lets the dotnet ef tool create BenchDbContext when a migration is made. Not used when BrightPAS runs. |
| CostDbContextFactory | class | Lets the dotnet ef tool create CostDbContext when a migration is made. Not used when BrightPAS runs. |
| RegDbContextFactory | class | Lets the dotnet ef tool create RegDbContext when a migration is made. Not used when BrightPAS runs. |

## [PerformanceServices.cs](../../src/Modules/BrightPAS.Modules.Performance/PerformanceServices.cs)

| Name | Kind | Note |
|---|---|---|
| DqRule | record | One data quality rule: what it checks and how. |
| DqOutcome | record | Returned by DataQualityService.Evaluate. |
| DataQualityService | class | Data quality (0.77.0): rules check each licensed dataset for missing (Complete), wrong (Valid) and contradictory (Consistent) values. A dataset's score is the share of checks passed. Examples name the record (admission, attendance or invoice number, or patient number) to fix. |
| BenchImport | record | Returned by BenchmarkService.ImportAsync. |
| Comparison | record | One of our measures next to the figures of similar hospitals. |
| BenchmarkService | class | Benchmarking (0.77.0): peer and national figures for clinical indicators, loaded from files, compared with ours for the same period. |
| RateInput | record | Request body for POST /api/costing/rates. |
| CostEvent | record | A patient event to cost: how much of each driver it used, and (for theatre) what was invoiced. |
| CostingService | class | Patient-level costing (0.77.0): each theatre case, ward stay and ED visit is costed from the rates (cost per theatre minute, per case, per bed-day, per admission, per ED attendance and ED hour), line by line, and compared with what was invoiced. |
| RegistryField | record | Part of RegistryDef.Fields. |
| RegistryDef | record | Returned by RegistryService.Registry and RegistryService.Match, and passed to RegistryService.Check. |
| RegistryCase | record | Returned by PerformanceLinks.RegistryCasesAsync, and passed to RegistryService.FindAsync. |
| PatientIds | record | Input to RegistryService.BatchFileAsync. |
| RegistryService | class | Registry submissions (0.77.0): theatre cases whose procedure matches a registry are found, the registry's questions are answered and checked, and the ready ones are sent as a file (through the registry's own portal). Patients who opt out are excluded with the reason kept. The question sets are demonstration sets – match them to each registry's current data dictionary before sending. |

## [PopulationModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PopulationModel.cs)

| Name | Kind | Note |
|---|---|---|
| PopulationHealthModule | class | The Population health module. Who is overdue for screening or follow-up, who is at highest risk, social needs, and outreach lists to contact them. |
| ProgrammeKind | enum | Choices for PopProgramme.Kind and ProgrammeInput.Kind. |
| NeedStatus | enum | Choices for PopNeed.Status. |
| OutreachStatus | enum | Choices for PopOutreachItem.Status. |
| PopProgramme | class | A screening, follow-up or vaccine programme: who it is for and how often. |
| PopDone | class | A programme done elsewhere (e.g. a GP smear), recorded so the patient is not called again. |
| PopNeed | class | A social need (housing, food, transport…) and what was done about it. |
| PopOutreachList | class | A list of patients to contact for a programme. |
| PopOutreachItem | class | One patient on an outreach list and what happened. |
| PopDbContext | class | Database tables of the Population health module and how they are stored (keys, lengths, indexes). |
| PopDbContextFactory | class | Lets the dotnet ef tool create PopDbContext when a migration is made. Not used when BrightPAS runs. |

## [PopulationServices.cs](../../src/Modules/BrightPAS.Modules.Performance/PopulationServices.cs)

| Name | Kind | Note |
|---|---|---|
| PopPerson | record | A person in the population (from the patient index). |
| PopEvent | record | Something that happened to a patient: a procedure, a test or a vaccine, with its name. |
| PopUse | record | Hospital use in the last 12 months. |
| ProgrammeInput | record | Request body for POST /api/pophealth/programmes. |
| PopDue | record | Returned by PopulationHealthService.Assess. |
| OverdueRow | record | Returned by PopulationHealthService.OverdueAsync. |
| RiskRow | record | Returned by PopulationHealthService.RiskAsync. |
| PopulationHealthService | class | Population health (0.77.0, ADR 0094). Programmes say who should be screened, followed up or vaccinated and how often; a patient is overdue when nothing that counts as "done" (a procedure, test or vaccine whose name matches, or a record of it done elsewhere) falls within the interval. The risk score is a simple, explained count (age, admissions, ED visits, open social needs, overdue programmes) to sort lists – it is not a validated clinical score. Outreach lists track contact; their files never include test patients. |

## Tables

- [bench.Benchmarks](../data-dictionary/bench.md#benchbenchmarks)
- [cost.Rates](../data-dictionary/cost.md#costrates)
- [cost.Results](../data-dictionary/cost.md#costresults)
- [cost.Runs](../data-dictionary/cost.md#costruns)
- [dq.Results](../data-dictionary/dq.md#dqresults)
- [dq.Runs](../data-dictionary/dq.md#dqruns)
- [pop.Done](../data-dictionary/pop.md#popdone)
- [pop.Items](../data-dictionary/pop.md#popitems)
- [pop.Lists](../data-dictionary/pop.md#poplists)
- [pop.Needs](../data-dictionary/pop.md#popneeds)
- [pop.Programmes](../data-dictionary/pop.md#popprogrammes)
- [reg.Submissions](../data-dictionary/reg.md#regsubmissions)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/benchmarking/` | BenchAny | BenchmarkingModule.Id | BenchmarkService.ListAsync |
| POST `/api/benchmarking/import` | BenchManage | BenchmarkingModule.Id | BenchmarkService.ImportAsync |
| DELETE `/api/benchmarking/{id:guid}` | BenchManage | BenchmarkingModule.Id | BenchmarkService.DeleteAsync |
| GET `/api/costing/rates` | CostAny | CostingModule.Id | CostingService.RatesAsync |
| POST `/api/costing/rates` | CostManage | CostingModule.Id | CostingService.SaveRateAsync |
| GET `/api/costing/runs` | CostAny | CostingModule.Id | CostingService.RunsAsync |
| POST `/api/costing/runs` | CostManage | CostingModule.Id | CostingService.RunAsync |
| GET `/api/costing/runs/{id:guid}` | CostAny | CostingModule.Id | CostingService.SummaryAsync, CostingService.ResultsAsync |
| GET `/api/dataquality/` | DqAny | DataQualityModule.Id | DataQualityService.RunsAsync, DataQualityService.ResultsAsync |
| POST `/api/dataquality/run` | DqManage | DataQualityModule.Id | DataQualityService.RunAsync |
| POST `/api/pophealth/done` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.RecordDoneAsync |
| GET `/api/pophealth/needs` | PopAny | PopulationHealthModule.Id | PopulationHealthService.NeedsAsync |
| POST `/api/pophealth/needs` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.AddNeedAsync |
| PUT `/api/pophealth/needs/{id:guid}` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.UpdateNeedAsync |
| GET `/api/pophealth/outreach` | PopAny | PopulationHealthModule.Id | PopulationHealthService.ListsAsync |
| POST `/api/pophealth/outreach` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.RiskAsync, PopulationHealthService.OverdueAsync, PopulationHealthService.CreateListAsync |
| PUT `/api/pophealth/outreach/items/{id:guid}` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.UpdateItemAsync |
| GET `/api/pophealth/outreach/{id:guid}` | PopAny | PopulationHealthModule.Id | PopulationHealthService.ListAsync |
| POST `/api/pophealth/outreach/{id:guid}/download` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.ListAsync, SecureExportService.ExportAsync |
| GET `/api/pophealth/overdue` | PopAny | PopulationHealthModule.Id | PopulationHealthService.OverdueAsync |
| GET `/api/pophealth/programmes` | PopAny | PopulationHealthModule.Id | PopulationHealthService.ProgrammesAsync |
| POST `/api/pophealth/programmes` | PopManage | PopulationHealthModule.Id | PopulationHealthService.SaveProgrammeAsync |
| POST `/api/pophealth/programmes/starter` | PopManage | PopulationHealthModule.Id | PopulationHealthService.LoadStarterAsync |
| GET `/api/pophealth/risk` | PopAny | PopulationHealthModule.Id | PopulationHealthService.RiskAsync |
| GET `/api/registries/` | RegAny | RegistriesModule.Id | RegistryService.ListAsync, RegistryService.BatchesAsync |
| POST `/api/registries/batches/{batch}/download` | RegSend | RegistriesModule.Id | RegistryService.ListAsync, RegistryService.BatchFileAsync, SecureExportService.ExportAsync |
| POST `/api/registries/find` | RegRecord | RegistriesModule.Id | RegistryService.FindAsync |
| POST `/api/registries/send/{registry}` | RegSend | RegistriesModule.Id | RegistryService.BatchAsync |
| PUT `/api/registries/{id:guid}` | RegRecord | RegistriesModule.Id | RegistryService.SaveAsync |
| POST `/api/registries/{id:guid}/exclude` | RegRecord | RegistriesModule.Id | RegistryService.ExcludeAsync |
