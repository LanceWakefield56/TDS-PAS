# Schema `accounting`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## accounting.Accounts

One account in the chart of accounts, including the bank accounts.

Patient information: **No link**. Class `Account` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Code | nvarchar(20) | No | Short code that identifies the row to users. |
| Name | nvarchar(500) | No | Name shown on screen. |
| Type | int | No | Kind of account. It can't change once the account has been used. Values: 0 = Bank; 1 = CurrentAsset; 2 = FixedAsset; 3 = CurrentLiability; 4 = LongTermLiability; 5 = Equity; 6 = Income; 7 = CostOfSales; 8 = Expense. |
| DefaultTax | int | No | GST treatment filled in when this account is chosen. Values: 0 = None; 1 = Gst; 2 = ZeroRated. |
| SystemKey | nvarchar(500) | Yes | Set on accounts the app itself posts to; see SystemAccounts. |
| Archived | bit | No | True when no longer used; kept for history and hidden from new work. |

- Unique: Code

## accounting.Audit

The books' own log of who changed what. Inside BrightPAS each change also gets a line in the BrightPAS audit trail.

Patient information: **No link**. Class `AuditEvent` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | bigint | No | Primary key. |
| AtUtc | datetime2 | No | When it happened, in UTC. |
| User | nvarchar(500) | No | User who did it. |
| Action | nvarchar(500) | No | What was done. |
| Detail | nvarchar(1000) | No | More detail. |

- Index: AtUtc

## accounting.BankLines

A line from a bank statement. It becomes part of the books only when matched.

Patient information: **No link**. Class `BankLine` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| BankAccountId | int | No | Link to accounting.Accounts. |
| Date | date | No | The date. |
| Description | nvarchar(500) | No | Longer description shown to users. |
| Reference | nvarchar(500) | Yes | Reference given by the other party. |
| Amount | bigint | No | Whole cents. Positive is money in. |
| Fingerprint | nvarchar(100) | No | Made from the line's own details, so importing the same statement twice adds nothing. |
| Status | int | No | Where the record is in its life; see the values. Values: 0 = New; 1 = Matched; 2 = Ignored. |
| JournalEntryId | int | Yes | The entry it was matched to. → accounting.Entries. |
| CreatedEntry | bit | No | True when matching created the entry, so undoing the match should void it. |

- Index: JournalEntryId
- Unique: BankAccountId, Fingerprint

## accounting.BankRules

Codes bank lines that contain certain words to an account. Rules only suggest; a person accepts.

Patient information: **No link**. Class `BankRule` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Contains | nvarchar(500) | No | Words to look for in the bank description. Numbers and capitals are ignored. |
| AccountId | int | No | Link to accounting.Accounts. |
| Tax | int | No | GST treatment to use. Values: 0 = None; 1 = Gst; 2 = ZeroRated. |

- Index: AccountId

## accounting.Companies

The business the books are for, and its settings. One row; none means the books are not set up yet.

Patient information: **No link**. Class `Company` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Name | nvarchar(500) | No | Name shown on screen. |
| Address | nvarchar(500) | Yes | Postal address. |
| TaxNumber | nvarchar(500) | Yes | GST number printed on invoices. |
| PaymentDetails | nvarchar(500) | Yes | How to pay, printed on invoices: usually the bank account number. |
| Currency | nvarchar(500) | No | Currency code, for example NZD. |
| Culture | nvarchar(500) | No | How dates and numbers are written on PDFs, such as en-NZ. |
| TimeZone | nvarchar(500) | No | Decides what "today" is, such as Pacific/Auckland. |
| GstRegistered | bit | No | False hides GST and leaves it out of the books. |
| GstRate | int | No | GST rate in hundredths of a percent, so 1500 is 15%. |
| GstBasis | int | No | When GST counts for the return. Values: 0 = Invoice; 1 = Payments; 2 = Hybrid. |
| GstPeriodMonths | int | No | Length of a GST period: 1, 2 or 6 months. |
| GstPeriodEndMonth | int | No | A month (1 to 12) in which a GST period ends. |
| YearEndMonth | int | No | Month (1 to 12) the financial year ends in. |
| LockDate | date | Yes | Nothing on or before this date can be added or changed. Set after a year or return is finished. |
| CashBuffer | bigint | No | The bank balance to stay above, in cents. The forecast warns when it may not. |
| NextInvoiceNumber | int | No | The next invoice number to try. |
| NextCreditNumber | int | No | The next credit note number to try. |
| IsDemo | bit | No | True for the made-up demo books, which can be cleared. Real books can't. |

## accounting.Contacts

A customer or supplier, or both.

Patient information: **No link**. Class `Contact` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Name | nvarchar(200) | No | Name shown on screen. |
| Email | nvarchar(500) | Yes | Email address. |
| Phone | nvarchar(500) | Yes | Phone number. |
| Address | nvarchar(500) | Yes | Postal address. |
| TaxNumber | nvarchar(500) | Yes | Their GST number, used to recognise them on receipts. |
| Archived | bit | No | True when no longer used; kept for history and hidden from new work. |

- Index: Name

## accounting.DocumentLines

One line of an invoice, bill or credit.

Patient information: **No link**. Class `DocumentLine` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| DocumentId | int | No | Link to accounting.Documents. |
| Description | nvarchar(500) | No | Longer description shown to users. |
| Quantity | decimal(18,4) | No | How many. |
| UnitPrice | decimal(18,4) | No | Price of one in dollars, with or without GST as the document says. |
| AccountId | int | No | Link to accounting.Accounts. |
| Tax | int | No | GST treatment of this line. Values: 0 = None; 1 = Gst; 2 = ZeroRated. |
| Net | bigint | No | Line amount without GST, in cents. |
| Gst | bigint | No | GST on this line, in cents. |

- Index: AccountId
- Index: DocumentId

## accounting.Documents

An invoice, bill, credit note or supplier credit. Its journal entry is made when it is approved.

Patient information: **No link**. Class `Document` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Type | int | No | Invoice, bill, credit note or supplier credit. Values: 0 = Invoice; 1 = Bill; 2 = CreditNote; 3 = SupplierCredit. |
| Number | nvarchar(100) | No | Reference number shown to users. |
| ContactId | int | No | Link to accounting.Contacts. |
| Date | date | No | The date. |
| DueDate | date | No | Date payment is due. For a credit, the same as its date. |
| Status | int | No | Where the record is in its life; see the values. Values: 0 = Draft; 1 = Approved; 2 = Void. |
| Reference | nvarchar(500) | Yes | Reference given by the other party. |
| Notes | nvarchar(2000) | Yes | Free-text notes. |
| AmountsIncludeGst | bit | No | True when the prices typed on the lines already include GST. |
| Total | bigint | No | Totals are GST-inclusive (Total) and the GST within them (Gst). |
| Gst | bigint | No | GST within the total, in cents. |
| Paid | bigint | No | Paid so far. For a credit: used against invoices or bills, or refunded, so far. |
| CreditForId | int | Yes | The invoice or bill a credit was made for. It is set against that one when approved. Not a foreign key: adding one makes SQLite rebuild the table outside a transaction, and documents are never deleted. |
| EmailedUtc | datetime2 | Yes | When it was last emailed from the app, in UTC. |
| EmailedTo | nvarchar(500) | Yes | The addresses it was last emailed to. |
| JournalEntryId | int | Yes | The entry it made when approved. Empty for a draft. → accounting.Entries. |

- Index: ContactId
- Index: JournalEntryId
- Index: Type, Status, DueDate

## accounting.Entries

One balanced entry in the books. Entries are never changed or deleted, only voided. Its lines always add up to nothing.

Patient information: **No link**. Class `JournalEntry` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Date | date | No | The date. |
| Description | nvarchar(500) | No | Longer description shown to users. |
| Reference | nvarchar(500) | Yes | Reference given by the other party. |
| Source | int | No | Where it came from. Values: 0 = Manual; 1 = Opening; 2 = Document; 3 = Payment; 4 = BankLine; 5 = Expense; 6 = Transfer; 7 = Credit. |
| ContactId | int | Yes | The customer or supplier it was with, if any. → accounting.Contacts. |
| Voided | bit | No | True when undone. Voided entries stay but are left out of every balance and report. |
| CreatedUtc | datetime2 | No | When it was made, in UTC. |
| CreatedBy | nvarchar(500) | Yes | User who made it. |

- Index: ContactId
- Index: Date

## accounting.ForecastItems

Something expected but not yet in the books. With no ScenarioId it is in every forecast; otherwise only in that what-if.

Patient information: **No link**. Class `ForecastItem` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| ScenarioId | int | Yes | Link to accounting.Scenarios. |
| Name | nvarchar(500) | No | Name shown on screen. |
| Kind | int | No | Which kind it is; see the values. Values: 0 = Cash; 1 = SalesChangePercent; 2 = CostChangePercent; 3 = CustomersPayLaterDays. |
| Amount | bigint | No | Cents (money in positive, out negative), whole percent, or days, depending on Kind. |
| Low | bigint | Yes | Worst likely amount, in the same unit as Amount. Empty when the amount is certain. |
| High | bigint | Yes | Best likely amount, in the same unit as Amount. |
| StartDate | date | No | First, or only, date it is expected. |
| EndDate | date | Yes | Last date it repeats. Empty means it carries on. |
| Frequency | int | No | How often. Values: 0 = Once; 1 = Weekly; 2 = Fortnightly; 3 = Monthly; 4 = TwoMonthly; 5 = Quarterly; 6 = Yearly. |
| Likelihood | int | No | Chance it happens at all, 0 to 100. |
| MaxDelayDays | int | No | It could start up to this many days late. |
| Event | nvarchar(500) | Yes | Items sharing an event happen, or don't, together (a job's costs and its payment, say). |
| IncludesGst | bit | No | True when the amount includes GST, so the GST payment to come is adjusted too. |
| MatchText | nvarchar(500) | Yes | Past bank transactions containing this text are the same thing, so the trend must not count them again. |
| Enabled | bit | No | False leaves it out of the forecast without deleting it. |

- Index: ScenarioId

## accounting.Lines

One side of an entry: an amount in one account.

Patient information: **No link**. Class `JournalLine` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| JournalEntryId | int | No | Link to accounting.Entries. |
| AccountId | int | No | Link to accounting.Accounts. |
| Amount | bigint | No | Whole cents. Positive is a debit, negative a credit. |
| Memo | nvarchar(500) | Yes | Note on this line. |
| Tax | int | No | GST treatment of this line; the GST itself is posted as its own line. Values: 0 = None; 1 = Gst; 2 = ZeroRated. |
| TaxAmount | bigint | No | GST belonging to this line, same sign as Amount. |

- Index: AccountId
- Index: JournalEntryId

## accounting.Mail

The mail server invoices are sent through. One row at most.

Patient information: **No link**. Class `MailSettings` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Host | nvarchar(500) | No | Name of the mail server. |
| Port | int | No | Port of the mail server, usually 587 or 465. |
| Security | int | No | How the connection is protected. Values: 0 = StartTls; 1 = Tls; 2 = None. |
| UserName | nvarchar(500) | Yes | Sign-in name of the staff member. |
| Password | nvarchar(4000) | Yes | Encrypted with the web application's own keys, which are not in the database. |
| FromAddress | nvarchar(500) | No | Address the emails come from. |
| CopyToSelf | bit | No | True to send a hidden copy of each email to the from address. |

## accounting.Payments

Money paid or refunded on a document. A credit set against an invoice is two of these sharing one entry, with the control account in place of the bank.

Patient information: **No link**. Class `Payment` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| DocumentId | int | No | Link to accounting.Documents. |
| Date | date | No | The date. |
| BankAccountId | int | No | Link to accounting.Accounts. |
| Amount | bigint | No | Whole cents. On a credit: the part used or refunded. |
| JournalEntryId | int | No | Link to accounting.Entries. |

- Index: BankAccountId
- Index: DocumentId
- Index: JournalEntryId

## accounting.ReceiptFiles

The picture or PDF of one receipt.

Patient information: **No link**. Class `ReceiptFile` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| ReceiptId | int | No | Link to accounting.Receipts. |
| Data | varbinary(max) | No | The file itself. Not encrypted by the app; the database's own encryption covers it. |

- Unique: ReceiptId

## accounting.Receipts

A photo or PDF of a receipt or bill. The picture itself is in ReceiptFiles so lists stay quick.

Patient information: **No link**. Class `Receipt` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| FileName | nvarchar(500) | No | Name of the file as it was given. |
| ContentType | nvarchar(500) | No | File type, for example application/pdf. |
| UploadedUtc | datetime2 | No | When it was added, in UTC. |
| Status | int | No | Where the record is in its life; see the values. Values: 0 = Inbox; 1 = Filed. |
| OcrText | nvarchar(max) | Yes | The words read from the picture. Empty until it has been read. |
| DocumentId | int | Yes | Link to accounting.Documents. |
| JournalEntryId | int | Yes | Link to accounting.Entries. |

- Index: DocumentId
- Index: JournalEntryId

## accounting.Scenarios

A what-if: a named set of forecast items that can be switched on beside the usual forecast.

Patient information: **No link**. Class `Scenario` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Name | nvarchar(500) | No | Name shown on screen. |
| Notes | nvarchar(500) | Yes | Free-text notes. |

## accounting.Users

A user of the standalone app. Always empty inside BrightPAS, which looks after its own users.

Patient information: **No link**. Class `AppUser` in [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| UserName | nvarchar(100) | No | Sign-in name of the staff member. |
| PasswordHash | nvarchar(500) | No | The password as a one-way hash. |
| Role | int | No | Role of the person. Values: 0 = Viewer; 1 = Editor; 2 = Owner. |
| Disabled | bit | No | True when they can no longer sign in. |
| Stamp | nvarchar(500) | No | Changes on password or role change, which signs out existing sessions. |
| FailedSignIns | int | No | Wrong passwords since the last success. Five locks the account for 15 minutes. |
| LockedUntilUtc | datetime2 | Yes | Locked until this time, in UTC. |

- Unique: UserName
