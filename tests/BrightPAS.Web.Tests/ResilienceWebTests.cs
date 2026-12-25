using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;

namespace BrightPAS.Web.Tests;

/// <summary>0.85.0: recovery order and recovery mode, drills, server drain, /health/ready and /metrics, alert rules – with who may do what.</summary>
public class ResilienceWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    [Fact]
    public void Automatic_database_failover_is_ready_only_with_a_healthy_synchronous_partner_and_the_listener()
    {
        static BrightPAS.Web.Security.ResilienceService.ReplicaRow R(string name, string role, string mode = "SYNCHRONOUS_COMMIT", string failover = "AUTOMATIC", string health = "HEALTHY") =>
            new("AG1", name, role, health, "CONNECTED", mode, failover);
        const string Listener = "Server=tds-ag;Database=BrightPAS;MultiSubnetFailover=True;Integrated Security=True";
        const string Plain = "Server=sql1;Database=BrightPAS;Integrated Security=True";
        var ok = BrightPAS.Web.Security.ResilienceService.FailoverReady([R("SQL1", "PRIMARY"), R("SQL2", "SECONDARY")], Listener);
        Assert.True(ok.Ready);
        Assert.Contains("SQL2 takes over automatically", ok.Why);
        Assert.False(BrightPAS.Web.Security.ResilienceService.FailoverReady([R("SQL1", "PRIMARY"), R("SQL2", "SECONDARY")], Plain).Ready);
        Assert.Contains("done by hand", BrightPAS.Web.Security.ResilienceService.FailoverReady([R("SQL1", "PRIMARY"), R("SQL2", "SECONDARY", "ASYNCHRONOUS_COMMIT", "MANUAL")], Listener).Why);
        Assert.Contains("not_healthy", BrightPAS.Web.Security.ResilienceService.FailoverReady([R("SQL1", "PRIMARY"), R("SQL2", "SECONDARY", health: "NOT_HEALTHY")], Listener).Why);
        Assert.False(BrightPAS.Web.Security.ResilienceService.FailoverReady([], Listener).Ready);
        Assert.Contains(976, BrightPAS.Core.Data.PasDatabase.AvailabilityGroupErrors);
    }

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

    private static async Task<JsonElement> Ok(HttpResponseMessage r)
    {
        var body = await r.Content.ReadAsStringAsync();
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {body}");
        return body.Length == 0 ? default : JsonDocument.Parse(body).RootElement.Clone();
    }

    [SqlServerFact]
    public async Task Recovery_order_holds_back_areas_until_restored_and_monitoring_works()
    {
        var admin = await SignInAsync("resadmin", DefaultRoles.SystemAdministrator);
        var nurse = await SignInAsync("resnurse", DefaultRoles.Nurse);
        var quality = await SignInAsync("resquality", DefaultRoles.QualityManager);

        // Who may do what: the nurse cannot see resilience; quality can look but not change.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/resilience/systems")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await quality.GetAsync("/api/resilience/systems")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await quality.PostAsJsonAsync("/api/resilience/systems/suggested", new { })).StatusCode);

        // Starting a recovery needs a recovery order.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/resilience/recoveries", new { title = "Test", kind = "Rehearsal", holdAreas = true })).StatusCode);
        var added = await Ok(await admin.PostAsJsonAsync("/api/resilience/systems/suggested", new { }));
        Assert.True(added.GetProperty("added").GetInt32() >= 15);
        // The sign-in and recovery screens can never be held back.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/resilience/systems", new { kind = "area", name = "Bad", tier = 1, rtoMinutes = 60, rpoMinutes = 0, routes = "/api/auth" })).StatusCode);
        var systems = (await Ok(await admin.GetAsync("/api/resilience/systems"))).GetProperty("systems").EnumerateArray().ToList();
        var patients = systems.First(s => s.GetProperty("name").GetString()!.StartsWith("Patients", StringComparison.Ordinal));
        Assert.Equal(1, patients.GetProperty("tier").GetInt32());
        // The business changes the order: put the last system first.
        var order = systems.Select(s => s.GetProperty("id").GetGuid()).ToList();
        order.Insert(0, order[^1]); order.RemoveAt(order.Count - 1);
        await Ok(await admin.PutAsJsonAsync("/api/resilience/systems/order", new { order }));
        Assert.Equal(order[0], (await Ok(await admin.GetAsync("/api/resilience/systems"))).GetProperty("systems")[0].GetProperty("id").GetGuid());

        // Nurse can search patients before the recovery.
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/patients/?q=Smith")).StatusCode);
        var start = await Ok(await admin.PostAsJsonAsync("/api/resilience/recoveries", new { title = "Rehearsal: ransomware", kind = "Rehearsal", holdAreas = true }));
        var incident = start.GetProperty("id").GetGuid();
        // Recovery mode: patients say "coming back soon" with the fallback; signing in and /api/me still work, with the banner flag.
        var held = await nurse.GetAsync("/api/patients/?q=Smith");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, held.StatusCode);
        Assert.Contains("coming back soon", await held.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.True((await Ok(await nurse.GetAsync("/api/me"))).GetProperty("recovering").GetBoolean());
        Assert.True((await Ok(await nurse.GetAsync("/api/resilience/state"))).GetProperty("recoveryMode").GetBoolean());

        var pid = patients.GetProperty("id").GetGuid();
        await Ok(await admin.PutAsJsonAsync($"/api/resilience/systems/{pid}/status", new { status = "Restoring" }));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await nurse.GetAsync("/api/patients/?q=Smith")).StatusCode);
        await Ok(await admin.PutAsJsonAsync($"/api/resilience/systems/{pid}/status", new { status = "Restored", note = "Checked by records manager" }));
        Assert.Equal(HttpStatusCode.OK, (await nurse.GetAsync("/api/patients/?q=Smith")).StatusCode);
        await Ok(await admin.PostAsJsonAsync("/api/resilience/recoveries/note", new { text = "Lab supplier called" }));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/resilience/recoveries", new { title = "Second", kind = "Outage" })).StatusCode);
        await Ok(await admin.PostAsJsonAsync("/api/resilience/recoveries/end", new { text = "Done" }));
        Assert.False((await Ok(await nurse.GetAsync("/api/me"))).GetProperty("recovering").GetBoolean());
        var report = await Ok(await admin.GetAsync($"/api/resilience/recoveries/{incident}"));
        var row = report.GetProperty("report").EnumerateArray().First(r => r.GetProperty("systemId").GetGuid() == pid);
        Assert.True(row.GetProperty("metRto").GetBoolean());
        Assert.Contains(report.GetProperty("events").EnumerateArray(), e => e.GetProperty("kind").GetString() == "Note");
        // Runbook PDF (through the secure export).
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync("/api/resilience/runbook", new { export = new { protect = true, password = "Runbook-Passw0rd-2026" } })).StatusCode);

        // Drills.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/resilience/drills", new { kind = "Nonsense", minutes = 5, dataLossMinutes = 0, passed = true })).StatusCode);
        await Ok(await admin.PostAsJsonAsync("/api/resilience/drills", new { kind = "Backup restore", minutes = 42, dataLossMinutes = 10, passed = true, notes = "Restored onto the standby" }));
        var drills = await Ok(await quality.GetAsync("/api/resilience/drills"));
        Assert.Single(drills.GetProperty("drills").EnumerateArray());
        Assert.Equal(60, drills.GetProperty("targets").GetProperty("rtoMinutes").GetInt32());

        // Servers: draining the only server is refused (it would stop BrightPAS for everyone).
        var servers = await Ok(await admin.GetAsync("/api/resilience/servers"));
        if (servers.GetProperty("servers").GetArrayLength() > 0)
        {
            var name = servers.GetProperty("servers")[0].GetProperty("name").GetString()!;
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/resilience/servers/{Uri.EscapeDataString(name)}/drain", new { draining = true })).StatusCode);
        }
        var anon = factory.NewClient();
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/health/ready")).StatusCode);

        // Metrics: no token = 401; a token made by the administrator works; the old one stops working when a new one is made.
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/metrics")).StatusCode);
        var token = (await Ok(await admin.PostAsJsonAsync("/api/resilience/monitoring/token", new { }))).GetProperty("token").GetString()!;
        using (var req = new HttpRequestMessage(HttpMethod.Get, "/metrics"))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var m = await anon.SendAsync(req);
            var text = await m.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, m.StatusCode);
            Assert.Contains("brightpas_up 1", text, StringComparison.Ordinal);
            Assert.Contains("brightpas_drill_age_days", text, StringComparison.Ordinal);
        }
        await Ok(await admin.PostAsJsonAsync("/api/resilience/monitoring/token", new { }));
        using (var req = new HttpRequestMessage(HttpMethod.Get, "/metrics"))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anon.SendAsync(req)).StatusCode);
        }

        // Alert rules: suggested ones load; the backup rule fires (this test database has never been backed up).
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/resilience/monitoring/rules", new { name = "x", metric = "not_a_metric", op = ">", threshold = 1, severity = "Warning" })).StatusCode);
        await Ok(await admin.PostAsJsonAsync("/api/resilience/monitoring/rules/suggested", new { }));
        var check = await Ok(await admin.PostAsJsonAsync("/api/resilience/monitoring/check", new { }));
        Assert.Contains(check.GetProperty("rules").EnumerateArray(), r => r.GetProperty("metric").GetString() == "brightpas_backup_age_hours" && r.GetProperty("firingSince").ValueKind == JsonValueKind.String);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync("/api/resilience/monitoring/rules-file", new { export = new { protect = true, password = "Rules-Passw0rd-2026" } })).StatusCode);
    }
}
