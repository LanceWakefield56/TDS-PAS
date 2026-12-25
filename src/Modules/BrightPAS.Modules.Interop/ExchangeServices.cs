using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;

namespace BrightPAS.Modules.Interop;

/// <summary>Request body for PUT /api/exchange/settings.</summary>
public sealed record ExchangeSettingsInput(ExchangeNetwork Network, string? Endpoint, bool Enabled);
/// <summary>Input to ExchangeService.CreateShareAsync and ExchangeService.Document.</summary>
public sealed record SummarySection(string Title, IReadOnlyList<string> Lines);
/// <summary>Returned by ExchangeService.InboxAsync.</summary>
public sealed record ReceivedRow(Received Item, string? Patient);

/// <summary>
/// National record exchange (0.75.0, ADR 0092). A share is a FHIR R4 document bundle (Composition + Patient + allergies + sections given
/// by the caller), kept so it can be downloaded as a file or sent to the configured endpoint. Patients can opt out. Received summaries are
/// matched to a patient by NHI or national number and listed for a clinician to review – nothing is merged automatically.
/// </summary>
public sealed class ExchangeService(XchgDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public const string NhiSystem = "https://standards.digital.health.nz/ns/nhi-id";
    public const int MaxDocument = 2_000_000;

    public static string NetworkName(ExchangeNetwork n) => n switch
    {
        ExchangeNetwork.NzHie => "NZ health information exchange",
        ExchangeNetwork.AuMyHealthRecord => "My Health Record (Australia)",
        ExchangeNetwork.UkGpConnect => "GP Connect / shared care record (UK)",
        ExchangeNetwork.UsTefca => "TEFCA / Carequality (US)",
        _ => "Other exchange",
    };

    public async Task<ExchangeSettings> SettingsAsync(CancellationToken ct = default) =>
        await db.Settings.AsNoTracking().SingleOrDefaultAsync(ct) ?? new ExchangeSettings();

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(ExchangeSettingsInput r, string user, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(r.Network)) return ["Choose the network."];
        var url = string.IsNullOrWhiteSpace(r.Endpoint) ? null : r.Endpoint.Trim();
        if (url is not null && (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps)) return ["The endpoint must be an https:// address."];
        if (r.Enabled && url is null) return ["Set the endpoint before switching sending on."];
        var s = await db.Settings.SingleOrDefaultAsync(ct);
        if (s is null) db.Settings.Add(s = new ExchangeSettings());
        (s.Network, s.Endpoint, s.Enabled, s.UpdatedAt, s.UpdatedBy) = (r.Network, url, r.Enabled, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ExchangeSettingsSaved", "ExchangeSettings", "1", ct: ct);
        return [];
    }

    public async Task<OptOut?> OptOutAsync(Guid patientId, CancellationToken ct = default) => await db.OptOuts.AsNoTracking().SingleOrDefaultAsync(o => o.PatientId == patientId, ct);

    public async Task<string?> SetOptOutAsync(Guid patientId, bool optOut, string? reason, string user, CancellationToken ct = default)
    {
        if (!await patients.Patients.AnyAsync(p => p.Id == patientId, ct)) return "Patient not found.";
        var o = await db.OptOuts.SingleOrDefaultAsync(x => x.PatientId == patientId, ct);
        if (optOut)
        {
            if (string.IsNullOrWhiteSpace(reason)) return "Record what the patient asked for.";
            if (o is null) db.OptOuts.Add(o = new OptOut { PatientId = patientId });
            (o.Reason, o.At, o.By) = (reason.Trim()[..Math.Min(reason.Trim().Length, 300)], clock.GetUtcNow(), user);
        }
        else if (o is not null) db.OptOuts.Remove(o);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, optOut ? "ExchangeOptOut" : "ExchangeOptIn", "Patient", patientId.ToString(), patientId: patientId.ToString(), ct: ct);
        return null;
    }

    /// <summary>Builds and keeps the document. <paramref name="patientResource"/> is the FHIR Patient (from the FHIR server's mapping).</summary>
    public async Task<(Share? Share, IReadOnlyList<string> Errors)> CreateShareAsync(Guid patientId, ShareKind kind, JsonObject patientResource, IReadOnlyList<SummarySection> sections, string user, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(kind)) return (null, ["Choose summary or discharge."]);
        if (!await patients.Patients.AnyAsync(p => p.Id == patientId, ct)) return (null, ["Patient not found."]);
        if (await db.OptOuts.AnyAsync(o => o.PatientId == patientId, ct)) return (null, ["The patient has opted out of sharing their record."]);
        var settings = await SettingsAsync(ct);
        var now = clock.GetUtcNow();
        var allergies = await patients.Alerts.AsNoTracking().Where(a => a.PatientId == patientId && a.IsActive && a.Type == AlertType.Allergy).OrderBy(a => a.RecordedAt).ToListAsync(ct);
        var doc = Document(patientId, kind, patientResource, allergies, sections, now, user);
        var s = new Share { PatientId = patientId, Kind = kind, Destination = settings.Enabled ? NetworkName(settings.Network) : "File", Document = doc.ToJsonString(), CreatedAt = now, CreatedBy = user };
        db.Shares.Add(s);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ExchangeShareCreated", "Share", s.Id.ToString(), patientId: patientId.ToString(), ct: ct);
        return (s, []);
    }

    /// <summary>Builds the FHIR document that is shared with another provider.</summary>
    public static JsonObject Document(Guid patientId, ShareKind kind, JsonObject patientResource, IReadOnlyList<PatientAlert> allergies, IReadOnlyList<SummarySection> sections, DateTimeOffset now, string author)
    {
        string Ref(string type, Guid id) => $"urn:uuid:{id}";
        var pref = Ref("Patient", patientId);
        var entries = new JsonArray();
        var composition = new JsonObject
        {
            ["resourceType"] = "Composition",
            ["status"] = "final",
            ["type"] = new JsonObject { ["coding"] = new JsonArray(new JsonObject { ["system"] = "http://loinc.org", ["code"] = kind == ShareKind.Discharge ? "18842-5" : "60591-5", ["display"] = kind == ShareKind.Discharge ? "Discharge summary" : "Patient summary Document" }) },
            ["subject"] = new JsonObject { ["reference"] = pref },
            ["date"] = now.ToString("yyyy-MM-ddTHH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture),
            ["author"] = new JsonArray(new JsonObject { ["display"] = author }),
            ["title"] = kind == ShareKind.Discharge ? "Discharge summary" : "Patient summary",
        };
        var compId = Guid.NewGuid();
        entries.Add(new JsonObject { ["fullUrl"] = Ref("Composition", compId), ["resource"] = composition });
        var pat = (JsonObject)patientResource.DeepClone();
        entries.Add(new JsonObject { ["fullUrl"] = pref, ["resource"] = pat });
        var secs = new JsonArray();
        var allergyRefs = new JsonArray();
        foreach (var a in allergies)
        {
            var id = Guid.NewGuid();
            allergyRefs.Add(new JsonObject { ["reference"] = Ref("AllergyIntolerance", id) });
            entries.Add(new JsonObject
            {
                ["fullUrl"] = Ref("AllergyIntolerance", id),
                ["resource"] = new JsonObject
                {
                    ["resourceType"] = "AllergyIntolerance",
                    ["clinicalStatus"] = new JsonObject { ["coding"] = new JsonArray(new JsonObject { ["system"] = "http://terminology.hl7.org/CodeSystem/allergyintolerance-clinical", ["code"] = "active" }) },
                    ["criticality"] = a.Severity == AlertSeverity.Critical ? "high" : "low",
                    ["code"] = new JsonObject { ["text"] = a.Description },
                    ["patient"] = new JsonObject { ["reference"] = pref },
                    ["recordedDate"] = a.RecordedAt.ToString("yyyy-MM-ddTHH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture),
                },
            });
        }
        secs.Add(Section("Allergies and intolerances", "48765-2", allergies.Count == 0 ? ["No known allergies recorded."] : [.. allergies.Select(a => a.Description)], allergyRefs));
        foreach (var s in sections.Where(s => s.Lines.Count > 0)) secs.Add(Section(s.Title, null, s.Lines, null));
        composition["section"] = secs;
        return new JsonObject
        {
            ["resourceType"] = "Bundle",
            ["type"] = "document",
            ["identifier"] = new JsonObject { ["system"] = "urn:ietf:rfc:3986", ["value"] = $"urn:uuid:{Guid.NewGuid()}" },
            ["timestamp"] = now.ToString("yyyy-MM-ddTHH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture),
            ["entry"] = entries,
        };
    }

    private static JsonObject Section(string title, string? loinc, IReadOnlyList<string> lines, JsonArray? refs)
    {
        var div = "<div xmlns=\"http://www.w3.org/1999/xhtml\"><ul>" + string.Concat(lines.Select(l => "<li>" + System.Net.WebUtility.HtmlEncode(l) + "</li>")) + "</ul></div>";
        var s = new JsonObject { ["title"] = title, ["text"] = new JsonObject { ["status"] = "generated", ["div"] = div } };
        if (loinc is not null) s["code"] = new JsonObject { ["coding"] = new JsonArray(new JsonObject { ["system"] = "http://loinc.org", ["code"] = loinc }) };
        if (refs is { Count: > 0 }) s["entry"] = refs;
        return s;
    }

    public async Task<Share?> ShareAsync(Guid id, CancellationToken ct = default) => await db.Shares.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<Share>> SharesAsync(Guid? patientId, CancellationToken ct = default)
    {
        var q = db.Shares.AsNoTracking();
        if (patientId is { } p) q = q.Where(s => s.PatientId == p);
        return await q.OrderByDescending(s => s.CreatedAt).Take(200).Select(s => new Share { Id = s.Id, PatientId = s.PatientId, Kind = s.Kind, Destination = s.Destination, Status = s.Status, CreatedAt = s.CreatedAt, CreatedBy = s.CreatedBy, SentAt = s.SentAt, Error = s.Error }).ToListAsync(ct);
    }

    public async Task MarkAsync(Guid id, bool sent, string? error, CancellationToken ct = default)
    {
        var s = await db.Shares.SingleAsync(x => x.Id == id, ct);
        (s.Status, s.SentAt, s.Error) = sent ? (ShareStatus.Sent, clock.GetUtcNow(), null) : (ShareStatus.Failed, s.SentAt, error?[..Math.Min(error.Length, 500)]);
        await db.SaveChangesAsync(ct);
    }

    public async Task<string?> WithdrawAsync(Guid id, string user, CancellationToken ct = default)
    {
        var s = await db.Shares.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (s is null) return "Not found.";
        if (s.Status == ShareStatus.Withdrawn) return "Already withdrawn.";
        s.Status = ShareStatus.Withdrawn;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ExchangeShareWithdrawn", "Share", s.Id.ToString(), patientId: s.PatientId.ToString(), ct: ct);
        return null;
    }

    /// <summary>Takes in a FHIR bundle (document or collection) from another provider: matches the patient and lists what it says for review.</summary>
    public async Task<(Received? Item, IReadOnlyList<string> Errors)> ReceiveAsync(string json, string source, Guid? patientId, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(source)) return (null, ["Say where the summary came from."]);
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaxDocument) return (null, ["Paste or import a FHIR bundle (up to 2 MB)."]);
        JsonObject? bundle;
        try { bundle = JsonNode.Parse(json) as JsonObject; }
        catch (JsonException) { return (null, ["That is not valid JSON."]); }
        if (bundle?["resourceType"]?.GetValue<string>() != "Bundle" || bundle["entry"] is not JsonArray entries) return (null, ["That is not a FHIR Bundle with entries."]);
        var resources = entries.Select(e => e?["resource"] as JsonObject).OfType<JsonObject>().ToList();
        string? Type(JsonObject r) => r["resourceType"]?.GetValue<string>();
        static string? Text(JsonNode? cc) => cc?["text"]?.GetValue<string>() ?? (cc?["coding"] as JsonArray)?.Select(c => c?["display"]?.GetValue<string>()).FirstOrDefault(d => d is not null);
        var lines = new List<string>();
        foreach (var r in resources)
        {
            switch (Type(r))
            {
                case "AllergyIntolerance": lines.Add("Allergy: " + (Text(r["code"]) ?? "(not named)") + (r["criticality"]?.GetValue<string>() == "high" ? " – high risk" : "")); break;
                case "MedicationStatement": case "MedicationRequest": lines.Add("Medicine: " + (Text(r["medicationCodeableConcept"]) ?? r["medicationReference"]?["display"]?.GetValue<string>() ?? "(not named)")); break;
                case "Condition": lines.Add("Problem: " + (Text(r["code"]) ?? "(not named)")); break;
                case "Immunization": lines.Add("Immunisation: " + (Text(r["vaccineCode"]) ?? "(not named)")); break;
                case "Procedure": lines.Add("Procedure: " + (Text(r["code"]) ?? "(not named)")); break;
            }
        }
        var matched = "Manual";
        if (patientId is { } chosen)
        {
            if (!await patients.Patients.AnyAsync(p => p.Id == chosen, ct)) return (null, ["Patient not found."]);
        }
        else
        {
            matched = "None";
            var pat = resources.FirstOrDefault(r => Type(r) == "Patient");
            foreach (var id in (pat?["identifier"] as JsonArray ?? []).OfType<JsonObject>())
            {
                var value = id["value"]?.GetValue<string>()?.Trim();
                if (string.IsNullOrEmpty(value)) continue;
                var system = id["system"]?.GetValue<string>() ?? "";
                var nhi = value.ToUpperInvariant();
                var hits = system == NhiSystem
                    ? await patients.Patients.AsNoTracking().Where(p => p.Nhi == nhi).Select(p => p.Id).Take(2).ToListAsync(ct)
                    : await patients.Patients.AsNoTracking().Where(p => p.NationalId == value).Select(p => p.Id).Take(2).ToListAsync(ct);
                if (hits.Count == 1) { patientId = hits[0]; matched = system == NhiSystem ? "NHI" : "National number"; break; }
            }
        }
        var x = new Received { PatientId = patientId, MatchedBy = matched, Source = source.Trim()[..Math.Min(source.Trim().Length, 200)], Document = json, Summary = string.Join("\n", lines.Take(80))[..Math.Min(string.Join("\n", lines.Take(80)).Length, 4000)], ReceivedAt = clock.GetUtcNow(), ReceivedBy = user };
        db.Received.Add(x);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ExchangeReceived", "Received", x.Id.ToString(), patientId: patientId?.ToString(), ct: ct);
        return (x, []);
    }

    public async Task<IReadOnlyList<ReceivedRow>> InboxAsync(bool all, CancellationToken ct = default)
    {
        var q = db.Received.AsNoTracking();
        if (!all) q = q.Where(r => r.Status == ReceivedStatus.New);
        var rows = await q.OrderByDescending(r => r.ReceivedAt).Take(200).Select(r => new Received { Id = r.Id, PatientId = r.PatientId, MatchedBy = r.MatchedBy, Source = r.Source, Summary = r.Summary, Status = r.Status, ReceivedAt = r.ReceivedAt, ReceivedBy = r.ReceivedBy, ReviewedAt = r.ReviewedAt, ReviewedBy = r.ReviewedBy, Note = r.Note }).ToListAsync(ct);
        var ids = rows.Where(r => r.PatientId is not null).Select(r => r.PatientId!.Value).Distinct().ToList();
        var names = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}", ct);
        return [.. rows.Select(r => new ReceivedRow(r, r.PatientId is { } p ? names.GetValueOrDefault(p) : null))];
    }

    public async Task<string?> ReviewAsync(Guid id, bool accept, Guid? patientId, string? note, string user, CancellationToken ct = default)
    {
        var r = await db.Received.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return "Not found.";
        if (r.Status != ReceivedStatus.New) return "Already reviewed.";
        if (patientId is { } p)
        {
            if (!await patients.Patients.AnyAsync(x => x.Id == p, ct)) return "Patient not found.";
            (r.PatientId, r.MatchedBy) = (p, "Manual");
        }
        if (accept && r.PatientId is null) return "Choose the patient first.";
        (r.Status, r.ReviewedAt, r.ReviewedBy, r.Note) = (accept ? ReceivedStatus.Reviewed : ReceivedStatus.Rejected, clock.GetUtcNow(), user, string.IsNullOrWhiteSpace(note) ? null : note.Trim()[..Math.Min(note.Trim().Length, 1000)]);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, accept ? "ExchangeReviewed" : "ExchangeRejected", "Received", r.Id.ToString(), patientId: r.PatientId?.ToString(), ct: ct);
        return null;
    }

    public async Task<string?> DocumentAsync(Guid receivedId, CancellationToken ct = default) =>
        await db.Received.AsNoTracking().Where(r => r.Id == receivedId).Select(r => r.Document).SingleOrDefaultAsync(ct);
}

/// <summary>Request body for PUT /api/openehr/settings.</summary>
public sealed record EhrSettingsInput(string? CdrUrl, bool Enabled, string? SystemId);
/// <summary>Input to OpenEhrService.VitalsAsync.</summary>
public sealed record VitalReading(string Kind, decimal Value, DateTimeOffset At);

/// <summary>
/// openEHR (0.75.0, ADR 0092): an EHR id per patient and compositions in FLAT JSON for two built-in templates – the adverse reaction
/// list (from allergy alerts) and vital signs (readings given by the caller). Kept for download, or sent to the repository when set up.
/// </summary>
public sealed class OpenEhrService(EhrDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public const string AllergyTemplate = "BrightPAS Adverse Reaction List.v1";
    public const string VitalsTemplate = "BrightPAS Vital Signs.v1";
    public static readonly string[] Templates = [AllergyTemplate, VitalsTemplate];

    public async Task<EhrSettings> SettingsAsync(CancellationToken ct = default) => await db.Settings.AsNoTracking().SingleOrDefaultAsync(ct) ?? new EhrSettings();

    public async Task<IReadOnlyList<string>> SaveSettingsAsync(EhrSettingsInput r, string user, CancellationToken ct = default)
    {
        var url = string.IsNullOrWhiteSpace(r.CdrUrl) ? null : r.CdrUrl.Trim().TrimEnd('/');
        if (url is not null && (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps)) return ["The repository address must be an https:// address."];
        if (r.Enabled && url is null) return ["Set the repository address before switching sending on."];
        var sid = string.IsNullOrWhiteSpace(r.SystemId) ? "brightpas" : r.SystemId.Trim();
        if (sid.Length > 60) return ["The system id is up to 60 characters."];
        var s = await db.Settings.SingleOrDefaultAsync(ct);
        if (s is null) db.Settings.Add(s = new EhrSettings());
        (s.CdrUrl, s.Enabled, s.SystemId, s.UpdatedAt, s.UpdatedBy) = (url, r.Enabled, sid, clock.GetUtcNow(), user);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "OpenEhrSettingsSaved", "EhrSettings", "1", ct: ct);
        return [];
    }

    public async Task<EhrRecord?> EhrAsync(Guid patientId, bool create, CancellationToken ct = default)
    {
        var e = await db.Ehrs.AsNoTracking().SingleOrDefaultAsync(x => x.PatientId == patientId, ct);
        if (e is not null || !create) return e;
        if (!await patients.Patients.AnyAsync(p => p.Id == patientId, ct)) return null;
        e = new EhrRecord { PatientId = patientId, CreatedAt = clock.GetUtcNow() };
        db.Ehrs.Add(e);
        await db.SaveChangesAsync(ct);
        return e;
    }

    private static string When(DateTimeOffset t) => t.ToString("yyyy-MM-ddTHH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture);

    public static Dictionary<string, object> Context(string root, DateTimeOffset now, string composer) => new(StringComparer.Ordinal)
    {
        [$"{root}/language|code"] = "en",
        [$"{root}/language|terminology"] = "ISO_639-1",
        [$"{root}/territory|code"] = "NZ",
        [$"{root}/territory|terminology"] = "ISO_3166-1",
        [$"{root}/context/start_time"] = When(now),
        [$"{root}/context/setting|code"] = "238",
        [$"{root}/context/setting|value"] = "other care",
        [$"{root}/context/setting|terminology"] = "openehr",
        [$"{root}/composer|name"] = composer,
    };

    public async Task<(Composition? Composition, IReadOnlyList<string> Errors)> AllergyListAsync(Guid patientId, string user, CancellationToken ct = default)
    {
        if (await EhrAsync(patientId, true, ct) is null) return (null, ["Patient not found."]);
        var now = clock.GetUtcNow();
        var allergies = await patients.Alerts.AsNoTracking().Where(a => a.PatientId == patientId && a.IsActive && a.Type == AlertType.Allergy).OrderBy(a => a.RecordedAt).ToListAsync(ct);
        const string root = "adverse_reaction_list";
        var flat = Context(root, now, user);
        if (allergies.Count == 0) flat[$"{root}/exclusion_global/global_exclusion_of_adverse_reactions|value"] = "No known allergies";
        for (var i = 0; i < allergies.Count; i++)
        {
            var a = allergies[i];
            flat[$"{root}/adverse_reaction_risk:{i}/substance"] = a.Description;
            flat[$"{root}/adverse_reaction_risk:{i}/criticality|code"] = a.Severity == AlertSeverity.Critical ? "at0102" : "at0101";
            flat[$"{root}/adverse_reaction_risk:{i}/criticality|value"] = a.Severity == AlertSeverity.Critical ? "High" : "Low";
            flat[$"{root}/adverse_reaction_risk:{i}/last_updated"] = When(a.RecordedAt);
        }
        return (await SaveAsync(patientId, AllergyTemplate, flat, user, ct), []);
    }

    /// <summary>Writes vital signs to the patient's openEHR record as a composition.</summary>
    public async Task<(Composition? Composition, IReadOnlyList<string> Errors)> VitalsAsync(Guid patientId, IReadOnlyList<VitalReading> readings, string user, CancellationToken ct = default)
    {
        if (readings.Count == 0) return (null, ["There are no readings to send."]);
        if (await EhrAsync(patientId, true, ct) is null) return (null, ["Patient not found."]);
        const string root = "vital_signs";
        var flat = Context(root, clock.GetUtcNow(), user);
        var n = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var r in readings.OrderBy(r => r.At))
        {
            var (path, unit) = r.Kind switch
            {
                "HeartRate" => ("pulse_heart_beat", "/min"),
                "SpO2" => ("pulse_oximetry", "%"),
                "Temperature" => ("body_temperature", "Cel"),
                "RespRate" => ("respiration", "/min"),
                "Systolic" => ("blood_pressure", "mm[Hg]"),
                "Weight" => ("body_weight", "kg"),
                _ => ("", ""),
            };
            if (path.Length == 0) continue;
            var i = n.GetValueOrDefault(path);
            n[path] = i + 1;
            var leaf = path switch { "pulse_heart_beat" => "rate", "pulse_oximetry" => "spo", "body_temperature" => "temperature", "respiration" => "rate", "blood_pressure" => "systolic", _ => "weight" };
            var at = $"{root}/{path}:{i}/any_event:0";
            flat[$"{at}/time"] = When(r.At);
            if (path == "pulse_oximetry") { flat[$"{at}/{leaf}|numerator"] = r.Value; flat[$"{at}/{leaf}|denominator"] = 100; }
            else { flat[$"{at}/{leaf}|magnitude"] = r.Value; flat[$"{at}/{leaf}|unit"] = unit; }
        }
        if (n.Count == 0) return (null, ["None of the readings fit the vital signs template."]);
        return (await SaveAsync(patientId, VitalsTemplate, flat, user, ct), []);
    }

    private async Task<Composition> SaveAsync(Guid patientId, string template, Dictionary<string, object> flat, string user, CancellationToken ct)
    {
        var c = new Composition { PatientId = patientId, Template = template, Json = JsonSerializer.Serialize(flat, JsonSerializerOptions.Web), CreatedAt = clock.GetUtcNow(), CreatedBy = user };
        db.Compositions.Add(c);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "OpenEhrComposition", "Composition", c.Id.ToString(), patientId: patientId.ToString(), ct: ct);
        return c;
    }

    public async Task<Composition?> CompositionAsync(Guid id, CancellationToken ct = default) => await db.Compositions.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Composition>> CompositionsAsync(Guid? patientId, CancellationToken ct = default)
    {
        var q = db.Compositions.AsNoTracking();
        if (patientId is { } p) q = q.Where(c => c.PatientId == p);
        return await q.OrderByDescending(c => c.CreatedAt).Take(200).Select(c => new Composition { Id = c.Id, PatientId = c.PatientId, Template = c.Template, Status = c.Status, CreatedAt = c.CreatedAt, CreatedBy = c.CreatedBy, SentAt = c.SentAt, Uid = c.Uid, Error = c.Error }).ToListAsync(ct);
    }

    public async Task MarkAsync(Guid id, string? uid, string? error, CancellationToken ct = default)
    {
        var c = await db.Compositions.SingleAsync(x => x.Id == id, ct);
        if (error is null) (c.Status, c.SentAt, c.Uid, c.Error) = (CompositionStatus.Sent, clock.GetUtcNow(), uid?[..Math.Min(uid.Length, 200)], null);
        else (c.Status, c.Error) = (CompositionStatus.Failed, error[..Math.Min(error.Length, 500)]);
        await db.SaveChangesAsync(ct);
    }
}
