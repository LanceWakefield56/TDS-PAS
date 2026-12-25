using System.Security.Claims;
using BrightPAS.Core.Localisation;
using BrightPAS.Identity;

namespace BrightPAS.Web.Api;

/// <summary>Languages (0.43.0): the organisation's own translations (from a translator) on top of the drafts built into the web app.</summary>
public static class LanguageEndpoints
{
    /// <summary>Request body for PUT /api/admin/languages/{language}.</summary>
    public sealed record SaveTranslations(Dictionary<string, string> Texts);

    public static void MapLanguageEndpoints(this IEndpointRouteBuilder app)
    {
        // Screen words only – no patient or staff information. Public because the sign-in page and patients' pages use them.
        app.MapGet("/api/i18n/{language}", async (string language, TranslationService svc, HttpContext http) =>
        {
            if (!TranslationService.IsLanguage(language)) return Results.NotFound();
            http.Response.Headers.CacheControl = "no-cache";
            return Results.Ok(await svc.ForLanguageAsync(language));
        }).AllowAnonymous().RequireRateLimiting("formats");

        var g = app.MapGroup("/api/admin/languages").RequireAuthorization(Permissions.OrganisationManage);
        g.MapGet("/", async (TranslationService svc) => Results.Ok(new { languages = TranslationService.Languages, counts = await svc.CountsAsync() }));
        g.MapGet("/{language}", async (string language, TranslationService svc) =>
            TranslationService.IsLanguage(language) ? Results.Ok(await svc.ForLanguageAsync(language)) : Results.NotFound());
        g.MapPut("/{language}", async (string language, SaveTranslations body, ClaimsPrincipal u, TranslationService svc) =>
        {
            var (saved, removed, errors) = await svc.SaveAsync(language, body.Texts ?? [], u.Identity!.Name!);
            return errors.Count == 0 ? Results.Ok(new { saved, removed }) : Results.BadRequest(new { errors });
        });
    }
}
