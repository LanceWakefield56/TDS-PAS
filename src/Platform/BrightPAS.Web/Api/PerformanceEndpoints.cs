using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Insight;
using BrightPAS.Modules.Performance;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Quality and costing (0.77.0, ADR 0094): /api/dataquality, /api/benchmarking, /api/costing, /api/registries and /api/pophealth. Each is its own licence.</summary>
public static class PerformanceEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static bool Can(ClaimsPrincipal u, string p) => u.HasClaim(Permissions.ClaimType, p);
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/dataquality/run, POST /api/costing/runs and others.</summary>
    public sealed record RangeBody(DateOnly From, DateOnly To);
    /// <summary>Request body for POST /api/benchmarking/import.</summary>
    public sealed record TextBody(string? Text);
    /// <summary>Request body for PUT /api/registries/{id:guid}.</summary>
    public sealed record AnswersBody(Dictionary<string, string>? Answers);
    /// <summary>Request body for POST /api/registries/{id:guid}/exclude.</summary>
    public sealed record ReasonBody(string? Reason);
    /// <summary>Request body for POST /api/registries/batches/{batch}/download and POST /api/pophealth/outreach/{id:guid}/download.</summary>
    public sealed record DownloadBody(ExportOptions? Export);
    /// <summary>Request body for POST /api/pophealth/done.</summary>
    public sealed record DoneBody(Guid PatientId, string? Programme, DateOnly Day, string? Where);
    /// <summary>Request body for POST /api/pophealth/needs.</summary>
    public sealed record NeedBody(Guid PatientId, string? Need, string? Notes);
    /// <summary>Request body for PUT /api/pophealth/needs/{id:guid}.</summary>
    public sealed record NeedUpdateBody(NeedStatus Status, string? ReferredTo, string? Notes);
    /// <summary>Request body for POST /api/pophealth/outreach.</summary>
    public sealed record OutreachBody(string? Name, string? Programme, string? From, int? Ahead);
    /// <summary>Request body for PUT /api/pophealth/outreach/items/{id:guid}.</summary>
    public sealed record ItemBody(OutreachStatus Status, string? Notes);

    private static string? CheckRange(RangeBody b) => b.To < b.From || b.To.DayNumber - b.From.DayNumber > 3660 ? "Pick a range of up to 10 years, start before end." : null;

    public static void MapPerformanceEndpoints(this IEndpointRouteBuilder app)
    {
        var dq = app.MapGroup("/api/dataquality").RequireModule(DataQualityModule.Id);
        dq.MapGet("/", async (Guid? run, ClaimsPrincipal u, DataQualityService svc) =>
        {
            var runs = await svc.RunsAsync();
            var id = run ?? (runs.Count > 0 ? runs[0].Id : null);
            var results = id is { } r ? await svc.ResultsAsync(r) : [];
            var examples = Can(u, Permissions.DqManage);
            return Results.Ok(new
            {
                runs,
                current = id,
                results = results.Select(x => new { x.Dataset, x.Rule, x.Name, x.Kind, x.Checked, x.Failed, x.Score, examples = examples ? x.Examples : null }),
                datasets = results.GroupBy(x => x.Dataset).Select(g => new
                {
                    dataset = g.Key,
                    name = ReportDatasets.Find(g.Key)?.Name ?? g.Key,
                    @checked = g.Sum(x => x.Checked),
                    failed = g.Sum(x => x.Failed),
                    score = g.Sum(x => x.Checked) == 0 ? 100m : Math.Round(100m * (g.Sum(x => x.Checked) - g.Sum(x => x.Failed)) / g.Sum(x => x.Checked), 1),
                }),
            });
        }).RequireAuthorization(Permissions.DqAny);
        dq.MapPost("/run", async (RangeBody b, ClaimsPrincipal u, DataQualityService svc, IReportData data, CancellationToken ct) =>
            CheckRange(b) is { } e ? Done(e) : Results.Ok(await svc.RunAsync(data, b.From, b.To, Me(u), ct))).RequireAuthorization(Permissions.DqManage);

        var bench = app.MapGroup("/api/benchmarking").RequireModule(BenchmarkingModule.Id);
        bench.MapGet("/", async (BenchmarkService svc, PerformanceLinks links, CancellationToken ct) =>
        {
            var list = await svc.ListAsync(ct);
            var names = links.Indicators.ToDictionary(i => i.Key, i => i.Name, StringComparer.Ordinal);
            var rows = new List<object>();
            var ours = new Dictionary<(string, DateOnly, DateOnly), (decimal? Value, int Cases)>();
            foreach (var x in list)
            {
                if (!ours.TryGetValue((x.Indicator, x.FromDay, x.ToDay), out var o)) ours[(x.Indicator, x.FromDay, x.ToDay)] = o = await links.OursAsync(x.Indicator, x.FromDay, x.ToDay, ct);
                rows.Add(new
                {
                    x.Id,
                    x.Indicator,
                    name = names.GetValueOrDefault(x.Indicator, x.Indicator),
                    x.PeerGroup,
                    from = x.FromDay,
                    to = x.ToDay,
                    peer = x.Value,
                    better = x.Better.ToString(),
                    x.Source,
                    x.IsDemo,
                    ours = o.Value,
                    cases = o.Cases,
                    verdict = BenchmarkService.Verdict(o.Value, x),
                });
            }
            return Results.Ok(new { indicators = links.Indicators.Select(i => new { key = i.Key, name = i.Name }), rows });
        }).RequireAuthorization(Permissions.BenchAny);
        bench.MapPost("/import", async (TextBody b, ClaimsPrincipal u, BenchmarkService svc, PerformanceLinks links) =>
        {
            var r = await svc.ImportAsync(b.Text ?? "", links.Indicators.Select(i => i.Key).ToList(), Me(u));
            return r.Errors.Count > 0 ? Results.BadRequest(new { errors = r.Errors }) : Results.Ok(r);
        }).RequireAuthorization(Permissions.BenchManage);
        bench.MapDelete("/{id:guid}", async (Guid id, BenchmarkService svc) => Done(await svc.DeleteAsync(id))).RequireAuthorization(Permissions.BenchManage);

        var cost = app.MapGroup("/api/costing").RequireModule(CostingModule.Id);
        cost.MapGet("/rates", async (CostingService svc) => Results.Ok((await svc.RatesAsync()).Select(r => new { r.Id, r.Code, r.Name, driver = r.Driver.ToString(), driverName = CostingService.DriverName(r.Driver), r.Rate, r.Pool, r.Active }))).RequireAuthorization(Permissions.CostAny);
        cost.MapPost("/rates", async (RateInput r, ClaimsPrincipal u, CostingService svc) => Done(await svc.SaveRateAsync(r, Me(u)))).RequireAuthorization(Permissions.CostManage);
        cost.MapGet("/runs", async (CostingService svc) => Results.Ok(await svc.RunsAsync())).RequireAuthorization(Permissions.CostAny);
        cost.MapPost("/runs", async (RangeBody b, ClaimsPrincipal u, CostingService svc, PerformanceLinks links, CancellationToken ct) =>
            CheckRange(b) is { } e ? Done(e) : Results.Ok(await svc.RunAsync(b.From, b.To, await links.CostEventsAsync(b.From, b.To, ct), Me(u), ct))).RequireAuthorization(Permissions.CostManage);
        cost.MapGet("/runs/{id:guid}", async (Guid id, CostingService svc) => Results.Ok(new
        {
            summary = (await svc.SummaryAsync(id)).Select(x => new { kind = x.Kind.ToString(), x.Label, x.Events, x.Cost, x.Revenue, margin = x.Revenue - x.Cost }),
            results = (await svc.ResultsAsync(id)).Select(r => new { r.Id, kind = r.Kind.ToString(), r.Reference, r.Day, r.Label, r.Lines, r.Cost, r.Revenue }),
        })).RequireAuthorization(Permissions.CostAny);

        var reg = app.MapGroup("/api/registries").RequireModule(RegistriesModule.Id);
        reg.MapGet("/", async (string? registry, RegistryService svc, PerformanceLinks links, CancellationToken ct) =>
        {
            var list = await svc.ListAsync(string.IsNullOrEmpty(registry) ? null : registry, ct);
            var people = await links.PatientsAsync(list.Select(s => s.PatientId), ct);
            return Results.Ok(new
            {
                registries = RegistryService.Registries.Select(r => new { r.Id, r.Name, r.Note, keywords = r.Keywords, fields = r.Fields.Select(f => new { f.Key, f.Label, f.Type, f.Options, f.Required, f.Min, f.Max }) }),
                cases = list.Select(s => new
                {
                    s.Id,
                    s.Registry,
                    s.PatientId,
                    patient = people.TryGetValue(s.PatientId, out var p) ? $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames} ({p.Mrn})" : "–",
                    s.Procedure,
                    s.OperationDate,
                    status = s.Status.ToString(),
                    answers = RegistryService.Answers(s),
                    s.Problems,
                    s.ExcludedReason,
                    s.Batch,
                    s.SentAt,
                }),
                batches = (await svc.BatchesAsync(ct)).Select(x => new { batch = x.Batch, registry = x.Registry, count = x.Count, sentAt = x.SentAt, sentBy = x.SentBy }),
            });
        }).RequireAuthorization(Permissions.RegAny);
        reg.MapPost("/find", async (RangeBody b, ClaimsPrincipal u, RegistryService svc, PerformanceLinks links, CancellationToken ct) =>
            CheckRange(b) is { } e ? Done(e) : Results.Ok(new { added = await svc.FindAsync(await links.RegistryCasesAsync(b.From, b.To, ct), Me(u), ct) })).RequireAuthorization(Permissions.RegRecord);
        reg.MapPut("/{id:guid}", async (Guid id, AnswersBody b, ClaimsPrincipal u, RegistryService svc) =>
        {
            var (s, e) = await svc.SaveAsync(id, b.Answers ?? [], Me(u));
            return s is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { status = s.Status.ToString(), s.Problems });
        }).RequireAuthorization(Permissions.RegRecord);
        reg.MapPost("/{id:guid}/exclude", async (Guid id, ReasonBody b, ClaimsPrincipal u, RegistryService svc) => Done(await svc.ExcludeAsync(id, b.Reason, Me(u)))).RequireAuthorization(Permissions.RegRecord);
        reg.MapPost("/send/{registry}", async (string registry, ClaimsPrincipal u, RegistryService svc) =>
            await svc.BatchAsync(registry, Me(u)) is { } r ? Results.Ok(new { batch = r.Batch, count = r.Count }) : Done("Nothing is ready to send for that registry.")).RequireAuthorization(Permissions.RegSend);
        reg.MapPost("/batches/{batch}/download", async (string batch, DownloadBody b, ClaimsPrincipal u, RegistryService svc, PerformanceLinks links, SecureExportService export, CancellationToken ct) =>
        {
            var people = await links.PatientsAsync((await svc.ListAsync(null, ct)).Where(s => s.Batch == batch).Select(s => s.PatientId), ct);
            var csv = await svc.BatchFileAsync(batch, id => people.TryGetValue(id, out var p) ? new PatientIds(p.Mrn, p.Nhi, p.DateOfBirth, p.Sex.ToString()) : null, ct);
            return csv is null ? Results.NotFound() : await export.ExportAsync(b.Export, "BrightPAS-registry", [new($"{batch}.csv", Encoding.UTF8.GetBytes(csv))], Me(u), "RegistryBatch", null, ct);
        }).RequireAuthorization(Permissions.RegSend);
        // ---------------------------------------------------------------- population health
        var pop = app.MapGroup("/api/pophealth").RequireModule(PopulationHealthModule.Id);
        pop.MapGet("/programmes", async (PopulationHealthService svc, CancellationToken ct) =>
            Results.Ok(new { programmes = await svc.ProgrammesAsync(ct), kinds = Enum.GetNames<ProgrammeKind>(), needs = PopulationHealthService.Needs })).RequireAuthorization(Permissions.PopAny);
        pop.MapPost("/programmes", async (ProgrammeInput b, ClaimsPrincipal u, PopulationHealthService svc, CancellationToken ct) =>
        {
            var (p, e) = await svc.SaveProgrammeAsync(b, Me(u), ct);
            return p is null ? Results.BadRequest(new { errors = e }) : Results.Ok(p);
        }).RequireAuthorization(Permissions.PopManage);
        pop.MapPost("/programmes/starter", async (ClaimsPrincipal u, PopulationHealthService svc, CancellationToken ct) => Results.Ok(new { added = await svc.LoadStarterAsync(Me(u), ct) }))
            .RequireAuthorization(Permissions.PopManage);
        pop.MapGet("/overdue", async (string? programme, int? ahead, PopulationHealthService svc, PopulationLinks links, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(programme)) return Done("Choose the programme.");
            var rows = await svc.OverdueAsync(programme.Trim().ToUpperInvariant(), await links.PeopleAsync(ct), await links.EventsAsync(ct), Math.Clamp(ahead ?? 0, 0, 365), ct);
            return Results.Ok(rows.Take(2000));
        }).RequireAuthorization(Permissions.PopAny);
        pop.MapGet("/risk", async (int? top, PopulationHealthService svc, PopulationLinks links, CancellationToken ct) =>
            Results.Ok(await svc.RiskAsync(await links.PeopleAsync(ct), await links.EventsAsync(ct), await links.UseAsync(ct), top ?? 200, ct))).RequireAuthorization(Permissions.PopAny);
        pop.MapPost("/done", async (DoneBody b, ClaimsPrincipal u, PopulationHealthService svc, CancellationToken ct) =>
            Done(await svc.RecordDoneAsync(b.PatientId, b.Programme, b.Day, b.Where, Me(u), ct))).RequireAuthorization(Permissions.PopOutreach);
        pop.MapGet("/needs", async (Guid? patientId, bool? open, PopulationHealthService svc, PopulationLinks links, CancellationToken ct) =>
        {
            var list = await svc.NeedsAsync(patientId, open ?? true, ct);
            var people = (await links.PeopleAsync(ct)).ToDictionary(p => p.Id);
            return Results.Ok(list.Select(n => new { n.Id, n.PatientId, patient = people.TryGetValue(n.PatientId, out var p) ? $"{p.Name} ({p.Mrn})" : "–", n.Need, status = n.Status.ToString(), n.ReferredTo, n.Notes, n.CreatedAt, n.CreatedBy, n.UpdatedAt }));
        }).RequireAuthorization(Permissions.PopAny);
        pop.MapPost("/needs", async (NeedBody b, ClaimsPrincipal u, PopulationHealthService svc, CancellationToken ct) =>
        {
            var (n, e) = await svc.AddNeedAsync(b.PatientId, b.Need, b.Notes, Me(u), ct);
            return n is null ? Done(e) : Results.Ok(new { n.Id });
        }).RequireAuthorization(Permissions.PopOutreach);
        pop.MapPut("/needs/{id:guid}", async (Guid id, NeedUpdateBody b, ClaimsPrincipal u, PopulationHealthService svc, CancellationToken ct) =>
            Done(await svc.UpdateNeedAsync(id, b.Status, b.ReferredTo, b.Notes, Me(u), ct))).RequireAuthorization(Permissions.PopOutreach);
        pop.MapGet("/outreach", async (PopulationHealthService svc, CancellationToken ct) =>
            Results.Ok((await svc.ListsAsync(ct)).Select(x => new { x.List.Id, x.List.Name, x.List.Programme, x.List.CreatedAt, x.List.CreatedBy, total = x.Total, open = x.Open }))).RequireAuthorization(Permissions.PopAny);
        pop.MapPost("/outreach", async (OutreachBody b, ClaimsPrincipal u, PopulationHealthService svc, PopulationLinks links, CancellationToken ct) =>
        {
            IReadOnlyList<(Guid, string)> who;
            if (string.Equals(b.From, "risk", StringComparison.Ordinal))
                who = (await svc.RiskAsync(await links.PeopleAsync(ct), await links.EventsAsync(ct), await links.UseAsync(ct), 1000, ct))
                    .Where(r => r.Level == "High").Select(r => (r.PatientId, $"High risk ({r.Score})")).ToList();
            else if (!string.IsNullOrWhiteSpace(b.Programme))
                who = (await svc.OverdueAsync(b.Programme.Trim().ToUpperInvariant(), await links.PeopleAsync(ct), await links.EventsAsync(ct), Math.Clamp(b.Ahead ?? 0, 0, 365), ct))
                    .Select(r => (r.PatientId, $"{b.Programme.Trim().ToUpperInvariant()} due {r.Due:dd/MM/yyyy}")).ToList();
            else return Done("Choose a programme or the high-risk list.");
            var (l, e) = await svc.CreateListAsync(b.Name, b.Programme, who, Me(u), ct);
            return l is null ? Done(e) : Results.Ok(new { l.Id, count = l.Items.Count });
        }).RequireAuthorization(Permissions.PopOutreach);
        pop.MapGet("/outreach/{id:guid}", async (Guid id, PopulationHealthService svc, PopulationLinks links, CancellationToken ct) =>
        {
            var l = await svc.ListAsync(id, ct);
            if (l is null) return Results.NotFound();
            var people = (await links.PeopleAsync(ct)).ToDictionary(p => p.Id);
            return Results.Ok(new
            {
                l.Id,
                l.Name,
                l.Programme,
                l.CreatedAt,
                l.CreatedBy,
                items = l.Items.Select(i => new
                {
                    i.Id,
                    i.PatientId,
                    patient = people.TryGetValue(i.PatientId, out var p) ? $"{p.Name} ({p.Mrn})" : "–",
                    phone = p?.Phone,
                    isTest = p?.IsTest ?? false,
                    i.Reason,
                    status = i.Status.ToString(),
                    i.Attempts,
                    i.Notes,
                    i.UpdatedAt,
                    i.UpdatedBy,
                }).OrderBy(i => i.patient, StringComparer.Ordinal),
            });
        }).RequireAuthorization(Permissions.PopAny);
        pop.MapPut("/outreach/items/{id:guid}", async (Guid id, ItemBody b, ClaimsPrincipal u, PopulationHealthService svc, CancellationToken ct) =>
            Done(await svc.UpdateItemAsync(id, b.Status, b.Notes, Me(u), ct))).RequireAuthorization(Permissions.PopOutreach);
        pop.MapPost("/outreach/{id:guid}/download", async (Guid id, DownloadBody b, ClaimsPrincipal u, PopulationHealthService svc, PopulationLinks links, SecureExportService export, CancellationToken ct) =>
        {
            var l = await svc.ListAsync(id, ct);
            if (l is null) return Results.NotFound();
            var csv = PopulationHealthService.ListFile(l, (await links.PeopleAsync(ct)).ToDictionary(p => p.Id));
            return await export.ExportAsync(b.Export, "BrightPAS-outreach", [new("outreach.csv", Encoding.UTF8.GetBytes(csv))], Me(u), "OutreachList", null, ct);
        }).RequireAuthorization(Permissions.PopOutreach);
    }
}
