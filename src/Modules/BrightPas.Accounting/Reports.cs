using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>One row of a report, with a value (cents) for each column. AccountId lets the user open the transactions behind it.</summary>
public sealed record ReportRow(string Label, int? AccountId, long[] Values, string Style = "");
/// <summary>A titled group of rows, such as Income.</summary>
public sealed record ReportSection(string Title, List<ReportRow> Rows);
/// <summary>A report ready to show, print or save as CSV.</summary>
public sealed record Report(string Title, string Period, string[] Columns, List<ReportSection> Sections);
/// <summary>One transaction in an account, with the balance after it. Cents, debits positive.</summary>
public sealed record LedgerRow(DateOnly Date, string Description, string? Reference, long Amount, long Balance, int EntryId);
/// <summary>What one contact owes, or is owed, by how late it is. Cents.</summary>
public sealed record AgedRow(int ContactId, string Name, long Current, long Days30, long Days60, long Days90, long Older, long Total);

/// <summary>Profit and loss, balance sheet, trial balance, account transactions and aged balances. They only read the books.</summary>
public sealed class Reports(BooksContext ctx)
{
    private BooksDb Db => ctx.Db;

    /// <summary>What each account adds up to between two dates, debits positive.</summary>
    internal async Task<Dictionary<int, long>> SumsAsync(DateOnly? from, DateOnly to) =>
        await Db.Lines.Where(l => !l.Entry.Voided && l.Entry.Date <= to && (from == null || l.Entry.Date >= from)).GroupBy(l => l.AccountId).Select(g => new { g.Key, Sum = g.Sum(l => l.Amount) }).ToDictionaryAsync(x => x.Key, x => x.Sum);

    public static DateOnly YearStart(DateOnly date, int yearEndMonth)
    {
        var start = new DateOnly(date.Year, yearEndMonth, 1).AddMonths(1);
        return start > date ? start.AddYears(-1) : start;
    }

    /// <summary>Profit and loss, one column per period given.</summary>
    public async Task<Report> ProfitAndLossAsync(IReadOnlyList<(DateOnly From, DateOnly To, string Label)> periods)
    {
        if (periods.Count is 0 or > 24) throw new UserError("Choose between 1 and 24 columns.");
        if (periods.Any(p => p.From > p.To)) throw new UserError("The start date is after the end date.");
        var sums = new List<Dictionary<int, long>>();
        foreach (var p in periods) sums.Add(await SumsAsync(p.From, p.To));
        return await StatementAsync("Profit and loss", $"{periods[^1].From:d MMM yyyy} to {periods[^1].To:d MMM yyyy}", [.. periods.Select(p => p.Label)], sums);
    }

    /// <summary>Profit and loss between two dates with a column for each department, one for lines without a department, and the total.</summary>
    public async Task<Report> ByDepartmentAsync(DateOnly from, DateOnly to)
    {
        if (from > to) throw new UserError("The start date is after the end date.");
        const int most = 20; // Columns, before the smaller ones are put together.
        var sums = await Db.Lines.Where(l => !l.Entry.Voided && l.Entry.Date >= from && l.Entry.Date <= to && (l.Account.Type == AccountType.Income || l.Account.Type == AccountType.CostOfSales || l.Account.Type == AccountType.Expense))
            .GroupBy(l => new { l.DepartmentId, l.AccountId }).Select(g => new { g.Key.DepartmentId, g.Key.AccountId, Sum = g.Sum(l => l.Amount) }).ToListAsync();
        var names = await Db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.Name); var used = sums.Where(s => s.DepartmentId != null).GroupBy(s => s.DepartmentId!.Value).OrderByDescending(g => g.Sum(s => Math.Abs(s.Sum))).Select(g => g.Key).ToList();
        var shown = used.Take(most).OrderBy(d => names[d], StringComparer.OrdinalIgnoreCase).ToList(); var columns = new List<(string, Dictionary<int, long>)>();
        Dictionary<int, long> Where(Func<int?, bool> which) => sums.Where(s => which(s.DepartmentId)).GroupBy(s => s.AccountId).ToDictionary(g => g.Key, g => g.Sum(s => s.Sum));
        foreach (var d in shown) columns.Add((names[d], Where(x => x == d)));
        if (used.Count > most) columns.Add(("Others", Where(x => x is { } v && !shown.Contains(v))));
        columns.Add(("None", Where(x => x is null))); columns.Add(("Total", Where(_ => true)));
        return await StatementAsync("Profit and loss by department", $"{from:d MMM yyyy} to {to:d MMM yyyy}", [.. columns.Select(c => c.Item1)], [.. columns.Select(c => c.Item2)]);
    }

    /// <summary>Lays out income, costs and profit with a column for each set of account sums.</summary>
    internal async Task<Report> StatementAsync(string title, string period, string[] columns, IReadOnlyList<Dictionary<int, long>> sums)
    {
        var accounts = (await Db.Accounts.AsNoTracking().OrderBy(a => a.Code).ToListAsync()).Where(a => Account.IsProfitAndLoss(a.Type)).ToList();
        long[] Values(Account a, int sign) => sums.Select(s => sign * s.GetValueOrDefault(a.Id)).ToArray();
        long[] Total(AccountType t, int sign) => sums.Select(s => accounts.Where(a => a.Type == t).Sum(a => sign * s.GetValueOrDefault(a.Id))).ToArray();
        List<ReportRow> Rows(AccountType t, int sign, string total) => [.. accounts.Where(a => a.Type == t).Select(a => new ReportRow(a.Name, a.Id, Values(a, sign))).Where(r => r.Values.Any(v => v != 0)), new(total, null, Total(t, sign), "total")];
        long[] income = Total(AccountType.Income, -1), cost = Total(AccountType.CostOfSales, 1), expense = Total(AccountType.Expense, 1);
        var gross = income.Zip(cost, (a, b) => a - b).ToArray();
        var sections = new List<ReportSection> { new("Income", Rows(AccountType.Income, -1, "Total income")) };
        if (cost.Any(v => v != 0) || accounts.Any(a => a.Type == AccountType.CostOfSales && sums.Any(s => s.ContainsKey(a.Id)))) sections.Add(new("Cost of sales", [.. Rows(AccountType.CostOfSales, 1, "Total cost of sales"), new("Gross profit", null, gross, "total")]));
        sections.Add(new("Expenses", Rows(AccountType.Expense, 1, "Total expenses")));
        sections.Add(new("", [new("Net profit", null, gross.Zip(expense, (a, b) => a - b).ToArray(), "grand")]));
        return new(title, period, columns, sections);
    }

    public async Task<Report> BalanceSheetAsync(DateOnly asAt)
    {
        var company = await ctx.CompanyAsync(); var yearStart = YearStart(asAt, company.YearEndMonth);
        var accounts = await Db.Accounts.AsNoTracking().OrderBy(a => a.Code).ToListAsync();
        var all = await SumsAsync(null, asAt); var prior = await SumsAsync(null, yearStart.AddDays(-1));
        long Profit(Dictionary<int, long> s) => -accounts.Where(a => Account.IsProfitAndLoss(a.Type)).Sum(a => s.GetValueOrDefault(a.Id));
        long priorProfit = Profit(prior), thisYear = Profit(all) - priorProfit;
        List<ReportRow> Rows(int sign, params AccountType[] types) => [.. accounts.Where(a => types.Contains(a.Type)).Select(a => new ReportRow(a.Name, a.Id, [sign * all.GetValueOrDefault(a.Id)])).Where(r => r.Values[0] != 0)];
        static long Sum(List<ReportRow> r) => r.Sum(x => x.Values[0]);
        List<ReportRow> assets = Rows(1, AccountType.Bank, AccountType.CurrentAsset), fixedAssets = Rows(1, AccountType.FixedAsset), current = Rows(-1, AccountType.CurrentLiability), longTerm = Rows(-1, AccountType.LongTermLiability), equity = Rows(-1, AccountType.Equity);
        var retained = accounts.First(a => a.SystemKey == SystemAccounts.RetainedEarnings);
        equity.RemoveAll(r => r.AccountId == retained.Id);
        if (priorProfit - all.GetValueOrDefault(retained.Id) is var re && re != 0) equity.Add(new(retained.Name, retained.Id, [re]));
        equity.Add(new("Current year earnings", null, [thisYear]));
        long totalAssets = Sum(assets) + Sum(fixedAssets), totalLiabilities = Sum(current) + Sum(longTerm), totalEquity = Sum(equity);
        var sections = new List<ReportSection> { new("Bank and current assets", [.. assets, new("Total current assets", null, [Sum(assets)], "total")]) };
        if (fixedAssets.Count > 0) sections.Add(new("Fixed assets", [.. fixedAssets, new("Total fixed assets", null, [Sum(fixedAssets)], "total")]));
        sections.Add(new("", [new("Total assets", null, [totalAssets], "grand")]));
        sections.Add(new("Current liabilities", [.. current, new("Total current liabilities", null, [Sum(current)], "total")]));
        if (longTerm.Count > 0) sections.Add(new("Long-term liabilities", [.. longTerm, new("Total long-term liabilities", null, [Sum(longTerm)], "total")]));
        sections.Add(new("", [new("Total liabilities", null, [totalLiabilities], "total"), new("Net assets", null, [totalAssets - totalLiabilities], "grand")]));
        sections.Add(new("Equity", [.. equity, new("Total equity", null, [totalEquity], "grand")]));
        return new("Balance sheet", $"As at {asAt:d MMM yyyy}", [asAt.ToString("d MMM yyyy")], sections);
    }

    public async Task<Report> TrialBalanceAsync(DateOnly asAt)
    {
        var sums = await SumsAsync(null, asAt);
        var rows = (await Db.Accounts.AsNoTracking().OrderBy(a => a.Code).ToListAsync()).Where(a => sums.GetValueOrDefault(a.Id) != 0)
            .Select(a => new ReportRow($"{a.Code} {a.Name}", a.Id, [Math.Max(0, sums[a.Id]), Math.Max(0, -sums[a.Id])])).ToList();
        rows.Add(new("Total", null, [rows.Sum(r => r.Values[0]), rows.Sum(r => r.Values[1])], "grand"));
        return new("Trial balance", $"As at {asAt:d MMM yyyy}, balances since the books began", ["Debit", "Credit"], [new("", rows)]);
    }

    public async Task<(string Account, long Opening, List<LedgerRow> Rows, long Closing)> AccountAsync(int id, DateOnly from, DateOnly to)
    {
        var a = await Db.Accounts.FindAsync(id) ?? throw new UserError("That account no longer exists.");
        var opening = await Db.Lines.Where(l => l.AccountId == id && !l.Entry.Voided && l.Entry.Date < from).SumAsync(l => l.Amount);
        var lines = await Db.Lines.AsNoTracking().Where(l => l.AccountId == id && !l.Entry.Voided && l.Entry.Date >= from && l.Entry.Date <= to)
            .OrderBy(l => l.Entry.Date).ThenBy(l => l.JournalEntryId).ThenBy(l => l.Id).Select(l => new { l.Entry.Date, l.Entry.Description, l.Memo, l.Entry.Reference, l.Amount, l.JournalEntryId }).ToListAsync();
        var running = opening;
        var rows = lines.Select(l => new LedgerRow(l.Date, string.IsNullOrEmpty(l.Memo) ? l.Description : $"{l.Description}: {l.Memo}", l.Reference, l.Amount, running += l.Amount, l.JournalEntryId)).ToList();
        return ($"{a.Code} {a.Name}", opening, rows, running);
    }

    public async Task<List<AgedRow>> AgedAsync(DocType type, DateOnly asAt)
    {
        var credit = type.Opposite();
        var docs = await Db.Documents.AsNoTracking().Where(d => (d.Type == type || d.Type == credit) && d.Status == DocStatus.Approved && d.Date <= asAt)
            .Select(d => new { d.Type, d.ContactId, d.Contact.Name, d.DueDate, Owing = d.Total - (d.Payments.Where(p => p.Date <= asAt).Sum(p => (long?)p.Amount) ?? 0) }).ToListAsync();
        // Credits not used yet come off the total. They are never late, so they sit in the first column.
        return docs.Select(d => d.Type == type ? d : d with { DueDate = asAt, Owing = -d.Owing }).Where(d => d.Owing != 0).GroupBy(d => new { d.ContactId, d.Name }).Select(g =>
        {
            long Bucket(int min, int max) => g.Where(d => asAt.DayNumber - d.DueDate.DayNumber is var n && n >= min && n <= max).Sum(d => d.Owing);
            return new AgedRow(g.Key.ContactId, g.Key.Name, Bucket(int.MinValue, 0), Bucket(1, 30), Bucket(31, 60), Bucket(61, 90), Bucket(91, int.MaxValue), g.Sum(d => d.Owing));
        }).OrderByDescending(r => r.Total).ToList();
    }
}
