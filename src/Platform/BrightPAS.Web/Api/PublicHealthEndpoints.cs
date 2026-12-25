using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.PublicHealth;
using BrightPAS.Web.Integration;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Public health, infection control and immunisation (0.64.0, ADR 0081).</summary>
public static class PublicHealthEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/publichealth/notifications/{id:guid}/withdraw and POST /api/publichealth/infections/{id:guid}/clear.</summary>
    public sealed record ReasonBody(string? Reason);
    /// <summary>Request body for POST /api/publichealth/notifications/{id:guid}/acknowledge.</summary>
    public sealed record ReferenceBody(string? Reference);
    /// <summary>Request body for POST /api/publichealth/infections/{id:guid}/isolate.</summary>
    public sealed record PrecautionBody(Precaution Precaution);
    /// <summary>Request body for POST /api/publichealth/infections/{id:guid}/outbreak.</summary>
    public sealed record OutbreakLinkBody(Guid? OutbreakId);
    /// <summary>Request body for POST /api/publichealth/infections/{id:guid}/trace.</summary>
    public sealed record TraceBody(int DaysBefore);
    /// <summary>Request body for POST /api/publichealth/contacts/{id:guid}.</summary>
    public sealed record ContactBody(ContactStatus Status);
    /// <summary>Request body for POST /api/publichealth/conditions/starter.</summary>
    public sealed record CountryBody(string? Country);
    /// <summary>Request body for POST /api/publichealth/register/response.</summary>
    public sealed record TextBody(string? Text);
    /// <summary>Request body for POST /api/publichealth/immunisations/{id:guid}/correct.</summary>
    public sealed record CorrectBody(string? Batch, DateOnly? GivenOn, string? Site);
    /// <summary>Request body for POST /api/publichealth/register/file.</summary>
    public sealed record FileBody(bool IncludeRejected, ExportOptions? Export);
    /// <summary>Request body for POST /api/publichealth/notifications/file.</summary>
    public sealed record ExportBody(ExportOptions? Export);
    /// <summary>Request body for POST /api/publichealth/notifications/from-labs.</summary>
    public sealed record ScanBody(int Days);
    /// <summary>Request body for POST /api/publichealth/notifications/electronic.</summary>
    public sealed record ElectronicBody(string? Format, ExportOptions? Export);

    public static void MapPublicHealthEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/publichealth").RequireModule(PublicHealthModule.Id);
        var notify = Permissions.AnyOf(Permissions.PhNotify, Permissions.PhManage);
        var infection = Permissions.AnyOf(Permissions.PhInfection, Permissions.PhManage);
        var immunise = Permissions.AnyOf(Permissions.PhImmunise, Permissions.PhManage);

        g.MapGet("/meta", async (PublicHealthService ph, ImmunisationService imm, InfectionContacts trace) =>
        {
            var s = await ph.SettingsAsync();
            return Results.Ok(new
            {
                settings = new { s.Authority, s.AuthorityPhone, s.AuthorityEmail, s.Register, s.IsolationAlerts, s.AutoFromLabs, s.ElectronicFormat, s.LabsScannedAt },
                formats = ElectronicReportingService.Formats,
                conditions = await ph.ConditionsAsync(),
                vaccines = await imm.VaccinesAsync(),
                certainties = PublicHealthService.Certainties,
                sentWays = PublicHealthService.SentWays,
                organisms = InfectionService.Organisms,
                sites = ImmunisationService.Sites,
                contactTracing = trace.Available,
            });
        }).RequireAuthorization(Permissions.PhAny);

        // Notifiable diseases
        g.MapGet("/notifications", async (string? view, Guid? patientId, PublicHealthService ph) => Results.Ok(await ph.NotificationsAsync(view ?? "open", patientId))).RequireAuthorization(Permissions.PhAny);
        g.MapPost("/notifications", async (NotificationInput r, ClaimsPrincipal u, PublicHealthService ph) =>
        {
            var (n, errors) = await ph.NotifyAsync(r, Me(u));
            return n is null ? Results.BadRequest(new { errors }) : Results.Ok(new { n.Id, n.Number, n.DueBy });
        }).RequireAuthorization(notify);
        g.MapPost("/notifications/{id:guid}/sent", async (Guid id, SentInput r, ClaimsPrincipal u, PublicHealthService ph) => Errs(await ph.MarkSentAsync(id, r, Me(u)))).RequireAuthorization(notify);
        g.MapPost("/notifications/{id:guid}/acknowledge", async (Guid id, ReferenceBody r, ClaimsPrincipal u, PublicHealthService ph) => Errs(await ph.AcknowledgeAsync(id, r.Reference, Me(u)))).RequireAuthorization(notify);
        g.MapPost("/notifications/{id:guid}/withdraw", async (Guid id, ReasonBody r, ClaimsPrincipal u, PublicHealthService ph) => Errs(await ph.WithdrawAsync(id, r.Reason, Me(u)))).RequireAuthorization(notify);
        g.MapPost("/notifications/file", async (ExportBody r, ClaimsPrincipal u, PublicHealthService ph, TimeProvider clock, SecureExportService export) =>
        {
            var (csv, count) = await ph.NotificationFileAsync(Me(u));
            if (count == 0) return Results.BadRequest(new { errors = new[] { "There are no notifications waiting to be sent." } });
            var name = $"notifications-{NzTime.Today(clock):yyyyMMdd}";
            return await export.ExportAsync(r.Export, name, [new($"{name}.csv", Encoding.UTF8.GetBytes(csv))], Me(u), "PublicHealthNotifications");
        }).RequireAuthorization(notify);

        // Infection control
        // 0.77.0: electronic reporting – draft from lab results, send as HL7 v2 or FHIR
        g.MapPost("/notifications/from-labs", async (ScanBody r, ClaimsPrincipal u, ElectronicReportingService svc, PopulationLinks links, TimeProvider clock) =>
        {
            if (r.Days is < 1 or > 90) return Results.BadRequest(new { errors = new[] { "Look back 1 to 90 days." } });
            return Results.Ok(new { added = await svc.FromLabsAsync(await links.LabFindingsAsync(clock.GetUtcNow().AddDays(-r.Days)), Me(u)) });
        }).RequireAuthorization(notify);
        g.MapPost("/notifications/electronic", async (ElectronicBody r, ClaimsPrincipal u, ElectronicReportingService svc, TimeProvider clock, SecureExportService export) =>
        {
            var (text, ext, count) = await svc.SendAsync(r.Format, "BRIGHTPAS", Me(u));
            if (count == 0) return Results.BadRequest(new { errors = new[] { "There are no notifications waiting to be sent." } });
            var name = $"case-reports-{NzTime.Today(clock):yyyyMMdd}";
            return await export.ExportAsync(r.Export, name, [new($"{name}.{ext}", Encoding.UTF8.GetBytes(text))], Me(u), "PublicHealthElectronic");
        }).RequireAuthorization(notify);

        g.MapGet("/infections", async (string? view, Guid? patientId, InfectionService svc) => Results.Ok(await svc.InfectionsAsync(view ?? "active", patientId))).RequireAuthorization(Permissions.PhAny);
        g.MapGet("/infections/stats", async (InfectionService svc) => Results.Ok(await svc.StatsAsync())).RequireAuthorization(Permissions.PhAny);
        g.MapPost("/infections", async (InfectionInput r, ClaimsPrincipal u, InfectionService svc) =>
        {
            var (i, errors) = await svc.RecordAsync(r, Me(u));
            return i is null ? Results.BadRequest(new { errors }) : Results.Ok(new { i.Id });
        }).RequireAuthorization(infection);
        g.MapPost("/infections/{id:guid}/isolate", async (Guid id, PrecautionBody r, ClaimsPrincipal u, InfectionService svc) => Errs(await svc.IsolateAsync(id, r.Precaution, Me(u)))).RequireAuthorization(infection);
        g.MapPost("/infections/{id:guid}/end-isolation", async (Guid id, ClaimsPrincipal u, InfectionService svc) => Errs(await svc.EndIsolationAsync(id, Me(u)))).RequireAuthorization(infection);
        g.MapPost("/infections/{id:guid}/clear", async (Guid id, ReasonBody r, ClaimsPrincipal u, InfectionService svc) => Errs(await svc.ClearAsync(id, r.Reason, Me(u)))).RequireAuthorization(infection);
        g.MapPost("/infections/{id:guid}/outbreak", async (Guid id, OutbreakLinkBody r, ClaimsPrincipal u, InfectionService svc) => Errs(await svc.LinkToOutbreakAsync(id, r.OutbreakId, Me(u)))).RequireAuthorization(infection);
        g.MapPost("/infections/{id:guid}/trace", async (Guid id, TraceBody r, ClaimsPrincipal u, InfectionContacts trace) =>
        {
            var (added, errors) = await trace.TraceAsync(id, r.DaysBefore, Me(u));
            return errors.Count > 0 ? Results.BadRequest(new { errors }) : Results.Ok(new { added });
        }).RequireAuthorization(infection);
        g.MapGet("/infections/{id:guid}/contacts", async (Guid id, InfectionService svc) => Results.Ok(await svc.ContactsAsync(id))).RequireAuthorization(Permissions.PhAny);
        g.MapGet("/contacts", async (InfectionService svc) => Results.Ok(await svc.ContactsAsync(null))).RequireAuthorization(Permissions.PhAny);
        g.MapPost("/contacts/{id:guid}", async (Guid id, ContactBody r, ClaimsPrincipal u, InfectionService svc) => Errs(await svc.SetContactAsync(id, r.Status, Me(u)))).RequireAuthorization(infection);
        g.MapGet("/outbreaks", async (InfectionService svc) => Results.Ok(await svc.OutbreaksAsync())).RequireAuthorization(Permissions.PhAny);
        g.MapPost("/outbreaks", async (OutbreakInput r, ClaimsPrincipal u, InfectionService svc) =>
        {
            var (o, errors) = await svc.SaveOutbreakAsync(r, Me(u));
            return o is null ? Results.BadRequest(new { errors }) : Results.Ok(new { o.Id });
        }).RequireAuthorization(infection);
        g.MapPost("/outbreaks/{id:guid}/close", async (Guid id, ClaimsPrincipal u, InfectionService svc) => Errs(await svc.CloseOutbreakAsync(id, Me(u)))).RequireAuthorization(infection);

        // Immunisation
        g.MapGet("/immunisations", async (string? view, Guid? patientId, ImmunisationService svc) => Results.Ok(await svc.RecordsAsync(view ?? "all", patientId))).RequireAuthorization(Permissions.PhAny);
        g.MapPost("/immunisations", async (ImmunisationInput r, ClaimsPrincipal u, ImmunisationService svc) =>
        {
            var (x, errors) = await svc.RecordAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(immunise);
        g.MapPost("/immunisations/{id:guid}/correct", async (Guid id, CorrectBody r, ClaimsPrincipal u, ImmunisationService svc) => Errs(await svc.CorrectAsync(id, r.Batch, r.GivenOn, r.Site, Me(u)))).RequireAuthorization(immunise);
        g.MapPost("/register/file", async (FileBody r, ClaimsPrincipal u, ImmunisationService svc, TimeProvider clock, SecureExportService export) =>
        {
            var (csv, count) = await svc.RegisterFileAsync(r.IncludeRejected, Me(u));
            if (count == 0) return Results.BadRequest(new { errors = new[] { "There are no doses waiting to be sent." } });
            var name = $"register-{NzTime.Today(clock):yyyyMMdd}";
            return await export.ExportAsync(r.Export, name, [new($"{name}.csv", Encoding.UTF8.GetBytes(csv))], Me(u), "ImmunisationRegisterFile");
        }).RequireAuthorization(Permissions.PhManage);
        g.MapPost("/register/response", async (TextBody r, ClaimsPrincipal u, ImmunisationService svc) => Results.Ok(await svc.ReadResponseAsync(r.Text ?? "", Me(u)))).RequireAuthorization(Permissions.PhManage);

        // Set-up
        g.MapPut("/settings", async (PhSettingsInput r, ClaimsPrincipal u, PublicHealthService ph) => Errs(await ph.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.PhManage);
        g.MapPost("/conditions", async (ConditionInput r, ClaimsPrincipal u, PublicHealthService ph) =>
        {
            var (c, errors) = await ph.SaveConditionAsync(r, Me(u));
            return c is null ? Results.BadRequest(new { errors }) : Results.Ok(new { c.Id });
        }).RequireAuthorization(Permissions.PhManage);
        g.MapPost("/conditions/starter", async (CountryBody r, ClaimsPrincipal u, PublicHealthService ph) => Results.Ok(new { added = await ph.LoadStarterAsync(r.Country ?? "NZ", Me(u)) })).RequireAuthorization(Permissions.PhManage);
        g.MapPost("/vaccines", async (VaccineInput r, ClaimsPrincipal u, ImmunisationService svc) =>
        {
            var (v, errors) = await svc.SaveVaccineAsync(r, Me(u));
            return v is null ? Results.BadRequest(new { errors }) : Results.Ok(new { v.Id });
        }).RequireAuthorization(Permissions.PhManage);
        g.MapPost("/vaccines/starter", async (ClaimsPrincipal u, ImmunisationService svc) => Results.Ok(new { added = await svc.LoadStarterAsync(Me(u)) })).RequireAuthorization(Permissions.PhManage);
    }
}
