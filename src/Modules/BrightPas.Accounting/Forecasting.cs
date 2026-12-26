using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>A regular payment found in the bank history, offered as a forecast item.</summary>
public sealed record RecurringSuggestion(string Name, string MatchText, long Amount, Frequency Frequency, DateOnly Next, int Seen, bool IncludesGst);
/// <summary>How the trend was worked out and how well that method did on past months, for the explanation on screen.</summary>
public sealed record MethodNote(string Series, string Model, double Accuracy, double SimpleAccuracy, int Tested, long MonthlyAverage);
/// <summary>Money in, out and the closing balance of a past month, in cents.</summary>
public sealed record HistoryMonth(string Month, long In, long Out, long Closing);
/// <summary>What the Forecast screen gets: the forecast, the chosen what-if beside it, and the notes to show.</summary>
public sealed record ForecastView(ForecastResult Base, ForecastResult? Scenario, List<ItemImpact> Impacts, List<MethodNote> Methods, List<HistoryMonth> History, List<string> Notes, long Buffer, int MonthsOfHistory);

/// <summary>Gathers what the books know and hands it to <see cref="ForecastEngine"/>.</summary>
public sealed class Forecasting(BooksContext ctx, Gst gst)
{
    private BooksDb Db => ctx.Db;
    /// <summary>One bank movement from the books. Usual is false for one-off things that should not teach the trend.</summary>
    private sealed record Movement(DateOnly Date, string Description, EntrySource Source, long Amount, long Gst, bool Usual);

    /// <summary>Works out the forecast for the next months (1 to 18), and beside it the chosen what-if. Usual income and spending come from whole past months; anything already covered by a planned item is left out so it is not counted twice.</summary>
    public async Task<ForecastView> RunAsync(int months, int? scenarioId)
    {
        months = Math.Clamp(months, 1, 18);
        var company = await ctx.CompanyAsync(); var today = await ctx.TodayAsync(); var notes = new List<string>();
        var movements = await MovementsAsync(today);
        var baseItems = await Db.ForecastItems.AsNoTracking().Where(i => i.ScenarioId == null && i.Enabled).ToListAsync();
        var matches = baseItems.Where(i => i.Kind == ForecastKind.Cash && !string.IsNullOrWhiteSpace(i.MatchText)).Select(i => i.MatchText!).ToList();
        var usual = movements.Where(m => m.Usual && !matches.Any(t => TextMatch.Contains(m.Description, t))).ToList();

        var end = today.AddMonths(months); var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var horizon = (end.Year - today.Year) * 12 + end.Month - today.Month + 1;
        // Only whole months teach the trend. A first month that starts part-way, or a last month still missing statements, would read as a slump.
        var firstDate = movements.Count > 0 ? movements.Min(m => m.Date) : today; var start = new DateOnly(firstDate.Year, firstDate.Month, 1); if (firstDate.Day > 7) start = start.AddMonths(1);
        var stop = thisMonth; var latest = movements.Count > 0 ? movements.Max(m => m.Date) : today;
        while (stop > start && latest < stop.AddDays(-12)) stop = stop.AddMonths(-1);
        var gap = (thisMonth.Year - stop.Year) * 12 + thisMonth.Month - stop.Month;
        var count = Math.Max(0, (stop.Year - start.Year) * 12 + stop.Month - start.Month);
        double[] Series(bool incoming) { var s = new double[count]; foreach (var m in usual) if (m.Amount > 0 == incoming && m.Date >= start && m.Date < stop) s[(m.Date.Year - start.Year) * 12 + m.Date.Month - start.Month] += Math.Abs(m.Amount); return s; }
        TrendResult Fit(double[] s) { var t = Trend.Fit(s, horizon + gap); return t with { Forecast = t.Forecast[gap..] }; }
        double[] inSeries = Series(true), outSeries = Series(false); TrendResult inTrend = Fit(inSeries), outTrend = Fit(outSeries);

        if (count == 0) notes.Add("There isn't a full month of bank history yet, so this only includes open invoices, bills and the items you've added. Import some past statements to improve it.");
        else if (count < 6) notes.Add($"Based on only {count} full month{(count == 1 ? "" : "s")} of history. It gets better with six or more, and learns seasonal patterns after two years.");
        var newest = await Db.BankLines.Where(l => l.Date <= today).MaxAsync(l => (DateOnly?)l.Date) is { } imported && imported > latest ? imported : latest;
        if (movements.Count > 0 && newest < today.AddDays(-10)) notes.Add($"The latest bank transaction is from {newest:d MMM yyyy}. Import a newer statement so the starting balance is right.");
        var waiting = await Db.BankLines.CountAsync(l => l.Status == BankLineStatus.New);
        if (waiting > 0) notes.Add($"{waiting} imported bank line{(waiting == 1 ? " is" : "s are")} not coded yet, so not in the starting balance.");

        var opening = await Db.Lines.Where(l => l.Account.Type == AccountType.Bank && !l.Entry.Voided && l.Entry.Date <= today).SumAsync(l => l.Amount);
        var (open, lateBy, lateAll) = await OpenAsync(company, today);
        var recent = usual.Where(m => m.Date >= today.AddMonths(-12)).ToList();
        double GstShare(bool incoming) { var m = recent.Where(x => x.Amount > 0 == incoming).ToList(); double total = m.Sum(x => Math.Abs((double)x.Amount)); return company.GstRegistered && total > 0 ? Math.Clamp(m.Sum(x => Math.Abs((double)x.Gst)) / total, 0, 0.2) : 0; }
        var input = new ForecastInput(today, end, opening, company.CashBuffer, inTrend, outTrend, Shape(recent, true), Shape(recent, false), GstShare(true), GstShare(false), open, lateBy, lateAll, baseItems, await GstDuesAsync(company, today, end), company.GstRegistered ? company.GstRate : 0);

        var result = ForecastEngine.Run(input); ForecastResult? what = null; var impacts = new List<ItemImpact>();
        if (scenarioId is { } sid)
        {
            var items = await Db.ForecastItems.AsNoTracking().Where(i => i.ScenarioId == sid && i.Enabled).ToListAsync();
            var with = input with { Items = [.. baseItems, .. items] };
            what = ForecastEngine.Run(with); impacts = ForecastEngine.Impacts(with, items);
        }
        MethodNote Note(string name, TrendResult t, double[] s) => new(name, t.Model, t.Accuracy, t.SimpleAccuracy, t.Tested, s.Length > 0 ? (long)s[^Math.Min(6, s.Length)..].Average() : 0);
        return new(result, what, impacts, count > 0 ? [Note("Usual income", inTrend, inSeries), Note("Usual spending", outTrend, outSeries)] : [], await HistoryAsync(movements, today, opening), notes, company.CashBuffer, count);
    }

    private async Task<List<Movement>> MovementsAsync(DateOnly today)
    {
        var from = new DateOnly(today.Year, today.Month, 1).AddMonths(-36);
        var entries = await Db.Entries.AsNoTracking().Where(e => !e.Voided && e.Source != EntrySource.Opening && e.Source != EntrySource.Document && e.Date >= from && e.Date <= today && e.Lines.Any(l => l.Account.Type == AccountType.Bank))
            .Select(e => new { e.Id, e.Date, e.Description, e.Source, Lines = e.Lines.Select(l => new { l.Amount, l.TaxAmount, l.Account.Type, l.Account.SystemKey }).ToList() }).ToListAsync();
        var paymentGst = (await Db.Payments.AsNoTracking().Where(p => p.Date >= from && Db.Entries.Any(e => e.Id == p.JournalEntryId && e.Source == EntrySource.Payment)).Select(p => new { p.JournalEntryId, p.Amount, p.Document.Gst, p.Document.Total }).ToListAsync())
            .GroupBy(p => p.JournalEntryId).ToDictionary(g => g.Key, g => g.Sum(p => Money.Share(p.Gst, p.Amount, p.Total))); // One payment run pays many bills.
        var result = new List<Movement>(entries.Count);
        foreach (var e in entries)
        {
            var amount = e.Lines.Where(l => l.Type == AccountType.Bank).Sum(l => l.Amount); var others = e.Lines.Where(l => l.Type != AccountType.Bank).ToList();
            if (amount == 0 || others.Count == 0) continue;
            var main = others.Where(l => l.SystemKey != SystemAccounts.Gst).MaxBy(l => Math.Abs(l.Amount));
            // GST payments are forecast on their own. Buying equipment, borrowing and putting money in are one-offs, not the usual run.
            var isUsual = main is not null && main.Type != AccountType.FixedAsset && !(amount > 0 && (main.Type is AccountType.Equity or AccountType.LongTermLiability));
            result.Add(new(e.Date, e.Description, e.Source, amount, paymentGst.TryGetValue(e.Id, out var g) ? g : others.Sum(l => l.TaxAmount), isUsual));
        }
        return result;
    }

    private async Task<(List<OpenDoc>, Dictionary<int, int[]>, int[])> OpenAsync(Company company, DateOnly today)
    {
        var since = today.AddMonths(-24);
        var paid = await Db.Documents.AsNoTracking().Where(d => d.Type == DocType.Invoice && d.Status == DocStatus.Approved && d.Paid >= d.Total && d.Date >= since)
            .Select(d => new { d.ContactId, d.DueDate, Last = d.Payments.Where(p => Db.Entries.Any(e => e.Id == p.JournalEntryId && e.Source == EntrySource.Payment)).Max(p => (DateOnly?)p.Date) }).ToListAsync();
        var late = paid.Where(p => p.Last != null).Select(p => (p.ContactId, Days: Math.Clamp(p.Last!.Value.DayNumber - p.DueDate.DayNumber, -30, 120))).ToList();
        var by = late.GroupBy(l => l.ContactId).ToDictionary(g => g.Key, g => g.Select(l => l.Days).ToArray()); var all = late.Select(l => l.Days).ToArray();
        var typical = all.Length > 0 ? all.Average() : 0;
        var docs = await Db.Documents.AsNoTracking().Where(d => d.Status == DocStatus.Approved && d.Paid < d.Total).OrderBy(d => d.Id).Select(d => new { d.Type, d.Total, d.Paid, d.Gst, d.DueDate, d.ContactId }).ToListAsync();
        var open = docs.Select(d =>
        {
            // An unused credit is taken to come off that contact's next payment, so it counts as a payment the other way.
            var incoming = d.Type.IsSale(); var owing = (d.Type.IsCredit() ? -1 : 1) * (d.Total - d.Paid);
            var delay = !incoming ? 0 : by.TryGetValue(d.ContactId, out var own) ? (own.Sum() + 3 * typical) / (own.Length + 3) : typical;
            var onPayment = company.GstRegistered && (company.GstBasis == GstBasis.Payments || company.GstBasis == GstBasis.Hybrid && !incoming);
            return new OpenDoc(owing, Money.Share(d.Gst, owing, d.Total), d.DueDate, d.DueDate.AddDays((int)Math.Round(delay)), d.ContactId, incoming, onPayment);
        }).ToList();
        return (open, by, all);
    }

    private async Task<List<GstDue>> GstDuesAsync(Company c, DateOnly today, DateOnly end)
    {
        var dues = new List<GstDue>(); if (!c.GstRegistered) return dues;
        var current = Gst.PeriodFor(today, c); var previous = Gst.PeriodFor(current.From.AddDays(-1), c);
        if (previous.Due >= today.AddDays(-14) && await gst.OwedAsync(previous, today) is var owed && Math.Abs(owed) > 100) dues.Add(new(previous.From, previous.To, previous.Due, owed));
        dues.Add(new(current.From, current.To, current.Due, await gst.OwedAsync(current, today)));
        for (var p = Gst.PeriodFor(current.To.AddDays(1), c); p.From <= end; p = Gst.PeriodFor(p.To.AddDays(1), c)) dues.Add(new(p.From, p.To, p.Due, 0));
        return dues;
    }

    /// <summary>Which days of the month money usually moves on, blended with an even spread.</summary>
    private static double[] Shape(List<Movement> movements, bool incoming)
    {
        var s = new double[31]; foreach (var m in movements) if (m.Amount > 0 == incoming) s[m.Date.Day - 1] += Math.Abs(m.Amount);
        var sum = s.Sum(); return [.. s.Select(v => (sum > 0 ? 0.8 * v / sum : 0) + 0.2 / 31)];
    }

    private async Task<List<HistoryMonth>> HistoryAsync(List<Movement> movements, DateOnly today, long opening)
    {
        var months = new List<HistoryMonth>(); var balance = opening; var month = new DateOnly(today.Year, today.Month, 1);
        var from = month.AddMonths(-12);
        var net = (await Db.Lines.AsNoTracking().Where(l => l.Account.Type == AccountType.Bank && !l.Entry.Voided && l.Entry.Date >= from && l.Entry.Date <= today).Select(l => new { l.Entry.Date, l.Amount }).ToListAsync()).GroupBy(l => (l.Date.Year, l.Date.Month)).ToDictionary(g => g.Key, g => g.Sum(l => l.Amount));
        var first = movements.Count > 0 ? movements.Min(m => m.Date) : today;
        for (var i = 0; i < 12 && month.AddMonths(1) > first; i++, month = month.AddMonths(-1))
        {
            var mine = movements.Where(m => m.Date.Year == month.Year && m.Date.Month == month.Month).ToList();
            months.Insert(0, new(month.ToString("yyyy-MM"), mine.Where(m => m.Amount > 0).Sum(m => m.Amount), -mine.Where(m => m.Amount < 0).Sum(m => m.Amount), balance));
            balance -= net.GetValueOrDefault((month.Year, month.Month));
        }
        return months;
    }

    /// <summary>Finds payments that repeat on a schedule and aren't already planned.</summary>
    public async Task<List<RecurringSuggestion>> RecurringAsync()
    {
        var today = await ctx.TodayAsync();
        var planned = await Db.ForecastItems.AsNoTracking().Where(i => i.MatchText != null && i.ScenarioId == null).Select(i => i.MatchText!).ToListAsync(); var found = new List<RecurringSuggestion>();
        foreach (var g in (await MovementsAsync(today)).Where(m => m.Usual && m.Source != EntrySource.Payment && m.Date >= today.AddMonths(-25)).GroupBy(m => (Key: TextMatch.Key(m.Description), In: m.Amount > 0)))
        {
            if (g.Key.Key.Length < 3 || planned.Any(p => TextMatch.Contains(g.Key.Key, p))) continue;
            var list = g.OrderBy(m => m.Date).ToList(); if (list.Count < 3) continue;
            var gaps = list.Zip(list.Skip(1), (a, b) => b.Date.DayNumber - a.Date.DayNumber).ToList(); var middle = gaps.Order().ElementAt(gaps.Count / 2);
            (Frequency F, int Days, int Slack)? fit = middle switch { >= 6 and <= 8 => (Frequency.Weekly, 7, 2), >= 13 and <= 15 => (Frequency.Fortnightly, 14, 3), >= 27 and <= 33 => (Frequency.Monthly, 30, 5), >= 57 and <= 65 => (Frequency.TwoMonthly, 61, 8), >= 85 and <= 97 => (Frequency.Quarterly, 91, 10), >= 355 and <= 375 => (Frequency.Yearly, 365, 15), _ => null };
            if (fit is not { } f || gaps.Count(x => Math.Abs(x - f.Days) <= f.Slack) < gaps.Count * 0.75) continue;
            var last = list[^1]; if (today.DayNumber - last.Date.DayNumber > f.Days * 1.5) continue;
            var recent = list.TakeLast(6).ToList(); double average = recent.Average(m => m.Amount), spread = Math.Sqrt(recent.Average(m => Math.Pow(m.Amount - average, 2)));
            if (spread > Math.Abs(average) * 0.25) continue;
            var next = ForecastEngine.Dates(new() { StartDate = last.Date, Frequency = f.F }, today, today.AddYears(2)).First();
            found.Add(new(Title(last.Description), g.Key.Key, (long)Math.Round(average), f.F, next, list.Count, last.Gst != 0));
        }
        return [.. found.OrderByDescending(s => Math.Abs(s.Amount))];
    }

    private static string Title(string s) => s.Length > 60 ? s[..60] : s;

    public async Task<int> SaveItemAsync(int? id, ForecastItem i)
    {
        if (string.IsNullOrWhiteSpace(i.Name)) throw new UserError("Enter a name.");
        if (i.Amount == 0) throw new UserError("Enter an amount.");
        if (i.Likelihood is < 0 or > 100) throw new UserError("Likelihood is between 0 and 100 percent.");
        if (i.MaxDelayDays is < 0 or > 730) throw new UserError("The delay can be up to two years.");
        if (i.EndDate < i.StartDate) throw new UserError("The end date is before the start date.");
        if (i.StartDate.Year is < 1990 or > 2100) throw new UserError("Check the date.");
        if (i.Kind != ForecastKind.Cash && Math.Abs(i.Amount) > 1000) throw new UserError("That change is too large.");
        if (i.Kind == ForecastKind.CustomersPayLaterDays && (i.Amount < 0 || i.Low < 0)) throw new UserError("Enter the number of extra days as a positive number.");
        if (i.Low is { } lo && i.High is { } hi && (Math.Abs(i.Amount) < Math.Min(Math.Abs(lo), Math.Abs(hi)) || Math.Abs(i.Amount) > Math.Max(Math.Abs(lo), Math.Abs(hi)))) throw new UserError("The most likely amount should sit between the lowest and highest.");
        if (i.ScenarioId is { } s && !await Db.Scenarios.AnyAsync(x => x.Id == s)) throw new UserError("That what-if no longer exists.");
        ForecastItem t;
        if (id is { } existing) t = await Db.ForecastItems.FindAsync(existing) ?? throw new UserError("That item no longer exists."); else Db.ForecastItems.Add(t = new() { ScenarioId = i.ScenarioId });
        t.Name = Ledger.Trim(i.Name, 200)!; t.Kind = i.Kind; t.Amount = i.Amount; t.Low = i.Low; t.High = i.High; t.StartDate = i.StartDate; t.EndDate = i.EndDate; t.Frequency = i.Frequency; t.Likelihood = i.Likelihood;
        t.MaxDelayDays = i.MaxDelayDays; t.Event = Ledger.Trim(i.Event, 100); t.IncludesGst = i.IncludesGst; t.MatchText = Ledger.Trim(i.MatchText, 200); t.Enabled = i.Enabled;
        await Db.SaveChangesAsync(); return t.Id;
    }
}
