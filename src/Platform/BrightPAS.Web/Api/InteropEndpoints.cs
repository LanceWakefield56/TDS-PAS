using System.Security.Claims;
using System.Text;
using BrightPAS.Identity;
using BrightPAS.Modules.Interop;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Interoperability (0.75.0, ADR 0092): /api/exchange, /api/terminology and /api/openehr. Each is its own licence.</summary>
public static class InteropEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/exchange/shares.</summary>
    public sealed record ShareBody(Guid PatientId, ShareKind Kind);
    /// <summary>Request body for POST /api/exchange/patients/{id:guid}/optout.</summary>
    public sealed record OptOutBody(bool OptOut, string? Reason);
    /// <summary>Request body for POST /api/exchange/inbox.</summary>
    public sealed record ReceiveBody(string? Json, string? Source, Guid? PatientId);
    /// <summary>Request body for POST /api/exchange/inbox/{id:guid}/review.</summary>
    public sealed record ReviewBody(bool Accept, Guid? PatientId, string? Note);
    /// <summary>Request body for POST /api/exchange/shares/{id:guid}/download and POST /api/openehr/compositions/{id:guid}/download.</summary>
    public sealed record DownloadBody(ExportOptions? Export);
    /// <summary>Request body for POST /api/terminology/systems/{code}/import.</summary>
    public sealed record ImportBody(string? Text);
    /// <summary>Request body for POST /api/openehr/compositions.</summary>
    public sealed record ComposeBody(Guid PatientId, string? Template);

    public static void MapInteropEndpoints(this IEndpointRouteBuilder app)
    {
        MapExchange(app);
        MapTerminology(app);
        MapOpenEhr(app);
    }

    private static void MapExchange(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/exchange").RequireModule(ExchangeModule.Id);
        var any = Permissions.XchgAny;
        g.MapGet("/settings", async (ExchangeService svc) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new { s.Network, networkName = ExchangeService.NetworkName(s.Network), s.Endpoint, s.Enabled, s.UpdatedAt, s.UpdatedBy });
        }).RequireAuthorization(any);
        g.MapPut("/settings", async (ExchangeSettingsInput r, ClaimsPrincipal u, ExchangeService svc) => Done(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.XchgManage);
        g.MapGet("/patients/{id:guid}", async (Guid id, ExchangeService svc) =>
            Results.Ok(new { optOut = await svc.OptOutAsync(id), shares = await svc.SharesAsync(id) })).RequireAuthorization(any);
        g.MapPost("/patients/{id:guid}/optout", async (Guid id, OptOutBody b, ClaimsPrincipal u, ExchangeService svc) => Done(await svc.SetOptOutAsync(id, b.OptOut, b.Reason, Me(u)))).RequireAuthorization(Permissions.XchgShare);
        g.MapGet("/shares", async (ExchangeService svc) => Results.Ok(await svc.SharesAsync(null))).RequireAuthorization(any);
        g.MapPost("/shares", async (ShareBody b, ClaimsPrincipal u, InteropLinks links) =>
        {
            var (s, e) = await links.CreateShareAsync(b.PatientId, b.Kind, Me(u));
            return s is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { s.Id });
        }).RequireAuthorization(Permissions.XchgShare);
        g.MapPost("/shares/{id:guid}/send", async (Guid id, InteropLinks links) => Done(await links.TrySendShareAsync(id))).RequireAuthorization(Permissions.XchgShare);
        g.MapPost("/shares/{id:guid}/withdraw", async (Guid id, ClaimsPrincipal u, ExchangeService svc) => Done(await svc.WithdrawAsync(id, Me(u)))).RequireAuthorization(Permissions.XchgShare);
        g.MapPost("/shares/{id:guid}/download", async (Guid id, DownloadBody b, ClaimsPrincipal u, ExchangeService svc, SecureExportService export) =>
            await svc.ShareAsync(id) is { } s
                ? await export.ExportAsync(b.Export, "BrightPAS-summary", [new($"summary-{s.CreatedAt:yyyyMMdd}.json", Encoding.UTF8.GetBytes(s.Document))], Me(u), "ExchangeShare", s.PatientId.ToString())
                : Results.NotFound()).RequireAuthorization(Permissions.XchgShare);
        g.MapGet("/inbox", async (bool? all, ExchangeService svc) => Results.Ok(await svc.InboxAsync(all == true))).RequireAuthorization(any);
        g.MapPost("/inbox", async (ReceiveBody b, ClaimsPrincipal u, ExchangeService svc) =>
        {
            var (x, e) = await svc.ReceiveAsync(b.Json ?? "", b.Source ?? "", b.PatientId, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id, x.MatchedBy, matched = x.PatientId is not null });
        }).RequireAuthorization(Permissions.XchgReceive);
        g.MapPost("/inbox/{id:guid}/review", async (Guid id, ReviewBody b, ClaimsPrincipal u, ExchangeService svc) => Done(await svc.ReviewAsync(id, b.Accept, b.PatientId, b.Note, Me(u)))).RequireAuthorization(Permissions.XchgReceive);
    }

    private static void MapTerminology(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/terminology").RequireModule(TerminologyModule.Id);
        var any = Permissions.TermAny;
        g.MapGet("/systems", async (TerminologyService svc) =>
            Results.Ok((await svc.SystemsAsync()).Select(x => new { system = x.System, concepts = x.Concepts }))).RequireAuthorization(any);
        g.MapPost("/systems", async (SystemInput r, ClaimsPrincipal u, TerminologyService svc) =>
        {
            var (s, e) = await svc.SaveSystemAsync(r, Me(u));
            return s is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { s.Id });
        }).RequireAuthorization(Permissions.TermManage);
        g.MapPost("/systems/{code}/import", async (string code, ImportBody b, ClaimsPrincipal u, TerminologyService svc) =>
        {
            var r = await svc.ImportConceptsAsync(code, b.Text ?? "", Me(u));
            return r.Errors.Count > 0 ? Results.BadRequest(new { errors = r.Errors }) : Results.Ok(new { r.Added, r.Updated });
        }).RequireAuthorization(Permissions.TermManage);
        g.MapGet("/search", async (string? system, string? text, TerminologyService svc) => Results.Ok(await svc.SearchAsync(system, text ?? ""))).RequireAuthorization(any);
        g.MapGet("/lookup", async (string system, string code, TerminologyService svc) => await svc.LookupAsync(system, code) is { } r ? Results.Ok(r) : Results.NotFound()).RequireAuthorization(any);
        g.MapGet("/validate", async (string system, string code, string? valueSet, TerminologyService svc) => Results.Ok(await svc.ValidateAsync(system, code, valueSet))).RequireAuthorization(any);
        g.MapGet("/translate", async (string system, string code, string target, TerminologyService svc) => Results.Ok(await svc.TranslateAsync(system, code, target))).RequireAuthorization(any);
        g.MapPost("/maps", async (MapInput r, TerminologyService svc) => Done(await svc.AddMapAsync(r))).RequireAuthorization(Permissions.TermManage);
        g.MapGet("/valuesets", async (TerminologyService svc) =>
            Results.Ok((await svc.ValueSetsAsync()).Select(x => new { valueSet = x.Set, members = x.Members }))).RequireAuthorization(any);
        g.MapGet("/valuesets/expand", async (string name, TerminologyService svc) => Results.Ok(await svc.ExpandAsync(name))).RequireAuthorization(any);
        g.MapPost("/valuesets", async (ValueSetInput r, ClaimsPrincipal u, TerminologyService svc) =>
        {
            var (v, e) = await svc.SaveValueSetAsync(r, Me(u));
            return v is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { v.Id });
        }).RequireAuthorization(Permissions.TermManage);
    }

    private static void MapOpenEhr(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/openehr").RequireModule(OpenEhrModule.Id);
        var any = Permissions.EhrAny;
        g.MapGet("/settings", async (OpenEhrService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(any);
        g.MapPut("/settings", async (EhrSettingsInput r, ClaimsPrincipal u, OpenEhrService svc) => Done(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.EhrManage);
        g.MapGet("/templates", () => Results.Ok(OpenEhrService.Templates)).RequireAuthorization(any);
        g.MapGet("/compositions", async (Guid? patient, OpenEhrService svc) =>
            Results.Ok(new { ehr = patient is { } p ? await svc.EhrAsync(p, false) : null, compositions = await svc.CompositionsAsync(patient) })).RequireAuthorization(any);
        g.MapPost("/compositions", async (ComposeBody b, ClaimsPrincipal u, OpenEhrService svc, InteropLinks links) =>
        {
            var (c, e) = b.Template == OpenEhrService.VitalsTemplate ? await links.VitalsAsync(b.PatientId, Me(u))
                : b.Template == OpenEhrService.AllergyTemplate ? await svc.AllergyListAsync(b.PatientId, Me(u)) : (null, ["Choose a template."]);
            if (c is null) return Results.BadRequest(new { errors = e });
            var sendError = await links.TrySendCompositionAsync(c.Id);
            return Results.Ok(new { c.Id, sendError });
        }).RequireAuthorization(Permissions.EhrCompose);
        g.MapPost("/compositions/{id:guid}/send", async (Guid id, InteropLinks links) => Done(await links.TrySendCompositionAsync(id))).RequireAuthorization(Permissions.EhrCompose);
        g.MapPost("/compositions/{id:guid}/download", async (Guid id, DownloadBody b, ClaimsPrincipal u, OpenEhrService svc, SecureExportService export) =>
            await svc.CompositionAsync(id) is { } c
                ? await export.ExportAsync(b.Export, "BrightPAS-openEHR", [new($"composition-{c.CreatedAt:yyyyMMdd-HHmm}.json", Encoding.UTF8.GetBytes(c.Json))], Me(u), "OpenEhrComposition", c.PatientId.ToString())
                : Results.NotFound()).RequireAuthorization(Permissions.EhrCompose);
    }
}
