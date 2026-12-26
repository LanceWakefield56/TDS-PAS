using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Data;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>ADR 0110: the shared accounting library plugged into BrightPAS – permissions, licence, screens, audit trail and database.</summary>
public class AccountingWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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

    private async Task LicenceAsync(params string[] modules)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var svc = scope.ServiceProvider.GetRequiredService<LicensingService>();
        var pem = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../licensing/dev/vendor-private-key.DEVELOPMENT-ONLY.pem"));
        using var key = System.Security.Cryptography.ECDsa.Create();
        key.ImportFromPem(pem);
        var text = LicenceCodec.Sign(new LicenceDocument
        {
            LicenceId = "BP-ACC-" + Guid.NewGuid().ToString("N")[..6],
            Customer = "Test",
            Edition = "Sandbox",
            IssuedAt = DateTimeOffset.UtcNow,
            ExpiresOn = new DateOnly(2030, 1, 1),
            InstallationCode = svc.InstallationCode(await svc.StateAsync()),
            Modules = modules,
            GraceDays = 0,
        }, key);
        Assert.True((await svc.InstallAsync(text, "admin", null)).Ok);
    }

    private static HttpRequestMessage Page(string path)
    {
        var r = new HttpRequestMessage(HttpMethod.Get, path);
        r.Headers.Accept.ParseAdd("text/html,application/xhtml+xml");
        return r;
    }

    private static readonly object NewBooks = new { companyName = "Test Hospital", demo = false, gstRegistered = true, gstBasis = "Invoice", gstPeriodMonths = 2, yearEndMonth = 3 };

    [SqlServerFact]
    public async Task Accounting_works_inside_brightpas_with_its_permissions_licence_and_audit_trail()
    {
        await LicenceAsync("*");
        var finance = await SignInAsync("accfin", DefaultRoles.Finance);
        var nurse = await SignInAsync("accnurse", DefaultRoles.Nurse);
        using var anonymous = factory.NewClient();

        // The screens: signed-out people and people without the permission go to the start page, never to an empty error page.
        foreach (var c in new[] { anonymous, nurse })
        {
            var refused = await c.SendAsync(Page("/accounting/"));
            Assert.Equal(HttpStatusCode.Redirect, refused.StatusCode);
            Assert.Equal("/", refused.Headers.Location?.OriginalString);
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/accounting/js/app.js")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/accounting/state")).StatusCode);

        var page = await finance.SendAsync(Page("/accounting/"));
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("name=\"api\" content=\"/api/accounting/\"", await page.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Contains("wasm-unsafe-eval", Assert.Single(page.Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);
        Assert.DoesNotContain("wasm-unsafe-eval", Assert.Single((await finance.GetAsync("/health")).Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);

        // Changing anything needs the BrightPAS request header, which another website can't send.
        finance.DefaultRequestHeaders.Remove("X-BrightPAS-Request");
        Assert.Equal(HttpStatusCode.BadRequest, (await finance.PostAsJsonAsync("/api/accounting/setup", NewBooks)).StatusCode);
        finance.DefaultRequestHeaders.Add("X-BrightPAS-Request", "1");
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsJsonAsync("/api/accounting/setup", NewBooks)).StatusCode);
        var state = await (await finance.GetAsync("/api/accounting/state")).Json();
        Assert.Equal("accfin", state.GetProperty("user").GetString());
        Assert.True(state.GetProperty("canManage").GetBoolean());

        // An invoice, with its PDF made beside BrightPAS's own PDFs (both use the same PDF library and its shared font settings).
        var accounts = await (await finance.GetAsync("/api/accounting/accounts")).Json();
        var sales = accounts.EnumerateArray().First(a => a.GetProperty("code").GetString() == "200").GetProperty("id").GetInt32();
        var made = await finance.PostAsJsonAsync("/api/accounting/documents", new { type = "Invoice", contactName = "Acme", date = "2026-05-10", dueDate = "2026-05-30", approve = true, lines = new[] { new { description = "Room hire", quantity = 1, unitPrice = 100, accountId = sales, tax = "Gst" } } });
        Assert.Equal(HttpStatusCode.OK, made.StatusCode);
        var id = await made.Content.ReadFromJsonAsync<int>();
        var pdf = await finance.GetAsync($"/api/accounting/documents/{id}/pdf");
        Assert.True(pdf.IsSuccessStatusCode, await pdf.Content.ReadAsStringAsync());
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(BrightPAS.Web.Pdf.PdfReports.PlainText("After"), 0, 4), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await finance.PostAsJsonAsync("/api/accounting/contacts", new { name = "" })).StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var trail = await scope.ServiceProvider.GetRequiredService<PasDbContext>().AuditEvents.AsNoTracking().Where(a => a.EntityType == "Accounting").Select(a => new { a.UserId, a.Action, a.EntityId }).ToListAsync();
            Assert.Contains(trail, a => a is { UserId: "accfin", Action: "AccountingChanged", EntityId: "/api/accounting/documents" });
            Assert.Contains(trail, a => a.Action == "AccountingExported");
            Assert.DoesNotContain(trail, a => a.EntityId == "/api/accounting/contacts"); // refused, so nothing to record
            Assert.Equal("accounting", scope.ServiceProvider.GetRequiredService<BrightPas.Accounting.BooksDb>().Model.GetDefaultSchema());
        }
        Assert.Contains((await (await finance.GetAsync("/api/accounting/audit")).Json()).EnumerateArray(), a => a.GetProperty("user").GetString() == "accfin");

        // Without the licence nothing opens: the API says why and the screens go back to the start page.
        await LicenceAsync("billing");
        var unlicensed = await finance.GetAsync("/api/accounting/state");
        Assert.Equal(HttpStatusCode.Forbidden, unlicensed.StatusCode);
        Assert.Equal("module_not_licensed", (await unlicensed.Json()).GetProperty("error").GetString());
        Assert.Equal(HttpStatusCode.Redirect, (await finance.SendAsync(Page("/accounting/"))).StatusCode);
    }
}
