# Schema `triage`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## triage.Assessments

One triage of a patient for a planned procedure. Each re-triage is a new row; the earlier one is superseded.

Patient information: **Yes**. Class `Assessment` in [TriageModel.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| FormRequestId | uniqueidentifier | Yes | The questionnaire it used. |
| PreviousId | uniqueidentifier | Yes | Link to triage.Assessments. |
| Trigger | nvarchar(16) | No link | Initial, NewAnswers, NewResult, BookingChanged, Stale, Manual, Observations – 0.36.0. Values: Initial, NewAnswers, NewResult, BookingChanged, Stale, Manual, Observations. |
| TriggerDetail | nvarchar(300) | Yes | What made it run. |
| Status | nvarchar(12) | No link | Open, SignedOff, Superseded. Values: Open, SignedOff, Superseded, Cancelled. |
| Procedure | nvarchar(200) | No link | Procedure name. |
| Anaesthetic | nvarchar(20) | Yes | Kind of anaesthetic planned. |
| ProcedureDate | date | Yes | Planned date. |
| RuleSetId | uniqueidentifier | Yes | Link to triage.RuleSets. |
| RuleSetVersion | int | Yes | Version of the rules used. |
| RulesApproved | bit | No link | True when the rules were approved at the time. |
| FactsJson | nvarchar(max) | No link | JSON of the facts used (patient answers, staff findings, results, age), so the assessment can be shown exactly as it was. |
| StaffInputsJson | nvarchar(4000) | Yes | JSON of staff-entered findings and corrections (fact → value, with reason for corrections). |
| Bmi | decimal(5,1) | Yes | Body mass index. |
| StopBang | int | Yes | Sleep apnoea score (STOP-Bang). |
| StopBangKnown | int | Yes | How many STOP-Bang questions could be answered. |
| Frailty | int | Yes | Frailty score. |
| Vte | int | Yes | Blood clot risk score. |
| Rcri | int | Yes | Cardiac risk score (RCRI). |
| SuggestedAsa | int | Yes | ASA class suggested by the rules. |
| ConfirmedAsa | int | Yes | ASA class confirmed by the clinician. |
| SuggestedOutcome | nvarchar(24) | No link | Outcome suggested by the rules. Values: Suitable, SuitableWithPrecautions, MoreInformation, AnaesthetistReview, NotSuitable. |
| FinalOutcome | nvarchar(24) | Yes | Outcome the clinician chose. Values: Suitable, SuitableWithPrecautions, MoreInformation, AnaesthetistReview, NotSuitable. |
| Precautions | nvarchar(1000) | Yes | Precautions for the day. |
| Missing | nvarchar(1000) | Yes | Information still missing. |
| ChangeSummary | nvarchar(2000) | Yes | What changed since the last assessment. |
| Worse | bit | No link | True when the risk went up. |
| Notes | nvarchar(4000) | Yes | Free-text notes. |
| OverrideReason | nvarchar(1000) | Yes | Why a warning was overridden. |
| SignedOffBy | nvarchar(150) | Yes | User who signed it off. |
| SignedOffRole | nvarchar(100) | Yes | Role of the person who signed it off. |
| SignedOffAt | datetimeoffset | Yes | When it was signed off. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |

- Index: BookingId
- Index: FormRequestId
- Index: PatientId, Status
- Index: PreviousId
- Index: RuleSetId
- Index: Status, ProcedureDate

**Rules and history.** **triage.Assessments**: PatientId, BookingId, FormRequestId, PreviousId, Trigger (Initial, NewAnswers, NewResult, BookingChanged, Stale, Manual, Observations – 0.36.0), TriggerDetail, Status (Open, SignedOff, Superseded), Procedure, Anaesthetic, ProcedureDate, RuleSetId/Version, RulesApproved, Bmi, StopBang, StopBangKnown, Frailty, Vte, Rcri, SuggestedAsa, ConfirmedAsa, FactsJson, StaffInputsJson, SuggestedOutcome, FinalOutcome, Precautions, Missing, ChangeSummary, Worse, Notes, OverrideReason, SignedOffBy/Role/At, CreatedBy/At.

## triage.Findings

One rule that matched in a triage assessment.

Patient information: **Yes**. Class `Finding` in [TriageModel.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **AssessmentId** (key) | uniqueidentifier | No link | Link to triage.Assessments. |
| **Sequence** (key) | int | No link | Key. |
| Source | nvarchar(40) | No link | Rule code, MED:name or SCORE:name. |
| Outcome | nvarchar(24) | No link | What the result was. Values: Suitable, SuitableWithPrecautions, MoreInformation, AnaesthetistReview, NotSuitable. |
| Text | nvarchar(500) | No link | The wording. |
| Precaution | nvarchar(300) | Yes | Precaution it asks for. |

**Rules and history.** **triage.Findings**: AssessmentId + Sequence (key), Source (rule code, MED:, SCORE:, INFO:), Outcome, Text, Precaution.

## triage.MedicineRules

A medicine prompt: when the patient's medicines mention one of the words, show the hold/stop instruction.

Patient information: **No link**. Class `MedicineRule` in [TriageModel.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RuleSetId | uniqueidentifier | No link | Link to triage.RuleSets. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Keywords | nvarchar(500) | No link | Comma separated. |
| Instruction | nvarchar(1000) | No link | What the patient is told about this medicine. |
| Outcome | nvarchar(24) | No link | What the result was. Values: Suitable, SuitableWithPrecautions, MoreInformation, AnaesthetistReview, NotSuitable. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: RuleSetId

**Rules and history.** **triage.MedicineRules**: RuleSetId, Name, Keywords (comma separated), Instruction, Outcome, IsActive.

## triage.Reviews

An anaesthetist review (video, phone or in person) booked from a triage assessment (0.36.0).

Patient information: **Yes**. Class `Review` in [TriageModel.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| AssessmentId | uniqueidentifier | No link | Link to triage.Assessments. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| AnaesthetistId | uniqueidentifier | No link | core.Clinicians (an anaesthetist). |
| AnaesthetistName | nvarchar(200) | No link | Anaesthetist. |
| Mode | nvarchar(10) | No link | Video, phone or in person. Values: Video, Phone, InPerson. |
| StartsAt | datetimeoffset | No link | When it starts. |
| Minutes | int | No link | How many minutes. |
| Status | nvarchar(15) | No link | Where the record is in its life; see the values. Values: Booked, Done, DidNotAttend, Cancelled. |
| JoinLink | nvarchar(400) | Yes | Link to join the video call. |
| Phone | nvarchar(40) | Yes | Phone number. |
| Reason | nvarchar(500) | Yes | Reason given by the user. |
| Outcome | nvarchar(2000) | Yes | What the result was. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| DoneAt | datetimeoffset | Yes | When it was done. |
| DoneBy | nvarchar(100) | Yes | User who done it. |

- Index: AnaesthetistId, StartsAt
- Index: AssessmentId
- Index: BookingId
- Index: PatientId

## triage.RuleSets

A versioned set of suitability rules and medicine prompts. Only an approved set is used for real patients.

Patient information: **No link**. Class `RuleSet` in [TriageModel.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Version | int | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Status | nvarchar(10) | No link | Draft, Approved, Retired; one Approved – filtered unique index. Values: Draft, Approved, Retired. |
| IsExample | bit | No link | Shipped examples – must be reviewed by TDS's clinicians before approval. |
| Notes | nvarchar(2000) | Yes | Free-text notes. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| ApprovedBy | nvarchar(150) | Yes | User who approved it. |
| ApprovedRole | nvarchar(100) | Yes | Role of the person who approved it. |
| ApprovedAt | datetimeoffset | Yes | When it was approved. |
| ApprovalNote | nvarchar(1000) | Yes | Note written by the approver. |
| RetiredAt | datetimeoffset | Yes | When it was retired. |

- Unique: Status (only rows where [Status] = 'Approved')
- Unique: Version

**Rules and history.** **triage.RuleSets**: Version (unique), Name, Status (Draft, Approved, Retired; one Approved – filtered unique index), IsExample, Notes, CreatedBy/At, ApprovedBy/Role/At, ApprovalNote, RetiredAt.

## triage.Settings

Module settings (single row).

Patient information: **No link**. Class `TriageSettings` in [TriageModel.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| HoldBookingUntilSignedOff | bit | No link | A booking can't be confirmed until triage is signed off as suitable (with or without precautions). |
| HoldProcedures | nvarchar(500) | Yes | Only for procedures containing these words (comma separated); blank = all bookings. |
| RetriageAfterDays | int | No link | Re-triage when the last sign-off is older than this many days on the day of surgery. |
| SignOffDaysBefore | int | No link | How many days before surgery triage must be signed off (shown as overdue after that). |
| LastScanAt | datetimeoffset | Yes | When bookings were last checked. |
| EwsOnTheDay | bit | No link | 0.36.0: use the early warning score from observations taken on the day of surgery (off until switched on). |
| EwsReviewAt | int | No link | EWS at or above this (or any single parameter scoring 3) suggests an anaesthetist review before surgery. |
| VideoLinkTemplate | nvarchar(300) | Yes | Video review link with {code} for the meeting code, e.g. https://meet.example.nz/tds-{code}. |
| ReviewMinutes | int | No link | Length of an anaesthetist review in minutes. |

**Rules and history.** **triage.Settings** (single row): HoldBookingUntilSignedOff, HoldProcedures, RetriageAfterDays, SignOffDaysBefore, LastScanAt; 0.36.0: EwsOnTheDay, EwsReviewAt, VideoLinkTemplate, ReviewMinutes.

## triage.SuitabilityRules

A rule that decides whether a patient suits day surgery.

Patient information: **No link**. Class `SuitabilityRule` in [TriageModel.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RuleSetId | uniqueidentifier | No link | Link to triage.RuleSets. |
| Code | nvarchar(20) | No link | Unique in the set. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| Fact | nvarchar(40) | No link | Fact compared (see TriageFacts): bmi, age, asa, stopbang, cfs, vte, rcri, home_oxygen … |
| Operator | nvarchar(10) | No link | AtLeast, AtMost, Above, Below, IsYes, Equals, Missing. Values: AtLeast, AtMost, Above, Below, IsYes, Equals, Missing. |
| Threshold | decimal(8,2) | Yes | Number to compare with. |
| TextValue | nvarchar(100) | Yes | Text to compare with. |
| ProcedureContains | nvarchar(300) | Yes | Applies only when the procedure contains one of these words (comma separated); blank = all procedures. |
| Anaesthetic | nvarchar(20) | Yes | Applies only to this anaesthetic (General, Sedation, Regional, Local); blank = all. |
| Outcome | nvarchar(24) | No link | What the result was. Values: Suitable, SuitableWithPrecautions, MoreInformation, AnaesthetistReview, NotSuitable. |
| Precaution | nvarchar(300) | Yes | Printed on the booking and theatre list when the rule fires (e.g. "First on the list"). |
| Explanation | nvarchar(1000) | Yes | Why the rule exists, shown to staff. |
| SortOrder | int | No link | Position in lists, lowest first. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: RuleSetId, Code

**Rules and history.** **triage.SuitabilityRules**: RuleSetId, Code (unique in the set), Name, Fact, Operator (AtLeast, AtMost, Above, Below, IsYes, Equals, Missing), Threshold, TextValue, ProcedureContains, Anaesthetic, Outcome, Precaution, Explanation, SortOrder, IsActive.
