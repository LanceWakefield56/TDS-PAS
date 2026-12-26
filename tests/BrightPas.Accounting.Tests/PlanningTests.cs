using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public class PlanningTests
{
    private static readonly DateOnly Year = new(2026, 4, 1);
    private static long Cell(Report r, string label, int column) => r.Sections.SelectMany(s => s.Rows).Single(x => x.Label == label).Values[column];

    [Fact]
    public async Task Budget_against_actual_counts_part_months_by_the_day_and_says_what_is_better()
    {
        await using var t = await TestBooks.NewAsync(); await t.Doc(DocType.Invoice, 1000m, new(2026, 4, 10)); await t.Doc(DocType.Bill, 300m, new(2026, 5, 3), "469", "B1");
        await t.Budgets.SaveAsync(new(Year, [new(t.Acc["200"], [.. Enumerable.Repeat(90_000L, 12)]), new(t.Acc["469"], [.. Enumerable.Repeat(31_000L, 12)])]));
        var r = await t.Budgets.ReportAsync(Year, new(2026, 5, 10)); Assert.Equal(["Actual", "Budget", "Better (worse)"], r.Columns);
        Assert.Equal(100_000, Cell(r, "Sales", 0)); Assert.Equal(90_000 + 29_032, Cell(r, "Sales", 1)); Assert.Equal(-19_032, Cell(r, "Sales", 2)); // 10 of May's 31 days
        Assert.Equal(30_000, Cell(r, "Rent", 0)); Assert.Equal(41_000, Cell(r, "Rent", 1)); Assert.Equal(11_000, Cell(r, "Rent", 2)); Assert.Equal(70_000 - (119_032 - 41_000), Cell(r, "Net profit", 2));
    }

    [Fact]
    public async Task Last_years_figures_can_start_a_budget_and_zeros_clear_it()
    {
        await using var t = await TestBooks.NewAsync(); await t.Doc(DocType.Invoice, 1000m, new(2025, 6, 10)); await t.Doc(DocType.Bill, 200m, new(2025, 12, 3), "469", "B1");
        var fill = await t.Budgets.FromLastYearAsync(Year, 10m); Assert.Equal(110_000, fill.Single(x => x.AccountId == t.Acc["200"]).Months[2]); Assert.Equal(22_000, fill.Single(x => x.AccountId == t.Acc["469"]).Months[8]);
        await t.Budgets.SaveAsync(new(Year, fill)); Assert.Equal(2, await t.Db.Budgets.CountAsync()); Assert.Equal(110_000, (await t.Budgets.ReadAsync(Year)).Single(x => x.AccountId == t.Acc["200"]).Months[2]);
        await t.Budgets.SaveAsync(new(Year, [new(t.Acc["200"], new long[12])])); Assert.Equal(1, await t.Db.Budgets.CountAsync());
        await Assert.ThrowsAsync<UserError>(() => t.Budgets.SaveAsync(new(Year, [new(t.BankId, new long[12])]))); await Assert.ThrowsAsync<UserError>(() => t.Budgets.SaveAsync(new(Year.AddDays(3), [])));
    }

    [Fact]
    public async Task Profit_by_department_adds_up_to_the_whole()
    {
        await using var t = await TestBooks.NewAsync(); t.Db.Departments.AddRange(new Department { Name = "Theatre 1" }, new Department { Name = "Theatre 2" }); await t.Db.SaveChangesAsync(); var d = await t.Db.Departments.OrderBy(x => x.Name).Select(x => x.Id).ToListAsync(); var on = new DateOnly(2026, 5, 10);
        await t.Docs.SaveAsync(null, new(DocType.Invoice, null, null, "Acme", on, on, null, null, false, [new("a", 1, 100, t.Acc["200"], TaxCode.Gst, d[0]), new("b", 1, 50, t.Acc["200"], TaxCode.Gst, d[1]), new("c", 1, 7, t.Acc["200"], TaxCode.Gst)], true, null, null));
        await t.Ledger.MoneyAsync(new(on, "Gas", null, t.BankId, -2_300, t.Acc["445"], TaxCode.Gst, null, null, null, d[0]));
        var r = await t.Reports.ByDepartmentAsync(new(2026, 5, 1), new(2026, 5, 31)); Assert.Equal(["Theatre 1", "Theatre 2", "None", "Total"], r.Columns); Assert.Equal([8_000, 5_000, 700, 13_700], r.Sections[^1].Rows[0].Values);
        await Assert.ThrowsAsync<UserError>(() => t.Ledger.MoneyAsync(new(on, "Gas", null, t.BankId, -2_300, t.Acc["445"], TaxCode.Gst, null, null, null, 999)));
    }
}
