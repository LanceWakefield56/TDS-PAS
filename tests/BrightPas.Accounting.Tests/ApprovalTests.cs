using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public class ApprovalTests
{
    private static readonly DateOnly D = new(2026, 5, 10);
    private static async Task<TestBooks> BooksAsync(long over = 50_000)
    {
        var t = await TestBooks.NewAsync(); var c = await t.Db.Companies.SingleAsync(); c.BillApproval = true; c.BillApprovalOver = over; await t.Db.SaveChangesAsync(); t.Ctx.ActingAs = "ana"; return t;
    }
    private static Task<Document> Read(TestBooks t, int id) => t.Db.Documents.AsNoTracking().Include(d => d.Lines).SingleAsync(d => d.Id == id);

    [Fact]
    public async Task A_large_bill_waits_for_a_second_person_and_is_not_in_the_books_until_then()
    {
        await using var t = await BooksAsync(); var id = await t.Doc(DocType.Bill, 1000m, D, "453", "B1");
        var d = await Read(t, id); Assert.Equal(DocStatus.Draft, d.Status); Assert.Equal("ana", d.SubmittedBy); Assert.Equal(0, await t.Balance("800"));
        await Assert.ThrowsAsync<UserError>(() => t.Docs.SignOffAsync(id)); await Assert.ThrowsAsync<UserError>(() => t.Docs.ApproveAsync(id)); await Assert.ThrowsAsync<UserError>(() => t.Docs.PayAsync(id, new(D, t.BankId, 100)));
        t.Ctx.ActingAs = "ANA"; await Assert.ThrowsAsync<UserError>(() => t.Docs.SignOffAsync(id));
        t.Ctx.ActingAs = "ben"; await t.Docs.SignOffAsync(id); Assert.Equal(DocStatus.Approved, (await Read(t, id)).Status); Assert.Equal(-115_000, await t.Balance("800"));
    }

    [Fact]
    public async Task Small_bills_invoices_and_supplier_credits_go_straight_through()
    {
        await using var t = await BooksAsync(); foreach (var id in new[] { await t.Doc(DocType.Bill, 100m, D, "453", "B1"), await t.Doc(DocType.Invoice, 5000m, D), await t.Doc(DocType.SupplierCredit, 5000m, D, "453", "C1") }) Assert.Equal(DocStatus.Approved, (await Read(t, id)).Status);
        var draft = await t.Docs.SaveAsync(null, new(DocType.Bill, "B2", null, "Acme", D, D, null, null, false, [new("x", 1, 10, t.Acc["453"], TaxCode.Gst)], false, null, null)); await Assert.ThrowsAsync<UserError>(() => t.Docs.SignOffAsync(draft));
    }

    [Fact]
    public async Task Changing_or_returning_a_bill_means_it_has_to_be_sent_again()
    {
        await using var t = await BooksAsync(0); var id = await t.Doc(DocType.Bill, 10m, D, "453", "B1"); t.Ctx.ActingAs = "ben"; await Assert.ThrowsAsync<UserError>(() => t.Docs.ReturnAsync(id, " ")); await t.Docs.ReturnAsync(id, "Wrong price");
        var d = await Read(t, id); Assert.Null(d.SubmittedBy); Assert.Equal("Wrong price", d.ReturnReason); await Assert.ThrowsAsync<UserError>(() => t.Docs.SignOffAsync(id));
        t.Ctx.ActingAs = "ana"; await t.Docs.ApproveAsync(id); d = await Read(t, id); Assert.Equal("ana", d.SubmittedBy); Assert.Null(d.ReturnReason);
        // Someone changes it after it was sent: the approver must not end up signing off figures that nobody sent.
        t.Ctx.ActingAs = "ben"; await t.Docs.SaveAsync(id, new(DocType.Bill, "B1", null, "Acme", D, D, null, null, false, [new("x", 1, 9999, t.Acc["453"], TaxCode.Gst)], false, null, null)); Assert.Null((await Read(t, id)).SubmittedBy); await Assert.ThrowsAsync<UserError>(() => t.Docs.SignOffAsync(id));
        await t.Docs.ApproveAsync(id); t.Ctx.ActingAs = "ana"; await t.Docs.SignOffAsync(id); await t.CheckBalanced();
    }

    [Fact]
    public async Task Imported_bills_are_held_too()
    {
        await using var t = await BooksAsync(0); var r = await t.Import.DocumentsAsync(DocType.Bill, "ContactName,InvoiceNumber,InvoiceDate,UnitAmount\nAcme,B7,10/05/2026,100\n", true); Assert.Equal(1, r.Added); Assert.Equal(0, await t.Balance("800")); Assert.Equal("ana", (await t.Db.Documents.AsNoTracking().SingleAsync()).SubmittedBy);
    }
}
