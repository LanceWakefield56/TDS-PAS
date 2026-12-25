using BrightPAS.Core.Data;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Adoption;
using BrightPAS.Modules.Billing;
using RosteringModule = BrightPAS.Modules.Rostering.RosteringModule;
using RosterService = BrightPAS.Modules.Rostering.RosterService;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>
/// Security awareness, training, helpdesk and finance/HR links (0.79.0, ADR 0096): the staff list (from sign-in accounts),
/// invoice/payment totals and hours worked for the finance system, from whichever modules are licensed.
/// </summary>
public sealed class AdoptionLinks(PasIdentityDbContext identity, LicenceCache licence, IServiceProvider sp)
{
    /// <summary>Active staff sign-ins with their roles (kiosk devices left out), optionally only one role.</summary>
    public async Task<IReadOnlyList<StaffMember>> StaffAsync(string? role = null, CancellationToken ct = default)
    {
        var users = await identity.Users.AsNoTracking().Where(u => u.IsActive).Select(u => new { u.Id, u.UserName, u.DisplayName, u.Email }).ToListAsync(ct);
        var roles = await (from ur in identity.UserRoles join r in identity.Roles on ur.RoleId equals r.Id select new { ur.UserId, r.Name }).AsNoTracking().ToListAsync(ct);
        return users.Select(u => new StaffMember(u.UserName!, u.DisplayName, u.Email, roles.Where(r => r.UserId == u.Id).Select(r => r.Name!).ToList()))
            .Where(s => !s.Roles.Contains(DefaultRoles.KioskDevice, StringComparer.Ordinal))
            .Where(s => role is null || s.Roles.Contains(role, StringComparer.OrdinalIgnoreCase))
            .OrderBy(s => s.DisplayName, StringComparer.Ordinal).ToList();
    }

    public async Task<IReadOnlyList<string>> RolesOfAsync(string userName, CancellationToken ct = default) =>
        await (from u in identity.Users where u.UserName == userName join ur in identity.UserRoles on u.Id equals ur.UserId join r in identity.Roles on ur.RoleId equals r.Id select r.Name!).ToListAsync(ct);

    public bool Licensed(string module) => licence.Status.AccessTo(module) != ModuleAccess.None;

    /// <summary>The practice patient for tutorials: the first test patient (NHI starting Z) – never a real patient.</summary>
    public async Task<(string Name, string Nhi)?> PracticePatientAsync(CancellationToken ct = default)
    {
        var db = sp.GetRequiredService<BrightPAS.Modules.Patients.PatientsDbContext>();
        var p = await db.Patients.AsNoTracking().Where(x => x.IsTestPatient && x.MergedIntoId == null && x.Nhi != null).OrderBy(x => x.FamilyName).ThenBy(x => x.GivenNames).Select(x => new { x.FamilyName, x.GivenNames, x.Nhi }).FirstOrDefaultAsync(ct);
        return p is null ? null : ($"{p.FamilyName}, {p.GivenNames}", p.Nhi!);
    }

    /// <summary>Issued invoices (net and tax) and payments received in the period – billing licence only.</summary>
    public async Task<(IReadOnlyList<(DateOnly Day, decimal Net, decimal Tax)> Invoices, IReadOnlyList<(DateOnly Day, decimal Amount)> Payments)?> MoneyAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        if (licence.Status.AccessTo(BillingModule.Id) == ModuleAccess.None) return null;
        var db = sp.GetRequiredService<BillingDbContext>();
        var docs = await db.Documents.AsNoTracking().Include(d => d.Lines)
            .Where(d => d.Kind == DocumentKind.Invoice && d.IssuedOn != null && d.IssuedOn >= from && d.IssuedOn <= to && d.Status != DocumentStatus.Void && d.Status != DocumentStatus.Draft).ToListAsync(ct);
        var invoices = docs.Select(d => { var t = BillingService.Calculate(d); return (d.IssuedOn!.Value, t.Subtotal, t.Gst); }).ToList();
        var payments = await db.Payments.AsNoTracking().Where(p => p.PaidOn >= from && p.PaidOn <= to).Select(p => new { p.PaidOn, p.Amount }).ToListAsync(ct);
        return (invoices, payments.Select(p => (p.PaidOn, p.Amount)).ToList());
    }

    /// <summary>Hours per person per day – rostering licence only.</summary>
    public async Task<IReadOnlyList<TimeLine>?> TimeAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        if (licence.Status.AccessTo(RosteringModule.Id) == ModuleAccess.None) return null;
        var rows = await sp.GetRequiredService<RosterService>().TimeLinesAsync(from, to, ct);
        return rows.Select(r => new TimeLine(r.Name, r.PayrollId, r.Date, r.Hours, r.Area)).ToList();
    }
}

/// <summary>
/// Unusual-activity alerts (0.79.0): every 15 minutes, counts in the last hour per person – patient records opened, exports and downloads,
/// failed sign-ins – from the audit trail; over the alert levels raises an alert for the security officer. Awareness licence, on by default there.
/// </summary>
public sealed class UnusualActivityWorker(IServiceScopeFactory scopes, LicenceCache licence, TimeProvider clock, ILogger<UnusualActivityWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (licence.Status.AccessTo(AwarenessModule.Id) == ModuleAccess.None) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var n = await ScanAsync(scope.ServiceProvider, clock.GetUtcNow(), stoppingToken);
                if (n > 0) log.LogWarning("Unusual activity: {Count} new alert(s) for the security officer.", n);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogError(ex, "Looking for unusual activity failed; it will try again in 15 minutes."); }
        }
    }

    public static async Task<int> ScanAsync(IServiceProvider sp, DateTimeOffset now, CancellationToken ct = default)
    {
        var aw = sp.GetRequiredService<AwarenessService>();
        var s = await aw.SettingsAsync(ct);
        if (!s.AlertsOn) return 0;
        var since = now.AddHours(-1);
        var db = sp.GetRequiredService<PasDbContext>();
        var rows = await db.AuditEvents.AsNoTracking().Where(e => e.OccurredAt > since && (e.Action == "View" || e.Action == "Export" || e.Action == "LoginFailed"))
            .GroupBy(e => new { e.UserId, e.Action, Patient = e.PatientId != null }).Select(g => new { g.Key.UserId, g.Key.Action, g.Key.Patient, Count = g.Count() }).ToListAsync(ct);
        Dictionary<string, int> Count(Func<string, bool, bool> pick) => rows.Where(r => pick(r.Action, r.Patient)).GroupBy(r => r.UserId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Count), StringComparer.OrdinalIgnoreCase);
        var findings = AwarenessService.Findings(s, Count((a, p) => a == "View" && p), Count((a, _) => a == "Export"), Count((a, _) => a == "LoginFailed"));
        return await aw.AddAlertsAsync(findings, ct);
    }
}
