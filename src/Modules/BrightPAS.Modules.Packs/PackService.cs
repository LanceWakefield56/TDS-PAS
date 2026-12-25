using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Packs;

/// <summary>Request body for POST /api/packs/records.</summary>
public sealed record PackInput(Guid PatientId, string Pack, string Form, Dictionary<string, string>? Answers, string? Note);
/// <summary>Returned by PackService.CatalogueAsync.</summary>
public sealed record PackView(string Code, string Name, string Specialty, bool IsOn, IReadOnlyList<PackForm> Forms);

/// <summary>Surgical and clinic packs (0.72.0): fill in a pack form for a patient, work out its score and warnings, keep it in the record.</summary>
public sealed class PackService(PackDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<IReadOnlyList<PackView>> CatalogueAsync(CancellationToken ct = default)
    {
        var off = await db.Settings.AsNoTracking().Where(s => !s.IsOn).Select(s => s.Pack).ToListAsync(ct);
        return [.. PackCatalogue.Packs.Select(p => new PackView(p.Code, p.Name, p.Specialty, !off.Contains(p.Code), p.Forms))];
    }

    public async Task<IReadOnlyList<string>> SetAsync(string pack, bool isOn, string user, CancellationToken ct = default)
    {
        if (PackCatalogue.Find(pack) is null) return ["Pack not found."];
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Pack == pack, ct);
        if (s is null) db.Settings.Add(s = new PackSetting { Pack = pack });
        s.IsOn = isOn; s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, isOn ? "PackTurnedOn" : "PackTurnedOff", "PackSetting", pack, ct: ct);
        return [];
    }

    /// <summary>Saves a specialty pack form and works out its score and warnings.</summary>
    public async Task<(PackRecord? Record, IReadOnlyList<string> Errors)> SaveAsync(PackInput r, string user, CancellationToken ct = default)
    {
        var pack = PackCatalogue.Find(r.Pack ?? "");
        if (pack is null) return (null, ["Choose a pack."]);
        if (await db.Settings.AnyAsync(s => s.Pack == pack.Code && !s.IsOn, ct)) return (null, [$"The {pack.Name} pack is turned off."]);
        var form = pack.Forms.FirstOrDefault(f => string.Equals(f.Code, r.Form, StringComparison.Ordinal));
        if (form is null) return (null, ["Choose a form."]);
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        if (p is null) return (null, ["Patient not found."]);
        var answers = (r.Answers ?? []).Where(kv => form.Fields.Any(f => f.Key == kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value?.Trim() ?? "", StringComparer.Ordinal);
        var errors = PackCatalogue.Check(form, answers);
        if (errors.Count > 0) return (null, errors);
        var today = NzTime.Today(clock);
        var months = (today.Year - p.DateOfBirth.Year) * 12 + today.Month - p.DateOfBirth.Month - (today.Day < p.DateOfBirth.Day ? 1 : 0);
        var outcome = form.Work(new Answers(answers), new PackPatient(NzTime.Age(p.DateOfBirth, today), Math.Max(0, months)));
        if (outcome.Errors is { Count: > 0 }) return (null, outcome.Errors);
        var row = new PackRecord
        {
            PatientId = r.PatientId,
            Pack = pack.Code,
            Form = form.Code,
            Answers = JsonSerializer.Serialize(answers, JsonSerializerOptions.Web),
            Score = outcome.Score,
            Result = Cut(outcome.Result, 300)!,
            Warnings = Cut(string.Join(" ", outcome.Warnings), 500),
            Note = Cut(r.Note, 1000),
            At = clock.GetUtcNow(),
            By = user,
        };
        db.Records.Add(row);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "PackRecordSaved", "PackRecord", row.Id.ToString(), patientId: r.PatientId.ToString(), ct: ct);
        return (row, []);
    }

    public async Task<IReadOnlyList<PackRecord>> ForPatientAsync(Guid patientId, string? pack, CancellationToken ct = default) =>
        await db.Records.AsNoTracking().Where(x => x.PatientId == patientId && (pack == null || x.Pack == pack)).OrderByDescending(x => x.At).Take(200).ToListAsync(ct);

    /// <summary>The pack's records over the last few days, newest first (the pack's worklist).</summary>
    public async Task<IReadOnlyList<PackRecord>> RecentAsync(string pack, int days, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddDays(-Math.Clamp(days, 1, 90));
        return await db.Records.AsNoTracking().Where(x => x.Pack == pack && x.At >= since).OrderByDescending(x => x.At).Take(200).ToListAsync(ct);
    }

    private static string? Cut(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}
