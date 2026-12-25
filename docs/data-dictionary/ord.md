# Schema `ord`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## ord.Alerts

A decision-support alert for a patient, until a clinician acknowledges it.

Patient information: **Yes**. Class `OrdAlert` in [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(12) | No link | Which kind it is; see the values. Values: Vte, Falls, Sepsis, Readmission. |
| Level | nvarchar(8) | No link | How serious; see the values. Values: Low, Medium, High. |
| Message | nvarchar(500) | No link | Message text. |
| AssessmentId | uniqueidentifier | Yes | The assessment that raised it. |
| RaisedAt | datetimeoffset | No link | When it was raised. |
| AckAt | datetimeoffset | Yes | When someone accepted it. |
| AckBy | nvarchar(100) | Yes | User who accepted it. |
| AckNote | nvarchar(300) | Yes | What they did. |

- Index: PatientId, AckAt
- Index: RaisedAt

**Rules and history.** **ord.Alerts:** PatientId, Kind, Level, Message, AssessmentId, RaisedAt, AckAt/By, AckNote.

## ord.Assessments

A scored risk assessment (VTE, falls, sepsis screen, readmission).

Patient information: **Yes**. Class `OrdAssessment` in [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(12) | No link | Vte/Falls/Sepsis/Readmission. Values: Vte, Falls, Sepsis, Readmission. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |
| Answers | nvarchar(4000) | No link | The answers as JSON (question key → value). |
| Score | int | No link | The score. |
| Level | nvarchar(8) | No link | Low/Medium/High. Values: Low, Medium, High. |
| Advice | nvarchar(1000) | No link | Suggested action; the clinician decides. |

- Index: PatientId, Kind, At

**Rules and history.** **ord.Assessments:** PatientId, Kind (Vte/Falls/Sepsis/Readmission), At, By, Answers (JSON), Score, Level (Low/Medium/High), Advice.

## ord.Orders

One order for a patient.

Patient information: **Yes**. Class `OrdOrder` in [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(12) | No link | OR000001… |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(12) | No link | Which kind it is; see the values. Values: Lab, Imaging, Medicine, Nursing, Referral, Diet, Other. |
| Code | nvarchar(30) | Yes | Short code that identifies the row to users. |
| Text | nvarchar(200) | No link | The wording. |
| Detail | nvarchar(500) | Yes | More detail. |
| Priority | nvarchar(10) | No link | Routine/Urgent/Stat. Values: Routine, Urgent, Stat. |
| Status | nvarchar(10) | No link | Requested/Sent/Done/Cancelled. Values: Requested, Sent, Done, Cancelled. |
| SetId | uniqueidentifier | Yes | The order set it came from. |
| OrderedAt | datetimeoffset | No link | When it was ordered. |
| OrderedBy | nvarchar(100) | No link | User who ordered it. |
| SentTo | nvarchar(20) | Yes | Where it went (lis, radiology, pharmacy) and that module's number. |
| SentId | uniqueidentifier | Yes | Id of the record made in the receiving module. |
| SentNumber | nvarchar(20) | Yes | Number of the record made in the receiving module. |
| SendNote | nvarchar(300) | Yes | Result of sending it on. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |
| EndReason | nvarchar(300) | Yes | Why it ended. |

- Index: PatientId, OrderedAt
- Index: Status
- Unique: Number

**Rules and history.** **ord.Orders:** Number (OR000001, unique), PatientId, Kind, Code, Text, Detail, Priority (Routine/Urgent/Stat), Status (Requested/Sent/Done/Cancelled), SetId, OrderedAt/By, SentTo (lis/radiology/pharmacy), SentId, SentNumber, SendNote, EndedAt/By, EndReason.

## ord.PathwaySteps

One step of a care pathway.

Patient information: **Yes**. Class `OrdPathwayStep` in [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PathwayId | uniqueidentifier | No link | Link to ord.Pathways. |
| Day | int | No link | Day from the start (0 = start day). |
| Text | nvarchar(200) | No link | The wording. |
| Sort | int | No link | Position in lists, lowest first. |

- Index: PathwayId

## ord.Pathways

A care pathway: steps by day, e.g. "Day surgery hip arthroscopy" day 0 mobilise, day 1 phone call.

Patient information: **No link**. Class `OrdPathway` in [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Description | nvarchar(500) | Yes | Longer description shown to users. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Unique: Name

## ord.PatientPathways

A patient on a pathway.

Patient information: **Yes**. Class `OrdPatientPathway` in [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| PathwayId | uniqueidentifier | No link | Link to ord.Pathways. |
| StartedOn | date | No link | Date it was started. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Active, Completed, Stopped. |
| StartedAt | datetimeoffset | No link | When it started. |
| StartedBy | nvarchar(100) | No link | User who started it. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |
| EndReason | nvarchar(300) | Yes | Why it ended. |

- Index: PathwayId
- Index: PatientId
- Index: Status

## ord.SetItems

One order in an order set.

Patient information: **No link**. Class `OrdSetItem` in [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| SetId | uniqueidentifier | No link | Link to ord.Sets. |
| Kind | nvarchar(12) | No link | Which kind it is; see the values. Values: Lab, Imaging, Medicine, Nursing, Referral, Diet, Other. |
| Code | nvarchar(30) | Yes | Catalogue code in the receiving module (LIS test, RIS exam, pharmacy item); empty for care orders. |
| Text | nvarchar(200) | No link | The wording. |
| Detail | nvarchar(500) | Yes | More detail. |
| Selected | bit | No link | Ticked when the set is opened (staff can untick). |
| Sort | int | No link | Position in lists, lowest first. |

- Index: SetId

## ord.Sets

A named group of orders chosen together, e.g. "Colonoscopy pre-assessment".

Patient information: **No link**. Class `OrdSet` in [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Description | nvarchar(500) | Yes | Longer description shown to users. |
| Specialty | nvarchar(100) | Yes | Clinical specialty. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Unique: Name

## ord.Settings

Settings and next numbers for orders (one row).

Patient information: **No link**. Class `OrdSettings` in [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| AlertsOn | bit | No link | Raise alerts from high-risk assessments (and amber sepsis screens). |
| AssessmentHours | int | No link | How long an assessment counts as current for the "due" list. |
| SendToModules | bit | No link | Send lab, imaging and medicine orders on to the LIS, radiology and pharmacy modules when they are licensed. |
| NextNumber | int | No link | The next reference number to hand out. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **ord.Settings** (one row): AlertsOn (on), AssessmentHours (24), SendToModules (on), NextNumber.

## ord.StepRecords

A step done, or not done as planned (a variance, with the reason).

Patient information: **Yes**. Class `OrdStepRecord` in [OrdersModel.cs](../../src/Modules/BrightPAS.Modules.Orders/OrdersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientPathwayId | uniqueidentifier | No link | Link to ord.PatientPathways. |
| StepId | uniqueidentifier | No link | Link to ord.PathwaySteps. |
| Variance | bit | No link | True when the step was not done as planned. |
| Note | nvarchar(500) | Yes | Free-text note. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: StepId
- Unique: PatientPathwayId, StepId
