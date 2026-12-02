using System.Security.Claims;
using BrightHMS.Core.Data;
using BrightHMS.Identity;
using BrightHMS.Modules.Theatre;
using Microsoft.EntityFrameworkCore;

namespace BrightHMS.Web.Api;

/// <summary>
/// 0.40.0 (ADR 0057): what a person may see about patients on theatre lists, the calendar and the day board.
/// <list type="bullet">
/// <item>With <see cref="Permissions.TheatreDetails"/>: everything (name, NHI, MRN, date of birth, notes).</item>
/// <item>Without it: initials and the last three NHI characters, procedure, times and status. The list's own surgeon or anaesthetist
/// (the clinician linked to their account) still sees their own lists in full.</item>
/// <item>Phone, payment, deposit and office fields need <see cref="Permissions.TheatreBook"/>.</item>
/// </list>
/// Applied on the server, so nothing hidden ever reaches the phone.
/// </summary>
public sealed class ListPrivacy
{
    public bool Full { get; }
    public bool Office { get; }
    public IReadOnlySet<Guid> MyClinicians { get; }

    private ListPrivacy(bool full, bool office, IReadOnlySet<Guid> mine) { Full = full; Office = office; MyClinicians = mine; }

    public static async Task<ListPrivacy> ForAsync(ClaimsPrincipal u, PasDbContext core, CancellationToken ct = default)
    {
        var me = u.Identity?.Name ?? "";
        var mine = await core.Clinicians.AsNoTracking().Where(c => c.UserName == me).Select(c => c.Id).ToListAsync(ct);
        return new ListPrivacy(u.HasClaim(Permissions.ClaimType, Permissions.TheatreDetails), u.HasClaim(Permissions.ClaimType, Permissions.TheatreBook), mine.ToHashSet());
    }

    /// <summary>For tests: a fixed level.</summary>
    public static ListPrivacy Fixed(bool full, bool office, params Guid[] mine) => new(full, office, mine.ToHashSet());

    public bool FullFor(SessionView s) => Full || MyClinicians.Contains(s.SurgeonId) || (s.AnaesthetistId is { } a && MyClinicians.Contains(a));
    public bool FullForClinician(Guid clinicianId) => Full || MyClinicians.Contains(clinicianId);

    /// <summary>"Jane Mary EXAMPLE" or "EXAMPLE, Jane" → "J. E."</summary>
    public static string Initials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        string family, given;
        var comma = name.IndexOf(',', StringComparison.Ordinal);
        if (comma >= 0) { family = name[..comma]; given = name[(comma + 1)..]; }
        else
        {
            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            family = parts.Length > 0 ? parts[^1] : ""; given = parts.Length > 1 ? parts[0] : "";
        }
        static string First(string x) { var t = x.Trim().TrimStart('*'); return t.Length == 0 ? "" : char.ToUpperInvariant(t[0]) + "."; }
        var r = $"{First(given)} {First(family)}".Trim();
        return r.Length == 0 ? "?" : r;
    }

    /// <summary>"ZZZ0016" → "···016".</summary>
    public static string? MaskNhi(string? nhi) => string.IsNullOrEmpty(nhi) ? null : nhi.Length <= 3 ? "···" : "···" + nhi[^3..];

    public SessionView Apply(SessionView s)
    {
        var full = FullFor(s);
        return s with { Bookings = [.. s.Bookings.Select(b => Apply(b, full))] };
    }

    public BookingView Apply(BookingView b, bool full)
    {
        if (!full)
            b = b with { PatientName = Initials(b.PatientName), Nhi = MaskNhi(b.Nhi), Mrn = "", DateOfBirth = default, Notes = null, CancelReason = null };
        if (!Office)
            b = b with { Phone = null, Payment = "", DepositNote = null, BilledExternally = false };
        return b;
    }

    public AppointmentView Apply(AppointmentView a) => FullForClinician(a.ClinicianId)
        ? a
        : a with { PatientName = Initials(a.PatientName), Nhi = MaskNhi(a.Nhi), Mrn = "", Notes = null, CancelReason = null };
}
