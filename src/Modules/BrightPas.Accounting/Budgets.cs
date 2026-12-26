using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>Twelve months of budget for one account, in cents, positive for both income and spending.</summary>
public sealed record BudgetRow(int AccountId, long[] Months);
/// <summary>A year of budgets. YearStart is the first day of the financial year. Accounts left out are not changed.</summary>
public sealed record BudgetInput(DateOnly YearStart, List<BudgetRow> Rows);

/// <summary>What is planned for each income and spending account, month by month, and how it is going.</summary>
public sealed class Budgets(BooksContext ctx, Reports reports)
{
    private BooksDb Db => ctx.Db;

    private static DateOnly Checked(DateOnly start) => start.Day == 1 ? start : throw new UserError("A budget year starts on the first of a month.");
    private static int MonthOf(DateOnly start, DateOnly month) => (month.Year - start.Year) * 12 + month.Month - start.Month;

    public async Task<List<BudgetRow>> ReadAsync(DateOnly yearStart)
    {
        var end = Checked(yearStart).AddYears(1);
        return [.. (await Db.Budgets.AsNoTracking().Where(b => b.Month >= yearStart && b.Month < end).ToListAsync()).GroupBy(b => b.AccountId).Select(g => { var m = new long[12]; foreach (var b in g) m[MonthOf(yearStart, b.Month)] = b.Amount; return new BudgetRow(g.Key, m); })];
    }

    public Task SaveAsync(BudgetInput i) => ctx.AtomicAsync(async () =>
    {
        var end = Checked(i.YearStart).AddYears(1); var ids = i.Rows.Select(r => r.AccountId).Distinct().ToList();
        if (ids.Count != i.Rows.Count || i.Rows.Any(r => r.Months is not { Length: 12 } || r.Months.Any(m => Math.Abs(m) > 100_000_000_000))) throw new UserError("Check the amounts.");
        if (await Db.Accounts.CountAsync(a => ids.Contains(a.Id) && (a.Type == AccountType.Income || a.Type == AccountType.CostOfSales || a.Type == AccountType.Expense)) != ids.Count) throw new UserError("Only income and spending accounts have a budget.");
        var old = (await Db.Budgets.Where(b => ids.Contains(b.AccountId) && b.Month >= i.YearStart && b.Month < end).ToListAsync()).ToDictionary(b => (b.AccountId, b.Month));
        foreach (var r in i.Rows) for (var m = 0; m < 12; m++)
            {
                var month = i.YearStart.AddMonths(m); var was = old.GetValueOrDefault((r.AccountId, month));
                if (r.Months[m] == 0) { if (was is not null) Db.Budgets.Remove(was); }
                else if (was is not null) was.Amount = r.Months[m];
                else Db.Budgets.Add(new() { AccountId = r.AccountId, Month = month, Amount = r.Months[m] });
            }
        ctx.Log("Budget changed", $"Year from {i.YearStart:yyyy-MM-dd}, {i.Rows.Count} accounts"); await Db.SaveChangesAsync();
    });

    /// <summary>The year before's actual figures, changed by a percentage and rounded to the dollar, as a starting point. Nothing is saved.</summary>
    public async Task<List<BudgetRow>> FromLastYearAsync(DateOnly yearStart, decimal percent)
    {
        if (percent is < -100 or > 1000) throw new UserError("Check the percentage.");
        DateOnly from = Checked(yearStart).AddYears(-1), to = yearStart.AddDays(-1);
        var rows = await Db.Lines.Where(l => !l.Entry.Voided && l.Entry.Date >= from && l.Entry.Date <= to && (l.Account.Type == AccountType.Income || l.Account.Type == AccountType.CostOfSales || l.Account.Type == AccountType.Expense))
            .GroupBy(l => new { l.AccountId, l.Account.Type, l.Entry.Date.Year, l.Entry.Date.Month }).Select(g => new { g.Key, Sum = g.Sum(l => l.Amount) }).ToListAsync();
        return [.. rows.GroupBy(r => r.Key.AccountId).Select(g =>
        {
            var m = new long[12]; foreach (var r in g) m[MonthOf(from, new(r.Key.Year, r.Key.Month, 1))] = (long)Math.Round((r.Key.Type == AccountType.Income ? -r.Sum : r.Sum) * (1 + percent / 100m) / 100m, 0, MidpointRounding.AwayFromZero) * 100;
            return new BudgetRow(g.Key, m);
        }).Where(r => r.Months.Any(m => m != 0))];
    }

    /// <summary>Actual beside budget. Part months count by the day. The last column is positive when it is better than planned.</summary>
    public async Task<Report> ReportAsync(DateOnly from, DateOnly to)
    {
        if (from > to) throw new UserError("The start date is after the end date.");
        var first = new DateOnly(from.Year, from.Month, 1); var budgets = await Db.Budgets.AsNoTracking().Where(b => b.Month >= first && b.Month <= to).ToListAsync();
        long Part(Budget b)
        {
            var last = b.Month.AddMonths(1).AddDays(-1); var start = from > b.Month ? from : b.Month; var end = to < last ? to : last;
            return Money.Share(b.Amount, end.DayNumber - start.DayNumber + 1, last.DayNumber - b.Month.DayNumber + 1);
        }
        var types = await Db.Accounts.AsNoTracking().ToDictionaryAsync(a => a.Id, a => a.Type);
        // Debits are positive in the books, so planned income is turned round to match.
        var planned = budgets.GroupBy(b => b.AccountId).ToDictionary(g => g.Key, g => (types[g.Key] == AccountType.Income ? -1 : 1) * g.Sum(Part));
        var actual = await reports.SumsAsync(from, to); var better = types.Keys.ToDictionary(id => id, id => actual.GetValueOrDefault(id) - planned.GetValueOrDefault(id));
        var r = await reports.StatementAsync("Budget against actual", $"{from:d MMM yyyy} to {to:d MMM yyyy}", ["Actual", "Budget", "Better (worse)"], [actual, planned, better]);
        // Spending over budget is worse, so that column's sign is turned for the spending sections.
        return r with { Sections = [.. r.Sections.Select(s => s with { Rows = [.. s.Rows.Select(x => IsSpending(s.Title) && x.Label != "Gross profit" ? x with { Values = [x.Values[0], x.Values[1], -x.Values[2]] } : x)] })] };
    }

    private static bool IsSpending(string section) => section is "Cost of sales" or "Expenses";
}
