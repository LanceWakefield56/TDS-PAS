using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using BrightPAS.Modules.Reminders;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace BrightPAS.Web.Security;

/// <summary>Single sign-on settings for any OpenID Connect provider. The client secret is never returned to the browser.</summary>
public sealed record OidcSettings(bool Enabled, string? ButtonText, string? Issuer, string? ClientId, bool HasSecret, string? PublicUrl, bool TrustProviderMfa, string? Scopes);
/// <summary>Request body for PUT /api/admin/sso/.</summary>
public sealed record OidcSettingsEdit(bool Enabled, string? ButtonText, string? Issuer, string? ClientId, string? ClientSecret, string? PublicUrl, bool TrustProviderMfa, string? Scopes);

/// <summary>
/// 0.48.0 (ADR 0065): single sign-on with any OpenID Connect provider – Okta, Google Workspace, Ping, Keycloak, AD FS, government
/// identity services (e.g. NHS CIS2, which is OIDC) – next to the Microsoft 365 button. Same rules as Microsoft sign-in (ADR 0057):
/// authorisation-code flow with PKCE, ID token checked against the provider's published keys (issuer, audience, nonce, lifetime),
/// never creates accounts (links once by email to one active BrightPAS account), roles only from BrightPAS, BrightPAS's own code still
/// asked unless the administrator accepts the provider's MFA and the token says MFA was done ("amr" contains mfa/otp/hwk/swk or
/// "acr" is set as required). Local sign-in stays for break-glass.
/// </summary>
public sealed class OidcSignInService(SettingsService settings, ISecretProtector secrets, IHttpClientFactory http, BrightPAS.Web.Cluster.DbDistributedCache cache, TimeProvider clock)
{
    public const string Provider = "OIDC";
    public const string EnabledKey = "auth.oidc.enabled";
    public const string ButtonKey = "auth.oidc.button";
    public const string IssuerKey = "auth.oidc.issuer";
    public const string ClientKey = "auth.oidc.clientId";
    public const string SecretKey = "auth.oidc.clientSecret";
    public const string UrlKey = "auth.oidc.publicUrl";
    public const string TrustMfaKey = "auth.oidc.trustMfa";
    public const string ScopesKey = "auth.oidc.scopes";
    public const string CallbackPath = "/api/auth/oidc/callback";
    public const string HttpClientName = "oidc-signin";
    private static readonly string[] MfaMethods = ["mfa", "otp", "hwk", "swk", "sc", "fido", "face", "fpt"];

    public async Task<OidcSettings> GetAsync(CancellationToken ct = default) => new(
        await settings.GetAsync(EnabledKey, ct) == "true",
        await settings.GetAsync(ButtonKey, ct),
        await settings.GetAsync(IssuerKey, ct),
        await settings.GetAsync(ClientKey, ct),
        !string.IsNullOrEmpty(await settings.GetAsync(SecretKey, ct)),
        await settings.GetAsync(UrlKey, ct),
        await settings.GetAsync(TrustMfaKey, ct) == "true",
        await settings.GetAsync(ScopesKey, ct));

    public async Task<IReadOnlyList<string>> SaveAsync(OidcSettingsEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var hasSecret = !string.IsNullOrEmpty(await settings.GetAsync(SecretKey, ct)) || !string.IsNullOrWhiteSpace(e.ClientSecret);
        if (e.Enabled)
        {
            if (string.IsNullOrWhiteSpace(e.ButtonText) || e.ButtonText.Trim().Length > 40) errors.Add("Enter the words for the sign-in button (up to 40 characters), e.g. \"Sign in with Okta\".");
            if (!Uri.TryCreate(e.Issuer?.Trim(), UriKind.Absolute, out var iss) || iss.Scheme != Uri.UriSchemeHttps) errors.Add("Enter the provider's issuer address, starting https:// (BrightPAS reads <issuer>/.well-known/openid-configuration).");
            if (string.IsNullOrWhiteSpace(e.ClientId) || e.ClientId.Trim().Length > 200) errors.Add("Enter the client ID from the provider.");
            if (!hasSecret) errors.Add("Enter the client secret from the provider.");
            if (!Uri.TryCreate(e.PublicUrl?.Trim(), UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps || u.AbsolutePath.Trim('/').Length > 0)
                errors.Add("Enter the address people use to reach BrightPAS, starting https:// (for example https://pas.hospital.example).");
            if (e.Scopes is { Length: > 0 } sc && (sc.Length > 200 || sc.Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(x => !x.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is ':' or '.' or '_' or '-' or '/'))))
                errors.Add("Extra scopes are words separated by spaces, e.g. groups.");
        }
        if (errors.Count > 0) return errors;
        await settings.SetAsync(EnabledKey, e.Enabled ? "true" : "false", user, ct);
        await settings.SetAsync(ButtonKey, e.ButtonText?.Trim() ?? "", user, ct);
        await settings.SetAsync(IssuerKey, e.Issuer?.Trim().TrimEnd('/') ?? "", user, ct);
        await settings.SetAsync(ClientKey, e.ClientId?.Trim() ?? "", user, ct);
        await settings.SetAsync(UrlKey, e.PublicUrl?.Trim().TrimEnd('/') ?? "", user, ct);
        await settings.SetAsync(TrustMfaKey, e.TrustProviderMfa ? "true" : "false", user, ct);
        await settings.SetAsync(ScopesKey, e.Scopes?.Trim() ?? "", user, ct);
        if (!string.IsNullOrWhiteSpace(e.ClientSecret)) await settings.SetAsync(SecretKey, secrets.Protect(e.ClientSecret.Trim()), user, ct);
        return errors;
    }

    /// <summary>A single sign-on that has started but not come back yet.</summary>
    private sealed record Pending(string Verifier, string Nonce, DateTimeOffset Expires);
    private static string Random(int bytes) => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(bytes));
    private static string ScopeList(OidcSettings s) => string.Join(' ', new[] { "openid", "profile", "email" }.Concat((s.Scopes ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)).Distinct(StringComparer.Ordinal));

    public async Task<string?> StartAsync(CancellationToken ct = default)
    {
        var s = await GetAsync(ct);
        if (!s.Enabled || s.Issuer is not { Length: > 0 } || s.ClientId is null || s.PublicUrl is null) return null;
        var config = await ConfigurationAsync(s.Issuer, ct);
        var state = Random(32); var verifier = Random(48); var nonce = Random(24);
        await cache.SetAsync("oidc-signin:" + state, System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new Pending(verifier, nonce, clock.GetUtcNow().AddMinutes(10))), new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) }, ct); // 0.49.0: shared, so any server in a farm can finish it
        var q = new Dictionary<string, string?>
        {
            ["client_id"] = s.ClientId,
            ["response_type"] = "code",
            ["redirect_uri"] = s.PublicUrl + CallbackPath,
            ["scope"] = ScopeList(s),
            ["state"] = state,
            ["nonce"] = nonce,
            ["code_challenge"] = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
            ["code_challenge_method"] = "S256",
        };
        return Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(config.AuthorizationEndpoint, q);
    }

    /// <summary>Returned by OidcSignInService.CompleteAsync.</summary>
    public sealed record OidcIdentity(string Key, string? Email, string? Name, bool MfaDone);

    /// <summary>Finishes a single sign-on: checks the returned code once only and finds the matching account.</summary>
    public async Task<(OidcIdentity? Who, string? Error)> CompleteAsync(string? code, string? state, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state)) return (null, "The provider did not return a sign-in code.");
        var key = "oidc-signin:" + state;
        var taken = await cache.TakeAsync(key, ct); // one use only, across servers
        var p = taken is null ? null : System.Text.Json.JsonSerializer.Deserialize<Pending>(taken);
        if (p is null || p.Expires < clock.GetUtcNow()) return (null, "The sign-in took too long or was started elsewhere – try again.");
        var s = await GetAsync(ct);
        var secret = secrets.Unprotect(await settings.GetAsync(SecretKey, ct) ?? "");
        if (!s.Enabled || s.Issuer is not { Length: > 0 } || s.ClientId is null || s.PublicUrl is null || string.IsNullOrEmpty(secret)) return (null, "Single sign-on is not set up.");
        var config = await ConfigurationAsync(s.Issuer, ct);
        using var client = http.CreateClient(HttpClientName);
        using var res = await client.PostAsync(config.TokenEndpoint, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = s.ClientId,
            ["client_secret"] = secret,
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = s.PublicUrl + CallbackPath,
            ["code_verifier"] = p.Verifier,
        }), ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode) return (null, "The provider refused the sign-in (check the redirect address and secret registered with it).");
        string? idToken;
        try { idToken = System.Text.Json.JsonDocument.Parse(body).RootElement.GetProperty("id_token").GetString(); }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException) { return (null, "The provider's reply could not be read."); }
        if (string.IsNullOrEmpty(idToken)) return (null, "The provider's reply had no identity token.");
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuer = config.Issuer is { Length: > 0 } i ? i : s.Issuer,
            ValidAudience = s.ClientId,
            IssuerSigningKeys = config.SigningKeys,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2),
        });
        if (!result.IsValid) return (null, "The provider's identity token did not check out.");
        var c = result.Claims;
        string? Str(string k) => c.TryGetValue(k, out var v) ? v?.ToString() : null;
        if (Str("nonce") != p.Nonce) return (null, "The provider's identity token did not check out.");
        var sub = Str("sub");
        if (string.IsNullOrEmpty(sub)) return (null, "The provider did not say who signed in.");
        var amr = c.TryGetValue("amr", out var a) ? a switch { IEnumerable<object> list => list.Select(x => x.ToString() ?? ""), string one => [one], _ => [] } : [];
        var verifiedEmail = Str("email_verified") is null or "true" or "True" ? Str("email") : null; // never link on an address the provider says is unverified
        var loginKey = $"{s.Issuer}|{sub}";
        if (loginKey.Length > 400) loginKey = "sha256:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(loginKey))); // fits AspNetUserLogins.ProviderKey
        return (new OidcIdentity(loginKey, verifiedEmail ?? Str("preferred_username"), Str("name"), amr.Any(m => MfaMethods.Contains(m, StringComparer.OrdinalIgnoreCase))), null);
    }

    private static readonly Dictionary<string, ConfigurationManager<OpenIdConnectConfiguration>> _configs = [];
    private async Task<OpenIdConnectConfiguration> ConfigurationAsync(string issuer, CancellationToken ct)
    {
        ConfigurationManager<OpenIdConnectConfiguration> m;
        lock (_configs)
            if (!_configs.TryGetValue(issuer, out m!))
                _configs[issuer] = m = new($"{issuer}/.well-known/openid-configuration", new OpenIdConnectConfigurationRetriever(),
                    new HttpDocumentRetriever(http.CreateClient(HttpClientName)) { RequireHttps = true });
        return await m.GetConfigurationAsync(ct);
    }
}

/// <summary>Single sign-on with any OpenID Connect provider.</summary>
public static class OidcSignInEndpoints
{
    public static void MapOidcSignIn(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auth/oidc").RequireRateLimiting("auth").AllowAnonymous();
        g.MapGet("/info", async (OidcSignInService sso) => { var s = await sso.GetAsync(); return Results.Ok(new { enabled = s.Enabled, button = s.Enabled ? s.ButtonText : null }); })
            .WithDescription("Public: says whether the single sign-on button should be shown, and its words.");
        g.MapGet("/start", async (OidcSignInService sso) =>
        {
            try { return await sso.StartAsync() is { } url ? Results.Redirect(url) : Results.Redirect("/signin?sso=off"); }
            catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or IOException) { return Results.Redirect("/signin?sso=failed"); }
        }).WithDescription("Public: sends the browser to the identity provider (state, nonce and PKCE kept on the server for 10 minutes).");
        g.MapGet("/callback", async (string? code, string? state, string? error, HttpContext ctx, OidcSignInService sso, UserManager<PasUser> users,
            PasClaimsFactory claims, AuditWriter audit, TimeProvider clock) =>
        {
            var ws = BrightPAS.Web.Api.AuthEndpoints.Workstation(ctx);
            if (error is not null) return Results.Redirect("/signin?sso=cancelled");
            OidcSignInService.OidcIdentity? who; string? problem;
            try { (who, problem) = await sso.CompleteAsync(code, state); }
            catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or IOException) { (who, problem) = (null, "The identity provider could not be reached."); }
            if (who is null)
            {
                await audit.WriteAsync("(sso)", "LoginFailed", "User", "-", reason: "Single sign-on: " + problem, workstation: ws);
                return Results.Redirect("/signin?sso=failed");
            }
            var user = await users.FindByLoginAsync(OidcSignInService.Provider, who.Key);
            if (user is null && !string.IsNullOrWhiteSpace(who.Email) && who.Email.Contains('@'))
            {
                var normalized = users.NormalizeEmail(who.Email.Trim());
                var matches = users.Users.Where(x => x.NormalizedEmail == normalized && x.IsActive).Take(2).ToList();
                if (matches.Count == 1)
                {
                    user = matches[0];
                    var linked = await users.AddLoginAsync(user, new UserLoginInfo(OidcSignInService.Provider, who.Key, "Single sign-on"));
                    if (!linked.Succeeded) user = null;
                    else await audit.WriteAsync(user.UserName!, "SsoLinked", "User", user.Id.ToString(), reason: $"Linked to single sign-on account {who.Email}", workstation: ws);
                }
            }
            if (user is null || !user.IsActive || await users.IsLockedOutAsync(user))
            {
                await audit.WriteAsync(who.Email ?? "(sso)", "LoginFailed", "User", user?.Id.ToString() ?? "-",
                    reason: user is null ? "Single sign-on: no BrightPAS account with this email address" : "Single sign-on: account inactive or locked", workstation: ws);
                return Results.Redirect(user is null ? "/signin?sso=noaccount" : "/signin?sso=failed");
            }
            if (!((await sso.GetAsync()).TrustProviderMfa && who.MfaDone))
            {
                var stage = user.TwoFactorEnabled ? "mfa" : "enrol";
                await ctx.SignOutAsync(PasAuthentication.PendingScheme);
                var id = new ClaimsIdentity([new Claim(ClaimTypes.Name, user.UserName!), new Claim(PasAuthentication.StageClaim, stage)], PasAuthentication.PendingScheme);
                await ctx.SignInAsync(PasAuthentication.PendingScheme, new ClaimsPrincipal(id));
                return Results.Redirect("/signin?step=" + stage);
            }
            await users.ResetAccessFailedCountAsync(user);
            user.LastSignInAt = clock.GetUtcNow();
            await users.UpdateAsync(user);
            await audit.WriteAsync(user.UserName!, "Login", "User", user.Id.ToString(), reason: "Single sign-on (provider MFA)", workstation: ws);
            await BrightPAS.Web.Api.AuthEndpoints.CompleteSignInAsync(ctx, user, claims);
            return Results.Redirect("/");
        }).WithDescription("Public: the identity provider returns here; links or finds the BrightPAS account, then asks for the BrightPAS code unless the provider's MFA is accepted.");

        var admin = app.MapGroup("/api/admin/sso").RequireAuthorization(Permissions.UsersManage);
        admin.MapGet("/", async (OidcSignInService sso) => Results.Ok(await sso.GetAsync()));
        admin.MapPut("/", async (OidcSettingsEdit e, ClaimsPrincipal u, OidcSignInService sso) =>
        {
            var errors = await sso.SaveAsync(e, u.Identity!.Name!);
            return errors.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors });
        });
    }
}
