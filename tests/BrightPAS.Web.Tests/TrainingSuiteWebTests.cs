using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.80.0: the training suite – tutorials, learning path, an ability test with hands-on tasks and quiz, the certificate PDF, and the manager view.</summary>
public class TrainingSuiteWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-TRN-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Ability_test_needs_every_task_and_gives_a_certificate()
    {
        await LicenceAsync();
        var nurse = await SignInAsync("trn-nurse", DefaultRoles.Nurse);
        var other = await SignInAsync("trn-other", DefaultRoles.Reception);

        var tutorials = await (await nurse.GetAsync("/api/training/tutorials")).Json();
        Assert.Contains(tutorials.EnumerateArray(), t => t.GetProperty("key").GetString() == "find-patient");
        var one = await nurse.GetAsync("/api/training/tutorials/find-patient");
        Assert.Equal(HttpStatusCode.OK, one.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await nurse.GetAsync("/api/training/tutorials/nope")).StatusCode);

        // Test mode only inside an ability test; steps must be in range.
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync("/api/training/tutorials/find-patient/runs", new { mode = "Test", stepsDone = 5 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync("/api/training/tutorials/find-patient/runs", new { mode = "Guided", stepsDone = 99 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync("/api/training/tutorials/getting-around/runs", new { mode = "Watch", stepsDone = 7 })).StatusCode);

        var path = await (await nurse.GetAsync("/api/training/path")).Json();
        Assert.Contains(path.EnumerateArray(), i => i.GetProperty("kind").GetString() == "demo" && i.GetProperty("done").GetBoolean());
        Assert.Contains(path.EnumerateArray(), i => i.GetProperty("key").GetString() == "WARD-NURSE");

        // A nurse can't take the front-desk test.
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsync("/api/training/tests/FRONT-DESK/start", null)).StatusCode);
        var start = await (await nurse.PostAsync("/api/training/tests/WARD-NURSE/start", null)).Json();
        var attempt = start.GetProperty("attemptId").GetString()!;
        var tasks = start.GetProperty("tasks").EnumerateArray().Select(t => t.GetProperty("key").GetString()!).ToList();
        Assert.NotEmpty(tasks);
        var def = BrightPAS.Modules.Adoption.TrainingCatalogue.Test("WARD-NURSE")!;
        var right = def.Questions.Select(q => q.Answer).ToArray();

        // Someone else can't add tasks to this attempt.
        Assert.Equal(HttpStatusCode.BadRequest, (await other.PostAsJsonAsync($"/api/training/tutorials/{tasks[0]}/runs", new { mode = "Test", stepsDone = 1, attemptId = attempt })).StatusCode);
        // Only the first task done: all answers right is still not a pass.
        var steps = BrightPAS.Modules.Adoption.TrainingCatalogue.Tutorial(tasks[0])!.Steps.Count;
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/training/tutorials/{tasks[0]}/runs", new { mode = "Test", stepsDone = steps, attemptId = attempt })).StatusCode);
        var fail = await (await nurse.PostAsJsonAsync($"/api/training/attempts/{attempt}/finish", new { answers = right })).Json();
        Assert.False(fail.GetProperty("passed").GetBoolean());
        Assert.True(fail.GetProperty("missed").GetArrayLength() > 0);
        Assert.Equal(HttpStatusCode.BadRequest, (await nurse.PostAsJsonAsync($"/api/training/attempts/{attempt}/finish", new { answers = right })).StatusCode);

        // Retake with every task done.
        start = await (await nurse.PostAsync("/api/training/tests/WARD-NURSE/start", null)).Json();
        attempt = start.GetProperty("attemptId").GetString()!;
        foreach (var k in tasks)
            Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/training/tutorials/{k}/runs", new { mode = "Test", stepsDone = BrightPAS.Modules.Adoption.TrainingCatalogue.Tutorial(k)!.Steps.Count, attemptId = attempt })).StatusCode);
        var pass = await (await nurse.PostAsJsonAsync($"/api/training/attempts/{attempt}/finish", new { answers = right })).Json();
        Assert.True(pass.GetProperty("passed").GetBoolean());
        Assert.StartsWith("CERT-", pass.GetProperty("certificateNo").GetString());
        var certId = pass.GetProperty("certificateId").GetString();

        var pdf = await nurse.PostAsJsonAsync($"/api/training/certificates/{certId}/pdf", new { export = new { protect = true, password = "Certificate-Pass-2026" } });
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"/api/training/certificates/{certId}/pdf", new { export = new { protect = true, password = "Certificate-Pass-2026" } })).StatusCode);

        // Manager view is for training managers only.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/training/admin/team")).StatusCode);
        var admin = await SignInAsync("trn-admin", DefaultRoles.SystemAdministrator);
        var team = await (await admin.GetAsync("/api/training/admin/team")).Json();
        Assert.Contains(team.GetProperty("team").EnumerateArray(), p => p.GetProperty("userName").GetString() == "trn-nurse" && p.GetProperty("passed").GetArrayLength() == 1);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/training/admin/suite-settings", new { retakeWaitHours = -1, certificateMonths = 24 })).StatusCode);
    }
}
