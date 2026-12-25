using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;

// BrightPAS load test. Signs in a few staff accounts, then N simulated users repeat a mix of everyday screens (My day, patient search,
// the patient journey, theatre lists) for the given time, and reports requests per second, median/95th/99th percentile times and errors.
// Read-only: it changes nothing. Use on a test copy, never on a live system during clinics.
//   BrightPAS-LoadTest --url https://pas-test --users 100 --minutes 5 [--accounts admin,nurse,reception] [--password ...] [--totp-key ...]
//                      [--insecure] [--max-p95-ms 800] [--out report.md]
var o = Options.Parse(args);
if (o is null)
{
    Console.WriteLine("Usage: BrightPAS-LoadTest --url <address> [--users 50] [--minutes 2] [--accounts admin,nurse,reception] [--password <pw>] [--totp-key <key>] [--insecure (test servers with a self-signed certificate only)] [--max-p95-ms 800] [--out report.md]");
    return 2;
}

var handler = new SocketsHttpHandler { MaxConnectionsPerServer = Math.Max(16, o.Users), PooledConnectionLifetime = TimeSpan.FromMinutes(5) };
#pragma warning disable CA5359 // --insecure is for test servers with a self-signed certificate only (stated in the usage text)
if (o.Insecure) handler.SslOptions.RemoteCertificateValidationCallback = (_, _, _, _) => true;
#pragma warning restore CA5359

// One signed-in session per account; simulated users share them round-robin (like several workstations per role).
var sessions = new List<HttpClient>();
foreach (var account in o.Accounts)
{
    var cookies = new CookieContainer();
    var h = new SocketsHttpHandler { CookieContainer = cookies, MaxConnectionsPerServer = Math.Max(16, o.Users), SslOptions = handler.SslOptions };
    var c = new HttpClient(h) { BaseAddress = new Uri(o.Url), Timeout = TimeSpan.FromSeconds(60) };
    c.DefaultRequestHeaders.Add("X-BrightPAS-Request", "1");
    var login = await c.PostAsJsonAsync("/api/auth/login", new { userName = account, password = o.Password });
    if (!login.IsSuccessStatusCode) { Console.Error.WriteLine($"{account}: sign-in refused ({(int)login.StatusCode})."); return 1; }
    var step = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
    var mfa = await c.PostAsJsonAsync("/api/auth/mfa", new { code = Totp.Code(o.TotpKey, step) });
    if (!mfa.IsSuccessStatusCode)
    {
        while (DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30 == step) await Task.Delay(500); // each code works once per account
        mfa = await c.PostAsJsonAsync("/api/auth/mfa", new { code = Totp.Code(o.TotpKey, step + 1) });
    }
    if (!mfa.IsSuccessStatusCode) { Console.Error.WriteLine($"{account}: code refused ({(int)mfa.StatusCode})."); return 1; }
    sessions.Add(c);
    Console.WriteLine($"Signed in {account}");
}

string[] names = ["smith", "brown", "wilson", "taylor", "jones", "lee", "walker", "white", "martin", "clark"];
var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
var screens = new (string Name, Func<int, string> Url)[]
{
    ("Who am I", _ => "/api/me"),
    ("My day", _ => "/api/journey/today"),
    ("Patient search", i => "/api/patients?q=" + names[i % names.Length]),
    ("Day list", _ => "/api/journey/day?date=" + today),
    ("Screen words", _ => "/api/regional"),
};

var times = new Dictionary<string, List<double>>();
var errors = new Dictionary<string, int>();
foreach (var s in screens) { times[s.Name] = []; errors[s.Name] = 0; }
var gate = new object();
var stop = DateTime.UtcNow.AddMinutes(o.Minutes);
var started = Stopwatch.StartNew();
Console.WriteLine($"Running {o.Users} simulated users for {o.Minutes} minute(s)…");

await Task.WhenAll(Enumerable.Range(0, o.Users).Select(u => Task.Run(async () =>
{
    var c = sessions[u % sessions.Count];
    var rnd = new Random(u);
    var i = u;
    while (DateTime.UtcNow < stop)
    {
        var s = screens[rnd.Next(screens.Length)];
        var sw = Stopwatch.StartNew();
        var ok = false;
        try { using var r = await c.GetAsync(s.Url(i++)); ok = r.IsSuccessStatusCode; await r.Content.ReadAsByteArrayAsync(); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { ok = false; }
        sw.Stop();
        lock (gate) { if (ok) times[s.Name].Add(sw.Elapsed.TotalMilliseconds); else errors[s.Name]++; }
        await Task.Delay(rnd.Next(200, 1200)); // thinking time between clicks
    }
})));
var seconds = started.Elapsed.TotalSeconds;

static double Pct(List<double> v, double p) { if (v.Count == 0) return 0; var s = v.Order().ToList(); return s[Math.Min(s.Count - 1, (int)Math.Ceiling(p * s.Count) - 1)]; }
var all = times.Values.SelectMany(x => x).ToList();
var totalErrors = errors.Values.Sum();
var sb = new StringBuilder();
sb.AppendLine(CultureInfo.InvariantCulture, $"# BrightPAS load test – {o.Users} users, {o.Minutes} min, {o.Url}");
sb.AppendLine(CultureInfo.InvariantCulture, $"Requests: {all.Count + totalErrors} ({(all.Count + totalErrors) / seconds:F1}/s), errors: {totalErrors}");
sb.AppendLine();
sb.AppendLine("| Screen | Requests | Errors | Median ms | 95% ms | 99% ms |");
sb.AppendLine("|---|---|---|---|---|---|");
foreach (var s in screens)
    sb.AppendLine(CultureInfo.InvariantCulture, $"| {s.Name} | {times[s.Name].Count} | {errors[s.Name]} | {Pct(times[s.Name], 0.5):F0} | {Pct(times[s.Name], 0.95):F0} | {Pct(times[s.Name], 0.99):F0} |");
sb.AppendLine(CultureInfo.InvariantCulture, $"| **All** | {all.Count} | {totalErrors} | {Pct(all, 0.5):F0} | {Pct(all, 0.95):F0} | {Pct(all, 0.99):F0} |");
var p95 = Pct(all, 0.95);
var pass = totalErrors <= (all.Count + totalErrors) / 1000 && p95 <= o.MaxP95Ms;
sb.AppendLine();
sb.AppendLine(pass ? $"PASS: 95% of requests within {o.MaxP95Ms} ms and errors under 0.1%." : $"FAIL: target is 95% within {o.MaxP95Ms} ms and errors under 0.1%.");
Console.WriteLine(sb);
if (o.Out is not null) await File.WriteAllTextAsync(o.Out, sb.ToString());
return pass ? 0 : 1;

/// <summary>Returned by MfaService.Clean.</summary>
internal sealed record Options(string Url, int Users, double Minutes, string[] Accounts, string Password, string TotpKey, bool Insecure, double MaxP95Ms, string? Out)
{
    public static Options? Parse(string[] a)
    {
        string? Get(string n) { var i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        var url = Get("--url");
        if (url is null || !Uri.TryCreate(url, UriKind.Absolute, out _)) return null;
        return new(url.TrimEnd('/'),
            int.TryParse(Get("--users"), CultureInfo.InvariantCulture, out var u) && u is > 0 and <= 5000 ? u : 50,
            double.TryParse(Get("--minutes"), CultureInfo.InvariantCulture, out var m) && m is > 0 and <= 240 ? m : 2,
            (Get("--accounts") ?? "admin,nurse,reception").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            Get("--password") ?? "Demo-Passphrase-2026", Get("--totp-key") ?? "BRIGHTPASDEMOKEY", a.Contains("--insecure"),
            double.TryParse(Get("--max-p95-ms"), CultureInfo.InvariantCulture, out var p) && p > 0 ? p : 800, Get("--out"));
    }
}

/// <summary>Makes the two-step sign-in codes for the demonstration accounts.</summary>
internal static class Totp
{
    public static string Code(string base32, long step)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = new StringBuilder();
        foreach (var ch in base32.Replace("=", "", StringComparison.Ordinal).Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant())
            bits.Append(Convert.ToString(alphabet.IndexOf(ch, StringComparison.Ordinal), 2).PadLeft(5, '0'));
        var key = new byte[bits.Length / 8];
        for (var i = 0; i < key.Length; i++) key[i] = Convert.ToByte(bits.ToString(i * 8, 8), 2);
        var msg = BitConverter.GetBytes(step);
        if (BitConverter.IsLittleEndian) Array.Reverse(msg);
#pragma warning disable CA5350 // TOTP (RFC 6238) is defined over HMAC-SHA1
        var h = HMACSHA1.HashData(key, msg);
#pragma warning restore CA5350
        var off = h[^1] & 15;
        var v = ((h[off] & 0x7f) << 24) | (h[off + 1] << 16) | (h[off + 2] << 8) | h[off + 3];
        return (v % 1_000_000).ToString("000000", CultureInfo.InvariantCulture);
    }
}
