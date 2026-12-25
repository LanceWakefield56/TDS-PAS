using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;

namespace BrightPAS.Web.Tests;

/// <summary>0.86.0: sign-in options (badge, passkeys), SCIM user sync, access reviews, privileged accounts, unused accounts and key rotation.</summary>
public class AccessWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";

    private async Task EnsureUserAsync(string userName, params string[] roles)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
        if (await users.FindByNameAsync(userName) is not null) return;
        var u = new PasUser { UserName = userName, DisplayName = userName };
        Assert.True((await users.CreateAsync(u, Pw)).Succeeded);
        await users.AddToRolesAsync(u, roles);
    }

    private async Task<HttpClient> SignInAsync(string userName, params string[] roles)
    {
        await EnsureUserAsync(userName, roles);
        var c = factory.NewClient();
        await c.PostAsJsonAsync("/api/auth/login", new { userName, password = Pw });
        var begin = await (await c.PostAsJsonAsync("/api/auth/enrol/begin", new { })).Json();
        var done = await (await c.PostAsJsonAsync("/api/auth/enrol/complete", new { code = TestAuthenticator.Code(begin.GetProperty("sharedKey").GetString()!) })).Json();
        Assert.Equal("done", done.GetProperty("next").GetString());
        return c;
    }

    private static async Task<JsonElement> Ok(HttpResponseMessage r)
    {
        var body = await r.Content.ReadAsStringAsync();
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {body}");
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement.Clone();
    }

    private static object Settings(bool passkeys = false, bool badge = false, int autoLock = 0) =>
        new { passkeys, smartCard = false, cardRevocationCheck = true, badge, badgeShiftHours = 12, autoLockDays = autoLock, keyRotationDays = 90 };

    // 0.90: smart card checks with generated certificates (no reader needed): a card authority, staff cards, a stranger's card.
    private static System.Security.Cryptography.X509Certificates.X509Certificate2 Ca(string name)
    {
        using var key = System.Security.Cryptography.RSA.Create(2048);
        var req = new System.Security.Cryptography.X509Certificates.CertificateRequest($"CN={name}", key, System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new System.Security.Cryptography.X509Certificates.X509BasicConstraintsExtension(true, false, 0, true));
        req.CertificateExtensions.Add(new System.Security.Cryptography.X509Certificates.X509KeyUsageExtension(System.Security.Cryptography.X509Certificates.X509KeyUsageFlags.KeyCertSign | System.Security.Cryptography.X509Certificates.X509KeyUsageFlags.CrlSign, true));
        req.CertificateExtensions.Add(new System.Security.Cryptography.X509Certificates.X509SubjectKeyIdentifierExtension(req.PublicKey, false));
        return req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-500), DateTimeOffset.UtcNow.AddYears(5));
    }

    private static System.Security.Cryptography.X509Certificates.X509Certificate2 Card(System.Security.Cryptography.X509Certificates.X509Certificate2 ca, string name, string eku = "1.3.6.1.5.5.7.3.2", int fromDays = -1, int toDays = 365)
    {
        using var key = System.Security.Cryptography.RSA.Create(2048);
        var req = new System.Security.Cryptography.X509Certificates.CertificateRequest($"CN={name}", key, System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new System.Security.Cryptography.X509Certificates.X509BasicConstraintsExtension(false, false, 0, false));
        req.CertificateExtensions.Add(new System.Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension([new System.Security.Cryptography.Oid(eku)], false));
        req.CertificateExtensions.Add(System.Security.Cryptography.X509Certificates.X509AuthorityKeyIdentifierExtension.CreateFromCertificate(ca, true, false));
        return req.Create(ca, DateTimeOffset.UtcNow.AddDays(fromDays), DateTimeOffset.UtcNow.AddDays(toDays), System.Security.Cryptography.RandomNumberGenerator.GetBytes(12));
    }

    [SqlServerFact]
    public async Task Smart_cards_are_checked_against_the_card_authority_and_must_be_registered()
    {
        var admin = await SignInAsync("acardadmin", DefaultRoles.SystemAdministrator);
        await EnsureUserAsync("accardnurse", DefaultRoles.Nurse);
        using var ca = Ca("TDS staff card authority");
        using var other = Ca("Someone else's authority");
        using var card = Card(ca, "Nurse Card");
        using var stranger = Card(other, "Stranger");
        using var expired = Card(ca, "Old card", fromDays: -400, toDays: -10);
        using var tls = Card(ca, "Web server", eku: "1.3.6.1.5.5.7.3.1");

        // Card authority: must be CA certificates; a card's own certificate is refused.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/access/card-roots", new { pem = "not a certificate" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/access/card-roots", new { pem = card.ExportCertificatePem() })).StatusCode);
        var roots = await Ok(await admin.PutAsJsonAsync("/api/access/card-roots", new { pem = ca.ExportCertificatePem() }));
        Assert.StartsWith("TDS staff card authority", roots.GetProperty("names")[0].GetString());
        await Ok(await admin.PutAsJsonAsync("/api/access/settings", new { passkeys = false, smartCard = true, cardRevocationCheck = false, badge = false, badgeShiftHours = 12, autoLockDays = 0, keyRotationDays = 90 }));
        try
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var svc = scope.ServiceProvider.GetRequiredService<BrightPAS.Web.Security.AccessService>();
            var none = await svc.CheckCardAsync(null);
            Assert.False(none.Read);
            var c = await svc.CheckCardAsync(card);
            Assert.True(c.Trusted && c.InDate && c.ForSignIn && c.CardAuthoritySet);
            Assert.Equal(["This card is not registered to anyone."], c.Problems);
            await Ok(await admin.PostAsJsonAsync("/api/access/credentials", new { kind = "card", userName = "accardnurse", value = card.Thumbprint, label = "Test card" }));
            await using (var s2 = factory.Services.CreateAsyncScope())
            {
                var svc2 = s2.ServiceProvider.GetRequiredService<BrightPAS.Web.Security.AccessService>();
                Assert.True((await svc2.CheckCardAsync(card)).WouldSignIn);
                Assert.Equal("accardnurse", (await svc2.CardUserAsync(card)).User?.UserName);
                Assert.Contains((await svc2.CheckCardAsync(stranger)).Problems, p => p.Contains("not issued by the card authority", StringComparison.Ordinal));
                Assert.Contains("The card's certificate is out of date.", (await svc2.CheckCardAsync(expired)).Problems);
                Assert.Contains((await svc2.CheckCardAsync(tls)).Problems, p => p.Contains("not meant for signing in", StringComparison.Ordinal));
                Assert.Null((await svc2.CardUserAsync(stranger)).User);
            }
            // Revocation on: a generated card authority has no revocation list, so the card can't be checked and is refused.
            await Ok(await admin.PutAsJsonAsync("/api/access/settings", new { passkeys = false, smartCard = true, cardRevocationCheck = true, badge = false, badgeShiftHours = 12, autoLockDays = 0, keyRotationDays = 90 }));
            await using (var s3 = factory.Services.CreateAsyncScope())
                Assert.False((await s3.ServiceProvider.GetRequiredService<BrightPAS.Web.Security.AccessService>().CheckCardAsync(card)).WouldSignIn);

            // Over the web (no card in the test browser): the check answers what it could read, with no account name.
            var anon = factory.NewClient();
            var web = await Ok(await anon.PostAsJsonAsync("/api/auth/card/check", new { }));
            Assert.False(web.GetProperty("read").GetBoolean());
            Assert.False(web.GetProperty("wouldSignIn").GetBoolean());
        }
        finally
        {
            await Ok(await admin.PutAsJsonAsync("/api/access/settings", Settings()));
            await Ok(await admin.PutAsJsonAsync("/api/access/card-roots", new { pem = "" }));
        }
    }

    [SqlServerFact]
    public async Task Badge_and_passkey_sign_in_are_off_by_default_and_badge_needs_a_full_sign_in_this_shift()
    {
        var admin = await SignInAsync("acadmin", DefaultRoles.SystemAdministrator);
        var nurse = await SignInAsync("acnurse", DefaultRoles.Nurse);
        var quality = await SignInAsync("acquality", DefaultRoles.QualityManager);

        // Who may do what.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/access/settings")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.GetAsync("/api/access/settings")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await quality.PutAsJsonAsync("/api/access/settings", Settings(badge: true))).StatusCode);

        // Off by default: no extra buttons, passkey challenge refused, badge refused.
        await Ok(await admin.PutAsJsonAsync("/api/access/settings", Settings()));
        var anon = factory.NewClient();
        var opts = await Ok(await anon.GetAsync("/api/auth/options"));
        Assert.False(opts.GetProperty("passkeys").GetBoolean());
        Assert.False(opts.GetProperty("badge").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await anon.PostAsJsonAsync("/api/auth/passkey/options", new { })).StatusCode);
        Assert.Equal("failed", (await Ok(await anon.PostAsJsonAsync("/api/auth/badge", new { badge = "0451239", pin = "2468" }))).GetProperty("next").GetString());

        // Bad settings are refused.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/access/settings", Settings(autoLock: 3))).StatusCode);

        // Badge on, register the nurse's badge with a PIN (raw number never stored).
        await Ok(await admin.PutAsJsonAsync("/api/access/settings", Settings(badge: true)));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/access/credentials", new { kind = "badge", userName = "acnurse", value = "0451239", pin = "12" })).StatusCode);
        var cred = await Ok(await admin.PostAsJsonAsync("/api/access/credentials", new { kind = "badge", userName = "acnurse", value = "0451239", pin = "2468", label = "Ward badge" }));
        Assert.Equal("1239", cred.GetProperty("hint").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/access/credentials", new { kind = "badge", userName = "acadmin", value = "0451239", pin = "1357" })).StatusCode);

        // The nurse signed in fully above, so a tap + PIN works now; a wrong PIN does not.
        var tap = factory.NewClient();
        Assert.Equal("failed", (await Ok(await tap.PostAsJsonAsync("/api/auth/badge", new { badge = "0451239", pin = "1111" }))).GetProperty("next").GetString());
        Assert.Equal("done", (await Ok(await tap.PostAsJsonAsync("/api/auth/badge", new { badge = "0451239", pin = "2468" }))).GetProperty("next").GetString());
        Assert.Equal("acnurse", (await Ok(await tap.GetAsync("/api/me"))).GetProperty("userName").GetString());

        // A badge tap alone does not start a new shift: 13 hours after the last full sign-in it is refused.
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            var u = (await users.FindByNameAsync("acnurse"))!;
            u.LastFullSignInAt = DateTimeOffset.UtcNow.AddHours(-13);
            await users.UpdateAsync(u);
        }
        var late = await Ok(await factory.NewClient().PostAsJsonAsync("/api/auth/badge", new { badge = "0451239", pin = "2468" }));
        Assert.Equal("failed", late.GetProperty("next").GetString());
        Assert.Contains("fully", late.GetProperty("message").GetString(), StringComparison.Ordinal);

        // Passkeys on: a challenge is given; a junk credential or a tampered state is refused without an error page.
        await Ok(await admin.PutAsJsonAsync("/api/access/settings", Settings(passkeys: true)));
        var challenge = await Ok(await anon.PostAsJsonAsync("/api/auth/passkey/options", new { }));
        Assert.Contains("challenge", challenge.GetProperty("options").GetString(), StringComparison.Ordinal);
        var junk = await Ok(await anon.PostAsJsonAsync("/api/auth/passkey/complete", new { state = challenge.GetProperty("state").GetString(), credential = "{\"id\":\"x\"}" }));
        Assert.Equal("retry", junk.GetProperty("next").GetString());
        var replay = await Ok(await anon.PostAsJsonAsync("/api/auth/passkey/complete", new { state = challenge.GetProperty("state").GetString(), credential = "{\"id\":\"x\"}" }));
        Assert.Equal("retry", replay.GetProperty("next").GetString()); // state is single use
        var enrol = await Ok(await nurse.PostAsJsonAsync("/api/access/me/passkeys/begin", new { }));
        Assert.Contains("acnurse", enrol.GetProperty("options").GetString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync("/api/access/me/passkeys/complete", new { state = "tampered", credential = "{}" })).StatusCode);
        Assert.Equal(0, (await Ok(await nurse.GetAsync("/api/access/me"))).GetProperty("passkeys").GetArrayLength());

        // Remove the badge.
        await Ok(await admin.DeleteAsync($"/api/access/credentials/{cred.GetProperty("id").GetGuid()}"));
        await Ok(await admin.PutAsJsonAsync("/api/access/settings", Settings()));
    }

    [SqlServerFact]
    public async Task Scim_user_sync_creates_switches_off_and_never_gives_admin_roles()
    {
        var admin = await SignInAsync("scadmin", DefaultRoles.SystemAdministrator);
        var scim = factory.NewClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await scim.GetAsync("/scim/v2/Users")).StatusCode);

        var token = (await Ok(await admin.PostAsJsonAsync("/api/access/sync/token", new { }))).GetProperty("token").GetString()!;
        scim.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        Assert.Equal(HttpStatusCode.Unauthorized, (await scim.GetAsync("/scim/v2/Users")).StatusCode); // still off
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/access/sync", new { on = true, startRole = DefaultRoles.SystemAdministrator })).StatusCode);
        await Ok(await admin.PutAsJsonAsync("/api/access/sync", new { on = true, startRole = DefaultRoles.Nurse }));

        static StringContent Body(string json) => new(json, Encoding.UTF8, "application/scim+json");
        var created = await Ok(await scim.PostAsync("/scim/v2/Users", Body("{\"schemas\":[\"urn:ietf:params:scim:schemas:core:2.0:User\"],\"userName\":\"aroha.synced@tds.example\",\"name\":{\"givenName\":\"Aroha\",\"familyName\":\"Synced\"},\"active\":true}")));
        var id = created.GetProperty("id").GetString()!;
        Assert.Equal("Aroha Synced", created.GetProperty("displayName").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await scim.PostAsync("/scim/v2/Users", Body("{\"userName\":\"aroha.synced@tds.example\"}"))).StatusCode);
        var found = await Ok(await scim.GetAsync("/scim/v2/Users?filter=" + Uri.EscapeDataString("userName eq \"aroha.synced@tds.example\"")));
        Assert.Equal(1, found.GetProperty("totalResults").GetInt32());

        // Groups are roles; admin-type roles are refused, others can be given.
        var groups = (await Ok(await scim.GetAsync("/scim/v2/Groups"))).GetProperty("Resources").EnumerateArray().ToList();
        var adminRole = groups.First(g => g.GetProperty("displayName").GetString() == DefaultRoles.SystemAdministrator).GetProperty("id").GetString();
        var reception = groups.First(g => g.GetProperty("displayName").GetString() == DefaultRoles.Reception).GetProperty("id").GetString();
        var add = "{\"schemas\":[\"urn:ietf:params:scim:api:messages:2.0:PatchOp\"],\"Operations\":[{\"op\":\"add\",\"path\":\"members\",\"value\":[{\"value\":\"" + id + "\"}]}]}";
        Assert.Equal(HttpStatusCode.Forbidden, (await scim.PatchAsync($"/scim/v2/Groups/{adminRole}", Body(add))).StatusCode);
        await Ok(await scim.PatchAsync($"/scim/v2/Groups/{reception}", Body(add)));
        var user = await Ok(await scim.GetAsync($"/scim/v2/Users/{id}"));
        Assert.Equal(2, user.GetProperty("groups").GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await scim.PostAsync("/scim/v2/Groups", Body("{\"displayName\":\"New\"}"))).StatusCode);

        // Entra switches the account off with a string "False"; DELETE also only deactivates.
        await Ok(await scim.PatchAsync($"/scim/v2/Users/{id}", Body("{\"Operations\":[{\"op\":\"Replace\",\"path\":\"active\",\"value\":\"False\"}]}")));
        Assert.False((await Ok(await scim.GetAsync($"/scim/v2/Users/{id}"))).GetProperty("active").GetBoolean());
        await Ok(await scim.PatchAsync($"/scim/v2/Users/{id}", Body("{\"Operations\":[{\"op\":\"replace\",\"value\":{\"active\":true}}]}")));
        Assert.Equal(HttpStatusCode.NoContent, (await scim.DeleteAsync($"/scim/v2/Users/{id}")).StatusCode);
        var gone = await Ok(await scim.GetAsync($"/scim/v2/Users/{id}"));
        Assert.False(gone.GetProperty("active").GetBoolean());

        await Ok(await admin.PutAsJsonAsync("/api/access/sync", new { on = false, startRole = DefaultRoles.Nurse }));
        Assert.Equal(HttpStatusCode.Unauthorized, (await scim.GetAsync("/scim/v2/Users")).StatusCode);
    }

    [SqlServerFact]
    public async Task Access_review_applies_decisions_and_privileged_unused_and_keys_are_listed()
    {
        var admin = await SignInAsync("aradmin", DefaultRoles.SystemAdministrator);
        var other = await SignInAsync("aradmin2", DefaultRoles.SystemAdministrator);
        await EnsureUserAsync("arleaver", DefaultRoles.Nurse);
        await EnsureUserAsync("armover", DefaultRoles.Nurse, DefaultRoles.Reception);

        var priv = (await Ok(await admin.GetAsync("/api/access/privileged"))).EnumerateArray().Select(p => p.GetProperty("userName").GetString()).ToList();
        Assert.Contains("aradmin", priv);
        Assert.DoesNotContain("arleaver", priv);

        // Close any review left open by another test, then start one.
        foreach (var r in (await Ok(await admin.GetAsync("/api/access/reviews"))).EnumerateArray().Where(r => r.GetProperty("status").GetString() == "Open"))
            await Ok(await admin.PostAsJsonAsync($"/api/access/reviews/{r.GetProperty("id").GetGuid()}/close", new { }));
        var due = DateTime.UtcNow.AddDays(14).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var review = (await Ok(await admin.PostAsJsonAsync("/api/access/reviews", new { name = "Quarterly check", scope = "all", dueDate = due }))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/access/reviews", new { name = "Second", scope = "all", dueDate = due })).StatusCode);
        var items = (await Ok(await admin.GetAsync($"/api/access/reviews/{review}"))).EnumerateArray().ToList();
        Guid Item(string u) => items.First(i => i.GetProperty("userName").GetString() == u).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync($"/api/access/reviews/{review}/decide", new { itemId = Item("aradmin"), decision = "Keep" })).StatusCode); // not your own
        await Ok(await other.PostAsJsonAsync($"/api/access/reviews/{review}/decide", new { itemId = Item("aradmin"), decision = "Keep" }));
        await Ok(await admin.PostAsJsonAsync($"/api/access/reviews/{review}/decide", new { itemId = Item("arleaver"), decision = "Deactivate", note = "Left in November" }));
        await Ok(await admin.PostAsJsonAsync($"/api/access/reviews/{review}/decide", new { itemId = Item("armover"), decision = "RemoveRoles", removeRoles = DefaultRoles.Reception }));
        var closed = await Ok(await admin.PostAsJsonAsync($"/api/access/reviews/{review}/close", new { }));
        Assert.Equal(2, closed.GetProperty("done").GetArrayLength());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            Assert.False((await users.FindByNameAsync("arleaver"))!.IsActive);
            Assert.Equal([DefaultRoles.Nurse], await users.GetRolesAsync((await users.FindByNameAsync("armover"))!));
        }

        // Unused accounts: test accounts were made without a sign-in, so they show up; auto-lock is off so nothing is locked.
        var unused = (await Ok(await admin.GetAsync("/api/access/unused?days=30"))).EnumerateArray().Select(u => u.GetProperty("userName").GetString()).ToList();
        Assert.Contains("armover", unused);
        Assert.Equal(0, (await Ok(await admin.PostAsJsonAsync("/api/access/unused/lock", new { }))).GetProperty("locked").GetArrayLength());

        // Encryption keys: rotate now adds a key.
        var before = (await Ok(await admin.GetAsync("/api/access/keys"))).GetProperty("keys").GetArrayLength();
        await Ok(await admin.PostAsJsonAsync("/api/access/keys/rotate", new { }));
        Assert.Equal(before + 1, (await Ok(await admin.GetAsync("/api/access/keys"))).GetProperty("keys").GetArrayLength());
    }
}
