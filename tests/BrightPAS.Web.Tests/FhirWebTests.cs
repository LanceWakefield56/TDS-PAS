using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace BrightPAS.Web.Tests;

/// <summary>0.47.0 FHIR R4 read API with SMART Backend Services.</summary>
public class FhirWebTests(PasWebFactory factory) : IClassFixture<PasWebFactory>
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

    private static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Assertion(ECDsa key, string clientId, string aud, string? jti = null)
    {
        var header = B64(JsonSerializer.SerializeToUtf8Bytes(new { alg = "ES384", typ = "JWT", kid = "k1" }));
        var payload = B64(JsonSerializer.SerializeToUtf8Bytes(new { iss = clientId, sub = clientId, aud, exp = DateTimeOffset.UtcNow.AddMinutes(4).ToUnixTimeSeconds(), jti = jti ?? Guid.NewGuid().ToString() }));
        var sig = key.SignData(Encoding.ASCII.GetBytes(header + "." + payload), HashAlgorithmName.SHA384, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        return header + "." + payload + "." + B64(sig);
    }

    [SqlServerFact]
    public async Task Other_systems_read_patients_with_a_signed_key_and_only_what_they_were_given()
    {
        using var admin = await SignInAsync("fhir.admin", BrightPAS.Identity.DefaultRoles.SystemAdministrator);
        using var nurse = await SignInAsync("fhir.nurse", BrightPAS.Identity.DefaultRoles.Nurse);
        using var sys = factory.NewClient();
        Assert.Equal(HttpStatusCode.Forbidden, (await nurse.PutAsJsonAsync("/api/admin/fhir/enabled", new { enabled = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/fhir/enabled", new { enabled = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sys.GetAsync("/fhir/r4/metadata")).StatusCode); // off by default
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/fhir/enabled", new { enabled = true })).StatusCode);

        var meta = await (await sys.GetAsync("/fhir/r4/metadata")).Json();
        Assert.Equal("CapabilityStatement", meta.GetProperty("resourceType").GetString());
        Assert.Equal("4.0.1", meta.GetProperty("fhirVersion").GetString());
        var smart = await (await sys.GetAsync("/fhir/r4/.well-known/smart-configuration")).Json();
        var tokenUrl = smart.GetProperty("token_endpoint").GetString()!;

        // A patient to read.
        var family = "Fhirtest" + Guid.NewGuid().ToString("N")[..6];
        var reg = await nurse.PostAsJsonAsync("/api/patients", new { familyName = family, givenNames = "Ana Maria", dateOfBirth = "1980-02-29", sex = "Female", language = "es-MX" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var pid = (await reg.Json()).GetProperty("id").GetString()!;

        // Register a system with an EC P-384 key that may read Patient only.
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        var bad = await admin.PostAsJsonAsync("/api/admin/fhir/clients", new { name = "Bad", scopes = "system/Patient.read", publicKeyPem = "not a key", useSecret = false });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var added = await (await admin.PostAsJsonAsync("/api/admin/fhir/clients", new { name = "Regional record", scopes = "system/Patient.read", publicKeyPem = key.ExportSubjectPublicKeyInfoPem(), useSecret = false })).Json();
        var clientId = added.GetProperty("clientId").GetString()!;

        Assert.Equal(HttpStatusCode.Unauthorized, (await sys.GetAsync($"/fhir/r4/Patient/{pid}")).StatusCode);
        var jti = Guid.NewGuid().ToString();
        FormUrlEncodedContent Form(string assertion, string scope) => new(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["scope"] = scope,
            ["client_assertion_type"] = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer",
            ["client_assertion"] = assertion,
        });
        var tok = await sys.PostAsync("/fhir/r4/auth/token", Form(Assertion(key, clientId, tokenUrl, jti), "system/Patient.read system/Appointment.read"));
        Assert.Equal(HttpStatusCode.OK, tok.StatusCode);
        var t = await tok.Json();
        Assert.Equal("system/Patient.read", t.GetProperty("scope").GetString()); // Appointment was not given
        Assert.Equal(HttpStatusCode.Unauthorized, (await sys.PostAsync("/fhir/r4/auth/token", Form(Assertion(key, clientId, tokenUrl, jti), "system/Patient.read"))).StatusCode); // replay
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP384);
        Assert.Equal(HttpStatusCode.Unauthorized, (await sys.PostAsync("/fhir/r4/auth/token", Form(Assertion(other, clientId, tokenUrl), "system/Patient.read"))).StatusCode); // wrong key

        sys.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", t.GetProperty("access_token").GetString());
        var p = await (await sys.GetAsync($"/fhir/r4/Patient/{pid}")).Json();
        Assert.Equal("Patient", p.GetProperty("resourceType").GetString());
        Assert.Equal(family, p.GetProperty("name")[0].GetProperty("family").GetString());
        Assert.Equal("1980-02-29", p.GetProperty("birthDate").GetString());
        Assert.Equal("es-MX", p.GetProperty("communication")[0].GetProperty("language").GetProperty("coding")[0].GetProperty("code").GetString());
        var bundle = await (await sys.GetAsync($"/fhir/r4/Patient?family={family}&birthdate=1980-02-29")).Json();
        Assert.Equal("searchset", bundle.GetProperty("type").GetString());
        Assert.Equal(1, bundle.GetProperty("total").GetInt32());
        Assert.Equal(0, (await (await sys.GetAsync("/fhir/r4/Patient")).Json()).GetProperty("total").GetInt32()); // no browsing the register
        Assert.Equal(HttpStatusCode.Forbidden, (await sys.GetAsync("/fhir/r4/Practitioner?name=a")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await sys.GetAsync("/fhir/r4/Observation?patient=x")).StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BrightPAS.Core.Data.PasDbContext>();
            Assert.True(System.Linq.Queryable.Count(db.AuditEvents, a => a.UserId == "fhir:Regional record" && a.EntityId == pid) >= 2);
        }

        // Switching the system off ends its tokens.
        var list = await (await admin.GetAsync("/api/admin/fhir")).Json();
        var id = list.GetProperty("clients").EnumerateArray().First(c => c.GetProperty("clientId").GetString() == clientId).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"/api/admin/fhir/clients/{id}/off", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await sys.GetAsync($"/fhir/r4/Patient/{pid}")).StatusCode);
    }

    [SqlServerFact]
    public async Task A_system_without_a_key_can_use_a_client_secret()
    {
        using var admin = await SignInAsync("fhir.admin2", BrightPAS.Identity.DefaultRoles.SystemAdministrator);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync("/api/admin/fhir/enabled", new { enabled = true })).StatusCode);
        var added = await (await admin.PostAsJsonAsync("/api/admin/fhir/clients", new { name = "Old system", scopes = "system/Practitioner.read system/Location.read", useSecret = true })).Json();
        var clientId = added.GetProperty("clientId").GetString()!; var secret = added.GetProperty("secret").GetString()!;
        using var sys = factory.NewClient();
        sys.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(clientId + ":wrong")));
        Assert.Equal(HttpStatusCode.Unauthorized, (await sys.PostAsync("/fhir/r4/auth/token", new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials", ["scope"] = "system/Location.read" }))).StatusCode);
        sys.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(clientId + ":" + secret)));
        var t = await (await sys.PostAsync("/fhir/r4/auth/token", new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials", ["scope"] = "system/Location.read" }))).Json();
        sys.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", t.GetProperty("access_token").GetString());
        var res = await sys.GetAsync("/fhir/r4/Location?name=");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("application/fhir+json", res.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public void Scopes_are_only_ever_narrowed_to_what_the_client_was_given()
    {
        Assert.Equal(["system/Patient.read"], BrightPAS.Web.Fhir.FhirServer.GrantScopes("system/Patient.read", "system/Patient.read system/Patient.write system/*.read"));
        Assert.Equal(["system/*.rs"], BrightPAS.Web.Fhir.FhirServer.GrantScopes("system/*.read", "system/*.rs"));
        Assert.Empty(BrightPAS.Web.Fhir.FhirServer.GrantScopes("system/Patient.read", "patient/Patient.read user/Patient.read"));
    }
}
