# BrightPAS.Modules.Interop

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The National record exchange module. Send a patient summary (FHIR document) to the national exchange, take in summaries from other providers for review, and record opt-outs. The Terminology module: code systems, value sets and maps between codes. The openEHR module. An openEHR EHR id per patient, compositions from BrightPAS records in FLAT JSON, and sending them to your clinical data repository.

## [ExchangeServices.cs](../../src/Modules/BrightPAS.Modules.Interop/ExchangeServices.cs)

| Name | Kind | Note |
|---|---|---|
| ExchangeSettingsInput | record | Request body for PUT /api/exchange/settings. |
| SummarySection | record | Input to ExchangeService.CreateShareAsync and ExchangeService.Document. |
| ReceivedRow | record | Returned by ExchangeService.InboxAsync. |
| ExchangeService | class | National record exchange (0.75.0, ADR 0092). A share is a FHIR R4 document bundle (Composition + Patient + allergies + sections given by the caller), kept so it can be downloaded as a file or sent to the configured endpoint. Patients can opt out. Received summaries are matched to a patient by NHI or national number and listed for a clinician to review – nothing is merged automatically. |
| EhrSettingsInput | record | Request body for PUT /api/openehr/settings. |
| VitalReading | record | Input to OpenEhrService.VitalsAsync. |
| OpenEhrService | class | openEHR (0.75.0, ADR 0092): an EHR id per patient and compositions in FLAT JSON for two built-in templates – the adverse reaction list (from allergy alerts) and vital signs (readings given by the caller). Kept for download, or sent to the repository when set up. |

## [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs)

| Name | Kind | Note |
|---|---|---|
| ExchangeModule | class | The National record exchange module. Send a patient summary (FHIR document) to the national exchange, take in summaries from other providers for review, and record opt-outs. |
| TerminologyModule | class | The Terminology module: code systems, value sets and maps between codes. |
| OpenEhrModule | class | The openEHR module. An openEHR EHR id per patient, compositions from BrightPAS records in FLAT JSON, and sending them to your clinical data repository. |
| ExchangeNetwork | enum | Choices for ExchangeSettingsInput.Network and ExchangeSettings.Network. |
| ShareKind | enum | Choices for Share.Kind. |
| ShareStatus | enum | Choices for Share.Status. |
| ReceivedStatus | enum | Choices for Received.Status. |
| ExchangeSettings | class | One row (Id 1). Off by default: shares are made as files to download until an endpoint is set and switched on. |
| OptOut | class | A patient who does not want their record shared with other providers. |
| Share | class | A record shared with another provider. |
| Received | class | A record received from another provider. |
| XchgDbContext | class | Database tables of the National record exchange module and how they are stored (keys, lengths, indexes). |
| MapRelationship | enum | Choices for ConceptMap.Relationship, Translation.Relationship, MapInput.Relationship. |
| CodeSystem | class | A code system such as SNOMED CT or LOINC. |
| Concept | class | A code in a code system. |
| ValueSet | class | A named list of codes for one purpose. |
| ValueSetMember | class | A code that belongs to a value set. |
| ConceptMap | class | A map from a code in one system to a code in another. |
| TermDbContext | class | Database tables of the Terminology service module and how they are stored (keys, lengths, indexes). |
| CompositionStatus | enum | Choices for Composition.Status. |
| EhrSettings | class | One row (Id 1). Off by default: compositions are kept as files until a repository address is set and switched on. |
| EhrRecord | class | The openEHR record of one patient. |
| Composition | class | An openEHR composition: one clinical document in the openEHR record. |
| EhrDbContext | class | Database tables of the openEHR module and how they are stored (keys, lengths, indexes). |
| InteropDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| XchgDbContextFactory | class | Lets the dotnet ef tool create XchgDbContext when a migration is made. Not used when BrightPAS runs. |
| TermDbContextFactory | class | Lets the dotnet ef tool create TermDbContext when a migration is made. Not used when BrightPAS runs. |
| EhrDbContextFactory | class | Lets the dotnet ef tool create EhrDbContext when a migration is made. Not used when BrightPAS runs. |

## [TerminologyService.cs](../../src/Modules/BrightPAS.Modules.Interop/TerminologyService.cs)

| Name | Kind | Note |
|---|---|---|
| SystemInput | record | Request body for POST /api/terminology/systems. |
| ConceptRow | record | Returned by TerminologyService.SearchAsync and TerminologyService.ExpandAsync. |
| LookupResult | record | Returned by TerminologyService.LookupAsync. |
| ValidateResult | record | Returned by TerminologyService.ValidateAsync. |
| Translation | record | Returned by TerminologyService.TranslateAsync. |
| ImportResult | record | Returned by TerminologyService.ImportConceptsAsync. |
| ValueSetInput | record | Request body for POST /api/terminology/valuesets. |
| MapInput | record | Request body for POST /api/terminology/maps. |
| TerminologyService | class | Terminology service (0.75.0, ADR 0092). Code systems hold concepts with a parent code; value sets list allowed codes; maps translate between systems. Licensed releases (SNOMED CT, ICD-10-AM, LOINC…) are loaded by each customer from files: BrightPAS ships no licensed content. |
| Csv | class | A small CSV splitter: commas, with double quotes around fields that hold commas ("" for a quote). |

## Tables

- [ehr.Compositions](../data-dictionary/ehr.md#ehrcompositions)
- [ehr.Ehrs](../data-dictionary/ehr.md#ehrehrs)
- [ehr.Settings](../data-dictionary/ehr.md#ehrsettings)
- [term.Concepts](../data-dictionary/term.md#termconcepts)
- [term.Maps](../data-dictionary/term.md#termmaps)
- [term.Members](../data-dictionary/term.md#termmembers)
- [term.Systems](../data-dictionary/term.md#termsystems)
- [term.ValueSets](../data-dictionary/term.md#termvaluesets)
- [xchg.OptOuts](../data-dictionary/xchg.md#xchgoptouts)
- [xchg.Received](../data-dictionary/xchg.md#xchgreceived)
- [xchg.Settings](../data-dictionary/xchg.md#xchgsettings)
- [xchg.Shares](../data-dictionary/xchg.md#xchgshares)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/exchange/inbox` | any | ExchangeModule.Id | ExchangeService.InboxAsync |
| POST `/api/exchange/inbox` | XchgReceive | ExchangeModule.Id | ExchangeService.ReceiveAsync |
| POST `/api/exchange/inbox/{id:guid}/review` | XchgReceive | ExchangeModule.Id | ExchangeService.ReviewAsync |
| GET `/api/exchange/patients/{id:guid}` | any | ExchangeModule.Id | ExchangeService.OptOutAsync, ExchangeService.SharesAsync |
| POST `/api/exchange/patients/{id:guid}/optout` | XchgShare | ExchangeModule.Id | ExchangeService.SetOptOutAsync |
| GET `/api/exchange/settings` | any | ExchangeModule.Id | ExchangeService.SettingsAsync |
| PUT `/api/exchange/settings` | XchgManage | ExchangeModule.Id | ExchangeService.SaveSettingsAsync |
| GET `/api/exchange/shares` | any | ExchangeModule.Id | ExchangeService.SharesAsync |
| POST `/api/exchange/shares/{id:guid}/download` | XchgShare | ExchangeModule.Id | ExchangeService.ShareAsync, SecureExportService.ExportAsync |
| POST `/api/exchange/shares/{id:guid}/withdraw` | XchgShare | ExchangeModule.Id | ExchangeService.WithdrawAsync |
| GET `/api/openehr/compositions` | any | OpenEhrModule.Id | OpenEhrService.EhrAsync, OpenEhrService.CompositionsAsync |
| POST `/api/openehr/compositions` | EhrCompose | OpenEhrModule.Id | OpenEhrService.AllergyListAsync |
| POST `/api/openehr/compositions/{id:guid}/download` | EhrCompose | OpenEhrModule.Id | OpenEhrService.CompositionAsync, SecureExportService.ExportAsync |
| GET `/api/openehr/settings` | any | OpenEhrModule.Id | OpenEhrService.SettingsAsync |
| PUT `/api/openehr/settings` | EhrManage | OpenEhrModule.Id | OpenEhrService.SaveSettingsAsync |
| GET `/api/terminology/lookup` | any | TerminologyModule.Id | TerminologyService.LookupAsync |
| POST `/api/terminology/maps` | TermManage | TerminologyModule.Id | TerminologyService.AddMapAsync |
| GET `/api/terminology/search` | any | TerminologyModule.Id | TerminologyService.SearchAsync |
| GET `/api/terminology/systems` | any | TerminologyModule.Id | TerminologyService.SystemsAsync |
| POST `/api/terminology/systems` | TermManage | TerminologyModule.Id | TerminologyService.SaveSystemAsync |
| POST `/api/terminology/systems/{code}/import` | TermManage | TerminologyModule.Id | TerminologyService.ImportConceptsAsync |
| GET `/api/terminology/translate` | any | TerminologyModule.Id | TerminologyService.TranslateAsync |
| GET `/api/terminology/validate` | any | TerminologyModule.Id | TerminologyService.ValidateAsync |
| GET `/api/terminology/valuesets` | any | TerminologyModule.Id | TerminologyService.ValueSetsAsync |
| POST `/api/terminology/valuesets` | TermManage | TerminologyModule.Id | TerminologyService.SaveValueSetAsync |
| GET `/api/terminology/valuesets/expand` | any | TerminologyModule.Id | TerminologyService.ExpandAsync |
