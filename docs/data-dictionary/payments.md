# Schema `payments`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## payments.Allocations

How much of an online payment went on which invoice (one Billing payment each).

Patient information: **Yes**. Class `PaymentAllocation` in [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| OnlinePaymentId | uniqueidentifier | No link | Link to payments.Payments. |
| InvoiceId | uniqueidentifier | No link | Link to billing.Documents. |
| InvoiceNumber | nvarchar(30) | Yes | Invoice number. |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |
| Refunded | decimal(12,2) | No link | How much of this allocation has been refunded (and taken off the invoice). |

- Index: InvoiceId
- Index: OnlinePaymentId

**Rules and history.** How an approved payment was split over invoices (one Billing payment each). Id, OnlinePaymentId → Payments, InvoiceId → billing.Documents, InvoiceNumber, Amount

## payments.Links

A secret link a patient uses to pay one invoice, or everything on a statement. Only a hash of the token is stored.

Patient information: **Yes**. Class `PayLink` in [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| InvoiceId | uniqueidentifier | Yes | Link to billing.Documents. |
| StatementId | uniqueidentifier | Yes | The statement being paid. |
| PlanId | uniqueidentifier | Yes | A payment plan link (0.32.0): covers the plan's invoices; the instalment amount is suggested. |
| TokenHash | nvarchar(64) | No link | Unique. |
| Status | nvarchar(20) | No link | Open/Paid/Cancelled. Values: Open, Paid, Cancelled. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| ExpiresAt | datetimeoffset | No link | When it stops being valid. |
| LastOpenedAt | datetimeoffset | Yes | When the patient last opened it. |
| FailedAttempts | int | No link | Wrong tries since the last success. |
| LockedUntil | datetimeoffset | Yes | Locked until this time after too many wrong tries. |
| CancelledAt | datetimeoffset | Yes | When it was cancelled. |
| CancelledBy | nvarchar(100) | Yes | User who cancelled it. |

- Index: InvoiceId
- Index: PatientId
- Index: PlanId
- Index: StatementId
- Unique: TokenHash

**Rules and history.** Secret payment links (hash only) for one invoice or one statement. Id, PatientId → patients.Patients, InvoiceId → billing.Documents, StatementId → Statements, TokenHash (unique), Status (Open/Paid/Cancelled), CreatedAt/By, ExpiresAt, LastOpenedAt, FailedAttempts, LockedUntil, CancelledAt/By

## payments.Overdue

An overdue reminder sent for an invoice (stage 1 or 2), so each is sent only once.

Patient information: **Yes**. Class `OverdueNotice` in [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| InvoiceId | uniqueidentifier | No link | Link to billing.Documents. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| InvoiceNumber | nvarchar(30) | Yes | Invoice number. |
| Stage | int | No link | Which reminder in the series. |
| Balance | decimal(12,2) | No link | Amount owing at the time. |
| SentAt | datetimeoffset | No link | When it was sent. |
| Messages | int | No link | How many messages were queued (0 = no consent or no valid address – nothing sent). |

- Index: PatientId
- Index: SentAt
- Unique: InvoiceId, Stage

**Rules and history.** **payments.Overdue** – Overdue reminders sent (once per invoice and stage). Id, InvoiceId → billing.Documents, PatientId → patients.Patients, InvoiceNumber, Stage (1/2), Balance, SentAt, Messages

## payments.Payments

One attempt to pay online. The card number never reaches BrightPAS – only card type and last four digits from the provider.

Patient information: **Yes**. Class `OnlinePayment` in [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PayLinkId | uniqueidentifier | No link | Link to payments.Links. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |
| Status | nvarchar(20) | No link | Started/Approved/Declined/Cancelled/Failed. Values: Started, Approved, Declined, Cancelled, Failed. |
| Provider | nvarchar(20) | No link | Payment company. Values: Off, Simulator, Windcave. |
| SessionId | nvarchar(100) | Yes | The provider's session id (Windcave) or a simulator id. |
| TransactionId | nvarchar(100) | Yes | The provider's transaction id (needed to refund through Windcave). |
| Refunded | decimal(12,2) | No link | Total refunded to the card so far (0.32.0). |
| MerchantReference | nvarchar(64) | No link | Unique. |
| CardType | nvarchar(30) | Yes | Card brand. |
| Last4 | nvarchar(4) | Yes | Last four digits of the card; no more is ever stored. |
| AuthCode | nvarchar(20) | Yes | Bank authorisation code. |
| ResponseText | nvarchar(300) | Yes | Answer from the payment company. |
| StartedAt | datetimeoffset | No link | When it started. |
| CompletedAt | datetimeoffset | Yes | When it was finished. |
| NeedsAttention | bit | No link | Money was taken but could not all be applied to invoices (e.g. paid at the desk meanwhile): Finance must refund or apply it. |
| AttentionReason | nvarchar(500) | Yes | Why staff must look at it. |
| ResolvedAt | datetimeoffset | Yes | When it was resolved. |
| ResolvedBy | nvarchar(100) | Yes | User who resolved it. |
| ResolvedNote | nvarchar(500) | Yes | How it was resolved. |

- Index: PatientId
- Index: PayLinkId
- Index: SessionId
- Index: Status, StartedAt
- Unique: MerchantReference

**Rules and history.** Each online payment attempt. Id, PayLinkId → Links, PatientId → patients.Patients, Amount, Status (Started/Approved/Declined/Cancelled/Failed), Provider, SessionId, MerchantReference (unique), CardType, Last4, AuthCode, ResponseText, StartedAt, CompletedAt, NeedsAttention, AttentionReason, ResolvedAt/By/Note

## payments.PlanInvoices

An invoice covered by a payment plan.

Patient information: **Yes**. Class `PlanInvoice` in [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PlanId | uniqueidentifier | No link | Link to payments.Plans. |
| InvoiceId | uniqueidentifier | No link | Link to billing.Documents. |

- Index: InvoiceId
- Unique: PlanId, InvoiceId

**Rules and history.** **payments.PlanInvoices** – Invoices on a plan. Id, PlanId → Plans, InvoiceId → billing.Documents (unique per plan)

## payments.Plans

An agreed payment plan (0.32.0): the patient pays a balance off in regular instalments. Progress is measured from payments made on the plan's invoices since the plan started, by any method. Patients on a plan that is up to date get instalment reminders instead of statements and overdue reminders.

Patient information: **Yes**. Class `PaymentPlan` in [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique, PP000001. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Total | decimal(12,2) | No link | Total amount. |
| Instalment | decimal(12,2) | No link | Amount of each payment. |
| Frequency | nvarchar(20) | No link | Weekly/Fortnightly/Monthly. Values: Weekly, Fortnightly, Monthly. |
| FirstDue | date | No link | Date of the first payment. |
| PaidAtStart | decimal(12,2) | No link | What had already been paid on the plan's invoices when the plan began. |
| Status | nvarchar(20) | No link | Active/Completed/Cancelled. Values: Active, Completed, Cancelled. |
| Note | nvarchar(300) | Yes | Free-text note. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |
| EndReason | nvarchar(300) | Yes | Why it ended. |
| LastReminderFor | date | Yes | Due date of the last instalment a reminder was sent for. |

- Index: PatientId
- Unique: Number

**Rules and history.** **payments.Plans** – Payment plans. Id, Number (unique, PP000001), PatientId → patients.Patients, Total, Instalment, Frequency (Weekly/Fortnightly/Monthly), FirstDue, PaidAtStart, Status (Active/Completed/Cancelled), Note, CreatedAt/By, EndedAt/By, EndReason, LastReminderFor

## payments.Refunds

Money given back to the patient's card for an online payment (0.32.0). Taken first from money that was never applied, then off the invoices it paid (newest first) as a negative payment in Billing.

Patient information: **Yes**. Class `Refund` in [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique, RF000001. |
| OnlinePaymentId | uniqueidentifier | No link | Link to payments.Payments. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |
| FromUnapplied | decimal(12,2) | No link | Part of the refund that came from money never applied to an invoice. |
| Reason | nvarchar(300) | No link | Reason given by the user. |
| Status | nvarchar(20) | No link | Done/Failed. Values: Done, Failed. |
| ProviderReference | nvarchar(100) | Yes | Payment company's reference. |
| Error | nvarchar(300) | Yes | Error message, if it failed. |
| AppliedTo | nvarchar(500) | Yes | Which invoices it was taken off, e.g. "INV-000123 $20.00". |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: OnlinePaymentId
- Index: PatientId
- Unique: Number

**Rules and history.** **payments.Refunds** – Card refunds of online payments. Id, Number (unique, RF000001), OnlinePaymentId → Payments, PatientId → patients.Patients, Amount, FromUnapplied, Reason, Status (Done/Failed), ProviderReference, Error, AppliedTo, CreatedAt/By

## payments.Runs

One run that made statements for everyone who owes money.

Patient information: **No link**. Class `StatementRun` in [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StatementDate | date | No link | Date on the statements. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| Count | int | No link | Number of statements. |
| Total | decimal(12,2) | No link | Total amount. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| SentBy | nvarchar(100) | Yes | User who sent it. |

- Index: StatementDate

**Rules and history.** Statement runs. Id, StatementDate, CreatedAt/By, Count, Total, SentAt/By

## payments.Settings

Settings for online payments and statements (one row).

Patient information: **No link**. Class `PaymentSettings` in [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Provider | nvarchar(20) | No link | Off/Simulator/Windcave. Values: Off, Simulator, Windcave. |
| PublicUrl | nvarchar(200) | Yes | The address patients use from the internet, e.g. https://pay.tasmandaysurgery.co.nz (links are {PublicUrl}/pay/{token}). |
| LinkDays | int | No link | Days a payment link works. |
| MinimumPayment | decimal(12,2) | No link | Smallest part-payment a patient may make online (they can always pay the whole balance). |
| WindcaveUrl | nvarchar(200) | No link | Web address of Windcave. |
| WindcaveUser | nvarchar(100) | Yes | Windcave user name. |
| WindcaveKeyProtected | nvarchar(1000) | Yes | Windcave key, encrypted. |
| StatementMinimum | decimal(12,2) | No link | Statements are not made for balances below this. |
| StatementMessage | nvarchar(300) | Yes | Optional line printed on every statement (e.g. payment options or a seasonal message). |
| NextStatementNumber | int | No link | Next statement number. |
| NextRefundNumber | int | No link | Next refund number. |
| NextPlanNumber | int | No link | Next payment plan number. |
| AutoStatementDay | int | No link | Day of the month (1–28) statements are prepared automatically; 0 = only by hand. |
| AutoSendStatements | bit | No link | Automatic runs are also sent (email/SMS); otherwise they wait for Finance to check and send. |
| OverdueFirstDays | int | No link | First overdue reminder this many days after an invoice's due date (0 = off). |
| OverdueSecondDays | int | No link | Second overdue reminder this many days after the due date (0 = off). |
| IncludeShortfalls | bit | No link | Put insurer shortfalls (what the insurer did not pay on an insurer invoice) on statements and overdue reminders. |
| PlanReminderDays | int | No link | Payment plan reminders go this many days before each instalment is due. |
| LastAutomationOn | date | Yes | Date the automatic statements and notices last ran. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** Provider (Off/Simulator/Windcave), public web address, link days, minimum part-payment, Windcave address/user/key (protected), statement minimum and message, next statement number. Id = 1

## payments.Statements

A patient's statement: a snapshot of their self-funded invoices with a balance on the statement date.

Patient information: **Yes**. Class `Statement` in [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RunId | uniqueidentifier | No link | Link to payments.Runs. |
| Number | nvarchar(20) | No link | Unique, ST000001. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| StatementDate | date | No link | Date on the statement. |
| TotalDue | decimal(12,2) | No link | Total owing. |
| Overdue | decimal(12,2) | No link | Part that is overdue. |
| Delivery | nvarchar(20) | No link | Email/Sms/Post. Values: Email, Sms, Post. |
| Status | nvarchar(20) | No link | Prepared/Sent/Printed/NotSent. Values: Prepared, Sent, Printed, NotSent. |
| Snapshot | nvarchar(max) | No link | JSON list of the invoices on the statement (number, dates, total, paid, balance) as they stood on the statement date. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| Note | nvarchar(300) | Yes | Free-text note. |

- Index: PatientId
- Index: RunId
- Unique: Number

**Rules and history.** One patient's statement: invoices owing on the statement date (Snapshot JSON). Id, RunId → Runs, Number (unique, ST000001), PatientId → patients.Patients, StatementDate, TotalDue, Overdue, Delivery (Email/Sms/Post), Status (Prepared/Sent/Printed/NotSent), SentAt, Note
