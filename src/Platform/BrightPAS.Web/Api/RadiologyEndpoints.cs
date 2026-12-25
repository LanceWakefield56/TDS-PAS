using System.Security.Claims;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Radiology;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Api;

/// <summary>Radiology (RIS) (0.58.0, ADR 0075): orders, vetting, booking, arrival, examination, report, addendum, figures, rooms, examinations, settings.</summary>
public static class RadiologyEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Err(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/radiology/orders/{id:guid}/vet.</summary>
    public sealed record VetBody(bool Approve, string? Text);
    /// <summary>Request body for POST /api/radiology/orders/{id:guid}/addendum and POST /api/radiology/orders/{id:guid}/cancel.</summary>
    public sealed record TextBody(string? Text);

    public static void MapRadiologyEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/radiology").RequireModule(RadiologyModule.Id);
        var book = Permissions.AnyOf(Permissions.RisBook, Permissions.RisManage);
        var cancel = Permissions.AnyOf(Permissions.RisRequest, Permissions.RisBook, Permissions.RisManage);

        g.MapGet("/meta", async (RadiologyService svc) =>
        {
            var s = await svc.SettingsAsync();
            return Results.Ok(new
            {
                exams = (await svc.ExamsAsync()).Where(e => e.IsActive).Select(e => new { e.Id, e.Code, e.Name, e.Modality, e.BodyPart, e.Minutes, e.UsesContrast }),
                rooms = (await svc.RoomsAsync()).Where(r => r.IsActive).Select(r => new { r.Id, r.Code, r.Name, r.Modality }),
                modalities = RadiologyService.Modalities,
                priorities = Enum.GetNames<Priority>(),
                sources = Enum.GetNames<OrderSource>(),
                requireVetting = s.RequireVetting,
            });
        }).RequireAuthorization(Permissions.RisAny);
        g.MapGet("/orders", async (string? view, DateOnly? date, RadiologyService svc) => Results.Ok(await svc.ListAsync(view, date))).RequireAuthorization(Permissions.RisAny);
        g.MapGet("/orders/{id:guid}", async (Guid id, RadiologyService svc) => await svc.RowAsync(id) is { } r ? Results.Ok(r) : Results.NotFound()).RequireAuthorization(Permissions.RisAny);
        g.MapGet("/patient/{patientId:guid}", async (Guid patientId, RadiologyService svc) => Results.Ok(await svc.ForPatientAsync(patientId))).RequireAuthorization(Permissions.RisAny);
        g.MapGet("/stats", async (DateOnly? from, DateOnly? to, RadiologyService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            var start = from ?? end.AddDays(-29);
            return start > end || end.DayNumber - start.DayNumber > 366 ? Results.BadRequest(new { errors = new[] { "Choose a period of up to a year." } }) : Results.Ok(await svc.StatsAsync(start, end));
        }).RequireAuthorization(Permissions.RisAny);

        g.MapPost("/orders", async (OrderInput r, ClaimsPrincipal u, RadiologyService svc) =>
        {
            var (o, errors) = await svc.OrderAsync(r, Me(u));
            return o is null ? Results.BadRequest(new { errors }) : Results.Ok(new { o.Id, o.Number });
        }).RequireAuthorization(Permissions.AnyOf(Permissions.RisRequest, Permissions.RisBook, Permissions.RisManage));
        g.MapPost("/orders/{id:guid}/vet", async (Guid id, VetBody r, ClaimsPrincipal u, RadiologyService svc) => Err(await svc.VetAsync(id, r.Approve, r.Text, Me(u)))).RequireAuthorization(Permissions.RisReport);
        g.MapPost("/orders/{id:guid}/book", async (Guid id, BookInput r, ClaimsPrincipal u, RadiologyService svc, RisPacsLink link) =>
        {
            if (await svc.BookAsync(id, r, Me(u)) is { } e) return Err(e);
            return Results.Ok(new { imagingAccession = await link.AfterBookedAsync(id, Me(u)) });
        }).RequireAuthorization(book);
        g.MapPost("/orders/{id:guid}/arrive", async (Guid id, ClaimsPrincipal u, RadiologyService svc) => Err(await svc.ArriveAsync(id, Me(u)))).RequireAuthorization(Permissions.AnyOf(Permissions.RisBook, Permissions.RisPerform, Permissions.RisManage));
        g.MapPost("/orders/{id:guid}/perform", async (Guid id, PerformInput r, ClaimsPrincipal u, RadiologyService svc) => Err(await svc.PerformAsync(id, r, Me(u)))).RequireAuthorization(Permissions.RisPerform);
        g.MapPost("/orders/{id:guid}/report", async (Guid id, ReportInput r, ClaimsPrincipal u, RadiologyService svc) => Err(await svc.ReportAsync(id, r, Me(u)))).RequireAuthorization(Permissions.RisReport);
        g.MapPost("/orders/{id:guid}/addendum", async (Guid id, TextBody r, ClaimsPrincipal u, RadiologyService svc) => Err(await svc.AddendumAsync(id, r.Text, Me(u)))).RequireAuthorization(Permissions.RisReport);
        g.MapPost("/orders/{id:guid}/cancel", async (Guid id, TextBody r, ClaimsPrincipal u, RadiologyService svc) => Err(await svc.CancelAsync(id, r.Text, Me(u)))).RequireAuthorization(cancel);

        g.MapGet("/rooms", async (RadiologyService svc) => Results.Ok(await svc.RoomsAsync())).RequireAuthorization(Permissions.RisManage);
        g.MapPost("/rooms", async (RoomInput r, ClaimsPrincipal u, RadiologyService svc) =>
        {
            var (x, errors) = await svc.SaveRoomAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.RisManage);
        g.MapGet("/exams", async (RadiologyService svc) => Results.Ok(await svc.ExamsAsync())).RequireAuthorization(Permissions.RisManage);
        g.MapPost("/exams", async (ExamInput r, ClaimsPrincipal u, RadiologyService svc) =>
        {
            var (x, errors) = await svc.SaveExamAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.RisManage);
        g.MapGet("/settings", async (RadiologyService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.RisManage);
        g.MapPut("/settings", async (RisSettingsInput r, ClaimsPrincipal u, RadiologyService svc) => Errs(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.RisManage);
    }
}
