using System.Globalization;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Lis;

/// <summary>Request body for POST /api/lis/tests.</summary>
public sealed record TestInput(Guid? Id, string Code, string Name, string Department, string Specimen, string? Container, bool IsText, string? Unit, int Decimals,
    decimal? RefLow, decimal? RefHigh, decimal? CriticalLow, decimal? CriticalHigh, int TurnaroundHours, bool IsActive);
/// <summary>Request body for POST /api/lis/orders.</summary>
public sealed record LisOrderInput(Guid PatientId, IReadOnlyList<Guid> TestIds, LisPriority Priority, LisSource Source, string? ClinicalNotes, string? Requester, IReadOnlyList<Guid>? PanelIds = null);
/// <summary>Input to LisService.SaveRangesAsync.</summary>
public sealed record RangeInput(string? Sex, int AgeFromYears, int AgeToYears, decimal? Low, decimal? High, decimal? CriticalLow, decimal? CriticalHigh);
/// <summary>Request body for POST /api/lis/panels.</summary>
public sealed record PanelInput(Guid? Id, string Code, string Name, string TestCodes, bool IsActive);
/// <summary>Input to LisService.EnterAsync.</summary>
public sealed record ResultEntry(Guid TestId, decimal? Value, string? Text);
/// <summary>Request body for POST /api/lis/orders/{id:guid}/authorise.</summary>
public sealed record AuthoriseInput(string? Comment, string? CriticalToldTo);
/// <summary>Request body for POST /api/lis/orders/{id:guid}/amend.</summary>
public sealed record AmendInput(Guid TestId, decimal? Value, string? Text, string? Reason, string? CriticalToldTo = null);
/// <summary>Request body for POST /api/lis/qc.</summary>
public sealed record QcInput(Guid TestId, string Level, decimal Target, decimal Sd, decimal Value, string? Note);
/// <summary>Request body for PUT /api/lis/settings.</summary>
public sealed record LisSettingsInput(bool RequireQc, int UrgentHours, int StatHours);

/// <summary>Input to LisService.LisOrderRow.</summary>
public sealed record ResultRow(Guid TestId, string Code, string Name, string Department, bool IsText, string? Unit, string? Range, decimal? Value, string? Display, string? Flag,
    DateTimeOffset? EnteredAt, string? EnteredBy, string? Source, string? Delta = null);
/// <summary>Returned by LisService.ListAsync, LisService.ForPatientAsync and others.</summary>
public sealed record LisOrderRow(Guid Id, string Number, Guid PatientId, string Patient, string? Nhi, int? Age, string Sex, string Priority, string Source, string? ClinicalNotes,
    string? Requester, string Status, DateTimeOffset RequestedAt, string RequestedBy, DateTimeOffset? CollectedAt, string? CollectedBy, DateTimeOffset? ReceivedAt, string? RejectReason,
    DateTimeOffset? AuthorisedAt, string? AuthorisedBy, string? Comment, bool Critical, string? CriticalToldTo, DateTimeOffset? CriticalToldAt, string? Amendments, string Specimens,
    string Tests, int ResultsIn, int ResultsTotal, bool HasCritical, bool HasAbnormal, int? DueInMinutes, bool Overdue, bool Filed, IReadOnlyList<ResultRow> Results);
/// <summary>Returned by LisService.RecordQcAsync, LisService.QcAsync and others.</summary>
public sealed record QcRow(Guid Id, Guid TestId, string Test, string Level, decimal Target, decimal Sd, decimal Value, decimal Z, string Outcome, string? Note, DateTimeOffset At, string By);
/// <summary>Returned by LisService.ImportAsync.</summary>
public sealed record ImportResult(int Filed, IReadOnlyList<string> Problems);
/// <summary>Returned by LisService.StatsAsync.</summary>
public sealed record LisStats(DateOnly From, DateOnly To, int Ordered, int Received, int Authorised, int Rejected, int Cancelled, int Critical, int? MedianTurnaroundMinutes,
    int Late, int QcRuns, int QcFails, IReadOnlyList<KeyValuePair<string, int>> ByDepartment, IReadOnlyList<KeyValuePair<string, int>> RejectReasons);

/// <summary>In-house laboratory from order to authorised result (0.59.0, ADR 0076).</summary>
public sealed class LisService(LisDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Departments = ["Biochemistry", "Haematology", "Coagulation", "Microbiology", "Blood gases", "Immunology", "Other"];
    public static readonly string[] Specimens = ["Blood", "Urine", "Swab", "Sputum", "Faeces", "CSF", "Fluid", "Tissue", "Other"];
    public static readonly string[] QcLevels = ["Low", "Normal", "High"];

    // ------------------------------------------------------------------ settings
    public async Task<LisSettings> SettingsAsync(CancellationToken ct = default)
    {
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is not null) return s;
        db.Settings.Add(s = new LisSettings());
        await db.SaveChangesAsync(ct);
        return s;
    }

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(LisSettingsInput r, string user, CancellationToken ct = default)
    {
        if (r.StatHours is < 1 or > 24 || r.UrgentHours is < 1 or > 72) return ["Turnaround targets: immediate 1–24 hours, urgent 1–72 hours."];
        if (r.StatHours > r.UrgentHours) return ["Immediate must be no longer than urgent."];
        var s = await SettingsAsync(ct);
        (s.RequireQc, s.UrgentHours, s.StatHours, s.UpdatedAt, s.UpdatedBy) = (r.RequireQc, r.UrgentHours, r.StatHours, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Settings", "LisSettings", "1", reason: $"QC before authorising {(r.RequireQc ? "on" : "off")}; urgent {r.UrgentHours} h; immediate {r.StatHours} h", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ tests
    public async Task<IReadOnlyList<LisTest>> TestsAsync(CancellationToken ct = default) => await db.Tests.AsNoTracking().OrderBy(t => t.Department).ThenBy(t => t.Name).ToListAsync(ct);

    public async Task<(LisTest? Test, IReadOnlyList<string> Errors)> SaveTestAsync(TestInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = (r.Code ?? "").Trim().ToUpperInvariant();
        var name = (r.Name ?? "").Trim();
        if (code.Length is < 1 or > 20) errors.Add("Enter a short code for the test (up to 20 letters).");
        if (name.Length is < 2 or > 150) errors.Add("Enter the test's name.");
        if (!Departments.Contains(r.Department, StringComparer.Ordinal)) errors.Add("Choose the department.");
        if (!Specimens.Contains(r.Specimen, StringComparer.Ordinal)) errors.Add("Choose the specimen type.");
        if (r.Decimals is < 0 or > 4) errors.Add("Decimal places must be 0 to 4.");
        if (r.TurnaroundHours is < 1 or > 2160) errors.Add("Turnaround must be 1 to 2160 hours.");
        if (!r.IsText)
        {
            if (r.RefLow is { } lo && r.RefHigh is { } hi && lo > hi) errors.Add("The reference low must not be above the reference high.");
            if (r.CriticalLow is { } cl && r.RefLow is { } rl && cl > rl) errors.Add("The critical low must not be above the reference low.");
            if (r.CriticalHigh is { } ch && r.RefHigh is { } rh && ch < rh) errors.Add("The critical high must not be below the reference high.");
        }
        if (errors.Count == 0 && await db.Tests.AnyAsync(x => x.Code == code && x.Id != r.Id, ct)) errors.Add($"Another test already uses the code {code}.");
        LisTest? t = null;
        if (r.Id is { } id && (t = await db.Tests.SingleOrDefaultAsync(x => x.Id == id, ct)) is null) errors.Add("Test not found.");
        if (errors.Count > 0) return (null, errors);
        if (t is null) db.Tests.Add(t = new LisTest { Code = code, Name = name, Department = r.Department, Specimen = r.Specimen });
        (t.Code, t.Name, t.Department, t.Specimen, t.Container, t.IsText, t.Unit, t.Decimals, t.TurnaroundHours, t.IsActive) =
            (code, name, r.Department, r.Specimen, Trim(r.Container, 60), r.IsText, r.IsText ? null : Trim(r.Unit, 30), r.Decimals, r.TurnaroundHours, r.IsActive);
        (t.RefLow, t.RefHigh, t.CriticalLow, t.CriticalHigh) = r.IsText ? (null, null, null, null) : (r.RefLow, r.RefHigh, r.CriticalLow, r.CriticalHigh);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "LisTest", t.Id.ToString(), reason: $"{code} {name}", ct: ct);
        return (t, []);
    }

    /// <summary>N, L, H, LL or HH for a number against the test's limits.</summary>
    public static string? FlagFor(LisTest t, decimal? v) => FlagFor(t, v, null);

    /// <summary>0.80: flags against the patient's own range (sex and age band) when one is set, otherwise the test's range.</summary>
    public static string? FlagFor(LisTest t, decimal? v, LisRange? r)
    {
        if (t.IsText || v is not { } x) return null;
        var (lo, hi, cl, ch) = r is null ? (t.RefLow, t.RefHigh, t.CriticalLow, t.CriticalHigh) : (r.Low, r.High, r.CriticalLow ?? t.CriticalLow, r.CriticalHigh ?? t.CriticalHigh);
        if (cl is { } a && x < a) return "LL";
        if (ch is { } b && x > b) return "HH";
        if (lo is { } c && x < c) return "L";
        if (hi is { } d && x > d) return "H";
        return "N";
    }

    /// <summary>0.80: the most specific range for this sex and age (sex-specific beats both; narrower age band beats wider).</summary>
    public static LisRange? RangeFor(IEnumerable<LisRange> ranges, string? sex, int? age) =>
        age is not { } a ? null : ranges.Where(r => (r.Sex == null || string.Equals(r.Sex, sex, StringComparison.Ordinal)) && a >= r.AgeFromYears && (r.AgeToYears == 0 || a < r.AgeToYears))
            .OrderBy(r => r.Sex == null ? 1 : 0).ThenBy(r => (r.AgeToYears == 0 ? 200 : r.AgeToYears) - r.AgeFromYears).FirstOrDefault();

    /// <summary>0.80: delta check text when the change from the previous value is larger than allowed, else null.</summary>
    public static string? DeltaFor(LisTest t, decimal value, decimal? previous, DateTimeOffset? previousAt)
    {
        if (t.DeltaPercent is not { } limit || limit <= 0 || previous is not { } p || p == 0) return null;
        var change = (value - p) / Math.Abs(p) * 100m;
        if (Math.Abs(change) <= limit) return null;
        var when = previousAt is { } w ? $" since {NzTime.NzDate(w).ToString("d MMM yyyy", CultureInfo.GetCultureInfo("en-NZ"))}" : "";
        return $"{(change > 0 ? "+" : "")}{Math.Round(change, 0)}%{when}";
    }

    public static string SexCode(BirthSex s) => s switch { BirthSex.Female => "F", BirthSex.Male => "M", _ => "" };

    // ------------------------------------------------------------------ 0.80 ranges and panels
    public async Task<IReadOnlyList<LisRange>> RangesAsync(Guid testId, CancellationToken ct = default) =>
        await db.Ranges.AsNoTracking().Where(r => r.TestId == testId).OrderBy(r => r.Sex).ThenBy(r => r.AgeFromYears).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> SaveRangesAsync(Guid testId, IReadOnlyList<RangeInput>? ranges, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var t = await db.Tests.SingleOrDefaultAsync(x => x.Id == testId, ct);
        if (t is null) return ["Test not found."];
        if (t.IsText) return ["Text results have no ranges."];
        var list = ranges ?? [];
        if (list.Count > 40) errors.Add("Up to 40 ranges per test.");
        foreach (var r in list)
        {
            if (r.Sex is not (null or "" or "F" or "M")) errors.Add("Sex must be F, M or blank for both.");
            if (r.AgeFromYears is < 0 or > 130 || r.AgeToYears is < 0 or > 130 || (r.AgeToYears != 0 && r.AgeToYears <= r.AgeFromYears)) errors.Add("Check the ages: from 0–130, and 'to' after 'from' (0 = no upper age).");
            if (r.Low is { } lo && r.High is { } hi && lo >= hi) errors.Add("The low limit must be below the high limit.");
            if (r.Low is null && r.High is null) errors.Add("Give a low or high limit for each range.");
        }
        if (errors.Count > 0) return [.. errors.Distinct()];
        db.Ranges.RemoveRange(db.Ranges.Where(r => r.TestId == testId));
        db.Ranges.AddRange(list.Select(r => new LisRange { TestId = testId, Sex = string.IsNullOrEmpty(r.Sex) ? null : r.Sex, AgeFromYears = r.AgeFromYears, AgeToYears = r.AgeToYears, Low = r.Low, High = r.High, CriticalLow = r.CriticalLow, CriticalHigh = r.CriticalHigh }));
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "LisRanges", testId.ToString(), reason: $"{t.Code}: {list.Count} range(s)", ct: ct);
        return [];
    }

    public async Task<string?> SetDeltaAsync(Guid testId, decimal? percent, string user, CancellationToken ct = default)
    {
        var t = await db.Tests.SingleOrDefaultAsync(x => x.Id == testId, ct);
        if (t is null) return "Test not found.";
        if (percent is { } p && (p <= 0 || p > 1000)) return "Give a percentage from 1 to 1000, or leave it blank for no check.";
        t.DeltaPercent = percent;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "LisTest", t.Id.ToString(), reason: $"{t.Code} delta check {percent?.ToString(CultureInfo.InvariantCulture) ?? "off"}", ct: ct);
        return null;
    }

    public async Task<IReadOnlyList<LisPanel>> PanelsAsync(CancellationToken ct = default) => await db.Panels.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> SavePanelAsync(PanelInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var code = r.Code?.Trim().ToUpperInvariant() ?? "";
        var codes = (r.TestCodes ?? "").Split(',', ';', ' ').Select(x => x.Trim().ToUpperInvariant()).Where(x => x.Length > 0).Distinct().ToList();
        if (code.Length is < 2 or > 20) errors.Add("Give the panel a short code (2–20 characters).");
        if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Length > 150) errors.Add("Name the panel.");
        var known = await db.Tests.AsNoTracking().Where(t => t.IsActive).Select(t => t.Code).ToListAsync(ct);
        if (codes.Count is < 1 or > 30) errors.Add("List 1 to 30 test codes.");
        var unknown = codes.Where(c => !known.Contains(c, StringComparer.OrdinalIgnoreCase)).ToList();
        if (unknown.Count > 0) errors.Add($"Not tests in use: {string.Join(", ", unknown)}.");
        if (await db.Panels.AnyAsync(p => p.Code == code && p.Id != (r.Id ?? Guid.Empty), ct)) errors.Add("Another panel has that code.");
        if (errors.Count > 0) return errors;
        var p = r.Id is { } id ? await db.Panels.SingleOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r.Id is not null && p is null) return ["Panel not found."];
        if (p is null) { p = new LisPanel { Code = code, Name = r.Name!.Trim(), TestCodes = "" }; db.Panels.Add(p); }
        (p.Code, p.Name, p.TestCodes, p.IsActive) = (code, r.Name!.Trim(), string.Join(",", codes), r.IsActive);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, r.Id is null ? "Create" : "Update", "LisPanel", p.Id.ToString(), reason: $"{p.Code}: {p.TestCodes}", ct: ct);
        return [];
    }

    // ------------------------------------------------------------------ order steps
    public async Task<(LisOrder? Order, IReadOnlyList<string> Errors)> OrderAsync(LisOrderInput r, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var ids = (r.TestIds ?? []).ToList();
        if (r.PanelIds is { Count: > 0 } panelIds)
        {
            var codes = (await db.Panels.AsNoTracking().Where(x => panelIds.Contains(x.Id) && x.IsActive).Select(x => x.TestCodes).ToListAsync(ct)).SelectMany(c => c.Split(',')).ToList();
            ids.AddRange(await db.Tests.AsNoTracking().Where(t => codes.Contains(t.Code) && t.IsActive).Select(t => t.Id).ToListAsync(ct));
        }
        ids = ids.Distinct().ToList();
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.PatientId, ct);
        if (p is null || p.MergedIntoId is not null) errors.Add("Choose the patient.");
        var tests = await db.Tests.AsNoTracking().Where(t => ids.Contains(t.Id) && t.IsActive).ToListAsync(ct);
        if (ids.Count == 0 || ids.Count > 30) errors.Add("Choose 1 to 30 tests.");
        else if (tests.Count != ids.Count) errors.Add("Choose tests that are in use.");
        if (!Enum.IsDefined(r.Priority)) errors.Add("Choose how urgent it is.");
        if (!Enum.IsDefined(r.Source)) errors.Add("Choose where the order comes from.");
        if (errors.Count > 0) return (null, errors);
        var s = await SettingsAsync(ct);
        var o = new LisOrder
        {
            Number = $"LB{s.NextNumber++:000000}",
            PatientId = r.PatientId,
            Priority = r.Priority,
            Source = r.Source,
            ClinicalNotes = Trim(r.ClinicalNotes, 1000),
            Requester = Trim(r.Requester, 150),
            RequestedAt = clock.GetUtcNow(),
            RequestedBy = user,
            Results = [.. ids.Select(id => new LisResult { TestId = id })]
        };
        db.Orders.Add(o);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "LisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number} {string.Join(' ', tests.Select(t => t.Code))} {r.Priority}", ct: ct);
        return (o, []);
    }

    public async Task<string?> CollectAsync(Guid id, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status != LisStatus.Requested) return "Only a requested order can be collected.";
        (o.Status, o.CollectedAt, o.CollectedBy) = (LisStatus.Collected, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Collect", "LisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: o.Number, ct: ct);
        return null;
    }

    public async Task<string?> ReceiveAsync(Guid id, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status != LisStatus.Collected) return "Only a collected specimen can be received.";
        (o.Status, o.ReceivedAt, o.ReceivedBy) = (LisStatus.Received, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Receive", "LisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: o.Number, ct: ct);
        return null;
    }

    /// <summary>Specimen not usable (haemolysed, clotted, unlabelled, too old…): the order ends and a new one is needed.</summary>
    public async Task<string?> RejectAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status is not (LisStatus.Collected or LisStatus.Received)) return "Only a collected or received specimen can be rejected.";
        if (o.Results.Any(r => r.EnteredAt != null)) return "Results are already entered for this specimen.";
        if (Trim(reason, 300) is not { } why) return "Say why the specimen cannot be used (e.g. haemolysed, unlabelled, clotted).";
        (o.Status, o.RejectReason) = (LisStatus.Rejected, why);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Reject", "LisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number} {why}", ct: ct);
        return null;
    }

    /// <summary>Bench results. A blank entry leaves that test outstanding. When every test has a result the order is ready to authorise.</summary>
    public async Task<string?> EnterAsync(Guid id, IReadOnlyList<ResultEntry> entries, string user, string source = "bench", CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status is not (LisStatus.Received or LisStatus.Resulted)) return "Results can be entered once the specimen is received, and before authorising.";
        var tests = await db.Tests.AsNoTracking().ToDictionaryAsync(t => t.Id, ct);
        var now = clock.GetUtcNow();
        var changed = new List<string>();
        var pt = await patients.Patients.AsNoTracking().Where(x => x.Id == o.PatientId).Select(x => new { x.Sex, x.DateOfBirth }).SingleOrDefaultAsync(ct);
        var sex = pt is null ? null : SexCode(pt.Sex);
        int? age = pt is null ? null : NzTime.Age(pt.DateOfBirth, NzTime.NzDate(now));
        var testIds = (entries ?? []).Select(e => e.TestId).ToList();
        var ranges = (await db.Ranges.AsNoTracking().Where(x => testIds.Contains(x.TestId)).ToListAsync(ct)).ToLookup(x => x.TestId);
        var previous = await db.Results.AsNoTracking().Where(x => testIds.Contains(x.TestId) && x.Value != null && x.OrderId != o.Id)
            .Join(db.Orders.AsNoTracking().Where(x => x.PatientId == o.PatientId && x.Status == LisStatus.Authorised), x => x.OrderId, y => y.Id, (x, y) => new { x.TestId, x.Value, y.AuthorisedAt })
            .ToListAsync(ct);
        foreach (var e in entries ?? [])
        {
            var res = o.Results.SingleOrDefault(r => r.TestId == e.TestId);
            if (res is null) return "That test is not on this order.";
            var t = tests[e.TestId];
            if (t.IsText)
            {
                if (Trim(e.Text, 2000) is not { } txt) continue;
                (res.Text, res.Value, res.Flag) = (txt, null, null);
            }
            else
            {
                if (e.Value is not { } v) continue;
                if (v is < -1000000 or > 100000000) return $"{t.Name}: the value is out of range.";
                (res.Value, res.Text, res.Flag) = (Math.Round(v, t.Decimals, MidpointRounding.AwayFromZero), null, null);
                res.Flag = FlagFor(t, res.Value, RangeFor(ranges[t.Id], sex, age));
                var last = previous.Where(x => x.TestId == t.Id).OrderByDescending(x => x.AuthorisedAt).FirstOrDefault();
                res.Delta = DeltaFor(t, res.Value!.Value, last?.Value, last?.AuthorisedAt);
            }
            (res.EnteredAt, res.EnteredBy, res.Source) = (now, user, source);
            changed.Add(t.Code);
        }
        if (changed.Count == 0) return "Enter at least one result.";
        o.Status = o.Results.All(r => r.EnteredAt != null) ? LisStatus.Resulted : LisStatus.Received;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Result", "LisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number} {string.Join(' ', changed)} ({source})", ct: ct);
        return null;
    }

    /// <summary>Analyser results from a file (the fallback for any analyser link): one line per result, "lab number,test code,value". Lines that cannot be filed are listed.</summary>
    public async Task<ImportResult> ImportAsync(string? text, string user, CancellationToken ct = default)
    {
        var problems = new List<string>();
        var filed = 0;
        var lines = (text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length > 5000) return new(0, ["The file has more than 5000 lines – split it."]);
        var tests = await db.Tests.AsNoTracking().ToDictionaryAsync(t => t.Code, StringComparer.Ordinal, ct);
        var n = 0;
        foreach (var line in lines)
        {
            n++;
            var parts = line.Split(',', StringSplitOptions.TrimEntries);
            if (parts.Length < 3) { problems.Add($"Line {n}: expected lab number, test code, value."); continue; }
            if (n == 1 && !parts[0].StartsWith("LB", StringComparison.OrdinalIgnoreCase)) continue; // heading
            var number = parts[0].ToUpperInvariant();
            var code = parts[1].ToUpperInvariant();
            if (!tests.TryGetValue(code, out var t)) { problems.Add($"Line {n}: unknown test {code}."); continue; }
            var order = await db.Orders.AsNoTracking().Where(x => x.Number == number).Select(x => new { x.Id }).SingleOrDefaultAsync(ct);
            if (order is null) { problems.Add($"Line {n}: lab number {number} not found."); continue; }
            ResultEntry entry;
            if (t.IsText) entry = new(t.Id, null, line.Split(',', 3)[2].Trim());
            else if (decimal.TryParse(parts[2], NumberStyles.Number, CultureInfo.InvariantCulture, out var v)) entry = new(t.Id, v, null);
            else { problems.Add($"Line {n}: {parts[2]} is not a number."); continue; }
            var err = await EnterAsync(order.Id, [entry], user, "analyser", ct);
            if (err is null) filed++; else problems.Add($"Line {n}: {number} {code}: {err}");
        }
        return new(filed, problems);
    }

    /// <summary>Scientist's authorisation. Every test needs a result; a critical result must say who was told; with the QC setting on, each test needs a passing QC run today and no failed run since.</summary>
    public async Task<string?> AuthoriseAsync(Guid id, AuthoriseInput r, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status != LisStatus.Resulted) return o.Status == LisStatus.Received ? "Some results are still outstanding." : "Only a resulted order can be authorised.";
        var critical = o.Results.Any(x => x.Flag is "LL" or "HH");
        if (critical && Trim(r.CriticalToldTo, 150) is null) return "A critical result must be phoned through straight away – say who was told (name and role).";
        if ((await SettingsAsync(ct)).RequireQc)
        {
            var tests = await db.Tests.AsNoTracking().ToDictionaryAsync(t => t.Id, ct);
            foreach (var res in o.Results)
                if (!await QcOkAsync(res.TestId, ct)) return $"{tests[res.TestId].Name}: no passing quality control run today (or a failed run since) – run QC first.";
        }
        var now = clock.GetUtcNow();
        (o.Status, o.AuthorisedAt, o.AuthorisedBy, o.Comment, o.Critical) = (LisStatus.Authorised, now, user, Trim(r.Comment, 2000), critical);
        if (critical) (o.CriticalToldTo, o.CriticalToldAt) = (Trim(r.CriticalToldTo, 150), now);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Authorise", "LisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number}{(critical ? $" CRITICAL told {o.CriticalToldTo}" : "")}", ct: ct);
        return null;
    }

    /// <summary>Change an authorised result: the old value and reason are kept in the order's amendment record.</summary>
    public async Task<string?> AmendAsync(Guid id, AmendInput r, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status != LisStatus.Authorised) return "Only an authorised result can be amended.";
        if (Trim(r.Reason, 300) is not { } why) return "Say why the result is changed.";
        var res = o.Results.SingleOrDefault(x => x.TestId == r.TestId);
        if (res is null) return "That test is not on this order.";
        var t = await db.Tests.AsNoTracking().SingleAsync(x => x.Id == r.TestId, ct);
        var old = t.IsText ? res.Text : res.Value?.ToString(CultureInfo.InvariantCulture);
        if (t.IsText) { if (Trim(r.Text, 2000) is not { } txt) return "Enter the new result."; res.Text = txt; }
        else { if (r.Value is not { } v) return "Enter the new result."; res.Value = Math.Round(v, t.Decimals, MidpointRounding.AwayFromZero); res.Flag = FlagFor(t, res.Value); }
        var now = clock.GetUtcNow();
        (res.EnteredAt, res.EnteredBy, res.Source) = (now, user, "amended");
        var line = $"[{now.ToNz():dd/MM/yyyy HH\\:mm} {user}] {t.Code} {old} → {(t.IsText ? res.Text : res.Value?.ToString(CultureInfo.InvariantCulture))}: {why}";
        var all = o.Amendments is null ? line : o.Amendments + "\n" + line;
        if (all.Length > 8000) return "The order has too many amendments.";
        o.Amendments = all;
        if (res.Flag is "LL" or "HH")
        {
            if (Trim(r.CriticalToldTo, 150) is not { } told) return "The new result is critical – phone it through and say who was told (name and role).";
            (o.Critical, o.CriticalToldTo, o.CriticalToldAt) = (true, told, now);
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Amend", "LisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number} {t.Code}: {why}", ct: ct);
        return null;
    }

    public async Task<string?> CancelAsync(Guid id, string? reason, string user, CancellationToken ct = default)
    {
        var (o, err) = await FindAsync(id, ct);
        if (o is null) return err;
        if (o.Status is not (LisStatus.Requested or LisStatus.Collected)) return "Only an order not yet in the lab can be cancelled.";
        if (Trim(reason, 300) is not { } why) return "Say why the order is cancelled.";
        (o.Status, o.CancelReason) = (LisStatus.Cancelled, why);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Cancel", "LisOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number} {why}", ct: ct);
        return null;
    }

    public async Task SetFiledAsync(Guid id, Guid reportId, CancellationToken ct = default)
    {
        var o = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return;
        o.FiledReportId = reportId;
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ quality control
    /// <summary>Records a QC run. Westgard: more than 2 SD from target is a warning, more than 3 SD is a fail.</summary>
    public async Task<(QcRow? Row, string? Error)> RecordQcAsync(QcInput r, string user, CancellationToken ct = default)
    {
        var t = await db.Tests.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.TestId, ct);
        if (t is null || t.IsText) return (null, "Choose a test with a number result.");
        if (!QcLevels.Contains(r.Level, StringComparer.Ordinal)) return (null, "Choose the control level.");
        if (r.Sd <= 0) return (null, "The standard deviation must be more than 0.");
        var z = (r.Value - r.Target) / r.Sd;
        var outcome = Math.Abs(z) > 3 ? QcOutcome.Fail : Math.Abs(z) > 2 ? QcOutcome.Warn : QcOutcome.Pass;
        if (outcome == QcOutcome.Fail && Trim(r.Note, 300) is null) return (null, "A failed control needs a note of what was done (e.g. recalibrated, new reagent).");
        var q = new LisQc { TestId = t.Id, Level = r.Level, Target = r.Target, Sd = r.Sd, Value = r.Value, Outcome = outcome, Note = Trim(r.Note, 300), At = clock.GetUtcNow(), By = user };
        db.Qc.Add(q);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Qc", "LisTest", t.Id.ToString(), reason: $"{t.Code} {r.Level} {r.Value} ({outcome})", ct: ct);
        return (ToQc(q, t.Name), null);
    }

    public async Task<IReadOnlyList<QcRow>> QcAsync(DateOnly date, CancellationToken ct = default)
    {
        var a = NzTime.StartOfDay(date);
        var b = NzTime.StartOfDay(date.AddDays(1));
        var names = await db.Tests.AsNoTracking().ToDictionaryAsync(t => t.Id, t => t.Name, ct);
        return [.. (await db.Qc.AsNoTracking().Where(q => q.At >= a && q.At < b).OrderByDescending(q => q.At).ToListAsync(ct)).Select(q => ToQc(q, names[q.TestId]))];
    }

    private async Task<bool> QcOkAsync(Guid testId, CancellationToken ct)
    {
        var t = await db.Tests.AsNoTracking().SingleAsync(x => x.Id == testId, ct);
        if (t.IsText) return true;
        var a = NzTime.StartOfDay(NzTime.Today(clock));
        var runs = await db.Qc.AsNoTracking().Where(q => q.TestId == testId && q.At >= a).OrderBy(q => q.At).Select(q => q.Outcome).ToListAsync(ct);
        var lastFail = runs.LastIndexOf(QcOutcome.Fail);
        return runs.Skip(lastFail + 1).Any(x => x != QcOutcome.Fail);
    }

    private static QcRow ToQc(LisQc q, string test) =>
        new(q.Id, q.TestId, test, q.Level, q.Target, q.Sd, q.Value, Math.Round((q.Value - q.Target) / q.Sd, 2), q.Outcome.ToString(), q.Note, q.At, q.By);

    // ------------------------------------------------------------------ views
    /// <summary>Orders in a view: "collect" (to collect), "receive" (collected, not yet in the lab), "bench" (in the lab, results outstanding), "authorise", "open" (all unfinished), "recent" (authorised in the last 24 hours).</summary>
    public async Task<IReadOnlyList<LisOrderRow>> ListAsync(string? view, CancellationToken ct = default)
    {
        IQueryable<LisOrder> q = db.Orders.AsNoTracking().Include(o => o.Results);
        var since = clock.GetUtcNow().AddHours(-24);
        q = view switch
        {
            "collect" => q.Where(o => o.Status == LisStatus.Requested),
            "receive" => q.Where(o => o.Status == LisStatus.Collected),
            "bench" => q.Where(o => o.Status == LisStatus.Received),
            "authorise" => q.Where(o => o.Status == LisStatus.Resulted),
            "recent" => q.Where(o => o.Status == LisStatus.Authorised && o.AuthorisedAt >= since),
            _ => q.Where(o => o.Status == LisStatus.Requested || o.Status == LisStatus.Collected || o.Status == LisStatus.Received || o.Status == LisStatus.Resulted)
        };
        var rows = await RowsAsync(await q.ToListAsync(ct), ct);
        return view is "bench" or "authorise"
            ? [.. rows.OrderByDescending(r => r.HasCritical).ThenByDescending(r => r.Overdue).ThenBy(r => r.DueInMinutes)]
            : view == "recent" ? [.. rows.OrderByDescending(r => r.AuthorisedAt)]
            : [.. rows.OrderByDescending(r => Enum.Parse<LisPriority>(r.Priority)).ThenBy(r => r.RequestedAt)];
    }

    public async Task<IReadOnlyList<LisOrderRow>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await RowsAsync(await db.Orders.AsNoTracking().Include(o => o.Results).Where(o => o.PatientId == patientId).OrderByDescending(o => o.RequestedAt).Take(100).ToListAsync(ct), ct);

    public async Task<LisOrderRow?> RowAsync(Guid id, CancellationToken ct = default) =>
        (await RowsAsync(await db.Orders.AsNoTracking().Include(o => o.Results).Where(o => o.Id == id).ToListAsync(ct), ct)).SingleOrDefault();

    private async Task<IReadOnlyList<LisOrderRow>> RowsAsync(List<LisOrder> list, CancellationToken ct)
    {
        var s = await SettingsAsync(ct);
        var tests = await db.Tests.AsNoTracking().ToDictionaryAsync(t => t.Id, ct);
        var pids = list.Select(o => o.PatientId).Distinct().ToList();
        var pts = await patients.Patients.AsNoTracking().Where(p => pids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var now = clock.GetUtcNow();
        var today = NzTime.Today(clock);
        return [.. list.Select(o =>
        {
            var p = pts.GetValueOrDefault(o.PatientId);
            var res = o.Results.Select(r => (r, t: tests[r.TestId])).OrderBy(x => x.t.Department, StringComparer.Ordinal).ThenBy(x => x.t.Name, StringComparer.Ordinal).ToList();
            int? due = null;
            if (o.Status is LisStatus.Received or LisStatus.Resulted && o.ReceivedAt is { } at)
            {
                var hours = o.Priority switch { LisPriority.Stat => s.StatHours, LisPriority.Urgent => s.UrgentHours, _ => res.Max(x => x.t.TurnaroundHours) };
                due = (int)(at.AddHours(hours) - now).TotalMinutes;
            }
            return new LisOrderRow(o.Id, o.Number, o.PatientId, p is null ? "?" : $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p?.Nhi, p is null ? null : NzTime.Age(p.DateOfBirth, today),
                p?.Sex.ToString() ?? "Unknown", o.Priority.ToString(), o.Source.ToString(), o.ClinicalNotes, o.Requester, o.Status.ToString(), o.RequestedAt, o.RequestedBy, o.CollectedAt,
                o.CollectedBy, o.ReceivedAt, o.RejectReason, o.AuthorisedAt, o.AuthorisedBy, o.Comment, o.Critical, o.CriticalToldTo, o.CriticalToldAt, o.Amendments,
                string.Join(", ", res.Select(x => x.t.Container is null ? x.t.Specimen : $"{x.t.Specimen} – {x.t.Container}").Distinct(StringComparer.Ordinal)),
                string.Join(", ", res.Select(x => x.t.Code)), res.Count(x => x.r.EnteredAt != null), res.Count, res.Any(x => x.r.Flag is "LL" or "HH"),
                res.Any(x => x.r.Flag is "L" or "H" or "LL" or "HH"), due, due < 0, o.FiledReportId is not null,
                [.. res.Select(x => new ResultRow(x.t.Id, x.t.Code, x.t.Name, x.t.Department, x.t.IsText, x.t.Unit, Range(x.t), x.r.Value,
                    x.t.IsText ? x.r.Text : x.r.Value?.ToString("F" + x.t.Decimals, CultureInfo.InvariantCulture), x.r.Flag, x.r.EnteredAt, x.r.EnteredBy, x.r.Source, x.r.Delta))]);
        })];
    }

    public static string? Range(LisTest t) => t.IsText ? null : (t.RefLow, t.RefHigh) switch
    {
        ({ } lo, { } hi) => $"{lo.ToString("0.####", CultureInfo.InvariantCulture)}–{hi.ToString("0.####", CultureInfo.InvariantCulture)}",
        ({ } lo, null) => $"> {lo.ToString("0.####", CultureInfo.InvariantCulture)}",
        (null, { } hi) => $"< {hi.ToString("0.####", CultureInfo.InvariantCulture)}",
        _ => null
    };

    public async Task<LisStats> StatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var start = NzTime.StartOfDay(from);
        var end = NzTime.StartOfDay(to.AddDays(1));
        var rows = await db.Orders.AsNoTracking().Include(o => o.Results).Where(o => o.RequestedAt >= start && o.RequestedAt < end).ToListAsync(ct);
        var tests = await db.Tests.AsNoTracking().ToDictionaryAsync(t => t.Id, ct);
        var done = rows.Where(o => o.AuthorisedAt != null && o.ReceivedAt != null).ToList();
        var tat = done.Select(o => (int)(o.AuthorisedAt!.Value - o.ReceivedAt!.Value).TotalMinutes).Order().ToList();
        var late = done.Count(o => (o.AuthorisedAt!.Value - o.ReceivedAt!.Value).TotalHours >
            (o.Priority switch { LisPriority.Stat => s.StatHours, LisPriority.Urgent => s.UrgentHours, _ => o.Results.Max(r => tests[r.TestId].TurnaroundHours) }));
        var qc = await db.Qc.AsNoTracking().Where(q => q.At >= start && q.At < end).Select(q => q.Outcome).ToListAsync(ct);
        return new LisStats(from, to, rows.Count, rows.Count(o => o.ReceivedAt != null), done.Count, rows.Count(o => o.Status == LisStatus.Rejected),
            rows.Count(o => o.Status == LisStatus.Cancelled), rows.Count(o => o.Critical), tat.Count == 0 ? null : tat[tat.Count / 2], late, qc.Count, qc.Count(x => x == QcOutcome.Fail),
            [.. rows.SelectMany(o => o.Results).GroupBy(r => tests[r.TestId].Department).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))],
            [.. rows.Where(o => o.RejectReason != null).GroupBy(o => o.RejectReason!).OrderByDescending(g => g.Count()).Take(10).Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))]);
    }

    public async Task<int> MergeAsync(Guid survivorId, Guid duplicateId, CancellationToken ct = default) =>
        await db.Orders.Where(o => o.PatientId == duplicateId).ExecuteUpdateAsync(x => x.SetProperty(o => o.PatientId, survivorId), ct);

    // ------------------------------------------------------------------ helpers
    private async Task<(LisOrder? Order, string? Error)> FindAsync(Guid id, CancellationToken ct)
    {
        var o = await db.Orders.Include(x => x.Results).SingleOrDefaultAsync(x => x.Id == id, ct);
        return o is null ? (null, "Order not found.") : (o, null);
    }

    private static string? Trim(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();
}
