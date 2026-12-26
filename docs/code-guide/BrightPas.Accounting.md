# BrightPas.Accounting

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)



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

## [Csv.cs](../../src/Modules/BrightPas.Accounting/Csv.cs)

| Name | Kind | Note |
|---|---|---|
| Csv | class | Reads and writes CSV, including quoted fields. Text that a spreadsheet would run as a formula is made harmless when written. |

## [DataImport.cs](../../src/Modules/BrightPas.Accounting/DataImport.cs)

| Name | Kind | Note |
|---|---|---|
| DataImportResult | record | What an import did: rows added, rows skipped, and what was wrong with them. |
| DataImport | class | Imports contacts, accounts, invoices and bills from CSV. Column names follow the Xero and MYOB exports, with loose matching. |
| DataImport.Table | class | A CSV file with its headings, so a value can be found by any of several heading names. |

## [DocumentPdf.cs](../../src/Modules/BrightPas.Accounting/DocumentPdf.cs)

| Name | Kind | Note |
|---|---|---|
| DocumentPdf | class | The printable invoice or credit note, laid out like the one on screen. |
| DocumentPdf.Fonts | class | The font travels with the app: a server may have none, and it has to include macrons for Māori names. |

## [Documents.cs](../../src/Modules/BrightPas.Accounting/Documents.cs)

| Name | Kind | Note |
|---|---|---|
| DocumentLineInput | record | One line typed on an invoice, bill or credit. UnitPrice is in dollars. |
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
| ContactInput | record | Body for adding or changing a customer or supplier. |
| CompanyInput | record | Body for the settings page. GstRate is in hundredths of a percent and CashBuffer in cents. |
| StatementInput | record | A bank statement file as text. Preview only reads it; Map says which column is which when the app could not tell. |
| TextInput | record | Plain text sent up: a CSV file to import, or the words read from a receipt. Approve applies to imported invoices and bills. |
| MatchInput | record | What a bank line is matched to. Kind is document, entry or transfer. |
| RuleInput | record | A bank rule: which words, and the account and GST to use. |
| ScenarioInput | record | Body for adding or renaming a what-if. |
| Endpoints | class | Every API address, with who may use it. No accounting rules here: they are in the services. |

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

## [Hosting.cs](../../src/Modules/BrightPas.Accounting/Hosting.cs)

| Name | Kind | Note |
|---|---|---|
| DatabaseKind | enum | Where the books are kept. |
| SignInMode | enum | Who decides who gets in. |
| AccountingOptions | class | Everything a host chooses when it adds the books. The standalone app fills this from appsettings.json; BrightPAS from its module class. |
| Access | enum | Who may use an address: anyone, or people who may view, edit or manage the books. |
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
| EmailInput | record | An email to send with an invoice or credit note, as changed by the user. |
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
| UserRole | enum | What a user of the standalone app may do. Not used inside BrightPAS, which has its own permissions. |
| MailSecurity | enum | How the connection to the mail server is protected. |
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

## [Money.cs](../../src/Modules/BrightPas.Accounting/Money.cs)

| Name | Kind | Note |
|---|---|---|
| UserError | class | A mistake the user can fix. The message is shown to them as it is. |
| Money | class | Money sums. Everything is whole cents, rounded half away from zero as Inland Revenue does. |
| TextMatch | class | Compares bank descriptions by their words, ignoring numbers and punctuation. |

## [ReceiptParser.cs](../../src/Modules/BrightPas.Accounting/ReceiptParser.cs)

| Name | Kind | Note |
|---|---|---|
| ReceiptFields | record | What was read from a receipt. Check lists the fields the user should look at. Money is in cents. |
| KnownSupplier | record | A contact to look for in the text of a receipt. |
| ReceiptParser | class | Picks the useful facts out of text read from a receipt or bill. It says what it is unsure of rather than guessing quietly. |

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
- [accounting.Audit](../data-dictionary/accounting.md#accountingaudit)
- [accounting.BankLines](../data-dictionary/accounting.md#accountingbanklines)
- [accounting.BankRules](../data-dictionary/accounting.md#accountingbankrules)
- [accounting.Companies](../data-dictionary/accounting.md#accountingcompanies)
- [accounting.Contacts](../data-dictionary/accounting.md#accountingcontacts)
- [accounting.DocumentLines](../data-dictionary/accounting.md#accountingdocumentlines)
- [accounting.Documents](../data-dictionary/accounting.md#accountingdocuments)
- [accounting.Entries](../data-dictionary/accounting.md#accountingentries)
- [accounting.ForecastItems](../data-dictionary/accounting.md#accountingforecastitems)
- [accounting.Lines](../data-dictionary/accounting.md#accountinglines)
- [accounting.Mail](../data-dictionary/accounting.md#accountingmail)
- [accounting.Payments](../data-dictionary/accounting.md#accountingpayments)
- [accounting.ReceiptFiles](../data-dictionary/accounting.md#accountingreceiptfiles)
- [accounting.Receipts](../data-dictionary/accounting.md#accountingreceipts)
- [accounting.Scenarios](../data-dictionary/accounting.md#accountingscenarios)
- [accounting.Users](../data-dictionary/accounting.md#accountingusers)
