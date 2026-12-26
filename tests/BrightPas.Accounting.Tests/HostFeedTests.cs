using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public class HostFeedTests
{
    private static readonly DateOnly D = new(2026, 5, 10);
    /// <summary>Stands in for BrightPAS: hands over whatever the test puts in it.</summary>
    public sealed class FakeFeed : IHostFeed
    {
        public List<FeedInvoice> Invoices { get; } = []; public List<FeedPayment> Payments { get; } = [];
        public string Name => "BrightPAS";
        public Task<FeedRecords> ReadAsync(DateOnly start, CancellationToken stop) => Task.FromResult(new FeedRecords([.. Invoices.Where(i => i.Date >= start)], [.. Payments]));
        public FeedInvoice Add(string id, decimal price, string payer = "BrightPAS patients", bool grouped = true, bool gst = true, DateOnly? on = null, string? department = null)
        {
            var i = new FeedInvoice(id, $"INV-{id.PadLeft(6, '0')}", payer, grouped, on ?? D, (on ?? D).AddDays(14), Money.Cents(price) + (gst ? Money.GstOnNet(Money.Cents(price), 1500) : 0), false, [new("FEE1", 1, price, gst ? TaxCode.Gst : TaxCode.None)], department); Invoices.Add(i); return i;
        }
        public void Pay(string id, string invoice, long amount, FeedMoney kind = FeedMoney.Bank, DateOnly? on = null, string? credit = null) => Payments.Add(new(id, invoice, on ?? D.AddDays(1), amount, kind, credit));
        public void Void(string id) { var n = Invoices.FindIndex(i => i.Id == id); Invoices[n] = Invoices[n] with { Void = true }; }
    }

    private static async Task<(TestBooks T, FakeFeed F, HostFeeds S)> StartAsync(GstBasis basis = GstBasis.Invoice)
    {
        var t = await TestBooks.NewAsync(basis); var f = new FakeFeed(); var s = new HostFeeds(t.Ctx, t.Docs, f); await s.SaveAsync(new(true, D.AddDays(-30), t.Acc["200"], t.BankId, null)); t.Acc["095"] = await t.Db.Accounts.Where(a => a.SystemKey == SystemAccounts.Takings).Select(a => a.Id).SingleAsync(); return (t, f, s);
    }
    private static async Task<List<string>> Problems(HostFeeds s) => [.. (await s.StatusAsync()).Problems.Select(p => p.Problem!)];
    private static Task<Document> Doc(TestBooks t, string number) => t.Db.Documents.AsNoTracking().Include(d => d.Contact).Include(d => d.Lines).SingleAsync(d => d.Number == number);

    [Fact]
    public async Task Invoices_and_payments_are_posted_once_to_the_right_accounts()
    {
        var (t, f, s) = await StartAsync(); await using var _ = t; f.Add("1", 100m); f.Add("2", 200m, "Southern Cross", false); f.Pay("a", "1", 11_500, FeedMoney.Takings); f.Pay("b", "2", 20_000);
        await s.RunAsync(); await s.RunAsync();
        Assert.Equal(11_500, await t.Balance("095")); Assert.Equal(20_000, await t.Balance("090")); Assert.Equal(3_000, await t.Balance("610")); Assert.Equal(-30_000, await t.Balance("200")); Assert.Equal(-4_500, await t.Balance("820"));
        Assert.Equal(2, await t.Db.Documents.CountAsync()); Assert.Empty(await Problems(s)); await t.CheckBalanced();
        var own = await Doc(t, "INV-000001"); Assert.Equal("BrightPAS patients", own.Contact.Name); Assert.True(own.Contact.NoReminders); Assert.Null(own.Reference); Assert.Null(own.Notes); Assert.Equal("FEE1", own.Lines.Single().Description);
    }

    [Fact]
    public async Task Nothing_is_posted_until_it_is_turned_on_or_from_before_the_start_date()
    {
        await using var t = await TestBooks.NewAsync(); var f = new FakeFeed(); f.Add("1", 100m); var s = new HostFeeds(t.Ctx, t.Docs, f); await s.RunAsync(); Assert.Equal(0, await t.Db.Documents.CountAsync());
        await s.SaveAsync(new(false, D, t.Acc["200"], t.BankId, null)); await s.RunAsync(); Assert.Equal(0, await t.Db.Documents.CountAsync());
        await s.SaveAsync(new(true, D.AddDays(1), t.Acc["200"], t.BankId, null)); await s.RunAsync(); Assert.Equal(0, await t.Db.Documents.CountAsync());
        await s.SaveAsync(new(true, D, t.Acc["200"], t.BankId, null)); await s.RunAsync(); Assert.Equal(1, await t.Db.Documents.CountAsync()); Assert.Equal(1, await t.Db.Accounts.CountAsync(a => a.SystemKey == SystemAccounts.Takings));
        var none = new HostFeeds(t.Ctx, t.Docs, null); Assert.False((await none.StatusAsync()).Available); await none.RunAsync(); await Assert.ThrowsAsync<UserError>(() => none.SaveAsync(new(true, D, t.Acc["200"], t.BankId, null)));
        await Assert.ThrowsAsync<UserError>(() => s.SaveAsync(new(true, D, t.Acc["453"], t.BankId, null))); await Assert.ThrowsAsync<UserError>(() => s.SaveAsync(new(true, D, t.Acc["200"], t.Acc["200"], null)));
    }

    [Fact]
    public async Task What_was_already_imported_from_the_Xero_file_is_joined_up_and_not_counted_twice()
    {
        var (t, f, s) = await StartAsync(); await using var _ = t; f.Add("1", 100m); f.Pay("a", "1", 5_000); f.Pay("b", "1", 6_500, on: D.AddDays(3));
        const string xero = "*ContactName,*InvoiceNumber,*InvoiceDate,*DueDate,Description,*Quantity,*UnitAmount,*AccountCode,*TaxType\nJ Smith,INV-000001,10/05/2026,24/05/2026,Fee,1,100,200,15% GST on Income\n";
        await t.Import.DocumentsAsync(DocType.Invoice, xero, true); var id = (await Doc(t, "INV-000001")).Id; await t.Docs.PayAsync(id, new(D.AddDays(2), t.BankId, 5_000));
        await s.RunAsync(); Assert.Empty(await Problems(s)); Assert.Equal(1, await t.Db.Documents.CountAsync()); Assert.Equal(11_500, await t.Balance("090")); Assert.Equal(-10_000, await t.Balance("200")); Assert.Equal(11_500, (await Doc(t, "INV-000001")).Paid);
        // And the other way round: importing the file after they were posted adds nothing.
        Assert.Equal(1, (await t.Import.DocumentsAsync(DocType.Invoice, xero, true)).Skipped);
    }

    [Fact]
    public async Task An_invoice_already_here_with_other_figures_or_as_a_draft_is_left_for_a_person()
    {
        var (t, f, s) = await StartAsync(); await using var _ = t; f.Add("1", 100m); f.Add("2", 100m); f.Pay("a", "1", 1_000); await t.Doc(DocType.Invoice, 90m, D, number: "INV-000001");
        var draft = await t.Docs.SaveAsync(null, new(DocType.Invoice, "INV-000002", null, "Acme", D, D, null, null, false, [new("x", 1, 100, t.Acc["200"], TaxCode.Gst)], false, null, null));
        await s.RunAsync(); await s.RunAsync(); var p = await Problems(s); Assert.Equal(2, p.Count); Assert.Contains(p, x => x.Contains("different", StringComparison.Ordinal)); Assert.Contains(p, x => x.Contains("draft", StringComparison.Ordinal)); Assert.Equal(-9_000, await t.Balance("200"));
        await t.Docs.ApproveAsync(draft); await s.RunAsync(); Assert.Single(await Problems(s));
    }

    [Fact]
    public async Task Voids_refunds_and_credit_notes_follow()
    {
        var (t, f, s) = await StartAsync(); await using var _ = t; f.Add("1", 100m); f.Add("2", 100m); f.Pay("a", "2", 11_500, FeedMoney.Takings); await s.RunAsync();
        f.Void("1"); f.Pay("b", "2", -11_500, FeedMoney.Takings, D.AddDays(4)); f.Pay("c", "2", 11_500, FeedMoney.Credit, D.AddDays(4), "CN000001"); await s.RunAsync(); await s.RunAsync();
        Assert.Empty(await Problems(s)); Assert.Equal(DocStatus.Void, (await Doc(t, "INV-000001")).Status); Assert.Equal(0, await t.Balance("095")); Assert.Equal(0, await t.Balance("610")); Assert.Equal(0, await t.Balance("200")); Assert.Equal(0, await t.Balance("820"));
        Assert.Equal(11_500, (await Doc(t, "CN000001")).Paid); await t.CheckBalanced();
        // An invoice voided before it was ever posted leaves nothing behind.
        f.Add("3", 5m); f.Void("3"); await s.RunAsync(); Assert.Equal(3, await t.Db.Documents.CountAsync()); Assert.Empty(await Problems(s));
    }

    [Fact]
    public async Task A_part_credit_on_a_mixed_invoice_takes_off_its_share_of_the_gst()
    {
        var (t, f, s) = await StartAsync(); await using var _ = t; f.Invoices.Add(new("1", "INV-000001", "BrightPAS patients", true, D, D, 21_500, false, [new("A", 1, 100, TaxCode.Gst), new("B", 1, 100, TaxCode.None)], null)); f.Pay("c", "1", 2_150, FeedMoney.Credit, credit: "CN000001"); await s.RunAsync();
        Assert.Empty(await Problems(s)); Assert.Equal(-1_350, await t.Balance("820")); Assert.Equal(19_350, await t.Balance("610")); await t.CheckBalanced();
    }

    [Fact]
    public async Task In_a_locked_period_things_are_dated_the_day_after_the_lock()
    {
        var (t, f, s) = await StartAsync(); await using var _ = t; f.Add("1", 100m); await s.RunAsync(); (await t.Db.Companies.SingleAsync()).LockDate = new(2026, 5, 31); await t.Db.SaveChangesAsync();
        f.Add("2", 10m); f.Pay("a", "2", 1_150); f.Void("1"); await s.RunAsync(); Assert.Empty(await Problems(s)); var late = await Doc(t, "INV-000002"); Assert.Equal(new(2026, 6, 1), late.Date); Assert.Equal(1_150, late.Paid);
        // The voided one can't be taken out of a locked month, so it is credited today instead.
        Assert.Equal(DocStatus.Approved, (await Doc(t, "INV-000001")).Status); Assert.Equal(-1_000, await t.Balance("200")); Assert.Equal(TestBooks.Today, await t.Db.Documents.Where(d => d.Type == DocType.CreditNote).Select(d => d.Date).SingleAsync());
    }

    [Fact]
    public async Task Totals_must_agree_and_a_theatre_becomes_a_department()
    {
        var (t, f, s) = await StartAsync(); await using var _ = t; f.Add("1", 100m, department: "Theatre 1"); f.Add("2", 100m, department: "theatre 1"); f.Invoices.Add(new("3", "INV-000003", "X", false, D, D, 12_000, false, [new("A", 1, 100, TaxCode.Gst)], null)); await s.RunAsync();
        Assert.Contains("120.00", Assert.Single(await Problems(s))); Assert.Equal(2, await t.Db.Documents.CountAsync()); Assert.Equal("Theatre 1", (await t.Db.Departments.SingleAsync()).Name); Assert.Equal(2, await t.Db.Lines.CountAsync(l => l.DepartmentId != null));
    }

    [Fact]
    public async Task Something_voided_here_by_hand_can_be_posted_again_when_asked()
    {
        var (t, f, s) = await StartAsync(); await using var _ = t; f.Add("1", 100m); await s.RunAsync(); await t.Docs.VoidAsync((await Doc(t, "INV-000001")).Id); await s.RunAsync(); Assert.Equal(1, await t.Db.Documents.CountAsync());
        var gone = Assert.Single((await s.StatusAsync()).Problems); await s.AgainAsync(gone.Id); await s.RunAsync(); Assert.Equal(-10_000, await t.Balance("200")); Assert.Empty(await Problems(s));
    }
}
