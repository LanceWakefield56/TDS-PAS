using System.Security.Claims;
using BrightPAS.Identity;
using BrightPAS.Modules.Messaging;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Api;

/// <summary>0.52.0 (ADR 0069): Messaging › Batch jobs – scheduled extract, transform and load.</summary>
public static class BatchJobEndpoints
{
    public static void MapBatchJobs(this WebApplication app)
    {
        var g = app.MapGroup("/api/messaging/batch").RequireModule(MessagingModule.Id).RequireAuthorization(Permissions.IntegrationManage);
        g.MapGet("/", async (MsgDbContext db) =>
        {
            var jobs = await db.BatchJobs.AsNoTracking().OrderBy(j => j.Name).ToListAsync();
            var ifaces = await db.Interfaces.AsNoTracking().OrderBy(i => i.Name).Select(i => new { i.Id, i.Code, i.Name, Direction = i.Direction.ToString(), Transport = i.Transport.ToString(), Format = i.Format.ToString() }).ToListAsync();
            var maps = await db.Mappings.AsNoTracking().OrderBy(m => m.Name).Select(m => new { m.Id, m.Name, Source = m.SourceFormat.ToString(), Target = m.TargetFormat.ToString() }).ToListAsync();
            return Results.Ok(new { jobs, interfaces = ifaces, mappings = maps });
        });
        g.MapPost("/", async (BatchJobEdit e, ClaimsPrincipal u, BatchJobService svc) =>
        {
            var (job, errors) = await svc.SaveAsync(e, u.Identity!.Name!);
            return job is null ? Results.BadRequest(new { errors }) : Results.Ok(new { job.Id, job.NextRunAt });
        });
        g.MapPost("/{id:guid}/run", async (Guid id, ClaimsPrincipal u, BatchJobService svc) =>
            await svc.RunAsync(id, u.Identity!.Name!) is { } run ? Results.Ok(run) : Results.NotFound());
        g.MapGet("/{id:guid}/runs", async (Guid id, MsgDbContext db) =>
            Results.Ok(await db.BatchRuns.AsNoTracking().Where(r => r.JobId == id).OrderByDescending(r => r.StartedAt).Take(50).ToListAsync()));
    }
}

/// <summary>Runs batch jobs when they are due (one server in a farm).</summary>
public sealed class BatchJobWorker(IServiceScopeFactory scopes, BrightPAS.Web.Licensing.LicenceCache licence, ILogger<BatchJobWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (licence.Status.AccessTo(MessagingModule.Id) != BrightPAS.Licensing.ModuleAccess.None)
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var svc = scope.ServiceProvider.GetRequiredService<BatchJobService>();
                    foreach (var id in await svc.DueAsync(stoppingToken)) await svc.RunAsync(id, "schedule", stoppingToken);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "Batch jobs failed"); }
            try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); } catch (OperationCanceledException) { return; }
        }
    }
}
