using System.Globalization;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Licensing;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Scribe;
using BrightPAS.Modules.Smart;
using BrightPAS.Web.Licensing;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Integration;

/// <summary>
/// AI assistant (0.83.0): gathers the numbered record items an answer may point to – alerts and allergies, current medicines,
/// results, operations – from whichever modules are licensed, and the order list for drafting orders.
/// </summary>
public sealed class RecordDigest(IServiceProvider sp, LicenceCache licence, PatientsDbContext patients)
{
    private bool On(string module) => licence.Status.AccessTo(module) != ModuleAccess.None;

    /// <summary>Collects dated facts from a patient's record for the AI assistant.</summary>
    public async Task<IReadOnlyList<RecordFact>> FactsAsync(Guid patientId, CancellationToken ct = default)
    {
        var raw = new List<(string Kind, DateOnly? Date, string Text)>();
        foreach (var a in await patients.Alerts.AsNoTracking().Where(a => a.PatientId == patientId && a.IsActive).OrderByDescending(a => a.Severity).ToListAsync(ct))
            raw.Add((a.Type == AlertType.Allergy ? "Allergy" : "Alert", a.RecordedAt.NzDate(), $"{a.Type}: {a.Description} ({a.Severity})"));
        if (On(BrightPAS.Modules.Prescribing.PrescribingModule.Id))
        {
            var rx = sp.GetRequiredService<BrightPAS.Modules.Prescribing.RxDbContext>();
            foreach (var m in await rx.Orders.AsNoTracking().Where(o => o.PatientId == patientId && o.Status == BrightPAS.Modules.Prescribing.OrderStatus.Active).OrderBy(o => o.Medicine).Take(30).ToListAsync(ct))
                raw.Add(("Medicine", m.PrescribedAt.NzDate(), $"{m.Medicine} {m.Dose} {m.Route}{(m.Frequency is { Length: > 0 } f ? " " + f : "")}{(m.Indication is { Length: > 0 } i ? " for " + i : "")}"));
        }
        if (On(BrightPAS.Modules.Labs.LabsModule.Id))
        {
            var labs = sp.GetRequiredService<BrightPAS.Modules.Labs.LabsDbContext>();
            var reports = await labs.Reports.AsNoTracking().Include(r => r.Observations).Where(r => r.PatientId == patientId && r.SupersededById == null)
                .OrderByDescending(r => r.ReportedAt ?? r.ReceivedAt).Take(15).ToListAsync(ct);
            foreach (var r in reports)
            {
                var obs = string.Join("; ", r.Observations.OrderBy(o => o.Sequence).Take(8).Select(o => $"{o.Name} {o.Value}{(o.Units is { Length: > 0 } u ? " " + u : "")}{(o.Flag is { Length: > 0 } fl && fl != "N" ? " " + fl : "")}"));
                raw.Add(("Result", (r.ReportedAt ?? r.ReceivedAt).NzDate(), $"{r.TestName}: {(obs.Length > 0 ? obs : r.Comment ?? "reported")}{(r.IsAbnormal ? " (abnormal)" : "")}"));
            }
        }
        var theatre = sp.GetRequiredService<BrightPAS.Modules.Theatre.TheatreDbContext>();
        var ops = await (from b in theatre.Bookings.AsNoTracking()
                         join s in theatre.Sessions.AsNoTracking() on b.SessionId equals s.Id
                         where b.PatientId == patientId
                         orderby s.Date descending
                         select new { s.Date, b.Procedure, b.Status }).Take(10).ToListAsync(ct);
        foreach (var o in ops) raw.Add(("Procedure", o.Date, $"{o.Procedure} ({o.Status})"));
        return raw.Select((r, i) => new RecordFact(i + 1, r.Kind, r.Date, r.Text)).ToList();
    }

    public async Task<IReadOnlyList<CatalogueItem>> CatalogueAsync(CancellationToken ct = default)
    {
        if (!On(BrightPAS.Modules.Orders.OrdersModule.Id)) return [];
        var ord = sp.GetRequiredService<BrightPAS.Modules.Orders.OrdDbContext>();
        var items = await ord.SetItems.AsNoTracking().Where(i => i.Code != null).Select(i => new { i.Code, i.Text }).ToListAsync(ct);
        return items.GroupBy(i => i.Code!, StringComparer.OrdinalIgnoreCase).Select(g => new CatalogueItem(g.Key, g.First().Text)).OrderBy(c => c.Name).ToList();
    }
}

/// <summary>On-site (OpenAI-compatible) or cloud (Claude) engine for the AI assistant. The cloud only ever gets de-identified text.</summary>
public sealed class AssistEngine(ScribeEngines engines, PatientsDbContext patients) : IAssistEngine
{
    public static string Prompt(AssistKind kind, string? question, IReadOnlyList<RecordFact> facts, IReadOnlyList<CatalogueItem> catalogue)
    {
        var sb = new StringBuilder();
        sb.Append("You help a hospital clinician. Use ONLY the numbered record items below. After every statement put the item number in square brackets, for example [3]. ");
        sb.Append("Write each statement as a line starting with \"- \". If the record does not say, write that it is not in the record. Never invent results, doses or dates. ");
        sb.Append("You suggest; the clinician decides. Plain New Zealand English.\n\nRecord items:\n");
        foreach (var f in facts) sb.Append(CultureInfo.InvariantCulture, $"[{f.N}] {f.Kind}{(f.Date is { } d ? " " + d.ToString("d MMM yyyy", CultureInfo.InvariantCulture) : "")}: {f.Text}\n");
        if (facts.Count == 0) sb.Append("(none)\n");
        sb.Append('\n');
        switch (kind)
        {
            case AssistKind.Summary: sb.Append("Task: summarise this patient's record for a busy clinician under short headings (allergies and alerts, medicines, results needing attention, operations)."); break;
            case AssistKind.Question: sb.Append("Task: answer this question from the record: ").Append(question); break;
            case AssistKind.DraftNote: sb.Append("Task: draft a clinical note (reason, background, allergies, medicines, results to note, then \"Examination: [clinician to complete]\" and \"Plan: [clinician to complete]\"). Reason given: ").Append(question ?? "not given"); break;
            default:
                sb.Append("Task: match these requested orders to the order list and list each as \"- name (code)\"; say \"- Not found in the order list: ...\" for any that don't match. Requested: ").Append(question).Append("\nOrder list:\n");
                foreach (var c in catalogue.Take(400)) sb.Append(CultureInfo.InvariantCulture, $"{c.Code}: {c.Name}\n");
                break;
        }
        return sb.ToString();
    }

    public async Task<EngineAnswer> AskAsync(EngineConfig config, Guid patientId, AssistKind kind, string? question, IReadOnlyList<RecordFact> facts, IReadOnlyList<CatalogueItem> catalogue, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(config.Url)) throw new InvalidOperationException("The engine address isn't set.");
        var prompt = Prompt(kind, question, facts, catalogue);
        var cloud = config.Mode == AssistMode.Cloud;
        Dictionary<string, string>? map = null;
        if (cloud)
        {
            var p = await patients.Patients.AsNoTracking().FirstAsync(x => x.Id == patientId, ct);
            var addr = string.Join(", ", new[] { p.AddressLine1, p.Suburb, p.City }.Where(x => !string.IsNullOrWhiteSpace(x)));
            (prompt, map) = ScribeText.DeIdentify(prompt, new ScribeText.Identity(p.FamilyName, p.GivenNames, p.PreferredName, p.Nhi, p.Mrn, p.DateOfBirth, p.MobilePhone ?? p.HomePhone, p.Email, addr.Length > 0 ? addr : null));
        }
        var (answer, engine) = await engines.DraftAsync(cloud ? DraftMode.CloudClaude : DraftMode.OnSite, new Engine(config.Url, config.Model, config.Key), prompt, ct);
        if (map is not null) answer = ScribeText.ReIdentify(answer, map);
        return new(answer, engine, cloud);
    }
}

/// <summary>Sends pump and nurse call alarms into alarm routing when it is licensed; otherwise does nothing.</summary>
public sealed class AlarmSink(IServiceProvider sp, LicenceCache licence) : IAlarmSink
{
    public async Task RaiseAsync(AlarmIn alarm, CancellationToken ct = default)
    {
        if (licence.Status.AccessTo(AlarmsModule.Id) != ModuleAccess.Full) return;
        await sp.GetRequiredService<AlarmService>().RaiseAsync(alarm, "system", ct);
    }
}

/// <summary>Alarm routing (0.83.0): every 15 seconds moves unanswered alarms to the next person.</summary>
public sealed class AlarmEscalationWorker(IServiceScopeFactory scopes, LicenceCache licence, ILogger<AlarmEscalationWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        do
        {
            if (licence.Status.AccessTo(AlarmsModule.Id) != ModuleAccess.Full) continue;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var n = await scope.ServiceProvider.GetRequiredService<AlarmService>().EscalateDueAsync(stoppingToken);
                if (n > 0) log.LogInformation("Alarm routing: {Count} alarm(s) escalated.", n);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "Alarm routing: escalation failed."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: AI assistant requests.</summary>
public sealed class AiAssistMerge(AiaDbContext db) : IPatientMergeParticipant
{
    public string Name => "AI assistant requests";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await db.Requests.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Pump infusion orders.</summary>
public sealed class PumpsMerge(PumpDbContext db) : IPatientMergeParticipant
{
    public string Name => "Pump infusion orders";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await db.Orders.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Alarms.</summary>
public sealed class AlarmsMerge(AlmDbContext db) : IPatientMergeParticipant
{
    public string Name => "Alarms";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await db.Alarms.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}

/// <summary>When two patient records are merged, moves this data to the patient that is kept: Dispensing cabinet transactions.</summary>
public sealed class CabinetsMerge(AdcDbContext db) : IPatientMergeParticipant
{
    public string Name => "Dispensing cabinet transactions";
    public async Task<int> MoveAsync(Guid from, Guid to, CancellationToken ct) => await db.Transactions.Where(x => x.PatientId == from).ExecuteUpdateAsync(s => s.SetProperty(x => x.PatientId, to), ct);
}
