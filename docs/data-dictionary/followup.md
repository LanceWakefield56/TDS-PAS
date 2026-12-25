# Schema `followup`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## followup.ContactAnswers

One answer to the follow-up script (one row per question – no lists in a column).

Patient information: **Yes**. Class `ContactAnswer` in [FollowUpModel.cs](../../src/Modules/BrightPAS.Modules.FollowUp/FollowUpModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **ContactId** (key) | uniqueidentifier | No link | Link to followup.Contacts. |
| **QuestionKey** (key) | nvarchar(40) | No link | Key. |
| Value | nvarchar(1000) | No link | The value. |

**Rules and history.** **followup.ContactAnswers**: ContactId + QuestionKey (key), Value.

## followup.Contacts

One planned contact with a patient after discharge.

Patient information: **Yes**. Class `Contact` in [FollowUpModel.cs](../../src/Modules/BrightPAS.Modules.FollowUp/FollowUpModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | No link | The theatre booking this belongs to (theatre.Bookings). |
| PlanId | uniqueidentifier | Yes | Link to followup.Plans. |
| Procedure | nvarchar(200) | No link | Procedure name. |
| OperationDate | date | No link | Date of the operation. |
| Kind | nvarchar(12) | No link | Which kind it is; see the values. Values: Call, WoundCheck, Review, SsiCheck. |
| Method | nvarchar(12) | No link | Call, link or other; see the values. Values: Phone, Clinic, Surgeon, PatientForm. |
| Label | nvarchar(100) | No link | Label shown on screen. |
| DueOn | date | No link | Date it is due. |
| Status | nvarchar(12) | No link | Due, Done, NoAnswer, Unreachable, Cancelled. Values: Due, Done, NoAnswer, Unreachable, Cancelled. |
| Attempts | int | No link | How many times it has been tried. |
| MaxAttempts | int | No link | Tries before it is closed as not reached. |
| AssignedTo | nvarchar(100) | Yes | Staff member it is assigned to. |
| Concern | bit | No link | An answer met a warning rule – the duty nurse must call. |
| ConcernText | nvarchar(1000) | Yes | Which answers raised the concern. |
| SuspectedSsi | bit | No link | True when the answers suggest a wound infection. |
| Escalation | nvarchar(20) | No link | None, Advice, GpReview, ReturnToTds, SurgeonContacted, EmergencyDepartment. Values: None, Advice, GpReview, ReturnToTds, SurgeonContacted, EmergencyDepartment. |
| EscalationNote | nvarchar(2000) | Yes | Note about the escalation. |
| EscalationClosedAt | datetimeoffset | Yes | When the escalation was closed. |
| EscalationClosedBy | nvarchar(100) | Yes | User who closed the escalation. |
| EscalationOutcome | nvarchar(2000) | Yes | How the escalation ended. |
| IncidentId | uniqueidentifier | Yes | The incident opened from it. |
| DoneBy | nvarchar(100) | Yes | User who done it. |
| DoneAt | datetimeoffset | Yes | When it was done. |
| DoneHow | nvarchar(40) | Yes | How the patient was reached. |
| Notes | nvarchar(4000) | Yes | Free-text notes. |
| TokenHash | nvarchar(64) | Yes | SHA-256 of the check-in link; unique. |
| LinkSentAt | datetimeoffset | Yes | When the check-in link was sent. |
| LinkExpiresAt | datetimeoffset | Yes | When the check-in link stops working. |
| FailedAttempts | int | No link | Wrong tries since the last success. |
| LockedUntil | datetimeoffset | Yes | Locked until this time after too many wrong tries. |
| AnsweredAt | datetimeoffset | Yes | When it was answered. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: BookingId
- Index: Concern, Status
- Index: PatientId
- Index: PlanId
- Index: Status, DueOn
- Unique: TokenHash (only rows where [TokenHash] IS NOT NULL)

**Rules and history.** **followup.Contacts**: PatientId, BookingId, PlanId, Procedure, OperationDate, Kind, Method, Label, DueOn, Status (Due, Done, NoAnswer, Unreachable, Cancelled), Attempts, MaxAttempts, AssignedTo, Concern, ConcernText, SuspectedSsi, Escalation (None, Advice, GpReview, ReturnToTds, SurgeonContacted, EmergencyDepartment), EscalationNote, EscalationClosedAt/By, EscalationOutcome, IncidentId, DoneBy/At/How, Notes, TokenHash (SHA-256 of the check-in link; unique), LinkSentAt, LinkExpiresAt, FailedAttempts, LockedUntil, AnsweredAt, CreatedAt/By.

## followup.PlanSteps

One contact in a follow-up plan: how many days after surgery, and how.

Patient information: **No link**. Class `PlanStep` in [FollowUpModel.cs](../../src/Modules/BrightPAS.Modules.FollowUp/FollowUpModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PlanId | uniqueidentifier | No link | Link to followup.Plans. |
| Sequence | int | No link | Unique. |
| Kind | nvarchar(12) | No link | Call, WoundCheck, Review, SsiCheck. Values: Call, WoundCheck, Review, SsiCheck. |
| Method | nvarchar(12) | No link | Phone, Clinic, Surgeon, PatientForm. Values: Phone, Clinic, Surgeon, PatientForm. |
| Days | int | No link | Days after the operation. When WorkingDays is set, counted in NZ working days. |
| DaysWithImplant | int | Yes | Days when an implant was used (SSI check: 90). Null = same as Days. |
| WorkingDays | bit | No link | NZ clinic days. |
| OnlyIfHighRisk | bit | No link | Added only when triage flagged a precaution or the patient is high risk. |
| AssignTo | nvarchar(100) | Yes | Role or user it is given to. |
| Label | nvarchar(100) | No link | Label shown on screen. |

- Unique: PlanId, Sequence

**Rules and history.** **followup.PlanSteps**: PlanId + Sequence (unique), Kind (Call, WoundCheck, Review, SsiCheck), Method (Phone, Clinic, Surgeon, PatientForm), Days, DaysWithImplant, WorkingDays (NZ clinic days), OnlyIfHighRisk, AssignTo, Label.

## followup.Plans

A follow-up plan for procedures matching any of the words (blank = default plan). Versioned by editing in place with an audit trail.

Patient information: **No link**. Class `Plan` in [FollowUpModel.cs](../../src/Modules/BrightPAS.Modules.FollowUp/FollowUpModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Unique. |
| ProcedureContains | nvarchar(500) | Yes | Comma-separated words. |
| IsDefault | bit | No link | One – filtered unique index. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| MaxAttempts | int | No link | Tries before a contact is closed as not reached. |
| SortOrder | int | No link | Position in lists, lowest first. |
| Notes | nvarchar(2000) | Yes | Free-text notes. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

- Unique: IsDefault (only rows where [IsDefault] = 1)
- Unique: Name

**Rules and history.** **followup.Plans**: Name (unique), ProcedureContains (comma-separated words), IsDefault (one – filtered unique index), IsActive, MaxAttempts, SortOrder, Notes, UpdatedBy/At.

## followup.Settings

Settings for post-op follow-up (one row).

Patient information: **No link**. Class `FollowUpSettings` in [FollowUpModel.cs](../../src/Modules/BrightPAS.Modules.FollowUp/FollowUpModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| DutyMobile | nvarchar(30) | Yes | Mobile of the duty nurse phone: an SMS goes there when a patient's answer needs a call. |
| PublicUrl | nvarchar(200) | Yes | The web address patients open (https://…). Check-in links are sent automatically only when this is set – never taken from a request. |
| SendCheckInLinks | bit | No link | True when patients are sent check-in links. |
| LinkDays | int | No link | Days a check-in link works. |
| GpLetter | bit | No link | Create a GP letter asking for wound infections to be reported within 30/90 days. |
| StartFrom | date | Yes | Discharges before this date are left out. |
| LastScanAt | datetimeoffset | Yes | When discharges were last checked. |
| NextSsiNumber | int | No link | Next infection case number. |

**Rules and history.** **followup.Settings** (single row): DutyMobile, PublicUrl (https only), SendCheckInLinks, LinkDays, GpLetter, StartFrom, LastScanAt, NextSsiNumber.

## followup.SsiCases

An SSI surveillance record, linked to the operation, with the risk factors at the time.

Patient information: **Yes**. Class `SsiCase` in [FollowUpModel.cs](../../src/Modules/BrightPAS.Modules.FollowUp/FollowUpModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique, SSI-yyyy-nnn. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | No link | The theatre booking this belongs to (theatre.Bookings). |
| ContactId | uniqueidentifier | Yes | Link to followup.Contacts. |
| Procedure | nvarchar(200) | No link | Procedure name. |
| Surgeon | nvarchar(150) | Yes | Surgeon name. |
| OperationDate | date | No link | Date of the operation. |
| OnsetOn | date | No link | Date the signs began. |
| Signs | nvarchar(1000) | No link | Signs and symptoms. |
| Source | nvarchar(14) | No link | Patient, Gp, Surgeon, Readmission, Microbiology, Staff. Values: Patient, Gp, Surgeon, Readmission, Microbiology, Staff. |
| Antibiotics | bit | No link | True when antibiotics were given. |
| ReturnToTheatre | bit | No link | True when the patient went back to theatre. |
| Readmitted | bit | No link | True when the patient was admitted again. |
| Microbiology | nvarchar(500) | Yes | Culture result. |
| Class | nvarchar(12) | No link | Suspected, Superficial, Deep, OrganSpace, NotSsi. Values: Suspected, Superficial, Deep, OrganSpace, NotSsi. |
| ConfirmedBy | nvarchar(150) | Yes | User who confirmed it. |
| ConfirmedAt | datetimeoffset | Yes | When it was confirmed. |
| ConfirmNote | nvarchar(2000) | Yes | Note when the case was confirmed or ruled out. |
| SurveillanceDays | int | No link | 30/90. |
| Implant | bit | No link | True when an implant was placed. |
| WoundClass | nvarchar(40) | Yes | Wound class at surgery. |
| Asa | int | Yes | ASA physical status class. |
| IncidentId | uniqueidentifier | Yes | The incident opened from it. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: BookingId
- Index: Class, OperationDate
- Index: ContactId
- Index: PatientId
- Unique: Number

**Rules and history.** **followup.SsiCases**: Number (unique, SSI-yyyy-nnn), PatientId, BookingId, ContactId, Procedure, Surgeon, OperationDate, OnsetOn, Signs, Source (Patient, Gp, Surgeon, Readmission, Microbiology, Staff), Antibiotics, ReturnToTheatre, Readmitted, Microbiology, Class (Suspected, Superficial, Deep, OrganSpace, NotSsi), ConfirmedBy/At, ConfirmNote, SurveillanceDays (30/90), Implant, WoundClass, Asa, IncidentId, CreatedAt/By.

## followup.SsiRiskFactors

A risk factor of the operation kept with the SSI record at the time it was opened.

Patient information: **Yes**. Class `SsiRiskFactor` in [FollowUpModel.cs](../../src/Modules/BrightPAS.Modules.FollowUp/FollowUpModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **SsiCaseId** (key) | uniqueidentifier | No link | Link to followup.SsiCases. |
| **Name** (key) | nvarchar(60) | No link | Key. |
| Value | nvarchar(300) | No link | Operation facts at the time: skin_prep, duration_minutes, antibiotic_prophylaxis, antibiotic_minutes_before_incision, first_recovery_temp_c, bmi, diabetes, precautions, implant, planned_minutes. |

**Rules and history.** **followup.SsiRiskFactors**: SsiCaseId + Name (key), Value (operation facts at the time: skin_prep, duration_minutes, antibiotic_prophylaxis, antibiotic_minutes_before_incision, first_recovery_temp_c, bmi, diabetes, precautions, implant, planned_minutes).
