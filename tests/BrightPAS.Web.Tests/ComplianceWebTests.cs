using System.Net;
using System.Net.Http.Json;
using BrightPAS.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Web.Tests;

/// <summary>0.50.0 (ADR 0067): compliance controls map and the privacy requests register.</summary>
public class ComplianceWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
    public async Task The_controls_map_covers_each_framework_with_live_state_and_only_privacy_staff_see_it()
    {
        using var po = await SignInAsync("comp.privacy", BrightPAS.Identity.DefaultRoles.PrivacyOfficer);
        using var nurse = await SignInAsync("comp.nurse", BrightPAS.Identity.DefaultRoles.Nurse);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/admin/compliance")).StatusCode);
        var r = await (await po.GetAsync("/api/admin/compliance")).Json();
        var rows = r.GetProperty("controls").EnumerateArray().ToList();
        Assert.True(rows.Count >= 15);
        foreach (var row in rows)
            foreach (var f in new[] { "iso27001", "nzism", "ism", "dspt", "hipaa", "how" })
                Assert.False(string.IsNullOrWhiteSpace(row.GetProperty(f).GetString()), $"{row.GetProperty("id")} has no {f}");
        Assert.Equal("ok", rows.Single(x => x.GetProperty("id").GetString() == "AC-1").GetProperty("status").GetString());
        Assert.Equal("fail", rows.Single(x => x.GetProperty("id").GetString() == "BC-1").GetProperty("status").GetString()); // never backed up in tests
        var csv = await po.PostAsJsonAsync("/api/admin/compliance/export", new { export = new { protect = true, password = "a long export password" } });
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
    }

    [SqlServerFact]
    public async Task Privacy_requests_get_a_due_date_need_an_outcome_to_close_and_show_when_overdue()
    {
        using var po = await SignInAsync("pr.privacy", BrightPAS.Identity.DefaultRoles.PrivacyOfficer);
        using var reception = await SignInAsync("pr.reception", BrightPAS.Identity.DefaultRoles.Reception);
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.GetAsync("/api/privacy/requests")).StatusCode);

        var bad = await po.PostAsJsonAsync("/api/privacy/requests", new { kind = "Nonsense", requestedBy = "" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var today = DateOnly.FromDateTime(BrightPAS.Core.NzTime.ToNz(DateTimeOffset.UtcNow).DateTime);
        var made = await (await po.PostAsJsonAsync("/api/privacy/requests", new { kind = "Access", requestedBy = "Test Patient (self)", details = "A copy of my record", receivedOn = today.AddDays(-60) })).Json();
        var id = made.GetProperty("id").GetGuid();
        var list = await (await po.GetAsync("/api/privacy/requests")).Json();
        var mine = list.GetProperty("requests").EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == id);
        Assert.True(mine.GetProperty("overdue").GetBoolean());
        Assert.Contains("20 working days", list.GetProperty("rule").GetString(), StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.BadRequest, (await po.PutAsJsonAsync($"/api/privacy/requests/{id}", new { status = "Completed" })).StatusCode); // needs an outcome
        Assert.Equal(HttpStatusCode.BadRequest, (await po.PutAsJsonAsync($"/api/privacy/requests/{id}", new { status = "Extended", extendedTo = today })).StatusCode); // needs a reason
        Assert.Equal(HttpStatusCode.OK, (await po.PutAsJsonAsync($"/api/privacy/requests/{id}", new { status = "Completed", outcome = "Copy given in person" })).StatusCode);
        var open = await (await po.GetAsync("/api/privacy/requests")).Json();
        Assert.DoesNotContain(open.GetProperty("requests").EnumerateArray(), x => x.GetProperty("id").GetGuid() == id);

        var copy = await po.PostAsJsonAsync($"/api/privacy/requests/{id}/copy", new { export = new { protect = true, password = "a long export password" } });
        Assert.Equal(HttpStatusCode.BadRequest, copy.StatusCode); // not linked to a patient

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PasDbContext>();
        Assert.True(await db.AuditEvents.AnyAsync(a => a.EntityType == "PrivacyRequest" && a.EntityId == id.ToString()));
    }
}
