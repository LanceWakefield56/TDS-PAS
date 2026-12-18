using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using BrightPAS.Identity;
using BrightPAS.Licensing;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Tests;

/// <summary>0.81.0: e-signature (in person and by link, signed copy filed), family and carer portal links limited to their areas,
/// medical certificates, the contact centre, record requests (second-person check, protected pack) and the ONC readiness page.</summary>
public class EngagementWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
{
    private const string Pw = "correct horse battery staple";
    private static readonly string Png = Convert.ToBase64String([0x89, 0x50, 0x4E, 0x47, .. new byte[200]]);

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
            LicenceId = "BP-ENG-" + Guid.NewGuid().ToString("N")[..6],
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

    private static string TokenOf(string url) => url[(url.LastIndexOf('/') + 1)..];

    [SqlServerFact]
    public async Task Patient_engagement_works_end_to_end_and_checks_who_may_do_what()
    {
        await LicenceAsync();
        var admin = await SignInAsync("engadmin", DefaultRoles.SystemAdministrator);
        var reception = await SignInAsync("engrec", DefaultRoles.Reception);
        var nurse = await SignInAsync("engnurse", DefaultRoles.Nurse);
        var surgeon = await SignInAsync("engsurgeon", DefaultRoles.Surgeon);
        var privacy = await SignInAsync("engprivacy", DefaultRoles.PrivacyOfficer);
        var finance = await SignInAsync("engfin", DefaultRoles.Finance);
        var anon = factory.NewClient();

        var reg = await reception.PostAsJsonAsync("/api/patients", new { familyName = "Webengage", givenNames = "Ana", dateOfBirth = "1970-04-02", sex = "Female" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var pid = (await reg.Json()).GetProperty("id").GetString();
        var pdf = Convert.ToBase64String(BrightPAS.Web.Pdf.PdfReports.PlainText("Agreement to treatment.\nI agree."));
        var up = await reception.PostAsJsonAsync($"/api/patients/{pid}/documents", new { patientId = pid, bookingId = (string?)null, category = "Consent", title = "Agreement", fileName = "a.pdf", contentBase64 = pdf, source = "Upload" });
        Assert.Equal(HttpStatusCode.OK, up.StatusCode);
        var docId = (await up.Json()).GetProperty("id").GetString();

        // ---- e-signature: the patient signs by link (date of birth checked), the witness in person; the signed copy is filed.
        var signBody = new { patientId = pid, documentId = docId, title = "Agreement", signers = new object[] { new { name = "Ana Webengage", role = "Patient", via = "Portal" }, new { name = "Nurse Jo", role = "Witness", via = "InPerson" } } };
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.PostAsJsonAsync("/api/esign/requests", signBody)).StatusCode);
        var made = await (await reception.PostAsJsonAsync("/api/esign/requests", signBody)).Json();
        var rid = made.GetProperty("id").GetString();
        var signToken = TokenOf(made.GetProperty("links")[0].GetProperty("url").GetString()!);
        Assert.Equal(HttpStatusCode.BadRequest, (await anon.PostAsJsonAsync($"/api/s/{signToken}/open", new { dateOfBirth = "1971-01-01" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anon.PostAsJsonAsync("/api/s/notarealtoken/open", new { dateOfBirth = "1970-04-02" })).StatusCode);
        Assert.Equal("Patient", (await (await anon.PostAsJsonAsync($"/api/s/{signToken}/open", new { dateOfBirth = "1970-04-02" })).Json()).GetProperty("role").GetString());
        var doc = await anon.PostAsJsonAsync($"/api/s/{signToken}/document", new { dateOfBirth = "1970-04-02" });
        Assert.Equal("application/pdf", doc.Content.Headers.ContentType?.MediaType);
        var signed = await (await anon.PostAsJsonAsync($"/api/s/{signToken}/sign", new { dateOfBirth = "1970-04-02", typedName = "Ana Webengage", signaturePngBase64 = Png, agree = true })).Json();
        Assert.False(signed.GetProperty("complete").GetBoolean());
        var detail = await (await reception.GetAsync($"/api/esign/requests/{rid}")).Json();
        var witness = detail.GetProperty("signers").EnumerateArray().Single(s => s.GetProperty("role").GetString() == "Witness").GetProperty("id").GetString();
        var last = await (await reception.PostAsJsonAsync($"/api/esign/signers/{witness}/sign", new { typedName = "Jo", signaturePngBase64 = Png, agree = true })).Json();
        Assert.True(last.GetProperty("complete").GetBoolean());
        Assert.Equal(JsonValueKindNull(), last.GetProperty("warning").ValueKind);
        detail = await (await reception.GetAsync($"/api/esign/requests/{rid}")).Json();
        Assert.Equal("Signed", detail.GetProperty("status").GetString());
        var docs = await (await reception.GetAsync($"/api/patients/{pid}/documents")).Json();
        Assert.Contains(docs.EnumerateArray(), d => d.GetProperty("title").GetString()!.Contains("(signed ES", StringComparison.Ordinal));

        // ---- family and carer access: a link limited to appointments; no requests, results or estimates.
        var grant = await reception.PostAsJsonAsync("/api/proxy/grants", new { patientId = pid, name = "Mere", relationship = "Daughter", authority = "PatientConsent", evidence = "Signed form", scopes = new[] { "appointments" } });
        Assert.Equal(HttpStatusCode.OK, grant.StatusCode);
        var proxyToken = TokenOf((await grant.Json()).GetProperty("url").GetString()!);
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.GetAsync("/api/proxy/grants")).StatusCode);
        var view = await (await anon.PostAsJsonAsync($"/api/my/{proxyToken}/open", new { dateOfBirth = "1970-04-02" })).Json();
        Assert.Equal("Mere", view.GetProperty("proxy").GetProperty("name").GetString());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, view.GetProperty("results").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, view.GetProperty("requests").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Array, view.GetProperty("appointments").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest, (await anon.PostAsJsonAsync($"/api/my/{proxyToken}/requests", new { dateOfBirth = "1970-04-02", kind = "Question", message = "Hello there" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anon.PostAsJsonAsync($"/api/my/{proxyToken}/chat", new { dateOfBirth = "1970-04-02", text = "Hello" })).StatusCode); // no messages area

        // ---- medical certificates: doctors issue, nurses only see; the PDF is protected.
        var cert = new
        {
            patientId = pid,
            kind = "UnfitForWork",
            from = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(13)).ToString("yyyy-MM-dd"),
            to = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(13).AddDays(3)).ToString("yyyy-MM-dd"),
            reason = "Surgery",
            showReason = false,
            registration = "12345",
            shareToPortal = true
        };
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PostAsJsonAsync("/api/medcerts/certificates", cert)).StatusCode);
        var issued = await surgeon.PostAsJsonAsync("/api/medcerts/certificates", cert);
        Assert.Equal(HttpStatusCode.OK, issued.StatusCode);
        var cid = (await issued.Json()).GetProperty("id").GetString();
        var certPdf = await nurse.PostAsJsonAsync($"/api/medcerts/certificates/{cid}/pdf", new { export = new { protect = true, password = "a long test password", format = "pdf" } });
        Assert.Equal("application/pdf", certPdf.Content.Headers.ContentType?.MediaType);

        // ---- contact centre: reception logs calls; campaigns are for managers.
        Assert.Equal(HttpStatusCode.OK, (await reception.PostAsJsonAsync("/api/contact/calls", new { direction = "Inbound", patientId = pid, callerName = "Ana", reason = "Booking", notes = "Asked about parking", callBack = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await finance.GetAsync("/api/contact/calls")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.PostAsJsonAsync("/api/contact/campaigns", new { name = "X", channel = "Sms", message = "Hello everyone there", patientIds = new[] { pid } })).StatusCode);

        // ---- record requests: logged by reception, checked by a second person (privacy officer), released only as a protected pack.
        var rr = await (await reception.PostAsJsonAsync("/api/recordreq/requests", new { patientId = pid, requesterType = "Lawyer", requesterName = "A Lawyer", authority = "PatientConsent", scope = "Agreement", fee = 0 })).Json();
        var rrid = rr.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await reception.PostAsJsonAsync($"/api/recordreq/requests/{rrid}/items", new { items = new[] { new { documentId = docId, include = true } } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await reception.PostAsJsonAsync($"/api/recordreq/requests/{rrid}/decide", new { status = "Ready", feePaid = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await privacy.PostAsJsonAsync($"/api/recordreq/requests/{rrid}/decide", new { status = "Ready", feePaid = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reception.PostAsJsonAsync($"/api/recordreq/requests/{rrid}/pack", new { export = new { protect = true, password = "a long test password", format = "pdf" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await privacy.PostAsJsonAsync($"/api/recordreq/requests/{rrid}/pack", new { export = new { protect = false, password = (string?)null, format = "pdf" } })).StatusCode);
        var pack = await privacy.PostAsJsonAsync($"/api/recordreq/requests/{rrid}/pack", new { export = new { protect = true, password = "a long test password", format = "pdf" } });
        Assert.Equal("application/pdf", pack.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Released", (await (await privacy.GetAsync($"/api/recordreq/requests/{rrid}")).Json()).GetProperty("request").GetProperty("status").GetString());

        // ---- ONC readiness is for administrators.
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.GetAsync("/api/admin/onc")).StatusCode);
        Assert.True((await (await admin.GetAsync("/api/admin/onc")).Json()).GetProperty("notBuilt").GetInt32() > 0);
    }

    private static System.Text.Json.JsonValueKind JsonValueKindNull() => System.Text.Json.JsonValueKind.Null;
}
