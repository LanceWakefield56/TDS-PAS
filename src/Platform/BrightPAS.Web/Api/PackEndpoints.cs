using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Identity;
using BrightPAS.Modules.Packs;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Surgical and clinic packs (0.72.0, ADR 0089): /api/packs. One licence; each pack can be turned off.</summary>
public static class PackEndpoints
{
    /// <summary>Request body for POST /api/packs/settings/{pack}.</summary>
    public sealed record SettingBody(bool IsOn);

    public static void MapPackEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/packs").RequireModule(PacksModule.Id);
        var any = Permissions.PacksAny;
        g.MapGet("/catalogue", async (PackService svc) => Results.Ok(await svc.CatalogueAsync())).RequireAuthorization(any);
        g.MapGet("/patients/{id:guid}", async (Guid id, string? pack, PackService svc) => Results.Ok(await svc.ForPatientAsync(id, pack))).RequireAuthorization(any);
        g.MapGet("/recent/{pack}", async (string pack, int? days, PackService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.RecentAsync(pack, days ?? 14);
            var ids = rows.Select(r => r.PatientId).Distinct().ToList();
            var names = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}");
            return Results.Ok(rows.Select(r => new { r.Id, r.PatientId, Patient = names.GetValueOrDefault(r.PatientId, "?"), r.Pack, r.Form, r.Score, r.Result, r.Warnings, r.Note, r.At, r.By }));
        }).RequireAuthorization(any);
        g.MapPost("/records", async (PackInput r, ClaimsPrincipal u, PackService svc) =>
        {
            var (s, e) = await svc.SaveAsync(r, u.Identity!.Name!);
            return s is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { s.Id, s.Form, s.Score, s.Result, s.Warnings });
        }).RequireAuthorization(Permissions.PacksRecord);
        g.MapPost("/settings/{pack}", async (string pack, SettingBody b, ClaimsPrincipal u, PackService svc) =>
        {
            var e = await svc.SetAsync(pack, b.IsOn, u.Identity!.Name!);
            return e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
        }).RequireAuthorization(Permissions.PacksManage);
    }
}
