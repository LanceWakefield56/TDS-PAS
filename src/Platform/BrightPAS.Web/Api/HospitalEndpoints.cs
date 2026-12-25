using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using BrightPAS.Core.Organisation;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using BrightPAS.Modules.Ed;
using BrightPAS.Modules.Theatre;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Request body for POST /api/admin/hospitals/.</summary>
public sealed record HospitalEdit(Guid? Id, string Name, string? Code, string? TimeZone, string? Currency, string? HpiFacilityId,
    string? AddressLine1, string? City, string? Postcode, string? Phone, bool IsActive = true);

/// <summary>Request body for PUT /api/admin/hospitals/staff.</summary>
public sealed record StaffHospitals(string UserName, Guid[] SiteIds, Guid? HomeSiteId);

/// <summary>How much one hospital uses BrightPAS, for licence reports.</summary>
public sealed record HospitalUsage(Guid SiteId, string Name, string? Code, int StaffAssigned, int StaffActive, int TheatreLists, int Bookings,
    int EdVisits, int Theatres);

/// <summary>
/// 0.68.0 (ADR 0085): hospitals (sites) with their own time zone and currency, which staff work where, separation of lists by hospital
/// (off by default) and usage per hospital for licence reporting.
/// </summary>
public sealed partial class HospitalService(PasDbContext core, SettingsService settings, AuditWriter audit, PasIdentityDbContext identity,
    TheatreDbContext theatre, EdDbContext ed, LicenceCache licence, TimeProvider clock)
{
    public const string SeparateKey = "hospitals.separate";

    [GeneratedRegex("^[A-Z0-9]{1,12}$")]
    private static partial Regex CodePattern();

    public async Task<bool> SeparatedAsync(CancellationToken ct = default) => await settings.GetAsync(SeparateKey, ct) == "on";

    public async Task SetSeparatedAsync(bool on, string user, CancellationToken ct = default) =>
        await settings.SetAsync(SeparateKey, on ? "on" : "off", user, ct);

    public async Task<IReadOnlyList<object>> ListAsync(CancellationToken ct = default)
    {
        var sites = await core.Sites.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct);
        var staff = await core.StaffSites.AsNoTracking().GroupBy(x => x.SiteId).Select(g => new { g.Key, n = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.n, ct);
        var now = clock.GetUtcNow();
        return [.. sites.Select(s => (object)new
        {
            s.Id, s.Name, s.Code, s.TimeZone, s.Currency, s.HpiFacilityId, s.AddressLine1, s.City, s.Postcode, s.Phone, s.IsActive,
            zoneInUse = SiteClock.ZoneId(s.Id),
            currencyInUse = SiteClock.Currency(s.Id),
            localTime = SiteClock.ToSite(now, s.Id).ToString("ddd d MMM HH:mm", System.Globalization.CultureInfo.InvariantCulture),
            offset = SiteClock.Offset(now, s.Id),
            staff = staff.GetValueOrDefault(s.Id),
        })];
    }

    /// <summary>Adds or changes a hospital (site).</summary>
    public async Task<(Guid? Id, IReadOnlyList<string> Errors)> SaveAsync(HospitalEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var name = e.Name?.Trim() ?? "";
        var code = string.IsNullOrWhiteSpace(e.Code) ? null : e.Code.Trim().ToUpperInvariant();
        var zone = string.IsNullOrWhiteSpace(e.TimeZone) ? null : e.TimeZone.Trim();
        var currency = string.IsNullOrWhiteSpace(e.Currency) ? null : e.Currency.Trim().ToUpperInvariant();
        if (name.Length is 0 or > 200) errors.Add("Give the hospital a name (up to 200 characters).");
        if (code is not null && !CodePattern().IsMatch(code)) errors.Add("The short code is 1–12 capital letters or digits, e.g. NSN.");
        if (zone is not null && NzTime.Find(zone) is null) errors.Add("This server does not know that time zone. Use a name such as Pacific/Auckland or Australia/Sydney.");
        if (currency is not null && !Regional.Currencies.ContainsKey(currency)) errors.Add("Choose a currency from the list.");
        if (code is not null && await core.Sites.AnyAsync(s => s.Code == code && s.Id != (e.Id ?? Guid.Empty), ct)) errors.Add("Another hospital already uses that code.");
        Site? site = null;
        if (e.Id is { } id && (site = await core.Sites.SingleOrDefaultAsync(s => s.Id == id, ct)) is null) errors.Add("Hospital not found.");
        if (site is not null && !e.IsActive && site.IsActive && await core.Sites.CountAsync(s => s.IsActive, ct) <= 1) errors.Add("At least one hospital must stay open.");
        if (errors.Count > 0) return (null, errors);
        if (site is null)
        {
            var org = await core.Organisations.FirstAsync(ct);
            site = new Site { OrganisationId = org.Id, Name = name };
            core.Sites.Add(site);
        }
        site.Name = name; site.Code = code; site.TimeZone = zone; site.Currency = currency;
        site.HpiFacilityId = Clean(e.HpiFacilityId, 20); site.AddressLine1 = Clean(e.AddressLine1, 150); site.City = Clean(e.City, 100);
        site.Postcode = Clean(e.Postcode, 10); site.Phone = Clean(e.Phone, 30); site.IsActive = e.IsActive;
        await core.SaveChangesAsync(ct);
        SiteClock.Set(site.Id, site.TimeZone, site.Currency);
        await audit.WriteAsync(user, "HospitalSaved", "Site", site.Id.ToString(), reason: $"{name} zone={zone ?? "(organisation)"} currency={currency ?? "(organisation)"}", ct: ct);
        return (site.Id, []);
    }

    private static string? Clean(string? v, int max) => string.IsNullOrWhiteSpace(v) ? null : v.Trim() is var t && t.Length > max ? t[..max] : v.Trim();

    /// <summary>Every active user with the hospitals they work at (none = every hospital).</summary>
    public async Task<IReadOnlyList<object>> StaffAsync(CancellationToken ct = default)
    {
        var users = await identity.Users.AsNoTracking().Where(u => u.IsActive).OrderBy(u => u.DisplayName)
            .Select(u => new { u.UserName, u.DisplayName, u.LastSignInAt }).ToListAsync(ct);
        var rows = await core.StaffSites.AsNoTracking().ToListAsync(ct);
        return [.. users.Select(u => (object)new
        {
            userName = u.UserName,
            displayName = u.DisplayName,
            u.LastSignInAt,
            siteIds = rows.Where(r => r.UserName == u.UserName).Select(r => r.SiteId).ToArray(),
            homeSiteId = rows.FirstOrDefault(r => r.UserName == u.UserName && r.IsHome)?.SiteId,
        })];
    }

    public async Task<IReadOnlyList<string>> SetStaffAsync(StaffHospitals s, string user, CancellationToken ct = default)
    {
        var ids = s.SiteIds.Distinct().ToList();
        if (string.IsNullOrWhiteSpace(s.UserName) || !await identity.Users.AnyAsync(u => u.UserName == s.UserName, ct)) return ["User not found."];
        if (ids.Count > 0 && await core.Sites.CountAsync(x => ids.Contains(x.Id), ct) != ids.Count) return ["Hospital not found."];
        if (s.HomeSiteId is { } home && !ids.Contains(home)) return ["The home hospital must be one of the hospitals they work at."];
        var old = await core.StaffSites.Where(x => x.UserName == s.UserName).ToListAsync(ct);
        core.StaffSites.RemoveRange(old);
        var homeId = s.HomeSiteId ?? (ids.Count > 0 ? ids[0] : (Guid?)null);
        core.StaffSites.AddRange(ids.Select(id => new StaffSite { UserName = s.UserName, SiteId = id, IsHome = id == homeId }));
        await core.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "StaffHospitalsSet", "User", s.UserName, reason: ids.Count == 0 ? "every hospital" : $"{ids.Count} hospital(s)", ct: ct);
        return [];
    }

    /// <summary>The user's home hospital, if one is set.</summary>
    public async Task<Guid?> HomeSiteAsync(string userName, CancellationToken ct = default) =>
        (await core.StaffSites.AsNoTracking().FirstOrDefaultAsync(x => x.UserName == userName && x.IsHome, ct))?.SiteId;

    /// <summary>
    /// The hospitals whose lists this user may see, or null for every hospital: when separation is off, when they may see every hospital,
    /// or when no hospital is set for them (so switching separation on never locks anyone out).
    /// </summary>
    public async Task<IReadOnlyCollection<Guid>?> AllowedSitesAsync(ClaimsPrincipal u, CancellationToken ct = default)
    {
        if (u.HasClaim(Permissions.ClaimType, Permissions.HospitalsAllSites) || !await SeparatedAsync(ct)) return null;
        var name = u.Identity?.Name ?? "";
        var ids = await core.StaffSites.AsNoTracking().Where(x => x.UserName == name).Select(x => x.SiteId).ToListAsync(ct);
        return ids.Count == 0 ? null : ids;
    }

    /// <summary>The theatres and rooms (locations) this user may see, or null for all.</summary>
    public async Task<IReadOnlySet<Guid>?> AllowedLocationsAsync(ClaimsPrincipal u, CancellationToken ct = default)
    {
        if (await AllowedSitesAsync(u, ct) is not { } sites) return null;
        var ids = await (from l in core.Locations.AsNoTracking()
                         join f in core.Facilities.AsNoTracking() on l.FacilityId equals f.Id
                         where sites.Contains(f.SiteId)
                         select l.Id).ToListAsync(ct);
        return ids.ToHashSet();
    }

    /// <summary>Use per hospital over a period, with the organisation's licence use.</summary>
    public async Task<object> UsageAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var sites = await core.Sites.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct);
        var staff = await core.StaffSites.AsNoTracking().ToListAsync(ct);
        var since = clock.GetUtcNow().AddDays(-30);
        var users = await identity.Users.AsNoTracking().Where(u => u.IsActive).Select(u => new { u.UserName, u.LastSignInAt }).ToListAsync(ct);
        var activeNames = users.Where(u => u.LastSignInAt >= since).Select(u => u.UserName!).ToHashSet(StringComparer.Ordinal);
        var locSite = await (from l in core.Locations.AsNoTracking()
                             join f in core.Facilities.AsNoTracking() on l.FacilityId equals f.Id
                             select new { l.Id, f.SiteId, l.Type }).ToListAsync(ct);
        var siteOfLoc = locSite.ToDictionary(x => x.Id, x => x.SiteId);
        var lists = await theatre.Sessions.AsNoTracking().Where(s => s.Date >= from && s.Date <= to && !s.IsCancelled)
            .Select(s => new { s.LocationId, n = s.Bookings.Count(b => b.Status != BookingStatus.Cancelled) }).ToListAsync(ct);
        var start = NzTime.StartOfDay(from);
        var end = NzTime.StartOfDay(to.AddDays(1));
        var edVisits = await ed.Attendances.AsNoTracking().Where(a => a.ArrivedAt >= start && a.ArrivedAt < end)
            .GroupBy(a => a.SiteId).Select(g => new { g.Key, n = g.Count() }).ToListAsync(ct);
        var first = sites.Where(s => s.IsActive).Select(s => s.Id).FirstOrDefault();
        var rows = sites.Select(s =>
        {
            var assigned = staff.Where(x => x.SiteId == s.Id).Select(x => x.UserName).ToHashSet(StringComparer.Ordinal);
            var mine = lists.Where(l => siteOfLoc.GetValueOrDefault(l.LocationId) == s.Id).ToList();
            // ED visits with no hospital count at the first open hospital (single-hospital installs never set one).
            var ed = edVisits.Where(v => v.Key == s.Id || (v.Key == null && s.Id == first)).Sum(v => v.n);
            return new HospitalUsage(s.Id, s.Name, s.Code, assigned.Count, assigned.Count(activeNames.Contains), mine.Count, mine.Sum(l => l.n), ed,
                locSite.Count(l => l.SiteId == s.Id && l.Type is LocationType.Theatre or LocationType.ProcedureRoom));
        }).ToList();
        var everywhere = users.Count(u => !staff.Any(x => x.UserName == u.UserName));
        var lic = licence.Status.Licence;
        return new
        {
            from,
            to,
            hospitals = rows,
            staffEverywhere = everywhere,
            licence = new
            {
                customer = lic?.Customer,
                site = lic?.Site,
                maxUsers = lic?.MaxUsers,
                activeUsers = users.Count,
                signedInLast30Days = activeNames.Count,
                modules = lic?.Modules ?? [],
                expiresOn = lic?.ExpiresOn,
            },
        };
    }
}

/// <summary>The hospitals (sites) of the organisation and which one the user works in.</summary>
public static class HospitalEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;

    /// <summary>Request body for PUT /api/admin/hospitals/separate.</summary>
    public sealed record SeparateRequest(bool Separate);

    public static void MapHospitalEndpoints(this IEndpointRouteBuilder app)
    {
        // Any signed-in user: the hospitals (no patient information) and their own home hospital, for list filters and clocks.
        app.MapGet("/api/hospitals", async (ClaimsPrincipal u, HospitalService svc, PasDbContext core, TimeProvider clock) =>
        {
            var now = clock.GetUtcNow();
            var sites = await core.Sites.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Name).Select(s => new { s.Id, s.Name, s.Code }).ToListAsync();
            var allowed = await svc.AllowedSitesAsync(u);
            return Results.Ok(new
            {
                separated = await svc.SeparatedAsync(),
                home = await svc.HomeSiteAsync(Me(u)),
                hospitals = sites.Where(s => allowed is null || allowed.Contains(s.Id)).Select(s => new
                {
                    s.Id,
                    s.Name,
                    s.Code,
                    zone = SiteClock.ZoneId(s.Id),
                    currency = SiteClock.Currency(s.Id),
                    localTime = SiteClock.ToSite(now, s.Id),
                }),
            });
        }).RequireAuthorization();

        var g = app.MapGroup("/api/admin/hospitals").RequireAuthorization(Permissions.OrganisationManage);
        g.MapGet("/", async (HospitalService svc) => Results.Ok(new
        {
            hospitals = await svc.ListAsync(),
            separated = await svc.SeparatedAsync(),
            currencies = Regional.Currencies.Keys.Order(StringComparer.Ordinal),
            zones = Regional.Countries.Select(c => c.TimeZone).Append("Australia/Perth").Append("Australia/Brisbane").Append("Australia/Adelaide")
                .Append("America/Chicago").Append("America/Denver").Append("America/Los_Angeles").Append("Pacific/Chatham").Distinct().Order(StringComparer.Ordinal),
        }));
        g.MapPost("/", async (HospitalEdit e, ClaimsPrincipal u, HospitalService svc) =>
        {
            var (id, errors) = await svc.SaveAsync(e, Me(u));
            return id is null ? Results.BadRequest(new { errors }) : Results.Ok(new { id });
        });
        g.MapPut("/separate", async (SeparateRequest r, ClaimsPrincipal u, HospitalService svc) =>
        {
            await svc.SetSeparatedAsync(r.Separate, Me(u));
            return Results.Ok();
        });
        g.MapGet("/staff", async (HospitalService svc) => Results.Ok(await svc.StaffAsync()));
        g.MapPut("/staff", async (StaffHospitals s, ClaimsPrincipal u, HospitalService svc) =>
            await svc.SetStaffAsync(s, Me(u)) is { Count: > 0 } errors ? Results.BadRequest(new { errors }) : Results.Ok());
        g.MapGet("/usage", async (DateOnly? from, DateOnly? to, HospitalService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            var start = from ?? end.AddDays(-29);
            return start > end || end.DayNumber - start.DayNumber > 400
                ? Results.BadRequest(new { errors = new[] { "Choose a period of up to 400 days." } })
                : Results.Ok(await svc.UsageAsync(start, end));
        });
    }
}
