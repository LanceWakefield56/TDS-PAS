using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BrightPAS.Core;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Insight;

/// <summary>Request body for POST /api/reports/saved.</summary>
public sealed record ReportInput(Guid? Id, string Name, bool Shared, ReportDefinition Definition);

/// <summary>Saved reports and the run log (0.76.0). Running happens in the web host, which loads the dataset and checks governance.</summary>
public sealed class ReportService(RptDbContext db, TimeProvider clock)
{
    public static string ToJson(ReportDefinition d) => JsonSerializer.Serialize(d, JsonSerializerOptions.Web);
    public static ReportDefinition? FromJson(string s)
    {
        try { return JsonSerializer.Deserialize<ReportDefinition>(s, JsonSerializerOptions.Web); }
        catch (JsonException) { return null; }
    }

    public async Task<IReadOnlyList<SavedReport>> ListAsync(string user, bool all, CancellationToken ct = default) =>
        await db.Reports.AsNoTracking().Where(r => all || r.Shared || r.Owner == user).OrderBy(r => r.Name).ToListAsync(ct);

    public Task<SavedReport?> GetAsync(Guid id, CancellationToken ct = default) => db.Reports.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct);

    public async Task<(SavedReport? Report, IReadOnlyList<string> Errors)> SaveAsync(ReportInput r, DatasetInfo? ds, string user, bool manage, CancellationToken ct = default)
    {
        var e = new List<string>();
        var name = (r.Name ?? "").Trim();
        if (name.Length is 0 or > 120) e.Add("Give the report a name (up to 120 characters).");
        if (ds is null) e.Add("Pick a dataset you can use.");
        else e.AddRange(ReportEngine.Check(ds, r.Definition, identifiable: true));
        var json = ToJson(r.Definition);
        if (json.Length > 4000) e.Add("The report has too many columns or filters.");
        if (e.Count > 0) return (null, e);
        SavedReport? row;
        if (r.Id is { } id)
        {
            row = await db.Reports.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (row is null) return (null, ["That report no longer exists."]);
            if (!manage && !string.Equals(row.Owner, user, StringComparison.Ordinal)) return (null, ["Only the person who made the report can change it."]);
        }
        else
        {
            row = new SavedReport { Owner = user, CreatedAt = clock.GetUtcNow() };
            db.Reports.Add(row);
        }
        row.Name = name; row.Dataset = ds!.Id; row.Definition = json; row.Shared = r.Shared; row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return (row, []);
    }

    public async Task<string?> DeleteAsync(Guid id, string user, bool manage, CancellationToken ct = default)
    {
        var row = await db.Reports.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return "That report no longer exists.";
        if (!manage && !string.Equals(row.Owner, user, StringComparison.Ordinal)) return "Only the person who made the report can delete it.";
        db.Reports.Remove(row);
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task LogAsync(Guid? reportId, string dataset, int rows, bool exported, string user, CancellationToken ct = default)
    {
        db.Runs.Add(new ReportRun { ReportId = reportId, Dataset = dataset, Rows = rows, Exported = exported, By = user, At = clock.GetUtcNow() });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ReportRun>> RunsAsync(int take, CancellationToken ct = default) =>
        await db.Runs.AsNoTracking().OrderByDescending(r => r.At).Take(Math.Clamp(take, 1, 500)).ToListAsync(ct);
}

/// <summary>Request body for PUT /api/warehouse/settings.</summary>
public sealed record WarehouseSettingsInput(bool NightlyLoad, int DaysBack, int LoadHour);
/// <summary>Returned by WarehouseService.LoadAsync and WarehouseService.NightlyAsync.</summary>
public sealed record LoadResult(int Facts, int Days, IReadOnlyList<string> Problems);
/// <summary>Returned by WarehouseService.FactsAsync.</summary>
public sealed record FactRow(DateOnly Day, string Member, int Count, decimal? Amount);

/// <summary>
/// The data warehouse (0.76.0): one table of daily facts – for each dataset, day and dimension member, how many rows and their money total.
/// A load replaces the facts for the days it covers, so loading again is safe. BI tools read dw.Facts (see the connection files).
/// </summary>
public sealed class WarehouseService(DwDbContext db, TimeProvider clock)
{
    public const string AllMembers = "(all)";

    public async Task<WarehouseSettings> SettingsAsync(CancellationToken ct = default) =>
        await db.Settings.AsNoTracking().SingleOrDefaultAsync(s => s.Id == 1, ct) ?? new WarehouseSettings();

    public async Task<string?> SaveSettingsAsync(WarehouseSettingsInput r, string user, CancellationToken ct = default)
    {
        if (r.DaysBack is < 1 or > 90) return "Reload 1 to 90 days each night.";
        if (r.LoadHour is < 0 or > 23) return "The hour is 0 to 23.";
        var s = await db.Settings.SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (s is null) { s = new WarehouseSettings(); db.Settings.Add(s); }
        s.NightlyLoad = r.NightlyLoad; s.DaysBack = r.DaysBack; s.LoadHour = r.LoadHour; s.UpdatedAt = clock.GetUtcNow(); s.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>Works out the facts for a set of rows (pure, for tests and the load).</summary>
    public static List<Fact> FactsFor(DatasetInfo ds, IEnumerable<object?[]> rows)
    {
        var di = ds.IndexOf(ds.DateColumn);
        var ai = ds.AmountColumn is null ? -1 : ds.IndexOf(ds.AmountColumn);
        var dims = new[] { AllMembers }.Concat(ds.Dimensions).ToArray();
        var facts = new Dictionary<(DateOnly, string, string), Fact>();
        foreach (var r in rows)
        {
            if (r[di] is not DateOnly day) continue;
            foreach (var dim in dims)
            {
                var member = dim == AllMembers ? AllMembers : ReportEngine.Text(r[ds.IndexOf(dim)]) is { Length: > 0 } t ? (t.Length > 100 ? t[..100] : t) : "(blank)";
                if (!facts.TryGetValue((day, dim, member), out var f)) facts[(day, dim, member)] = f = new Fact { Day = day, Dataset = ds.Id, Dimension = dim, Member = member, Amount = ai < 0 ? null : 0 };
                f.Count++;
                if (ai >= 0 && r[ai] is decimal m) f.Amount += m;
            }
        }
        return [.. facts.Values];
    }

    /// <summary>Loads the reporting warehouse for a period, replacing what was there, so it can be run again safely.</summary>
    public async Task<LoadResult> LoadAsync(IReportData data, DateOnly fromDay, DateOnly toDay, string user, CancellationToken ct = default)
    {
        if (toDay < fromDay || toDay.DayNumber - fromDay.DayNumber > 3660) return new(0, 0, ["Pick a range of up to 10 years, start before end."]);
        var started = clock.GetUtcNow();
        var problems = new List<string>();
        var total = 0;
        foreach (var ds in data.Datasets)
        {
            try
            {
                var facts = FactsFor(ds, await data.LoadAsync(ds.Id, fromDay, toDay, ct)).Where(f => f.Day >= fromDay && f.Day <= toDay).ToList();
                var strategy = db.Database.CreateExecutionStrategy();
                await strategy.ExecuteAsync(async () =>
                {
                    db.ChangeTracker.Clear();
                    await using var tx = await db.Database.BeginTransactionAsync(ct);
                    await db.Facts.Where(f => f.Dataset == ds.Id && f.Day >= fromDay && f.Day <= toDay).ExecuteDeleteAsync(ct);
                    db.Facts.AddRange(facts);
                    await db.SaveChangesAsync(ct);
                    await tx.CommitAsync(ct);
                });
                total += facts.Count;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                problems.Add($"{ds.Name}: {ex.Message}");
            }
        }
        db.ChangeTracker.Clear();
        db.Loads.Add(new WarehouseLoad
        {
            FromDay = fromDay,
            ToDay = toDay,
            Facts = total,
            StartedAt = started,
            FinishedAt = clock.GetUtcNow(),
            By = user,
            Problems = problems.Count == 0 ? null : string.Join("\n", problems) is var p && p.Length > 2000 ? p[..2000] : string.Join("\n", problems),
        });
        await db.SaveChangesAsync(ct);
        return new(total, toDay.DayNumber - fromDay.DayNumber + 1, problems);
    }

    /// <summary>The nightly load: once a day after the load hour, reloads the last DaysBack days up to yesterday. Null when not due.</summary>
    public async Task<LoadResult?> NightlyAsync(IReadOnlyList<DatasetInfo> datasets, IReportData data, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        if (!s.NightlyLoad || NzTime.ToNz(clock.GetUtcNow()).Hour < s.LoadHour) return null;
        var yesterday = NzTime.Today(clock).AddDays(-1);
        if (s.LastLoadedFor >= yesterday) return null;
        var r = await LoadAsync(data, yesterday.AddDays(1 - s.DaysBack), yesterday, "nightly load", ct);
        var row = await db.Settings.SingleAsync(x => x.Id == 1, ct);
        row.LastLoadedFor = yesterday;
        await db.SaveChangesAsync(ct);
        return r;
    }

    public async Task<IReadOnlyList<FactRow>> FactsAsync(string dataset, string dimension, DateOnly fromDay, DateOnly toDay, CancellationToken ct = default) =>
        (await db.Facts.AsNoTracking().Where(f => f.Dataset == dataset && f.Dimension == dimension && f.Day >= fromDay && f.Day <= toDay)
            .OrderBy(f => f.Day).ThenBy(f => f.Member).Select(f => new { f.Day, f.Member, f.Count, f.Amount }).ToListAsync(ct))
        .Select(f => new FactRow(f.Day, f.Member, f.Count, f.Amount)).ToList();

    public async Task<IReadOnlyList<(string Dataset, int Facts, DateOnly? First, DateOnly? Last)>> SummaryAsync(CancellationToken ct = default) =>
        (await db.Facts.AsNoTracking().GroupBy(f => f.Dataset).Select(g => new { g.Key, N = g.Count(), A = g.Min(f => f.Day), B = g.Max(f => f.Day) }).ToListAsync(ct))
        .Select(x => (x.Key, x.N, (DateOnly?)x.A, (DateOnly?)x.B)).OrderBy(x => x.Key, StringComparer.Ordinal).ToList();

    public async Task<IReadOnlyList<WarehouseLoad>> LoadsAsync(CancellationToken ct = default) =>
        await db.Loads.AsNoTracking().OrderByDescending(l => l.StartedAt).Take(20).ToListAsync(ct);

    /// <summary>A Power BI data source file (.pbids) for the warehouse database. It carries no password: Power BI asks how to sign in.</summary>
    public static string PowerBiFile(string server, string database) => JsonSerializer.Serialize(new
    {
        version = "0.1",
        connections = new[] { new { details = new { protocol = "tds", address = new { server, database } }, options = new { }, mode = "Import" } },
    }, Indented);

    private static readonly JsonSerializerOptions Indented = new(JsonSerializerOptions.Web) { WriteIndented = true };

    /// <summary>A Tableau data source file (.tds) pointing at dw.Facts, with Windows sign-in.</summary>
    public static string TableauFile(string server, string database)
    {
        static string X(string s) => System.Security.SecurityElement.Escape(s) ?? "";
        return $"""
            <?xml version='1.0' encoding='utf-8' ?>
            <datasource formatted-name='BrightPAS warehouse' inline='true' version='18.1' xmlns:user='http://www.tableausoftware.com/xml/user'>
              <connection class='sqlserver' dbname='{X(database)}' server='{X(server)}' authentication='sspi' odbc-native-protocol='yes'>
                <relation name='Facts' table='[dw].[Facts]' type='table' />
              </connection>
            </datasource>
            """;
    }
}

/// <summary>Request body for PUT /api/governance/catalogue.</summary>
public sealed record CatalogueInput(string Dataset, Classification Classification, string Owner, string? Steward, int RetentionYears, string? LawfulBasis, string? Notes);
/// <summary>Request body for POST /api/governance/requests.</summary>
public sealed record AccessInput(string Dataset, string Purpose);
/// <summary>Request body for POST /api/governance/requests/{id:guid}/decide.</summary>
public sealed record DecisionInput(bool Approve, DateOnly? ExpiresOn, string? Note);

/// <summary>
/// Data governance (0.76.0): what each dataset is, who owns it, how sensitive it is and how long it is kept. Restricted datasets need an
/// approved, unexpired access request (decided by someone other than the requester) before the report builder will run them.
/// </summary>
public sealed class GovernanceService(GovDbContext db, TimeProvider clock)
{
    public static Classification DefaultFor(DatasetInfo ds) => ds.HasPatientDetail ? Classification.Confidential : Classification.Internal;

    public async Task<IReadOnlyList<CatalogueEntry>> CatalogueAsync(CancellationToken ct = default) => await db.Catalogue.AsNoTracking().OrderBy(c => c.Dataset).ToListAsync(ct);

    public async Task<Classification> ClassificationAsync(DatasetInfo ds, CancellationToken ct = default) =>
        (await db.Catalogue.AsNoTracking().SingleOrDefaultAsync(c => c.Dataset == ds.Id, ct))?.Classification ?? DefaultFor(ds);

    public async Task<IReadOnlyList<string>> SaveAsync(CatalogueInput r, IReadOnlyList<DatasetInfo> known, string user, CancellationToken ct = default)
    {
        var e = new List<string>();
        if (!known.Any(d => string.Equals(d.Id, r.Dataset, StringComparison.Ordinal))) e.Add("Pick a dataset.");
        if (!Enum.IsDefined(r.Classification)) e.Add("Pick a classification.");
        if (string.IsNullOrWhiteSpace(r.Owner) || r.Owner.Length > 100) e.Add("Name the data owner (a role or person).");
        if (r.RetentionYears is < 0 or > 200) e.Add("Keep for 0 to 200 years (0 = not set).");
        if (e.Count > 0) return e;
        var row = await db.Catalogue.SingleOrDefaultAsync(c => c.Dataset == r.Dataset, ct);
        if (row is null) { row = new CatalogueEntry { Dataset = r.Dataset }; db.Catalogue.Add(row); }
        row.Classification = r.Classification; row.Owner = r.Owner.Trim(); row.Steward = Trim(r.Steward, 100); row.RetentionYears = r.RetentionYears;
        row.LawfulBasis = Trim(r.LawfulBasis, 300); row.Notes = Trim(r.Notes, 1000); row.UpdatedAt = clock.GetUtcNow(); row.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        return [];
    }

    private static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim() is var t && t.Length > max ? t[..max] : s.Trim();

    public async Task<bool> HasAccessAsync(string dataset, string user, CancellationToken ct = default)
    {
        var today = NzTime.Today(clock);
        return await db.Requests.AsNoTracking().AnyAsync(r => r.Dataset == dataset && r.RequestedBy == user && r.Status == AccessStatus.Approved && (r.ExpiresOn == null || r.ExpiresOn >= today), ct);
    }

    /// <summary>Null when the user may run reports on the dataset; otherwise why not.</summary>
    public async Task<string?> GateAsync(DatasetInfo ds, string user, bool manage, CancellationToken ct = default)
    {
        if (manage || await ClassificationAsync(ds, ct) != Classification.Restricted) return null;
        return await HasAccessAsync(ds.Id, user, ct) ? null : $"{ds.Name} is restricted. Ask for access on the Data governance screen first.";
    }

    public async Task<(AccessRequest? Request, IReadOnlyList<string> Errors)> RequestAsync(AccessInput r, IReadOnlyList<DatasetInfo> known, string user, CancellationToken ct = default)
    {
        if (!known.Any(d => string.Equals(d.Id, r.Dataset, StringComparison.Ordinal))) return (null, ["Pick a dataset."]);
        if (string.IsNullOrWhiteSpace(r.Purpose) || r.Purpose.Trim().Length < 10) return (null, ["Say what you need the data for (at least 10 characters)."]);
        if (await db.Requests.AnyAsync(x => x.Dataset == r.Dataset && x.RequestedBy == user && x.Status == AccessStatus.Pending, ct)) return (null, ["You already have a request waiting for this dataset."]);
        var row = new AccessRequest { Dataset = r.Dataset, RequestedBy = user, Purpose = r.Purpose.Trim() is var p && p.Length > 500 ? p[..500] : r.Purpose.Trim(), RequestedAt = clock.GetUtcNow() };
        db.Requests.Add(row);
        await db.SaveChangesAsync(ct);
        return (row, []);
    }

    public async Task<string?> DecideAsync(Guid id, DecisionInput r, string user, CancellationToken ct = default)
    {
        var row = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return "That request no longer exists.";
        if (row.Status != AccessStatus.Pending) return "That request has already been decided.";
        if (string.Equals(row.RequestedBy, user, StringComparison.OrdinalIgnoreCase)) return "Someone else must decide your own request.";
        if (r.Approve && r.ExpiresOn is { } x && x < NzTime.Today(clock)) return "The end date is in the past.";
        if (!r.Approve && string.IsNullOrWhiteSpace(r.Note)) return "Say why the request is declined.";
        row.Status = r.Approve ? AccessStatus.Approved : AccessStatus.Declined; row.DecidedBy = user; row.DecidedAt = clock.GetUtcNow();
        row.ExpiresOn = r.Approve ? r.ExpiresOn : null; row.Note = Trim(r.Note, 500);
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<string?> WithdrawAsync(Guid id, string user, bool manage, CancellationToken ct = default)
    {
        var row = await db.Requests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return "That request no longer exists.";
        if (!manage && !string.Equals(row.RequestedBy, user, StringComparison.Ordinal)) return "You can only withdraw your own request.";
        if (row.Status is AccessStatus.Declined or AccessStatus.Withdrawn) return "That request is already closed.";
        row.Status = AccessStatus.Withdrawn; row.DecidedBy ??= user; row.DecidedAt ??= clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<IReadOnlyList<AccessRequest>> RequestsAsync(string? user, CancellationToken ct = default) =>
        await db.Requests.AsNoTracking().Where(r => user == null || r.RequestedBy == user).OrderByDescending(r => r.RequestedAt).Take(200).ToListAsync(ct);
}

/// <summary>One field of a government return.</summary>
/// <param name="Transform">"" (as is), "date:FORMAT", "map:A=1;B=2;*=9", "const:X", "upper", "int".</param>
/// <param name="Pattern">Regular expression the finished value must match (when not empty).</param>
public sealed record ReturnField(string Name, string Source, string Transform, bool Required, string? Pattern, int MaxLength, string Help);

/// <summary>Returned by ReturnsService.Format, and passed to ReturnsService.Build.</summary>
public sealed record ReturnFormat(string Id, string Country, string Name, string Dataset, string Delimiter, bool Header, IReadOnlyList<ReturnField> Fields, string Note);

/// <summary>
/// Government returns for other countries (0.76.0): admitted patient records in Australian, UK and US layouts, built from bed management
/// admissions. These are demonstration layouts based on the public specifications – check them against the current official specification
/// (and your state or commissioner's extra fields) before sending anything. New Zealand's NMDS stays in Coding and statutory reporting.
/// </summary>
public sealed class ReturnsService(RetDbContext db, TimeProvider clock)
{
    public const string AdmissionsDataset = "admissions";
    private const string DemoNote = "Demonstration layout based on the public specification – check against the current official specification before sending.";

    public static readonly IReadOnlyList<ReturnFormat> Formats =
    [
        new("AU-APC", "Australia", "Admitted patient care (state return)", AdmissionsDataset, "|", false,
        [
            new("ESTABLISHMENT_ID", "", "const:DEMO0001", true, null, 8, "Your establishment number from the state health department."),
            new("PERSON_ID", "mrn", "", true, @"^[A-Za-z0-9]{1,20}$", 20, "Your hospital's patient number."),
            new("MEDICARE_NUMBER", "nationalId", "", false, @"^\d{10,11}$", 11, "Medicare card number, if known."),
            new("DATE_OF_BIRTH", "dob", "date:ddMMyyyy", true, @"^\d{8}$", 8, "DDMMYYYY."),
            new("SEX", "sex", "map:Male=1;Female=2;Indeterminate=3;*=9", true, @"^[1239]$", 1, "1 male, 2 female, 3 other, 9 not stated."),
            new("POSTCODE", "postcode", "", true, @"^\d{4}$", 4, "Four-digit Australian postcode."),
            new("ADMISSION_DATE", "admitted", "date:ddMMyyyy", true, @"^\d{8}$", 8, "DDMMYYYY."),
            new("SEPARATION_DATE", "discharged", "date:ddMMyyyy", true, @"^\d{8}$", 8, "DDMMYYYY."),
            new("CARE_TYPE", "", "const:1", true, null, 1, "1 = acute care."),
            new("MODE_OF_SEPARATION", "destination", "map:OtherHospital=1;CareFacility=2;Died=8;Hospice=1;*=9", true, @"^[1-9]$", 1, "1 transfer, 2 residential aged care, 8 died, 9 other (usual residence)."),
            new("LENGTH_OF_STAY", "los", "int", true, @"^\d{1,4}$", 4, "Days in hospital."),
        ], DemoNote),
        new("UK-APC", "United Kingdom", "Admitted patient care (CDS-style extract)", AdmissionsDataset, ",", true,
        [
            new("NHS_NUMBER", "nationalId", "", true, @"^\d{10}$", 10, "Ten-digit NHS number."),
            new("LOCAL_PATIENT_IDENTIFIER", "mrn", "", true, null, 20, "Your hospital's patient number."),
            new("PERSON_BIRTH_DATE", "dob", "date:yyyy-MM-dd", true, @"^\d{4}-\d{2}-\d{2}$", 10, "CCYY-MM-DD."),
            new("PERSON_STATED_GENDER_CODE", "sex", "map:Male=1;Female=2;Indeterminate=9;*=X", true, @"^[129X]$", 1, "1 male, 2 female, 9 indeterminate, X not known."),
            new("POSTCODE_OF_USUAL_ADDRESS", "postcode", "upper", true, @"^[A-Z]{1,2}\d[A-Z\d]? ?\d[A-Z]{2}$", 8, "UK postcode."),
            new("START_DATE_HOSPITAL_PROVIDER_SPELL", "admitted", "date:yyyy-MM-dd", true, @"^\d{4}-\d{2}-\d{2}$", 10, "CCYY-MM-DD."),
            new("DISCHARGE_DATE_HOSPITAL_PROVIDER_SPELL", "discharged", "date:yyyy-MM-dd", true, @"^\d{4}-\d{2}-\d{2}$", 10, "CCYY-MM-DD."),
            new("DISCHARGE_DESTINATION_CODE", "destination", "map:Home=19;OtherHospital=49;CareFacility=54;Hospice=88;Died=79;SelfDischarge=19;*=98", true, @"^\d{2}$", 2, "19 usual residence, 49 other hospital, 54 care home, 79 died, 88 hospice, 98 not applicable."),
            new("TREATMENT_FUNCTION", "specialty", "", true, null, 40, "Specialty the patient was under (map to treatment function codes)."),
        ], DemoNote),
        new("US-IP", "United States", "Inpatient discharge abstract (state data program)", AdmissionsDataset, ",", true,
        [
            new("MEDICAL_RECORD_NUMBER", "mrn", "", true, null, 20, "Your hospital's patient number."),
            new("BIRTH_DATE", "dob", "date:MM/dd/yyyy", true, @"^\d{2}/\d{2}/\d{4}$", 10, "MM/DD/YYYY."),
            new("SEX", "sex", "map:Male=M;Female=F;*=U", true, @"^[MFU]$", 1, "M, F or U."),
            new("ZIP_CODE", "postcode", "", true, @"^\d{5}(-\d{4})?$", 10, "Five-digit ZIP code."),
            new("ADMISSION_DATE", "admitted", "date:MM/dd/yyyy", true, @"^\d{2}/\d{2}/\d{4}$", 10, "MM/DD/YYYY."),
            new("DISCHARGE_DATE", "discharged", "date:MM/dd/yyyy", true, @"^\d{2}/\d{2}/\d{4}$", 10, "MM/DD/YYYY."),
            new("PATIENT_DISCHARGE_STATUS", "destination", "map:Home=01;OtherHospital=02;CareFacility=03;SelfDischarge=07;Died=20;Hospice=50;*=01", true, @"^\d{2}$", 2, "UB-04 patient status code."),
            new("LENGTH_OF_STAY", "los", "int", true, @"^\d{1,4}$", 4, "Days."),
        ], DemoNote),
    ];

    public static ReturnFormat? Format(string id) => Formats.FirstOrDefault(f => string.Equals(f.Id, id, StringComparison.Ordinal));

    /// <summary>Turns one dataset value into the field's text.</summary>
    public static string Value(ReturnField f, object? v)
    {
        if (f.Transform.StartsWith("const:", StringComparison.Ordinal)) return f.Transform[6..];
        if (v is null) return "";
        if (f.Transform.StartsWith("date:", StringComparison.Ordinal)) return v is DateOnly d ? d.ToString(f.Transform[5..], CultureInfo.InvariantCulture) : "";
        var text = ReportEngine.Text(v).Trim();
        if (f.Transform == "upper") return text.ToUpperInvariant();
        if (f.Transform == "int") return v is decimal n ? ((long)Math.Floor(n)).ToString(CultureInfo.InvariantCulture) : text;
        if (f.Transform.StartsWith("map:", StringComparison.Ordinal))
        {
            string? other = null;
            foreach (var pair in f.Transform[4..].Split(';'))
            {
                var kv = pair.Split('=', 2);
                if (kv.Length != 2) continue;
                if (kv[0] == "*") other = kv[1];
                else if (string.Equals(kv[0], text, StringComparison.OrdinalIgnoreCase)) return kv[1];
            }
            return text.Length == 0 ? "" : other ?? text;
        }
        return text;
    }

    /// <summary>Builds the file text and the problem list (pure).</summary>
    public static (string Text, int Records, IReadOnlyList<string> Problems) Build(ReturnFormat fmt, DatasetInfo ds, IEnumerable<object?[]> rows)
    {
        var problems = new List<string>();
        var sb = new StringBuilder();
        string Cell(string s) => fmt.Delimiter == "," && s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : s.Replace(fmt.Delimiter, " ", StringComparison.Ordinal);
        if (fmt.Header) sb.Append(string.Join(fmt.Delimiter, fmt.Fields.Select(f => f.Name))).Append("\r\n");
        var n = 0;
        foreach (var r in rows)
        {
            n++;
            var cells = new List<string>();
            foreach (var f in fmt.Fields)
            {
                var i = f.Source.Length == 0 ? -1 : ds.IndexOf(f.Source);
                var v = Value(f, i < 0 ? null : r[i]);
                if (v.Length == 0 && f.Required) problems.Add($"Record {n}, {f.Name}: missing ({f.Help})");
                else if (v.Length > 0 && f.Pattern is { } p && !Regex.IsMatch(v, p, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1))) problems.Add($"Record {n}, {f.Name}: \"{v}\" is not valid ({f.Help})");
                else if (v.Length > f.MaxLength) problems.Add($"Record {n}, {f.Name}: longer than {f.MaxLength} characters");
                cells.Add(Cell(v));
            }
            sb.Append(string.Join(fmt.Delimiter, cells)).Append("\r\n");
        }
        return (sb.ToString(), n, problems);
    }

    public async Task<(GovReturn? Return, IReadOnlyList<string> Errors)> CreateAsync(string formatId, DateOnly fromDay, DateOnly toDay, DatasetInfo? ds, IReadOnlyList<object?[]>? rows, string user, CancellationToken ct = default)
    {
        var fmt = Format(formatId);
        if (fmt is null) return (null, ["Pick a return format."]);
        if (toDay < fromDay || toDay.DayNumber - fromDay.DayNumber > 400) return (null, ["Pick a period of up to 400 days, start before end."]);
        if (ds is null || rows is null) return (null, ["Bed management must be licensed: returns are built from discharged admissions."]);
        var (text, records, problems) = Build(fmt, ds, rows);
        var list = string.Join("\n", problems);
        var row = new GovReturn
        {
            Format = fmt.Id,
            FromDay = fromDay,
            ToDay = toDay,
            Records = records,
            ProblemCount = problems.Count,
            Problems = list.Length > 4000 ? list[..3990] + "\n…" : list,
            Status = problems.Count == 0 && records > 0 ? ReturnStatus.Ready : ReturnStatus.Draft,
            FileText = text,
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        db.Returns.Add(row);
        await db.SaveChangesAsync(ct);
        return (row, []);
    }

    public async Task<IReadOnlyList<GovReturn>> ListAsync(CancellationToken ct = default) =>
        await db.Returns.AsNoTracking().OrderByDescending(r => r.CreatedAt).Take(100).ToListAsync(ct);

    public Task<GovReturn?> GetAsync(Guid id, CancellationToken ct = default) => db.Returns.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct);

    public async Task<string?> MarkSubmittedAsync(Guid id, string? reference, string user, CancellationToken ct = default)
    {
        var row = await db.Returns.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (row is null) return "That return no longer exists.";
        if (row.Status != ReturnStatus.Ready) return row.Status == ReturnStatus.Draft ? "Fix the problems and build the return again before sending it." : "That return is already closed.";
        if (string.IsNullOrWhiteSpace(reference)) return "Give the reference or receipt number from the portal you sent it to.";
        row.Status = ReturnStatus.Submitted; row.SubmittedAt = clock.GetUtcNow(); row.SubmittedBy = user; row.Reference = reference.Trim() is var t && t.Length > 100 ? t[..100] : reference.Trim();
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<string?> WithdrawAsync(Guid id, CancellationToken ct = default)
    {
        var row = await db.Returns.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (row is null) return "That return no longer exists.";
        if (row.Status is ReturnStatus.Submitted or ReturnStatus.Withdrawn) return "A sent or withdrawn return can't be withdrawn.";
        row.Status = ReturnStatus.Withdrawn;
        await db.SaveChangesAsync(ct);
        return null;
    }
}
