using BrightPAS.Core;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Performance;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;
using Beds = BrightPAS.Modules.Beds;
using Bil = BrightPAS.Modules.Billing;
using Ed = BrightPAS.Modules.Ed;
using Th = BrightPAS.Modules.Theatre;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Quality and costing (0.77.0, ADR 0094): gathers the patient events to cost, the theatre cases for registries and our own indicator figures
/// for benchmarking, from whichever modules are licensed.
/// </summary>
public sealed class PerformanceLinks(IServiceProvider sp, LicenceCache licence, BrightPAS.Modules.Quality.IIndicatorCalculators indicators)
{
    private bool Has(string module) => licence.Status.AccessTo(module) != ModuleAccess.None;

    public IReadOnlyList<(string Key, string Name)> Indicators => indicators.Available;

    /// <summary>Our rate per 100 for an indicator over a period, and the number of cases behind it. Null when its module isn't licensed or there were no cases.</summary>
    public async Task<(decimal? Value, int Cases)> OursAsync(string key, DateOnly fromDay, DateOnly toDay, CancellationToken ct = default)
    {
        var cases = await indicators.CasesAsync(key, fromDay, toDay, ct);
        if (cases is null) return (null, 0);
        var den = cases.Where(c => c.InDenominator).ToList();
        return den.Count == 0 ? (null, 0) : (Math.Round(100m * den.Sum(c => c.NumeratorCount) / den.Count, 2), den.Count);
    }

    /// <summary>Collects the activity that costing prices, from each licensed module.</summary>
    public async Task<IReadOnlyList<CostEvent>> CostEventsAsync(DateOnly fromDay, DateOnly toDay, CancellationToken ct = default)
    {
        await using var scope = sp.CreateAsyncScope();
        var s = scope.ServiceProvider;
        var a = NzTime.StartOfDay(fromDay);
        var b = NzTime.StartOfDay(toDay.AddDays(1));
        var events = new List<CostEvent>();
        if (Has(Th.TheatreModule.Id))
        {
            var th = s.GetRequiredService<Th.TheatreDbContext>();
            var cases = await th.Bookings.AsNoTracking().Join(th.Sessions.AsNoTracking(), x => x.SessionId, y => y.Id, (x, y) => new { B = x, y.Date })
                .Where(x => x.Date >= fromDay && x.Date <= toDay && (x.B.Status == Th.BookingStatus.Recovery || x.B.Status == Th.BookingStatus.Discharged)).ToListAsync(ct);
            var revenue = new Dictionary<Guid, decimal>();
            if (Has(Bil.BillingModule.Id) && cases.Count > 0)
            {
                var ids = cases.Select(c => c.B.Id).ToList();
                var docs = await s.GetRequiredService<Bil.BillingDbContext>().Documents.AsNoTracking().Include(d => d.Lines)
                    .Where(d => d.Kind == Bil.DocumentKind.Invoice && d.Status != Bil.DocumentStatus.Void && d.BookingId != null && ids.Contains(d.BookingId.Value)).ToListAsync(ct);
                foreach (var d in docs)
                {
                    var net = d.Lines.Sum(l => Math.Round(l.Quantity * l.UnitPrice, 2));
                    revenue[d.BookingId!.Value] = revenue.GetValueOrDefault(d.BookingId!.Value) + net; // GST is not income
                }
            }
            foreach (var c in cases)
            {
                var minutes = c.B.TheatreIn is { } i && c.B.TheatreOut is { } o && o > i ? (decimal)(o - i).TotalMinutes : c.B.DurationMinutes;
                events.Add(new(c.B.PatientId, CostKind.Theatre, c.B.Id.ToString("N")[..8], c.Date, c.B.Procedure,
                    new Dictionary<CostDriver, decimal> { [CostDriver.TheatreMinute] = minutes, [CostDriver.TheatreCase] = 1 }, revenue.TryGetValue(c.B.Id, out var r) ? r : null));
            }
        }
        if (Has(Beds.BedsModule.Id))
        {
            var stays = await s.GetRequiredService<Beds.BedsDbContext>().Admissions.AsNoTracking()
                .Where(x => x.AdmittedAt != null && x.DischargedAt >= a && x.DischargedAt < b).ToListAsync(ct);
            foreach (var x in stays)
            {
                var days = Math.Max(1, x.DischargedAt!.Value.NzDate().DayNumber - x.AdmittedAt!.Value.NzDate().DayNumber);
                events.Add(new(x.PatientId, CostKind.Admission, x.Number, x.DischargedAt.Value.NzDate(), x.Specialty,
                    new Dictionary<CostDriver, decimal> { [CostDriver.BedDay] = days, [CostDriver.Admission] = 1 }, null));
            }
        }
        if (Has(Ed.EdModule.Id))
        {
            var visits = await s.GetRequiredService<Ed.EdDbContext>().Attendances.AsNoTracking().Where(x => x.DepartedAt >= a && x.DepartedAt < b).ToListAsync(ct);
            foreach (var x in visits)
            {
                var hours = Math.Round((decimal)(x.DepartedAt!.Value - x.ArrivedAt).TotalHours, 2);
                events.Add(new(x.PatientId, CostKind.Emergency, x.Number, x.DepartedAt.Value.NzDate(), x.TriageCategory is { } t ? $"ED triage {t}" : "ED (not triaged)",
                    new Dictionary<CostDriver, decimal> { [CostDriver.EdAttendance] = 1, [CostDriver.EdHour] = Math.Max(0, hours) }, null));
            }
        }
        return events;
    }

    public async Task<IReadOnlyList<RegistryCase>> RegistryCasesAsync(DateOnly fromDay, DateOnly toDay, CancellationToken ct = default)
    {
        if (!Has(Th.TheatreModule.Id)) return [];
        await using var scope = sp.CreateAsyncScope();
        var th = scope.ServiceProvider.GetRequiredService<Th.TheatreDbContext>();
        return (await th.Bookings.AsNoTracking().Join(th.Sessions.AsNoTracking(), x => x.SessionId, y => y.Id, (x, y) => new { B = x, y.Date })
                .Where(x => x.Date >= fromDay && x.Date <= toDay && (x.B.Status == Th.BookingStatus.Recovery || x.B.Status == Th.BookingStatus.Discharged)).ToListAsync(ct))
            .Select(x => new RegistryCase(x.B.Id, x.B.PatientId, x.B.Procedure, x.Date)).ToList();
    }

    public async Task<Dictionary<Guid, Patient>> PatientsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        await using var scope = sp.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();
        var found = new Dictionary<Guid, Patient>();
        foreach (var chunk in ids.Distinct().Chunk(1000))
            foreach (var p in await db.Patients.AsNoTracking().Where(p => chunk.Contains(p.Id)).ToListAsync(ct)) found[p.Id] = p;
        return found;
    }
}
