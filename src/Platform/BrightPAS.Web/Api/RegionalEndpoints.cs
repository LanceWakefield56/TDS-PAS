using System.Security.Claims;
using BrightPAS.Core;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;

namespace BrightPAS.Web.Api;

/// <summary>Regional settings (0.44.0): country, currency, time zone and tax name – see <see cref="Regional"/>.</summary>
/// <param name="PatientDocuments">0.46.0: print patient documents (consent, statement) in the patient's preferred language.</param>
/// <param name="MrnPrefix">0.49.0: hospital number prefix (1–6 capitals/digits, starting with a letter); null keeps the current one.</param>
public sealed record RegionalSettings(string Country, string Currency, string TimeZone, string TaxName, bool PatientDocuments = false, string? MrnPrefix = null);

/// <summary>Reads and saves country, time zone, currency and language.</summary>
public sealed class RegionalService(SettingsService settings, BrightPAS.Core.Localisation.TranslationService translations, BrightPAS.Core.Data.PasDbContext core)
{
    public const string PatientDocumentsKey = "regional.patientDocuments";

    public async Task<RegionalSettings> LoadAsync(CancellationToken ct = default)
    {
        var country = Regional.CountryOf(await settings.GetAsync(Regional.CountryKey, ct) ?? "NZ");
        return new RegionalSettings(country.Code,
            await settings.GetAsync(Regional.CurrencyKey, ct) ?? country.Currency,
            await settings.GetAsync(Regional.TimeZoneKey, ct) ?? country.TimeZone,
            await settings.GetAsync(Regional.TaxNameKey, ct) ?? country.TaxName,
            await settings.GetAsync(PatientDocumentsKey, ct) == "on",
            await settings.GetAsync(BrightPAS.Core.Patients.PatientNumbers.PrefixKey, ct) is { Length: > 0 } mp ? mp : BrightPAS.Core.Patients.PatientNumbers.DefaultPrefix);
    }

    /// <summary>Reads the stored settings and applies them to this server.</summary>
    public async Task<RegionalSettings> ApplyStoredAsync(CancellationToken ct = default)
    {
        var r = await LoadAsync(ct);
        Regional.Apply(r.Country, r.Currency, r.TimeZone, r.TaxName);
        BrightPAS.Web.Localisation.DocText.Enabled = r.PatientDocuments;
        DataResidency.Strict = await settings.GetAsync(DataResidency.StrictKey, ct) == "on"; // 0.48.0
        BrightPAS.Core.Organisation.SiteClock.Load(await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(core.Sites), ct)); // 0.68.0
        if (BrightPAS.Core.Patients.PatientNumbers.IsValidPrefix(r.MrnPrefix)) BrightPAS.Core.Patients.PatientNumbers.Prefix = r.MrnPrefix!; // 0.49.0
        if (r.PatientDocuments)
            foreach (var lang in BrightPAS.Web.Localisation.DocText.PrintableLanguages.Where(l => !l.StartsWith("en", StringComparison.Ordinal)))
                BrightPAS.Web.Localisation.DocText.SetOrganisationWords(lang, await translations.ForLanguageAsync(lang, ct));
        return r;
    }

    public async Task<IReadOnlyList<string>> SaveAsync(RegionalSettings r, string user, CancellationToken ct = default)
    {
        var errors = Regional.Problems(r.Country, r.Currency, r.TimeZone, r.TaxName).ToList();
        var prefix = r.MrnPrefix?.Trim().ToUpperInvariant();
        if (prefix is not null && !BrightPAS.Core.Patients.PatientNumbers.IsValidPrefix(prefix)) errors.Add("The hospital number prefix is 1–6 capital letters or digits, starting with a letter (e.g. TDS or NHH).");
        if (errors.Count > 0) return errors;
        if (prefix is not null) await settings.SetAsync(BrightPAS.Core.Patients.PatientNumbers.PrefixKey, prefix, user, ct);
        await settings.SetAsync(Regional.CountryKey, r.Country, user, ct);
        await settings.SetAsync(Regional.CurrencyKey, r.Currency, user, ct);
        await settings.SetAsync(Regional.TimeZoneKey, r.TimeZone, user, ct);
        await settings.SetAsync(Regional.TaxNameKey, r.TaxName.Trim(), user, ct);
        await settings.SetAsync(PatientDocumentsKey, r.PatientDocuments ? "on" : "off", user, ct);
        await ApplyStoredAsync(ct);
        return errors;
    }

    /// <summary>What the browser needs (no patient or staff information).</summary>
    public static object Current() => new
    {
        country = Regional.CountryCode,
        currency = Regional.Currency,
        timeZone = Regional.TimeZoneId,
        taxName = Regional.TaxName,
        decimals = Regional.Currencies.TryGetValue(Regional.Currency, out var c) ? c.Decimals : 2,
        pack = Pack(CountryPacks.Current), // 0.45.0
    };

    private static object Pack(CountryPacks.Pack p) => new
    {
        p.IdName,
        p.IdShort,
        p.IdExample,
        p.IdMaxLength,
        p.PostcodeName,
        p.PostcodeExample,
        p.Emergency,
        dialCode = p.DialCode,
        p.RegionName,
    };
}

/// <summary>Applies the stored regional settings at start-up and re-reads them every minute (several web servers stay in step).</summary>
public sealed class RegionalWorker(IServiceScopeFactory scopes, ILogger<RegionalWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<RegionalService>().ApplyStoredAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogDebug(ex, "Regional settings not read yet"); }
            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); } catch (OperationCanceledException) { return; }
        }
    }
}

/// <summary>Country, time zone, currency and language settings.</summary>
public static class RegionalEndpoints
{
    public static void MapRegionalEndpoints(this IEndpointRouteBuilder app)
    {
        // Formats only – needed by the sign-in and patient pages before anyone signs in.
        app.MapGet("/api/regional", (HttpResponse res) => { res.Headers.CacheControl = "public, max-age=300"; return Results.Ok(RegionalService.Current()); }).AllowAnonymous().RequireRateLimiting("formats");

        var g = app.MapGroup("/api/admin/regional").RequireAuthorization(Permissions.OrganisationManage);
        g.MapGet("/", async (RegionalService svc) => Results.Ok(new
        {
            settings = await svc.LoadAsync(),
            countries = Regional.Countries,
            packs = CountryPacks.All, // 0.45.0
            currencies = Regional.Currencies.Keys.Order(StringComparer.Ordinal),
            timeZones = TimeZoneInfo.GetSystemTimeZones().Select(z => TimeZoneInfo.TryConvertWindowsIdToIanaId(z.Id, out var iana) ? iana : z.Id).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal),
        }));
        g.MapPut("/", async (RegionalSettings r, ClaimsPrincipal u, RegionalService svc) =>
        {
            var errors = await svc.SaveAsync(r, u.Identity!.Name!);
            return errors.Count == 0 ? Results.Ok(RegionalService.Current()) : Results.BadRequest(new { errors });
        });
    }
}
