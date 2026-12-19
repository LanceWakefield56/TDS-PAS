using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.79.0: security awareness, training, helpdesk, data migration and finance links through the web API, and who may do what.</summary>
public class AdoptionWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-ADOPT-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Awareness_helpdesk_migration_and_erp_check_who_may_do_what()
    {
        await LicenceAsync();
        var privacy = await SignInAsync("adpriv", DefaultRoles.PrivacyOfficer);
        var nurse = await SignInAsync("adnurse", DefaultRoles.Nurse);
        var desk = await SignInAsync("addesk", DefaultRoles.Reception);
        var admin = await SignInAsync("adadmin", DefaultRoles.SystemAdministrator);
        var finance = await SignInAsync("adfin", DefaultRoles.Finance);

        // Everyone gets the lessons; only the privacy officer sees everyone's progress.
        var lessons = await (await nurse.GetAsync("/api/awareness/lessons")).Json();
        Assert.True(lessons.GetProperty("overdue").GetInt32() > 0);
        var lesson = await (await nurse.GetAsync("/api/awareness/lessons/phishing")).Json();
        Assert.False(lesson.GetProperty("questions")[0].TryGetProperty("answer", out _));
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/awareness/progress")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await privacy.GetAsync("/api/awareness/progress")).StatusCode);
        var camp = await privacy.PostAsJsonAsync("/api/awareness/campaigns", new { name = "Test practice", template = "parcel", role = DefaultRoles.Nurse });
        Assert.Equal(HttpStatusCode.OK, camp.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/awareness/campaigns", new { name = "x", template = "parcel" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await nurse.PostAsJsonAsync("/api/awareness/practice/not-a-token", new { })).StatusCode);

        // A real report becomes a high-priority security ticket only the reporter and IT can see.
        var rep = await (await nurse.PostAsJsonAsync("/api/awareness/reports", new { kind = "Phone", details = "Caller wanted my authenticator code" })).Json();
        Assert.False(rep.GetProperty("practice").GetBoolean());
        var number = rep.GetProperty("ticket").GetString();
        Assert.StartsWith("HD-", number, StringComparison.Ordinal);
        var mine = await (await nurse.GetAsync("/api/helpdesk/tickets")).Json();
        var ticket = mine.EnumerateArray().Single(t => t.GetProperty("number").GetString() == number);
        Assert.Equal("High", ticket.GetProperty("priority").GetString());
        var id = ticket.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NotFound, (await desk.GetAsync($"/api/helpdesk/tickets/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync($"/api/helpdesk/tickets/{id}", new { status = "Closed", priority = "Low" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/helpdesk/tickets/{id}", new { status = "Resolved", priority = "High", resolution = "Scam call – staff warned" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/helpdesk/summary")).StatusCode);

        // Migration is for administrators only.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/migration/batches")).StatusCode);
        var check = await (await admin.PostAsJsonAsync("/api/migration/check", new { fileName = "t.csv", text = "family_name,given_names,date_of_birth,sex\nAdtest,Una,1970-01-01,F\n" })).Json();
        Assert.Equal(1, check.GetProperty("ready").GetInt32());

        // Finance files are protected exports for finance staff.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/erp/settings")).StatusCode);
        var today = BrightPAS.Core.NzTime.Today(TimeProvider.System);
        var journal = await finance.PostAsJsonAsync("/api/erp/journal", new { from = today.AddDays(-7), to = today, export = new { protect = true, password = "Adoption-Test-2026!" } });
        Assert.True(journal.StatusCode == HttpStatusCode.OK || (await journal.Content.ReadAsStringAsync()).Contains("No invoices", StringComparison.Ordinal)); // an empty test database may have none
        Assert.Equal(HttpStatusCode.OK, (await finance.GetAsync("/api/erp/settings")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await finance.PostAsJsonAsync("/api/erp/journal", new { from = today.AddDays(-200), to = today, export = new { protect = true, password = "Adoption-Test-2026!" } })).StatusCode);
    }
}
