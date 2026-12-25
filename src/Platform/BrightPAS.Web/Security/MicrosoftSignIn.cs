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

/// <summary>Microsoft 365 (Entra ID) sign-in settings. The client secret is never returned to the browser.</summary>
public sealed record MicrosoftSettings(bool Enabled, string? TenantId, string? ClientId, bool HasSecret, string? PublicUrl, bool TrustMicrosoftMfa);
/// <summary>Request body for PUT /api/admin/microsoft-signin.</summary>
public sealed record MicrosoftSettingsEdit(bool Enabled, string? TenantId, string? ClientId, string? ClientSecret, string? PublicUrl, bool TrustMicrosoftMfa);

/// <summary>
/// 0.40.0 (ADR 0057): "Sign in with Microsoft 365". OpenID Connect authorisation-code flow with PKCE against the organisation's own
/// Entra ID tenant (so contractors invited as Entra B2B guests can sign in too). It never creates accounts: the Microsoft account is
/// linked to an existing, active BrightPAS account with the same email address the first time, and to that account only afterwards.
/// What the person can do still comes only from their BrightPAS roles. Local sign-in stays available (for break-glass and set-up).
/// <para>MFA: by default BrightPAS still asks for its own authenticator code. An administrator can choose to accept Microsoft's MFA
/// instead – only when Microsoft says MFA was done for this sign-in (the "amr" claim contains "mfa").</para>
/// </summary>
public sealed class MicrosoftSignInService(SettingsService settings, ISecretProtector secrets, IHttpClientFactory http, BrightPAS.Web.Cluster.DbDistributedCache cache, TimeProvider clock)
{
    public const string Provider = "Microsoft";
    public const string EnabledKey = "auth.microsoft.enabled";
    public const string TenantKey = "auth.microsoft.tenantId";
    public const string ClientKey = "auth.microsoft.clientId";
    public const string SecretKey = "auth.microsoft.clientSecret";
    public const string UrlKey = "auth.microsoft.publicUrl";
    public const string TrustMfaKey = "auth.microsoft.trustMfa";
    public const string CallbackPath = "/api/auth/microsoft/callback";
    /// <summary>Named HTTP client for Microsoft's sign-in service (its own name, so nothing else shares its settings).</summary>
    public const string HttpClientName = "microsoft-signin";
    /// <summary>Microsoft's sign-in service (tests point it at a stand-in so no outside calls are made).</summary>
    public static string Authority { get; set; } = "https://login.microsoftonline.com";

    public async Task<MicrosoftSettings> GetAsync(CancellationToken ct = default) => new(
        await settings.GetAsync(EnabledKey, ct) == "true",
        await settings.GetAsync(TenantKey, ct),
        await settings.GetAsync(ClientKey, ct),
        !string.IsNullOrEmpty(await settings.GetAsync(SecretKey, ct)),
        await settings.GetAsync(UrlKey, ct),
        await settings.GetAsync(TrustMfaKey, ct) == "true");

    public async Task<IReadOnlyList<string>> SaveAsync(MicrosoftSettingsEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var hasSecret = !string.IsNullOrEmpty(await settings.GetAsync(SecretKey, ct)) || !string.IsNullOrWhiteSpace(e.ClientSecret);
        if (e.Enabled)
        {
            if (!Guid.TryParse(e.TenantId?.Trim(), out _)) errors.Add("Enter the Directory (tenant) ID from the Entra app registration – a GUID.");
            if (!Guid.TryParse(e.ClientId?.Trim(), out _)) errors.Add("Enter the Application (client) ID from the Entra app registration – a GUID.");
            if (!hasSecret) errors.Add("Enter the client secret value from the Entra app registration.");
            if (!Uri.TryCreate(e.PublicUrl?.Trim(), UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps || u.AbsolutePath.Trim('/').Length > 0)
                errors.Add("Enter the address people use to reach BrightPAS, starting https:// (for example https://pas.tasmandaysurgery.co.nz).");
        }
        if (errors.Count > 0) return errors;
        await settings.SetAsync(EnabledKey, e.Enabled ? "true" : "false", user, ct);
        await settings.SetAsync(TenantKey, e.TenantId?.Trim() ?? "", user, ct);
        await settings.SetAsync(ClientKey, e.ClientId?.Trim() ?? "", user, ct);
        await settings.SetAsync(UrlKey, e.PublicUrl?.Trim().TrimEnd('/') ?? "", user, ct);
        await settings.SetAsync(TrustMfaKey, e.TrustMicrosoftMfa ? "true" : "false", user, ct);
        if (!string.IsNullOrWhiteSpace(e.ClientSecret)) await settings.SetAsync(SecretKey, secrets.Protect(e.ClientSecret.Trim()), user, ct);
        return errors;
    }

    /// <summary>A Microsoft sign-in that has started but not come back yet.</summary>
    private sealed record Pending(string Verifier, string Nonce, DateTimeOffset Expires);

    private static string Random(int bytes) => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(bytes));

    /// <summary>The Microsoft address to send the browser to, or null when Microsoft sign-in is off or not set up.</summary>
    public async Task<string?> StartAsync(CancellationToken ct = default)
    {
        var s = await GetAsync(ct);
        if (!s.Enabled || s.TenantId is null || s.ClientId is null || s.PublicUrl is null) return null;
        var state = Random(32);
        var verifier = Random(48);
        var nonce = Random(24);
        await cache.SetAsync("ms-signin:" + state, System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new Pending(verifier, nonce, clock.GetUtcNow().AddMinutes(10))), new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) }, ct); // 0.49.0: shared, so any server in a farm can finish it
        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var q = new Dictionary<string, string?>
        {
            ["client_id"] = s.ClientId,
            ["response_type"] = "code",
            ["response_mode"] = "query",
            ["redirect_uri"] = s.PublicUrl + CallbackPath,
            ["scope"] = "openid profile email",
            ["state"] = state,
            ["nonce"] = nonce,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
            ["prompt"] = "select_account",
        };
        return Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString($"{Authority}/{s.TenantId}/oauth2/v2.0/authorize", q);
    }

    /// <summary>Returned by MicrosoftSignInService.CompleteAsync.</summary>
    public sealed record MicrosoftIdentity(string Key, string? Email, string? Name, bool MfaDone);

    /// <summary>Exchanges the code and checks the ID token (signature, issuer = our tenant, audience, nonce, lifetime). Null + reason on failure.</summary>
    public async Task<(MicrosoftIdentity? Who, string? Error)> CompleteAsync(string? code, string? state, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state)) return (null, "Microsoft did not return a sign-in code.");
        var key = "ms-signin:" + state;
        var taken = await cache.TakeAsync(key, ct); // one use only, across servers
        var p = taken is null ? null : System.Text.Json.JsonSerializer.Deserialize<Pending>(taken);
        if (p is null || p.Expires < clock.GetUtcNow()) return (null, "The sign-in took too long or was started elsewhere – try again.");
        var s = await GetAsync(ct);
        var secret = secrets.Unprotect(await settings.GetAsync(SecretKey, ct) ?? "");
        if (!s.Enabled || s.TenantId is null || s.ClientId is null || s.PublicUrl is null || string.IsNullOrEmpty(secret)) return (null, "Microsoft sign-in is not set up.");

        using var client = http.CreateClient(HttpClientName);
        using var res = await client.PostAsync($"{Authority}/{s.TenantId}/oauth2/v2.0/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = s.ClientId,
            ["client_secret"] = secret,
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = s.PublicUrl + CallbackPath,
            ["code_verifier"] = p.Verifier,
            ["scope"] = "openid profile email",
        }), ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode) return (null, "Microsoft refused the sign-in (check the app registration's redirect address and secret).");
        string? idToken;
        try { idToken = System.Text.Json.JsonDocument.Parse(body).RootElement.GetProperty("id_token").GetString(); }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException) { return (null, "Microsoft's reply could not be read."); }
        if (string.IsNullOrEmpty(idToken)) return (null, "Microsoft's reply had no identity token.");

        var config = await ConfigurationAsync(s.TenantId, ct);
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuer = $"https://login.microsoftonline.com/{s.TenantId}/v2.0",
            ValidAudience = s.ClientId,
            IssuerSigningKeys = config.SigningKeys,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2),
        });
        if (!result.IsValid) return (null, "Microsoft's identity token did not check out.");
        var c = result.Claims;
        string? Str(string k) => c.TryGetValue(k, out var v) ? v?.ToString() : null;
        if (Str("nonce") != p.Nonce) return (null, "Microsoft's identity token did not check out.");
        var oid = Str("oid");
        if (string.IsNullOrEmpty(oid)) return (null, "Microsoft did not say who signed in.");
        var amr = c.TryGetValue("amr", out var a) ? a switch { IEnumerable<object> list => list.Select(x => x.ToString() ?? ""), string one => [one], _ => [] } : [];
        return (new MicrosoftIdentity($"{s.TenantId}:{oid}", Str("email") ?? Str("preferred_username"), Str("name"), amr.Contains("mfa", StringComparer.Ordinal)), null);
    }

    // Shared across requests: Microsoft's signing keys are cached and refreshed by the configuration manager.
    private static readonly Dictionary<string, ConfigurationManager<OpenIdConnectConfiguration>> _configs = [];
    private async Task<OpenIdConnectConfiguration> ConfigurationAsync(string tenant, CancellationToken ct)
    {
        ConfigurationManager<OpenIdConnectConfiguration> m;
        lock (_configs)
            if (!_configs.TryGetValue(tenant, out m!))
                _configs[tenant] = m = new($"{Authority}/{tenant}/v2.0/.well-known/openid-configuration", new OpenIdConnectConfigurationRetriever(),
                    new HttpDocumentRetriever(http.CreateClient(HttpClientName)) { RequireHttps = Authority.StartsWith("https://", StringComparison.Ordinal) });
        return await m.GetConfigurationAsync(ct);
    }
}

/// <summary>Sign-in with Microsoft Entra ID.</summary>
public static class MicrosoftSignInEndpoints
{
    public static void MapMicrosoftSignIn(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auth/microsoft").RequireRateLimiting("auth").AllowAnonymous();

        // Public: whether to show the "Sign in with Microsoft 365" button.
        g.MapGet("/info", async (MicrosoftSignInService ms) => Results.Ok(new { enabled = (await ms.GetAsync()).Enabled }))
            .WithDescription("Public: says whether the Microsoft 365 sign-in button should be shown.");

        g.MapGet("/start", async (HttpContext ctx, MicrosoftSignInService ms) =>
            await ms.StartAsync() is { } url ? Results.Redirect(url) : Results.Redirect("/signin?ms=off"))
            .WithDescription("Public: sends the browser to Microsoft's sign-in page (state, nonce and PKCE kept on the server for 10 minutes).");

        g.MapGet("/callback", async (string? code, string? state, string? error, HttpContext ctx, MicrosoftSignInService ms, UserManager<PasUser> users,
            PasClaimsFactory claims, AuditWriter audit, TimeProvider clock) =>
        {
            var ws = BrightPAS.Web.Api.AuthEndpoints.Workstation(ctx);
            if (error is not null) return Results.Redirect("/signin?ms=cancelled");
            var (who, problem) = await ms.CompleteAsync(code, state);
            if (who is null)
            {
                await audit.WriteAsync("(microsoft)", "LoginFailed", "User", "-", reason: "Microsoft 365: " + problem, workstation: ws);
                return Results.Redirect("/signin?ms=failed");
            }
            var user = await users.FindByLoginAsync(MicrosoftSignInService.Provider, who.Key);
            if (user is null && !string.IsNullOrWhiteSpace(who.Email))
            {
                // First Microsoft sign-in: link to the one active BrightPAS account with the same email address.
                var email = who.Email.Trim();
                var normalized = users.NormalizeEmail(email);
                var matches = users.Users.Where(x => x.NormalizedEmail == normalized && x.IsActive).Take(2).ToList();
                if (matches.Count == 1)
                {
                    user = matches[0];
                    var linked = await users.AddLoginAsync(user, new UserLoginInfo(MicrosoftSignInService.Provider, who.Key, "Microsoft 365"));
                    if (!linked.Succeeded) user = null;
                    else await audit.WriteAsync(user.UserName!, "MicrosoftLinked", "User", user.Id.ToString(), reason: $"Linked to Microsoft 365 account {email}", workstation: ws);
                }
            }
            if (user is null || !user.IsActive || await users.IsLockedOutAsync(user))
            {
                await audit.WriteAsync(who.Email ?? "(microsoft)", "LoginFailed", "User", user?.Id.ToString() ?? "-",
                    reason: user is null ? "Microsoft 365: no BrightPAS account with this email address" : "Microsoft 365: account inactive or locked", workstation: ws);
                return Results.Redirect(user is null ? "/signin?ms=noaccount" : "/signin?ms=failed");
            }
            var trustMfa = (await ms.GetAsync()).TrustMicrosoftMfa && who.MfaDone;
            if (!trustMfa)
            {
                // Microsoft proved the password; BrightPAS still asks for its own authenticator code (or enrolment).
                var stage = user.TwoFactorEnabled ? "mfa" : "enrol";
                await ctx.SignOutAsync(PasAuthentication.PendingScheme);
                var id = new ClaimsIdentity([new Claim(ClaimTypes.Name, user.UserName!), new Claim(PasAuthentication.StageClaim, stage)], PasAuthentication.PendingScheme);
                await ctx.SignInAsync(PasAuthentication.PendingScheme, new ClaimsPrincipal(id));
                return Results.Redirect("/signin?step=" + stage);
            }
            await users.ResetAccessFailedCountAsync(user);
            user.LastSignInAt = clock.GetUtcNow();
            await users.UpdateAsync(user);
            await audit.WriteAsync(user.UserName!, "Login", "User", user.Id.ToString(), reason: "Microsoft 365 (Microsoft MFA)", workstation: ws);
            await BrightPAS.Web.Api.AuthEndpoints.CompleteSignInAsync(ctx, user, claims);
            return Results.Redirect("/");
        }).WithDescription("Public: Microsoft returns here after sign-in; links or finds the BrightPAS account, then asks for the BrightPAS code unless Microsoft MFA is accepted.");
    }
}
