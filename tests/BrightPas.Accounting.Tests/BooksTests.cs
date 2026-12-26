using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public class BooksTests
{
    private static readonly DateOnly D = new(2026, 5, 10);

    [Fact]
    public async Task Invoice_and_payment_post_to_the_right_accounts()
    {
        await using var t = await TestBooks.NewAsync(); var id = await t.Doc(DocType.Invoice, 100m, D);
        Assert.Equal(11500, await t.Balance("610")); Assert.Equal(-10000, await t.Balance("200")); Assert.Equal(-1500, await t.Balance("820"));
        await t.Docs.PayAsync(id, new(D.AddDays(5), t.BankId, 11500)); Assert.Equal(0, await t.Balance("610")); Assert.Equal(11500, await t.Balance("090")); await t.CheckBalanced();
        await Assert.ThrowsAsync<UserError>(() => t.Docs.PayAsync(id, new(D, t.BankId, 1))); await Assert.ThrowsAsync<UserError>(() => t.Docs.VoidAsync(id));
    }

    [Fact]
    public async Task Voiding_a_payment_reopens_the_invoice_and_then_it_can_be_voided()
    {
        await using var t = await TestBooks.NewAsync(); var id = await t.Doc(DocType.Invoice, 100m, D); var entry = await t.Docs.PayAsync(id, new(D, t.BankId, 5000));
        await t.Ledger.VoidAsync(entry); Assert.Equal(0, (await t.Db.Documents.AsNoTracking().SingleAsync()).Paid);
        await t.Docs.VoidAsync(id); foreach (var a in new[] { "610", "200", "820", "090" }) Assert.Equal(0, await t.Balance(a));
    }

    [Fact]
    public async Task Unbalanced_journals_locked_dates_and_control_accounts_are_refused()
    {
        await using var t = await TestBooks.NewAsync();
        await Assert.ThrowsAsync<UserError>(() => t.Ledger.JournalAsync(new(D, "x", null, [new(t.BankId, 100, null), new(t.Acc["200"], -99, null)])));
        await Assert.ThrowsAsync<UserError>(() => t.Ledger.JournalAsync(new(D, "x", null, [new(t.Acc["610"], 100, null), new(t.Acc["200"], -100, null)])));
        (await t.Db.Companies.SingleAsync()).LockDate = D; await t.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<UserError>(() => t.Doc(DocType.Invoice, 5m, D)); Assert.Equal(0, await t.Db.Documents.CountAsync());
        await t.Doc(DocType.Invoice, 5m, D.AddDays(1));
    }

    [Fact]
    public async Task Gst_return_follows_the_basis()
    {
        foreach (var (basis, sales, buys) in new[] { (GstBasis.Invoice, 23000L, 11500L), (GstBasis.Payments, 7667L, 0L), (GstBasis.Hybrid, 23000L, 0L) })
        {
            await using var t = await TestBooks.NewAsync(basis); var id = await t.Doc(DocType.Invoice, 200m, D); await t.Doc(DocType.Bill, 100m, D, "453", "B1"); await t.Docs.PayAsync(id, new(D.AddDays(3), t.BankId, 7667));
            var r = await t.Gst.ReturnAsync(D); Assert.Equal((new DateOnly(2026, 4, 1), new DateOnly(2026, 5, 31), new DateOnly(2026, 6, 28)), (r.Period.From, r.Period.To, r.Period.Due));
            Assert.Equal(sales, r.Box5); Assert.Equal(buys, r.Box11); Assert.Equal(Money.GstInGross(sales, 1500) - Money.GstInGross(buys, 1500), r.Box15);
        }
    }

    [Fact]
    public async Task Part_payments_add_up_to_exactly_the_full_gst()
    {
        await using var t = await TestBooks.NewAsync(GstBasis.Payments); var id = await t.Doc(DocType.Invoice, 99.99m, D);
        foreach (var a in new long[] { 3333, 3333, 11499 - 6666 }) await t.Docs.PayAsync(id, new(D, t.BankId, a));
        Assert.Equal(1500, (await t.Gst.LinesAsync(D, D)).Sum(l => l.Gst));
    }

    [Fact]
    public async Task Only_the_taxable_part_of_a_mixed_receipt_is_claimed()
    {
        await using var t = await TestBooks.NewAsync(); await t.Doc(DocType.Bill, 100m, D, "453", "M1", inclusive: true, gst: 600);
        var r = await t.Gst.ReturnAsync(D); Assert.Equal(4600, r.Box11); Assert.Equal(600, r.Box12); Assert.Equal(600, await t.Balance("820"));
    }

    [Fact]
    public void Gst_due_dates_follow_inland_revenue()
    {
        Assert.Equal(new(2026, 5, 7), Gst.DueDate(new(2026, 3, 31))); Assert.Equal(new(2027, 1, 15), Gst.DueDate(new(2026, 11, 30))); Assert.Equal(new(2026, 6, 28), Gst.DueDate(new(2026, 5, 31))); Assert.Equal(new(2027, 1, 28), Gst.DueDate(new(2026, 12, 31)));
    }

    [Fact]
    public async Task Reports_agree_with_each_other()
    {
        await using var t = await TestBooks.NewAsync(demo: true); var last = TestBooks.Today; var start = Reports.YearStart(last, 3); Assert.Equal(new(2026, 4, 1), start); await t.CheckBalanced();
        var profit = (await t.Reports.ProfitAndLossAsync([(start, last, "")])).Sections[^1].Rows[0].Values[0]; var sheet = await t.Reports.BalanceSheetAsync(last); var rows = sheet.Sections.SelectMany(s => s.Rows).ToList();
        long Row(string label) => rows.Single(r => r.Label == label).Values[0];
        Assert.Equal(profit, Row("Current year earnings")); Assert.Equal(Row("Net assets"), Row("Total equity")); var trial = (await t.Reports.TrialBalanceAsync(last)).Sections[0].Rows[^1].Values; Assert.Equal(trial[0], trial[1]);
        Assert.Equal(Row("Accounts receivable"), (await t.Reports.AgedAsync(DocType.Invoice, last)).Sum(r => r.Total)); Assert.Equal(Row("Accounts payable"), (await t.Reports.AgedAsync(DocType.Bill, last)).Sum(r => r.Total));
        var view = await t.Forecast.RunAsync(6, await t.Db.Scenarios.Where(s => s.Name == "School contract").Select(s => s.Id).SingleAsync());
        Assert.Equal(rows.Where(r => r.Label.EndsWith("account", StringComparison.Ordinal)).Sum(r => r.Values[0]), view.Base.Opening); Assert.NotNull(view.Scenario); Assert.InRange(view.Base.Months[^1].Closing - view.Base.Closing, -10, 10); Assert.Single(view.Impacts);
        Assert.Contains(await t.Forecast.RecurringAsync(), r => r.Frequency == Frequency.Monthly);
        await t.Setup.RemoveDemoAsync(); Assert.Equal(0, await t.Db.Lines.CountAsync()); await t.Setup.RunAsync(new("Real Ltd", false, true, GstBasis.Invoice, 2, 3)); await Assert.ThrowsAsync<UserError>(t.Setup.RemoveDemoAsync);
    }

    private static StatementFile File(params (DateOnly, string, long)[] lines) => new("CSV", [], [], null, [.. lines.Select(l => new StatementLine(l.Item1, l.Item2, null, l.Item3, null))], []);

    [Fact]
    public async Task Bank_import_skips_duplicates_but_keeps_true_repeats()
    {
        await using var t = await TestBooks.NewAsync(); var coffee = (D, "COFFEE", -500L); Assert.Equal(2, (await t.Bank.ImportAsync(t.BankId, File(coffee, coffee))).Added);
        var again = await t.Bank.ImportAsync(t.BankId, File(coffee, coffee, (D, "LUNCH", -1500L))); Assert.Equal((1, 2), (again.Added, again.Duplicates));
    }

    [Fact]
    public async Task Bank_matching_suggests_invoices_history_and_recorded_entries_and_can_be_undone()
    {
        await using var t = await TestBooks.NewAsync(); await t.Doc(DocType.Invoice, 100m, D, number: "INV-77"); await t.Ledger.MoneyAsync(new(D, "Parking", null, t.BankId, -800, t.Acc["493"], TaxCode.Gst, null, null, null));
        await t.Bank.ImportAsync(t.BankId, File((D.AddDays(1), "ACME INV-77", 11500), (D.AddDays(1), "CITY PARKING", -800), (D.AddDays(1), "POWER CO 001", -23000), (D.AddDays(9), "POWER CO 002", -24000)));
        var lines = await t.Bank.LinesAsync(t.BankId, BankLineStatus.New); Assert.Equal(["document", "entry", null, null], lines.Select(l => l.Suggestion?.Kind));
        await t.Bank.CodeAsync(lines[2].Id, new(t.Acc["445"], TaxCode.Gst, null, null, false, null)); lines = await t.Bank.LinesAsync(t.BankId, BankLineStatus.New); Assert.Equal(t.Acc["445"], lines[2].Suggestion?.Id);
        Assert.Equal((3, 0), await t.Bank.AcceptAllAsync(t.BankId)); Assert.Equal(11500 - 800 - 23000 - 24000, await t.Balance("090")); Assert.Equal(0, await t.Balance("610")); await t.CheckBalanced();
        var paid = (await t.Bank.LinesAsync(t.BankId, BankLineStatus.Matched)).Single(l => l.Amount == 11500); await t.Bank.UndoAsync(paid.Id); Assert.Equal(11500, await t.Balance("610")); Assert.Single(await t.Bank.LinesAsync(t.BankId, BankLineStatus.New));
        var parking = (await t.Bank.LinesAsync(t.BankId, BankLineStatus.Matched)).Single(l => l.Amount == -800); await t.Bank.UndoAsync(parking.Id); Assert.Equal(-800 + 104, await t.Balance("493") * -1);
    }

    [Fact]
    public async Task Both_sides_of_a_transfer_share_one_entry()
    {
        await using var t = await TestBooks.NewAsync(); var savings = t.Acc["091"]; await t.Bank.ImportAsync(t.BankId, File((D, "TO SAVINGS", -5000))); await t.Bank.ImportAsync(savings, File((D, "FROM CHEQUE", 5000)));
        var line = (await t.Bank.LinesAsync(t.BankId, BankLineStatus.New)).Single(); await t.Bank.TransferAsync(line.Id, savings); var other = (await t.Bank.LinesAsync(savings, BankLineStatus.New)).Single(); Assert.Equal("entry", other.Suggestion?.Kind); await t.Bank.MatchEntryAsync(other.Id, other.Suggestion!.Id);
        await t.Bank.UndoAsync(line.Id); Assert.Equal(5000, await t.Balance("091")); await t.Bank.UndoAsync(other.Id); Assert.Equal(0, await t.Balance("091")); Assert.Equal(0, await t.Balance("090"));
    }

    [Fact]
    public async Task Xero_sales_file_imports_and_reports_bad_rows()
    {
        await using var t = await TestBooks.NewAsync();
        const string csv = "*ContactName,EmailAddress,*InvoiceNumber,Reference,*InvoiceDate,*DueDate,*Description,*Quantity,*UnitAmount,*AccountCode,*TaxType\nJo Bloggs,,TDS-1,,13/05/2026,20/05/2026,Procedure,1,1000.00,200,OUTPUT2\nJo Bloggs,,TDS-1,,13/05/2026,20/05/2026,Exempt part,1,50.00,200,NONE\nPat Smith,,TDS-2,,14/05/2026,21/05/2026,Procedure,1,10,998,OUTPUT2\n";
        var r = await t.Import.DocumentsAsync(DocType.Invoice, csv, true); Assert.Equal(1, r.Added); Assert.Contains("998", Assert.Single(r.Problems)); var d = await t.Db.Documents.AsNoTracking().SingleAsync(); Assert.Equal((120000L, 15000L, DocStatus.Approved), (d.Total, d.Gst, d.Status));
        Assert.Equal(1, (await t.Import.DocumentsAsync(DocType.Invoice, csv, true)).Skipped);
    }

    [Fact]
    public async Task Receipts_are_filed_once_and_released_when_voided()
    {
        await using var t = await TestBooks.NewAsync(); t.Db.Receipts.Add(new() { FileName = "r.jpg" }); await t.Db.SaveChangesAsync(); var id = t.Db.Receipts.Single().Id; var input = new MoneyInput(D, "Shop", null, t.BankId, -2300, t.Acc["453"], TaxCode.Gst, null, null, id);
        var e = await t.Ledger.MoneyAsync(input); await Assert.ThrowsAsync<UserError>(() => t.Ledger.MoneyAsync(input)); Assert.Equal(-2300, await t.Balance("090")); await t.Ledger.VoidAsync(e); Assert.Equal(ReceiptStatus.Inbox, (await t.Db.Receipts.AsNoTracking().SingleAsync()).Status);
    }

    [Fact]
    public async Task Wrong_passwords_lock_and_changes_sign_people_out()
    {
        await using var t = await TestBooks.NewAsync(); await t.Users.CreateAsync("Lee", "correct horse battery", UserRole.Owner); var p = await t.Users.SignInAsync("LEE", "correct horse battery"); Assert.True(await t.Users.StillValidAsync(p));
        for (var i = 0; i < 5; i++) await Assert.ThrowsAsync<UserError>(() => t.Users.SignInAsync("lee", "nope")); await Assert.ThrowsAsync<UserError>(() => t.Users.SignInAsync("lee", "correct horse battery"));
        t.Clock.Now += TimeSpan.FromMinutes(16); await t.Users.SignInAsync("lee", "correct horse battery"); var id = t.Db.Users.Single().Id; await Assert.ThrowsAsync<UserError>(() => t.Users.UpdateAsync(id, UserRole.Viewer, false, null)); await t.Users.UpdateAsync(id, UserRole.Owner, false, "another long phrase"); Assert.False(await t.Users.StillValidAsync(p));
    }

    [Fact]
    public async Task Demo_books_show_every_feature_and_clear_completely()
    {
        await using var t = await TestBooks.NewAsync(demo: true); var db = t.Db; Assert.All(new[] { await db.Departments.CountAsync(), await db.Budgets.CountAsync(), await db.Repeating.CountAsync(), await db.Depreciation.CountAsync(), await db.Orders.CountAsync() }, n => Assert.True(n > 0)); Assert.All(await t.Assets.CheckAsync(), c => Assert.Equal(c.Books, c.Register));
        // Things only a person or a host adds, so that clearing is tried on them too.
        var bill = await db.Documents.FirstAsync(d => d.Type == DocType.Bill && d.Paid == 0 && d.Status == DocStatus.Approved); await t.Runs.CreateAsync(new(TestBooks.Today, t.Acc["090"], PaymentFileFormat.List, [new(bill.Id, 100)])); db.RemindersSent.Add(new() { DocumentId = bill.Id, Stage = 1, SentUtc = DateTime.UtcNow, To = "a@example.com" }); db.ReminderSettings.Add(new()); db.SourceLinks.Add(new() { SourceId = "1", DocumentId = bill.Id });
        db.Feed.Add(new() { IncomeAccountId = t.Acc["200"], BankAccountId = t.Acc["090"], TakingsAccountId = t.Acc["091"] }); await db.SaveChangesAsync(); await t.Setup.RemoveDemoAsync();
        await db.Database.OpenConnectionAsync(); using var ask = db.Database.GetDbConnection().CreateCommand();
        foreach (var type in db.Model.GetEntityTypes().Where(e => e.ClrType != typeof(MailSettings) && e.ClrType != typeof(AppUser)))
        {
            // Every table by name, so that one added later can't be forgotten.
            ask.CommandText = $"SELECT COUNT(*) FROM {(type.GetSchema() is { } schema ? $"[{schema}]." : "")}[{type.GetTableName()}]"; Assert.True(Convert.ToInt32(await ask.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture) == 0, type.GetTableName());
        }
    }
}
