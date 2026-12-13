using BrightPAS.Licensing;
using BrightPAS.Modules.Beds;
using BrightPAS.Modules.Services;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Bed management ↔ cleaning jobs (0.65.0, ADR 0082), only when both modules are licensed: every bed left "Cleaning" on the bed board gets
/// one cleaning job; finishing the job marks the bed available. A bed marked clean on the board by hand closes its open job.
/// </summary>
public sealed class BedCleaningLink(LicenceCache licence, IServiceProvider sp)
{
    public bool Available => licence.Status.AccessTo(ServicesModule.Id) == ModuleAccess.Full && licence.Status.AccessTo(BedsModule.Id) == ModuleAccess.Full;

    /// <summary>Makes missing jobs and closes jobs for beds no longer waiting. Returns the number of jobs made.</summary>
    public async Task<int> SyncAsync(string user, CancellationToken ct = default)
    {
        if (!Available) return 0;
        var beds = sp.GetRequiredService<BedsDbContext>();
        var svc = sp.GetRequiredService<SvcDbContext>();
        var dirty = await beds.Beds.AsNoTracking().Where(b => b.State == BedState.Cleaning && b.IsActive).Select(b => new { b.Id, b.Code, b.WardId }).ToListAsync(ct);
        var open = await svc.Jobs.Where(j => j.Kind == JobKind.Cleaning && j.BedId != null && j.Status != JobStatus.Done && j.Status != JobStatus.Cancelled).ToListAsync(ct);
        var jobs = sp.GetRequiredService<JobService>();
        foreach (var j in open.Where(j => dirty.All(d => d.Id != j.BedId)))
            await jobs.CancelAsync(j.Id, "Bed marked clean on the bed board.", user, ct);
        var wards = await beds.Wards.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.Name, ct);
        var made = 0;
        foreach (var d in dirty.Where(d => open.All(j => j.BedId != d.Id)))
        {
            var (job, _) = await jobs.RequestAsync(new(JobKind.Cleaning, null, $"{wards.GetValueOrDefault(d.WardId, "Ward")} bed {d.Code}", null, "Discharge clean", "From the bed board.", JobPriority.Urgent), user, d.Id, ct);
            if (job is not null) made++;
        }
        return made;
    }

    /// <summary>After a cleaning job is done: frees its bed if it is still waiting for cleaning.</summary>
    public async Task AfterDoneAsync(SvcJob job, string user, CancellationToken ct = default)
    {
        if (!Available || job.Kind != JobKind.Cleaning || job.BedId is not { } bedId) return;
        var bed = await sp.GetRequiredService<BedsDbContext>().Beds.AsNoTracking().SingleOrDefaultAsync(b => b.Id == bedId, ct);
        if (bed?.State == BedState.Cleaning) await sp.GetRequiredService<BedService>().SetBedStateAsync(bedId, BedState.Available, null, user, ct);
    }
}
