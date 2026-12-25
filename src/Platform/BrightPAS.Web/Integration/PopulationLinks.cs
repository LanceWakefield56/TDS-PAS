using BrightPAS.Core;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Performance;
using BrightPAS.Modules.PublicHealth;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;
using Beds = BrightPAS.Modules.Beds;
using Ed = BrightPAS.Modules.Ed;
using Labs = BrightPAS.Modules.Labs;
using Lis = BrightPAS.Modules.Lis;
using Th = BrightPAS.Modules.Theatre;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Population health and electronic public health reporting (0.77.0, ADR 0094): gathers the population, what has been done to each person
/// (theatre and endoscopy procedures, lab tests, vaccines), hospital use, and lab results to look through for notifiable organisms – from
/// whichever modules are licensed.
/// </summary>
public sealed class PopulationLinks(IServiceProvider sp, LicenceCache licence)
{
    private bool Has(string module) => licence.Status.AccessTo(module) != ModuleAccess.None;

    /// <summary>Everyone in the patient index (merged records left out), up to 50 000.</summary>
    public async Task<IReadOnlyList<PopPerson>> PeopleAsync(CancellationToken ct = default)
    {
        await using var scope = sp.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();
        return (await db.Patients.AsNoTracking().Where(p => p.MergedIntoId == null).OrderBy(p => p.Mrn).Take(50_000)
                .Select(p => new { p.Id, p.Mrn, p.FamilyName, p.GivenNames, p.DateOfBirth, p.Sex, p.IsTestPatient, p.MobilePhone, p.HomePhone }).ToListAsync(ct))
            .Select(p => new PopPerson(p.Id, p.Mrn, $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", p.DateOfBirth, p.Sex.ToString(), p.IsTestPatient, p.MobilePhone ?? p.HomePhone)).ToList();
    }

    /// <summary>Procedures, lab tests and vaccines in the last 15 years.</summary>
    public async Task<IReadOnlyList<PopEvent>> EventsAsync(CancellationToken ct = default)
    {
        await using var scope = sp.CreateAsyncScope();
        var s = scope.ServiceProvider;
        var since = NzTime.Today(sp.GetRequiredService<TimeProvider>()).AddYears(-15);
        var events = new List<PopEvent>();
        if (Has(Th.TheatreModule.Id))
        {
            var th = s.GetRequiredService<Th.TheatreDbContext>();
            events.AddRange((await th.Bookings.AsNoTracking().Join(th.Sessions.AsNoTracking(), x => x.SessionId, y => y.Id, (x, y) => new { x.PatientId, x.Procedure, x.Status, y.Date })
                    .Where(x => x.Date >= since && (x.Status == Th.BookingStatus.Recovery || x.Status == Th.BookingStatus.Discharged)).ToListAsync(ct))
                .Select(x => new PopEvent(x.PatientId, x.Date, x.Procedure)));
        }
        if (Has(Labs.LabsModule.Id))
        {
            var a = NzTime.StartOfDay(since);
            events.AddRange((await s.GetRequiredService<Labs.LabsDbContext>().Reports.AsNoTracking()
                    .Where(r => r.PatientId != null && r.ReportedAt >= a && r.ResultStatus != Labs.LabResultStatus.Cancelled).Select(r => new { r.PatientId, r.ReportedAt, r.TestName }).ToListAsync(ct))
                .Select(r => new PopEvent(r.PatientId!.Value, r.ReportedAt!.Value.NzDate(), r.TestName)));
        }
        if (Has(PublicHealthModule.Id))
        {
            var ph = s.GetRequiredService<PhDbContext>();
            events.AddRange(await ph.Immunisations.AsNoTracking().Join(ph.Vaccines.AsNoTracking(), x => x.VaccineId, v => v.Id, (x, v) => new { x.PatientId, x.GivenOn, v.Name, v.Protects })
                .Where(x => x.GivenOn >= since).Select(x => new PopEvent(x.PatientId, x.GivenOn, x.Name + " " + x.Protects)).ToListAsync(ct));
        }
        return events;
    }

    /// <summary>Admissions and ED visits in the last 12 months, per patient.</summary>
    public async Task<IReadOnlyDictionary<Guid, PopUse>> UseAsync(CancellationToken ct = default)
    {
        await using var scope = sp.CreateAsyncScope();
        var s = scope.ServiceProvider;
        var since = sp.GetRequiredService<TimeProvider>().GetUtcNow().AddYears(-1);
        var adm = new Dictionary<Guid, int>();
        var ed = new Dictionary<Guid, int>();
        if (Has(Beds.BedsModule.Id))
            adm = (await s.GetRequiredService<Beds.BedsDbContext>().Admissions.AsNoTracking().Where(x => x.AdmittedAt >= since).GroupBy(x => x.PatientId)
                .Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct)).ToDictionary(x => x.Key, x => x.N);
        if (Has(Ed.EdModule.Id))
            ed = (await s.GetRequiredService<Ed.EdDbContext>().Attendances.AsNoTracking().Where(x => x.ArrivedAt >= since).GroupBy(x => x.PatientId)
                .Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct)).ToDictionary(x => x.Key, x => x.N);
        return adm.Keys.Union(ed.Keys).ToDictionary(k => k, k => new PopUse(adm.GetValueOrDefault(k), ed.GetValueOrDefault(k)));
    }

    /// <summary>Lab results since a time: authorised laboratory system results and matched reports in the labs inbox.</summary>
    public async Task<IReadOnlyList<LabFinding>> LabFindingsAsync(DateTimeOffset since, CancellationToken ct = default)
    {
        await using var scope = sp.CreateAsyncScope();
        var s = scope.ServiceProvider;
        var found = new List<LabFinding>();
        if (Has(Lis.LisModule.Id))
        {
            var lis = s.GetRequiredService<Lis.LisDbContext>();
            found.AddRange((await lis.Results.AsNoTracking().Where(r => r.EnteredAt >= since)
                    .Join(lis.Orders.AsNoTracking().Where(o => o.Status == Lis.LisStatus.Authorised), r => r.OrderId, o => o.Id, (r, o) => new { o.Number, o.PatientId, r.TestId, r.Text, r.Value, r.EnteredAt })
                    .Join(lis.Tests.AsNoTracking(), x => x.TestId, t => t.Id, (x, t) => new { x.Number, x.PatientId, t.Code, t.Name, x.Text, x.Value, x.EnteredAt }).ToListAsync(ct))
                .Where(x => !string.IsNullOrWhiteSpace(x.Text))
                .Select(x => new LabFinding(x.PatientId, $"{x.Number}/{x.Code}", x.Name, x.Text!, x.EnteredAt!.Value)));
        }
        if (Has(Labs.LabsModule.Id))
        {
            var labs = s.GetRequiredService<Labs.LabsDbContext>();
            found.AddRange((await labs.Reports.AsNoTracking().Where(r => r.PatientId != null && r.ReceivedAt >= since && r.ResultStatus != Labs.LabResultStatus.Cancelled && r.SupersededById == null)
                    .Include(r => r.Observations).ToListAsync(ct))
                .Select(r => new LabFinding(r.PatientId!.Value, $"{r.AccessionNumber ?? r.Id.ToString("N")[..10]}/{r.TestCode}", r.TestName,
                    string.Join("; ", r.Observations.OrderBy(o => o.Sequence).Select(o => $"{o.Name}: {o.Value}").Append(r.Comment ?? "")).Trim(' ', ';'), r.ReportedAt ?? r.ReceivedAt)));
        }
        return found;
    }
}

/// <summary>Every hour, when "look through lab results" is on, drafts notifications from new lab results (0.77.0).</summary>
public sealed class PublicHealthLabWorker(IServiceScopeFactory scopes, LicenceCache licence, PopulationLinks links, TimeProvider clock, ILogger<PublicHealthLabWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (licence.Status.AccessTo(PublicHealthModule.Id) == ModuleAccess.None) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var ph = scope.ServiceProvider.GetRequiredService<PublicHealthService>();
                var settings = await ph.SettingsAsync(stoppingToken);
                if (!settings.AutoFromLabs) continue;
                var since = (settings.LabsScannedAt ?? clock.GetUtcNow().AddDays(-2)).AddHours(-1);
                var n = await scope.ServiceProvider.GetRequiredService<ElectronicReportingService>().FromLabsAsync(await links.LabFindingsAsync(since, stoppingToken), "system", stoppingToken);
                if (n > 0) log.LogInformation("Public health: {Count} notification(s) drafted from lab results.", n);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogError(ex, "Looking through lab results for notifiable organisms failed; it will try again in an hour."); }
        }
    }
}
