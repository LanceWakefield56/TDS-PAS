using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>One line typed on an invoice, bill or credit. UnitPrice is in dollars. OrderLineId is the purchase order line it bills.</summary>
public sealed record DocumentLineInput(string Description, decimal Quantity, decimal UnitPrice, int AccountId, TaxCode Tax, int? DepartmentId = null, int? OrderLineId = null);
/// <summary>An invoice, bill or credit as typed. ContactName makes a new contact when ContactId is empty; Gst (cents) overrides the worked-out GST on a bill.</summary>
public sealed record DocumentInput(DocType Type, string? Number, int? ContactId, string? ContactName, DateOnly Date, DateOnly DueDate, string? Reference, string? Notes,
    bool AmountsIncludeGst, List<DocumentLineInput> Lines, bool Approve, int? ReceiptId, long? Gst, int? CreditForId = null);
/// <summary>Sets a credit against an invoice or bill. Amount is in cents.</summary>
public sealed record ApplyInput(int DocumentId, DateOnly? Date, long Amount);
/// <summary>Money received or paid on a document. Amount is in cents.</summary>
public sealed record PaymentInput(DateOnly Date, int BankAccountId, long Amount);

/// <summary>Invoices and credit notes (sales), bills and supplier credits (purchases).</summary>
public sealed class Documents(BooksContext ctx, Ledger ledger)
{
    private BooksDb Db => ctx.Db;

    /// <summary>Saves a draft, new or changed, and approves it when asked, or sends it for approval when a second person is needed. Approved documents can't be edited, only voided.
    /// <paramref name="sentBy"/> is who sent it when that isn't the person asking, such as whoever set up a repeating bill. Returns the document's id.</summary>
    public Task<int> SaveAsync(int? id, DocumentInput i, string? sentBy = null) => ctx.AtomicAsync(async () =>
    {
        var company = await ctx.CompanyAsync();
        if (i.Lines is null || i.Lines.Count == 0) throw new UserError("Add at least one line.");
        if (!i.Type.IsCredit() && i.DueDate < i.Date) throw new UserError("The due date is before the date.");
        // Looked up first, because adding a new contact saves straight away.
        var contact = await ContactAsync(i.ContactId, i.ContactName);
        Document d;
        if (id is { } existing)
        {
            d = await Db.Documents.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == existing) ?? throw new UserError("That document no longer exists.");
            if (d.Status != DocStatus.Draft) throw new UserError($"This {d.Type.Noun()} is approved, so it can't be edited. Void it and make a new one.");
            Db.DocumentLines.RemoveRange(d.Lines); d.Lines.Clear();
            // Whoever approves must see what was sent, so any change means sending it again.
            d.SubmittedBy = null; d.SubmittedUtc = null;
        }
        else { d = new Document { Type = i.Type }; Db.Documents.Add(d); }

        d.Contact = contact;
        if (d.Type.IsCredit() && i.CreditForId is { } forId)
        {
            var original = await Db.Documents.FindAsync(forId);
            if (original is null || original.Type != d.Type.Opposite() || original.ContactId != contact.Id) throw new UserError($"A {d.Type.Noun()} has to be for the same contact as the {d.Type.Opposite().Noun()} it credits.");
            d.CreditForId = forId;
        }
        else d.CreditForId = null;
        d.Date = i.Date; d.DueDate = d.Type.IsCredit() ? i.Date : i.DueDate; d.Reference = Ledger.Trim(i.Reference, 200); d.Notes = Ledger.Trim(i.Notes, 2000);
        d.AmountsIncludeGst = i.AmountsIncludeGst;
        var number = Ledger.Trim(i.Number, 100);
        if (number is null && d.Type == DocType.Invoice && d.Number.Length == 0)
        {
            do number = $"INV-{company.NextInvoiceNumber++:0000}"; while (await Db.Documents.AnyAsync(x => x.Type == DocType.Invoice && x.Number == number));
        }
        if (number is null && d.Type == DocType.CreditNote && d.Number.Length == 0)
        {
            do number = $"CN-{company.NextCreditNumber++:0000}"; while (await Db.Documents.AnyAsync(x => x.Type == DocType.CreditNote && x.Number == number));
        }
        d.Number = number ?? d.Number;
        // Suppliers reuse each other's numbers, so theirs only has to be unique for its supplier.
        if (d.Number.Length > 0 && await Db.Documents.AnyAsync(x => x.Id != d.Id && x.Type == d.Type && x.Number == d.Number && x.Status != DocStatus.Void
                && (d.Type == DocType.Invoice || d.Type == DocType.CreditNote || x.ContactId == d.Contact.Id)))
            throw new UserError($"There is already {d.Type switch { DocType.Invoice => "an invoice", DocType.CreditNote => "a credit note", var t => $"a {t.Noun()} from this supplier" }} numbered {d.Number}.");

        await CheckDepartmentsAsync(Db, i.Lines.Select(l => l.DepartmentId));
        d.PurchaseOrderId = await OrderOfAsync(d, i.Lines);
        foreach (var l in i.Lines)
        {
            if (l.AccountId == 0) throw new UserError("Choose an account for every line.");
            if (Math.Abs(l.Quantity) > 1_000_000 || Math.Abs(l.UnitPrice) > 1_000_000_000) throw new UserError("That amount is too large.");
            var tax = company.GstRegistered ? l.Tax : TaxCode.None;
            var amount = Money.Cents(l.Quantity * l.UnitPrice);
            var gst = tax != TaxCode.Gst ? 0 : i.AmountsIncludeGst ? Money.GstInGross(amount, company.GstRate) : Money.GstOnNet(amount, company.GstRate);
            d.Lines.Add(new DocumentLine
            {
                Description = Ledger.Trim(l.Description, 500) ?? "",
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                AccountId = l.AccountId,
                Tax = tax,
                Net = i.AmountsIncludeGst ? amount - gst : amount,
                Gst = gst,
                DepartmentId = l.DepartmentId,
                OrderLineId = l.OrderLineId
            });
        }
        // A supplier's own GST figure can differ from ours by a rounding cent or two; keep theirs.
        if (i.Gst is { } stated && i.AmountsIncludeGst && d.Lines.FirstOrDefault(l => l.Tax == TaxCode.Gst) is { } first)
        {
            var diff = stated - d.Lines.Sum(l => l.Gst);
            if (stated < 0 || first.Gst + diff < 0 || first.Net - diff < 0) throw new UserError("GST must be less than the total.");
            first.Gst += diff; first.Net -= diff;
        }
        d.Gst = d.Lines.Sum(l => l.Gst); d.Total = d.Lines.Sum(l => l.Net) + d.Gst;
        if (d.Total <= 0) throw new UserError("The total must be more than zero.");
        await Db.SaveChangesAsync();
        if (i.ReceiptId is { } rid) await ledger.FileReceiptAsync(rid, d.Id, null);
        ctx.Log($"{(id is null ? "Created" : "Edited")} {d.Type.Noun()}", $"{d.Number} {d.Contact.Name} {d.Total / 100m:0.00}");
        if (i.Approve) await SubmitOrPostAsync(d, sentBy);
        await Db.SaveChangesAsync();
        return d.Id;
    });

    public async Task<Contact> ContactAsync(int? id, string? name)
    {
        if (id is { } cid) return await Db.Contacts.FindAsync(cid) ?? throw new UserError("Choose a contact.");
        name = Ledger.Trim(name, 200) ?? throw new UserError("Enter a contact name.");
        var found = await Db.Contacts.FirstOrDefaultAsync(c => c.Name == name);
        if (found is null) { found = new Contact { Name = name }; Db.Contacts.Add(found); await Db.SaveChangesAsync(); }
        return found;
    }

    public Task ApproveAsync(int id) => ctx.AtomicAsync(async () =>
    {
        var d = await Db.Documents.Include(x => x.Lines).Include(x => x.Contact).FirstOrDefaultAsync(x => x.Id == id) ?? throw new UserError("That document no longer exists.");
        if (d.Status != DocStatus.Draft) throw new UserError("Only drafts can be approved.");
        if (d.SubmittedBy is { } by && await NeedsSecondAsync(d.Type, d.Total)) throw new UserError($"{by} has sent this for approval. Someone else who can approve bills has to approve it.");
        await SubmitOrPostAsync(d, null);
        await Db.SaveChangesAsync();
    });

    /// <summary>True when the settings say a second person has to approve this before it counts.</summary>
    private async Task<bool> NeedsSecondAsync(DocType type, long total) => type == DocType.Bill && await ctx.CompanyAsync() is { BillApproval: true } c && total > c.BillApprovalOver;

    private async Task SubmitOrPostAsync(Document d, string? sentBy)
    {
        if (!await NeedsSecondAsync(d.Type, d.Total)) { await PostAsync(d); return; }
        d.SubmittedBy = sentBy ?? ctx.User; d.SubmittedUtc = ctx.UtcNow; d.ReturnReason = null;
        ctx.Log("Bill sent for approval", $"{d.Number} {d.Contact.Name} {d.Total / 100m:0.00}");
    }

    /// <summary>A second person approves a bill that was sent for approval, which puts it in the books. <paramref name="seen"/> is the total they were shown.</summary>
    public Task SignOffAsync(int id, long? seen = null) => ctx.AtomicAsync(async () =>
    {
        var d = await WaitingAsync(id); if (seen is { } s && s != d.Total) throw new UserError("This bill has changed since you opened it. Look at it again before approving.");
        if (string.Equals(d.SubmittedBy, ctx.User, StringComparison.OrdinalIgnoreCase)) throw new UserError("You sent this for approval, so someone else has to approve it.");
        await PostAsync(d);
        await Db.SaveChangesAsync();
    });

    /// <summary>Sends a waiting bill back to be put right, with the reason.</summary>
    public Task ReturnAsync(int id, string? reason) => ctx.AtomicAsync(async () =>
    {
        var d = await WaitingAsync(id);
        d.ReturnReason = Ledger.Trim(reason, 500) ?? throw new UserError("Say why, so it can be put right.");
        d.SubmittedBy = null; d.SubmittedUtc = null;
        ctx.Log("Bill sent back", $"{d.Number} {d.Contact.Name}: {d.ReturnReason}");
        await Db.SaveChangesAsync();
    });

    private async Task<Document> WaitingAsync(int id)
    {
        var d = await Db.Documents.Include(x => x.Lines).Include(x => x.Contact).FirstOrDefaultAsync(x => x.Id == id) ?? throw new UserError("That document no longer exists.");
        return d is { Status: DocStatus.Draft, SubmittedBy: not null } ? d : throw new UserError("That isn't waiting for approval.");
    }

    /// <summary>Refuses a department that isn't there.</summary>
    public static async Task CheckDepartmentsAsync(BooksDb db, IEnumerable<int?> ids)
    {
        var wanted = ids.OfType<int>().Distinct().ToList();
        if (wanted.Count > 0 && await db.Departments.CountAsync(d => wanted.Contains(d.Id)) != wanted.Count) throw new UserError("Choose a department from the list.");
    }

    /// <summary>The purchase order a bill's lines come from, after checking it is one order, from the same supplier, that has been approved.</summary>
    private async Task<int?> OrderOfAsync(Document d, List<DocumentLineInput> lines)
    {
        var ids = lines.Select(l => l.OrderLineId).OfType<int>().Distinct().ToList();
        if (ids.Count == 0) return null;
        var orders = await Db.OrderLines.Where(l => ids.Contains(l.Id)).Select(l => l.PurchaseOrderId).Distinct().ToListAsync();
        if (d.Type != DocType.Bill || orders.Count != 1 || await Db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orders[0]) is not { Status: OrderStatus.Approved or OrderStatus.Closed } order || order.ContactId != d.Contact.Id)
            throw new UserError("The bill has to be for the same supplier as its purchase order, and the order has to be approved.");
        return order.Id;
    }

    private async Task PostAsync(Document d)
    {
        var sign = d.Type.IsSale() != d.Type.IsCredit() ? -1 : 1;
        var lines = d.Lines.Select(l => new JournalLine { AccountId = l.AccountId, Amount = sign * l.Net, Memo = l.Description, Tax = l.Tax, TaxAmount = sign * l.Gst, DepartmentId = l.DepartmentId }).ToList();
        if (d.Gst != 0) lines.Add(new() { AccountId = (await ctx.SystemAccountAsync(SystemAccounts.Gst)).Id, Amount = sign * d.Gst });
        lines.Add(new() { AccountId = (await ControlAsync(d.Type)).Id, Amount = -sign * d.Total });
        var e = await ledger.PostAsync(d.Date, $"{d.Type.Title()} {d.Number} {d.Contact.Name}".Replace("  ", " "), d.Reference, EntrySource.Document, lines, d.ContactId);
        d.Status = DocStatus.Approved; d.JournalEntryId = e.Id;
        ctx.Log($"Approved {d.Type.Noun()}", $"{d.Number} {d.Contact.Name}");
        if (d.CreditForId is { } forId && await Db.Documents.FindAsync(forId) is { Status: DocStatus.Approved } target && target.Paid < target.Total)
            await ApplyCoreAsync(d, target, null, Math.Min(d.Total, target.Total - target.Paid));
    }

    public Task VoidAsync(int id) => ctx.AtomicAsync(async () =>
    {
        var d = await Db.Documents.FindAsync(id) ?? throw new UserError("That document no longer exists.");
        if (d.Status == DocStatus.Void) return;
        if (d.Paid != 0) throw new UserError($"{(d.Type.IsCredit() ? $"This {d.Type.Noun()} has been used or refunded" : $"This {d.Type.Noun()} has payments or credits")}. Remove those first.");
        if (d.JournalEntryId is { } eid)
        {
            var e = (await Db.Entries.FindAsync(eid))!;
            await ctx.CheckUnlockedAsync(e.Date);
            e.Voided = true;
        }
        foreach (var r in await Db.Receipts.Where(r => r.DocumentId == id).ToListAsync()) { r.Status = ReceiptStatus.Inbox; r.DocumentId = null; }
        d.Status = DocStatus.Void;
        ctx.Log($"Voided {d.Type.Noun()}", d.Number);
        await Db.SaveChangesAsync();
    });

    public Task<int> PayAsync(int id, PaymentInput i) => ctx.AtomicAsync(async () => (await PostPaymentAsync(id, i, null)).Id);

    /// <summary>Records money on a document. <paramref name="refund"/> allows a minus amount that gives back money already paid, which only the host feed uses.</summary>
    public async Task<JournalEntry> PostPaymentAsync(int id, PaymentInput i, string? description, bool refund = false)
    {
        var d = await Db.Documents.Include(x => x.Contact).FirstOrDefaultAsync(x => x.Id == id) ?? throw new UserError("That document no longer exists.");
        if (d.Status != DocStatus.Approved) throw new UserError($"Approve the {d.Type.Noun()} first.");
        if (i.Amount == 0 || i.Amount < 0 && !refund) throw new UserError("Enter an amount.");
        if (d.Paid + i.Amount < 0) throw new UserError("That gives back more than has been paid.");
        if (i.Amount > d.Total - d.Paid) throw new UserError($"That is more than the {(d.Total - d.Paid) / 100m:N2} {(d.Type.IsCredit() ? "left on this credit" : "still owing")}.");
        await ledger.RequireBankAsync(i.BankAccountId);
        var sign = d.Type.IsSale() != d.Type.IsCredit() ? 1 : -1;
        var control = await ControlAsync(d.Type);
        var e = await ledger.PostAsync(i.Date, description ?? $"{(d.Type.IsCredit() || i.Amount < 0 ? "Refund" : "Payment")} {d.Number} {d.Contact.Name}", d.Number, EntrySource.Payment,
            [new() { AccountId = i.BankAccountId, Amount = sign * i.Amount }, new() { AccountId = control.Id, Amount = -sign * i.Amount }], d.ContactId);
        Db.Payments.Add(new Payment { DocumentId = d.Id, Date = i.Date, BankAccountId = i.BankAccountId, Amount = i.Amount, JournalEntryId = e.Id });
        d.Paid += i.Amount;
        ctx.Log(d.Type.IsCredit() || i.Amount < 0 ? "Refund recorded" : "Payment recorded", $"{d.Number} {i.Amount / 100m:0.00}");
        await Db.SaveChangesAsync();
        return e;
    }

    private Task<Account> ControlAsync(DocType t) => ctx.SystemAccountAsync(t.IsSale() ? SystemAccounts.Receivable : SystemAccounts.Payable);

    /// <summary>Sets a credit against an invoice or bill. Called from either side.</summary>
    public Task ApplyAsync(int id, ApplyInput i) => ctx.AtomicAsync(async () =>
    {
        var a = await Db.Documents.Include(x => x.Contact).FirstOrDefaultAsync(x => x.Id == id) ?? throw new UserError("That document no longer exists.");
        var b = await Db.Documents.Include(x => x.Contact).FirstOrDefaultAsync(x => x.Id == i.DocumentId) ?? throw new UserError("Choose what to set it against.");
        await ApplyCoreAsync(a.Type.IsCredit() ? a : b, a.Type.IsCredit() ? b : a, i.Date, i.Amount);
        await Db.SaveChangesAsync();
    });

    private async Task ApplyCoreAsync(Document credit, Document target, DateOnly? on, long amount)
    {
        if (!credit.Type.IsCredit() || target.Type != credit.Type.Opposite()) throw new UserError("A credit note goes against an invoice, and a supplier credit against a bill.");
        if (credit.ContactId != target.ContactId) throw new UserError("These are for different contacts.");
        if (credit.Status != DocStatus.Approved || target.Status != DocStatus.Approved) throw new UserError("Approve both of them first.");
        if (amount <= 0) throw new UserError("Enter an amount.");
        if (amount > credit.Total - credit.Paid) throw new UserError($"There is only {(credit.Total - credit.Paid) / 100m:N2} left on {credit.Number}.");
        if (amount > target.Total - target.Paid) throw new UserError($"That is more than the {(target.Total - target.Paid) / 100m:N2} still owing on {target.Number}.");
        // Never before either document, or the aged reports for the days between would not agree with the ledger.
        var earliest = credit.Date > target.Date ? credit.Date : target.Date; var date = on is { } d && d > earliest ? d : earliest;
        var control = (await ControlAsync(credit.Type)).Id;
        // The two lines cancel out in the control account. The entry is there so it can be seen, dated and undone like any payment.
        var e = await ledger.PostAsync(date, $"{credit.Type.Title()} {credit.Number} set against {target.Number}", credit.Number, EntrySource.Credit,
            [new() { AccountId = control, Amount = amount, Memo = credit.Number }, new() { AccountId = control, Amount = -amount, Memo = target.Number }], credit.ContactId);
        foreach (var x in new[] { credit, target })
        {
            Db.Payments.Add(new Payment { DocumentId = x.Id, Date = date, BankAccountId = control, Amount = amount, JournalEntryId = e.Id });
            x.Paid += amount;
        }
        ctx.Log("Credit used", $"{credit.Number} against {target.Number} {amount / 100m:0.00}");
    }
}
