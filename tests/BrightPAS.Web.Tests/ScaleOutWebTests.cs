using BrightPAS.Core.Cluster;
using BrightPAS.Core.Data;
using BrightPAS.Web.Api;
using BrightPAS.Web.Cluster;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace BrightPAS.Web.Tests;

/// <summary>0.49.0 (ADR 0066): several web servers on one database – background-jobs lease, shared sign-in state, server list.</summary>
public class ScaleOutWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    [SqlServerFact]
    public async Task Only_one_server_holds_the_background_lease_and_another_takes_over_when_it_lapses()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PasDbContext>();
        await db.ClusterLeases.Where(l => l.Name == ClusterState.LeaseName).ExecuteDeleteAsync();
        var now = DateTimeOffset.UtcNow;
        Assert.True(await ClusterWorker.TryLeadAsync(db, "server-a", now, default));
        Assert.False(await ClusterWorker.TryLeadAsync(db, "server-b", now.AddSeconds(30), default)); // A still holds it
        Assert.True(await ClusterWorker.TryLeadAsync(db, "server-a", now.AddSeconds(30), default)); // A renews
        Assert.False(await ClusterWorker.TryLeadAsync(db, "server-b", now.AddSeconds(100), default)); // renewed until +120 s
        Assert.True(await ClusterWorker.TryLeadAsync(db, "server-b", now.AddSeconds(125), default)); // A stopped: B takes over
        Assert.False(await ClusterWorker.TryLeadAsync(db, "server-a", now.AddSeconds(130), default));
        await ClusterWorker.ReleaseAsync(db, "server-b", default);
        Assert.True(await ClusterWorker.TryLeadAsync(db, "server-a", now.AddSeconds(131), default)); // handed over on shutdown
        await db.ClusterLeases.Where(l => l.Name == ClusterState.LeaseName).ExecuteDeleteAsync();
    }

    [SqlServerFact]
    public async Task Shared_sign_in_state_is_seen_by_every_server_and_used_once()
    {
        var cache = factory.Services.GetRequiredService<DbDistributedCache>();
        Assert.Same(cache, factory.Services.GetRequiredService<IDistributedCache>());
        var key = "test:" + Guid.NewGuid().ToString("N");
        await cache.SetAsync(key, [1, 2, 3], new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1) });
        Assert.Equal([1, 2, 3], await cache.GetAsync(key));
        Assert.Equal([1, 2, 3], await cache.TakeAsync(key));
        Assert.Null(await cache.TakeAsync(key)); // second server finishing the same hand-off gets nothing
        await cache.SetAsync(key + "x", [9], new DistributedCacheEntryOptions { AbsoluteExpiration = DateTimeOffset.UtcNow.AddSeconds(-1) });
        Assert.Null(await cache.GetAsync(key + "x")); // expired
        await cache.RemoveAsync(key + "x");
    }

    private sealed class Probe : BackgroundService
    {
        public static int Starts;
        protected override Task ExecuteAsync(CancellationToken stoppingToken) { Interlocked.Increment(ref Starts); return Task.CompletedTask; }
    }

    [Fact]
    public async Task On_a_single_server_background_jobs_run_as_before()
    {
        Assert.False(ClusterState.Farm); // default
        Assert.True(ClusterState.IsLeader);
        var before = Probe.Starts;
        using var gate = new LeaderGated(_ => new Probe(), factory.Services, "probe", NullLogger<LeaderGated>.Instance);
        await gate.StartAsync(default);
        for (var i = 0; i < 50 && Probe.Starts == before; i++) await Task.Delay(100);
        await gate.StopAsync(default);
        Assert.Equal(before + 1, Probe.Starts);
    }

    [SqlServerFact]
    public async Task Servers_show_on_system_health()
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PasDbContext>();
            await db.ServerNodes.Where(n => n.Name == "PAS-WEB-TEST").ExecuteDeleteAsync();
            db.ServerNodes.Add(new ServerNode { Name = "PAS-WEB-TEST", Role = "web", Version = "0.49.0", StartedAt = DateTimeOffset.UtcNow.AddHours(-1), LastSeenAt = DateTimeOffset.UtcNow.AddMinutes(-5) });
            await db.SaveChangesAsync();
            var items = await scope.ServiceProvider.GetRequiredService<BrightPAS.Web.Security.SystemHealthService>().CheckAsync();
            var node = Assert.Single(items, i => i.Name == "PAS-WEB-TEST");
            Assert.Equal("Servers", node.Area);
            Assert.Equal("warn", node.Level); // not seen for 5 minutes
            Assert.Contains("Screens only", node.Detail, StringComparison.Ordinal);
            await db.ServerNodes.Where(n => n.Name == "PAS-WEB-TEST").ExecuteDeleteAsync();
        }
    }

    [SqlServerFact]
    public async Task A_bad_hospital_number_prefix_is_refused_and_nothing_is_saved()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var svc = scope.ServiceProvider.GetRequiredService<RegionalService>();
        var current = await svc.LoadAsync();
        Assert.Equal("TDS", current.MrnPrefix);
        var errors = await svc.SaveAsync(current with { MrnPrefix = "12-AB" }, "admin");
        Assert.Contains(errors, e => e.Contains("prefix", StringComparison.Ordinal));
        Assert.Equal("TDS", (await svc.LoadAsync()).MrnPrefix);
        Assert.Equal("TDS", BrightPAS.Core.Patients.PatientNumbers.Prefix);
    }
}
