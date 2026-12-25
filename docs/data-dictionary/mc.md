# Schema `mc`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## mc.Certificates

A medical certificate given to a patient.

Patient information: **Yes**. Class `MedCertificate` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Reference number shown to users. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(15) | No link | Which kind it is; see the values. Values: UnfitForWork, LightDuties, FitToReturn, UnfitForStudy, CarersLeave, FitToFly. |
| From | date | No link | Start of the period, or the value before the change. |
| To | date | No link | End of the period, or the value after the change. |
| Reason | nvarchar(500) | No link | The reason, printed only when the patient agreed (ShowReason); always kept in the record. |
| ShowReason | bit | No link | True when the reason is printed. |
| Restrictions | nvarchar(500) | Yes | What the person must not do at work. |
| CaringFor | nvarchar(150) | Yes | For carer's leave: who is being cared for. |
| ClinicianName | nvarchar(150) | No link | Clinician who issued it. |
| Registration | nvarchar(30) | Yes | Professional registration number. |
| SharedToPortal | bit | No link | True when the patient can see it on the portal. |
| IssuedAt | datetimeoffset | No link | When it was issued. |
| IssuedBy | nvarchar(100) | No link | User who issued it. |
| VoidedAt | datetimeoffset | Yes | When it was voided. |
| VoidedBy | nvarchar(100) | Yes | User who voided it. |
| VoidReason | nvarchar(300) | Yes | Why it was made void. |

- Index: PatientId
- Unique: Number

**Rules and history.** Number, PatientId, Kind UnfitForWork/LightDuties/FitToReturn/UnfitForStudy/CarersLeave/FitToFly, From, To, Reason, ShowReason, Restrictions, CaringFor, ClinicianName, Registration, SharedToPortal, IssuedAt/By, VoidedAt/By, VoidReason

## mc.Counter

The next reference number of the Medical certificates module (one row).

Patient information: **No link**. Class `McCounter` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |
