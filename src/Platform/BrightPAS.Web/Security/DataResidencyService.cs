using System.Security.Claims;
using BrightPAS.Core;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using BrightPAS.Web.Licensing;

namespace BrightPAS.Web.Security;

/// <summary>One place BrightPAS sends information to, for the data residency register.</summary>
public sealed record OutsideConnection(string Name, string Where, string WhatIsSent, string Location, bool On);

/// <summary>
/// 0.48.0 (ADR 0065): Administration › Data residency – every outside connection that is switched on, what it sends and where it
/// goes, and the "keep patient information in this country" switch (DataResidency.Strict) that turns cloud services off.
/// </summary>
public sealed class DataResidencyService(IServiceProvider services, SettingsService settings, LicenceCache licence, IConfiguration config)
{
    private bool Licensed(string module) => licence.Status.AccessTo(module) != BrightPAS.Licensing.ModuleAccess.None;
    private static string Host(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.Host : (url ?? "—");

    public async Task<bool> StrictAsync(CancellationToken ct = default) => await settings.GetAsync(DataResidency.StrictKey, ct) == "on";

    public async Task SetStrictAsync(bool strict, string user, CancellationToken ct = default)
    {
        await settings.SetAsync(DataResidency.StrictKey, strict ? "on" : "off", user, ct);
        DataResidency.Strict = strict;
    }

    /// <summary>Lists every outside service in use and the country it is in.</summary>
    public async Task<IReadOnlyList<OutsideConnection>> ConnectionsAsync(CancellationToken ct = default)
    {
        var list = new List<OutsideConnection>();
        var country = Regional.CountryOf(Regional.CountryCode).Name;
        var db = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(config.GetConnectionString("Pas") ?? "").DataSource;
        list.Add(new("Database (all patient information)", string.IsNullOrEmpty(db) ? "—" : db, "Everything", $"Your SQL Server – in {country} if your servers are", true));
        async Task Try(Func<Task> f) { try { await f(); } catch (Exception e) when (e is InvalidOperationException or Microsoft.Data.SqlClient.SqlException or Microsoft.EntityFrameworkCore.DbUpdateException) { /* module tables not installed */ } }

        if (Licensed(BrightPAS.Modules.Messaging.MessagingModule.Id))
            await Try(async () =>
            {
                var ai = await services.GetRequiredService<BrightPAS.Modules.Messaging.AiAssistService>().SettingsAsync(ct);
                list.Add(new("AI troubleshooting assistant", Host(ai.Endpoint), "De-identified interface errors and settings (no patient values)", "Cloud – usually outside the country", ai.Enabled));
            });
        if (Licensed(BrightPAS.Modules.Scribe.ScribeModule.Id))
            await Try(async () =>
            {
                var s = await services.GetRequiredService<BrightPAS.Modules.Scribe.ScribeService>().SettingsAsync(ct);
                if (s.Speech != BrightPAS.Modules.Scribe.SpeechMode.Off)
                    list.Add(new("Scribe speech-to-text", Host(s.SpeechUrl), "Consultation audio", s.Speech == BrightPAS.Modules.Scribe.SpeechMode.Cloud ? "Cloud – check the supplier's region" : "Your own server", true));
                if (s.Draft != BrightPAS.Modules.Scribe.DraftMode.TemplateOnly)
                    list.Add(new("Scribe drafting", Host(s.DraftUrl), "De-identified transcript", s.Draft == BrightPAS.Modules.Scribe.DraftMode.CloudClaude ? "Cloud – usually outside the country" : "Your own server", true));
            });
        if (Licensed(BrightPAS.Modules.Reminders.RemindersModule.Id))
            await Try(async () =>
            {
                var r = await services.GetRequiredService<BrightPAS.Modules.Reminders.ReminderService>().SettingsAsync(ct);
                if (r.SmsProvider is BrightPAS.Modules.Reminders.SmsProvider.Modica or BrightPAS.Modules.Reminders.SmsProvider.GenericHttp)
                    list.Add(new("Text messages (SMS)", Host(r.SmsProvider == BrightPAS.Modules.Reminders.SmsProvider.Modica ? r.ModicaBaseUrl : r.GenericUrl), "Mobile number and message text", "SMS company – check its region", true));
                if (r.EmailProvider == BrightPAS.Modules.Reminders.EmailProvider.Smtp && !string.IsNullOrWhiteSpace(r.SmtpHost))
                    list.Add(new("Email", r.SmtpHost!, "Email address and message", "Your mail service – check its region", true));
            });
        var ms = await services.GetRequiredService<MicrosoftSignInService>().GetAsync(ct);
        if (ms.Enabled) list.Add(new("Microsoft 365 sign-in", "login.microsoftonline.com", "Staff sign-in only (no patient information)", "Microsoft – your tenant's region", true));
        var sso = await services.GetRequiredService<OidcSignInService>().GetAsync(ct);
        if (sso.Enabled) list.Add(new("Single sign-on", Host(sso.Issuer), "Staff sign-in only (no patient information)", "Your identity provider", true));
        var fwd = await services.GetRequiredService<AuditForwarder>().GetAsync(ct);
        if (fwd.Mode != "off") list.Add(new("Audit copy to security monitoring (SIEM)", fwd.Mode == "file" ? fwd.Folder ?? "—" : $"{fwd.Host}:{fwd.Port}", "Who did what, record ids (no names or clinical text)", "Your SIEM", true));
        if (await settings.GetAsync(BrightPAS.Web.Fhir.FhirServer.EnabledKey, ct) == "on")
            list.Add(new("FHIR API (other systems read from BrightPAS)", "/fhir/r4", "What each registered system may read", "The registered systems – see FHIR access", true));
        return list;
    }
}

/// <summary>Where data is held and which outside services may be used.</summary>
public static class DataResidencyEndpoints
{
    /// <summary>Request body for PUT /api/admin/residency/.</summary>
    public sealed record StrictEdit(bool Strict);

    public static void MapDataResidency(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/admin/residency").RequireAuthorization(Permissions.OrganisationManage);
        g.MapGet("/", async (DataResidencyService svc) => Results.Ok(new
        {
            strict = await svc.StrictAsync(),
            country = Regional.CountryOf(Regional.CountryCode).Name,
            connections = await svc.ConnectionsAsync(),
        }));
        g.MapPut("/", async (StrictEdit e, ClaimsPrincipal u, DataResidencyService svc) => { await svc.SetStrictAsync(e.Strict, u.Identity!.Name!); return Results.Ok(); });
    }
}
