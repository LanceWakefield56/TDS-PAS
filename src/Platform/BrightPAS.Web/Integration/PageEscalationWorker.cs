using BrightPAS.Licensing;
using BrightPAS.Modules.Apps;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Integration;

/// <summary>Staff app (0.73.0): every 30 seconds sends unacknowledged pages to the on-call backup once their time is up.</summary>
public sealed class PageEscalationWorker(IServiceScopeFactory scopes, LicenceCache licence, ILogger<PageEscalationWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        do
        {
            if (licence.Status.AccessTo(StaffAppModule.Id) != ModuleAccess.Full) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var n = await scope.ServiceProvider.GetRequiredService<StaffAppService>().EscalateDueAsync(stoppingToken);
                if (n > 0) log.LogInformation("Staff app: {Count} page(s) escalated to the backup.", n);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "Staff app: page escalation failed."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
