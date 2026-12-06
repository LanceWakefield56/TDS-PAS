using System.Net;
using System.Net.Http.Json;
using BrightPAS.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Web.Tests;

/// <summary>0.43.0 Languages: each person's language, the starting language, and the organisation's own translations.</summary>
public class LanguageWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
    public async Task People_get_the_starting_language_until_they_choose_their_own()
    {
        using var admin = await SignInAsync("lang.admin", BrightPAS.Identity.DefaultRoles.SystemAdministrator);
        using var nurse = await SignInAsync("lang.nurse", BrightPAS.Identity.DefaultRoles.Nurse);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/appearance", new { theme = "auto", textSize = "normal", tips = true, language = "en-AU" })).StatusCode);
        // A look chosen before 0.43 (no language) still gets the starting language.
        Assert.Equal(HttpStatusCode.OK, (await nurse.PutAsJsonAsync("/api/me/preferences", new { theme = "dark", textSize = "normal", tips = true })).StatusCode);
        Assert.Equal("en-AU", (await (await nurse.GetAsync("/api/me")).Json()).GetProperty("ui").GetProperty("language").GetString());
        Assert.Equal(HttpStatusCode.OK, (await nurse.PutAsJsonAsync("/api/me/preferences", new { theme = "dark", textSize = "normal", tips = true, language = "es-MX" })).StatusCode);
        Assert.Equal("es-MX", (await (await nurse.GetAsync("/api/me")).Json()).GetProperty("ui").GetProperty("language").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PutAsJsonAsync("/api/me/preferences", new { theme = "dark", textSize = "normal", tips = true, language = "klingon" })).StatusCode);
    }

    [SqlServerFact]
    public async Task Organisation_translations_are_managed_by_administrators_and_read_by_anyone()
    {
        using var admin = await SignInAsync("lang.admin2", BrightPAS.Identity.DefaultRoles.SystemAdministrator);
        using var nurse = await SignInAsync("lang.nurse2", BrightPAS.Identity.DefaultRoles.Nurse);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync("/api/admin/languages/fr-FR", new { texts = new Dictionary<string, string> { ["Save"] = "x" } })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/languages/fr-FR", new { texts = new Dictionary<string, string> { ["Save"] = "Enregistrer" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/languages/fr-FR", new { texts = new Dictionary<string, string> { ["Valid until {0}."] = "Valable" } })).StatusCode);

        using var anon = factory.NewClient();
        var fr = await (await anon.GetAsync("/api/i18n/fr-FR")).Json();
        Assert.Equal("Enregistrer", fr.GetProperty("Save").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync("/api/i18n/xx-YY")).StatusCode);
        Assert.True(PatientRoutes.IsAllowed("GET", "/api/i18n/fr-FR")); // patients' pages reach it through the gateway
        Assert.False(PatientRoutes.IsAllowed("GET", "/api/admin/languages/fr-FR"));
    }
}
