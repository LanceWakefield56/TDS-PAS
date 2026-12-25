# Schema `ren`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## ren.Patients

A patient on dialysis.

Patient information: **Yes**. Class `RenPatient` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | Unique. → patients.Patients. |
| Modality | nvarchar(20) | No | Haemodialysis/Haemodiafiltration/Peritoneal. Values: Haemodialysis, Haemodiafiltration, Peritoneal. |
| Access | nvarchar(100) | No | Fistula, graft, tunnelled line or PD catheter, with side. |
| DryWeightKg | decimal(5,1) | No | Target weight after dialysis, in kg. |
| Days | nvarchar(30) | No | Days as Mon,Wed,Fri. |
| Shift | nvarchar(20) | Yes | Usual shift. |
| Chair | nvarchar(20) | Yes | Usual chair. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| Status | nvarchar(12) | No | Active/Transplanted/Stopped/Died. Values: Active, Transplanted, Stopped, Died. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Index: Status
- Unique: PatientId

**Rules and history.** **ren.Patients:** PatientId (unique), Modality (Haemodialysis/Haemodiafiltration/Peritoneal), Access, DryWeightKg, Days (Mon,Wed,Fri), Shift, Chair, Notes, Status (Active/Transplanted/Stopped/Died), UpdatedAt/By.

## ren.Sessions

One dialysis session.

Patient information: **Yes**. Class `RenSession` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| RenalPatientId | uniqueidentifier | No | Link to ren.Patients. |
| Date | date | No | Unique per patient. |
| Chair | nvarchar(20) | Yes | Chair used. |
| PreWeightKg | decimal(5,1) | No | Weight before, in kg. |
| PostWeightKg | decimal(5,1) | No | Weight after, in kg. |
| Minutes | int | No | How many minutes. |
| PreSystolic | int | Yes | Systolic blood pressure before, in mmHg. |
| PostSystolic | int | Yes | Systolic blood pressure after, in mmHg. |
| PreUrea | decimal(5,1) | Yes | Urea before, in mmol/L. |
| PostUrea | decimal(5,1) | Yes | Urea after, in mmol/L. |
| Urr | decimal(4,1) | Yes | Urea reduction ratio, percent. |
| KtV | decimal(4,2) | Yes | Single-pool Kt/V (Daugirdas second generation). |
| Complications | nvarchar(500) | Yes | Problems during the session. |
| Warnings | nvarchar(500) | Yes | Findings that need attention. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |

- Index: Date
- Unique: RenalPatientId, Date

**Rules and history.** **ren.Sessions:** RenalPatientId, Date (unique per patient), Chair, PreWeightKg, PostWeightKg, Minutes, PreSystolic, PostSystolic, PreUrea, PostUrea, Urr, KtV, Complications, Warnings, At, By.
