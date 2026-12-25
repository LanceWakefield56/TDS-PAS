using System.Security.Claims;
using BrightPAS.Core.Audit;
using BrightPAS.Identity;
using BrightPAS.Web.Security;
using Microsoft.AspNetCore.Identity;

namespace BrightPAS.Web.Api;

/// <summary>
/// Security and access (0.86.0, ADR 0103), part of the base system: passkey, smart card and badge sign-in (/api/auth/…), your own passkeys
/// (/api/access/me), administration (/api/access) and SCIM 2.0 user sync (/scim/v2).
/// </summary>
public static class AccessEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;

    /// <summary>Request body for POST /api/auth/passkey/complete and POST /api/access/me/passkeys/complete.</summary>
    public sealed record PasskeyFinish(string? State, string? Credential, string? Name);
    /// <summary>Request body for POST /api/auth/badge.</summary>
    public sealed record BadgeBody(string? Badge, string? Pin);
    /// <summary>Request body for PUT /api/access/sync.</summary>
    public sealed record ScimBody(bool On, string? StartRole);
    /// <summary>Request body for PUT /api/access/card-roots.</summary>
    public sealed record CardRootsBody(string? Pem);

    public static void MapAccessEndpoints(this IEndpointRouteBuilder app)
    {
        // ---- Sign-in (public by design, rate limited like the password step) ----
        var auth = app.MapGroup("/api/auth").RequireRateLimiting("auth").AllowAnonymous();

        // Which extra sign-in buttons to show on the sign-in screen.
        auth.MapGet("/options", async (HttpContext http, AccessService svc) => Results.Ok(new
        {
            passkeys = await svc.OnAsync(AccessService.PasskeysKey),
            smartCard = await svc.OnAsync(AccessService.SmartCardKey),
            badge = await svc.OnAsync(AccessService.BadgeKey) && !RemoteAccessService.IsExternal(http),
        }));

        auth.MapPost("/passkey/options", async (HttpContext http, AccessService svc, PasskeyHandler<PasUser> passkeys, PasskeyStateSealer sealer) =>
        {
            if (!await svc.OnAsync(AccessService.PasskeysKey)) return Results.NotFound();
            var o = await passkeys.MakeRequestOptionsAsync(null, http);
            return Results.Ok(new { options = o.RequestOptionsJson, state = sealer.Seal("signin", o.AssertionState ?? "") });
        });

        auth.MapPost("/passkey/complete", async (PasskeyFinish body, HttpContext http, AccessService svc, PasskeyHandler<PasUser> passkeys, PasskeyStateSealer sealer,
            UserManager<PasUser> users, PasClaimsFactory claims, AuditWriter audit) =>
        {
            if (!await svc.OnAsync(AccessService.PasskeysKey)) return Results.NotFound();
            var state = body.State is null ? null : sealer.Open("signin", body.State);
            if (state is null || string.IsNullOrEmpty(body.Credential)) return Results.Ok(new { next = "retry", message = "That took too long. Try again." });
            var r = await passkeys.PerformAssertionAsync(new PasskeyAssertionContext { HttpContext = http, CredentialJson = body.Credential, AssertionState = state });
            if (!r.Succeeded || r.User is not { } user)
            {
                await audit.WriteAsync("unknown", "LoginFailed", "User", "passkey", reason: "Passkey not accepted", workstation: AuthEndpoints.Workstation(http));
                return Results.Ok(new { next = "retry", message = "That passkey wasn't accepted." });
            }
            if (!user.IsActive || await users.IsLockedOutAsync(user))
            {
                await audit.WriteAsync(user.UserName!, "LoginFailed", "User", user.Id.ToString(), reason: "Passkey for an inactive or locked account", workstation: AuthEndpoints.Workstation(http));
                return Results.Ok(new { next = "failed", message = "This account cannot sign in." });
            }
            await users.AddOrUpdatePasskeyAsync(user, r.Passkey); // keeps the signature counter, which spots cloned keys
            await audit.WriteAsync(user.UserName!, "Login", "User", user.Id.ToString(), reason: "Passkey", workstation: AuthEndpoints.Workstation(http));
            await AuthEndpoints.CompleteSignInAsync(http, user, claims);
            return Results.Ok(new { next = "done" });
        });

        // Smart card: the web server (IIS) asks the browser for the card's certificate on this address only.
        auth.MapPost("/card", async (HttpContext http, AccessService svc, PasClaimsFactory claims, AuditWriter audit) =>
        {
            var cert = await http.Connection.GetClientCertificateAsync();
            var (user, reason) = await svc.CardUserAsync(cert);
            if (user is null)
            {
                await audit.WriteAsync("unknown", "LoginFailed", "User", "card", reason: "Smart card: " + reason, workstation: AuthEndpoints.Workstation(http));
                return Results.Ok(new { next = "failed", message = reason });
            }
            await audit.WriteAsync(user.UserName!, "Login", "User", user.Id.ToString(), reason: "Smart card", workstation: AuthEndpoints.Workstation(http));
            await AuthEndpoints.CompleteSignInAsync(http, user, claims);
            return Results.Ok(new { next = "done" });
        });

        // 0.90 "Check my card": what the server reads from the card and whether it would sign in (no account name is shown).
        auth.MapPost("/card/check", async (HttpContext http, AccessService svc) =>
        {
            var c = await svc.CheckCardAsync(await http.Connection.GetClientCertificateAsync());
            return Results.Ok(new { c.Read, c.Subject, c.Issuer, c.Thumbprint, c.ValidFrom, c.ValidTo, c.InDate, c.Trusted, c.CardAuthoritySet, c.Revocation, c.ForSignIn, c.Registered, c.SmartCardOn, c.Problems, c.WouldSignIn });
        });

        // Badge tap-and-go with a PIN: on site, within the shift after a full sign-in.
        auth.MapPost("/badge", async (BadgeBody body, HttpContext http, AccessService svc, PasClaimsFactory claims, AuditWriter audit) =>
        {
            var (user, reason) = await svc.BadgeUserAsync(body.Badge ?? "", body.Pin ?? "", RemoteAccessService.IsExternal(http));
            if (user is null) return Results.Ok(new { next = "failed", message = reason });
            await audit.WriteAsync(user.UserName!, "Login", "User", user.Id.ToString(), reason: "Badge tap", workstation: AuthEndpoints.Workstation(http));
            await AuthEndpoints.CompleteSignInAsync(http, user, claims, full: false);
            return Results.Ok(new { next = "done" });
        });

        // ---- Your own passkeys (any signed-in user) ----
        var me = app.MapGroup("/api/access/me").RequireAuthorization();

        me.MapGet("", async (ClaimsPrincipal p, AccessService svc, UserManager<PasUser> users) =>
        {
            var user = await users.FindByNameAsync(Me(p));
            var list = user is null ? [] : await users.GetPasskeysAsync(user);
            return Results.Ok(new
            {
                passkeysOn = await svc.OnAsync(AccessService.PasskeysKey),
                passkeys = list.Select(k => new { id = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(k.CredentialId), name = k.Name, createdAt = k.CreatedAt }),
            });
        });

        me.MapPost("/passkeys/begin", async (ClaimsPrincipal p, HttpContext http, AccessService svc, UserManager<PasUser> users, PasskeyHandler<PasUser> passkeys, PasskeyStateSealer sealer) =>
        {
            if (!await svc.OnAsync(AccessService.PasskeysKey)) return Results.BadRequest(new { errors = new[] { "Passkeys are turned off." } });
            var user = await users.FindByNameAsync(Me(p));
            if (user is null) return Results.Unauthorized();
            var o = await passkeys.MakeCreationOptionsAsync(new PasskeyUserEntity { Id = user.Id.ToString(), Name = user.UserName!, DisplayName = user.DisplayName }, http);
            return Results.Ok(new { options = o.CreationOptionsJson, state = sealer.Seal("enrol:" + user.Id, o.AttestationState ?? "") });
        });

        me.MapPost("/passkeys/complete", async (PasskeyFinish body, ClaimsPrincipal p, HttpContext http, AccessService svc, UserManager<PasUser> users,
            PasskeyHandler<PasUser> passkeys, PasskeyStateSealer sealer, AuditWriter audit) =>
        {
            if (!await svc.OnAsync(AccessService.PasskeysKey)) return Results.BadRequest(new { errors = new[] { "Passkeys are turned off." } });
            var user = await users.FindByNameAsync(Me(p));
            if (user is null) return Results.Unauthorized();
            var state = body.State is null ? null : sealer.Open("enrol:" + user.Id, body.State);
            if (state is null || string.IsNullOrEmpty(body.Credential)) return Results.BadRequest(new { errors = new[] { "That took too long. Try again." } });
            var r = await passkeys.PerformAttestationAsync(new PasskeyAttestationContext { HttpContext = http, CredentialJson = body.Credential, AttestationState = state });
            if (!r.Succeeded) return Results.BadRequest(new { errors = new[] { "The passkey could not be saved: " + r.Failure?.Message } });
            var name = string.IsNullOrWhiteSpace(body.Name) ? "Passkey" : body.Name.Trim();
            r.Passkey.Name = name.Length > 60 ? name[..60] : name;
            var saved = await users.AddOrUpdatePasskeyAsync(user, r.Passkey);
            if (!saved.Succeeded) return Results.BadRequest(new { errors = saved.Errors.Select(e => e.Description).ToArray() });
            await audit.WriteAsync(user.UserName!, "PasskeyAdded", "User", user.Id.ToString(), reason: r.Passkey.Name, workstation: AuthEndpoints.Workstation(http));
            return Results.Ok();
        });

        me.MapDelete("/passkeys/{id}", async (string id, ClaimsPrincipal p, UserManager<PasUser> users, AuditWriter audit) =>
        {
            var user = await users.FindByNameAsync(Me(p));
            if (user is null) return Results.Unauthorized();
            byte[] cred;
            try { cred = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlDecode(id); }
            catch (FormatException) { return Results.NotFound(); }
            var r = await users.RemovePasskeyAsync(user, cred);
            if (!r.Succeeded) return Results.NotFound();
            await audit.WriteAsync(user.UserName!, "PasskeyRemoved", "User", user.Id.ToString());
            return Results.Ok();
        });

        // ---- Administration ----
        var g = app.MapGroup("/api/access");

        g.MapGet("/settings", async (AccessService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.AccessAny);
        g.MapPut("/settings", async (AccessSettingsDto body, ClaimsPrincipal p, AccessService svc) =>
        {
            var e = await svc.SaveSettingsAsync(body, Me(p));
            return e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });
        }).RequireAuthorization(Permissions.AccessManage);

        // 0.90: the card authorities (CA certificates) smart cards must be issued by.
        g.MapGet("/card-roots", async (AccessService svc) => Results.Ok(new { names = (await svc.CardRootsAsync()).Select(x => $"{x.GetNameInfo(System.Security.Cryptography.X509Certificates.X509NameType.SimpleName, false)} (to {x.NotAfter:yyyy-MM-dd})") }))
            .RequireAuthorization(Permissions.AccessAny);
        g.MapPut("/card-roots", async (CardRootsBody body, ClaimsPrincipal p, AccessService svc) =>
        {
            var (e, names) = await svc.SaveCardRootsAsync(body.Pem, Me(p));
            return e.Count == 0 ? Results.Ok(new { names }) : Results.BadRequest(new { errors = e });
        }).RequireAuthorization(Permissions.AccessManage);
        g.MapGet("/credentials", async (AccessService svc) => Results.Ok(await svc.CredentialsAsync())).RequireAuthorization(Permissions.AccessAny);
        g.MapPost("/credentials", async (CredentialAdd body, ClaimsPrincipal p, AccessService svc) =>
        {
            var (e, row) = await svc.AddCredentialAsync(body, Me(p));
            return row is null ? Results.BadRequest(new { errors = e }) : Results.Ok(row);
        }).RequireAuthorization(Permissions.AccessManage);
        g.MapDelete("/credentials/{id:guid}", async (Guid id, ClaimsPrincipal p, AccessService svc) =>
            await svc.RemoveCredentialAsync(id, Me(p)) ? Results.Ok() : Results.NotFound()).RequireAuthorization(Permissions.AccessManage);

        // Remove every passkey of a person (lost phone, staff leaving).
        g.MapPost("/passkeys/{userName}/clear", async (string userName, ClaimsPrincipal p, UserManager<PasUser> users, AuditWriter audit) =>
        {
            var user = await users.FindByNameAsync(userName);
            if (user is null) return Results.NotFound();
            var n = 0;
            foreach (var k in await users.GetPasskeysAsync(user)) { await users.RemovePasskeyAsync(user, k.CredentialId); n++; }
            await audit.WriteAsync(Me(p), "PasskeysCleared", "User", user.Id.ToString(), reason: $"{n} passkey(s) of {user.UserName}");
            return Results.Ok(new { removed = n });
        }).RequireAuthorization(Permissions.AccessManage);

        g.MapGet("/privileged", async (AccessService svc) => Results.Ok(await svc.PrivilegedAsync())).RequireAuthorization(Permissions.AccessAny);

        g.MapGet("/reviews", async (AccessService svc) => Results.Ok(await svc.ReviewsAsync())).RequireAuthorization(Permissions.AccessAny);
        g.MapPost("/reviews", async (ReviewStart body, ClaimsPrincipal p, AccessService svc) =>
        {
            var (e, r) = await svc.StartReviewAsync(body, Me(p));
            return r is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { id = r.Id, number = r.Number });
        }).RequireAuthorization(Permissions.AccessManage);
        g.MapGet("/reviews/{id:guid}", async (Guid id, AccessService svc) => Results.Ok(await svc.ItemsAsync(id))).RequireAuthorization(Permissions.AccessAny);
        g.MapPost("/reviews/{id:guid}/decide", async (Guid id, ReviewDecision body, ClaimsPrincipal p, AccessService svc) =>
            await svc.DecideAsync(id, body, Me(p)) is { } e ? Results.BadRequest(new { errors = new[] { e } }) : Results.Ok()).RequireAuthorization(Permissions.AccessReviewAny);
        g.MapPost("/reviews/{id:guid}/close", async (Guid id, ClaimsPrincipal p, AccessService svc) =>
        {
            var (done, problems) = await svc.CloseReviewAsync(id, Me(p));
            return Results.Ok(new { done, problems });
        }).RequireAuthorization(Permissions.AccessManage);

        g.MapGet("/unused", async (int? days, AccessService svc) => Results.Ok(await svc.UnusedAsync(days))).RequireAuthorization(Permissions.AccessAny);
        g.MapPost("/unused/lock", async (ClaimsPrincipal p, AccessService svc) => Results.Ok(new { locked = await svc.AutoLockAsync(Me(p)) })).RequireAuthorization(Permissions.AccessManage);

        g.MapGet("/keys", (AccessService svc, IConfiguration config) => Results.Ok(new
        {
            keys = svc.Keys(),
            keyVault = !string.IsNullOrEmpty(config["DataProtection:KeyVaultKeyUri"]),
            secretsVault = !string.IsNullOrEmpty(config["KeyVault:Uri"]),
        })).RequireAuthorization(Permissions.AccessAny);
        g.MapPost("/keys/rotate", async (ClaimsPrincipal p, AccessService svc) => Results.Ok(await svc.RotateAsync(Me(p)))).RequireAuthorization(Permissions.AccessManage);

        g.MapGet("/sync", async (ScimService scim, HttpContext http) => Results.Ok(new { status = await scim.StatusAsync(), url = $"{http.Request.Scheme}://{http.Request.Host}/scim/v2" }))
            .RequireAuthorization(Permissions.AccessAny);
        g.MapPut("/sync", async (ScimBody body, ClaimsPrincipal p, ScimService scim) =>
            await scim.SaveAsync(body.On, body.StartRole, Me(p)) is { } e ? Results.BadRequest(new { errors = new[] { e } }) : Results.Ok()).RequireAuthorization(Permissions.AccessManage);
        g.MapPost("/sync/token", async (ClaimsPrincipal p, ScimService scim) => Results.Ok(new { token = await scim.NewTokenAsync(Me(p)) })).RequireAuthorization(Permissions.AccessManage);

        // ---- SCIM 2.0 (identity providers): bearer token, rate limited, off until turned on with a token ----
        var scimGroup = app.MapGroup("/scim/v2").AllowAnonymous().RequireRateLimiting("scim")
            .AddEndpointFilter(async (ctx, next) =>
            {
                var http = ctx.HttpContext;
                var h = http.Request.Headers.Authorization.ToString();
                var token = h.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? h[7..].Trim() : null;
                return await http.RequestServices.GetRequiredService<ScimService>().CheckAsync(token) ? await next(ctx) : ScimService.Error(401, "Bearer token missing or wrong, or user sync is off.");
            });
        static string Base(HttpContext h) => $"{h.Request.Scheme}://{h.Request.Host}/scim/v2";

        scimGroup.MapGet("/ServiceProviderConfig", (HttpContext h) => ScimService.Scim(ScimService.ServiceProviderConfig(Base(h))));
        scimGroup.MapGet("/ResourceTypes", (HttpContext h) => ScimService.Scim(ScimService.ResourceTypes(Base(h))));
        scimGroup.MapGet("/Users", (string? filter, int? startIndex, int? count, HttpContext h, ScimService s) => s.ListUsersAsync(filter, startIndex ?? 1, count ?? 100, Base(h)));
        scimGroup.MapGet("/Users/{id:guid}", (Guid id, HttpContext h, ScimService s) => s.GetUserAsync(id, Base(h)));
        scimGroup.MapPost("/Users", async (HttpContext h, ScimService s) =>
            await ScimService.ReadAsync(h.Request) is { } body ? await s.CreateUserAsync(body, Base(h)) : ScimService.Error(400, "Body is not JSON.", "invalidSyntax"));
        scimGroup.MapPut("/Users/{id:guid}", async (Guid id, HttpContext h, ScimService s) =>
            await ScimService.ReadAsync(h.Request) is { } body ? await s.ReplaceUserAsync(id, body, Base(h)) : ScimService.Error(400, "Body is not JSON.", "invalidSyntax"));
        scimGroup.MapPatch("/Users/{id:guid}", async (Guid id, HttpContext h, ScimService s) =>
            await ScimService.ReadAsync(h.Request) is { } body ? await s.PatchUserAsync(id, body, Base(h)) : ScimService.Error(400, "Body is not JSON.", "invalidSyntax"));
        scimGroup.MapDelete("/Users/{id:guid}", (Guid id, ScimService s) => s.DeleteUserAsync(id));
        scimGroup.MapGet("/Groups", (string? filter, int? startIndex, int? count, HttpContext h, ScimService s) => s.ListGroupsAsync(filter, startIndex ?? 1, count ?? 100, Base(h)));
        scimGroup.MapGet("/Groups/{id:guid}", (Guid id, HttpContext h, ScimService s) => s.GetGroupAsync(id, Base(h)));
        scimGroup.MapPatch("/Groups/{id:guid}", async (Guid id, HttpContext h, ScimService s) =>
            await ScimService.ReadAsync(h.Request) is { } body ? await s.PatchGroupAsync(id, body, Base(h)) : ScimService.Error(400, "Body is not JSON.", "invalidSyntax"));
        scimGroup.MapPost("/Groups", () => ScimService.Error(403, "Roles are made in BrightPAS. Sync people into existing roles instead."));
        scimGroup.MapDelete("/Groups/{id:guid}", (Guid id) => ScimService.Error(403, "Roles are removed in BrightPAS, not by user sync."));
    }
}
