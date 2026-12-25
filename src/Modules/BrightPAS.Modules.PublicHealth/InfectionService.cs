using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.PublicHealth;

/// <summary>Request body for POST /api/publichealth/infections.</summary>
public sealed record InfectionInput(Guid PatientId, string Organism, InfectionKind Kind, bool HospitalAcquired, string? Site, string? Ward, Precaution Precaution, bool Isolate);
/// <summary>Request body for POST /api/publichealth/outbreaks.</summary>
public sealed record OutbreakInput(Guid? Id, string Name, string Organism, string? Wards, string? Actions);
/// <summary>Input to InfectionService.AddContactsAsync.</summary>
public sealed record ContactFound(Guid PatientId, string Where, DateTimeOffset From, DateTimeOffset To);
/// <summary>Returned by InfectionService.InfectionsAsync.</summary>
public sealed record InfectionRow(Guid Id, PatientBrief? Patient, string Organism, string Kind, bool HospitalAcquired, string? Site, string? Ward, DateTimeOffset DetectedAt,
    string Precaution, bool Isolated, DateTimeOffset? IsolationFrom, DateTimeOffset? IsolationTo, DateTimeOffset? ClearedAt, string? ClearedReason, Guid? OutbreakId, string? Outbreak, int Contacts);
/// <summary>Returned by InfectionService.OutbreaksAsync.</summary>
public sealed record OutbreakRow(Guid Id, string Name, string Organism, string? Wards, string? Actions, DateTimeOffset DeclaredAt, string DeclaredBy, DateTimeOffset? ClosedAt, int Cases, int Isolated);
/// <summary>Returned by InfectionService.ContactsAsync.</summary>
public sealed record ContactRow(Guid Id, Guid InfectionId, PatientBrief? Patient, string Where, DateTimeOffset From, DateTimeOffset To, string Status);
/// <summary>Input to InfectionService.InfectionStats.</summary>
public sealed record OrganismCount(string Organism, int Cases, int HospitalAcquired);
/// <summary>Returned by InfectionService.StatsAsync.</summary>
public sealed record InfectionStats(int Isolated, int ActiveCases, int HospitalAcquired30Days, int OpenOutbreaks, int ContactsToScreen, IReadOnlyList<OrganismCount> ByOrganism);

/// <summary>Infection prevention and control (0.64.0, ADR 0081): organisms, isolation with a patient alert, outbreaks and contact tracing.</summary>
public sealed class InfectionService(PhDbContext db, PatientsDbContext patients, PublicHealthService ph, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Common alert organisms offered in the list (any name may be typed).</summary>
    public static readonly string[] Organisms =
        ["MRSA", "VRE", "CPE (carbapenemase-producing Enterobacterales)", "ESBL", "Clostridioides difficile", "Norovirus", "Influenza", "COVID-19", "RSV", "Tuberculosis", "Candida auris"];

    public async Task<(IcInfection? Infection, IReadOnlyList<string> Errors)> RecordAsync(InfectionInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var organism = (r.Organism ?? "").Trim();
        if (organism.Length is 0 or > 100) errors.Add("Give the organism.");
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) errors.Add("Choose the patient.");
        if (!Enum.IsDefined(r.Kind)) errors.Add("Say whether the patient is colonised or infected.");
        if (r.Isolate && r.Precaution == Precaution.Standard) errors.Add("Choose contact, droplet or airborne precautions for isolation.");
        if (errors.Count > 0) return (null, errors);
        var now = clock.GetUtcNow();
        var i = new IcInfection
        {
            PatientId = r.PatientId,
            Organism = organism,
            Kind = r.Kind,
            HospitalAcquired = r.HospitalAcquired,
            Site = Trim(r.Site, 100),
            Ward = Trim(r.Ward, 100),
            DetectedAt = now,
            Precaution = r.Precaution,
            CreatedAt = now,
            CreatedBy = user,
        };
        db.Infections.Add(i);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "IcInfection", i.Id.ToString(), r.PatientId.ToString(), reason: $"{organism} {r.Kind}{(r.HospitalAcquired ? " hospital-acquired" : "")}", ct: ct);
        if (r.Isolate) await IsolateAsync(i.Id, r.Precaution, user, ct);
        return (i, []);
    }

    private static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(max, s.Trim().Length)];

    /// <summary>Starts isolation; raises an infection alert on the patient (when switched on in settings).</summary>
    public async Task<IReadOnlyList<string>> IsolateAsync(Guid id, Precaution precaution, string user, CancellationToken ct = default)
    {
        var i = await db.Infections.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (i is null) return ["That record no longer exists."];
        if (i.ClearedAt is not null) return ["This organism has been cleared."];
        if (i.IsolationFrom is not null && i.IsolationTo is null) return ["The patient is already in isolation for this."];
        if (precaution == Precaution.Standard) return ["Choose contact, droplet or airborne precautions for isolation."];
        var now = clock.GetUtcNow();
        i.Precaution = precaution; i.IsolationFrom = now; i.IsolationTo = null;
        if ((await ph.SettingsAsync(ct)).IsolationAlerts)
        {
            var alert = new PatientAlert
            {
                PatientId = i.PatientId,
                Type = AlertType.Infection,
                Severity = AlertSeverity.Warning,
                Description = $"Isolation – {precaution.ToString().ToLowerInvariant()} precautions ({i.Organism})",
                RecordedBy = user,
                RecordedAt = now,
            };
            patients.Alerts.Add(alert);
            await patients.SaveChangesAsync(ct);
            i.AlertId = alert.Id;
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "IcIsolate", "IcInfection", i.Id.ToString(), i.PatientId.ToString(), reason: $"{precaution} precautions", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> EndIsolationAsync(Guid id, string user, CancellationToken ct = default)
    {
        var i = await db.Infections.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (i is null) return ["That record no longer exists."];
        if (i.IsolationFrom is null || i.IsolationTo is not null) return ["The patient is not in isolation for this."];
        i.IsolationTo = clock.GetUtcNow();
        await EndAlertAsync(i, ct);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "IcIsolationEnded", "IcInfection", i.Id.ToString(), i.PatientId.ToString(), ct: ct);
        return [];
    }

    private async Task EndAlertAsync(IcInfection i, CancellationToken ct)
    {
        if (i.AlertId is not { } aid) return;
        var a = await patients.Alerts.SingleOrDefaultAsync(x => x.Id == aid, ct);
        if (a is not null) { a.IsActive = false; await patients.SaveChangesAsync(ct); }
        i.AlertId = null;
    }

    /// <summary>Clears the organism (for example three negative screens); ends any isolation.</summary>
    public async Task<IReadOnlyList<string>> ClearAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var i = await db.Infections.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (i is null) return ["That record no longer exists."];
        if (i.ClearedAt is not null) return ["Already cleared."];
        if (string.IsNullOrWhiteSpace(reason)) return ["Give the reason (for example: three negative screens)."];
        var now = clock.GetUtcNow();
        i.ClearedAt = now; i.ClearedReason = Trim(reason, 300);
        if (i.IsolationFrom is not null && i.IsolationTo is null) i.IsolationTo = now;
        await EndAlertAsync(i, ct);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "IcCleared", "IcInfection", i.Id.ToString(), i.PatientId.ToString(), reason: i.ClearedReason, ct: ct);
        return [];
    }

    /// <summary>active = not cleared; isolated = in isolation now; all.</summary>
    public async Task<IReadOnlyList<InfectionRow>> InfectionsAsync(string view, Guid? patientId = null, CancellationToken ct = default)
    {
        var q = db.Infections.AsNoTracking();
        if (patientId is { } pid) q = q.Where(i => i.PatientId == pid);
        q = view switch
        {
            "active" => q.Where(i => i.ClearedAt == null),
            "isolated" => q.Where(i => i.IsolationFrom != null && i.IsolationTo == null),
            _ => q,
        };
        var rows = await q.OrderByDescending(i => i.DetectedAt).Take(500).ToListAsync(ct);
        var ids = rows.Select(r => r.Id).ToList();
        var contacts = await db.Contacts.AsNoTracking().Where(c => ids.Contains(c.InfectionId)).GroupBy(c => c.InfectionId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var outbreaks = await db.Outbreaks.AsNoTracking().ToDictionaryAsync(o => o.Id, o => o.Name, ct);
        var pats = await Ph.PatientsAsync(patients, rows.Select(r => r.PatientId), ct);
        return rows.Select(i => new InfectionRow(i.Id, pats.GetValueOrDefault(i.PatientId), i.Organism, i.Kind.ToString(), i.HospitalAcquired, i.Site, i.Ward, i.DetectedAt, i.Precaution.ToString(),
            i.IsolationFrom is not null && i.IsolationTo is null, i.IsolationFrom, i.IsolationTo, i.ClearedAt, i.ClearedReason, i.OutbreakId,
            i.OutbreakId is { } o ? outbreaks.GetValueOrDefault(o) : null, contacts.GetValueOrDefault(i.Id))).ToList();
    }

    // ------------------------------------------------------------------ outbreaks
    public async Task<(IcOutbreak? Outbreak, IReadOnlyList<string> Errors)> SaveOutbreakAsync(OutbreakInput r, string user, CancellationToken ct = default)
    {
        var name = (r.Name ?? "").Trim(); var organism = (r.Organism ?? "").Trim();
        var errors = new List<string>();
        if (name.Length is 0 or > 150) errors.Add("Give the outbreak a name.");
        if (organism.Length is 0 or > 100) errors.Add("Give the organism.");
        if (errors.Count > 0) return (null, errors);
        IcOutbreak? o;
        if (r.Id is { } id) { o = await db.Outbreaks.SingleOrDefaultAsync(x => x.Id == id, ct); if (o is null) return (null, ["That outbreak no longer exists."]); }
        else db.Outbreaks.Add(o = new IcOutbreak { Name = name, Organism = organism, DeclaredAt = clock.GetUtcNow(), DeclaredBy = user });
        o.Name = name; o.Organism = organism; o.Wards = Trim(r.Wards, 300); o.Actions = Trim(r.Actions, 2000);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "IcOutbreakDeclared" : "Update", "IcOutbreak", o.Id.ToString(), reason: $"{name} ({organism})", ct: ct);
        return (o, []);
    }

    public async Task<IReadOnlyList<string>> CloseOutbreakAsync(Guid id, string user, CancellationToken ct = default)
    {
        var o = await db.Outbreaks.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return ["That outbreak no longer exists."];
        if (o.ClosedAt is not null) return ["Already closed."];
        o.ClosedAt = clock.GetUtcNow(); o.ClosedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "IcOutbreakClosed", "IcOutbreak", o.Id.ToString(), reason: o.Name, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> LinkToOutbreakAsync(Guid infectionId, Guid? outbreakId, string user, CancellationToken ct = default)
    {
        var i = await db.Infections.SingleOrDefaultAsync(x => x.Id == infectionId, ct);
        if (i is null) return ["That record no longer exists."];
        if (outbreakId is { } oid && !await db.Outbreaks.AnyAsync(o => o.Id == oid && o.ClosedAt == null, ct)) return ["Choose an open outbreak."];
        i.OutbreakId = outbreakId;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "IcInfection", i.Id.ToString(), i.PatientId.ToString(), reason: outbreakId is null ? "removed from outbreak" : $"outbreak {outbreakId}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<OutbreakRow>> OutbreaksAsync(CancellationToken ct = default)
    {
        var list = await db.Outbreaks.AsNoTracking().OrderBy(o => o.ClosedAt != null).ThenByDescending(o => o.DeclaredAt).ToListAsync(ct);
        var cases = await db.Infections.AsNoTracking().Where(i => i.OutbreakId != null)
            .Select(i => new { i.OutbreakId, Isolated = i.IsolationFrom != null && i.IsolationTo == null }).ToListAsync(ct);
        return list.Select(o => new OutbreakRow(o.Id, o.Name, o.Organism, o.Wards, o.Actions, o.DeclaredAt, o.DeclaredBy, o.ClosedAt,
            cases.Count(c => c.OutbreakId == o.Id), cases.Count(c => c.OutbreakId == o.Id && c.Isolated))).ToList();
    }

    // ------------------------------------------------------------------ contact tracing
    /// <summary>Keeps the contacts the host found (from the bed history); a patient already listed for this infection is not added twice. Returns how many are new.</summary>
    public async Task<(int Added, IReadOnlyList<string> Errors)> AddContactsAsync(Guid infectionId, IReadOnlyList<ContactFound> found, string user, CancellationToken ct = default)
    {
        var i = await db.Infections.AsNoTracking().SingleOrDefaultAsync(x => x.Id == infectionId, ct);
        if (i is null) return (0, ["That record no longer exists."]);
        var have = (await db.Contacts.Where(c => c.InfectionId == infectionId).Select(c => c.PatientId).ToListAsync(ct)).ToHashSet();
        var added = 0;
        foreach (var f in found.Where(f => f.PatientId != i.PatientId).GroupBy(f => f.PatientId).Select(g => g.First()))
        {
            if (!have.Add(f.PatientId)) continue;
            db.Contacts.Add(new IcContact { InfectionId = infectionId, PatientId = f.PatientId, Where = f.Where.Length > 150 ? f.Where[..150] : f.Where, From = f.From, To = f.To });
            added++;
        }
        await db.SaveChangesAsync(ct);
        if (added > 0) await audit.WriteAsync(user, "IcContactsTraced", "IcInfection", infectionId.ToString(), i.PatientId.ToString(), reason: $"{added} contact(s)", ct: ct);
        return (added, []);
    }

    public async Task<IReadOnlyList<ContactRow>> ContactsAsync(Guid? infectionId, CancellationToken ct = default)
    {
        var q = db.Contacts.AsNoTracking();
        q = infectionId is { } id ? q.Where(c => c.InfectionId == id) : q.Where(c => c.Status == ContactStatus.ToScreen || c.Status == ContactStatus.Screened);
        var rows = await q.OrderBy(c => c.From).Take(500).ToListAsync(ct);
        var pats = await Ph.PatientsAsync(patients, rows.Select(r => r.PatientId), ct);
        return rows.Select(c => new ContactRow(c.Id, c.InfectionId, pats.GetValueOrDefault(c.PatientId), c.Where, c.From, c.To, c.Status.ToString())).ToList();
    }

    public async Task<IReadOnlyList<string>> SetContactAsync(Guid id, ContactStatus status, string user, CancellationToken ct = default)
    {
        var c = await db.Contacts.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return ["That contact no longer exists."];
        if (!Enum.IsDefined(status)) return ["Choose the screening result."];
        c.Status = status; c.UpdatedAt = clock.GetUtcNow(); c.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "IcContact", c.Id.ToString(), c.PatientId.ToString(), reason: status.ToString(), ct: ct);
        return [];
    }

    public async Task<InfectionStats> StatsAsync(CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-30);
        var all = await db.Infections.AsNoTracking().Select(i => new { i.Organism, i.HospitalAcquired, i.DetectedAt, i.ClearedAt, i.IsolationFrom, i.IsolationTo }).ToListAsync(ct);
        var recent = all.Where(i => i.DetectedAt >= since).ToList();
        return new InfectionStats(all.Count(i => i.IsolationFrom != null && i.IsolationTo == null), all.Count(i => i.ClearedAt == null), recent.Count(i => i.HospitalAcquired),
            await db.Outbreaks.CountAsync(o => o.ClosedAt == null, ct), await db.Contacts.CountAsync(c => c.Status == ContactStatus.ToScreen, ct),
            recent.GroupBy(i => i.Organism, StringComparer.OrdinalIgnoreCase).Select(g => new OrganismCount(g.Key, g.Count(), g.Count(x => x.HospitalAcquired)))
                .OrderByDescending(x => x.Cases).ThenBy(x => x.Organism, StringComparer.Ordinal).ToList());
    }
}
