using System.Text.Json.Serialization;

namespace BrightPas.Accounting;

// All money is held as whole cents (long). Positive journal amounts are debits, negative are credits.

/// <summary>What kind of account it is, which decides the report it is in and its place there.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AccountType>))]
public enum AccountType { Bank, CurrentAsset, FixedAsset, CurrentLiability, LongTermLiability, Equity, Income, CostOfSales, Expense }
/// <summary>GST treatment: none (outside GST), GST at the company's rate, or zero-rated.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TaxCode>))]
public enum TaxCode { None, Gst, ZeroRated }
/// <summary>Invoice and CreditNote are sales; Bill and SupplierCredit are purchases.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocType>))]
public enum DocType { Invoice, Bill, CreditNote, SupplierCredit }
/// <summary>Only Approved documents are in the books. A Void one is kept but no longer counts.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocStatus>))]
public enum DocStatus { Draft, Approved, Void }
/// <summary>What made the entry. Entries made by documents, payments and bank lines are undone there, not on their own.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<EntrySource>))]
public enum EntrySource { Manual, Opening, Document, Payment, BankLine, Expense, Transfer, Credit, Depreciation, AssetDisposal }
/// <summary>New lines wait to be matched. Ignored ones are left out of the books on purpose.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<BankLineStatus>))]
public enum BankLineStatus { New, Matched, Ignored }
/// <summary>Inbox until it is filed with a bill or a payment.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReceiptStatus>))]
public enum ReceiptStatus { Inbox, Filed }
/// <summary>How often a forecast item happens.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Frequency>))]
public enum Frequency { Once, Weekly, Fortnightly, Monthly, TwoMonthly, Quarterly, Yearly }
/// <summary>Cash is money on a date. The others change usual sales, usual costs, or how late customers pay.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ForecastKind>))]
public enum ForecastKind { Cash, SalesChangePercent, CostChangePercent, CustomersPayLaterDays }
/// <summary>When GST counts: on the invoice, when money moves, or sales by invoice and purchases by payment.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<GstBasis>))]
public enum GstBasis { Invoice, Payments, Hybrid }
/// <summary>What a user of the standalone app may do. An Approver can do what an Editor can, and approve bills others have sent. Not used inside BrightPAS, which has its own permissions.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<UserRole>))]
public enum UserRole { Viewer, Editor, Owner, Approver }
/// <summary>How the connection to the mail server is protected.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MailSecurity>))]
public enum MailSecurity { StartTls, Tls, None }

/// <summary>What a repeating invoice or bill does by itself when its day comes.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RepeatAction>))]
public enum RepeatAction { SaveDraft, Approve, ApproveAndEmail }
/// <summary>How the due date of a repeating invoice or bill is worked out: days after its date, or a day in the month after.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DueRule>))]
public enum DueRule { DaysAfter, DayOfNextMonth }
/// <summary>The bank a payment file is laid out for. List is a plain spreadsheet for banks that publish no layout.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PaymentFileFormat>))]
public enum PaymentFileFormat { Anz, Asb, Bnz, Westpac, List }
/// <summary>How an asset loses value: a share of what is left, the same amount each year, or not at all.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DepreciationMethod>))]
public enum DepreciationMethod { DiminishingValue, StraightLine, None }
/// <summary>Where a purchase order is up to. Submitted ones wait for someone else to approve them.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<OrderStatus>))]
public enum OrderStatus { Draft, Submitted, Approved, Closed, Cancelled }
/// <summary>What a host record is: an invoice, or a payment, refund or credit on one.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SourceKind>))]
public enum SourceKind { Invoice, Payment }

/// <summary>Questions about a kind of document, and its name on screen.</summary>
public static class DocTypes
{
    /// <summary>Between you and a customer, so it belongs to accounts receivable.</summary>
    public static bool IsSale(this DocType t) => t is DocType.Invoice or DocType.CreditNote;
    /// <summary>Takes money off an invoice or bill rather than adding to what is owed.</summary>
    public static bool IsCredit(this DocType t) => t is DocType.CreditNote or DocType.SupplierCredit;
    /// <summary>The kind this one is set against: a credit note for an invoice, and the other way round.</summary>
    public static DocType Opposite(this DocType t) => t switch { DocType.Invoice => DocType.CreditNote, DocType.CreditNote => DocType.Invoice, DocType.Bill => DocType.SupplierCredit, _ => DocType.Bill };
    public static string Noun(this DocType t) => t switch { DocType.Invoice => "invoice", DocType.Bill => "bill", DocType.CreditNote => "credit note", _ => "supplier credit" };
    public static string Title(this DocType t) => t switch { DocType.Invoice => "Invoice", DocType.Bill => "Bill", DocType.CreditNote => "Credit note", _ => "Supplier credit" };
}

/// <summary>One account in the chart of accounts, including the bank accounts.</summary>
public class Account
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Kind of account. It can't change once the account has been used.</summary>
    public AccountType Type { get; set; }
    /// <summary>GST treatment filled in when this account is chosen.</summary>
    public TaxCode DefaultTax { get; set; }
    /// <summary>Set on accounts the app itself posts to; see <see cref="SystemAccounts"/>.</summary>
    public string? SystemKey { get; set; }
    /// <summary>True when no longer used; kept for history and hidden from new work.</summary>
    public bool Archived { get; set; }
    /// <summary>For a bank account: its number at the bank, digits only (2-4-7-3). Payment files are drawn on it.</summary>
    public string? BankNumber { get; set; }

    public static bool IsProfitAndLoss(AccountType t) => t is AccountType.Income or AccountType.CostOfSales or AccountType.Expense;
}

/// <summary>Keys of the accounts the app posts to by itself. They can be renamed but not removed.</summary>
public static class SystemAccounts
{
    public const string Receivable = "AR", Payable = "AP", Gst = "GST", RetainedEarnings = "RE", OpeningBalances = "OB", Takings = "TK", AssetSales = "AS";
}

/// <summary>A customer or supplier, or both.</summary>
public class Contact
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    /// <summary>Their GST number, used to recognise them on receipts.</summary>
    public string? TaxNumber { get; set; }
    /// <summary>True when no longer used; kept for history and hidden from new work.</summary>
    public bool Archived { get; set; }
    /// <summary>Bank account to pay them into, digits only (2-4-7-3).</summary>
    public string? BankNumber { get; set; }
    /// <summary>When the bank account last changed, in UTC. Shown before paying, because a changed account is a common fraud.</summary>
    public DateTime? BankChangedUtc { get; set; }
    /// <summary>True to never send them overdue reminders, such as people chased from another system.</summary>
    public bool NoReminders { get; set; }
}

/// <summary>One balanced entry in the books. Entries are never changed or deleted, only voided. Its lines always add up to nothing.</summary>
public class JournalEntry
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string Description { get; set; } = "";
    public string? Reference { get; set; }
    public EntrySource Source { get; set; }
    /// <summary>The customer or supplier it was with, if any.</summary>
    public int? ContactId { get; set; }
    /// <summary>True when undone. Voided entries stay but are left out of every balance and report.</summary>
    public bool Voided { get; set; }
    /// <summary>When it was made, in UTC.</summary>
    public DateTime CreatedUtc { get; set; }
    /// <summary>User who made it.</summary>
    public string? CreatedBy { get; set; }
    public List<JournalLine> Lines { get; set; } = [];
}

/// <summary>One side of an entry: an amount in one account.</summary>
public class JournalLine
{
    public int Id { get; set; }
    public int JournalEntryId { get; set; }
    public JournalEntry Entry { get; set; } = null!;
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    /// <summary>Whole cents. Positive is a debit, negative a credit.</summary>
    public long Amount { get; set; }
    /// <summary>Note on this line.</summary>
    public string? Memo { get; set; }
    /// <summary>GST treatment of this line; the GST itself is posted as its own line.</summary>
    public TaxCode Tax { get; set; }
    /// <summary>GST belonging to this line, same sign as Amount.</summary>
    public long TaxAmount { get; set; }
    /// <summary>The department it belongs to, if any. Not a foreign key, so that SQLite need not rebuild the table; departments are never deleted.</summary>
    public int? DepartmentId { get; set; }
}

/// <summary>An invoice, bill, credit note or supplier credit. Its journal entry is made when it is approved.</summary>
public class Document
{
    public int Id { get; set; }
    /// <summary>Invoice, bill, credit note or supplier credit.</summary>
    public DocType Type { get; set; }
    public string Number { get; set; } = "";
    public int ContactId { get; set; }
    public Contact Contact { get; set; } = null!;
    public DateOnly Date { get; set; }
    /// <summary>Date payment is due. For a credit, the same as its date.</summary>
    public DateOnly DueDate { get; set; }
    public DocStatus Status { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    /// <summary>True when the prices typed on the lines already include GST.</summary>
    public bool AmountsIncludeGst { get; set; }
    /// <summary>Totals are GST-inclusive (Total) and the GST within them (Gst).</summary>
    public long Total { get; set; }
    /// <summary>GST within the total, in cents.</summary>
    public long Gst { get; set; }
    /// <summary>Paid so far. For a credit: used against invoices or bills, or refunded, so far.</summary>
    public long Paid { get; set; }
    /// <summary>The invoice or bill a credit was made for. It is set against that one when approved.
    /// Not a foreign key: adding one makes SQLite rebuild the table outside a transaction, and documents are never deleted.</summary>
    public int? CreditForId { get; set; }
    /// <summary>When it was last emailed from the app, in UTC.</summary>
    public DateTime? EmailedUtc { get; set; }
    /// <summary>The addresses it was last emailed to.</summary>
    public string? EmailedTo { get; set; }
    /// <summary>The entry it made when approved. Empty for a draft.</summary>
    public int? JournalEntryId { get; set; }
    /// <summary>Who sent a bill for approval. Someone else has to approve it. Empty when it isn't waiting.</summary>
    public string? SubmittedBy { get; set; }
    /// <summary>When it was sent for approval, in UTC.</summary>
    public DateTime? SubmittedUtc { get; set; }
    /// <summary>Why an approver sent it back, until it is sent for approval again.</summary>
    public string? ReturnReason { get; set; }
    /// <summary>The purchase order a bill came from. Not a foreign key, for the same reason as CreditForId.</summary>
    public int? PurchaseOrderId { get; set; }
    public List<DocumentLine> Lines { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
}

/// <summary>One line of an invoice, bill or credit.</summary>
public class DocumentLine
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public string Description { get; set; } = "";
    public decimal Quantity { get; set; } = 1;
    /// <summary>Price of one in dollars, with or without GST as the document says.</summary>
    public decimal UnitPrice { get; set; }
    public int AccountId { get; set; }
    /// <summary>GST treatment of this line.</summary>
    public TaxCode Tax { get; set; }
    /// <summary>Line amount without GST, in cents.</summary>
    public long Net { get; set; }
    /// <summary>GST on this line, in cents.</summary>
    public long Gst { get; set; }
    /// <summary>The department it belongs to, if any.</summary>
    public int? DepartmentId { get; set; }
    /// <summary>The purchase order line this bills, which is how the order knows what is still to come.</summary>
    public int? OrderLineId { get; set; }
}

/// <summary>Money paid or refunded on a document. A credit set against an invoice is two of these sharing one entry, with the control account in place of the bank.</summary>
public class Payment
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    public Document Document { get; set; } = null!;
    public DateOnly Date { get; set; }
    public int BankAccountId { get; set; }
    /// <summary>Whole cents. On a credit: the part used or refunded.</summary>
    public long Amount { get; set; }
    public int JournalEntryId { get; set; }
}

/// <summary>A line from a bank statement. It becomes part of the books only when matched.</summary>
public class BankLine
{
    public int Id { get; set; }
    public int BankAccountId { get; set; }
    public DateOnly Date { get; set; }
    public string Description { get; set; } = "";
    public string? Reference { get; set; }
    /// <summary>Whole cents. Positive is money in.</summary>
    public long Amount { get; set; }
    /// <summary>Made from the line's own details, so importing the same statement twice adds nothing.</summary>
    public string Fingerprint { get; set; } = "";
    public BankLineStatus Status { get; set; }
    /// <summary>The entry it was matched to.</summary>
    public int? JournalEntryId { get; set; }
    /// <summary>True when matching created the entry, so undoing the match should void it.</summary>
    public bool CreatedEntry { get; set; }
}

/// <summary>Codes bank lines that contain certain words to an account. Rules only suggest; a person accepts.</summary>
public class BankRule
{
    public int Id { get; set; }
    /// <summary>Words to look for in the bank description. Numbers and capitals are ignored.</summary>
    public string Contains { get; set; } = "";
    public int AccountId { get; set; }
    /// <summary>GST treatment to use.</summary>
    public TaxCode Tax { get; set; }
}

/// <summary>A photo or PDF of a receipt or bill. The picture itself is in ReceiptFiles so lists stay quick.</summary>
public class Receipt
{
    public int Id { get; set; }
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    /// <summary>When it was added, in UTC.</summary>
    public DateTime UploadedUtc { get; set; }
    public ReceiptStatus Status { get; set; }
    /// <summary>The words read from the picture. Empty until it has been read.</summary>
    public string? OcrText { get; set; }
    public int? DocumentId { get; set; }
    public int? JournalEntryId { get; set; }
    public ReceiptFile? File { get; set; }
}

/// <summary>The picture or PDF of one receipt.</summary>
public class ReceiptFile
{
    public int Id { get; set; }
    public int ReceiptId { get; set; }
    /// <summary>The file itself. Not encrypted by the app; the database's own encryption covers it.</summary>
    public byte[] Data { get; set; } = [];
}

/// <summary>Something expected but not yet in the books. With no ScenarioId it is in every forecast; otherwise only in that what-if.</summary>
public class ForecastItem
{
    public int Id { get; set; }
    public int? ScenarioId { get; set; }
    public string Name { get; set; } = "";
    public ForecastKind Kind { get; set; }
    /// <summary>Cents (money in positive, out negative), whole percent, or days, depending on Kind.</summary>
    public long Amount { get; set; }
    /// <summary>Worst likely amount, in the same unit as Amount. Empty when the amount is certain.</summary>
    public long? Low { get; set; }
    /// <summary>Best likely amount, in the same unit as Amount.</summary>
    public long? High { get; set; }
    /// <summary>First, or only, date it is expected.</summary>
    public DateOnly StartDate { get; set; }
    /// <summary>Last date it repeats. Empty means it carries on.</summary>
    public DateOnly? EndDate { get; set; }
    public Frequency Frequency { get; set; }
    /// <summary>Chance it happens at all, 0 to 100.</summary>
    public int Likelihood { get; set; } = 100;
    /// <summary>It could start up to this many days late.</summary>
    public int MaxDelayDays { get; set; }
    /// <summary>Items sharing an event happen, or don't, together (a job's costs and its payment, say).</summary>
    public string? Event { get; set; }
    /// <summary>True when the amount includes GST, so the GST payment to come is adjusted too.</summary>
    public bool IncludesGst { get; set; }
    /// <summary>Past bank transactions containing this text are the same thing, so the trend must not count them again.</summary>
    public string? MatchText { get; set; }
    /// <summary>False leaves it out of the forecast without deleting it.</summary>
    public bool Enabled { get; set; } = true;
}

/// <summary>A what-if: a named set of forecast items that can be switched on beside the usual forecast.</summary>
public class Scenario
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Notes { get; set; }
    public List<ForecastItem> Items { get; set; } = [];
}

/// <summary>The business the books are for, and its settings. One row; none means the books are not set up yet.</summary>
public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = "My business";
    public string? Address { get; set; }
    /// <summary>GST number printed on invoices.</summary>
    public string? TaxNumber { get; set; }
    /// <summary>How to pay, printed on invoices: usually the bank account number.</summary>
    public string? PaymentDetails { get; set; }
    public string Currency { get; set; } = "NZD";
    /// <summary>How dates and numbers are written on PDFs, such as en-NZ.</summary>
    public string Culture { get; set; } = "en-NZ";
    /// <summary>Decides what "today" is, such as Pacific/Auckland.</summary>
    public string TimeZone { get; set; } = "Pacific/Auckland";
    /// <summary>False hides GST and leaves it out of the books.</summary>
    public bool GstRegistered { get; set; } = true;
    /// <summary>GST rate in hundredths of a percent, so 1500 is 15%.</summary>
    public int GstRate { get; set; } = 1500;
    /// <summary>When GST counts for the return.</summary>
    public GstBasis GstBasis { get; set; } = GstBasis.Payments;
    /// <summary>Length of a GST period: 1, 2 or 6 months.</summary>
    public int GstPeriodMonths { get; set; } = 2;
    /// <summary>A month (1 to 12) in which a GST period ends.</summary>
    public int GstPeriodEndMonth { get; set; } = 3;
    /// <summary>Month (1 to 12) the financial year ends in.</summary>
    public int YearEndMonth { get; set; } = 3;
    /// <summary>Nothing on or before this date can be added or changed. Set after a year or return is finished.</summary>
    public DateOnly? LockDate { get; set; }
    /// <summary>The bank balance to stay above, in cents. The forecast warns when it may not.</summary>
    public long CashBuffer { get; set; }
    /// <summary>The next invoice number to try.</summary>
    public int NextInvoiceNumber { get; set; } = 1;
    /// <summary>The next credit note number to try.</summary>
    public int NextCreditNumber { get; set; } = 1;
    /// <summary>True for the made-up demo books, which can be cleared. Real books can't.</summary>
    public bool IsDemo { get; set; }
    /// <summary>True when bills and purchase orders need a second person to approve them.</summary>
    public bool BillApproval { get; set; }
    /// <summary>Only those over this total, in cents, need the second person. 0 means all.</summary>
    public long BillApprovalOver { get; set; }
}

/// <summary>The mail server invoices are sent through. One row at most.</summary>
public class MailSettings
{
    public int Id { get; set; }
    /// <summary>Name of the mail server.</summary>
    public string Host { get; set; } = "";
    /// <summary>Port of the mail server, usually 587 or 465.</summary>
    public int Port { get; set; } = 587;
    /// <summary>How the connection is protected.</summary>
    public MailSecurity Security { get; set; }
    public string? UserName { get; set; }
    /// <summary>Encrypted with the web application's own keys, which are not in the database.</summary>
    public string? Password { get; set; }
    /// <summary>Address the emails come from.</summary>
    public string FromAddress { get; set; } = "";
    /// <summary>True to send a hidden copy of each email to the from address.</summary>
    public bool CopyToSelf { get; set; }
}

/// <summary>A user of the standalone app. Always empty inside BrightPAS, which looks after its own users.</summary>
public class AppUser
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    /// <summary>The password as a one-way hash.</summary>
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
    /// <summary>True when they can no longer sign in.</summary>
    public bool Disabled { get; set; }
    /// <summary>Changes on password or role change, which signs out existing sessions.</summary>
    public string Stamp { get; set; } = "";
    /// <summary>Wrong passwords since the last success. Five locks the account for 15 minutes.</summary>
    public int FailedSignIns { get; set; }
    /// <summary>Locked until this time, in UTC.</summary>
    public DateTime? LockedUntilUtc { get; set; }
}

/// <summary>The books' own log of who changed what. Inside BrightPAS each change also gets a line in the BrightPAS audit trail.</summary>
public class AuditEvent
{
    public long Id { get; set; }
    /// <summary>When it happened, in UTC.</summary>
    public DateTime AtUtc { get; set; }
    /// <summary>User who did it.</summary>
    public string User { get; set; } = "";
    /// <summary>What was done.</summary>
    public string Action { get; set; } = "";
    public string Detail { get; set; } = "";
}

/// <summary>A department, theatre or ward that income and spending can be reported by.</summary>
public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>True when no longer used; kept for history and hidden from new work.</summary>
    public bool Archived { get; set; }
}

/// <summary>What is planned for one account in one month.</summary>
public class Budget
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    /// <summary>First day of the month.</summary>
    public DateOnly Month { get; set; }
    /// <summary>Whole cents, positive for both income and spending.</summary>
    public long Amount { get; set; }
}

/// <summary>An invoice or bill that is made again and again by itself.</summary>
public class RepeatingDocument
{
    public int Id { get; set; }
    /// <summary>Invoice or Bill.</summary>
    public DocType Type { get; set; }
    public int ContactId { get; set; }
    public Contact Contact { get; set; } = null!;
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    /// <summary>True when the prices typed on the lines already include GST.</summary>
    public bool AmountsIncludeGst { get; set; }
    public Frequency Frequency { get; set; }
    /// <summary>The first date. Later dates are counted from it, so one on the 31st goes back to the 31st after a short month.</summary>
    public DateOnly StartDate { get; set; }
    /// <summary>Date of the next one to be made.</summary>
    public DateOnly NextDate { get; set; }
    /// <summary>Last date it repeats. Empty means it carries on.</summary>
    public DateOnly? EndDate { get; set; }
    /// <summary>How the due date is worked out.</summary>
    public DueRule DueRule { get; set; }
    /// <summary>Days after the date, or the day of the next month, depending on DueRule.</summary>
    public int DueDays { get; set; } = 20;
    /// <summary>What happens to each one when it is made.</summary>
    public RepeatAction Action { get; set; }
    /// <summary>True to stop making them for now.</summary>
    public bool Paused { get; set; }
    /// <summary>Who last set it up. Bills it makes are sent for approval in their name.</summary>
    public string? ChangedBy { get; set; }
    /// <summary>Why the last try failed, until one works.</summary>
    public string? Problem { get; set; }
    public List<RepeatingLine> Lines { get; set; } = [];
}

/// <summary>One line of a repeating invoice or bill.</summary>
public class RepeatingLine
{
    public int Id { get; set; }
    public int RepeatingDocumentId { get; set; }
    public string Description { get; set; } = "";
    public decimal Quantity { get; set; } = 1;
    /// <summary>Price of one in dollars, with or without GST as the repeating document says.</summary>
    public decimal UnitPrice { get; set; }
    public int AccountId { get; set; }
    /// <summary>GST treatment of this line.</summary>
    public TaxCode Tax { get; set; }
    /// <summary>The department it belongs to, if any.</summary>
    public int? DepartmentId { get; set; }
}

/// <summary>When overdue reminders go out. One row at most.</summary>
public class ReminderSettings
{
    public int Id { get; set; }
    /// <summary>True to send them by themselves each day. Otherwise a person sends them from the Overdue screen.</summary>
    public bool Automatic { get; set; }
    /// <summary>Days late for the first reminder.</summary>
    public int FirstDays { get; set; } = 7;
    /// <summary>Days late for the second.</summary>
    public int SecondDays { get; set; } = 21;
    /// <summary>Days late for the last.</summary>
    public int FinalDays { get; set; } = 45;
    /// <summary>Invoices owing less than this, in cents, are left alone.</summary>
    public long Minimum { get; set; } = 500;
    /// <summary>When reminders were last sent by themselves, or tried, in UTC.</summary>
    public DateTime? LastRunUtc { get; set; }
    /// <summary>What went wrong last time, if anything.</summary>
    public string? Problem { get; set; }
}

/// <summary>A reminder sent about one invoice, so each one is only sent once.</summary>
public class ReminderSent
{
    public int Id { get; set; }
    public int DocumentId { get; set; }
    /// <summary>1 for the first reminder, 3 for the last.</summary>
    public int Stage { get; set; }
    /// <summary>When it was sent, in UTC.</summary>
    public DateTime SentUtc { get; set; }
    /// <summary>The address it went to.</summary>
    public string To { get; set; } = "";
}

/// <summary>Several bills paid together with one file for the bank. It makes one entry in the books; voiding that entry undoes the run.</summary>
public class PaymentRun
{
    public int Id { get; set; }
    /// <summary>The day the bank is asked to pay.</summary>
    public DateOnly Date { get; set; }
    public int BankAccountId { get; set; }
    /// <summary>The bank account's number when the run was made.</summary>
    public string BankNumber { get; set; } = "";
    /// <summary>The bank the file is laid out for.</summary>
    public PaymentFileFormat Format { get; set; }
    /// <summary>Whole cents.</summary>
    public long Total { get; set; }
    public int JournalEntryId { get; set; }
    /// <summary>When it was made, in UTC.</summary>
    public DateTime CreatedUtc { get; set; }
    /// <summary>User who made it.</summary>
    public string? CreatedBy { get; set; }
    public List<PaymentRunItem> Items { get; set; } = [];
}

/// <summary>One bill in a payment run, with the bank details used, so the same file can be made again.</summary>
public class PaymentRunItem
{
    public int Id { get; set; }
    public int PaymentRunId { get; set; }
    public int DocumentId { get; set; }
    /// <summary>The supplier's name when the run was made.</summary>
    public string Name { get; set; } = "";
    /// <summary>The supplier's bank account when the run was made, digits only.</summary>
    public string BankNumber { get; set; } = "";
    /// <summary>The bill number, which the supplier sees on their statement.</summary>
    public string Reference { get; set; } = "";
    /// <summary>Whole cents.</summary>
    public long Amount { get; set; }
}

/// <summary>Something the business owns for years, such as an endoscope or a theatre table, and how it loses value.</summary>
public class FixedAsset
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Your own number for it, such as the one on its label.</summary>
    public string? Number { get; set; }
    /// <summary>Maker's serial number.</summary>
    public string? Serial { get; set; }
    public string? Notes { get; set; }
    /// <summary>The department it belongs to; its depreciation is reported there.</summary>
    public int? DepartmentId { get; set; }
    /// <summary>The day it was bought. Depreciation starts in that month.</summary>
    public DateOnly PurchaseDate { get; set; }
    /// <summary>Whole cents, without the GST that was claimed.</summary>
    public long Cost { get; set; }
    /// <summary>What it should still be worth at the end, in cents. Depreciation stops there.</summary>
    public long Residual { get; set; }
    /// <summary>How it loses value.</summary>
    public DepreciationMethod Method { get; set; }
    /// <summary>Percent a year.</summary>
    public decimal Rate { get; set; }
    /// <summary>The fixed asset account its cost is in.</summary>
    public int CostAccountId { get; set; }
    /// <summary>The account that adds up its depreciation.</summary>
    public int AccumulatedAccountId { get; set; }
    /// <summary>The expense account its depreciation goes to.</summary>
    public int ExpenseAccountId { get; set; }
    /// <summary>Depreciation already in the books when it was added here, in cents.</summary>
    public long OpeningDepreciation { get; set; }
    /// <summary>The last day depreciation has been worked out to. Empty when none has yet.</summary>
    public DateOnly? DepreciatedTo { get; set; }
    /// <summary>The day it was sold or thrown away.</summary>
    public DateOnly? DisposedOn { get; set; }
    /// <summary>The entry that took it off the books.</summary>
    public int? DisposalEntryId { get; set; }
}

/// <summary>One month of depreciation on one asset. All the assets in a month share an entry.</summary>
public class AssetDepreciation
{
    public int Id { get; set; }
    public int FixedAssetId { get; set; }
    /// <summary>Last day of the month.</summary>
    public DateOnly Month { get; set; }
    /// <summary>Whole cents.</summary>
    public long Amount { get; set; }
    /// <summary>What the asset was depreciated to before this month, so it can be put back.</summary>
    public DateOnly? Before { get; set; }
    public int JournalEntryId { get; set; }
}

/// <summary>An order sent to a supplier. It is not in the books until it is billed.</summary>
public class PurchaseOrder
{
    public int Id { get; set; }
    /// <summary>PO-0001 and so on.</summary>
    public string Number { get; set; } = "";
    public int ContactId { get; set; }
    public Contact Contact { get; set; } = null!;
    public DateOnly Date { get; set; }
    /// <summary>When it is wanted by.</summary>
    public DateOnly? ExpectedDate { get; set; }
    /// <summary>Where it is up to.</summary>
    public OrderStatus Status { get; set; }
    /// <summary>Where to deliver it, printed on the order.</summary>
    public string? DeliverTo { get; set; }
    public string? Notes { get; set; }
    /// <summary>True when the prices typed on the lines already include GST.</summary>
    public bool AmountsIncludeGst { get; set; }
    /// <summary>Total with GST, in cents.</summary>
    public long Total { get; set; }
    /// <summary>GST within the total, in cents.</summary>
    public long Gst { get; set; }
    /// <summary>Who sent it for approval, or approved it when no second person was needed.</summary>
    public string? SubmittedBy { get; set; }
    /// <summary>Who approved it.</summary>
    public string? ApprovedBy { get; set; }
    /// <summary>Why an approver sent it back, until it is sent for approval again.</summary>
    public string? ReturnReason { get; set; }
    /// <summary>When it was last emailed from the app, in UTC.</summary>
    public DateTime? EmailedUtc { get; set; }
    /// <summary>The addresses it was last emailed to.</summary>
    public string? EmailedTo { get; set; }
    public List<PurchaseOrderLine> Lines { get; set; } = [];
}

/// <summary>One line of a purchase order. How much has been billed is counted from the bills, not kept here.</summary>
public class PurchaseOrderLine
{
    public int Id { get; set; }
    public int PurchaseOrderId { get; set; }
    public string Description { get; set; } = "";
    public decimal Quantity { get; set; } = 1;
    /// <summary>Price of one in dollars, with or without GST as the order says.</summary>
    public decimal UnitPrice { get; set; }
    public int AccountId { get; set; }
    /// <summary>GST treatment of this line.</summary>
    public TaxCode Tax { get; set; }
    /// <summary>The department it belongs to, if any.</summary>
    public int? DepartmentId { get; set; }
}

/// <summary>How invoices and payments from the host application (BrightPAS) are posted. One row at most; none means it has never been turned on.</summary>
public class FeedSettings
{
    public int Id { get; set; }
    /// <summary>True to post them by themselves.</summary>
    public bool On { get; set; }
    /// <summary>Only invoices issued on or after this day are posted.</summary>
    public DateOnly StartDate { get; set; }
    /// <summary>The income account they go to.</summary>
    public int IncomeAccountId { get; set; }
    /// <summary>Where bank transfers and payments from insurers and ACC arrive.</summary>
    public int BankAccountId { get; set; }
    /// <summary>Holds card, EFTPOS and cash takings until they reach the bank as one deposit.</summary>
    public int TakingsAccountId { get; set; }
    /// <summary>When it last ran, in UTC.</summary>
    public DateTime? LastRunUtc { get; set; }
}

/// <summary>Remembers which host invoice or payment became which one here, so nothing is ever posted twice. It holds no names.</summary>
public class SourceLink
{
    public int Id { get; set; }
    /// <summary>Whether SourceId is an invoice or a payment.</summary>
    public SourceKind Kind { get; set; }
    /// <summary>The host application's own id for it.</summary>
    public string SourceId { get; set; } = "";
    /// <summary>The invoice or credit note number, to show on screen.</summary>
    public string? Number { get; set; }
    /// <summary>The invoice it became. Empty for a payment, or while there is a problem.</summary>
    public int? DocumentId { get; set; }
    /// <summary>The entry a payment became. Empty for an invoice, or while there is a problem.</summary>
    public int? JournalEntryId { get; set; }
    /// <summary>True when it was already in the books, so it was joined up instead of posted.</summary>
    public bool WasThere { get; set; }
    /// <summary>True once the host has voided it and it has been taken out here too.</summary>
    public bool Undone { get; set; }
    /// <summary>Why it couldn't be posted. It is tried again each time.</summary>
    public string? Problem { get; set; }
    /// <summary>When this last changed, in UTC.</summary>
    public DateTime AtUtc { get; set; }
}
