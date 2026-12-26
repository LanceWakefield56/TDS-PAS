using System.Net.Sockets;
using System.Security.Cryptography;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace BrightPas.Accounting;

/// <summary>An email to send with an invoice or credit note, as changed by the user. Password is only for saving it as a file.</summary>
public sealed record EmailInput(string? To, string? Subject, string? Message, string? Password = null);
/// <summary>The suggested email. Ready is false until a mail server is set up.</summary>
public sealed record EmailDraft(bool Ready, string? From, string? To, string Subject, string Message);
/// <summary>Mail server settings as typed. An empty password keeps the saved one, unless the server changed.</summary>
public sealed record MailInput(string? Host, int Port, MailSecurity Security, string? UserName, string? Password, string? FromAddress, bool CopyToSelf);
/// <summary>Mail server settings for the screen. The password is never sent back, only whether there is one.</summary>
public sealed record MailView(string Host, int Port, MailSecurity Security, string? UserName, bool HasPassword, string FromAddress, bool CopyToSelf);

/// <summary>Sends invoices and credit notes as a PDF through the business's own mail server.</summary>
public sealed class Mailer(BooksContext ctx, IDataProtectionProvider protection)
{
    private BooksDb Db => ctx.Db;
    private IDataProtector Protector => protection.CreateProtector("BrightPas.Accounting.MailPassword");

    // ---- Settings
    public async Task<MailView?> SettingsAsync() => await Db.Mail.AsNoTracking().FirstOrDefaultAsync() is { } m ? new(m.Host, m.Port, m.Security, m.UserName, m.Password is not null, m.FromAddress, m.CopyToSelf) : null;

    public Task SaveAsync(MailInput i) => ctx.AtomicAsync(async () =>
    {
        var m = await Db.Mail.FirstOrDefaultAsync(); if (m is null) Db.Mail.Add(m = new());
        var host = Ledger.Trim(i.Host, 200) ?? throw new UserError("Enter the mail server.");
        if (Uri.CheckHostName(host) == UriHostNameType.Unknown) throw new UserError("Check the mail server. It looks like smtp.example.com.");
        if (i.Port is < 1 or > 65535) throw new UserError("Check the port. It is usually 587 or 465.");
        var user = Ledger.Trim(i.UserName, 200); var from = Address(i.FromAddress, "Enter the address to send from.").Address;
        if (user is not null && i.Security == MailSecurity.None) throw new UserError("A password can't be sent without encryption. Choose STARTTLS or TLS.");
        // Otherwise anyone who can change the server could have the saved password sent to one of their own.
        var moved = m.Host != host || m.Port != i.Port || m.Security != i.Security || m.UserName != user;
        if (user is null) m.Password = null;
        else if (!string.IsNullOrEmpty(i.Password)) m.Password = Protector.Protect(i.Password);
        else if (moved || m.Password is null) throw new UserError("Enter the email password.");
        m.Host = host; m.Port = i.Port; m.Security = i.Security; m.UserName = user; m.FromAddress = from; m.CopyToSelf = i.CopyToSelf;
        ctx.Log("Email settings changed", $"{host} {from}"); await Db.SaveChangesAsync();
    });

    public Task RemoveAsync() => ctx.AtomicAsync(async () => { await Db.Mail.ExecuteDeleteAsync(); ctx.Log("Email settings removed", ""); await Db.SaveChangesAsync(); });

    public async Task TestAsync()
    {
        var c = await ctx.CompanyAsync(); var m = await RequireAsync();
        await SendAsync(m, Build(m.FromAddress, c.Name, [MailboxAddress.Parse(m.FromAddress)], "Test from BrightPas Accounting", "Email is set up and working.", null));
    }

    // ---- Documents
    private async Task<(Document Doc, Company Company, string? CreditFor, bool Credited)> LoadAsync(int id)
    {
        var d = await Db.Documents.AsNoTracking().Include(x => x.Lines).Include(x => x.Contact).FirstOrDefaultAsync(x => x.Id == id) ?? throw new UserError("That document no longer exists.");
        if (!d.Type.IsSale()) throw new UserError("Only invoices and credit notes can be sent.");
        return (d, await ctx.CompanyAsync(), d.CreditForId is { } f ? await Db.Documents.Where(x => x.Id == f).Select(x => x.Number).FirstOrDefaultAsync() : null,
            await Db.Payments.AnyAsync(p => p.DocumentId == id && Db.Entries.Any(e => e.Id == p.JournalEntryId && e.Source == EntrySource.Credit)));
    }

    private static string FileName(Document d, string extension) => FileName($"{d.Type.Title()} {d.Number}", extension);
    /// <summary>A name safe to use for a file.</summary>
    public static string FileName(string name, string extension) => new string([.. name.Select(ch => char.IsLetterOrDigit(ch) || ch is ' ' or '-' or '_' ? ch : '-')]) + extension;

    public async Task<(string Name, byte[] Data)> PdfAsync(int id) { var (d, c, f, credited) = await LoadAsync(id); return (FileName(d, ".pdf"), DocumentPdf.Render(d, c, f, credited)); }

    /// <summary>What the email will say unless it is changed.</summary>
    public async Task<EmailDraft> DraftAsync(int id)
    {
        var (d, c, creditFor, _) = await LoadAsync(id); var m = await Db.Mail.AsNoTracking().FirstOrDefaultAsync(); var culture = DocumentPdf.Culture(c);
        string Amount(long cents) => $"{c.Currency} {(cents / 100m).ToString("N2", culture)}";
        var owing = d.Total - d.Paid;
        var body = d.Type == DocType.CreditNote ? $"Credit note {d.Number} for {Amount(d.Total)} is attached{(creditFor is null ? "" : $". It is for invoice {creditFor}")}."
            : owing <= 0 ? $"Invoice {d.Number} is attached for your records. It has been paid in full."
            : $"Invoice {d.Number} is attached. {Amount(owing)} is due on {d.DueDate.ToString("d MMMM yyyy", culture)}.";
        return new(m is not null, m?.FromAddress, d.Contact.Email, $"{d.Type.Title()} {d.Number} from {c.Name}", $"Hello,\n\n{body}\n\nThank you,\n{c.Name}");
    }

    private async Task<(MimeMessage Message, string To, Document Doc)> ComposeAsync(int id, EmailInput i, MailSettings? m)
    {
        var (d, c, creditFor, credited) = await LoadAsync(id);
        if (d.Status != DocStatus.Approved) throw new UserError($"Approve the {d.Type.Noun()} before sending it.");
        var to = Recipients(i.To);
        var subject = Ledger.Trim(i.Subject, 200) ?? throw new UserError("Enter a subject.");
        return (Build(m?.FromAddress, c.Name, to, subject, Ledger.Trim(i.Message, 5000) ?? "", (FileName(d, ".pdf"), DocumentPdf.Render(d, c, creditFor, credited))), string.Join(", ", to.Select(a => a.Address)), d);
    }

    public async Task SendAsync(int id, EmailInput i)
    {
        var m = await RequireAsync(); var (message, to, doc) = await ComposeAsync(id, i, m);
        if (m.CopyToSelf) message.Bcc.Add(MailboxAddress.Parse(m.FromAddress));
        await SendAsync(m, message);
        await ctx.AtomicAsync(async () =>
        {
            var d = await Db.Documents.Include(x => x.Contact).FirstAsync(x => x.Id == id); d.EmailedUtc = ctx.UtcNow; d.EmailedTo = Ledger.Trim(to, 500); d.Contact.Email ??= Ledger.Trim(to, 200);
            ctx.Log($"Emailed {doc.Type.Noun()}", $"{doc.Number} to {to}"); await Db.SaveChangesAsync();
        });
    }

    /// <summary>The same email as a file that opens in a mail program, ready to send from there.</summary>
    public async Task<(string Name, byte[] Data)> FileAsync(int id, EmailInput i)
    {
        var (message, _, d) = await ComposeAsync(id, i, await Db.Mail.AsNoTracking().FirstOrDefaultAsync());
        message.Headers.Add("X-Unsent", "1"); // Tells Outlook it is a draft, not something received.
        using var ms = new MemoryStream(); await message.WriteToAsync(ms); return (FileName(d, ".eml"), ms.ToArray());
    }

    private static List<MailboxAddress> Recipients(string? text)
    {
        var to = (text ?? "").Split([',', ';', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(a => Address(a, "")).ToList();
        return to.Count switch { 0 => throw new UserError("Enter an email address to send it to."), > 10 => throw new UserError("Send to ten addresses at most."), _ => to };
    }

    /// <summary>Who emails come from, or null when email isn't set up.</summary>
    public async Task<string?> FromAsync() => (await Db.Mail.AsNoTracking().FirstOrDefaultAsync())?.FromAddress;

    /// <summary>Sends a PDF that isn't an invoice, such as a statement or a purchase order. Returns the addresses it went to.</summary>
    public async Task<string> SendFileAsync(EmailInput i, string name, byte[] pdf)
    {
        var m = await RequireAsync(); var to = Recipients(i.To);
        var message = Build(m.FromAddress, (await ctx.CompanyAsync()).Name, to, Ledger.Trim(i.Subject, 200) ?? throw new UserError("Enter a subject."), Ledger.Trim(i.Message, 5000) ?? "", (name, pdf));
        if (m.CopyToSelf) message.Bcc.Add(MailboxAddress.Parse(m.FromAddress));
        await SendAsync(m, message); return string.Join(", ", to.Select(a => a.Address));
    }

    private static MailboxAddress Address(string? text, string missing)
    {
        text = text?.Trim(); if (string.IsNullOrEmpty(text)) throw new UserError(missing);
        return text.Length <= 200 && MailboxAddress.TryParse(text, out var a) && a.Address.IndexOf('@') is var at && at > 0 && a.Address.IndexOf('.', at) > at + 1 && !a.Address.EndsWith('.') ? a : throw new UserError($"{text} isn't an email address.");
    }

    private static MimeMessage Build(string? from, string company, IEnumerable<MailboxAddress> to, string subject, string text, (string Name, byte[] Data)? attach)
    {
        var message = new MimeMessage(); if (from is not null) message.From.Add(new MailboxAddress(company, from)); else message.Headers.Remove(HeaderId.From); message.To.AddRange(to); message.Subject = subject;
        // Otherwise the mail library names this computer in the message's id.
        message.MessageId = MimeKit.Utils.MimeUtils.GenerateMessageId(from is null ? "brightpas.invalid" : from[(from.LastIndexOf('@') + 1)..]);
        var body = new BodyBuilder { TextBody = text }; if (attach is { } a) body.Attachments.Add(a.Name, a.Data, new ContentType("application", "pdf"));
        message.Body = body.ToMessageBody(); return message;
    }

    private async Task<MailSettings> RequireAsync() => await Db.Mail.AsNoTracking().FirstOrDefaultAsync() ?? throw new UserError("Email isn't set up yet. The owner can do that in Settings.");

    private async Task SendAsync(MailSettings m, MimeMessage message)
    {
        string? password = null;
        if (m.UserName is not null)
            try { password = Protector.Unprotect(m.Password ?? ""); }
            catch (CryptographicException) { throw new UserError("The saved email password can't be read on this computer. Enter it again in Settings."); }
        using var client = new SmtpClient { Timeout = 30_000 }; using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            await client.ConnectAsync(m.Host, m.Port, m.Security switch { MailSecurity.Tls => SecureSocketOptions.SslOnConnect, MailSecurity.StartTls => SecureSocketOptions.StartTls, _ => SecureSocketOptions.None }, stop.Token);
            if (password is not null) await client.AuthenticateAsync(m.UserName!, password, stop.Token);
            await client.SendAsync(message, stop.Token);
        }
        catch (AuthenticationException) { throw new UserError("The mail server didn't accept the user name or password. Many providers need an app password here instead of your usual one."); }
        catch (SslHandshakeException) { throw new UserError("A secure connection to the mail server couldn't be made. Check the server name, port and security."); }
        catch (NotSupportedException) { throw new UserError("The mail server doesn't offer that kind of security or sign-in. Check the port and security in Settings."); }
        catch (SmtpCommandException e) { throw new UserError(e.ErrorCode == SmtpErrorCode.RecipientNotAccepted ? $"The mail server refused the address {e.Mailbox?.Address}." : $"The mail server refused the email: {e.Message}"); }
        catch (Exception e) when (e is SocketException or IOException or ServiceNotConnectedException or ProtocolException or OperationCanceledException or TimeoutException) { throw new UserError("The mail server couldn't be reached, or the connection dropped. Check the settings and your internet connection."); }
        // It has gone by this point, so trouble saying goodbye must not look like a failure.
        try { await client.DisconnectAsync(true, stop.Token); } catch (Exception e) when (e is SocketException or IOException or ProtocolException or OperationCanceledException or ServiceNotConnectedException) { }
    }
}
