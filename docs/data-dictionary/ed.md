# Schema `ed`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## ed.Attendances

One visit to the emergency department.

Patient information: **Yes**. Class `EdAttendance` in [EdModel.cs](../../src/Modules/BrightPAS.Modules.Ed/EdModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | ED000001…, unique. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| SiteId | uniqueidentifier | Yes | Optional. → core.Sites. |
| ArrivedAt | datetimeoffset | No link | When it was arrived. |
| ArrivalMode | nvarchar(20) | No link | WalkIn/Ambulance/Helicopter/Police/Referral/Other. Values: WalkIn, Ambulance, Helicopter, Police, Referral, Other. |
| PresentingComplaint | nvarchar(300) | No link | Why the patient came, in their words. |
| TriageCategory | int | Yes | 1 (most urgent) to 5. |
| TriagedAt | datetimeoffset | Yes | When it was triaged. |
| TriagedBy | nvarchar(100) | Yes | User who triaged it. |
| TriageNote | nvarchar(1000) | Yes | Note from the triage nurse. |
| Bay | nvarchar(50) | Yes | Bay or cubicle. |
| Clinician | nvarchar(150) | Yes | Clinician name. |
| SeenAt | datetimeoffset | Yes | When the patient was seen. |
| SeenBy | nvarchar(100) | Yes | User who the patient was seen it. |
| Status | nvarchar(20) | No link | Waiting/InTreatment/AwaitingBed/Departed. Values: Waiting, InTreatment, AwaitingBed, Departed. |
| DecisionAt | datetimeoffset | Yes | When it was decided to admit, transfer or send home. |
| ReferredTo | nvarchar(150) | Yes | Specialty or ward the patient is referred or admitted to. |
| Outcome | nvarchar(30) | Yes | Discharged/Admitted/Transferred/LeftWithoutBeingSeen/LeftAgainstAdvice/Died. Values: Discharged, Admitted, Transferred, LeftWithoutBeingSeen, LeftAgainstAdvice, Died. |
| OutcomeNote | nvarchar(1000) | Yes | Note about how the visit ended. |
| DepartedAt | datetimeoffset | Yes | When it was departed. |
| DepartedBy | nvarchar(100) | Yes | User who departed it. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: ArrivedAt
- Index: PatientId
- Index: SiteId
- Index: Status, ArrivedAt
- Unique: Number

**Rules and history.** **ed.Attendances:** Number (ED000001…, unique), PatientId, SiteId (optional), ArrivedAt, ArrivalMode (WalkIn/Ambulance/Helicopter/Police/Referral/Other), PresentingComplaint, TriageCategory (1–5), TriagedAt/By, TriageNote, Bay, Clinician, SeenAt/By, Status (Waiting/InTreatment/AwaitingBed/Departed), DecisionAt, ReferredTo (team, ward or hospital), Outcome (Discharged/Admitted/Transferred/LeftWithoutBeingSeen/LeftAgainstAdvice/Died), OutcomeNote, DepartedAt/By, CreatedAt/By.

## ed.Settings

ED settings (one row). Defaults: Australasian Triage Scale target times and NZ's 6-hour shorter stays target.

Patient information: **No link**. Class `EdSettings` in [EdModel.cs](../../src/Modules/BrightPAS.Modules.Ed/EdModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| NextNumber | int | No link | The next reference number to hand out. |
| ScaleName | nvarchar(100) | No link | Default Australasian Triage Scale. |
| TargetMinutes | nvarchar(50) | No link | Longest wait to be seen, in minutes, for categories 1–5 (comma separated). |
| StayTargetHours | int | No link | Default 6. |
| Bays | nvarchar(1000) | Yes | Bays and areas (comma separated), e.g. "Resus 1, Resus 2, Bed 1…". |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **ed.Settings** (one row): NextNumber, ScaleName (default Australasian Triage Scale), TargetMinutes (comma list for categories 1–5, default 0,10,30,60,120), StayTargetHours (default 6), Bays (comma list), UpdatedAt/By.
