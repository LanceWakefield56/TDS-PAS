# Schema `card`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## card.Devices

A pacemaker or other cardiac device implanted in a patient.

Patient information: **Yes**. Class `CardDevice` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(30) | No link | Pacemaker, ICD, CRT, loop recorder. |
| Maker | nvarchar(60) | No link | Maker. |
| Model | nvarchar(60) | No link | Model name. |
| Serial | nvarchar(40) | No link | Serial number. |
| Implanted | date | No link | Date it was implanted. |
| MriConditional | bit | No link | True when MRI is allowed under conditions. |
| CheckMonths | int | No link | Months between checks. |
| LastCheck | date | Yes | Date of the last check. |
| NextCheck | date | No link | Date the next check is due. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| Note | nvarchar(500) | Yes | Free-text note. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Index: IsActive, NextCheck
- Index: PatientId
- Index: Serial

**Rules and history.** **card.Devices:** PatientId, Kind, Maker, Model, Serial, Implanted, MriConditional, CheckMonths, LastCheck, NextCheck, IsActive, Note, UpdatedAt/By.

## card.Procedures

A cardiology test or procedure, such as an ECG, echo or angiogram.

Patient information: **Yes**. Class `CardProcedure` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(16) | No link | Ecg/Echo/ExerciseTest/Holter/Angiogram/Pci/Pacemaker/Icd/Cardioversion/Ablation. Values: Ecg, Echo, ExerciseTest, Holter, Angiogram, Pci, Pacemaker, Icd, Cardioversion, Ablation. |
| Date | date | No link | The date. |
| Rhythm | nvarchar(60) | Yes | Heart rhythm seen. |
| Lvef | int | Yes | Left ventricular ejection fraction, percent (echo, angiogram). |
| Findings | nvarchar(2000) | No link | What was found. |
| Operator | nvarchar(100) | Yes | Person who did it. |
| Warnings | nvarchar(300) | Yes | Findings that need attention. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: Date
- Index: PatientId, Date

**Rules and history.** **card.Procedures:** PatientId, Kind (Ecg/Echo/ExerciseTest/Holter/Angiogram/Pci/Pacemaker/Icd/Cardioversion/Ablation), Date, Rhythm, Lvef, Findings, Operator, Warnings, At, By.

## card.Scores

A cardiology risk score worked out for a patient.

Patient information: **Yes**. Class `CardScore` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(20) | No link | Cha2ds2Vasc, HasBled or Heart. |
| Answers | nvarchar(1000) | No link | The answers used, so the score can be checked. |
| Score | int | No link | The score. |
| Advice | nvarchar(300) | No link | Suggested action; the clinician decides. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: PatientId, At
