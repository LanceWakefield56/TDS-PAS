using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace BrightPas.Accounting.Tests;

public class MailTests
{
    private static readonly DateOnly D = new(2026, 5, 10);

    /// <summary>Just enough of a mail server to take one message.</summary>
    private sealed class FakeServer : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0); public List<string> Recipients { get; } = []; public string Data { get; private set; } = ""; public string? Refuse { get; init; }
        public int Port { get; }
        public FakeServer() { _listener.Start(); Port = ((IPEndPoint)_listener.LocalEndpoint).Port; _ = RunAsync(); }
        private async Task RunAsync()
        {
            using var c = await _listener.AcceptTcpClientAsync(); using var s = c.GetStream(); using var r = new StreamReader(s, Encoding.UTF8); using var w = new StreamWriter(s, new UTF8Encoding(false)) { NewLine = "\r\n", AutoFlush = true };
            await w.WriteLineAsync("220 test");
            while (await r.ReadLineAsync() is { } line)
            {
                if (line.StartsWith("EHLO", StringComparison.Ordinal)) await w.WriteLineAsync("250 test");
                else if (line.StartsWith("RCPT", StringComparison.Ordinal)) { if (Refuse is not null && line.Contains(Refuse)) { await w.WriteLineAsync("550 no such user"); continue; } Recipients.Add(line); await w.WriteLineAsync("250 ok"); }
                else if (line == "DATA") { await w.WriteLineAsync("354 go"); var b = new StringBuilder(); while (await r.ReadLineAsync() is { } l && l != ".") b.Append(l.StartsWith("..", StringComparison.Ordinal) ? l[1..] : l).Append("\r\n"); Data = b.ToString(); await w.WriteLineAsync("250 ok"); }
                else if (line == "QUIT") { await w.WriteLineAsync("221 bye"); return; }
                else await w.WriteLineAsync("250 ok");
            }
        }
        public void Dispose() => _listener.Dispose();
    }

    private static MailInput Plain(int port, bool copy = false) => new("127.0.0.1", port, MailSecurity.None, null, null, "books@test.example", copy);

    [Fact]
    public async Task An_invoice_goes_out_with_its_pdf_and_is_marked_as_sent()
    {
        await using var t = await TestBooks.NewAsync(); using var server = new FakeServer(); await t.Mail.SaveAsync(Plain(server.Port, true)); var id = await t.Doc(DocType.Invoice, 100m, D, number: "INV-9");
        var draft = await t.Mail.DraftAsync(id); Assert.True(draft.Ready); Assert.Contains("NZD 115.00 is due on 30 May 2026", draft.Message); Assert.Equal("Invoice INV-9 from Test Ltd", draft.Subject);
        await t.Mail.SendAsync(id, new("pay@acme.example; boss@acme.example", "Kia ora\r\nBcc: evil@bad.example", draft.Message)); Assert.Equal(3, server.Recipients.Count); Assert.DoesNotContain(server.Recipients, r => r.Contains("evil"));
        var m = await MimeMessage.LoadAsync(new MemoryStream(Encoding.UTF8.GetBytes(server.Data))); Assert.Empty(m.Bcc); var pdf = Assert.IsType<MimePart>(Assert.Single(m.Attachments)); Assert.Equal("Invoice INV-9.pdf", pdf.FileName); using var ms = new MemoryStream(); await pdf.Content!.DecodeToAsync(ms); Assert.Equal("%PDF"u8.ToArray(), ms.ToArray()[..4]);
        var d = await t.Db.Documents.AsNoTracking().Include(x => x.Contact).SingleAsync(); Assert.NotNull(d.EmailedUtc); Assert.Equal("pay@acme.example, boss@acme.example", d.EmailedTo);
    }

    [Fact]
    public async Task Nothing_is_marked_as_sent_when_it_was_not()
    {
        await using var t = await TestBooks.NewAsync(); var id = await t.Doc(DocType.Invoice, 100m, D); var mail = new EmailInput("nobody@acme.example", "Hi", "x"); await Assert.ThrowsAsync<UserError>(() => t.Mail.SendAsync(id, mail));
        using (var server = new FakeServer { Refuse = "nobody" }) { await t.Mail.SaveAsync(Plain(server.Port)); Assert.Contains("nobody@acme.example", (await Assert.ThrowsAsync<UserError>(() => t.Mail.SendAsync(id, mail))).Message); }
        await Assert.ThrowsAsync<UserError>(() => t.Mail.SendAsync(id, mail)); // The server has gone.
        foreach (var bad in new[] { null, "", "acme", "a@b", "a@b.example, nope" }) await Assert.ThrowsAsync<UserError>(() => t.Mail.SendAsync(id, mail with { To = bad }));
        Assert.Null((await t.Db.Documents.AsNoTracking().SingleAsync()).EmailedUtc);
        var bill = await t.Doc(DocType.Bill, 1m, D, "453", "B1"); await Assert.ThrowsAsync<UserError>(() => t.Mail.PdfAsync(bill));
    }

    [Fact]
    public async Task The_password_is_stored_encrypted_never_shown_and_not_sent_to_a_different_server()
    {
        await using var t = await TestBooks.NewAsync(); var i = new MailInput("smtp.test.example", 587, MailSecurity.StartTls, "me", "hunter2-secret", "books@test.example", false); await Assert.ThrowsAsync<UserError>(() => t.Mail.SaveAsync(i with { Security = MailSecurity.None })); await t.Mail.SaveAsync(i);
        Assert.DoesNotContain("hunter2", (await t.Db.Mail.AsNoTracking().SingleAsync()).Password!); Assert.True((await t.Mail.SettingsAsync())!.HasPassword);
        await t.Mail.SaveAsync(i with { Password = null, CopyToSelf = true }); await Assert.ThrowsAsync<UserError>(() => t.Mail.SaveAsync(i with { Password = null, Host = "smtp.evil.example" })); Assert.Equal("smtp.test.example", (await t.Db.Mail.AsNoTracking().SingleAsync()).Host);
    }

    [Fact]
    public async Task An_email_file_opens_as_a_draft_and_long_or_accented_documents_print()
    {
        await using var t = await TestBooks.NewAsync(); var lines = Enumerable.Range(1, 90).Select(n => new DocumentLineInput($"Whāriki {n} for Tāmaki Makaurau", 1.5m, 10.125m, t.Acc["200"], TaxCode.Gst)).ToList();
        var id = await t.Docs.SaveAsync(null, new(DocType.Invoice, null, null, "Ngāti Test", D, D, "PO 7", "Thanks\nagain", true, lines, true, null, null)); var (name, data) = await t.Mail.FileAsync(id, new("a@b.example", "Hi", "Kia ora"));
        Assert.EndsWith(".eml", name); var m = await MimeMessage.LoadAsync(new MemoryStream(data)); Assert.Equal("1", m.Headers["X-Unsent"]); Assert.Single(m.Attachments);
        if (Environment.GetEnvironmentVariable("BPA_TEST_PDF") is { Length: > 0 } folder) await File.WriteAllBytesAsync(Path.Combine(folder, "long.pdf"), (await t.Mail.PdfAsync(id)).Data);
    }
}
