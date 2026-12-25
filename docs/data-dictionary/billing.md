# Schema `billing`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## billing.Documents

An estimate or an invoice.

Patient information: **Yes**. Class `BillingDocument` in [Billing.cs](../../src/Modules/BrightPAS.Modules.Billing/Billing.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(10) | No link | Which kind it is; see the values. Values: Estimate, Invoice. |
| Number | nvarchar(20) | Yes | EST-000001 at creation; INV-000001 when issued. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| SourceEstimateId | uniqueidentifier | Yes | Link to billing.Documents. |
| Payer | nvarchar(12) | No link | SelfFunded/Insurer/Acc/HealthNz/Other. Values: SelfFunded, Insurer, Acc, HealthNz, Other. |
| PayerName | nvarchar(100) | Yes | Name of the insurer or other payer. |
| PayerReference | nvarchar(50) | Yes | The payer's policy, claim or approval number. |
| Surgeon | nvarchar(150) | Yes | Surgeon name. |
| Anaesthetist | nvarchar(150) | Yes | Anaesthetist named on the document. |
| Status | nvarchar(10) | No link | Draft/Issued/Accepted/Declined/Expired/Invoiced/PartPaid/Paid/Void. Values: Draft, Issued, Accepted, Declined, Expired, Invoiced, PartPaid, Paid, Void. |
| GstPercent | decimal(5,2) | No link | Snapshot. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| IssuedOn | date | Yes | Date it was issued. |
| DueOn | date | Yes | Estimate: valid until. Invoice: due date. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| VoidReason | nvarchar(300) | Yes | Why it was made void. |

- Index: BookingId
- Index: PatientId
- Index: SourceEstimateId
- Unique: Number (only rows where [Number] IS NOT NULL)

**Rules and history.** Estimate or invoice: Kind, Number (EST-000001 at creation; INV-000001 when issued), PatientId, BookingId, SourceEstimateId, Payer (SelfFunded/Insurer/Acc/HealthNz/Other), PayerName, PayerReference, Surgeon, Anaesthetist, Status (Draft/Issued/Accepted/Declined/Expired/Invoiced/PartPaid/Paid/Void), GstPercent (snapshot), CreatedAt/By, IssuedOn, DueOn (estimate valid-until / invoice due), Notes, VoidReason.

## billing.Fees

An item in the price list.

Patient information: **No link**. Class `FeeItem` in [Billing.cs](../../src/Modules/BrightPAS.Modules.Billing/Billing.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique, upper case. |
| Description | nvarchar(200) | No link | Longer description shown to users. |
| Price | decimal(12,2) | No link | Price excluding GST. |
| GstApplicable | bit | No link | True when GST is added. |
| Split | bit | No link | Procedure fees are split between surgeon, anaesthetist and the facility; consumables and facility fees are not. |
| SurgeonPercent | decimal(5,2) | Yes | Optional per-item split overriding the default percentages. |
| AnaesthetistPercent | decimal(5,2) | Yes | Optional per-item override. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

**Rules and history.** Code (unique, upper case), Description, Price (excl GST, decimal(12,2)), GstApplicable, Split (procedure fee shared with clinicians), SurgeonPercent/AnaesthetistPercent (optional per-item override), IsActive.

## billing.Lines

One line on an estimate or invoice. Prices are copied when the line is made, so later price changes do not alter it.

Patient information: **Yes**. Class `BillingLine` in [Billing.cs](../../src/Modules/BrightPAS.Modules.Billing/Billing.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| DocumentId | uniqueidentifier | No link | Link to billing.Documents. |
| Sequence | int | No link | Position in the list, lowest first. |
| Code | nvarchar(20) | No link | Short code that identifies the row to users. |
| Description | nvarchar(200) | No link | Longer description shown to users. |
| Quantity | decimal(9,2) | No link | How many. |
| UnitPrice | decimal(12,2) | No link | Price of one, excluding GST. |
| GstApplicable | bit | No link | True when GST is added. |
| SurgeonPercent | decimal(5,2) | No link | Surgeon's share of the line, in percent. |
| AnaesthetistPercent | decimal(5,2) | No link | Snapshots. |

- Index: DocumentId

**Rules and history.** DocumentId, Sequence, Code, Description, Quantity, UnitPrice, GstApplicable, SurgeonPercent, AnaesthetistPercent (snapshots). Shares: surgeon = net × surgeon %, anaesthetist = net × anaesthetist %, facility = remainder; GST per line, rounded to cents (away from zero).

## billing.Payments

A payment, or credit note, against an invoice.

Patient information: **Yes**. Class `Payment` in [Billing.cs](../../src/Modules/BrightPAS.Modules.Billing/Billing.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| DocumentId | uniqueidentifier | No link | Link to billing.Documents. |
| PaidOn | date | No link | Date it was paid. |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |
| Method | nvarchar(15) | No link | Eftpos/CreditCard/BankTransfer/Insurer/Acc/Cash/Other. Values: Eftpos, CreditCard, BankTransfer, Insurer, Acc, Cash, Other, CreditNote. |
| Reference | nvarchar(50) | Yes | Reference given by the other party. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |

- Index: DocumentId

**Rules and history.** DocumentId, PaidOn, Amount, Method (Eftpos/CreditCard/BankTransfer/Insurer/Acc/Cash/Other), Reference, RecordedAt/By. Payments cannot exceed the balance; invoices with payments cannot be voided.

- 0.34.0: Method CreditNote (Reference starts with the credit note number CN000001); billing.Settings.NextCreditNoteNumber.

## billing.Settings

Billing defaults and next document numbers (one row).

Patient information: **No link**. Class `BillingSettings` in [Billing.cs](../../src/Modules/BrightPAS.Modules.Billing/Billing.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| SurgeonPercent | decimal(5,2) | No link | Default 40. |
| AnaesthetistPercent | decimal(5,2) | No link | Usual anaesthetist share, in percent. |
| GstPercent | decimal(5,2) | No link | GST rate, in percent. |
| EstimateValidDays | int | No link | Days an estimate stays valid. |
| PaymentTermsDays | int | No link | Days a customer has to pay. |
| GstNumber | nvarchar(20) | Yes | GST number printed on invoices. |
| BankAccount | nvarchar(30) | Yes | Bank account printed on invoices. |
| NextEstimateNumber | int | No link | Next estimate number. |
| NextInvoiceNumber | int | No link | Concurrency tokens. |
| NextCreditNoteNumber | int | No link | Credit notes CN000001… (0.34.0). |

**Rules and history.** (single row). SurgeonPercent (default 40), AnaesthetistPercent (20), GstPercent (15), EstimateValidDays (30), PaymentTermsDays (20), GstNumber, BankAccount, NextEstimateNumber, NextInvoiceNumber (concurrency tokens).
