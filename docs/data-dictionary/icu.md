# Schema `icu`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## icu.Fluids

Fluid given to or lost by an intensive care patient.

Patient information: **Yes**. Class `IcuFluid` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StayId | uniqueidentifier | No link | Link to icu.Stays. |
| At | datetimeoffset | No link | When it happened. |
| Ml | int | No link | Positive = in (IV, oral, feed); negative = out (urine, drains, losses). |
| What | nvarchar(100) | No link | Name of the fluid. |
| By | nvarchar(100) | No link | User who did it. |

- Index: StayId, At

**Rules and history.** **icu.Fluids:** StayId, At, Ml (+ in, − out), What, By.

## icu.Scores

A SOFA score from the worst values of the day.

Patient information: **Yes**. Class `IcuScore` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StayId | uniqueidentifier | No link | Link to icu.Stays. |
| Day | date | No link | Unique per stay. |
| PaO2FiO2 | int | Yes | Ratio of blood oxygen to inspired oxygen. |
| Ventilated | bit | No link | True when on a ventilator. |
| Platelets | int | Yes | Platelet count, ×10⁹/L. |
| Bilirubin | int | Yes | Bilirubin in µmol/L. |
| MeanArterialPressure | int | Yes | Mean arterial pressure in mmHg. |
| Vasopressors | int | No link | 0 none, 1 dopamine ≤5 or dobutamine, 2 dopamine >5 or (nor)adrenaline ≤0.1, 3 dopamine >15 or (nor)adrenaline >0.1. |
| Gcs | int | Yes | Glasgow Coma Scale, 3 to 15. |
| Creatinine | int | Yes | Creatinine in µmol/L. |
| UrineMlPerDay | int | Yes | Urine in mL per day. |
| Respiration | int | No link | Lung score, 0 to 4. |
| Coagulation | int | No link | Clotting score, 0 to 4. |
| Liver | int | No link | Liver score, 0 to 4. |
| Cardiovascular | int | No link | Heart and circulation score, 0 to 4. |
| Neurological | int | No link | Nervous system score, 0 to 4. |
| Renal | int | No link | Kidney score, 0 to 4. |
| Total | int | No link | Total amount. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Unique: StayId, Day

**Rules and history.** **icu.Scores:** StayId, Day (unique per stay), the day's worst PaO2/FiO2, Ventilated, Platelets, Bilirubin, MeanArterialPressure, Vasopressors (0–3), Gcs, Creatinine, UrineMlPerDay; parts Respiration, Coagulation, Liver, Cardiovascular, Neurological, Renal and Total; At, By.

## icu.Stays

A patient's stay in intensive care.

Patient information: **Yes**. Class `IcuStay` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Bed | nvarchar(20) | No link | Bed name. |
| Reason | nvarchar(300) | No link | Reason given by the user. |
| AdmittedAt | datetimeoffset | No link | When it was admitted. |
| AdmittedBy | nvarchar(100) | No link | User who admitted it. |
| Status | nvarchar(12) | No link | Admitted/Discharged/Died. Values: Admitted, Discharged, Died. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |
| Destination | nvarchar(150) | Yes | Where the patient went afterwards. |

- Index: PatientId, Status
- Index: Status

**Rules and history.** **icu.Stays:** PatientId, Bed, Reason, AdmittedAt/By, Status (Admitted/Discharged/Died), EndedAt/By, Destination.
