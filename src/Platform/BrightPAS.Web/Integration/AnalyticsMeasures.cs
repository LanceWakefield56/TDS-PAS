using BrightPAS.Core;
using BrightPAS.Licensing;
using BrightPAS.Modules.Analytics;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;
using Beds = BrightPAS.Modules.Beds;
using Drg = BrightPAS.Modules.Drg;
using Ed = BrightPAS.Modules.Ed;
using Lis = BrightPAS.Modules.Lis;
using Opd = BrightPAS.Modules.Outpatients;
using Pharm = BrightPAS.Modules.Pharmacy;
using Rcm = BrightPAS.Modules.Revenue;
using Ris = BrightPAS.Modules.Radiology;
using Th = BrightPAS.Modules.Theatre;

namespace BrightPAS.Web.Integration;

/// <summary>
/// The measures behind hospital analytics (0.63.0, ADR 0080). Each figure is worked out for one NZ calendar day from the module's own tables;
/// a measure is offered only while its module is licensed. Test patients are left out of patient counts.
/// </summary>
public sealed class AnalyticsMeasures(IServiceProvider sp, LicenceCache licence, TimeProvider clock) : IMeasureSource
{
    /// <summary>One measure: its key, name, unit and how it is counted.</summary>
    private sealed record Def(string Module, MeasureInfo Info);

    private static readonly Def[] All =
    [
        new("", new("patients.new", "New patients registered", "Patients", "count", true, "Patients added to the register that day (test patients left out).")),
        new(Th.TheatreModule.Id, new("theatre.cases", "Theatre cases done", "Theatre", "count", true, "Bookings on that day's lists that reached the theatre.")),
        new(Th.TheatreModule.Id, new("theatre.utilisation", "Theatre list use", "Theatre", "percent", true, "Booked minutes as a share of list time, on lists that went ahead.")),
        new(Th.TheatreModule.Id, new("theatre.dosc", "Day-of-surgery cancellations", "Theatre", "count", false, "Bookings cancelled on the day of their list.")),
        new(Ed.EdModule.Id, new("ed.arrivals", "ED arrivals", "Emergency", "count", true, "Patients who arrived in the emergency department.")),
        new(Ed.EdModule.Id, new("ed.within6h", "ED stays under 6 hours", "Emergency", "percent", true, "Of patients who left ED that day, the share who left within 6 hours of arriving.")),
        new(Ed.EdModule.Id, new("ed.wait", "ED wait to be seen (median)", "Emergency", "minutes", false, "Middle wait from arrival to first seen by a clinician.")),
        new(Beds.BedsModule.Id, new("beds.occupancy", "Bed occupancy", "Beds", "percent", false, "Patients in a bed at the end of the day, as a share of open beds.")),
        new(Beds.BedsModule.Id, new("beds.admissions", "Admissions", "Beds", "count", true, "Patients admitted to a ward bed.")),
        new(Beds.BedsModule.Id, new("beds.discharges", "Discharges", "Beds", "count", true, "Patients discharged from a ward.")),
        new(Opd.OutpatientsModule.Id, new("opd.attended", "Outpatient appointments attended", "Outpatients", "count", true, "Clinic appointments completed.")),
        new(Opd.OutpatientsModule.Id, new("opd.dna", "Outpatient did-not-attend rate", "Outpatients", "percent", false, "Share of due appointments where the patient did not come.")),
        new(Ris.RadiologyModule.Id, new("ris.performed", "Imaging exams done", "Radiology", "count", true, "Radiology exams performed.")),
        new(Ris.RadiologyModule.Id, new("ris.report_hours", "Imaging report time (median)", "Radiology", "hours", false, "Middle time from exam done to report, for reports finished that day.")),
        new(Lis.LisModule.Id, new("lis.authorised", "Lab requests completed", "Laboratory", "count", true, "Laboratory requests with authorised results.")),
        new(Lis.LisModule.Id, new("lis.tat", "Lab turnaround (median)", "Laboratory", "minutes", false, "Middle time from sample received to results authorised.")),
        new(Pharm.PharmacyModule.Id, new("pharm.dispensed", "Items dispensed", "Pharmacy", "count", true, "Pharmacy dispensing requests dispensed.")),
        new(Rcm.RevenueModule.Id, new("rcm.charges", "Charges raised", "Revenue", "money", true, "Value of charges for services given that day.")),
        new(Rcm.RevenueModule.Id, new("rcm.paid", "Claim payments received", "Revenue", "money", true, "Amounts paid on claims settled that day.")),
        new(Drg.DrgModule.Id, new("drg.episodes", "Episodes grouped", "Casemix", "count", true, "Discharged episodes with a DRG.")),
        new(Drg.DrgModule.Id, new("drg.weight", "Casemix weight", "Casemix", "count", true, "Sum of cost weights of episodes discharged that day.")),
    ];

    private bool Has(string module) => module.Length == 0 || licence.Status.AccessTo(module) != ModuleAccess.None;

    public IReadOnlyList<MeasureInfo> Measures => All.Where(d => Has(d.Module)).Select(d => d.Info).ToList();

    private static decimal? Pct(int part, int whole) => whole == 0 ? null : Math.Round(100m * part / whole, 1);
    private static decimal? Median(IEnumerable<double> xs)
    {
        var a = xs.Order().ToArray();
        if (a.Length == 0) return null;
        var m = a.Length % 2 == 1 ? a[a.Length / 2] : (a[(a.Length / 2) - 1] + a[a.Length / 2]) / 2;
        return Math.Round((decimal)m, 1);
    }

    /// <summary>Works out one measure for one day, or nothing when its module is not licensed.</summary>
    public async Task<decimal?> ValueAsync(string key, DateOnly day, CancellationToken ct)
    {
        var def = All.FirstOrDefault(d => string.Equals(d.Info.Key, key, StringComparison.Ordinal));
        if (def is null || !Has(def.Module)) return null;
        await using var scope = sp.CreateAsyncScope();
        var s = scope.ServiceProvider;
        var a = NzTime.StartOfDay(day);
        var b = NzTime.StartOfDay(day.AddDays(1));
        var now = clock.GetUtcNow();
        switch (key)
        {
            case "patients.new":
                return await s.GetRequiredService<BrightPAS.Modules.Patients.PatientsDbContext>().Patients.AsNoTracking().CountAsync(p => !p.IsTestPatient && p.CreatedAt >= a && p.CreatedAt < b, ct);
            case "theatre.cases":
            case "theatre.dosc":
            case "theatre.utilisation":
                {
                    var t = s.GetRequiredService<Th.TheatreDbContext>();
                    var sessions = await t.Sessions.AsNoTracking().Where(x => x.Date == day).Select(x => new { x.Id, x.IsCancelled, x.StartTime, x.EndTime }).ToListAsync(ct);
                    var ids = sessions.Select(x => x.Id).ToList();
                    var bookings = await t.Bookings.AsNoTracking().Where(x => ids.Contains(x.SessionId)).Select(x => new { x.SessionId, x.Status, x.StatusAt, x.DurationMinutes }).ToListAsync(ct);
                    if (key == "theatre.cases")
                        return bookings.Count(x => x.Status is Th.BookingStatus.InTheatre or Th.BookingStatus.Recovery or Th.BookingStatus.Discharged);
                    if (key == "theatre.dosc")
                        return bookings.Count(x => x.Status == Th.BookingStatus.Cancelled && x.StatusAt >= a && x.StatusAt < b);
                    var live = sessions.Where(x => !x.IsCancelled).ToList();
                    var listMinutes = live.Sum(x => Math.Max(0, (x.EndTime - x.StartTime).TotalMinutes));
                    if (listMinutes <= 0) return null;
                    var liveIds = live.Select(x => x.Id).ToHashSet();
                    var booked = bookings.Where(x => liveIds.Contains(x.SessionId) && x.Status is not (Th.BookingStatus.Cancelled or Th.BookingStatus.DidNotAttend)).Sum(x => x.DurationMinutes);
                    return Math.Round((decimal)(100 * booked / listMinutes), 1);
                }
            case "ed.arrivals":
                return await s.GetRequiredService<Ed.EdDbContext>().Attendances.AsNoTracking().CountAsync(x => x.ArrivedAt >= a && x.ArrivedAt < b, ct);
            case "ed.within6h":
                {
                    var left = await s.GetRequiredService<Ed.EdDbContext>().Attendances.AsNoTracking().Where(x => x.DepartedAt >= a && x.DepartedAt < b)
                        .Select(x => new { x.ArrivedAt, x.DepartedAt }).ToListAsync(ct);
                    return Pct(left.Count(x => x.DepartedAt!.Value - x.ArrivedAt <= TimeSpan.FromHours(6)), left.Count);
                }
            case "ed.wait":
                {
                    var seen = await s.GetRequiredService<Ed.EdDbContext>().Attendances.AsNoTracking().Where(x => x.SeenAt >= a && x.SeenAt < b)
                        .Select(x => new { x.ArrivedAt, x.SeenAt }).ToListAsync(ct);
                    return Median(seen.Select(x => (x.SeenAt!.Value - x.ArrivedAt).TotalMinutes));
                }
            case "beds.occupancy":
                {
                    var bd = s.GetRequiredService<Beds.BedsDbContext>();
                    var open = await bd.Beds.AsNoTracking().CountAsync(x => x.IsActive && x.State != Beds.BedState.Closed, ct);
                    if (open == 0) return null;
                    var at = b < now ? b : now;
                    var inBed = await bd.Admissions.AsNoTracking().CountAsync(x => x.AdmittedAt != null && x.AdmittedAt < at && (x.DischargedAt == null || x.DischargedAt >= at)
                        && x.Status != Beds.AdmissionStatus.Cancelled, ct);
                    return Pct(inBed, open);
                }
            case "beds.admissions":
                return await s.GetRequiredService<Beds.BedsDbContext>().Admissions.AsNoTracking().CountAsync(x => x.AdmittedAt >= a && x.AdmittedAt < b, ct);
            case "beds.discharges":
                return await s.GetRequiredService<Beds.BedsDbContext>().Admissions.AsNoTracking().CountAsync(x => x.DischargedAt >= a && x.DischargedAt < b, ct);
            case "opd.attended":
                return await s.GetRequiredService<Opd.OpdDbContext>().Appointments.AsNoTracking().CountAsync(x => x.StartsAt >= a && x.StartsAt < b && x.Status == Opd.AppointmentStatus.Completed, ct);
            case "opd.dna":
                {
                    var due = await s.GetRequiredService<Opd.OpdDbContext>().Appointments.AsNoTracking()
                        .Where(x => x.StartsAt >= a && x.StartsAt < b && x.Status != Opd.AppointmentStatus.Cancelled && x.Status != Opd.AppointmentStatus.Booked)
                        .Select(x => x.Status).ToListAsync(ct);
                    return Pct(due.Count(x => x == Opd.AppointmentStatus.DidNotAttend), due.Count);
                }
            case "ris.performed":
                return await s.GetRequiredService<Ris.RisDbContext>().Orders.AsNoTracking().CountAsync(x => x.PerformedAt >= a && x.PerformedAt < b, ct);
            case "ris.report_hours":
                {
                    var r = await s.GetRequiredService<Ris.RisDbContext>().Orders.AsNoTracking().Where(x => x.ReportedAt >= a && x.ReportedAt < b && x.PerformedAt != null)
                        .Select(x => new { x.PerformedAt, x.ReportedAt }).ToListAsync(ct);
                    return Median(r.Select(x => (x.ReportedAt!.Value - x.PerformedAt!.Value).TotalHours));
                }
            case "lis.authorised":
                return await s.GetRequiredService<Lis.LisDbContext>().Orders.AsNoTracking().CountAsync(x => x.AuthorisedAt >= a && x.AuthorisedAt < b, ct);
            case "lis.tat":
                {
                    var r = await s.GetRequiredService<Lis.LisDbContext>().Orders.AsNoTracking().Where(x => x.AuthorisedAt >= a && x.AuthorisedAt < b && x.ReceivedAt != null)
                        .Select(x => new { x.ReceivedAt, x.AuthorisedAt }).ToListAsync(ct);
                    return Median(r.Select(x => (x.AuthorisedAt!.Value - x.ReceivedAt!.Value).TotalMinutes));
                }
            case "pharm.dispensed":
                return await s.GetRequiredService<Pharm.PharmDbContext>().Requests.AsNoTracking().CountAsync(x => x.DispensedAt >= a && x.DispensedAt < b, ct);
            case "rcm.charges":
                return await s.GetRequiredService<Rcm.RcmDbContext>().Charges.AsNoTracking().Where(x => x.ServiceDate == day).SumAsync(x => (decimal?)x.Amount, ct) ?? 0;
            case "rcm.paid":
                return await s.GetRequiredService<Rcm.RcmDbContext>().Claims.AsNoTracking().Where(x => x.SettledAt >= a && x.SettledAt < b).SumAsync(x => (decimal?)x.Paid, ct) ?? 0;
            case "drg.episodes":
                return await s.GetRequiredService<Drg.DrgDbContext>().Episodes.AsNoTracking().CountAsync(x => x.DischargeDate == day && x.DrgCode != null, ct);
            case "drg.weight":
                return await s.GetRequiredService<Drg.DrgDbContext>().Episodes.AsNoTracking().Where(x => x.DischargeDate == day).SumAsync(x => x.Weight, ct) ?? 0;
            default:
                return null;
        }
    }
}

/// <summary>Takes last night's figures once the set hour has passed (checked every 15 minutes) while analytics is licensed.</summary>
public sealed class AnalyticsWorker(IServiceScopeFactory scopes, LicenceCache licence, ILogger<AnalyticsWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (licence.Status.AccessTo(AnalyticsModule.Id) == ModuleAccess.None) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var r = await scope.ServiceProvider.GetRequiredService<AnalyticsService>().NightlyAsync(stoppingToken);
                if (r is not null) log.LogInformation("Analytics: {Values} figure(s) for {Days} day(s), {Problems} problem(s).", r.Values, r.Days, r.Problems.Count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogError(ex, "Analytics nightly figures failed; it will try again in 15 minutes."); }
        }
    }
}
