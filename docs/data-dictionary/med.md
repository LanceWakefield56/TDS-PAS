# Schema `med`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## med.Scores

A score kept in the patient's record (CURB-65, ABCD², Child-Pugh, eGFR, Wells PE).

Patient information: **Yes**. Class `MedScore` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Kind | nvarchar(20) | No | Which kind it is; see the values. |
| Answers | nvarchar(1000) | No | The answers used, so the score can be checked. |
| Value | decimal(7,2) | No | The value. |
| Result | nvarchar(60) | No | The score or class. |
| Advice | nvarchar(300) | No | Suggested action; the clinician decides. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |

- Index: Kind
- Index: PatientId, At
