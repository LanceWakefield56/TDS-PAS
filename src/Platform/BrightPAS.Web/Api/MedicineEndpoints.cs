using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Medicine;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Medical specialties 2 (0.71.0, ADR 0088): /api/renal, /api/bloodbank, /api/cardiology and /api/medscores. Each is its own licence.</summary>
public static class MedicineEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/bloodbank/units/{id:guid}/discard.</summary>
    public sealed record ReasonBody(string? Reason);
    /// <summary>Request body for POST /api/cardiology/devices/{id:guid}/checked.</summary>
    public sealed record CheckedBody(DateOnly On);

    public static void MapMedicineEndpoints(this IEndpointRouteBuilder app)
    {
        MapRenal(app);
        MapBloodBank(app);
        MapCardiology(app);
        MapGeneral(app);
    }

    private static void MapRenal(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/renal").RequireModule(RenalModule.Id);
        var any = Permissions.RenAny;
        g.MapGet("/meta", () => Results.Ok(new { modalities = Enum.GetNames<DialysisModality>(), statuses = Enum.GetNames<RenalStatus>(), days = RenalService.Weekdays })).RequireAuthorization(any);
        g.MapGet("/day", async (DateOnly? date, RenalService svc, PatientsDbContext patients, TimeProvider clock) =>
        {
            var day = date ?? NzTime.Today(clock);
            var rows = await svc.DayAsync(day);
            var names = await Names(patients, [.. rows.Select(r => r.Patient.PatientId).Distinct()]);
            return Results.Ok(new
            {
                date = day,
                patients = rows.Select(r => new
                {
                    r.Patient.Id,
                    r.Patient.PatientId,
                    patient = names.GetValueOrDefault(r.Patient.PatientId),
                    modality = r.Patient.Modality.ToString(),
                    r.Patient.Access,
                    r.Patient.DryWeightKg,
                    r.Patient.Shift,
                    r.Patient.Chair,
                    session = r.Session,
                }),
            });
        }).RequireAuthorization(any);
        g.MapGet("/patients", async (RenalService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.AllAsync();
            var names = await Names(patients, [.. rows.Select(r => r.PatientId).Distinct()]);
            return Results.Ok(rows.Select(r => new { r.Id, r.PatientId, patient = names.GetValueOrDefault(r.PatientId), modality = r.Modality.ToString(), r.Access, r.DryWeightKg, r.Days, r.Shift, r.Chair, status = r.Status.ToString() }));
        }).RequireAuthorization(any);
        g.MapGet("/patients/{id:guid}", async (Guid id, RenalService svc) => Results.Ok(new { renal = await svc.ForPatientAsync(id) })).RequireAuthorization(any);
        g.MapPost("/patients", async (RenalInput r, ClaimsPrincipal u, RenalService svc) =>
        {
            var (p, e) = await svc.SaveAsync(r, Me(u));
            return p is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { p.Id });
        }).RequireAuthorization(Permissions.RenWrite);
        g.MapPost("/patients/{id:guid}/sessions", async (Guid id, SessionInput r, ClaimsPrincipal u, RenalService svc) =>
        {
            var (s, e) = await svc.SessionAsync(id, r, Me(u));
            return s is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { s.Id, s.Urr, s.KtV, warnings = s.Warnings });
        }).RequireAuthorization(Permissions.RenWrite);
    }

    private static void MapBloodBank(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/bloodbank").RequireModule(BloodBankModule.Id);
        var any = Permissions.BbAny;
        g.MapGet("/meta", () => Results.Ok(new { products = Enum.GetNames<BloodProduct>(), groups = MedicineMaths.Groups, stages = new[] { "Before", "15 minutes", "Hourly", "End" } })).RequireAuthorization(any);
        g.MapGet("/stock", async (BloodBankService svc, TimeProvider clock) =>
        {
            var soon = NzTime.Today(clock).AddDays(3);
            return Results.Ok((await svc.StockAsync()).Select(x => new { x.Id, x.UnitNumber, product = x.Product.ToString(), x.BloodGroup, x.Expires, status = x.Status.ToString(), expiringSoon = x.Expires <= soon }));
        }).RequireAuthorization(any);
        g.MapGet("/active", async (BloodBankService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.ActiveAsync();
            var names = await Names(patients, [.. rows.Select(t => t.PatientId).Distinct()]);
            return Results.Ok(rows.Select(t => new { transfusion = t, patient = names.GetValueOrDefault(t.PatientId) }));
        }).RequireAuthorization(any);
        g.MapGet("/patients/{id:guid}", async (Guid id, BloodBankService svc) =>
        {
            var (group, warning) = await svc.CurrentGroupAsync(id);
            return Results.Ok(new { group, warning, transfusions = await svc.ForPatientAsync(id) });
        }).RequireAuthorization(any);
        g.MapGet("/patients/{id:guid}/compatible", async (Guid id, BloodProduct product, BloodBankService svc) =>
        {
            var (units, problem) = await svc.CompatibleAsync(id, product);
            return Results.Ok(new { problem, units = units.Select(x => new { x.Id, x.UnitNumber, product = x.Product.ToString(), x.BloodGroup, x.Expires }) });
        }).RequireAuthorization(Permissions.BbLab);
        g.MapPost("/groups", async (GroupInput r, ClaimsPrincipal u, BloodBankService svc) =>
        {
            var (x, e) = await svc.GroupAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id, x.ValidUntil });
        }).RequireAuthorization(Permissions.BbLab);
        g.MapPost("/units", async (UnitInput r, ClaimsPrincipal u, BloodBankService svc) =>
        {
            var (x, e) = await svc.ReceiveAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.BbLab);
        g.MapPost("/units/{id:guid}/discard", async (Guid id, ReasonBody b, ClaimsPrincipal u, BloodBankService svc) => Done(await svc.DiscardAsync(id, b.Reason ?? "", Me(u)))).RequireAuthorization(Permissions.BbLab);
        g.MapPost("/issue", async (IssueInput r, ClaimsPrincipal u, BloodBankService svc) =>
        {
            var (x, e) = await svc.IssueAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id, x.UnitNumber });
        }).RequireAuthorization(Permissions.BbLab);
        g.MapPost("/transfusions/{id:guid}/start", async (Guid id, CheckInput r, ClaimsPrincipal u, BloodBankService svc) => Done(await svc.StartAsync(id, r, Me(u)))).RequireAuthorization(Permissions.BbTransfuse);
        g.MapPost("/transfusions/{id:guid}/observations", async (Guid id, ObsInput r, ClaimsPrincipal u, BloodBankService svc) =>
        {
            var (o, e) = await svc.ObserveAsync(id, r, Me(u));
            return o is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { o.Id, warnings = o.Warnings });
        }).RequireAuthorization(Permissions.BbTransfuse);
        g.MapPost("/transfusions/{id:guid}/finish", async (Guid id, FinishInput r, ClaimsPrincipal u, BloodBankService svc) => Done(await svc.FinishAsync(id, r, Me(u)))).RequireAuthorization(Permissions.BbTransfuse);
    }

    private static void MapCardiology(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/cardiology").RequireModule(CardiologyModule.Id);
        var any = Permissions.CardAny;
        g.MapGet("/meta", () => Results.Ok(new { kinds = Enum.GetNames<CardTestKind>(), scores = CardiologyService.ScoreKinds })).RequireAuthorization(any);
        g.MapGet("/recent", async (CardiologyService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.RecentAsync(30);
            var names = await Names(patients, [.. rows.Select(p => p.PatientId).Distinct()]);
            return Results.Ok(rows.Select(p => new { procedure = p, patient = names.GetValueOrDefault(p.PatientId) }));
        }).RequireAuthorization(any);
        g.MapGet("/devices/due", async (CardiologyService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.DevicesDueAsync(30);
            var names = await Names(patients, [.. rows.Select(d => d.PatientId).Distinct()]);
            return Results.Ok(rows.Select(d => new { device = d, patient = names.GetValueOrDefault(d.PatientId) }));
        }).RequireAuthorization(any);
        g.MapGet("/patients/{id:guid}", async (Guid id, CardiologyService svc) =>
        {
            var (procedures, devices, scores) = await svc.ForPatientAsync(id);
            return Results.Ok(new { procedures, devices, scores });
        }).RequireAuthorization(any);
        g.MapPost("/procedures", async (ProcedureInput r, ClaimsPrincipal u, CardiologyService svc) =>
        {
            var (p, e) = await svc.ProcedureAsync(r, Me(u));
            return p is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { p.Id, warnings = p.Warnings });
        }).RequireAuthorization(Permissions.CardWrite);
        g.MapPost("/devices", async (DeviceInput r, ClaimsPrincipal u, CardiologyService svc) =>
        {
            var (d, e) = await svc.DeviceAsync(r, Me(u));
            return d is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { d.Id, d.NextCheck });
        }).RequireAuthorization(Permissions.CardWrite);
        g.MapPost("/devices/{id:guid}/checked", async (Guid id, CheckedBody b, ClaimsPrincipal u, CardiologyService svc) => Done(await svc.CheckedAsync(id, b.On, Me(u)))).RequireAuthorization(Permissions.CardWrite);
        g.MapPost("/scores", async (ScoreInput r, ClaimsPrincipal u, CardiologyService svc) =>
        {
            var (s, e) = await svc.ScoreAsync(r, Me(u));
            return s is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { s.Id, s.Kind, s.Score, s.Advice });
        }).RequireAuthorization(Permissions.CardWrite);
    }

    private static void MapGeneral(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/medscores").RequireModule(GeneralMedicineModule.Id);
        g.MapGet("/meta", () => Results.Ok(new { kinds = MedicineScoreService.Kinds })).RequireAuthorization(Permissions.MedAny);
        g.MapGet("/patients/{id:guid}", async (Guid id, MedicineScoreService svc) => Results.Ok(await svc.ForPatientAsync(id))).RequireAuthorization(Permissions.MedAny);
        g.MapPost("/scores", async (ScoreInput r, ClaimsPrincipal u, MedicineScoreService svc) =>
        {
            var (s, e) = await svc.ScoreAsync(r, Me(u));
            return s is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { s.Id, s.Kind, s.Value, s.Result, s.Advice });
        }).RequireAuthorization(Permissions.MedScore);
    }

    private static async Task<Dictionary<Guid, string>> Names(PatientsDbContext patients, List<Guid> ids) =>
        await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}");
}
