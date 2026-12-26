using MigraDoc.DocumentObjectModel;
using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>A purchase order as typed. Lines are as on a bill.</summary>
public sealed record OrderInput(int? ContactId, string? ContactName, DateOnly Date, DateOnly? ExpectedDate, string? DeliverTo, string? Notes, bool AmountsIncludeGst, List<DocumentLineInput> Lines, bool Approve);
/// <summary>The supplier's bill for an order: its number and dates.</summary>
public sealed record OrderBillInput(string? Number, DateOnly Date, DateOnly DueDate);
/// <summary>An order line with how much of it has been billed so far.</summary>
public sealed record OrderLineView(int Id, string Description, decimal Quantity, decimal UnitPrice, int AccountId, TaxCode Tax, int? DepartmentId, decimal Billed);
/// <summary>A bill made from an order.</summary>
public sealed record OrderBill(int Id, string Number, DateOnly Date, DocStatus Status, long Total);
/// <summary>One order in full. Totals are cents.</summary>
public sealed record OrderView(int Id, string Number, int ContactId, string Contact, string? ContactAddress, DateOnly Date, DateOnly? ExpectedDate, OrderStatus Status, string? DeliverTo, string? Notes, bool AmountsIncludeGst, long Total, long Gst, string? SubmittedBy, string? ApprovedBy, string? ReturnReason, DateTime? EmailedUtc, string? EmailedTo, List<OrderLineView> Lines, List<OrderBill> Bills, bool FullyBilled);
/// <summary>One order in the list.</summary>
public sealed record OrderRow(int Id, string Number, string Contact, DateOnly Date, DateOnly? ExpectedDate, OrderStatus Status, long Total, string? SubmittedBy, bool FullyBilled);

/// <summary>Orders to suppliers: approving, sending, and turning them into bills as things arrive.</summary>
public sealed class Purchasing(BooksContext ctx, Documents documents, Mailer mailer)
{
    private BooksDb Db => ctx.Db;

    /// <summary>Saves a draft order, new or changed, and approves it when asked, or sends it for approval when it is over the bill limit. Returns its id.</summary>
    public Task<int> SaveAsync(int? id, OrderInput i) => ctx.AtomicAsync(async () =>
    {
        var company = await ctx.CompanyAsync();
        if (i.Lines is null || i.Lines.Count == 0) throw new UserError("Add at least one line.");
        if (i.ExpectedDate < i.Date) throw new UserError("It is wanted before the date of the order.");
        if (i.Lines.Any(l => l.AccountId == 0)) throw new UserError("Choose an account for every line.");
        if (i.Lines.Any(l => l.Quantity <= 0 || l.Quantity > 1_000_000 || l.UnitPrice < 0 || l.UnitPrice > 1_000_000_000)) throw new UserError("Check the quantities and prices.");
        await Documents.CheckDepartmentsAsync(Db, i.Lines.Select(l => l.DepartmentId)); var contact = await documents.ContactAsync(i.ContactId, i.ContactName);
        PurchaseOrder o;
        if (id is { } e)
        {
            o = await Db.Orders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == e) ?? throw new UserError("That order no longer exists.");
            if (o.Status is not (OrderStatus.Draft or OrderStatus.Submitted)) throw new UserError("This order is approved, so it can't be edited. Cancel it and make a new one.");
            Db.OrderLines.RemoveRange(o.Lines); o.Lines.Clear(); o.Status = OrderStatus.Draft; o.SubmittedBy = null;
        }
        else Db.Orders.Add(o = new() { Number = await NextNumberAsync() });
        o.Contact = contact; o.Date = i.Date; o.ExpectedDate = i.ExpectedDate; o.DeliverTo = Ledger.Trim(i.DeliverTo, 500); o.Notes = Ledger.Trim(i.Notes, 2000); o.AmountsIncludeGst = i.AmountsIncludeGst; long net = 0, gst = 0;
        foreach (var l in i.Lines)
        {
            var tax = company.GstRegistered ? l.Tax : TaxCode.None; var amount = Money.Cents(l.Quantity * l.UnitPrice); var part = tax != TaxCode.Gst ? 0 : i.AmountsIncludeGst ? Money.GstInGross(amount, company.GstRate) : Money.GstOnNet(amount, company.GstRate); net += i.AmountsIncludeGst ? amount - part : amount; gst += part;
            o.Lines.Add(new() { Description = Ledger.Trim(l.Description, 500) ?? "", Quantity = l.Quantity, UnitPrice = l.UnitPrice, AccountId = l.AccountId, Tax = tax, DepartmentId = l.DepartmentId });
        }
        o.Gst = gst; o.Total = net + gst; if (o.Total <= 0) throw new UserError("The total must be more than zero.");
        ctx.Log($"{(id is null ? "Created" : "Edited")} purchase order", $"{o.Number} {contact.Name} {o.Total / 100m:0.00}"); if (i.Approve) await SubmitOrApproveAsync(o); await Db.SaveChangesAsync(); return o.Id;
    });

    private async Task<string> NextNumberAsync()
    {
        var last = (await Db.Orders.Select(o => o.Number).ToListAsync()).Select(n => int.TryParse(n.AsSpan(n.LastIndexOf('-') + 1), out var v) ? v : 0).DefaultIfEmpty().Max(); return $"PO-{last + 1:0000}";
    }

    private async Task SubmitOrApproveAsync(PurchaseOrder o)
    {
        o.ReturnReason = null; o.SubmittedBy = ctx.User;
        if (await ctx.CompanyAsync() is { BillApproval: true } c && o.Total > c.BillApprovalOver) { o.Status = OrderStatus.Submitted; ctx.Log("Purchase order sent for approval", o.Number); }
        else { o.Status = OrderStatus.Approved; o.ApprovedBy = ctx.User; ctx.Log("Approved purchase order", o.Number); }
    }

    private async Task<PurchaseOrder> FindAsync(int id, params OrderStatus[] statuses)
    {
        var o = await Db.Orders.Include(x => x.Lines).Include(x => x.Contact).FirstOrDefaultAsync(x => x.Id == id) ?? throw new UserError("That order no longer exists.");
        return statuses.Length == 0 || statuses.Contains(o.Status) ? o : throw new UserError(o.Status switch { OrderStatus.Draft => "Approve the order first.", OrderStatus.Submitted => "This order is waiting for approval.", OrderStatus.Approved => "This order is already approved.", _ => $"This order is {o.Status.ToString().ToLowerInvariant()}." });
    }

    public Task ApproveAsync(int id) => ctx.AtomicAsync(async () => { await SubmitOrApproveAsync(await FindAsync(id, OrderStatus.Draft)); await Db.SaveChangesAsync(); });

    /// <summary>A second person approves an order that was sent for approval. <paramref name="seen"/> is the total they were shown.</summary>
    public Task SignOffAsync(int id, long? seen = null) => ctx.AtomicAsync(async () =>
    {
        var o = await FindAsync(id, OrderStatus.Submitted); if (seen is { } s && s != o.Total) throw new UserError("This order has changed since you opened it. Look at it again before approving."); if (string.Equals(o.SubmittedBy, ctx.User, StringComparison.OrdinalIgnoreCase)) throw new UserError("You sent this for approval, so someone else has to approve it.");
        o.Status = OrderStatus.Approved; o.ApprovedBy = ctx.User; ctx.Log("Approved purchase order", o.Number); await Db.SaveChangesAsync();
    });

    public Task ReturnAsync(int id, string? reason) => ctx.AtomicAsync(async () =>
    {
        var o = await FindAsync(id, OrderStatus.Submitted); o.ReturnReason = Ledger.Trim(reason, 500) ?? throw new UserError("Say why, so it can be put right."); o.Status = OrderStatus.Draft; o.SubmittedBy = null;
        ctx.Log("Purchase order sent back", $"{o.Number}: {o.ReturnReason}"); await Db.SaveChangesAsync();
    });

    /// <summary>Closes an order that won't be billed any further, opens it again, or cancels one that has no bills.</summary>
    public Task SetStatusAsync(int id, OrderStatus to) => ctx.AtomicAsync(async () =>
    {
        var o = await FindAsync(id);
        var ok = to switch { OrderStatus.Closed => o.Status == OrderStatus.Approved, OrderStatus.Approved => o.Status == OrderStatus.Closed, OrderStatus.Cancelled => o.Status is not OrderStatus.Cancelled, _ => false }; if (!ok) throw new UserError($"This order is {o.Status.ToString().ToLowerInvariant()}, so that can't be done.");
        if (to == OrderStatus.Cancelled && await Db.Documents.AnyAsync(d => d.PurchaseOrderId == id && d.Status != DocStatus.Void)) throw new UserError("This order has a bill. Close it instead, or void the bill first.");
        o.Status = to; ctx.Log($"Purchase order {to switch { OrderStatus.Closed => "closed", OrderStatus.Cancelled => "cancelled", _ => "opened again" }}", o.Number); await Db.SaveChangesAsync();
    });

    /// <summary>How much of each order line is on bills that haven't been voided, drafts included.</summary>
    private async Task<Dictionary<int, decimal>> BilledAsync(IReadOnlyList<int> orders) =>
        (await Db.DocumentLines.Where(l => l.OrderLineId != null && Db.Documents.Any(d => d.Id == l.DocumentId && d.Status != DocStatus.Void && d.PurchaseOrderId != null && orders.Contains(d.PurchaseOrderId.Value))).Select(l => new { l.OrderLineId, l.Quantity }).ToListAsync()).GroupBy(l => l.OrderLineId!.Value).ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

    public async Task<List<OrderRow>> ListAsync(string? show)
    {
        var q = Db.Orders.AsNoTracking(); q = show switch { "all" => q, "closed" => q.Where(o => o.Status == OrderStatus.Closed || o.Status == OrderStatus.Cancelled), _ => q.Where(o => o.Status != OrderStatus.Closed && o.Status != OrderStatus.Cancelled) };
        var list = await q.Include(o => o.Lines).Include(o => o.Contact).OrderByDescending(o => o.Date).ThenByDescending(o => o.Id).Take(500).ToListAsync(); var billed = await BilledAsync([.. list.Select(o => o.Id)]);
        return [.. list.Select(o => new OrderRow(o.Id, o.Number, o.Contact.Name, o.Date, o.ExpectedDate, o.Status, o.Total, o.SubmittedBy, o.Lines.All(l => billed.GetValueOrDefault(l.Id) >= l.Quantity)))];
    }

    public async Task<OrderView> ReadAsync(int id)
    {
        var o = await Db.Orders.AsNoTracking().Include(x => x.Lines).Include(x => x.Contact).FirstOrDefaultAsync(x => x.Id == id) ?? throw new UserError("That order no longer exists."); var billed = await BilledAsync([id]);
        var bills = await Db.Documents.AsNoTracking().Where(d => d.PurchaseOrderId == id).OrderBy(d => d.Id).Select(d => new OrderBill(d.Id, d.Number, d.Date, d.Status, d.Total)).ToListAsync(); var lines = o.Lines.OrderBy(l => l.Id).Select(l => new OrderLineView(l.Id, l.Description, l.Quantity, l.UnitPrice, l.AccountId, l.Tax, l.DepartmentId, billed.GetValueOrDefault(l.Id))).ToList();
        return new(o.Id, o.Number, o.ContactId, o.Contact.Name, o.Contact.Address, o.Date, o.ExpectedDate, o.Status, o.DeliverTo, o.Notes, o.AmountsIncludeGst, o.Total, o.Gst, o.SubmittedBy, o.ApprovedBy, o.ReturnReason, o.EmailedUtc, o.EmailedTo, lines, bills, lines.TrueForAll(l => l.Billed >= l.Quantity));
    }

    /// <summary>Makes a draft bill for whatever of the order hasn't been billed yet, to be checked against the supplier's own bill. Returns the bill's id.</summary>
    public Task<int> BillAsync(int id, OrderBillInput i) => ctx.AtomicAsync(async () =>
    {
        var o = await FindAsync(id, OrderStatus.Approved, OrderStatus.Closed); var billed = await BilledAsync([id]);
        var lines = o.Lines.OrderBy(l => l.Id).Select(l => new DocumentLineInput(l.Description, l.Quantity - billed.GetValueOrDefault(l.Id), l.UnitPrice, l.AccountId, l.Tax, l.DepartmentId, l.Id)).Where(l => l.Quantity > 0).ToList();
        if (lines.Count == 0) throw new UserError("All of this order has been billed.");
        return await documents.SaveAsync(null, new(DocType.Bill, i.Number, o.ContactId, null, i.Date, i.DueDate, o.Number, null, o.AmountsIncludeGst, lines, false, null, null));
    });

    // ---- Printing and sending
    public async Task<(string Name, byte[] Data)> PdfAsync(int id) { var o = await FindAsync(id, OrderStatus.Approved, OrderStatus.Closed); return (Mailer.FileName($"Purchase order {o.Number}", ".pdf"), Render(o, await ctx.CompanyAsync())); }

    private static byte[] Render(PurchaseOrder o, Company c)
    {
        var culture = DocumentPdf.Culture(c); string Money(long cents) => (cents / 100m).ToString("N2", culture); string Date(DateOnly x) => x.ToString("d MMM yyyy", culture); var gst = c.GstRegistered || o.Gst != 0;
        var (doc, page) = DocumentPdf.Start(c, $"Purchase order {o.Number}", o.Number, "Purchase order", [("Number", o.Number), ("Date", Date(o.Date)), ("Wanted by", o.ExpectedDate is { } w ? Date(w) : null)], "Supplier", o.Contact);
        if (o.DeliverTo is not null) { var p = page.AddParagraph("Deliver to"); p.Format.SpaceBefore = "4mm"; p.Format.Font.Color = Colors.DimGray; p.Format.Font.Size = 9; DocumentPdf.Lines(page.Elements, o.DeliverTo); }
        page.AddParagraph().Format.SpaceAfter = "3mm"; var t = DocumentPdf.Grid(page, [("Description", "8.6cm"), ("Quantity", "2cm"), (o.AmountsIncludeGst && gst ? "Price incl. GST" : "Price", "3.2cm"), ("Amount", "3.2cm")], 1);
        foreach (var l in o.Lines.OrderBy(l => l.Id)) { var row = DocumentPdf.Row(t, 1); DocumentPdf.Lines(row.Cells[0].Elements, l.Description.Length == 0 ? " " : l.Description); row.Cells[1].AddParagraph(l.Quantity.ToString("0.####", culture)); row.Cells[2].AddParagraph(l.UnitPrice.ToString("#,##0.00##", culture)); row.Cells[3].AddParagraph(Money(Accounting.Money.Cents(l.Quantity * l.UnitPrice))); }
        DocumentPdf.Totals(t, [.. gst ? [("Subtotal", Money(o.Total - o.Gst), false), ("GST", Money(o.Gst), false)] : Array.Empty<(string, string, bool)>(), ($"Total {c.Currency}", Money(o.Total), true)]);
        var note = page.AddParagraph($"Please put {o.Number} on your invoice."); note.Format.SpaceBefore = "6mm"; if (o.Notes is not null) { page.AddParagraph().Format.SpaceAfter = "1mm"; DocumentPdf.Lines(page.Elements, o.Notes); }
        return DocumentPdf.Finish(doc);
    }

    /// <summary>What the email to the supplier will say unless it is changed.</summary>
    public async Task<EmailDraft> DraftAsync(int id)
    {
        var o = await FindAsync(id, OrderStatus.Approved, OrderStatus.Closed); var c = await ctx.CompanyAsync(); var from = await mailer.FromAsync();
        return new(from is not null, from, o.Contact.Email, $"Purchase order {o.Number} from {c.Name}", $"Hello,\n\nPurchase order {o.Number} is attached.{(o.ExpectedDate is { } w ? $" We would like it by {w.ToString("d MMMM yyyy", DocumentPdf.Culture(c))}." : "")} Please put the order number on your invoice.\n\nThank you,\n{c.Name}");
    }

    public async Task SendAsync(int id, EmailInput i)
    {
        var (name, pdf) = await PdfAsync(id); var to = await mailer.SendFileAsync(i, name, pdf);
        await ctx.AtomicAsync(async () => { var o = await Db.Orders.Include(x => x.Contact).FirstAsync(x => x.Id == id); o.EmailedUtc = ctx.UtcNow; o.EmailedTo = Ledger.Trim(to, 500); o.Contact.Email ??= Ledger.Trim(to, 200); ctx.Log("Emailed purchase order", $"{o.Number} to {to}"); await Db.SaveChangesAsync(); });
    }
}
