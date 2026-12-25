using System.Net;
using System.Text.RegularExpressions;
using BrightPAS.Core.Audit;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Dicom;

/// <summary>Request body for PUT /api/dicom/settings.</summary>
public sealed record DcmSettingsInput(bool Enabled, string? AeTitle, int Port, bool Tls, string? Certificate, bool DicomWeb, string? WorklistModalities);
/// <summary>Request body for POST /api/dicom/nodes.</summary>
public sealed record NodeInput(Guid? Id, string? Name, string? AeTitle, string? Host, int Port, bool UseTls, bool MaySend, bool MayQuery, bool MayRetrieve, bool IsActive);
/// <summary>Input to DicomNodeService.MppsCreateAsync.</summary>
public sealed record MppsInput(string SopInstanceUid, string Station, string? AccessionNumber, string? StudyInstanceUid, string? Modality, string? PatientId, string? Description);

/// <summary>Node settings, the registered nodes, the activity log and performed procedure steps (0.67.0, ADR 0084).</summary>
public sealed partial class DicomNodeService(DcmDbContext db, AuditWriter audit, TimeProvider clock)
{
    public const int KeepActivityDays = 90;

    [GeneratedRegex("^[A-Z0-9 _.\\-]{1,16}$", RegexOptions.CultureInvariant)]
    private static partial Regex AeRx();

    /// <summary>Upper case, trimmed; null when it is not a valid application entity title.</summary>
    public static string? Ae(string? ae)
    {
        var a = (ae ?? "").Trim().ToUpperInvariant();
        return AeRx().IsMatch(a) ? a : null;
    }

    public async Task<DcmSettings> SettingsAsync(CancellationToken ct = default) =>
        await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct) ?? (await AddSettingsAsync(ct));

    private async Task<DcmSettings> AddSettingsAsync(CancellationToken ct)
    {
        var s = new DcmSettings { Id = 1 };
        db.Settings.Add(s);
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(DcmSettingsInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var ae = Ae(r.AeTitle);
        if (ae is null) errors.Add("BrightPAS's AE title must be 1 to 16 letters, digits, spaces, _ . or -.");
        if (r.Port is < 1 or > 65535) errors.Add("The port must be 1 to 65535 (11113 by default; 104 or 11112 are common; 2762 for TLS).");
        if (r.Tls && string.IsNullOrWhiteSpace(r.Certificate)) errors.Add("Give the certificate (thumbprint or subject in the Windows certificate store) for TLS.");
        if ((r.Certificate ?? "").Length > 200) errors.Add("Keep the certificate name to 200 characters.");
        var mods = string.Join(',', (r.WorklistModalities ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(m => m.ToUpperInvariant()).Distinct());
        if (mods.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(m => m.Length > 4 || !m.All(char.IsAsciiLetterOrDigit))) errors.Add("Worklist modalities are codes like CR, DX, CT, US, separated by commas.");
        if (errors.Count > 0) return errors;
        var s = await SettingsAsync(ct);
        (s.Enabled, s.AeTitle, s.Port, s.Tls, s.Certificate, s.DicomWeb, s.WorklistModalities) =
            (r.Enabled, ae!, r.Port, r.Tls, string.IsNullOrWhiteSpace(r.Certificate) ? null : r.Certificate.Trim(), r.DicomWeb, mods.Length == 0 ? null : mods);
        (s.UpdatedAt, s.UpdatedBy) = (clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "DcmSettings", "1", reason: $"node {(r.Enabled ? "on" : "off")} {ae}:{r.Port}{(r.Tls ? " TLS" : "")}; DICOMweb {(r.DicomWeb ? "on" : "off")}", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ nodes
    public async Task<IReadOnlyList<DcmNode>> NodesAsync(CancellationToken ct = default) =>
        await db.Nodes.AsNoTracking().OrderBy(n => n.Name).ToListAsync(ct);

    public Task<DcmNode?> NodeAsync(Guid id, CancellationToken ct = default) => db.Nodes.AsNoTracking().SingleOrDefaultAsync(n => n.Id == id, ct);

    public Task<DcmNode?> NodeByAeAsync(string ae, CancellationToken ct = default)
    {
        var a = (ae ?? "").Trim().ToUpperInvariant();
        return db.Nodes.AsNoTracking().SingleOrDefaultAsync(n => n.AeTitle == a && n.IsActive, ct);
    }

    public async Task<(DcmNode? Node, IReadOnlyList<string> Errors)> SaveNodeAsync(NodeInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var name = (r.Name ?? "").Trim();
        var ae = Ae(r.AeTitle);
        var host = (r.Host ?? "").Trim();
        if (name.Length is 0 or > 100) errors.Add("Give the node a name (up to 100 characters).");
        if (ae is null) errors.Add("The AE title must be 1 to 16 letters, digits, spaces, _ . or -.");
        if (host.Length is 0 or > 255 || (!IPAddress.TryParse(host, out _) && Uri.CheckHostName(host) != UriHostNameType.Dns)) errors.Add("Give the node's IP address or host name.");
        if (r.Port is < 1 or > 65535) errors.Add("The port must be 1 to 65535.");
        var settings = await SettingsAsync(ct);
        if (ae is not null && string.Equals(ae, settings.AeTitle, StringComparison.Ordinal)) errors.Add("That is BrightPAS's own AE title.");
        if (ae is not null && await db.Nodes.AnyAsync(n => n.AeTitle == ae && n.Id != (r.Id ?? Guid.Empty), ct)) errors.Add("Another node already has that AE title.");
        DcmNode? n = null;
        if (r.Id is { } id && (n = await db.Nodes.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("That node was not found.");
        if (errors.Count > 0) return (null, errors);
        if (n is null) db.Nodes.Add(n = new DcmNode { Name = name, AeTitle = ae!, Host = host, UpdatedBy = user });
        (n.Name, n.AeTitle, n.Host, n.Port, n.UseTls, n.MaySend, n.MayQuery, n.MayRetrieve, n.IsActive) = (name, ae!, host, r.Port, r.UseTls, r.MaySend, r.MayQuery, r.MayRetrieve, r.IsActive);
        (n.UpdatedAt, n.UpdatedBy) = (clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "DcmNode", n.Id.ToString(), reason: $"{ae} {host}:{r.Port}{(r.UseTls ? " TLS" : "")} send {r.MaySend} query {r.MayQuery} retrieve {r.MayRetrieve} active {r.IsActive}", ct: ct);
        return (n, []);
    }

    public async Task EchoResultAsync(Guid id, bool ok, string message, CancellationToken ct = default)
    {
        var n = await db.Nodes.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return;
        (n.LastEchoAt, n.LastEchoOk, n.LastEchoMessage) = (clock.GetUtcNow(), ok, message.Length > 300 ? message[..300] : message);
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ activity
    public async Task LogAsync(DcmDirection dir, string operation, string party, bool ok, int count = 0, string? detail = null, CancellationToken ct = default)
    {
        db.Activity.Add(new DcmActivity
        {
            At = clock.GetUtcNow(),
            Direction = dir,
            Operation = operation.Length > 20 ? operation[..20] : operation,
            Party = party.Length > 100 ? party[..100] : party,
            Ok = ok,
            Count = count,
            Detail = detail is null ? null : detail[..Math.Min(500, detail.Length)],
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<DcmActivity>> ActivityAsync(int days = 7, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-Math.Clamp(days, 1, KeepActivityDays));
        return await db.Activity.AsNoTracking().Where(a => a.At >= since).OrderByDescending(a => a.At).ThenByDescending(a => a.Id).Take(500).ToListAsync(ct);
    }

    public Task<int> PruneAsync(CancellationToken ct = default)
    {
        var before = clock.GetUtcNow().AddDays(-KeepActivityDays);
        return db.Activity.Where(a => a.At < before).ExecuteDeleteAsync(ct);
    }

    // ------------------------------------------------------------------ MPPS
    public async Task<(bool Ok, string? Error)> MppsCreateAsync(MppsInput r, Guid? requestId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(r.SopInstanceUid) || r.SopInstanceUid.Length > 64) return (false, "missing or invalid SOP instance UID");
        if (await db.Mpps.AnyAsync(m => m.SopInstanceUid == r.SopInstanceUid, ct)) return (false, "this performed step already exists");
        static string? Cut(string? s, int n) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(n, s.Trim().Length)];
        db.Mpps.Add(new DcmMpps
        {
            SopInstanceUid = r.SopInstanceUid,
            Station = Cut(r.Station, 16) ?? "?",
            AccessionNumber = Cut(r.AccessionNumber, 16),
            StudyInstanceUid = Cut(r.StudyInstanceUid, 64),
            Modality = Cut(r.Modality, 16),
            PatientId = Cut(r.PatientId, 64),
            Description = Cut(r.Description, 200),
            StartedAt = clock.GetUtcNow(),
            RequestId = requestId,
        });
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    /// <summary>N-SET: COMPLETED or DISCONTINUED ends the step (it cannot be changed after that, as the standard says).</summary>
    public async Task<(bool Ok, string? Error, DcmMpps? Step)> MppsSetAsync(string uid, string status, int images, string? reason, CancellationToken ct = default)
    {
        var m = await db.Mpps.SingleOrDefaultAsync(x => x.SopInstanceUid == uid, ct);
        if (m is null) return (false, "no such performed step", null);
        if (m.Status != MppsStatus.InProgress) return (false, "this performed step has already ended", m);
        if (status is "COMPLETED" or "DISCONTINUED")
        {
            m.Status = status == "COMPLETED" ? MppsStatus.Completed : MppsStatus.Discontinued;
            m.EndedAt = clock.GetUtcNow();
        }
        if (images > 0) m.Images = images;
        if (!string.IsNullOrWhiteSpace(reason)) m.Reason = reason.Trim()[..Math.Min(200, reason.Trim().Length)];
        await db.SaveChangesAsync(ct);
        return (true, null, m);
    }

    public async Task<IReadOnlyList<DcmMpps>> MppsListAsync(int days = 7, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-Math.Clamp(days, 1, 365));
        return await db.Mpps.AsNoTracking().Where(m => m.StartedAt >= since).OrderByDescending(m => m.StartedAt).Take(500).ToListAsync(ct);
    }
}
