using System.Security.Claims;
using System.Text;
using BrightPAS.Core;
using BrightPAS.Identity;
using BrightPAS.Modules.Revenue;
using BrightPAS.Web.Licensing;
using BrightPAS.Web.Security;

namespace BrightPAS.Web.Api;

/// <summary>Revenue cycle (0.60.0, ADR 0077): charges, claims, claim files, remittances, denials, figures, payers, fees, settings.</summary>
public static class RevenueEndpoints
{
    private static string Me(ClaimsPrincipal u) => u.Identity!.Name!;
    private static IResult Err(string? e) => e is null ? Results.Ok() : Results.BadRequest(new { errors = new[] { e } });
    private static IResult Errs(IReadOnlyList<string> e) => e.Count == 0 ? Results.Ok() : Results.BadRequest(new { errors = e });

    /// <summary>Request body for POST /api/revenue/remittance and POST /api/revenue/claims/{id:guid}/appeal.</summary>
    public sealed record TextBody(string? Text);
    /// <summary>Request body for POST /api/revenue/claims/make.</summary>
    public sealed record MakeBody(Guid? PayerId);
    /// <summary>Request body for POST /api/revenue/claims/{id:guid}/close.</summary>
    public sealed record CloseBody(bool PatientPays, string? Reason);

    public static void MapRevenueEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/revenue").RequireModule(RevenueModule.Id);

        g.MapGet("/meta", async (RevenueService svc) => Results.Ok(new
        {
            payers = (await svc.PayersAsync()).Where(p => p.IsActive).Select(p => new { p.Id, p.Code, p.Name, p.Country, kind = p.Kind.ToString(), format = p.Format.ToString(), p.TimelyFilingDays, p.MemberIsNationalId }),
            fees = (await svc.FeesAsync()).Where(f => f.IsActive).Select(f => new { f.Id, f.Country, f.CodeSystem, f.Code, f.Description, f.Amount, f.Currency }),
            countries = RevenueService.Countries,
            codeSystems = RevenueService.CodeSystems,
            kinds = Enum.GetNames<PayerKind>(),
            formats = Enum.GetNames<ClaimFormat>(),
            currencies = Regional.Currencies.Keys.Order(StringComparer.Ordinal),
            country = Regional.CountryCode,
        })).RequireAuthorization(Permissions.RcmAny);
        g.MapGet("/charges", async (bool? open, Guid? patientId, RevenueService svc) => Results.Ok(await svc.ChargesAsync(open ?? true, patientId))).RequireAuthorization(Permissions.RcmAny);
        g.MapGet("/claims", async (string? view, Guid? patientId, RevenueService svc) => Results.Ok(await svc.ClaimsAsync(view, patientId))).RequireAuthorization(Permissions.RcmAny);
        g.MapGet("/batches", async (RevenueService svc) => Results.Ok(await svc.BatchesAsync())).RequireAuthorization(Permissions.RcmClaim);
        g.MapGet("/stats", async (DateOnly? from, DateOnly? to, RevenueService svc, TimeProvider clock) =>
        {
            var end = to ?? NzTime.Today(clock);
            var start = from ?? end.AddDays(-89);
            return start > end || end.DayNumber - start.DayNumber > 366 ? Results.BadRequest(new { errors = new[] { "Choose a period of up to a year." } }) : Results.Ok(await svc.StatsAsync(start, end));
        }).RequireAuthorization(Permissions.RcmAny);

        g.MapPost("/charges", async (ChargeInput r, ClaimsPrincipal u, RevenueService svc) =>
        {
            var (c, errors) = await svc.AddChargeAsync(r, Me(u));
            return c is null ? Results.BadRequest(new { errors }) : Results.Ok(new { c.Id });
        }).RequireAuthorization(Permissions.AnyOf(Permissions.RcmCharge, Permissions.RcmClaim));
        g.MapPost("/charges/{id:guid}/remove", async (Guid id, ClaimsPrincipal u, RevenueService svc) => Err(await svc.RemoveChargeAsync(id, Me(u)))).RequireAuthorization(Permissions.AnyOf(Permissions.RcmCharge, Permissions.RcmClaim));
        g.MapPost("/claims/make", async (MakeBody r, ClaimsPrincipal u, RevenueService svc) => Results.Ok(new { made = await svc.MakeClaimsAsync(r.PayerId, Me(u)) })).RequireAuthorization(Permissions.RcmClaim);
        g.MapPost("/payers/{id:guid}/submit", async (Guid id, ClaimsPrincipal u, RevenueService svc) => Results.Ok(await svc.SubmitAsync(id, Me(u)))).RequireAuthorization(Permissions.RcmClaim);
        g.MapPost("/batches/{id:guid}/download", async (Guid id, CodingEndpoints.DownloadRequest r, ClaimsPrincipal u, RevenueService svc, SecureExportService export) =>
        {
            var b = await svc.BatchFileAsync(id);
            return b is null ? Results.NotFound() : await export.ExportAsync(r.Export, Path.GetFileNameWithoutExtension(b.FileName), [new(b.FileName, Encoding.UTF8.GetBytes(b.Content))], Me(u), "RevenueClaimFile");
        }).RequireAuthorization(Permissions.RcmClaim);
        g.MapPost("/remittance", async (TextBody r, ClaimsPrincipal u, RevenueService svc) => Results.Ok(await svc.RemittanceAsync(r.Text, Me(u)))).RequireAuthorization(Permissions.RcmClaim);
        g.MapPost("/claims/{id:guid}/resubmit", async (Guid id, ResubmitInput r, ClaimsPrincipal u, RevenueService svc) => Err(await svc.ResubmitAsync(id, r, Me(u)))).RequireAuthorization(Permissions.RcmClaim);
        g.MapPost("/claims/{id:guid}/appeal", async (Guid id, TextBody r, ClaimsPrincipal u, RevenueService svc) => Err(await svc.AppealAsync(id, r.Text, Me(u)))).RequireAuthorization(Permissions.RcmClaim);
        g.MapPost("/claims/{id:guid}/close", async (Guid id, CloseBody r, ClaimsPrincipal u, RevenueService svc) => Err(await svc.CloseAsync(id, r.PatientPays, r.Reason, Me(u)))).RequireAuthorization(Permissions.RcmClaim);

        g.MapGet("/payers", async (RevenueService svc) => Results.Ok(await svc.PayersAsync())).RequireAuthorization(Permissions.RcmManage);
        g.MapPost("/payers", async (PayerInput r, ClaimsPrincipal u, RevenueService svc) =>
        {
            var (x, errors) = await svc.SavePayerAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.RcmManage);
        g.MapGet("/fees", async (RevenueService svc) => Results.Ok(await svc.FeesAsync())).RequireAuthorization(Permissions.RcmManage);
        g.MapPost("/fees", async (FeeInput r, ClaimsPrincipal u, RevenueService svc) =>
        {
            var (x, errors) = await svc.SaveFeeAsync(r, Me(u));
            return x is null ? Results.BadRequest(new { errors }) : Results.Ok(new { x.Id });
        }).RequireAuthorization(Permissions.RcmManage);
        g.MapGet("/settings", async (RevenueService svc) => Results.Ok(await svc.SettingsAsync())).RequireAuthorization(Permissions.RcmManage);
        g.MapPut("/settings", async (RcmSettingsInput r, ClaimsPrincipal u, RevenueService svc) => Errs(await svc.SaveSettingsAsync(r, Me(u)))).RequireAuthorization(Permissions.RcmManage);
    }
}
