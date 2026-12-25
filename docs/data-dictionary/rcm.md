# Schema `rcm`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## rcm.Batches

A file of claims sent to a payer.

Patient information: **No link**. Class `RcmBatch` in [RevenueModel.cs](../../src/Modules/BrightPAS.Modules.Revenue/RevenueModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | B000001…, unique. |
| PayerId | uniqueidentifier | No link | Link to rcm.Payers. |
| Format | nvarchar(20) | No link | File format. Values: Csv, AuMedicare, UsX12837P. |
| Claims | int | No link | Number of claims. |
| Total | decimal(12,2) | No link | Total amount. |
| FileName | nvarchar(100) | No link | Name of the file as it was given. |
| Content | nvarchar(max) | No link | The claim file. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: PayerId
- Unique: Number

**Rules and history.** **rcm.Batches:** Number (B000001…, unique), PayerId, Format, Claims, Total, FileName, Content (the claim file), CreatedAt/By.

## rcm.Charges

A charge captured for a patient, ready to claim.

Patient information: **Yes**. Class `RcmCharge` in [RevenueModel.cs](../../src/Modules/BrightPAS.Modules.Revenue/RevenueModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| PayerId | uniqueidentifier | No link | Link to rcm.Payers. |
| FeeId | uniqueidentifier | No link | Link to rcm.Fees. |
| ServiceDate | date | No link | Date of the service. |
| Units | int | No link | How many. |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |
| Diagnoses | nvarchar(60) | Yes | ICD-10 codes, comma separated (up to 4). |
| Clinician | nvarchar(150) | Yes | Clinician name. |
| ProviderNumber | nvarchar(20) | Yes | Clinician's provider number (US NPI, AU provider number…). |
| MemberNumber | nvarchar(40) | Yes | Patient's member number with the payer. |
| Status | nvarchar(20) | No link | Open/Claimed/Paid/Denied/WrittenOff/PatientPays. Values: Open, Claimed, Paid, Denied, WrittenOff, PatientPays. |
| ClaimId | uniqueidentifier | Yes | The claim it went on. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: ClaimId
- Index: FeeId
- Index: PatientId
- Index: PayerId
- Index: Status, ServiceDate

**Rules and history.** **rcm.Charges:** PatientId, PayerId, FeeId, ServiceDate, Units, Amount, Diagnoses (ICD-10, comma separated), Clinician, ProviderNumber (NPI or AU provider number), MemberNumber, Status (Open/Claimed/Paid/Denied/WrittenOff/PatientPays), ClaimId, CreatedAt/By.

## rcm.Claims

A claim to a payer in the revenue cycle.

Patient information: **Yes**. Class `RcmClaim` in [RevenueModel.cs](../../src/Modules/BrightPAS.Modules.Revenue/RevenueModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | CL000001…, unique. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| PayerId | uniqueidentifier | No link | Link to rcm.Payers. |
| Status | nvarchar(20) | No link | Draft/Submitted/Paid/PartPaid/Denied/Appealed/WrittenOff/PatientPays. Values: Draft, Submitted, Paid, PartPaid, Denied, Appealed, WrittenOff, PatientPays. |
| Total | decimal(12,2) | No link | Total amount. |
| Paid | decimal(12,2) | No link | Amount paid. |
| Adjusted | decimal(12,2) | No link | Amount written off under the contract. |
| MemberNumber | nvarchar(40) | Yes | Patient's member number with the payer. |
| BatchId | uniqueidentifier | Yes | The file it was sent in. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| SubmittedAt | datetimeoffset | Yes | When it was submitted. |
| SettledAt | datetimeoffset | Yes | When it was settled. |
| DenialCode | nvarchar(20) | Yes | CARC. |
| DenialText | nvarchar(300) | Yes | Why the payer refused it. |
| Notes | nvarchar(4000) | Yes | Free-text notes. |
| Submissions | int | No link | How many times it was sent. |

- Index: PatientId
- Index: PayerId
- Index: Status, SubmittedAt
- Unique: Number

**Rules and history.** **rcm.Claims:** Number (CL000001…, unique), PatientId, PayerId, Status (Draft/Submitted/Paid/PartPaid/Denied/Appealed/WrittenOff/PatientPays), Total, Paid, Adjusted, MemberNumber, BatchId, CreatedAt, SubmittedAt, SettledAt, DenialCode (CARC), DenialText, Notes, Submissions.

## rcm.Fees

The price of a service for a payer.

Patient information: **No link**. Class `RcmFee` in [RevenueModel.cs](../../src/Modules/BrightPAS.Modules.Revenue/RevenueModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Country | nvarchar(2) | No link | Country. |
| CodeSystem | nvarchar(10) | No link | MBS, CPT, HCPCS, NZ, GB (insurer code) or LOCAL. |
| Code | nvarchar(20) | No link | Unique per country and code set. |
| Description | nvarchar(200) | No link | Longer description shown to users. |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |
| Currency | nvarchar(3) | No link | Currency code, for example NZD. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Country, CodeSystem, Code

**Rules and history.** **rcm.Fees:** Country, CodeSystem (CPT/HCPCS/MBS/local), Code (unique per country and code set), Description, Amount, Currency, IsActive.

## rcm.Payers

An organisation that pays claims, with its rules.

Patient information: **No link**. Class `RcmPayer` in [RevenueModel.cs](../../src/Modules/BrightPAS.Modules.Revenue/RevenueModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Country | nvarchar(2) | No link | Country. |
| Kind | nvarchar(20) | No link | Government/Insurer/Accident/Employer/Other. Values: Government, Insurer, Accident, Employer, Other. |
| Format | nvarchar(20) | No link | Csv/AuMedicare/UsX12837P. Values: Csv, AuMedicare, UsX12837P. |
| PayerNumber | nvarchar(40) | Yes | The payer's own identifier (e.g. X12 payer ID). |
| TimelyFilingDays | int | No link | Days after the service a claim is accepted. |
| MemberIsNationalId | bit | No link | The member number is the national health number (Medicare AU/US, NHS…) and is checked as one. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

**Rules and history.** **rcm.Payers:** Code (unique), Name, Country, Kind (Government/Insurer/Accident/Employer/Other), Format (Csv/AuMedicare/UsX12837P), PayerNumber, TimelyFilingDays (90), MemberIsNationalId, IsActive.

## rcm.Settings

Settings and next numbers for the revenue cycle (one row).

Patient information: **No link**. Class `RcmSettings` in [RevenueModel.cs](../../src/Modules/BrightPAS.Modules.Revenue/RevenueModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| NextClaim | int | No link | Next claim number. |
| NextBatch | int | No link | Next batch number. |
| BillingNumber | nvarchar(20) | Yes | Organisation's billing identifier (US billing NPI, AU provider/location, insurer provider ID). |
| BillingName | nvarchar(150) | Yes | Name of the hospital on claims. |
| TaxId | nvarchar(20) | Yes | US: the organisation's tax ID (EIN), needed in 837P files. |
| FilingWarnDays | int | No link | Warn when a charge is this many days from its payer's timely-filing limit. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **rcm.Settings** (one row): NextClaim, NextBatch, BillingNumber (NPI), BillingName, TaxId, FilingWarnDays (14), UpdatedAt/By.
