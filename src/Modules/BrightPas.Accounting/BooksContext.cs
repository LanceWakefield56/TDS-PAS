using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace BrightPas.Accounting;

/// <summary>What every service needs: the database, the company settings, today's date there, and who is acting.</summary>
public sealed class BooksContext(BooksDb db, TimeProvider clock, IHttpContextAccessor http)
{
    private Company? _company;
    public BooksDb Db => db;
    public DateTime UtcNow => clock.GetUtcNow().UtcDateTime;
    /// <summary>The name to act under when no person is asking, such as the timer that makes repeating bills.</summary>
    public string? ActingAs { get; set; }
    public string User => ActingAs ?? http.HttpContext?.User.Identity?.Name ?? "Local user";

    public async Task<Company> CompanyAsync() =>
        _company ??= await db.Companies.OrderBy(c => c.Id).FirstOrDefaultAsync() ?? throw new UserError("The books have not been set up yet.");

    public async Task<DateOnly> TodayAsync() => DateOnly.FromDateTime(await NowAsync());

    /// <summary>The time now where the business is.</summary>
    public async Task<DateTime> NowAsync() =>
        TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.TryFindSystemTimeZoneById((await CompanyAsync()).TimeZone, out var z) ? z : TimeZoneInfo.Local).DateTime;

    public async Task CheckUnlockedAsync(DateOnly date)
    {
        var c = await CompanyAsync();
        if (c.LockDate is { } l && date <= l) throw new UserError($"The books are locked up to {l:d MMM yyyy}. Use a later date, or change the lock date in Settings.");
        if (date.Year is < 1990 or > 2100) throw new UserError("Check the date.");
    }

    public void Log(string action, string detail) =>
        db.Audit.Add(new AuditEvent { AtUtc = UtcNow, User = User, Action = action, Detail = detail.Length > 1000 ? detail[..1000] : detail });

    /// <summary>Runs all of the work or none of it. Nested calls join the outer transaction.</summary>
    public async Task<T> AtomicAsync<T>(Func<Task<T>> work)
    {
        if (db.Database.CurrentTransaction is not null) return await work();
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            _company = null;
            await using var tx = await db.Database.BeginTransactionAsync();
            var result = await work();
            await tx.CommitAsync();
            return result;
        });
    }

    public Task AtomicAsync(Func<Task> work) => AtomicAsync(async () => { await work(); return true; });

    public async Task<Account> SystemAccountAsync(string key) =>
        await db.Accounts.FirstOrDefaultAsync(a => a.SystemKey == key) ?? throw new UserError($"The {key} control account is missing.");
}
