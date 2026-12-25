using System.Net;
using System.Net.Http.Json;
using BrightPAS.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Web.Tests;

/// <summary>0.44.0 Regional settings: administrators only, checked values, and formats readable before sign-in.</summary>
public class RegionalWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";

    private async Task<HttpClient> SignInAsync(string userName, string role)
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<BrightPAS.Identity.PasUser>>();
            if (await users.FindByNameAsync(userName) is null)
            {
                var u = new BrightPAS.Identity.PasUser { UserName = userName, DisplayName = userName };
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

    [SqlServerFact]
    public async Task Regional_settings_are_for_administrators_and_checked()
    {
        using var admin = await SignInAsync("regional.admin", BrightPAS.Identity.DefaultRoles.SystemAdministrator);
        using var nurse = await SignInAsync("regional.nurse", BrightPAS.Identity.DefaultRoles.Nurse);
        var nz = new { country = "NZ", currency = "NZD", timeZone = "Pacific/Auckland", taxName = "GST" };
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync("/api/admin/regional", nz)).StatusCode);

        var page = await (await admin.GetAsync("/api/admin/regional")).Json();
        Assert.Equal("NZ", page.GetProperty("settings").GetProperty("country").GetString());
        Assert.True(page.GetProperty("countries").GetArrayLength() >= 4);

        var bad = await admin.PutAsJsonAsync("/api/admin/regional", new { country = "NZ", currency = "XXX", timeZone = "Mars/Olympus", taxName = "GST" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal(2, (await bad.Json()).GetProperty("errors").GetArrayLength());
        // Saving New Zealand's own values changes nothing for other tests running at the same time.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/regional", nz)).StatusCode);

        using var anon = factory.NewClient();
        var pub = await (await anon.GetAsync("/api/regional")).Json();
        Assert.Equal("NZD", pub.GetProperty("currency").GetString());
        Assert.Equal("GST", pub.GetProperty("taxName").GetString());
        Assert.True(PatientRoutes.IsAllowed("GET", "/api/regional"));
        Assert.False(PatientRoutes.IsAllowed("PUT", "/api/admin/regional"));
        Assert.Equal("NZ", (await (await admin.GetAsync("/api/me")).Json()).GetProperty("regional").GetProperty("country").GetString());
    }

    [SqlServerFact]
    public async Task Patients_preferred_language_is_recorded_and_checked()
    {
        using var nurse = await SignInAsync("regional.nurse2", BrightPAS.Identity.DefaultRoles.Nurse);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync("/api/patients", new { familyName = "Lingua", givenNames = "Bad", dateOfBirth = "1980-02-29", sex = "Female", language = "xx-YY" })).StatusCode);
        var reg = await nurse.PostAsJsonAsync("/api/patients", new { familyName = "Lingua" + Guid.NewGuid().ToString("N")[..6], givenNames = "Ana" + Guid.NewGuid().ToString("N")[..6], dateOfBirth = "1980-02-29", sex = "Female", language = "es-MX" });
        Assert.Equal(System.Net.HttpStatusCode.Created, reg.StatusCode);
        var id = (await reg.Json()).GetProperty("id").GetString();
        Assert.Equal("es-MX", (await (await nurse.GetAsync($"/api/patients/{id}")).Json()).GetProperty("language").GetString());
        var put = await nurse.PutAsJsonAsync($"/api/patients/{id}/contact", new { language = "fr-FR" });
        Assert.Equal(System.Net.HttpStatusCode.OK, put.StatusCode);
        Assert.Equal("fr-FR", (await (await nurse.GetAsync($"/api/patients/{id}")).Json()).GetProperty("language").GetString());
    }
}
