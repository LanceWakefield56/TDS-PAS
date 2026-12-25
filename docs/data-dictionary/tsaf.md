# Schema `tsaf`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## tsaf.Counter

The next reference number of the Trial adverse events module (one row).

Patient information: **No link**. Class `TsafCounter` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |

## tsaf.Events

An adverse event in a clinical trial, with its reporting deadlines.

Patient information: **Yes**. Class `AdverseEvent` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Reference number shown to users. |
| StudyId | uniqueidentifier | No link | The study. |
| ParticipantId | uniqueidentifier | No link | The participant. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Term | nvarchar(200) | No link | Name of the event. |
| Description | nvarchar(2000) | Yes | Longer description shown to users. |
| Onset | date | No link | When it began. |
| AwareAt | datetimeoffset | No link | When the study team learned of it; deadlines count from here. |
| Severity | nvarchar(30) | No link | Mild to fatal; see the values. Values: Mild, Moderate, Severe, LifeThreatening, Death. |
| Serious | bit | No link | Serious: death, life-threatening, hospital stay, disability, birth defect or important medical event. |
| SeriousReason | nvarchar(200) | Yes | Why it counts as serious. |
| Causality | nvarchar(30) | No link | Whether the trial medicine may have caused it. Values: NotRelated, Unlikely, Possible, Probable, Definite. |
| Expected | bit | No link | True when it is listed for the trial medicine. |
| Outcome | nvarchar(30) | No link | What the result was. Values: Ongoing, Recovered, RecoveredWithSequelae, Fatal, Unknown. |
| ResolvedOn | date | Yes | Date it was resolved. |
| ActionTaken | nvarchar(500) | Yes | What was done with the trial medicine. |
| Regulator | nvarchar(30) | Yes | Which regulator it is reported to. Values: Medsafe, Tga, Mhra, Fda, Ema. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No link | User who recorded this. |
| SuspectDrug | nvarchar(200) | Yes | Medicine suspected. |
| Dose | nvarchar(100) | Yes | Dose as written, with its unit. |
| Route | nvarchar(60) | Yes | How the medicine is given, for example oral or IV. |
| Indication | nvarchar(200) | Yes | Why it was requested or given. |
| TherapyFrom | date | Yes | First day of the medicine. |
| TherapyTo | date | Yes | Last day of the medicine. |
| Dechallenge | nvarchar(14) | No link | Whether it got better when the medicine stopped. Values: Unknown, Yes, No, NotApplicable. |
| Rechallenge | nvarchar(14) | No link | Whether it came back when the medicine restarted. Values: Unknown, Yes, No, NotApplicable. |
| Concomitant | nvarchar(1000) | Yes | Other medicines taken. |
| History | nvarchar(1000) | Yes | Relevant history. |

- Index: PatientId
- Index: StudyId, Onset
- Unique: Number

**Rules and history.** Number AE00001, StudyId, ParticipantId, PatientId, Term, Description, Onset, AwareAt, Severity Mild/Moderate/Severe/LifeThreatening/Death, Serious, SeriousReason, Causality NotRelated/Unlikely/Possible/Probable/Definite, Expected, Outcome Ongoing/Recovered/RecoveredWithSequelae/Fatal/Unknown, ResolvedOn, ActionTaken, Regulator Medsafe/Tga/Mhra/Fda/Ema, RecordedAt, RecordedBy

## tsaf.Reports

A report of an adverse event to the sponsor or a regulator.

Patient information: **Yes**. Class `AeReport` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EventId | uniqueidentifier | No link | Link to tsaf.Events. |
| To | nvarchar(30) | No link | End of the period, or the value after the change. Values: Sponsor, Regulator, Ethics. |
| FollowUp | bit | No link | True when it adds to an earlier report. |
| SentAt | datetimeoffset | No link | When it was sent. |
| Reference | nvarchar(100) | Yes | Reference given by the other party. |
| SentBy | nvarchar(200) | No link | User who sent it. |
| Method | nvarchar(30) | Yes | How it went (0.90): Email, Outlook draft, CARM web form, Ethics RM, EFT, sponsor portal, other. |
| Recipient | nvarchar(200) | Yes | 0.90 address. |

- Index: EventId

**Rules and history.** EventId, To Sponsor/Regulator/Ethics, FollowUp, SentAt, Reference, SentBy, Method – 0.90 how it was sent, Recipient – 0.90 address
