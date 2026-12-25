using System.Globalization;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Security;

/// <summary>Where the audit trail is copied for the organisation's security monitoring (SIEM).</summary>
public sealed record AuditForwardSettings(string Mode, string? Folder, string? Host, int Port, bool Tls, long LastSequence, DateTimeOffset? LastSentAt, string? LastError);
/// <summary>Request body for PUT /api/admin/audit-forwarding/.</summary>
public sealed record AuditForwardEdit(string Mode, string? Folder, string? Host, int Port, bool Tls);

/// <summary>
/// 0.48.0 (ADR 0065): copies every audit event, in order and exactly once, to the organisation's SIEM (Splunk, Sentinel, QRadar,
/// Elastic…) – as syslog (RFC 5424, TCP with octet counting, TLS by default) or as JSON-lines files in a folder the SIEM collects
/// (the import-from-file fallback every connection needs). Events carry the record's hash so the SIEM copy can be checked against the
/// hash chain. Names and clinical text are never sent: only who, what, which record id, when, where and the reason.
/// </summary>
public sealed class AuditForwarder(PasDbContext db, SettingsService settings, TimeProvider clock)
{
    public const string ModeKey = "audit.forward.mode", FolderKey = "audit.forward.folder", HostKey = "audit.forward.host", PortKey = "audit.forward.port",
        TlsKey = "audit.forward.tls", LastKey = "audit.forward.lastSequence", LastAtKey = "audit.forward.lastSentAt", ErrorKey = "audit.forward.lastError";
    public const int Batch = 500;

    public async Task<AuditForwardSettings> GetAsync(CancellationToken ct = default) => new(
        await settings.GetAsync(ModeKey, ct) ?? "off", await settings.GetAsync(FolderKey, ct), await settings.GetAsync(HostKey, ct),
        int.TryParse(await settings.GetAsync(PortKey, ct), NumberStyles.None, CultureInfo.InvariantCulture, out var p) ? p : 6514,
        await settings.GetAsync(TlsKey, ct) != "false",
        long.TryParse(await settings.GetAsync(LastKey, ct), NumberStyles.None, CultureInfo.InvariantCulture, out var l) ? l : 0,
        DateTimeOffset.TryParse(await settings.GetAsync(LastAtKey, ct), CultureInfo.InvariantCulture, DateTimeStyles.None, out var at) ? at : null,
        await settings.GetAsync(ErrorKey, ct) is { Length: > 0 } e ? e : null);

    public async Task<IReadOnlyList<string>> SaveAsync(AuditForwardEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (e.Mode is not ("off" or "file" or "syslog")) errors.Add("Choose off, a folder, or syslog.");
        if (e.Mode == "file" && (string.IsNullOrWhiteSpace(e.Folder) || !Path.IsPathFullyQualified(e.Folder.Trim()))) errors.Add("Enter the full folder path, e.g. D:\\SIEM\\BrightPAS or \\\\server\\share\\audit.");
        if (e.Mode == "syslog" && (string.IsNullOrWhiteSpace(e.Host) || Uri.CheckHostName(e.Host.Trim()) == UriHostNameType.Unknown)) errors.Add("Enter the syslog server's name or address.");
        if (e.Mode == "syslog" && e.Port is < 1 or > 65535) errors.Add("The port is 1–65535 (6514 for syslog over TLS, 514 or 601 without).");
        if (errors.Count > 0) return errors;
        var before = await GetAsync(ct);
        await settings.SetAsync(ModeKey, e.Mode, user, ct);
        await settings.SetAsync(FolderKey, e.Folder?.Trim() ?? "", user, ct);
        await settings.SetAsync(HostKey, e.Host?.Trim() ?? "", user, ct);
        await settings.SetAsync(PortKey, e.Port.ToString(CultureInfo.InvariantCulture), user, ct);
        await settings.SetAsync(TlsKey, e.Tls ? "true" : "false", user, ct);
        // Switching on for the first time starts from now (the history can be exported from Audit); later changes carry on where it was.
        if (before.Mode == "off" && e.Mode != "off" && before.LastSequence == 0)
            await settings.SetAsync(LastKey, ((await db.AuditEvents.MaxAsync(a => (long?)a.Sequence, ct)) ?? 0).ToString(CultureInfo.InvariantCulture), user, ct);
        return errors;
    }

    /// <summary>One JSON object per event – ids only, no names or clinical text.</summary>
    public static string Json(AuditEvent a) => JsonSerializer.Serialize(new
    {
        product = "BrightPAS",
        seq = a.Sequence,
        time = a.OccurredAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
        user = a.UserId,
        action = a.Action,
        entity = a.EntityType,
        entityId = a.EntityId,
        patientId = a.PatientId,
        reason = a.Reason,
        workstation = a.Workstation,
        hash = a.Hash,
    }, JsonSerializerOptions.Web);

    /// <summary>RFC 5424 message (facility 13 "log audit", severity notice/warning), the JSON as the message body.</summary>
    public static string Syslog(AuditEvent a, string hostName)
    {
        var sev = a.Action is "LoginFailed" or "BreakGlass" or "Export" or "Revoke" ? 4 : 5;
        static string Field(string? s, int max) => string.IsNullOrEmpty(s) ? "-" : new string(s.Where(c => c is > ' ' and < (char)127).Take(max).ToArray());
        return $"<{13 * 8 + sev}>1 {a.OccurredAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture)} {Field(hostName, 255)} BrightPAS - {Field(a.Action, 32)} - {Json(a)}";
    }

    /// <summary>Sends the next batch. Returns how many events were sent (0 when off or nothing new).</summary>
    public async Task<int> RunOnceAsync(CancellationToken ct = default)
    {
        var s = await GetAsync(ct);
        if (s.Mode == "off") return 0;
        var events = await db.AuditEvents.AsNoTracking().Where(a => a.Sequence > s.LastSequence).OrderBy(a => a.Sequence).Take(Batch).ToListAsync(ct);
        if (events.Count == 0) return 0;
        try
        {
            if (s.Mode == "file")
            {
                Directory.CreateDirectory(s.Folder!);
                foreach (var day in events.GroupBy(e => e.OccurredAt.UtcDateTime.ToString("yyyyMMdd", CultureInfo.InvariantCulture)))
                    await File.AppendAllLinesAsync(Path.Combine(s.Folder!, $"brightpas-audit-{day.Key}.jsonl"), day.Select(Json), new UTF8Encoding(false), ct);
            }
            else
            {
                using var tcp = new TcpClient();
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(20));
                await tcp.ConnectAsync(s.Host!, s.Port, timeout.Token);
                Stream stream = tcp.GetStream();
                if (s.Tls)
                {
                    var ssl = new SslStream(stream, false);
                    await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = s.Host }, timeout.Token);
                    stream = ssl;
                }
                await using (stream)
                {
                    var host = Environment.MachineName;
                    foreach (var e in events)
                    {
                        var msg = Encoding.UTF8.GetBytes(Syslog(e, host));
                        await stream.WriteAsync(Encoding.ASCII.GetBytes(msg.Length.ToString(CultureInfo.InvariantCulture) + " "), timeout.Token); // RFC 6587 octet counting
                        await stream.WriteAsync(msg, timeout.Token);
                    }
                    await stream.FlushAsync(timeout.Token);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or SocketException or UnauthorizedAccessException or System.Security.Authentication.AuthenticationException or OperationCanceledException)
        {
            if (ct.IsCancellationRequested) throw;
            await settings.SetAsync(ErrorKey, $"{clock.GetUtcNow().ToNz():d MMM HH:mm}: {ex.Message}", "system", ct);
            return 0;
        }
        await settings.SetAsync(LastKey, events[^1].Sequence.ToString(CultureInfo.InvariantCulture), "system", ct);
        await settings.SetAsync(LastAtKey, clock.GetUtcNow().ToString("O", CultureInfo.InvariantCulture), "system", ct);
        await settings.SetAsync(ErrorKey, "", "system", ct);
        return events.Count;
    }
}

/// <summary>Runs the forwarder every 30 seconds (and straight away again while there is a backlog).</summary>
public sealed class AuditForwardWorker(IServiceScopeFactory scopes, ILogger<AuditForwardWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var sent = 0;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                sent = await scope.ServiceProvider.GetRequiredService<AuditForwarder>().RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "Audit forwarding failed"); }
            if (sent == AuditForwarder.Batch) continue;
            try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); } catch (OperationCanceledException) { return; }
        }
    }
}

/// <summary>Settings for copying the audit trail to another system.</summary>
public static class AuditForwardEndpoints
{
    public static void MapAuditForwarding(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/admin/audit-forwarding").RequireAuthorization(Permissions.UsersManage);
        g.MapGet("/", async (AuditForwarder f) => Results.Ok(await f.GetAsync()));
        g.MapPut("/", async (AuditForwardEdit e, ClaimsPrincipal u, AuditForwarder f) =>
        {
            var errors = await f.SaveAsync(e, u.Identity!.Name!);
            return errors.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors });
        });
        g.MapPost("/send-now", async (AuditForwarder f) => Results.Ok(new { sent = await f.RunOnceAsync() }));
    }
}
