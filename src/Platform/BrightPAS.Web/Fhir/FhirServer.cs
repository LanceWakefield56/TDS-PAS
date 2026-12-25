using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using BrightPAS.Core.Fhir;
using BrightPAS.Core.Setup;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Theatre;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Fhir;

/// <summary>
/// FHIR R4 read API with SMART on FHIR Backend Services (0.47.0, ADR 0064). Off until an administrator switches it on
/// (Administration › FHIR access). Read-only: Patient, Practitioner, Organization, Location, AllergyIntolerance and – when Theatre is
/// licensed – Appointment. Every patient read is audited under the client's name. JSON only (application/fhir+json), FHIR 4.0.1.
/// </summary>
public sealed class FhirServer(PasDbContext core, PatientsDbContext patients, IServiceProvider services, SettingsService settings, AuditWriter audit,
    LicenceCache licence, TimeProvider clock)
{
    public const string EnabledKey = "fhir.enabled";
    public const string FhirJson = "application/fhir+json";
    public const int TokenMinutes = 60;
    public static readonly string[] Resources = ["Patient", "Practitioner", "Organization", "Location", "AllergyIntolerance", "Appointment"];

    public async Task<bool> EnabledAsync(CancellationToken ct = default) => await settings.GetAsync(EnabledKey, ct) == "on";

    private bool TheatreLicensed => licence.Status.AccessTo(TheatreModule.Id) != BrightPAS.Licensing.ModuleAccess.None;
    public IEnumerable<string> Offered => Resources.Where(r => r != "Appointment" || TheatreLicensed);

    // ---------- SMART Backend Services: token ----------

    /// <summary>Returned by FhirServer.OAuthError and FhirServer.TokenAsync.</summary>
    public sealed record TokenResult(int Status, JsonObject Body);

    private static TokenResult OAuthError(string error, string description, int status = 400) =>
        new(status, new JsonObject { ["error"] = error, ["error_description"] = description });

    /// <summary>client_credentials grant. The client proves itself with a signed JWT (private_key_jwt) or its secret.</summary>
    public async Task<TokenResult> TokenAsync(IFormCollection form, string? authorization, string tokenUrl, CancellationToken ct = default)
    {
        if (form["grant_type"] != "client_credentials") return OAuthError("unsupported_grant_type", "Only client_credentials is supported (SMART Backend Services).");
        FhirClient? client;
        var assertion = form["client_assertion"].ToString();
        if (assertion.Length > 0)
        {
            if (form["client_assertion_type"] != "urn:ietf:params:oauth:client-assertion-type:jwt-bearer") return OAuthError("invalid_request", "client_assertion_type must be urn:ietf:params:oauth:client-assertion-type:jwt-bearer.");
            var (c, error) = await CheckAssertionAsync(assertion, tokenUrl, ct);
            if (c is null) return OAuthError("invalid_client", error!, 401);
            client = c;
        }
        else
        {
            string? id = form["client_id"], secret = form["client_secret"];
            if (authorization is not null && authorization.StartsWith("Basic ", StringComparison.Ordinal))
            {
                try
                {
                    var pair = Encoding.UTF8.GetString(Convert.FromBase64String(authorization[6..].Trim())).Split(':', 2);
                    if (pair.Length == 2) { id = Uri.UnescapeDataString(pair[0]); secret = Uri.UnescapeDataString(pair[1]); }
                }
                catch (FormatException) { return OAuthError("invalid_client", "The Basic authorization header is not valid.", 401); }
            }
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(secret)) return OAuthError("invalid_client", "Send a signed client_assertion (private_key_jwt) or client_id and client_secret.", 401);
            client = await core.FhirClients.SingleOrDefaultAsync(x => x.ClientId == id, ct);
            if (client is null || !client.IsActive || client.SecretHash is null || !FhirSecrets.SameHash(client.SecretHash, FhirSecrets.Hash(secret)))
                return OAuthError("invalid_client", "Unknown client, wrong secret, or the client was switched off.", 401);
        }
        var granted = GrantScopes(client.Scopes, form["scope"].ToString());
        if (granted.Count == 0) return OAuthError("invalid_scope", "None of the requested scopes is allowed for this client.");
        var token = FhirSecrets.NewToken("bpfhir_");
        var now = clock.GetUtcNow();
        core.FhirTokens.Add(new FhirToken { TokenHash = FhirSecrets.Hash(token), ClientId = client.Id, Scopes = string.Join(' ', granted), ExpiresAt = now.AddMinutes(TokenMinutes) });
        core.FhirTokens.RemoveRange(core.FhirTokens.Where(t => t.ExpiresAt < now.AddDays(-1)));
        core.FhirJtis.RemoveRange(core.FhirJtis.Where(t => t.ExpiresAt < now));
        client.LastUsedAt = now;
        await core.SaveChangesAsync(ct);
        await audit.WriteAsync("fhir:" + client.Name, "Token", "FhirClient", client.Id.ToString(), reason: string.Join(' ', granted), ct: ct);
        return new(200, new JsonObject { ["access_token"] = token, ["token_type"] = "bearer", ["expires_in"] = TokenMinutes * 60, ["scope"] = string.Join(' ', granted) });
    }

    /// <summary>Requested scopes the client may have. "system/*.read" (v1) or "system/*.rs" (v2) on the client allows every resource.</summary>
    public static List<string> GrantScopes(string allowed, string requested)
    {
        var mine = allowed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool Allowed(string resource) => mine.Any(a => a is "system/*.read" or "system/*.rs" || a == $"system/{resource}.read" || a == $"system/{resource}.rs");
        var result = new List<string>();
        foreach (var s in requested.Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal))
        {
            if (!s.StartsWith("system/", StringComparison.Ordinal)) continue;
            var dot = s.IndexOf('.', StringComparison.Ordinal);
            if (dot < 0) continue;
            var resource = s[7..dot]; var access = s[(dot + 1)..];
            if (access is not ("read" or "rs" or "r" or "s")) continue; // read-only API
            if (resource == "*" ? mine.Any(a => a is "system/*.read" or "system/*.rs") : Resources.Contains(resource) && Allowed(resource)) result.Add(s);
        }
        return result;
    }

    /// <summary>Checks a SMART Backend Services client assertion: RS384/ES384 (or RS256/ES256), iss = sub = client_id, aud = token URL, exp within 5 minutes, jti not reused.</summary>
    public async Task<(FhirClient? Client, string? Error)> CheckAssertionAsync(string jwt, string tokenUrl, CancellationToken ct)
    {
        var parts = jwt.Split('.');
        if (parts.Length != 3) return (null, "The client assertion is not a JWT.");
        JsonObject header, payload;
        try
        {
            header = JsonNode.Parse(B64(parts[0]))!.AsObject();
            payload = JsonNode.Parse(B64(parts[1]))!.AsObject();
        }
        catch (Exception e) when (e is FormatException or JsonException or InvalidOperationException) { return (null, "The client assertion could not be read."); }
        var iss = payload["iss"]?.GetValue<string>(); var sub = payload["sub"]?.GetValue<string>();
        if (iss is null || iss != sub) return (null, "iss and sub must both be the client_id.");
        var client = await core.FhirClients.SingleOrDefaultAsync(x => x.ClientId == iss, ct);
        if (client is null || !client.IsActive || client.PublicKeyPem is null) return (null, "Unknown client, switched off, or it has no public key.");
        var aud = payload["aud"];
        var audOk = aud is JsonArray arr ? arr.Any(a => a?.GetValue<string>() == tokenUrl) : aud?.GetValue<string>() == tokenUrl;
        if (!audOk) return (null, $"aud must be the token URL ({tokenUrl}).");
        var now = clock.GetUtcNow();
        if (payload["exp"]?.GetValue<long>() is not { } exp) return (null, "exp is missing.");
        var expires = DateTimeOffset.FromUnixTimeSeconds(exp);
        if (expires < now.AddSeconds(-30) || expires > now.AddMinutes(5).AddSeconds(30)) return (null, "exp must be in the next 5 minutes.");
        var jti = payload["jti"]?.GetValue<string>();
        if (string.IsNullOrEmpty(jti) || jti.Length > 150) return (null, "jti is missing.");
        var alg = header["alg"]?.GetValue<string>();
        var data = Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]);
        byte[] sig;
        try { sig = B64Bytes(parts[2]); } catch (FormatException) { return (null, "The signature could not be read."); }
        if (!Verify(client.PublicKeyPem, alg, data, sig)) return (null, "The signature does not match the client's public key (RS384, ES384, RS256 or ES256).");
        var key = client.ClientId + ":" + jti;
        if (await core.FhirJtis.AnyAsync(x => x.Id == key, ct)) return (null, "This assertion was already used (jti).");
        core.FhirJtis.Add(new FhirJti { Id = key, ExpiresAt = expires.AddMinutes(1) });
        return (client, null);
    }

    public static bool Verify(string pem, string? alg, byte[] data, byte[] sig)
    {
        var hash = alg switch { "RS384" or "ES384" => HashAlgorithmName.SHA384, "RS256" or "ES256" => HashAlgorithmName.SHA256, _ => default };
        if (hash == default) return false;
        try
        {
            if (alg!.StartsWith("RS", StringComparison.Ordinal))
            {
                using var rsa = RSA.Create(); rsa.ImportFromPem(pem);
                return rsa.VerifyData(data, sig, hash, RSASignaturePadding.Pkcs1);
            }
            using var ec = ECDsa.Create(); ec.ImportFromPem(pem);
            return ec.VerifyData(data, sig, hash, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch (Exception e) when (e is ArgumentException or CryptographicException) { return false; }
    }

    private static string B64(string s) => Encoding.UTF8.GetString(B64Bytes(s));
    private static byte[] B64Bytes(string s)
    {
        var t = s.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(t.PadRight(t.Length + (4 - t.Length % 4) % 4, '='));
    }

    // ---------- Bearer check ----------

    /// <summary>The connected system making a FHIR request and what it may do.</summary>
    public sealed record Caller(FhirClient Client, string[] Scopes)
    {
        public bool May(string resource) => Scopes.Any(s => s is "system/*.read" or "system/*.rs" or "system/*.r" or "system/*.s"
            || s == $"system/{resource}.read" || s == $"system/{resource}.rs" || s == $"system/{resource}.r" || s == $"system/{resource}.s");
    }

    public async Task<Caller?> CallerAsync(string? authorization, CancellationToken ct = default)
    {
        if (authorization is null || !authorization.StartsWith("Bearer ", StringComparison.Ordinal)) return null;
        var hash = FhirSecrets.Hash(authorization[7..].Trim());
        var t = await core.FhirTokens.AsNoTracking().SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (t is null || t.ExpiresAt < clock.GetUtcNow()) return null;
        var c = await core.FhirClients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == t.ClientId, ct);
        return c is { IsActive: true } ? new Caller(c, t.Scopes.Split(' ', StringSplitOptions.RemoveEmptyEntries)) : null;
    }

    // ---------- Resources ----------

    public static JsonObject Outcome(string code, string text, string severity = "error") => new()
    {
        ["resourceType"] = "OperationOutcome",
        ["issue"] = new JsonArray(new JsonObject { ["severity"] = severity, ["code"] = code, ["diagnostics"] = text }),
    };

    public async Task<JsonObject?> ReadAsync(Caller who, string type, Guid id, CancellationToken ct = default)
    {
        var list = await SearchCoreAsync(who, type, new Dictionary<string, string> { ["_id"] = id.ToString() }, 1, ct);
        return list.Count == 1 ? list[0] : null;
    }

    public async Task<JsonObject> SearchAsync(Caller who, string type, IReadOnlyDictionary<string, string> q, string selfUrl, CancellationToken ct = default)
    {
        var count = q.TryGetValue("_count", out var c) && int.TryParse(c, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? Math.Clamp(n, 1, 100) : 20;
        var found = await SearchCoreAsync(who, type, q, count, ct);
        var baseUrl = selfUrl[..selfUrl.IndexOf("/fhir/r4/", StringComparison.Ordinal)] + "/fhir/r4/";
        return new JsonObject
        {
            ["resourceType"] = "Bundle",
            ["type"] = "searchset",
            ["total"] = found.Count,
            ["link"] = new JsonArray(new JsonObject { ["relation"] = "self", ["url"] = selfUrl }),
            ["entry"] = new JsonArray([.. found.Select(r => (JsonNode)new JsonObject
            {
                ["fullUrl"] = baseUrl + r["resourceType"]!.GetValue<string>() + "/" + r["id"]!.GetValue<string>(),
                ["resource"] = r, ["search"] = new JsonObject { ["mode"] = "match" },
            })]),
        };
    }

    private async Task<List<JsonObject>> SearchCoreAsync(Caller who, string type, IReadOnlyDictionary<string, string> q, int count, CancellationToken ct)
    {
        Guid? id = q.TryGetValue("_id", out var ids) && Guid.TryParse(ids, out var g) ? g : null;
        if (q.ContainsKey("_id") && id is null) return [];
        List<JsonObject> result;
        switch (type)
        {
            case "Patient":
                {
                    IQueryable<Patient> p = patients.Patients.AsNoTracking();
                    if (id is { } pid) p = p.Where(x => x.Id == pid);
                    if (q.TryGetValue("identifier", out var ident))
                    {
                        var value = ident.Contains('|') ? ident[(ident.IndexOf('|') + 1)..] : ident;
                        var clean = CountryPacks.Clean(value);
                        var upper = value.Trim().ToUpperInvariant();
                        p = p.Where(x => x.Nhi == upper || x.Mrn == upper || x.NationalId == clean);
                    }
                    if (q.TryGetValue("family", out var fam)) { var k = PatientService.SearchKey(fam); p = p.Where(x => x.FamilyNameSearch.StartsWith(k)); }
                    if (q.TryGetValue("given", out var giv)) { var k = PatientService.SearchKey(giv); p = p.Where(x => x.GivenNamesSearch.StartsWith(k)); }
                    if (q.TryGetValue("name", out var nm)) { var k = PatientService.SearchKey(nm); p = p.Where(x => x.FamilyNameSearch.StartsWith(k) || x.GivenNamesSearch.StartsWith(k)); }
                    if (q.TryGetValue("birthdate", out var bd))
                    {
                        if (!DateOnly.TryParseExact(bd.StartsWith("eq", StringComparison.Ordinal) ? bd[2..] : bd, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dob)) return [];
                        p = p.Where(x => x.DateOfBirth == dob);
                    }
                    if (id is null && !q.Keys.Any(k => k is "identifier" or "family" or "given" or "name" or "birthdate")) return []; // no browsing the whole register
                    var rows = await p.Include(x => x.Ethnicities).OrderBy(x => x.FamilyNameSearch).ThenBy(x => x.GivenNamesSearch).Take(count).ToListAsync(ct);
                    foreach (var r in rows) await audit.WriteAsync("fhir:" + who.Client.Name, "View", "Patient", r.Id.ToString(), r.Id.ToString(), "FHIR API", ct: ct);
                    result = [.. rows.Select(PatientResource)];
                    break;
                }
            case "Practitioner":
                {
                    var p = core.Clinicians.AsNoTracking().AsQueryable();
                    if (id is { } cid) p = p.Where(x => x.Id == cid);
                    if (q.TryGetValue("name", out var nm)) p = p.Where(x => x.Name.Contains(nm));
                    if (q.TryGetValue("identifier", out var ident)) { var v = ident.Contains('|') ? ident[(ident.IndexOf('|') + 1)..] : ident; p = p.Where(x => x.HpiCpn == v); }
                    result = [.. (await p.OrderBy(x => x.Name).Take(count).ToListAsync(ct)).Select(x => new JsonObject
                    {
                        ["resourceType"] = "Practitioner", ["id"] = x.Id.ToString(), ["active"] = x.IsActive,
                        ["identifier"] = x.HpiCpn is null ? new JsonArray() : new JsonArray(new JsonObject { ["system"] = "https://standards.digital.health.nz/ns/hpi-person-id", ["value"] = x.HpiCpn }),
                        ["name"] = new JsonArray(new JsonObject { ["text"] = x.Name }),
                        ["telecom"] = Telecom(x.Phone, null, x.Email),
                    })];
                    break;
                }
            case "Organization":
                {
                    var p = core.Organisations.AsNoTracking().AsQueryable();
                    if (id is { } oid) p = p.Where(x => x.Id == oid);
                    result = [.. (await p.Take(count).ToListAsync(ct)).Select(x => new JsonObject
                    {
                        ["resourceType"] = "Organization", ["id"] = x.Id.ToString(), ["active"] = true, ["name"] = x.Name,
                        ["identifier"] = x.HpiOrganisationId is null ? new JsonArray() : new JsonArray(new JsonObject { ["system"] = "https://standards.digital.health.nz/ns/hpi-organisation-id", ["value"] = x.HpiOrganisationId }),
                    })];
                    break;
                }
            case "Location":
                {
                    var sites = core.Sites.AsNoTracking().AsQueryable();
                    var rooms = core.Locations.AsNoTracking().AsQueryable();
                    if (id is { } lid) { sites = sites.Where(x => x.Id == lid); rooms = rooms.Where(x => x.Id == lid); }
                    if (q.TryGetValue("name", out var nm)) { sites = sites.Where(x => x.Name.Contains(nm)); rooms = rooms.Where(x => x.Name.Contains(nm)); }
                    var siteRows = await sites.Take(count).ToListAsync(ct);
                    var roomRows = await rooms.Take(count).Join(core.Facilities, l => l.FacilityId, f => f.Id, (l, f) => new { l, f.SiteId }).ToListAsync(ct);
                    result = [.. siteRows.Select(s => new JsonObject
                    {
                        ["resourceType"] = "Location", ["id"] = s.Id.ToString(), ["status"] = s.IsActive ? "active" : "inactive", ["name"] = s.Name, ["mode"] = "instance",
                        ["physicalType"] = Code("http://terminology.hl7.org/CodeSystem/location-physical-type", "si", "Site"),
                        ["address"] = new JsonObject { ["line"] = new JsonArray([.. new[] { s.AddressLine1, s.AddressLine2, s.Suburb }.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => (JsonNode)v!)]), ["city"] = s.City, ["postalCode"] = s.Postcode },
                        ["telecom"] = Telecom(s.Phone, null, s.Email),
                    }), .. roomRows.Select(r => new JsonObject
                    {
                        ["resourceType"] = "Location", ["id"] = r.l.Id.ToString(), ["status"] = r.l.IsActive ? "active" : "inactive", ["name"] = r.l.Name, ["mode"] = "instance",
                        ["physicalType"] = Code("http://terminology.hl7.org/CodeSystem/location-physical-type", "ro", "Room"),
                        ["partOf"] = new JsonObject { ["reference"] = "Location/" + r.SiteId },
                    })];
                    result = [.. result.Take(count)];
                    break;
                }
            case "AllergyIntolerance":
                {
                    var p = patients.Alerts.AsNoTracking().Where(a => a.Type == AlertType.Allergy);
                    if (id is { } aid) p = p.Where(x => x.Id == aid);
                    if (q.TryGetValue("patient", out var pat)) { if (!Guid.TryParse(pat.Replace("Patient/", "", StringComparison.Ordinal), out var pg)) return []; p = p.Where(x => x.PatientId == pg); }
                    else if (id is null) return [];
                    var rows = await p.OrderBy(x => x.RecordedAt).Take(count).ToListAsync(ct);
                    foreach (var pidGroup in rows.Select(r => r.PatientId).Distinct()) await audit.WriteAsync("fhir:" + who.Client.Name, "View", "AllergyIntolerance", pidGroup.ToString(), pidGroup.ToString(), "FHIR API", ct: ct);
                    result = [.. rows.Select(a => new JsonObject
                    {
                        ["resourceType"] = "AllergyIntolerance", ["id"] = a.Id.ToString(),
                        ["clinicalStatus"] = Code("http://terminology.hl7.org/CodeSystem/allergyintolerance-clinical", a.IsActive ? "active" : "inactive", null),
                        ["verificationStatus"] = Code("http://terminology.hl7.org/CodeSystem/allergyintolerance-verification", "unconfirmed", null),
                        ["criticality"] = a.Severity == AlertSeverity.Critical ? "high" : "low",
                        ["code"] = new JsonObject { ["text"] = a.Description },
                        ["patient"] = new JsonObject { ["reference"] = "Patient/" + a.PatientId },
                        ["recordedDate"] = a.RecordedAt.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture),
                    })];
                    break;
                }
            case "Appointment" when TheatreLicensed:
                {
                    var theatre = services.GetRequiredService<TheatreDbContext>();
                    var p = theatre.Bookings.AsNoTracking().Join(theatre.Sessions, b => b.SessionId, s => s.Id, (b, s) => new { b, s });
                    if (id is { } bid) p = p.Where(x => x.b.Id == bid);
                    if (q.TryGetValue("patient", out var pat)) { if (!Guid.TryParse(pat.Replace("Patient/", "", StringComparison.Ordinal), out var pg)) return []; p = p.Where(x => x.b.PatientId == pg); }
                    if (q.TryGetValue("date", out var date))
                    {
                        var op = date.Length > 2 && char.IsLetter(date[0]) ? date[..2] : "eq";
                        if (!DateOnly.TryParseExact(op == "eq" && !char.IsLetter(date[0]) ? date : date[2..], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return [];
                        p = op switch { "ge" => p.Where(x => x.s.Date >= d), "le" => p.Where(x => x.s.Date <= d), "gt" => p.Where(x => x.s.Date > d), "lt" => p.Where(x => x.s.Date < d), _ => p.Where(x => x.s.Date == d) };
                    }
                    if (id is null && !q.ContainsKey("patient") && !q.ContainsKey("date")) return [];
                    var rows = await p.OrderBy(x => x.s.Date).ThenBy(x => x.s.StartTime).ThenBy(x => x.b.Order).Take(count).ToListAsync(ct);
                    foreach (var pidGroup in rows.Select(r => r.b.PatientId).Distinct()) await audit.WriteAsync("fhir:" + who.Client.Name, "View", "Appointment", pidGroup.ToString(), pidGroup.ToString(), "FHIR API", ct: ct);
                    result = [.. rows.Select(x =>
                    {
                        var start = NzTime.FromLocal(x.s.Date.ToDateTime(x.s.StartTime));
                        return new JsonObject
                        {
                            ["resourceType"] = "Appointment", ["id"] = x.b.Id.ToString(), ["status"] = AppointmentStatus(x.b.Status),
                            ["description"] = x.b.Procedure, ["start"] = start.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture),
                            ["end"] = NzTime.FromLocal(x.s.Date.ToDateTime(x.s.EndTime)).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture),
                            ["minutesDuration"] = x.b.DurationMinutes,
                            ["participant"] = new JsonArray(
                                new JsonObject { ["actor"] = new JsonObject { ["reference"] = "Patient/" + x.b.PatientId }, ["status"] = "accepted" },
                                new JsonObject { ["actor"] = new JsonObject { ["reference"] = "Practitioner/" + x.s.SurgeonId }, ["status"] = "accepted" },
                                new JsonObject { ["actor"] = new JsonObject { ["reference"] = "Location/" + x.s.LocationId }, ["status"] = "accepted" }),
                        };
                    })];
                    break;
                }
            default:
                return [];
        }
        return result;
    }

    private static string AppointmentStatus(BookingStatus s) => s switch
    {
        BookingStatus.Booked or BookingStatus.Confirmed => "booked",
        BookingStatus.Arrived => "arrived",
        BookingStatus.InTheatre or BookingStatus.Recovery => "checked-in",
        BookingStatus.Discharged => "fulfilled",
        BookingStatus.Cancelled => "cancelled",
        BookingStatus.DidNotAttend => "noshow",
        _ => "proposed",
    };

    private static JsonObject Code(string system, string code, string? display)
    {
        var c = new JsonObject { ["system"] = system, ["code"] = code };
        if (display is not null) c["display"] = display;
        return new JsonObject { ["coding"] = new JsonArray(c) };
    }

    private static JsonArray Telecom(string? phone, string? mobile, string? email)
    {
        var a = new JsonArray();
        if (!string.IsNullOrWhiteSpace(phone)) a.Add(new JsonObject { ["system"] = "phone", ["value"] = phone, ["use"] = "work" });
        if (!string.IsNullOrWhiteSpace(mobile)) a.Add(new JsonObject { ["system"] = "phone", ["value"] = mobile, ["use"] = "mobile" });
        if (!string.IsNullOrWhiteSpace(email)) a.Add(new JsonObject { ["system"] = "email", ["value"] = email });
        return a;
    }

    /// <summary>Identifier systems for each country's national health number.</summary>
    public static string NationalIdSystem(string country, string value) => country switch
    {
        "AU" => value.Length == 16 ? "http://ns.electronichealth.net.au/id/hi/ihi/1.0" : "http://ns.electronichealth.net.au/id/medicare-number",
        "GB" => "https://fhir.nhs.uk/Id/nhs-number",
        "US" => "http://hl7.org/fhir/sid/us-mbi",
        _ => "urn:brightpas:national-id",
    };

    /// <summary>One patient as a FHIR R4 Patient resource.</summary>
    public static JsonObject PatientResource(Patient p)
    {
        var ids = new JsonArray(new JsonObject
        {
            ["type"] = Code("http://terminology.hl7.org/CodeSystem/v2-0203", "MR", "Medical record number"),
            ["system"] = "urn:brightpas:mrn",
            ["value"] = p.Mrn,
        });
        if (p.Nhi is not null) ids.Add(new JsonObject { ["system"] = "https://standards.digital.health.nz/ns/nhi-id", ["value"] = p.Nhi.Trim() });
        if (p.NationalId is not null) ids.Add(new JsonObject { ["system"] = NationalIdSystem(Regional.CountryCode, p.NationalId), ["value"] = p.NationalId });
        var names = new JsonArray(new JsonObject
        {
            ["use"] = "official",
            ["family"] = p.FamilyName,
            ["given"] = new JsonArray([.. p.GivenNames.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(g => (JsonNode)g)]),
        });
        if (!string.IsNullOrWhiteSpace(p.PreferredName)) names.Add(new JsonObject { ["use"] = "usual", ["given"] = new JsonArray(p.PreferredName) });
        var r = new JsonObject
        {
            ["resourceType"] = "Patient",
            ["id"] = p.Id.ToString(),
            ["meta"] = new JsonObject { ["lastUpdated"] = (p.UpdatedAt ?? p.CreatedAt).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture) },
            ["identifier"] = ids,
            ["active"] = p.MergedIntoId is null,
            ["name"] = names,
            ["telecom"] = Telecom(p.HomePhone, p.MobilePhone, p.Email),
            ["gender"] = p.Sex switch { BirthSex.Female => "female", BirthSex.Male => "male", BirthSex.Indeterminate => "other", _ => "unknown" },
            ["birthDate"] = p.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        };
        var lines = new[] { p.AddressLine1, p.AddressLine2, p.Suburb }.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
        if (lines.Count > 0 || p.City is not null || p.Postcode is not null)
            r["address"] = new JsonArray(new JsonObject { ["use"] = "home", ["line"] = new JsonArray([.. lines.Select(v => (JsonNode)v!)]), ["city"] = p.City, ["postalCode"] = p.Postcode, ["country"] = Regional.CountryCode });
        if (p.Language is not null)
            r["communication"] = new JsonArray(new JsonObject { ["language"] = Code("urn:ietf:bcp:47", p.Language, null), ["preferred"] = true });
        if (p.MergedIntoId is { } into)
            r["link"] = new JsonArray(new JsonObject { ["other"] = new JsonObject { ["reference"] = "Patient/" + into }, ["type"] = "replaced-by" });
        return r;
    }

    // ---------- Discovery ----------

    public JsonObject Capability(string baseUrl) => new()
    {
        ["resourceType"] = "CapabilityStatement",
        ["status"] = "active",
        ["kind"] = "instance",
        ["fhirVersion"] = "4.0.1",
        ["date"] = clock.GetUtcNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ["software"] = new JsonObject { ["name"] = "BrightPAS", ["version"] = typeof(FhirServer).Assembly.GetName().Version?.ToString(3) },
        ["implementation"] = new JsonObject { ["description"] = "BrightPAS – Patient & Hospital Management System (read-only FHIR R4)", ["url"] = baseUrl },
        ["format"] = new JsonArray("application/fhir+json", "json"),
        ["rest"] = new JsonArray(new JsonObject
        {
            ["mode"] = "server",
            ["security"] = new JsonObject
            {
                ["service"] = new JsonArray(Code("http://terminology.hl7.org/CodeSystem/restful-security-service", "SMART-on-FHIR", "SMART-on-FHIR")),
                ["extension"] = new JsonArray(new JsonObject
                {
                    ["url"] = "http://fhir-registry.smarthealthit.org/StructureDefinition/oauth-uris",
                    ["extension"] = new JsonArray(new JsonObject { ["url"] = "token", ["valueUri"] = baseUrl + "/auth/token" }),
                }),
            },
            ["resource"] = new JsonArray([.. Offered.Select(t => (JsonNode)new JsonObject
            {
                ["type"] = t,
                ["interaction"] = new JsonArray(new JsonObject { ["code"] = "read" }, new JsonObject { ["code"] = "search-type" }),
                ["searchParam"] = new JsonArray([.. SearchParams(t).Select(s => (JsonNode)new JsonObject { ["name"] = s.Name, ["type"] = s.Type })]),
            })]),
        }),
    };

    private static (string Name, string Type)[] SearchParams(string type) => type switch
    {
        "Patient" => [("_id", "token"), ("identifier", "token"), ("family", "string"), ("given", "string"), ("name", "string"), ("birthdate", "date")],
        "Practitioner" => [("_id", "token"), ("identifier", "token"), ("name", "string")],
        "Location" => [("_id", "token"), ("name", "string")],
        "AllergyIntolerance" => [("_id", "token"), ("patient", "reference")],
        "Appointment" => [("_id", "token"), ("patient", "reference"), ("date", "date")],
        _ => [("_id", "token")],
    };

    public static JsonObject SmartConfiguration(string baseUrl) => new()
    {
        ["token_endpoint"] = baseUrl + "/auth/token",
        ["token_endpoint_auth_methods_supported"] = new JsonArray("private_key_jwt", "client_secret_basic", "client_secret_post"),
        ["token_endpoint_auth_signing_alg_values_supported"] = new JsonArray("RS384", "ES384", "RS256", "ES256"),
        ["grant_types_supported"] = new JsonArray("client_credentials"),
        ["scopes_supported"] = new JsonArray([.. Resources.Select(r => (JsonNode)$"system/{r}.read"), .. Resources.Select(r => (JsonNode)$"system/{r}.rs"), "system/*.read", "system/*.rs"]),
        ["capabilities"] = new JsonArray("client-confidential-asymmetric", "client-confidential-symmetric", "permission-v1", "permission-v2"),
    };

    // ---------- Administration ----------

    /// <summary>Input to Caller.AddClientAsync.</summary>
    public sealed record ClientEdit(string Name, string Scopes, string? PublicKeyPem, bool UseSecret);

    public async Task<IReadOnlyList<FhirClient>> ClientsAsync(CancellationToken ct = default) => await core.FhirClients.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

    /// <summary>Adds a client. Returns the client id and – for secret clients – the secret, shown once.</summary>
    public async Task<(FhirClient? Client, string? Secret, IReadOnlyList<string> Errors)> AddClientAsync(ClientEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        var name = (e.Name ?? "").Trim();
        if (name.Length is < 2 or > 100) errors.Add("Give the system a name (2–100 characters).");
        var scopes = (e.Scopes ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal).ToList();
        if (scopes.Count == 0 || scopes.Any(s => GrantScopes("system/*.read system/*.rs", s).Count == 0)) errors.Add("Choose what it may read (scopes like system/Patient.read).");
        var pem = e.PublicKeyPem?.Trim();
        if (!e.UseSecret)
        {
            if (string.IsNullOrEmpty(pem)) errors.Add("Paste the system's public key (PEM), or choose a client secret instead.");
            else if (!ValidPublicKey(pem)) errors.Add("That public key could not be read. Paste a PEM RSA (2048 bits or more) or EC P-256/P-384 public key.");
        }
        if (errors.Count > 0) return (null, null, errors);
        var secret = e.UseSecret ? FhirSecrets.NewToken("bpfs_") : null;
        var c = new FhirClient
        {
            Name = name,
            ClientId = "bp-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant(),
            Scopes = string.Join(' ', scopes),
            SecretHash = secret is null ? null : FhirSecrets.Hash(secret),
            PublicKeyPem = e.UseSecret ? null : pem,
            CreatedAt = clock.GetUtcNow(),
            CreatedBy = user,
        };
        core.FhirClients.Add(c);
        await core.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Create", "FhirClient", c.Id.ToString(), reason: $"{name}: {c.Scopes}", ct: ct);
        return (c, secret, []);
    }

    public static bool ValidPublicKey(string pem)
    {
        try { using var rsa = RSA.Create(); rsa.ImportFromPem(pem); return rsa.KeySize >= 2048; }
        catch (Exception e) when (e is ArgumentException or CryptographicException) { }
        try { using var ec = ECDsa.Create(); ec.ImportFromPem(pem); return ec.KeySize is 256 or 384; }
        catch (Exception e) when (e is ArgumentException or CryptographicException) { return false; }
    }

    public async Task<string?> SwitchOffAsync(Guid id, string user, CancellationToken ct = default)
    {
        var c = await core.FhirClients.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return "Not found.";
        c.IsActive = false;
        core.FhirTokens.RemoveRange(core.FhirTokens.Where(t => t.ClientId == id));
        await core.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Revoke", "FhirClient", id.ToString(), reason: c.Name, ct: ct);
        return null;
    }
}
