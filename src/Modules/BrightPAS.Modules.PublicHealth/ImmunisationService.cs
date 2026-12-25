using System.Globalization;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.PublicHealth;

/// <summary>Request body for POST /api/publichealth/vaccines.</summary>
public sealed record VaccineInput(Guid? Id, string Code, string Name, string Protects, int Doses, bool IsActive);
/// <summary>Request body for POST /api/publichealth/immunisations.</summary>
public sealed record ImmunisationInput(Guid PatientId, Guid VaccineId, int Dose, DateOnly GivenOn, string? Batch, DateOnly? Expiry, string? Site, bool GivenHere, string? GivenBy, string? Notes);
/// <summary>Returned by ImmunisationService.RecordsAsync.</summary>
public sealed record ImmunisationRow(Guid Id, PatientBrief? Patient, string VaccineCode, string Vaccine, string Protects, int Dose, int Doses, DateOnly GivenOn, string? Batch, DateOnly? Expiry,
    string? Site, bool GivenHere, string? GivenBy, string? Notes, string Register, string? RegisterReference, string? RegisterMessage, DateTimeOffset? SentAt);
/// <summary>Returned by ImmunisationService.ReadResponseAsync.</summary>
public sealed record RegisterResult(int Accepted, int Rejected, IReadOnlyList<string> Problems);

/// <summary>Immunisation records and national register files (0.64.0, ADR 0081).</summary>
public sealed class ImmunisationService(PhDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Sites = ["Left arm", "Right arm", "Left thigh", "Right thigh", "Oral", "Nasal"];
    public const string RegisterHeader = "record_id,nhi,national_id,family_name,given_names,date_of_birth,sex,vaccine_code,dose,given_on,batch,expiry,site,given_by";
    public const string ResponseHeader = "record_id,status,reference,message";

    public async Task<IReadOnlyList<ImmVaccine>> VaccinesAsync(CancellationToken ct = default) => await db.Vaccines.AsNoTracking().OrderBy(v => v.Name).ToListAsync(ct);

    public async Task<(ImmVaccine? Vaccine, IReadOnlyList<string> Errors)> SaveVaccineAsync(VaccineInput r, string user, CancellationToken ct = default)
    {
        var code = (r.Code ?? "").Trim().ToUpperInvariant(); var name = (r.Name ?? "").Trim(); var protects = (r.Protects ?? "").Trim();
        var errors = new List<string>();
        if (code.Length is 0 or > 20) errors.Add("Give the vaccine code (up to 20 characters).");
        if (name.Length is 0 or > 150) errors.Add("Give the vaccine name.");
        if (protects.Length is 0 or > 200) errors.Add("Say what it protects against.");
        if (r.Doses is < 1 or > 10) errors.Add("Doses must be 1 to 10.");
        if (errors.Count == 0 && await db.Vaccines.AnyAsync(v => v.Code == code && v.Id != (r.Id ?? Guid.Empty), ct)) errors.Add($"The code {code} is already used.");
        if (errors.Count > 0) return (null, errors);
        ImmVaccine? v;
        if (r.Id is { } id) { v = await db.Vaccines.SingleOrDefaultAsync(x => x.Id == id, ct); if (v is null) return (null, ["That vaccine no longer exists."]); }
        else db.Vaccines.Add(v = new ImmVaccine { Code = code, Name = name, Protects = protects });
        v.Code = code; v.Name = name; v.Protects = protects; v.Doses = r.Doses; v.IsActive = r.IsActive;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "ImmVaccine", v.Id.ToString(), reason: code, ct: ct);
        return (v, []);
    }

    /// <summary>Common adult and hospital vaccines (codes are BrightPAS's own; map to the register's codes in the integration engine).</summary>
    public async Task<int> LoadStarterAsync(string user, CancellationToken ct = default)
    {
        (string Code, string Name, string Protects, int Doses)[] list =
        [
            ("FLU", "Influenza (seasonal)", "Influenza", 1), ("COVID", "COVID-19 (Comirnaty)", "COVID-19", 1), ("TDAP", "Boostrix (Tdap)", "Tetanus, diphtheria, whooping cough", 1),
            ("TD", "ADT Booster (Td)", "Tetanus, diphtheria", 1), ("HEPB", "Hepatitis B (Engerix-B)", "Hepatitis B", 3), ("PNEU23", "Pneumovax 23", "Pneumococcal disease", 1),
            ("ZOSTER", "Shingrix", "Shingles", 2), ("MMR", "Priorix (MMR)", "Measles, mumps, rubella", 2), ("RSV", "Arexvy (RSV)", "Respiratory syncytial virus", 1),
            ("RABIES", "Rabies vaccine", "Rabies", 4),
        ];
        var added = 0;
        foreach (var x in list)
        {
            if (await db.Vaccines.AnyAsync(v => v.Code == x.Code, ct)) continue;
            db.Vaccines.Add(new ImmVaccine { Code = x.Code, Name = x.Name, Protects = x.Protects, Doses = x.Doses });
            added++;
        }
        await db.SaveChangesAsync(ct);
        if (added > 0) await audit.WriteAsync(user, "Import", "ImmVaccine", "starter", reason: $"{added} vaccines", ct: ct);
        return added;
    }

    /// <summary>Records a vaccine given or declined, with batch and dose number.</summary>
    public async Task<(ImmRecord? Record, IReadOnlyList<string> Errors)> RecordAsync(ImmunisationInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var v = await db.Vaccines.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.VaccineId && x.IsActive, ct);
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        if (v is null) errors.Add("Choose the vaccine.");
        if (p is null) errors.Add("Choose the patient.");
        if (v is not null && (r.Dose < 1 || r.Dose > v.Doses)) errors.Add($"The dose must be 1 to {v.Doses} for {v.Name}.");
        var today = NzTime.Today(clock);
        if (r.GivenOn > today) errors.Add("The date given can't be in the future.");
        if (p is not null && r.GivenOn < p.DateOfBirth) errors.Add("The date given is before the patient's birth.");
        if (r.GivenHere)
        {
            if (string.IsNullOrWhiteSpace(r.Batch)) errors.Add("Give the batch number.");
            if (r.Expiry is { } e && e < r.GivenOn) errors.Add("That batch had expired on the day given.");
            if (r.Site is not null && !Sites.Contains(r.Site, StringComparer.Ordinal)) errors.Add("Choose where it was given.");
            if (r.GivenHere && r.GivenOn < today.AddDays(-30)) errors.Add("A vaccine given here more than 30 days ago should be recorded as given elsewhere (history).");
        }
        if (errors.Count == 0 && await db.Immunisations.AnyAsync(x => x.PatientId == r.PatientId && x.VaccineId == r.VaccineId && x.Dose == r.Dose && x.GivenOn == r.GivenOn, ct))
            errors.Add("This dose is already recorded for that day.");
        if (errors.Count > 0) return (null, errors);
        var rec = new ImmRecord
        {
            PatientId = r.PatientId,
            VaccineId = r.VaccineId,
            Dose = r.Dose,
            GivenOn = r.GivenOn,
            Batch = Trim(r.Batch, 40),
            Expiry = r.Expiry,
            Site = r.Site,
            GivenHere = r.GivenHere,
            GivenBy = Trim(r.GivenBy ?? (r.GivenHere ? user : null), 100),
            Notes = Trim(r.Notes, 500),
            Register = r.GivenHere && !p!.IsTestPatient ? RegisterStatus.NotSent : RegisterStatus.NotForRegister,
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        db.Immunisations.Add(rec);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "ImmRecord", rec.Id.ToString(), r.PatientId.ToString(), reason: $"{v!.Code} dose {r.Dose}{(r.GivenHere ? "" : " (history)")}", ct: ct);
        return (rec, []);
    }

    private static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(max, s.Trim().Length)];

    /// <summary>For a patient, or the register lists: tosend = not sent yet; rejected; all (latest 500).</summary>
    public async Task<IReadOnlyList<ImmunisationRow>> RecordsAsync(string view, Guid? patientId = null, CancellationToken ct = default)
    {
        var q = db.Immunisations.AsNoTracking();
        if (patientId is { } pid) q = q.Where(x => x.PatientId == pid);
        q = view switch { "tosend" => q.Where(x => x.Register == RegisterStatus.NotSent), "rejected" => q.Where(x => x.Register == RegisterStatus.Rejected), _ => q };
        var rows = await q.OrderByDescending(x => x.GivenOn).ThenByDescending(x => x.CreatedAt).Take(500).ToListAsync(ct);
        var vac = await db.Vaccines.AsNoTracking().ToDictionaryAsync(v => v.Id, ct);
        var pats = await Ph.PatientsAsync(patients, rows.Select(r => r.PatientId), ct);
        return rows.Select(x => new ImmunisationRow(x.Id, pats.GetValueOrDefault(x.PatientId), vac[x.VaccineId].Code, vac[x.VaccineId].Name, vac[x.VaccineId].Protects, x.Dose, vac[x.VaccineId].Doses,
            x.GivenOn, x.Batch, x.Expiry, x.Site, x.GivenHere, x.GivenBy, x.Notes, x.Register.ToString(), x.RegisterReference, x.RegisterMessage, x.SentAt)).ToList();
    }

    /// <summary>Writes doses given here and not yet sent (including ones the register rejected and were corrected) as a register file, and marks them sent.</summary>
    public async Task<(string Csv, int Count)> RegisterFileAsync(bool includeRejected, string user, CancellationToken ct = default)
    {
        var due = await db.Immunisations.Where(x => x.Register == RegisterStatus.NotSent || (includeRejected && x.Register == RegisterStatus.Rejected)).OrderBy(x => x.GivenOn).ToListAsync(ct);
        var ids = due.Select(d => d.PatientId).Distinct().ToList();
        var pats = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var vac = await db.Vaccines.AsNoTracking().ToDictionaryAsync(v => v.Id, ct);
        var sb = new StringBuilder(RegisterHeader).Append("\r\n");
        var now = clock.GetUtcNow();
        foreach (var x in due)
        {
            var p = pats[x.PatientId];
            if (p.IsTestPatient) { x.Register = RegisterStatus.NotForRegister; continue; }
            sb.Append(string.Join(',', x.Id, Ph.Csv(p.Nhi), Ph.Csv(p.NationalId), Ph.Csv(p.FamilyName), Ph.Csv(p.GivenNames), p.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                p.Sex.ToString(), vac[x.VaccineId].Code, x.Dose, x.GivenOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Ph.Csv(x.Batch),
                x.Expiry?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "", Ph.Csv(x.Site), Ph.Csv(x.GivenBy))).Append("\r\n");
            x.Register = RegisterStatus.Sent; x.SentAt = now; x.RegisterMessage = null;
        }
        await db.SaveChangesAsync(ct);
        var count = due.Count(x => x.Register == RegisterStatus.Sent && x.SentAt == now);
        if (count > 0) await audit.WriteAsync(user, "ImmRegisterFile", "ImmRecord", "file", reason: $"{count} dose(s)", ct: ct);
        return (sb.ToString(), count);
    }

    /// <summary>Reads the register's answer file (record_id,status,reference,message; status accepted or rejected).</summary>
    public async Task<RegisterResult> ReadResponseAsync(string text, string user, CancellationToken ct = default)
    {
        var rows = Ph.ReadCsv(text ?? "");
        var problems = new List<string>();
        int ok = 0, bad = 0, line = 0;
        foreach (var r in rows)
        {
            line++;
            if (line == 1 && string.Equals(r[0], "record_id", StringComparison.OrdinalIgnoreCase)) continue;
            if (r.Length < 2 || !Guid.TryParse(r[0], out var id)) { problems.Add($"Line {line}: no record id."); continue; }
            var x = await db.Immunisations.SingleOrDefaultAsync(i => i.Id == id, ct);
            if (x is null) { problems.Add($"Line {line}: record {r[0]} is not known here."); continue; }
            if (x.Register is not (RegisterStatus.Sent or RegisterStatus.Rejected)) { problems.Add($"Line {line}: record {r[0]} was not sent."); continue; }
            var status = r[1].ToLowerInvariant();
            if (status is "accepted" or "ok") { x.Register = RegisterStatus.Accepted; x.RegisterReference = Trim(r.ElementAtOrDefault(2), 60); x.RegisterMessage = null; ok++; }
            else if (status is "rejected" or "error") { x.Register = RegisterStatus.Rejected; x.RegisterMessage = Trim(r.ElementAtOrDefault(3), 300) ?? "Rejected by the register."; bad++; }
            else problems.Add($"Line {line}: status \"{r[1]}\" is not accepted or rejected.");
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ImmRegisterResponse", "ImmRecord", "file", reason: $"{ok} accepted, {bad} rejected, {problems.Count} problems", ct: ct);
        return new RegisterResult(ok, bad, problems);
    }

    /// <summary>After a rejected dose is corrected (batch, date or site), it is queued to send again.</summary>
    public async Task<IReadOnlyList<string>> CorrectAsync(Guid id, string? batch, DateOnly? givenOn, string? site, string user, CancellationToken ct = default)
    {
        var x = await db.Immunisations.SingleOrDefaultAsync(i => i.Id == id, ct);
        if (x is null) return ["That record no longer exists."];
        if (x.Register != RegisterStatus.Rejected) return ["Only a dose the register rejected is corrected here."];
        if (givenOn > NzTime.Today(clock)) return ["The date given can't be in the future."];
        if (site is not null && !Sites.Contains(site, StringComparer.Ordinal)) return ["Choose where it was given."];
        if (!string.IsNullOrWhiteSpace(batch)) x.Batch = Trim(batch, 40);
        if (givenOn is { } d) x.GivenOn = d;
        if (site is not null) x.Site = site;
        x.Register = RegisterStatus.NotSent;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "ImmRecord", x.Id.ToString(), x.PatientId.ToString(), reason: "corrected after register rejection", ct: ct);
        return [];
    }
}
