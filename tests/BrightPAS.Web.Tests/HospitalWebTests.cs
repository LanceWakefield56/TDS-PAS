using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Core.Organisation;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Modules.Ed;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.68.0: hospitals with their own time zone and currency, staff by hospital, separated lists and use per hospital.</summary>
public class HospitalWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";
    private const int Port = 11197;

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
            LicenceId = "BP-HOS-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Hospitals_keep_their_own_clock_and_lists_can_be_separated()
    {
        await LicenceAsync();
        var admin = await SignInAsync("hosadmin", DefaultRoles.SystemAdministrator);

        // A hospital in Sydney with its own zone and currency; a bad zone is refused.
        var bad = await admin.PostAsJsonAsync("/api/admin/hospitals", new { name = "Nowhere", timeZone = "Mars/Olympus", currency = "XXX" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var syd = await admin.PostAsJsonAsync("/api/admin/hospitals", new { name = "Test Sydney hospital", code = "TSY", timeZone = "Australia/Sydney", currency = "AUD", isActive = true });
        Assert.Equal(HttpStatusCode.OK, syd.StatusCode);
        var sydId = (await syd.Json()).GetProperty("id").GetGuid();
        Assert.Equal("AUD", SiteClock.Currency(sydId));
        Assert.Equal("Australia/Sydney", SiteClock.ZoneId(sydId));
        var jan = new DateTimeOffset(2027, 1, 15, 0, 0, 0, TimeSpan.Zero);
        Assert.Equal(TimeSpan.FromHours(11), SiteClock.ToSite(jan, sydId).Offset); // AEDT
        Assert.Equal(TimeSpan.FromHours(13), SiteClock.ToSite(jan, null).Offset);  // NZDT, the organisation's
        Assert.Equal(new DateTimeOffset(2027, 1, 15, 8, 0, 0, TimeSpan.FromHours(11)), SiteClock.FromLocal(sydId, new DateOnly(2027, 1, 15), new TimeOnly(8, 0)));
        Assert.StartsWith("A$", SiteClock.Money(sydId, 12.5m), StringComparison.Ordinal);
        var list = await (await admin.GetAsync("/api/admin/hospitals")).Json();
        Assert.Contains(list.GetProperty("hospitals").EnumerateArray(), h => h.GetProperty("code").GetString() == "TSY" && h.GetProperty("offset").GetString() is "+10:00" or "+11:00");

        // A nurse who works at Sydney only; an ED visit at each hospital.
        var nurse = await SignInAsync("hosnurse", DefaultRoles.Nurse);
        Guid mainId, pMain, pSyd;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var sp = scope.ServiceProvider;
            var core = sp.GetRequiredService<BrightPAS.Core.Data.PasDbContext>();
            mainId = (await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstAsync(core.Sites, s => s.Id != sydId && s.IsActive)).Id;
            var pats = sp.GetRequiredService<PatientService>();
            pMain = (await pats.RegisterAsync(new PatientRegistration("Hosmain", "Ana", new DateOnly(1980, 1, 2), BirthSex.Female, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
            pSyd = (await pats.RegisterAsync(new PatientRegistration("Hossyd", "Ben", new DateOnly(1981, 2, 3), BirthSex.Male, ConfirmedNotDuplicate: true), "reception")).Patient!.Id;
            var ed = sp.GetRequiredService<EdService>();
            Assert.Empty((await ed.ArriveAsync(new ArriveInput(pMain, ArrivalMode.WalkIn, "Sore arm", mainId), "nurse")).Errors);
            Assert.Empty((await ed.ArriveAsync(new ArriveInput(pSyd, ArrivalMode.WalkIn, "Sore leg", sydId), "nurse")).Errors);
        }
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/hospitals/staff", new { userName = "hosnurse", siteIds = new[] { sydId }, homeSiteId = sydId })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/hospitals/staff", new { userName = "hosnurse", siteIds = new[] { sydId }, homeSiteId = mainId })).StatusCode);

        async Task<List<Guid>> Board(HttpClient c) => [.. (await (await c.GetAsync("/api/ed/board")).Json()).EnumerateArray().Select(r => r.GetProperty("patientId").GetGuid())];

        // Separation off (default): the nurse sees both hospitals.
        Assert.Contains(pMain, await Board(nurse));
        Assert.Contains(pSyd, await Board(nurse));
        // Separation on: the nurse sees Sydney only; the administrator still sees both.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/hospitals/separate", new { separate = true })).StatusCode);
        var mine = await Board(nurse);
        Assert.DoesNotContain(pMain, mine);
        Assert.Contains(pSyd, mine);
        var all = await Board(admin);
        Assert.Contains(pMain, all);
        var me = await (await nurse.GetAsync("/api/hospitals")).Json();
        Assert.Equal(sydId, me.GetProperty("home").GetGuid());
        Assert.Single(me.GetProperty("hospitals").EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/hospitals/separate", new { separate = false })).StatusCode);

        // Use per hospital, and the nurse may not open hospital administration.
        var usage = await (await admin.GetAsync("/api/admin/hospitals/usage")).Json();
        var sydRow = usage.GetProperty("hospitals").EnumerateArray().Single(h => h.GetProperty("siteId").GetGuid() == sydId);
        Assert.Equal(1, sydRow.GetProperty("staffAssigned").GetInt32());
        Assert.Equal(1, sydRow.GetProperty("edVisits").GetInt32());
        Assert.True(usage.GetProperty("licence").GetProperty("activeUsers").GetInt32() >= 2);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/admin/hospitals")).StatusCode);
    }
}
