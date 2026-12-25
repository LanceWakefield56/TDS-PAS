using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Insight;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Reporting platform (0.76.0, ADR 0093): /api/reports, /api/warehouse, /api/governance and /api/returns. Each is its own licence.</summary>
public static class InsightEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static bool Can(ClaimsPrincipal u, string p) => u.HasClaim(Permissions.ClaimType, p);
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/reports/run and POST /api/reports/export.</summary>
    public sealed record RunBody(ReportDefinition Definition, Guid? ReportId, string? Format, ExportOptions? Export);
    /// <summary>Request body for POST /api/warehouse/load.</summary>
    public sealed record LoadBody(DateOnly From, DateOnly To);
    /// <summary>Request body for POST /api/returns/.</summary>
    public sealed record ReturnBody(string Format, DateOnly From, DateOnly To);
    /// <summary>Request body for POST /api/returns/{id:guid}/submitted.</summary>
    public sealed record SubmitBody(string? Reference);
    /// <summary>Request body for POST /api/returns/{id:guid}/download.</summary>
    public sealed record DownloadBody(ExportOptions? Export);

    public static void MapInsightEndpoints(this IEndpointRouteBuilder app)
    {
        MapReports(app);
        MapWarehouse(app);
        MapGovernance(app);
        MapReturns(app);
    }

    private static object Info(DatasetInfo d) => new
    {
        d.Id,
        d.Name,
        d.Description,
        d.DateColumn,
        d.Dimensions,
        d.HasPatientDetail,
        columns = d.Columns.Select(c => new { c.Key, c.Label, type = c.Type.ToString().ToLowerInvariant(), c.Identifiable }),
    };

    /// <summary>Runs a definition after the licence, governance and patient-detail checks. Returns the dataset, result and any refusal.</summary>
    private static async Task<(DatasetInfo? Ds, ReportResult? Result, IResult? Refused)> RunAsync(ReportDefinition def, ClaimsPrincipal u, IReportData data, LicenceCache licence, IServiceProvider sp, TimeProvider clock, CancellationToken ct)
    {
        var ds = data.Datasets.FirstOrDefault(d => string.Equals(d.Id, def.Dataset, StringComparison.Ordinal));
        if (ds is null) return (null, null, Results.BadRequest(new { errors = new[] { "Pick a dataset you can use." } }));
        if (licence.Status.AccessTo(GovernanceModule.Id) != ModuleAccess.None
            && await sp.GetRequiredService<GovernanceService>().GateAsync(ds, Me(u), Can(u, Permissions.GovManage), ct) is { } why)
            return (ds, null, Results.BadRequest(new { errors = new[] { why } }));
        var today = NzTime.Today(clock);
        var days = def.Days ?? 30;
        if (days is < 1 or > 3660) return (ds, null, Results.BadRequest(new { errors = new[] { "The date range must be 1 to 3660 days." } }));
        var rows = await data.LoadAsync(ds.Id, today.AddDays(1 - days), today.AddDays(366), ct);
        var result = ReportEngine.Run(ds, rows, def, Can(u, Permissions.RptIdentifiable));
        return result.Errors.Count > 0 ? (ds, null, Results.BadRequest(new { errors = result.Errors })) : (ds, result, null);
    }

    private static void MapReports(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/reports").RequireModule(ReportsModule.Id);
        var any = Permissions.RptAny;
        g.MapGet("/datasets", (IReportData data, ClaimsPrincipal u) => Results.Ok(new
        {
            datasets = data.Datasets.Select(Info),
            identifiable = Can(u, Permissions.RptIdentifiable),
            ops = ReportEngine.Ops,
            maxRows = ReportEngine.MaxRows,
        })).RequireAuthorization(any);
        g.MapGet("/saved", async (ClaimsPrincipal u, ReportService svc) => Results.Ok((await svc.ListAsync(Me(u), Can(u, Permissions.RptManage))).Select(r => new
        {
            r.Id,
            r.Name,
            r.Dataset,
            r.Owner,
            r.Shared,
            r.UpdatedAt,
            definition = ReportService.FromJson(r.Definition),
            mine = string.Equals(r.Owner, Me(u), StringComparison.Ordinal),
        }))).RequireAuthorization(any);
        g.MapPost("/saved", async (ReportInput r, ClaimsPrincipal u, ReportService svc, IReportData data) =>
        {
            var ds = data.Datasets.FirstOrDefault(d => string.Equals(d.Id, r.Definition?.Dataset, StringComparison.Ordinal));
            if (r.Definition is null) return Results.BadRequest(new { errors = new[] { "Build the report first." } });
            var (row, e) = await svc.SaveAsync(r, ds, Me(u), Can(u, Permissions.RptManage));
            return row is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { row.Id });
        }).RequireAuthorization(any);
        g.MapDelete("/saved/{id:guid}", async (Guid id, ClaimsPrincipal u, ReportService svc) => Done(await svc.DeleteAsync(id, Me(u), Can(u, Permissions.RptManage)))).RequireAuthorization(any);
        g.MapPost("/run", async (RunBody b, ClaimsPrincipal u, IReportData data, LicenceCache licence, IServiceProvider sp, TimeProvider clock, ReportService svc, CancellationToken ct) =>
        {
            if (b.Definition is null) return Results.BadRequest(new { errors = new[] { "Build the report first." } });
            var (ds, result, refused) = await RunAsync(b.Definition, u, data, licence, sp, clock, ct);
            if (refused is not null) return refused;
            await svc.LogAsync(b.ReportId, ds!.Id, result!.Rows.Count, false, Me(u), ct);
            return Results.Ok(new
            {
                columns = result.Columns.Select(c => new { c.Key, c.Label, type = c.Type.ToString().ToLowerInvariant() }),
                rows = result.Rows.Select(r => r.Select(v => v is DateOnly d ? (object)d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) : v)),
                result.MatchedRows,
                result.Cut,
            });
        }).RequireAuthorization(any);
        g.MapPost("/export", async (RunBody b, ClaimsPrincipal u, IReportData data, LicenceCache licence, IServiceProvider sp, TimeProvider clock, ReportService svc, SecureExportService export, CancellationToken ct) =>
        {
            if (b.Definition is null) return Results.BadRequest(new { errors = new[] { "Build the report first." } });
            var (ds, result, refused) = await RunAsync(b.Definition with { Limit = ReportEngine.MaxRows }, u, data, licence, sp, clock, ct);
            if (refused is not null) return refused;
            await svc.LogAsync(b.ReportId, ds!.Id, result!.Rows.Count, true, Me(u), ct);
            var csv = ReportEngine.Csv(result);
            var stamp = NzTime.Today(clock).ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
            var file = string.Equals(b.Format, "xlsx", StringComparison.OrdinalIgnoreCase)
                ? new SecureExportService.ExportFile($"report-{ds.Id}-{stamp}.xlsx", BrightPAS.Modules.Messaging.OfficeDocs.CsvToXlsx(csv))
                : new SecureExportService.ExportFile($"report-{ds.Id}-{stamp}.csv", Encoding.UTF8.GetBytes(csv));
            return await export.ExportAsync(b.Export, "BrightPAS-report", [file], Me(u), "Report", null, ct: ct);
        }).RequireAuthorization(any);
        g.MapGet("/runs", async (ReportService svc) => Results.Ok(await svc.RunsAsync(100))).RequireAuthorization(Permissions.RptManage);
    }

    private static (string Server, string Database) Target(IConfiguration config)
    {
        try
        {
            var b = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(config.GetConnectionString("Pas") ?? "");
            return (string.IsNullOrEmpty(b.DataSource) ? "localhost" : b.DataSource, string.IsNullOrEmpty(b.InitialCatalog) ? "BrightPAS" : b.InitialCatalog);
        }
        catch (ArgumentException) { return ("localhost", "BrightPAS"); }
    }

    private static void MapWarehouse(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/warehouse").RequireModule(WarehouseModule.Id);
        var any = Permissions.DwAny;
        g.MapGet("/", async (WarehouseService svc, IReportData data, IConfiguration config) =>
        {
            var s = await svc.SettingsAsync();
            var (server, database) = Target(config);
            return Results.Ok(new
            {
                settings = new { s.NightlyLoad, s.DaysBack, s.LoadHour, s.LastLoadedFor, s.UpdatedAt, s.UpdatedBy },
                datasets = data.Datasets.Select(d => new { d.Id, d.Name, dimensions = d.Dimensions }),
                summary = (await svc.SummaryAsync()).Select(x => new { dataset = x.Dataset, facts = x.Facts, first = x.First, last = x.Last }),
                loads = await svc.LoadsAsync(),
                server,
                database,
            });
        }).RequireAuthorization(any);
        g.MapPut("/settings", async (WarehouseSettingsInput r, ClaimsPrincipal u, WarehouseService svc) => Done(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.DwManage);
        g.MapPost("/load", async (LoadBody b, ClaimsPrincipal u, WarehouseService svc, IReportData data, CancellationToken ct) =>
        {
            var r = await svc.LoadAsync(data, b.From, b.To, Me(u), ct);
            return r.Days == 0 ? Results.BadRequest(new { errors = r.Problems }) : Results.Ok(r);
        }).RequireAuthorization(Permissions.DwManage);
        g.MapGet("/facts", async (string dataset, string? dimension, DateOnly from, DateOnly to, WarehouseService svc) =>
            Results.Ok(await svc.FactsAsync(dataset, string.IsNullOrEmpty(dimension) ? WarehouseService.AllMembers : dimension, from, to))).RequireAuthorization(any);
        g.MapGet("/connection/{tool}", (string tool, IConfiguration config) =>
        {
            var (server, database) = Target(config);
            return tool switch
            {
                "powerbi" => Results.File(Encoding.UTF8.GetBytes(WarehouseService.PowerBiFile(server, database)), "application/json", "BrightPAS-warehouse.pbids"),
                "tableau" => Results.File(Encoding.UTF8.GetBytes(WarehouseService.TableauFile(server, database)), "application/xml", "BrightPAS-warehouse.tds"),
                _ => Results.NotFound(),
            };
        }).RequireAuthorization(any);
    }

    private static void MapGovernance(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/governance").RequireModule(GovernanceModule.Id);
        var any = Permissions.GovAny;
        g.MapGet("/catalogue", async (GovernanceService svc, ClaimsPrincipal u) =>
        {
            var entries = await svc.CatalogueAsync();
            var datasets = ReportDatasets.All;
            return Results.Ok(datasets.Select(d =>
            {
                var e = entries.FirstOrDefault(x => string.Equals(x.Dataset, d.Id, StringComparison.Ordinal));
                return new
                {
                    dataset = d.Id,
                    d.Name,
                    d.Description,
                    d.HasPatientDetail,
                    classification = e?.Classification ?? GovernanceService.DefaultFor(d),
                    recorded = e is not null,
                    owner = e?.Owner,
                    steward = e?.Steward,
                    retentionYears = e?.RetentionYears ?? 0,
                    lawfulBasis = e?.LawfulBasis,
                    notes = e?.Notes,
                    updatedBy = e?.UpdatedBy,
                    columns = d.Columns.Select(c => new { c.Label, type = c.Type.ToString(), c.Identifiable }),
                };
            }));
        }).RequireAuthorization(any);
        g.MapPut("/catalogue", async (CatalogueInput r, ClaimsPrincipal u, GovernanceService svc) => Done(await svc.SaveAsync(r, ReportDatasets.All, Me(u)))).RequireAuthorization(Permissions.GovManage);
        g.MapGet("/requests", async (ClaimsPrincipal u, GovernanceService svc) => Results.Ok(await svc.RequestsAsync(Can(u, Permissions.GovManage) ? null : Me(u)))).RequireAuthorization(any);
        g.MapPost("/requests", async (AccessInput r, ClaimsPrincipal u, GovernanceService svc) =>
        {
            var (row, e) = await svc.RequestAsync(r, ReportDatasets.All, Me(u));
            return row is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { row.Id });
        }).RequireAuthorization(Permissions.GovRequestAny);
        g.MapPost("/requests/{id:guid}/decide", async (Guid id, DecisionInput r, ClaimsPrincipal u, GovernanceService svc) => Done(await svc.DecideAsync(id, r, Me(u)))).RequireAuthorization(Permissions.GovManage);
        g.MapPost("/requests/{id:guid}/withdraw", async (Guid id, ClaimsPrincipal u, GovernanceService svc) => Done(await svc.WithdrawAsync(id, Me(u), Can(u, Permissions.GovManage)))).RequireAuthorization(Permissions.GovRequestAny);
    }

    private static void MapReturns(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/returns").RequireModule(ReturnsModule.Id);
        var any = Permissions.RetAny;
        g.MapGet("/formats", () => Results.Ok(ReturnsService.Formats.Select(f => new
        {
            f.Id,
            f.Country,
            f.Name,
            f.Note,
            f.Delimiter,
            fields = f.Fields.Select(x => new { x.Name, x.Required, x.Help }),
        }))).RequireAuthorization(any);
        g.MapGet("/", async (ReturnsService svc) => Results.Ok((await svc.ListAsync()).Select(r => new
        {
            r.Id,
            r.Format,
            from = r.FromDay,
            to = r.ToDay,
            r.Status,
            r.Records,
            r.ProblemCount,
            r.Problems,
            r.CreatedAt,
            r.CreatedBy,
            r.SubmittedAt,
            r.SubmittedBy,
            r.Reference,
        }))).RequireAuthorization(any);
        g.MapPost("/", async (ReturnBody b, ClaimsPrincipal u, ReturnsService svc, IReportData data, CancellationToken ct) =>
        {
            var ds = data.Datasets.FirstOrDefault(d => string.Equals(d.Id, ReturnsService.AdmissionsDataset, StringComparison.Ordinal));
            List<object?[]>? rows = null;
            var left = 0;
            if (ds is not null && b.To >= b.From && b.To.DayNumber - b.From.DayNumber <= 400)
            {
                var di = ds.IndexOf("discharged");
                var ti = ds.IndexOf("test");
                var all = (await data.LoadAsync(ds.Id, b.From, b.To, ct)).Where(r => r[di] is DateOnly d && d >= b.From && d <= b.To).ToList();
                rows = all.Where(r => !string.Equals(r[ti] as string, "Yes", StringComparison.Ordinal)).ToList();
                left = all.Count - rows.Count;
            }
            var (ret, e) = await svc.CreateAsync(b.Format, b.From, b.To, ds, rows, Me(u), ct);
            return ret is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { ret.Id, ret.Status, ret.Records, ret.ProblemCount, testPatientsLeftOut = left });
        }).RequireAuthorization(Permissions.RetPrepare);
        g.MapPost("/{id:guid}/download", async (Guid id, DownloadBody b, ClaimsPrincipal u, ReturnsService svc, SecureExportService export) =>
            await svc.GetAsync(id) is { } r
                ? await export.ExportAsync(b.Export, "BrightPAS-return", [new($"{r.Format}-{r.FromDay:yyyyMMdd}-{r.ToDay:yyyyMMdd}.{(r.Format.StartsWith("AU", StringComparison.Ordinal) ? "txt" : "csv")}", Encoding.UTF8.GetBytes(r.FileText))], Me(u), "GovernmentReturn", null)
                : Results.NotFound()).RequireAuthorization(Permissions.RetPrepare);
        g.MapPost("/{id:guid}/submitted", async (Guid id, SubmitBody b, ClaimsPrincipal u, ReturnsService svc) => Done(await svc.MarkSubmittedAsync(id, b.Reference, Me(u)))).RequireAuthorization(Permissions.RetSubmit);
        g.MapPost("/{id:guid}/withdraw", async (Guid id, ReturnsService svc) => Done(await svc.WithdrawAsync(id))).RequireAuthorization(Permissions.RetPrepare);
    }
}
