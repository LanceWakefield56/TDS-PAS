using System.Security.Claims;
using BrightPAS.Identity;
using BrightPAS.Web.Database;

namespace BrightPAS.Web.Api;

/// <summary>Move the database (0.38.0, ADR 0051): system administrators only.</summary>
public static class DatabaseEndpoints
{
    /// <summary>Request body for POST /api/admin/database/switch.</summary>
    public sealed record SwitchRequest(string? Confirm);

    public static void MapDatabaseEndpoints(this IEndpointRouteBuilder app)
    {
        static IResult Errors(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
        var g = app.MapGroup("/api/admin/database").RequireAuthorization(Permissions.DatabaseMove);

        g.MapGet("/", (DatabaseMoveService svc) => Results.Ok(new { current = svc.CurrentDescription(), provider = svc.CurrentProvider.ToString(), job = svc.Status() }));
        g.MapPost("/test", async (DatabaseTarget t, DatabaseMoveService svc, CancellationToken ct) => await svc.CheckAsync(t, ct) is var c && c.Ok ? Results.Ok(c) : Results.BadRequest(c));
        g.MapPost("/copy", async (DatabaseTarget t, ClaimsPrincipal u, DatabaseMoveService svc, CancellationToken ct) => Errors(await svc.StartAsync(t, u.Identity!.Name!, ct)));
        g.MapPost("/cancel", async (ClaimsPrincipal u, DatabaseMoveService svc) => Errors(await svc.ReleaseAsync(u.Identity!.Name!)));
        g.MapPost("/switch", async (SwitchRequest r, ClaimsPrincipal u, DatabaseMoveService svc, IConfiguration config) =>
            Errors(await svc.SwitchAsync(u.Identity!.Name!, r.Confirm, config.GetValue("Database:RestartAfterSwitch", true))));
    }
}
