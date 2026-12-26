# BrightPAS.Modules.Medicines

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Medicines and medicine safety checks (0.27.0, ADR 0040). The medicines list (NZULM monthly files and TDS's own list – names, NZMT codes, ingredients, strengths, barcodes) and TDS's clinician-approved, versioned medicine rules (dose limits, allergy groups and cross-reactions, interactions). Every medicine charted in the clinical record is checked against the patient's allergies, age, weight, what has already been given and their regular medicines. NZULM carries no dosing or interaction information, so the rules are TDS's own until a licensed source (e.g. the NZ Formulary) is added. BrightPAS suggests; the clinician decides.

## [MedicineCatalogue.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicineCatalogue.cs)

| Name | Kind | Note |
|---|---|---|
| IngredientEdit | record | Part of MedicineEdit.Ingredients. |
| MedicineEdit | record | Request body for POST /api/medicines/catalogue and PUT /api/medicines/catalogue/{id:guid}. |
| MedicineRow | record | Returned by MedicineCatalogue.SearchAsync. |
| ImportMapping | record | Input to MedicineCatalogue.ImportAsync. |
| MedicineCatalogue | class | The medicines list: search, TDS's own entries, the starter list, ingredient aliases, barcodes and file imports (NZULM monthly files or TDS's own list) with a saved column layout. Rules refer to ingredients by name, so re-importing never breaks the rules. |

## [MedicineChecks.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicineChecks.cs)

| Name | Kind | Note |
|---|---|---|
| IngredientAmount | record | An ingredient amount in a base unit: mg (all masses), unit or mmol. Amount is null when the dose could not be worked out. |
| ProposedMedicine | record | The medicine about to be given, already resolved to ingredients and amounts. |
| GivenBefore | record | A medicine already given to the patient (any episode, last 24 hours), resolved to one ingredient. |
| PatientAllergy | record | An active allergy alert, with the ingredient or "group:CODE" it is linked to (if linked). |
| RegularMedicine | record | Part of CheckContext.Regular. |
| CheckContext | record | Input to MedicineChecks.Check, MedicineChecks.ResolveAllergies and others. |
| Finding | record | Returned by MedicineChecks.Check, and passed to MedicineChecks.Worst. |
| TermIndex | class | Finds ingredient names (and their aliases – brand and older names) in free text such as an allergy alert or the questionnaire's medicines list. Matching is whole words, case and punctuation insensitive. |
| DoseParser | class | Reads a dose as written ("1 g", "500mg", "2 tablets", "10 mL", "1-2 tabs", "50 micrograms"). |
| Routes | class | Route names as charted, reduced to a short standard set so rules match ("intravenous", "IV bolus" → IV). |
| MedicineChecks | class | The medicine safety checks (pure – no database). Change check behaviour here only, with a test (MedicinesTests). Allergies are always checked by name; dose limits, allergy groups, cross-reactions and interactions come from the approved rule set. |
| MedicineChecks.Allergen | record | Returned by MedicineChecks.ResolveAllergies. |

## [MedicineExamples.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicineExamples.cs)

| Name | Kind | Note |
|---|---|---|
| ExampleIngredient | record | Returned by MedicineExamples.I, and passed to MedicineExamples.M. |
| ExampleMedicine | record | Returned by MedicineExamples.M. |
| MedicineExamples | class | BrightPAS's starter medicines list and EXAMPLE medicine rules for a NZ day-surgery unit. The rules are a starting point only: they are loaded as a draft that TDS's clinicians must check line by line against current NZ references (NZ Formulary, Medsafe data sheets, ANZCA guidance) and approve before patients are checked against them. Not clinically approved. |

## [MedicineRulesService.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicineRulesService.cs)

| Name | Kind | Note |
|---|---|---|
| DoseRuleEdit | record | Part of MedRuleSetEdit.DoseRules and NzfSuggestion.Rule. |
| GroupEdit | record | Part of MedRuleSetEdit.Groups. |
| CrossReactionEdit | record | Part of MedRuleSetEdit.CrossReactions. |
| InteractionEdit | record | Part of MedRuleSetEdit.Interactions. |
| MedRuleSetEdit | record | Request body for PUT /api/medicines/rules/{id:guid}. |
| MedicineRulesService | class | Versioned medicine rules (same pattern as the triage rules). A draft can be edited; approving it (a clinician with the approval permission, with a note) makes it the set used for patients and retires the previous one. An approved set never changes – edits start a new draft copy. |

## [MedicineSafetyService.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicineSafetyService.cs)

| Name | Kind | Note |
|---|---|---|
| SafetyRequest | record | Input to MedicineSafetyService.CheckAsync. |
| PatientFacts | record | What the rest of BrightPAS knows about the patient (gathered by the web app from Patients, eMR and the questionnaire). |
| SafetyResult | record | Returned by MedicineSafetyService.CheckAsync. |
| CheckRow | record | Returned by MedicineSafetyService.ChecksAsync. |
| MedSettingsEdit | record | Request body for PUT /api/medicines/settings. |
| MedicineSafetyService | class | Runs the medicine checks for a patient and keeps a record of each check, its findings and any override reason. The web app supplies the patient facts (PatientFacts); this service resolves medicines to ingredients and amounts and applies the approved rules. |

## [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs)

| Name | Kind | Note |
|---|---|---|
| MedicinesModule | class | Medicines and medicine safety checks (0.27.0, ADR 0040). The medicines list (NZULM monthly files and TDS's own list – names, NZMT codes, ingredients, strengths, barcodes) and TDS's clinician-approved, versioned medicine rules (dose limits, allergy groups and cross-reactions, interactions). Every medicine charted in the clinical record is checked against the patient's allergies, age, weight, what has already been given and their regular medicines. NZULM carries no dosing or interaction information, so the rules are TDS's own until a licensed source (e.g. the NZ Formulary) is added. BrightPAS suggests; the clinician decides. |
| CheckSeverity | enum | How serious a finding is. Stop needs a reason to go ahead (when the checks are enforced); Warn is shown; Info explains what was not checked. |
| FindingKind | enum | Choices for Finding.Kind and MedicineCheckFinding.Kind. |
| MedRuleSetStatus | enum | Choices for MedRuleSet.Status. |
| CheckMode | enum | Off: no checks. Advise: findings are shown, nothing is blocked. Enforce: a Stop finding needs an override reason. |
| CheckResult | enum | Choices for SafetyResult.Result, CheckRow.Result, MedicineCheck.Result. |
| Ingredient | class | An active ingredient (substance), named as in the NZMT, lower case (e.g. "paracetamol"). Rules refer to ingredients by name. |
| IngredientAlias | class | Another name for an ingredient – brand names, older or overseas names (lignocaine, Panadol, acetaminophen). Lower case, unique. |
| Medicine | class | A medicine as it is given: product, strength and form (e.g. "Paracetamol 1 g/100 mL injection"). |
| MedicineIngredient | class | An ingredient of a medicine with its strength per dose unit (tablet, capsule, vial) or per PerMl mL for liquids. |
| MedicineGtin | class | A pack barcode (GTIN-8/12/13/14) for a medicine – scanned when giving it. |
| ImportProfile | class | A saved column layout for importing a medicines file (e.g. the NZULM monthly file), so each month is one click. |
| ImportRun | class | One import of a medicines file – what it did, kept for the audit trail. |
| MedRuleSet | class | A version of TDS's medicine rules. One approved set is used for patients; an approved set never changes – edits start a new draft. |
| DoseRule | class | A dose limit for an ingredient, optionally by route and age band. Limits are in Unit (mg, microgram, unit or mmol); any can be blank. Age band: MinAgeYears ≤ age &lt; MaxAgeYears. |
| MedicineGroup | class | A group of medicines – an allergy class (penicillins, cephalosporins, NSAIDs) and/or a class used in interaction rules (QT-prolonging, anticoagulants). Members are ingredient names; keywords are extra words that identify the group in allergy text ("penicillin", "sulpha"). |
| MedicineGroupMember | class | An ingredient or word that belongs to a medicine group. |
| CrossReaction | class | An allergy to one group that may also apply to another (penicillins → cephalosporins). |
| InteractionRule | class | Two medicines that should not be given together, or only with care. Each side is an ingredient name or "group:CODE". The same group on both sides means any two different members (two QT-prolonging medicines). |
| AllergyLink | class | Links a patient allergy alert to what it is an allergy to – an ingredient or "group:CODE" – so checks do not rely on reading free text. |
| MedSettings | class | Settings for medicine checks (one row). |
| MedicineCheck | class | A check of one medicine for one patient: what was found and what the clinician did. |
| MedicineCheckFinding | class | One warning from a medicine check. |
| NzfRelease | class | One imported NZ Formulary PDF (monthly, first working day). Only the current release of each edition keeps its monographs. |
| NzfMonograph | class | A drug monograph from the NZF or NZFC: the sections a clinician checks, as published. |
| NzfDose | class | One dosing line: indication, route, population and dose as published, with the limits BrightPAS read from it. |
| NzfPreparation | class | A product listed under a formulary entry. |
| NzfSettings | class | Where to download the NZF PDFs from each month (optional – files can always be uploaded). |
| MedicinesDbContext | class | Database tables of the Medicines and medicine safety module and how they are stored (keys, lengths, indexes). |
| MedicinesDbContextFactory | class | Lets the dotnet ef tool create MedicinesDbContext when a migration is made. Not used when BrightPAS runs. |

## [NzfParser.cs](../../src/Modules/BrightPAS.Modules.Medicines/NzfParser.cs)

| Name | Kind | Note |
|---|---|---|
| NzfLine | record | One line of text from a PDF page: left position (points), font size, bold, and the words joined. |
| NzfDoseRow | record | Returned by NzfParser.ParseDosing and NzfParser.ReadPopulationLine. |
| NzfPrep | record | Input to NzfParser.ParsePreps. |
| NzfMono | record | Returned by NzfParser.ParseMono. |
| NzfDocumentParsed | record | Returned by NzfParser.Parse, and passed to NzfService.AddNamesAsync. |
| NzfParser | class | Turns the NZ Formulary / NZ Formulary for Children PDF (one drug monograph after another, made from the NZF website) into structured monographs: sections (indications, contra-indications, cautions, hepatic and renal impairment, pregnancy, breast-feeding, adverse effects, patient advice), the dosing regimen (indication → route → population line) with the limits read from each line, and the preparations. Pure – change reading rules here only, with a test (NzfTests). The layout signals are the NZF's own: drug names in large bold type, section headings in bold on their own line, dosing populations in bold and indented under the route. |

## [NzfPdf.cs](../../src/Modules/BrightPAS.Modules.Medicines/NzfPdf.cs)

| Name | Kind | Note |
|---|---|---|
| NzfPdf | class | Reads the text lines of a PDF with their position and type (PdfPig, Apache-2.0) – the input to NzfParser. |

## [NzfService.cs](../../src/Modules/BrightPAS.Modules.Medicines/NzfService.cs)

| Name | Kind | Note |
|---|---|---|
| NzfImportResult | record | Returned by NzfService.ImportAsync. |
| NzfSettingsEdit | record | Request body for PUT /api/medicines/nzf/settings. |
| NzfSuggestion | record | Returned by NzfService.SuggestAsync. |
| NzfService | class | The NZ Formulary (NZF) and NZ Formulary for Children (NZFC) inside BrightPAS (0.27.0): imports the monthly PDFs (uploaded, or downloaded on the first working day of the month), keeps the current release's monographs, dosing lines and preparations, adds ingredient names and other names to the medicines list, gives dose information when TDS has no dose limit, and suggests dose limits for a draft rule set. The NZF contains no interaction data (it links to an online checker), so interactions remain TDS's own rules. |

## [ReactionModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/ReactionModel.cs)

| Name | Kind | Note |
|---|---|---|
| ReactionStatus | enum | Draft: being written. Sent: at least one report has gone. Closed: decided not to report, with a reason. |
| ReactionOutcome | enum | How the patient is now, in the choices of the CARM form. |
| ReactionSeriousness | enum | Why the reaction is serious (several can apply), as on the CARM form. None = not serious. Stored as the sum of the values. |
| ReactionMedicineRole | enum | What part a medicine played, in Medsafe's three roles. |
| ReactionSendMethod | enum | How a report went to Medsafe. Email is sent by BrightPAS; the others are recorded by the person who sent it. |
| ReactionReport | class | A suspected reaction to a medicine or vaccine in one patient, and the report made from it. After the first report has gone it can still be changed; ChangedSinceSent then shows that a follow-up report is due. |
| ReactionMedicine | class | A medicine or vaccine on a reaction report. At least one must be a suspect. |
| ReactionSend | class | One report that went to Medsafe: the first or a follow-up. Rows are never changed or deleted. |
| ReactionCounter | class | The next reaction report number (one row). |

## [ReactionService.cs](../../src/Modules/BrightPAS.Modules.Medicines/ReactionService.cs)

| Name | Kind | Note |
|---|---|---|
| ReactionMedicineEdit | record | A medicine line as typed on the reaction report form. |
| ReactionEdit | record | Request body for POST /api/medicines/reactions and PUT /api/medicines/reactions/{id}. Seriousness is a list of names, empty = not serious. |
| ReactionService | class | Reaction reports (0.93.0, ADR 0110): write, check, send and follow up reports of suspected adverse reactions. Medsafe needs four things for a valid report: a patient, a reporter who can be contacted, a suspect medicine and a reaction. A draft can be saved without the contact details; SendProblems stops it from being sent. The email itself is sent by the endpoint, which then calls RecordSentAsync. |

## Tables

- [meds.AllergyLinks](../data-dictionary/meds.md#medsallergylinks)
- [meds.CheckFindings](../data-dictionary/meds.md#medscheckfindings)
- [meds.Checks](../data-dictionary/meds.md#medschecks)
- [meds.CrossReactions](../data-dictionary/meds.md#medscrossreactions)
- [meds.DoseRules](../data-dictionary/meds.md#medsdoserules)
- [meds.GroupMembers](../data-dictionary/meds.md#medsgroupmembers)
- [meds.Groups](../data-dictionary/meds.md#medsgroups)
- [meds.ImportProfiles](../data-dictionary/meds.md#medsimportprofiles)
- [meds.ImportRuns](../data-dictionary/meds.md#medsimportruns)
- [meds.IngredientAliases](../data-dictionary/meds.md#medsingredientaliases)
- [meds.Ingredients](../data-dictionary/meds.md#medsingredients)
- [meds.Interactions](../data-dictionary/meds.md#medsinteractions)
- [meds.MedicineGtins](../data-dictionary/meds.md#medsmedicinegtins)
- [meds.MedicineIngredients](../data-dictionary/meds.md#medsmedicineingredients)
- [meds.Medicines](../data-dictionary/meds.md#medsmedicines)
- [meds.NzfDoses](../data-dictionary/meds.md#medsnzfdoses)
- [meds.NzfMonographs](../data-dictionary/meds.md#medsnzfmonographs)
- [meds.NzfPreparations](../data-dictionary/meds.md#medsnzfpreparations)
- [meds.NzfReleases](../data-dictionary/meds.md#medsnzfreleases)
- [meds.NzfSettings](../data-dictionary/meds.md#medsnzfsettings)
- [meds.ReactionCounters](../data-dictionary/meds.md#medsreactioncounters)
- [meds.ReactionMedicines](../data-dictionary/meds.md#medsreactionmedicines)
- [meds.ReactionReports](../data-dictionary/meds.md#medsreactionreports)
- [meds.ReactionSends](../data-dictionary/meds.md#medsreactionsends)
- [meds.RuleSets](../data-dictionary/meds.md#medsrulesets)
- [meds.Settings](../data-dictionary/meds.md#medssettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/medicines/aliases` | MedicinesAny | MedicinesModule.Id | MedicineCatalogue.AliasesAsync |
| POST `/api/medicines/aliases` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.AddAliasAsync |
| DELETE `/api/medicines/aliases/{alias}` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.RemoveAliasAsync |
| GET `/api/medicines/allergens` | MedicinesAny | MedicinesModule.Id | MedicineSafetyService.AllergenOptionsAsync |
| GET `/api/medicines/barcode/{code}` | MedicinesAny | MedicinesModule.Id | MedicineCatalogue.ByBarcodeAsync |
| POST `/api/medicines/catalogue` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.SaveAsync |
| POST `/api/medicines/catalogue/starter` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.LoadStarterAsync |
| GET `/api/medicines/catalogue/{id:guid}` | MedicinesAny | MedicinesModule.Id | MedicineCatalogue.GetAsync, MedicineCatalogue.IngredientNamesAsync |
| PUT `/api/medicines/catalogue/{id:guid}` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.SaveAsync |
| POST `/api/medicines/check` | EmrWrite | MedicinesModule.Id | MedicineSafetyService.CheckAsync |
| GET `/api/medicines/episodes/{id:guid}/checks` | MedicinesAny | MedicinesModule.Id | MedicineSafetyService.ChecksAsync |
| POST `/api/medicines/import` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.ImportAsync |
| GET `/api/medicines/import/profiles` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.ProfilesAsync |
| GET `/api/medicines/import/runs` | MedicinesAny | MedicinesModule.Id | MedicineCatalogue.RunsAsync |
| GET `/api/medicines/nzf` | MedicinesAny | MedicinesModule.Id | NzfService.SettingsAsync, NzfService.ReleasesAsync |
| POST `/api/medicines/nzf/import` | MedicinesCatalogue | MedicinesModule.Id | NzfService.ImportAsync |
| GET `/api/medicines/nzf/lookup` | MedicinesAny | MedicinesModule.Id | NzfService.ForIngredientAsync |
| GET `/api/medicines/nzf/monographs` | MedicinesAny | MedicinesModule.Id | NzfService.SearchAsync |
| GET `/api/medicines/nzf/monographs/{id:guid}` | MedicinesAny | MedicinesModule.Id | NzfService.MonographAsync |
| PUT `/api/medicines/nzf/settings` | MedicinesCatalogue | MedicinesModule.Id | NzfService.SaveSettingsAsync |
| GET `/api/medicines/patients/{id:guid}/allergies` | MedicinesAny | MedicinesModule.Id | MedicineSafetyService.LinksAsync |
| GET `/api/medicines/patients/{id:guid}/checks` | MedicinesAny | MedicinesModule.Id | MedicineSafetyService.ChecksAsync |
| DELETE `/api/medicines/patients/{pid:guid}/allergies/{alertId:guid}` | PatientAlertsManage | MedicinesModule.Id | MedicineSafetyService.UnlinkAsync |
| PUT `/api/medicines/patients/{pid:guid}/allergies/{alertId:guid}` | PatientAlertsManage | MedicinesModule.Id | MedicineSafetyService.LinkAsync |
| GET `/api/medicines/reactions/` | MedicinesReactions | MedicinesModule.Id | ReactionService.ListAsync |
| POST `/api/medicines/reactions/` | MedicinesReactions | MedicinesModule.Id | ReactionService.SaveAsync |
| GET `/api/medicines/reactions/settings` | MedicinesReactions | MedicinesModule.Id | ReactionService.EmailAddressAsync |
| PUT `/api/medicines/reactions/settings` | MedicinesApprove | MedicinesModule.Id | ReactionService.SaveEmailAddressAsync |
| PUT `/api/medicines/reactions/{id:guid}` | MedicinesReactions | MedicinesModule.Id | ReactionService.SaveAsync |
| POST `/api/medicines/reactions/{id:guid}/alert` | PatientAlertsManage | MedicinesModule.Id | ReactionService.FindAsync, PatientService.AddAlertAsync, ReactionService.LinkAlertAsync |
| POST `/api/medicines/reactions/{id:guid}/close` | MedicinesReactions | MedicinesModule.Id | ReactionService.CloseAsync |
| POST `/api/medicines/reactions/{id:guid}/email` | MedicinesReactions | MedicinesModule.Id | ReactionService.EmailAddressAsync, ReminderService.SettingsAsync, ReactionService.RecordSentAsync |
| POST `/api/medicines/reactions/{id:guid}/reference` | MedicinesReactions | MedicinesModule.Id | ReactionService.ReferenceAsync |
| POST `/api/medicines/reactions/{id:guid}/reopen` | MedicinesReactions | MedicinesModule.Id | ReactionService.CloseAsync |
| POST `/api/medicines/reactions/{id:guid}/sent` | MedicinesReactions | MedicinesModule.Id | ReactionService.RecordSentAsync |
| GET `/api/medicines/report` | MedicinesGovern | MedicinesModule.Id | MedicineSafetyService.SummaryAsync, MedicineSafetyService.ChecksAsync |
| GET `/api/medicines/rules` | MedicinesAny | MedicinesModule.Id | MedicineRulesService.ListAsync |
| POST `/api/medicines/rules/example` | MedicinesRules | MedicinesModule.Id | MedicineRulesService.SeedExampleAsync |
| DELETE `/api/medicines/rules/{id:guid}` | MedicinesRules | MedicinesModule.Id | MedicineRulesService.DeleteDraftAsync |
| GET `/api/medicines/rules/{id:guid}` | MedicinesAny | MedicinesModule.Id | MedicineRulesService.GetAsync |
| PUT `/api/medicines/rules/{id:guid}` | MedicinesRules | MedicinesModule.Id | MedicineRulesService.SaveDraftAsync |
| POST `/api/medicines/rules/{id:guid}/approve` | MedicinesApprove | MedicinesModule.Id | MedicineRulesService.ApproveAsync |
| POST `/api/medicines/rules/{id:guid}/copy` | MedicinesRules | MedicinesModule.Id | MedicineRulesService.CopyAsync |
| POST `/api/medicines/rules/{id:guid}/suggest-nzf` | MedicinesRules | MedicinesModule.Id | MedicineRulesService.GetAsync, NzfService.SuggestAsync |
| GET `/api/medicines/search` | MedicinesAny | MedicinesModule.Id | MedicineCatalogue.SearchAsync |
| GET `/api/medicines/settings` | MedicinesAny | MedicinesModule.Id | MedicineSafetyService.SettingsAsync, MedicineRulesService.ApprovedAsync |
| PUT `/api/medicines/settings` | MedicinesApprove | MedicinesModule.Id | MedicineSafetyService.SaveSettingsAsync |
