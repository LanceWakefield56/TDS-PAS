# Schema `mat`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## mat.Births

A birth and the baby's details.

Patient information: **Yes**. Class `MatBirth` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PregnancyId | uniqueidentifier | No | Link to mat.Pregnancies. |
| BornAt | datetimeoffset | No | Date and time of birth. |
| GestationDays | int | No | Length of the pregnancy in days. |
| Mode | nvarchar(10) | No | Vaginal/Assisted/Caesarean. Values: Vaginal, Assisted, Caesarean. |
| BabySex | nvarchar(10) | No | Sex of the baby. |
| WeightGrams | int | No | Birth weight in grams. |
| Apgar1 | int | No | Apgar score at 1 minute. |
| Apgar5 | int | No | Apgar score at 5 minutes. |
| BloodLossMl | int | No | Mother's blood loss in mL. |
| Note | nvarchar(1000) | Yes | Free-text note. |
| BabyPatientId | uniqueidentifier | Yes | The baby registered as a patient, if done. → patients.Patients. |
| Warnings | nvarchar(500) | Yes | Findings that need attention. |
| RecordedAt | datetimeoffset | No | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(100) | No | User who recorded this. |

- Index: BabyPatientId
- Index: BornAt
- Index: PregnancyId

**Rules and history.** **mat.Births:** PregnancyId, BornAt, GestationDays, Mode (Vaginal/Assisted/Caesarean), BabySex, WeightGrams, Apgar1, Apgar5, BloodLossMl, Note, BabyPatientId (patients.Patients), Warnings, RecordedAt/By.

## mat.Pregnancies

A pregnancy, from booking to birth.

Patient information: **Yes**. Class `MatPregnancy` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| LastPeriod | date | Yes | First day of the last period. |
| DueDate | date | No | Estimated due date (from the last period, or set from a dating scan). |
| DatedByScan | bit | No | True when a scan set the due date. |
| Gravida | int | No | Number of pregnancies. |
| Parity | int | No | Number of births. |
| Carer | nvarchar(150) | Yes | Lead maternity carer (midwife, GP or obstetrician). |
| RiskFactors | nvarchar(1000) | Yes | Risk factors. |
| Status | nvarchar(10) | No | Antenatal/Delivered/Ended. Values: Antenatal, Delivered, Ended. |
| EndReason | nvarchar(300) | Yes | Why it ended. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |

- Index: DueDate
- Index: PatientId, Status

**Rules and history.** **mat.Pregnancies:** PatientId, LastPeriod, DueDate, DatedByScan, Gravida, Parity, Carer, RiskFactors, Status (Antenatal/Delivered/Ended), EndReason, CreatedAt/By.

## mat.Visits

An antenatal visit.

Patient information: **Yes**. Class `MatVisit` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PregnancyId | uniqueidentifier | No | Link to mat.Pregnancies. |
| Date | date | No | The date. |
| GestationDays | int | No | Length of the pregnancy in days. |
| Systolic | int | Yes | Systolic blood pressure in mmHg. |
| Diastolic | int | Yes | Diastolic blood pressure in mmHg. |
| FundalHeightCm | int | Yes | Fundal height in cm. |
| FetalHeartRate | int | Yes | Baby's heart rate per minute. |
| UrineProtein | int | Yes | Urine protein: 0 (none) to 4 (++++). |
| ReducedMovements | bit | No | True when the baby is moving less. |
| Note | nvarchar(1000) | Yes | Free-text note. |
| Warnings | nvarchar(500) | Yes | Warning signs found (pre-eclampsia, fetal heart, size), for the clinician. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |

- Index: Date
- Index: PregnancyId

**Rules and history.** **mat.Visits:** PregnancyId, Date, GestationDays, Systolic, Diastolic, FundalHeightCm, FetalHeartRate, UrineProtein (0–4), ReducedMovements, Note, Warnings, At, By.
