using BrightPAS.Core.Cluster;
using BrightPAS.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace BrightPAS.Web.Cluster;

/// <summary>
/// 0.49.0 (ADR 0066): shared short-lived state kept in the database (core.SharedCache), so a sign-in started on one web server can finish
/// on another. Used for single sign-on and Microsoft 365 hand-offs (state, nonce, PKCE verifier – minutes only).
/// </summary>
public sealed class DbDistributedCache(IServiceScopeFactory scopes, TimeProvider clock) : IDistributedCache
{
    private static int _writes;

    public byte[]? Get(string key) => GetAsync(key).GetAwaiter().GetResult();
    public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PasDbContext>();
        var now = clock.GetUtcNow();
        var e = await db.SharedCache.AsNoTracking().SingleOrDefaultAsync(x => x.Key == key, token);
        return e is null || e.ExpiresAt < now ? null : e.Value;
    }

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => SetAsync(key, value, options).GetAwaiter().GetResult();
    public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        var now = clock.GetUtcNow();
        var expires = options.AbsoluteExpiration ?? now + (options.AbsoluteExpirationRelativeToNow ?? options.SlidingExpiration ?? TimeSpan.FromMinutes(10));
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PasDbContext>();
        var e = await db.SharedCache.SingleOrDefaultAsync(x => x.Key == key, token);
        if (e is null) db.SharedCache.Add(new SharedCacheEntry { Key = key, Value = value, ExpiresAt = expires });
        else { e.Value = value; e.ExpiresAt = expires; }
        await db.SaveChangesAsync(token);
        if (Interlocked.Increment(ref _writes) % 50 == 0) await db.SharedCache.Where(x => x.ExpiresAt < now).ExecuteDeleteAsync(token); // tidy now and then
    }

    public void Refresh(string key) { }
    public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;

    public void Remove(string key) => RemoveAsync(key).GetAwaiter().GetResult();
    public async Task RemoveAsync(string key, CancellationToken token = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PasDbContext>().SharedCache.Where(x => x.Key == key).ExecuteDeleteAsync(token);
    }

    /// <summary>Reads and removes in one step: true only for the first caller, so a hand-off can be used once even across servers.</summary>
    public async Task<byte[]?> TakeAsync(string key, CancellationToken token = default)
    {
        var value = await GetAsync(key, token);
        if (value is null) return null;
        await using var scope = scopes.CreateAsyncScope();
        var gone = await scope.ServiceProvider.GetRequiredService<PasDbContext>().SharedCache.Where(x => x.Key == key).ExecuteDeleteAsync(token);
        return gone == 1 ? value : null;
    }
}

/// <summary>
/// 0.49.0: every 30 seconds records this server on core.ServerNodes and, in a farm, takes or renews the background-jobs lease
/// (90 seconds). If the server holding it stops, another takes over when the lease runs out.
/// </summary>
public sealed class ClusterWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<ClusterWorker> log) : BackgroundService
{
    private static readonly string Version = typeof(ClusterWorker).Assembly.GetName().Version?.ToString(3) ?? "";
    private DateTimeOffset _renewedAt = DateTimeOffset.MinValue;

    public static async Task<bool> TryLeadAsync(PasDbContext db, string me, DateTimeOffset now, CancellationToken ct)
    {
        var until = now + ClusterState.LeaseLength;
        var n = await db.ClusterLeases.Where(l => l.Name == ClusterState.LeaseName && (l.Holder == me || l.ExpiresAt < now))
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.Holder, me).SetProperty(l => l.ExpiresAt, until), ct);
        if (n > 0) return true;
        if (await db.ClusterLeases.AnyAsync(l => l.Name == ClusterState.LeaseName, ct)) return false;
        try
        {
            var lease = new ClusterLease { Name = ClusterState.LeaseName, Holder = me, ExpiresAt = until };
            db.ClusterLeases.Add(lease);
            await db.SaveChangesAsync(ct);
            db.Entry(lease).State = EntityState.Detached; // later changes go straight to the database
            return true;
        }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return false; } // another server got there first
    }

    public static async Task ReleaseAsync(PasDbContext db, string me, CancellationToken ct) =>
        await db.ClusterLeases.Where(l => l.Name == ClusterState.LeaseName && l.Holder == me).ExecuteDeleteAsync(ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = clock.GetUtcNow();
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<PasDbContext>();
                if (ClusterState.Farm)
                {
                    var lead = ClusterState.MayLead && await TryLeadAsync(db, ClusterState.NodeName, now, stoppingToken);
                    if (lead) _renewedAt = now;
                    if (lead != ClusterState.IsLeader) log.LogInformation("Background jobs on this server: {Running}", lead);
                    ClusterState.IsLeader = lead;
                }
                var node = await db.ServerNodes.SingleOrDefaultAsync(x => x.Name == ClusterState.NodeName, stoppingToken);
                if (node is null) db.ServerNodes.Add(node = new ServerNode { Name = ClusterState.NodeName });
                node.Role = ClusterState.Role; node.Version = Version; node.StartedAt = ClusterState.StartedAt; node.LastSeenAt = now;
                node.RunsBackground = ClusterState.IsLeader && ClusterState.MayLead;
                ClusterState.Draining = node.Draining;
                await db.SaveChangesAsync(stoppingToken);
                await db.ServerNodes.Where(x => x.LastSeenAt < now.AddDays(-7)).ExecuteDeleteAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Cluster heartbeat failed");
                // Cannot reach the database: step down before the lease could pass to another server, so two never run the jobs at once.
                if (ClusterState.Farm && now - _renewedAt > ClusterState.LeaseLength - TimeSpan.FromSeconds(20)) ClusterState.IsLeader = false;
            }
            try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); } catch (OperationCanceledException) { break; }
        }
        if (ClusterState.Farm && ClusterState.IsLeader)
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await ReleaseAsync(scope.ServiceProvider.GetRequiredService<PasDbContext>(), ClusterState.NodeName, CancellationToken.None);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException) { log.LogWarning(ex, "Could not hand over the background lease"); }
    }
}

/// <summary>
/// Runs a background job only on the server that holds the background lease (always, in single mode). Starts it when this server
/// becomes the leader and stops it when it is not – so in a farm the job runs on exactly one server.
/// </summary>
public sealed class LeaderGated(Func<IServiceProvider, IHostedService> factory, IServiceProvider services, string name, ILogger<LeaderGated> log) : BackgroundService
{
    private IHostedService? _inner;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var lead = ClusterState.IsLeader && ClusterState.MayLead;
            try
            {
                if (lead && _inner is null) { _inner = factory(services); await _inner.StartAsync(stoppingToken); }
                else if (!lead && _inner is not null) { log.LogInformation("Stopping {Job}: another server runs background jobs", name); await _inner.StopAsync(stoppingToken); _inner = null; }
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "Background job {Job} could not start or stop", name); _inner = null; }
            try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); } catch (OperationCanceledException) { break; }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_inner is not null) { await _inner.StopAsync(cancellationToken); _inner = null; }
        await base.StopAsync(cancellationToken);
    }
}

/// <summary>Registers what a web farm needs: shared keys, one background server at a time and server heartbeats.</summary>
public static class ClusterRegistration
{
    /// <summary>Registers a background job that runs on one server only (the leader) – everywhere in single mode.</summary>
    public static IServiceCollection AddBackgroundJob<T>(this IServiceCollection services) where T : class, IHostedService =>
        services.AddBackgroundJob(sp => ActivatorUtilities.CreateInstance<T>(sp), typeof(T).Name);

    public static IServiceCollection AddBackgroundJob(this IServiceCollection services, Func<IServiceProvider, IHostedService> factory, string name) =>
        services.AddSingleton<IHostedService>(sp => new LeaderGated(factory, sp, name, sp.GetRequiredService<ILogger<LeaderGated>>()));
}
