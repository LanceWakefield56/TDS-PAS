using System.Globalization;
using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Smart;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;
using Microsoft.EntityFrameworkCore;

namespace BrightPAS.Web.Api;

/// <summary>AI and devices (0.83.0, ADR 0100): /api/aiassist, /api/pumps, /api/alarms, /api/cabinets.</summary>
public static class SmartEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/aiassist/ask.</summary>
    public sealed record AskBody(Guid PatientId, AssistKind Kind, string? Question);
    /// <summary>Request body for POST /api/pumps/library/import, POST /api/pumps/events/import and others.</summary>
    public sealed record CsvBody(string? Csv);
    /// <summary>Request body for POST /api/pumps/orders/check.</summary>
    public sealed record CheckBody(Guid DrugId, decimal Dose, decimal? WeightKg);
    /// <summary>Request body for POST /api/pumps/orders/{id:guid}/send.</summary>
    public sealed record SendBody(string? Serial);
    /// <summary>Request body for POST /api/pumps/orders/{id:guid}/end.</summary>
    public sealed record EndBody(PumpOrderStatus Status);
    /// <summary>Request body for POST /api/cabinets/transactions/{id:guid}/review.</summary>
    public sealed record NoteBody(string? Note);
    /// <summary>Request body for POST /api/cabinets/profile.</summary>
    public sealed record DownloadBody(ExportOptions? Export);

    private static async Task<Dictionary<Guid, (string Name, string? Nhi)>> NamesAsync(PatientsDbContext patients, IEnumerable<Guid> ids)
    {
        var set = ids.Distinct().ToList();
        return await patients.Patients.AsNoTracking().Where(p => set.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => (p.FamilyName.ToUpperInvariant() + ", " + p.GivenNames, p.Nhi));
    }

    private static string? Name(Dictionary<Guid, (string Name, string? Nhi)> n, Guid? id) => id is { } i && n.TryGetValue(i, out var x) ? x.Name : null;
    private static string Csv(string? s) => "\"" + (s ?? "").Replace("\"", "'", StringComparison.Ordinal) + "\"";

    private static object View(AssistRequest r) => new
    {
        r.Id,
        r.Number,
        r.PatientId,
        kind = r.Kind.ToString(),
        r.Question,
        r.Answer,
        r.Unsupported,
        r.Engine,
        mode = r.Mode.ToString(),
        r.DeIdentified,
        status = r.Status.ToString(),
        r.FinalText,
        r.Feedback,
        r.At,
        r.By,
        r.DecidedAt,
        r.DecidedBy,
        sources = (r.Sources ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('|', 4)).Where(p => p.Length == 4).Select(p => new { n = p[0], kind = p[1], date = p[2], text = p[3] }),
    };

    public static void MapSmartEndpoints(this IEndpointRouteBuilder app)
    {
        MapAiAssist(app);
        MapPumps(app);
        MapAlarms(app);
        MapCabinets(app);
    }

    // ------------------------------------------------------------------ AI assistant
    private static void MapAiAssist(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/aiassist").RequireModule(AiAssistModule.Id);
        g.MapGet("/status", async (AiAssistantService svc) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new { mode = s.Mode.ToString(), s.Summary, s.Questions, s.Notes, s.Orders });
        }).RequireAuthorization(Permissions.AiaAny);
        g.MapGet("/settings", async (AiAssistantService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.AiaManage);
        g.MapPut("/settings", async (AssistSettingsEdit e, ClaimsPrincipal u, AiAssistantService svc) => Done(await svc.SaveSettingsAsync(e, Me(u)))).RequireAuthorization(Permissions.AiaManage);
        g.MapGet("/patients/{id:guid}", async (Guid id, AiAssistantService svc) => Results.Ok((await svc.ForPatientAsync(id)).Select(View))).RequireAuthorization(Permissions.AiaUse);
        g.MapPost("/ask", async (AskBody b, ClaimsPrincipal u, AiAssistantService svc, RecordDigest digest) =>
        {
            if (!Enum.IsDefined(b.Kind)) return Done("Choose what you want.");
            var facts = await digest.FactsAsync(b.PatientId);
            var catalogue = b.Kind == AssistKind.DraftOrders ? await digest.CatalogueAsync() : [];
            var (r, errors) = await svc.AskAsync(new(b.PatientId, b.Kind, b.Question), facts, catalogue, Me(u));
            return r is null ? Done(errors) : Results.Ok(View(r));
        }).RequireAuthorization(Permissions.AiaUse);
        g.MapPost("/requests/{id:guid}/decide", async (Guid id, AssistDecision d, ClaimsPrincipal u, AiAssistantService svc) => Done(await svc.DecideAsync(id, d, Me(u)))).RequireAuthorization(Permissions.AiaUse);
        g.MapGet("/usage", async (DateOnly? from, DateOnly? to, AiAssistantService svc, TimeProvider clock) =>
        {
            var today = NzTime.Today(clock);
            return Results.Ok(await svc.UsageAsync(from ?? today.AddDays(-30), to ?? today));
        }).RequireAuthorization(Permissions.AiaManage);
    }

    // ------------------------------------------------------------------ smart pumps
    private static void MapPumps(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/pumps").RequireModule(PumpsModule.Id);
        g.MapGet("/library", async (bool? all, PumpService svc) => Results.Ok((await svc.LibraryAsync(all == true)).Select(d => new
        {
            d.Id,
            d.Drug,
            d.CareArea,
            d.Concentration,
            d.ConcentrationText,
            unit = d.Unit.ToString(),
            unitText = PumpService.UnitText(d.Unit),
            needsWeight = PumpService.NeedsWeight(d.Unit),
            d.SoftMin,
            d.SoftMax,
            d.HardMin,
            d.HardMax,
            d.IsActive,
        }))).RequireAuthorization(Permissions.PumpAny);
        g.MapPost("/library", async (DrugEdit e, ClaimsPrincipal u, PumpService svc) => Done(await svc.SaveDrugAsync(e, Me(u)))).RequireAuthorization(Permissions.PumpManage);
        g.MapPost("/library/import", async (CsvBody b, ClaimsPrincipal u, PumpService svc) =>
        {
            var (n, errors) = await svc.ImportLibraryAsync(b.Csv ?? "", Me(u));
            return Results.Ok(new { added = n, errors });
        }).RequireAuthorization(Permissions.PumpManage);
        g.MapGet("/devices", async (PumpService svc) => Results.Ok(await svc.PumpsAsync())).RequireAuthorization(Permissions.PumpAny);
        g.MapPost("/devices", async (PumpEdit e, ClaimsPrincipal u, PumpService svc) => Done(await svc.SavePumpAsync(e, Me(u)))).RequireAuthorization(Permissions.PumpManage);
        g.MapGet("/orders", async (Guid? patientId, bool? active, PumpService svc, PatientsDbContext patients) =>
        {
            var list = await svc.OrdersAsync(patientId, active != false);
            var n = await NamesAsync(patients, list.Select(o => o.PatientId));
            return Results.Ok(list.Select(o => new { order = o, unitText = PumpService.UnitText(o.Unit), status = o.Status.ToString(), patient = Name(n, o.PatientId) }));
        }).RequireAuthorization(Permissions.PumpAny);
        g.MapPost("/orders/check", async (CheckBody b, PumpService svc) =>
        {
            var d = (await svc.LibraryAsync(false)).FirstOrDefault(x => x.Id == b.DrugId);
            if (d is null) return Done("Choose a drug from the library.");
            var c = PumpService.Check(d, b.Dose, b.WeightKg);
            return Results.Ok(new { rate = c.Rate, warning = c.Warning, errors = c.Errors });
        }).RequireAuthorization(Permissions.PumpOrder);
        g.MapPost("/orders", async (PumpOrderEdit e, ClaimsPrincipal u, PumpService svc) =>
        {
            var (o, errors) = await svc.OrderAsync(e, Me(u));
            return o is null ? Done(errors) : Results.Ok(new { o.Id, o.Number, o.RateMlPerHour });
        }).RequireAuthorization(Permissions.PumpOrder);
        g.MapPost("/orders/{id:guid}/send", async (Guid id, SendBody b, ClaimsPrincipal u, PumpService svc) =>
        {
            var (msg, errors) = await svc.SendAsync(id, b.Serial ?? "", Me(u));
            return msg is null ? Done(errors) : Results.Ok(new { message = msg });
        }).RequireAuthorization(Permissions.PumpRun);
        g.MapPost("/orders/{id:guid}/end", async (Guid id, EndBody b, ClaimsPrincipal u, PumpService svc) => Done(await svc.EndAsync(id, b.Status, Me(u)))).RequireAuthorization(Permissions.PumpRun);
        g.MapGet("/orders/{id:guid}/events", async (Guid id, PumpService svc) => Results.Ok(await svc.EventsAsync(id))).RequireAuthorization(Permissions.PumpAny);
        g.MapPost("/events/import", async (CsvBody b, ClaimsPrincipal u, PumpService svc) =>
        {
            var (n, mismatches, errors) = await svc.ImportEventsAsync(b.Csv ?? "", Me(u));
            return Results.Ok(new { read = n, mismatches, errors });
        }).RequireAuthorization(Permissions.PumpManage);
    }

    // ------------------------------------------------------------------ alarm routing
    private static void MapAlarms(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/alarms").RequireModule(AlarmsModule.Id);
        static object AlarmView(Alarm a, Dictionary<Guid, (string Name, string? Nhi)> n) => new
        {
            a.Id,
            a.Number,
            source = a.Source.ToString(),
            a.Type,
            a.Ward,
            a.Bed,
            a.Device,
            a.Message,
            priority = a.Priority.ToString(),
            a.Level,
            a.SentTo,
            status = a.Status.ToString(),
            a.RaisedAt,
            a.AckAt,
            a.AckBy,
            a.ClearedAt,
            patient = Name(n, a.PatientId),
        };
        g.MapGet("/mine", async (ClaimsPrincipal u, AlarmService svc, PatientsDbContext patients) =>
        {
            var list = await svc.MineAsync(Me(u), [.. u.FindAll(ClaimTypes.Role).Select(c => c.Value)]);
            var n = await NamesAsync(patients, list.Where(a => a.PatientId != null).Select(a => a.PatientId!.Value));
            return Results.Ok(list.Select(a => AlarmView(a, n)));
        }).RequireAuthorization(Permissions.AlmAny);
        g.MapGet("/board", async (string? ward, bool? all, AlarmService svc, PatientsDbContext patients) =>
        {
            var list = await svc.BoardAsync(string.IsNullOrWhiteSpace(ward) ? null : ward.Trim(), all == true);
            var n = await NamesAsync(patients, list.Where(a => a.PatientId != null).Select(a => a.PatientId!.Value));
            return Results.Ok(list.Select(a => AlarmView(a, n)));
        }).RequireAuthorization(Permissions.AlmBoard);
        g.MapPost("/raise", async (AlarmIn a, ClaimsPrincipal u, AlarmService svc) =>
        {
            var (al, errors) = await svc.RaiseAsync(a, Me(u));
            return al is null ? Done(errors) : Results.Ok(new { al.Id, al.Number, status = al.Status.ToString(), al.SentTo });
        }).RequireAuthorization(Permissions.AlmManage);
        g.MapPost("/{id:guid}/ack", async (Guid id, ClaimsPrincipal u, AlarmService svc) => Done(await svc.AckAsync(id, Me(u)))).RequireAuthorization(Permissions.AlmAny);
        g.MapPost("/{id:guid}/clear", async (Guid id, ClaimsPrincipal u, AlarmService svc) => Done(await svc.ClearAsync(id, Me(u)))).RequireAuthorization(Permissions.AlmAny);
        g.MapGet("/{id:guid}/deliveries", async (Guid id, AlarmService svc) => Results.Ok(await svc.DeliveriesAsync(id))).RequireAuthorization(Permissions.AlmBoard);
        g.MapGet("/rules", async (AlarmService svc) => Results.Ok(await svc.RulesAsync())).RequireAuthorization(Permissions.AlmAny);
        g.MapPost("/rules", async (AlarmRuleEdit e, ClaimsPrincipal u, AlarmService svc) => Done(await svc.SaveRuleAsync(e, Me(u)))).RequireAuthorization(Permissions.AlmManage);
        g.MapPost("/import", async (CsvBody b, ClaimsPrincipal u, AlarmService svc) =>
        {
            var (n, errors) = await svc.ImportAsync(b.Csv ?? "", Me(u));
            return Results.Ok(new { raised = n, errors });
        }).RequireAuthorization(Permissions.AlmManage);
        g.MapPost("/escalate", async (AlarmService svc) => Results.Ok(new { moved = await svc.EscalateDueAsync() })).RequireAuthorization(Permissions.AlmManage);
        g.MapGet("/stats", async (DateOnly? from, DateOnly? to, AlarmService svc, TimeProvider clock) =>
        {
            var today = NzTime.Today(clock);
            return Results.Ok(await svc.StatsAsync(from ?? today.AddDays(-7), to ?? today));
        }).RequireAuthorization(Permissions.AlmBoard);
    }

    // ------------------------------------------------------------------ dispensing cabinets
    private static void MapCabinets(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/cabinets").RequireModule(CabinetsModule.Id);
        g.MapGet("", async (CabinetService svc) => Results.Ok(await svc.CabinetsAsync())).RequireAuthorization(Permissions.AdcAny);
        g.MapPost("", async (CabinetEdit e, ClaimsPrincipal u, CabinetService svc) => Done(await svc.SaveCabinetAsync(e, Me(u)))).RequireAuthorization(Permissions.AdcManage);
        g.MapGet("/{id:guid}/pockets", async (Guid id, CabinetService svc) => Results.Ok(await svc.PocketsAsync(id))).RequireAuthorization(Permissions.AdcAny);
        g.MapPost("/pockets", async (PocketEdit e, ClaimsPrincipal u, CabinetService svc) => Done(await svc.SavePocketAsync(e, Me(u)))).RequireAuthorization(Permissions.AdcManage);
        g.MapPost("/use", async (CabinetUse e, ClaimsPrincipal u, CabinetService svc) =>
        {
            var (tx, errors) = await svc.RecordAsync(e, Me(u));
            return tx is null ? Done(errors) : Results.Ok(new { tx.Id, discrepancy = tx.Counted is { } c && c != tx.Expected });
        }).RequireAuthorization(Permissions.AdcUse);
        g.MapGet("/refill", async (Guid? cabinetId, CabinetService svc) => Results.Ok(await svc.RefillAsync(cabinetId))).RequireAuthorization(Permissions.AdcAny);
        g.MapGet("/{id:guid}/history", async (Guid id, CabinetService svc, PatientsDbContext patients) =>
        {
            var list = await svc.HistoryAsync(id);
            var n = await NamesAsync(patients, list.Where(t => t.PatientId != null).Select(t => t.PatientId!.Value));
            return Results.Ok(list.Select(t => new { tx = t, action = t.Action.ToString(), patient = Name(n, t.PatientId) }));
        }).RequireAuthorization(Permissions.AdcAny);
        g.MapGet("/exceptions", async (CabinetService svc, AdcDbContext db, PatientsDbContext patients) =>
        {
            var list = await svc.ExceptionsAsync();
            var pockets = await db.Pockets.AsNoTracking().ToDictionaryAsync(p => p.Id);
            var cabs = await db.Cabinets.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name);
            var n = await NamesAsync(patients, list.Where(t => t.PatientId != null).Select(t => t.PatientId!.Value));
            return Results.Ok(list.Select(t => new
            {
                tx = t,
                action = t.Action.ToString(),
                kind = t.Override ? "Override" : "Count discrepancy",
                cabinet = cabs.GetValueOrDefault(t.CabinetId),
                pocket = pockets.TryGetValue(t.PocketId, out var p) ? p.Pocket : null,
                medicine = pockets.TryGetValue(t.PocketId, out var q) ? q.Medicine : null,
                patient = Name(n, t.PatientId),
            }));
        }).RequireAuthorization(Permissions.AdcManage);
        g.MapPost("/transactions/{id:guid}/review", async (Guid id, NoteBody b, ClaimsPrincipal u, CabinetService svc) => Done(await svc.ReviewAsync(id, b.Note, Me(u)))).RequireAuthorization(Permissions.AdcManage);
        g.MapPost("/import", async (CsvBody b, ClaimsPrincipal u, CabinetService svc) =>
        {
            var (n, skipped, errors) = await svc.ImportAsync(b.Csv ?? "", Me(u));
            return Results.Ok(new { read = n, skipped, errors });
        }).RequireAuthorization(Permissions.AdcManage);
        // The patient medicines list for the cabinet (active prescribing orders), so removals can be matched to orders at the cabinet.
        g.MapPost("/profile", async (DownloadBody b, ClaimsPrincipal u, IServiceProvider sp, PatientsDbContext patients, SecureExportService export, TimeProvider clock) =>
        {
            var sb = new StringBuilder("MRN,NHI,Family name,Given names,Date of birth,Medicine,Dose,Route,Frequency\n");
            if (EngagementEndpoints.Licensed(sp, BrightPAS.Modules.Prescribing.PrescribingModule.Id))
            {
                var rx = sp.GetRequiredService<BrightPAS.Modules.Prescribing.RxDbContext>();
                var orders = await rx.Orders.AsNoTracking().Where(o => o.Status == BrightPAS.Modules.Prescribing.OrderStatus.Active).OrderBy(o => o.PatientId).ThenBy(o => o.Medicine).Take(5000).ToListAsync();
                var ids = orders.Select(o => o.PatientId).Distinct().ToList();
                var people = await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
                foreach (var o in orders)
                    if (people.TryGetValue(o.PatientId, out var p))
                        sb.Append(CultureInfo.InvariantCulture, $"{Csv(p.Mrn)},{Csv(p.Nhi)},{Csv(p.FamilyName)},{Csv(p.GivenNames)},{p.DateOfBirth:yyyy-MM-dd},{Csv(o.Medicine)},{Csv(o.Dose)},{Csv(o.Route)},{Csv(o.Frequency)}\n");
            }
            return await export.ExportAsync(b.Export, $"Cabinet-patient-list-{NzTime.Today(clock):yyyyMMdd}", [new("cabinet-patients.csv", SecureExportService.Utf8Bom(sb.ToString()))], Me(u), "CabinetProfile");
        }).RequireAuthorization(Permissions.AdcManage);
    }
}
