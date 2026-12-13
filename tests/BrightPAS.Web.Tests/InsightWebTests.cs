using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.76.0: report builder, warehouse, governance and government returns through the web API, and who may do what.</summary>
public class InsightWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";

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

    private async Task LicenceAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var svc = scope.ServiceProvider.GetRequiredService<LicensingService>();
        var pem = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../licensing/dev/vendor-private-key.DEVELOPMENT-ONLY.pem"));
        using var key = System.Security.Cryptography.ECDsa.Create();
        key.ImportFromPem(pem);
        var text = LicenceCodec.Sign(new LicenceDocument
        {
            LicenceId = "BP-INSIGHT-" + Guid.NewGuid().ToString("N")[..6],
            Customer = "Test",
            Edition = "Sandbox",
            IssuedAt = DateTimeOffset.UtcNow,
            ExpiresOn = new DateOnly(2030, 1, 1),
            InstallationCode = svc.InstallationCode(await svc.StateAsync()),
            Modules = ["*"],
            GraceDays = 0,
        }, key);
        Assert.True((await svc.InstallAsync(text, "admin", null)).Ok);
    }

    [SqlServerFact]
    public async Task Reporting_platform_works_through_the_api_with_role_checks()
    {
        await LicenceAsync();
        await using (var scope = factory.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<PatientService>().RegisterAsync(new PatientRegistration("Insightweb", "Mere", new DateOnly(1980, 2, 29), BirthSex.Female, ConfirmedNotDuplicate: true), "reception");
        var coder = await SignInAsync("incoder", DefaultRoles.ClinicalCoder);
        var finance = await SignInAsync("infin", DefaultRoles.Finance);
        var privacy = await SignInAsync("inpriv", DefaultRoles.PrivacyOfficer);
        var it = await SignInAsync("init", DefaultRoles.IntegrationAdministrator);
        var desk = await SignInAsync("indesk", DefaultRoles.Reception);

        // Report builder: reception has no access; finance sees counts but not names; the coder sees names.
        Assert.Equal(HttpStatusCode.Forbidden, (await desk.GetAsync("/api/reports/datasets")).StatusCode);
        var ds = await (await finance.GetAsync("/api/reports/datasets")).Json();
        Assert.False(ds.GetProperty("identifiable").GetBoolean());
        Assert.Contains(ds.GetProperty("datasets").EnumerateArray(), d => d.GetProperty("id").GetString() == "patients");
        Assert.Equal(HttpStatusCode.BadRequest, (await finance.PostAsJsonAsync("/api/reports/run", new { definition = new { dataset = "patients", columns = new[] { "name" } } })).StatusCode);
        var grouped = await (await finance.PostAsJsonAsync("/api/reports/run", new { definition = new { dataset = "patients", groupBy = "sex", days = 2 } })).Json();
        Assert.Contains(grouped.GetProperty("rows").EnumerateArray(), r => r[0].GetString() == "Female");
        var named = await (await coder.PostAsJsonAsync("/api/reports/run", new { definition = new { dataset = "patients", columns = new[] { "name", "dob" }, filters = new[] { new { column = "name", op = "contains", value = "insightweb" } }, days = 2 } })).Json();
        Assert.Equal("INSIGHTWEB, Mere", named.GetProperty("rows")[0][0].GetString());
        Assert.Equal("1980-02-29", named.GetProperty("rows")[0][1].GetString());
        var saved = await (await coder.PostAsJsonAsync("/api/reports/saved", new { name = "Patients by sex", shared = true, definition = new { dataset = "patients", groupBy = "sex" } })).Json();
        Assert.Contains((await (await finance.GetAsync("/api/reports/saved")).Json()).EnumerateArray(), r => r.GetProperty("id").GetGuid() == saved.GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.BadRequest, (await finance.DeleteAsync($"/api/reports/saved/{saved.GetProperty("id").GetGuid()}")).StatusCode);
        var x = await finance.PostAsJsonAsync("/api/reports/export", new { definition = new { dataset = "patients", groupBy = "sex" }, format = "xlsx", export = new { protect = true, password = "Insight-test-pass-2026" } });
        Assert.Equal("application/zip", x.Content.Headers.ContentType?.MediaType);

        // Governance: restricting a dataset blocks the report builder until someone else approves access.
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.PutAsJsonAsync("/api/governance/catalogue", new { dataset = "patients", classification = "Restricted", owner = "CEO", retentionYears = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await privacy.PutAsJsonAsync("/api/governance/catalogue", new { dataset = "patients", classification = "Restricted", owner = "Privacy officer", retentionYears = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await finance.PostAsJsonAsync("/api/reports/run", new { definition = new { dataset = "patients", groupBy = "sex" } })).StatusCode);
        var req = await (await finance.PostAsJsonAsync("/api/governance/requests", new { dataset = "patients", purpose = "Monthly registrations for the board" })).Json();
        Assert.Equal(HttpStatusCode.OK, (await privacy.PostAsJsonAsync($"/api/governance/requests/{req.GetProperty("id").GetGuid()}/decide", new { approve = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsJsonAsync("/api/reports/run", new { definition = new { dataset = "patients", groupBy = "sex" } })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await privacy.PutAsJsonAsync("/api/governance/catalogue", new { dataset = "patients", classification = "Confidential", owner = "Privacy officer", retentionYears = 10 })).StatusCode);

        // Warehouse: integration admins load; BI connection files carry no password.
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.PostAsJsonAsync("/api/warehouse/load", new { from = "2026-01-01", to = "2026-01-02" })).StatusCode);
        var today = BrightPAS.Core.NzTime.Today(TimeProvider.System);
        var load = await (await it.PostAsJsonAsync("/api/warehouse/load", new { from = today.AddDays(-1), to = today })).Json();
        Assert.True(load.GetProperty("facts").GetInt32() > 0);
        var pbids = await (await finance.GetAsync("/api/warehouse/connection/powerbi")).Content.ReadAsStringAsync();
        Assert.Contains("\"protocol\": \"tds\"", pbids, StringComparison.Ordinal);
        Assert.DoesNotContain("assword", pbids, StringComparison.OrdinalIgnoreCase);

        // Returns: coders build and download; finance can't.
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.PostAsJsonAsync("/api/returns", new { format = "AU-APC", from = today.AddDays(-30), to = today })).StatusCode);
        var ret = await (await coder.PostAsJsonAsync("/api/returns", new { format = "AU-APC", from = today.AddDays(-30), to = today })).Json();
        var dl = await coder.PostAsJsonAsync($"/api/returns/{ret.GetProperty("id").GetGuid()}/download", new { export = new { protect = true, password = "Insight-test-pass-2026" } });
        Assert.Equal("application/zip", dl.Content.Headers.ContentType?.MediaType);
        Assert.Equal(3, (await (await coder.GetAsync("/api/returns/formats")).Json()).GetArrayLength());
    }
}
