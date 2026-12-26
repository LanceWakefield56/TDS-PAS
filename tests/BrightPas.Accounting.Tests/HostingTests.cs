using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BrightPas.Accounting.Tests;

public sealed class HostingTests : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"bpa-test-{Guid.NewGuid():N}.db");
    public void Dispose() { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); foreach (var f in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(_file) + "*")) File.Delete(f); }

    private sealed class HeaderAuth(IOptionsMonitor<AuthenticationSchemeOptions> o, ILoggerFactory l, UrlEncoder e) : AuthenticationHandler<AuthenticationSchemeOptions>(o, l, e)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() => Task.FromResult(Request.Headers["X-Perm"].ToString() is { Length: > 0 } p ? AuthenticateResult.Success(new(new(new ClaimsIdentity([new(ClaimTypes.Name, "host user"), .. p.Split(',').Select(x => new Claim("perm", x))], "Host")), "Host")) : AuthenticateResult.NoResult());
    }

    private async Task<WebApplication> StartAsync(SignInMode mode, string prefix = "", IPAddress? from = null, bool licensed = true)
    {
        var b = WebApplication.CreateBuilder(); b.Logging.ClearProviders(); b.WebHost.UseTestServer();
        if (mode == SignInMode.HostApplication) { b.Services.AddAuthentication("Host").AddScheme<AuthenticationSchemeOptions, HeaderAuth>("Host", null); b.Services.AddAuthorizationBuilder().AddPolicy("acc.view", p => p.RequireClaim("perm", "view")).AddPolicy("acc.edit", p => p.RequireClaim("perm", "edit")).AddPolicy("acc.manage", p => p.RequireClaim("perm", "manage")); }
        b.Services.AddBrightPasAccounting(o =>
        {
            o.ConnectionString = $"Data Source={_file}"; o.SignIn = mode; o.SetupCode = "code-123";
            if (mode == SignInMode.HostApplication) { (o.ViewPolicy, o.EditPolicy, o.ManagePolicy) = ("acc.view", "acc.edit", "acc.manage"); o.ConfigureEndpoints = g => g.AddEndpointFilter((c, next) => licensed ? next(c) : ValueTask.FromResult<object?>(Results.StatusCode(402))); }
        });
        var app = b.Build(); app.Use((c, next) => { c.Connection.RemoteIpAddress = from ?? IPAddress.Loopback; c.Response.Headers["Content-Security-Policy"] = "default-src 'self'; style-src 'self'; frame-ancestors 'none'"; return next(c); });
        if (mode != SignInMode.ThisComputer) { app.UseAuthentication(); app.UseAuthorization(); }
        app.MapBrightPasAccounting(prefix); await app.Services.MigrateBrightPasAccountingAsync(); await app.StartAsync(); return app;
    }
    private static HttpClient Client(WebApplication app, string? perms = null) { var c = app.GetTestClient(); c.DefaultRequestHeaders.Add("X-BrightPas", "1"); if (perms is not null) c.DefaultRequestHeaders.Add("X-Perm", perms); return c; }
    private static readonly object NewBooks = new { companyName = "T", demo = false, gstRegistered = true, gstBasis = "Payments", gstPeriodMonths = 2, yearEndMonth = 3 };

    [Fact]
    public async Task Plugged_into_another_application_it_uses_that_applications_permissions_and_licence()
    {
        await using var app = await StartAsync(SignInMode.HostApplication, "/accounting"); Assert.Equal(HttpStatusCode.Unauthorized, (await Client(app).GetAsync("/accounting/")).StatusCode); Assert.Equal(HttpStatusCode.Unauthorized, (await Client(app).GetAsync("/accounting/api/state")).StatusCode);
        var view = Client(app, "view"); Assert.Equal(HttpStatusCode.Forbidden, (await view.PostAsJsonAsync("/accounting/api/setup", NewBooks)).StatusCode); (await Client(app, "view,edit,manage").PostAsJsonAsync("/accounting/api/setup", NewBooks)).EnsureSuccessStatusCode();
        var page = await view.GetAsync("/accounting/"); page.EnsureSuccessStatusCode(); Assert.Contains("wasm-unsafe-eval", page.Headers.GetValues("Content-Security-Policy").Single()); Assert.Equal("/accounting/", (await view.GetAsync("/accounting")).Headers.Location?.OriginalString);
        (await view.GetAsync("/accounting/api/accounts")).EnsureSuccessStatusCode(); Assert.Equal(HttpStatusCode.Forbidden, (await view.PostAsJsonAsync("/accounting/api/contacts", new { name = "A" })).StatusCode); (await Client(app, "view,edit").PostAsJsonAsync("/accounting/api/contacts", new { name = "A" })).EnsureSuccessStatusCode(); Assert.Equal(HttpStatusCode.NotFound, (await view.GetAsync("/api/state")).StatusCode);
        var api = app.Services.GetRequiredService<EndpointDataSource>().Endpoints; Assert.NotEmpty(api); Assert.All(api, e => Assert.NotNull(e.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAuthorizeData>()?.Policy));
    }

    [Fact]
    public async Task Licence_gate_covers_every_address() { await using var app = await StartAsync(SignInMode.HostApplication, "/accounting", licensed: false); foreach (var u in new[] { "/accounting/", "/accounting/api/state" }) Assert.Equal(402, (int)(await Client(app, "view").GetAsync(u)).StatusCode); }

    [Fact]
    public async Task Standalone_books_only_open_on_their_own_computer()
    {
        await using (var app = await StartAsync(SignInMode.ThisComputer, from: IPAddress.Parse("192.168.1.9"))) Assert.Equal(HttpStatusCode.Forbidden, (await Client(app).GetAsync("/api/state")).StatusCode);
        await using var local = await StartAsync(SignInMode.ThisComputer); (await Client(local).GetAsync("/api/state")).EnsureSuccessStatusCode(); Assert.Equal(HttpStatusCode.Forbidden, (await Client(local).GetAsync("http://evil.example/api/state")).StatusCode); Assert.Equal(HttpStatusCode.BadRequest, (await local.GetTestClient().PostAsJsonAsync("/api/setup", NewBooks)).StatusCode);
    }

    [Fact]
    public async Task Hosted_books_need_a_sign_in_and_the_first_owner_needs_the_code()
    {
        await using var app = await StartAsync(SignInMode.Accounts, from: IPAddress.Parse("192.168.1.9")); var c = Client(app); Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/accounts")).StatusCode); Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsJsonAsync("/api/setup", NewBooks)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/first-owner", new { userName = "lee", password = "correct horse battery" })).StatusCode); var made = await c.PostAsJsonAsync("/api/first-owner", new { userName = "lee", password = "correct horse battery", setupCode = "code-123" }); made.EnsureSuccessStatusCode();
        c.DefaultRequestHeaders.Add("Cookie", made.Headers.GetValues("Set-Cookie").Single().Split(';')[0]); (await c.PostAsJsonAsync("/api/setup", NewBooks)).EnsureSuccessStatusCode(); (await c.GetAsync("/api/users")).EnsureSuccessStatusCode(); Assert.Equal(HttpStatusCode.BadRequest, (await Client(app).PostAsJsonAsync("/api/first-owner", new { userName = "eve", password = "correct horse battery", setupCode = "code-123" })).StatusCode);
    }

    [Fact]
    public async Task Credits_can_be_made_used_and_read_back_over_the_web()
    {
        await using var app = await StartAsync(SignInMode.ThisComputer); var c = Client(app); (await c.PostAsJsonAsync("/api/setup", NewBooks)).EnsureSuccessStatusCode(); var accounts = await c.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/accounts"); var sales = accounts.EnumerateArray().First(a => a.GetProperty("code").GetString() == "200").GetProperty("id").GetInt32();
        async Task<int> Save(string type, int price, int? creditFor) { var r = await c.PostAsJsonAsync("/api/documents", new { type, contactName = "Acme", date = "2026-05-10", dueDate = "2026-05-30", amountsIncludeGst = false, approve = true, creditForId = creditFor, lines = new[] { new { description = "x", quantity = 1, unitPrice = price, accountId = sales, tax = "Gst" } } }); r.EnsureSuccessStatusCode(); return await r.Content.ReadFromJsonAsync<int>(); }
        var invoice = await Save("Invoice", 100, null); var credit = await Save("CreditNote", 40, invoice); var d = await c.GetFromJsonAsync<System.Text.Json.JsonElement>($"/api/documents/{invoice}"); Assert.Equal(4600, d.GetProperty("paid").GetInt64()); Assert.Equal(credit, d.GetProperty("payments")[0].GetProperty("otherId").GetInt32());
        Assert.Equal(2, (await c.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/documents?type=Invoice&show=all")).GetArrayLength()); Assert.Equal(1, (await c.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/documents?type=Invoice&show=credits")).GetArrayLength()); foreach (var u in new[] { $"documents/{credit}/opposite", $"documents/{credit}/email", $"documents/{credit}/pdf", "contacts", "home", "mail" }) (await c.GetAsync("/api/" + u)).EnsureSuccessStatusCode();
    }
}
