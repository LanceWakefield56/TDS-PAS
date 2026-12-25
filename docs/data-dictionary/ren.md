# Schema `ren`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## ren.Patients

A patient on dialysis.

Patient information: **Yes**. Class `RenPatient` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique. → patients.Patients. |
| Modality | nvarchar(20) | No link | Haemodialysis/Haemodiafiltration/Peritoneal. Values: Haemodialysis, Haemodiafiltration, Peritoneal. |
| Access | nvarchar(100) | No link | Fistula, graft, tunnelled line or PD catheter, with side. |
| DryWeightKg | decimal(5,1) | No link | Target weight after dialysis, in kg. |
| Days | nvarchar(30) | No link | Days as Mon,Wed,Fri. |
| Shift | nvarchar(20) | Yes | Usual shift. |
| Chair | nvarchar(20) | Yes | Usual chair. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| Status | nvarchar(12) | No link | Active/Transplanted/Stopped/Died. Values: Active, Transplanted, Stopped, Died. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Index: Status
- Unique: PatientId

**Rules and history.** **ren.Patients:** PatientId (unique), Modality (Haemodialysis/Haemodiafiltration/Peritoneal), Access, DryWeightKg, Days (Mon,Wed,Fri), Shift, Chair, Notes, Status (Active/Transplanted/Stopped/Died), UpdatedAt/By.

## ren.Sessions

One dialysis session.

Patient information: **Yes**. Class `RenSession` in [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RenalPatientId | uniqueidentifier | No link | Link to ren.Patients. |
| Date | date | No link | Unique per patient. |
| Chair | nvarchar(20) | Yes | Chair used. |
| PreWeightKg | decimal(5,1) | No link | Weight before, in kg. |
| PostWeightKg | decimal(5,1) | No link | Weight after, in kg. |
| Minutes | int | No link | How many minutes. |
| PreSystolic | int | Yes | Systolic blood pressure before, in mmHg. |
| PostSystolic | int | Yes | Systolic blood pressure after, in mmHg. |
| PreUrea | decimal(5,1) | Yes | Urea before, in mmol/L. |
| PostUrea | decimal(5,1) | Yes | Urea after, in mmol/L. |
| Urr | decimal(4,1) | Yes | Urea reduction ratio, percent. |
| KtV | decimal(4,2) | Yes | Single-pool Kt/V (Daugirdas second generation). |
| Complications | nvarchar(500) | Yes | Problems during the session. |
| Warnings | nvarchar(500) | Yes | Findings that need attention. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: Date
- Unique: RenalPatientId, Date

**Rules and history.** **ren.Sessions:** RenalPatientId, Date (unique per patient), Chair, PreWeightKg, PostWeightKg, Minutes, PreSystolic, PostSystolic, PreUrea, PostUrea, Urr, KtV, Complications, Warnings, At, By.
