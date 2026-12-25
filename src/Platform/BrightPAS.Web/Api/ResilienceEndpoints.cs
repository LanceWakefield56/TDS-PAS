using System.Security.Claims;
using System.Text;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Cluster;
using BrightPAS.Core.Data;
using BrightPAS.Identity;
using BrightPAS.Web.Security;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Api;

/// <summary>
/// Resilience (0.85.0, ADR 0102), part of the base system: /api/resilience (recovery order, recoveries, runbook, drills, servers, alert rules),
/// /health/ready for load balancers and /metrics for monitoring tools.
/// </summary>
public static class ResilienceEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Made(Guid? id, IReadOnlyList<string> e) => id is { } i ? Results.Ok(new { id = i }) : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/resilience/recoveries.</summary>
    public sealed record StartBody(string? Title, string? Kind, bool HoldAreas = true);
    /// <summary>Request body for PUT /api/resilience/systems/{id:guid}/status.</summary>
    public sealed record StatusBody(string? Status, string? Note);
    /// <summary>Request body for POST /api/resilience/recoveries/note and POST /api/resilience/recoveries/end.</summary>
    public sealed record TextBody(string? Text);
    /// <summary>Request body for PUT /api/resilience/recoveries/mode.</summary>
    public sealed record ModeBody(bool On);
    /// <summary>Request body for PUT /api/resilience/systems/order.</summary>
    public sealed record OrderBody(IReadOnlyList<Guid>? Order);
    /// <summary>Request body for PUT /api/resilience/servers/{name}/drain.</summary>
    public sealed record DrainBody(bool Draining);
    /// <summary>Request body for PUT /api/resilience/drills/every.</summary>
    public sealed record EveryBody(int Days);
    /// <summary>Request body for POST /api/resilience/runbook and POST /api/resilience/monitoring/rules-file.</summary>
    public sealed record DownloadBody(ExportOptions? Export);

    public static void MapResilienceEndpoints(this IEndpointRouteBuilder app)
    {
        // Load balancer readiness: 503 while this server is drained for an upgrade or cannot reach its database.
        app.MapGet("/health/ready", async (PasDbContext db, CancellationToken ct) =>
        {
            if (ClusterState.Draining) return Results.Json(new { status = "draining", node = ClusterState.NodeName }, statusCode: StatusCodes.Status503ServiceUnavailable);
            try { if (!await db.Database.CanConnectAsync(ct)) throw new InvalidOperationException(); }
            catch (Exception ex) when (ex is InvalidOperationException or Microsoft.Data.SqlClient.SqlException)
            {
                return Results.Json(new { status = "no database" }, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
            return Results.Ok(new { status = "ready" });
        }).AllowAnonymous();

        // Prometheus-style numbers for monitoring tools: on site only, bearer token (stored as SHA-256), rate limited.
        app.MapGet("/metrics", async (HttpContext ctx, MetricsService metrics, CancellationToken ct) =>
        {
            if (ctx.Items.TryGetValue(RemoteAccessService.ExternalItem, out var ext) && ext is true) return Results.StatusCode(StatusCodes.Status403Forbidden);
            var auth = ctx.Request.Headers.Authorization.ToString();
            var token = auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? auth[7..].Trim() : null;
            if (!await metrics.CheckTokenAsync(token, ct)) return Results.Unauthorized();
            var version = typeof(ResilienceEndpoints).Assembly.GetName().Version?.ToString(3) ?? "";
            return Results.Text(MetricsService.Render(await metrics.CollectAsync(ct), version, ClusterState.NodeName, ctx.RequestServices.GetRequiredService<IConfiguration>()["Hosting:Customer"]), "text/plain; version=0.0.4", Encoding.UTF8);
        }).AllowAnonymous().RequireRateLimiting("metrics");

        var g = app.MapGroup("/api/resilience");

        // Every signed-in user: is recovery mode on (for the banner)?
        g.MapGet("/state", async (ResilienceService svc, BrightPAS.Core.Setup.SettingsService settings, CancellationToken ct) =>
        {
            var inc = await svc.CurrentAsync(ct);
            return Results.Ok(new
            {
                recoveryMode = await svc.RecoveryModeAsync(ct),
                trainingCopy = await settings.GetAsync("training.copy", ct) == "on",
                recovery = inc is null ? null : new { inc.Number, inc.Title, inc.Kind, inc.StartedAt }
            });
        }).RequireAuthorization();

        g.MapGet("/systems", async (ResilienceService svc, CancellationToken ct) => Results.Ok(new
        {
            systems = await svc.SystemsAsync(ct),
            recoveryMode = await svc.RecoveryModeAsync(ct),
            current = await svc.CurrentAsync(ct)
        })).RequireAuthorization(Permissions.ResilienceAny);
        g.MapPost("/systems", async (RecoverySystemEdit e, ClaimsPrincipal u, ResilienceService svc, RecoveryGate gate) =>
        {
            var (id, errors) = await svc.SaveSystemAsync(e, Me(u));
            gate.Invalidate();
            return Made(id, errors);
        }).RequireAuthorization(Permissions.ResilienceManage);
        g.MapPost("/systems/suggested", async (ClaimsPrincipal u, ResilienceService svc) => Results.Ok(new { added = await svc.LoadSuggestedAsync(Me(u)) }))
            .RequireAuthorization(Permissions.ResilienceManage);
        g.MapPut("/systems/order", async (OrderBody b, ClaimsPrincipal u, ResilienceService svc, RecoveryGate gate) =>
        {
            var r = await svc.SetOrderAsync(b.Order ?? [], Me(u));
            gate.Invalidate();
            return Done(r);
        }).RequireAuthorization(Permissions.ResilienceManage);
        g.MapPut("/systems/{id:guid}/status", async (Guid id, StatusBody b, ClaimsPrincipal u, ResilienceService svc, RecoveryGate gate) =>
        {
            var r = await svc.SetStatusAsync(id, b.Status ?? "", b.Note, Me(u));
            gate.Invalidate();
            return Done(r);
        }).RequireAuthorization(Permissions.ResilienceRecoverAny);

        g.MapPost("/runbook", async (DownloadBody b, ClaimsPrincipal u, ResilienceService svc, SecureExportService export) =>
            await export.ExportAsync(b.Export, "Recovery-runbook", [new("recovery-runbook.pdf", await svc.RunbookPdfAsync())], Me(u), "RecoveryRunbook"))
            .RequireAuthorization(Permissions.ResilienceAny);

        g.MapGet("/recoveries", async (ResilienceService svc) => Results.Ok(await svc.IncidentsAsync())).RequireAuthorization(Permissions.ResilienceAny);
        g.MapPost("/recoveries", async (StartBody b, ClaimsPrincipal u, ResilienceService svc, RecoveryGate gate) =>
        {
            var (id, errors) = await svc.StartAsync(b.Title ?? "", b.Kind ?? "", b.HoldAreas, Me(u));
            gate.Invalidate();
            return Made(id, errors);
        }).RequireAuthorization(Permissions.ResilienceRecoverAny);
        g.MapGet("/recoveries/{id:guid}", async (Guid id, ResilienceService svc) => Results.Ok(new
        {
            events = await svc.EventsAsync(id),
            report = await svc.ReportAsync(id)
        })).RequireAuthorization(Permissions.ResilienceAny);
        g.MapPost("/recoveries/note", async (TextBody b, ClaimsPrincipal u, ResilienceService svc) => Done(await svc.NoteAsync(b.Text ?? "", Me(u))))
            .RequireAuthorization(Permissions.ResilienceRecoverAny);
        g.MapPut("/recoveries/mode", async (ModeBody b, ClaimsPrincipal u, ResilienceService svc, RecoveryGate gate) =>
        {
            var r = await svc.SetRecoveryModeAsync(b.On, Me(u));
            gate.Invalidate();
            return Done(r);
        }).RequireAuthorization(Permissions.ResilienceRecoverAny);
        g.MapPost("/recoveries/end", async (TextBody b, ClaimsPrincipal u, ResilienceService svc, RecoveryGate gate) =>
        {
            var r = await svc.EndAsync(b.Text, Me(u));
            gate.Invalidate();
            return Done(r);
        }).RequireAuthorization(Permissions.ResilienceRecoverAny);

        g.MapGet("/drills", async (ResilienceService svc) =>
        {
            var (rto, rpo, every) = await svc.TargetsAsync();
            return Results.Ok(new { drills = await svc.DrillsAsync(), targets = new { rtoMinutes = rto, rpoMinutes = rpo, everyDays = every }, kinds = ResilienceService.DrillKinds, replicas = await svc.ReplicasAsync() });
        }).RequireAuthorization(Permissions.ResilienceAny);
        g.MapPost("/drills", async (DrillEdit e, ClaimsPrincipal u, ResilienceService svc) =>
        {
            var (id, errors) = await svc.RecordDrillAsync(e, Me(u));
            return Made(id, errors);
        }).RequireAuthorization(Permissions.ResilienceRecoverAny);
        g.MapPut("/drills/every", async (EveryBody b, ClaimsPrincipal u, ResilienceService svc) => Done(await svc.SetDrillEveryAsync(b.Days, Me(u))))
            .RequireAuthorization(Permissions.ResilienceManage);

        // Web servers: drain one before upgrading it (load balancer stops sending users; signed-in users finish), then bring it back.
        g.MapGet("/servers", async (PasDbContext db, TimeProvider clock) =>
        {
            var now = clock.GetUtcNow();
            var nodes = await db.ServerNodes.AsNoTracking().Where(n => n.LastSeenAt > now.AddDays(-1)).OrderBy(n => n.Name).ToListAsync();
            return Results.Ok(new
            {
                mode = ClusterState.Mode,
                thisServer = ClusterState.NodeName,
                servers = nodes.Select(n => new { n.Name, n.Role, n.Version, n.StartedAt, n.LastSeenAt, n.RunsBackground, n.Draining, online = n.LastSeenAt > now.AddMinutes(-2) })
            });
        }).RequireAuthorization(Permissions.ResilienceAny);
        g.MapPut("/servers/{name}/drain", async (string name, DrainBody b, ClaimsPrincipal u, PasDbContext db, AuditWriter audit, TimeProvider clock) =>
        {
            var node = await db.ServerNodes.SingleOrDefaultAsync(n => n.Name == name);
            if (node is null) return Results.NotFound(new { errors = new[] { "That server was not found." } });
            if (b.Draining)
            {
                var now = clock.GetUtcNow();
                var others = await db.ServerNodes.CountAsync(n => n.Name != name && !n.Draining && n.LastSeenAt > now.AddMinutes(-2));
                if (others == 0) return Results.BadRequest(new { errors = new[] { "No other web server is online to take the users. Draining this one would stop BrightPAS for everyone; upgrade in a quiet period instead." } });
            }
            node.Draining = b.Draining;
            await db.SaveChangesAsync();
            if (name == ClusterState.NodeName) ClusterState.Draining = b.Draining;
            await audit.WriteAsync(Me(u), b.Draining ? "ServerDrained" : "ServerBackInService", "ServerNode", name);
            return Results.Ok();
        }).RequireAuthorization(Permissions.ResilienceManage);

        // Monitoring: token, alert rules, firing alerts, Prometheus rules file.
        g.MapGet("/monitoring", async (MetricsService m, CancellationToken ct) => Results.Ok(new
        {
            tokenSet = await m.TokenSetAsync(ct),
            metrics = await m.CollectAsync(ct),
            rules = await m.RulesAsync(ct),
            known = MetricsService.Known
        })).RequireAuthorization(Permissions.ResilienceAny);
        g.MapPost("/monitoring/token", async (ClaimsPrincipal u, MetricsService m, AuditWriter audit) =>
        {
            var token = await m.NewTokenAsync(Me(u));
            await audit.WriteAsync(Me(u), "MetricsTokenMade", "System", "metrics", reason: "New monitoring token; the old one stops working");
            return Results.Ok(new { token });
        }).RequireAuthorization(Permissions.ResilienceManage);
        g.MapPost("/monitoring/rules", async (AlertRuleEdit e, MetricsService m) =>
        {
            var (id, errors) = await m.SaveRuleAsync(e);
            return Made(id, errors);
        }).RequireAuthorization(Permissions.ResilienceManage);
        g.MapPost("/monitoring/rules/suggested", async (MetricsService m) => Results.Ok(new { added = await m.LoadSuggestedRulesAsync() }))
            .RequireAuthorization(Permissions.ResilienceManage);
        g.MapPost("/monitoring/check", async (MetricsService m) => Results.Ok(new { started = (await m.EvaluateAsync()).Count, rules = await m.RulesAsync() }))
            .RequireAuthorization(Permissions.ResilienceManage);
        g.MapPost("/monitoring/rules-file", async (DownloadBody b, ClaimsPrincipal u, MetricsService m, SecureExportService export) =>
            await export.ExportAsync(b.Export, "BrightPAS-alert-rules", [new("brightpas-alerts.yml", Encoding.UTF8.GetBytes(MetricsService.PrometheusRules(await m.RulesAsync())))], Me(u), "AlertRules"))
            .RequireAuthorization(Permissions.ResilienceAny);
    }
}
