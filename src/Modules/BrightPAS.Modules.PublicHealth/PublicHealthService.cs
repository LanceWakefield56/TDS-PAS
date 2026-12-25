using System.Globalization;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.PublicHealth;

/// <summary>Request body for PUT /api/publichealth/settings.</summary>
public sealed record PhSettingsInput(string? Authority, string? AuthorityPhone, string? AuthorityEmail, string? Register, bool IsolationAlerts,
    bool AutoFromLabs = false, string? ElectronicFormat = null);
/// <summary>Request body for POST /api/publichealth/conditions.</summary>
public sealed record ConditionInput(Guid? Id, string Code, string Name, Urgency Urgency, Precaution Precaution, bool IsActive);
/// <summary>Request body for POST /api/publichealth/notifications.</summary>
public sealed record NotificationInput(Guid PatientId, Guid ConditionId, string? Certainty, DateOnly? OnsetDate, string? Notes);
/// <summary>Request body for POST /api/publichealth/notifications/{id:guid}/sent.</summary>
public sealed record SentInput(string? How, string? Reference);
/// <summary>Returned by Ph.PatientsAsync.</summary>
public sealed record PatientBrief(Guid Id, string Mrn, string Name, string? Nhi, DateOnly DateOfBirth, bool IsTest);
/// <summary>Returned by PublicHealthService.NotificationsAsync.</summary>
public sealed record NotificationRow(Guid Id, string Number, PatientBrief? Patient, string ConditionCode, string Condition, string Urgency, string Certainty, DateOnly? OnsetDate,
    DateTimeOffset DiagnosedAt, DateTimeOffset DueBy, bool Overdue, string Status, string? Notes, string CreatedBy, DateTimeOffset? SentAt, string? SentHow, string? AuthorityReference,
    DateTimeOffset? AcknowledgedAt, string? WithdrawnReason, string Source = "Clinician");

/// <summary>Shared look-ups for the public health services.</summary>
internal static class Ph
{
    public static async Task<Dictionary<Guid, PatientBrief>> PatientsAsync(PatientsDbContext patients, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        var rows = await patients.Patients.AsNoTracking().Where(p => list.Contains(p.Id))
            .Select(p => new { p.Id, p.Mrn, p.FamilyName, p.GivenNames, p.Nhi, p.DateOfBirth, p.IsTestPatient }).ToListAsync(ct);
        return rows.ToDictionary(p => p.Id, p => new PatientBrief(p.Id, p.Mrn, $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p.Nhi, p.DateOfBirth, p.IsTestPatient));
    }

    public static string Csv(string? s) => s is null ? "" : s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{s.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : s;

    public static List<string[]> ReadCsv(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).Select(Split).ToList();

    private static string[] Split(string line)
    {
        var cells = new List<string>(); var sb = new StringBuilder(); var q = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (q) { if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else if (c == '"') q = false; else sb.Append(c); }
            else if (c == '"') q = true;
            else if (c == ',') { cells.Add(sb.ToString().Trim()); sb.Clear(); }
            else sb.Append(c);
        }
        cells.Add(sb.ToString().Trim());
        return [.. cells];
    }
}

/// <summary>Notifiable diseases (0.64.0, ADR 0081): the condition list, notifications to the health authority and settings.</summary>
public sealed class PublicHealthService(PhDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Certainties = ["Suspected", "Probable", "Confirmed"];
    public static readonly string[] SentWays = ["File", "Phone", "Email", "Online form", "Electronic"];
    public const string FileHeader = "number,condition_code,condition,certainty,onset,diagnosed,family_name,given_names,date_of_birth,sex,nhi,address,phone,notes";

    // ------------------------------------------------------------------ settings
    public async Task<PhSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new PhSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(PhSettingsInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if ((r.Authority ?? "").Length > 200) errors.Add("Keep the authority to 200 characters.");
        if (r.AuthorityEmail is { Length: > 0 } e && !e.Contains('@', StringComparison.Ordinal)) errors.Add("Check the authority's email address.");
        var reg = (r.Register ?? "").Trim();
        if (reg.Length is 0 or > 20) errors.Add("Give the immunisation register's short name (e.g. NIR, AIR, NIMS).");
        var fmt = ElectronicReportingService.Formats.FirstOrDefault(x => string.Equals(x, r.ElectronicFormat ?? "HL7v2", StringComparison.OrdinalIgnoreCase));
        if (fmt is null) errors.Add("Pick the electronic format: HL7v2 or FHIR.");
        if (errors.Count > 0) return errors;
        var s = await SettingsAsync(ct);
        s.AutoFromLabs = r.AutoFromLabs; s.ElectronicFormat = fmt!;
        s.Authority = r.Authority?.Trim(); s.AuthorityPhone = r.AuthorityPhone?.Trim(); s.AuthorityEmail = r.AuthorityEmail?.Trim(); s.Register = reg; s.IsolationAlerts = r.IsolationAlerts;
        s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "PhSettings", "1", reason: $"register {reg}; isolation alerts {(r.IsolationAlerts ? "on" : "off")}; labs {(r.AutoFromLabs ? "on" : "off")}; {fmt}", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ conditions
    public async Task<IReadOnlyList<PhCondition>> ConditionsAsync(CancellationToken ct = default) =>
        await db.Conditions.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

    public async Task<(PhCondition? Condition, IReadOnlyList<string> Errors)> SaveConditionAsync(ConditionInput r, string user, CancellationToken ct = default)
    {
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        var errors = new List<string>();
        if (code.Length is 0 or > 20 || !code.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_')) errors.Add("The code must be 1–20 letters, digits, - or _.");
        if (name.Length is 0 or > 150) errors.Add("Give the condition's name.");
        if (errors.Count == 0 && await db.Conditions.AnyAsync(c => c.Code == code && c.Id != (r.Id ?? Guid.Empty), ct)) errors.Add($"The code {code} is already used.");
        if (errors.Count > 0) return (null, errors);
        PhCondition? c;
        if (r.Id is { } id) { c = await db.Conditions.SingleOrDefaultAsync(x => x.Id == id, ct); if (c is null) return (null, ["That condition no longer exists."]); }
        else db.Conditions.Add(c = new PhCondition { Code = code, Name = name });
        c.Code = code; c.Name = name; c.Urgency = r.Urgency; c.Precaution = r.Precaution; c.IsActive = r.IsActive;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "PhCondition", c.Id.ToString(), reason: code, ct: ct);
        return (c, []);
    }

    /// <summary>Starter list per country (from each country's published notifiable disease schedule; check against the current schedule before use).</summary>
    public static IReadOnlyList<(string Code, string Name, Urgency Urgency, Precaution Precaution)> Starter(string country) => country switch
    {
        "NZ" =>
        [
            ("MEASLES", "Measles", Urgency.Immediate, Precaution.Airborne), ("MENING", "Meningococcal disease", Urgency.Immediate, Precaution.Droplet),
            ("DIPH", "Diphtheria", Urgency.Immediate, Precaution.Droplet), ("HEPA", "Hepatitis A", Urgency.Immediate, Precaution.Contact),
            ("TYPHOID", "Typhoid and paratyphoid fever", Urgency.Immediate, Precaution.Contact), ("LEGION", "Legionellosis", Urgency.Within7Days, Precaution.Standard),
            ("PERT", "Pertussis (whooping cough)", Urgency.Within24Hours, Precaution.Droplet), ("TB", "Tuberculosis", Urgency.Within7Days, Precaution.Airborne),
            ("CAMPY", "Campylobacteriosis", Urgency.Within7Days, Precaution.Contact), ("SALM", "Salmonellosis", Urgency.Within7Days, Precaution.Contact),
            ("GIARD", "Giardiasis", Urgency.Within7Days, Precaution.Contact), ("STEC", "Shiga toxin-producing E. coli", Urgency.Within24Hours, Precaution.Contact),
            ("IPD", "Invasive pneumococcal disease", Urgency.Within7Days, Precaution.Standard), ("MUMPS", "Mumps", Urgency.Within24Hours, Precaution.Droplet),
            ("RUBELLA", "Rubella", Urgency.Within24Hours, Precaution.Droplet), ("COVID", "COVID-19", Urgency.Within7Days, Precaution.Droplet),
        ],
        "AU" =>
        [
            ("MEASLES", "Measles", Urgency.Immediate, Precaution.Airborne), ("MENING", "Invasive meningococcal disease", Urgency.Immediate, Precaution.Droplet),
            ("PERT", "Pertussis", Urgency.Within7Days, Precaution.Droplet), ("TB", "Tuberculosis", Urgency.Within7Days, Precaution.Airborne),
            ("SALM", "Salmonellosis", Urgency.Within7Days, Precaution.Contact), ("LEGION", "Legionellosis", Urgency.Within24Hours, Precaution.Standard),
            ("HEPA", "Hepatitis A", Urgency.Within24Hours, Precaution.Contact), ("COVID", "COVID-19", Urgency.Within7Days, Precaution.Droplet),
        ],
        "GB" =>
        [
            ("MEASLES", "Measles", Urgency.Immediate, Precaution.Airborne), ("MENING", "Meningococcal septicaemia", Urgency.Immediate, Precaution.Droplet),
            ("TB", "Tuberculosis", Urgency.Within7Days, Precaution.Airborne), ("PERT", "Whooping cough", Urgency.Within7Days, Precaution.Droplet),
            ("FOODP", "Food poisoning", Urgency.Within7Days, Precaution.Contact), ("LEGION", "Legionnaires' disease", Urgency.Within7Days, Precaution.Standard),
            ("SCARLET", "Scarlet fever", Urgency.Within7Days, Precaution.Droplet), ("COVID", "COVID-19", Urgency.Within7Days, Precaution.Droplet),
        ],
        _ => [],
    };

    public async Task<int> LoadStarterAsync(string country, string user, CancellationToken ct = default)
    {
        var added = 0;
        foreach (var (code, name, urgency, precaution) in Starter((country ?? "").ToUpperInvariant()))
        {
            if (await db.Conditions.AnyAsync(c => c.Code == code, ct)) continue;
            db.Conditions.Add(new PhCondition { Code = code, Name = name, Urgency = urgency, Precaution = precaution });
            added++;
        }
        await db.SaveChangesAsync(ct);
        if (added > 0) await audit.WriteAsync(user, "Import", "PhCondition", country ?? "", reason: $"{added} starter conditions", ct: ct);
        return added;
    }

    // ------------------------------------------------------------------ notifications
    public static TimeSpan Allowed(Urgency u) => u switch { Urgency.Immediate => TimeSpan.FromHours(1), Urgency.Within24Hours => TimeSpan.FromHours(24), _ => TimeSpan.FromDays(7) };

    /// <summary>Records a disease that the law says must be reported, and when it is due.</summary>
    public async Task<(PhNotification? Notification, IReadOnlyList<string> Errors)> NotifyAsync(NotificationInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var c = await db.Conditions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.ConditionId && x.IsActive, ct);
        if (c is null) errors.Add("Choose the condition.");
        if (!await patients.Patients.AnyAsync(p => p.Id == r.PatientId, ct)) errors.Add("Choose the patient.");
        var certainty = Certainties.FirstOrDefault(x => string.Equals(x, r.Certainty, StringComparison.OrdinalIgnoreCase));
        if (certainty is null) errors.Add("Say whether it is suspected, probable or confirmed.");
        var today = NzTime.Today(clock);
        if (r.OnsetDate > today) errors.Add("The onset date can't be in the future.");
        if ((r.Notes ?? "").Length > 1000) errors.Add("Keep the notes to 1000 characters.");
        if (errors.Count > 0) return (null, errors);
        var s = await SettingsAsync(ct);
        s.LastNumber++;
        var now = clock.GetUtcNow();
        var n = new PhNotification
        {
            Number = $"PH-{s.LastNumber:000000}",
            PatientId = r.PatientId,
            ConditionId = c!.Id,
            Certainty = certainty!,
            OnsetDate = r.OnsetDate,
            DiagnosedAt = now,
            DueBy = now + Allowed(c.Urgency),
            Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim(),
            CreatedAt = now,
            CreatedBy = user,
        };
        db.Notifications.Add(n);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "PhNotification", n.Id.ToString(), r.PatientId.ToString(), reason: $"{n.Number} {c.Code} {certainty}", ct: ct);
        return (n, []);
    }

    public async Task<IReadOnlyList<string>> MarkSentAsync(Guid id, SentInput r, string user, CancellationToken ct = default)
    {
        var n = await db.Notifications.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return ["That notification no longer exists."];
        if (n.Status != NotificationStatus.Draft) return ["This notification has already been sent or withdrawn."];
        var how = SentWays.FirstOrDefault(x => string.Equals(x, r.How, StringComparison.OrdinalIgnoreCase));
        if (how is null) return ["Say how it was sent (file, phone, email or online form)."];
        if (how == "Phone" && string.IsNullOrWhiteSpace(r.Reference)) return ["Give the name of the person you spoke to, or their reference."];
        Sent(n, how, r.Reference, user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "PhNotified", "PhNotification", n.Id.ToString(), n.PatientId.ToString(), reason: $"{n.Number} by {how}", ct: ct);
        return [];
    }

    private void Sent(PhNotification n, string how, string? reference, string user)
    {
        n.Status = NotificationStatus.Sent; n.SentAt = clock.GetUtcNow(); n.SentBy = user; n.SentHow = how;
        n.AuthorityReference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim()[..Math.Min(60, reference.Trim().Length)];
    }

    public async Task<IReadOnlyList<string>> AcknowledgeAsync(Guid id, string? reference, string user, CancellationToken ct = default)
    {
        var n = await db.Notifications.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return ["That notification no longer exists."];
        if (n.Status != NotificationStatus.Sent) return ["Only a sent notification can be acknowledged."];
        n.Status = NotificationStatus.Acknowledged; n.AcknowledgedAt = clock.GetUtcNow();
        if (!string.IsNullOrWhiteSpace(reference)) n.AuthorityReference = reference.Trim()[..Math.Min(60, reference.Trim().Length)];
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "PhNotification", n.Id.ToString(), n.PatientId.ToString(), reason: $"{n.Number} acknowledged", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> WithdrawAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var n = await db.Notifications.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return ["That notification no longer exists."];
        if (n.Status == NotificationStatus.Withdrawn) return ["It is already withdrawn."];
        if (string.IsNullOrWhiteSpace(reason)) return ["Give the reason (for example: test came back negative)."];
        n.Status = NotificationStatus.Withdrawn; n.WithdrawnReason = reason.Trim()[..Math.Min(300, reason.Trim().Length)];
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Withdraw", "PhNotification", n.Id.ToString(), n.PatientId.ToString(), reason: $"{n.Number}: {n.WithdrawnReason}", ct: ct);
        return [];
    }

    /// <summary>open = draft or sent; overdue = drafts past their due time; all.</summary>
    public async Task<IReadOnlyList<NotificationRow>> NotificationsAsync(string view, Guid? patientId = null, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var q = db.Notifications.AsNoTracking();
        if (patientId is { } pid) q = q.Where(n => n.PatientId == pid);
        q = view switch
        {
            "open" => q.Where(n => n.Status == NotificationStatus.Draft || n.Status == NotificationStatus.Sent),
            "overdue" => q.Where(n => n.Status == NotificationStatus.Draft && n.DueBy < now),
            _ => q,
        };
        var rows = await q.OrderByDescending(n => n.DiagnosedAt).Take(500).ToListAsync(ct);
        var cond = await db.Conditions.AsNoTracking().ToDictionaryAsync(c => c.Id, ct);
        var pats = await Ph.PatientsAsync(patients, rows.Select(r => r.PatientId), ct);
        return rows.Select(n => new NotificationRow(n.Id, n.Number, pats.GetValueOrDefault(n.PatientId), cond[n.ConditionId].Code, cond[n.ConditionId].Name, cond[n.ConditionId].Urgency.ToString(),
            n.Certainty, n.OnsetDate, n.DiagnosedAt, n.DueBy, n.Status == NotificationStatus.Draft && n.DueBy < now, n.Status.ToString(), n.Notes, n.CreatedBy, n.SentAt, n.SentHow,
            n.AuthorityReference, n.AcknowledgedAt, n.WithdrawnReason, n.Source)).ToList();
    }

    /// <summary>Writes the draft notifications as a CSV for the health authority and marks them sent by file. Test patients are never included.</summary>
    public async Task<(string Csv, int Count)> NotificationFileAsync(string user, CancellationToken ct = default)
    {
        var drafts = await db.Notifications.Where(n => n.Status == NotificationStatus.Draft).OrderBy(n => n.Number).ToListAsync(ct);
        var ids = drafts.Select(d => d.PatientId).Distinct().ToList();
        var pats = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id) && !p.IsTestPatient).ToDictionaryAsync(p => p.Id, ct);
        var cond = await db.Conditions.AsNoTracking().ToDictionaryAsync(c => c.Id, ct);
        var sb = new StringBuilder(FileHeader).Append("\r\n");
        var count = 0;
        foreach (var n in drafts)
        {
            if (!pats.TryGetValue(n.PatientId, out var p)) continue;
            var c = cond[n.ConditionId];
            var address = string.Join(" ", new[] { p.AddressLine1, p.AddressLine2, p.Suburb }.Where(x => !string.IsNullOrWhiteSpace(x)));
            sb.Append(string.Join(',', n.Number, Ph.Csv(c.Code), Ph.Csv(c.Name), n.Certainty, n.OnsetDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "",
                NzTime.ToNz(n.DiagnosedAt).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Ph.Csv(p.FamilyName), Ph.Csv(p.GivenNames),
                p.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), p.Sex.ToString(), Ph.Csv(p.Nhi), Ph.Csv(address), Ph.Csv(p.MobilePhone ?? p.HomePhone), Ph.Csv(n.Notes))).Append("\r\n");
            Sent(n, "File", null, user);
            count++;
        }
        await db.SaveChangesAsync(ct);
        if (count > 0) await audit.WriteAsync(user, "PhNotified", "PhNotification", "file", reason: $"{count} notification(s) in a file", ct: ct);
        return (sb.ToString(), count);
    }

    /// <summary>Patient merge: notifications, infections, contacts and immunisations move to the surviving record.</summary>
    public static async Task<int> MergeAsync(PhDbContext db, Guid survivorId, Guid duplicateId, CancellationToken ct)
    {
        var n = await db.Notifications.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        n += await db.Infections.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        n += await db.Immunisations.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        // A contact of the survivor's own infection, or listed twice, is dropped rather than duplicated.
        var own = await db.Infections.Where(i => i.PatientId == survivorId).Select(i => i.Id).ToListAsync(ct);
        var already = await db.Contacts.Where(c => c.PatientId == survivorId).Select(c => c.InfectionId).ToListAsync(ct);
        await db.Contacts.Where(c => c.PatientId == duplicateId && (own.Contains(c.InfectionId) || already.Contains(c.InfectionId))).ExecuteDeleteAsync(ct);
        n += await db.Contacts.Where(x => x.PatientId == duplicateId).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, survivorId), ct);
        return n;
    }
}
