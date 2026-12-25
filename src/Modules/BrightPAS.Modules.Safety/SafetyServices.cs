using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Theatre;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Safety;

/// <summary>Small helpers for this project: trimmed text, reference numbers, patient names and CSV lines.</summary>
internal static class Sf
{
    public static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(s.Trim().Length, max)];
    public static string Num(string prefix, int n) => prefix + n.ToString("D6", CultureInfo.InvariantCulture);
    public static string Name(Patient p) => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}";

    public static List<string> Csv(string line)
    {
        var cells = new List<string>(); var sb = new StringBuilder(); var q = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (q) { if (ch == '"') { if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = false; } else sb.Append(ch); }
            else if (ch == '"') q = true;
            else if (ch == ',') { cells.Add(sb.ToString().Trim()); sb.Clear(); }
            else sb.Append(ch);
        }
        cells.Add(sb.ToString().Trim());
        return cells;
    }

    public static IEnumerable<(int Line, List<string> Cells)> Rows(string csv, string firstHeaderCell)
    {
        var n = 0;
        foreach (var raw in csv.Replace("\r", "").Split('\n'))
        {
            n++;
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var cells = Csv(raw);
            if (n == 1 && cells[0].Equals(firstHeaderCell, StringComparison.OrdinalIgnoreCase)) continue;
            yield return (n, cells);
        }
    }

    /// <summary>The first word of a medicine name, lower case – enough to match "Metformin 500 mg tablets" with "metformin".</summary>
    public static string MedKey(string medicine)
    {
        var w = medicine.Trim().Split([' ', '\t', '(', ','], StringSplitOptions.RemoveEmptyEntries);
        return w.Length == 0 ? "" : w[0].ToLowerInvariant();
    }
}

// ================================================================== medicines reconciliation
/// <summary>Request body for POST /api/medrec/homemeds.</summary>
public sealed record HomeMedEdit(Guid? Id, Guid PatientId, string Medicine, string? Dose, string? Route, string? Frequency, MedSource Source, DateOnly? LastTaken, string? Notes, bool IsActive = true);
/// <summary>Part of RecSubmit.Items.</summary>
public sealed record RecItemSubmit(Guid? HomeMedId, string Medicine, string? Dose, RecDecision Decision, string? Reason);
/// <summary>Request body for POST /api/medrec/reconcile.</summary>
public sealed record RecSubmit(Guid PatientId, RecStage Stage, IReadOnlyList<string> SourcesChecked, string? Notes, IReadOnlyList<RecItemSubmit> Items);
/// <summary>Part of RecSummary.Items.</summary>
public sealed record RecItemView(string Medicine, string? Dose, string Decision, string? Reason);
/// <summary>Returned by MedRecService.Summary.</summary>
public sealed record RecSummary(Guid Id, string Stage, string SourcesChecked, string? Notes, DateTimeOffset CompletedAt, string CompletedBy, IReadOnlyList<RecItemView> Items);
/// <summary>Returned by MedRecService.ViewAsync.</summary>
public sealed record MedRecView(Guid PatientId, IReadOnlyList<HomeMed> HomeMeds, IReadOnlyList<string> Charted, IReadOnlyList<string> Gaps, RecSummary? Admission, RecSummary? Discharge);
/// <summary>Returned by MedRecService.ImportAsync.</summary>
public sealed record MedRecImportResult(int Added, IReadOnlyList<string> Errors);
/// <summary>Returned by MedRecService.ReportAsync.</summary>
public sealed record MedRecReport(int Admissions, int Discharges, int Changed, int Stopped, int Withheld, int New, int SingleSource);

/// <summary>The medicines charted for an inpatient now (the web host reads prescribing orders).</summary>
public interface IChartedMedicines { Task<IReadOnlyList<string>> ForPatientAsync(Guid patientId, CancellationToken ct = default); }
/// <summary>Used when no medicine chart is installed: nothing is charted.</summary>
public sealed class NoChartedMedicines : IChartedMedicines { public Task<IReadOnlyList<string>> ForPatientAsync(Guid patientId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>([]); }

/// <summary>
/// Home medicines reconciliation (0.84.0, ADR 0101). The home list is built from at least one source (best practice is two); on admission
/// and on discharge every active home medicine gets a decision (continue, change, withhold, stop), and a change, hold or stop needs a reason.
/// Gaps against the medicines charted are shown, never fixed automatically. A discharge reconciliation updates the home list.
/// </summary>
public sealed class MedRecService(MrecDbContext db, PatientsDbContext patients, IChartedMedicines charted, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] SourceNames = ["Patient", "Whānau or carer", "GP practice", "Community pharmacy", "National record (NZePS)", "Medicines brought in", "Other"];

    public async Task<IReadOnlyList<HomeMed>> HomeMedsAsync(Guid patientId, CancellationToken ct = default) =>
        await db.HomeMeds.AsNoTracking().Where(m => m.PatientId == patientId).OrderByDescending(m => m.IsActive).ThenBy(m => m.Medicine).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> SaveHomeMedAsync(HomeMedEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.Medicine)) return ["Give the medicine."];
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) return ["Choose a patient."];
        if (e.LastTaken is { } lt && lt > NzTime.Today(clock)) return ["The last dose can't be in the future."];
        var m = e.Id is { } id ? await db.HomeMeds.FirstOrDefaultAsync(x => x.Id == id && x.PatientId == e.PatientId, ct) : null;
        if (e.Id is not null && m is null) return ["That medicine is not on this patient's list."];
        if (m is null) db.HomeMeds.Add(m = new HomeMed { PatientId = e.PatientId, Medicine = "", RecordedBy = user });
        m.Medicine = e.Medicine.Trim(); m.Dose = Sf.Trim(e.Dose, 200); m.Route = Sf.Trim(e.Route, 100); m.Frequency = Sf.Trim(e.Frequency, 100);
        m.Source = e.Source; m.LastTaken = e.LastTaken; m.Notes = Sf.Trim(e.Notes, 1000); m.IsActive = e.IsActive;
        m.RecordedAt = clock.GetUtcNow(); m.RecordedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "HomeMed", m.Id.ToString(), e.PatientId.ToString(), m.Medicine, ct: ct);
        return [];
    }

    /// <summary>Home medicines from a file (pharmacy dispensing history or a GP list): patient MRN or NHI, medicine, dose, route, frequency, source, last taken (yyyy-MM-dd).</summary>
    public async Task<MedRecImportResult> ImportAsync(string csv, string user, CancellationToken ct = default)
    {
        var errors = new List<string>(); var added = 0;
        foreach (var (line, c) in Sf.Rows(csv, "patient"))
        {
            if (c.Count < 2 || string.IsNullOrWhiteSpace(c[0]) || string.IsNullOrWhiteSpace(c[1])) { errors.Add($"Line {line}: give the patient and the medicine."); continue; }
            var key = c[0].Trim().ToUpperInvariant();
            var p = await patients.Patients.AsNoTracking().FirstOrDefaultAsync(x => x.Mrn == key || x.Nhi == key, ct);
            if (p is null) { errors.Add($"Line {line}: no patient {key}."); continue; }
            var source = MedSource.Pharmacy;
            if (c.Count > 5 && !string.IsNullOrWhiteSpace(c[5]) && !Enum.TryParse(c[5].Replace(" ", ""), true, out source)) { errors.Add($"Line {line}: unknown source '{c[5]}'."); continue; }
            DateOnly? last = null;
            if (c.Count > 6 && !string.IsNullOrWhiteSpace(c[6]))
            {
                if (!DateOnly.TryParseExact(c[6], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) { errors.Add($"Line {line}: last taken must be yyyy-MM-dd."); continue; }
                last = d;
            }
            var med = c[1].Trim();
            if (await db.HomeMeds.AnyAsync(m => m.PatientId == p.Id && m.IsActive && m.Medicine == med, ct)) continue;
            var r = await SaveHomeMedAsync(new HomeMedEdit(null, p.Id, med, c.ElementAtOrDefault(2), c.ElementAtOrDefault(3), c.ElementAtOrDefault(4), source, last, "From file"), user, ct);
            if (r.Count > 0) errors.Add($"Line {line}: {r[0]}"); else added++;
        }
        return new(added, errors);
    }

    public async Task<MedRecView?> ViewAsync(Guid patientId, CancellationToken ct = default)
    {
        if (!await patients.Patients.AnyAsync(p => p.Id == patientId, ct)) return null;
        var home = await HomeMedsAsync(patientId, ct);
        var onChart = await charted.ForPatientAsync(patientId, ct);
        var adm = await LatestAsync(patientId, RecStage.Admission, ct);
        var dis = await LatestAsync(patientId, RecStage.Discharge, ct);
        return new(patientId, home, onChart, Gaps(home, onChart, adm), adm is null ? null : Summary(adm), dis is null ? null : Summary(dis));
    }

    /// <summary>What still needs a look: no admission reconciliation, medicines to continue that aren't charted, and charted medicines not on the home list.</summary>
    public static IReadOnlyList<string> Gaps(IReadOnlyList<HomeMed> home, IReadOnlyList<string> onChart, Reconciliation? admission)
    {
        var gaps = new List<string>();
        var active = home.Where(h => h.IsActive).ToList();
        if (admission is null) { if (active.Count > 0 || onChart.Count > 0) gaps.Add("Not yet reconciled on admission."); }
        else
        {
            foreach (var h in active.Where(h => admission.Items.All(i => i.HomeMedId != h.Id)))
                gaps.Add($"{h.Medicine}: added after the admission check – no decision yet.");
        }
        if (onChart.Count == 0) return gaps;
        var chartKeys = onChart.Select(Sf.MedKey).ToHashSet(StringComparer.Ordinal);
        if (admission is not null)
            foreach (var i in admission.Items.Where(i => i.Decision is RecDecision.Continue or RecDecision.Change && !chartKeys.Contains(Sf.MedKey(i.Medicine))))
                gaps.Add($"{i.Medicine}: to {(i.Decision == RecDecision.Change ? "change" : "continue")}, but not charted.");
        var homeKeys = active.Select(h => Sf.MedKey(h.Medicine)).Concat(admission?.Items.Select(i => Sf.MedKey(i.Medicine)) ?? []).ToHashSet(StringComparer.Ordinal);
        foreach (var c in onChart.Where(c => !homeKeys.Contains(Sf.MedKey(c))).Distinct(StringComparer.OrdinalIgnoreCase))
            gaps.Add($"{c}: charted but not on the home list – new medicine?");
        foreach (var i in (admission?.Items ?? []).Where(i => i.Decision is RecDecision.Stop or RecDecision.Withhold && chartKeys.Contains(Sf.MedKey(i.Medicine))))
            gaps.Add($"{i.Medicine}: marked {(i.Decision == RecDecision.Stop ? "stop" : "withhold")}, but still charted.");
        return gaps;
    }

    private async Task<Reconciliation?> LatestAsync(Guid patientId, RecStage stage, CancellationToken ct) =>
        await db.Reconciliations.AsNoTracking().Include(r => r.Items).Where(r => r.PatientId == patientId && r.Stage == stage).OrderByDescending(r => r.CompletedAt).FirstOrDefaultAsync(ct);

    private static RecSummary Summary(Reconciliation r) => new(r.Id, r.Stage.ToString(), r.SourcesChecked, r.Notes, r.CompletedAt, r.CompletedBy,
        r.Items.OrderBy(i => i.Decision).ThenBy(i => i.Medicine).Select(i => new RecItemView(i.Medicine, i.Dose, i.Decision.ToString(), i.Reason)).ToList());

    /// <summary>Finishes a medicines reconciliation. At least the needed sources must be checked and every home medicine must have a decision.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> CompleteAsync(RecSubmit s, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == s.PatientId, ct)) return (null, ["Choose a patient."]);
        var sources = s.SourcesChecked.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (sources.Count == 0) errors.Add("Tick at least one source you checked (two is best).");
        var active = await db.HomeMeds.Where(m => m.PatientId == s.PatientId && m.IsActive).ToListAsync(ct);
        foreach (var h in active.Where(h => s.Items.All(i => i.HomeMedId != h.Id)))
            errors.Add($"{h.Medicine}: choose continue, change, withhold or stop.");
        foreach (var i in s.Items)
        {
            if (string.IsNullOrWhiteSpace(i.Medicine)) { errors.Add("Each line needs a medicine."); continue; }
            if (i.HomeMedId is { } hid && active.All(h => h.Id != hid)) errors.Add($"{i.Medicine}: not on this patient's home list.");
            if (i.Decision is RecDecision.Change or RecDecision.Withhold or RecDecision.Stop && string.IsNullOrWhiteSpace(i.Reason))
                errors.Add($"{i.Medicine}: give the reason to {i.Decision.ToString().ToLowerInvariant()}.");
            if (i.Decision == RecDecision.Change && string.IsNullOrWhiteSpace(i.Dose)) errors.Add($"{i.Medicine}: give the new dose.");
            if (i.Decision == RecDecision.New && i.HomeMedId is not null) errors.Add($"{i.Medicine}: is already on the home list – choose continue or change.");
        }
        if (errors.Count > 0) return (null, errors);
        var now = clock.GetUtcNow();
        var rec = new Reconciliation { PatientId = s.PatientId, Stage = s.Stage, SourcesChecked = string.Join(", ", sources)[..Math.Min(200, string.Join(", ", sources).Length)], Notes = Sf.Trim(s.Notes, 1000), CompletedAt = now, CompletedBy = user };
        foreach (var i in s.Items)
        {
            var h = i.HomeMedId is { } hid ? active.First(x => x.Id == hid) : null;
            rec.Items.Add(new RecItem { HomeMedId = i.HomeMedId, Medicine = i.Medicine.Trim(), Dose = Sf.Trim(i.Dose, 200) ?? h?.Dose, Decision = i.Decision, Reason = Sf.Trim(i.Reason, 500) });
            if (s.Stage != RecStage.Discharge) continue;
            // A discharge reconciliation becomes the patient's home list from now on.
            if (h is not null && i.Decision == RecDecision.Stop) h.IsActive = false;
            if (h is not null && i.Decision == RecDecision.Change) { h.Dose = Sf.Trim(i.Dose, 200); h.RecordedAt = now; h.RecordedBy = user; }
            if (i.Decision == RecDecision.New)
                db.HomeMeds.Add(new HomeMed { PatientId = s.PatientId, Medicine = i.Medicine.Trim(), Dose = Sf.Trim(i.Dose, 200), Source = MedSource.Other, Notes = "Started in hospital", RecordedAt = now, RecordedBy = user });
        }
        db.Reconciliations.Add(rec);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Reconcile", "MedRec", rec.Id.ToString(), s.PatientId.ToString(), $"{s.Stage}, {rec.Items.Count} medicines", ct: ct);
        return (rec.Id, []);
    }

    /// <summary>The discharge medicines list for the letter and the patient: what to keep taking, what changed, what stopped and what is new.</summary>
    public async Task<IReadOnlyList<string>> DischargeListAsync(Guid patientId, CancellationToken ct = default)
    {
        var r = await LatestAsync(patientId, RecStage.Discharge, ct);
        if (r is null) return [];
        string Line(RecItem i) => $"{i.Medicine}{(i.Dose is null ? "" : " " + i.Dose)}{(i.Reason is null ? "" : " – " + i.Reason)}";
        var lines = new List<string>();
        foreach (var (d, title) in new[] { (RecDecision.Continue, "Keep taking"), (RecDecision.Change, "Changed"), (RecDecision.New, "New"), (RecDecision.Withhold, "On hold"), (RecDecision.Stop, "Stopped") })
            lines.AddRange(r.Items.Where(i => i.Decision == d).OrderBy(i => i.Medicine).Select(i => $"{title}: {Line(i)}"));
        return lines;
    }

    public async Task<MedRecReport> ReportAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from); var end = NzTime.StartOfDay(to.AddDays(1));
        var recs = await db.Reconciliations.AsNoTracking().Include(r => r.Items).Where(r => r.CompletedAt >= start && r.CompletedAt < end).ToListAsync(ct);
        var items = recs.SelectMany(r => r.Items).ToList();
        return new(recs.Count(r => r.Stage == RecStage.Admission), recs.Count(r => r.Stage == RecStage.Discharge),
            items.Count(i => i.Decision == RecDecision.Change), items.Count(i => i.Decision == RecDecision.Stop), items.Count(i => i.Decision == RecDecision.Withhold),
            items.Count(i => i.Decision == RecDecision.New), recs.Count(r => !r.SourcesChecked.Contains(',', StringComparison.Ordinal)));
    }
}

// ================================================================== safeguarding
/// <summary>Request body for POST /api/safeguarding/screens.</summary>
public sealed record ScreenSubmit(Guid PatientId, ScreenKind Kind, bool Asked, NotAskedReason? NotAsked, bool Disclosed, RiskLevel Risk, IReadOnlyList<string>? Actions, string? Notes);
/// <summary>Returned by SafeguardingService.ForPatientAsync.</summary>
public sealed record ScreenView(Guid Id, string Kind, bool Asked, string? NotAsked, bool Disclosed, string Risk, string? Actions, string? Notes, DateTimeOffset At, string By);
/// <summary>Returned by SafeguardingService.DueAsync.</summary>
public sealed record ScreenDue(Guid PatientId, string Name, string Mrn, int Age, DateOnly BookedFor, DateOnly? LastScreened);
/// <summary>Request body for PUT /api/safeguarding/settings.</summary>
public sealed record SafeguardSettings(int MinAge, int RescreenMonths, int CheckMinutes);
/// <summary>Returned by SafeguardingService.ReportAsync.</summary>
public sealed record ScreenReport(int Screened, int NotAsked, int Disclosed, int HighRisk, IReadOnlyDictionary<string, int> NotAskedReasons);

/// <summary>
/// Family violence and child protection screening (0.84.0, ADR 0101). Asked or not (with why), disclosed or not, risk and actions. Notes are
/// encrypted and every view is logged. A disclosure with medium or high risk puts a plain "Safety" alert on the patient that says nothing about
/// what was disclosed. Screening is offered to every adult on a list by default (the hospital sets the age and how often).
/// </summary>
public sealed class SafeguardingService(SgDbContext db, PatientsDbContext patients, TheatreDbContext theatre, IDocumentCipher cipher, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] ActionNames = ["Information given", "Safety plan", "Social work", "Specialist service", "Police", "Oranga Tamariki", "Declined help"];
    public static readonly string[] Referrals = ["Social work", "Specialist service", "Police", "Oranga Tamariki"];
    public const string AlertText = "Safeguarding: see safeguarding record before sharing information";

    public async Task<SafeguardSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value, ct);
        int Get(string k, int d) => s.TryGetValue(k, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : d;
        return new(Get("minAge", 16), Get("rescreenMonths", 12), Get("checkMinutes", 15));
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(SafeguardSettings s, string user, CancellationToken ct = default)
    {
        if (s.MinAge is < 0 or > 120) return ["Age must be 0 to 120."];
        if (s.RescreenMonths is < 1 or > 60) return ["Rescreen every 1 to 60 months."];
        if (s.CheckMinutes is < 5 or > 120) return ["Checks every 5 to 120 minutes."];
        foreach (var (k, v) in new[] { ("minAge", s.MinAge), ("rescreenMonths", s.RescreenMonths), ("checkMinutes", s.CheckMinutes) })
        {
            var row = await db.Settings.FirstOrDefaultAsync(x => x.Key == k, ct);
            if (row is null) db.Settings.Add(row = new SgSetting { Key = k, Value = "" });
            row.Value = v.ToString(CultureInfo.InvariantCulture); row.UpdatedAt = clock.GetUtcNow(); row.UpdatedBy = user;
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "Safeguarding", "settings", reason: $"age {s.MinAge}, every {s.RescreenMonths} months, checks {s.CheckMinutes} min", ct: ct);
        return [];
    }

    public static IReadOnlyList<string> Validate(ScreenSubmit s)
    {
        var errors = new List<string>();
        var actions = (s.Actions ?? []).Where(a => !string.IsNullOrWhiteSpace(a)).ToList();
        foreach (var a in actions.Where(a => !ActionNames.Contains(a, StringComparer.Ordinal))) errors.Add($"Unknown action '{a}'.");
        if (!s.Asked)
        {
            if (s.NotAsked is null) errors.Add("Say why it wasn't asked (for example, not alone).");
            if (s.Disclosed) errors.Add("Can't record a disclosure if it wasn't asked.");
        }
        if (s.Disclosed)
        {
            if (s.Risk == RiskLevel.None) errors.Add("Choose the risk level.");
            if (actions.Count == 0) errors.Add("Record at least one action.");
            if (s.Risk == RiskLevel.High && !actions.Any(a => Referrals.Contains(a, StringComparer.Ordinal))) errors.Add("High risk needs a referral (social work, specialist service, police or Oranga Tamariki).");
        }
        else if (s.Risk != RiskLevel.None) errors.Add("Risk is only recorded with a disclosure or concern.");
        return errors;
    }

    /// <summary>Records a family violence or child protection screen. Notes are encrypted and only safeguarding staff can read them.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> RecordAsync(ScreenSubmit s, string user, CancellationToken ct = default)
    {
        var errors = Validate(s).ToList();
        var p = await patients.Patients.FirstOrDefaultAsync(x => x.Id == s.PatientId, ct);
        if (p is null) errors.Insert(0, "Choose a patient.");
        if (errors.Count > 0) return (null, errors);
        var now = clock.GetUtcNow();
        var notes = Sf.Trim(s.Notes, 4000);
        var row = new Screening
        {
            PatientId = s.PatientId,
            Kind = s.Kind,
            Asked = s.Asked,
            NotAsked = s.Asked ? null : s.NotAsked,
            Disclosed = s.Disclosed,
            Risk = s.Risk,
            Actions = (s.Actions ?? []).Count == 0 ? null : string.Join(", ", s.Actions!.Where(a => !string.IsNullOrWhiteSpace(a))),
            NotesCipher = notes is null ? null : cipher.Protect(Encoding.UTF8.GetBytes(notes)),
            At = now,
            By = user,
        };
        db.Screenings.Add(row);
        await db.SaveChangesAsync(ct);
        if (s.Disclosed && s.Risk >= RiskLevel.Medium && !await patients.Alerts.AnyAsync(a => a.PatientId == s.PatientId && a.IsActive && a.Description == AlertText, ct))
        {
            patients.Alerts.Add(new PatientAlert { PatientId = s.PatientId, Type = AlertType.Safety, Severity = AlertSeverity.Warning, Description = AlertText, RecordedBy = user, RecordedAt = now });
            await patients.SaveChangesAsync(ct);
        }
        // The audit line says only that a screen was recorded – never what was said.
        await audit.WriteAsync(user, "Record", "Screening", row.Id.ToString(), s.PatientId.ToString(), s.Kind.ToString(), ct: ct);
        return (row.Id, []);
    }

    public async Task<IReadOnlyList<ScreenView>> ForPatientAsync(Guid patientId, string user, CancellationToken ct = default)
    {
        var rows = await db.Screenings.AsNoTracking().Where(s => s.PatientId == patientId).OrderByDescending(s => s.At).ToListAsync(ct);
        if (rows.Count > 0) await audit.WriteAsync(user, "View", "Screening", patientId.ToString(), patientId.ToString(), $"{rows.Count} screens", ct: ct);
        return rows.Select(s => new ScreenView(s.Id, s.Kind.ToString(), s.Asked, s.NotAsked?.ToString(), s.Disclosed, s.Risk.ToString(), s.Actions,
            s.NotesCipher is null ? null : Encoding.UTF8.GetString(cipher.Unprotect(s.NotesCipher)), s.At, s.By)).ToList();
    }

    /// <summary>Patients on a theatre list in the next week, old enough, who haven't had a family violence screen recently.</summary>
    public async Task<IReadOnlyList<ScreenDue>> DueAsync(CancellationToken ct = default)
    {
        var set = await SettingsAsync(ct);
        var today = NzTime.Today(clock);
        var until = today.AddDays(7);
        var booked = await theatre.Bookings.AsNoTracking()
            .Join(theatre.Sessions.AsNoTracking(), b => b.SessionId, s => s.Id, (b, s) => new { b.PatientId, b.Status, s.Date, s.IsCancelled })
            .Where(x => x.Date >= today && x.Date <= until && !x.IsCancelled && x.Status != BookingStatus.Cancelled && x.Status != BookingStatus.DidNotAttend)
            .ToListAsync(ct);
        var firstDate = booked.GroupBy(x => x.PatientId).ToDictionary(g => g.Key, g => g.Min(x => x.Date));
        var ids = firstDate.Keys.ToList();
        var since = NzTime.StartOfDay(today.AddMonths(-set.RescreenMonths));
        var last = await db.Screenings.AsNoTracking().Where(s => ids.Contains(s.PatientId) && s.Kind == ScreenKind.FamilyViolence)
            .GroupBy(s => s.PatientId).Select(g => new { g.Key, At = g.Max(s => s.At) }).ToDictionaryAsync(x => x.Key, x => x.At, ct);
        var people = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToListAsync(ct);
        return people.Select(p => (p, age: NzTime.Age(p.DateOfBirth, today)))
            .Where(x => x.age >= set.MinAge && !(last.TryGetValue(x.p.Id, out var at) && at >= since))
            .Select(x => new ScreenDue(x.p.Id, Sf.Name(x.p), x.p.Mrn, x.age, firstDate[x.p.Id], last.TryGetValue(x.p.Id, out var at2) ? at2.NzDate() : null))
            .OrderBy(x => x.BookedFor).ThenBy(x => x.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>Counts only – no names – for the safeguarding lead and VIP audits.</summary>
    public async Task<ScreenReport> ReportAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from); var end = NzTime.StartOfDay(to.AddDays(1));
        var rows = await db.Screenings.AsNoTracking().Where(s => s.At >= start && s.At < end).Select(s => new { s.Asked, s.NotAsked, s.Disclosed, s.Risk }).ToListAsync(ct);
        return new(rows.Count(r => r.Asked), rows.Count(r => !r.Asked), rows.Count(r => r.Disclosed), rows.Count(r => r.Risk == RiskLevel.High),
            rows.Where(r => r.NotAsked is not null).GroupBy(r => r.NotAsked!.Value.ToString()).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal));
    }
}

/// <summary>Request body for POST /api/safeguarding/restraints.</summary>
public sealed record RestraintStart(Guid PatientId, RestraintKind Kind, string Ward, string Reason, string LessRestrictiveTried, string AuthorisedBy);
/// <summary>Request body for POST /api/safeguarding/restraints/{id:guid}/checks.</summary>
public sealed record RestraintCheckSubmit(bool Breathing, bool Circulation, bool Comfort, string? Note);
/// <summary>Request body for POST /api/safeguarding/restraints/{id:guid}/end.</summary>
public sealed record RestraintEnd(string? Note, bool Injury);
/// <summary>Returned by RestraintService.ListAsync.</summary>
public sealed record RestraintView(Guid Id, string Number, Guid PatientId, string Patient, string Mrn, string Kind, string Ward, string Reason, string LessRestrictiveTried,
    string AuthorisedBy, DateTimeOffset StartedAt, DateTimeOffset? EndedAt, int Minutes, DateTimeOffset? LastCheck, bool CheckOverdue, bool Injury, bool DebriefDue,
    string? Debrief, int Checks);
/// <summary>Returned by RestraintService.ReportAsync.</summary>
public sealed record RestraintReport(int Events, int Patients, int TotalMinutes, int Seclusions, int Injuries, int DebriefsMissing, IReadOnlyDictionary<string, int> ByKind, IReadOnlyDictionary<string, int> ByWard);

/// <summary>
/// Restraint and seclusion register (0.84.0, ADR 0101; NZS 8134 restraint minimisation). Each event needs the reason, what less restrictive
/// options were tried and who authorised it; checks are timed and flagged when overdue; every event gets a debrief after it ends.
/// </summary>
public sealed class RestraintService(SgDbContext db, PatientsDbContext patients, SafeguardingService settings, AuditWriter audit, TimeProvider clock)
{
    /// <summary>Records the start of a restraint or seclusion, who authorised it and what was tried first.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> StartAsync(RestraintStart s, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == s.PatientId, ct)) errors.Add("Choose a patient.");
        if (string.IsNullOrWhiteSpace(s.Ward)) errors.Add("Give the ward.");
        if (string.IsNullOrWhiteSpace(s.Reason)) errors.Add("Give the reason.");
        if (string.IsNullOrWhiteSpace(s.LessRestrictiveTried)) errors.Add("Say what less restrictive options were tried first.");
        if (string.IsNullOrWhiteSpace(s.AuthorisedBy)) errors.Add("Give who authorised it.");
        if (errors.Count == 0 && await db.Restraints.AnyAsync(r => r.PatientId == s.PatientId && r.Kind == s.Kind && r.EndedAt == null, ct))
            errors.Add("This patient already has an open event of that kind – end it first.");
        if (errors.Count > 0) return (null, errors);
        var strategy = db.Database.CreateExecutionStrategy();
        var id = await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var e = new RestraintEvent
            {
                Number = Sf.Num("RS", c.Next++),
                PatientId = s.PatientId,
                Kind = s.Kind,
                Ward = s.Ward.Trim(),
                Reason = Sf.Trim(s.Reason, 1000)!,
                LessRestrictiveTried = Sf.Trim(s.LessRestrictiveTried, 1000)!,
                AuthorisedBy = s.AuthorisedBy.Trim(),
                StartedAt = clock.GetUtcNow(),
                StartedBy = user,
            };
            db.Restraints.Add(e);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return e.Id;
        });
        await audit.WriteAsync(user, "Start", "Restraint", id.ToString(), s.PatientId.ToString(), s.Kind.ToString(), ct: ct);
        return (id, []);
    }

    public async Task<IReadOnlyList<string>> CheckAsync(Guid id, RestraintCheckSubmit s, string user, CancellationToken ct = default)
    {
        var e = await db.Restraints.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return ["Not found."];
        if (e.EndedAt is not null) return ["This event has ended."];
        if ((!s.Breathing || !s.Circulation || !s.Comfort) && string.IsNullOrWhiteSpace(s.Note)) return ["Something isn't right – say what you did about it."];
        db.Checks.Add(new RestraintCheck { EventId = id, At = clock.GetUtcNow(), By = user, Breathing = s.Breathing, Circulation = s.Circulation, Comfort = s.Comfort, Note = Sf.Trim(s.Note, 500) });
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Check", "Restraint", id.ToString(), e.PatientId.ToString(), ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> EndAsync(Guid id, RestraintEnd s, string user, CancellationToken ct = default)
    {
        var e = await db.Restraints.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return ["Not found."];
        if (e.EndedAt is not null) return ["Already ended."];
        if (s.Injury && string.IsNullOrWhiteSpace(s.Note)) return ["Describe the injury (and report it as an incident)."];
        e.EndedAt = clock.GetUtcNow(); e.EndNote = Sf.Trim(s.Note, 1000); e.Injury = s.Injury;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "End", "Restraint", id.ToString(), e.PatientId.ToString(), s.Injury ? "injury" : null, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> DebriefAsync(Guid id, string? text, string user, CancellationToken ct = default)
    {
        var e = await db.Restraints.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return ["Not found."];
        if (e.EndedAt is null) return ["Debrief after the event ends."];
        if (string.IsNullOrWhiteSpace(text)) return ["Write the debrief (what happened, the patient's view, what could be done differently)."];
        e.Debrief = Sf.Trim(text, 2000); e.DebriefAt = clock.GetUtcNow(); e.DebriefBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Debrief", "Restraint", id.ToString(), e.PatientId.ToString(), ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<RestraintView>> ListAsync(bool openOnly, DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        var set = await settings.SettingsAsync(ct);
        var q = db.Restraints.AsNoTracking().Include(r => r.Checks).AsQueryable();
        if (openOnly) q = q.Where(r => r.EndedAt == null || (r.Debrief == null));
        if (from is { } f) { var s = NzTime.StartOfDay(f); q = q.Where(r => r.StartedAt >= s); }
        if (to is { } t) { var e = NzTime.StartOfDay(t.AddDays(1)); q = q.Where(r => r.StartedAt < e); }
        var rows = await q.OrderByDescending(r => r.StartedAt).Take(500).ToListAsync(ct);
        var ids = rows.Select(r => r.PatientId).Distinct().ToList();
        var people = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var now = clock.GetUtcNow();
        return rows.Select(r =>
        {
            var last = r.Checks.Count == 0 ? (DateTimeOffset?)null : r.Checks.Max(c => c.At);
            var end = r.EndedAt ?? now;
            var overdue = r.EndedAt is null && (now - (last ?? r.StartedAt)).TotalMinutes > set.CheckMinutes;
            var p = people.GetValueOrDefault(r.PatientId);
            return new RestraintView(r.Id, r.Number, r.PatientId, p is null ? "?" : Sf.Name(p), p?.Mrn ?? "", r.Kind.ToString(), r.Ward, r.Reason, r.LessRestrictiveTried,
                r.AuthorisedBy, r.StartedAt, r.EndedAt, (int)Math.Max(0, (end - r.StartedAt).TotalMinutes), last, overdue, r.Injury,
                r.EndedAt is not null && r.Debrief is null, r.Debrief, r.Checks.Count);
        }).ToList();
    }

    public async Task<RestraintReport> ReportAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var rows = await ListAsync(false, from, to, ct);
        var now = clock.GetUtcNow();
        return new(rows.Count, rows.Select(r => r.PatientId).Distinct().Count(), rows.Sum(r => r.Minutes), rows.Count(r => r.Kind == nameof(RestraintKind.Seclusion)),
            rows.Count(r => r.Injury), rows.Count(r => r.DebriefDue && r.EndedAt is { } e && (now - e).TotalHours > 72),
            rows.GroupBy(r => r.Kind).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal),
            rows.GroupBy(r => r.Ward).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal));
    }
}

// ================================================================== clinical photos
/// <summary>Request body for POST /api/photos/wounds.</summary>
public sealed record WoundEdit(Guid? Id, Guid PatientId, PhotoKind Kind, string Site, string? Stage, DateOnly FoundOn, DateOnly? HealedOn);
/// <summary>Input to ClinicalPhotoService.UploadAsync.</summary>
public sealed record PhotoUpload(Guid PatientId, Guid? WoundId, PhotoKind Kind, string BodySite, PhotoConsent Consent, decimal? LengthMm, decimal? WidthMm, decimal? DepthMm, string? Note);
/// <summary>Part of PatientPhotos.Photos.</summary>
public sealed record PhotoView(Guid Id, Guid? WoundId, string Kind, string BodySite, string Consent, decimal? LengthMm, decimal? WidthMm, decimal? DepthMm, decimal? AreaMm2,
    string? Note, DateTimeOffset TakenAt, string TakenBy, int Bytes, bool Withdrawn, string? WithdrawnReason);
/// <summary>Part of PatientPhotos.Wounds.</summary>
public sealed record WoundView(Guid Id, string Kind, string Site, string? Stage, DateOnly FoundOn, DateOnly? HealedOn, int Photos, decimal? FirstArea, decimal? LatestArea, string Trend);
/// <summary>Returned by ClinicalPhotoService.ForPatientAsync.</summary>
public sealed record PatientPhotos(IReadOnlyList<WoundView> Wounds, IReadOnlyList<PhotoView> Photos);

/// <summary>
/// Clinical photos (0.84.0, ADR 0101). Taken on a phone or tablet in the browser and sent straight in – nothing is saved on the device.
/// Only JPEG and PNG are accepted; location and camera data are removed before the photo is encrypted and stored; every view is logged.
/// Photos are never deleted, only withdrawn with a reason (they are part of the record).
/// </summary>
public sealed class ClinicalPhotoService(CphDbContext db, PatientsDbContext patients, IDocumentCipher cipher, AuditWriter audit, TimeProvider clock)
{
    public const int MaxBytes = 10 * 1024 * 1024;

    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> SaveWoundAsync(WoundEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) errors.Add("Choose a patient.");
        if (string.IsNullOrWhiteSpace(e.Site)) errors.Add("Give the body site.");
        if (e.FoundOn > NzTime.Today(clock)) errors.Add("The date found can't be in the future.");
        if (e.HealedOn is { } h && h < e.FoundOn) errors.Add("Healed can't be before found.");
        if (errors.Count > 0) return (null, errors);
        var w = e.Id is { } id ? await db.Wounds.FirstOrDefaultAsync(x => x.Id == id && x.PatientId == e.PatientId, ct) : null;
        if (e.Id is not null && w is null) return (null, ["Not found."]);
        if (w is null) db.Wounds.Add(w = new Wound { PatientId = e.PatientId, Site = "", CreatedAt = clock.GetUtcNow(), CreatedBy = user });
        w.Kind = e.Kind; w.Site = e.Site.Trim(); w.Stage = Sf.Trim(e.Stage, 100); w.FoundOn = e.FoundOn; w.HealedOn = e.HealedOn;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "Wound", w.Id.ToString(), e.PatientId.ToString(), w.Site, ct: ct);
        return (w.Id, []);
    }

    public static string? Sniff(byte[] data) =>
        data.Length > 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF ? "image/jpeg"
        : data.Length > 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47 ? "image/png"
        : null;

    /// <summary>Removes EXIF/XMP (APP1–APP15) and comments from a JPEG, keeping the picture. Returns null if the file is damaged.</summary>
    public static byte[]? StripJpeg(byte[] d)
    {
        using var o = new MemoryStream(d.Length);
        o.WriteByte(0xFF); o.WriteByte(0xD8);
        var i = 2;
        while (i + 4 <= d.Length)
        {
            if (d[i] != 0xFF) return null;
            var m = d[i + 1];
            if (m == 0xFF) { i++; continue; }
            if (m == 0xDA) { o.Write(d, i, d.Length - i); return o.ToArray(); } // start of scan: the rest is picture data
            if (m == 0xD9) { o.Write(d, i, 2); return o.ToArray(); }
            var len = (d[i + 2] << 8) | d[i + 3];
            if (len < 2 || i + 2 + len > d.Length) return null;
            var drop = m is >= 0xE1 and <= 0xEF || m == 0xFE;
            if (!drop) o.Write(d, i, 2 + len);
            i += 2 + len;
        }
        return null;
    }

    /// <summary>Removes text and EXIF chunks (tEXt, iTXt, zTXt, eXIf, tIME) from a PNG. Returns null if the file is damaged.</summary>
    public static byte[]? StripPng(byte[] d)
    {
        using var o = new MemoryStream(d.Length);
        o.Write(d, 0, 8);
        var i = 8;
        while (i + 12 <= d.Length)
        {
            var len = (d[i] << 24) | (d[i + 1] << 16) | (d[i + 2] << 8) | d[i + 3];
            if (len < 0 || i + 12 + len > d.Length) return null;
            var type = Encoding.ASCII.GetString(d, i + 4, 4);
            if (type is not ("tEXt" or "iTXt" or "zTXt" or "eXIf" or "tIME")) o.Write(d, i, 12 + len);
            i += 12 + len;
            if (type == "IEND") return o.ToArray();
        }
        return null;
    }

    /// <summary>Stores a clinical photo: removes hidden data such as location, encrypts it and files it by body site.</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> UploadAsync(PhotoUpload u, byte[] data, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (!await patients.Patients.AnyAsync(p => p.Id == u.PatientId, ct)) errors.Add("Choose a patient.");
        if (string.IsNullOrWhiteSpace(u.BodySite)) errors.Add("Give the body site.");
        if (data.Length == 0) errors.Add("Take or choose a photo.");
        else if (data.Length > MaxBytes) errors.Add("The photo is too big (10 MB at most).");
        foreach (var (v, n) in new[] { (u.LengthMm, "Length"), (u.WidthMm, "Width"), (u.DepthMm, "Depth") })
            if (v is < 0 or > 1000) errors.Add($"{n} must be 0 to 1000 mm.");
        if (u.WoundId is { } wid && !await db.Wounds.AnyAsync(w => w.Id == wid && w.PatientId == u.PatientId, ct)) errors.Add("That wound isn't on this patient's record.");
        var type = data.Length == 0 ? null : Sniff(data);
        if (data.Length > 0 && type is null) errors.Add("Only JPEG or PNG photos can be added.");
        if (errors.Count > 0) return (null, errors);
        var clean = type == "image/jpeg" ? StripJpeg(data) : StripPng(data);
        if (clean is null) return (null, ["The photo file is damaged – take it again."]);
        var photo = new ClinicalPhoto
        {
            PatientId = u.PatientId,
            WoundId = u.WoundId,
            Kind = u.Kind,
            BodySite = u.BodySite.Trim(),
            ContentType = type!,
            Cipher = cipher.Protect(clean),
            Sha256 = Convert.ToHexString(SHA256.HashData(clean)).ToLowerInvariant(),
            Bytes = clean.Length,
            Consent = u.Consent,
            LengthMm = u.LengthMm,
            WidthMm = u.WidthMm,
            DepthMm = u.DepthMm,
            Note = Sf.Trim(u.Note, 1000),
            TakenAt = clock.GetUtcNow(),
            TakenBy = user,
        };
        db.Photos.Add(photo);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Add", "ClinicalPhoto", photo.Id.ToString(), u.PatientId.ToString(), $"{u.Kind} {photo.BodySite}", ct: ct);
        return (photo.Id, []);
    }

    public async Task<PatientPhotos> ForPatientAsync(Guid patientId, CancellationToken ct = default)
    {
        var photos = await db.Photos.AsNoTracking().Where(p => p.PatientId == patientId).OrderByDescending(p => p.TakenAt)
            .Select(p => new { p.Id, p.WoundId, p.Kind, p.BodySite, p.Consent, p.LengthMm, p.WidthMm, p.DepthMm, p.Note, p.TakenAt, p.TakenBy, p.Bytes, p.Withdrawn, p.WithdrawnReason })
            .ToListAsync(ct);
        static decimal? Area(decimal? l, decimal? w) => l is { } a && w is { } b ? Math.Round(a * b, 1) : null;
        var views = photos.Select(p => new PhotoView(p.Id, p.WoundId, p.Kind.ToString(), p.BodySite, p.Consent.ToString(), p.LengthMm, p.WidthMm, p.DepthMm, Area(p.LengthMm, p.WidthMm),
            p.Note, p.TakenAt, p.TakenBy, p.Bytes, p.Withdrawn, p.WithdrawnReason)).ToList();
        var wounds = await db.Wounds.AsNoTracking().Where(w => w.PatientId == patientId).OrderBy(w => w.FoundOn).ToListAsync(ct);
        var wv = wounds.Select(w =>
        {
            var series = views.Where(v => v.WoundId == w.Id && !v.Withdrawn && v.AreaMm2 is not null).OrderBy(v => v.TakenAt).ToList();
            decimal? first = series.FirstOrDefault()?.AreaMm2, latest = series.LastOrDefault()?.AreaMm2;
            var trend = w.HealedOn is not null ? "Healed" : series.Count < 2 ? "Not enough measurements"
                : latest < first * 0.9m ? "Getting smaller" : latest > first * 1.1m ? "Getting bigger – review" : "About the same";
            return new WoundView(w.Id, w.Kind.ToString(), w.Site, w.Stage, w.FoundOn, w.HealedOn, views.Count(v => v.WoundId == w.Id), first, latest, trend);
        }).ToList();
        return new(wv, views);
    }

    public async Task<(byte[] Data, string ContentType)?> OpenAsync(Guid photoId, string user, CancellationToken ct = default)
    {
        var p = await db.Photos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == photoId, ct);
        if (p is null || p.Withdrawn) return null;
        await audit.WriteAsync(user, "View", "ClinicalPhoto", p.Id.ToString(), p.PatientId.ToString(), ct: ct);
        return (cipher.Unprotect(p.Cipher), p.ContentType);
    }

    public async Task<IReadOnlyList<string>> WithdrawAsync(Guid photoId, string? reason, string user, CancellationToken ct = default)
    {
        var p = await db.Photos.FirstOrDefaultAsync(x => x.Id == photoId, ct);
        if (p is null) return ["Not found."];
        if (p.Withdrawn) return ["Already withdrawn."];
        if (string.IsNullOrWhiteSpace(reason)) return ["Give the reason (for example, wrong patient or consent withdrawn)."];
        p.Withdrawn = true; p.WithdrawnReason = Sf.Trim(reason, 200); p.WithdrawnBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Withdraw", "ClinicalPhoto", p.Id.ToString(), p.PatientId.ToString(), p.WithdrawnReason, ct: ct);
        return [];
    }
}

// ================================================================== theatre utilisation
/// <summary>Request body for PUT /api/theatreutil/settings.</summary>
public sealed record TuSettings(int TargetPercent, int TurnaroundMinutes, int LateStartGraceMinutes);
/// <summary>Returned by TheatreUtilService.Measure, and passed to TheatreUtilService.Group.</summary>
public sealed record SessionUse(Guid SessionId, DateOnly Date, string Theatre, string Surgeon, TimeOnly Start, TimeOnly End, int Scheduled, int Booked, int Used,
    int Percent, int LateStart, int Overrun, int Unused, int AverageTurnaround, int Cases, int CancelledOnDay, int DelayMinutes, bool TimesRecorded);
/// <summary>Returned by TheatreUtilService.Group.</summary>
public sealed record UseGroup(string Name, int Sessions, int Scheduled, int Used, int Percent, int LateStarts, int Overruns, int Unused, int CancelledOnDay);
/// <summary>Returned by TheatreUtilService.SummaryAsync.</summary>
public sealed record UseSummary(int Sessions, int Recorded, int Scheduled, int Used, int Percent, int TargetPercent, int LateStarts, int Overruns, int Unused, int CancelledOnDay,
    IReadOnlyList<UseGroup> BySurgeon, IReadOnlyList<UseGroup> ByTheatre, IReadOnlyDictionary<string, int> DelayMinutesByReason, IReadOnlyList<SessionUse> Lists);
/// <summary>Returned by TheatreUtilService.ListsAsync.</summary>
public sealed record ListChoice(Guid Id, string Theatre, TimeOnly Start, TimeOnly End, string Surgeon);
/// <summary>Request body for POST /api/theatreutil/delays.</summary>
public sealed record DelaySubmit(Guid SessionId, Guid? BookingId, int Minutes, DelayReason Reason, string? Note);
/// <summary>Part of ListSuggestion.Cases.</summary>
public sealed record SuggestedCase(Guid BookingId, int CurrentOrder, int SuggestedOrder, string Patient, string Procedure, string Anaesthetic, int Booked, int? Predicted, string? Reason);
/// <summary>Returned by TheatreUtilService.SuggestAsync.</summary>
public sealed record ListSuggestion(Guid SessionId, DateOnly Date, TimeOnly Start, TimeOnly End, IReadOnlyList<SuggestedCase> Cases, TimeOnly PredictedEnd, int PredictedOverrun, bool Changed, bool CanApply);

/// <summary>
/// Theatre utilisation (0.84.0, ADR 0101). Uses the theatre in/out times already recorded on each case: scheduled vs used minutes, late starts,
/// overruns, unused time, turnaround and on-the-day cancellations, by list, surgeon and theatre, plus delay reasons. The suggested list order
/// follows common rules (latex allergy and children first, infection last, general anaesthetics before local) and the procedure's real past
/// times; staff choose whether to use it.
/// </summary>
public sealed class TheatreUtilService(TuDbContext db, TheatreDbContext theatre, PasDbContext core, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<TuSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value, ct);
        int Get(string k, int d) => s.TryGetValue(k, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : d;
        return new(Get("targetPercent", 85), Get("turnaroundMinutes", 15), Get("lateGraceMinutes", 10));
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(TuSettings s, string user, CancellationToken ct = default)
    {
        if (s.TargetPercent is < 10 or > 100) return ["Target must be 10 to 100%."];
        if (s.TurnaroundMinutes is < 0 or > 120) return ["Turnaround must be 0 to 120 minutes."];
        if (s.LateStartGraceMinutes is < 0 or > 60) return ["Grace must be 0 to 60 minutes."];
        foreach (var (k, v) in new[] { ("targetPercent", s.TargetPercent), ("turnaroundMinutes", s.TurnaroundMinutes), ("lateGraceMinutes", s.LateStartGraceMinutes) })
        {
            var row = await db.Settings.FirstOrDefaultAsync(x => x.Key == k, ct);
            if (row is null) db.Settings.Add(row = new TuSetting { Key = k, Value = "" });
            row.Value = v.ToString(CultureInfo.InvariantCulture); row.UpdatedAt = clock.GetUtcNow(); row.UpdatedBy = user;
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "TheatreUtil", "settings", reason: $"{s.TargetPercent}% {s.TurnaroundMinutes} min {s.LateStartGraceMinutes} min", ct: ct);
        return [];
    }

    private static int Mins(TimeOnly a, TimeOnly b) => (int)Math.Round((b - a).TotalMinutes);
    private static int Between(TimeOnly a, TimeOnly b) => b >= a ? (int)Math.Round((b.ToTimeSpan() - a.ToTimeSpan()).TotalMinutes) : 0;

    /// <summary>Works out one list's use from its cases (pure maths, tested on its own).</summary>
    public static SessionUse Measure(TheatreSession s, string theatreName, string surgeon, IReadOnlyList<TheatreBooking> cases, int delayMinutes, int grace)
    {
        var live = cases.Where(b => b.Status is not (BookingStatus.Cancelled or BookingStatus.DidNotAttend)).ToList();
        var scheduled = Between(s.StartTime, s.EndTime);
        var timed = live.Where(b => b.TheatreIn is not null && b.TheatreOut is not null && b.TheatreOut > b.TheatreIn).OrderBy(b => b.TheatreIn).ToList();
        var cancelledOnDay = cases.Count(b => b.Status == BookingStatus.DidNotAttend || (b.Status == BookingStatus.Cancelled && b.StatusAt.NzDate() == s.Date));
        if (timed.Count == 0)
            return new(s.Id, s.Date, theatreName, surgeon, s.StartTime, s.EndTime, scheduled, live.Sum(b => b.DurationMinutes), 0, 0, 0, 0, 0, 0, live.Count, cancelledOnDay, delayMinutes, false);
        var used = timed.Sum(b => Between(b.TheatreIn!.Value < s.StartTime ? s.StartTime : b.TheatreIn.Value, b.TheatreOut!.Value > s.EndTime ? s.EndTime : b.TheatreOut.Value));
        var first = timed[0].TheatreIn!.Value; var last = timed.Max(b => b.TheatreOut!.Value);
        var late = Math.Max(0, Between(s.StartTime, first) - grace);
        var over = Math.Max(0, Between(s.EndTime, last));
        var gaps = new List<int>();
        for (var i = 1; i < timed.Count; i++) gaps.Add(Math.Max(0, Between(timed[i - 1].TheatreOut!.Value, timed[i].TheatreIn!.Value)));
        return new(s.Id, s.Date, theatreName, surgeon, s.StartTime, s.EndTime, scheduled, live.Sum(b => b.DurationMinutes), used,
            scheduled == 0 ? 0 : (int)Math.Round(100.0 * used / scheduled), late, over, Math.Max(0, scheduled - used), gaps.Count == 0 ? 0 : (int)Math.Round(gaps.Average()),
            live.Count, cancelledOnDay, delayMinutes, true);
    }

    public async Task<UseSummary> SummaryAsync(DateOnly from, DateOnly to, Guid? locationId, Guid? surgeonId, CancellationToken ct = default)
    {
        var set = await SettingsAsync(ct);
        var today = NzTime.Today(clock);
        var q = theatre.Sessions.AsNoTracking().Include(s => s.Bookings).Where(s => s.Date >= from && s.Date <= to && s.Date <= today && !s.IsCancelled);
        if (locationId is { } l) q = q.Where(s => s.LocationId == l);
        if (surgeonId is { } su) q = q.Where(s => s.SurgeonId == su);
        var sessions = await q.OrderBy(s => s.Date).ThenBy(s => s.StartTime).ToListAsync(ct);
        var locs = await core.Locations.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var docs = await core.Clinicians.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var ids = sessions.Select(s => s.Id).ToList();
        var delays = await db.Delays.AsNoTracking().Where(d => ids.Contains(d.SessionId)).ToListAsync(ct);
        var lists = sessions.Select(s => Measure(s, locs.GetValueOrDefault(s.LocationId, "?"), docs.GetValueOrDefault(s.SurgeonId, "?"), s.Bookings,
            delays.Where(d => d.SessionId == s.Id).Sum(d => d.Minutes), set.LateStartGraceMinutes)).ToList();
        var rec = lists.Where(x => x.TimesRecorded).ToList();
        static UseGroup Group(string name, List<SessionUse> g)
        {
            var sch = g.Sum(x => x.Scheduled); var used = g.Sum(x => x.Used);
            return new(name, g.Count, sch, used, sch == 0 ? 0 : (int)Math.Round(100.0 * used / sch), g.Count(x => x.LateStart > 0), g.Count(x => x.Overrun > 0), g.Sum(x => x.Unused), g.Sum(x => x.CancelledOnDay));
        }
        var all = Group("All", rec);
        return new(lists.Count, rec.Count, all.Scheduled, all.Used, all.Percent, set.TargetPercent, all.LateStarts, all.Overruns, all.Unused, lists.Sum(x => x.CancelledOnDay),
            rec.GroupBy(x => x.Surgeon).Select(g => Group(g.Key, g.ToList())).OrderBy(g => g.Percent).ToList(),
            rec.GroupBy(x => x.Theatre).Select(g => Group(g.Key, g.ToList())).OrderBy(g => g.Name, StringComparer.Ordinal).ToList(),
            delays.GroupBy(d => d.Reason.ToString()).ToDictionary(g => g.Key, g => g.Sum(d => d.Minutes), StringComparer.Ordinal), lists);
    }

    /// <summary>The day's lists, for choosing one to suggest an order for (no patient details).</summary>
    public async Task<IReadOnlyList<ListChoice>> ListsAsync(DateOnly date, CancellationToken ct = default)
    {
        var rows = await theatre.Sessions.AsNoTracking().Where(s => s.Date == date && !s.IsCancelled).OrderBy(s => s.StartTime).ToListAsync(ct);
        var locs = await core.Locations.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var docs = await core.Clinicians.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        return rows.Select(s => new ListChoice(s.Id, locs.GetValueOrDefault(s.LocationId, "?"), s.StartTime, s.EndTime, docs.GetValueOrDefault(s.SurgeonId, "?"))).ToList();
    }

    public async Task<IReadOnlyList<string>> RecordDelayAsync(DelaySubmit d, string user, CancellationToken ct = default)
    {
        var s = await theatre.Sessions.AsNoTracking().Include(x => x.Bookings).FirstOrDefaultAsync(x => x.Id == d.SessionId, ct);
        if (s is null) return ["Choose a list."];
        if (d.BookingId is { } bid && s.Bookings.All(b => b.Id != bid)) return ["That case isn't on this list."];
        if (d.Minutes is < 1 or > 600) return ["Give the delay in minutes (1 to 600)."];
        if (d.Reason == DelayReason.Other && string.IsNullOrWhiteSpace(d.Note)) return ["Say what the delay was."];
        var row = new TheatreDelay { SessionId = d.SessionId, BookingId = d.BookingId, Minutes = d.Minutes, Reason = d.Reason, Note = Sf.Trim(d.Note, 500), At = clock.GetUtcNow(), By = user };
        db.Delays.Add(row);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Delay", "TheatreSession", d.SessionId.ToString(), reason: $"{d.Minutes} min {d.Reason}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<TheatreDelay>> DelaysAsync(Guid sessionId, CancellationToken ct = default) =>
        await db.Delays.AsNoTracking().Where(d => d.SessionId == sessionId).OrderBy(d => d.At).ToListAsync(ct);

    /// <summary>Middle (median) real minutes for each procedure, from cases with both times in the last year (3 or more cases needed).</summary>
    private async Task<Dictionary<string, int>> PastTimesAsync(IEnumerable<string> procedures, CancellationToken ct)
    {
        var names = procedures.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var since = NzTime.Today(clock).AddYears(-1);
        var rows = await theatre.Bookings.AsNoTracking()
            .Join(theatre.Sessions.AsNoTracking(), b => b.SessionId, s => s.Id, (b, s) => new { b.Procedure, b.TheatreIn, b.TheatreOut, s.Date })
            .Where(x => names.Contains(x.Procedure) && x.Date >= since && x.TheatreIn != null && x.TheatreOut != null).ToListAsync(ct);
        return rows.Where(r => r.TheatreOut > r.TheatreIn).GroupBy(r => r.Procedure, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() >= 3)
            .ToDictionary(g => g.Key, g =>
            {
                var m = g.Select(r => Mins(r.TheatreIn!.Value, r.TheatreOut!.Value)).Order().ToList();
                return m.Count % 2 == 1 ? m[m.Count / 2] : (m[m.Count / 2 - 1] + m[m.Count / 2]) / 2;
            }, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The rule rank for one case: lower goes first. Returns the reason shown to staff.</summary>
    public static (int Rank, string? Reason) Rank(int age, IReadOnlyList<PatientAlert> alerts, AnaestheticType anaesthetic)
    {
        bool Has(string word) => alerts.Any(a => a.IsActive && a.Description.Contains(word, StringComparison.OrdinalIgnoreCase));
        if (alerts.Any(a => a.IsActive && a.Type == AlertType.Infection)) return (90, "Infection alert – last, then clean the theatre");
        if (Has("latex")) return (0, "Latex allergy – first case in a latex-free theatre");
        if (age < 16) return (10, "Child – early, to keep fasting short");
        if (Has("diabet")) return (20, "Diabetes – early, to keep fasting short");
        return anaesthetic is AnaestheticType.General or AnaestheticType.Regional ? (40, null) : (50, null);
    }

    public async Task<ListSuggestion?> SuggestAsync(Guid sessionId, CancellationToken ct = default)
    {
        var s = await theatre.Sessions.AsNoTracking().Include(x => x.Bookings).FirstOrDefaultAsync(x => x.Id == sessionId, ct);
        if (s is null) return null;
        var set = await SettingsAsync(ct);
        var cases = s.Bookings.Where(b => b.Status is not (BookingStatus.Cancelled or BookingStatus.DidNotAttend)).OrderBy(b => b.Order).ToList();
        var ids = cases.Select(b => b.PatientId).Distinct().ToList();
        var people = await patients.Patients.AsNoTracking().Include(p => p.Alerts).Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var past = await PastTimesAsync(cases.Select(c => c.Procedure), ct);
        var ranked = cases.Select(b =>
        {
            var p = people[b.PatientId];
            var (rank, reason) = Rank(NzTime.Age(p.DateOfBirth, s.Date), p.Alerts, b.Anaesthetic);
            int? predicted = past.TryGetValue(b.Procedure, out var m) ? m : null;
            return (b, p, rank, reason, predicted);
        }).OrderBy(x => x.rank).ThenByDescending(x => x.predicted ?? x.b.DurationMinutes).ThenBy(x => x.b.Order).ToList();
        var list = ranked.Select((x, i) => new SuggestedCase(x.b.Id, cases.IndexOf(x.b) + 1, i + 1, Sf.Name(x.p), x.b.Procedure, x.b.Anaesthetic.ToString(), x.b.DurationMinutes, x.predicted,
            x.reason ?? (x.rank == 40 ? "General or regional anaesthetic – before local and sedation cases" : null))).ToList();
        var total = ranked.Sum(x => x.predicted ?? x.b.DurationMinutes) + set.TurnaroundMinutes * Math.Max(0, ranked.Count - 1);
        var end = s.StartTime.AddMinutes(total);
        var overrun = Math.Max(0, (int)(s.StartTime.ToTimeSpan() + TimeSpan.FromMinutes(total) - s.EndTime.ToTimeSpan()).TotalMinutes);
        var changed = list.Any(c => c.CurrentOrder != c.SuggestedOrder);
        var canApply = s.Date >= NzTime.Today(clock) && cases.All(b => b.Status is BookingStatus.Booked or BookingStatus.Confirmed or BookingStatus.Arrived);
        return new(s.Id, s.Date, s.StartTime, s.EndTime, list, end, overrun, changed, canApply);
    }

    /// <summary>Puts the list in the order the staff chose (usually the suggested one). Only before the first case goes in.</summary>
    public async Task<IReadOnlyList<string>> ApplyOrderAsync(Guid sessionId, IReadOnlyList<Guid> order, string user, CancellationToken ct = default)
    {
        var s = await theatre.Sessions.Include(x => x.Bookings).FirstOrDefaultAsync(x => x.Id == sessionId, ct);
        if (s is null) return ["Choose a list."];
        if (s.Date < NzTime.Today(clock)) return ["This list has already happened."];
        var cases = s.Bookings.Where(b => b.Status is not (BookingStatus.Cancelled or BookingStatus.DidNotAttend)).ToList();
        if (cases.Any(b => b.Status is not (BookingStatus.Booked or BookingStatus.Confirmed or BookingStatus.Arrived))) return ["The list has started – change the order on the list itself."];
        if (order.Count != cases.Count || order.Distinct().Count() != order.Count || order.Any(id => cases.All(b => b.Id != id))) return ["The order must include every case on the list once."];
        for (var i = 0; i < order.Count; i++) cases.First(b => b.Id == order[i]).Order = i + 1;
        await theatre.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Reorder", "TheatreSession", sessionId.ToString(), reason: "list order changed from utilisation suggestion", ct: ct);
        return [];
    }
}
