using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.PublicHealth;

/// <summary>A lab result to look at for notifiable organisms (from the laboratory system or the labs inbox).</summary>
public sealed record LabFinding(Guid PatientId, string Reference, string Test, string Result, DateTimeOffset At);

/// <summary>
/// Electronic public health reporting (0.77.0, ADR 0094): lab results are looked through for notifiable organisms and a draft notification is
/// made for each new find (electronic lab reporting); drafts are sent to the health authority as HL7 v2 (ORU^R01) or FHIR R4 messages
/// (electronic case reports). The clinician still confirms; withdrawing works as for any notification. Test patients are never sent.
/// </summary>
public sealed class ElectronicReportingService(PhDbContext db, PatientsDbContext patients, PublicHealthService ph, AuditWriter audit, TimeProvider clock)
{
    public static readonly string[] Formats = ["HL7v2", "FHIR"];

    /// <summary>Words in a lab result that point to each condition (by code; the condition's own name is always used too).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> LabWords = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["MEASLES"] = ["measles"],
        ["MENING"] = ["neisseria meningitidis", "meningococc"],
        ["DIPH"] = ["corynebacterium diphtheriae"],
        ["HEPA"] = ["hepatitis a"],
        ["TYPHOID"] = ["salmonella typhi", "salmonella paratyphi"],
        ["LEGION"] = ["legionella"],
        ["PERT"] = ["bordetella pertussis", "pertussis"],
        ["TB"] = ["mycobacterium tuberculosis"],
        ["CAMPY"] = ["campylobacter"],
        ["SALM"] = ["salmonella"],
        ["GIARD"] = ["giardia"],
        ["STEC"] = ["stec", "shiga toxin", "e. coli o157"],
        ["IPD"] = ["streptococcus pneumoniae"],
        ["MUMPS"] = ["mumps"],
        ["RUBELLA"] = ["rubella"],
        ["COVID"] = ["sars-cov-2", "covid-19"],
        ["SCARLET"] = ["streptococcus pyogenes"],
    };

    /// <summary>Words that mean the organism was NOT found ("No Salmonella isolated").</summary>
    private static readonly string[] Negative = ["not detected", "not isolated", "no growth", "negative", "not found", "no salmonella", "no campylobacter", "none detected"];

    /// <summary>Which active conditions a result points to (pure). Negative results point to none.</summary>
    public static IReadOnlyList<PhCondition> Match(IReadOnlyList<PhCondition> conditions, string test, string result)
    {
        var r = (result ?? "").ToLowerInvariant();
        if (r.Length == 0 || Negative.Any(n => r.Contains(n, StringComparison.Ordinal))) return [];
        var text = $"{test} {result}".ToLowerInvariant();
        var found = conditions.Where(c => c.IsActive && (text.Contains(c.Name.ToLowerInvariant(), StringComparison.Ordinal)
            || (LabWords.TryGetValue(c.Code, out var words) && words.Any(w => text.Contains(w, StringComparison.Ordinal))))).ToList();
        // "Salmonella Typhi" is typhoid, not salmonellosis.
        if (found.Any(c => c.Code == "TYPHOID")) found.RemoveAll(c => c.Code == "SALM");
        return found;
    }

    /// <summary>Drafts a notification for each new notifiable find. Returns how many were drafted.</summary>
    public async Task<int> FromLabsAsync(IReadOnlyList<LabFinding> findings, string user, CancellationToken ct = default)
    {
        var conditions = await db.Conditions.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
        var added = 0;
        foreach (var f in findings)
        {
            foreach (var c in Match(conditions, f.Test, f.Result))
            {
                var key = $"{f.Reference}|{c.Code}";
                if (key.Length > 120) key = key[..120];
                if (await db.Notifications.AnyAsync(n => n.SourceRef == key, ct)) continue;
                var (n, errors) = await ph.NotifyAsync(new NotificationInput(f.PatientId, c.Id, "Confirmed", null,
                    Cut($"From lab result {f.Reference}: {f.Test} – {f.Result}", 1000)), user, ct);
                if (n is null || errors.Count > 0) continue;
                var tracked = await db.Notifications.SingleAsync(x => x.Id == n.Id, ct);
                tracked.Source = "Lab"; tracked.SourceRef = key;
                if (f.At < tracked.DiagnosedAt) tracked.DiagnosedAt = f.At;
                tracked.DueBy = tracked.DiagnosedAt + PublicHealthService.Allowed(c.Urgency);
                await db.SaveChangesAsync(ct);
                added++;
            }
        }
        var s = await ph.SettingsAsync(ct);
        s.LabsScannedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        if (added > 0) await audit.WriteAsync(user, "Create", "PhNotification", "labs", reason: $"{added} drafted from lab results", ct: ct);
        return added;
    }

    /// <summary>Builds the electronic messages for every draft notification and marks them sent ("Electronic"). Count 0 = nothing to send.</summary>
    public async Task<(string Text, string Extension, int Count)> SendAsync(string? format, string facility, string user, CancellationToken ct = default)
    {
        var settings = await ph.SettingsAsync(ct);
        var fmt = Formats.FirstOrDefault(x => string.Equals(x, format ?? settings.ElectronicFormat, StringComparison.OrdinalIgnoreCase)) ?? "HL7v2";
        var drafts = await db.Notifications.Where(n => n.Status == NotificationStatus.Draft).OrderBy(n => n.Number).ToListAsync(ct);
        var ids = drafts.Select(d => d.PatientId).Distinct().ToList();
        var pats = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id) && !p.IsTestPatient).ToDictionaryAsync(p => p.Id, ct);
        var cond = await db.Conditions.AsNoTracking().ToDictionaryAsync(c => c.Id, ct);
        var now = clock.GetUtcNow();
        var sb = new StringBuilder();
        var bundle = new JsonArray();
        var count = 0;
        foreach (var n in drafts)
        {
            if (!pats.TryGetValue(n.PatientId, out var p)) continue;
            var c = cond[n.ConditionId];
            if (fmt == "FHIR") foreach (var e in Fhir(n, c, p)) bundle.Add(e);
            else sb.Append(Hl7(n, c, p, facility, now));
            n.Status = NotificationStatus.Sent; n.SentAt = now; n.SentBy = user; n.SentHow = "Electronic";
            count++;
        }
        await db.SaveChangesAsync(ct);
        if (count == 0) return ("", "", 0);
        await audit.WriteAsync(user, "PhNotified", "PhNotification", "electronic", reason: $"{count} notification(s) sent electronically ({fmt})", ct: ct);
        if (fmt == "FHIR")
        {
            var doc = new JsonObject
            {
                ["resourceType"] = "Bundle",
                ["type"] = "collection",
                ["timestamp"] = now.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
                ["entry"] = bundle,
            };
            return (doc.ToJsonString(Indented), "json", count);
        }
        return (sb.ToString(), "hl7", count);
    }

    private static readonly JsonSerializerOptions Indented = new(JsonSerializerOptions.Web) { WriteIndented = true };

    private static string Cut(string s, int max) => s.Length > max ? s[..max] : s;
    private static string H(string? s) => (s ?? "").Replace("\\", "\\E\\", StringComparison.Ordinal).Replace("|", "\\F\\", StringComparison.Ordinal)
        .Replace("^", "\\S\\", StringComparison.Ordinal).Replace("&", "\\T\\", StringComparison.Ordinal).Replace("~", "\\R\\", StringComparison.Ordinal).Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
    private static string SexCode(BirthSex s) => s switch { BirthSex.Male => "M", BirthSex.Female => "F", _ => "U" };

    /// <summary>One HL7 v2.5.1 ORU^R01 message per notification (segments end with CR; messages are separated by a blank line).</summary>
    public static string Hl7(PhNotification n, PhCondition c, Patient p, string facility, DateTimeOffset now)
    {
        var ts = NzTime.ToNz(now).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var dx = NzTime.ToNz(n.DiagnosedAt).ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture);
        var address = $"{H(p.AddressLine1)}^{H(p.AddressLine2)}^{H(p.Suburb)}";
        var segs = new[]
        {
            $"MSH|^~\\&|BrightPAS|{H(facility)}|PUBLICHEALTH|AUTHORITY|{ts}||ORU^R01^ORU_R01|{H(n.Number)}|P|2.5.1",
            $"PID|1||{H(p.Nhi ?? p.Mrn)}^^^{(p.Nhi is null ? "MRN" : "NHI")}||{H(p.FamilyName)}^{H(p.GivenNames)}||{p.DateOfBirth:yyyyMMdd}|{SexCode(p.Sex)}|||{address}||{H(p.MobilePhone ?? p.HomePhone)}",
            $"OBR|1|{H(n.Number)}||{H(c.Code)}^{H(c.Name)}^L|||{dx}",
            $"OBX|1|CWE|{H(c.Code)}^{H(c.Name)}^L||{H(n.Certainty)}||||||F|||{dx}",
            $"NTE|1||{H(n.Notes)}",
        };
        return string.Join('\r', segs) + "\r\n";
    }

    /// <summary>A FHIR R4 Patient and Condition for one notification.</summary>
    public static IEnumerable<JsonObject> Fhir(PhNotification n, PhCondition c, Patient p)
    {
        var pid = $"patient-{n.Number}";
        var ident = new JsonArray(new JsonObject { ["system"] = p.Nhi is null ? "urn:brightpas:mrn" : "https://standards.digital.health.nz/ns/nhi-id", ["value"] = p.Nhi ?? p.Mrn });
        yield return new JsonObject
        {
            ["fullUrl"] = $"urn:uuid:{n.PatientId}",
            ["resource"] = new JsonObject
            {
                ["resourceType"] = "Patient",
                ["id"] = pid,
                ["identifier"] = ident,
                ["name"] = new JsonArray(new JsonObject { ["family"] = p.FamilyName, ["given"] = new JsonArray(p.GivenNames) }),
                ["gender"] = p.Sex switch { BirthSex.Male => "male", BirthSex.Female => "female", _ => "unknown" },
                ["birthDate"] = p.DateOfBirth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            },
        };
        yield return new JsonObject
        {
            ["fullUrl"] = $"urn:uuid:{n.Id}",
            ["resource"] = new JsonObject
            {
                ["resourceType"] = "Condition",
                ["id"] = n.Number,
                ["clinicalStatus"] = new JsonObject { ["coding"] = new JsonArray(new JsonObject { ["system"] = "http://terminology.hl7.org/CodeSystem/condition-clinical", ["code"] = "active" }) },
                ["verificationStatus"] = new JsonObject
                {
                    ["coding"] = new JsonArray(new JsonObject
                    {
                        ["system"] = "http://terminology.hl7.org/CodeSystem/condition-ver-status",
                        ["code"] = n.Certainty == "Confirmed" ? "confirmed" : n.Certainty == "Probable" ? "provisional" : "unconfirmed",
                    }),
                },
                ["code"] = new JsonObject { ["coding"] = new JsonArray(new JsonObject { ["system"] = "urn:brightpas:notifiable", ["code"] = c.Code, ["display"] = c.Name }), ["text"] = c.Name },
                ["subject"] = new JsonObject { ["reference"] = $"urn:uuid:{n.PatientId}" },
                ["onsetDateTime"] = n.OnsetDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["recordedDate"] = n.DiagnosedAt.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
                ["note"] = n.Notes is null ? null : new JsonArray(new JsonObject { ["text"] = n.Notes }),
            },
        };
    }
}
