using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public class RepeatingTests
{
    private static readonly DateOnly Today = TestBooks.Today;
    private static RepeatingInput Rent(TestBooks t, DateOnly start, RepeatAction action = RepeatAction.Approve, Frequency every = Frequency.Monthly, DateOnly? end = null, string who = "Acme", DocType type = DocType.Bill) =>
        new(type, null, who, "Lease", null, false, every, start, end, DueRule.DayOfNextMonth, 20, action, false, [new("Rent for {month}", 1, 1000m, t.Acc[type == DocType.Bill ? "469" : "200"], TaxCode.Gst)]);
    private static async Task MoveTo(TestBooks t, DateOnly day) { t.Clock.Now = new(day.ToDateTime(new(0, 0)), TimeSpan.Zero); await Task.CompletedTask; }

    [Fact]
    public async Task It_makes_each_one_on_its_day_once_and_catches_up_after_a_gap()
    {
        await using var t = await TestBooks.NewAsync(); var id = await t.Repeating.SaveAsync(null, Rent(t, Today)); await t.Repeating.RunAsync(); await t.Repeating.RunAsync();
        var d = await t.Db.Documents.AsNoTracking().Include(x => x.Lines).SingleAsync(); Assert.Equal((DocStatus.Approved, Today, new DateOnly(2026, 7, 20)), (d.Status, d.Date, d.DueDate)); Assert.Equal("Rent for June 2026", d.Lines[0].Description);
        await MoveTo(t, new(2026, 9, 1)); await t.Repeating.RunAsync(); Assert.Equal([new(2026, 6, 15), new(2026, 7, 15), new(2026, 8, 15)], await t.Db.Documents.OrderBy(x => x.Date).Select(x => x.Date).ToListAsync()); Assert.Equal(new(2026, 9, 15), (await t.Db.Repeating.AsNoTracking().SingleAsync(r => r.Id == id)).NextDate);
    }

    [Fact]
    public async Task The_31st_goes_back_to_the_31st_after_a_short_month_and_it_stops_at_the_end_date()
    {
        await using var t = await TestBooks.NewAsync(); await t.Repeating.SaveAsync(null, Rent(t, new(2026, 8, 31), end: new(2026, 11, 1))); await MoveTo(t, new(2027, 1, 5)); await t.Repeating.RunAsync();
        Assert.Equal([new(2026, 8, 31), new(2026, 9, 30), new(2026, 10, 31)], await t.Db.Documents.OrderBy(x => x.Date).Select(x => x.Date).ToListAsync());
    }

    [Fact]
    public async Task A_paused_one_makes_nothing_and_skips_what_was_missed()
    {
        await using var t = await TestBooks.NewAsync(); var id = await t.Repeating.SaveAsync(null, Rent(t, Today)); await t.Repeating.SaveAsync(id, Rent(t, Today) with { Paused = true }); await MoveTo(t, new(2026, 8, 20)); await t.Repeating.RunAsync(); Assert.Equal(0, await t.Db.Documents.CountAsync());
        await t.Repeating.SaveAsync(id, Rent(t, Today)); await t.Repeating.RunAsync(); Assert.Equal(0, await t.Db.Documents.CountAsync()); Assert.Equal(new(2026, 9, 15), (await t.Db.Repeating.AsNoTracking().SingleAsync()).NextDate);
        await t.Repeating.DeleteAsync(id); Assert.Equal(0, await t.Db.RepeatingLines.CountAsync());
    }

    [Fact]
    public async Task Drafts_wait_locked_books_show_a_problem_and_large_bills_still_need_approval()
    {
        await using var t = await TestBooks.NewAsync(); await t.Repeating.SaveAsync(null, Rent(t, Today, RepeatAction.SaveDraft)); await t.Repeating.RunAsync(); Assert.Equal(DocStatus.Draft, (await t.Db.Documents.AsNoTracking().SingleAsync()).Status);
        var c = await t.Db.Companies.SingleAsync(); c.LockDate = new(2026, 6, 30); await t.Db.SaveChangesAsync(); var second = await t.Repeating.SaveAsync(null, Rent(t, Today)); await t.Repeating.RunAsync(); Assert.Contains("locked", (await t.Db.Repeating.AsNoTracking().SingleAsync(r => r.Id == second)).Problem); Assert.Equal(1, await t.Db.Documents.CountAsync());
        c = await t.Db.Companies.SingleAsync(); c.LockDate = null; c.BillApproval = true; await t.Db.SaveChangesAsync(); await t.Repeating.RunAsync(); Assert.Null((await t.Db.Repeating.AsNoTracking().SingleAsync(r => r.Id == second)).Problem);
        // It is sent in the name of whoever set it up, so that person can't also be the one to approve it.
        var held = await t.Db.Documents.AsNoTracking().OrderBy(d => d.Id).LastAsync(); Assert.Equal((DocStatus.Draft, "Local user"), (held.Status, held.SubmittedBy));
    }

    [Fact]
    public async Task One_that_cannot_be_emailed_is_still_made_and_says_so()
    {
        await using var t = await TestBooks.NewAsync(); await t.Repeating.SaveAsync(null, Rent(t, Today, RepeatAction.ApproveAndEmail, type: DocType.Invoice)); await t.Repeating.RunAsync(); await t.Repeating.RunAsync();
        Assert.Equal(DocStatus.Approved, (await t.Db.Documents.AsNoTracking().SingleAsync()).Status); Assert.Contains("email", (await t.Db.Repeating.AsNoTracking().SingleAsync()).Problem);
    }

    [Fact]
    public async Task Bad_set_ups_are_refused()
    {
        await using var t = await TestBooks.NewAsync(); var ok = Rent(t, Today);
        foreach (var bad in new[] { ok with { StartDate = Today.AddDays(-1) }, ok with { Frequency = Frequency.Once }, ok with { EndDate = Today.AddDays(-1) }, ok with { Lines = [] }, ok with { Type = DocType.CreditNote }, ok with { DueDays = 32 }, ok with { Action = RepeatAction.ApproveAndEmail }, ok with { ContactName = "" } }) await Assert.ThrowsAsync<UserError>(() => t.Repeating.SaveAsync(null, bad));
    }
}
