using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>
/// Security inventory of EVERY API endpoint, including endpoints added by future modules (ADR 0013).
/// A new endpoint that is not protected, not licence-gated, or public without being on the reviewed allow-list fails the build.
/// Then every endpoint is attacked: anonymously, without the CSRF header, and as a low-privilege user.
/// </summary>
public class EndpointSecurityTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";

    /// <summary>Reviewed public endpoints: (route pattern, reason, must be rate-limited).</summary>
    public static readonly (string Route, string Why, bool RateLimited)[] PublicAllowList =
    [
        ("/health", "Liveness check for the installer and monitoring; returns only the version.", false),
        ("/health/ready", "0.85: load balancer readiness (503 while this server is drained or has no database); no data.", false),
        ("/metrics", "0.85: numbers for monitoring tools; on site only, bearer token checked against its SHA-256 in constant time; no patient data.", true),
        ("/api/setup/status", "Tells the browser whether first-administrator set-up is needed; no data.", false),
        ("/api/setup/first-admin/start", "One-time installer code + MFA set-up.", true),
        ("/api/setup/first-admin/complete", "One-time installer code + MFA set-up.", true),
        ("/api/auth/login", "Sign-in step 1.", true),
        ("/api/auth/mfa", "Sign-in step 2 (checks the pending sign-in cookie).", true),
        ("/api/auth/enrol/begin", "MFA enrolment (checks the pending sign-in cookie).", true),
        ("/api/auth/enrol/complete", "MFA enrolment (checks the pending sign-in cookie).", true),
        ("/api/auth/logout", "Signing out must always work.", true),
        ("/api/auth/options", "0.86: which extra sign-in buttons to show (passkey, smart card, badge on site); no data.", true),
        ("/api/auth/passkey/options", "0.86: passkey challenge; state sealed with the server keys for 5 minutes, usable once; off unless turned on.", true),
        ("/api/auth/passkey/complete", "0.86: passkey sign-in; signature checked by ASP.NET Identity against the stored public key; inactive/locked accounts refused.", true),
        ("/api/auth/card", "0.86: smart card sign-in; client certificate must be in date, chain to a trusted root, not be revoked and be registered; off by default.", true),
        ("/api/auth/card/check", "0.90: check my card – what the server reads from the client certificate and whether it would sign in; no account name; rate limited.", true),
        ("/api/auth/badge", "0.86: badge tap + PIN; on site only, within the shift after a full MFA sign-in; wrong PINs count to lock-out; off by default.", true),
        ("/scim/v2/ServiceProviderConfig", "0.86: SCIM user sync – bearer token (SHA-256, constant time) checked by an endpoint filter; off until turned on.", true),
        ("/scim/v2/ResourceTypes", "0.86: SCIM user sync (bearer token).", true),
        ("/scim/v2/Users", "0.86: SCIM user sync (bearer token); creates accounts with the chosen starting role only.", true),
        ("/scim/v2/Users/{id:guid}", "0.86: SCIM user sync (bearer token); DELETE deactivates, never removes.", true),
        ("/scim/v2/Groups", "0.86: SCIM user sync (bearer token); creating roles refused.", true),
        ("/scim/v2/Groups/{id:guid}", "0.86: SCIM user sync (bearer token); admin-type roles refused.", true),
        ("/api/q/{token}/", "Patient questionnaire: secret link + date of birth, lockout after 5 attempts.", true),
        ("/api/q/{token}/open", "Patient questionnaire.", true),
        ("/api/q/{token}/save", "Patient questionnaire.", true),
        ("/api/q/{token}/submit", "Patient questionnaire.", true),
        ("/api/c/{token}/", "Patient follow-up check-in: secret link + date of birth, lockout after 5 attempts.", true),
        ("/api/c/{token}/open", "Patient follow-up check-in.", true),
        ("/api/c/{token}/submit", "Patient follow-up check-in.", true),
        ("/api/e/{token}/", "Patient e-consent: secret link + date of birth, lockout after 5 attempts.", true),
        ("/api/e/{token}/open", "Patient e-consent: read the information sheet.", true),
        ("/api/e/{token}/read", "Patient e-consent: mark a section as read.", true),
        ("/api/e/{token}/ask", "Patient e-consent: ask the surgeon a question.", true),
        ("/api/e/{token}/sign", "Patient e-consent: sign.", true),
        ("/api/e/{token}/withdraw", "Patient e-consent: withdraw consent.", true),
        ("/api/pay/{token}/", "Patient payment link: secret link + date of birth, lockout after 5 attempts.", true),
        ("/api/pay/{token}/open", "Patient payment link: see what is owing.", true),
        ("/api/pay/{token}/start", "Patient payment link: start a card payment on the provider's hosted page (card numbers never reach BrightPAS).", true),
        ("/api/pay/{token}/check", "Patient payment link: back from the provider; BrightPAS asks the provider for the result itself.", true),
        ("/api/pay/{token}/simulator", "Patient payment link: training simulator (refused unless the simulator is switched on).", true),
        ("/api/pay/{token}/statement", "Patient payment link: statement PDF after the date of birth check.", true),
        ("/api/pay-notify/", "Windcave notification: only a nudge – BrightPAS asks Windcave for the result itself; unknown sessions get 404.", true),
        ("/api/scribe/inbound", "External scribe (Medow) returning a draft: bearer token, SHA-256 stored, constant-time check; licence checked; draft stays unsigned.", true),
        ("/api/hooks/sms/{key}/inbound", "SMS vendor callback: secret key in URL, constant-time check.", true),
        ("/api/hooks/sms/{key}/status", "SMS vendor callback: secret key in URL, constant-time check.", true),
        ("/api/my/{token}/open", "Patient portal: secret link + date of birth, lockout after 5 attempts.", true),
        ("/api/my/{token}/requests", "Patient portal: secret link + date of birth on every call.", true),
        ("/api/my/{token}/documents", "Patient portal upload: link + date of birth, 5 files a day, 10 MB, PDF/images only.", true),
        ("/api/my/{token}/questionnaire", "Patient portal: link + date of birth; issues a pre-admission form link for the next booking.", true),
        ("/api/my/{token}/estimates/{id:guid}/accept", "Patient portal: link + date of birth; accepts only that patient's issued estimate.", true),
        ("/api/my/{token}/slots", "Patient portal (0.80): link + date of birth; free times only in clinics opened for online booking.", true),
        ("/api/my/{token}/book", "Patient portal (0.80): link + date of birth; books only a listed free time, up to 3 ahead.", true),
        ("/api/my/{token}/chat", "Patient portal (0.81): link + date of birth; web chat about that patient only; 3 open chats, 200 messages each.", true),
        ("/api/my/{token}/sign/{signerId:guid}", "Patient portal (0.81): link + date of birth; signs only that patient's waiting portal signature.", true),
        ("/api/my/{token}/sign/{signerId:guid}/document", "Patient portal (0.81): link + date of birth; the document waiting for that patient's signature.", true),
        ("/api/my/{token}/certificates/{id:guid}", "Patient portal (0.81): link + date of birth; that patient's own shared medical certificate.", true),
        ("/api/s/{token}/open", "E-signature link (0.81): secret link + the patient's date of birth, lockout after 5 attempts.", true),
        ("/api/s/{token}/document", "E-signature link (0.81): link + date of birth; the document to be signed.", true),
        ("/api/s/{token}/sign", "E-signature link (0.81): link + date of birth; refuses if the document changed.", true),
        ("/api/integration/in/{code}", "Inbound REST interface: per-interface key in X-BrightPAS-Key (constant-time check), 5 MB limit, licence-gated.", true),
        ("/api/mcp", "MCP server for AI tools: bearer token (SHA-256 stored, expiring, revocable), read-only, never message content; audited.", true),
        ("/api/auth/microsoft/info", "0.40.0: whether to show the Microsoft 365 sign-in button (no data).", true),
        ("/api/auth/microsoft/start", "0.40.0: redirect to Microsoft sign-in; state, nonce and PKCE verifier kept on the server for 10 minutes.", true),
        ("/api/auth/microsoft/callback", "0.40.0: Microsoft returns here; one-use state, ID token checked (signature, tenant, audience, nonce); never creates accounts.", true),
        ("/api/auth/oidc/info", "0.48.0: whether to show the single sign-on button and its label (no data).", true),
        ("/api/auth/oidc/start", "0.48.0: redirect to the organisation's OpenID Connect provider; state, nonce and PKCE verifier kept on the server for 10 minutes.", true),
        ("/api/auth/oidc/callback", "0.48.0: identity provider returns here; one-use state, ID token checked (signature from discovery keys, issuer, audience, nonce); links by verified email only, never creates accounts.", true),
        ("/api/i18n/{language}", "0.43.0: the organisation's translated screen words for the sign-in and patient pages; no patient or staff information.", true),
        ("/fhir/r4/metadata", "0.47.0 FHIR CapabilityStatement (no data); 404 while the FHIR API is switched off.", true),
        ("/fhir/r4/.well-known/smart-configuration", "0.47.0 SMART discovery document (no data); 404 while switched off.", true),
        ("/fhir/r4/auth/token", "0.47.0 SMART Backend Services token: signed JWT (private_key_jwt, jti replay check) or client secret (SHA-256 stored, constant-time); one-hour tokens; audited.", true),
        ("/fhir/r4/{type}", "0.47.0 FHIR search: bearer token from /auth/token (hashed), scopes checked per resource, patient reads audited under the client's name; read-only.", true),
        ("/fhir/r4/{type}/{id}", "0.47.0 FHIR read: bearer token, scopes checked, audited; read-only.", true),
        ("/api/regional", "0.44.0: country, currency, time zone and tax name for formatting the sign-in and patient pages; no patient or staff information.", true),
        ("/api/{**rest}", "Unknown API routes answer 404.", false),
        ("/{*path:nonfile}", "The browser app shell (index.html); holds no data.", false),
    ];

    /// <summary>Signed-in users without a specific permission are allowed only here.</summary>
    private static readonly string[] AnySignedInUser = ["/api/me", "/api/me/preferences", "/api/export-policy", "/api/organisation/locations", "/api/organisation/clinicians", "/api/organisation/procedures", "/api/hospitals", "/api/resilience/state",
        "/api/access/me", "/api/access/me/", "/api/access/me/passkeys/begin", "/api/access/me/passkeys/complete", "/api/access/me/passkeys/{id}"];

    /// <summary>Each module's URL prefix and the licence module it must be gated by.</summary>
    private static readonly (string Prefix, string? Module)[] Areas =
    [
        ("/api/labs", "labs"), ("/api/theatreutil", "theatreutil"), ("/api/studyvisits", "studyvisits"), ("/api/accounting", "accounting"), ("/accounting", "accounting"), ("/api/agedcare", "agedcare"), ("/api/rehab", "rehab"), ("/api/trialsafety", "trialsafety"), ("/api/trialmeds", "trialmeds"), ("/api/biobank", "biobank"), ("/api/researchfinance", "researchfinance"), ("/api/researchdata", "researchdata"), ("/api/studies", "studies"), ("/api/theatre", "theatre"), ("/api/forms", "forms"), ("/api/q/", "forms"), ("/api/billing", "billing"),
        ("/api/reminders", "reminders"), ("/api/hooks/sms", "reminders"), ("/api/referrals", "referrals"), ("/api/esign", "esign"), ("/api/s/", "esign"), ("/api/contact", "contact"), ("/api/proxy", "proxy"), ("/api/medcerts", "medcerts"), ("/api/recordreq", "recordreq"), ("/api/aiassist", "aiassist"), ("/api/pumps", "pumps"), ("/api/alarms", "alarms"), ("/api/cabinets", "cabinets"), ("/api/medrec", "medrec"), ("/api/safeguarding", "safeguarding"), ("/api/photos", "clinicalphotos"), ("/api/eligibility", "eligibility"), ("/api/equity", "equity"), ("/api/aubilling", "aubilling"), ("/api/wardaudits", "wardaudits"), ("/api/visitors", "visitors"), ("/api/staffhealth", "staffhealth"), ("/api/labrequests", "labrequests"), ("/api/selfbook", "selfbook"), ("/api/ebookings", "ebookings"), ("/api/consent", "consent"), ("/api/e/", "consent"), ("/api/payments", "payments"), ("/api/pay/", "payments"), ("/api/pay-notify", "payments"), ("/api/prescribing", "prescribing"), ("/api/imaging", "imaging"), ("/api/nursing", "nursing"), ("/api/ed", "ed"), ("/api/beds", "beds"), ("/api/outpatients", "outpatients"), ("/api/pharmacy", "pharmacy"), ("/api/radiology", "radiology"), ("/api/lis", "lis"), ("/api/revenue", "revenue"), ("/api/drg", "drg"), ("/api/empi", "empi"), ("/api/analytics", "analytics"), ("/api/publichealth", "publichealth"), ("/api/services", "services"), ("/api/records", "records"), ("/api/dicom", "dicom"), ("/api/orders", "orders"), ("/api/maternity", "maternity"), ("/api/icu", "icu"), ("/api/oncology", "oncology"), ("/api/mentalhealth", "mentalhealth"), ("/api/renal", "renal"), ("/api/bloodbank", "bloodbank"), ("/api/cardiology", "cardiology"), ("/api/medscores", "medicine"), ("/api/packs", "packs"), ("/api/exchange", "exchange"), ("/api/reports", "reports"), ("/api/warehouse", "warehouse"), ("/api/governance", "governance"), ("/api/returns", "returns"), ("/api/dataquality", "dataquality"), ("/api/awareness", "awareness"), ("/api/training", "training"), ("/api/helpdesk", "helpdesk"), ("/api/migration", "migration"), ("/api/erp", "erp"), ("/api/benchmarking", "benchmarking"), ("/api/costing", "costing"), ("/api/registries", "registries"), ("/api/pophealth", "pophealth"), ("/api/terminology", "terminology"), ("/api/openehr", "openehr"), ("/api/flow", "flow"), ("/api/community", "community"), ("/api/endoflife", "endoflife"), ("/api/pastoral", "pastoral"), ("/api/staffapp", "staffapp"), ("/api/kiosk", "kiosk"), ("/api/nursecall", "nursecall"), ("/dicomweb", "dicom"), ("/api/waitlist", "referrals"), ("/api/letters", "letters"), ("/api/roster", "rostering"), ("/api/credentialing", "credentialing"), ("/api/portal", "portal"), ("/api/my/", "portal"), ("/api/messaging", "messaging"), ("/api/integration/in", "messaging"), ("/api/mcp", "messaging"), ("/api/assets", "assets"), ("/api/emr", "emr"), ("/api/endoscopy", "endoscopy"), ("/api/scribe", "scribe"), ("/api/devices", "devices"), ("/api/imports/labs", "labs"), ("/api/imports/monitors", "devices"), ("/api/imports/safersleep", "devices"), ("/api/quality", "quality"), ("/api/coding", "reporting"), ("/api/estimates", "estimates"), ("/api/triage", "triage"), ("/api/medicines", "medicines"), ("/api/followup", "followup"), ("/api/c/", "followup"), ("/api/journey", null), ("/api/outbox", null), ("/api/research", "reporting"), ("/api/claims", "claims"), ("/api/identity", "claims"), ("/api/export-policy", null),
        ("/api/patients", null), ("/api/admin", null), ("/api/audit", null), ("/api/privacy", null), ("/api/auth", null), ("/api/setup", null), ("/api/me", null),
        ("/api/organisation", null), ("/api/hospitals", null), ("/api/resilience", null), ("/api/access", null), ("/scim/v2", null), ("/metrics", null), ("/api/i18n", null), ("/api/regional", null), ("/fhir", null), ("/api/{**rest}", null), ("/health", null), ("/{*path", null),
    ];

    private IReadOnlyList<RouteEndpoint> Endpoints()
    {
        using var _ = factory.CreateClient();
        return factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();
    }

    private static string Route(RouteEndpoint e) => "/" + (e.RoutePattern.RawText ?? "").TrimStart('/');
    private static string[] Methods(RouteEndpoint e) => e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.ToArray() ?? ["GET"];
    private static bool IsPublic(RouteEndpoint e) => e.Metadata.GetMetadata<IAllowAnonymous>() is not null;

    [SqlServerFact]
    public void Every_endpoint_is_protected_licence_gated_and_reviewed()
    {
        var problems = new List<string>();
        var eps = Endpoints();
        Assert.True(eps.Count > 60, $"Only {eps.Count} endpoints found – inventory is not seeing the app.");
        foreach (var e in eps)
        {
            var route = Route(e);
            var name = $"{string.Join(",", Methods(e))} {route}";
            var area = Areas.FirstOrDefault(a => route.StartsWith(a.Prefix, StringComparison.OrdinalIgnoreCase));
            if (area.Prefix is null) { problems.Add($"{name}: not in any known area – review its security and add it to the inventory."); continue; }
            if (area.Module is { } module && e.Metadata.GetMetadata<RequiresModuleAttribute>()?.ModuleId != module)
                problems.Add($"{name}: must be gated by the '{module}' licence (RequireModule).");
            if (IsPublic(e))
            {
                var allowed = PublicAllowList.FirstOrDefault(p => string.Equals(p.Route.TrimEnd('/'), route.TrimEnd('/'), StringComparison.OrdinalIgnoreCase));
                if (allowed.Route is null) problems.Add($"{name}: is public but not on the reviewed allow-list.");
                else if (allowed.RateLimited && e.Metadata.GetMetadata<EnableRateLimitingAttribute>() is null) problems.Add($"{name}: public endpoint must be rate-limited.");
                continue;
            }
            var policies = e.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(a => a.Policy).Where(p => p is not null).ToList();
            if (policies.Count == 0 && !AnySignedInUser.Contains(route)) problems.Add($"{name}: needs a specific permission (RequireAuthorization(Permissions.X)).");
            foreach (var p in policies)
                if (!Permissions.All.Contains(p!) && !(Permissions.AnyOfPolicies.Contains(p!) && p!.Split('|').All(Permissions.All.Contains))) problems.Add($"{name}: unknown permission '{p}'.");
        }
        Assert.True(problems.Count == 0, "Endpoint security problems:\n" + string.Join("\n", problems));
    }

    /// <summary>0.40.0 (ADR 0057): calendars are shown only inside BrightPAS – subscription feeds (ICS/iCal) work without signing in, so there are none.</summary>
    [SqlServerFact]
    public void No_endpoint_offers_a_calendar_feed()
    {
        var feeds = Endpoints().Select(Route).Where(r => r.EndsWith(".ics", StringComparison.OrdinalIgnoreCase) || r.Contains("ical", StringComparison.OrdinalIgnoreCase)
            || r.Contains("/feed", StringComparison.OrdinalIgnoreCase) || r.Contains("webcal", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.True(feeds.Count == 0, "Calendar feeds found: " + string.Join(", ", feeds));
    }

    [Fact]
    public void Every_available_module_has_a_route_area()
    {
        foreach (var m in ProductModules.All.Where(m => m.Available))
            Assert.True(Areas.Any(a => a.Module == m.Id), $"Module '{m.Id}' is available but has no entry in the endpoint security inventory.");
    }

    private static string Fill(string route) => Regex.Replace(route, @"\{([^}:*]+)(:[^}]*)?\}", m =>
        m.Groups[2].Value.Contains("guid") ? Guid.NewGuid().ToString() : m.Groups[2].Value.Contains("int") ? "1" : "zz" + Guid.NewGuid().ToString("N"));

    private IEnumerable<(string Method, string Url, RouteEndpoint E)> Probeable() =>
        Endpoints().Where(e => Route(e).StartsWith("/api/", StringComparison.Ordinal) && !Route(e).Contains("**")).SelectMany(e => Methods(e).Select(m => (m, Fill(Route(e)), e)));

    [SqlServerFact]
    public async Task Anonymous_attacker_gets_nothing_from_any_endpoint()
    {
        await LicenceEverythingAsync();
        using var c = factory.NewClient();
        var problems = new List<string>();
        foreach (var (method, url, e) in Probeable())
        {
            if (url.StartsWith("/api/auth/", StringComparison.Ordinal) || url.StartsWith("/api/setup/", StringComparison.Ordinal)) continue; // covered by the sign-in tests
            using var req = new HttpRequestMessage(new HttpMethod(method), url) { Content = method == "GET" ? null : new StringContent("{}", Encoding.UTF8, "application/json") };
            var res = await c.SendAsync(req);
            var ok = IsPublic(e) ? res.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest or HttpStatusCode.TooManyRequests or HttpStatusCode.UnsupportedMediaType or HttpStatusCode.Unauthorized
                                 : res.StatusCode == HttpStatusCode.Unauthorized;
            if (!ok && IsPublic(e) && url == "/api/regional" && res.StatusCode == HttpStatusCode.OK) ok = true; // 0.44.0: formats only, the same for everyone
            if (!ok) problems.Add($"{method} {url} -> {(int)res.StatusCode}");
        }
        Assert.True(problems.Count == 0, "Anonymous requests that were not refused:\n" + string.Join("\n", problems));
    }

    [SqlServerFact]
    public async Task State_changing_requests_without_the_csrf_header_are_refused()
    {
        // A signed-in administrator's browser tricked by another website: the cookie is sent, the custom header is not.
        using var c = await SignInAsync("csrf.sec", DefaultRoles.SystemAdministrator);
        c.DefaultRequestHeaders.Remove("X-BrightPAS-Request");
        var problems = new List<string>();
        // Machine-to-machine endpoints ignore cookies and authenticate with their own keys, so CSRF does not apply to them.
        foreach (var (method, url, _) in Probeable().Where(p => p.Method != "GET" && !p.Url.StartsWith("/api/hooks/", StringComparison.Ordinal) && !p.Url.StartsWith("/api/integration/in/", StringComparison.Ordinal) && p.Url != "/api/mcp" && p.Url != "/api/scribe/inbound"))
        {
            var res = await c.SendAsync(new HttpRequestMessage(new HttpMethod(method), url) { Content = new StringContent("{}", Encoding.UTF8, "application/json") });
            // 429: the shared patient-link rate limit (spent by other tests) refused it before the CSRF check – still refused, nothing ran.
            if (res.StatusCode is not (HttpStatusCode.BadRequest or HttpStatusCode.TooManyRequests)) problems.Add($"{method} {url} -> {(int)res.StatusCode}");
        }
        Assert.True(problems.Count == 0, "Requests without the CSRF header that were not refused:\n" + string.Join("\n", problems));
    }

    [SqlServerFact]
    public async Task Low_privilege_user_is_refused_everything_outside_their_permissions()
    {
        await LicenceEverythingAsync();
        using var c = await SignInAsync("cssd.sec", DefaultRoles.CssdTechnician); // permissions: patient.view only
        var mine = DefaultRoles.Definitions[DefaultRoles.CssdTechnician].Permissions;
        var problems = new List<string>();
        foreach (var (method, url, e) in Probeable().Where(p => !IsPublic(p.E)))
        {
            var policies = e.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(a => a.Policy).Where(p => p is not null).ToList();
            if (policies.Count == 0 || policies.All(p => p!.Split('|').Any(mine.Contains))) continue; // "any of" policies: one permission is enough
            using var req = new HttpRequestMessage(new HttpMethod(method), url) { Content = method == "GET" ? null : new StringContent("{}", Encoding.UTF8, "application/json") };
            var res = await c.SendAsync(req);
            if (res.StatusCode != HttpStatusCode.Forbidden) problems.Add($"{method} {url} -> {(int)res.StatusCode}");
        }
        Assert.True(problems.Count == 0, "Requests by a user without permission that were not refused (403):\n" + string.Join("\n", problems));
    }

    [SqlServerFact]
    public async Task Sms_vendor_callback_rejects_wrong_keys_and_oversized_bodies()
    {
        await LicenceEverythingAsync();
        using var c = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var wrong = await c.PostAsJsonAsync("/api/hooks/sms/not-the-key/inbound", new { source = "+64211234567", content = "STOP" });
        Assert.Equal(HttpStatusCode.NotFound, wrong.StatusCode);
        string key;
        await using (var scope = factory.Services.CreateAsyncScope())
            key = await scope.ServiceProvider.GetRequiredService<BrightPAS.Modules.Reminders.ReminderService>().WebhookKeyAsync();
        var big = await c.PostAsync($"/api/hooks/sms/{key}/inbound", new StringContent("{\"source\":\"+64211234567\",\"content\":\"" + new string('x', 20_000) + "\"}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, big.StatusCode);
        var ok = await c.PostAsJsonAsync($"/api/hooks/sms/{key}/inbound", new { id = 99, source = "+64211234567", destination = "1234", content = "hello" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
    }

    private async Task LicenceEverythingAsync()
    {
        if (factory.Services.GetRequiredService<LicenceCache>().Status.AccessTo("reminders") == ModuleAccess.Full) return;
        await using var scope = factory.Services.CreateAsyncScope();
        var svc = scope.ServiceProvider.GetRequiredService<LicensingService>();
        var pem = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../licensing/dev/vendor-private-key.DEVELOPMENT-ONLY.pem"));
        using var key = System.Security.Cryptography.ECDsa.Create();
        key.ImportFromPem(pem);
        var text = LicenceCodec.Sign(new LicenceDocument
        {
            LicenceId = "BP-SEC-" + Guid.NewGuid().ToString("N")[..6],
            Customer = "Test",
            Edition = "Sandbox",
            IssuedAt = DateTimeOffset.UtcNow,
            ExpiresOn = new DateOnly(2030, 1, 1),
            InstallationCode = svc.InstallationCode(await svc.StateAsync()),
            Modules = ["*"],
            GraceDays = 0
        }, key);
        var r = await svc.InstallAsync(text, "admin", null);
        Assert.True(r.Ok, r.Error);
    }

    private async Task<HttpClient> SignInAsync(string userName, string role)
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            if (await users.FindByNameAsync(userName) is null)
            {
                var u = new PasUser { UserName = userName, DisplayName = userName };
                Assert.True((await users.CreateAsync(u, Pw)).Succeeded);
                await users.AddToRoleAsync(u, role);
            }
        }
        var c = factory.NewClient();
        await c.PostAsJsonAsync("/api/auth/login", new { userName, password = Pw });
        var begin = await (await c.PostAsJsonAsync("/api/auth/enrol/begin", new { })).Json();
        var done = await (await c.PostAsJsonAsync("/api/auth/enrol/complete", new { code = TestAuthenticator.Code(begin.GetProperty("sharedKey").GetString()!) })).Json();
        Assert.Equal("done", done.GetProperty("next").GetString());
        return c;
    }
}
