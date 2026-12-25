using BrightPAS.Core;
using BrightPAS.Core.Data;
using BrightPAS.Licensing;
using BrightPAS.Modules.Insight;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;
using Beds = BrightPAS.Modules.Beds;
using Bil = BrightPAS.Modules.Billing;
using Ed = BrightPAS.Modules.Ed;
using Th = BrightPAS.Modules.Theatre;

namespace BrightPAS.Web.Integration;

/// <summary>
/// The datasets behind the report builder, warehouse and returns (0.76.0, ADR 0093). Each comes from its module's own tables and is offered
/// only while that module is licensed. Columns that identify a patient are marked so the report builder can hide them.
/// </summary>
public sealed class ReportDatasets(IServiceProvider sp, LicenceCache licence, TimeProvider clock) : IReportData
{
    private static ReportColumn T(string k, string l, bool id = false) => new(k, l, ColType.Text, id);
    private static ReportColumn N(string k, string l) => new(k, l, ColType.Number);
    private static ReportColumn D(string k, string l, bool id = false) => new(k, l, ColType.Date, id);
    private static ReportColumn M(string k, string l) => new(k, l, ColType.Money);

    public static readonly IReadOnlyList<DatasetInfo> All =
    [
        new("patients", "Patients", "", "The patient register (merged duplicates left out).", "registered",
            [T("mrn", "Patient number", true), T("name", "Name", true), T("nhi", "NHI", true), D("dob", "Date of birth", true), N("age", "Age"), T("sex", "Sex"), T("city", "City"),
             T("postcode", "Postcode"), D("registered", "Registered"), T("test", "Test patient")], ["sex", "city"]),
        new("theatre", "Theatre cases", Th.TheatreModule.Id, "Bookings on theatre and endoscopy lists.", "date",
            [D("date", "List date"), T("room", "Room"), T("surgeon", "Surgeon"), T("procedure", "Procedure"), T("anaesthetic", "Anaesthetic"), T("status", "Status"), T("payment", "Funding"),
             N("booked", "Booked minutes"), N("actual", "Actual minutes"), T("mrn", "Patient number", true), T("name", "Patient", true)], ["status", "surgeon", "payment"]),
        new("admissions", "Admissions", Beds.BedsModule.Id, "Ward admissions with discharge details (bed management).", "admitted",
            [T("number", "Admission"), T("mrn", "Patient number", true), T("name", "Patient", true), T("nhi", "NHI", true), T("nationalId", "National id", true), D("dob", "Date of birth", true),
             N("age", "Age on admission"), T("sex", "Sex"), T("postcode", "Postcode"), T("specialty", "Specialty"), T("ward", "Ward"), T("source", "Source"), T("status", "Status"),
             D("admitted", "Admitted"), D("discharged", "Discharged"), N("los", "Length of stay (days)"), T("destination", "Discharged to"), T("test", "Test patient")], ["specialty", "ward", "source"]),
        new("ed", "Emergency attendances", Ed.EdModule.Id, "Emergency department visits.", "arrived",
            [T("number", "Attendance"), D("arrived", "Arrived"), T("mode", "Arrival"), T("triage", "Triage category"), T("complaint", "Presenting complaint"), T("status", "Status"), T("outcome", "Outcome"),
             N("wait", "Wait to be seen (minutes)"), N("stay", "Time in ED (minutes)"), T("mrn", "Patient number", true), T("name", "Patient", true)], ["triage", "mode", "outcome"]),
        new("invoices", "Invoices", Bil.BillingModule.Id, "Invoices with totals and payments (GST included).", "issued",
            [T("number", "Invoice"), D("issued", "Issued"), D("due", "Due"), T("status", "Status"), T("payer", "Payer type"), T("payerName", "Payer"), T("surgeon", "Surgeon"), M("total", "Total"),
             M("paid", "Paid"), M("balance", "Balance"), T("mrn", "Patient number", true), T("name", "Patient", true)], ["payer", "status"], "total"),
    ];

    private bool Has(string module) => module.Length == 0 || licence.Status.AccessTo(module) != ModuleAccess.None;

    public IReadOnlyList<DatasetInfo> Datasets => All.Where(d => Has(d.Module)).ToList();

    public static DatasetInfo? Find(string? id) => All.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.Ordinal));

    private static string Name(Patient p) => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}";
    private static decimal? Minutes(DateTimeOffset? a, DateTimeOffset? b) => a is { } x && b is { } y ? Math.Round((decimal)(y - x).TotalMinutes) : null;

    /// <summary>Loads the rows of one report data set for a period.</summary>
    public async Task<List<object?[]>> LoadAsync(string dataset, DateOnly fromDay, DateOnly toDay, CancellationToken ct)
    {
        var ds = Find(dataset);
        if (ds is null || !Has(ds.Module)) return [];
        await using var scope = sp.CreateAsyncScope();
        var s = scope.ServiceProvider;
        var a = NzTime.StartOfDay(fromDay);
        var b = NzTime.StartOfDay(toDay.AddDays(1));
        var patients = s.GetRequiredService<PatientsDbContext>();
        async Task<Dictionary<Guid, Patient>> PeopleAsync(IEnumerable<Guid> ids)
        {
            var list = ids.Distinct().ToList();
            var found = new Dictionary<Guid, Patient>();
            foreach (var chunk in list.Chunk(1000))
                foreach (var p in await patients.Patients.AsNoTracking().Where(p => chunk.Contains(p.Id)).ToListAsync(ct)) found[p.Id] = p;
            return found;
        }
        switch (dataset)
        {
            case "patients":
                {
                    var today = NzTime.Today(clock);
                    var rows = await patients.Patients.AsNoTracking().Where(p => p.MergedIntoId == null && p.CreatedAt >= a && p.CreatedAt < b).ToListAsync(ct);
                    return [.. rows.Select(p => new object?[] { p.Mrn, Name(p), p.Nhi, p.DateOfBirth, (decimal)NzTime.Age(p.DateOfBirth, today), p.Sex.ToString(), p.City, p.Postcode, p.CreatedAt.NzDate(), p.IsTestPatient ? "Yes" : "No" })];
                }
            case "theatre":
                {
                    var th = s.GetRequiredService<Th.TheatreDbContext>();
                    var core = s.GetRequiredService<PasDbContext>();
                    var rows = await th.Bookings.AsNoTracking().Join(th.Sessions.AsNoTracking(), x => x.SessionId, y => y.Id, (x, y) => new { B = x, S = y })
                        .Where(x => x.S.Date >= fromDay && x.S.Date <= toDay && !x.S.IsCancelled).ToListAsync(ct);
                    var clin = await core.Clinicians.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);
                    var rooms = await core.Locations.AsNoTracking().ToDictionaryAsync(l => l.Id, l => l.Name, ct);
                    var people = await PeopleAsync(rows.Select(r => r.B.PatientId));
                    return [.. rows.Select(r => new object?[]
                    {
                        r.S.Date, rooms.GetValueOrDefault(r.S.LocationId), clin.GetValueOrDefault(r.S.SurgeonId), r.B.Procedure, r.B.Anaesthetic.ToString(), r.B.Status.ToString(), r.B.Payment.ToString(),
                        (decimal)r.B.DurationMinutes, r.B.TheatreIn is { } i && r.B.TheatreOut is { } o && o > i ? (decimal)(o - i).TotalMinutes : null,
                        people.GetValueOrDefault(r.B.PatientId)?.Mrn, people.GetValueOrDefault(r.B.PatientId) is { } p ? Name(p) : null,
                    })];
                }
            case "admissions":
                {
                    var beds = s.GetRequiredService<Beds.BedsDbContext>();
                    var rows = await beds.Admissions.AsNoTracking()
                        .Where(x => x.AdmittedAt != null && ((x.AdmittedAt >= a && x.AdmittedAt < b) || (x.DischargedAt >= a && x.DischargedAt < b))).ToListAsync(ct);
                    var wards = await beds.Wards.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.Name, ct);
                    var people = await PeopleAsync(rows.Select(r => r.PatientId));
                    return [.. rows.Select(r =>
                    {
                        var p = people.GetValueOrDefault(r.PatientId);
                        var adm = r.AdmittedAt!.Value.NzDate();
                        var dis = r.DischargedAt?.NzDate();
                        return new object?[]
                        {
                            r.Number, p?.Mrn, p is null ? null : Name(p), p?.Nhi, p?.NationalId, p?.DateOfBirth, p is null ? null : (decimal)NzTime.Age(p.DateOfBirth, adm), p?.Sex.ToString(), p?.Postcode,
                            r.Specialty, r.WardId is { } w ? wards.GetValueOrDefault(w) : null, r.Source.ToString(), r.Status.ToString(), adm, dis,
                            dis is { } d ? (decimal)(d.DayNumber - adm.DayNumber) : null, r.Destination?.ToString(), p?.IsTestPatient == true ? "Yes" : "No",
                        };
                    })];
                }
            case "ed":
                {
                    var ed = s.GetRequiredService<Ed.EdDbContext>();
                    var rows = await ed.Attendances.AsNoTracking().Where(x => x.ArrivedAt >= a && x.ArrivedAt < b).ToListAsync(ct);
                    var people = await PeopleAsync(rows.Select(r => r.PatientId));
                    return [.. rows.Select(r => new object?[]
                    {
                        r.Number, r.ArrivedAt.NzDate(), r.ArrivalMode.ToString(), r.TriageCategory?.ToString(System.Globalization.CultureInfo.InvariantCulture), r.PresentingComplaint, r.Status.ToString(), r.Outcome?.ToString(),
                        Minutes(r.ArrivedAt, r.SeenAt), Minutes(r.ArrivedAt, r.DepartedAt), people.GetValueOrDefault(r.PatientId)?.Mrn, people.GetValueOrDefault(r.PatientId) is { } p ? Name(p) : null,
                    })];
                }
            case "invoices":
                {
                    var bil = s.GetRequiredService<Bil.BillingDbContext>();
                    var rows = await bil.Documents.AsNoTracking().Include(d => d.Lines).Include(d => d.Payments)
                        .Where(d => d.Kind == Bil.DocumentKind.Invoice && d.IssuedOn != null && d.IssuedOn >= fromDay && d.IssuedOn <= toDay).ToListAsync(ct);
                    var people = await PeopleAsync(rows.Select(r => r.PatientId));
                    return [.. rows.Select(d =>
                    {
                        var net = d.Lines.Sum(l => Math.Round(l.Quantity * l.UnitPrice, 2));
                        var gstable = d.Lines.Where(l => l.GstApplicable).Sum(l => Math.Round(l.Quantity * l.UnitPrice, 2));
                        var total = net + Math.Round(gstable * d.GstPercent / 100, 2);
                        var paid = d.Payments.Sum(x => x.Amount);
                        return new object?[]
                        {
                            d.Number, d.IssuedOn, d.DueOn, d.Status.ToString(), d.Payer.ToString(), d.PayerName, d.Surgeon, total, paid, total - paid,
                            people.GetValueOrDefault(d.PatientId)?.Mrn, people.GetValueOrDefault(d.PatientId) is { } p ? Name(p) : null,
                        };
                    })];
                }
            default:
                return [];
        }
    }
}

/// <summary>Runs the warehouse nightly load (0.76.0) while the warehouse is licensed and the load is switched on.</summary>
public sealed class WarehouseWorker(IServiceScopeFactory scopes, LicenceCache licence, IReportData data, ILogger<WarehouseWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (licence.Status.AccessTo(WarehouseModule.Id) == ModuleAccess.None) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var r = await scope.ServiceProvider.GetRequiredService<WarehouseService>().NightlyAsync(data.Datasets, data, stoppingToken);
                if (r is not null) log.LogInformation("Warehouse: {Facts} fact(s) for {Days} day(s), {Problems} problem(s).", r.Facts, r.Days, r.Problems.Count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogError(ex, "Warehouse nightly load failed; it will try again in 15 minutes."); }
        }
    }
}
