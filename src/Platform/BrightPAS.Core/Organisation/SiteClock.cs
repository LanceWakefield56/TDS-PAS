using System.Collections.Concurrent;
using System.Globalization;

namespace BrightPAS.Core.Organisation;

/// <summary>
/// 0.68.0 (ADR 0085): each hospital's own time zone and currency. A hospital with none set uses the organisation's (Regional settings),
/// so a single-hospital New Zealand install behaves exactly as before. Loaded at start-up and whenever a hospital is saved.
/// </summary>
public static class SiteClock
{
    /// <summary>Returned by SiteClock.Of.</summary>
    private sealed record Entry(string? ZoneId, TimeZoneInfo? Zone, string? Currency);
    private static readonly ConcurrentDictionary<Guid, Entry> Sites = new();

    public static void Set(Guid siteId, string? zoneId, string? currency)
    {
        var zone = string.IsNullOrWhiteSpace(zoneId) ? null : NzTime.Find(zoneId);
        Sites[siteId] = new Entry(zone is null ? null : zoneId, zone, string.IsNullOrWhiteSpace(currency) ? null : currency);
    }

    public static void Load(IEnumerable<Site> sites)
    {
        foreach (var s in sites) Set(s.Id, s.TimeZone, s.Currency);
    }

    private static Entry? Of(Guid? siteId) => siteId is { } id && Sites.TryGetValue(id, out var e) ? e : null;

    /// <summary>The hospital's time zone, or the organisation's.</summary>
    public static TimeZoneInfo Zone(Guid? siteId) => Of(siteId)?.Zone ?? NzTime.Zone;

    public static string ZoneId(Guid? siteId) => Of(siteId)?.ZoneId ?? Regional.TimeZoneId;

    /// <summary>The hospital's currency code, or the organisation's.</summary>
    public static string Currency(Guid? siteId) => Of(siteId)?.Currency ?? Regional.Currency;

    /// <summary>An instant shown as the hospital's wall-clock time.</summary>
    public static DateTimeOffset ToSite(DateTimeOffset t, Guid? siteId) => TimeZoneInfo.ConvertTime(t, Zone(siteId));

    /// <summary>The hospital's calendar day an instant falls on.</summary>
    public static DateOnly SiteDate(DateTimeOffset t, Guid? siteId) => DateOnly.FromDateTime(ToSite(t, siteId).DateTime);

    public static DateOnly Today(TimeProvider clock, Guid? siteId) => SiteDate(clock.GetUtcNow(), siteId);

    /// <summary>A wall-clock time at the hospital as an instant (missing and repeated hours as in <see cref="NzTime"/>).</summary>
    public static DateTimeOffset FromLocal(Guid? siteId, DateOnly date, TimeOnly time, bool laterIfRepeated = false) =>
        NzTime.FromLocalIn(Zone(siteId), date.ToDateTime(time), laterIfRepeated);

    /// <summary>An amount in the hospital's currency, e.g. $1,234.50 or A$1,234.50.</summary>
    public static string Money(Guid? siteId, decimal amount)
    {
        var cur = Currency(siteId);
        var culture = cur == Regional.Currency ? Regional.Culture : Regional.Build(Regional.CountryCode, cur);
        return amount.ToString("C", culture);
    }

    /// <summary>The hospital's UTC offset now, e.g. +13:00.</summary>
    public static string Offset(DateTimeOffset now, Guid? siteId)
    {
        var o = Zone(siteId).GetUtcOffset(now);
        return (o < TimeSpan.Zero ? "-" : "+") + o.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
    }
}
