using BrightPAS.Modules.Equity;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Api;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Equity report (0.82.0, ADR 0099): measures by prioritised ethnicity (HISO 10001) for the last months, with the gap against European /
/// non-Māori non-Pacific. Uses outpatient appointments when that module is licensed. Test patients are left out.
/// </summary>
public static class EquityReport
{
    /// <summary>Returned by EquityReport.BuildAsync.</summary>
    public sealed record Row(string Group, int Patients, int WithWhanau, int Appointments, int DidNotAttend, double? DnaPercent, double? DnaRatio);

    public static async Task<IReadOnlyList<Row>> BuildAsync(IServiceProvider sp, int months, TimeProvider clock, CancellationToken ct = default)
    {
        var patients = sp.GetRequiredService<PatientsDbContext>();
        var eq = sp.GetRequiredService<EqDbContext>();
        var list = await patients.Patients.AsNoTracking().Where(p => !p.IsTestPatient && p.MergedIntoId == null)
            .Select(p => new { p.Id, Codes = p.Ethnicities.Select(e => e.Code).ToList() }).ToListAsync(ct);
        var group = list.ToDictionary(p => p.Id, p => EquityService.Prioritised(p.Codes));
        var whanau = (await eq.Whanau.AsNoTracking().Where(w => w.IsActive).Select(w => w.PatientId).Distinct().ToListAsync(ct)).ToHashSet();
        var appts = new List<(Guid PatientId, bool Dna)>();
        if (EngagementEndpoints.Licensed(sp, "outpatients"))
        {
            var now = clock.GetUtcNow();
            var since = now.AddMonths(-months);
            var opd = sp.GetRequiredService<BrightPAS.Modules.Outpatients.OpdDbContext>();
            appts = (await opd.Appointments.AsNoTracking().Where(a => a.StartsAt >= since && a.StartsAt < now
                    && (a.Status == BrightPAS.Modules.Outpatients.AppointmentStatus.Completed || a.Status == BrightPAS.Modules.Outpatients.AppointmentStatus.DidNotAttend))
                .Select(a => new { a.PatientId, a.Status }).ToListAsync(ct))
                .Select(a => (a.PatientId, a.Status == BrightPAS.Modules.Outpatients.AppointmentStatus.DidNotAttend)).ToList();
        }
        var rows = EquityService.Groups.Select(g =>
        {
            var ids = group.Where(x => x.Value == g).Select(x => x.Key).ToHashSet();
            var a = appts.Where(x => ids.Contains(x.PatientId)).ToList();
            var dna = a.Count(x => x.Dna);
            return new Row(g, ids.Count, ids.Count(whanau.Contains), a.Count, dna, a.Count == 0 ? null : Math.Round(100.0 * dna / a.Count, 1), null);
        }).ToList();
        var reference = rows.Single(r => r.Group == EquityService.European).DnaPercent;
        return rows.Select(r => r with { DnaRatio = reference is > 0 && r.DnaPercent is { } d ? Math.Round(d / reference.Value, 2) : null }).ToList();
    }
}
