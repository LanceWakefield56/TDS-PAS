# Schema `mrec`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## mrec.HomeMeds

A medicine the patient takes at home.

Patient information: **Yes**. Class `HomeMed` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Medicine | nvarchar(200) | No link | Medicine name. |
| Dose | nvarchar(200) | Yes | Dose as written, with its unit. |
| Route | nvarchar(200) | Yes | How the medicine is given, for example oral or IV. |
| Frequency | nvarchar(200) | Yes | How often. |
| Source | nvarchar(30) | No link | Where it came from. Values: Patient, Whanau, GeneralPractice, Pharmacy, NationalRecord, Other. |
| LastTaken | date | Yes | When it was last taken. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No link | User who recorded this. |

- Index: PatientId

**Rules and history.** PatientId, Medicine, Dose, Route, Frequency, Source Patient/Whanau/GeneralPractice/Pharmacy/NationalRecord/Other, LastTaken, Notes, IsActive, RecordedAt/By

## mrec.Items

The decision about one medicine on admission or discharge.

Patient information: **Yes**. Class `RecItem` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ReconciliationId | uniqueidentifier | No link | Link to mrec.Reconciliations. |
| HomeMedId | uniqueidentifier | Yes | The home medicine. |
| Medicine | nvarchar(200) | No link | Medicine name. |
| Dose | nvarchar(200) | Yes | Dose as written, with its unit. |
| Decision | nvarchar(30) | No link | Continue, change, withhold, stop or new. Values: Continue, Change, Withhold, Stop, New. |
| Reason | nvarchar(500) | Yes | Reason given by the user. |

- Index: ReconciliationId

**Rules and history.** ReconciliationId, HomeMedId, Medicine, Dose, Decision Continue/Change/Withhold/Stop/New, Reason

## mrec.Reconciliations

A check of home medicines on admission or discharge.

Patient information: **Yes**. Class `Reconciliation` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Stage | nvarchar(30) | No link | Admission or discharge. Values: Admission, Discharge. |
| SourcesChecked | nvarchar(200) | No link | Sources checked, comma separated (at least two is best practice). |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| CompletedAt | datetimeoffset | No link | When it was finished. |
| CompletedBy | nvarchar(200) | No link | User who finished it. |

- Index: PatientId, CompletedAt

**Rules and history.** PatientId, Stage Admission/Discharge, SourcesChecked, Notes, CompletedAt/By
