using BrightPAS.Licensing;
using BrightPAS.Modules.Beds;
using BrightPAS.Modules.Outpatients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Integration;

/// <summary>Outpatients → bed management (0.56.0, ADR 0073), only when both are licensed: a visit ending "admission requested" asks for a bed (source Clinic).</summary>
public sealed class ClinicBedsLink(LicenceCache licence, IServiceProvider sp)
{
    public async Task<string?> AfterOutcomeAsync(Guid appointmentId, string user, CancellationToken ct = default)
    {
        if (licence.Status.AccessTo(OutpatientsModule.Id) != ModuleAccess.Full || licence.Status.AccessTo(BedsModule.Id) != ModuleAccess.Full) return null;
        var opd = sp.GetRequiredService<OutpatientService>();
        var a = await opd.GetAsync(appointmentId, ct);
        if (a?.Outcome != VisitOutcome.AdmissionRequested) return null;
        var clinic = (await opd.ClinicsAsync(ct)).FirstOrDefault(c => c.Id == a.ClinicId);
        var (req, errors) = await sp.GetRequiredService<BedService>().RequestAsync(new(a.PatientId, AdmissionSource.Clinic, clinic?.Specialty ?? "Outpatients", clinic?.Clinician, a.OutcomeNote, null), user, ct: ct);
        return req is null ? string.Join(" ", errors) : req.Number;
    }
}
