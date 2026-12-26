using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public class CreditTests
{
    private static readonly DateOnly D = new(2026, 5, 10);
    private static async Task<(DocStatus Status, long Paid)> At(TestBooks t, int id) => await t.Db.Documents.AsNoTracking().Where(d => d.Id == id).Select(d => new ValueTuple<DocStatus, long>(d.Status, d.Paid)).SingleAsync();
    private static async Task AgedAgrees(TestBooks t, params DateOnly[] dates)
    {
        foreach (var at in dates) foreach (var (type, code, sign) in new[] { (DocType.Invoice, "610", 1), (DocType.Bill, "800", -1) })
            {
                var id = t.Acc[code]; var ledger = sign * await t.Db.Lines.Where(l => l.AccountId == id && !l.Entry.Voided && l.Entry.Date <= at).SumAsync(l => l.Amount);
                Assert.Equal(ledger, (await t.Reports.AgedAsync(type, at)).Sum(r => r.Total));
            }
    }

    [Fact]
    public async Task Crediting_an_invoice_reverses_income_and_gst_and_comes_off_what_is_owed()
    {
        await using var t = await TestBooks.NewAsync(); var inv = await t.Doc(DocType.Invoice, 100m, D); var cn = await t.Doc(DocType.CreditNote, 40m, D.AddDays(3), creditFor: inv);
        Assert.Equal("CN-0001", await t.Db.Documents.Where(d => d.Id == cn).Select(d => d.Number).SingleAsync());
        Assert.Equal(6900, await t.Balance("610")); Assert.Equal(-6000, await t.Balance("200")); Assert.Equal(-900, await t.Balance("820"));
        Assert.Equal((DocStatus.Approved, 4600L), await At(t, inv)); Assert.Equal((DocStatus.Approved, 4600L), await At(t, cn)); await t.CheckBalanced(); await AgedAgrees(t, D, D.AddDays(2), D.AddDays(3), D.AddDays(60));
        await Assert.ThrowsAsync<UserError>(() => t.Docs.VoidAsync(cn)); await Assert.ThrowsAsync<UserError>(() => t.Docs.PayAsync(inv, new(D.AddDays(4), t.BankId, 6901)));
        // Undoing the use frees both sides, and then the credit note can be voided.
        await t.Ledger.VoidAsync(await t.Db.Payments.Where(p => p.DocumentId == cn).Select(p => p.JournalEntryId).SingleAsync()); Assert.Equal(0, (await At(t, inv)).Paid); Assert.Equal(0, (await At(t, cn)).Paid); await AgedAgrees(t, D.AddDays(60));
        await t.Docs.VoidAsync(cn); Assert.Equal(11500, await t.Balance("610"));
    }

    [Fact]
    public async Task A_credit_bigger_than_what_is_owed_keeps_the_rest_for_another_invoice_or_a_refund()
    {
        await using var t = await TestBooks.NewAsync(); var inv = await t.Doc(DocType.Invoice, 100m, D); await t.Docs.PayAsync(inv, new(D, t.BankId, 9200));
        var cn = await t.Doc(DocType.CreditNote, 100m, D.AddDays(1), creditFor: inv); Assert.Equal(2300, (await At(t, cn)).Paid); await AgedAgrees(t, D, D.AddDays(1));
        var next = await t.Doc(DocType.Invoice, 20m, D.AddDays(5)); await t.Docs.ApplyAsync(next, new(cn, D, 2300)); Assert.Equal(2300, (await At(t, next)).Paid); await AgedAgrees(t, D.AddDays(1), D.AddDays(4), D.AddDays(5));
        await Assert.ThrowsAsync<UserError>(() => t.Docs.ApplyAsync(next, new(cn, D, 1)));
        // The refund arrives on the bank statement and is matched to the credit note.
        await t.Bank.ImportAsync(t.BankId, new("CSV", [], [], null, [new(D.AddDays(6), "ACME REFUND CN-0001", null, -6900, null)], [])); var line = (await t.Bank.LinesAsync(t.BankId, BankLineStatus.New)).Single();
        Assert.Equal(("document", cn), (line.Suggestion?.Kind, line.Suggestion?.Id ?? 0)); await t.Bank.MatchDocumentAsync(line.Id, cn); Assert.Equal(11500, (await At(t, cn)).Paid); Assert.Equal(9200 - 6900, await t.Balance("090")); Assert.Equal(0, await t.Balance("610")); await t.CheckBalanced();
        await t.Bank.UndoAsync(line.Id); Assert.Equal(4600, (await At(t, cn)).Paid);
    }

    [Fact]
    public async Task Supplier_credits_work_the_same_way_on_the_other_side()
    {
        await using var t = await TestBooks.NewAsync(); var bill = await t.Doc(DocType.Bill, 100m, D, "453", "B1"); var credit = await t.Doc(DocType.SupplierCredit, 10m, D, "453", "B1"); Assert.Equal(-10350, await t.Balance("800")); Assert.Equal(9000, await t.Balance("453")); Assert.Equal(1350, await t.Balance("820"));
        await AgedAgrees(t, D); await t.Docs.PayAsync(credit, new(D.AddDays(1), t.BankId, 1150)); Assert.Equal(1150, await t.Balance("090")); Assert.Equal(-11500, await t.Balance("800")); await AgedAgrees(t, D.AddDays(1));
        var invoice = await t.Doc(DocType.Invoice, 10m, D); await Assert.ThrowsAsync<UserError>(() => t.Docs.ApplyAsync(credit, new(invoice, D, 1))); Assert.Equal(0, (await At(t, bill)).Paid);
    }

    [Fact]
    public async Task Gst_on_credits_follows_the_basis()
    {
        // 230 invoiced, 46 credited and set against it, 184 paid; 115 billed with a 23 credit refunded.
        foreach (var (basis, sales, buys) in new[] { (GstBasis.Invoice, 18400L, 9200L), (GstBasis.Payments, 18400L, -2300L), (GstBasis.Hybrid, 18400L, -2300L) })
        {
            await using var t = await TestBooks.NewAsync(basis); var inv = await t.Doc(DocType.Invoice, 200m, D); await t.Doc(DocType.CreditNote, 40m, D, creditFor: inv); await t.Docs.PayAsync(inv, new(D.AddDays(3), t.BankId, 18400));
            await t.Doc(DocType.Bill, 100m, D, "453", "B1"); var sc = await t.Doc(DocType.SupplierCredit, 20m, D, "453", "C1"); await t.Docs.PayAsync(sc, new(D.AddDays(3), t.BankId, 2300));
            var r = await t.Gst.ReturnAsync(D); Assert.Equal(sales, r.Box5); Assert.Equal(buys, r.Box11); Assert.Equal(r.LedgerGst, r.Box8 - r.Box12);
        }
    }

    [Fact]
    public async Task Unused_credits_lower_the_cash_forecast()
    {
        await using var t = await TestBooks.NewAsync(); var inv = await t.Doc(DocType.Invoice, 1000m, TestBooks.Today.AddDays(-5)); var before = await t.Forecast.RunAsync(3, null);
        await t.Doc(DocType.CreditNote, 400m, TestBooks.Today); var open = await t.Forecast.RunAsync(3, null); Assert.InRange(before.Base.Closing - open.Base.Closing, 39_000, 53_000);
        await t.Docs.ApplyAsync(inv, new(await t.Db.Documents.Where(d => d.Type == DocType.CreditNote).Select(d => d.Id).SingleAsync(), null, 46_000)); var used = await t.Forecast.RunAsync(3, null); Assert.InRange(before.Base.Closing - used.Base.Closing, 39_000, 53_000);
    }

    [Fact]
    public async Task A_credit_must_be_for_the_same_contact_and_demo_books_with_credits_can_be_cleared()
    {
        await using var t = await TestBooks.NewAsync(demo: true); var inv = await t.Doc(DocType.Invoice, 50m, D); await t.Doc(DocType.CreditNote, 50m, D, creditFor: inv);
        await Assert.ThrowsAsync<UserError>(() => t.Docs.SaveAsync(null, new(DocType.CreditNote, null, null, "Somebody else", D, D, null, null, false, [new("x", 1, 5, t.Acc["200"], TaxCode.Gst)], true, null, null, inv)));
        await t.Setup.RemoveDemoAsync(); Assert.Equal(0, await t.Db.Documents.CountAsync());
    }
}
