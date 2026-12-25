# Schema `comm`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## comm.Contacts

A phone call, visit or message with a patient in a community programme.

Patient information: **Yes**. Class `CareContact` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EnrolmentId | uniqueidentifier | No link | Link to comm.Enrolments. |
| Kind | nvarchar(10) | No link | VirtualWard/HomeCare. Values: HomeVisit, Phone, Video. |
| DueAt | datetimeoffset | No link | When it is due. |
| DoneAt | datetimeoffset | Yes | When it was done. |
| DoneBy | nvarchar(100) | Yes | User who done it. |
| Note | nvarchar(1000) | Yes | Free-text note. |

- Index: DoneAt, DueAt
- Index: EnrolmentId, DueAt

**Rules and history.** **comm.Enrolments:** PatientId, Kind (VirtualWard/HomeCare), Programme, StartedOn, EndedOn, Status (Active/Escalated/Discharged; one not discharged per patient), Plan, EscalationPlan, Lead. **R** · **comm.Contacts:** EnrolmentId, Kind (HomeVisit/Phone/Video), DueAt, DoneAt/By, Note. **R** · **comm.Readings:** EnrolmentId, Kind (HeartRate/SpO2/Temperature/RespRate/Systolic/Weight), Value, At, Warning, By. **R**

## comm.Enrolments

A patient enrolled in a community or hospital-at-home programme.

Patient information: **Yes**. Class `Enrolment` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(12) | No link | VirtualWard/HomeCare. Values: VirtualWard, HomeCare. |
| Programme | nvarchar(100) | No link | Which programme. |
| StartedOn | date | No link | Date it was started. |
| EndedOn | date | Yes | Date it was ended. |
| Status | nvarchar(12) | No link | Active/Escalated/Discharged; one not discharged per patient. Values: Active, Escalated, Discharged. |
| Plan | nvarchar(2000) | No link | The care plan. |
| EscalationPlan | nvarchar(1000) | Yes | What to do if the patient gets worse. |
| Lead | nvarchar(100) | Yes | Clinician in charge. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Index: PatientId, Status
- Index: Status

**Rules and history.** **comm.Enrolments:** PatientId, Kind (VirtualWard/HomeCare), Programme, StartedOn, EndedOn, Status (Active/Escalated/Discharged; one not discharged per patient), Plan, EscalationPlan, Lead. **R** · **comm.Contacts:** EnrolmentId, Kind (HomeVisit/Phone/Video), DueAt, DoneAt/By, Note. **R** · **comm.Readings:** EnrolmentId, Kind (HeartRate/SpO2/Temperature/RespRate/Systolic/Weight), Value, At, Warning, By. **R**

## comm.Readings

A measurement taken at home.

Patient information: **Yes**. Class `HomeReading` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EnrolmentId | uniqueidentifier | No link | Link to comm.Enrolments. |
| Kind | nvarchar(20) | No link | VirtualWard/HomeCare. |
| Value | decimal(6,1) | No link | The value. |
| At | datetimeoffset | No link | When it happened. |
| Warning | nvarchar(200) | Yes | Set when the reading is outside the patient's limits. |
| By | nvarchar(100) | No link | User who did it. |

- Index: At
- Index: EnrolmentId, At

**Rules and history.** **comm.Enrolments:** PatientId, Kind (VirtualWard/HomeCare), Programme, StartedOn, EndedOn, Status (Active/Escalated/Discharged; one not discharged per patient), Plan, EscalationPlan, Lead. **R** · **comm.Contacts:** EnrolmentId, Kind (HomeVisit/Phone/Video), DueAt, DoneAt/By, Note. **R** · **comm.Readings:** EnrolmentId, Kind (HeartRate/SpO2/Temperature/RespRate/Systolic/Weight), Value, At, Warning, By. **R**
