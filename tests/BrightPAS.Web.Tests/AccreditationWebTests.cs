using System.Net;
using System.Net.Http.Json;
using System.Text;
using ICSharpCode.SharpZipLib.Zip;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.92.0: policy files and accreditation through the API: who may do what, what staff can't see, and the evidence pack.</summary>
public class AccreditationWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-ACC-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Policies_and_accreditation_work_through_the_api_and_check_who_may_do_what()
    {
        await LicenceAsync();
        var quality = await SignInAsync("acquality", DefaultRoles.QualityManager);
        var privacy = await SignInAsync("acprivacy", DefaultRoles.PrivacyOfficer);
        var nurse = await SignInAsync("acnurse", DefaultRoles.Nurse);
        var pdf = Convert.ToBase64String(Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF"));
        async Task<string> Id(HttpResponseMessage r) { Assert.Equal(HttpStatusCode.OK, r.StatusCode); return (await r.Json()).GetProperty("id").GetString()!; }
        object Policy(string code, bool managersOnly) => new { code, title = "Title " + code, version = "1.0", owner = "DON", link = (string?)null, reviewBy = "2030-01-01", requiresAcknowledgement = false, isActive = true, kind = "Procedure", area = "Theatre", reviewMonths = 24, managersOnly };

        // Upload needs quality.manage; approval needs quality.policyapprove and a second person. Staff see the file only once it is approved.
        var p = await Id(await quality.PostAsJsonAsync("/api/quality/policies", Policy("AC-1", false)));
        var file = new { version = "1.0", fileName = "a.pdf", contentBase64 = pdf, changeNote = (string?)null };
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync($"/api/quality/policies/{p}/versions", file)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await privacy.PostAsJsonAsync($"/api/quality/policies/{p}/versions", file)).StatusCode);
        var v = await Id(await quality.PostAsJsonAsync($"/api/quality/policies/{p}/versions", file));
        Assert.Equal(HttpStatusCode.NotFound, (await nurse.GetAsync($"/api/quality/policies/versions/{v}/file")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync($"/api/quality/policies/versions/{v}/decide", new { approve = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await quality.PostAsJsonAsync($"/api/quality/policies/versions/{v}/decide", new { approve = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await privacy.PostAsJsonAsync($"/api/quality/policies/versions/{v}/decide", new { approve = true })).StatusCode);
        var opened = await nurse.GetAsync($"/api/quality/policies/versions/{v}/file");
        Assert.Equal("application/pdf", opened.Content.Headers.ContentType!.MediaType);
        Assert.Contains("sandbox", string.Join(" ", opened.Headers.GetValues("Content-Security-Policy")), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync($"/api/quality/policies/{p}/history")).StatusCode);

        // Managers-only documents are "not found" for staff, in the list, in search and by address.
        var secret = await Id(await quality.PostAsJsonAsync("/api/quality/policies", Policy("AC-2", true)));
        var sv = await Id(await quality.PostAsJsonAsync($"/api/quality/policies/{secret}/versions", new { version = "1.0", fileName = "b.pdf", contentBase64 = pdf, approvedOn = "2026-01-01", approvedBy = "Board" }));
        Assert.Equal(HttpStatusCode.NotFound, (await nurse.GetAsync($"/api/quality/policies/versions/{sv}/file")).StatusCode);
        Assert.DoesNotContain("AC-2", await (await nurse.GetAsync("/api/quality/policies")).Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.DoesNotContain("AC-2", await (await nurse.GetAsync("/api/quality/policies/search?q=title")).Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Contains("AC-2", await (await privacy.GetAsync("/api/quality/policies/search?q=title")).Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // Accreditation: nurses can't look, the privacy officer can look but not change.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/accreditation")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await privacy.GetAsync("/api/accreditation")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await privacy.PostAsJsonAsync("/api/accreditation/starter", new { key = "ngapaerewa" })).StatusCode);
        var std = await Id(await quality.PostAsJsonAsync("/api/accreditation/starter", new { key = "ngapaerewa" }));
        Assert.Equal(HttpStatusCode.BadRequest, (await quality.PostAsJsonAsync("/api/accreditation/starter", new { key = "ngapaerewa" })).StatusCode);
        var clause = (await (await quality.GetAsync($"/api/accreditation/{std}")).Json()).GetProperty("clauses")[0].GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await quality.PostAsJsonAsync($"/api/accreditation/clauses/{clause}/evidence", new { kind = "Policy", policyId = secret })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.PostAsJsonAsync($"/api/accreditation/clauses/{clause}", new { description = "Leaders", applies = true, assessment = "Met" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await privacy.GetAsync($"/api/accreditation/policyfile/{sv}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync($"/api/accreditation/policyfile/{sv}")).StatusCode);
        Assert.Contains("NZS 8134:2021 1.1", await (await quality.GetAsync($"/api/quality/policies/{secret}/history")).Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // The pack needs a password, and holds the index and the file.
        const string pw = "Correct-Horse-Battery-1";
        Assert.Equal(HttpStatusCode.BadRequest, (await quality.PostAsJsonAsync($"/api/accreditation/{std}/pack", new { export = new { protect = false } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await privacy.PostAsJsonAsync($"/api/accreditation/{std}/pack", new { export = new { protect = true, password = pw } })).StatusCode);
        var pack = await quality.PostAsJsonAsync($"/api/accreditation/{std}/pack", new { export = new { protect = true, password = pw } });
        Assert.Equal(HttpStatusCode.OK, pack.StatusCode);
        using var zip = new ZipFile(new MemoryStream(await pack.Content.ReadAsByteArrayAsync())) { Password = pw };
        var names = zip.Cast<ZipEntry>().Select(e => e.Name).ToList();
        Assert.Contains("Index.pdf", names);
        Assert.Contains("Index.csv", names);
        Assert.Single(names, n => n.StartsWith("Evidence/AC-2", StringComparison.Ordinal) && n.EndsWith(".pdf", StringComparison.Ordinal));
        using (var r = new StreamReader(zip.GetInputStream(zip.GetEntry("Index.csv")))) Assert.Contains("Evidence/AC-2", await r.ReadToEndAsync(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, (await quality.PostAsJsonAsync("/api/accreditation/gaps/download", new { export = new { protect = true, password = pw } })).StatusCode);
    }
}
