using BrightPAS.Core;
using BrightPAS.Licensing;
using BrightPAS.Modules.Apps;
using BrightPAS.Modules.Outpatients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Patient kiosk check-in (0.73.0, ADR 0090): finds the patient by family name and date of birth, marks today's outpatient appointments
/// as arrived (when outpatients is licensed) and says where to go. The kiosk only ever shows the patient's first name, times and directions.
/// </summary>
public sealed class KioskArrivals(LicenceCache licence, IServiceProvider sp, TimeProvider clock)
{
    /// <summary>Returned by KioskArrivals.CheckInAsync.</summary>
    public sealed record Result(bool Found, string Message, string? Name, IReadOnlyList<string> Appointments, string? Place, string? Directions);

    private const string NotFound = "Sorry, we couldn't find your booking. Please see the reception desk.";

    public async Task<Result> CheckInAsync(string familyName, DateOnly dateOfBirth, string kiosk, CancellationToken ct = default)
    {
        var kioskSvc = sp.GetRequiredService<KioskService>();
        var p = await kioskSvc.FindAsync(familyName, dateOfBirth, ct);
        if (p is null) return new(false, NotFound, null, [], null, null);
        var name = string.IsNullOrWhiteSpace(p.PreferredName) ? p.GivenNames.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0] : p.PreferredName;
        var items = new List<string>();
        string? clinicName = null;
        if (licence.Status.AccessTo(OutpatientsModule.Id) == ModuleAccess.Full)
        {
            var opd = sp.GetRequiredService<OutpatientService>();
            var today = NzTime.Today(clock);
            var clinics = (await opd.ClinicsAsync(ct)).ToDictionary(c => c.Id, c => c.Name);
            foreach (var a in (await opd.ForPatientAsync(p.Id, ct)).Where(a => a.StartsAt.NzDate() == today && a.Status == AppointmentStatus.Booked).OrderBy(a => a.StartsAt))
            {
                if (await opd.ArriveAsync(a.Id, kiosk, ct) is not null) continue;
                var clinic = clinics.GetValueOrDefault(a.ClinicId, "Clinic");
                clinicName ??= clinic;
                items.Add($"{clinic} {a.StartsAt.ToNz():HH:mm}");
            }
        }
        var detail = items.Count > 0 ? string.Join("; ", items) : "No appointment to check in today";
        var (_, place) = await kioskSvc.RecordAsync(p.Id, kiosk, detail, items.Count > 0, clinicName, ct);
        var message = items.Count > 0 ? $"Thank you, {name}. You're checked in." : $"Thank you, {name}. We couldn't find an appointment for today. Please see the reception desk.";
        return new(true, message, name, items, place?.Name, place?.Directions);
    }
}
