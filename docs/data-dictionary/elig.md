# Schema `elig`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## elig.Accounts

The account of a patient who must pay because they are not eligible for public funding.

Patient information: **Yes**. Class `NonResidentAccount` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(200) | No link | Reference number shown to users. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Treatment | nvarchar(200) | No link | Treatment planned. |
| Country | nvarchar(200) | Yes | Country. |
| Insurer | nvarchar(200) | Yes | Travel insurer. |
| PolicyNumber | nvarchar(200) | Yes | Insurance policy number. |
| InsurerContact | nvarchar(200) | Yes | Contact at the insurer. |
| GuaranteeRef | nvarchar(200) | Yes | Reference of the insurer's guarantee of payment. |
| Estimate | decimal(12,2) | No link | Estimated cost. |
| Deposit | decimal(12,2) | No link | Deposit asked for. |
| DepositPaid | decimal(12,2) | No link | Deposit received. |
| Invoiced | decimal(12,2) | No link | Amount invoiced. |
| Paid | decimal(12,2) | No link | Amount paid. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Quote, AwaitingGuarantee, Guaranteed, DepositPaid, Invoiced, Paid, Cancelled. |
| AccCovered | bit | No link | True when ACC covers the injury. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(200) | No link | User who created the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(200) | Yes | User who last changed the row. |

- Index: PatientId
- Unique: Number

**Rules and history.** Number NR000001, PatientId, Country, Insurer, PolicyNumber, InsurerContact, GuaranteeRef, Estimate, Deposit, DepositPaid, Invoiced, Paid, Status, AccCovered, Notes, CreatedAt, UpdatedAt/By

## elig.Checks

A check of whether a patient can have publicly funded care.

Patient information: **Yes**. Class `EligibilityCheck` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Basis | nvarchar(30) | No link | Reason they are eligible, or not. Values: Citizen, ResidentVisa, AustralianResident, WorkVisaTwoYears, InterimVisa, RefugeeOrProtected, TraffickingVictim, ChildOfEligible, ScholarshipStudent, ReciprocalUk, ReciprocalAustralia, NotEligible, Unknown. |
| Outcome | nvarchar(30) | No link | What the result was. Values: Eligible, ImmediatelyNecessaryOnly, NotEligible, NeedsEvidence. |
| Evidence | nvarchar(200) | No link | Document seen. |
| DocumentNumber | nvarchar(200) | Yes | Number on the document. |
| VisaExpires | date | Yes | Date the visa ends. |
| CheckedOn | date | No link | Date it was checked. |
| ValidUntil | date | Yes | Last date it is valid. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| CheckedBy | nvarchar(200) | No link | User who checked it. |
| At | datetimeoffset | No link | When it happened. |

- Index: PatientId, CheckedOn

**Rules and history.** PatientId, Basis, Outcome Eligible/NotEligible/Unsure, DocumentNumber, VisaExpires, CheckedOn, ValidUntil, Notes, At, By

## elig.Counter

The next reference number of the Funding eligibility and non-resident billing module (one row).

Patient information: **No link**. Class `EligCounter` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |
