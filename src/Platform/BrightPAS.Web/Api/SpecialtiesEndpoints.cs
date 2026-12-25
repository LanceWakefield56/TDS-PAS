using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Specialties;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Medical specialties 1 (0.70.0, ADR 0087): /api/maternity, /api/icu, /api/oncology and /api/mentalhealth. Each is its own licence.</summary>
public static class SpecialtiesEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Done(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/maternity/pregnancies/{id:guid}/end, POST /api/oncology/plans/{id:guid}/stop and others.</summary>
    public sealed record ReasonBody(string? Reason);
    /// <summary>Request body for POST /api/icu/stays/{id:guid}/discharge.</summary>
    public sealed record DischargeBody(bool Died, string? Destination);

    public static void MapSpecialtiesEndpoints(this IEndpointRouteBuilder app)
    {
        MapMaternity(app);
        MapIcu(app);
        MapOncology(app);
        MapMentalHealth(app);
    }

    private static void MapMaternity(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/maternity").RequireModule(MaternityModule.Id);
        var any = Permissions.MatAny;
        g.MapGet("/meta", () => Results.Ok(new { modes = Enum.GetNames<BirthMode>(), statuses = Enum.GetNames<PregnancyStatus>() })).RequireAuthorization(any);
        g.MapGet("/caseload", async (MaternityService svc, PatientsDbContext patients, TimeProvider clock) =>
        {
            var rows = await svc.CaseloadAsync();
            var names = await Names(patients, [.. rows.Select(p => p.PatientId).Distinct()]);
            var today = NzTime.Today(clock);
            return Results.Ok(rows.Select(p =>
            {
                var last = p.Visits.OrderByDescending(v => v.Date).FirstOrDefault();
                return new
                {
                    p.Id,
                    p.PatientId,
                    patient = names.GetValueOrDefault(p.PatientId),
                    p.DueDate,
                    gestation = ClinicalMaths.Gestation(ClinicalMaths.GestationDays(p.DueDate, today)),
                    p.Gravida,
                    p.Parity,
                    p.Carer,
                    p.RiskFactors,
                    lastVisit = last?.Date,
                    warnings = last?.Warnings,
                };
            }));
        }).RequireAuthorization(any);
        g.MapGet("/births", async (DateOnly? from, DateOnly? to, MaternityService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            return Results.Ok(await svc.BirthsAsync(from ?? end.AddDays(-30), end));
        }).RequireAuthorization(any);
        g.MapGet("/patients/{id:guid}", async (Guid id, MaternityService svc, TimeProvider clock) =>
        {
            var today = NzTime.Today(clock);
            return Results.Ok((await svc.ForPatientAsync(id)).Select(p => new
            {
                pregnancy = p,
                gestation = p.Status == PregnancyStatus.Antenatal ? ClinicalMaths.Gestation(ClinicalMaths.GestationDays(p.DueDate, today)) : null,
            }));
        }).RequireAuthorization(any);
        g.MapPost("/pregnancies", async (PregnancyInput r, ClaimsPrincipal u, MaternityService svc) =>
        {
            var (p, e) = await svc.StartAsync(r, Me(u));
            return p is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { p.Id, p.DueDate });
        }).RequireAuthorization(Permissions.MatWrite);
        g.MapPost("/pregnancies/{id:guid}/visits", async (Guid id, VisitInput r, ClaimsPrincipal u, MaternityService svc) =>
        {
            var (v, e) = await svc.VisitAsync(id, r, Me(u));
            return v is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { v.Id, gestation = ClinicalMaths.Gestation(v.GestationDays), v.Warnings });
        }).RequireAuthorization(Permissions.MatWrite);
        g.MapPost("/pregnancies/{id:guid}/births", async (Guid id, BirthInput r, ClaimsPrincipal u, MaternityService svc) =>
        {
            var (b, e) = await svc.BirthAsync(id, r, Me(u));
            return b is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { b.Id, gestation = ClinicalMaths.Gestation(b.GestationDays), b.Warnings });
        }).RequireAuthorization(Permissions.MatWrite);
        g.MapPost("/pregnancies/{id:guid}/end", async (Guid id, ReasonBody b, ClaimsPrincipal u, MaternityService svc) => Done(await svc.EndAsync(id, b.Reason, Me(u)))).RequireAuthorization(Permissions.MatWrite);
    }

    private static void MapIcu(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/icu").RequireModule(IcuModule.Id);
        var any = Permissions.IcuAny;
        g.MapGet("/meta", () => Results.Ok(new
        {
            vasopressors = new[] { "None", "Dopamine ≤5 or dobutamine", "Dopamine >5 or (nor)adrenaline ≤0.1", "Dopamine >15 or (nor)adrenaline >0.1" },
        })).RequireAuthorization(any);
        g.MapGet("/board", async (IcuService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.BoardAsync();
            var names = await Names(patients, [.. rows.Select(x => x.Stay.PatientId).Distinct()]);
            return Results.Ok(rows.Select(x => new
            {
                x.Stay.Id,
                x.Stay.PatientId,
                patient = names.GetValueOrDefault(x.Stay.PatientId),
                x.Stay.Bed,
                x.Stay.Reason,
                x.Stay.AdmittedAt,
                sofa = x.Latest?.Total,
                sofaDay = x.Latest?.Day,
                previous = x.Previous,
                ventilated = x.Latest?.Ventilated,
                balanceToday = x.BalanceToday,
            }));
        }).RequireAuthorization(any);
        g.MapGet("/patients/{id:guid}", async (Guid id, IcuService svc) => Results.Ok(await svc.ForPatientAsync(id))).RequireAuthorization(any);
        g.MapPost("/stays", async (IcuAdmitInput r, ClaimsPrincipal u, IcuService svc) =>
        {
            var (s, e) = await svc.AdmitAsync(r, Me(u));
            return s is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { s.Id });
        }).RequireAuthorization(Permissions.IcuWrite);
        g.MapPost("/stays/{id:guid}/scores", async (Guid id, SofaInput r, ClaimsPrincipal u, IcuService svc) =>
        {
            var (s, e) = await svc.ScoreAsync(id, r, Me(u));
            return s is null ? Results.BadRequest(new { errors = e }) : Results.Ok(s);
        }).RequireAuthorization(Permissions.IcuWrite);
        g.MapPost("/stays/{id:guid}/fluids", async (Guid id, FluidInput r, ClaimsPrincipal u, IcuService svc) => Done(await svc.FluidAsync(id, r, Me(u)))).RequireAuthorization(Permissions.IcuWrite);
        g.MapPost("/stays/{id:guid}/discharge", async (Guid id, DischargeBody b, ClaimsPrincipal u, IcuService svc) => Done(await svc.DischargeAsync(id, b.Died, b.Destination, Me(u)))).RequireAuthorization(Permissions.IcuWrite);
    }

    private static void MapOncology(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/oncology").RequireModule(OncologyModule.Id);
        var any = Permissions.OncAny;
        g.MapGet("/meta", () => Results.Ok(new { cycleStatuses = Enum.GetNames<CycleStatus>(), bsaCap = 2.2m })).RequireAuthorization(any);
        g.MapGet("/regimens", async (bool? all, OncologyService svc) => Results.Ok(await svc.RegimensAsync(all != true))).RequireAuthorization(any);
        g.MapPost("/regimens", async (RegimenInput r, ClaimsPrincipal u, OncologyService svc) =>
        {
            var (x, e) = await svc.SaveRegimenAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.OncManage);
        g.MapGet("/due", async (OncologyService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.DueAsync();
            var names = await Names(patients, [.. rows.Select(x => x.Plan.PatientId).Distinct()]);
            return Results.Ok(rows.Select(x => new
            {
                planId = x.Plan.Id,
                x.Plan.PatientId,
                patient = names.GetValueOrDefault(x.Plan.PatientId),
                regimen = x.Plan.RegimenName,
                cycle = x.Next,
                of = x.Plan.Cycles,
                due = x.Due,
                approved = x.Plan.ApprovedBy != null,
            }));
        }).RequireAuthorization(any);
        g.MapGet("/patients/{id:guid}", async (Guid id, OncologyService svc) =>
        {
            var plans = await svc.ForPatientAsync(id);
            var regimens = (await svc.RegimensAsync(false)).ToDictionary(r => r.Id);
            return Results.Ok(new
            {
                plans = plans.Select(p => new
                {
                    plan = p,
                    doses = regimens.TryGetValue(p.RegimenId, out var reg)
                        ? reg.Drugs.OrderBy(d => d.Sort).Select(d => new { d.Drug, d.Dose, d.PerSquareMetre, d.Route, d.Days, calculated = ClinicalMaths.Dose(d.Dose, d.PerSquareMetre, p.BodySurfaceArea) })
                        : [],
                }),
                mdts = await svc.MdtsAsync(id),
            });
        }).RequireAuthorization(any);
        g.MapPost("/plans", async (PlanInput r, ClaimsPrincipal u, OncologyService svc) =>
        {
            var (p, e) = await svc.PlanAsync(r, Me(u));
            return p is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { p.Id, p.BodySurfaceArea });
        }).RequireAuthorization(Permissions.OncPrescribe);
        g.MapPost("/plans/{id:guid}/approve", async (Guid id, ClaimsPrincipal u, OncologyService svc) => Done(await svc.ApproveAsync(id, Me(u)))).RequireAuthorization(Permissions.OncPrescribe);
        g.MapPost("/plans/{id:guid}/cycles", async (Guid id, CycleInput r, ClaimsPrincipal u, OncologyService svc) => Done(await svc.CycleAsync(id, r, Me(u)))).RequireAuthorization(Permissions.OncGive);
        g.MapPost("/plans/{id:guid}/stop", async (Guid id, ReasonBody b, ClaimsPrincipal u, OncologyService svc) => Done(await svc.StopAsync(id, b.Reason, Me(u)))).RequireAuthorization(Permissions.OncPrescribe);
        g.MapGet("/mdts", async (OncologyService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.MdtsAsync(null);
            var names = await Names(patients, [.. rows.Select(m => m.PatientId).Distinct()]);
            return Results.Ok(rows.Select(m => new { m.Id, m.PatientId, patient = names.GetValueOrDefault(m.PatientId), m.Date, m.Tumour, m.Question, m.Outcome, m.Attendees }));
        }).RequireAuthorization(any);
        g.MapPost("/mdts", async (MdtInput r, ClaimsPrincipal u, OncologyService svc) =>
        {
            var (m, e) = await svc.MdtAsync(r, Me(u));
            return m is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { m.Id });
        }).RequireAuthorization(Permissions.OncPrescribe);
    }

    private static void MapMentalHealth(IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/mentalhealth").RequireModule(MentalHealthModule.Id);
        var any = Permissions.MhAny;
        g.MapGet("/meta", () => Results.Ok(new
        {
            observations = Enum.GetNames<ObservationLevel>(),
            riskLevels = MentalHealthService.RiskLevels,
            legalStatuses = MentalHealthService.LegalStatuses,
            honos = ClinicalMaths.HonosItems,
        })).RequireAuthorization(any);
        g.MapGet("/caseload", async (MentalHealthService svc, PatientsDbContext patients) =>
        {
            var rows = await svc.CaseloadAsync();
            var names = await Names(patients, [.. rows.Select(x => x.Episode.PatientId).Distinct()]);
            return Results.Ok(rows.Select(x => new
            {
                x.Episode.Id,
                x.Episode.PatientId,
                patient = names.GetValueOrDefault(x.Episode.PatientId),
                x.Episode.Team,
                x.Episode.LegalStatus,
                x.Episode.LegalReviewDue,
                observation = x.Episode.Observation.ToString(),
                x.Episode.KeyWorker,
                onLeave = x.Episode.Leave.Any(l => l.ReturnedAt == null),
                due = x.Due,
            }));
        }).RequireAuthorization(any);
        g.MapGet("/patients/{id:guid}", async (Guid id, MentalHealthService svc) => Results.Ok(await svc.ForPatientAsync(id))).RequireAuthorization(any);
        g.MapPost("/episodes", async (EpisodeInput r, ClaimsPrincipal u, MentalHealthService svc) =>
        {
            var (ep, e) = await svc.OpenAsync(r, Me(u));
            return ep is null ? Results.BadRequest(new { errors = e }) : Results.Ok(new { ep.Id });
        }).RequireAuthorization(Permissions.MhWrite);
        g.MapPut("/episodes/{id:guid}", async (Guid id, EpisodeUpdate r, ClaimsPrincipal u, MentalHealthService svc) => Done(await svc.UpdateAsync(id, r, Me(u)))).RequireAuthorization(Permissions.MhWrite);
        g.MapPost("/episodes/{id:guid}/risk", async (Guid id, RiskInput r, ClaimsPrincipal u, MentalHealthService svc) => Done(await svc.RiskAsync(id, r, Me(u)))).RequireAuthorization(Permissions.MhWrite);
        g.MapPost("/episodes/{id:guid}/honos", async (Guid id, HonosInput r, ClaimsPrincipal u, MentalHealthService svc) =>
        {
            var (total, e) = await svc.HonosAsync(id, r, Me(u));
            return e.Count > 0 ? Results.BadRequest(new { errors = e }) : Results.Ok(new { total });
        }).RequireAuthorization(Permissions.MhWrite);
        g.MapPost("/episodes/{id:guid}/leave", async (Guid id, LeaveInput r, ClaimsPrincipal u, MentalHealthService svc) => Done(await svc.LeaveAsync(id, r, Me(u)))).RequireAuthorization(Permissions.MhWrite);
        g.MapPost("/leave/{id:guid}/return", async (Guid id, ReasonBody b, ClaimsPrincipal u, MentalHealthService svc) => Done(await svc.ReturnAsync(id, b.Reason, Me(u)))).RequireAuthorization(Permissions.MhWrite);
        g.MapPost("/episodes/{id:guid}/close", async (Guid id, ReasonBody b, ClaimsPrincipal u, MentalHealthService svc) => Done(await svc.CloseAsync(id, b.Reason, Me(u)))).RequireAuthorization(Permissions.MhWrite);
    }

    private static async Task<Dictionary<Guid, string>> Names(PatientsDbContext patients, List<Guid> ids) =>
        await patients.Patients.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => $"{p.FamilyName.ToUpperInvariant()}, {p.GivenNames}");
}
