using BrightPAS.Core;
using BrightPAS.Modules.Estimates;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Quality;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Pdf;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Background work for policies (0.92.0, ADR 0109): reads the words from uploaded PDFs and pictures so they can be searched (every 30 seconds), and
/// once a week emails the list of policies due for review or waiting for approval. Safe on several servers: PolicyFileService.ClaimReminderAsync
/// lets only one of them send, and reading a file twice does no harm.
/// </summary>
public sealed class PolicyWorker(IServiceScopeFactory scopes, ILogger<PolicyWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await Task.Delay(TimeSpan.FromSeconds(25), stop);
        while (!stop.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                if (scope.ServiceProvider.GetRequiredService<LicenceCache>().Status.AccessTo(QualityModule.Id) != BrightPAS.Licensing.ModuleAccess.None)
                {
                    await scope.ServiceProvider.GetRequiredService<PolicyFileService>().ReadPendingTextAsync(scope.ServiceProvider.GetRequiredService<IDocumentTextExtractor>(), 5, stop);
                    await RemindAsync(scope.ServiceProvider, stop);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "Policy background work failed"); }
            await Task.Delay(TimeSpan.FromSeconds(30), stop);
        }
    }

    /// <summary>Sends the weekly list when it is due. The list is a PDF attachment; the email itself only gives the numbers.</summary>
    internal static async Task<bool> RemindAsync(IServiceProvider sp, CancellationToken ct)
    {
        var svc = sp.GetRequiredService<PolicyFileService>();
        if (await svc.ClaimReminderAsync(ct) is not { } due) return false;
        var today = NzTime.Today(sp.GetRequiredService<TimeProvider>());
        var waiting = due.Rows.Count(r => r.Due is null);
        var overdue = due.Rows.Count(r => r.Overdue);
        var pdf = PdfReports.Table("Policies due", $"{today:d MMM yyyy}", [("Code", 3), ("Title", 9), ("Version", 2), ("Owner", 5), ("What", 4), ("Due", 3)],
            due.Rows.Select(r => new string?[] { r.Code, r.Title, r.Version, r.Owner, r.What, r.Due is { } d ? $"{d:d MMM yyyy}{(r.Overdue ? " (overdue)" : "")}" : "" }), null);
        var body = $"BrightPAS policies: {waiting} waiting for approval, {due.Rows.Count - waiting} due for review ({overdue} overdue).\n\nThe list is attached. Open BrightPAS > Policies and procedures to deal with them.\n";
        MailSendResult sent;
        try { sent = await sp.GetRequiredService<IEstimateMailer>().SendAsync(new OutgoingEmail("", null, due.To, null, "BrightPAS: policies due", body, $"Policies-due-{today:yyyyMMdd}.pdf", pdf), ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { sent = new(false, ex.Message); }
        if (sent.Ok) return true;
        await svc.ReminderFailedAsync(ct);
        throw new InvalidOperationException("The policy reminder email was not sent: " + sent.Error);
    }
}
