using System.Globalization;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Drg;

/// <summary>Request body for POST /api/drg/versions.</summary>
public sealed record VersionInput(Guid? Id, string Code, string Name, string Country, string Currency, decimal BasePrice, bool IsActive, string? Notes, bool IsDemo = false);
/// <summary>Request body for POST /api/drg/episodes.</summary>
public sealed record EpisodeInput(Guid PatientId, string? Reference, DateOnly AdmissionDate, DateOnly DischargeDate, string Separation, string PrincipalDiagnosis, string? OtherDiagnoses, string? Procedures);
/// <summary>An episode handed over by another module (Coding).</summary>
public sealed record SourceEpisode(Guid SourceId, Guid PatientId, string Reference, DateOnly AdmissionDate, DateOnly DischargeDate, string Separation, string PrincipalDiagnosis,
    IReadOnlyList<string> OtherDiagnoses, IReadOnlyList<string> Procedures);

/// <summary>Returned by DrgService.VersionsAsync.</summary>
public sealed record VersionRow(Guid Id, string Code, string Name, string Country, string Currency, decimal BasePrice, bool IsDemo, bool IsActive, bool IsCurrent, int Groups, int Rules, string? Notes);
/// <summary>Returned by DrgService.EpisodesAsync.</summary>
public sealed record EpisodeRow(Guid Id, string Source, Guid PatientId, string Patient, string Reference, DateOnly AdmissionDate, DateOnly DischargeDate, int Los, string Sex, int AgeYears,
    string Separation, string PrincipalDiagnosis, string? OtherDiagnoses, string? Procedures, string State, string? Version, string? DrgCode, string? DrgTitle, string? Mdc, string? Band,
    decimal? Weight, decimal? Funding, string? Currency, string? Trace, string? GroupedBy, DateTimeOffset? GroupedAt);
/// <summary>Returned by DrgService.ImportGroupsAsync, DrgService.ImportRulesAsync and others.</summary>
public sealed record ImportResult(int Added, int Updated, IReadOnlyList<string> Problems);
/// <summary>Part of DrgStats.TopDrgs.</summary>
public sealed record DrgCount(string Code, string Title, int Episodes, decimal Weight, decimal Funding, decimal? AvgLos, decimal? Alos);
/// <summary>Returned by DrgService.StatsAsync.</summary>
public sealed record DrgStats(string? Version, string? Currency, int Episodes, int Grouped, int Ungroupable, int ToGroup, decimal TotalWeight, decimal? CasemixIndex, decimal Funding,
    int SameDay, int ShortStay, int LongStay, IReadOnlyList<DrgCount> TopDrgs, IReadOnlyList<KeyValuePair<string, decimal>> ByMdc);

/// <summary>DRG groupers and casemix (0.61.0, ADR 0078).</summary>
public sealed class DrgService(DrgDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Countries = ["NZ", "AU", "GB", "US"];
    public static readonly string[] Separations = ["Home", "Transfer", "Died", "Other"];

    // ------------------------------------------------------------------ versions and tables
    public async Task<DrgSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new DrgSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<VersionRow>> VersionsAsync(CancellationToken ct = default)
    {
        var current = (await SettingsAsync(ct)).ActiveVersionId;
        var groups = await db.Groups.GroupBy(g => g.VersionId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var rules = await db.Rules.GroupBy(g => g.VersionId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        return [.. (await db.Versions.AsNoTracking().OrderBy(v => v.Country).ThenBy(v => v.Code).ToListAsync(ct))
            .Select(v => new VersionRow(v.Id, v.Code, v.Name, v.Country, v.Currency, v.BasePrice, v.IsDemo, v.IsActive, v.Id == current, groups.GetValueOrDefault(v.Id), rules.GetValueOrDefault(v.Id), v.Notes))];
    }

    public async Task<(DrgVersion? Version, IReadOnlyList<string> Errors)> SaveVersionAsync(VersionInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim();
        if (code.Length is < 1 or > 30) errors.Add("Enter the version code, e.g. AR-DRG 11.0.");
        if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Length > 150) errors.Add("Enter the version name.");
        if (!Countries.Contains(r.Country, StringComparer.Ordinal)) errors.Add("Choose the country.");
        var currency = (r.Currency ?? "").Trim().ToUpperInvariant();
        if (currency.Length != 3 || !currency.All(char.IsAsciiLetterUpper)) errors.Add("Enter the currency as three letters, e.g. AUD.");
        if (r.BasePrice is <= 0 or > 1_000_000) errors.Add("Enter the price for one cost weight.");
        if (await db.Versions.AnyAsync(v => v.Code == code && v.Id != r.Id, ct)) errors.Add("That version code is already used.");
        if (errors.Count > 0) return (null, errors);
        var v = r.Id is Guid id ? await db.Versions.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && v is null) return (null, ["That version no longer exists."]);
        if (v is null) db.Versions.Add(v = new DrgVersion { Code = code, Name = r.Name.Trim(), Country = r.Country, Currency = currency });
        (v.Code, v.Name, v.Country, v.Currency, v.BasePrice, v.IsActive, v.Notes, v.IsDemo) = (code, r.Name.Trim(), r.Country, currency, r.BasePrice, r.IsActive, Trim(r.Notes, 1000), r.IsDemo);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "DrgVersion", v.Id.ToString(), reason: $"{v.Code} {v.Currency} {v.BasePrice}", ct: ct);
        return (v, []);
    }

    public async Task<IReadOnlyList<string>> UseVersionAsync(Guid versionId, string user, CancellationToken ct = default)
    {
        var v = await db.Versions.SingleOrDefaultAsync(x => x.Id == versionId, ct);
        if (v is null || !v.IsActive) return ["Choose a version in use."];
        if (!await db.Groups.AnyAsync(g => g.VersionId == versionId, ct) || !await db.Rules.AnyAsync(g => g.VersionId == versionId, ct))
            return ["Load the DRG table and the grouping rules for that version first."];
        var s = await SettingsAsync(ct);
        (s.ActiveVersionId, s.UpdatedAt, s.UpdatedBy) = (versionId, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "DrgSettings", "1", reason: $"grouper {v.Code}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<DrgGroup>> GroupsAsync(Guid versionId, CancellationToken ct = default) =>
        await db.Groups.AsNoTracking().Where(g => g.VersionId == versionId).OrderBy(g => g.Code).ToListAsync(ct);
    public async Task<IReadOnlyList<DrgRule>> RulesAsync(Guid versionId, CancellationToken ct = default) =>
        await db.Rules.AsNoTracking().Where(g => g.VersionId == versionId).OrderBy(g => g.Sequence).ToListAsync(ct);

    /// <summary>DRG table CSV: code,title,mdc,weight,same-day weight,average stay,low trim,high trim,per diem. Replaces the version's table.</summary>
    public async Task<ImportResult> ImportGroupsAsync(Guid versionId, string csv, string user, CancellationToken ct = default)
    {
        if (!await db.Versions.AnyAsync(v => v.Id == versionId, ct)) return new(0, 0, ["Choose the version."]);
        var problems = new List<string>();
        var list = new List<DrgGroup>();
        foreach (var (n, f) in Rows(csv))
        {
            if (f.Length < 9) { problems.Add($"Line {n}: needs 9 columns (code, title, MDC, weight, same-day weight, average stay, low trim, high trim, per diem)."); continue; }
            var code = f[0].Trim().ToUpperInvariant();
            if (code.Length is < 1 or > 10) { problems.Add($"Line {n}: the DRG code is missing or too long."); continue; }
            if (!Dec(f[3], out var w) || w <= 0) { problems.Add($"Line {n}: {code} needs a weight above 0."); continue; }
            decimal? sd = null;
            if (f[4].Trim().Length > 0) { if (!Dec(f[4], out var s) || s <= 0) { problems.Add($"Line {n}: {code} same-day weight is not a number."); continue; } sd = s; }
            if (!Dec(f[5], out var alos) || alos < 0 || !int.TryParse(f[6].Trim(), CultureInfo.InvariantCulture, out var lo) || !int.TryParse(f[7].Trim(), CultureInfo.InvariantCulture, out var hi)
                || !Dec(f[8], out var pd) || lo < 0 || hi < 0 || pd < 0) { problems.Add($"Line {n}: {code} average stay, trim points and per diem must be numbers."); continue; }
            if (hi > 0 && hi < lo) { problems.Add($"Line {n}: {code} high trim point is below the low trim point."); continue; }
            if (list.Any(g => g.Code == code)) { problems.Add($"Line {n}: {code} is listed twice."); continue; }
            list.Add(new DrgGroup { VersionId = versionId, Code = code, Title = Cut(f[1].Trim(), 200), Mdc = Trim(f[2], 10), Weight = w, SameDayWeight = sd, Alos = alos, LowTrim = lo, HighTrim = hi, PerDiem = pd });
        }
        if (list.Count == 0) return new(0, 0, problems.Count > 0 ? problems : ["The file has no DRGs."]);
        var old = await db.Groups.Where(g => g.VersionId == versionId).ToListAsync(ct);
        db.Groups.RemoveRange(old);
        await db.SaveChangesAsync(ct);
        db.Groups.AddRange(list);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Import", "DrgGroup", versionId.ToString(), reason: $"{list.Count} DRGs (was {old.Count}); {problems.Count} lines skipped", ct: ct);
        return new(list.Count, old.Count, problems);
    }

    /// <summary>Rules CSV: sequence,DRG,principal diagnoses,procedures,complications,minimum complications,age from,age to (lists separated by ; or spaces).</summary>
    public async Task<ImportResult> ImportRulesAsync(Guid versionId, string csv, string user, CancellationToken ct = default)
    {
        if (!await db.Versions.AnyAsync(v => v.Id == versionId, ct)) return new(0, 0, ["Choose the version."]);
        var codes = (await db.Groups.Where(g => g.VersionId == versionId).Select(g => g.Code).ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);
        if (codes.Count == 0) return new(0, 0, ["Load the DRG table for this version first."]);
        var problems = new List<string>();
        var list = new List<DrgRule>();
        foreach (var (n, f) in Rows(csv))
        {
            if (f.Length < 6) { problems.Add($"Line {n}: needs at least 6 columns (sequence, DRG, diagnoses, procedures, complications, minimum complications)."); continue; }
            if (!int.TryParse(f[0].Trim(), CultureInfo.InvariantCulture, out var seq) || seq < 1) { problems.Add($"Line {n}: sequence must be a whole number."); continue; }
            var drg = f[1].Trim().ToUpperInvariant();
            if (!codes.Contains(drg)) { problems.Add($"Line {n}: {drg} is not in the DRG table."); continue; }
            if (!int.TryParse(f[5].Trim().Length == 0 ? "0" : f[5].Trim(), CultureInfo.InvariantCulture, out var min) || min < 0) { problems.Add($"Line {n}: minimum complications must be 0 or more."); continue; }
            int? from = null, to = null;
            if (f.Length > 6 && f[6].Trim().Length > 0) { if (!int.TryParse(f[6].Trim(), CultureInfo.InvariantCulture, out var a)) { problems.Add($"Line {n}: age from is not a number."); continue; } from = a; }
            if (f.Length > 7 && f[7].Trim().Length > 0) { if (!int.TryParse(f[7].Trim(), CultureInfo.InvariantCulture, out var a)) { problems.Add($"Line {n}: age to is not a number."); continue; } to = a; }
            if (min > 0 && Grouper.Codes(f[4]).Count == 0) { problems.Add($"Line {n}: list the complication codes when a minimum is set."); continue; }
            list.Add(new DrgRule { VersionId = versionId, Sequence = seq, DrgCode = drg, Diagnoses = Join(f[2]), Procedures = Join(f[3]), Complications = Join(f[4]), MinComplications = min, AgeFrom = from, AgeTo = to });
        }
        if (list.Count == 0) return new(0, 0, problems.Count > 0 ? problems : ["The file has no rules."]);
        var old = await db.Rules.Where(g => g.VersionId == versionId).ToListAsync(ct);
        db.Rules.RemoveRange(old);
        db.Rules.AddRange(list);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Import", "DrgRule", versionId.ToString(), reason: $"{list.Count} rules (was {old.Count}); {problems.Count} lines skipped", ct: ct);
        return new(list.Count, old.Count, problems);
    }

    // ------------------------------------------------------------------ episodes
    public async Task<(DrgEpisode? Episode, IReadOnlyList<string> Errors)> AddEpisodeAsync(EpisodeInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        if (p is null || p.MergedIntoId is not null) errors.Add("Choose the patient.");
        errors.AddRange(CheckEpisode(r.AdmissionDate, r.DischargeDate, r.Separation, r.PrincipalDiagnosis, r.OtherDiagnoses, r.Procedures));
        if (errors.Count > 0) return (null, errors);
        var e = NewEpisode("manual", null, p!, string.IsNullOrWhiteSpace(r.Reference) ? $"{p!.Mrn}-{r.AdmissionDate:yyyyMMdd}" : Cut(r.Reference.Trim(), 40), r.AdmissionDate, r.DischargeDate,
            r.Separation, r.PrincipalDiagnosis, Grouper.Codes(r.OtherDiagnoses), Grouper.Codes(r.Procedures), user);
        db.Episodes.Add(e);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "DrgEpisode", e.Id.ToString(), r.PatientId.ToString(), reason: e.Reference, ct: ct);
        await GroupOneAsync(e.Id, user, ct);
        return (e, []);
    }

    /// <summary>Adds (or refreshes, when not grouped externally) episodes from Coding.</summary>
    public async Task<ImportResult> AddFromSourceAsync(IEnumerable<SourceEpisode> source, string user, CancellationToken ct = default)
    {
        int added = 0, updated = 0;
        var problems = new List<string>();
        foreach (var s in source)
        {
            var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == s.PatientId, ct);
            if (p is null) continue;
            var errs = CheckEpisode(s.AdmissionDate, s.DischargeDate, s.Separation, s.PrincipalDiagnosis, null, null);
            if (errs.Count > 0) { problems.Add($"{s.Reference}: {errs[0]}"); continue; }
            var e = await db.Episodes.SingleOrDefaultAsync(x => x.SourceId == s.SourceId, ct);
            if (e is null)
            {
                db.Episodes.Add(NewEpisode("coding", s.SourceId, p, Cut(s.Reference, 40), s.AdmissionDate, s.DischargeDate, s.Separation, s.PrincipalDiagnosis, s.OtherDiagnoses, s.Procedures, user));
                added++;
            }
            else if (e.GroupedBy != "external")
            {
                var other = Join(string.Join(';', s.OtherDiagnoses));
                var procs = Join(string.Join(';', s.Procedures));
                var pdx = Grouper.Norm(s.PrincipalDiagnosis);
                if (e.PrincipalDiagnosis == pdx && e.OtherDiagnoses == other && e.Procedures == procs && e.AdmissionDate == s.AdmissionDate && e.DischargeDate == s.DischargeDate) continue;
                (e.PrincipalDiagnosis, e.OtherDiagnoses, e.Procedures, e.AdmissionDate, e.DischargeDate, e.Separation, e.State) = (pdx, other, procs, s.AdmissionDate, s.DischargeDate, s.Separation, EpisodeState.ToGroup);
                updated++;
            }
        }
        await db.SaveChangesAsync(ct);
        if (added + updated > 0) await audit.WriteAsync(user, "Import", "DrgEpisode", "coding", reason: $"{added} added, {updated} updated from coding", ct: ct);
        return new(added, updated, problems);
    }

    public async Task<IReadOnlyList<string>> RemoveEpisodeAsync(Guid id, string user, CancellationToken ct = default)
    {
        var e = await db.Episodes.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return ["That episode no longer exists."];
        if (e.Source == "coding") return ["Episodes from coding are changed in Coding."];
        db.Episodes.Remove(e);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Delete", "DrgEpisode", id.ToString(), e.PatientId.ToString(), reason: e.Reference, ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ grouping
    public async Task<(int Grouped, int Ungroupable, IReadOnlyList<string> Errors)> GroupAllAsync(bool regroup, string user, CancellationToken ct = default)
    {
        var (v, rules, groups, err) = await CurrentAsync(ct);
        if (v is null) return (0, 0, [err!]);
        var list = await db.Episodes.Where(e => regroup ? e.GroupedBy != "external" : e.State == EpisodeState.ToGroup).ToListAsync(ct);
        int ok = 0, bad = 0;
        var now = clock.GetUtcNow();
        foreach (var e in list) { if (Apply(e, v, rules, groups, user, now)) ok++; else bad++; }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Group", "DrgEpisode", v.Code, reason: $"{ok} grouped, {bad} ungroupable{(regroup ? " (regroup)" : "")}", ct: ct);
        return (ok, bad, []);
    }

    public async Task<IReadOnlyList<string>> GroupOneAsync(Guid id, string user, CancellationToken ct = default)
    {
        var (v, rules, groups, err) = await CurrentAsync(ct);
        if (v is null) return [err!];
        var e = await db.Episodes.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return ["That episode no longer exists."];
        Apply(e, v, rules, groups, user, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return [];
    }

    /// <summary>Works out the DRG for an episode without saving (used by tests and the "Try" box).</summary>
    public async Task<GroupResult?> TryAsync(GroupInput input, CancellationToken ct = default)
    {
        var (v, rules, groups, _) = await CurrentAsync(ct);
        return v is null ? null : Grouper.Group(input, rules, groups, v.BasePrice);
    }

    private static bool Apply(DrgEpisode e, DrgVersion v, IReadOnlyList<DrgRule> rules, IReadOnlyDictionary<string, DrgGroup> groups, string user, DateTimeOffset now)
    {
        var r = Grouper.Group(new GroupInput(e.Sex, e.AgeYears, e.AdmissionDate, e.DischargeDate, e.PrincipalDiagnosis, Grouper.Codes(e.OtherDiagnoses), Grouper.Codes(e.Procedures)), rules, groups, v.BasePrice);
        (e.VersionId, e.Los, e.DrgCode, e.DrgTitle, e.Mdc, e.Band, e.Weight, e.Funding, e.Trace, e.GroupedBy, e.GroupedAt) =
            (v.Id, r.Los, r.DrgCode, r.Title, r.Mdc, r.Band, r.Weight, r.Funding, Cut(r.Trace, 1000), user, now);
        e.State = r.Grouped ? EpisodeState.Grouped : EpisodeState.Ungroupable;
        return r.Grouped;
    }

    private async Task<(DrgVersion? V, IReadOnlyList<DrgRule> Rules, IReadOnlyDictionary<string, DrgGroup> Groups, string? Error)> CurrentAsync(CancellationToken ct)
    {
        var s = await SettingsAsync(ct);
        var v = s.ActiveVersionId is Guid id ? await db.Versions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (v is null) return (null, [], new Dictionary<string, DrgGroup>(), "Choose the grouper version to use first (Tables › Use this version).");
        var rules = await RulesAsync(v.Id, ct);
        var groups = (await GroupsAsync(v.Id, ct)).ToDictionary(g => g.Code, StringComparer.Ordinal);
        return (v, rules, groups, null);
    }

    // ------------------------------------------------------------------ official grouper files
    public const string ExportHeader = "episode,sex,age,admission,discharge,los,separation,principal,other_diagnoses,procedures";

    /// <summary>Episodes for an official grouper program (one line each; code lists separated by ;).</summary>
    public async Task<(string Csv, int Count)> ExportAsync(bool onlyToGroup, CancellationToken ct = default)
    {
        var list = await db.Episodes.AsNoTracking().Where(e => !onlyToGroup || e.State != EpisodeState.Grouped).OrderBy(e => e.DischargeDate).ThenBy(e => e.Reference).ToListAsync(ct);
        var sb = new StringBuilder(ExportHeader).Append("\r\n");
        foreach (var e in list)
            sb.Append(CultureInfo.InvariantCulture, $"{Safe(e.Reference)},{e.Sex},{e.AgeYears},{e.AdmissionDate:yyyy-MM-dd},{e.DischargeDate:yyyy-MM-dd},{Grouper.Los(e.AdmissionDate, e.DischargeDate)},{e.Separation},{e.PrincipalDiagnosis},{e.OtherDiagnoses},{e.Procedures}\r\n");
        return (sb.ToString(), list.Count);
    }

    /// <summary>Results from an official grouper: episode,DRG[,weight]. A missing weight is worked out from the current version's table.</summary>
    public async Task<ImportResult> ImportResultsAsync(string csv, string user, CancellationToken ct = default)
    {
        var (v, _, groups, err) = await CurrentAsync(ct);
        if (v is null) return new(0, 0, [err!]);
        var problems = new List<string>();
        var updated = 0;
        var now = clock.GetUtcNow();
        foreach (var (n, f) in Rows(csv))
        {
            if (f.Length < 2) { problems.Add($"Line {n}: needs the episode and the DRG."); continue; }
            var reference = f[0].Trim();
            var e = await db.Episodes.FirstOrDefaultAsync(x => x.Reference == reference, ct);
            if (e is null) { problems.Add($"Line {n}: episode {reference} not found."); continue; }
            var code = f[1].Trim().ToUpperInvariant();
            groups.TryGetValue(code, out var g);
            decimal w;
            var los = Grouper.Los(e.AdmissionDate, e.DischargeDate);
            if (f.Length > 2 && f[2].Trim().Length > 0) { if (!Dec(f[2], out w) || w < 0) { problems.Add($"Line {n}: the weight is not a number."); continue; } }
            else if (g is null) { problems.Add($"Line {n}: {code} is not in the {v.Code} table and no weight was given."); continue; }
            else w = Grouper.Group(new GroupInput(e.Sex, e.AgeYears, e.AdmissionDate, e.DischargeDate, e.PrincipalDiagnosis, [], []),
                [new DrgRule { DrgCode = code, Sequence = 1 }], groups, v.BasePrice).Weight ?? g.Weight;
            (e.VersionId, e.DrgCode, e.DrgTitle, e.Mdc, e.Los, e.Weight, e.Funding, e.State, e.GroupedBy, e.GroupedAt) =
                (v.Id, code, g?.Title ?? (f.Length > 3 ? Cut(f[3].Trim(), 200) : null), g?.Mdc, los, w, Math.Round(w * v.BasePrice, 2, MidpointRounding.AwayFromZero), EpisodeState.Grouped, "external", now);
            e.Band = g is null ? null : los == 0 && g.SameDayWeight is not null ? StayBand.SameDay : g.LowTrim > 0 && los < g.LowTrim ? StayBand.ShortStay : g.HighTrim > 0 && los > g.HighTrim ? StayBand.LongStay : StayBand.Inlier;
            e.Trace = $"From the official grouper file ({v.Code}).";
            updated++;
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Import", "DrgEpisode", "grouper-results", reason: $"{updated} results; {problems.Count} problems", ct: ct);
        return new(0, updated, problems);
    }

    // ------------------------------------------------------------------ lists and figures
    public async Task<IReadOnlyList<EpisodeRow>> EpisodesAsync(string view, DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        var q = db.Episodes.AsNoTracking().AsQueryable();
        q = view switch
        {
            "togroup" => q.Where(e => e.State == EpisodeState.ToGroup),
            "ungroupable" => q.Where(e => e.State == EpisodeState.Ungroupable),
            "grouped" => q.Where(e => e.State == EpisodeState.Grouped),
            "outliers" => q.Where(e => e.Band == StayBand.LongStay || e.Band == StayBand.ShortStay),
            _ => q,
        };
        if (from is DateOnly f) q = q.Where(e => e.DischargeDate >= f);
        if (to is DateOnly t) q = q.Where(e => e.DischargeDate <= t);
        var list = await q.OrderByDescending(e => e.DischargeDate).ThenBy(e => e.Reference).Take(500).ToListAsync(ct);
        var names = await NamesAsync(list.Select(e => e.PatientId), ct);
        var versions = await db.Versions.AsNoTracking().ToDictionaryAsync(v => v.Id, ct);
        return [.. list.Select(e =>
        {
            var v = e.VersionId is Guid id && versions.TryGetValue(id, out var x) ? x : null;
            return new EpisodeRow(e.Id, e.Source, e.PatientId, names.GetValueOrDefault(e.PatientId, "?"), e.Reference, e.AdmissionDate, e.DischargeDate, Grouper.Los(e.AdmissionDate, e.DischargeDate),
                e.Sex, e.AgeYears, e.Separation, e.PrincipalDiagnosis, e.OtherDiagnoses, e.Procedures, e.State.ToString(), v?.Code, e.DrgCode, e.DrgTitle, e.Mdc, e.Band?.ToString(),
                e.Weight, e.Funding, v?.Currency, e.Trace, e.GroupedBy, e.GroupedAt);
        })];
    }

    public async Task<DrgStats> StatsAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var v = s.ActiveVersionId is Guid id ? await db.Versions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        var q = db.Episodes.AsNoTracking().AsQueryable();
        if (from is DateOnly f) q = q.Where(e => e.DischargeDate >= f);
        if (to is DateOnly t) q = q.Where(e => e.DischargeDate <= t);
        var all = await q.ToListAsync(ct);
        var grouped = all.Where(e => e.State == EpisodeState.Grouped && (v is null || e.VersionId == v.Id)).ToList();
        var total = grouped.Sum(e => e.Weight ?? 0);
        var alos = v is null ? new Dictionary<string, decimal>() : await db.Groups.AsNoTracking().Where(g => g.VersionId == v.Id).ToDictionaryAsync(g => g.Code, g => g.Alos, ct);
        var top = grouped.GroupBy(e => e.DrgCode!).Select(g => new DrgCount(g.Key, g.First().DrgTitle ?? "", g.Count(), g.Sum(e => e.Weight ?? 0), g.Sum(e => e.Funding ?? 0),
                Math.Round((decimal)g.Average(e => e.Los), 1), alos.TryGetValue(g.Key, out var a) ? a : null))
            .OrderByDescending(x => x.Weight).ThenBy(x => x.Code, StringComparer.Ordinal).Take(15).ToList();
        var byMdc = grouped.GroupBy(e => e.Mdc ?? "–").Select(g => new KeyValuePair<string, decimal>(g.Key, g.Sum(e => e.Weight ?? 0))).OrderByDescending(x => x.Value).ToList();
        return new DrgStats(v?.Code, v?.Currency, all.Count, grouped.Count, all.Count(e => e.State == EpisodeState.Ungroupable), all.Count(e => e.State == EpisodeState.ToGroup),
            total, grouped.Count == 0 ? null : Math.Round(total / grouped.Count, 4), grouped.Sum(e => e.Funding ?? 0),
            grouped.Count(e => e.Band == StayBand.SameDay), grouped.Count(e => e.Band == StayBand.ShortStay), grouped.Count(e => e.Band == StayBand.LongStay), top, byMdc);
    }

    public async Task<int> MergeAsync(Guid survivorId, Guid duplicateId, CancellationToken ct = default) =>
        await db.Episodes.Where(c => c.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(c => c.PatientId, survivorId), ct);

    // ------------------------------------------------------------------ helpers
    private DrgEpisode NewEpisode(string source, Guid? sourceId, Patient p, string reference, DateOnly admitted, DateOnly discharged, string separation, string pdx,
        IReadOnlyList<string> other, IReadOnlyList<string> procs, string user) => new()
        {
            Source = source,
            SourceId = sourceId,
            PatientId = p.Id,
            Reference = reference,
            AdmissionDate = admitted,
            DischargeDate = discharged,
            Sex = p.Sex switch { BirthSex.Female => "F", BirthSex.Male => "M", _ => "U" },
            AgeYears = NzTime.Age(p.DateOfBirth, admitted),
            Separation = separation,
            PrincipalDiagnosis = Grouper.Norm(pdx),
            OtherDiagnoses = Join(string.Join(';', other)),
            Procedures = Join(string.Join(';', procs)),
            Los = Grouper.Los(admitted, discharged),
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };

    private List<string> CheckEpisode(DateOnly admitted, DateOnly discharged, string separation, string pdx, string? other, string? procs)
    {
        var errors = new List<string>();
        if (discharged < admitted) errors.Add("The discharge date is before the admission date.");
        if (discharged > NzTime.Today(clock)) errors.Add("The discharge date cannot be in the future.");
        if (!Separations.Contains(separation, StringComparer.Ordinal)) errors.Add("Choose how the stay ended.");
        var p = Grouper.Norm(pdx);
        if (p.Length is < 3 or > 8 || !char.IsAsciiLetter(p[0])) errors.Add("Enter the principal diagnosis (ICD-10 code).");
        if (Grouper.Codes(other).Count > 30) errors.Add("Up to 30 other diagnoses.");
        if (Grouper.Codes(procs).Count > 30) errors.Add("Up to 30 procedures.");
        return errors;
    }

    private async Task<Dictionary<Guid, string>> NamesAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        return (await patients.Patients.AsNoTracking().Where(p => list.Contains(p.Id)).Select(p => new { p.Id, p.FamilyName, p.GivenNames }).ToListAsync(ct))
            .ToDictionary(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}");
    }

    /// <summary>Lines of a CSV with their line numbers, skipping blanks and a header line.</summary>
    private static IEnumerable<(int Line, string[] Fields)> Rows(string csv)
    {
        var lines = (csv ?? "").Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var l = lines[i].Trim();
            if (l.Length == 0 || l.StartsWith('#')) continue;
            var f = l.Split(',');
            if (i == 0 && !f[0].Trim().Any(char.IsDigit) && f.Length > 1 && f[0].Trim().ToLowerInvariant() is "code" or "drg" or "sequence" or "episode") continue;
            yield return (i + 1, f);
        }
    }

    private static bool Dec(string s, out decimal d) => decimal.TryParse(s.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d);
    private static string? Join(string? list) { var c = Grouper.Codes(list); return c.Count == 0 ? null : Cut(string.Join(';', c), 400); }
    private static string Safe(string s) => s.Replace(",", " ", StringComparison.Ordinal);
    private static string Cut(string s, int max) => s.Length > max ? s[..max] : s;
    private static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : Cut(s.Trim(), max);
}
