using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BrightPas.Accounting;

/// <summary>What the books do by themselves: post from the host application, make repeating invoices and bills, and send reminders. Safe to run as often as you like.</summary>
public sealed class DailyWork(BooksContext ctx, HostFeeds feeds, Repeating repeating, Statements statements, ILogger<DailyWork> log)
{
    /// <summary>The name shown beside anything done here.</summary>
    public const string Name = "Automatic";

    /// <summary>Does each job in turn. One that fails is logged and doesn't stop the others. Does nothing until the books are set up.</summary>
    public async Task RunAsync(CancellationToken stop)
    {
        if (!await ctx.Db.Companies.AnyAsync(stop)) return;
        ctx.ActingAs = Name;
        foreach (var (what, work) in new (string, Func<Task>)[] { ("post from the host application", () => feeds.RunAsync(stop)), ("make repeating invoices and bills", () => repeating.RunAsync(stop)), ("send reminders", statements.RunAsync) })
        {
            if (stop.IsCancellationRequested) return;
            // Anything can go wrong with a database or a mail server, and tomorrow's run must still happen.
            try { await work(); }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "The books couldn't {What}. It will be tried again.", what); }
            ctx.Db.ChangeTracker.Clear();
        }
    }
}

/// <summary>Runs <see cref="DailyWork"/> soon after starting and every ten minutes. Only in the standalone app; BrightPAS has its own timer.</summary>
internal sealed class BooksWorker(IServiceScopeFactory scopes, ILogger<BooksWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
            while (true)
            {
                try { using var scope = scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<DailyWork>().RunAsync(stoppingToken); }
                catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "The books' regular work failed. It will be tried again."); }
                await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            }
        }
        catch (OperationCanceledException) { } // The app is closing.
    }
}
