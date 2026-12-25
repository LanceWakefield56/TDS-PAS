# BrightPAS.Modules.Packs

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Surgical and clinic packs module. Specialty forms and scores for gynaecology, general surgery, endoscopy, urology, orthopaedics, ENT, eye, plastics, vascular, paediatrics, dental and physiotherapy.

## [PackCatalogue.cs](../../src/Modules/BrightPAS.Modules.Packs/PackCatalogue.cs)

| Name | Kind | Note |
|---|---|---|
| PackField | record | A field on a pack form. Type is number, select, check or text. Options are [value, label] pairs. |
| PackOutcome | record | What a form works out: an optional score, a one-line result, warning signs and (rarely) errors in the answers. |
| PackPatient | record | What a form knows about the patient. |
| PackForm | record | Input to PackCatalogue.Check. |
| PackDef | record | Returned by PackCatalogue.Find. |
| Answers | class | Read helpers over the answers (already checked against the fields). |
| PackCatalogue | class | The packs and their forms (0.72.0). Scores follow the published methods; questionnaire wording may need the authors' licence. |

## [PackService.cs](../../src/Modules/BrightPAS.Modules.Packs/PackService.cs)

| Name | Kind | Note |
|---|---|---|
| PackInput | record | Request body for POST /api/packs/records. |
| PackView | record | Returned by PackService.CatalogueAsync. |
| PackService | class | Surgical and clinic packs (0.72.0): fill in a pack form for a patient, work out its score and warnings, keep it in the record. |

## [PacksModel.cs](../../src/Modules/BrightPAS.Modules.Packs/PacksModel.cs)

| Name | Kind | Note |
|---|---|---|
| PacksModule | class | The Surgical and clinic packs module. Specialty forms and scores for gynaecology, general surgery, endoscopy, urology, orthopaedics, ENT, eye, plastics, vascular, paediatrics, dental and physiotherapy. |
| PackRecord | class | One filled-in pack form for a patient, with the worked-out score, band and warnings. |
| PackSetting | class | A pack switched off by the hospital (packs are on unless listed here as off). |
| PackDbContext | class | Database tables of the Surgical and clinic packs module and how they are stored (keys, lengths, indexes). |
| PackDbContextFactory | class | Lets the dotnet ef tool create PackDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [pack.Records](../data-dictionary/pack.md#packrecords)
- [pack.Settings](../data-dictionary/pack.md#packsettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/packs/catalogue` | any | PacksModule.Id | PackService.CatalogueAsync |
| GET `/api/packs/patients/{id:guid}` | any | PacksModule.Id | PackService.ForPatientAsync |
| GET `/api/packs/recent/{pack}` | any | PacksModule.Id | PackService.RecentAsync |
| POST `/api/packs/records` | PacksRecord | PacksModule.Id | PackService.SaveAsync |
| POST `/api/packs/settings/{pack}` | PacksManage | PacksModule.Id | PackService.SetAsync |
