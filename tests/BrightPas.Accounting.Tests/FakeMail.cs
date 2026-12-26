using System.Net;
using System.Net.Sockets;
using System.Text;
using MimeKit;

namespace BrightPas.Accounting.Tests;

/// <summary>Just enough of a mail server to take messages one after another.</summary>
public sealed class FakeMail : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0); public List<string> Recipients { get; } = []; public string Data { get; private set; } = ""; public string? Refuse { get; init; }
    public int Port { get; }
    /// <summary>Every message taken so far, read back as a mail program would.</summary>
    public List<MimeMessage> Messages { get; } = [];
    public FakeMail() { _listener.Start(); Port = ((IPEndPoint)_listener.LocalEndpoint).Port; _ = RunAsync(); }
    private async Task RunAsync()
    {
        try { while (true) await TakeAsync(); }
        catch (Exception e) when (e is SocketException or ObjectDisposedException or InvalidOperationException) { } // The test has finished.
    }
    private async Task TakeAsync()
    {
        using var c = await _listener.AcceptTcpClientAsync(); using var s = c.GetStream(); using var r = new StreamReader(s, Encoding.UTF8); using var w = new StreamWriter(s, new UTF8Encoding(false)) { NewLine = "\r\n", AutoFlush = true };
        await w.WriteLineAsync("220 test");
        while (await r.ReadLineAsync() is { } line)
        {
            if (line.StartsWith("EHLO", StringComparison.Ordinal)) await w.WriteLineAsync("250 test");
            else if (line.StartsWith("RCPT", StringComparison.Ordinal)) { if (Refuse is not null && line.Contains(Refuse)) { await w.WriteLineAsync("550 no such user"); continue; } Recipients.Add(line); await w.WriteLineAsync("250 ok"); }
            else if (line == "DATA") { await w.WriteLineAsync("354 go"); var b = new StringBuilder(); while (await r.ReadLineAsync() is { } l && l != ".") b.Append(l.StartsWith("..", StringComparison.Ordinal) ? l[1..] : l).Append("\r\n"); Data = b.ToString(); Messages.Add(await MimeMessage.LoadAsync(new MemoryStream(Encoding.UTF8.GetBytes(Data)))); await w.WriteLineAsync("250 ok"); }
            else if (line == "QUIT") { await w.WriteLineAsync("221 bye"); return; }
            else await w.WriteLineAsync("250 ok");
        }
    }
    public void Dispose() => _listener.Dispose();
}
