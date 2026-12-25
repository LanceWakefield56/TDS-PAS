using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Records;

/// <summary>Request body for POST /api/records/downtime.</summary>
public sealed record DeclareInput(DowntimeKind Kind, string Reason, bool ReadOnly);
/// <summary>Request body for POST /api/records/downtime/{id:guid}/recovery.</summary>
public sealed record RecoveryInput(Guid? PatientId, string What);
/// <summary>Request body for PUT /api/records/settings.</summary>
public sealed record PackSettingsInput(int PackMinutes, string? PackFolder, int PackKeep, string? Password, string? ScanFolder);
/// <summary>Returned by DowntimeService.RecoveryAsync.</summary>
public sealed record RecoveryRow(Guid Id, Guid DowntimeId, PatientBrief? Patient, string What, DateTimeOffset AddedAt, string AddedBy, DateTimeOffset? DoneAt, string? DoneBy);
/// <summary>Returned by DowntimeService.HistoryAsync.</summary>
public sealed record DowntimeRow(Guid Id, string Kind, string Reason, bool ReadOnly, DateTimeOffset StartedAt, string StartedBy, DateTimeOffset? EndedAt, string? EndedBy, string? Notes,
    int Minutes, int Recovery, int RecoveryOpen);

/// <summary>
/// Downtime (0.66.0, ADR 0083): declared outages with an optional read-only mode, the paper records to enter afterwards, and the settings
/// for the downtime packs (encrypted copies of the day's lists written to a folder that wards can open when BrightPAS is down).
/// </summary>
public sealed class DowntimeService(RecDbContext db, PatientsDbContext patients, IDocumentCipher cipher, AuditWriter audit, TimeProvider clock)
{
    public Task<RecSettings> SettingsAsync(CancellationToken ct = default) => Rec.SettingsAsync(db, ct);

    public async Task<IReadOnlyList<string>> SavePackSettingsAsync(PackSettingsInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (r.PackMinutes is < 0 or > 1440) errors.Add("Make a pack every 0 (off) to 1,440 minutes.");
        if (r.PackKeep is < 1 or > 500) errors.Add("Keep 1 to 500 packs.");
        var folder = string.IsNullOrWhiteSpace(r.PackFolder) ? null : r.PackFolder.Trim();
        if (r.PackMinutes > 0 && folder is null) errors.Add("Give the folder the packs are written to (e.g. a share each ward's downtime PC can read).");
        if ((folder ?? "").Length > 400 || (r.ScanFolder ?? "").Length > 400) errors.Add("Keep folder paths to 400 characters.");
        if (folder is not null && !Path.IsPathFullyQualified(folder)) errors.Add("Give the full path of the pack folder.");
        if (!string.IsNullOrWhiteSpace(r.ScanFolder) && !Path.IsPathFullyQualified(r.ScanFolder.Trim())) errors.Add("Give the full path of the scan folder.");
        var s = await SettingsAsync(ct);
        if (!string.IsNullOrEmpty(r.Password) && r.Password.Length < 12) errors.Add("The pack password must be at least 12 characters.");
        if (r.PackMinutes > 0 && s.PackPassword is null && string.IsNullOrEmpty(r.Password)) errors.Add("Set the password that opens the downtime packs.");
        if (errors.Count > 0) return errors;
        (s.PackMinutes, s.PackFolder, s.PackKeep, s.ScanFolder) = (r.PackMinutes, folder, r.PackKeep, string.IsNullOrWhiteSpace(r.ScanFolder) ? null : r.ScanFolder.Trim());
        if (!string.IsNullOrEmpty(r.Password)) s.PackPassword = cipher.Protect(System.Text.Encoding.UTF8.GetBytes(r.Password));
        (s.UpdatedAt, s.UpdatedBy) = (clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "RecSettings", "1", reason: $"packs every {r.PackMinutes} min to {folder}; scan folder {s.ScanFolder}{(string.IsNullOrEmpty(r.Password) ? "" : "; pack password changed")}", ct: ct);
        return [];
    }

    /// <summary>The downtime pack password (managers only; audited).</summary>
    public async Task<string?> PackPasswordAsync(string user, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        if (s.PackPassword is null) return null;
        await audit.WriteAsync(user, "View", "RecSettings", "1", reason: "downtime pack password shown", ct: ct);
        return System.Text.Encoding.UTF8.GetString(cipher.Unprotect(s.PackPassword));
    }

    public async Task PackResultAsync(string? file, string? error, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        (s.LastPackAt, s.LastPackFile, s.LastPackError) = (clock.GetUtcNow(), file ?? s.LastPackFile, error is null ? null : error[..Math.Min(500, error.Length)]);
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ downtime
    public async Task<RecDowntime?> CurrentAsync(CancellationToken ct = default) =>
        await db.Downtimes.AsNoTracking().Where(d => d.EndedAt == null).OrderByDescending(d => d.StartedAt).FirstOrDefaultAsync(ct);

    public async Task<(RecDowntime? Downtime, IReadOnlyList<string> Errors)> DeclareAsync(DeclareInput r, string user, CancellationToken ct = default)
    {
        var reason = (r.Reason ?? "").Trim();
        if (!Enum.IsDefined(r.Kind)) return (null, ["Choose planned or unplanned."]);
        if (reason.Length is 0 or > 300) return (null, ["Say why (e.g. upgrade 18:00–19:00, network outage)."]);
        if (await CurrentAsync(ct) is not null) return (null, ["A downtime is already running – end it first."]);
        var d = new RecDowntime { Kind = r.Kind, Reason = reason, ReadOnly = r.ReadOnly, StartedAt = clock.GetUtcNow(), StartedBy = user };
        db.Downtimes.Add(d);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "DowntimeStart", "RecDowntime", d.Id.ToString(), reason: $"{r.Kind}{(r.ReadOnly ? ", read-only" : "")}: {reason}", ct: ct);
        return (d, []);
    }

    public async Task<string?> EndAsync(Guid id, string? notes, string user, CancellationToken ct = default)
    {
        var d = await db.Downtimes.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (d is null) return "That downtime no longer exists.";
        if (d.EndedAt is not null) return "That downtime has already ended.";
        if ((notes ?? "").Length > 1000) return "Keep the notes to 1,000 characters.";
        (d.EndedAt, d.EndedBy, d.Notes) = (clock.GetUtcNow(), user, string.IsNullOrWhiteSpace(notes) ? null : notes.Trim());
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "DowntimeEnd", "RecDowntime", id.ToString(), reason: $"{(int)(d.EndedAt.Value - d.StartedAt).TotalMinutes} min", ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<DowntimeRow>> HistoryAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var list = await db.Downtimes.AsNoTracking().OrderByDescending(d => d.StartedAt).Take(50).ToListAsync(ct);
        var ids = list.Select(d => d.Id).ToList();
        var items = await db.RecoveryItems.AsNoTracking().Where(i => ids.Contains(i.DowntimeId)).Select(i => new { i.DowntimeId, Open = i.DoneAt == null }).ToListAsync(ct);
        return list.Select(d => new DowntimeRow(d.Id, d.Kind.ToString(), d.Reason, d.ReadOnly, d.StartedAt, d.StartedBy, d.EndedAt, d.EndedBy, d.Notes,
            (int)((d.EndedAt ?? now) - d.StartedAt).TotalMinutes, items.Count(i => i.DowntimeId == d.Id), items.Count(i => i.DowntimeId == d.Id && i.Open))).ToList();
    }

    // ------------------------------------------------------------------ back-entry after downtime
    public async Task<(RecRecoveryItem? Item, IReadOnlyList<string> Errors)> AddRecoveryAsync(Guid downtimeId, RecoveryInput r, string user, CancellationToken ct = default)
    {
        var what = (r.What ?? "").Trim();
        if (what.Length is 0 or > 300) return (null, ["Say what was done on paper (e.g. admission form, medicine chart, theatre record)."]);
        if (!await db.Downtimes.AnyAsync(d => d.Id == downtimeId, ct)) return (null, ["That downtime no longer exists."]);
        if (r.PatientId is { } pid && !await patients.Patients.AnyAsync(p => p.Id == pid, ct)) return (null, ["That patient no longer exists."]);
        var i = new RecRecoveryItem { DowntimeId = downtimeId, PatientId = r.PatientId, What = what, AddedAt = clock.GetUtcNow(), AddedBy = user };
        db.RecoveryItems.Add(i);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "RecRecoveryItem", i.Id.ToString(), r.PatientId?.ToString(), reason: what, ct: ct);
        return (i, []);
    }

    public async Task<string?> RecoveryDoneAsync(Guid id, string user, CancellationToken ct = default)
    {
        var i = await db.RecoveryItems.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (i is null) return "That item no longer exists.";
        if (i.DoneAt is not null) return "That has already been entered.";
        (i.DoneAt, i.DoneBy) = (clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "RecRecoveryItem", id.ToString(), i.PatientId?.ToString(), reason: "entered", ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<RecoveryRow>> RecoveryAsync(Guid? downtimeId, bool openOnly, CancellationToken ct = default)
    {
        var q = db.RecoveryItems.AsNoTracking();
        if (downtimeId is { } d) q = q.Where(i => i.DowntimeId == d);
        if (openOnly) q = q.Where(i => i.DoneAt == null);
        var list = await q.OrderBy(i => i.AddedAt).Take(500).ToListAsync(ct);
        var pats = await Rec.PatientsAsync(patients, list.Where(i => i.PatientId != null).Select(i => i.PatientId!.Value), ct);
        return list.Select(i => new RecoveryRow(i.Id, i.DowntimeId, i.PatientId is { } p ? pats.GetValueOrDefault(p) : null, i.What, i.AddedAt, i.AddedBy, i.DoneAt, i.DoneBy)).ToList();
    }
}
