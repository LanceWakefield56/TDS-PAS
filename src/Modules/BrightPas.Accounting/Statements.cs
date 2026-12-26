using MigraDoc.DocumentObjectModel;
using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>One open invoice, or unused credit, on a statement. Cents; credits are negative.</summary>
public sealed record StatementRow(DateOnly Date, DateOnly? Due, string Number, long Total, long Paid, long Owing);
/// <summary>What a customer owes today. Ages are not due yet, 1 to 30 days late, 31 to 60, 61 to 90, and older.</summary>
public sealed record StatementView(int ContactId, string Name, DateOnly Date, List<StatementRow> Lines, long[] Ages, long Overdue, long Total);
/// <summary>What a bulk send did, with a reason for each one that didn't go.</summary>
public sealed record SendResult(int Sent, List<string> Problems);
/// <summary>A customer with overdue invoices. Stage is the reminder that would go next, or 0 when none is due; Why says why not.</summary>
public sealed record OverdueContact(int ContactId, string Name, string? Email, int Invoices, long Owing, int OldestDays, int Stage, DateTime? LastSentUtc, string? Why);
/// <summary>When reminders go, as typed. Days late for each stage; Minimum is in cents.</summary>
public sealed record ReminderInput(bool Automatic, int FirstDays, int SecondDays, int FinalDays, long Minimum);

/// <summary>Customer statements, and reminders about overdue invoices.</summary>
public sealed class Statements(BooksContext ctx, Mailer mailer)
{
    /// <summary>Days to leave between two reminders about the same invoice, whatever the settings.</summary>
    private const int DaysBetween = 7;
    /// <summary>Failures in a row after which a bulk send gives up, as the mail server is probably down.</summary>
    private const int GiveUpAfter = 3;
    private BooksDb Db => ctx.Db;

    // ---- Statements
    public async Task<StatementView> ReadAsync(int contactId)
    {
        var today = await ctx.TodayAsync(); var contact = await Db.Contacts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == contactId) ?? throw new UserError("That contact no longer exists.");
        var docs = await Db.Documents.AsNoTracking().Where(d => d.ContactId == contactId && (d.Type == DocType.Invoice || d.Type == DocType.CreditNote) && d.Status == DocStatus.Approved && d.Paid < d.Total).OrderBy(d => d.Date).ThenBy(d => d.Id).ToListAsync();
        var rows = docs.Select(d => d.Type == DocType.Invoice ? new StatementRow(d.Date, d.DueDate, d.Number, d.Total, d.Paid, d.Total - d.Paid) : new StatementRow(d.Date, null, d.Number, -d.Total, -d.Paid, d.Paid - d.Total)).ToList();
        var ages = new long[5]; foreach (var r in rows) ages[r.Due is { } due ? (today.DayNumber - due.DayNumber) switch { <= 0 => 0, <= 30 => 1, <= 60 => 2, <= 90 => 3, _ => 4 } : 0] += r.Owing;
        return new(contactId, contact.Name, today, rows, ages, ages[1..].Sum(), ages.Sum());
    }

    public async Task<(string Name, byte[] Data)> PdfAsync(int contactId)
    {
        var s = await ReadAsync(contactId); if (s.Lines.Count == 0) throw new UserError($"{s.Name} doesn't owe anything.");
        return (Mailer.FileName($"Statement {s.Name} {s.Date:yyyy-MM-dd}", ".pdf"), Render(s, await ctx.CompanyAsync(), await Db.Contacts.AsNoTracking().FirstAsync(c => c.Id == contactId)));
    }

    /// <summary>Lays out a statement: every open item, then the total by how late it is.</summary>
    private static byte[] Render(StatementView s, Company c, Contact to)
    {
        var culture = DocumentPdf.Culture(c); string Money(long cents) => (cents / 100m).ToString("N2", culture); string Date(DateOnly x) => x.ToString("d MMM yyyy", culture);
        var (doc, page) = DocumentPdf.Start(c, $"Statement for {s.Name}", "Statement", "Statement", [("Date", Date(s.Date)), ($"Owing {c.Currency}", Money(s.Total)), ("Overdue", s.Overdue > 0 ? Money(s.Overdue) : null)], "To", to);
        page.AddParagraph().Format.SpaceAfter = "3mm";
        var t = DocumentPdf.Grid(page, [("Date", "2.6cm"), ("Number", "3.4cm"), ("Due", "2.6cm"), ("Total", "2.8cm"), ("Paid", "2.8cm"), ("Owing", "2.8cm")], 3);
        foreach (var l in s.Lines)
        {
            var row = DocumentPdf.Row(t, 3); row.Cells[0].AddParagraph(Date(l.Date)); row.Cells[1].AddParagraph(l.Number); row.Cells[2].AddParagraph(l.Due is { } due ? Date(due) : "Credit"); if (l.Due < s.Date) row.Cells[2].Format.Font.Bold = true;
            row.Cells[3].AddParagraph(Money(l.Total)); row.Cells[4].AddParagraph(Money(l.Paid)); row.Cells[5].AddParagraph(Money(l.Owing));
        }
        DocumentPdf.Totals(t, [($"Total owing {c.Currency}", Money(s.Total), true)]); page.AddParagraph().Format.SpaceAfter = "4mm";
        var ages = DocumentPdf.Grid(page, [("Not due yet", "3.4cm"), ("1 to 30 days late", "3.4cm"), ("31 to 60", "3.4cm"), ("61 to 90", "3.4cm"), ("Over 90", "3.4cm")], 0); var a = DocumentPdf.Row(ages, 0); for (var i = 0; i < 5; i++) a.Cells[i].AddParagraph(Money(s.Ages[i]));
        if (!string.IsNullOrEmpty(c.PaymentDetails) && s.Total > 0) { var p = page.AddParagraph(); p.Format.SpaceBefore = "6mm"; p.Format.KeepWithNext = true; p.AddFormattedText("How to pay", TextFormat.Bold); DocumentPdf.Lines(page.Elements, c.PaymentDetails); }
        return DocumentPdf.Finish(doc);
    }

    /// <summary>What the statement email will say unless it is changed.</summary>
    public async Task<EmailDraft> DraftAsync(int contactId)
    {
        var s = await ReadAsync(contactId); var c = await ctx.CompanyAsync(); var owing = Amount(s.Total, c); var from = await mailer.FromAsync(); var email = await Db.Contacts.Where(x => x.Id == contactId).Select(x => x.Email).FirstAsync();
        return new(from is not null, from, email, $"Statement from {c.Name}", $"Hello,\n\nYour statement is attached. {(s.Total <= 0 ? "Nothing is owing." : s.Overdue > 0 ? $"{owing} is owing, of which {Amount(s.Overdue, c)} is overdue." : $"{owing} is owing.")}\n\nThank you,\n{c.Name}");
    }

    private static string Amount(long cents, Company c) => $"{c.Currency} {(cents / 100m).ToString("N2", DocumentPdf.Culture(c))}";

    public async Task SendAsync(int contactId, EmailInput i)
    {
        var (name, pdf) = await PdfAsync(contactId); var to = await mailer.SendFileAsync(i, name, pdf);
        ctx.Log("Emailed statement", $"{await Db.Contacts.Where(c => c.Id == contactId).Select(c => c.Name).FirstAsync()} to {to}"); await Db.SaveChangesAsync();
    }

    /// <summary>Emails a statement to each contact, with the usual wording.</summary>
    public Task<SendResult> SendAllAsync(IReadOnlyList<int> contactIds) => EachAsync(contactIds, async id => { var d = await DraftAsync(id); await SendAsync(id, new(d.To, d.Subject, d.Message)); });

    private async Task<SendResult> EachAsync(IReadOnlyList<int> contactIds, Func<int, Task> send)
    {
        if (contactIds.Count > 0 && await mailer.FromAsync() is null) throw new UserError("Email isn't set up yet. The owner can do that in Settings.");
        var sent = 0; var failed = 0; var problems = new List<string>(); var ids = contactIds.Distinct().ToList(); var names = await Db.Contacts.AsNoTracking().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
        foreach (var id in ids)
        {
            if (!names.TryGetValue(id, out var c)) continue;
            if (string.IsNullOrWhiteSpace(c.Email)) { problems.Add($"{c.Name}: no email address."); continue; }
            try { await send(id); sent++; failed = 0; }
            catch (UserError e) { Db.ChangeTracker.Clear(); problems.Add($"{c.Name}: {e.Message}"); if (++failed == GiveUpAfter) { problems.Add("Stopped, because several in a row failed. The rest were not sent."); break; } }
        }
        return new(sent, problems);
    }

    // ---- Overdue reminders
    public async Task<ReminderSettings> SettingsAsync() => await Db.ReminderSettings.AsNoTracking().FirstOrDefaultAsync() ?? new();

    public Task SaveSettingsAsync(ReminderInput i) => ctx.AtomicAsync(async () =>
    {
        if (i.FirstDays < 1 || i.SecondDays <= i.FirstDays || i.FinalDays <= i.SecondDays || i.FinalDays > 365) throw new UserError("Each reminder has to be later than the one before, and within a year.");
        var s = await Db.ReminderSettings.FirstOrDefaultAsync(); if (s is null) Db.ReminderSettings.Add(s = new());
        (s.Automatic, s.FirstDays, s.SecondDays, s.FinalDays, s.Minimum, s.Problem) = (i.Automatic, i.FirstDays, i.SecondDays, i.FinalDays, Math.Max(0, i.Minimum), null);
        ctx.Log("Reminder settings changed", $"{(i.Automatic ? "Automatic" : "By hand")}, {i.FirstDays}/{i.SecondDays}/{i.FinalDays} days"); await Db.SaveChangesAsync();
    });

    /// <summary>One overdue invoice and the reminder it is due next. Stage is 0 when none is due today.</summary>
    private sealed record Late(int Id, int ContactId, string Number, DateOnly Due, long Owing, int Days, int Stage, DateTime? LastSent);

    private async Task<(List<Late> Invoices, Dictionary<int, long> Credits)> LateAsync(ReminderSettings s)
    {
        var today = await ctx.TodayAsync(); var now = ctx.UtcNow;
        var docs = await Db.Documents.AsNoTracking().Where(d => d.Type == DocType.Invoice && d.Status == DocStatus.Approved && d.Paid < d.Total && d.DueDate < today).Select(d => new { d.Id, d.ContactId, d.Number, d.DueDate, Owing = d.Total - d.Paid }).ToListAsync();
        var sent = (await Db.RemindersSent.AsNoTracking().Where(r => Db.Documents.Any(d => d.Id == r.DocumentId && d.Paid < d.Total)).ToListAsync()).GroupBy(r => r.DocumentId).ToDictionary(g => g.Key, g => g.MaxBy(r => r.Stage)!);
        var credits = await Db.Documents.Where(d => d.Type == DocType.CreditNote && d.Status == DocStatus.Approved && d.Paid < d.Total).GroupBy(d => d.ContactId).Select(g => new { g.Key, Left = g.Sum(d => d.Total - d.Paid) }).ToDictionaryAsync(x => x.Key, x => x.Left);
        return ([.. docs.Select(d =>
        {
            var last = sent.GetValueOrDefault(d.Id); var days = today.DayNumber - d.DueDate.DayNumber; var next = (last?.Stage ?? 0) + 1;
            var due = next <= 3 && d.Owing >= s.Minimum && days >= (next switch { 1 => s.FirstDays, 2 => s.SecondDays, _ => s.FinalDays }) && (last is null || (now - last.SentUtc).TotalDays >= DaysBetween - 0.5);
            return new Late(d.Id, d.ContactId, d.Number, d.DueDate, d.Owing, days, due ? next : 0, last?.SentUtc);
        })], credits);
    }

    /// <summary>Everyone with overdue invoices, and what would be sent to them now or why nothing would.</summary>
    public async Task<List<OverdueContact>> OverdueAsync()
    {
        var (late, credits) = await LateAsync(await SettingsAsync()); var ids = late.Select(l => l.ContactId).Distinct().ToList(); var contacts = await Db.Contacts.AsNoTracking().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
        return [.. late.GroupBy(l => l.ContactId).Select(g =>
        {
            var c = contacts[g.Key]; var owing = g.Sum(l => l.Owing); var stage = g.Max(l => l.Stage); var last = g.Max(l => l.LastSent);
            var why = c.NoReminders ? "Reminders are off for them" : credits.GetValueOrDefault(g.Key) >= owing ? "They have unused credits to cover it" : string.IsNullOrWhiteSpace(c.Email) ? "No email address" : stage > 0 ? null : last is null ? "Too soon or too small" : "Already reminded";
            return new OverdueContact(g.Key, c.Name, c.Email, g.Count(), owing, g.Max(l => l.Days), why is null ? stage : 0, last, why);
        }).OrderByDescending(o => o.Owing)];
    }

    /// <summary>Sends the reminders that are due, one email per customer with a statement attached. Null means everyone.</summary>
    public async Task<SendResult> RemindAsync(IReadOnlyList<int>? contactIds)
    {
        var due = (await OverdueAsync()).Where(o => o.Stage > 0 && (contactIds is null || contactIds.Contains(o.ContactId))).Select(o => o.ContactId).ToList();
        return await EachAsync(due, RemindOneAsync);
    }

    private async Task RemindOneAsync(int contactId)
    {
        var s = await SettingsAsync(); var c = await ctx.CompanyAsync(); var late = (await LateAsync(s)).Invoices.Where(l => l.ContactId == contactId && l.Stage > 0).OrderBy(l => l.Due).ToList(); if (late.Count == 0) return;
        var to = await Db.Contacts.Where(x => x.Id == contactId).Select(x => x.Email).FirstAsync() ?? ""; var culture = DocumentPdf.Culture(c); var stage = late.Max(l => l.Stage); var (name, pdf) = await PdfAsync(contactId);
        var list = string.Join('\n', late.Select(l => $"  {l.Number}, due {l.Due.ToString("d MMMM yyyy", culture)}, {Amount(l.Owing, c)}")); var one = late.Count == 1;
        var (subject, opening) = stage switch
        {
            1 => ("Payment reminder", $"This is a friendly reminder that {(one ? "this invoice is" : "these invoices are")} now overdue:"),
            2 => ("Second payment reminder", $"We wrote to you earlier about {(one ? "this overdue invoice" : "overdue invoices")}, and still have not received payment for:"),
            _ => ("Final payment reminder", $"This is our final reminder about {(one ? "this overdue invoice" : "these overdue invoices")}. Please pay now, or contact us to talk about it:")
        };
        // Written down first and taken back if it fails, so two of these running at once can't both send it.
        var now = ctx.UtcNow; await ctx.AtomicAsync(async () => { Db.RemindersSent.AddRange(late.Select(l => new ReminderSent { DocumentId = l.Id, Stage = l.Stage, SentUtc = now, To = Ledger.Trim(to, 500) ?? "" })); await Db.SaveChangesAsync(); });
        try { await mailer.SendFileAsync(new(to, $"{subject} from {c.Name}", $"Hello,\n\n{opening}\n\n{list}\n\nA full statement is attached. If you have already paid, thank you, and please ignore this.\n\nThank you,\n{c.Name}"), name, pdf); }
        catch (UserError) { var ids = late.Select(l => l.Id).ToList(); await Db.RemindersSent.Where(r => ids.Contains(r.DocumentId) && r.SentUtc == now).ExecuteDeleteAsync(); throw; }
        ctx.Log("Reminder sent", $"{string.Join(", ", late.Select(l => l.Number))} to {to}"); await Db.SaveChangesAsync();
    }

    /// <summary>Sends due reminders by itself when that is turned on: weekdays from 8 am to 6 pm, at most once an hour.</summary>
    public async Task RunAsync()
    {
        var s = await SettingsAsync(); var now = await ctx.NowAsync();
        if (!s.Automatic || now.Hour is < 8 or >= 18 || now.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || s.LastRunUtc > ctx.UtcNow.AddHours(-1)) return;
        string? problem = null; try { var r = await RemindAsync(null); problem = r.Problems.Count > 0 ? Ledger.Trim(string.Join(" ", r.Problems), 500) : null; } catch (UserError e) { problem = e.Message; }
        Db.ChangeTracker.Clear(); var at = ctx.UtcNow; await Db.ReminderSettings.ExecuteUpdateAsync(x => x.SetProperty(r => r.LastRunUtc, at).SetProperty(r => r.Problem, problem));
    }
}
