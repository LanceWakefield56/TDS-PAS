using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BrightHMS.Core.Data;
using BrightHMS.Core.Setup;
using BrightHMS.Identity;
using Microsoft.EntityFrameworkCore;

namespace BrightHMS.Web.Api;

/// <summary>Look and help (0.38.0): theme, text size and tips. A starting look set by an administrator, and each person's own choice.</summary>
public sealed record UiPreferences(string Theme, string TextSize, bool Tips)
{
    public static readonly string[] Themes = ["auto", "light", "dark", "bold"];
    public static readonly string[] TextSizes = ["normal", "large", "larger"];
    public static readonly UiPreferences Default = new("auto", "normal", true);

    public IReadOnlyList<string> Problems()
    {
        var errors = new List<string>();
        if (!Themes.Contains(Theme, StringComparer.Ordinal)) errors.Add("Choose Automatic, Light, Dark or Bold.");
        if (!TextSizes.Contains(TextSize, StringComparer.Ordinal)) errors.Add("Choose Normal, Large or Larger text.");
        return errors;
    }
}

public sealed class UiPreferencesService(SettingsService settings, PasDbContext db)
{
    public const string DefaultsKey = "ui.defaults";
    public const string PersonalPrefix = "ui.user.";

    /// <summary>Settings keys are short, so a person's choice is filed under a hash of their user name (no name stored in the key).</summary>
    public static string PersonalKey(string userName) =>
        PersonalPrefix + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(userName.ToUpperInvariant())))[..32].ToLowerInvariant();

    private static UiPreferences? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var p = JsonSerializer.Deserialize<UiPreferences>(json, JsonSerializerOptions.Web);
            return p is not null && p.Problems().Count == 0 ? p : null;
        }
        catch (JsonException) { return null; }
    }

    public async Task<UiPreferences> DefaultsAsync(CancellationToken ct = default) => Parse(await settings.GetAsync(DefaultsKey, ct)) ?? UiPreferences.Default;

    public async Task<UiPreferences> ForAsync(string userName, CancellationToken ct = default) =>
        Parse(await settings.GetAsync(PersonalKey(userName), ct)) ?? await DefaultsAsync(ct);

    public async Task<IReadOnlyList<string>> SaveOwnAsync(string userName, UiPreferences p, CancellationToken ct = default)
    {
        var errors = p.Problems();
        if (errors.Count == 0) await settings.SetAsync(PersonalKey(userName), JsonSerializer.Serialize(p, JsonSerializerOptions.Web), userName, ct);
        return errors;
    }

    public async Task<IReadOnlyList<string>> SaveDefaultsAsync(UiPreferences p, string user, CancellationToken ct = default)
    {
        var errors = p.Problems();
        if (errors.Count == 0) await settings.SetAsync(DefaultsKey, JsonSerializer.Serialize(p, JsonSerializerOptions.Web), user, ct);
        return errors;
    }

    public Task<int> PersonalCountAsync(CancellationToken ct = default) => db.Settings.CountAsync(s => s.Key.StartsWith(PersonalPrefix), ct);

    public async Task<int> ClearPersonalAsync(string user, BrightHMS.Core.Audit.AuditWriter audit, CancellationToken ct = default)
    {
        var rows = await db.Settings.Where(s => s.Key.StartsWith(PersonalPrefix)).ToListAsync(ct);
        db.Settings.RemoveRange(rows);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "LookReset", "SystemSetting", DefaultsKey, reason: $"{rows.Count} personal look/tips choice(s) cleared", ct: ct);
        return rows.Count;
    }
}

public static class DisplayEndpoints
{
    public static void MapDisplayEndpoints(this IEndpointRouteBuilder app)
    {
        static IResult Errors(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

        // Any signed-in person may change their own look; nothing else.
        app.MapPut("/api/me/preferences", async (UiPreferences p, ClaimsPrincipal u, UiPreferencesService svc) => Errors(await svc.SaveOwnAsync(u.Identity!.Name!, p)))
            .RequireAuthorization();

        var g = app.MapGroup("/api/admin/appearance").RequireAuthorization(Permissions.OrganisationManage);
        g.MapGet("/", async (UiPreferencesService svc) => Results.Ok(new { defaults = await svc.DefaultsAsync(), personalChoices = await svc.PersonalCountAsync() }));
        g.MapPut("/", async (UiPreferences p, ClaimsPrincipal u, UiPreferencesService svc) => Errors(await svc.SaveDefaultsAsync(p, u.Identity!.Name!)));
        g.MapPost("/reset-everyone", async (ClaimsPrincipal u, UiPreferencesService svc, BrightHMS.Core.Audit.AuditWriter audit) =>
            Results.Ok(new { cleared = await svc.ClearPersonalAsync(u.Identity!.Name!, audit) }));
    }
}
