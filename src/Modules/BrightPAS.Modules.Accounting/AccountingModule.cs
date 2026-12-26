using BrightPas.Accounting;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;
using BrightPAS.Core.Setup;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Modules.Accounting;

/// <summary>
/// The Accounting module: the hospital's own books – invoices, bills, bank matching, GST, reports and a cash forecast.
/// The app itself is the shared library BrightPas.Accounting, which also runs without BrightPAS. This class only connects the two, so
/// fix accounting rules in the library, never here. Its screens are the library's own pages under /accounting/, not React screens.
/// </summary>
public sealed class AccountingModule : IPasModule
{
    public const string Id = "accounting";
    /// <summary>Where the screens are.</summary>
    public const string Screens = "/accounting";
    /// <summary>Where the API is. Under /api so the BrightPAS rate limit, request check, recovery and downtime rules cover it.</summary>
    public const string Api = "/api/accounting";

    /// <summary>The permissions (policy names), which live in BrightPAS.Identity and are passed in by the website.</summary>
    public sealed record Policies(string View, string Edit, string Manage, string Approve);

    private readonly Policies _policies;
    private readonly Action<RouteGroupBuilder>? _rules;

    /// <param name="policies">Who may look, change and manage.</param>
    /// <param name="rules">Rules put on every address: the licence gate and the audit trail.</param>
    public AccountingModule(Policies policies, Action<RouteGroupBuilder>? rules = null)
    {
        _policies = policies;
        _rules = rules;
    }

    public ModuleManifest Manifest { get; } = new(Id, "Accounting", typeof(AccountingModule).Assembly.GetName().Version ?? new Version(0, 0), SqlServerBooksDb.Schema, [],
        "The hospital's own books: invoices, bills, bank statements, receipts read from photos, GST, reports, cash forecast and what-ifs.");

    public void ConfigureServices(IServiceCollection services) => services.AddBrightPasAccounting(o =>
    {
        // "SqlServer" here means "in the BrightPAS database": the connection, PostgreSQL option and retry rules all come from BrightPAS.
        o.Database = DatabaseKind.SqlServer;
        o.ConfigureDatabase = (sp, db) => sp.GetRequiredService<PasDatabaseOptions>().Configure(db, SqlServerBooksDb.Schema);
        o.SignIn = SignInMode.HostApplication;
        (o.ViewPolicy, o.EditPolicy, o.ManagePolicy, o.ApprovePolicy) = (_policies.View, _policies.Edit, _policies.Manage, _policies.Approve);
        o.ApiPrefix = Api;
        o.ConfigureEndpoints = _rules;
        // The same password rule as every other file that leaves BrightPAS (Administration > Security).
        o.ExportRules = async sp => { var s = await sp.GetRequiredService<SettingsService>().SecurityAsync(); return new(s.ExportProtection == ExportProtection.Required, s.MinExportPasswordLength); };
        // BrightPAS runs the regular work itself (AccountingWorker), so that the licence is checked first.
        o.RunsItself = false;
        (o.HostUrl, o.HostName) = ("/", "BrightPAS");
    });
}
