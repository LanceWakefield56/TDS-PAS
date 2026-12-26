using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>A repeating invoice or bill as typed. In a line's description, {month} becomes the month it is for, such as June 2026.</summary>
public sealed record RepeatingInput(DocType Type, int? ContactId, string? ContactName, string? Reference, string? Notes, bool AmountsIncludeGst, Frequency Frequency, DateOnly StartDate, DateOnly? EndDate, DueRule DueRule, int DueDays, RepeatAction Action, bool Paused, List<DocumentLineInput> Lines);

/// <summary>Invoices and bills that make themselves on their day, such as rent.</summary>
public sealed class Repeating(BooksContext ctx, Documents documents, Mailer mailer)
{
    /// <summary>The most one of them can make in a run, so a wrong start date can't fill the books.</summary>
    private const int MostAtOnce = 60;
    private BooksDb Db => ctx.Db;

    /// <summary>Saves a new or changed one. The first date is today or later. A new first date or frequency starts again from that date, and ones missed while it was paused are skipped.</summary>
    public Task<int> SaveAsync(int? id, RepeatingInput i) => ctx.AtomicAsync(async () =>
    {
        var today = await ctx.TodayAsync();
        if (i.Type is not (DocType.Invoice or DocType.Bill)) throw new UserError("Only invoices and bills can repeat.");
        if (i.Frequency == Frequency.Once) throw new UserError("Choose how often it repeats.");
        if (i.EndDate < i.StartDate) throw new UserError("The last date is before the first.");
        if (i.DueRule == DueRule.DayOfNextMonth ? i.DueDays is < 1 or > 31 : i.DueDays is < 0 or > 365) throw new UserError("Check when it is due.");
        if (i.Action == RepeatAction.ApproveAndEmail && i.Type != DocType.Invoice) throw new UserError("Only invoices can be emailed.");
        if (i.Lines is null || i.Lines.Count == 0) throw new UserError("Add at least one line.");
        if (i.Lines.Any(l => l.AccountId == 0)) throw new UserError("Choose an account for every line.");
        if (i.Lines.Sum(l => l.Quantity * l.UnitPrice) <= 0) throw new UserError("The total must be more than zero.");
        await Documents.CheckDepartmentsAsync(Db, i.Lines.Select(l => l.DepartmentId));
        var contact = await documents.ContactAsync(i.ContactId, i.ContactName);
        var r = id is { } e ? await Db.Repeating.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == e) ?? throw new UserError("That no longer exists.") : null;
        if (r is null || r.StartDate != i.StartDate || r.Frequency != i.Frequency)
        {
            if (i.StartDate < today) throw new UserError("Choose today or later for the first one. Add earlier ones by hand.");
            if (r is null) Db.Repeating.Add(r = new());
            r.NextDate = i.StartDate;
        }
        else if (r.Paused && !i.Paused && r.NextDate < today) r.NextDate = Next(i.StartDate, i.Frequency, today.AddDays(-1));
        if (r.Lines.Count > 0) { Db.RepeatingLines.RemoveRange(r.Lines); r.Lines.Clear(); }
        r.Type = i.Type; r.Contact = contact; r.Reference = Ledger.Trim(i.Reference, 200); r.Notes = Ledger.Trim(i.Notes, 2000); r.AmountsIncludeGst = i.AmountsIncludeGst; r.Frequency = i.Frequency; r.StartDate = i.StartDate; r.EndDate = i.EndDate;
        r.DueRule = i.DueRule; r.DueDays = i.DueDays; r.Action = i.Action; r.Paused = i.Paused; r.ChangedBy = ctx.User; r.Problem = null;
        r.Lines.AddRange(i.Lines.Select(l => new RepeatingLine { Description = Ledger.Trim(l.Description, 500) ?? "", Quantity = l.Quantity, UnitPrice = l.UnitPrice, AccountId = l.AccountId, Tax = l.Tax, DepartmentId = l.DepartmentId }));
        ctx.Log($"Repeating {i.Type.Noun()} {(id is null ? "set up" : "changed")}", $"{contact.Name}, {i.Frequency}, next {r.NextDate:yyyy-MM-dd}"); await Db.SaveChangesAsync(); return r.Id;
    });

    public Task DeleteAsync(int id) => ctx.AtomicAsync(async () =>
    {
        var r = await Db.Repeating.Include(x => x.Contact).FirstOrDefaultAsync(x => x.Id == id); if (r is null) return;
        Db.Repeating.Remove(r); ctx.Log($"Repeating {r.Type.Noun()} removed", r.Contact.Name); await Db.SaveChangesAsync();
    });

    /// <summary>The first date after <paramref name="after"/>, counted from the start so that month ends don't drift.</summary>
    public static DateOnly Next(DateOnly start, Frequency every, DateOnly after) =>
        ForecastEngine.Dates(new() { StartDate = start, Frequency = every }, after, (after > start ? after : start).AddYears(2)).First();

    public static DateOnly Due(DateOnly date, DueRule rule, int days)
    {
        if (rule == DueRule.DaysAfter) return date.AddDays(days);
        var next = new DateOnly(date.Year, date.Month, 1).AddMonths(1); return next.AddDays(Math.Min(days, DateTime.DaysInMonth(next.Year, next.Month)) - 1);
    }

    /// <summary>Makes every invoice and bill whose day has come, including any missed while the app was off. Returns how many were made.</summary>
    public async Task<int> RunAsync(CancellationToken stop = default)
    {
        var today = await ctx.TodayAsync(); var made = 0;
        foreach (var id in await Db.Repeating.AsNoTracking().Where(r => !r.Paused && r.NextDate <= today && (r.EndDate == null || r.NextDate <= r.EndDate)).OrderBy(r => r.NextDate).ThenBy(r => r.Id).Select(r => r.Id).ToListAsync(stop))
            for (var n = 0; n < MostAtOnce && !stop.IsCancellationRequested; n++)
            {
                (int Doc, bool Email)? one;
                try { one = await MakeAsync(id, today); }
                catch (UserError e) { await ProblemAsync(id, e.Message); break; }
                catch (DbUpdateConcurrencyException) { Db.ChangeTracker.Clear(); break; } // Another server made it first.
                if (one is not { } x) break;
                made++; if (x.Email) await EmailAsync(id, x.Doc);
            }
        return made;
    }

    /// <summary>Makes the next one and moves the date on, both or neither. Null when none is due.</summary>
    private Task<(int Doc, bool Email)?> MakeAsync(int id, DateOnly today) => ctx.AtomicAsync<(int, bool)?>(async () =>
    {
        var r = await Db.Repeating.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id); if (r is null || r.Paused || r.NextDate > today || r.NextDate > r.EndDate) return null;
        var date = r.NextDate; var month = date.ToString("MMMM yyyy", DocumentPdf.Culture(await ctx.CompanyAsync()));
        r.NextDate = Next(r.StartDate, r.Frequency, date); r.Problem = null; await Db.SaveChangesAsync();
        var doc = await documents.SaveAsync(null, new(r.Type, null, r.ContactId, null, date, Due(date, r.DueRule, r.DueDays), r.Reference, r.Notes, r.AmountsIncludeGst,
            [.. r.Lines.OrderBy(l => l.Id).Select(l => new DocumentLineInput(l.Description.Replace("{month}", month, StringComparison.OrdinalIgnoreCase), l.Quantity, l.UnitPrice, l.AccountId, l.Tax, l.DepartmentId))], r.Action != RepeatAction.SaveDraft, null, null), r.ChangedBy);
        return (doc, r.Action == RepeatAction.ApproveAndEmail);
    });

    private async Task EmailAsync(int id, int doc)
    {
        try { var e = await mailer.DraftAsync(doc); await mailer.SendAsync(doc, new(e.To, e.Subject, e.Message)); }
        catch (UserError e) { var number = await Db.Documents.Where(d => d.Id == doc).Select(d => d.Number).FirstAsync(); await ProblemAsync(id, $"{number} was made but not emailed. {e.Message}"); }
    }

    private async Task ProblemAsync(int id, string problem)
    {
        Db.ChangeTracker.Clear(); var text = Ledger.Trim(problem, 500); await Db.Repeating.Where(r => r.Id == id).ExecuteUpdateAsync(x => x.SetProperty(r => r.Problem, text));
    }
}
