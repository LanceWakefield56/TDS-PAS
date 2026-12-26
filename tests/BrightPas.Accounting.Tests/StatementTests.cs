using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting.Tests;

public class StatementTests
{
    private static readonly DateOnly Today = TestBooks.Today;
    private static async Task<TestBooks> BooksAsync(FakeMail? mail = null, string? email = "pay@acme.example")
    {
        var t = await TestBooks.NewAsync(); if (mail is not null) await t.Mail.SaveAsync(new("127.0.0.1", mail.Port, MailSecurity.None, null, null, "books@test.example", false));
        t.Db.Contacts.Add(new() { Name = "Acme", Email = email }); await t.Db.SaveChangesAsync(); return t;
    }
    /// <summary>An invoice that was due this many days ago.</summary>
    private static Task<int> Late(TestBooks t, int days, decimal price = 100m, string who = "Acme") => t.Docs.SaveAsync(null, new(DocType.Invoice, null, null, who, Today.AddDays(-days - 20), Today.AddDays(-days), null, null, false, [new("Work", 1, price, t.Acc["200"], TaxCode.Gst)], true, null, null));
    private static async Task<int> ContactId(TestBooks t, string name = "Acme") => await t.Db.Contacts.Where(c => c.Name == name).Select(c => c.Id).SingleAsync();

    [Fact]
    public async Task A_statement_lists_what_is_open_and_adds_up_by_age()
    {
        await using var t = await BooksAsync(); var part = await Late(t, 40); await t.Docs.PayAsync(part, new(Today, t.BankId, 1_500)); await Late(t, -5, 200m); var paid = await Late(t, 10); await t.Docs.PayAsync(paid, new(Today, t.BankId, 11_500)); await t.Doc(DocType.CreditNote, 10m, Today); await t.Doc(DocType.Bill, 999m, Today, "453", "B1");
        var s = await t.Statements.ReadAsync(await ContactId(t)); Assert.Equal(3, s.Lines.Count); Assert.Equal(10_000 + 23_000 - 1_150, s.Total); Assert.Equal(10_000, s.Overdue); Assert.Equal([21_850, 0, 10_000, 0, 0], s.Ages);
        var (name, pdf) = await t.Statements.PdfAsync(await ContactId(t)); Assert.Equal("Statement Acme 2026-06-15.pdf", name); Assert.Equal("%PDF"u8.ToArray(), pdf[..4]);
        if (Environment.GetEnvironmentVariable("BPA_TEST_PDF") is { Length: > 0 } folder) await File.WriteAllBytesAsync(Path.Combine(folder, "statement.pdf"), pdf);
    }

    [Fact]
    public async Task Statements_can_be_emailed_to_everyone_who_owes_and_say_who_was_missed()
    {
        using var mail = new FakeMail(); await using var t = await BooksAsync(mail); await Late(t, 5); await Late(t, 5, who: "No Address Ltd"); var r = await t.Statements.SendAllAsync([await ContactId(t), await ContactId(t, "No Address Ltd")]);
        Assert.Equal(1, r.Sent); Assert.Contains("No Address Ltd", Assert.Single(r.Problems)); Assert.Contains("pay@acme.example", Assert.Single(mail.Messages).To.ToString()); Assert.Single(mail.Messages[0].Attachments);
    }

    [Fact]
    public async Task Each_reminder_goes_once_and_the_next_waits_its_turn()
    {
        using var mail = new FakeMail(); await using var t = await BooksAsync(mail); await Late(t, 8); await Late(t, 30); await Late(t, 3);
        Assert.Equal(1, (await t.Statements.RemindAsync(null)).Sent); var m = Assert.Single(mail.Messages); Assert.Contains("INV-0001", m.TextBody); Assert.Contains("INV-0002", m.TextBody); Assert.DoesNotContain("INV-0003", m.TextBody);
        Assert.Equal(0, (await t.Statements.RemindAsync(null)).Sent); Assert.Equal(2, await t.Db.RemindersSent.CountAsync());
        // A week on, the older one is due its second; the newer one isn't 21 days late yet, and the third has now reached 7 days.
        t.Clock.Now = t.Clock.Now.AddDays(7); await t.Statements.RemindAsync(null); Assert.Equal(2, mail.Messages.Count); Assert.Equal([(2, 2), (3, 1)], (await t.Db.RemindersSent.Where(r => r.SentUtc > t.Clock.Now.UtcDateTime.AddDays(-1)).OrderBy(r => r.DocumentId).ToListAsync()).Select(r => (r.DocumentId, r.Stage)));
    }

    [Fact]
    public async Task Nobody_is_chased_who_should_not_be()
    {
        using var mail = new FakeMail(); await using var t = await BooksAsync(mail, null); await Late(t, 10); await Late(t, 10, who: "Leave Alone"); await Late(t, 10, 2m, "Small"); var c = await t.Db.Contacts.Where(x => x.Name != "Acme").ToListAsync(); foreach (var x in c) { x.Email = "a@b.example"; x.NoReminders = x.Name == "Leave Alone"; }
        await Late(t, 10, who: "In Credit"); (await t.Db.Contacts.SingleAsync(x => x.Name == "In Credit")).Email = "c@d.example"; await t.Db.SaveChangesAsync(); await t.Docs.SaveAsync(null, new(DocType.CreditNote, null, null, "In Credit", Today, Today, null, null, false, [new("x", 1, 100, t.Acc["200"], TaxCode.Gst)], true, null, null));
        await t.Statements.RemindAsync(null); Assert.Empty(mail.Messages); var list = await t.Statements.OverdueAsync(); Assert.Equal(4, list.Count); Assert.All(list, o => Assert.NotNull(o.Why));
    }

    [Fact]
    public async Task A_reminder_that_fails_is_not_counted_as_sent()
    {
        using var mail = new FakeMail { Refuse = "pay@" }; await using var t = await BooksAsync(mail); await Late(t, 10); var r = await t.Statements.RemindAsync(null); Assert.Equal(0, r.Sent); Assert.Contains("Acme", Assert.Single(r.Problems)); Assert.Equal(0, await t.Db.RemindersSent.CountAsync());
    }

    [Fact]
    public async Task Automatic_reminders_only_go_out_when_on_and_in_working_hours()
    {
        using var mail = new FakeMail(); await using var t = await BooksAsync(mail); await Late(t, 10); await t.Statements.RunAsync(); Assert.Empty(mail.Messages); await t.Statements.SaveSettingsAsync(new(true, 7, 21, 45, 500));
        t.Clock.Now = new(2026, 6, 14, 10, 0, 0, TimeSpan.Zero); await t.Statements.RunAsync(); Assert.Empty(mail.Messages); // 10 pm on Sunday
        t.Clock.Now = new(2026, 6, 14, 22, 0, 0, TimeSpan.Zero); await t.Statements.RunAsync(); Assert.Single(mail.Messages); Assert.NotNull((await t.Db.ReminderSettings.AsNoTracking().SingleAsync()).LastRunUtc);
        await Assert.ThrowsAsync<UserError>(() => t.Statements.SaveSettingsAsync(new(true, 21, 7, 45, 0)));
    }
}
