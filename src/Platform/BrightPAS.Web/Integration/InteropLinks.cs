using System.Net.Http.Headers;
using System.Text;
using BrightPAS.Licensing;
using BrightPAS.Modules.Care;
using BrightPAS.Modules.Interop;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Fhir;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Interoperability links (0.75.0, ADR 0092): builds the patient summary from what is licensed (allergies always; other alerts;
/// home care; end-of-life decisions), sends shares to the national exchange and compositions to the openEHR repository when those
/// connections are switched on. Otherwise everything stays as a file to download.
/// </summary>
public sealed class InteropLinks(LicenceCache licence, IServiceProvider sp, IHttpClientFactory http)
{
    private bool Has(string id) => licence.Status.AccessTo(id) == ModuleAccess.Full;

    public async Task<(Share? Share, IReadOnlyList<string> Errors)> CreateShareAsync(Guid patientId, ShareKind kind, string user, CancellationToken ct = default)
    {
        var patients = sp.GetRequiredService<PatientsDbContext>();
        var p = await patients.Patients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == patientId, ct);
        if (p is null) return (null, ["Patient not found."]);
        var sections = new List<SummarySection>();
        var alerts = await patients.Alerts.AsNoTracking().Where(a => a.PatientId == patientId && a.IsActive && a.Type != AlertType.Allergy && a.Type != AlertType.Administrative).OrderBy(a => a.RecordedAt).ToListAsync(ct);
        sections.Add(new("Alerts", [.. alerts.Select(a => $"{a.Type}: {a.Description}")]));
        if (Has(CommunityModule.Id))
        {
            var en = (await sp.GetRequiredService<CommunityService>().ActiveAsync(ct)).Where(e => e.PatientId == patientId).ToList();
            sections.Add(new("Care at home", [.. en.Select(e => $"{e.Programme} since {e.StartedOn:d MMM yyyy}: {e.Plan}")]));
        }
        if (Has(EndOfLifeModule.Id))
        {
            var s = await sp.GetRequiredService<EndOfLifeService>().SummaryAsync(patientId, ct);
            var lines = new List<string>();
            if (s.Plan is { } plan) lines.Add($"Advance care plan (reviewed {plan.ReviewedOn:d MMM yyyy}): {plan.Wishes}");
            if (s.Resus is { } r) lines.Add($"Resuscitation: {(r.Decision == ResusDecision.NotForCpr ? "NOT for CPR" : "For CPR")}{(r.Limits is null ? "" : "; " + r.Limits)}");
            sections.Add(new("Advance care planning", lines));
        }
        var (share, errors) = await sp.GetRequiredService<ExchangeService>().CreateShareAsync(patientId, kind, FhirServer.PatientResource(p), sections, user, ct);
        if (share is not null) await TrySendShareAsync(share.Id, ct);
        return (share, errors);
    }

    /// <summary>Sends a share when the exchange is switched on; returns the error, if any.</summary>
    public async Task<string?> TrySendShareAsync(Guid shareId, CancellationToken ct = default)
    {
        var svc = sp.GetRequiredService<ExchangeService>();
        var settings = await svc.SettingsAsync(ct);
        if (!settings.Enabled || settings.Endpoint is null) return null;
        var s = await svc.ShareAsync(shareId, ct);
        if (s is null || s.Status is ShareStatus.Sent or ShareStatus.Withdrawn) return null;
        string? error;
        try
        {
            using var content = new StringContent(s.Document, Encoding.UTF8);
            content.Headers.ContentType = new MediaTypeHeaderValue(FhirServer.FhirJson);
            using var res = await http.CreateClient("interop").PostAsync(settings.Endpoint, content, ct);
            error = res.IsSuccessStatusCode ? null : $"The exchange answered {(int)res.StatusCode} {res.ReasonPhrase}.";
        }
        catch (HttpRequestException e) { error = "Could not reach the exchange: " + e.Message; }
        catch (TaskCanceledException) { error = "The exchange did not answer in time."; }
        await svc.MarkAsync(shareId, error is null, error, ct);
        return error;
    }

    public async Task<(Composition? Composition, IReadOnlyList<string> Errors)> VitalsAsync(Guid patientId, string user, CancellationToken ct = default)
    {
        if (!Has(CommunityModule.Id)) return (null, ["Vital signs come from home care readings; home care is not licensed."]);
        var comm = sp.GetRequiredService<CommunityService>();
        var readings = new List<VitalReading>();
        foreach (var e in (await comm.ActiveAsync(ct)).Where(e => e.PatientId == patientId))
            readings.AddRange((await comm.DetailAsync(e.Id, ct)).Readings.Take(50).Select(r => new VitalReading(r.Kind, r.Value, r.At)));
        return await sp.GetRequiredService<OpenEhrService>().VitalsAsync(patientId, readings, user, ct);
    }

    /// <summary>Sends a composition (FLAT JSON) to the repository when switched on: makes sure the EHR exists, then posts the composition.</summary>
    public async Task<string?> TrySendCompositionAsync(Guid compositionId, CancellationToken ct = default)
    {
        var svc = sp.GetRequiredService<OpenEhrService>();
        var settings = await svc.SettingsAsync(ct);
        if (!settings.Enabled || settings.CdrUrl is null) return null;
        var c = await svc.CompositionAsync(compositionId, ct);
        if (c is null || c.Status == CompositionStatus.Sent) return null;
        var ehr = (await svc.EhrAsync(c.PatientId, true, ct))!;
        var client = http.CreateClient("interop");
        string? error = null, uid = null;
        try
        {
            using (var put = new HttpRequestMessage(HttpMethod.Put, $"{settings.CdrUrl}/ehr/{ehr.EhrId}"))
            using (var r1 = await client.SendAsync(put, ct))
                if (!r1.IsSuccessStatusCode && (int)r1.StatusCode != 409) error = $"The repository refused the EHR ({(int)r1.StatusCode}).";
            if (error is null)
            {
                using var content = new StringContent(c.Json, Encoding.UTF8, "application/json");
                using var r2 = await client.PostAsync($"{settings.CdrUrl}/ehr/{ehr.EhrId}/composition?templateId={Uri.EscapeDataString(c.Template)}&format=FLAT", content, ct);
                if (r2.IsSuccessStatusCode) uid = r2.Headers.ETag?.Tag.Trim('"') ?? r2.Headers.Location?.Segments.LastOrDefault();
                else error = $"The repository answered {(int)r2.StatusCode} {r2.ReasonPhrase}.";
            }
        }
        catch (HttpRequestException e) { error = "Could not reach the repository: " + e.Message; }
        catch (TaskCanceledException) { error = "The repository did not answer in time."; }
        await svc.MarkAsync(compositionId, uid, error, ct);
        return error;
    }
}
