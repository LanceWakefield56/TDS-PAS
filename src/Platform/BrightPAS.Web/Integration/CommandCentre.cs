using BrightPAS.Core;
using BrightPAS.Licensing;
using BrightPAS.Modules.Beds;
using BrightPAS.Modules.Care;
using BrightPAS.Modules.Ed;
using BrightPAS.Modules.Outpatients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Integration;

/// <summary>Part of CommandView.Wards.</summary>
public sealed record WardCapacity(string Code, string Name, int Beds, int Occupied, int Free, int OccupancyPercent, int DueOutToday, bool Busy);
/// <summary>Returned by CommandCentre.ViewAsync.</summary>
public sealed record CommandView(
    FlowLevel Suggested, Escalation? Current,
    bool HasBeds, int Beds, int Occupied, int Free, int OccupancyPercent, int DueOutToday, int PastExpected, int WaitingForBed, int BedWaitOverdue, IReadOnlyList<WardCapacity> Wards,
    bool HasEd, int InEd, int EdWaitOverTarget, int EdStayOverTarget,
    bool HasClinics, int ClinicsToday, int ClinicPatientsToday, int ClinicPatientsWaiting,
    bool HasCommunity, int AtHome, int HomeContactsDue, int HomeWarnings);

/// <summary>
/// Patient flow command centre (0.74.0, ADR 0091): one view of beds, ED, clinics and home care, each part shown only when that module is
/// licensed, and a suggested escalation level from occupancy, ED waits over target and patients waiting for a bed. The level itself is set by a person.
/// </summary>
public sealed class CommandCentre(LicenceCache licence, IServiceProvider sp, TimeProvider clock)
{
    private bool Has(string id) => licence.Status.AccessTo(id) == ModuleAccess.Full;

    /// <summary>The live picture of the hospital: beds, emergency, theatre and discharges, for the hospitals the user may see.</summary>
    public async Task<CommandView> ViewAsync(Guid? siteId, IReadOnlyCollection<Guid>? allowedSites, CancellationToken ct = default)
    {
        var flow = sp.GetRequiredService<FlowService>();
        var current = await flow.CurrentAsync(ct);

        bool hasBeds = Has(BedsModule.Id);
        Board? board = hasBeds ? await sp.GetRequiredService<BedService>().BoardAsync(siteId, ct) : null;
        var occupants = board?.Wards.SelectMany(w => w.BedList).Select(b => b.Patient).OfType<Occupant>().ToList() ?? [];
        var wards = board?.Wards.Select(w => new WardCapacity(w.Code, w.Name, w.Beds, w.Occupied, w.Free, w.OccupancyPercent,
            w.BedList.Count(b => b.Patient?.DueToday == true), w.Busy)).ToList() ?? [];

        bool hasEd = Has(EdModule.Id);
        var ed = hasEd ? await sp.GetRequiredService<EdService>().BoardAsync(siteId, allowedSites, ct) : [];

        bool hasOpd = Has(OutpatientsModule.Id);
        var sessions = hasOpd ? await sp.GetRequiredService<OutpatientService>().DayAsync(NzTime.Today(clock), null, siteId, ct) : [];
        var appts = sessions.SelectMany(s => s.Appointments).ToList();

        bool hasComm = Has(CommunityModule.Id);
        int atHome = 0, due = 0, warn = 0;
        if (hasComm)
        {
            var comm = sp.GetRequiredService<CommunityService>();
            atHome = (await comm.ActiveAsync(ct)).Count;
            due = (await comm.DueAsync(ct)).Count;
            warn = (await comm.WarningsAsync(24, ct)).Count;
        }

        int edOver = ed.Count(r => r.WaitOverTarget || r.StayOverTarget);
        int waiting = board?.Requests.Count ?? 0;
        var suggested = FlowService.Suggest(board?.OccupancyPercent ?? 0, edOver, waiting);
        return new CommandView(suggested, current,
            hasBeds, board?.Beds ?? 0, board?.Occupied ?? 0, board?.Free ?? 0, board?.OccupancyPercent ?? 0, board?.DueOutToday ?? 0,
            occupants.Count(o => o.PastExpected), waiting, board?.Requests.Count(r => r.Overdue) ?? 0, wards,
            hasEd, ed.Count, ed.Count(r => r.WaitOverTarget), ed.Count(r => r.StayOverTarget),
            hasOpd, sessions.Count, appts.Count(a => a.Status != "Cancelled"), appts.Count(a => a.Status == "Arrived"),
            hasComm, atHome, due, warn);
    }
}
