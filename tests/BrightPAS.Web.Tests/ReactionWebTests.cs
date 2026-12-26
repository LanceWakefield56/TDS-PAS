using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.93.0: reaction reports through the API: who may use them, what the email says and hides, and that a test patient is never reported.</summary>
public class ReactionWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-RR-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Reactions_are_reported_to_medsafe_without_naming_the_patient()
    {
        await LicenceAsync();
        var reception = await SignInAsync("rrrec", DefaultRoles.Reception);
        var nurse = await SignInAsync("rrnurse", DefaultRoles.Nurse);
        var anaesthetist = await SignInAsync("rranaes", DefaultRoles.Anaesthetist);

        async Task<string> Patient(string family, bool test) => (await (await reception.PostAsJsonAsync("/api/patients",
            new { familyName = family, givenNames = "Hemi Rangi", dateOfBirth = test ? "1971-08-09" : "1960-02-03", sex = "Male", nhi = test ? "ZZZ0016" : null })).Json()).GetProperty("id").GetString()!;
        var pid = await Patient("Reactionreal", false);
        var day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-2).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        object Body(string patient, string reaction = "Itchy rash", string? phone = "03 555 0100") => new
        {
            patientId = patient,
            reaction,
            startedOn = day,
            outcome = "Recovering",
            seriousness = new[] { "Hospital", "LifeThreatening" },
            includeNhi = false,
            reporterName = "Nina Nurse",
            reporterProfession = "Nurse",
            reporterPhone = phone,
            medicines = new[] { new { name = "Cefazolin", isVaccine = false, role = "Suspect", dose = "2 g" } },
        };
        const string Root = "/api/medicines/reactions";
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync(Root)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync($"{Root}/start?patientId={pid}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await nurse.GetAsync($"{Root}/start?patientId={Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync(Root, Body(pid, ""))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync(Root, Body(Guid.NewGuid().ToString()))).StatusCode);

        // Without a way to contact the reporter it saves as a draft but can't be sent.
        var id = (await (await nurse.PostAsJsonAsync(Root, Body(pid, phone: null))).Json()).GetProperty("id").GetString();
        var saved = await (await nurse.GetAsync($"{Root}/{id}")).Json();
        Assert.Equal("Draft", saved.GetProperty("status").GetString());
        Assert.Equal(["LifeThreatening", "Hospital"], saved.GetProperty("seriousness").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(1, saved.GetProperty("missing").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync($"{Root}/{id}/email", new { draft = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PutAsJsonAsync($"{Root}/{id}", Body(pid))).StatusCode);

        // The Outlook draft goes to Medsafe, doesn't name the patient, and doesn't count as sent.
        var draft = await nurse.PostAsJsonAsync($"{Root}/{id}/email", new { draft = true });
        Assert.Equal(HttpStatusCode.OK, draft.StatusCode);
        var eml = await draft.Content.ReadAsStringAsync();
        Assert.Contains("carmreport@health.govt.nz", eml, StringComparison.Ordinal);
        Assert.DoesNotContain("Reactionreal", eml, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Draft", (await (await nurse.GetAsync($"{Root}/{id}")).Json()).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync($"{Root}/{id}/email", new { draft = false })).StatusCode); // no mail server set up
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync($"{Root}/{id}/sent", new { method = "Email" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"{Root}/{id}/sent", new { method = "OwnEmail", medsafeReference = "NZ-9" })).StatusCode);
        var sent = await (await nurse.GetAsync($"{Root}/{id}")).Json();
        Assert.Equal(("Sent", "NZ-9"), (sent.GetProperty("status").GetString(), sent.GetProperty("medsafeReference").GetString()));

        var pdf = await nurse.PostAsJsonAsync($"{Root}/{id}/pdf", new { export = new { protect = true, password = "Reaction-Test-2026!" } });
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);

        // One allergy alert per report, on the patient's record.
        Assert.Equal(HttpStatusCode.OK, (await anaesthetist.PostAsJsonAsync($"{Root}/{id}/alert", new { description = "Cefazolin – itchy rash", severity = "Critical" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anaesthetist.PostAsJsonAsync($"{Root}/{id}/alert", new { description = "Again", severity = "Critical" })).StatusCode);
        Assert.Contains("itchy rash", await (await nurse.GetAsync($"/api/medicines/patients/{pid}/allergies")).Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // A test patient is never reported to the real Medsafe.
        var testId = (await (await nurse.PostAsJsonAsync(Root, Body(await Patient("Reactiontest", true)))).Json()).GetProperty("id").GetString();
        foreach (var asDraft in new[] { true, false })
            Assert.Contains("test patient", await (await nurse.PostAsJsonAsync($"{Root}/{testId}/email", new { draft = asDraft })).Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // Only those who approve the rules change the address.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync($"{Root}/settings", new { email = "x@example.org" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anaesthetist.PutAsJsonAsync($"{Root}/settings", new { email = "nope" })).StatusCode);
    }
}
