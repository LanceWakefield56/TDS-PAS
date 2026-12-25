# Schema `rr`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## rr.Counter

The next reference number of the Third-party record requests module (one row).

Patient information: **No link**. Class `RrCounter` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Next | int | No | The next reference number to hand out. |

## rr.Items

A document chosen for release, with pages withheld and why.

Patient information: **Yes**. Class `RecordItem` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| RequestId | uniqueidentifier | No | The record request. |
| DocumentId | uniqueidentifier | No | The document. |
| Title | nvarchar(200) | No | Title shown on screen. |
| Include | bit | No | True when it will be released. |
| WithholdPages | nvarchar(100) | Yes | Pages withheld, e.g. "2, 5-6" (blank = none). |
| WithholdReason | nvarchar(500) | Yes | Why it is held back. |

- Unique: RequestId, DocumentId

**Rules and history.** RequestId, DocumentId, Title, Include, WithholdPages, WithholdReason

## rr.Requests

A request from a third party for a patient's records.

Patient information: **Yes**. Class `RecordRequest` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | Reference number shown to users. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| RequesterType | nvarchar(15) | No | Lawyer, police and so on. Values: Lawyer, Police, Insurer, Acc, Coroner, OtherProvider, Employer, Other. |
| RequesterName | nvarchar(150) | No | Name of the requester. |
| Organisation | nvarchar(150) | Yes | Name of the organisation. |
| Contact | nvarchar(200) | Yes | How to reach them. |
| Authority | nvarchar(15) | No | Legal reason; see the values. Values: PatientConsent, Warrant, Statutory, CourtOrder, Other. |
| AuthorityRef | nvarchar(100) | Yes | Number of the warrant, order or consent. |
| Scope | nvarchar(1000) | No | What they asked for. |
| ReceivedOn | date | No | Date it was received. |
| DueOn | date | No | Date it is due. |
| Status | nvarchar(12) | No | Where the record is in its life; see the values. Values: Received, Checking, AwaitingFee, Ready, Released, Refused, Withdrawn. |
| Fee | decimal(10,2) | No | Fee charged. |
| FeePaid | bit | No | True when the fee is paid. |
| PaidOn | date | Yes | Date it was paid. |
| RefusalReason | nvarchar(1000) | Yes | Why it was refused. |
| ReleasedAt | datetimeoffset | Yes | When it was released. |
| ReleasedBy | nvarchar(100) | Yes | User who released it. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| CheckedBy | nvarchar(100) | Yes | User who checked it. |

- Index: PatientId
- Index: Status, DueOn
- Unique: Number

**Rules and history.** Number, PatientId, RequesterType Lawyer/Police/Insurer/Acc/Coroner/OtherProvider/Employer/Other, RequesterName, Organisation, Contact, Authority PatientConsent/Warrant/Statutory/CourtOrder/Other, AuthorityRef, Scope, ReceivedOn, DueOn, Status Received/Checking/AwaitingFee/Ready/Released/Refused/Withdrawn, Fee, FeePaid, PaidOn, RefusalReason, ReleasedAt/By, CreatedAt/By, CheckedBy
