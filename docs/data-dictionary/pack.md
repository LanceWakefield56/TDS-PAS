# Schema `pack`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## pack.Records

One filled-in pack form for a patient, with the worked-out score, band and warnings.

Patient information: **Yes**. Class `PackRecord` in [PacksModel.cs](../../src/Modules/BrightPAS.Modules.Packs/PacksModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Pack | nvarchar(20) | No | Gynae/gensurg/endoscopy/urology/ortho/ent/eye/plastics/vascular/paeds/dental/physio. |
| Form | nvarchar(30) | No | Form from the specialty pack. |
| Answers | nvarchar(2000) | No | The answers as JSON (key → value). |
| Score | decimal(8,2) | Yes | The score. |
| Result | nvarchar(300) | No | What the score means. |
| Warnings | nvarchar(500) | Yes | Findings that need attention. |
| Note | nvarchar(1000) | Yes | Free-text note. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |

- Index: Pack, At
- Index: PatientId, At

**Rules and history.** **pack.Records:** PatientId, Pack (gynae/gensurg/endoscopy/urology/ortho/ent/eye/plastics/vascular/paeds/dental/physio), Form, Answers (JSON), Score, Result, Warnings, Note, At, By. **R**

## pack.Settings

A pack switched off by the hospital (packs are on unless listed here as off).

Patient information: **No link**. Class `PackSetting` in [PacksModel.cs](../../src/Modules/BrightPAS.Modules.Packs/PacksModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Pack** (key) | nvarchar(20) | No | Key. |
| IsOn | bit | No | True when the pack is in use. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

**Rules and history.** **pack.Settings:** Pack (key), IsOn, UpdatedAt/By. Packs are on unless a row turns them off. **P**
