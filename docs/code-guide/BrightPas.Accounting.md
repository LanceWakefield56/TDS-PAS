# BrightPas.Accounting

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)



## [Assets.cs](../../src/Modules/BrightPas.Accounting/Assets.cs)

| Name | Kind | Note |
|---|---|---|
| AssetInput | record | An asset as typed. Cost, Residual and OpeningDepreciation are cents, Cost without the GST claimed. The last two are for something already part-way through its life. |
| AssetView | record | An asset in the register. Cents. YearDepreciation is so far this financial year. |
| AssetCheck | record | An asset account whose register doesn't add up to the books. Cents. |
| Assets | class | The asset register, monthly depreciation, and taking assets off the books. This is book depreciation; the tax return may use other rates. |

## [BankFile.cs](../../src/Modules/BrightPas.Accounting/BankFile.cs)

| Name | Kind | Note |
|---|---|---|
| BankNumbers | class | New Zealand bank account numbers: bank, branch, account and suffix. Kept as 16 digits (2-4-7-3). |
| BankFile | class | Lays out a payment run the way a bank wants it. Each layout follows the bank's own published guide, named beside it. |

## [Banking.cs](../../src/Modules/BrightPas.Accounting/Banking.cs)

| Name | Kind | Note |
|---|---|---|
| ImportResult | record | What a statement import did: lines added, lines already there and left out, and rows that could not be read. |
| Suggestion | record | What the app thinks a bank line is. Kind is document, entry, transfer or account; Id is the matching row. Only Strong ones are accepted in bulk. |
| BankLineView | record | A bank line as the Bank screen shows it, with what it was matched to or what is suggested. |
| CodeInput | record | Codes a bank line straight to an account. Remember also saves a rule for next time. |
| Banking | class | Bank statements: importing them, suggesting matches, and matching, coding or undoing each line. |

## [BooksContext.cs](../../src/Modules/BrightPas.Accounting/BooksContext.cs)

| Name | Kind | Note |
|---|---|---|
| BooksContext | class | What every service needs: the database, the company settings, today's date there, and who is acting. |

## [BooksDb.cs](../../src/Modules/BrightPas.Accounting/BooksDb.cs)

| Name | Kind | Note |
|---|---|---|
| BooksDb | class | Every table of the books. One model for both databases; the two classes below only choose the provider and schema. |
| SqliteBooksDb | class | The books in a SQLite file, for the standalone app. |
| SqlServerBooksDb | class | The books in SQL Server, either their own database or inside another application such as BrightPAS. |
| SqliteFactory | class | Lets the dotnet ef tool make SQLite migrations. |
| SqlServerFactory | class | Lets the dotnet ef tool make SQL Server migrations. Each model change needs a migration for both. |

## [Budgets.cs](../../src/Modules/BrightPas.Accounting/Budgets.cs)

| Name | Kind | Note |
|---|---|---|
| BudgetRow | record | Twelve months of budget for one account, in cents, positive for both income and spending. |
| BudgetInput | record | A year of budgets. YearStart is the first day of the financial year. Accounts left out are not changed. |
| Budgets | class | What is planned for each income and spending account, month by month, and how it is going. |

## [Contacts.cs](../../src/Modules/BrightPas.Accounting/Contacts.cs)

| Name | Kind | Note |
|---|---|---|
| ContactInput | record | Body for adding or changing a customer or supplier. BankNumber is as typed, with or without dashes. |
| Contacts | class | Customers and suppliers. |

## [Csv.cs](../../src/Modules/BrightPas.Accounting/Csv.cs)

| Name | Kind | Note |
|---|---|---|
| Csv | class | Reads and writes CSV, including quoted fields. Text that a spreadsheet would run as a formula is made harmless when written. |

## [DailyWork.cs](../../src/Modules/BrightPas.Accounting/DailyWork.cs)

| Name | Kind | Note |
|---|---|---|
| DailyWork | class | What the books do by themselves: post from the host application, make repeating invoices and bills, and send reminders. Safe to run as often as you like. |
| BooksWorker | class | Runs DailyWork soon after starting and every ten minutes. Only in the standalone app; BrightPAS has its own timer. |

## [DataImport.cs](../../src/Modules/BrightPas.Accounting/DataImport.cs)

| Name | Kind | Note |
|---|---|---|
| DataImportResult | record | What an import did: rows added, rows skipped, and what was wrong with them. |
| DataImport | class | Imports contacts, accounts, invoices and bills from CSV. Column names follow the Xero and MYOB exports, with loose matching. |
| DataImport.Table | class | A CSV file with its headings, so a value can be found by any of several heading names. |

## [DocumentPdf.cs](../../src/Modules/BrightPas.Accounting/DocumentPdf.cs)

| Name | Kind | Note |
|---|---|---|
| DocumentPdf | class | The printable invoice or credit note, laid out like the one on screen, and the page set-up shared by statements and purchase orders. |
| DocumentPdf.Fonts | class | The font travels with the app: a server may have none, and it has to include macrons for Māori names. |

## [Documents.cs](../../src/Modules/BrightPas.Accounting/Documents.cs)

| Name | Kind | Note |
|---|---|---|
| DocumentLineInput | record | One line typed on an invoice, bill or credit. UnitPrice is in dollars. OrderLineId is the purchase order line it bills. |
| DocumentInput | record | An invoice, bill or credit as typed. ContactName makes a new contact when ContactId is empty; Gst (cents) overrides the worked-out GST on a bill. |
| ApplyInput | record | Sets a credit against an invoice or bill. Amount is in cents. |
| PaymentInput | record | Money received or paid on a document. Amount is in cents. |
| Documents | class | Invoices and credit notes (sales), bills and supplier credits (purchases). |

## [Endpoints.cs](../../src/Modules/BrightPas.Accounting/Endpoints.cs)

| Name | Kind | Note |
|---|---|---|
| SignInInput | record | Body for signing in and for making the first owner. |
| UserInput | record | Body for adding or changing a user of the standalone app. |
| AccountInput | record | Body for adding or changing an account. The opening balance (cents) is used only for a new bank account or its own address. |
| CompanyInput | record | Body for the settings page. GstRate is in hundredths of a percent and CashBuffer in cents. |
| StatementInput | record | A bank statement file as text. Preview only reads it; Map says which column is which when the app could not tell. |
| TextInput | record | Plain text sent up: a CSV file to import, or the words read from a receipt. Approve applies to imported invoices and bills. |
| MatchInput | record | What a bank line is matched to. Kind is document, entry or transfer. |
| RuleInput | record | A bank rule: which words, and the account and GST to use. |
| ScenarioInput | record | Body for adding or renaming a what-if. |
| Endpoints | class | Every API address, with who may use it. No accounting rules here: they are in the services. |

## [FileExport.cs](../../src/Modules/BrightPas.Accounting/FileExport.cs)

| Name | Kind | Note |
|---|---|---|
| DownloadFile | record | A file about to be downloaded. |
| ExportRules | record | What the host application says about downloads: whether a password is required, and how long it has to be. |
| ExportInput | record | Body of a request for a file. An empty password means no protection, where that is allowed. |
| ExportTextInput | record | A CSV made on screen, sent back to be protected. |
| FileExport | class | Protects downloads with a password: a PDF stays a PDF that asks for it, and anything else goes in an encrypted zip. Both use AES-256. |

## [ForecastEngine.cs](../../src/Modules/BrightPas.Accounting/ForecastEngine.cs)

| Name | Kind | Note |
|---|---|---|
| OpenDoc | record | An unpaid invoice or bill in the forecast. Expected is when it will probably be paid, going by how that contact usually pays. Amounts are cents. |
| GstDue | record | A GST payment to come. Known is the part already in the books, in cents. |
| ForecastInput | record | Everything the engine needs, so it never reads the database and can be tested alone. Money is in cents. |
| ForecastDay | record | The bank balance expected on one day, with the low and high end of the likely range, in cents. |
| ForecastMonth | record | What makes up one month of the forecast, in cents. |
| ForecastResult | record | The whole forecast. SafeToSpend is what could be spent today and still very likely stay above the cash buffer. |
| ItemImpact | record | How much one uncertain item matters: the closing and lowest balance if it does and does not happen, in cents. |
| ForecastEngine | class | Plays the coming months out many times. Each run draws its own late payers, good and bad months, and whether each uncertain item happens. The spread of the runs is the forecast range. The same draws are reused for every scenario, so differences come from the scenario and not from chance. |
| ForecastEngine.Dice | struct | A small random number generator. Its own, so the same books give the same forecast every time. |

## [Forecasting.cs](../../src/Modules/BrightPas.Accounting/Forecasting.cs)

| Name | Kind | Note |
|---|---|---|
| RecurringSuggestion | record | A regular payment found in the bank history, offered as a forecast item. |
| MethodNote | record | How the trend was worked out and how well that method did on past months, for the explanation on screen. |
| HistoryMonth | record | Money in, out and the closing balance of a past month, in cents. |
| ForecastView | record | What the Forecast screen gets: the forecast, the chosen what-if beside it, and the notes to show. |
| Forecasting | class | Gathers what the books know and hands it to ForecastEngine. |
| Forecasting.Movement | record | One bank movement from the books. Usual is false for one-off things that should not teach the trend. |

## [Gst.cs](../../src/Modules/BrightPas.Accounting/Gst.cs)

| Name | Kind | Note |
|---|---|---|
| GstPeriod | record | A GST return period and the date it is due. |
| GstLine | record | One sale or purchase counted in a return. Amounts are cents; credits are negative. |
| GstReturn | record | Box names follow Inland Revenue's GST101A return. |
| Gst | class | Works out New Zealand GST returns from the books, on the invoice, payments or hybrid basis. |

## [HostFeed.cs](../../src/Modules/BrightPas.Accounting/HostFeed.cs)

| Name | Kind | Note |
|---|---|---|
| FeedMoney | enum | How money came in, or went back, in the host application: straight to the bank, into takings that are banked later, or a credit note. |
| FeedLine | record | One line of a host invoice. UnitPrice is in dollars without GST. The description must not identify a patient. |
| FeedInvoice | record | An issued invoice in the host application. Total is in cents with GST. Grouped payers, such as all self-funded patients, share one contact that is never sent reminders from here. |
| FeedPayment | record | A payment on a host invoice, in cents. A minus amount is a refund. CreditNumber is set when Kind is Credit. |
| FeedRecords | record | Everything the host has since the start date: invoices, and the payments on them in the order they were recorded. |
| IHostFeed | interface | Supplied by a host application that makes its own invoices, such as BrightPAS. The books read from it and never write to it. |
| FeedInput | record | The posting settings as chosen on screen. With no takings account, one is made. |
| FeedProblem | record | Something that couldn't be posted, or was taken out here by hand. |
| FeedStatus | record | What the settings screen shows. Available is false in the standalone app, which has nothing to read from. |
| HostFeeds | class | Posts the host application's invoices, payments, refunds, credit notes and voids to the books, each exactly once. |

## [Hosting.cs](../../src/Modules/BrightPas.Accounting/Hosting.cs)

| Name | Kind | Note |
|---|---|---|
| DatabaseKind | enum | Where the books are kept. |
| SignInMode | enum | Who decides who gets in. |
| AccountingOptions | class | Everything a host chooses when it adds the books. The standalone app fills this from appsettings.json; BrightPAS from its module class. |
| Access | enum | Who may use an address: anyone, or people who may view, edit or manage the books, or approve what others send. |
| AccountingHosting | class | The way in for any host: add the services, bring the tables up to date, and map the screens and API. |

## [Ledger.cs](../../src/Modules/BrightPas.Accounting/Ledger.cs)

| Name | Kind | Note |
|---|---|---|
| LineInput | record | One line of a manual journal, in cents. Positive is a debit. |
| JournalInput | record | A manual journal. Its lines must add up to nothing. |
| MoneyInput | record | Money spent or received without an invoice or bill. Amount is in cents, positive for money in. |
| TransferInput | record | Money moved between two bank accounts, in cents. |
| Ledger | class | The double-entry core. Everything that touches the books posts through PostAsync. |

## [Mailer.cs](../../src/Modules/BrightPas.Accounting/Mailer.cs)

| Name | Kind | Note |
|---|---|---|
| EmailInput | record | An email to send with an invoice or credit note, as changed by the user. Password is only for saving it as a file. |
| EmailDraft | record | The suggested email. Ready is false until a mail server is set up. |
| MailInput | record | Mail server settings as typed. An empty password keeps the saved one, unless the server changed. |
| MailView | record | Mail server settings for the screen. The password is never sent back, only whether there is one. |
| Mailer | class | Sends invoices and credit notes as a PDF through the business's own mail server. |

## [Model.cs](../../src/Modules/BrightPas.Accounting/Model.cs)

| Name | Kind | Note |
|---|---|---|
| AccountType | enum | What kind of account it is, which decides the report it is in and its place there. |
| TaxCode | enum | GST treatment: none (outside GST), GST at the company's rate, or zero-rated. |
| DocType | enum | Invoice and CreditNote are sales; Bill and SupplierCredit are purchases. |
| DocStatus | enum | Only Approved documents are in the books. A Void one is kept but no longer counts. |
| EntrySource | enum | What made the entry. Entries made by documents, payments and bank lines are undone there, not on their own. |
| BankLineStatus | enum | New lines wait to be matched. Ignored ones are left out of the books on purpose. |
| ReceiptStatus | enum | Inbox until it is filed with a bill or a payment. |
| Frequency | enum | How often a forecast item happens. |
| ForecastKind | enum | Cash is money on a date. The others change usual sales, usual costs, or how late customers pay. |
| GstBasis | enum | When GST counts: on the invoice, when money moves, or sales by invoice and purchases by payment. |
| UserRole | enum | What a user of the standalone app may do. An Approver can do what an Editor can, and approve bills others have sent. Not used inside BrightPAS, which has its own permissions. |
| MailSecurity | enum | How the connection to the mail server is protected. |
| RepeatAction | enum | What a repeating invoice or bill does by itself when its day comes. |
| DueRule | enum | How the due date of a repeating invoice or bill is worked out: days after its date, or a day in the month after. |
| PaymentFileFormat | enum | The bank a payment file is laid out for. List is a plain spreadsheet for banks that publish no layout. |
| DepreciationMethod | enum | How an asset loses value: a share of what is left, the same amount each year, or not at all. |
| OrderStatus | enum | Where a purchase order is up to. Submitted ones wait for someone else to approve them. |
| SourceKind | enum | What a host record is: an invoice, or a payment, refund or credit on one. |
| DocTypes | class | Questions about a kind of document, and its name on screen. |
| Account | class | One account in the chart of accounts, including the bank accounts. |
| SystemAccounts | class | Keys of the accounts the app posts to by itself. They can be renamed but not removed. |
| Contact | class | A customer or supplier, or both. |
| JournalEntry | class | One balanced entry in the books. Entries are never changed or deleted, only voided. Its lines always add up to nothing. |
| JournalLine | class | One side of an entry: an amount in one account. |
| Document | class | An invoice, bill, credit note or supplier credit. Its journal entry is made when it is approved. |
| DocumentLine | class | One line of an invoice, bill or credit. |
| Payment | class | Money paid or refunded on a document. A credit set against an invoice is two of these sharing one entry, with the control account in place of the bank. |
| BankLine | class | A line from a bank statement. It becomes part of the books only when matched. |
| BankRule | class | Codes bank lines that contain certain words to an account. Rules only suggest; a person accepts. |
| Receipt | class | A photo or PDF of a receipt or bill. The picture itself is in ReceiptFiles so lists stay quick. |
| ReceiptFile | class | The picture or PDF of one receipt. |
| ForecastItem | class | Something expected but not yet in the books. With no ScenarioId it is in every forecast; otherwise only in that what-if. |
| Scenario | class | A what-if: a named set of forecast items that can be switched on beside the usual forecast. |
| Company | class | The business the books are for, and its settings. One row; none means the books are not set up yet. |
| MailSettings | class | The mail server invoices are sent through. One row at most. |
| AppUser | class | A user of the standalone app. Always empty inside BrightPAS, which looks after its own users. |
| AuditEvent | class | The books' own log of who changed what. Inside BrightPAS each change also gets a line in the BrightPAS audit trail. |
| Department | class | A department, theatre or ward that income and spending can be reported by. |
| Budget | class | What is planned for one account in one month. |
| RepeatingDocument | class | An invoice or bill that is made again and again by itself. |
| RepeatingLine | class | One line of a repeating invoice or bill. |
| ReminderSettings | class | When overdue reminders go out. One row at most. |
| ReminderSent | class | A reminder sent about one invoice, so each one is only sent once. |
| PaymentRun | class | Several bills paid together with one file for the bank. It makes one entry in the books; voiding that entry undoes the run. |
| PaymentRunItem | class | One bill in a payment run, with the bank details used, so the same file can be made again. |
| FixedAsset | class | Something the business owns for years, such as an endoscope or a theatre table, and how it loses value. |
| AssetDepreciation | class | One month of depreciation on one asset. All the assets in a month share an entry. |
| PurchaseOrder | class | An order sent to a supplier. It is not in the books until it is billed. |
| PurchaseOrderLine | class | One line of a purchase order. How much has been billed is counted from the bills, not kept here. |
| FeedSettings | class | How invoices and payments from the host application (BrightPAS) are posted. One row at most; none means it has never been turned on. |
| SourceLink | class | Remembers which host invoice or payment became which one here, so nothing is ever posted twice. It holds no names. |

## [Money.cs](../../src/Modules/BrightPas.Accounting/Money.cs)

| Name | Kind | Note |
|---|---|---|
| UserError | class | A mistake the user can fix. The message is shown to them as it is. |
| Money | class | Money sums. Everything is whole cents, rounded half away from zero as Inland Revenue does. |
| TextMatch | class | Compares bank descriptions by their words, ignoring numbers and punctuation. |

## [PaymentRuns.cs](../../src/Modules/BrightPas.Accounting/PaymentRuns.cs)

| Name | Kind | Note |
|---|---|---|
| RunBill | record | One bill to pay and how much of it, in cents. |
| PaymentRunInput | record | Bills to pay together from one bank account on one day. |
| PayableBill | record | A bill that could be paid now. BankChanged is true when the supplier's bank account changed in the last 30 days; Credit is what they owe back, in cents. |
| PaymentRunView | record | A past run. Undone is true once its entry has been voided. |
| PaymentRuns | class | Pays many bills at once, with a file to load at the bank. |

## [PlanningEndpoints.cs](../../src/Modules/BrightPas.Accounting/PlanningEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| DepartmentInput | record | Body for adding or renaming a department. |
| ReasonInput | record | Why a bill or order is being sent back. |
| SignOffInput | record | The bill as the approver saw it, in cents, so a change made meanwhile is noticed. |
| ContactsInput | record | The contacts to send to. |
| DateInput | record | The month to depreciate up to, or the day an asset went. |
| PlanningEndpoints | class | API addresses for approvals, departments, repeating documents, statements, payment runs, budgets, assets, purchase orders, automatic posting and protected downloads. |

## [Purchasing.cs](../../src/Modules/BrightPas.Accounting/Purchasing.cs)

| Name | Kind | Note |
|---|---|---|
| OrderInput | record | A purchase order as typed. Lines are as on a bill. |
| OrderBillInput | record | The supplier's bill for an order: its number and dates. |
| OrderLineView | record | An order line with how much of it has been billed so far. |
| OrderBill | record | A bill made from an order. |
| OrderView | record | One order in full. Totals are cents. |
| OrderRow | record | One order in the list. |
| Purchasing | class | Orders to suppliers: approving, sending, and turning them into bills as things arrive. |

## [ReceiptParser.cs](../../src/Modules/BrightPas.Accounting/ReceiptParser.cs)

| Name | Kind | Note |
|---|---|---|
| ReceiptFields | record | What was read from a receipt. Check lists the fields the user should look at. Money is in cents. |
| KnownSupplier | record | A contact to look for in the text of a receipt. |
| ReceiptParser | class | Picks the useful facts out of text read from a receipt or bill. It says what it is unsure of rather than guessing quietly. |

## [Repeating.cs](../../src/Modules/BrightPas.Accounting/Repeating.cs)

| Name | Kind | Note |
|---|---|---|
| RepeatingInput | record | A repeating invoice or bill as typed. In a line's description, {month} becomes the month it is for, such as June 2026. |
| Repeating | class | Invoices and bills that make themselves on their day, such as rent. |

## [Reports.cs](../../src/Modules/BrightPas.Accounting/Reports.cs)

| Name | Kind | Note |
|---|---|---|
| ReportRow | record | One row of a report, with a value (cents) for each column. AccountId lets the user open the transactions behind it. |
| ReportSection | record | A titled group of rows, such as Income. |
| Report | record | A report ready to show, print or save as CSV. |
| LedgerRow | record | One transaction in an account, with the balance after it. Cents, debits positive. |
| AgedRow | record | What one contact owes, or is owed, by how late it is. Cents. |
| Reports | class | Profit and loss, balance sheet, trial balance, account transactions and aged balances. They only read the books. |

## [Setup.cs](../../src/Modules/BrightPas.Accounting/Setup.cs)

| Name | Kind | Note |
|---|---|---|
| SetupInput | record | The answers to the first-time questions. Demo makes two years of made-up books instead. |
| Setup | class | Starts new books: company, standard New Zealand chart of accounts, opening balances and the demo. |

## [StatementParser.cs](../../src/Modules/BrightPas.Accounting/StatementParser.cs)

| Name | Kind | Note |
|---|---|---|
| ColumnMap | record | Which column of a CSV statement holds what, counted from 0; -1 when there is none. |
| StatementLine | record | One transaction read from a statement. Amount is in cents, positive for money in. BankId is the bank's own reference, when it gives one. |
| StatementFile | record | A statement after reading: the lines, and for CSV the columns and a sample so the user can correct the guess. |
| StatementParser | class | Reads bank statement downloads: CSV from any bank, OFX/QFX and QIF. |

## [Statements.cs](../../src/Modules/BrightPas.Accounting/Statements.cs)

| Name | Kind | Note |
|---|---|---|
| StatementRow | record | One open invoice, or unused credit, on a statement. Cents; credits are negative. |
| StatementView | record | What a customer owes today. Ages are not due yet, 1 to 30 days late, 31 to 60, 61 to 90, and older. |
| SendResult | record | What a bulk send did, with a reason for each one that didn't go. |
| OverdueContact | record | A customer with overdue invoices. Stage is the reminder that would go next, or 0 when none is due; Why says why not. |
| ReminderInput | record | When reminders go, as typed. Days late for each stage; Minimum is in cents. |
| Statements | class | Customer statements, and reminders about overdue invoices. |
| Statements.Late | record | One overdue invoice and the reminder it is due next. Stage is 0 when none is due today. |

## [Trend.cs](../../src/Modules/BrightPas.Accounting/Trend.cs)

| Name | Kind | Note |
|---|---|---|
| TrendResult | record | The forecast of a monthly series, the method used, its past misses, and how it compared with a simple average. |
| Trend | class | Forecasts a monthly series. Several methods are each made to "predict" past months they have not seen; the one that would have been closest wins, and its real misses become the uncertainty range. |

## [Users.cs](../../src/Modules/BrightPas.Accounting/Users.cs)

| Name | Kind | Note |
|---|---|---|
| UserView | record | A user of the standalone app, without the password. |
| Users | class | The app's own sign-in, used when it is hosted for more than one person and no other application looks after users. |

## Tables

- [accounting.Accounts](../data-dictionary/accounting.md#accountingaccounts)
- [accounting.Assets](../data-dictionary/accounting.md#accountingassets)
- [accounting.Audit](../data-dictionary/accounting.md#accountingaudit)
- [accounting.BankLines](../data-dictionary/accounting.md#accountingbanklines)
- [accounting.BankRules](../data-dictionary/accounting.md#accountingbankrules)
- [accounting.Budgets](../data-dictionary/accounting.md#accountingbudgets)
- [accounting.Companies](../data-dictionary/accounting.md#accountingcompanies)
- [accounting.Contacts](../data-dictionary/accounting.md#accountingcontacts)
- [accounting.Departments](../data-dictionary/accounting.md#accountingdepartments)
- [accounting.Depreciation](../data-dictionary/accounting.md#accountingdepreciation)
- [accounting.DocumentLines](../data-dictionary/accounting.md#accountingdocumentlines)
- [accounting.Documents](../data-dictionary/accounting.md#accountingdocuments)
- [accounting.Entries](../data-dictionary/accounting.md#accountingentries)
- [accounting.FeedSettings](../data-dictionary/accounting.md#accountingfeedsettings)
- [accounting.ForecastItems](../data-dictionary/accounting.md#accountingforecastitems)
- [accounting.Lines](../data-dictionary/accounting.md#accountinglines)
- [accounting.Mail](../data-dictionary/accounting.md#accountingmail)
- [accounting.OrderLines](../data-dictionary/accounting.md#accountingorderlines)
- [accounting.Orders](../data-dictionary/accounting.md#accountingorders)
- [accounting.PaymentRunItems](../data-dictionary/accounting.md#accountingpaymentrunitems)
- [accounting.PaymentRuns](../data-dictionary/accounting.md#accountingpaymentruns)
- [accounting.Payments](../data-dictionary/accounting.md#accountingpayments)
- [accounting.ReceiptFiles](../data-dictionary/accounting.md#accountingreceiptfiles)
- [accounting.Receipts](../data-dictionary/accounting.md#accountingreceipts)
- [accounting.ReminderSettings](../data-dictionary/accounting.md#accountingremindersettings)
- [accounting.RemindersSent](../data-dictionary/accounting.md#accountingreminderssent)
- [accounting.Repeating](../data-dictionary/accounting.md#accountingrepeating)
- [accounting.RepeatingLines](../data-dictionary/accounting.md#accountingrepeatinglines)
- [accounting.Scenarios](../data-dictionary/accounting.md#accountingscenarios)
- [accounting.SourceLinks](../data-dictionary/accounting.md#accountingsourcelinks)
- [accounting.Users](../data-dictionary/accounting.md#accountingusers)
