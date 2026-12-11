using BrightPAS.Licensing;
using BrightPAS.Modules.Beds;
using BrightPAS.Modules.Ed;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Integration;

/// <summary>
/// ED ↔ bed management (0.55.0, ADR 0072), only when both modules are licensed: a decision to admit in ED raises a bed request; when the
/// bed manager admits that patient into a bed, the ED visit is closed as "Admitted" to that ward.
/// </summary>
public sealed class EdBedsLink(LicenceCache licence, IServiceProvider sp)
{
    private bool Both => licence.Status.AccessTo(EdModule.Id) == ModuleAccess.Full && licence.Status.AccessTo(BedsModule.Id) == ModuleAccess.Full;

    public async Task AfterEdDecisionAsync(Guid attendanceId, string user, CancellationToken ct = default)
    {
        if (!Both) return;
        var a = await sp.GetRequiredService<EdService>().GetAsync(attendanceId, ct);
        if (a?.ReferredTo is null) return;
        await sp.GetRequiredService<BedService>().RequestAsync(new(a.PatientId, AdmissionSource.Emergency, a.ReferredTo, a.Clinician, a.PresentingComplaint, null, a.Id), user, ct: ct);
    }

    public async Task AfterAdmitAsync(Guid admissionId, string user, CancellationToken ct = default)
    {
        if (!Both) return;
        var beds = sp.GetRequiredService<BedService>();
        var adm = await beds.GetAsync(admissionId, ct);
        if (adm?.EdAttendanceId is not { } edId || adm.WardId is not { } wardId) return;
        var ward = (await beds.WardsAsync(ct)).FirstOrDefault(w => w.Id == wardId)?.Name;
        var ed = sp.GetRequiredService<EdService>();
        if (await ed.GetAsync(edId, ct) is { Status: not EdStatus.Departed, SeenAt: not null })
            await ed.DepartAsync(edId, new(EdOutcome.Admitted, $"Admitted to a bed ({adm.Number}).", ward), user, ct);
    }
}
