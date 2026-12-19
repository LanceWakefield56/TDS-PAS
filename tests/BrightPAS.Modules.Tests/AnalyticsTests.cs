using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Analytics;

namespace BrightPAS.Modules.Tests;

/// <summary>0.63.0 Analytics: figures taken per day and replaced on a re-run, limits on the period, tiles with totals, averages, the period
/// before and green/amber/red marks, targets checked against the measure's direction, personal and shared dashboards, export and the
/// nightly run. Clock: Mon 9 Nov 2026 09:00 NZ.</summary>
public sealed class AnalyticsTests
{
    private sealed class FakeSource : IMeasureSource
    {
        public decimal Bump { get; set; }
        public IReadOnlyList<MeasureInfo> Measures { get; } =
        [
            new("demo.count", "Cases, done", "Demo", "count", true, "Day number."),
            new("demo.pct", "Share in time", "Demo", "percent", true, "Day of month as a percent."),
            new("demo.none", "Nothing yet", "Demo", "minutes", false, "Always empty."),
        ];
        public Task<decimal?> ValueAsync(string key, DateOnly day, CancellationToken ct) => Task.FromResult<decimal?>(key switch
        {
            "demo.count" => day.Day + Bump,
            "demo.pct" => day.Day * 3,
            _ => null,
        });
    }

    private static AnalyticsService Service(IServiceProvider sp, FakeSource src) =>
        new(sp.GetRequiredService<AnalyticsDbContext>(), [src], sp.GetRequiredService<AuditWriter>(), sp.GetRequiredService<TimeProvider>());

    [Fact]
    public void Rag_follows_the_direction_of_the_measure()
    {
        Assert.Equal("green", AnalyticsService.Rag(96, 95, 90, true));
        Assert.Equal("amber", AnalyticsService.Rag(92, 95, 90, true));
        Assert.Equal("red", AnalyticsService.Rag(80, 95, 90, true));
        Assert.Equal("red", AnalyticsService.Rag(92, 95, null, true));
        Assert.Equal("green", AnalyticsService.Rag(4, 5, 8, false));
        Assert.Equal("amber", AnalyticsService.Rag(7, 5, 8, false));
        Assert.Equal("red", AnalyticsService.Rag(9, 5, 8, false));
        Assert.Null(AnalyticsService.Rag(null, 5, 8, false));
        Assert.Null(AnalyticsService.Rag(4, null, null, false));
    }

    [Fact]
    public async Task Figures_targets_dashboards_and_export()
    {
        await using var h = new ModulesHost();
        await using var scope = h.Scope();
        var sp = scope.ServiceProvider;
        var src = new FakeSource();
        var svc = Service(sp, src);
        var db = sp.GetRequiredService<AnalyticsDbContext>();

        // Period limits: not backwards, not in the future, at most a quarter.
        Assert.Single((await svc.TakeAsync(new(2026, 11, 5), new(2026, 11, 4), "admin")).Problems);
        Assert.Single((await svc.TakeAsync(new(2026, 11, 5), new(2026, 11, 10), "admin")).Problems);
        Assert.Single((await svc.TakeAsync(new(2026, 6, 1), new(2026, 11, 8), "admin")).Problems);

        // 1–8 Nov: two measures have values, the third has none (nothing stored).
        var r = await svc.TakeAsync(new(2026, 11, 1), new(2026, 11, 8), "admin");
        Assert.Equal((8, 16), (r.Days, r.Values));
        Assert.Empty(r.Problems);
        Assert.Equal(16, await db.Snapshots.CountAsync());
        Assert.NotNull((await svc.SettingsAsync()).LastRunAt);

        // A re-run replaces values rather than adding rows.
        src.Bump = 100;
        await svc.TakeAsync(new(2026, 11, 8), new(2026, 11, 8), "admin");
        Assert.Equal(16, await db.Snapshots.CountAsync());
        Assert.Equal(108, (await db.Snapshots.SingleAsync(s => s.MeasureKey == "demo.count" && s.Day == new DateOnly(2026, 11, 8))).Value);

        // Targets: direction checked, percent 0–100, unknown measure refused, empty goal removes.
        Assert.Single(await svc.SaveTargetAsync(new("nope", 1, null), "admin"));
        Assert.Single(await svc.SaveTargetAsync(new("demo.pct", 95, 96), "admin"));
        Assert.Single(await svc.SaveTargetAsync(new("demo.pct", 120, null), "admin"));
        Assert.Empty(await svc.SaveTargetAsync(new("demo.pct", 15, 10), "admin"));
        Assert.Empty(await svc.SaveTargetAsync(new("demo.count", 5, null), "admin"));
        Assert.Empty(await svc.SaveTargetAsync(new("demo.count", null, null), "admin"));
        Assert.Single(await svc.TargetsAsync());

        // Board for 5–8 Nov; the 4 days before are the comparison period.
        var b = await svc.BoardAsync([], new(2026, 11, 5), new(2026, 11, 8));
        Assert.Equal(4, b.DaysWithFigures);
        var count = b.Tiles.Single(t => t.Key == "demo.count");
        Assert.Equal(5 + 6 + 7 + 108, count.Total);
        Assert.Equal(108, count.Latest);
        Assert.Equal(new DateOnly(2026, 11, 8), count.LatestDay);
        Assert.Equal(2.5m, count.PreviousAverage);
        Assert.Null(count.Rag);
        var pct = b.Tiles.Single(t => t.Key == "demo.pct");
        Assert.Null(pct.Total);
        Assert.Equal(19.5m, pct.Average);
        Assert.Equal("green", pct.Rag);
        Assert.Equal(4, pct.Points.Count);
        var none = b.Tiles.Single(t => t.Key == "demo.none");
        Assert.Empty(none.Points);
        Assert.Null(none.Average);
        Assert.Single((await svc.BoardAsync(["demo.pct", "unknown"], new(2026, 11, 5), new(2026, 11, 8))).Tiles);

        // Dashboards: own ones private, only managers share, others can't change them.
        Assert.Equal(2, (await svc.SaveDashboardAsync(new(null, " ", [], false), "nina", false)).Errors.Count);
        Assert.Single((await svc.SaveDashboardAsync(new(null, "Mine", ["demo.count", "bogus"], false), "nina", false)).Errors);
        Assert.Single((await svc.SaveDashboardAsync(new(null, "Shared", ["demo.count"], true), "nina", false)).Errors);
        var (mine, e1) = await svc.SaveDashboardAsync(new(null, "Mine", ["demo.count"], false), "nina", false);
        Assert.Empty(e1);
        var (shared, e2) = await svc.SaveDashboardAsync(new(null, "Overview", ["demo.pct", "demo.count", "demo.pct"], true), "admin", true);
        Assert.Empty(e2);
        var forNina = await svc.DashboardsAsync("nina", false);
        Assert.Equal(["Overview", "Mine"], forNina.Select(d => d.Name).ToArray());
        Assert.Equal(["demo.pct", "demo.count"], forNina[0].Measures.ToArray());
        Assert.False(forNina[0].CanEdit);
        Assert.Single(await svc.DashboardsAsync("sam", false));
        Assert.Single((await svc.SaveDashboardAsync(new(shared, "Changed", ["demo.pct"], false), "nina", false)).Errors);
        Assert.Single(await svc.DeleteDashboardAsync(shared!.Value, "nina", false));
        Assert.Empty(await svc.DeleteDashboardAsync(mine!.Value, "nina", false));
        Assert.Empty(await svc.DeleteDashboardAsync(shared.Value, "admin", true));

        // Export: one row per measure per day, names with commas quoted.
        var csv = await svc.ExportCsvAsync(["demo.count"], new(2026, 11, 7), new(2026, 11, 8));
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(AnalyticsService.ExportHeader, lines[0]);
        Assert.StartsWith("2026-11-08,demo.count,\"Cases, done\",count,108", lines[2], StringComparison.Ordinal);
        Assert.Equal(3, lines.Length);

        // Settings checked.
        Assert.Equal(2, (await svc.SaveSettingsAsync(new(24, 10), "admin")).Count);
        Assert.Empty(await svc.SaveSettingsAsync(new(3, 400), "admin"));

        // Nightly: after 03:00 (clock 09:00) it fills the missing days of the last week up to yesterday, then has nothing to do.
        db.Snapshots.RemoveRange(db.Snapshots.Where(s => s.Day == new DateOnly(2026, 11, 3)));
        await db.SaveChangesAsync();
        var n = await svc.NightlyAsync();
        Assert.NotNull(n);
        Assert.Equal(6, n.Days); // 3–8 Nov
        Assert.Null(await svc.NightlyAsync());
    }
}
