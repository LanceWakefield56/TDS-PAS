using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>One line of a manual journal, in cents. Positive is a debit.</summary>
public sealed record LineInput(int AccountId, long Amount, string? Memo, int? DepartmentId = null);
/// <summary>A manual journal. Its lines must add up to nothing.</summary>
public sealed record JournalInput(DateOnly Date, string Description, string? Reference, List<LineInput> Lines);
/// <summary>Money spent or received without an invoice or bill. Amount is in cents, positive for money in.</summary>
public sealed record MoneyInput(DateOnly Date, string Description, string? Reference, int BankAccountId, long Amount, int AccountId, TaxCode Tax, long? Gst, int? ContactId, int? ReceiptId, int? DepartmentId = null);
/// <summary>Money moved between two bank accounts, in cents.</summary>
public sealed record TransferInput(DateOnly Date, int FromAccountId, int ToAccountId, long Amount, string? Description);

/// <summary>The double-entry core. Everything that touches the books posts through <see cref="PostAsync"/>.</summary>
public sealed class Ledger(BooksContext ctx)
{
    private BooksDb Db => ctx.Db;

    public async Task<JournalEntry> PostAsync(DateOnly date, string description, string? reference, EntrySource source, IEnumerable<JournalLine> lines, int? contactId = null)
    {
        await ctx.CheckUnlockedAsync(date);
        var list = lines.Where(l => l.Amount != 0).ToList();
        if (list.Count < 2) throw new UserError("An entry needs at least two lines with amounts.");
        if (list.Sum(l => l.Amount) != 0) throw new UserError("Debits and credits must be equal.");
        if (string.IsNullOrWhiteSpace(description)) throw new UserError("Enter a description.");
        var ids = list.Select(l => l.AccountId).Distinct().ToList();
        if (await Db.Accounts.CountAsync(a => ids.Contains(a.Id)) != ids.Count) throw new UserError("Choose an account for every line.");
        var entry = new JournalEntry
        {
            Date = date,
            Description = Trim(description, 500)!,
            Reference = Trim(reference, 200),
            Source = source,
            ContactId = contactId,
            CreatedUtc = ctx.UtcNow,
            CreatedBy = ctx.User,
            Lines = list
        };
        Db.Entries.Add(entry);
        await Db.SaveChangesAsync();
        return entry;
    }

    public Task<int> JournalAsync(JournalInput i) => ctx.AtomicAsync(async () =>
    {
        var control = await Db.Accounts.Where(a => a.SystemKey == SystemAccounts.Receivable || a.SystemKey == SystemAccounts.Payable).Select(a => a.Id).ToListAsync();
        if (i.Lines.Any(l => control.Contains(l.AccountId))) throw new UserError("Use an invoice or bill instead of posting straight to Accounts receivable or payable, so the aged reports stay right.");
        await Documents.CheckDepartmentsAsync(Db, i.Lines.Select(l => l.DepartmentId));
        var e = await PostAsync(i.Date, i.Description, i.Reference, EntrySource.Manual, i.Lines.Select(l => new JournalLine { AccountId = l.AccountId, Amount = l.Amount, Memo = Trim(l.Memo, 500), DepartmentId = l.DepartmentId }));
        ctx.Log("Journal posted", $"{e.Date:yyyy-MM-dd} {e.Description}");
        await Db.SaveChangesAsync();
        return e.Id;
    });

    /// <summary>Money in (positive) or out (negative), coded straight to an account.</summary>
    public async Task<JournalEntry> PostMoneyAsync(MoneyInput i, EntrySource source)
    {
        var company = await ctx.CompanyAsync();
        if (i.Amount == 0) throw new UserError("Enter an amount.");
        await RequireBankAsync(i.BankAccountId);
        var account = await Db.Accounts.FindAsync(i.AccountId) ?? throw new UserError("Choose an account.");
        if (account.SystemKey is SystemAccounts.Receivable or SystemAccounts.Payable) throw new UserError("Match this to an invoice or bill instead.");
        if (account.Type == AccountType.Bank) throw new UserError("Record this as a transfer between accounts.");
        await Documents.CheckDepartmentsAsync(Db, [i.DepartmentId]);
        var tax = company.GstRegistered ? i.Tax : TaxCode.None;
        long gst = tax == TaxCode.Gst ? i.Gst ?? Money.GstInGross(i.Amount, company.GstRate) : 0;
        if (Math.Sign(gst) * Math.Sign(i.Amount) < 0 || Math.Abs(gst) >= Math.Abs(i.Amount)) throw new UserError("GST must be less than the amount.");
        var lines = new List<JournalLine>
        {
            new() { AccountId = i.BankAccountId, Amount = i.Amount },
            new() { AccountId = i.AccountId, Amount = -(i.Amount - gst), Tax = tax, TaxAmount = -gst, DepartmentId = i.DepartmentId }
        };
        if (gst != 0) lines.Add(new() { AccountId = (await ctx.SystemAccountAsync(SystemAccounts.Gst)).Id, Amount = -gst });
        return await PostAsync(i.Date, i.Description, i.Reference, source, lines, i.ContactId);
    }

    public Task<int> MoneyAsync(MoneyInput i) => ctx.AtomicAsync(async () =>
    {
        var e = await PostMoneyAsync(i, EntrySource.Expense);
        if (i.ReceiptId is { } rid) await FileReceiptAsync(rid, null, e.Id);
        ctx.Log("Payment recorded", $"{e.Date:yyyy-MM-dd} {e.Description} {i.Amount / 100m:0.00}");
        await Db.SaveChangesAsync();
        return e.Id;
    });

    public async Task FileReceiptAsync(int receiptId, int? documentId, int? entryId)
    {
        var r = await Db.Receipts.FindAsync(receiptId) ?? throw new UserError("That receipt no longer exists.");
        if (r.Status == ReceiptStatus.Filed) throw new UserError("That receipt has already been filed.");
        r.Status = ReceiptStatus.Filed; r.DocumentId = documentId; r.JournalEntryId = entryId;
    }

    public async Task<JournalEntry> PostTransferAsync(TransferInput i)
    {
        if (i.FromAccountId == i.ToAccountId) throw new UserError("Choose two different accounts.");
        if (i.Amount <= 0) throw new UserError("Enter an amount.");
        await RequireBankAsync(i.FromAccountId); await RequireBankAsync(i.ToAccountId);
        return await PostAsync(i.Date, string.IsNullOrWhiteSpace(i.Description) ? "Transfer" : i.Description, null, EntrySource.Transfer,
            [new() { AccountId = i.FromAccountId, Amount = -i.Amount }, new() { AccountId = i.ToAccountId, Amount = i.Amount }]);
    }

    public Task<int> TransferAsync(TransferInput i) => ctx.AtomicAsync(async () =>
    {
        var e = await PostTransferAsync(i);
        ctx.Log("Transfer", $"{e.Date:yyyy-MM-dd} {i.Amount / 100m:0.00}");
        await Db.SaveChangesAsync();
        return e.Id;
    });

    public async Task RequireBankAsync(int id)
    {
        if (!await Db.Accounts.AnyAsync(a => a.Id == id && a.Type == AccountType.Bank)) throw new UserError("Choose a bank account.");
    }

    /// <summary>Voided entries stay on record but no longer count. Bank lines and invoices tied to them are released.</summary>
    public Task VoidAsync(int id) => ctx.AtomicAsync(async () =>
    {
        var e = await Db.Entries.FindAsync(id) ?? throw new UserError("That entry no longer exists.");
        if (e.Voided) return;
        if (e.Source == EntrySource.Document) throw new UserError("Void the document itself.");
        if (e.Source == EntrySource.Depreciation) throw new UserError("Undo depreciation from the Assets screen instead, so the assets stay right.");
        if (e.Source == EntrySource.AssetDisposal) throw new UserError("Undo this from the asset instead, so the asset stays right.");
        await ctx.CheckUnlockedAsync(e.Date);
        foreach (var payment in await Db.Payments.Include(p => p.Document).Where(p => p.JournalEntryId == id).ToListAsync()) 
        {
            payment.Document.Paid -= payment.Amount; Db.Payments.Remove(payment);
            if (payment.Document.Paid < 0 || payment.Document.Paid > payment.Document.Total) throw new UserError($"{payment.Document.Number} has later payments or refunds that rely on this one. Void those first.");
        }
        foreach (var l in await Db.BankLines.Where(l => l.JournalEntryId == id).ToListAsync())
        { l.Status = BankLineStatus.New; l.JournalEntryId = null; l.CreatedEntry = false; }
        foreach (var r in await Db.Receipts.Where(r => r.JournalEntryId == id).ToListAsync())
        { r.Status = ReceiptStatus.Inbox; r.JournalEntryId = null; }
        e.Voided = true;
        ctx.Log("Entry voided", $"#{e.Id} {e.Date:yyyy-MM-dd} {e.Description}");
        await Db.SaveChangesAsync();
    });

    public static string? Trim(string? s, int max) { s = s?.Trim(); return string.IsNullOrEmpty(s) ? null : s.Length > max ? s[..max] : s; }
}
