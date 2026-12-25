using System.Security.Claims;
using BrightPAS.Identity;
using BrightPAS.Modules.Empi;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Master patient index (0.62.0, ADR 0079): identities, review list, duplicate scan, cross-reference, systems and settings.</summary>
public static class EmpiEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/empi/import and POST /api/empi/identities/{id:guid}/unlink.</summary>
    public sealed record TextBody(string? Text);
    /// <summary>Request body for POST /api/empi/candidates/{id:guid}/decide.</summary>
    public sealed record DecideBody(bool Same, string? Note);
    /// <summary>Request body for POST /api/empi/identities/{id:guid}/link.</summary>
    public sealed record LinkBody(Guid PatientId);

    public static void MapEmpiEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/empi").RequireModule(EmpiModule.Id);
        var linkers = Permissions.AnyOf(Permissions.EmpiLink, Permissions.EmpiManage);

        g.MapGet("/meta", async (EmpiService svc) => Results.Ok(new { settings = await svc.SettingsAsync(), sources = await svc.SourcesAsync(), max = Matcher.Max }))
            .RequireAuthorization(Permissions.EmpiAny);
        g.MapGet("/identities", async (string? view, string? search, Guid? patientId, EmpiService svc) => Results.Ok(await svc.IdentitiesAsync(view ?? "all", search, patientId)))
            .RequireAuthorization(Permissions.EmpiAny);
        g.MapGet("/candidates", async (bool? open, EmpiService svc) => Results.Ok(await svc.CandidatesAsync(open ?? true))).RequireAuthorization(Permissions.EmpiAny);
        g.MapGet("/stats", async (EmpiService svc) => Results.Ok(await svc.StatsAsync())).RequireAuthorization(Permissions.EmpiAny);
        g.MapGet("/xref", async (string? source, string? id, Guid? patientId, EmpiService svc) =>
        {
            var x = await svc.XrefAsync(source, id, patientId);
            return x is null ? Results.NotFound(new { errors = new[] { "No linked patient for that number." } }) : Results.Ok(x);
        }).RequireAuthorization(Permissions.EmpiAny);

        g.MapPost("/identities", async (IdentityInput r, ClaimsPrincipal u, EmpiService svc) =>
        {
            var x = await svc.ReceiveAsync(r, Me(u));
            return x.Errors.Count > 0 ? Results.BadRequest(new { errors = x.Errors }) : Results.Ok(x);
        }).RequireAuthorization(linkers);
        g.MapPost("/import", async (TextBody r, ClaimsPrincipal u, EmpiService svc) => Results.Ok(await svc.ImportAsync(r.Text ?? "", Me(u)))).RequireAuthorization(linkers);
        g.MapPost("/candidates/{id:guid}/decide", async (Guid id, DecideBody r, ClaimsPrincipal u, EmpiService svc) => Errs(await svc.DecideAsync(id, r.Same, r.Note, Me(u)))).RequireAuthorization(linkers);
        g.MapPost("/identities/{id:guid}/link", async (Guid id, LinkBody r, ClaimsPrincipal u, EmpiService svc) => Errs(await svc.LinkAsync(id, r.PatientId, Me(u)))).RequireAuthorization(linkers);
        g.MapPost("/identities/{id:guid}/unlink", async (Guid id, TextBody r, ClaimsPrincipal u, EmpiService svc) => Errs(await svc.UnlinkAsync(id, r.Text, Me(u)))).RequireAuthorization(linkers);
        g.MapPost("/scan", async (ClaimsPrincipal u, EmpiService svc) => Results.Ok(new { found = await svc.ScanAsync(Me(u)) })).RequireAuthorization(linkers);

        g.MapGet("/sources", async (EmpiService svc) => Results.Ok(await svc.SourcesAsync())).RequireAuthorization(Permissions.EmpiAny);
        g.MapPost("/sources", async (SourceInput r, ClaimsPrincipal u, EmpiService svc) =>
        {
            var (s, errors) = await svc.SaveSourceAsync(r, Me(u));
            return s is null ? Results.BadRequest(new { errors }) : Results.Ok(new { s.Id });
        }).RequireAuthorization(Permissions.EmpiManage);
        g.MapPut("/settings", async (EmpiSettingsInput r, ClaimsPrincipal u, EmpiService svc) => Errs(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.EmpiManage);
    }
}
