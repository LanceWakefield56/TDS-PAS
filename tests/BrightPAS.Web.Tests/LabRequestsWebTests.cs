using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.80.0: lab requests (form PDF, tube labels, sending), the short-notice list and rooms booking through the web API, and who may do what.</summary>
public class LabRequestsWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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
            LicenceId = "BP-LREQ-" + Guid.NewGuid().ToString("N")[..6],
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
    public async Task Lab_requests_and_booking_check_who_may_do_what()
    {
        await LicenceAsync();
        var admin = await SignInAsync("lradmin", DefaultRoles.SystemAdministrator);
        var nurse = await SignInAsync("lrnurse", DefaultRoles.Nurse);
        var surgeon = await SignInAsync("lrsurgeon", DefaultRoles.Surgeon);
        var rooms = await SignInAsync("lrrooms", DefaultRoles.SpecialistPortal);
        var finance = await SignInAsync("lrfin", DefaultRoles.Finance);

        // Set-up is for administrators.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/labrequests/destinations", new { code = "X", name = "X", kind = "Print", isActive = true })).StatusCode);
        var lab = await (await admin.PostAsJsonAsync("/api/labrequests/destinations", new { code = "WEBLAB" + Guid.NewGuid().ToString("N")[..4], name = "Web lab", kind = "Print", isActive = true })).Json();
        var labId = lab.GetProperty("id").GetString();
        var bad = await admin.PostAsJsonAsync("/api/labrequests/destinations", new { code = "BADLAB", name = "Bad", kind = "Hl7File", folder = "../etc", isActive = true });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var sheet = await admin.PostAsJsonAsync("/api/labrequests/sheets/import", new { name = "Web sheet", fileName = "s.csv", text = "Section,Code,Name,Tube\nHaem,FBC,Full blood count,EDTA\n" });
        Assert.Equal(HttpStatusCode.OK, sheet.StatusCode);

        // Nurses make requests; the request form is a PDF with the barcode, the tube labels print from the browser without a label printer.
        var reg = await nurse.PostAsJsonAsync("/api/patients", new { familyName = "Webrequest", givenNames = "Lab", dateOfBirth = "1975-06-30", sex = "Male", nhi = "ZLR8014" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var pid = (await reg.Json()).GetProperty("id").GetString();
        var body = new { patientId = pid, destinationId = labId, sheetId = (string?)null, codes = new[] { "CBC", "ELEC" }, priority = "Routine", fasting = false, funding = "Public", requesterName = "Dr Web", requesterHpi = "12ABC" };
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.PostAsJsonAsync("/api/labrequests/requests", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync("/api/labrequests/requests", body)).StatusCode);
        var made = await nurse.PostAsJsonAsync("/api/labrequests/requests", body);
        Assert.Equal(HttpStatusCode.OK, made.StatusCode);
        var rid = (await made.Json()).GetProperty("id").GetString();
        var pdf = await nurse.PostAsJsonAsync($"/api/labrequests/requests/{rid}/form", new { export = new { protect = true, password = "a long test password", format = "pdf" } });
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        var labels = await (await nurse.PostAsJsonAsync($"/api/labrequests/requests/{rid}/labels", new { printerId = (string?)null })).Json();
        Assert.False(labels.GetProperty("printed").GetBoolean());
        Assert.Equal(2, labels.GetProperty("tubes").GetArrayLength());
        Assert.True(labels.GetProperty("barcode").GetProperty("width").GetInt32() > 0);
        Assert.Equal(HttpStatusCode.OK, (await nurse.PostAsJsonAsync($"/api/labrequests/requests/{rid}/send", new { })).StatusCode);
        Assert.Equal("Sent", (await (await nurse.GetAsync($"/api/labrequests/requests/{rid}")).Json()).GetProperty("status").GetString());

        // Releasing results to patients is for doctors; a result that is not this patient's cannot be released.
        var fake = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync($"/api/labrequests/results/{fake}/release", new { patientId = pid })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await surgeon.PostAsJsonAsync($"/api/labrequests/results/{fake}/release", new { patientId = pid })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await surgeon.GetAsync($"/api/labrequests/patients/{pid}/results")).StatusCode);

        // Booking: switching online booking on is for administrators; rooms see only their booking screen and must identify the patient fully.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync("/api/selfbook/settings", new { patientsOn = true, roomsOn = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/selfbook/settings", new { patientsOn = false, roomsOn = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await rooms.GetAsync("/api/selfbook/rooms/slots?kind=FollowUp")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/selfbook/rooms/slots")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await rooms.GetAsync("/api/selfbook/shortnotice")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await rooms.GetAsync("/api/labrequests/requests")).StatusCode);
        var wrong = await rooms.PostAsJsonAsync("/api/selfbook/rooms/book", new { nhi = "ZLR8014", dateOfBirth = "1975-06-30", familyName = "Someone", sessionId = Guid.NewGuid(), time = "09:00", kind = "FollowUp" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Contains("No patient matches", await wrong.Content.ReadAsStringAsync());
        var right = await rooms.PostAsJsonAsync("/api/selfbook/rooms/book", new { nhi = "zlr8014", dateOfBirth = "1975-06-30", familyName = "webrequest", sessionId = Guid.NewGuid(), time = "09:00", kind = "FollowUp" });
        Assert.Contains("no longer available", await right.Content.ReadAsStringAsync()); // identity matched; that session does not exist
        var sn = await nurse.PostAsJsonAsync("/api/selfbook/shortnotice", new { patientId = pid, kind = "Theatre", procedure = "Colonoscopy", minutes = 30, noticeHours = 24, days = "135" });
        Assert.Equal(HttpStatusCode.OK, sn.StatusCode);
        Assert.Equal(1, (await (await nurse.GetAsync("/api/selfbook/shortnotice")).Json()).EnumerateArray().Count(e => e.GetProperty("patientId").GetString() == pid));
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/selfbook/settings", new { patientsOn = false, roomsOn = false })).StatusCode);
    }
}
