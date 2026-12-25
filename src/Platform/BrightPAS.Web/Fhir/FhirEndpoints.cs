using System.Security.Claims;
using System.Text.Json.Nodes;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;

namespace BrightPAS.Web.Fhir;

/// <summary>FHIR R4 + SMART Backend Services endpoints (0.47.0). /fhir/r4 is for other systems on the staff network only – never on the patient gateway.</summary>
public static class FhirEndpoints
{
    private static string BaseUrl(HttpRequest r) => $"{r.Scheme}://{r.Host}{r.PathBase}/fhir/r4";

    private static IResult Fhir(JsonNode body, int status = 200) => Results.Text(body.ToJsonString(), FhirServer.FhirJson, System.Text.Encoding.UTF8, status);

    public static void MapFhirEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/fhir/r4").AllowAnonymous().RequireRateLimiting("fhir");
        var off = Fhir(FhirServer.Outcome("not-found", "The FHIR API is switched off (Administration › FHIR access)."), 404);

        g.MapGet("/metadata", async (HttpRequest r, FhirServer fhir) => await fhir.EnabledAsync() ? Fhir(fhir.Capability(BaseUrl(r))) : off);
        g.MapGet("/.well-known/smart-configuration", async (HttpRequest r, FhirServer fhir) =>
            await fhir.EnabledAsync() ? Results.Json(FhirServer.SmartConfiguration(BaseUrl(r))) : off);
        g.MapPost("/auth/token", async (HttpRequest r, FhirServer fhir) =>
        {
            if (!await fhir.EnabledAsync()) return off;
            if (!r.HasFormContentType) return Results.Json(new { error = "invalid_request", error_description = "Send application/x-www-form-urlencoded." }, statusCode: 400);
            var res = await fhir.TokenAsync(await r.ReadFormAsync(), r.Headers.Authorization.ToString() is { Length: > 0 } a ? a : null, BaseUrl(r) + "/auth/token");
            r.HttpContext.Response.Headers.CacheControl = "no-store";
            return Results.Text(res.Body.ToJsonString(), "application/json", System.Text.Encoding.UTF8, res.Status);
        }).DisableAntiforgery();

        g.MapGet("/{type}", async (string type, HttpRequest r, FhirServer fhir) =>
        {
            var (who, refused) = await CheckAsync(type, r, fhir);
            if (who is null) return refused!;
            var q = r.Query.Where(kv => kv.Key is not ("_format")).ToDictionary(kv => kv.Key, kv => kv.Value.ToString(), StringComparer.Ordinal);
            return Fhir(await fhir.SearchAsync(who, type, q, BaseUrl(r) + "/" + type + r.QueryString));
        });
        g.MapGet("/{type}/{id}", async (string type, string id, HttpRequest r, FhirServer fhir) =>
        {
            var (who, refused) = await CheckAsync(type, r, fhir);
            if (who is null) return refused!;
            var res = Guid.TryParse(id, out var gid) ? await fhir.ReadAsync(who, type, gid) : null;
            return res is null ? Fhir(FhirServer.Outcome("not-found", $"{type}/{id} was not found."), 404) : Fhir(res);
        });

        var admin = app.MapGroup("/api/admin/fhir").RequireAuthorization(Permissions.OrganisationManage);
        admin.MapGet("/", async (FhirServer fhir, HttpRequest r) => Results.Ok(new
        {
            enabled = await fhir.EnabledAsync(),
            baseUrl = BaseUrl(r),
            resources = fhir.Offered,
            clients = (await fhir.ClientsAsync()).Select(c => new { c.Id, c.Name, c.ClientId, c.Scopes, c.IsActive, c.CreatedAt, c.CreatedBy, c.LastUsedAt, auth = c.PublicKeyPem is null ? "secret" : "key" }),
        }));
        admin.MapPut("/enabled", async (EnabledEdit e, ClaimsPrincipal u, SettingsService settings) =>
        {
            await settings.SetAsync(FhirServer.EnabledKey, e.Enabled ? "on" : "off", u.Identity!.Name!);
            return Results.Ok();
        });
        admin.MapPost("/clients", async (FhirServer.ClientEdit e, ClaimsPrincipal u, FhirServer fhir) =>
        {
            var (c, secret, errors) = await fhir.AddClientAsync(e, u.Identity!.Name!);
            return c is null ? Results.BadRequest(new { errors }) : Results.Ok(new { c.Id, c.ClientId, secret });
        });
        admin.MapPost("/clients/{id:guid}/off", async (Guid id, ClaimsPrincipal u, FhirServer fhir) =>
            await fhir.SwitchOffAsync(id, u.Identity!.Name!) is { } err ? Results.BadRequest(new { errors = new[] { err } }) : Results.Ok());
    }

    /// <summary>Request body for PUT /api/admin/fhir/enabled.</summary>
    public sealed record EnabledEdit(bool Enabled);

    private static async Task<(FhirServer.Caller? Who, IResult? Refused)> CheckAsync(string type, HttpRequest r, FhirServer fhir)
    {
        if (!await fhir.EnabledAsync()) return (null, Fhir(FhirServer.Outcome("not-found", "The FHIR API is switched off (Administration › FHIR access)."), 404));
        var who = await fhir.CallerAsync(r.Headers.Authorization.ToString());
        if (who is null)
        {
            r.HttpContext.Response.Headers.WWWAuthenticate = "Bearer";
            return (null, Fhir(FhirServer.Outcome("login", "A valid access token is needed (SMART Backend Services, /fhir/r4/auth/token)."), 401));
        }
        if (!fhir.Offered.Contains(type)) return (null, Fhir(FhirServer.Outcome("not-supported", $"{type} is not offered by this server."), 404));
        if (!who.May(type)) return (null, Fhir(FhirServer.Outcome("forbidden", $"The token's scopes do not include {type}."), 403));
        return (who, null);
    }
}
