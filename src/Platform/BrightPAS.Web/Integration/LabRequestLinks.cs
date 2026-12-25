using BrightPAS.Core;
using System.Globalization;
using System.Text;
using BrightPAS.Licensing;
using BrightPAS.Modules.LabRequests;
using BrightPAS.Modules.Labs;
using BrightPAS.Modules.Lis;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>Returned by LabRequestLinks.ResultsAsync.</summary>
public sealed record PatientResult(Guid ReportId, string Test, string Laboratory, DateTimeOffset? CollectedAt, DateTimeOffset? ReportedAt, string Status, bool Abnormal, bool Released,
    DateTimeOffset? ReleasedAt, string? Note, IReadOnlyList<PatientResultLine> Lines);
/// <summary>Input to LabRequestLinks.PatientResult.</summary>
public sealed record PatientResultLine(string Name, string Value, string? Units, string? Range, string? Flag);

/// <summary>
/// Lab requests (0.80.0, ADR 0097) joined to the other modules: results arriving in the labs inbox with one of our request numbers,
/// result copies as HL7 ORU messages, requests to the hospital's own laboratory (LIS), and released results for the patient portal.
/// </summary>
public sealed class LabRequestLinks(LicenceCache licence, IServiceProvider sp, TimeProvider clock)
{
    private bool Has(string module) => licence.Status.AccessTo(module) != ModuleAccess.None;

    /// <summary>Finds results received since <paramref name="since"/> whose placer order number is one of our requests (RQ…), and links them.</summary>
    public async Task<int> ScanResultsAsync(DateTimeOffset since, CancellationToken ct = default)
    {
        if (!Has(LabsModule.Id) || !Has(LabRequestsModule.Id)) return 0;
        var labs = sp.GetRequiredService<LabsDbContext>();
        var found = await labs.Reports.AsNoTracking().Where(r => r.ReceivedAt >= since && r.PlacerOrderNumber != null && r.PlacerOrderNumber.StartsWith("RQ") && r.SupersededById == null)
            .Select(r => new ResultFound(r.Id, r.PlacerOrderNumber!, r.PatientId)).Take(1000).ToListAsync(ct);
        var svc = sp.GetRequiredService<LabRequestService>();
        var n = 0;
        foreach (var f in found) n += await svc.ResultArrivedAsync(f, ct);
        return n;
    }

    /// <summary>A result as an HL7 v2.4 ORU^R01 message addressed to a copy-to doctor.</summary>
    public async Task<string?> ResultMessageAsync(Guid reportId, CopyTo to, CancellationToken ct = default)
    {
        if (!Has(LabsModule.Id)) return null;
        var labs = sp.GetRequiredService<LabsDbContext>();
        var r = await labs.Reports.AsNoTracking().Include(x => x.Observations).SingleOrDefaultAsync(x => x.Id == reportId, ct);
        if (r is null) return null;
        var settings = await sp.GetRequiredService<LabRequestService>().SettingsAsync(ct);
        string H(string? s) => LabRequestService.H(s);
        var now = clock.GetUtcNow().ToNz().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        string T(DateTimeOffset? t) => t is { } v ? v.ToNz().ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture) : "";
        var sb = new StringBuilder();
        void Seg(string s) => sb.Append(s).Append('\r');
        Seg($"MSH|^~\\&|BRIGHTPAS|{H(settings.Facility)}||{H(to.Edi)}|{now}||ORU^R01|COPY{reportId:N}|P|2.4|||AL|NE|NZL");
        Seg($"PID|1||{H(r.PatientNhi ?? r.PatientMrn)}^^^{(r.PatientNhi is null ? H(settings.Facility) : "NHI")}||{H(r.PatientFamilyName)}^{H(r.PatientGivenNames)}||{r.PatientDateOfBirth:yyyyMMdd}");
        Seg($"OBR|1|{H(r.PlacerOrderNumber)}|{H(r.AccessionNumber)}|{H(r.TestCode)}^{H(r.TestName)}^L|||{T(r.CollectedAt)}|||||||||{H(r.RequestedByCode)}^{H(r.RequestedBy)}||||||{T(r.ReportedAt)}||{H(r.Laboratory)}|{(r.ResultStatus == LabResultStatus.Final ? "F" : r.ResultStatus == LabResultStatus.Corrected ? "C" : "P")}||||||||||||||||||||{H(to.Hpi)}^{H(to.Name)}");
        foreach (var o in r.Observations.OrderBy(o => o.Sequence))
            Seg($"OBX|{o.Sequence}|{H(o.ValueType ?? "ST")}|{H(o.Code)}^{H(o.Name)}^L||{H(o.Value)}|{H(o.Units)}|{H(o.ReferenceRange)}|{H(o.Flag)}|||F");
        if (r.Comment is { } c) Seg($"NTE|1|L|{H(c)}");
        Seg($"NTE|2|P|Copy of results sent by BrightPAS to {H(to.Name)}");
        return sb.ToString();
    }

    /// <summary>Places the request in the hospital's own laboratory (LIS) when its tests are in the LIS catalogue.</summary>
    public async Task<string?> OwnLabAsync(LabRequest r, IReadOnlyList<SheetItem> tests, string user, CancellationToken ct = default)
    {
        if (!Has(LisModule.Id)) return "The hospital laboratory (LIS) module is not licensed – print the form instead.";
        var lis = sp.GetRequiredService<LisDbContext>();
        var codes = tests.Select(t => t.Code).ToList();
        var ids = await lis.Tests.AsNoTracking().Where(t => codes.Contains(t.Code) && t.IsActive).Select(t => t.Id).ToListAsync(ct);
        if (ids.Count == 0) return "None of these tests are in the hospital laboratory's catalogue – print the form instead.";
        var (order, errors) = await sp.GetRequiredService<LisService>().OrderAsync(new LisOrderInput(r.PatientId, ids,
            r.Priority == RequestPriority.Urgent ? LisPriority.Urgent : LisPriority.Routine, LisSource.Outpatient, $"Request {r.Number}. {r.ClinicalNotes}".Trim(), r.RequesterName), user, ct);
        return order is null ? string.Join(" ", errors) : null;
    }

    /// <summary>Final or corrected results for a patient from the labs inbox, with whether each is released to the portal.</summary>
    public async Task<IReadOnlyList<PatientResult>> ResultsAsync(Guid patientId, bool releasedOnly, CancellationToken ct = default)
    {
        if (!Has(LabsModule.Id) || !Has(LabRequestsModule.Id)) return [];
        var releases = (await sp.GetRequiredService<LabRequestService>().ReleasesAsync(patientId, ct)).ToDictionary(x => x.ReportId);
        var labs = sp.GetRequiredService<LabsDbContext>();
        var q = labs.Reports.AsNoTracking().Include(x => x.Observations).Where(x => x.PatientId == patientId && x.SupersededById == null);
        if (releasedOnly)
        {
            var ids = releases.Keys.ToList();
            q = q.Where(x => ids.Contains(x.Id) && (x.ResultStatus == LabResultStatus.Final || x.ResultStatus == LabResultStatus.Corrected));
        }
        var list = await q.OrderByDescending(x => x.ReportedAt ?? x.ReceivedAt).Take(200).ToListAsync(ct);
        return list.Select(r =>
        {
            releases.TryGetValue(r.Id, out var rel);
            return new PatientResult(r.Id, r.TestName, r.Laboratory, r.CollectedAt, r.ReportedAt, r.ResultStatus.ToString(), r.IsAbnormal, rel is not null, rel?.ReleasedAt, rel?.Note,
                r.Observations.OrderBy(o => o.Sequence).Select(o => new PatientResultLine(o.Name, o.Value, o.Units, o.ReferenceRange, o.Flag)).ToList());
        }).ToList();
    }

    /// <summary>The patient a result belongs to (labs inbox), or null.</summary>
    public async Task<Guid?> ResultPatientAsync(Guid reportId, CancellationToken ct = default) =>
        Has(LabsModule.Id) ? await sp.GetRequiredService<LabsDbContext>().Reports.AsNoTracking().Where(x => x.Id == reportId).Select(x => x.PatientId).SingleOrDefaultAsync(ct) : null;
}

/// <summary>Every 10 minutes: reads the laboratories' order acknowledgements; every hour: links new results to our requests, sends result copies, and makes standing-order requests that are coming due (lab requests licence).</summary>
public sealed class LabRequestWorker(IServiceScopeFactory scopes, LicenceCache licence, TimeProvider clock, ILogger<LabRequestWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(10));
        var since = clock.GetUtcNow().AddDays(-2);
        var tick = -1;
        do
        {
            tick++;
            if (licence.Status.AccessTo(LabRequestsModule.Id) == ModuleAccess.None) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var acks = await scope.ServiceProvider.GetRequiredService<LabRequestService>().ReadAcksAsync(stoppingToken);
                if (acks > 0) log.LogInformation("Lab requests: {Count} order acknowledgements read.", acks);
                if (tick % 6 != 0) continue;
                var started = clock.GetUtcNow();
                var n = await RunAsync(scope.ServiceProvider, since, stoppingToken);
                since = started.AddMinutes(-10);
                if (n > 0) log.LogInformation("Lab requests: {Count} copies, results or standing requests handled.", n);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogError(ex, "Lab requests (results, copies, standing orders) failed; it will try again in an hour."); }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public static async Task<int> RunAsync(IServiceProvider sp, DateTimeOffset since, CancellationToken ct = default)
    {
        var links = sp.GetRequiredService<LabRequestLinks>();
        var svc = sp.GetRequiredService<LabRequestService>();
        var made = await links.ScanResultsAsync(since, ct);
        var (sent, print) = await svc.SendCopiesAsync((id, to) => links.ResultMessageAsync(id, to, ct), ct);
        var standing = await svc.MakeDueAsync(ct);
        return made + sent + print + standing;
    }
}
