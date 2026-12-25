# Schema `eol`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## eol.CarePlans

A patient's end-of-life care plan.

Patient information: **Yes**. Class `CarePlan` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique. → patients.Patients. |
| Wishes | nvarchar(2000) | No link | What matters to the patient. |
| PreferredPlace | nvarchar(100) | Yes | Where they want to be cared for. |
| Spokesperson | nvarchar(200) | Yes | Person who speaks for the patient. |
| DocumentRef | nvarchar(200) | Yes | Where the advance care plan document is. |
| ReviewedOn | date | No link | Date it was reviewed. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Unique: PatientId

**Rules and history.** **eol.CarePlans:** PatientId (unique), Wishes, PreferredPlace, Spokesperson, DocumentRef, ReviewedOn. **R** · **eol.ResusOrders:** PatientId, Decision (ForCpr/NotForCpr), Limits, Reason, DiscussedWith, MadeBy/At, ReviewOn, Status (Active/Ended), EndedBy/At, EndReason. **R**

## eol.Deaths

The record of a death and what happened afterwards.

Patient information: **Yes**. Class `Death` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique. → patients.Patients. |
| DiedAt | datetimeoffset | No link | When it was died. |
| Place | nvarchar(100) | No link | Where the patient died. |
| Expected | bit | No link | True when the death was expected. |
| VerifiedBy | nvarchar(100) | No link | User who verified it. |
| VerifiedAt | datetimeoffset | No link | When it was verified. |
| CoronerReferred | bit | No link | True when reported to the coroner. |
| CertifiedBy | nvarchar(100) | Yes | User who certified it. |
| MortuaryIn | datetimeoffset | Yes | When taken to the mortuary. |
| MortuaryPlace | nvarchar(40) | Yes | Place in the mortuary. |
| ReleasedAt | datetimeoffset | Yes | When it was released. |
| ReleasedTo | nvarchar(200) | Yes | Who the body was released to. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |

- Index: DiedAt
- Unique: PatientId

**Rules and history.** **eol.Deaths:** PatientId (unique), DiedAt, Place, Expected, VerifiedBy/At, CoronerReferred, CertifiedBy, MortuaryIn, MortuaryPlace, ReleasedAt, ReleasedTo, Notes. **R** · **eol.Donations:** PatientId, Kind (Organ/Tissue/Eye), ReferredAt/By, Coordinator, Outcome (Pending/Proceeded/NotSuitable/Declined), Note. **R**

## eol.Donations

A referral to the organ and tissue donation service.

Patient information: **Yes**. Class `DonationReferral` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique. → patients.Patients. |
| Kind | nvarchar(8) | No link | Organ/Tissue/Eye. Values: Organ, Tissue, Eye. |
| ReferredAt | datetimeoffset | No link | When it was referred. |
| ReferredBy | nvarchar(100) | No link | User who referred it. |
| Coordinator | nvarchar(100) | Yes | Donation coordinator spoken to. |
| Outcome | nvarchar(12) | No link | Pending/Proceeded/NotSuitable/Declined. Values: Pending, Proceeded, NotSuitable, Declined. |
| Note | nvarchar(1000) | Yes | Free-text note. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

- Index: Outcome, ReferredAt
- Index: PatientId

**Rules and history.** **eol.Deaths:** PatientId (unique), DiedAt, Place, Expected, VerifiedBy/At, CoronerReferred, CertifiedBy, MortuaryIn, MortuaryPlace, ReleasedAt, ReleasedTo, Notes. **R** · **eol.Donations:** PatientId, Kind (Organ/Tissue/Eye), ReferredAt/By, Coordinator, Outcome (Pending/Proceeded/NotSuitable/Declined), Note. **R**

## eol.ResusOrders

A resuscitation decision and any limits of treatment.

Patient information: **Yes**. Class `ResusOrder` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Unique. → patients.Patients. |
| Decision | nvarchar(10) | No link | ForCpr/NotForCpr. Values: ForCpr, NotForCpr. |
| Limits | nvarchar(500) | Yes | Treatments that will not be given. |
| Reason | nvarchar(1000) | No link | Reason given by the user. |
| DiscussedWith | nvarchar(300) | No link | Who the decision was discussed with. |
| MadeBy | nvarchar(100) | No link | Clinician who made the decision. |
| MadeAt | datetimeoffset | No link | When the decision was made. |
| ReviewOn | date | Yes | Date to review the decision. |
| Status | nvarchar(8) | No link | Active/Ended. Values: Active, Ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndReason | nvarchar(300) | Yes | Why it ended. |

- Index: PatientId, Status

**Rules and history.** **eol.CarePlans:** PatientId (unique), Wishes, PreferredPlace, Spokesperson, DocumentRef, ReviewedOn. **R** · **eol.ResusOrders:** PatientId, Decision (ForCpr/NotForCpr), Limits, Reason, DiscussedWith, MadeBy/At, ReviewOn, Status (Active/Ended), EndedBy/At, EndReason. **R**
