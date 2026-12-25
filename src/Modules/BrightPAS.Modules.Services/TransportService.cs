using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Services;

/// <summary>Request body for POST /api/services/transport.</summary>
public sealed record TransportInput(Guid PatientId, string From, string To, TransportMode Mode, string? Needs, DateTimeOffset PickupAt, string? Notes);
/// <summary>Request body for POST /api/services/transport/{id:guid}/book.</summary>
public sealed record BookInput(string? Provider, string? Reference);
/// <summary>Returned by TransportService.ListAsync.</summary>
public sealed record TransportRow(Guid Id, string Number, PatientBrief? Patient, string From, string To, string Mode, string? Needs, DateTimeOffset PickupAt, string Status,
    string? Provider, string? ProviderReference, string? Notes, DateTimeOffset RequestedAt, string RequestedBy, DateTimeOffset? BookedAt, DateTimeOffset? CollectedAt,
    DateTimeOffset? ArrivedAt, string? CancelReason);
/// <summary>Request body for POST /api/services/handovers.</summary>
public sealed record HandoverInput(Guid? PatientId, string? PatientName, string Service, string? Incident, DateTimeOffset ArrivedAt, string Summary);
/// <summary>Returned by TransportService.HandoversAsync.</summary>
public sealed record HandoverRow(Guid Id, PatientBrief? Patient, string? PatientName, string Service, string? Incident, DateTimeOffset ArrivedAt, DateTimeOffset? HandedOverAt,
    int? Minutes, bool OverTarget, string Summary, string? ReceivedBy, string RecordedBy);

/// <summary>
/// Patient transport and ambulance handover (0.65.0, ADR 0082): bookings to and from other places (requested, booked with the provider's
/// reference, collected, arrived) and ambulance arrivals with an ISBAR summary and the time from arrival to handover against the target.
/// </summary>
public sealed class TransportService(SvcDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] NeedsList = ["Stretcher", "Wheelchair", "Oxygen", "Escort", "Bariatric", "Infection precautions", "Interpreter"];

    /// <summary>Books patient transport.</summary>
    public async Task<(SvcTransport? Transport, IReadOnlyList<string> Errors)> RequestAsync(TransportInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var from = (r.From ?? "").Trim();
        var to = (r.To ?? "").Trim();
        if (from.Length is 0 or > 150) errors.Add("Say where the patient is collected from.");
        if (to.Length is 0 or > 150) errors.Add("Say where the patient is going.");
        if (!Enum.IsDefined(r.Mode)) errors.Add("Choose how the patient travels.");
        var needs = (r.Needs ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal).ToList();
        if (needs.Any(n => !NeedsList.Contains(n, StringComparer.Ordinal))) errors.Add("Choose needs from the list.");
        if (r.PickupAt < clock.GetUtcNow().AddHours(-12)) errors.Add("The pick-up time is in the past.");
        if ((r.Notes ?? "").Length > 500) errors.Add("Keep the notes to 500 characters.");
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) errors.Add("Choose the patient.");
        if (errors.Count > 0) return (null, errors);
        var s = await Svc.SettingsAsync(db, ct);
        s.LastTransport++;
        var t = new SvcTransport
        {
            Number = $"TR-{s.LastTransport:000000}",
            PatientId = r.PatientId,
            From = from,
            To = to,
            Mode = r.Mode,
            Needs = needs.Count == 0 ? null : string.Join(", ", needs),
            PickupAt = r.PickupAt,
            Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim(),
            RequestedAt = clock.GetUtcNow(),
            RequestedBy = user,
        };
        db.Transports.Add(t);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "SvcTransport", t.Id.ToString(), r.PatientId.ToString(), reason: $"{t.Number} {r.Mode} to {to}", ct: ct);
        return (t, []);
    }

    public async Task<string?> BookAsync(Guid id, BookInput r, string user, CancellationToken ct = default)
    {
        var provider = (r.Provider ?? "").Trim();
        if (provider.Length is 0 or > 100) return "Say who is providing the transport.";
        if ((r.Reference ?? "").Length > 60) return "Keep the reference to 60 characters.";
        var t = await db.Transports.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return "That booking no longer exists.";
        if (t.Status != TransportStatus.Requested) return $"{t.Number} is already {t.Status.ToString().ToLowerInvariant()}.";
        (t.Status, t.Provider, t.ProviderReference, t.BookedAt) = (TransportStatus.Booked, provider, string.IsNullOrWhiteSpace(r.Reference) ? null : r.Reference.Trim(), clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcTransport", id.ToString(), t.PatientId.ToString(), reason: $"{t.Number} booked with {provider}", ct: ct);
        return null;
    }

    public async Task<string?> MoveAsync(Guid id, TransportStatus to, string user, CancellationToken ct = default)
    {
        var t = await db.Transports.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return "That booking no longer exists.";
        var now = clock.GetUtcNow();
        switch (to)
        {
            case TransportStatus.Collected when t.Status == TransportStatus.Booked: t.CollectedAt = now; break;
            case TransportStatus.Arrived when t.Status == TransportStatus.Collected: t.ArrivedAt = now; break;
            default: return to == TransportStatus.Collected ? $"{t.Number} must be booked first." : $"{t.Number} must be collected first.";
        }
        t.Status = to;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcTransport", id.ToString(), t.PatientId.ToString(), reason: $"{t.Number} {to.ToString().ToLowerInvariant()}", ct: ct);
        return null;
    }

    public async Task<string?> CancelAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var why = (reason ?? "").Trim();
        if (why.Length is 0 or > 300) return "Say why it is cancelled.";
        var t = await db.Transports.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return "That booking no longer exists.";
        if (t.Status is TransportStatus.Arrived or TransportStatus.Cancelled) return $"{t.Number} is already {t.Status.ToString().ToLowerInvariant()}.";
        (t.Status, t.CancelReason) = (TransportStatus.Cancelled, why);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "SvcTransport", id.ToString(), t.PatientId.ToString(), reason: $"{t.Number}: {why}", ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<TransportRow>> ListAsync(bool openOnly, Guid? patientId = null, CancellationToken ct = default)
    {
        var q = db.Transports.AsNoTracking().AsQueryable();
        if (patientId is { } pid) q = q.Where(t => t.PatientId == pid);
        if (openOnly) q = q.Where(t => t.Status != TransportStatus.Arrived && t.Status != TransportStatus.Cancelled);
        var list = await q.OrderBy(t => t.PickupAt).Take(300).ToListAsync(ct);
        var pats = await Svc.PatientsAsync(patients, list.Select(t => t.PatientId), ct);
        return list.Select(t => new TransportRow(t.Id, t.Number, pats.GetValueOrDefault(t.PatientId), t.From, t.To, t.Mode.ToString(), t.Needs, t.PickupAt, t.Status.ToString(),
            t.Provider, t.ProviderReference, t.Notes, t.RequestedAt, t.RequestedBy, t.BookedAt, t.CollectedAt, t.ArrivedAt, t.CancelReason)).ToList();
    }

    // ------------------------------------------------------------------ ambulance handover
    public async Task<(SvcHandover? Handover, IReadOnlyList<string> Errors)> ArriveAsync(HandoverInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var service = (r.Service ?? "").Trim();
        var summary = (r.Summary ?? "").Trim();
        var name = string.IsNullOrWhiteSpace(r.PatientName) ? null : r.PatientName.Trim();
        if (r.PatientId is null && name is null) errors.Add("Choose the patient or give the name the crew gave.");
        if (r.PatientId is { } pid && !await patients.Patients.AnyAsync(p => p.Id == pid, ct)) errors.Add("That patient no longer exists.");
        if ((name ?? "").Length > 150) errors.Add("Keep the name to 150 characters.");
        if (service.Length is 0 or > 100) errors.Add("Give the ambulance service.");
        if ((r.Incident ?? "").Length > 40) errors.Add("Keep the incident number to 40 characters.");
        if (summary.Length is 0 or > 2000) errors.Add("Give the crew's handover (ISBAR), up to 2,000 characters.");
        var now = clock.GetUtcNow();
        if (r.ArrivedAt > now.AddMinutes(5) || r.ArrivedAt < now.AddDays(-1)) errors.Add("The arrival time must be within the last day.");
        if (errors.Count > 0) return (null, errors);
        var h = new SvcHandover
        {
            PatientId = r.PatientId,
            PatientName = name,
            Service = service,
            Incident = string.IsNullOrWhiteSpace(r.Incident) ? null : r.Incident.Trim(),
            ArrivedAt = r.ArrivedAt,
            Summary = summary,
            RecordedBy = user,
        };
        db.Handovers.Add(h);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "SvcHandover", h.Id.ToString(), r.PatientId?.ToString(), reason: $"{service} {h.Incident}", ct: ct);
        return (h, []);
    }

    public async Task<string?> HandedOverAsync(Guid id, Guid? patientId, string user, CancellationToken ct = default)
    {
        var h = await db.Handovers.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (h is null) return "That handover no longer exists.";
        if (h.HandedOverAt is not null) return "The patient has already been handed over.";
        if (patientId is { } pid)
        {
            if (!await patients.Patients.AnyAsync(p => p.Id == pid, ct)) return "That patient no longer exists.";
            h.PatientId = pid;
        }
        (h.HandedOverAt, h.ReceivedBy) = (clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "SvcHandover", id.ToString(), h.PatientId?.ToString(), reason: "handed over", ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<HandoverRow>> HandoversAsync(bool openOnly, CancellationToken ct = default)
    {
        var s = await Svc.SettingsAsync(db, ct);
        var now = clock.GetUtcNow();
        var q = db.Handovers.AsNoTracking().AsQueryable();
        q = openOnly ? q.Where(h => h.HandedOverAt == null) : q.Where(h => h.ArrivedAt >= now.AddDays(-2));
        var list = await q.OrderByDescending(h => h.ArrivedAt).Take(200).ToListAsync(ct);
        var pats = await Svc.PatientsAsync(patients, list.Where(h => h.PatientId != null).Select(h => h.PatientId!.Value), ct);
        return list.Select(h =>
        {
            var mins = Svc.Minutes(h.ArrivedAt, h.HandedOverAt ?? now) ?? 0;
            return new HandoverRow(h.Id, h.PatientId is { } p ? pats.GetValueOrDefault(p) : null, h.PatientName, h.Service, h.Incident, h.ArrivedAt, h.HandedOverAt,
                h.HandedOverAt is null ? null : mins, mins > s.HandoverTargetMinutes, h.Summary, h.ReceivedBy, h.RecordedBy);
        }).ToList();
    }

    /// <summary>Moves a duplicate patient's support-service records to the survivor (patient merge).</summary>
    public static async Task<int> MergeAsync(SvcDbContext db, Guid survivorId, Guid duplicateId, CancellationToken ct)
    {
        var n = await db.Jobs.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        n += await db.Diets.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        n += await db.Transports.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        n += await db.Handovers.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        return n;
    }
}
