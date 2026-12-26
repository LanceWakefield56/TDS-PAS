using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public class PurchasingTests
{
    private static readonly DateOnly D = new(2026, 6, 10);
    private static OrderInput Order(TestBooks t, bool approve = true, decimal price = 100m) => new(null, "Acme", D, D.AddDays(14), "Theatre 2", null, false, [new("Gloves", 10, price, t.Acc["310"], TaxCode.Gst), new("Drapes", 4, 25m, t.Acc["310"], TaxCode.Gst)], approve);

    [Fact]
    public async Task An_order_is_billed_in_parts_and_knows_what_is_still_to_come()
    {
        await using var t = await TestBooks.NewAsync(); var id = await t.Orders.SaveAsync(null, Order(t)); var o = await t.Orders.ReadAsync(id); Assert.Equal(("PO-0001", OrderStatus.Approved, 126_500L), (o.Number, o.Status, o.Total)); Assert.Equal(0, await t.Balance("800"));
        var bill = await t.Orders.BillAsync(id, new("S-1", D, D.AddDays(20))); var d = await t.Db.Documents.AsNoTracking().Include(x => x.Lines).SingleAsync(x => x.Id == bill); Assert.Equal((DocStatus.Draft, id, 126_500L), (d.Status, d.PurchaseOrderId, d.Total));
        // Only six gloves came. The bill is cut down, and the order still expects the rest.
        await t.Docs.SaveAsync(bill, new(DocType.Bill, "S-1", null, "Acme", D, D, null, null, false, [new("Gloves", 6, 100, t.Acc["310"], TaxCode.Gst, null, o.Lines[0].Id)], true, null, null)); o = await t.Orders.ReadAsync(id); Assert.Equal([6m, 0m], o.Lines.Select(l => l.Billed)); Assert.False(o.FullyBilled);
        var rest = await t.Orders.BillAsync(id, new("S-2", D, D)); Assert.Equal([4m, 4m], (await t.Db.DocumentLines.Where(l => l.DocumentId == rest).OrderBy(l => l.Id).ToListAsync()).Select(l => l.Quantity)); Assert.True((await t.Orders.ReadAsync(id)).FullyBilled); await Assert.ThrowsAsync<UserError>(() => t.Orders.BillAsync(id, new("S-3", D, D)));
        await t.Docs.VoidAsync(rest); Assert.False((await t.Orders.ReadAsync(id)).FullyBilled);
    }

    [Fact]
    public async Task Large_orders_need_a_second_person_like_bills_do()
    {
        await using var t = await TestBooks.NewAsync(); var c = await t.Db.Companies.SingleAsync(); c.BillApproval = true; c.BillApprovalOver = 50_000; await t.Db.SaveChangesAsync(); t.Ctx.ActingAs = "ana"; var id = await t.Orders.SaveAsync(null, Order(t));
        Assert.Equal(OrderStatus.Submitted, (await t.Orders.ReadAsync(id)).Status); await Assert.ThrowsAsync<UserError>(() => t.Orders.SignOffAsync(id)); await Assert.ThrowsAsync<UserError>(() => t.Orders.BillAsync(id, new("x", D, D))); await Assert.ThrowsAsync<UserError>(() => t.Orders.PdfAsync(id));
        t.Ctx.ActingAs = "ben"; await t.Orders.ReturnAsync(id, "Too many"); Assert.Equal((OrderStatus.Draft, "Too many"), ((await t.Orders.ReadAsync(id)).Status, (await t.Orders.ReadAsync(id)).ReturnReason)); t.Ctx.ActingAs = "ana"; await t.Orders.ApproveAsync(id); t.Ctx.ActingAs = "ben"; await t.Orders.SignOffAsync(id); Assert.Equal("ben", (await t.Orders.ReadAsync(id)).ApprovedBy);
        // The bill that follows is for as much money, so it is held as well.
        var bill = await t.Orders.BillAsync(id, new("S-1", D, D)); await t.Docs.ApproveAsync(bill); Assert.Equal(DocStatus.Draft, (await t.Db.Documents.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Orders_are_emailed_closed_and_cancelled()
    {
        using var mail = new FakeMail(); await using var t = await TestBooks.NewAsync(); await t.Mail.SaveAsync(new("127.0.0.1", mail.Port, MailSecurity.None, null, null, "books@test.example", false)); var id = await t.Orders.SaveAsync(null, Order(t)); var draft = await t.Orders.DraftAsync(id); await t.Orders.SendAsync(id, new("sales@acme.example", draft.Subject, draft.Message));
        Assert.Contains("PO-0001", mail.Messages.Single().Subject); Assert.Equal("sales@acme.example", (await t.Orders.ReadAsync(id)).EmailedTo); if (Environment.GetEnvironmentVariable("BPA_TEST_PDF") is { Length: > 0 } folder) await File.WriteAllBytesAsync(Path.Combine(folder, "order.pdf"), (await t.Orders.PdfAsync(id)).Data);
        await Assert.ThrowsAsync<UserError>(() => t.Orders.SaveAsync(id, Order(t))); await t.Orders.SetStatusAsync(id, OrderStatus.Closed); await t.Orders.SetStatusAsync(id, OrderStatus.Approved); var bill = await t.Orders.BillAsync(id, new("S-1", D, D)); await Assert.ThrowsAsync<UserError>(() => t.Orders.SetStatusAsync(id, OrderStatus.Cancelled)); await t.Docs.VoidAsync(bill); await t.Orders.SetStatusAsync(id, OrderStatus.Cancelled); await Assert.ThrowsAsync<UserError>(() => t.Orders.SetStatusAsync(id, OrderStatus.Approved));
        Assert.Equal("PO-0002", (await t.Orders.ReadAsync(await t.Orders.SaveAsync(null, Order(t, false)))).Number);
    }

    [Fact]
    public async Task A_bill_cannot_claim_another_suppliers_order()
    {
        await using var t = await TestBooks.NewAsync(); var o = await t.Orders.ReadAsync(await t.Orders.SaveAsync(null, Order(t))); await Assert.ThrowsAsync<UserError>(() => t.Docs.SaveAsync(null, new(DocType.Bill, "x", null, "Somebody else", D, D, null, null, false, [new("Gloves", 1, 1, t.Acc["310"], TaxCode.Gst, null, o.Lines[0].Id)], false, null, null)));
    }
}
