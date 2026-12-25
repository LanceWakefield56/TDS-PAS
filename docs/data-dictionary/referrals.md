# Schema `referrals`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## referrals.Referrals

A referral letter received from a GP, specialist, funder or the patient.

Patient information: **Yes**. Class `Referral` in [ReferralsModel.cs](../../src/Modules/BrightPAS.Modules.Referrals/ReferralsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | R000001…, unique. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| ReceivedOn | date | No link | Date it was received. |
| Source | nvarchar(20) | No link | GeneralPractice/Specialist/SelfReferral/HealthNz/Acc/Insurer/Other. Values: GeneralPractice, Specialist, SelfReferral, HealthNz, Acc, Insurer, Other. |
| ReferrerName | nvarchar(150) | No link | Name of the referrer. |
| ReferrerOrganisation | nvarchar(150) | Yes | Practice or organisation of the referrer. |
| ReferrerHpi | nvarchar(20) | Yes | HPI person or facility identifier of the referrer, when known. |
| SpecialistId | uniqueidentifier | No link | Specialist (core.Clinicians). |
| Service | nvarchar(20) | No link | Surgical/Endoscopy. Values: Surgical, Endoscopy. |
| Funder | nvarchar(20) | No link | SelfPay/Insurer/Acc/HealthNz/Other. Values: SelfPay, Insurer, Acc, HealthNz, Other. |
| FunderReference | nvarchar(60) | Yes | Insurer approval, ACC claim number or Health NZ referral id. |
| Reason | nvarchar(2000) | No link | Reason given by the user. |
| Status | nvarchar(20) | No link | Received/Accepted/Declined/Withdrawn. Values: Received, Accepted, Declined, Withdrawn. |
| TriagedAt | datetimeoffset | Yes | When it was triaged. |
| TriagedBy | nvarchar(100) | Yes | User who triaged it. |
| TriageNotes | nvarchar(2000) | Yes | Notes from triage. |
| DeclineReason | nvarchar(500) | Yes | Why it was declined. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: PatientId
- Index: SpecialistId
- Index: Status, ReceivedOn
- Unique: Number

**Rules and history.** A referral letter. Number (R000001…, unique), PatientId, ReceivedOn, Source (GeneralPractice/Specialist/SelfReferral/HealthNz/Acc/Insurer/Other), ReferrerName, ReferrerOrganisation, ReferrerHpi (HPI CPN or facility id), Specialist, Service (Surgical/Endoscopy), Funder (SelfPay/Insurer/Acc/HealthNz/Other), FunderReference (insurer approval, ACC claim, Health NZ referral id), Reason, Status (Received/Accepted/Declined/Withdrawn), TriagedAt/By, TriageNotes, DeclineReason, CreatedAt/By.

## referrals.Settings

Target times for each priority (days from the decision to treat). Health NZ's elective target is 4 months for routine work.

Patient information: **No link**. Class `ReferralSettings` in [ReferralsModel.cs](../../src/Modules/BrightPAS.Modules.Referrals/ReferralsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| UrgentDays | int | No link | Days allowed for urgent referrals. |
| SemiUrgentDays | int | No link | Days allowed for semi-urgent referrals. |
| RoutineDays | int | No link | 120 – Health NZ's 4-month planned-care target. |
| NextReferralNumber | int | No link | Next referral number. |
| NbrsAgencyCode | nvarchar(10) | Yes | NBRS agency code. |
| NbrsFacilityCode | nvarchar(10) | Yes | NBRS facility code. |
| NbrsSpecialtySurgical | nvarchar(10) | Yes | NBRS specialty code for surgery. |
| NbrsSpecialtyEndoscopy | nvarchar(10) | Yes | NBRS specialty code for endoscopy. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** (single row, Id = 1). Target days per priority: UrgentDays (30), SemiUrgentDays (90), RoutineDays (120 – Health NZ's 4-month planned-care target); NextReferralNumber; UpdatedAt/By (set when an administrator confirms the targets in the set-up).

(new columns). NbrsAgencyCode, NbrsFacilityCode, NbrsSpecialtySurgical, NbrsSpecialtyEndoscopy (P).

## referrals.Waitlist

A patient waiting for a procedure: created when a referral is accepted, or added directly by the specialist's team.

Patient information: **Yes**. Class `WaitlistEntry` in [ReferralsModel.cs](../../src/Modules/BrightPAS.Modules.Referrals/ReferralsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ReferralId | uniqueidentifier | Yes | Null when added directly. → referrals.Referrals. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Procedure | nvarchar(300) | No link | Procedure name. |
| Laterality | nvarchar(20) | No link | Side of the body. Values: NotApplicable, Left, Right, Bilateral. |
| Anaesthetic | nvarchar(20) | No link | Kind of anaesthetic. Values: General, Sedation, Regional, Local, None. |
| DurationMinutes | int | No link | Expected length in minutes. |
| Service | nvarchar(20) | No link | Surgical or endoscopy. Values: Surgical, Endoscopy. |
| SpecialistId | uniqueidentifier | No link | Specialist (core.Clinicians). |
| Funder | nvarchar(20) | No link | HealthNz = publicly funded, NBRS-reportable. Values: SelfPay, Insurer, Acc, HealthNz, Other. |
| Priority | nvarchar(20) | No link | Urgent/SemiUrgent/Routine. Values: Urgent, SemiUrgent, Routine. |
| AddedOn | date | No link | Date the decision to treat was made (start of the waiting time). |
| TargetDate | date | No link | AddedOn + target days for the priority. |
| Status | nvarchar(20) | No link | Waiting/OnHold/Booked/Completed/Removed. Values: Waiting, OnHold, Booked, Completed, Removed. |
| HoldReason | nvarchar(300) | Yes | Why the entry is on hold. |
| HoldUntil | date | Yes | Patient not ready (or unavailable) until this date; not counted as waiting time for publicly funded reporting. |
| BookingId | uniqueidentifier | Yes | Theatre.Bookings. → theatre.Bookings. |
| BookedFor | date | Yes | Date the patient is booked for. |
| RemovedReason | nvarchar(300) | Yes | Why it was taken off the list. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| StatusAt | datetimeoffset | No link | When the status last changed. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: BookingId
- Index: PatientId
- Index: ReferralId
- Index: SpecialistId
- Index: Status, TargetDate

**Rules and history.** A patient waiting for a procedure. ReferralId (null when added directly), PatientId, Procedure, Laterality, Anaesthetic, DurationMinutes, Service, Specialist, Funder (HealthNz = publicly funded, NBRS-reportable), Priority (Urgent/SemiUrgent/Routine), AddedOn (decision to treat – start of waiting time), TargetDate (AddedOn + target days for the priority), Status (Waiting/OnHold/Booked/Completed/Removed), HoldReason, HoldUntil (hold ends automatically), BookingId (theatre.Bookings), BookedFor, RemovedReason, Notes, StatusAt, CreatedAt/By. A cancelled or did-not-attend theatre booking returns the entry to Waiting; a discharged booking completes it.
