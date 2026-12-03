// BrightHMS – web host.
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using BrightHMS.Core.Audit;
using BrightHMS.Core.Data;
using BrightHMS.Core.Modules;
using BrightHMS.Identity;
using BrightHMS.Modules.Patients;
using BrightHMS.Web.Api;
using BrightHMS.Web.Security;

// Child process for text recognition (see OutOfProcessOcrEngine): keeps native OCR crashes away from the website.
if (args.Length > 0 && args[0] == "--ocr-worker") { Environment.Exit(BrightHMS.Web.Integration.OutOfProcessOcrEngine.RunWorker(args)); }

// Pin the process culture to New Zealand English so the server's regional settings never change number/date formats (HL7, CSV, JSON).
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-NZ");
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-NZ");

var builder = WebApplication.CreateBuilder(args);
BrightHMS.Web.Security.PasLogging.Configure(builder); // log files, error references, crash capture (0.12.2)
builder.WebHost.ConfigureKestrel(k => k.AddServerHeader = false);

// 0.38.0: "Move the database" writes the new connection here (Database:SwitchFile); it is read last so it wins.
var switchFile = builder.Configuration["Database:SwitchFile"] ?? Path.Combine(builder.Environment.ContentRootPath, BrightHMS.Web.Database.DatabaseMoveService.SwitchFileName);
builder.Configuration.AddJsonFile(switchFile, optional: true, reloadOnChange: false);
var dbProvider = BrightHMS.Core.Data.PasDatabase.Parse(builder.Configuration["Database:Provider"]);
var connectionString = builder.Configuration.GetConnectionString("Pas")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Pas' is not configured. Run Setup or set it in appsettings.Production.json.");

void UseSql(DbContextOptionsBuilder o, string schema) => BrightHMS.Core.Data.PasDatabase.Configure(o, dbProvider, connectionString, schema);

// Data Protection keys (cookie encryption) persisted outside the web folder; DPAPI-protected on Windows.
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
{
    var dp = builder.Services.AddDataProtection().SetApplicationName("BrightHMS").PersistKeysToFileSystem(new DirectoryInfo(keysPath));
    if (OperatingSystem.IsWindows()) dp.ProtectKeysWithDpapi(protectToLocalMachine: true);
}

builder.Services.AddSingleton<TimeProvider>(new BrightHMS.Web.Demo.DemoClock(TimeProvider.System)); // real time; the demo-data loader can wind it back for its own work
builder.Services.AddSingleton(new PasDatabaseOptions(UseSql));
builder.Services.AddDbContext<PasDbContext>(o => UseSql(o, PasDbContext.Schema));
builder.Services.AddScoped<AuditWriter>();
builder.Services.AddScoped<AuditQueryService>();
builder.Services.AddSingleton<BrightHMS.Web.Licensing.LicenceCache>();
builder.Services.AddScoped<BrightHMS.Web.Licensing.LicensingService>();
builder.Services.AddHttpClient("licensing", c => c.Timeout = TimeSpan.FromSeconds(20));
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Licensing.LicenceHeartbeat>();
builder.Services.AddPasIdentity(o => UseSql(o, PasIdentityDbContext.Schema));
builder.Services.AddPasModules([new PatientsModule(), new BrightHMS.Modules.Labs.LabsModule(), new BrightHMS.Modules.Theatre.TheatreModule(),
    new BrightHMS.Modules.Forms.FormsModule(), new BrightHMS.Modules.Billing.BillingModule(), new BrightHMS.Modules.Reminders.RemindersModule(),
    new BrightHMS.Modules.Referrals.ReferralsModule(), new BrightHMS.Modules.Letters.LettersModule(),
    new BrightHMS.Modules.Rostering.RosteringModule(), new BrightHMS.Modules.Credentialing.CredentialingModule(), new BrightHMS.Modules.Portal.PortalModule(),
    new BrightHMS.Modules.Messaging.MessagingModule(), new BrightHMS.Modules.Assets.AssetsModule(), new BrightHMS.Modules.Emr.EmrModule(), new BrightHMS.Modules.Endoscopy.EndoscopyModule(), new BrightHMS.Modules.Scribe.ScribeModule(), new BrightHMS.Modules.Devices.DevicesModule(), new BrightHMS.Modules.Quality.QualityModule(), new BrightHMS.Modules.Coding.CodingModule(), new BrightHMS.Modules.Estimates.EstimatesModule(), new BrightHMS.Modules.Triage.TriageModule(), new BrightHMS.Modules.Medicines.MedicinesModule(), new BrightHMS.Modules.EBookings.EBookingsModule(), new BrightHMS.Modules.FollowUp.FollowUpModule(), new BrightHMS.Modules.Research.ResearchModule(), new BrightHMS.Modules.Claims.ClaimsModule(), new BrightHMS.Modules.Consent.ConsentModule(), new BrightHMS.Modules.Payments.PaymentsModule(), new BrightHMS.Modules.Prescribing.PrescribingModule(), new BrightHMS.Modules.Pacs.ImagingModule(), new BrightHMS.Modules.Nursing.NursingModule()]);
builder.Services.AddScoped<BrightHMS.Core.Organisation.OrganisationService>();
builder.Services.AddScoped<RoleAdminService>();
builder.Services.AddSingleton<BrightHMS.Web.Security.SessionRevocations>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<BrightHMS.Web.Security.RemoteAccessService>();
builder.Services.AddSingleton<BrightHMS.Web.Security.PatientGatewayService>(); // 0.42: patient gateway port (ADR 0059)
builder.Services.AddScoped<BrightHMS.Web.Security.MicrosoftSignInService>();
builder.Services.AddScoped<BrightHMS.Web.Security.KeyRecoveryService>();
builder.Services.AddScoped<BrightHMS.Web.Security.SystemHealthService>();
if (!string.IsNullOrWhiteSpace(keysPath)) builder.Services.AddHostedService<BrightHMS.Web.Security.KeyRecoveryWorker>(); // 0.41.0: sealed key copy for recovery
// Authenticator codes work once per account; only the automated test host turns this off (it signs one account in many times per window).
builder.Services.AddSingleton(sp => new BrightHMS.Identity.TotpReplayGuard(sp.GetRequiredService<TimeProvider>()) { Enabled = builder.Configuration.GetValue("Security:TotpReplayProtection", true) });
builder.Services.AddScoped<BrightHMS.Core.Setup.SettingsService>();
builder.Services.AddScoped<BrightHMS.Web.Api.UiPreferencesService>();
builder.Services.AddScoped<BrightHMS.Web.Security.SecureExportService>();
builder.Services.AddSingleton<BrightHMS.Modules.Patients.IDocumentCipher, BrightHMS.Web.Security.DataProtectionDocumentCipher>();
builder.Services.AddScoped<BrightHMS.Web.Integration.OffboardingService>();
builder.Services.AddSingleton<BrightHMS.Web.Integration.OutOfProcessOcrEngine>();
builder.Services.AddSingleton<BrightHMS.Web.Integration.IOcrEngine>(sp => sp.GetRequiredService<BrightHMS.Web.Integration.OutOfProcessOcrEngine>());
builder.Services.AddScoped<BrightHMS.Modules.Patients.IDocumentTextExtractor, BrightHMS.Web.Integration.DocumentTextExtractor>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.DocumentTextWorker>();
foreach (var t in new[] { typeof(BrightHMS.Web.Integration.TheatreMerge), typeof(BrightHMS.Web.Integration.FormsMerge), typeof(BrightHMS.Web.Integration.BillingMerge),
    typeof(BrightHMS.Web.Integration.LabsMerge), typeof(BrightHMS.Web.Integration.ReferralsMerge), typeof(BrightHMS.Web.Integration.LettersMerge),
    typeof(BrightHMS.Web.Integration.RemindersMerge), typeof(BrightHMS.Web.Integration.PortalMerge), typeof(BrightHMS.Web.Integration.MessagingMerge), typeof(BrightHMS.Web.Integration.AssetsMerge), typeof(BrightHMS.Web.Integration.EmrMerge), typeof(BrightHMS.Web.Integration.EndoscopyMerge), typeof(BrightHMS.Web.Integration.ScribeMerge), typeof(BrightHMS.Web.Integration.DevicesMerge), typeof(BrightHMS.Web.Integration.QualityMerge), typeof(BrightHMS.Web.Integration.CodingMerge), typeof(BrightHMS.Web.Integration.EstimatesMerge), typeof(BrightHMS.Web.Integration.TriageMerge), typeof(BrightHMS.Web.Integration.MedicinesMerge), typeof(BrightHMS.Web.Integration.EBookingsMerge), typeof(BrightHMS.Web.Integration.ConsentMerge), typeof(BrightHMS.Web.Integration.FollowUpMerge), typeof(BrightHMS.Web.Integration.ClaimsMerge), typeof(BrightHMS.Web.Integration.PaymentsMerge), typeof(BrightHMS.Web.Integration.PrescribingMerge), typeof(BrightHMS.Web.Integration.ImagingMerge), typeof(BrightHMS.Web.Integration.NursingMerge) })
    builder.Services.AddScoped(typeof(BrightHMS.Modules.Patients.IPatientMergeParticipant), t);
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.HealthLinkWorker>();
builder.Services.AddScoped<BrightHMS.Web.Licensing.ModuleSetupService>();
// Demonstration data (0.12.3): loaded once when Setup asks for it on a new database.
builder.Services.AddScoped<BrightHMS.Web.Demo.DemoDataSeeder>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Demo.DemoDataWorker>();
builder.Services.AddSingleton<BrightHMS.Modules.Reminders.ISecretProtector, BrightHMS.Web.Integration.DataProtectionSecretProtector>();
// Installation defaults chosen in Setup (Reminders:SmsProvider / Reminders:EmailProvider); Modica + SMTP when not set.
builder.Services.AddSingleton(new BrightHMS.Modules.Reminders.ReminderDefaults(
    builder.Configuration.GetValue("Reminders:SmsProvider", BrightHMS.Modules.Reminders.SmsProvider.Modica),
    builder.Configuration.GetValue("Reminders:EmailProvider", BrightHMS.Modules.Reminders.EmailProvider.Smtp)));
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.ReminderWorker>();
builder.Services.AddHostedService<BrightHMS.Web.Integration.MllpListener>();
// Messaging engine (ADR 0021): fo-dicom networking, live listener state, inbound pipeline and the engine host.
FellowOakDicom.IServiceCollectionExtension.AddFellowOakDicom(builder.Services);
builder.Services.AddSingleton<BrightHMS.Web.Integration.MessagingRuntime>();
builder.Services.AddScoped<BrightHMS.Web.Integration.MessagingPipeline>();
builder.Services.AddScoped<BrightHMS.Web.Integration.FileImportService>();
builder.Services.AddSingleton<BrightHMS.Modules.Quality.IIndicatorCalculators, BrightHMS.Web.Integration.QualityIndicatorCalculators>();
builder.Services.AddScoped<BrightHMS.Web.Integration.VideoArchive>();
// Procedure estimates (0.21.0, ADR 0034): printed estimate, mail through the Reminders mail server, held-email outbox worker.
builder.Services.AddSingleton<BrightHMS.Modules.Estimates.IEstimatePdf, BrightHMS.Web.Pdf.EstimatePdf>();
builder.Services.AddScoped<BrightHMS.Modules.Estimates.IEstimateMailer, BrightHMS.Web.Integration.EstimateMailer>();
builder.Services.AddScoped<BrightHMS.Web.Integration.EstimateInvoicer>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.EstimatesWorker>();
// Patient triage (0.22.0, ADR 0035): booking hold until sign-off, re-triage scan.
builder.Services.AddScoped<BrightHMS.Core.Modules.IBookingConfirmGate, BrightHMS.Web.Integration.TriageBookingGate>();
// Medicines and medicine safety (0.27.0, ADR 0040): checks before a medicine is charted in the eMR.
builder.Services.AddScoped<BrightHMS.Web.Integration.MedicineFactsProvider>();
builder.Services.AddScoped<BrightHMS.Core.Modules.IMedicineSafetyCheck, BrightHMS.Web.Integration.MedicineSafetyGate>();
builder.Services.AddHttpClient("nzf", c => { c.Timeout = TimeSpan.FromMinutes(5); c.DefaultRequestHeaders.UserAgent.ParseAdd("BrightHMS-NZF-import"); });
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.NzfWorker>();
// E-consent (0.29.0, ADR 0042): signed consent PDF; optional booking gate (off by default).
builder.Services.AddSingleton<BrightHMS.Modules.Consent.IConsentPdf, BrightHMS.Web.Pdf.ConsentPdf>();
builder.Services.AddScoped<BrightHMS.Core.Modules.IBookingConfirmGate, BrightHMS.Web.Integration.ConsentBookingGate>();
// Online payments and statements (0.30.0, ADR 0043)
builder.Services.AddSingleton<BrightHMS.Modules.Payments.IStatementPdf, BrightHMS.Web.Pdf.StatementPdf>();
builder.Services.AddSingleton<BrightHMS.Modules.Payments.IWindcaveApi, BrightHMS.Web.Integration.HttpWindcaveApi>();
builder.Services.AddHttpClient("windcave", c => c.Timeout = TimeSpan.FromSeconds(30));
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.PaymentsWorker>();
// Imaging (PACS) (0.37.0, ADR 0050): watched network folder for DICOM files (the vendor link comes later).
builder.Services.AddSingleton<BrightHMS.Web.Integration.ImagingFolderWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService(sp => sp.GetRequiredService<BrightHMS.Web.Integration.ImagingFolderWorker>());
// Prescribing and barcode medicine checks (0.31.0, ADR 0044): the barcode check runs with the medicine checks; prescription PDF; NZePS client.
builder.Services.AddScoped<BrightHMS.Core.Modules.IMedicineSafetyCheck, BrightHMS.Web.Integration.BcmaGate>();
builder.Services.AddSingleton<BrightHMS.Modules.Prescribing.IPrescriptionPdf, BrightHMS.Web.Pdf.PrescriptionPdf>();
builder.Services.AddSingleton<BrightHMS.Modules.Prescribing.INzepsApi, BrightHMS.Web.Integration.HttpNzepsApi>();
builder.Services.AddHttpClient("nzeps", c => c.Timeout = TimeSpan.FromSeconds(30));
// Bookings from specialists' rooms (0.28.0, ADR 0041): email the rooms contact when the booking office asks, accepts or declines; watched folder for practice-system files.
builder.Services.AddScoped<BrightHMS.Modules.EBookings.IEBookingNotifier, BrightHMS.Web.Integration.EBookingEmailNotifier>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.EBookingFolderWorker>();
builder.Services.AddScoped<BrightHMS.Modules.FollowUp.IOperationFacts, BrightHMS.Web.Integration.OperationFactsProvider>();
builder.Services.AddScoped<BrightHMS.Modules.Forms.IFormDataSink, BrightHMS.Web.Integration.FormDataSink>();
builder.Services.AddScoped<BrightHMS.Modules.Research.IDatasetSource, BrightHMS.Web.Reporting.EpisodesDataset>();
builder.Services.AddScoped<BrightHMS.Modules.Research.IDatasetSource, BrightHMS.Web.Reporting.SsiDataset>();
builder.Services.AddScoped<BrightHMS.Modules.Research.IDatasetSource, BrightHMS.Web.Reporting.FollowUpDataset>();
builder.Services.AddScoped<BrightHMS.Web.Journey.JourneyService>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.TriageWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.FollowUpWorker>();
builder.Services.AddHttpClient("messaging", c => c.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient("ai", c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddHttpClient("xero", c => c.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient("identity", c => c.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpClient(BrightHMS.Web.Security.MicrosoftSignInService.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpClient("funder", c => c.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddSingleton<BrightHMS.Modules.Claims.IXeroApi, BrightHMS.Web.Integration.HttpXeroApi>();
builder.Services.AddSingleton<BrightHMS.Modules.Claims.ITerminalApi, BrightHMS.Web.Integration.HttpTerminalApi>();
builder.Services.AddSingleton<BrightHMS.Modules.Claims.IFunderApi, BrightHMS.Web.Integration.FhirFunderApi>();
builder.Services.AddSingleton<BrightHMS.Web.Integration.HealthNzIdentityClient>();
builder.Services.AddScoped<BrightHMS.Web.Integration.SimulatorIdentityClient>();
builder.Services.AddScoped<BrightHMS.Web.Integration.HealthIdentityService>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.ClaimsWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.MessagingHost>();
builder.Services.AddSingleton<BrightHMS.Web.Integration.EndoscopyDicomHost>();
builder.Services.AddSingleton<BrightHMS.Web.Integration.ScribeEngines>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService(sp => sp.GetRequiredService<BrightHMS.Web.Integration.EndoscopyDicomHost>());
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.DevicesWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightHMS.Web.Integration.CssdLogWatcher>();
builder.Services.AddPasAuthentication(builder.Environment);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Sign-in and set-up: per client IP (security test 0.26.0 – a single shared window let one attacker block every user's sign-in).
    // Per-account guessing is stopped separately by lockout after 5 failures.
    o.AddPolicy("setup", ctx => RateLimitPartition.GetFixedWindowLimiter("setup:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter("auth:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // Patient-facing questionnaire links: per client IP. Kept separate from vendor callbacks so a burst of
    // SMS delivery receipts can never lock patients out of their forms (and vice versa).
    o.AddPolicy("patient-links", ctx => RateLimitPartition.GetFixedWindowLimiter("links:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 40, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // Patient portal links: per client IP, separate from questionnaire links.
    o.AddPolicy("patient-portal", ctx => RateLimitPartition.GetFixedWindowLimiter("portal:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // SMS vendor callbacks (replies and delivery receipts): per client IP, sized for vendor bursts.
    o.AddPolicy("vendor-callbacks", ctx => RateLimitPartition.GetFixedWindowLimiter("hooks:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // Inbound REST interfaces (other systems posting messages): per client IP, sized for interface volumes.
    // MCP server for AI tools: per client IP.
    o.AddPolicy("mcp", ctx => RateLimitPartition.GetFixedWindowLimiter("mcp:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("integration-in", ctx => RateLimitPartition.GetFixedWindowLimiter("in:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // NHI/HPI lookups: per signed-in user, protecting the Health NZ quota and limiting bulk look-ups of identities.
    o.AddPolicy("lookups", ctx => RateLimitPartition.GetFixedWindowLimiter("nhi:" + (ctx.User.Identity?.Name ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// 0.38.0: every database context type, for "Move the database" (copies each one's tables).
builder.Services.AddSingleton(new BrightHMS.Web.Database.PasContextCatalogue(builder.Services.Select(d => d.ServiceType)
    .Where(t => typeof(DbContext).IsAssignableFrom(t) && t != typeof(DbContext) && !t.IsAbstract).Distinct().ToList(), dbProvider, switchFile));
builder.Services.AddSingleton<BrightHMS.Web.Database.DatabaseMoveService>();
var app = builder.Build();
FellowOakDicom.DicomSetupBuilder.UseServiceProvider(app.Services);

// Idempotent start-up seeding: default roles and, on a brand-new installation, the TDS organisation structure.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<RoleSeeder>().EnsureDefaultRolesAsync();
    var core = scope.ServiceProvider.GetRequiredService<PasDbContext>();
    if (!await core.Organisations.AnyAsync())
    {
        core.Organisations.Add(BrightHMS.Core.Organisation.TdsDefaultSetup.Create());
        await core.SaveChangesAsync();
    }
    await scope.ServiceProvider.GetRequiredService<BrightHMS.Web.Licensing.LicensingService>().RefreshAsync(heartbeat: true);
}

app.UsePasErrorHandling();
app.UseHttpsOnly(builder.Configuration.GetValue("Https:Port", 443));
app.UsePatientGateway(); // 0.42: the gateway port answers the gateway only, and only patient addresses
app.UseRemoteAccess(); // 0.40.0: real client address behind a tunnel; some areas on site only
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "no-referrer";
    h["Permissions-Policy"] = "camera=(self), microphone=(self), geolocation=()"; // camera: endoscopy capture card; microphone: BrightHMS Scribe
    h["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data:; style-src 'self'; script-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    if (ctx.Request.Path.StartsWithSegments("/api")) h["Cache-Control"] = "no-store";
    // HSTS: browsers must only ever use HTTPS for this site (set directly so it also applies to https://localhost).
    if (ctx.Request.IsHttps && !app.Environment.IsDevelopment()) h["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();
app.UsePasCsrfProtection(); // before sign-in checks, so forged requests are refused the same way whether or not a cookie is present
app.UseAuthentication();
app.UseAuthorization();
BrightHMS.Web.Database.DatabaseMoveGuard.UseDatabaseMoveGuard(app); // 0.38.0: while a database copy runs, changes are refused so the copy is complete

// Website log for administrators (no patient data is written to the log).
app.MapGet("/api/admin/logs", (string? level, int? take, IConfiguration config) =>
    Results.Ok(BrightHMS.Web.Security.PasLogging.Recent(config, level ?? "WRN", Math.Clamp(take ?? 200, 1, 1000)))).RequireAuthorization(Permissions.UsersManage);

// Liveness check used by the installer and monitoring.
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "BrightHMS", version = typeof(Program).Assembly.GetName().Version?.ToString() })).AllowAnonymous();

// First administrator set-up (one-time code from the installer; MFA required before the code is used up).
app.MapGet("/api/setup/status", async (PasDbContext core, Microsoft.AspNetCore.Identity.UserManager<PasUser> users) =>
{
    var state = await core.SetupState.SingleOrDefaultAsync(s => s.Id == 1);
    var adminReady = (await users.GetUsersInRoleAsync(DefaultRoles.SystemAdministrator)).Any(u => u.TwoFactorEnabled);
    // Demonstration systems only (never set on a real installation): show the shared demo sign-in details on the sign-in page.
    var demoSettings = await core.Settings.AsNoTracking().Where(x => x.Key == BrightHMS.Web.Demo.DemoDataSeeder.StateKey || x.Key == "demo.banner").ToDictionaryAsync(x => x.Key, x => x.Value);
    var demoState = demoSettings.GetValueOrDefault(BrightHMS.Web.Demo.DemoDataSeeder.StateKey) ?? (demoSettings.GetValueOrDefault("demo.banner") == "true" ? "done" : null);
    object? demo = demoState is null ? null : new
    {
        state = demoState,
        password = demoState == "done" ? BrightHMS.Web.Demo.DemoAccounts.Password : null,
        authenticatorSecret = demoState == "done" ? BrightHMS.Web.Demo.DemoAccounts.TotpSecret : null,
        accounts = demoState == "done" ? BrightHMS.Web.Demo.DemoAccounts.All.Select(a => new { a.UserName, a.DisplayName, a.Purpose }) : null
    };
    return Results.Ok(new { firstAdminNeeded = demoState is null && !adminReady && state?.BootstrapCodeHash is not null && state.BootstrapCodeUsedAt is null, demo });
}).AllowAnonymous();
var setup = app.MapGroup("/api/setup/first-admin").RequireRateLimiting("setup").AllowAnonymous();
setup.MapPost("/start", async (StartFirstAdmin req, FirstAdminService svc) =>
{
    var r = await svc.StartAsync(req.Code, req.UserName, req.DisplayName, req.Password);
    return r.Succeeded
        ? Results.Ok(new { sharedKey = r.Enrolment!.SharedKey, otpAuthUri = r.Enrolment.OtpAuthUri })
        : Results.BadRequest(new { error = r.Error.ToString(), messages = r.Messages });
});
setup.MapPost("/complete", async (CompleteFirstAdmin req, FirstAdminService svc) =>
{
    var r = await svc.CompleteAsync(req.Code, req.UserName, req.TotpCode);
    return r.Succeeded
        ? Results.Ok(new { recoveryCodes = r.RecoveryCodes })
        : Results.BadRequest(new { error = r.Error.ToString() });
});

app.MapAuthEndpoints();
app.MapMicrosoftSignIn();
app.MapSystemHealth();
app.MapPatientEndpoints();
app.MapOrganisationEndpoints();
app.MapAdminEndpoints();
app.MapDisplayEndpoints();
app.MapDatabaseEndpoints();
app.MapModuleEndpoints();
app.MapRemindersEndpoints();
app.MapReferralsEndpoints();
app.MapLettersEndpoints();
app.MapRosterEndpoints();
app.MapPatientRecordsEndpoints();
app.MapPortalEndpoints();
app.MapMessagingEndpoints();
app.MapAssetsEndpoints();
app.MapEmrEndpoints();
app.MapEndoscopyEndpoints();
app.MapScribeEndpoints();
app.MapDevicesEndpoints();
app.MapImportEndpoints();
app.MapQualityEndpoints();
app.MapCodingEndpoints();
app.MapEstimatesEndpoints();
app.MapTriageEndpoints();
app.MapMedicinesEndpoints();
app.MapEBookingsEndpoints();
app.MapConsentEndpoints();
app.MapPaymentsEndpoints();
app.MapImagingEndpoints();
app.MapNursingEndpoints();
app.MapPrescribingEndpoints();
app.MapFollowUpEndpoints();
app.MapClaimsEndpoints();
app.MapJourneyEndpoints();
app.MapOutboxEndpoints();
app.MapResearchEndpoints();
app.MapFormDesignerEndpoints();
app.MapMcpAndAiEndpoints();

// Unknown /api routes return 404; everything else serves the single-page app.
app.MapFallback("/api/{**rest}", () => Results.NotFound()).AllowAnonymous();
app.MapFallbackToFile("index.html").AllowAnonymous(); // the app shell itself holds no data; every API call is checked

try { app.Run(); }
catch (Exception ex) when (ex is not OperationCanceledException) { BrightHMS.Web.Security.PasLogging.StartupFailed(ex, builder.Configuration); throw; }

internal sealed record StartFirstAdmin(string Code, string UserName, string DisplayName, string Password);
internal sealed record CompleteFirstAdmin(string Code, string UserName, string TotpCode);

public partial class Program;
