# Schema `emr`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## emr.AssessmentAnswers

One answer in a nursing risk assessment.

Patient information: **Yes**. Class `AssessmentAnswer` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **AssessmentId** (key) | uniqueidentifier | No link | Link to emr.Assessments. |
| **Key** (key) | nvarchar(40) | No link | Name of the setting. |
| Value | nvarchar(300) | No link | The value. |

**Rules and history.** **emr.Assessments** / **emr.AssessmentAnswers**: Kind (NursingAdmission, Vte, Falls, PressureInjury, Frailty, Delirium), Score, Risk (Low/Moderate/High), Actions, RecordedBy/At; answers as Key/Value.

## emr.Assessments

A nursing risk assessment, such as falls or pressure injury.

Patient information: **Yes**. Class `Assessment` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| Kind | nvarchar(20) | No link | NursingAdmission, Vte, Falls, PressureInjury, Frailty, Delirium. Values: NursingAdmission, Vte, Falls, PressureInjury, Frailty, Delirium. |
| Score | int | No link | Total score. |
| Risk | nvarchar(20) | No link | Low, Moderate or High (plain words shown to staff). |
| Actions | nvarchar(500) | Yes | Actions chosen for the risk found. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |

- Index: EpisodeId, Kind

**Rules and history.** **emr.Assessments** / **emr.AssessmentAnswers**: Kind (NursingAdmission, Vte, Falls, PressureInjury, Frailty, Delirium), Score, Risk (Low/Moderate/High), Actions, RecordedBy/At; answers as Key/Value.

## emr.BloodUnits

A blood product unit given (e.g. under the emergency blood collection procedure TDS-5.9).

Patient information: **Yes**. Class `BloodUnit` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| UnitNumber | nvarchar(40) | No link | Donation number on the bag. |
| Product | nvarchar(60) | No link | Blood product. |
| ReceivedAt | datetimeoffset | No link | When BrightPAS received it. |
| ColdChainOk | bit | No link | True when the storage temperature was kept. |
| CheckedBy1 | nvarchar(100) | No link | First person who checked the unit. |
| CheckedBy2 | nvarchar(100) | No link | Second person who checked the unit. |
| StartedAt | datetimeoffset | Yes | When it started. |
| StoppedAt | datetimeoffset | Yes | When it was stopped. |
| Reaction | bit | No link | True when the patient reacted. |
| ReactionDetails | nvarchar(500) | Yes | What happened. |
| Returned | bit | No link | True when the unit went back unused. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |

- Index: EpisodeId
- Index: UnitNumber

**Rules and history.** **emr.BloodUnits**: UnitNumber, Product, ReceivedAt, ColdChainOk, CheckedBy1/2, StartedAt, StoppedAt, Reaction, ReactionDetails, Returned.

## emr.ControlledDrugRegister

One line in the controlled drug register. Lines are never changed.

Patient information: **Yes**. Class `ControlledDrugEntry` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ControlledDrugId | uniqueidentifier | No link | Link to emr.ControlledDrugs. |
| Movement | nvarchar(20) | No link | What happened; see the values. Values: Received, Administered, Wasted, Returned, Correction. |
| Quantity | int | No link | How many. |
| BalanceAfter | int | No link | Balance after this line. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| EpisodeId | uniqueidentifier | Yes | The episode of care this belongs to. → emr.Episodes. |
| Reference | nvarchar(100) | Yes | Reference given by the other party. |
| By | nvarchar(100) | No link | User who did it. |
| WitnessedBy | nvarchar(100) | No link | User who witnessed it. |
| At | datetimeoffset | No link | When it happened. |

- Index: ControlledDrugId, At
- Index: EpisodeId
- Index: PatientId

**Rules and history.** **emr.ControlledDrugs** (Name, Strength, Form, Balance, IsActive) / **emr.ControlledDrugRegister** (Movement: Received, Administered, Wasted, Returned, Correction; Quantity, BalanceAfter, By, WitnessedBy, Reference, MedicationId/PatientId when administered). I/R

## emr.ControlledDrugs

A controlled drug held at TDS (Misuse of Drugs Regulations 1977): one register per drug, strength and form.

Patient information: **No link**. Class `ControlledDrug` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Strength | nvarchar(40) | No link | Strength, with its unit. |
| Form | nvarchar(30) | No link | Ampoule, tablet and so on. |
| Balance | int | No link | Balance that should be in the cupboard. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Name, Strength, Form

**Rules and history.** **emr.ControlledDrugs** (Name, Strength, Form, Balance, IsActive) / **emr.ControlledDrugRegister** (Movement: Received, Administered, Wasted, Returned, Correction; Quantity, BalanceAfter, By, WitnessedBy, Reference, MedicationId/PatientId when administered). I/R

## emr.Counts

A count of swabs, needles or instruments during surgery.

Patient information: **Yes**. Class `SurgicalCount` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| Stage | nvarchar(20) | No link | Initial, Additional, Closing, Final. Values: Initial, Additional, Closing, Final. |
| Item | nvarchar(40) | No link | Swabs, Sharps, Instruments, Other. |
| Expected | int | No link | Number there should be. |
| Counted | int | No link | Number counted. |
| CountedBy | nvarchar(100) | No link | User who counted it. |
| CheckedBy | nvarchar(100) | No link | User who checked it. |
| At | datetimeoffset | No link | When it happened. |
| Resolved | bit | No link | True when a wrong count was put right. |
| ResolutionNote | nvarchar(500) | Yes | How it was resolved. |

- Index: EpisodeId, Stage

**Rules and history.** **emr.Counts**: Stage (Initial, Additional, Closing, Final), Item, Expected, Counted, CountedBy, CheckedBy, At, Resolved, ResolutionNote.

## emr.Episodes

The clinical record of one theatre/procedure booking.

Patient information: **Yes**. Class `Episode` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| BookingId | uniqueidentifier | No link | Unique. → theatre.Bookings. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Stage | nvarchar(20) | No link | Where the patient is in the day; see the values. Values: PreAdmission, Admitted, InTheatre, Recovery, ReadyForDischarge, Discharged, Transferred. |
| AdmittedAt | datetimeoffset | Yes | When it was admitted. |
| AdmittedBy | nvarchar(100) | Yes | User who admitted it. |
| SedationOrAnaesthesia | bit | No link | Sedation or anaesthesia given – the discharge escort hard stop applies. |
| EscortName | nvarchar(100) | Yes | Person taking the patient home. |
| EscortPhone | nvarchar(40) | Yes | Phone number of the escort. |
| OvernightCarer | nvarchar(100) | Yes | Person staying the first night. |
| EscortConfirmed | bit | No link | True when the escort was confirmed. |
| EscortOverrideReason | nvarchar(300) | Yes | Why the patient left without an escort. |
| DischargedAt | datetimeoffset | Yes | When it was discharged. |
| DischargedBy | nvarchar(100) | Yes | User who discharged it. |
| DischargeDestination | nvarchar(100) | Yes | Where the patient went. |
| FollowUpCallOn | date | Yes | Date of the follow-up call. |
| CreatedAt | datetimeoffset | No link | When the row was created. |

- Index: PatientId
- Index: Stage
- Unique: BookingId

**Rules and history.** **emr.Episodes**: BookingId (unique), PatientId, Stage, SedationOrAnaesthesia, AdmittedAt/By, EscortName, EscortPhone, OvernightCarer, EscortConfirmed, EscortOverrideReason, DischargedAt/By, DischargeDestination, FollowUpCallOn.

## emr.FluidBalance

Fluid given to or lost by the patient.

Patient information: **Yes**. Class `FluidEntry` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| At | datetimeoffset | No link | When it happened. |
| IsInput | bit | No link | True for fluid in, false for fluid out. |
| Kind | nvarchar(20) | No link | IV, Oral, Urine, Drain, BloodLoss, Vomit, Other. |
| Millilitres | int | No link | Volume in mL. |
| By | nvarchar(100) | No link | User who did it. |

- Index: EpisodeId, At

**Rules and history.** **emr.FluidBalance**: At, IsInput, Kind, Millilitres, RecordedBy.

## emr.IntraopRecords

The intraoperative nursing record (ACORN-aligned).

Patient information: **Yes**. Class `IntraopRecord` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **EpisodeId** (key) | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| InTheatreAt | datetimeoffset | Yes | Patient entered theatre. |
| AnaestheticStartAt | datetimeoffset | Yes | Anaesthetic started. |
| KnifeToSkinAt | datetimeoffset | Yes | Surgery started. |
| ClosureAt | datetimeoffset | Yes | Wound closed. |
| OutOfTheatreAt | datetimeoffset | Yes | Patient left theatre. |
| Position | nvarchar(200) | Yes | Position on the table. |
| PositioningAids | nvarchar(200) | Yes | Pressure care and positioning aids. |
| SkinPrep | nvarchar(200) | Yes | Skin preparation used. |
| DiathermyUnit | nvarchar(200) | Yes | Diathermy machine used. |
| DiathermyPadSite | nvarchar(200) | Yes | Where the diathermy pad was placed. |
| PadSiteSkinIntactAfter | bit | Yes | True when the skin under the pad was intact afterwards. |
| TourniquetSite | nvarchar(200) | Yes | Where the tourniquet was placed. |
| TourniquetPressure | int | Yes | Tourniquet pressure in mmHg. |
| TourniquetOnAt | datetimeoffset | Yes | Tourniquet inflated. |
| TourniquetOffAt | datetimeoffset | Yes | Tourniquet released. |
| SmokeEvacuation | bit | No link | True when surgical smoke was removed. |
| WoundClass | nvarchar(30) | Yes | Clean, CleanContaminated, Contaminated, Dirty. |
| Drains | nvarchar(200) | Yes | Drains left in. |
| Dressings | nvarchar(200) | Yes | Dressings used. |
| Notes | nvarchar(2000) | Yes | Free-text notes. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

**Rules and history.** **emr.IntraopRecords**: one per episode – theatre times, position, positioning aids, skin prep, diathermy unit/pad site/skin after, tourniquet site/pressure/on/off, smoke evacuation, wound class, drains, dressings, notes, UpdatedBy/At.

## emr.MedicationsGiven

A medicine given to the patient.

Patient information: **Yes**. Class `MedicationGiven` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| Medicine | nvarchar(150) | No link | Medicine name. |
| Dose | nvarchar(60) | No link | Dose as written, with its unit. |
| Route | nvarchar(30) | No link | How the medicine is given, for example oral or IV. |
| GivenAt | datetimeoffset | No link | When it was given. |
| GivenBy | nvarchar(100) | No link | User who given it. |
| WitnessedBy | nvarchar(100) | Yes | User who witnessed it. |
| Barcode | nvarchar(60) | Yes | Barcode scanned from the medicine pack (GTIN), if scanned. |
| ControlledDrugId | uniqueidentifier | Yes | Link to emr.ControlledDrugs. |
| Notes | nvarchar(300) | Yes | Free-text notes. |
| Source | nvarchar(20) | No link | "Manual" (charted in BrightPAS) or the system it was filed from, e.g. "SaferSleep" (0.17.0 – the anaesthetic record). |
| ExternalRef | nvarchar(64) | Yes | For filed medicines: the external record they came from (replaced together when the record is corrected). |

- Index: ControlledDrugId
- Index: EpisodeId, GivenAt
- Index: ExternalRef

**Rules and history.** **emr.MedicationsGiven**: Medicine, Dose, Route, GivenAt, GivenBy, Barcode, ControlledDrugId, WitnessedBy, Notes.

**emr.MedicationsGiven** (new columns): Source (Manual, SaferSleep), ExternalRef (the external record's case number – replaced as a set on correction).

## emr.Notes

A clinical note. Signed notes are not edited; a correction is a new note.

Patient information: **Yes**. Class `ClinicalNote` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| Kind | nvarchar(30) | No link | Nursing, Medical, OperationNote, Anaesthetic, Discharge, PatientInstructions. Values: Nursing, Medical, OperationNote, Anaesthetic, Discharge, PatientInstructions. |
| Text | nvarchar(max) | No link | The wording. |
| Author | nvarchar(100) | No link | Person who wrote it. |
| At | datetimeoffset | No link | When it happened. |
| Signed | bit | No link | Signed notes cannot be changed – an amendment is a new note that points to the one it corrects. |
| AmendsNoteId | uniqueidentifier | Yes | Link to emr.Notes. |

- Index: AmendsNoteId
- Index: EpisodeId, At

**Rules and history.** **emr.Notes**: Kind (Nursing, Medical, OperationNote, Anaesthetic, Discharge, PatientInstructions), Text, Author, At, Signed, AmendsNoteId.

## emr.Observations

A set of vital signs with the early warning score.

Patient information: **Yes**. Class `Observation` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| At | datetimeoffset | No link | When it happened. |
| RespiratoryRate | int | Yes | Breaths per minute. |
| SpO2 | int | Yes | Oxygen saturation in %. |
| OnOxygen | bit | No link | True when on oxygen. |
| OxygenLitres | decimal(4,1) | Yes | Oxygen flow in litres per minute. |
| SystolicBp | int | Yes | Systolic blood pressure in mmHg. |
| DiastolicBp | int | Yes | Diastolic blood pressure in mmHg. |
| HeartRate | int | Yes | Heart rate per minute. |
| TemperatureC | decimal(4,1) | Yes | Temperature in °C. |
| Consciousness | nvarchar(1) | Yes | A (alert), V, P, U, or C (new confusion). |
| Pain | int | Yes | Pain score, 0 to 10. |
| Sedation | int | Yes | Sedation score. |
| Ews | int | Yes | Early warning score worked out from the vital signs. |
| Escalation | nvarchar(300) | Yes | What the score asks staff to do. |
| Source | nvarchar(10) | No link | "Manual" or "Device" (bedside monitor via the integration). |
| DeviceId | uniqueidentifier | Yes | The monitor (assets.Equipment) the values came from, when Source = Device. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |

- Index: DeviceId
- Index: EpisodeId, At

**Rules and history.** **emr.Observations**: At, RespiratoryRate, SpO2, OnOxygen, OxygenLitres, SystolicBp, DiastolicBp, HeartRate, TemperatureC, Consciousness (ACVPU), Pain, Sedation, Ews, Escalation, Source (Manual/Device), DeviceId → assets.Equipment, RecordedBy.

## emr.SafetyCheckItems

One item of a surgical safety check.

Patient information: **Yes**. Class `SafetyCheckItem` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **SafetyCheckId** (key) | uniqueidentifier | No link | Link to emr.SafetyChecks. |
| **Key** (key) | nvarchar(40) | No link | Name of the setting. |
| Confirmed | bit | No link | True when confirmed aloud. |

## emr.SafetyCheckTeam

A team member present at a surgical safety check.

Patient information: **Yes**. Class `SafetyCheckMember` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **SafetyCheckId** (key) | uniqueidentifier | No link | Link to emr.SafetyChecks. |
| **Role** (key) | nvarchar(40) | No link | Role of the person. |
| Name | nvarchar(100) | No link | Name shown on screen. |

## emr.SafetyChecks

One phase of the Surgical Safety Checklist, confirmed item by item with the team named.

Patient information: **Yes**. Class `SafetyCheck` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| Phase | nvarchar(10) | No link | SignIn, TimeOut, SignOut. Values: SignIn, TimeOut, SignOut. |
| CompletedAt | datetimeoffset | No link | When it was finished. |
| LedBy | nvarchar(100) | No link | User who led it. |
| Notes | nvarchar(500) | Yes | Free-text notes. |

- Unique: EpisodeId, Phase

**Rules and history.** **emr.SafetyChecks** / **SafetyCheckItems** / **SafetyCheckTeam**: Phase (SignIn, TimeOut, SignOut), CompletedAt/By, Notes; confirmed item keys; Role + Name of each team member.

## emr.Specimens

A specimen taken in theatre and followed to the laboratory.

Patient information: **Yes**. Class `Specimen` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| Number | int | No link | Per episode. |
| Site | nvarchar(200) | No link | Where it was taken from. |
| Test | nvarchar(60) | No link | Test asked for. |
| Container | nvarchar(60) | Yes | Container and fixative. |
| CollectedAt | datetimeoffset | No link | When it was collected. |
| CollectedBy | nvarchar(100) | No link | User who collected it. |
| Status | nvarchar(20) | No link | Collected, Sent, ReceivedByLab. Values: Collected, Sent, ReceivedByLab. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| SentBy | nvarchar(100) | Yes | User who sent it. |
| Courier | nvarchar(100) | Yes | Who took it to the laboratory. |
| ReceivedAt | datetimeoffset | Yes | When BrightPAS received it. |

- Index: Status
- Unique: EpisodeId, Number

**Rules and history.** **emr.Specimens**: Number (per episode), Site, Test, Container, Status (Collected, Sent, ReceivedByLab), Courier, CollectedBy/At.

## emr.Templates

Starting text for a clinical note.

Patient information: **No link**. Class `NoteTemplate` in [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Kind | nvarchar(30) | No link | Which kind it is; see the values. Values: Nursing, Medical, OperationNote, Anaesthetic, Discharge, PatientInstructions. |
| Body | nvarchar(max) | No link | Placeholders {procedure}, {surgeon}, {anaesthetist}, {date}, {clinic_phone}. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Name

**Rules and history.** **emr.Templates**: Name, Kind, Body (placeholders {procedure}, {surgeon}, {anaesthetist}, {date}, {clinic_phone}). P
