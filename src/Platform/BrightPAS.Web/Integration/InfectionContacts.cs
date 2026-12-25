using BrightPAS.Licensing;
using BrightPAS.Modules.Beds;
using BrightPAS.Modules.PublicHealth;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Contact tracing for infection control (0.64.0, ADR 0081): finds patients who were on the same ward as an infected patient, from the
/// bed history (Bed management module), between a number of days before the organism was found and the start of isolation (or now).
/// Without bed management the contacts are entered by hand.
/// </summary>
public sealed class InfectionContacts(IServiceProvider sp, LicenceCache licence, TimeProvider clock)
{
    public bool Available => licence.Status.AccessTo(BedsModule.Id) != ModuleAccess.None;

    /// <summary>Returned by InfectionContacts.StaysAsync.</summary>
    private sealed record Stay(Guid PatientId, Guid WardId, DateTimeOffset From, DateTimeOffset To);

    public async Task<(int Added, IReadOnlyList<string> Errors)> TraceAsync(Guid infectionId, int daysBefore, string user, CancellationToken ct = default)
    {
        if (!Available) return (0, ["Contact tracing from the bed history needs the bed management module."]);
        if (daysBefore is < 0 or > 30) return (0, ["Look back 0 to 30 days."]);
        await using var scope = sp.CreateAsyncScope();
        var s = scope.ServiceProvider;
        var ph = s.GetRequiredService<PhDbContext>();
        var inf = await ph.Infections.AsNoTracking().SingleOrDefaultAsync(i => i.Id == infectionId, ct);
        if (inf is null) return (0, ["That record no longer exists."]);
        var from = inf.DetectedAt.AddDays(-daysBefore);
        var to = inf.IsolationFrom is { } iso && iso > from ? iso : clock.GetUtcNow();
        var stays = await StaysAsync(s.GetRequiredService<BedsDbContext>(), from, to, ct);
        var wards = await s.GetRequiredService<BedsDbContext>().Wards.AsNoTracking().ToDictionaryAsync(w => w.Id, w => w.Name, ct);
        var mine = stays.Where(x => x.PatientId == inf.PatientId).ToList();
        var found = new List<ContactFound>();
        foreach (var m in mine)
        {
            foreach (var o in stays.Where(x => x.PatientId != inf.PatientId && x.WardId == m.WardId))
            {
                var a = o.From > m.From ? o.From : m.From;
                var b = o.To < m.To ? o.To : m.To;
                if (a < b) found.Add(new ContactFound(o.PatientId, wards.GetValueOrDefault(m.WardId, "Ward"), a, b));
            }
        }
        return await s.GetRequiredService<InfectionService>().AddContactsAsync(infectionId, found, user, ct);
    }

    /// <summary>Every ward stay overlapping the window, from admissions and bed moves; each stay is clipped to the window.</summary>
    private async Task<List<Stay>> StaysAsync(BedsDbContext db, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var adms = await db.Admissions.AsNoTracking().Where(a => a.AdmittedAt != null && a.AdmittedAt < to && (a.DischargedAt == null || a.DischargedAt > from))
            .Select(a => new { a.Id, a.PatientId, a.WardId, a.AdmittedAt, a.DischargedAt }).ToListAsync(ct);
        var ids = adms.Select(a => a.Id).ToList();
        var moves = await db.Moves.AsNoTracking().Where(m => ids.Contains(m.AdmissionId)).OrderBy(m => m.At).Select(m => new { m.AdmissionId, m.ToBedId, m.At }).ToListAsync(ct);
        var bedWard = await db.Beds.AsNoTracking().ToDictionaryAsync(b => b.Id, b => b.WardId, ct);
        var stays = new List<Stay>();
        foreach (var a in adms)
        {
            var end = a.DischargedAt ?? now;
            var mv = moves.Where(m => m.AdmissionId == a.Id).ToList();
            if (mv.Count == 0)
            {
                if (a.WardId is { } w) stays.Add(new Stay(a.PatientId, w, a.AdmittedAt!.Value, end));
                continue;
            }
            for (var i = 0; i < mv.Count; i++)
                if (bedWard.TryGetValue(mv[i].ToBedId, out var ward))
                    stays.Add(new Stay(a.PatientId, ward, mv[i].At, i + 1 < mv.Count ? mv[i + 1].At : end));
        }
        return stays.Select(x => x with { From = x.From < from ? from : x.From, To = x.To > to ? to : x.To }).Where(x => x.From < x.To).ToList();
    }
}
