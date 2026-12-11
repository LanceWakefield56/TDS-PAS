using BrightPAS.Licensing;
using BrightPAS.Modules.Coding;
using BrightPAS.Modules.Drg;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>Coding → DRG groupers (0.61.0, ADR 0078), only when both are licensed: coded (or submitted) episodes are brought in for grouping, with the
/// principal diagnosis (type A), other diagnoses (B, E) and procedures (O). Changes made later in Coding refresh the episode and it is grouped again.</summary>
public sealed class CodingDrgLink(LicenceCache licence, IServiceProvider sp)
{
    public bool Available => licence.Status.AccessTo(DrgModule.Id) == ModuleAccess.Full && licence.Status.AccessTo(CodingModule.Id) == ModuleAccess.Full;

    public async Task<ImportResult?> PullAsync(string user, CancellationToken ct = default)
    {
        if (!Available) return null;
        var coding = sp.GetRequiredService<CodingDbContext>();
        var list = await coding.Episodes.AsNoTracking().Include(e => e.Items)
            .Where(e => e.Status == CodingStatus.Coded || e.Status == CodingStatus.Submitted).OrderBy(e => e.DischargeDate).Take(2000).ToListAsync(ct);
        var ids = list.Select(e => e.PatientId).Distinct().ToList();
        var mrn = await sp.GetRequiredService<PatientsDbContext>().Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Mrn, ct);
        var source = list.Where(e => e.Items.Any(i => i.DiagnosisType == "A")).Select(e => new SourceEpisode(e.Id, e.PatientId,
            $"{mrn.GetValueOrDefault(e.PatientId, "?")}-{e.AdmissionDate:yyyyMMdd}", e.AdmissionDate, e.DischargeDate, Separation(e.EventEndType),
            e.Items.OrderBy(i => i.Sequence).First(i => i.DiagnosisType == "A").Code,
            [.. e.Items.Where(i => i.DiagnosisType is "B" or "E").OrderBy(i => i.Sequence).Select(i => i.Code)],
            [.. e.Items.Where(i => i.DiagnosisType == "O").OrderBy(i => i.Sequence).Select(i => i.Code)]));
        var svc = sp.GetRequiredService<DrgService>();
        var r = await svc.AddFromSourceAsync(source, user, ct);
        if (r.Added + r.Updated > 0) await svc.GroupAllAsync(false, user, ct);
        return r;
    }

    /// <summary>NMDS event end type → how the stay ended (DD died; DT/DP/DO transfers; the rest home).</summary>
    public static string Separation(string? eventEndType) => (eventEndType ?? "").ToUpperInvariant() switch
    {
        "DD" or "DF" => "Died",
        "DT" or "DP" or "DO" or "DA" => "Transfer",
        "" => "Other",
        _ => "Home",
    };
}
