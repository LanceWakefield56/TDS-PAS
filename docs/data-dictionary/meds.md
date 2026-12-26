# Schema `meds`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## meds.AllergyLinks

Links a patient allergy alert to what it is an allergy to – an ingredient or "group:CODE" – so checks do not rely on reading free text.

Patient information: **Yes**. Class `AllergyLink` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **AlertId** (key) | uniqueidentifier | No | Link to patients.Alerts. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Term | nvarchar(160) | No | Ingredient or group the allergy was linked to. |
| LinkedBy | nvarchar(100) | No | User who linked it. |
| LinkedAt | datetimeoffset | No | When it was linked. |

- Index: PatientId

**Rules and history.** Patient allergy alert → ingredient or group:CODE. AlertId → patients.Alerts, PatientId → patients.Patients, Term

## meds.CheckFindings

One warning from a medicine check.

Patient information: **Yes**. Class `MedicineCheckFinding` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **CheckId** (key) | uniqueidentifier | No | Link to meds.Checks. |
| **Sequence** (key) | int | No | Position in the list, lowest first. |
| Kind | nvarchar(12) | No | Which kind it is; see the values. Values: Allergy, Dose, Interaction, Duplicate, NotChecked. |
| Severity | nvarchar(6) | No | How serious; see the values. Values: Info, Warn, Stop. |
| Text | nvarchar(500) | No | The wording. |
| RuleRef | nvarchar(60) | Yes | The rule that raised it. |

**Rules and history.** What a check found. (CheckId, Sequence), Kind, Severity, Text, RuleRef

## meds.Checks

A check of one medicine for one patient: what was found and what the clinician did.

Patient information: **Yes**. Class `MedicineCheck` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| EpisodeId | uniqueidentifier | Yes | The episode of care this belongs to. → emr.Episodes. |
| MedicationId | uniqueidentifier | Yes | The eMR medicine row it was recorded with. → emr.MedicationsGiven. |
| MedicineId | uniqueidentifier | Yes | Link to meds.Medicines. |
| MedicineText | nvarchar(150) | No | Medicine as typed. |
| Dose | nvarchar(60) | No | Dose as written, with its unit. |
| Route | nvarchar(30) | No | How the medicine is given, for example oral or IV. |
| Result | nvarchar(12) | No | Result; see the values. Values: Clear, Warnings, Overridden, Stopped, NotChecked. |
| OverrideReason | nvarchar(500) | Yes | Why a warning was overridden. |
| RuleSetVersion | int | Yes | Version of the rules used. |
| Mode | nvarchar(8) | No | Advise or enforce at the time. Values: Off, Advise, Enforce. |
| CheckedAt | datetimeoffset | No | When it was checked. |
| CheckedBy | nvarchar(100) | No | User who checked it. |

- Index: EpisodeId
- Index: MedicationId
- Index: MedicineId
- Index: PatientId, CheckedAt
- Index: Result, CheckedAt

**Rules and history.** Each check of a medicine for a patient. Id, PatientId → patients.Patients, EpisodeId → emr.Episodes, MedicationId → emr.MedicationsGiven, MedicineId → Medicines, Result, OverrideReason, RuleSetVersion, Mode, CheckedAt, CheckedBy

## meds.CrossReactions

An allergy to one group that may also apply to another (penicillins → cephalosporins).

Patient information: **No link**. Class `CrossReaction` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| RuleSetId | uniqueidentifier | No | Link to meds.RuleSets. |
| FromGroup | nvarchar(20) | No | Group the patient is allergic to. |
| ToGroup | nvarchar(20) | No | Group that may also cause a reaction. |
| Severity | nvarchar(6) | No | How serious; see the values. Values: Info, Warn, Stop. |
| Message | nvarchar(500) | No | Message text. |

- Unique: RuleSetId, FromGroup, ToGroup

**Rules and history.** Allergy to one group that may apply to another. Id, RuleSetId, FromGroup, ToGroup, Severity, Message

## meds.DoseRules

A dose limit for an ingredient, optionally by route and age band. Limits are in Unit (mg, microgram, unit or mmol); any can be blank. Age band: MinAgeYears ≤ age < MaxAgeYears.

Patient information: **No link**. Class `DoseRule` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| RuleSetId | uniqueidentifier | No | Link to meds.RuleSets. |
| Code | nvarchar(20) | No | Short code that identifies the row to users. |
| Ingredient | nvarchar(150) | No | Active ingredient. |
| Route | nvarchar(30) | Yes | Blank = any route. Otherwise e.g. Oral, IV, IM, SC, PR, Topical, Infiltration. |
| MinAgeYears | int | Yes | Youngest age. |
| MaxAgeYears | int | Yes | Oldest age. |
| MinWeightKg | decimal(6,2) | Yes | Weight band (0.27.0, from the NZ Formulary): MinWeightKg ≤ weight &lt; MaxWeightKg. A banded rule needs the weight to apply. |
| MaxWeightKg | decimal(6,2) | Yes | Applies up to this weight in kg. |
| Unit | nvarchar(12) | No | Unit of measure. |
| MaxSingle | decimal(12,4) | Yes | Largest single dose. |
| MaxDaily | decimal(12,4) | Yes | Largest dose in 24 hours. |
| MaxSinglePerKg | decimal(10,4) | Yes | Largest single dose per kg. |
| MaxDailyPerKg | decimal(10,4) | Yes | Largest dose per kg in 24 hours. |
| MinIntervalHours | decimal(6,2) | Yes | Shortest time between doses, in hours. |
| Severity | nvarchar(6) | No | How serious; see the values. Values: Info, Warn, Stop. |
| Reference | nvarchar(300) | Yes | Reference given by the other party. |
| Note | nvarchar(500) | Yes | Free-text note. |

- Unique: RuleSetId, Code

**Rules and history.** Dose limits per ingredient, route and age band. Id, RuleSetId, Code, Ingredient, Route, MinAgeYears, MaxAgeYears, Unit, MaxSingle, MaxDaily, MaxSinglePerKg, MaxDailyPerKg, MinIntervalHours, Severity

## meds.GroupMembers

An ingredient or word that belongs to a medicine group.

Patient information: **No link**. Class `MedicineGroupMember` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **GroupId** (key) | uniqueidentifier | No | Link to meds.Groups. |
| **Term** (key) | nvarchar(150) | No | Ingredient name (lower case), or a keyword when IsKeyword. |
| IsKeyword | bit | No | True for a word to look for, false for an ingredient. |

**Rules and history.** Ingredient members and keywords of a group. (GroupId, Term), IsKeyword

## meds.Groups

A group of medicines – an allergy class (penicillins, cephalosporins, NSAIDs) and/or a class used in interaction rules (QT-prolonging, anticoagulants). Members are ingredient names; keywords are extra words that identify the group in allergy text ("penicillin", "sulpha").

Patient information: **No link**. Class `MedicineGroup` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| RuleSetId | uniqueidentifier | No | Link to meds.RuleSets. |
| Code | nvarchar(20) | No | Short code that identifies the row to users. |
| Name | nvarchar(100) | No | Name shown on screen. |
| AllergyClass | bit | No | An allergy to one member is checked against the other members. |
| SameGroupSeverity | nvarchar(6) | No | For allergy classes: how serious giving another member is (penicillins Stop; opioids, often intolerance, Warn). Values: Info, Warn, Stop. |

- Unique: RuleSetId, Code

**Rules and history.** Allergy and interaction classes. Id, RuleSetId, Code, Name, AllergyClass, SameGroupSeverity

## meds.ImportProfiles

A saved column layout for importing a medicines file (e.g. the NZULM monthly file), so each month is one click.

Patient information: **No link**. Class `ImportProfile` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Name | nvarchar(100) | No | Unique. |
| Source | nvarchar(10) | No | Where it came from. |
| NameColumn | nvarchar(100) | No | Column with the medicine name. |
| NzmtColumn | nvarchar(100) | Yes | Column with the NZMT id. |
| FormColumn | nvarchar(100) | Yes | Column with the form. |
| RouteColumn | nvarchar(100) | Yes | Column with the route. |
| IngredientColumn | nvarchar(100) | Yes | Column with the ingredient. |
| AmountColumn | nvarchar(100) | Yes | Column with the strength. |
| UnitColumn | nvarchar(100) | Yes | Column with the unit. |
| PerMlColumn | nvarchar(100) | Yes | Column with the mL the strength is in. |
| GtinColumn | nvarchar(100) | Yes | Column with the pack barcode. |
| DeactivateMissing | bit | No | Medicines from this source that are not in the new file are made inactive (monthly full files). |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Unique: Name

**Rules and history.** Saved column layouts for monthly file imports. Id, Name (unique), Source, *Column, DeactivateMissing

## meds.ImportRuns

One import of a medicines file – what it did, kept for the audit trail.

Patient information: **No link**. Class `ImportRun` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| FileName | nvarchar(260) | No | Name of the file as it was given. |
| Source | nvarchar(10) | No | Where it came from. |
| Rows | int | No | Rows read. |
| Added | int | No | Medicines added. |
| Updated | int | No | Medicines changed. |
| Deactivated | int | No | Medicines made inactive. |
| Skipped | int | No | Rows left out. |
| Problems | nvarchar(4000) | Yes | Problems found. |
| ImportedAt | datetimeoffset | No | When it was imported. |
| ImportedBy | nvarchar(100) | No | User who imported it. |

- Index: ImportedAt

**Rules and history.** Each file import: rows, added, updated, made inactive, problems. Id, FileName, Source, ImportedAt

## meds.IngredientAliases

Another name for an ingredient – brand names, older or overseas names (lignocaine, Panadol, acetaminophen). Lower case, unique.

Patient information: **Yes**. Class `IngredientAlias` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| IngredientId | uniqueidentifier | No | Link to meds.Ingredients. |
| Alias | nvarchar(150) | No | Other name. |

- Index: IngredientId
- Unique: Alias

**Rules and history.** Other names for an ingredient (brand, older, overseas), unique. Id, IngredientId → Ingredients, Alias

## meds.Ingredients

An active ingredient (substance), named as in the NZMT, lower case (e.g. "paracetamol"). Rules refer to ingredients by name.

Patient information: **No link**. Class `Ingredient` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Name | nvarchar(150) | No | Name shown on screen. |
| NzmtId | nvarchar(20) | Yes | NZMT substance id (SCTID), when known. |

- Index: NzmtId (only rows where [NzmtId] IS NOT NULL)
- Unique: Name

**Rules and history.** Active ingredients (NZMT substance names, lower case, unique). Id, Name, NzmtId

## meds.Interactions

Two medicines that should not be given together, or only with care. Each side is an ingredient name or "group:CODE". The same group on both sides means any two different members (two QT-prolonging medicines).

Patient information: **No link**. Class `InteractionRule` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| RuleSetId | uniqueidentifier | No | Link to meds.RuleSets. |
| Code | nvarchar(20) | No | Short code that identifies the row to users. |
| TermA | nvarchar(150) | No | First ingredient or group. |
| TermB | nvarchar(150) | No | Second ingredient or group. |
| Severity | nvarchar(6) | No | How serious; see the values. Values: Info, Warn, Stop. |
| Effect | nvarchar(300) | No | What may happen. |
| Advice | nvarchar(500) | Yes | What to do. |
| Reference | nvarchar(300) | Yes | Reference given by the other party. |

- Unique: RuleSetId, Code

**Rules and history.** Two ingredients/groups with an effect and advice. Id, RuleSetId, Code, TermA, TermB, Severity, Effect, Advice

## meds.MedicineGtins

A pack barcode (GTIN-8/12/13/14) for a medicine – scanned when giving it.

Patient information: **Yes**. Class `MedicineGtin` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Gtin** (key) | nvarchar(14) | No | Pack barcode number (GTIN). |
| MedicineId | uniqueidentifier | No | Link to meds.Medicines. |

- Index: MedicineId

**Rules and history.** Pack barcodes (GTIN-14). Gtin, MedicineId

## meds.MedicineIngredients

An ingredient of a medicine with its strength per dose unit (tablet, capsule, vial) or per PerMl mL for liquids.

Patient information: **Yes**. Class `MedicineIngredient` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **MedicineId** (key) | uniqueidentifier | No | Link to meds.Medicines. |
| **IngredientId** (key) | uniqueidentifier | No | Link to meds.Ingredients. |
| Amount | decimal(12,4) | Yes | Amount of money or quantity, in the unit the table uses. |
| Unit | nvarchar(12) | Yes | mg, microgram, g, unit or mmol. |
| PerMl | decimal(10,3) | Yes | For liquids: the amount is in this many mL (10 mg/mL → Amount 10, PerMl 1; 1 g in 100 mL → 1000 mg, PerMl 100). |

- Index: IngredientId

**Rules and history.** Ingredient strength per dose unit, or per PerMl mL for liquids. (MedicineId, IngredientId), Amount, Unit, PerMl

## meds.Medicines

A medicine as it is given: product, strength and form (e.g. "Paracetamol 1 g/100 mL injection").

Patient information: **No link**. Class `Medicine` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Name | nvarchar(250) | No | Name shown on screen. |
| NzmtId | nvarchar(20) | Yes | NZMT id (MPUU/TPUU SCTID) when imported from the NZULM. |
| Form | nvarchar(60) | Yes | Tablet, injection and so on. |
| DefaultRoute | nvarchar(30) | Yes | Usual route. |
| Source | nvarchar(10) | No | "TDS" (entered or imported from TDS's list), "NZULM" (monthly file) or "Example" (starter list). |
| OnFormulary | bit | No | On TDS's formulary – shown first when charting. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Index: Name
- Index: OnFormulary, IsActive
- Unique: NzmtId (only rows where [NzmtId] IS NOT NULL)

**Rules and history.** Products as given: name/strength/form, usual route, source TDS/NZULM/Example, on the TDS list, active. Id, Name, NzmtId (unique when set), Source, OnFormulary, IsActive

## meds.NzfDoses

One dosing line: indication, route, population and dose as published, with the limits BrightPAS read from it.

Patient information: **No link**. Class `NzfDose` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **MonographId** (key) | uniqueidentifier | No | Link to meds.NzfMonographs. |
| **Sequence** (key) | int | No | Position in the list, lowest first. |
| Indication | nvarchar(300) | No | Why it was requested or given. |
| Route | nvarchar(150) | No | How the medicine is given, for example oral or IV. |
| RouteCodes | nvarchar(60) | No | Routes the dose is for. |
| Population | nvarchar(200) | No | Adult, child and so on. |
| Dose | nvarchar(1000) | No | Dose as written, with its unit. |
| MinAgeYears | int | Yes | Youngest age. |
| MaxAgeYears | int | Yes | Oldest age. |
| MinWeightKg | decimal(6,2) | Yes | Lowest weight in kg. |
| MaxWeightKg | decimal(6,2) | Yes | Highest weight in kg. |
| Neonate | bit | No | True for newborn babies. |
| Unit | nvarchar(12) | Yes | Unit of measure. |
| MaxSingle | decimal(12,4) | Yes | Largest single dose. |
| MaxSinglePerKg | decimal(10,4) | Yes | Largest single dose per kg. |
| MaxDaily | decimal(12,4) | Yes | Largest dose in 24 hours. |
| MaxDailyPerKg | decimal(10,4) | Yes | Largest dose per kg in 24 hours. |
| IntervalHours | decimal(6,2) | Yes | Hours between doses. |
| Titration | bit | No | True when the dose is raised step by step. |

**Rules and history.** Dosing lines as published, with limits read from them. (MonographId, Sequence), Indication, Route, RouteCodes, Population, Dose, ages, weights, MaxSingle, MaxSinglePerKg, MaxDaily, MaxDailyPerKg, IntervalHours

## meds.NzfMonographs

A drug monograph from the NZF or NZFC: the sections a clinician checks, as published.

Patient information: **No link**. Class `NzfMonograph` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ReleaseId | uniqueidentifier | No | Link to meds.NzfReleases. |
| Name | nvarchar(200) | No | Name shown on screen. |
| BaseName | nvarchar(200) | No | The ingredient it is about (qualifiers and salt words removed) – how BrightPAS finds it. |
| Synonyms | nvarchar(300) | Yes | Other names. |
| Chapter | nvarchar(200) | Yes | Formulary chapter. |
| Indications | nvarchar(max) | Yes | What it is used for. |
| ContraIndications | nvarchar(max) | Yes | When it must not be used. |
| Cautions | nvarchar(max) | Yes | When to take care. |
| HepaticImpairment | nvarchar(max) | Yes | Use in liver disease. |
| RenalImpairment | nvarchar(max) | Yes | Use in kidney disease. |
| Pregnancy | nvarchar(max) | Yes | Use in pregnancy. |
| BreastFeeding | nvarchar(max) | Yes | Use when breastfeeding. |
| AdverseEffects | nvarchar(max) | Yes | Side effects. |
| PatientAdvice | nvarchar(max) | Yes | Advice for the patient. |
| OtherSections | nvarchar(max) | Yes | Other sections (JSON). |

- Index: ReleaseId, BaseName
- Index: ReleaseId, Name

**Rules and history.** Drug monographs of the current releases. Id, ReleaseId, Name, BaseName, Synonyms, Indications … PatientAdvice, OtherSections

## meds.NzfPreparations

A product listed under a formulary entry.

Patient information: **No link**. Class `NzfPreparation` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **MonographId** (key) | uniqueidentifier | No | Link to meds.NzfMonographs. |
| **Sequence** (key) | int | No | Position in the list, lowest first. |
| Form | nvarchar(150) | No | Tablet, injection and so on. |
| Strength | nvarchar(150) | No | Strength, with its unit. |
| Subsidy | nvarchar(150) | Yes | Funding status. |

**Rules and history.** Forms and strengths listed in a monograph. (MonographId, Sequence), Form, Strength, Subsidy

## meds.NzfReleases

One imported NZ Formulary PDF (monthly, first working day). Only the current release of each edition keeps its monographs.

Patient information: **No link**. Class `NzfRelease` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Edition | nvarchar(6) | No | NZF (adults) or NZFC (children). |
| ReleaseNumber | int | Yes | Release number from the NZ Formulary. |
| ReleaseDate | date | Yes | Date of the release. |
| FileName | nvarchar(260) | No | Name of the file as it was given. |
| Sha256 | nvarchar(64) | No | SHA-256 of the content, to prove that it has not changed. |
| Monographs | int | No | Number of entries. |
| Doses | int | No | Number of doses read. |
| IsCurrent | bit | No | True for the release in use. |
| Problems | nvarchar(2000) | Yes | Problems found when it was read. |
| ImportedAt | datetimeoffset | No | When it was imported. |
| ImportedBy | nvarchar(100) | No | User who imported it. |

- Index: ImportedAt
- Unique: Edition (only rows where [IsCurrent] = 1)

**Rules and history.** Each imported NZF/NZFC PDF; one current per edition. Id, Edition, ReleaseNumber, ReleaseDate, Sha256, IsCurrent, ImportedAt

## meds.NzfSettings

Where to download the NZF PDFs from each month (optional – files can always be uploaded).

Patient information: **No link**. Class `NzfSettings` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| NzfUrl | nvarchar(500) | Yes | Web address of the adult formulary. |
| NzfcUrl | nvarchar(500) | Yes | Web address of the children's formulary. |
| AutoDownload | bit | No | Download and import on the first working day of each month (the NZF release day), and daily after that until it succeeds. |
| WatchFolder | nvarchar(500) | Yes | A folder (network share or USB) checked every hour: any new NZF/NZFC PDF put there is imported, then moved to "imported". |
| LastCheckedAt | datetimeoffset | Yes | When it was last checked for a new release. |
| LastProblem | nvarchar(1000) | Yes | Last problem. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** Single row: download addresses, automatic download, watched folder, last check. Id = 1

## meds.ReactionCounters

The next reaction report number (one row).

Patient information: **No link**. Class `ReactionCounter` in [ReactionModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/ReactionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Next | int | No | The next number to give out. |

## meds.ReactionMedicines

A medicine or vaccine on a reaction report. At least one must be a suspect.

Patient information: **Yes**. Class `ReactionMedicine` in [ReactionModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/ReactionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **ReportId** (key) | uniqueidentifier | No | Link to meds.ReactionReports. |
| **Sequence** (key) | int | No | Position in the list, lowest first. |
| Name | nvarchar(250) | No | Medicine or vaccine, with the brand when known. |
| IsVaccine | bit | No | True for a vaccine: Medsafe then needs the batch number. |
| Role | nvarchar(12) | No | What part it played; see the values. Values: Suspect, Concomitant, Interacting. |
| Batch | nvarchar(60) | Yes | Batch number. |
| Dose | nvarchar(150) | Yes | Strength and how often. |
| Route | nvarchar(60) | Yes | How the medicine is given, for example oral or IV. |
| StartedOn | date | Yes | First day it was taken. |
| StoppedOn | date | Yes | Last day it was taken; empty = still taking it or not known. |
| Indication | nvarchar(200) | Yes | What it was for. |

## meds.ReactionReports

A suspected reaction to a medicine or vaccine in one patient, and the report made from it. After the first report has gone it can still be changed; ChangedSinceSent then shows that a follow-up report is due.

Patient information: **Yes**. Class `ReactionReport` in [ReactionModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/ReactionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(10) | No | Our number, RR00001. It goes on the report so Medsafe can quote it back. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Status | nvarchar(10) | No | Where the record is in its life; see the values. Values: Draft, Sent, Closed. |
| Reaction | nvarchar(250) | No | The reaction in a few words, e.g. "Widespread itchy rash". Medsafe's web form takes 250 characters. |
| Description | nvarchar(4000) | Yes | What happened, tests and treatment. |
| StartedOn | date | No | Day the reaction started. |
| StoppedOn | date | Yes | Day the reaction stopped, when it has. |
| Outcome | nvarchar(24) | No | How the patient is now; see the values. Values: Unknown, Recovered, Recovering, NotRecovered, RecoveredWithSequelae, Fatal. |
| Seriousness | int | No | Why it is serious: the sum of the values, 0 = not serious. Values: 0 = None; 1 = Death; 2 = LifeThreatening; 4 = Hospital; 8 = Disabling; 16 = BirthDefect; 32 = OtherImportant. |
| SeriousOther | nvarchar(200) | Yes | The important medical condition, when "other" is ticked. |
| Pregnant | bit | Yes | Pregnant at the time; empty = not known or does not apply. |
| LastPeriodOn | date | Yes | First day of the last period, when pregnant. |
| WeightKg | decimal(6,2) | Yes | Weight in kg. |
| HeightCm | int | Yes | Height in cm. |
| OtherInformation | nvarchar(4000) | Yes | Allergies, other illnesses, kidney or liver disease, and what happened if the medicine was given again. |
| IncludeNhi | bit | No | True puts the patient's NHI on the report. Otherwise it shows initials and our number only. |
| ReporterName | nvarchar(150) | No | Who is reporting: the person Medsafe can ask. |
| ReporterProfession | nvarchar(60) | No | Doctor, nurse, pharmacist and so on. |
| ReporterPhone | nvarchar(40) | Yes | Reporter's phone. |
| ReporterEmail | nvarchar(200) | Yes | Reporter's email. A phone or an email is needed before sending. |
| MedsafeReference | nvarchar(60) | Yes | The number Medsafe gave the report. Follow-up reports quote it. |
| AlertId | uniqueidentifier | Yes | The allergy alert made from this report on the patient's record. → patients.Alerts. |
| ClosedReason | nvarchar(300) | Yes | Why it was closed without a report. |
| ChangedSinceSent | bit | No | True when something on the report changed after it was last sent: a follow-up report is due. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Index: AlertId
- Index: PatientId, CreatedAt
- Index: Status, ChangedSinceSent
- Unique: Number

## meds.ReactionSends

One report that went to Medsafe: the first or a follow-up. Rows are never changed or deleted.

Patient information: **Yes**. Class `ReactionSend` in [ReactionModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/ReactionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ReportId | uniqueidentifier | No | Link to meds.ReactionReports. |
| SentAt | datetimeoffset | No | When it was sent. |
| SentBy | nvarchar(100) | No | User who sent it. |
| Method | nvarchar(10) | No | How it went; see the values. Values: Email, OwnEmail, WebForm, Post. |
| Recipient | nvarchar(200) | Yes | The address it was emailed to. |
| FollowUp | bit | No | True for every report after the first. |

- Index: ReportId, SentAt

## meds.RuleSets

A version of TDS's medicine rules. One approved set is used for patients; an approved set never changes – edits start a new draft.

Patient information: **No link**. Class `MedRuleSet` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Version | int | No | Unique. |
| Name | nvarchar(150) | No | Name shown on screen. |
| Status | nvarchar(10) | No | Where the record is in its life; see the values. Values: Draft, Approved, Retired. |
| IsExample | bit | No | Built from BrightPAS's example rules – must be reviewed before use. |
| Notes | nvarchar(2000) | Yes | Free-text notes. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| ApprovedBy | nvarchar(150) | Yes | User who approved it. |
| ApprovedRole | nvarchar(100) | Yes | Role of the person who approved it. |
| ApprovedAt | datetimeoffset | Yes | When it was approved. |
| ApprovalNote | nvarchar(1000) | Yes | Note written by the approver. |

- Unique: Status (only rows where [Status] = 'Approved')
- Unique: Version

**Rules and history.** Versioned medicine rules; one Approved (filtered unique index). Id, Version (unique), Status, IsExample, ApprovedBy/At, ApprovalNote

## meds.Settings

Settings for medicine checks (one row).

Patient information: **No link**. Class `MedSettings` in [MedicinesModel.cs](../../src/Modules/BrightPAS.Modules.Medicines/MedicinesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Mode | nvarchar(8) | No | New installs and upgrades start at Advise (shown, never blocked) so nothing is held up until the rules are approved. Values: Off, Advise, Enforce. |
| CheckRegularMedicines | bit | No | Check against the medicines the patient listed in the pre-admission questionnaire. |
| DuplicateWithinMinutes | int | No | The same ingredient given again within this many minutes (with no interval rule) is flagged as a possible double dose. |
| ReactionReportEmail | nvarchar(200) | No | Where reaction reports are emailed (0.93.0): Medsafe's CARM address unless the hospital changes it. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** Single row: Mode (Off/Advise/Enforce), CheckRegularMedicines, DuplicateWithinMinutes. Id = 1
