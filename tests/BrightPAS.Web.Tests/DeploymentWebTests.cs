using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;

namespace BrightPAS.Web.Tests;

/// <summary>0.87.0 (ADR 0104): print locations for Citrix / shared desktops, the deployment item on System health and the metrics label.</summary>
public class DeploymentWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";

    private async Task<HttpClient> SignInAsync(string userName, params string[] roles)
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<PasUser>>();
            if (await users.FindByNameAsync(userName) is null)
            {
                var u = new PasUser { UserName = userName, DisplayName = userName };
                Assert.True((await users.CreateAsync(u, Pw)).Succeeded);
                await users.AddToRolesAsync(u, roles);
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

    private static HttpRequestMessage At(HttpMethod m, string url, string? location, object? body = null)
    {
        var req = new HttpRequestMessage(m, url);
        if (location is not null) req.Headers.Add("X-BrightPAS-Location", location);
        if (body is not null) req.Content = JsonContent.Create(body);
        return req;
    }

    [SqlServerFact]
    public async Task Print_location_picked_on_a_shared_desktop_sends_labels_to_that_areas_printer()
    {
        var admin = await SignInAsync("dpadmin", DefaultRoles.SystemAdministrator);
        var reception = await SignInAsync("dprec", DefaultRoles.Reception);
        var tag = Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();

        // Two DYMO label printers: the default (front office) and the ward's.
        await Ok(await admin.PostAsJsonAsync("/api/admin/printers", new { name = $"Front {tag}", kind = "Label", language = "Dymo", mediaCode = "99012", host = "", port = 0, dpi = 300, widthMm = 89, lengthMm = 36, isDefault = true, isActive = true }));
        await Ok(await admin.PostAsJsonAsync("/api/admin/printers", new { name = $"Ward {tag}", kind = "Label", language = "Dymo", mediaCode = "11354", host = "", port = 0, dpi = 300, widthMm = 57, lengthMm = 32, isDefault = false, isActive = true }));
        var printers = (await Ok(await admin.GetAsync("/api/admin/printers"))).GetProperty("printers").EnumerateArray().ToList();
        var ward = printers.Single(p => p.GetProperty("name").GetString() == $"Ward {tag}").GetProperty("id").GetString();

        // Only administrators set locations; bad input is refused plainly.
        var loc = new { code = $"W{tag}", name = $"Ward {tag}", ipRanges = "10.9.0.0/16, 10.10.1.5", wristbandPrinterId = (string?)null, labelPrinterId = ward, documentPrinter = "WARD-LASER", isActive = true };
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.PostAsJsonAsync("/api/admin/print-locations", loc)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/print-locations", loc with { ipRanges = "10.9.0.0/99" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/print-locations", loc with { code = "bad code!" })).StatusCode);
        await Ok(await admin.PostAsJsonAsync("/api/admin/print-locations", loc));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/admin/print-locations", loc with { name = "Duplicate code" })).StatusCode);
        var saved = (await Ok(await admin.GetAsync("/api/admin/print-locations"))).GetProperty("locations").EnumerateArray().Single(l => l.GetProperty("code").GetString() == $"W{tag}");
        Assert.Equal("10.9.0.0/16, 10.10.1.5", saved.GetProperty("ipRanges").GetString());

        // The workstation picked the ward (Citrix): its printer is marked "here" and labels use it.
        var picked = await Ok(await reception.SendAsync(At(HttpMethod.Get, "/api/patients/print-location", $"w{tag}")));
        Assert.Equal($"W{tag}", picked.GetProperty("current").GetProperty("code").GetString());
        Assert.Equal("picked", picked.GetProperty("current").GetProperty("how").GetString());
        Assert.Equal("WARD-LASER", picked.GetProperty("current").GetProperty("documentPrinter").GetString());
        var list = await Ok(await reception.SendAsync(At(HttpMethod.Get, "/api/patients/printers", $"W{tag}")));
        Assert.True(list.EnumerateArray().Single(p => p.GetProperty("id").GetString() == ward).GetProperty("here").GetBoolean());

        var reg = await reception.PostAsJsonAsync("/api/patients", new { familyName = "Webdeploy", givenNames = "Mere", dateOfBirth = "1966-08-30", sex = "Female" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var pid = (await reg.Json()).GetProperty("id").GetString();
        var sheet = await Ok(await reception.SendAsync(At(HttpMethod.Post, $"/api/patients/{pid}/print/dymo", $"W{tag}", new { kind = "Label", copies = 2, printerId = (string?)null })));
        Assert.Equal($"Ward {tag}", sheet.GetProperty("printer").GetString());
        Assert.Equal("11354", sheet.GetProperty("media").GetString());

        // No location picked (and no matching address): the default printer, exactly as before 0.87.
        var none = await Ok(await reception.GetAsync("/api/patients/print-location"));
        Assert.Equal(JsonValueKind.Null, none.GetProperty("current").ValueKind);
        Assert.Contains(none.GetProperty("locations").EnumerateArray(), l => l.GetProperty("code").GetString() == $"W{tag}");
        var plain = await Ok(await reception.PostAsJsonAsync($"/api/patients/{pid}/print/dymo", new { kind = "Label", copies = 1, printerId = (string?)null }));
        Assert.NotEqual($"Ward {tag}", plain.GetProperty("printer").GetString());
        // An unknown code is ignored, never an error.
        Assert.Equal(JsonValueKind.Null, (await Ok(await reception.SendAsync(At(HttpMethod.Get, "/api/patients/print-location", "NOPE")))).GetProperty("current").ValueKind);

        // Switched off: no longer used.
        await Ok(await admin.PostAsJsonAsync("/api/admin/print-locations", new { id = saved.GetProperty("id").GetString(), loc.code, loc.name, loc.ipRanges, loc.wristbandPrinterId, loc.labelPrinterId, loc.documentPrinter, isActive = false }));
        Assert.Equal(JsonValueKind.Null, (await Ok(await reception.SendAsync(At(HttpMethod.Get, "/api/patients/print-location", $"W{tag}")))).GetProperty("current").ValueKind);
    }

    [Fact]
    public void Address_ranges_accept_networks_and_single_addresses()
    {
        Assert.NotNull(BrightPAS.Web.Security.PrintLocationService.Parse("10.1.20.0/24"));
        Assert.NotNull(BrightPAS.Web.Security.PrintLocationService.Parse("10.1.20.15"));
        Assert.NotNull(BrightPAS.Web.Security.PrintLocationService.Parse("fd00::/8"));
        Assert.Null(BrightPAS.Web.Security.PrintLocationService.Parse("ward 2"));
        var r = BrightPAS.Web.Security.PrintLocationService.Ranges("10.1.20.0/24, 10.1.21.15").ToList();
        Assert.True(r[0].Contains(IPAddress.Parse("10.1.20.200")));
        Assert.True(r[1].Contains(IPAddress.Parse("10.1.21.15")));
        Assert.False(r[1].Contains(IPAddress.Parse("10.1.21.16")));
    }

    [Fact]
    public void Metrics_carry_the_hosted_customer_label_only_when_set()
    {
        var m = new List<BrightPAS.Web.Security.MetricValue> { new("brightpas_up", "up", 1) };
        Assert.Contains("brightpas_info{version=\"0.87.0\",node=\"web1\",customer=\"nelson-eye\"} 1", BrightPAS.Web.Security.MetricsService.Render(m, "0.87.0", "web1", "nelson-eye"), StringComparison.Ordinal);
        Assert.Contains("brightpas_info{version=\"0.87.0\",node=\"web1\"} 1", BrightPAS.Web.Security.MetricsService.Render(m, "0.87.0", "web1"), StringComparison.Ordinal);
    }

    [SqlServerFact]
    public async Task System_health_says_where_BrightPAS_runs()
    {
        var admin = await SignInAsync("dphealth", DefaultRoles.SystemAdministrator);
        var items = await Ok(await admin.GetAsync("/api/admin/health"));
        var all = (items.ValueKind == JsonValueKind.Array ? items : items.GetProperty("items")).EnumerateArray().ToList();
        Assert.Contains(all, i => i.GetProperty("name").GetString() == "Where BrightPAS runs");
    }
}
