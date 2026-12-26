using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>How money came in, or went back, in the host application: straight to the bank, into takings that are banked later, or a credit note.</summary>
public enum FeedMoney { Bank, Takings, Credit }
/// <summary>One line of a host invoice. UnitPrice is in dollars without GST. The description must not identify a patient.</summary>
public sealed record FeedLine(string Description, decimal Quantity, decimal UnitPrice, TaxCode Tax);
/// <summary>An issued invoice in the host application. Total is in cents with GST. Grouped payers, such as all self-funded patients, share one contact that is never sent reminders from here.</summary>
public sealed record FeedInvoice(string Id, string Number, string Payer, bool Grouped, DateOnly Date, DateOnly Due, long Total, bool Void, List<FeedLine> Lines, string? Department);
/// <summary>A payment on a host invoice, in cents. A minus amount is a refund. CreditNumber is set when Kind is Credit.</summary>
public sealed record FeedPayment(string Id, string InvoiceId, DateOnly Date, long Amount, FeedMoney Kind, string? CreditNumber);
/// <summary>Everything the host has since the start date: invoices, and the payments on them in the order they were recorded.</summary>
public sealed record FeedRecords(List<FeedInvoice> Invoices, List<FeedPayment> Payments);

/// <summary>Supplied by a host application that makes its own invoices, such as BrightPAS. The books read from it and never write to it.</summary>
public interface IHostFeed
{
    /// <summary>What to call the host on screen.</summary>
    string Name { get; }
    /// <summary>Issued and voided invoices dated on or after <paramref name="start"/>, and every payment on them.</summary>
    Task<FeedRecords> ReadAsync(DateOnly start, CancellationToken stop);
}

/// <summary>The posting settings as chosen on screen. With no takings account, one is made.</summary>
public sealed record FeedInput(bool On, DateOnly StartDate, int IncomeAccountId, int BankAccountId, int? TakingsAccountId);
/// <summary>Something that couldn't be posted, or was taken out here by hand.</summary>
public sealed record FeedProblem(int Id, SourceKind Kind, string? Number, string? Problem, bool CanPostAgain);
/// <summary>What the settings screen shows. Available is false in the standalone app, which has nothing to read from.</summary>
public sealed record FeedStatus(bool Available, string? Name, FeedSettings? Settings, int Posted, int Joined, List<FeedProblem> Problems);

/// <summary>Posts the host application's invoices, payments, refunds, credit notes and voids to the books, each exactly once.</summary>
public sealed class HostFeeds(BooksContext ctx, Documents documents, IHostFeed? feed = null)
{
    // One run at a time in this program. Between two servers, the unique index on SourceLinks does the same job.
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private BooksDb Db => ctx.Db;
    /// <summary>What to call the host, or null when there is none.</summary>
    public string? HostName => feed?.Name;

    public async Task<FeedStatus> StatusAsync()
    {
        if (feed is null) return new(false, null, null, 0, 0, []);
        var links = Db.SourceLinks.AsNoTracking(); var problems = await links.Where(l => l.Problem != null).OrderBy(l => l.Id).Take(200).Select(l => new FeedProblem(l.Id, l.Kind, l.Number, l.Problem, false)).ToListAsync();
        // Posted, then voided here by hand: said out loud, because the two systems no longer agree.
        var gone = await links.Where(l => !l.Undone && l.Problem == null && (l.DocumentId != null && Db.Documents.Any(d => d.Id == l.DocumentId && d.Status == DocStatus.Void) || l.JournalEntryId != null && Db.Entries.Any(e => e.Id == l.JournalEntryId && e.Voided))).OrderBy(l => l.Id).Take(200)
            .Select(l => new { l.Id, l.Kind, l.Number }).ToListAsync();
        problems.AddRange(gone.Select(g => new FeedProblem(g.Id, g.Kind, g.Number, $"This {(g.Kind == SourceKind.Invoice ? "invoice" : "payment")} was voided here but still counts in {feed.Name}.", true)));
        return new(true, feed.Name, await Db.Feed.AsNoTracking().FirstOrDefaultAsync(), await links.CountAsync(l => l.Problem == null && !l.WasThere), await links.CountAsync(l => l.WasThere), problems);
    }

    public Task SaveAsync(FeedInput i) => ctx.AtomicAsync(async () =>
    {
        if (feed is null) throw new UserError("There is no other application to post from.");
        var income = await Db.Accounts.FindAsync(i.IncomeAccountId); if (income?.Type != AccountType.Income) throw new UserError("Choose an income account.");
        if ((await Db.Accounts.FindAsync(i.BankAccountId))?.Type != AccountType.Bank) throw new UserError("Choose a bank account.");
        if (i.StartDate.Year is < 2000 or > 2100) throw new UserError("Choose the date to start from.");
        var takings = i.TakingsAccountId is { } t ? await Db.Accounts.FindAsync(t) : await Db.Accounts.FirstOrDefaultAsync(a => a.SystemKey == SystemAccounts.Takings);
        if (i.TakingsAccountId is not null && takings?.Type != AccountType.Bank) throw new UserError("The takings account has to be a bank account.");
        if (takings is null)
        {
            var codes = (await Db.Accounts.Select(a => a.Code).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase); var n = 95; while (codes.Contains($"{n:000}")) n++;
            Db.Accounts.Add(takings = new() { Code = $"{n:000}", Name = "Takings not yet banked", Type = AccountType.Bank, SystemKey = SystemAccounts.Takings }); await Db.SaveChangesAsync();
        }
        var s = await Db.Feed.FirstOrDefaultAsync(); if (s is null) Db.Feed.Add(s = new());
        (s.On, s.StartDate, s.IncomeAccountId, s.BankAccountId, s.TakingsAccountId) = (i.On, i.StartDate, i.IncomeAccountId, i.BankAccountId, takings.Id);
        ctx.Log("Automatic posting changed", $"{(i.On ? "On" : "Off")} from {i.StartDate:yyyy-MM-dd}"); await Db.SaveChangesAsync();
    });

    /// <summary>Forgets that something was posted, so the next run posts it again. Only for something voided here by hand.</summary>
    public Task AgainAsync(int linkId) => ctx.AtomicAsync(async () =>
    {
        var l = await Db.SourceLinks.FindAsync(linkId) ?? throw new UserError("That is no longer in the list.");
        if (l.DocumentId is { } d && await Db.Documents.AnyAsync(x => x.Id == d && x.Status != DocStatus.Void) || l.JournalEntryId is { } e && await Db.Entries.AnyAsync(x => x.Id == e && !x.Voided)) throw new UserError("That is still in the books, so it can't be posted again.");
        Db.SourceLinks.Remove(l); ctx.Log("Will be posted again", l.Number ?? ""); await Db.SaveChangesAsync();
    });

    /// <summary>Reads the host and posts whatever is new. Does nothing when turned off or when a run is already going. One bad record is noted and doesn't stop the rest.</summary>
    public async Task RunAsync(CancellationToken stop = default)
    {
        if (feed is null || !await Gate.WaitAsync(0, stop)) return;
        try
        {
            var settings = await Db.Feed.AsNoTracking().FirstOrDefaultAsync(stop); if (settings is not { On: true }) return;
            var records = await feed.ReadAsync(settings.StartDate, stop);
            var links = (await Db.SourceLinks.AsNoTracking().ToListAsync(stop)).ToDictionary(l => (l.Kind, l.SourceId));
            foreach (var i in records.Invoices.OrderBy(i => i.Date).ThenBy(i => i.Number, StringComparer.Ordinal))
            {
                stop.ThrowIfCancellationRequested(); var link = links.GetValueOrDefault((SourceKind.Invoice, i.Id));
                if (i.Void ? link is null or { DocumentId: null, Problem: null } or { Undone: true } : link?.DocumentId is not null) continue;
                links[(SourceKind.Invoice, i.Id)] = await PostAsync(SourceKind.Invoice, i.Id, i.Number, link, l => i.Void ? UndoAsync(l, i) : InvoiceAsync(l, i, settings));
            }
            var invoices = records.Invoices.ToDictionary(i => i.Id);
            foreach (var p in records.Payments)
            {
                stop.ThrowIfCancellationRequested(); var link = links.GetValueOrDefault((SourceKind.Payment, p.Id));
                if (link is { Problem: null } || !invoices.TryGetValue(p.InvoiceId, out var i) || links.GetValueOrDefault((SourceKind.Invoice, p.InvoiceId)) is not { DocumentId: { } doc }) continue;
                links[(SourceKind.Payment, p.Id)] = await PostAsync(SourceKind.Payment, p.Id, p.CreditNumber ?? i.Number, link, l => PaymentAsync(l, p, doc, settings));
            }
            Db.ChangeTracker.Clear(); var now = ctx.UtcNow; await Db.Feed.ExecuteUpdateAsync(x => x.SetProperty(f => f.LastRunUtc, now), stop);
        }
        finally { Gate.Release(); }
    }

    /// <summary>Does one record in its own transaction, together with the link that says it is done. A problem is kept on the link instead, and tried again next time.</summary>
    private async Task<SourceLink> PostAsync(SourceKind kind, string id, string number, SourceLink? before, Func<SourceLink, Task> work)
    {
        async Task<SourceLink> LinkAsync()
        {
            var l = before is null ? null : await Db.SourceLinks.FindAsync(before.Id); if (l is null) Db.SourceLinks.Add(l = new() { Kind = kind, SourceId = id });
            l.Number = Ledger.Trim(number, 100); l.AtUtc = ctx.UtcNow; return l;
        }
        try { return await ctx.AtomicAsync(async () => { var l = await LinkAsync(); l.Problem = null; await work(l); await Db.SaveChangesAsync(); return l; }); }
        catch (UserError e)
        {
            Db.ChangeTracker.Clear(); if (before?.Problem == e.Message) return before;
            return await ctx.AtomicAsync(async () => { var l = await LinkAsync(); l.Problem = Ledger.Trim(e.Message, 500); await Db.SaveChangesAsync(); return l; });
        }
    }

    /// <summary>The date itself, or the day after the lock date when that is later.</summary>
    private async Task<DateOnly> OpenDateAsync(DateOnly date) => (await ctx.CompanyAsync()).LockDate is { } l && date <= l ? l.AddDays(1) : date;

    private async Task InvoiceAsync(SourceLink link, FeedInvoice i, FeedSettings s)
    {
        // Already here, perhaps from the Xero file: join it up rather than count it twice.
        if (await Db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Type == DocType.Invoice && d.Number == i.Number && d.Status != DocStatus.Void) is { } there)
        {
            if (there.Status == DocStatus.Draft) throw new UserError($"{i.Number} is already here as a draft. Approve it to use it, or void it to have it posted.");
            if (there.Total != i.Total) throw new UserError($"{i.Number} is already here for a different amount: {there.Total / 100m:N2} here, {i.Total / 100m:N2} in {feed!.Name}.");
            link.DocumentId = there.Id; link.WasThere = true; return;
        }
        var payer = Ledger.Trim(i.Payer, 200) ?? throw new UserError($"{i.Number} has no payer.");
        if (!await Db.Contacts.AnyAsync(c => c.Name == payer)) { Db.Contacts.Add(new() { Name = payer, NoReminders = i.Grouped }); await Db.SaveChangesAsync(); }
        var department = await DepartmentAsync(i.Department); var date = await OpenDateAsync(i.Date);
        var id = await documents.SaveAsync(null, new(DocType.Invoice, i.Number, null, payer, date, i.Due < date ? date : i.Due, null, null, false, [.. i.Lines.Select(l => new DocumentLineInput(l.Description, l.Quantity, l.UnitPrice, s.IncomeAccountId, l.Tax, department))], true, null, null));
        var total = (await Db.Documents.FindAsync(id))!.Total;
        if (total != i.Total) throw new UserError($"{i.Number} comes to {total / 100m:N2} here but {i.Total / 100m:N2} in {feed!.Name}, so it wasn't posted. Check the GST rate in Settings.");
        link.DocumentId = id;
    }

    private async Task<int?> DepartmentAsync(string? name)
    {
        name = Ledger.Trim(name, 100); if (name is null) return null;
        var d = (await Db.Departments.ToListAsync()).Find(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (d is null) { Db.Departments.Add(d = new() { Name = name }); await Db.SaveChangesAsync(); }
        return d.Id;
    }

    private async Task UndoAsync(SourceLink link, FeedInvoice i)
    {
        link.Undone = true; if (link.DocumentId is not { } id) return;
        var d = (await Db.Documents.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id))!; if (d.Status == DocStatus.Void) return;
        if (d.Paid != 0) throw new UserError($"{i.Number} was voided in {feed!.Name} but has payments or credits here. Void those first.");
        if ((await ctx.CompanyAsync()).LockDate is not { } l || d.Date > l) { await documents.VoidAsync(id); return; }
        await CreditAsync(d, d.Total, null, await ctx.TodayAsync());
    }

    /// <summary>Makes a credit note against a posted invoice, splitting the amount the way the invoice is split between accounts, departments and GST.</summary>
    private async Task<int> CreditAsync(Document d, long amount, string? number, DateOnly date)
    {
        var groups = d.Lines.GroupBy(l => new { l.AccountId, l.Tax, l.DepartmentId }).Select(g => (g.Key, Gross: g.Sum(l => l.Net + l.Gst))).Where(g => g.Gross != 0).ToList(); var lines = new List<DocumentLineInput>(); long run = 0, done = 0;
        foreach (var (key, gross) in groups)
        {
            // Shares are taken from the running total, so they always add up to exactly the amount.
            run += gross; var upTo = Money.Share(amount, run, d.Total); if (upTo != done) lines.Add(new("Credit", 1, (upTo - done) / 100m, key.AccountId, key.Tax, key.DepartmentId)); done = upTo;
        }
        return await documents.SaveAsync(null, new(DocType.CreditNote, number, d.ContactId, null, date, date, null, null, true, lines, true, null, null, d.Id));
    }

    private async Task PaymentAsync(SourceLink link, FeedPayment p, int docId, FeedSettings s)
    {
        var d = await Db.Documents.Include(x => x.Lines).Include(x => x.Payments).Include(x => x.Contact).FirstAsync(x => x.Id == docId); if (d.Status == DocStatus.Void) throw new UserError($"{d.Number} has been voided here, so its payment can't be posted.");
        var date = await OpenDateAsync(p.Date);
        if (p.Kind == FeedMoney.Credit)
        {
            if (await Db.Documents.AsNoTracking().FirstOrDefaultAsync(x => x.Type == DocType.CreditNote && x.Number == p.CreditNumber && x.Status != DocStatus.Void) is { } there)
            {
                if (there.Status == DocStatus.Draft || there.Total != p.Amount) throw new UserError($"Credit note {p.CreditNumber} is already here {(there.Status == DocStatus.Draft ? "as a draft" : "for a different amount")}.");
                link.DocumentId = there.Id; link.WasThere = true; return;
            }
            if (p.Amount > d.Total - d.Paid) throw new UserError($"Credit note {p.CreditNumber} is for more than is still owing on {d.Number}.");
            link.DocumentId = await CreditAsync(d, p.Amount, p.CreditNumber, date < d.Date ? d.Date : date); return;
        }
        // A payment typed in here, or matched from the bank, that the host has now told us about too.
        var loose = d.Payments.Where(x => x.Amount == p.Amount && !Db.SourceLinks.Any(l => l.JournalEntryId == x.JournalEntryId) && !Db.Entries.Any(e => e.Id == x.JournalEntryId && e.Source == EntrySource.Credit)).OrderBy(x => Math.Abs(x.Date.DayNumber - p.Date.DayNumber)).FirstOrDefault();
        if (loose is not null && (Math.Abs(loose.Date.DayNumber - p.Date.DayNumber) <= 14 || p.Amount > d.Total - d.Paid)) { link.JournalEntryId = loose.JournalEntryId; link.WasThere = true; return; }
        if (p.Amount > d.Total - d.Paid) throw new UserError($"A payment of {p.Amount / 100m:N2} on {d.Number} is more than is still owing here.");
        link.JournalEntryId = (await documents.PostPaymentAsync(docId, new(date, p.Kind == FeedMoney.Takings ? s.TakingsAccountId : s.BankAccountId, p.Amount), null, true)).Id;
    }
}
