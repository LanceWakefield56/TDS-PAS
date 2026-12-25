# BrightPAS.Modules.Research

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

De-identified and anonymised reporting (spec 7.21). Licensed with Coding & statutory reporting ("reporting").

## [DeidEngine.cs](../../src/Modules/BrightPAS.Modules.Research/DeidEngine.cs)

| Name | Kind | Note |
|---|---|---|
| ColumnKind | enum | What a column holds, which decides how each level treats it (spec 7.21.2). DirectId: removed (name, NHI, MRN, address, phone, email). BirthDate: becomes an age band. Date: kept (pseudonymised) or month/year. Place: reduced to region. Clinician: coded A, B, C… (or removed). FreeText: removed. Ethnicity: released only with a Māori data governance note. Category/Number: kept. |
| ColumnDef | record | Input to DeidEngine.Apply and DeidEngine.Transform. |
| DataRow | record | A dataset row: the patient it belongs to (never output) and its values by column key. |
| DeidResult | record | Returned by DeidEngine.Apply, ExtractService.RunAsync and others, and passed to DeidEngine.Csv. |
| DeidEngine | class | De-identification, small-number suppression and the k-anonymity check (pure – change here only, with a test). |

## [ExtractService.cs](../../src/Modules/BrightPAS.Modules.Research/ExtractService.cs)

| Name | Kind | Note |
|---|---|---|
| IDatasetSource | interface | A dataset that can be extracted (implemented in the web app, which can read every module). |
| ExtractEdit | record | Request body for POST /api/research/extracts. |
| ExtractService | class | Extract requests (spec 7.21): build → (patient-level) Privacy Officer approval → release as an encrypted, watermarked, logged file. Aggregate extracts need no approval but are still suppressed and logged. |

## [ResearchModel.cs](../../src/Modules/BrightPAS.Modules.Research/ResearchModel.cs)

| Name | Kind | Note |
|---|---|---|
| ResearchModule | class | De-identified and anonymised reporting (spec 7.21). Licensed with Coding & statutory reporting ("reporting"). |
| DeidLevel | enum | Spec 7.21.1 levels (Identified is normal reporting, not offered here). |
| ExtractStatus | enum | Choices for Extract.Status. |
| ExtractPurpose | enum | Choices for ExtractEdit.Purpose and Extract.Purpose. |
| Extract | class | An extract request: what, why, for whom, at which level; approved by the Privacy Officer when patient-level. |
| ExtractColumn | class | One column of a de-identified extract and how it was changed. |
| StudyCode | class | Pseudonym linking key (spec 7.21.1): study code ↔ patient, readable only by the Privacy Officer. |
| ResearchSettings | class | Settings for de-identified extracts (one row). |
| ResearchDbContext | class | Database tables of the De-identified reporting module and how they are stored (keys, lengths, indexes). |
| ResearchDbContextFactory | class | Lets the dotnet ef tool create ResearchDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [research.ExtractColumns](../data-dictionary/research.md#researchextractcolumns)
- [research.Extracts](../data-dictionary/research.md#researchextracts)
- [research.Settings](../data-dictionary/research.md#researchsettings)
- [research.StudyCodes](../data-dictionary/research.md#researchstudycodes)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/research/extracts` | any | ResearchModule.LicenceId | ExtractService.ListAsync |
| POST `/api/research/extracts` | ResearchBuild | ResearchModule.LicenceId | ExtractService.CreateAsync |
| GET `/api/research/extracts/{id:guid}` | any | ResearchModule.LicenceId | ExtractService.GetAsync |
| POST `/api/research/extracts/{id:guid}/decide` | ResearchApprove | ResearchModule.LicenceId | ExtractService.DecideAsync |
| POST `/api/research/extracts/{id:guid}/download` | ResearchBuild | ResearchModule.LicenceId | ExtractService.ReleaseAsync, SecureExportService.ExportAsync |
| POST `/api/research/extracts/{id:guid}/key` | ResearchApprove | ResearchModule.LicenceId | ExtractService.StudyKeyAsync, SecureExportService.ExportAsync |
| POST `/api/research/extracts/{id:guid}/preview` | any | ResearchModule.LicenceId | ExtractService.PreviewAsync |
