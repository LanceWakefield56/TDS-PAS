using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BrightPAS.Core;
using BrightPAS.Core.Audit;
using BrightPAS.Modules.Patients;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Modules.Smart;

/// <summary>Small helpers for this project: trimmed text, reference numbers and CSV lines.</summary>
internal static class Sm
{
    public static string? Trim(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim()[..Math.Min(s.Trim().Length, max)];
    public static string Num(string prefix, int n) => prefix + n.ToString("D6", CultureInfo.InvariantCulture);
    public static string Dec(decimal d) => d.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Splits one CSV line (quotes allowed).</summary>
    public static List<string> Csv(string line)
    {
        var cells = new List<string>(); var sb = new StringBuilder(); var q = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (q) { if (ch == '"') { if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = false; } else sb.Append(ch); }
            else if (ch == '"') q = true;
            else if (ch == ',') { cells.Add(sb.ToString().Trim()); sb.Clear(); }
            else sb.Append(ch);
        }
        cells.Add(sb.ToString().Trim());
        return cells;
    }

    public static IEnumerable<(int Line, List<string> Cells)> Rows(string csv, string firstHeaderCell)
    {
        var n = 0;
        foreach (var raw in csv.Replace("\r", "").Split('\n'))
        {
            n++;
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var cells = Csv(raw);
            if (n == 1 && cells[0].Equals(firstHeaderCell, StringComparison.OrdinalIgnoreCase)) continue;
            yield return (n, cells);
        }
    }

    public static decimal? Decimal(string? s) => decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;
    public static int? Int(string? s) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var d) ? d : null;
}

// ================================================================== AI assistant
/// <summary>One numbered item from the patient's record that an answer can point to.</summary>
public sealed record RecordFact(int N, string Kind, DateOnly? Date, string Text);
/// <summary>Returned by RecordDigest.CatalogueAsync, and passed to IAssistEngine.AskAsync.</summary>
public sealed record CatalogueItem(string Code, string Name);
/// <summary>Input to AiAssistantService.AskAsync.</summary>
public sealed record AssistAsk(Guid PatientId, AssistKind Kind, string? Question);
/// <summary>Returned by AiAssistantService.ConfigAsync, and passed to IAssistEngine.AskAsync.</summary>
public sealed record EngineConfig(AssistMode Mode, string? Url, string? Model, string? Key);
/// <summary>Returned by IAssistEngine.AskAsync and NoAssistEngine.AskAsync.</summary>
public sealed record EngineAnswer(string Answer, string Engine, bool DeIdentified);
/// <summary>Returned by AiAssistantService.SettingsAsync.</summary>
public sealed record AssistSettingsView(AssistMode Mode, string? Url, string? Model, bool HasKey, string? PrivacyReference, bool Summary, bool Questions, bool Notes, bool Orders);
/// <summary>Request body for PUT /api/aiassist/settings.</summary>
public sealed record AssistSettingsEdit(AssistMode Mode, string? Url, string? Model, string? Key, string? PrivacyReference, bool Summary, bool Questions, bool Notes, bool Orders);
/// <summary>Request body for POST /api/aiassist/requests/{id:guid}/decide.</summary>
public sealed record AssistDecision(bool Accept, string? FinalText, string? Feedback);

/// <summary>Sends the record and the ask to an on-site or cloud language model. The web host supplies the real one (it de-identifies for the cloud).</summary>
public interface IAssistEngine
{
    Task<EngineAnswer> AskAsync(EngineConfig config, Guid patientId, AssistKind kind, string? question, IReadOnlyList<RecordFact> facts, IReadOnlyList<CatalogueItem> catalogue, CancellationToken ct = default);
}

/// <summary>Used when no AI engine is set up: the assistant answers from built-in rules only.</summary>
public sealed class NoAssistEngine : IAssistEngine
{
    public Task<EngineAnswer> AskAsync(EngineConfig config, Guid patientId, AssistKind kind, string? question, IReadOnlyList<RecordFact> facts, IReadOnlyList<CatalogueItem> catalogue, CancellationToken ct = default) =>
        throw new InvalidOperationException("No AI engine is set up on this server.");
}

/// <summary>
/// AI assistant (0.83.0, ADR 0100). Every answer is a draft that points to the record items it rests on ([n]); a clinician accepts,
/// edits or rejects it, and every request is kept. The built-in engine uses no AI at all: it sorts and quotes the record. On-site and cloud
/// engines get the same numbered record; the cloud only ever sees de-identified text (done by the web host before sending).
/// </summary>
public sealed partial class AiAssistantService(AiaDbContext db, PatientsDbContext patients, IAssistEngine engine, IDocumentCipher cipher, AuditWriter audit, TimeProvider clock)
{
    private static readonly HashSet<string> Stop = new(StringComparer.OrdinalIgnoreCase)
    { "the", "and", "for", "what", "when", "was", "were", "has", "have", "had", "does", "did", "her", "his", "their", "this", "that", "with", "from", "any", "are", "is", "last", "latest", "patient", "they", "she", "about", "there", "been", "which", "who", "how", "many", "much" };

    private static readonly (string Word, string Kind)[] KindWords =
    [
        ("allerg", "Allergy"), ("alert", "Alert"), ("infection", "Alert"), ("medic", "Medicine"), ("meds", "Medicine"), ("drug", "Medicine"), ("tablet", "Medicine"),
        ("result", "Result"), ("blood", "Result"), ("lab", "Result"), ("test", "Result"), ("operation", "Procedure"), ("surgery", "Procedure"), ("procedure", "Procedure"),
        ("admi", "Procedure"), ("note", "Note"), ("obs", "Observation"), ("pressure", "Observation"), ("pulse", "Observation"), ("temperature", "Observation"),
    ];

    [GeneratedRegex(@"\[(\d{1,4})\]")]
    private static partial Regex Cite();

    // ---------------------------------------------------------------- settings
    private async Task<string?> GetAsync(string key, CancellationToken ct) => (await db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, ct))?.Value;

    public async Task<AssistSettingsView> SettingsAsync(CancellationToken ct = default)
    {
        var all = await db.Settings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value, ct);
        string? V(string k) => all.TryGetValue(k, out var v) ? v : null;
        bool On(string k) => V(k) != "false";
        var mode = Enum.TryParse<AssistMode>(V("mode"), out var m) ? m : AssistMode.BuiltIn;
        return new(mode, V("url"), V("model"), V("key") is { Length: > 0 }, V("privacy"), On("kind.summary"), On("kind.questions"), On("kind.notes"), On("kind.orders"));
    }

    /// <summary>Saves where the AI runs. A cloud model needs a privacy reference and an https address.</summary>
    public async Task<IReadOnlyList<string>> SaveSettingsAsync(AssistSettingsEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (e.Mode != AssistMode.BuiltIn)
        {
            if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps && !(u.Scheme == Uri.UriSchemeHttp && u.IsLoopback))
                errors.Add("Give the engine's address (https).");
            if (string.IsNullOrWhiteSpace(e.Model)) errors.Add("Give the model name.");
        }
        if (e.Mode == AssistMode.Cloud)
        {
            if (string.IsNullOrWhiteSpace(e.PrivacyReference)) errors.Add("A cloud engine needs the privacy assessment reference (who approved it and when).");
            if (string.IsNullOrWhiteSpace(e.Key) && await GetAsync("key", ct) is not { Length: > 0 }) errors.Add("A cloud engine needs its API key.");
        }
        if (errors.Count > 0) return errors;
        var now = clock.GetUtcNow();
        async Task Put(string k, string? v)
        {
            var row = await db.Settings.FirstOrDefaultAsync(s => s.Key == k, ct);
            if (row is null) db.Settings.Add(row = new AiaSetting { Key = k, Value = "" });
            row.Value = v ?? ""; row.UpdatedAt = now; row.UpdatedBy = user;
        }
        await Put("mode", e.Mode.ToString());
        await Put("url", Sm.Trim(e.Url, 500)); await Put("model", Sm.Trim(e.Model, 100)); await Put("privacy", Sm.Trim(e.PrivacyReference, 300));
        if (!string.IsNullOrWhiteSpace(e.Key)) await Put("key", Convert.ToBase64String(cipher.Protect(Encoding.UTF8.GetBytes(e.Key.Trim()))));
        await Put("kind.summary", e.Summary ? "true" : "false"); await Put("kind.questions", e.Questions ? "true" : "false");
        await Put("kind.notes", e.Notes ? "true" : "false"); await Put("kind.orders", e.Orders ? "true" : "false");
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Update", "AiAssistSettings", "aia", reason: $"{e.Mode} {e.Model}", ct: ct);
        return [];
    }

    private async Task<EngineConfig> ConfigAsync(CancellationToken ct)
    {
        var s = await SettingsAsync(ct);
        string? key = null;
        if (await GetAsync("key", ct) is { Length: > 0 } enc)
            try { key = Encoding.UTF8.GetString(cipher.Unprotect(Convert.FromBase64String(enc))); } catch (FormatException) { key = null; }
        return new(s.Mode, s.Url, s.Model, key);
    }

    // ---------------------------------------------------------------- built-in engine (no AI)
    public static string BuiltInSummary(IReadOnlyList<RecordFact> facts)
    {
        if (facts.Count == 0) return "There is nothing in the record to summarise yet.";
        var sb = new StringBuilder();
        void Section(string title, IEnumerable<RecordFact> items, int max)
        {
            var list = items.Take(max).ToList();
            if (list.Count == 0) return;
            sb.Append(title).Append('\n');
            foreach (var f in list) sb.Append("- ").Append(f.Date is { } d ? d.ToString("d MMM yyyy", CultureInfo.InvariantCulture) + ": " : "").Append(f.Text).Append(" [").Append(f.N).Append("]\n");
            sb.Append('\n');
        }
        Section("Allergies and alerts", facts.Where(f => f.Kind is "Allergy" or "Alert"), 10);
        Section("Current medicines", facts.Where(f => f.Kind == "Medicine"), 15);
        Section("Results needing attention", facts.Where(f => f.Kind == "Result" && f.Text.Contains("(abnormal)", StringComparison.Ordinal)).OrderByDescending(f => f.Date), 8);
        Section("Operations and stays", facts.Where(f => f.Kind == "Procedure").OrderByDescending(f => f.Date), 8);
        Section("Latest observations", facts.Where(f => f.Kind == "Observation").OrderByDescending(f => f.Date), 5);
        Section("Recent notes", facts.Where(f => f.Kind == "Note").OrderByDescending(f => f.Date), 5);
        return sb.ToString().TrimEnd();
    }

    public static string BuiltInAnswer(string question, IReadOnlyList<RecordFact> facts)
    {
        var words = Regex.Split(question.ToLowerInvariant(), @"[^\p{L}\p{N}]+").Where(w => w.Length >= 3 && !Stop.Contains(w)).Distinct().ToList();
        var kinds = KindWords.Where(k => words.Any(w => w.StartsWith(k.Word, StringComparison.Ordinal) || k.Word.StartsWith(w, StringComparison.Ordinal) && w.Length >= 4)).Select(k => k.Kind).ToHashSet();
        if (kinds.Contains("Allergy")) kinds.Add("Alert");
        var scored = facts.Select(f =>
        {
            var text = f.Text.ToLowerInvariant();
            var score = words.Count(w => text.Contains(w, StringComparison.Ordinal)) * 2 + (kinds.Contains(f.Kind) ? 3 : 0);
            return (f, score);
        }).Where(x => x.score > 0).OrderByDescending(x => x.score).ThenByDescending(x => x.f.Date).Take(8).Select(x => x.f).ToList();
        if (scored.Count == 0) return "I couldn't find anything in the record about that. Check the full record before deciding.";
        var sb = new StringBuilder("From the record:\n");
        foreach (var f in scored) sb.Append("- ").Append(f.Date is { } d ? d.ToString("d MMM yyyy", CultureInfo.InvariantCulture) + ": " : "").Append(f.Text).Append(" [").Append(f.N).Append("]\n");
        return sb.ToString().TrimEnd();
    }

    public static string BuiltInNote(string? ask, IReadOnlyList<RecordFact> facts)
    {
        var sb = new StringBuilder();
        sb.Append("Reason: ").Append(string.IsNullOrWhiteSpace(ask) ? "[clinician to complete]" : ask.Trim()).Append("\n\n");
        var proc = facts.Where(f => f.Kind == "Procedure").OrderByDescending(f => f.Date).Take(3).ToList();
        sb.Append("Background:\n");
        if (proc.Count == 0) sb.Append("- [clinician to complete]\n");
        foreach (var f in proc) sb.Append("- ").Append(f.Text).Append(" [").Append(f.N).Append("]\n");
        sb.Append("\nAllergies and alerts:\n");
        var al = facts.Where(f => f.Kind is "Allergy" or "Alert").ToList();
        if (al.Count == 0) sb.Append("- None recorded\n");
        foreach (var f in al) sb.Append("- ").Append(f.Text).Append(" [").Append(f.N).Append("]\n");
        sb.Append("\nMedicines:\n");
        var meds = facts.Where(f => f.Kind == "Medicine").Take(15).ToList();
        if (meds.Count == 0) sb.Append("- None recorded\n");
        foreach (var f in meds) sb.Append("- ").Append(f.Text).Append(" [").Append(f.N).Append("]\n");
        var abn = facts.Where(f => f.Kind == "Result" && f.Text.Contains("(abnormal)", StringComparison.Ordinal)).OrderByDescending(f => f.Date).Take(5).ToList();
        if (abn.Count > 0)
        {
            sb.Append("\nResults to note:\n");
            foreach (var f in abn) sb.Append("- ").Append(f.Text).Append(" [").Append(f.N).Append("]\n");
        }
        sb.Append("\nExamination: [clinician to complete]\n\nPlan: [clinician to complete]");
        return sb.ToString();
    }

    public static string BuiltInOrders(string? ask, IReadOnlyList<CatalogueItem> catalogue)
    {
        if (string.IsNullOrWhiteSpace(ask)) return "Type the orders you want, for example \"FBC, CRP, chest x-ray\".";
        var sb = new StringBuilder();
        foreach (var part in ask.Split([',', ';', '\n', '+'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var hit = catalogue.FirstOrDefault(c => c.Code.Equals(part, StringComparison.OrdinalIgnoreCase) || c.Name.Equals(part, StringComparison.OrdinalIgnoreCase))
                ?? catalogue.FirstOrDefault(c => c.Name.Contains(part, StringComparison.OrdinalIgnoreCase))
                ?? catalogue.FirstOrDefault(c => part.Contains(c.Name, StringComparison.OrdinalIgnoreCase) && c.Name.Length >= 3);
            sb.Append(hit is null ? $"- Not found in the order list: {part}\n" : $"- {hit.Name} ({hit.Code})\n");
        }
        return "Suggested orders (place them on the Orders screen):\n" + sb.ToString().TrimEnd();
    }

    /// <summary>Keeps only citations that point at real record items; counts answer lines with nothing to back them.</summary>
    public static (string Answer, List<RecordFact> Sources, int Unsupported) Check(string answer, IReadOnlyList<RecordFact> facts, AssistKind kind)
    {
        var byN = facts.ToDictionary(f => f.N);
        var used = new SortedSet<int>();
        var cleaned = Cite().Replace(answer, m => int.TryParse(m.Groups[1].Value, CultureInfo.InvariantCulture, out var n) && byN.ContainsKey(n) ? (used.Add(n) ? m.Value : m.Value) : "");
        var unsupported = kind is AssistKind.DraftOrders ? 0 : cleaned.Replace("\r", "").Split('\n')
            .Select(l => l.Trim()).Count(l => l.StartsWith("- ", StringComparison.Ordinal) && !Cite().IsMatch(l) && !l.Contains("[clinician to complete]", StringComparison.Ordinal) && !l.StartsWith("- None", StringComparison.Ordinal) && !l.StartsWith("- Not found", StringComparison.Ordinal));
        return (cleaned.Trim(), used.Select(n => byN[n]).ToList(), unsupported);
    }

    /// <summary>Answers one request about a patient from facts already collected, and checks which statements the facts support. Kinds of help can be switched off.</summary>
    public async Task<(AssistRequest? Request, IReadOnlyList<string> Errors)> AskAsync(AssistAsk a, IReadOnlyList<RecordFact> facts, IReadOnlyList<CatalogueItem> catalogue, string user, CancellationToken ct = default)
    {
        var s = await SettingsAsync(ct);
        var allowed = a.Kind switch { AssistKind.Summary => s.Summary, AssistKind.Question => s.Questions, AssistKind.DraftNote => s.Notes, _ => s.Orders };
        if (!allowed) return (null, ["This kind of help is switched off in the AI assistant settings."]);
        if (a.Kind is AssistKind.Question or AssistKind.DraftOrders && string.IsNullOrWhiteSpace(a.Question)) return (null, [a.Kind == AssistKind.Question ? "Type your question." : "Type the orders you want."]);
        if (!await patients.Patients.AnyAsync(p => p.Id == a.PatientId, ct)) return (null, ["Choose a patient."]);
        string text; string engineName; var deid = false;
        if (s.Mode == AssistMode.BuiltIn)
        {
            text = a.Kind switch
            {
                AssistKind.Summary => BuiltInSummary(facts),
                AssistKind.Question => BuiltInAnswer(a.Question!, facts),
                AssistKind.DraftNote => BuiltInNote(a.Question, facts),
                _ => BuiltInOrders(a.Question, catalogue),
            };
            engineName = "Built-in (no AI)";
        }
        else
        {
            try
            {
                var r = await engine.AskAsync(await ConfigAsync(ct), a.PatientId, a.Kind, Sm.Trim(a.Question, 1000), facts, catalogue, ct);
                text = r.Answer; engineName = r.Engine; deid = r.DeIdentified;
            }
            catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                return (null, [$"The AI engine didn't answer: {ex.Message} Try again, or switch to the built-in summary."]);
            }
        }
        var (answer, sources, unsupported) = Check(text, facts, a.Kind);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var req = new AssistRequest
            {
                Number = Sm.Num("AI", c.Next++),
                PatientId = a.PatientId,
                Kind = a.Kind,
                Question = Sm.Trim(a.Question, 1000),
                Answer = answer,
                Sources = sources.Count == 0 ? null : string.Join('\n', sources.Select(f => $"{f.N}|{f.Kind}|{(f.Date is { } d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "")}|{f.Text.Replace('\n', ' ')}")),
                Unsupported = unsupported,
                Engine = engineName,
                Mode = s.Mode,
                DeIdentified = deid,
                At = clock.GetUtcNow(),
                By = user,
            };
            db.Requests.Add(req);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(user, "AiAssist", "AssistRequest", req.Id.ToString(), req.PatientId.ToString(), reason: $"{req.Number} {req.Kind} via {engineName}", ct: ct);
            return ((AssistRequest?)req, (IReadOnlyList<string>)[]);
        });
    }

    public async Task<IReadOnlyList<string>> DecideAsync(Guid id, AssistDecision d, string user, CancellationToken ct = default)
    {
        var r = await db.Requests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) return ["Not found."];
        if (!string.Equals(r.By, user, StringComparison.OrdinalIgnoreCase)) return ["Only the person who asked can accept or reject this draft."];
        if (r.Status != AssistStatus.Draft) return ["This draft has already been decided."];
        if (!d.Accept && string.IsNullOrWhiteSpace(d.Feedback)) return ["Say why the draft is wrong – it helps check the assistant."];
        r.Status = d.Accept ? AssistStatus.Accepted : AssistStatus.Rejected;
        r.FinalText = d.Accept ? Sm.Trim(d.FinalText, 20000) ?? r.Answer : null;
        r.Feedback = Sm.Trim(d.Feedback, 1000);
        r.DecidedAt = clock.GetUtcNow(); r.DecidedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, d.Accept ? "Accept" : "Reject", "AssistRequest", r.Id.ToString(), r.PatientId.ToString(), reason: r.Number, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<AssistRequest>> ForPatientAsync(Guid patientId, CancellationToken ct = default) =>
        await db.Requests.AsNoTracking().Where(r => r.PatientId == patientId).OrderByDescending(r => r.At).Take(50).ToListAsync(ct);

    /// <summary>Returned by AiAssistantService.UsageAsync.</summary>
    public sealed record Usage(string Kind, int Asked, int Accepted, int Rejected, int Unsupported);

    public async Task<IReadOnlyList<Usage>> UsageAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from); var end = NzTime.StartOfDay(to.AddDays(1));
        var rows = await db.Requests.AsNoTracking().Where(r => r.At >= start && r.At < end).Select(r => new { r.Kind, r.Status, r.Unsupported }).ToListAsync(ct);
        return rows.GroupBy(r => r.Kind).OrderBy(g => g.Key)
            .Select(g => new Usage(g.Key.ToString(), g.Count(), g.Count(x => x.Status == AssistStatus.Accepted), g.Count(x => x.Status == AssistStatus.Rejected), g.Count(x => x.Unsupported > 0))).ToList();
    }
}

// ================================================================== smart pumps
/// <summary>Request body for POST /api/pumps/library.</summary>
public sealed record DrugEdit(Guid? Id, string Drug, string CareArea, decimal Concentration, string ConcentrationText, DoseUnit Unit, decimal? SoftMin, decimal? SoftMax, decimal? HardMin, decimal? HardMax, bool IsActive);
/// <summary>Request body for POST /api/pumps/devices.</summary>
public sealed record PumpEdit(Guid? Id, string Serial, string Model, string Ward, string? Bed, bool IsActive);
/// <summary>Request body for POST /api/pumps/orders.</summary>
public sealed record PumpOrderEdit(Guid PatientId, Guid DrugId, decimal Dose, decimal? WeightKg, decimal VolumeMl, string Ward, string? OverrideReason, string? CheckedBy);
/// <summary>Returned by PumpService.Check.</summary>
public sealed record PumpCheck(decimal? Rate, string? Warning, IReadOnlyList<string> Errors);
/// <summary>Request body for POST /api/alarms/raise.</summary>
public sealed record AlarmIn(AlarmSource Source, string Type, string Ward, string? Bed, Guid? PatientId, string? Device, string? Message, AlarmPriority? Priority);

/// <summary>Where pump alarms go: the alarm routing module when it is licensed, otherwise nowhere.</summary>
public interface IAlarmSink { Task RaiseAsync(AlarmIn alarm, CancellationToken ct = default); }
/// <summary>Used when no other module listens for alarms: does nothing.</summary>
public sealed class NoAlarmSink : IAlarmSink { public Task RaiseAsync(AlarmIn alarm, CancellationToken ct = default) => Task.CompletedTask; }

/// <summary>
/// Smart infusion pumps (0.83.0, ADR 0100). Orders are worked out to a rate from the drug library entry (concentration and dose unit) and
/// checked against its limits: past a hard limit the order is refused; past a soft limit it needs a reason and a second person's check.
/// "Send" makes the HL7 programming message (IHE PCD-03 style) for the pump gateway, or a file; pump events come back as HL7 lines or a file
/// and are checked against the order (a different rate raises an alarm).
/// </summary>
public sealed class PumpService(PumpDbContext db, PatientsDbContext patients, IAlarmSink alarms, AuditWriter audit, TimeProvider clock)
{
    public static string UnitText(DoseUnit u) => u switch
    {
        DoseUnit.MlPerHour => "mL/h",
        DoseUnit.McgPerKgPerMin => "mcg/kg/min",
        DoseUnit.MgPerHour => "mg/h",
        DoseUnit.UnitsPerHour => "units/h",
        DoseUnit.McgPerMin => "mcg/min",
        _ => "mg/kg/h",
    };

    public static bool NeedsWeight(DoseUnit u) => u is DoseUnit.McgPerKgPerMin or DoseUnit.MgPerKgPerHour;

    /// <summary>The pump rate in mL/h for a dose. Concentration is per mL in the dose unit's amount (mcg, mg or units).</summary>
    public static decimal? Rate(DoseUnit unit, decimal concentration, decimal dose, decimal? weightKg)
    {
        if (unit == DoseUnit.MlPerHour) return dose;
        if (concentration <= 0) return null;
        if (NeedsWeight(unit) && weightKg is not > 0) return null;
        var r = unit switch
        {
            DoseUnit.McgPerKgPerMin => dose * weightKg!.Value * 60m / concentration,
            DoseUnit.MgPerHour or DoseUnit.UnitsPerHour => dose / concentration,
            DoseUnit.McgPerMin => dose * 60m / concentration,
            _ => dose * weightKg!.Value / concentration,
        };
        return Math.Round(r, 2);
    }

    public static PumpCheck Check(DrugEntry d, decimal dose, decimal? weightKg)
    {
        var errors = new List<string>();
        if (dose <= 0) errors.Add("Give a dose above zero.");
        if (NeedsWeight(d.Unit) && weightKg is not > 0) errors.Add("This drug is dosed by weight: give the weight in kg.");
        if (weightKg is > 350) errors.Add("Check the weight – it is over 350 kg.");
        if (d.HardMax is { } hmax && dose > hmax) errors.Add($"Above the hard limit of {Sm.Dec(hmax)} {UnitText(d.Unit)}. The pump will refuse this.");
        if (d.HardMin is { } hmin && dose < hmin) errors.Add($"Below the hard limit of {Sm.Dec(hmin)} {UnitText(d.Unit)}.");
        var rate = errors.Count == 0 ? Rate(d.Unit, d.Concentration, dose, weightKg) : null;
        if (rate is > 999) errors.Add("The rate would be over 999 mL/h – check the dose and concentration.");
        string? warn = null;
        if (d.SoftMax is { } smax && dose > smax) warn = $"Above the soft limit of {Sm.Dec(smax)} {UnitText(d.Unit)}.";
        else if (d.SoftMin is { } smin && dose < smin) warn = $"Below the soft limit of {Sm.Dec(smin)} {UnitText(d.Unit)}.";
        return new(rate, warn, errors);
    }

    public async Task<IReadOnlyList<DrugEntry>> LibraryAsync(bool all, CancellationToken ct = default) =>
        await db.Library.AsNoTracking().Where(d => all || d.IsActive).OrderBy(d => d.Drug).ThenBy(d => d.CareArea).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> SaveDrugAsync(DrugEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Drug) || string.IsNullOrWhiteSpace(e.CareArea) || string.IsNullOrWhiteSpace(e.ConcentrationText)) errors.Add("Give the drug, care area and concentration.");
        if (e.Unit != DoseUnit.MlPerHour && e.Concentration <= 0) errors.Add("The concentration must be above zero.");
        if (e.HardMin is { } a && e.SoftMin is { } b && b < a) errors.Add("The soft minimum can't be below the hard minimum.");
        if (e.HardMax is { } c && e.SoftMax is { } d && d > c) errors.Add("The soft maximum can't be above the hard maximum.");
        if (e.SoftMin is { } f && e.SoftMax is { } g && f > g) errors.Add("The soft minimum is above the soft maximum.");
        if (errors.Count > 0) return errors;
        var row = e.Id is { } id ? await db.Library.FirstOrDefaultAsync(x => x.Id == id, ct) : null;
        if (row is null) db.Library.Add(row = new DrugEntry { Drug = "", CareArea = "", ConcentrationText = "" });
        row.Drug = e.Drug.Trim(); row.CareArea = e.CareArea.Trim(); row.Concentration = e.Unit == DoseUnit.MlPerHour ? 1 : e.Concentration; row.ConcentrationText = e.ConcentrationText.Trim();
        row.Unit = e.Unit; row.SoftMin = e.SoftMin; row.SoftMax = e.SoftMax; row.HardMin = e.HardMin; row.HardMax = e.HardMax; row.IsActive = e.IsActive;
        row.UpdatedAt = clock.GetUtcNow(); row.UpdatedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "PumpDrugLibrary", row.Id.ToString(), reason: $"{row.Drug} {row.CareArea} {row.ConcentrationText}", ct: ct);
        return [];
    }

    /// <summary>CSV: drug,care area,concentration,concentration text,unit (mL/h, mcg/kg/min, mg/h, units/h, mcg/min, mg/kg/h),soft min,soft max,hard min,hard max.</summary>
    public async Task<(int Added, IReadOnlyList<string> Errors)> ImportLibraryAsync(string csv, string user, CancellationToken ct = default)
    {
        var errors = new List<string>(); var added = 0;
        foreach (var (line, c) in Sm.Rows(csv, "drug"))
        {
            if (c.Count < 5) { errors.Add($"Line {line}: needs at least drug, care area, concentration, text and unit."); continue; }
            var unit = Enum.GetValues<DoseUnit>().FirstOrDefault(u => UnitText(u).Equals(c[4], StringComparison.OrdinalIgnoreCase));
            if (unit == 0) { errors.Add($"Line {line}: unknown unit \"{c[4]}\"."); continue; }
            decimal? At(int i) => c.Count > i ? Sm.Decimal(c[i]) : null;
            var e = new DrugEdit(null, c[0], c[1], Sm.Decimal(c[2]) ?? 0, c[3], unit, At(5), At(6), At(7), At(8), true);
            var existing = await db.Library.FirstOrDefaultAsync(x => x.Drug == e.Drug && x.CareArea == e.CareArea && x.ConcentrationText == e.ConcentrationText, ct);
            var problems = await SaveDrugAsync(e with { Id = existing?.Id }, user, ct);
            if (problems.Count > 0) errors.AddRange(problems.Select(p => $"Line {line}: {p}")); else added++;
        }
        return (added, errors);
    }

    public async Task<IReadOnlyList<PumpDevice>> PumpsAsync(CancellationToken ct = default) => await db.Pumps.AsNoTracking().OrderBy(p => p.Ward).ThenBy(p => p.Serial).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> SavePumpAsync(PumpEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.Serial) || string.IsNullOrWhiteSpace(e.Model) || string.IsNullOrWhiteSpace(e.Ward)) return ["Give the serial number, model and ward."];
        var serial = e.Serial.Trim();
        if (await db.Pumps.AnyAsync(p => p.Serial == serial && p.Id != (e.Id ?? Guid.Empty), ct)) return ["A pump with that serial number is already listed."];
        var row = e.Id is { } id ? await db.Pumps.FirstOrDefaultAsync(p => p.Id == id, ct) : null;
        if (row is null) db.Pumps.Add(row = new PumpDevice { Serial = serial, Model = "", Ward = "" });
        row.Serial = serial; row.Model = e.Model.Trim(); row.Ward = e.Ward.Trim(); row.Bed = Sm.Trim(e.Bed, 20); row.IsActive = e.IsActive;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "Pump", row.Id.ToString(), reason: $"{row.Serial} {row.Ward}", ct: ct);
        return [];
    }

    /// <summary>Orders an infusion and checks the rate against the drug library. A hard limit stops it; past a soft limit it needs a reason and a second person's check.</summary>
    public async Task<(PumpOrder? Order, IReadOnlyList<string> Errors)> OrderAsync(PumpOrderEdit e, string user, CancellationToken ct = default)
    {
        var d = await db.Library.AsNoTracking().FirstOrDefaultAsync(x => x.Id == e.DrugId && x.IsActive, ct);
        if (d is null) return (null, ["Choose a drug from the library."]);
        if (!await patients.Patients.AnyAsync(p => p.Id == e.PatientId, ct)) return (null, ["Choose a patient."]);
        var check = Check(d, e.Dose, e.WeightKg);
        var errors = check.Errors.ToList();
        if (e.VolumeMl <= 0 || e.VolumeMl > 5000) errors.Add("Give the volume to be infused (mL).");
        if (string.IsNullOrWhiteSpace(e.Ward)) errors.Add("Give the ward.");
        if (check.Warning is not null)
        {
            if (string.IsNullOrWhiteSpace(e.OverrideReason)) errors.Add(check.Warning + " Give a reason to go past the soft limit.");
            if (string.IsNullOrWhiteSpace(e.CheckedBy)) errors.Add("A second person must check a dose past the soft limit.");
            else if (string.Equals(e.CheckedBy.Trim(), user, StringComparison.OrdinalIgnoreCase)) errors.Add("The second check must be done by someone else.");
        }
        if (errors.Count > 0) return (null, errors);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var o = new PumpOrder
            {
                Number = Sm.Num("PO", c.Next++),
                PatientId = e.PatientId,
                DrugId = d.Id,
                Drug = d.Drug,
                ConcentrationText = d.ConcentrationText,
                Dose = e.Dose,
                Unit = d.Unit,
                WeightKg = NeedsWeight(d.Unit) ? e.WeightKg : null,
                RateMlPerHour = check.Rate!.Value,
                VolumeMl = e.VolumeMl,
                Ward = e.Ward.Trim(),
                LimitWarning = check.Warning,
                OverrideReason = check.Warning is null ? null : Sm.Trim(e.OverrideReason, 500),
                CheckedBy = check.Warning is null ? Sm.Trim(e.CheckedBy, 100) : e.CheckedBy!.Trim(),
                OrderedAt = clock.GetUtcNow(),
                OrderedBy = user,
            };
            db.Orders.Add(o);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(user, "Order", "PumpOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number} {o.Drug} {Sm.Dec(o.Dose)} {UnitText(o.Unit)} = {Sm.Dec(o.RateMlPerHour)} mL/h{(o.LimitWarning is null ? "" : " (soft limit override)")}", ct: ct);
            return ((PumpOrder?)o, (IReadOnlyList<string>)[]);
        });
    }

    /// <summary>HL7 v2 RGV^O15 programming message, in the shape the IHE PCD-03 profile uses.</summary>
    public static string Hl7(PumpOrder o, string mrn, string? nhi, string family, string given, DateTimeOffset now)
    {
        var ts = now.UtcDateTime.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        static string E(string? s) => (s ?? "").Replace("|", " ").Replace("^", " ").Replace("~", " ").Replace("\\", " ").Replace("&", " ");
        var sb = new StringBuilder();
        sb.Append($"MSH|^~\\&|BRIGHTPAS|PAS|PUMPGW|PUMPS|{ts}||RGV^O15^RGV_O15|{o.Number}|P|2.6\r");
        sb.Append($"PID|||{E(mrn)}^^^PAS^MR{(nhi is { Length: > 0 } ? $"~{E(nhi)}^^^NHI^NH" : "")}||{E(family)}^{E(given)}\r");
        sb.Append($"PV1||I|{E(o.Ward)}\r");
        sb.Append($"ORC|RE|{o.Number}||||||||||{E(o.OrderedBy)}\r");
        sb.Append($"RXG|1||{ts}|^{E(o.Drug)}|{Sm.Dec(o.VolumeMl)}||mL^mL||||||||{Sm.Dec(o.RateMlPerHour)}|mL/h^mL/h|||{E(o.ConcentrationText)}\r");
        sb.Append($"OBX|1|NM|DOSE^Dose||{Sm.Dec(o.Dose)}|{UnitText(o.Unit)}\r");
        if (o.WeightKg is { } w) sb.Append($"OBX|2|NM|WEIGHT^Weight||{Sm.Dec(w)}|kg\r");
        sb.Append($"OBX|3|ST|DEVICE^Pump||{E(o.PumpSerial)}\r");
        return sb.ToString();
    }

    public async Task<(string? Message, IReadOnlyList<string> Errors)> SendAsync(Guid orderId, string serial, string user, CancellationToken ct = default)
    {
        var o = await db.Orders.FirstOrDefaultAsync(x => x.Id == orderId, ct);
        if (o is null) return (null, ["Not found."]);
        if (o.Status is not (PumpOrderStatus.Ordered or PumpOrderStatus.Sent)) return (null, ["Only a new order can be sent to a pump."]);
        var pump = await db.Pumps.AsNoTracking().FirstOrDefaultAsync(p => p.Serial == serial.Trim() && p.IsActive, ct);
        if (pump is null) return (null, ["Scan or type the serial number of a listed pump."]);
        if (await db.Orders.AnyAsync(x => x.PumpSerial == pump.Serial && x.Id != o.Id && (x.Status == PumpOrderStatus.Sent || x.Status == PumpOrderStatus.Running || x.Status == PumpOrderStatus.Paused), ct))
            return (null, ["That pump is already running another infusion. Stop it first."]);
        var p = await patients.Patients.AsNoTracking().FirstAsync(x => x.Id == o.PatientId, ct);
        o.PumpSerial = pump.Serial; o.Status = PumpOrderStatus.Sent; o.SentAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Send", "PumpOrder", o.Id.ToString(), o.PatientId.ToString(), reason: $"{o.Number} to {pump.Serial}", ct: ct);
        return (Hl7(o, p.Mrn, p.Nhi, p.FamilyName, p.GivenNames, clock.GetUtcNow()), []);
    }

    public async Task<IReadOnlyList<string>> EndAsync(Guid orderId, PumpOrderStatus status, string user, CancellationToken ct = default)
    {
        if (status is not (PumpOrderStatus.Stopped or PumpOrderStatus.Completed or PumpOrderStatus.Cancelled)) return ["Choose stop, complete or cancel."];
        var o = await db.Orders.FirstOrDefaultAsync(x => x.Id == orderId, ct);
        if (o is null) return ["Not found."];
        if (o.Status is PumpOrderStatus.Stopped or PumpOrderStatus.Completed or PumpOrderStatus.Cancelled) return ["This infusion has already ended."];
        if (status == PumpOrderStatus.Cancelled && o.Status != PumpOrderStatus.Ordered) return ["Only an order not yet sent can be cancelled; stop it instead."];
        o.Status = status; o.EndedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, status.ToString(), "PumpOrder", o.Id.ToString(), o.PatientId.ToString(), reason: o.Number, ct: ct);
        return [];
    }

    /// <summary>
    /// Pump events from the gateway or a file. CSV: serial,time (ISO 8601),event (start, pause, stop, complete, rate, volume, alarm),rate mL/h,volume infused mL,message.
    /// A rate that differs from the order by more than 1% is marked and raises an alarm.
    /// </summary>
    public async Task<(int Read, int Mismatches, IReadOnlyList<string> Errors)> ImportEventsAsync(string csv, string user, CancellationToken ct = default)
    {
        var errors = new List<string>(); var read = 0; var mismatches = 0;
        foreach (var (line, c) in Sm.Rows(csv, "serial"))
        {
            if (c.Count < 3) { errors.Add($"Line {line}: needs serial, time and event."); continue; }
            if (!DateTimeOffset.TryParse(c[1], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at)) { errors.Add($"Line {line}: the time isn't a date and time."); continue; }
            var pump = await db.Pumps.FirstOrDefaultAsync(p => p.Serial == c[0], ct);
            if (pump is null) { errors.Add($"Line {line}: pump {c[0]} isn't listed."); continue; }
            pump.LastSeenAt = at;
            var kind = c[2].ToLowerInvariant();
            decimal? rate = c.Count > 3 ? Sm.Decimal(c[3]) : null; decimal? vol = c.Count > 4 ? Sm.Decimal(c[4]) : null; var msg = c.Count > 5 ? Sm.Trim(c[5], 500) : null;
            var o = await db.Orders.Where(x => x.PumpSerial == pump.Serial && (x.Status == PumpOrderStatus.Sent || x.Status == PumpOrderStatus.Running || x.Status == PumpOrderStatus.Paused))
                .OrderByDescending(x => x.SentAt).FirstOrDefaultAsync(ct);
            var ev = new PumpEvent { PumpSerial = pump.Serial, At = at, Kind = kind, Rate = rate, VolumeInfused = vol, Message = msg, OrderId = o?.Id };
            if (o is not null)
            {
                switch (kind)
                {
                    case "start": o.Status = PumpOrderStatus.Running; break;
                    case "pause": o.Status = PumpOrderStatus.Paused; break;
                    case "stop": o.Status = PumpOrderStatus.Stopped; o.EndedAt = at; break;
                    case "complete": o.Status = PumpOrderStatus.Completed; o.EndedAt = at; break;
                }
                if (vol is { } v) o.VolumeInfused = v;
                if (rate is { } r && kind is "start" or "rate" && o.RateMlPerHour > 0 && Math.Abs(r - o.RateMlPerHour) / o.RateMlPerHour > 0.01m)
                {
                    ev.Mismatch = true; mismatches++;
                    await alarms.RaiseAsync(new(AlarmSource.Pump, "Rate differs from order", o.Ward, pump.Bed, o.PatientId, pump.Serial,
                        $"{o.Number} {o.Drug}: pump {Sm.Dec(r)} mL/h, order {Sm.Dec(o.RateMlPerHour)} mL/h", AlarmPriority.High), ct);
                }
            }
            if (kind == "alarm") await alarms.RaiseAsync(new(AlarmSource.Pump, msg ?? "Pump alarm", o?.Ward ?? pump.Ward, pump.Bed, o?.PatientId, pump.Serial, o is null ? msg : $"{o.Number} {o.Drug}: {msg}", null), ct);
            db.Events.Add(ev);
            read++;
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Import", "PumpEvents", "csv", reason: $"{read} events, {mismatches} rate differences, {errors.Count} problems", ct: ct);
        return (read, mismatches, errors);
    }

    public async Task<IReadOnlyList<PumpOrder>> OrdersAsync(Guid? patientId, bool activeOnly, CancellationToken ct = default) =>
        await db.Orders.AsNoTracking().Where(o => (patientId == null || o.PatientId == patientId) && (!activeOnly || o.Status == PumpOrderStatus.Ordered || o.Status == PumpOrderStatus.Sent || o.Status == PumpOrderStatus.Running || o.Status == PumpOrderStatus.Paused))
            .OrderByDescending(o => o.OrderedAt).Take(200).ToListAsync(ct);

    public async Task<IReadOnlyList<PumpEvent>> EventsAsync(Guid orderId, CancellationToken ct = default) =>
        await db.Events.AsNoTracking().Where(e => e.OrderId == orderId).OrderBy(e => e.At).ToListAsync(ct);
}

// ================================================================== alarm routing
/// <summary>Request body for POST /api/alarms/rules.</summary>
public sealed record AlarmRuleEdit(Guid? Id, string Name, AlarmSource Source, string? TypeContains, string? Ward, AlarmPriority Priority, string First, string? Second, string? Third, int EscalateAfterSeconds, bool IsActive);

/// <summary>
/// Alarm routing (0.83.0, ADR 0100). An alarm from nurse call, a pump, a monitor or a bed is matched to the most specific rule (source,
/// ward, words in the alarm type) and sent to the first person or role; if nobody acknowledges in time it goes to the second, then the third.
/// Alarms with no rule show on the ward board as "No route". Phones get alarms through the staff app's "My alarms" list.
/// </summary>
public sealed class AlarmService(AlmDbContext db, AuditWriter audit, TimeProvider clock)
{
    public static AlarmRule? Match(IEnumerable<AlarmRule> rules, AlarmIn a) => rules
        .Where(r => r.IsActive && r.Source == a.Source
            && (string.IsNullOrWhiteSpace(r.Ward) || r.Ward.Equals(a.Ward, StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrWhiteSpace(r.TypeContains) || a.Type.Contains(r.TypeContains, StringComparison.OrdinalIgnoreCase)))
        .OrderByDescending(r => (string.IsNullOrWhiteSpace(r.Ward) ? 0 : 2) + (string.IsNullOrWhiteSpace(r.TypeContains) ? 0 : 1))
        .ThenBy(r => r.Priority).FirstOrDefault();

    public static string? Target(AlarmRule r, int level) => level switch { 1 => r.First, 2 => r.Second, 3 => r.Third, _ => null } is { Length: > 0 } t ? t : null;

    public async Task<IReadOnlyList<AlarmRule>> RulesAsync(CancellationToken ct = default) => await db.Rules.AsNoTracking().OrderBy(r => r.Source).ThenBy(r => r.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> SaveRuleAsync(AlarmRuleEdit e, string user, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(e.Name)) errors.Add("Give the rule a name.");
        if (string.IsNullOrWhiteSpace(e.First)) errors.Add("Say who gets the alarm first (a role, or user:name).");
        if (e.EscalateAfterSeconds is < 15 or > 3600) errors.Add("Escalate after 15 seconds to 60 minutes.");
        if (string.IsNullOrWhiteSpace(e.Second) && !string.IsNullOrWhiteSpace(e.Third)) errors.Add("Fill in the second person before the third.");
        if (errors.Count > 0) return errors;
        var r = e.Id is { } id ? await db.Rules.FirstOrDefaultAsync(x => x.Id == id, ct) : null;
        if (r is null) db.Rules.Add(r = new AlarmRule { Name = "", First = "" });
        r.Name = e.Name.Trim(); r.Source = e.Source; r.TypeContains = Sm.Trim(e.TypeContains, 100); r.Ward = Sm.Trim(e.Ward, 100); r.Priority = e.Priority;
        r.First = e.First.Trim(); r.Second = Sm.Trim(e.Second, 100); r.Third = Sm.Trim(e.Third, 100); r.EscalateAfterSeconds = e.EscalateAfterSeconds; r.IsActive = e.IsActive;
        r.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "AlarmRule", r.Id.ToString(), reason: $"{r.Name}: {r.Source} {r.Ward} → {r.First}", ct: ct);
        return [];
    }

    /// <summary>Receives an alarm, finds the rule that fits best and tells the first person on it. An alarm that no rule fits is kept with the status NoRoute.</summary>
    public async Task<(Alarm? Alarm, IReadOnlyList<string> Errors)> RaiseAsync(AlarmIn a, string by, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(a.Type) || string.IsNullOrWhiteSpace(a.Ward)) return (null, ["An alarm needs a type and a ward."]);
        var rule = Match(await db.Rules.AsNoTracking().ToListAsync(ct), a);
        var now = clock.GetUtcNow();
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var c = await db.Counter.SingleAsync(ct);
            var to = rule is null ? null : Target(rule, 1);
            var al = new Alarm
            {
                Number = Sm.Num("AL", c.Next++),
                Source = a.Source,
                Type = a.Type.Trim()[..Math.Min(a.Type.Trim().Length, 200)],
                Ward = a.Ward.Trim(),
                Bed = Sm.Trim(a.Bed, 20),
                PatientId = a.PatientId,
                Device = Sm.Trim(a.Device, 100),
                Message = Sm.Trim(a.Message, 500),
                Priority = a.Priority is { } p && (rule is null || p < rule.Priority) ? p : rule?.Priority ?? a.Priority ?? AlarmPriority.Medium,
                RuleId = rule?.Id,
                Level = to is null ? 0 : 1,
                SentTo = to,
                Status = to is null ? AlarmStatus.NoRoute : AlarmStatus.Sent,
                RaisedAt = now,
                LevelAt = now,
            };
            db.Alarms.Add(al);
            if (to is not null) db.Deliveries.Add(new AlarmDelivery { AlarmId = al.Id, Level = 1, To = to, At = now });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            await audit.WriteAsync(by, "Raise", "Alarm", al.Id.ToString(), al.PatientId?.ToString(), reason: $"{al.Number} {al.Source} {al.Type} {al.Ward} → {al.SentTo ?? "no route"}", ct: ct);
            return ((Alarm?)al, (IReadOnlyList<string>)[]);
        });
    }

    /// <summary>Moves unanswered alarms to the next person once the rule's time has passed. Returns how many moved.</summary>
    public async Task<int> EscalateDueAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var open = await db.Alarms.Where(a => (a.Status == AlarmStatus.Sent || a.Status == AlarmStatus.Escalated) && a.RuleId != null).ToListAsync(ct);
        if (open.Count == 0) return 0;
        var rules = await db.Rules.AsNoTracking().ToDictionaryAsync(r => r.Id, ct);
        var moved = 0;
        foreach (var a in open)
        {
            if (!rules.TryGetValue(a.RuleId!.Value, out var r) || a.LevelAt is not { } since || now - since < TimeSpan.FromSeconds(r.EscalateAfterSeconds)) continue;
            var next = Target(r, a.Level + 1);
            if (next is null) continue;
            a.Level++; a.SentTo = next; a.Status = AlarmStatus.Escalated; a.LevelAt = now;
            db.Deliveries.Add(new AlarmDelivery { AlarmId = a.Id, Level = a.Level, To = next, At = now });
            moved++;
        }
        if (moved > 0) await db.SaveChangesAsync(ct);
        return moved;
    }

    public async Task<IReadOnlyList<string>> AckAsync(Guid id, string user, CancellationToken ct = default)
    {
        var a = await db.Alarms.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return ["Not found."];
        if (a.Status is AlarmStatus.Acknowledged or AlarmStatus.Cleared) return ["Someone has already answered this alarm."];
        a.Status = AlarmStatus.Acknowledged; a.AckAt = clock.GetUtcNow(); a.AckBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Acknowledge", "Alarm", a.Id.ToString(), a.PatientId?.ToString(), reason: a.Number, ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<string>> ClearAsync(Guid id, string user, CancellationToken ct = default)
    {
        var a = await db.Alarms.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null) return ["Not found."];
        if (a.Status == AlarmStatus.Cleared) return ["Already cleared."];
        if (a.AckAt is null) { a.AckAt = clock.GetUtcNow(); a.AckBy = user; }
        a.Status = AlarmStatus.Cleared; a.ClearedAt = clock.GetUtcNow(); a.ClearedBy = user;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Clear", "Alarm", a.Id.ToString(), a.PatientId?.ToString(), reason: a.Number, ct: ct);
        return [];
    }

    /// <summary>Open alarms sent to this user (user:name) or to one of their roles.</summary>
    public async Task<IReadOnlyList<Alarm>> MineAsync(string user, IReadOnlyCollection<string> roles, CancellationToken ct = default)
    {
        var targets = roles.Append("user:" + user).ToList();
        return await db.Alarms.AsNoTracking().Where(a => (a.Status == AlarmStatus.Sent || a.Status == AlarmStatus.Escalated) && a.SentTo != null && targets.Contains(a.SentTo))
            .OrderBy(a => a.Priority).ThenBy(a => a.RaisedAt).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Alarm>> BoardAsync(string? ward, bool includeClosed, CancellationToken ct = default)
    {
        var since = clock.GetUtcNow().AddHours(-24);
        return await db.Alarms.AsNoTracking()
            .Where(a => (ward == null || a.Ward == ward) && (includeClosed ? a.RaisedAt >= since : a.Status != AlarmStatus.Acknowledged && a.Status != AlarmStatus.Cleared))
            .OrderBy(a => a.Status == AlarmStatus.Cleared).ThenBy(a => a.Priority).ThenByDescending(a => a.RaisedAt).Take(300).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AlarmDelivery>> DeliveriesAsync(Guid alarmId, CancellationToken ct = default) =>
        await db.Deliveries.AsNoTracking().Where(d => d.AlarmId == alarmId).OrderBy(d => d.Level).ToListAsync(ct);

    /// <summary>Returned by AlarmService.StatsAsync.</summary>
    public sealed record Stat(string Priority, int Alarms, int Escalated, int NoRoute, int? MedianSecondsToAnswer);

    public async Task<IReadOnlyList<Stat>> StatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = NzTime.StartOfDay(from); var end = NzTime.StartOfDay(to.AddDays(1));
        var rows = await db.Alarms.AsNoTracking().Where(a => a.RaisedAt >= start && a.RaisedAt < end).Select(a => new { a.Priority, a.Level, a.Status, a.RaisedAt, a.AckAt }).ToListAsync(ct);
        return rows.GroupBy(r => r.Priority).OrderBy(g => g.Key).Select(g =>
        {
            var secs = g.Where(x => x.AckAt != null).Select(x => (int)(x.AckAt!.Value - x.RaisedAt).TotalSeconds).OrderBy(x => x).ToList();
            return new Stat(g.Key.ToString(), g.Count(), g.Count(x => x.Level > 1), g.Count(x => x.Status == AlarmStatus.NoRoute), secs.Count == 0 ? null : secs[secs.Count / 2]);
        }).ToList();
    }

    /// <summary>Alarm lines from middleware or a file. CSV: source (nursecall, pump, monitor, bed, other),type,ward,bed,device,message,priority (high, medium, low).</summary>
    public async Task<(int Raised, IReadOnlyList<string> Errors)> ImportAsync(string csv, string user, CancellationToken ct = default)
    {
        var errors = new List<string>(); var raised = 0;
        foreach (var (line, c) in Sm.Rows(csv, "source"))
        {
            if (c.Count < 3) { errors.Add($"Line {line}: needs source, type and ward."); continue; }
            if (!Enum.TryParse<AlarmSource>(c[0], true, out var src)) { errors.Add($"Line {line}: unknown source \"{c[0]}\"."); continue; }
            AlarmPriority? pr = c.Count > 6 && Enum.TryParse<AlarmPriority>(c[6], true, out var p) ? p : null;
            string? At(int i) => c.Count > i && c[i].Length > 0 ? c[i] : null;
            var (al, errs) = await RaiseAsync(new(src, c[1], c[2], At(3), null, At(4), At(5), pr), user, ct);
            if (al is null) errors.AddRange(errs.Select(x => $"Line {line}: {x}")); else raised++;
        }
        return (raised, errors);
    }
}

// ================================================================== dispensing cabinets
/// <summary>Request body for POST /api/cabinets.</summary>
public sealed record CabinetEdit(Guid? Id, string Name, string Ward, CabinetVendor Vendor, bool IsRobot, bool IsActive);
/// <summary>Request body for POST /api/cabinets/pockets.</summary>
public sealed record PocketEdit(Guid? Id, Guid CabinetId, string Pocket, string Medicine, bool Controlled, int Par, int Stock);
/// <summary>Request body for POST /api/cabinets/use.</summary>
public sealed record CabinetUse(Guid PocketId, CabinetAction Action, int Quantity, Guid? PatientId, bool Override, string? OverrideReason, string? Witness, int? Counted);

/// <summary>
/// Automated dispensing cabinets and pharmacy robots (0.83.0, ADR 0100). Stock is kept per pocket. Removals are for a patient; an override
/// (taking a medicine before pharmacy has checked the order) needs a reason and is reviewed by pharmacy. Waste of a controlled drug needs a
/// witness who is someone else. A count that doesn't match is a discrepancy for pharmacy to resolve. Cabinet transaction files are read in
/// (duplicates skipped) and a patient medicines list goes out to the cabinet.
/// </summary>
public sealed class CabinetService(AdcDbContext db, PatientsDbContext patients, AuditWriter audit, TimeProvider clock)
{
    public async Task<IReadOnlyList<Cabinet>> CabinetsAsync(CancellationToken ct = default) => await db.Cabinets.AsNoTracking().OrderBy(c => c.Ward).ThenBy(c => c.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> SaveCabinetAsync(CabinetEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.Name) || string.IsNullOrWhiteSpace(e.Ward)) return ["Give the cabinet's name and ward."];
        var name = e.Name.Trim();
        if (await db.Cabinets.AnyAsync(c => c.Name == name && c.Id != (e.Id ?? Guid.Empty), ct)) return ["A cabinet with that name is already listed."];
        var c = e.Id is { } id ? await db.Cabinets.FirstOrDefaultAsync(x => x.Id == id, ct) : null;
        if (c is null) db.Cabinets.Add(c = new Cabinet { Name = name, Ward = "" });
        c.Name = name; c.Ward = e.Ward.Trim(); c.Vendor = e.Vendor; c.IsRobot = e.IsRobot; c.IsActive = e.IsActive;
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "Cabinet", c.Id.ToString(), reason: $"{c.Name} {c.Ward} {c.Vendor}", ct: ct);
        return [];
    }

    public async Task<IReadOnlyList<CabinetPocket>> PocketsAsync(Guid cabinetId, CancellationToken ct = default) =>
        await db.Pockets.AsNoTracking().Where(p => p.CabinetId == cabinetId).OrderBy(p => p.Pocket).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> SavePocketAsync(PocketEdit e, string user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(e.Pocket) || string.IsNullOrWhiteSpace(e.Medicine)) return ["Give the pocket and the medicine."];
        if (e.Par < 0 || e.Stock < 0) return ["Par and stock can't be negative."];
        if (!await db.Cabinets.AnyAsync(c => c.Id == e.CabinetId, ct)) return ["Choose a cabinet."];
        var pocket = e.Pocket.Trim();
        if (await db.Pockets.AnyAsync(p => p.CabinetId == e.CabinetId && p.Pocket == pocket && p.Id != (e.Id ?? Guid.Empty), ct)) return ["That pocket is already used in this cabinet."];
        var p = e.Id is { } id ? await db.Pockets.FirstOrDefaultAsync(x => x.Id == id, ct) : null;
        var isNew = p is null;
        if (p is null) db.Pockets.Add(p = new CabinetPocket { CabinetId = e.CabinetId, Pocket = pocket, Medicine = "" });
        p.Pocket = pocket; p.Medicine = e.Medicine.Trim(); p.Controlled = e.Controlled; p.Par = e.Par;
        if (isNew) p.Stock = e.Stock;
        p.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Save", "CabinetPocket", p.Id.ToString(), reason: $"{p.Pocket} {p.Medicine}", ct: ct);
        return [];
    }

    /// <summary>Records a movement at a dispensing cabinet and updates the pocket. A removal needs a patient, and wasting a controlled drug needs a witness.</summary>
    public async Task<(CabinetTransaction? Tx, IReadOnlyList<string> Errors)> RecordAsync(CabinetUse u, string user, string? externalRef = null, DateTimeOffset? at = null, CancellationToken ct = default)
    {
        var p = await db.Pockets.FirstOrDefaultAsync(x => x.Id == u.PocketId, ct);
        if (p is null) return (null, ["Choose a pocket."]);
        var errors = new List<string>();
        if (u.Action != CabinetAction.Count && u.Quantity <= 0) errors.Add("Give a quantity above zero.");
        if (u.Action == CabinetAction.Remove)
        {
            if (u.PatientId is null) errors.Add("Removals are for a patient: choose the patient.");
            if (u.Override && string.IsNullOrWhiteSpace(u.OverrideReason)) errors.Add("An override needs a reason.");
            if (u.Quantity > p.Stock) errors.Add($"Only {p.Stock} left in pocket {p.Pocket}.");
        }
        if (u.Action == CabinetAction.Waste && p.Controlled)
        {
            if (string.IsNullOrWhiteSpace(u.Witness)) errors.Add("Wasting a controlled drug needs a witness.");
            else if (string.Equals(u.Witness.Trim(), user, StringComparison.OrdinalIgnoreCase)) errors.Add("The witness must be someone else.");
        }
        if (u.Action == CabinetAction.Count && u.Counted is not >= 0) errors.Add("Give the number counted.");
        if (u.PatientId is { } pid && !await patients.Patients.AnyAsync(x => x.Id == pid, ct)) errors.Add("Choose a patient.");
        if (errors.Count > 0) return (null, errors);
        var tx = new CabinetTransaction
        {
            CabinetId = p.CabinetId,
            PocketId = p.Id,
            Action = u.Action,
            Quantity = u.Action == CabinetAction.Count ? 0 : u.Quantity,
            PatientId = u.PatientId,
            Override = u.Action == CabinetAction.Remove && u.Override,
            OverrideReason = u.Override ? Sm.Trim(u.OverrideReason, 500) : null,
            Witness = Sm.Trim(u.Witness, 100),
            ExternalRef = Sm.Trim(externalRef, 100),
            At = at ?? clock.GetUtcNow(),
            By = user,
        };
        switch (u.Action)
        {
            case CabinetAction.Remove: p.Stock -= u.Quantity; break;
            case CabinetAction.Return: p.Stock += u.Quantity; break;
            case CabinetAction.Refill: p.Stock += u.Quantity; break;
            case CabinetAction.Count:
                tx.Expected = p.Stock; tx.Counted = u.Counted;
                if (u.Counted != p.Stock) p.Stock = u.Counted!.Value; else tx.Reviewed = true;
                break;
        }
        // Nothing to review unless it's an override or a count that didn't match.
        if (!tx.Override && u.Action != CabinetAction.Count) tx.Reviewed = true;
        p.UpdatedAt = clock.GetUtcNow();
        db.Transactions.Add(tx);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, u.Action.ToString(), "CabinetTransaction", tx.Id.ToString(), tx.PatientId?.ToString(),
            reason: $"{p.Pocket} {p.Medicine} x{u.Quantity}{(tx.Override ? " OVERRIDE" : "")}{(tx.Counted is { } n && n != tx.Expected ? $" counted {n} expected {tx.Expected}" : "")}", ct: ct);
        return (tx, []);
    }

    public async Task<IReadOnlyList<CabinetPocket>> RefillAsync(Guid? cabinetId, CancellationToken ct = default) =>
        await db.Pockets.AsNoTracking().Where(p => (cabinetId == null || p.CabinetId == cabinetId) && p.Stock < p.Par).OrderBy(p => p.Medicine).ToListAsync(ct);

    /// <summary>Overrides and count discrepancies that pharmacy hasn't reviewed yet.</summary>
    public async Task<IReadOnlyList<CabinetTransaction>> ExceptionsAsync(CancellationToken ct = default) =>
        await db.Transactions.AsNoTracking().Where(t => !t.Reviewed).OrderBy(t => t.At).Take(300).ToListAsync(ct);

    public async Task<IReadOnlyList<CabinetTransaction>> HistoryAsync(Guid cabinetId, CancellationToken ct = default) =>
        await db.Transactions.AsNoTracking().Where(t => t.CabinetId == cabinetId).OrderByDescending(t => t.At).Take(200).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> ReviewAsync(Guid id, string? note, string user, CancellationToken ct = default)
    {
        var t = await db.Transactions.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (t is null) return ["Not found."];
        if (t.Reviewed) return ["Already reviewed."];
        if (string.IsNullOrWhiteSpace(note)) return ["Say what was found."];
        if (string.Equals(t.By, user, StringComparison.OrdinalIgnoreCase)) return ["Someone other than the person who did it must review it."];
        t.Reviewed = true; t.ReviewedBy = user; t.ReviewNote = Sm.Trim(note, 500);
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Review", "CabinetTransaction", t.Id.ToString(), t.PatientId?.ToString(), reason: t.ReviewNote, ct: ct);
        return [];
    }

    /// <summary>
    /// Cabinet transaction file. CSV: reference,time (ISO 8601),cabinet,pocket,action (remove, return, waste, refill, count),quantity,patient MRN,user,witness,override (yes/no),reason,counted.
    /// Lines already read (same reference) are skipped.
    /// </summary>
    public async Task<(int Read, int Skipped, IReadOnlyList<string> Errors)> ImportAsync(string csv, string user, CancellationToken ct = default)
    {
        var errors = new List<string>(); var read = 0; var skipped = 0;
        foreach (var (line, c) in Sm.Rows(csv, "reference"))
        {
            if (c.Count < 6) { errors.Add($"Line {line}: needs reference, time, cabinet, pocket, action and quantity."); continue; }
            if (await db.Transactions.AnyAsync(t => t.ExternalRef == c[0], ct)) { skipped++; continue; }
            if (!DateTimeOffset.TryParse(c[1], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at)) { errors.Add($"Line {line}: the time isn't a date and time."); continue; }
            var cab = await db.Cabinets.FirstOrDefaultAsync(x => x.Name == c[2], ct);
            if (cab is null) { errors.Add($"Line {line}: cabinet \"{c[2]}\" isn't listed."); continue; }
            var pocket = await db.Pockets.AsNoTracking().FirstOrDefaultAsync(x => x.CabinetId == cab.Id && x.Pocket == c[3], ct);
            if (pocket is null) { errors.Add($"Line {line}: pocket {c[3]} isn't set up in {cab.Name}."); continue; }
            if (!Enum.TryParse<CabinetAction>(c[4], true, out var action)) { errors.Add($"Line {line}: unknown action \"{c[4]}\"."); continue; }
            string? At(int i) => c.Count > i && c[i].Length > 0 ? c[i] : null;
            Guid? patientId = null;
            if (At(6) is { } mrn)
            {
                patientId = await patients.Patients.AsNoTracking().Where(p => p.Mrn == mrn || p.Nhi == mrn).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);
                if (patientId is null) { errors.Add($"Line {line}: no patient with number {mrn}."); continue; }
            }
            var ov = At(9) is { } o && (o.Equals("yes", StringComparison.OrdinalIgnoreCase) || o.Equals("y", StringComparison.OrdinalIgnoreCase) || o == "1" || o.Equals("true", StringComparison.OrdinalIgnoreCase));
            var use = new CabinetUse(pocket.Id, action, Sm.Int(c[5]) ?? 0, patientId, ov, At(10) ?? (ov ? "Override at the cabinet" : null), At(8), Sm.Int(At(11)));
            var (tx, errs) = await RecordAsync(use, At(7) ?? user, c[0], at, ct);
            if (tx is null) errors.AddRange(errs.Select(x => $"Line {line}: {x}")); else read++;
            cab.LastFileAt = clock.GetUtcNow();
        }
        await db.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "Import", "CabinetFile", "csv", reason: $"{read} read, {skipped} already read, {errors.Count} problems", ct: ct);
        return (read, skipped, errors);
    }
}
