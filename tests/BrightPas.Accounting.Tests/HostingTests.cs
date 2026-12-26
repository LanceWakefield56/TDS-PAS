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

    private async Task<WebApplication> StartAsync(SignInMode mode, string prefix = "", IPAddress? from = null, bool licensed = true, bool insist = false)
    {
        var b = WebApplication.CreateBuilder(); b.Logging.ClearProviders(); b.WebHost.UseTestServer();
        if (mode == SignInMode.HostApplication) { b.Services.AddAuthentication("Host").AddScheme<AuthenticationSchemeOptions, HeaderAuth>("Host", null); b.Services.AddAuthorizationBuilder().AddPolicy("acc.view", p => p.RequireClaim("perm", "view")).AddPolicy("acc.edit", p => p.RequireClaim("perm", "edit")).AddPolicy("acc.manage", p => p.RequireClaim("perm", "manage")).AddPolicy("acc.approve", p => p.RequireClaim("perm", "approve")); }
        b.Services.AddBrightPasAccounting(o =>
        {
            o.ConnectionString = $"Data Source={_file}"; o.SignIn = mode; o.SetupCode = "code-123";
            if (mode == SignInMode.HostApplication) { (o.ViewPolicy, o.EditPolicy, o.ManagePolicy, o.ApprovePolicy) = ("acc.view", "acc.edit", "acc.manage", "acc.approve"); o.ExportRules = _ => Task.FromResult(new ExportRules(insist, 10)); o.ConfigureEndpoints = g => g.AddEndpointFilter((c, next) => licensed ? next(c) : ValueTask.FromResult<object?>(Results.StatusCode(402))); }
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
        Assert.Equal(2, (await c.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/documents?type=Invoice&show=all")).GetArrayLength()); Assert.Equal(1, (await c.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/documents?type=Invoice&show=credits")).GetArrayLength()); foreach (var u in new[] { $"documents/{credit}/opposite", $"documents/{credit}/email", "contacts", "home", "mail" }) (await c.GetAsync("/api/" + u)).EnsureSuccessStatusCode(); (await c.PostAsJsonAsync($"/api/documents/{credit}/pdf", new { })).EnsureSuccessStatusCode();
    }

    private static async Task<int> SaveAsync(HttpClient c, string path, object body) { var r = await c.PostAsJsonAsync(path, body); Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync()); return await r.Content.ReadFromJsonAsync<int>(); }
    private static async Task<int> AccountAsync(HttpClient c, string api, string code) => (await c.GetFromJsonAsync<System.Text.Json.JsonElement>(api + "accounts")).EnumerateArray().First(a => a.GetProperty("code").GetString() == code).GetProperty("id").GetInt32();

    [Fact]
    public async Task Only_someone_with_the_approve_permission_can_approve_a_bill_that_was_sent()
    {
        await using var app = await StartAsync(SignInMode.HostApplication, "/accounting"); const string api = "/accounting/api/"; var owner = Client(app, "view,edit,manage"); (await owner.PostAsJsonAsync(api + "setup", NewBooks)).EnsureSuccessStatusCode();
        // Everyone here is "host user", so the bill has to look as if someone else sent it.
        using (var scope = app.Services.CreateScope()) { var x = scope.ServiceProvider.GetRequiredService<BooksContext>(); (await x.CompanyAsync()).BillApproval = true; await x.Db.SaveChangesAsync(); }
        var bill = await SaveAsync(owner, api + "documents", new { type = "Bill", contactName = "Acme", date = "2026-05-10", dueDate = "2026-05-30", approve = true, lines = new[] { new { description = "x", quantity = 1, unitPrice = 10, accountId = await AccountAsync(owner, api, "400"), tax = "None" } } });
        Assert.Equal("host user", (await owner.GetFromJsonAsync<System.Text.Json.JsonElement>($"{api}documents/{bill}")).GetProperty("submittedBy").GetString()); Assert.Equal(1, (await owner.GetFromJsonAsync<System.Text.Json.JsonElement>(api + "approvals")).GetProperty("bills").GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsJsonAsync($"{api}documents/{bill}/sign-off", new { })).StatusCode); var approver = Client(app, "view,approve"); Assert.Equal(HttpStatusCode.BadRequest, (await approver.PostAsJsonAsync($"{api}documents/{bill}/sign-off", new { total = 1000 })).StatusCode);
        using (var scope = app.Services.CreateScope()) { var x = scope.ServiceProvider.GetRequiredService<BooksContext>(); (await x.Db.Documents.FindAsync(bill))!.SubmittedBy = "Someone else"; await x.Db.SaveChangesAsync(); }
        Assert.Contains("has changed", await (await approver.PostAsJsonAsync($"{api}documents/{bill}/sign-off", new { total = 999 })).Content.ReadAsStringAsync(), StringComparison.Ordinal);
        (await approver.PostAsJsonAsync($"{api}documents/{bill}/sign-off", new { total = 1000 })).EnsureSuccessStatusCode(); Assert.Equal("Approved", (await owner.GetFromJsonAsync<System.Text.Json.JsonElement>($"{api}documents/{bill}")).GetProperty("status").GetString());
    }

    [Fact]
    public async Task When_the_host_insists_no_file_leaves_without_a_password()
    {
        await using var app = await StartAsync(SignInMode.HostApplication, "/accounting", insist: true); const string api = "/accounting/api/"; var c = Client(app, "view,edit,manage"); (await c.PostAsJsonAsync(api + "setup", NewBooks)).EnsureSuccessStatusCode(); Assert.True((await c.GetFromJsonAsync<System.Text.Json.JsonElement>(api + "state")).GetProperty("exports").GetProperty("required").GetBoolean());
        foreach (var path in new[] { "export", "reports/journal.csv?from=2026-01-01&to=2026-12-31" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync(api + path, new { name = "profit.csv", text = "a,b" })).StatusCode); var file = await c.PostAsJsonAsync(api + path, new { name = "profit.csv", text = "a,b", password = "correct horse battery" }); file.EnsureSuccessStatusCode(); Assert.EndsWith(".zip", file.Content.Headers.ContentDisposition!.FileNameStar, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Every_new_screen_can_be_read_and_the_simple_things_saved()
    {
        await using var app = await StartAsync(SignInMode.ThisComputer); const string api = "/api/"; var c = Client(app); (await c.PostAsJsonAsync("/api/setup", NewBooks)).EnsureSuccessStatusCode(); var sales = await AccountAsync(c, api, "200"); var cost = await AccountAsync(c, api, "400");
        var dept = await SaveAsync(c, "/api/departments", new { name = "Theatre 1" }); Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/departments", new { name = "theatre 1" })).StatusCode);
        var line = new { description = "Rent {month}", quantity = 1, unitPrice = 100, accountId = sales, tax = "Gst", departmentId = dept }; var repeat = await SaveAsync(c, "/api/repeating", new { type = "Invoice", contactName = "Acme", frequency = "Monthly", startDate = "2030-01-01", dueDays = 20, dueRule = "DaysAfter", action = "SaveDraft", lines = new[] { line } });
        var order = await SaveAsync(c, "/api/orders", new { contactName = "Supplies", date = "2026-05-01", approve = true, lines = new[] { line with { accountId = cost } } }); var bill = await SaveAsync(c, $"/api/orders/{order}/bill", new { number = "B1", date = "2026-05-02", dueDate = "2026-05-20" }); var d = await c.GetFromJsonAsync<System.Text.Json.JsonElement>($"/api/documents/{bill}"); Assert.Equal(order, d.GetProperty("purchaseOrderId").GetInt32()); Assert.Equal(dept, d.GetProperty("lines")[0].GetProperty("departmentId").GetInt32());
        var contact = (await c.GetFromJsonAsync<System.Text.Json.JsonElement>($"/api/documents/{await SaveAsync(c, "/api/documents", new { type = "Invoice", contactName = "Acme", date = "2026-05-10", dueDate = "2026-05-30", approve = true, lines = new[] { line } })}")).GetProperty("contactId").GetInt32();
        foreach (var u in new[] { "repeating?type=Invoice", $"repeating/{repeat}", "departments", "approvals", "overdue", "payment-runs/due", "payment-runs", "budgets?year=2026-04-01", "budgets/last-year?year=2026-04-01", "reports/budget?from=2026-04-01&to=2026-06-30", "reports/departments?from=2026-04-01&to=2026-06-30", "assets", "orders", $"orders/{order}", $"orders/{order}/email", "posting", $"contacts/{contact}/statement", $"contacts/{contact}/statement/email", "home", "state", "accounts", "contacts" }) { var r = await c.GetAsync("/api/" + u); Assert.True(r.IsSuccessStatusCode, u + " " + await r.Content.ReadAsStringAsync()); }
        foreach (var u in new[] { $"orders/{order}/pdf", $"contacts/{contact}/statement/pdf", "backup" }) { var r = await c.PostAsJsonAsync("/api/" + u, new { password = "correct horse battery" }); Assert.True(r.IsSuccessStatusCode, u + " " + await r.Content.ReadAsStringAsync()); }
    }

    [Fact]
    public async Task The_regular_work_waits_for_the_books_and_then_makes_what_is_due_in_its_own_name()
    {
        await using var app = await StartAsync(SignInMode.ThisComputer); async Task Work() { using var scope = app.Services.CreateScope(); await scope.ServiceProvider.GetRequiredService<DailyWork>().RunAsync(default); }
        await Work();
        var c = Client(app); (await c.PostAsJsonAsync("/api/setup", NewBooks)).EnsureSuccessStatusCode(); await SaveAsync(c, "/api/repeating", new { type = "Invoice", contactName = "Acme", frequency = "Yearly", startDate = (await c.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/state")).GetProperty("today").GetString(), dueDays = 20, dueRule = "DaysAfter", action = "Approve", lines = new[] { new { description = "Rent", quantity = 1, unitPrice = 100, accountId = await AccountAsync(c, "/api/", "200"), tax = "Gst" } } });
        await Work(); await Work(); Assert.Equal(1, (await c.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/documents?type=Invoice&show=all")).GetArrayLength()); Assert.Contains("Automatic", await c.GetStringAsync("/api/audit"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_minus_total_in_the_import_file_becomes_a_credit_against_its_invoice()
    {
        await using var app = await StartAsync(SignInMode.ThisComputer); var c = Client(app); (await c.PostAsJsonAsync("/api/setup", NewBooks)).EnsureSuccessStatusCode();
        const string text = "ContactName,InvoiceNumber,Reference,InvoiceDate,DueDate,Description,Quantity,UnitAmount,AccountCode,TaxType\nAcme,INV-1,,01/05/2026,21/05/2026,Work,1,100,200,GST on Income\nAcme,CN-1,Credit for INV-1,02/05/2026,02/05/2026,Less,1,-40,200,GST on Income\n";
        foreach (var expected in new[] { 2, 0 }) { var r = await (await c.PostAsJsonAsync("/api/import/invoices", new { text, approve = true })).Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(); Assert.Equal((expected, 0), (r.GetProperty("added").GetInt32(), r.GetProperty("problems").GetArrayLength())); }
        var list = (await c.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/documents?type=Invoice&show=all")).EnumerateArray().ToDictionary(x => x.GetProperty("number").GetString()!); Assert.Equal((11500, 4600), (list["INV-1"].GetProperty("total").GetInt32(), list["INV-1"].GetProperty("paid").GetInt32())); Assert.Equal("CreditNote", list["CN-1"].GetProperty("type").GetString());
    }
}
