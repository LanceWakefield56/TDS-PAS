# Schema `onc`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## onc.Cycles

One cycle of chemotherapy.

Patient information: **Yes**. Class `OncCycle` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PlanId | uniqueidentifier | No | Link to onc.Plans. |
| Number | int | No | Unique per plan. |
| Date | date | No | The date. |
| Status | nvarchar(10) | No | Given/Delayed/Reduced/Omitted. Values: Given, Delayed, Reduced, Omitted. |
| DosePercent | int | No | Percentage of the planned dose given (100 normally). |
| ToxicityGrade | int | No | Worst toxicity grade since the last cycle (CTCAE 0–5). |
| Toxicity | nvarchar(300) | Yes | Side effects, with their grade. |
| Note | nvarchar(500) | Yes | Free-text note. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |

- Unique: PlanId, Number

**Rules and history.** **onc.Cycles:** PlanId, Number (unique per plan), Date, Status (Given/Delayed/Reduced/Omitted), DosePercent, ToxicityGrade (0–5), Toxicity, Note, At, By.

## onc.Mdts

A cancer team meeting about a patient.

Patient information: **Yes**. Class `OncMdt` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Date | date | No | The date. |
| Tumour | nvarchar(100) | No | Tumour type. |
| Question | nvarchar(500) | No | Question for the meeting. |
| Outcome | nvarchar(1000) | Yes | What the result was. |
| Attendees | nvarchar(500) | Yes | Who was there. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |

- Index: PatientId, Date

**Rules and history.** **onc.Mdts:** PatientId, Date, Tumour, Question, Outcome, Attendees, At, By.

## onc.Plans

A patient's chemotherapy plan.

Patient information: **Yes**. Class `OncPlan` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| RegimenId | uniqueidentifier | No | Link to onc.Regimens. |
| RegimenName | nvarchar(100) | No | Regimen. |
| Intent | nvarchar(50) | Yes | Aim of treatment, for example curative. |
| HeightCm | int | No | Height in cm. |
| WeightKg | decimal(5,1) | No | Weight in kg. |
| BodySurfaceArea | decimal(4,2) | No | Body surface area in m², used for doses. |
| StartOn | date | No | Planned start date. |
| Cycles | int | No | Number of cycles. |
| IntervalDays | int | No | Days between cycles. |
| Status | nvarchar(10) | No | Active/Completed/Stopped. Values: Active, Completed, Stopped. |
| EndReason | nvarchar(300) | Yes | Why it ended. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| ApprovedBy | nvarchar(100) | Yes | User who approved it. |
| ApprovedAt | datetimeoffset | Yes | When it was approved. |

- Index: PatientId, Status
- Index: RegimenId

**Rules and history.** **onc.Plans:** PatientId, RegimenId, RegimenName, Intent, HeightCm, WeightKg, BodySurfaceArea, StartOn, Cycles, IntervalDays, Status (Active/Completed/Stopped), EndReason, CreatedAt/By, ApprovedAt/By (second clinician).

## onc.RegimenDrugs

One medicine in a chemotherapy regimen.

Patient information: **No link**. Class `OncRegimenDrug` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| RegimenId | uniqueidentifier | No | Link to onc.Regimens. |
| Drug | nvarchar(100) | No | Medicine name. |
| Dose | decimal(9,2) | No | Dose per m² of body surface area (mg/m²), or a flat dose when PerSquareMetre is false. |
| PerSquareMetre | bit | No | True when the dose is per m² of body surface. |
| Route | nvarchar(20) | No | How the medicine is given, for example oral or IV. |
| Days | nvarchar(50) | No | Days in the cycle it is given, e.g. "1" or "1,8". |
| Sort | int | No | Position in lists, lowest first. |

- Index: RegimenId

## onc.Regimens

A standard chemotherapy regimen.

Patient information: **No link**. Class `OncRegimen` in [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Name | nvarchar(100) | No | Name shown on screen. |
| Tumour | nvarchar(100) | Yes | Tumour type. |
| Cycles | int | No | Usual number of cycles. |
| IntervalDays | int | No | Days between cycles. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Unique: Name
