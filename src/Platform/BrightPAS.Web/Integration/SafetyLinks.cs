using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Safety;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>Medicines reconciliation (0.84.0): the medicines charted now, from prescribing orders when that module is licensed.</summary>
public sealed class ChartedMedicines(IServiceProvider sp, LicenceCache licence) : IChartedMedicines
{
    public async Task<IReadOnlyList<string>> ForPatientAsync(Guid patientId, CancellationToken ct = default)
    {
        if (licence.Status.AccessTo(BrightPAS.Modules.Prescribing.PrescribingModule.Id) == ModuleAccess.None) return [];
        var rx = sp.GetRequiredService<BrightPAS.Modules.Prescribing.RxDbContext>();
        return await rx.Orders.AsNoTracking().Where(o => o.PatientId == patientId && o.Status == BrightPAS.Modules.Prescribing.OrderStatus.Active)
            .OrderBy(o => o.Medicine).Select(o => o.Medicine + " " + o.Dose).Take(50).ToListAsync(ct);
    }
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Home medicines and reconciliations.</summary>
public sealed class MedRecMerge(MrecDbContext db) : IPatientMergeParticipant
{
    public string Name => "Home medicines and reconciliations";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.HomeMeds.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Reconciliations.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Safeguarding screens and restraint events.</summary>
public sealed class SafeguardingMerge(SgDbContext db) : IPatientMergeParticipant
{
    public string Name => "Safeguarding screens and restraint events";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Screenings.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Restraints.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Clinical photos and wounds.</summary>
public sealed class ClinicalPhotosMerge(CphDbContext db) : IPatientMergeParticipant
{
    public string Name => "Clinical photos and wounds";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) =>
        await db.Wounds.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct)
        + await db.Photos.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

// ------------------------------------------------------------------ research (0.88.0)
/// <summary>When two patient records are merged, moves this data to the patient that is kept: Aged care residents.</summary>
public sealed class AgedCareMerge(BrightPAS.Modules.AgedCare.AgedCareService svc) : IPatientMergeParticipant
{
    public string Name => "Aged care residents";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MoveAsync(from, to, ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Rehab episodes.</summary>
public sealed class RehabMerge(BrightPAS.Modules.AgedCare.RehabService svc) : IPatientMergeParticipant
{
    public string Name => "Rehab episodes";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MoveAsync(from, to, ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Research participants and contact preference.</summary>
public sealed class StudiesMerge(BrightPAS.Modules.Studies.StudyService svc) : IPatientMergeParticipant
{
    public string Name => "Research participants and contact preference";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MoveAsync(from, to, ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Study visits.</summary>
public sealed class StudyVisitsMerge(BrightPAS.Modules.Studies.StudyVisitService svc) : IPatientMergeParticipant
{
    public string Name => "Study visits";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MoveAsync(from, to, ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Trial adverse events.</summary>
public sealed class TrialSafetyMerge(BrightPAS.Modules.Studies.AdverseEventService svc) : IPatientMergeParticipant
{
    public string Name => "Trial adverse events";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MoveAsync(from, to, ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Trial medicine kits.</summary>
public sealed class TrialMedsMerge(BrightPAS.Modules.Studies.TrialMedService svc) : IPatientMergeParticipant
{
    public string Name => "Trial medicine kits";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MoveAsync(from, to, ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Research samples.</summary>
public sealed class BiobankMerge(BrightPAS.Modules.Studies.BiobankService svc) : IPatientMergeParticipant
{
    public string Name => "Research samples";
    public Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => svc.MovePatientAsync(from, to, ct);
}
