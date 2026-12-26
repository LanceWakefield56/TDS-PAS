using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public class AssetTests
{
    private static AssetInput Scope(TestBooks t, DepreciationMethod method = DepreciationMethod.DiminishingValue, decimal rate = 40m, DateOnly? bought = null, long cost = 1_200_000, long residual = 0) =>
        new("Endoscope", "E1", null, null, null, bought ?? new(2026, 2, 17), cost, residual, method, rate, t.Acc["710"], t.Acc["711"], t.Acc["416"], 0, null);
    private static DateOnly End(int year, int month) => new DateOnly(year, month, 1).AddMonths(1).AddDays(-1);

    [Fact]
    public async Task Diminishing_value_uses_the_book_value_at_the_start_of_the_year()
    {
        await using var t = await TestBooks.NewAsync(); await t.Assets.SaveAsync(null, Scope(t)); await t.Assets.DepreciateAsync(End(2026, 5));
        // February and March on 12,000; then a new financial year on 11,200.
        Assert.Equal([40_000, 40_000, 37_333, 37_334], await t.Db.Depreciation.OrderBy(d => d.Month).Select(d => d.Amount).ToListAsync()); Assert.Equal(154_667, await t.Balance("416")); Assert.Equal(-154_667, await t.Balance("711")); await t.CheckBalanced();
        Assert.Equal(0, await t.Assets.DepreciateAsync(End(2026, 5))); var row = Assert.Single(await t.Assets.ListAsync()); Assert.Equal(1_200_000 - 154_667, row.BookValue);
    }

    [Fact]
    public async Task Straight_line_stops_at_what_it_will_still_be_worth()
    {
        await using var t = await TestBooks.NewAsync(); await t.Assets.SaveAsync(null, Scope(t, DepreciationMethod.StraightLine, 100m, new(2025, 5, 1), 120_000, 15_000)); await t.Assets.DepreciateAsync(End(2026, 5)); var months = await t.Db.Depreciation.OrderBy(d => d.Month).Select(d => d.Amount).ToListAsync();
        Assert.Equal(11, months.Count); Assert.Equal(105_000, months.Sum()); Assert.Equal(5_000, months[^1]);
    }

    [Fact]
    public async Task An_asset_brought_in_part_way_carries_on_from_there()
    {
        await using var t = await TestBooks.NewAsync(); await t.Assets.SaveAsync(null, Scope(t, bought: new(2023, 1, 1)) with { OpeningDepreciation = 600_000, DepreciatedTo = End(2026, 3) }); await t.Assets.DepreciateAsync(End(2026, 4)); Assert.Equal(20_000, await t.Balance("416"));
        await t.Assets.SaveAsync(null, Scope(t, DepreciationMethod.None)); Assert.Equal(1, await t.Assets.DepreciateAsync(End(2026, 5))); Assert.Equal(40_000, await t.Balance("416"));
    }

    [Fact]
    public async Task The_last_month_can_be_undone_but_not_from_the_journal()
    {
        await using var t = await TestBooks.NewAsync(); var id = await t.Assets.SaveAsync(null, Scope(t)); await t.Assets.DepreciateAsync(End(2026, 4)); var last = await t.Db.Entries.OrderByDescending(e => e.Date).FirstAsync(); await Assert.ThrowsAsync<UserError>(() => t.Ledger.VoidAsync(last.Id));
        await t.Assets.UndoMonthAsync(); Assert.Equal(80_000, await t.Balance("416")); Assert.Equal(End(2026, 3), (await t.Db.Assets.AsNoTracking().SingleAsync()).DepreciatedTo);
        await t.Assets.UndoMonthAsync(); await t.Assets.UndoMonthAsync(); Assert.Equal(0, await t.Balance("416")); Assert.Null((await t.Db.Assets.AsNoTracking().SingleAsync()).DepreciatedTo); await Assert.ThrowsAsync<UserError>(() => t.Assets.UndoMonthAsync()); await t.Assets.DeleteAsync(id); Assert.Equal(0, await t.Db.Assets.CountAsync());
    }

    [Fact]
    public async Task Selling_one_takes_it_off_the_books_and_shows_the_gain()
    {
        await using var t = await TestBooks.NewAsync(); await t.Doc(DocType.Bill, 12_000m, new(2026, 2, 17), "710", "B1"); var id = await t.Assets.SaveAsync(null, Scope(t)); await t.Assets.DisposeAsync(id, new(2026, 4, 20)); t.Acc["AS"] = await t.Db.Accounts.Where(a => a.SystemKey == SystemAccounts.AssetSales).Select(a => a.Id).SingleAsync();
        // Depreciated to the end of March, the month before it went.
        Assert.Equal(80_000, await t.Balance("416")); Assert.Equal(0, await t.Balance("710")); Assert.Equal(0, await t.Balance("711")); Assert.Equal(1_120_000, await t.Balance("AS")); await t.CheckBalanced(); Assert.Equal(0, await t.Assets.DepreciateAsync(End(2026, 5)));
        await Assert.ThrowsAsync<UserError>(() => t.Assets.DisposeAsync(id, new(2026, 4, 20))); await t.Assets.UndoDisposalAsync(id); Assert.Equal(1_200_000, await t.Balance("710")); Assert.Equal(0, await t.Balance("AS")); await t.Assets.DepreciateAsync(End(2026, 5)); await Assert.ThrowsAsync<UserError>(() => t.Assets.DisposeAsync(id, new(2026, 4, 20)));
    }

    [Fact]
    public async Task Bad_details_are_refused_and_figures_are_fixed_once_depreciated()
    {
        await using var t = await TestBooks.NewAsync(); var ok = Scope(t); foreach (var bad in new[] { ok with { Name = " " }, ok with { Cost = 0 }, ok with { Residual = 1_200_001 }, ok with { Rate = 0 }, ok with { Rate = 101 }, ok with { CostAccountId = t.Acc["200"] }, ok with { ExpenseAccountId = t.Acc["710"] }, ok with { AccumulatedAccountId = ok.CostAccountId }, ok with { OpeningDepreciation = 5 }, ok with { DepreciatedTo = new(2026, 3, 15), OpeningDepreciation = 5 } }) await Assert.ThrowsAsync<UserError>(() => t.Assets.SaveAsync(null, bad));
        var id = await t.Assets.SaveAsync(null, ok); await t.Assets.DepreciateAsync(End(2026, 2)); await Assert.ThrowsAsync<UserError>(() => t.Assets.SaveAsync(id, ok with { Cost = 5_000 })); await Assert.ThrowsAsync<UserError>(() => t.Assets.DeleteAsync(id)); await t.Assets.SaveAsync(id, ok with { Rate = 20m, Name = "Scope 2" }); await t.Assets.DepreciateAsync(End(2026, 3)); Assert.Equal([40_000, 20_000], await t.Db.Depreciation.OrderBy(d => d.Month).Select(d => d.Amount).ToListAsync());
        await Assert.ThrowsAsync<UserError>(() => t.Assets.DepreciateAsync(End(2026, 7)));
    }

    [Fact]
    public async Task Assets_come_in_from_a_spreadsheet()
    {
        await using var t = await TestBooks.NewAsync(); const string csv = "Name,Number,Purchase date,Cost,Rate,Method,Depreciation so far,Depreciated to\nTheatre table,T1,1/05/2024,\"20,000.00\",20,DV,5000,31/03/2026\nBad one,T2,,100,20,DV,,\nLand,T3,1/01/2020,500000,,None,,\n";
        var r = await t.Assets.ImportAsync(csv); Assert.Equal((2, 1), (r.Added, r.Problems.Count)); var a = (await t.Assets.ListAsync()).Single(x => x.Number == "T1"); Assert.Equal(1_500_000, a.BookValue); Assert.Equal(2, (await t.Assets.ImportAsync(csv)).Skipped);
    }

    [Fact]
    public async Task Importing_nothing_is_refused_politely() { await using var t = await TestBooks.NewAsync(); foreach (var text in new[] { null, "" }) await Assert.ThrowsAsync<UserError>(() => t.Assets.ImportAsync(text)); }
}
