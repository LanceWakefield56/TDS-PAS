using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>One bill to pay and how much of it, in cents.</summary>
public sealed record RunBill(int DocumentId, long Amount);
/// <summary>Bills to pay together from one bank account on one day.</summary>
public sealed record PaymentRunInput(DateOnly Date, int BankAccountId, PaymentFileFormat Format, List<RunBill> Bills);
/// <summary>A bill that could be paid now. BankChanged is true when the supplier's bank account changed in the last 30 days; Credit is what they owe back, in cents.</summary>
public sealed record PayableBill(int Id, string Number, int ContactId, string Name, DateOnly Due, long Owing, string? BankNumber, bool BankChanged, long Credit);
/// <summary>A past run. Undone is true once its entry has been voided.</summary>
public sealed record PaymentRunView(int Id, DateOnly Date, string Bank, PaymentFileFormat Format, int Bills, long Total, int EntryId, string? CreatedBy, bool Undone);

/// <summary>Pays many bills at once, with a file to load at the bank.</summary>
public sealed class PaymentRuns(BooksContext ctx, Ledger ledger)
{
    /// <summary>How long a changed supplier bank account is pointed out for.</summary>
    private const int WarnDays = 30;
    private BooksDb Db => ctx.Db;

    public async Task<List<PayableBill>> DueAsync()
    {
        var since = ctx.UtcNow.AddDays(-WarnDays);
        var credits = await Db.Documents.Where(d => d.Type == DocType.SupplierCredit && d.Status == DocStatus.Approved && d.Paid < d.Total).GroupBy(d => d.ContactId).Select(g => new { g.Key, Left = g.Sum(d => d.Total - d.Paid) }).ToDictionaryAsync(x => x.Key, x => x.Left);
        return [.. (await Db.Documents.AsNoTracking().Where(d => d.Type == DocType.Bill && d.Status == DocStatus.Approved && d.Paid < d.Total).OrderBy(d => d.DueDate).ThenBy(d => d.Contact.Name).Select(d => new { d.Id, d.Number, d.ContactId, d.Contact.Name, d.DueDate, Owing = d.Total - d.Paid, d.Contact.BankNumber, d.Contact.BankChangedUtc }).ToListAsync())
            .Select(d => new PayableBill(d.Id, d.Number, d.ContactId, d.Name, d.DueDate, d.Owing, d.BankNumber is null ? null : BankNumbers.Show(d.BankNumber), d.BankChangedUtc > since, credits.GetValueOrDefault(d.ContactId)))];
    }

    /// <summary>Records the bills as paid, in one entry, and keeps what is needed to make the bank file again. The money moves only when the file is loaded at the bank.</summary>
    public Task<int> CreateAsync(PaymentRunInput i) => ctx.AtomicAsync(async () =>
    {
        var today = await ctx.TodayAsync();
        if (i.Bills is null || i.Bills.Count == 0) throw new UserError("Choose at least one bill.");
        if (i.Bills.Count > 500) throw new UserError("Pay 500 bills at most in one run.");
        if (i.Date < today || i.Date > today.AddDays(365)) throw new UserError("Choose today or a later date, up to a year ahead.");
        if (i.Bills.Select(b => b.DocumentId).Distinct().Count() != i.Bills.Count) throw new UserError("The same bill is in the list twice.");
        await ledger.RequireBankAsync(i.BankAccountId); var bank = (await Db.Accounts.FindAsync(i.BankAccountId))!;
        if (bank.BankNumber is null && i.Format != PaymentFileFormat.List) throw new UserError($"Add the bank account number to {bank.Name} first, under Accounts.");
        var ids = i.Bills.Select(b => b.DocumentId).ToList(); var docs = await Db.Documents.Include(d => d.Contact).Where(d => ids.Contains(d.Id)).ToDictionaryAsync(d => d.Id);
        var run = new PaymentRun { Date = i.Date, BankAccountId = bank.Id, BankNumber = bank.BankNumber ?? "", Format = i.Format, CreatedUtc = ctx.UtcNow, CreatedBy = ctx.User };
        foreach (var b in i.Bills)
        {
            if (!docs.TryGetValue(b.DocumentId, out var d) || d.Type != DocType.Bill || d.Status != DocStatus.Approved) throw new UserError("Only approved bills can be paid. Refresh the list and try again.");
            if (b.Amount <= 0 || b.Amount > d.Total - d.Paid) throw new UserError($"{d.Number} {d.Contact.Name}: pay between 0.01 and the {(d.Total - d.Paid) / 100m:N2} still owing.");
            if (d.Contact.BankNumber is not { } to) throw new UserError($"Add a bank account for {d.Contact.Name} first, under Contacts.");
            run.Items.Add(new() { DocumentId = d.Id, Name = d.Contact.Name, BankNumber = to, Reference = d.Number.Length > 0 ? d.Number : $"BILL {d.Id}", Amount = b.Amount });
        }
        run.Total = run.Items.Sum(x => x.Amount); var payable = (await ctx.SystemAccountAsync(SystemAccounts.Payable)).Id;
        // Made now so that a layout that can't hold these details is refused before anything is recorded.
        BankFile.Build(run, (await ctx.CompanyAsync()).Name, today);
        var entry = await ledger.PostAsync(i.Date, $"Payment run: {run.Items.Count} bill{(run.Items.Count == 1 ? "" : "s")}", null, EntrySource.Payment,
            [new() { AccountId = bank.Id, Amount = -run.Total }, .. run.Items.Select(x => new JournalLine { AccountId = payable, Amount = x.Amount, Memo = $"{x.Reference} {x.Name}" })]);
        foreach (var x in run.Items) { docs[x.DocumentId].Paid += x.Amount; Db.Payments.Add(new() { DocumentId = x.DocumentId, Date = i.Date, BankAccountId = bank.Id, Amount = x.Amount, JournalEntryId = entry.Id }); }
        run.JournalEntryId = entry.Id; Db.PaymentRuns.Add(run); await Db.SaveChangesAsync();
        ctx.Log("Payment run made", $"Run {run.Id}, {run.Items.Count} bills, {run.Total / 100m:0.00}"); await Db.SaveChangesAsync(); return run.Id;
    });

    public Task<List<PaymentRunView>> ListAsync() => Db.PaymentRuns.AsNoTracking().OrderByDescending(r => r.Id).Take(100)
        .Select(r => new PaymentRunView(r.Id, r.Date, Db.Accounts.Where(a => a.Id == r.BankAccountId).Select(a => a.Name).First(), r.Format, r.Items.Count, r.Total, r.JournalEntryId, r.CreatedBy, Db.Entries.Any(e => e.Id == r.JournalEntryId && e.Voided))).ToListAsync();

    /// <summary>The bank file for a run, the same each time it is asked for.</summary>
    public async Task<(string Name, string Type, byte[] Data)> FileAsync(int id)
    {
        var r = await Db.PaymentRuns.AsNoTracking().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id) ?? throw new UserError("That payment run no longer exists.");
        if (await Db.Entries.AnyAsync(e => e.Id == r.JournalEntryId && e.Voided)) throw new UserError("That payment run was undone, so there is no file to load.");
        ctx.Log("Payment file downloaded", $"Run {r.Id}"); await Db.SaveChangesAsync(); return BankFile.Build(r, (await ctx.CompanyAsync()).Name, await ctx.TodayAsync());
    }
}
