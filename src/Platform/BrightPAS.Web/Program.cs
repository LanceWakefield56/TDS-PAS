// BrightPAS – web host.
using BrightPAS.Web.Cluster;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using BrightPAS.Core.Modules;
using BrightPAS.Identity;
using BrightPAS.Modules.Patients;
using BrightPAS.Web.Api;
using BrightPAS.Web.Security;

// Child process for text recognition (see OutOfProcessOcrEngine): keeps native OCR crashes away from the website.
if (args.Length > 0 && args[0] == "--ocr-worker") { Environment.Exit(BrightPAS.Web.Integration.OutOfProcessOcrEngine.RunWorker(args)); }

// Pin the process culture to New Zealand English so the server's regional settings never change number/date formats (HL7, CSV, JSON).
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-NZ");
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-NZ");

var builder = WebApplication.CreateBuilder(args);
BrightPAS.Web.Security.PasLogging.Configure(builder); // log files, error references, crash capture (0.12.2)
builder.WebHost.ConfigureKestrel(k => k.AddServerHeader = false);

// 0.38.0: "Move the database" writes the new connection here (Database:SwitchFile); it is read last so it wins.
var switchFile = builder.Configuration["Database:SwitchFile"] ?? Path.Combine(builder.Environment.ContentRootPath, BrightPAS.Web.Database.DatabaseMoveService.SwitchFileName);
builder.Configuration.AddJsonFile(switchFile, optional: true, reloadOnChange: false);
// 0.86.0 (ADR 0103): optional Azure Key Vault for secrets (connection string, API keys…). Off unless KeyVault:Uri is set. The web server
// signs in with its managed identity or the Azure sign-in set up on the server (DefaultAzureCredential) – no secret is kept in the file.
if (builder.Configuration["KeyVault:Uri"] is { Length: > 0 } vaultUri)
    builder.Configuration.AddAzureKeyVault(new Uri(vaultUri), new Azure.Identity.DefaultAzureCredential());

var dbProvider = BrightPAS.Core.Data.PasDatabase.Parse(builder.Configuration["Database:Provider"]);
var connectionString = builder.Configuration.GetConnectionString("Pas")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Pas' is not configured. Run Setup or set it in appsettings.Production.json.");

void UseSql(DbContextOptionsBuilder o, string schema) => BrightPAS.Core.Data.PasDatabase.Configure(o, dbProvider, connectionString, schema);

// Data Protection keys (cookie encryption) persisted outside the web folder; DPAPI-protected on Windows.
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
{
    var dp = builder.Services.AddDataProtection().SetApplicationName("BrightPAS").PersistKeysToFileSystem(new DirectoryInfo(keysPath));
    // 0.49.0: in a web farm every server reads the same (shared) keys folder, so the keys are protected with a certificate installed on
    // each server instead of DPAPI, which only the server that wrote them can read.
    if (builder.Configuration["DataProtection:CertificateThumbprint"] is { Length: > 0 } thumb && OperatingSystem.IsWindows())
    {
        using var store = new System.Security.Cryptography.X509Certificates.X509Store(System.Security.Cryptography.X509Certificates.StoreName.My, System.Security.Cryptography.X509Certificates.StoreLocation.LocalMachine);
        store.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadOnly);
        var cert = store.Certificates.Find(System.Security.Cryptography.X509Certificates.X509FindType.FindByThumbprint, thumb.Replace(" ", "", StringComparison.Ordinal), validOnly: false).FirstOrDefault()
            ?? throw new InvalidOperationException($"DataProtection:CertificateThumbprint {thumb} is not in the computer's Personal certificate store.");
        dp.ProtectKeysWithCertificate(cert);
    }
    // 0.86.0: or wrap the keys with a key held in Azure Key Vault (works across a web farm and survives losing a server).
    else if (builder.Configuration["DataProtection:KeyVaultKeyUri"] is { Length: > 0 } kvKey)
        dp.ProtectKeysWithAzureKeyVault(new Uri(kvKey), new Azure.Identity.DefaultAzureCredential());
    // 0.87.0 (ADR 0104): Linux containers / Kubernetes – a PFX certificate file (mounted from a secret); its password from
    // BRIGHTPAS_DP_CERT_PASSWORD. Without one the keys are stored unprotected on Linux and System health warns.
    else if (builder.Configuration["DataProtection:CertificatePath"] is { Length: > 0 } certPath)
        dp.ProtectKeysWithCertificate(System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12FromFile(certPath,
            Environment.GetEnvironmentVariable("BRIGHTPAS_DP_CERT_PASSWORD"), System.Security.Cryptography.X509Certificates.X509KeyStorageFlags.EphemeralKeySet));
    else if (OperatingSystem.IsWindows()) dp.ProtectKeysWithDpapi(protectToLocalMachine: true);
}

builder.Services.AddSingleton<TimeProvider>(new BrightPAS.Web.Demo.DemoClock(TimeProvider.System)); // real time; the demo-data loader can wind it back for its own work
builder.Services.AddSingleton(new PasDatabaseOptions(UseSql));
builder.Services.AddDbContext<PasDbContext>(o => UseSql(o, PasDbContext.Schema));
builder.Services.AddScoped<AuditWriter>();
builder.Services.AddScoped<AuditQueryService>();
builder.Services.AddSingleton<BrightPAS.Web.Licensing.LicenceCache>();
builder.Services.AddScoped<BrightPAS.Web.Licensing.LicensingService>();
builder.Services.AddHttpClient("licensing", c => c.Timeout = TimeSpan.FromSeconds(20));
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightPAS.Web.Licensing.LicenceHeartbeat>();
// 0.49.0 (ADR 0066): single server (default) or web farm; background jobs run on the server holding the lease.
BrightPAS.Modules.Messaging.OfficeDocs.PdfToText = BrightPAS.Web.Integration.DocumentTextExtractor.TextLayer; // 0.51.0
BrightPAS.Modules.Messaging.OfficeDocs.TextToPdf = BrightPAS.Web.Pdf.PdfReports.PlainText;
BrightPAS.Modules.Messaging.BatchJobService.SqlRows = async (cs, sql, max, onRow, ct) => (await BrightPAS.Web.Integration.SqlConnector.ReadAsync(cs, sql, null, null, max, onRow, ct)).Rows; // 0.52.0
BrightPAS.Core.Cluster.ClusterState.Mode = builder.Configuration["Cluster:Mode"] is "farm" ? "farm" : "single";
BrightPAS.Core.Cluster.ClusterState.Role = builder.Configuration["Cluster:Role"] is "web" ? "web" : "all";
if (builder.Configuration["Cluster:NodeName"] is { Length: > 0 and <= 100 } nodeName) BrightPAS.Core.Cluster.ClusterState.NodeName = nodeName;
if (BrightPAS.Core.Cluster.ClusterState.Farm) BrightPAS.Core.Cluster.ClusterState.IsLeader = false; // until the lease is taken
builder.Services.AddSingleton<BrightPAS.Web.Cluster.DbDistributedCache>();
builder.Services.AddSingleton<Microsoft.Extensions.Caching.Distributed.IDistributedCache>(sp => sp.GetRequiredService<BrightPAS.Web.Cluster.DbDistributedCache>());
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightPAS.Web.Cluster.ClusterWorker>();
builder.Services.AddPasIdentity(o => UseSql(o, PasIdentityDbContext.Schema));
builder.Services.AddPasModules([new PatientsModule(), new BrightPAS.Modules.Labs.LabsModule(), new BrightPAS.Modules.Theatre.TheatreModule(),
    new BrightPAS.Modules.Forms.FormsModule(), new BrightPAS.Modules.Billing.BillingModule(), new BrightPAS.Modules.Reminders.RemindersModule(),
    new BrightPAS.Modules.Referrals.ReferralsModule(), new BrightPAS.Modules.Letters.LettersModule(),
    new BrightPAS.Modules.Rostering.RosteringModule(), new BrightPAS.Modules.Credentialing.CredentialingModule(), new BrightPAS.Modules.Portal.PortalModule(),
    new BrightPAS.Modules.Messaging.MessagingModule(), new BrightPAS.Modules.Assets.AssetsModule(), new BrightPAS.Modules.Emr.EmrModule(), new BrightPAS.Modules.Endoscopy.EndoscopyModule(), new BrightPAS.Modules.Scribe.ScribeModule(), new BrightPAS.Modules.Devices.DevicesModule(), new BrightPAS.Modules.Quality.QualityModule(), new BrightPAS.Modules.Coding.CodingModule(), new BrightPAS.Modules.Estimates.EstimatesModule(), new BrightPAS.Modules.Triage.TriageModule(), new BrightPAS.Modules.Medicines.MedicinesModule(), new BrightPAS.Modules.EBookings.EBookingsModule(), new BrightPAS.Modules.FollowUp.FollowUpModule(), new BrightPAS.Modules.Research.ResearchModule(), new BrightPAS.Modules.Claims.ClaimsModule(), new BrightPAS.Modules.Consent.ConsentModule(), new BrightPAS.Modules.Payments.PaymentsModule(), new BrightPAS.Modules.Prescribing.PrescribingModule(), new BrightPAS.Modules.Pacs.ImagingModule(), new BrightPAS.Modules.Nursing.NursingModule(), new BrightPAS.Modules.Ed.EdModule(), new BrightPAS.Modules.Beds.BedsModule(), new BrightPAS.Modules.Outpatients.OutpatientsModule(), new BrightPAS.Modules.Pharmacy.PharmacyModule(), new BrightPAS.Modules.Radiology.RadiologyModule(), new BrightPAS.Modules.Lis.LisModule(), new BrightPAS.Modules.Revenue.RevenueModule(), new BrightPAS.Modules.Drg.DrgModule(), new BrightPAS.Modules.Empi.EmpiModule(), new BrightPAS.Modules.Analytics.AnalyticsModule(), new BrightPAS.Modules.PublicHealth.PublicHealthModule(), new BrightPAS.Modules.Services.ServicesModule(), new BrightPAS.Modules.Records.RecordsModule(), new BrightPAS.Modules.Dicom.DicomModule(), new BrightPAS.Modules.Orders.OrdersModule(), new BrightPAS.Modules.Specialties.MaternityModule(), new BrightPAS.Modules.Specialties.IcuModule(), new BrightPAS.Modules.Specialties.OncologyModule(), new BrightPAS.Modules.Specialties.MentalHealthModule(), new BrightPAS.Modules.Medicine.RenalModule(), new BrightPAS.Modules.Medicine.BloodBankModule(), new BrightPAS.Modules.Medicine.CardiologyModule(), new BrightPAS.Modules.Medicine.GeneralMedicineModule(), new BrightPAS.Modules.Packs.PacksModule(), new BrightPAS.Modules.Apps.StaffAppModule(), new BrightPAS.Modules.Apps.KioskModule(), new BrightPAS.Modules.Apps.NurseCallModule(), new BrightPAS.Modules.Care.FlowModule(), new BrightPAS.Modules.Care.CommunityModule(), new BrightPAS.Modules.Care.EndOfLifeModule(), new BrightPAS.Modules.Care.PastoralModule(), new BrightPAS.Modules.Interop.ExchangeModule(), new BrightPAS.Modules.Interop.TerminologyModule(), new BrightPAS.Modules.Interop.OpenEhrModule(), new BrightPAS.Modules.Insight.ReportsModule(), new BrightPAS.Modules.Insight.WarehouseModule(), new BrightPAS.Modules.Insight.GovernanceModule(), new BrightPAS.Modules.Insight.ReturnsModule(), new BrightPAS.Modules.Adoption.AwarenessModule(), new BrightPAS.Modules.Adoption.TrainingModule(), new BrightPAS.Modules.Adoption.HelpdeskModule(), new BrightPAS.Modules.Adoption.MigrationModule(), new BrightPAS.Modules.Adoption.ErpModule(), new BrightPAS.Modules.Engagement.ESignModule(), new BrightPAS.Modules.Engagement.ContactCentreModule(), new BrightPAS.Modules.Engagement.ProxyModule(), new BrightPAS.Modules.Engagement.MedCertsModule(), new BrightPAS.Modules.Engagement.RecordRequestsModule(), new BrightPAS.Modules.Equity.EligibilityModule(), new BrightPAS.Modules.Equity.EquityModule(), new BrightPAS.Modules.Equity.AuBillingModule(), new BrightPAS.Modules.Equity.WardAuditsModule(), new BrightPAS.Modules.Equity.VisitorsModule(), new BrightPAS.Modules.Equity.StaffHealthModule(), new BrightPAS.Modules.Smart.AiAssistModule(), new BrightPAS.Modules.Smart.PumpsModule(), new BrightPAS.Modules.Smart.AlarmsModule(), new BrightPAS.Modules.Smart.CabinetsModule(), BrightPAS.Web.Api.AccountingEndpoints.Module(), new BrightPAS.Modules.AgedCare.AgedCareModule(), new BrightPAS.Modules.AgedCare.RehabModule(), new BrightPAS.Modules.Studies.StudiesModule(), new BrightPAS.Modules.Studies.StudyVisitsModule(), new BrightPAS.Modules.Studies.TrialSafetyModule(), new BrightPAS.Modules.Studies.TrialMedsModule(), new BrightPAS.Modules.Studies.BiobankModule(), new BrightPAS.Modules.Studies.ResearchFinanceModule(), new BrightPAS.Modules.Studies.ResearchDataModule(), new BrightPAS.Modules.Safety.MedRecModule(), new BrightPAS.Modules.Safety.SafeguardingModule(), new BrightPAS.Modules.Safety.ClinicalPhotosModule(), new BrightPAS.Modules.Safety.TheatreUtilModule(), new BrightPAS.Modules.LabRequests.LabRequestsModule(), new BrightPAS.Modules.LabRequests.SelfBookModule(), new BrightPAS.Modules.Performance.DataQualityModule(), new BrightPAS.Modules.Performance.BenchmarkingModule(), new BrightPAS.Modules.Performance.CostingModule(), new BrightPAS.Modules.Performance.RegistriesModule(), new BrightPAS.Modules.Performance.PopulationHealthModule()]);
builder.Services.AddScoped<BrightPAS.Core.Organisation.OrganisationService>();
builder.Services.AddScoped<BrightPAS.Modules.Equity.IActiveOutbreaks, BrightPAS.Web.Integration.InfectionControlOutbreaks>(); // 0.82.0
builder.Services.AddScoped<BrightPAS.Modules.Smart.IAssistEngine, BrightPAS.Web.Integration.AssistEngine>(); // 0.83.0
builder.Services.AddScoped<BrightPAS.Modules.Safety.IChartedMedicines, BrightPAS.Web.Integration.ChartedMedicines>(); // 0.84.0
builder.Services.AddScoped<BrightPAS.Web.Integration.RecordDigest>();
builder.Services.AddScoped<BrightPAS.Modules.Smart.IAlarmSink, BrightPAS.Web.Integration.AlarmSink>();
builder.Services.AddScoped<RoleAdminService>();
builder.Services.AddSingleton<BrightPAS.Web.Security.SessionRevocations>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<BrightPAS.Web.Security.RemoteAccessService>();
builder.Services.AddSingleton<BrightPAS.Web.Security.PatientGatewayService>(); // 0.42: patient gateway port (ADR 0059)
builder.Services.AddScoped<BrightPAS.Web.Security.MicrosoftSignInService>();
builder.Services.AddScoped<BrightPAS.Web.Security.OidcSignInService>(); // 0.48.0
builder.Services.AddScoped<BrightPAS.Web.Security.AuditForwarder>();
builder.Services.AddScoped<BrightPAS.Web.Security.DataResidencyService>();
builder.Services.AddScoped<BrightPAS.Web.Privacy.ComplianceService>(); // 0.50.0
builder.Services.AddScoped<BrightPAS.Web.Privacy.PrivacyRequestService>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Security.AuditForwardWorker>();
builder.Services.AddScoped<BrightPAS.Web.Security.KeyRecoveryService>();
builder.Services.AddScoped<BrightPAS.Web.Security.SystemHealthService>();
builder.Services.AddScoped<BrightPAS.Web.Security.ResilienceService>(); // 0.85.0
builder.Services.AddScoped<BrightPAS.Web.Security.MetricsService>();
builder.Services.AddSingleton<BrightPAS.Web.Security.RecoveryGate>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Security.AlertRuleWorker>();
builder.Services.AddScoped<BrightPAS.Web.Security.AccessService>(); // 0.86.0
builder.Services.AddHttpContextAccessor(); // 0.87.0 print locations
builder.Services.AddScoped<BrightPAS.Web.Security.PrintLocationService>();
builder.Services.AddScoped<BrightPAS.Modules.Patients.IPrinterRouting, BrightPAS.Web.Security.PrinterRouting>();
builder.Services.AddScoped<BrightPAS.Web.Security.ScimService>();
builder.Services.AddSingleton<BrightPAS.Web.Security.PasskeyStateSealer>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Security.AccessWorker>();
if (!string.IsNullOrWhiteSpace(keysPath)) builder.Services.AddHostedService<BrightPAS.Web.Security.KeyRecoveryWorker>(); // 0.41.0: sealed key copy for recovery
// Authenticator codes work once per account; only the automated test host turns this off (it signs one account in many times per window).
builder.Services.AddSingleton(sp => new BrightPAS.Identity.TotpReplayGuard(sp.GetRequiredService<TimeProvider>()) { Enabled = builder.Configuration.GetValue("Security:TotpReplayProtection", true) });
builder.Services.AddScoped<BrightPAS.Core.Setup.SettingsService>();
builder.Services.AddScoped<BrightPAS.Web.Api.UiPreferencesService>();
builder.Services.AddScoped<BrightPAS.Core.Localisation.TranslationService>();
builder.Services.AddScoped<BrightPAS.Web.Fhir.FhirServer>(); // 0.47.0
builder.Services.AddScoped<BrightPAS.Web.Api.RegionalService>();
builder.Services.AddScoped<BrightPAS.Web.Api.HospitalService>(); // 0.68.0
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightPAS.Web.Api.RegionalWorker>(); // 0.44.0
builder.Services.AddScoped<BrightPAS.Web.Security.SecureExportService>();
builder.Services.AddSingleton<BrightPAS.Modules.Patients.IDocumentCipher, BrightPAS.Web.Security.DataProtectionDocumentCipher>();
builder.Services.AddScoped<BrightPAS.Web.Integration.OffboardingService>();
builder.Services.AddSingleton<BrightPAS.Web.Integration.OutOfProcessOcrEngine>();
builder.Services.AddSingleton<BrightPAS.Web.Integration.IOcrEngine>(sp => sp.GetRequiredService<BrightPAS.Web.Integration.OutOfProcessOcrEngine>());
builder.Services.AddScoped<BrightPAS.Modules.Patients.IDocumentTextExtractor, BrightPAS.Web.Integration.DocumentTextExtractor>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.DocumentTextWorker>();
foreach (var t in new[] { typeof(BrightPAS.Web.Integration.TheatreMerge), typeof(BrightPAS.Web.Integration.FormsMerge), typeof(BrightPAS.Web.Integration.BillingMerge),
    typeof(BrightPAS.Web.Integration.LabsMerge), typeof(BrightPAS.Web.Integration.ReferralsMerge), typeof(BrightPAS.Web.Integration.LettersMerge),
    typeof(BrightPAS.Web.Integration.MigrationMerge), typeof(BrightPAS.Web.Integration.ESignMerge), typeof(BrightPAS.Web.Integration.ContactMerge), typeof(BrightPAS.Web.Integration.ProxyMerge), typeof(BrightPAS.Web.Integration.MedCertsMerge), typeof(BrightPAS.Web.Integration.RecordRequestsMerge), typeof(BrightPAS.Web.Integration.EligibilityMerge), typeof(BrightPAS.Web.Integration.EquityMerge), typeof(BrightPAS.Web.Integration.AuBillingMerge), typeof(BrightPAS.Web.Integration.VisitorsMerge), typeof(BrightPAS.Web.Integration.StaffHealthMerge), typeof(BrightPAS.Web.Integration.AiAssistMerge), typeof(BrightPAS.Web.Integration.PumpsMerge), typeof(BrightPAS.Web.Integration.AlarmsMerge), typeof(BrightPAS.Web.Integration.CabinetsMerge), typeof(BrightPAS.Web.Integration.AgedCareMerge), typeof(BrightPAS.Web.Integration.RehabMerge), typeof(BrightPAS.Web.Integration.StudiesMerge), typeof(BrightPAS.Web.Integration.StudyVisitsMerge), typeof(BrightPAS.Web.Integration.TrialSafetyMerge), typeof(BrightPAS.Web.Integration.TrialMedsMerge), typeof(BrightPAS.Web.Integration.BiobankMerge), typeof(BrightPAS.Web.Integration.MedRecMerge), typeof(BrightPAS.Web.Integration.SafeguardingMerge), typeof(BrightPAS.Web.Integration.ClinicalPhotosMerge), typeof(BrightPAS.Web.Integration.LabRequestsMerge), typeof(BrightPAS.Web.Integration.SelfBookMerge), typeof(BrightPAS.Web.Integration.RemindersMerge), typeof(BrightPAS.Web.Integration.PortalMerge), typeof(BrightPAS.Web.Integration.MessagingMerge), typeof(BrightPAS.Web.Integration.AssetsMerge), typeof(BrightPAS.Web.Integration.EmrMerge), typeof(BrightPAS.Web.Integration.EndoscopyMerge), typeof(BrightPAS.Web.Integration.ScribeMerge), typeof(BrightPAS.Web.Integration.DevicesMerge), typeof(BrightPAS.Web.Integration.QualityMerge), typeof(BrightPAS.Web.Integration.CodingMerge), typeof(BrightPAS.Web.Integration.EstimatesMerge), typeof(BrightPAS.Web.Integration.TriageMerge), typeof(BrightPAS.Web.Integration.MedicinesMerge), typeof(BrightPAS.Web.Integration.EBookingsMerge), typeof(BrightPAS.Web.Integration.ConsentMerge), typeof(BrightPAS.Web.Integration.FollowUpMerge), typeof(BrightPAS.Web.Integration.ClaimsMerge), typeof(BrightPAS.Web.Integration.PaymentsMerge), typeof(BrightPAS.Web.Integration.PrescribingMerge), typeof(BrightPAS.Web.Integration.ImagingMerge), typeof(BrightPAS.Web.Integration.NursingMerge), typeof(BrightPAS.Web.Integration.EdMerge), typeof(BrightPAS.Web.Integration.BedsMerge), typeof(BrightPAS.Web.Integration.OutpatientsMerge), typeof(BrightPAS.Web.Integration.PharmacyMerge), typeof(BrightPAS.Web.Integration.RadiologyMerge), typeof(BrightPAS.Web.Integration.LisMerge), typeof(BrightPAS.Web.Integration.RevenueMerge), typeof(BrightPAS.Web.Integration.DrgMerge), typeof(BrightPAS.Web.Integration.EmpiMerge), typeof(BrightPAS.Web.Integration.PublicHealthMerge), typeof(BrightPAS.Web.Integration.ServicesMerge), typeof(BrightPAS.Web.Integration.RecordsMerge), typeof(BrightPAS.Web.Integration.PopulationMerge) })
    builder.Services.AddScoped(typeof(BrightPAS.Modules.Patients.IPatientMergeParticipant), t);
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.HealthLinkWorker>();
builder.Services.AddScoped<BrightPAS.Web.Licensing.ModuleSetupService>();
// Demonstration data (0.12.3): loaded once when Setup asks for it on a new database.
builder.Services.AddScoped<BrightPAS.Web.Demo.DemoDataSeeder>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Demo.DemoDataWorker>();
builder.Services.AddSingleton<BrightPAS.Modules.Reminders.ISecretProtector, BrightPAS.Web.Integration.DataProtectionSecretProtector>();
// Installation defaults chosen in Setup (Reminders:SmsProvider / Reminders:EmailProvider); Modica + SMTP when not set.
builder.Services.AddSingleton(new BrightPAS.Modules.Reminders.ReminderDefaults(
    builder.Configuration.GetValue("Reminders:SmsProvider", BrightPAS.Modules.Reminders.SmsProvider.Modica),
    builder.Configuration.GetValue("Reminders:EmailProvider", BrightPAS.Modules.Reminders.EmailProvider.Smtp)));
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.ReminderWorker>();
if (builder.Environment.IsEnvironment("Testing")) builder.Services.AddHostedService<BrightPAS.Web.Integration.MllpListener>(); else builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.MllpListener>();
// Messaging engine (ADR 0021): fo-dicom networking, live listener state, inbound pipeline and the engine host.
FellowOakDicom.IServiceCollectionExtension.AddFellowOakDicom(builder.Services);
builder.Services.AddSingleton<BrightPAS.Web.Integration.MessagingRuntime>();
builder.Services.AddScoped<BrightPAS.Web.Integration.MessagingPipeline>();
builder.Services.AddScoped<BrightPAS.Web.Integration.FileImportService>();
builder.Services.AddScoped<BrightPAS.Web.Integration.EdBedsLink>();
builder.Services.AddScoped<BrightPAS.Web.Integration.ClinicBedsLink>();
builder.Services.AddScoped<BrightPAS.Web.Integration.KioskArrivals>(); // 0.73.0
builder.Services.AddScoped<BrightPAS.Web.Integration.CommandCentre>(); // 0.74.0
builder.Services.AddScoped<BrightPAS.Web.Integration.InteropLinks>(); // 0.75.0
builder.Services.AddHttpClient("interop", c => c.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddSingleton<BrightPAS.Modules.Insight.IReportData, BrightPAS.Web.Integration.ReportDatasets>(); // 0.76.0
builder.Services.AddScoped<BrightPAS.Web.Integration.PerformanceLinks>(); // 0.77.0
builder.Services.AddScoped<BrightPAS.Web.Integration.AdoptionLinks>(); // 0.79.0
builder.Services.AddScoped<BrightPAS.Web.Integration.LabRequestLinks>(); // 0.80.0
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.LabRequestWorker>(); // 0.80.0
builder.Services.AddSingleton<BrightPAS.Web.Integration.PopulationLinks>(); // 0.77.0
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.PublicHealthLabWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.UnusualActivityWorker>(); // 0.79.0
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.WarehouseWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.PageEscalationWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.AlarmEscalationWorker>(); // 0.83.0
builder.Services.AddScoped<BrightPAS.Web.Integration.RisPacsLink>();
builder.Services.AddScoped<BrightPAS.Web.Integration.LisLabsLink>();
builder.Services.AddScoped<BrightPAS.Web.Integration.OrdersLink>(); // 0.69.0
builder.Services.AddScoped<BrightPAS.Web.Integration.CodingDrgLink>();
builder.Services.AddSingleton<BrightPAS.Modules.Analytics.IMeasureSource, BrightPAS.Web.Integration.AnalyticsMeasures>();
builder.Services.AddScoped<BrightPAS.Web.Integration.InfectionContacts>();
builder.Services.AddScoped<BrightPAS.Web.Integration.BedCleaningLink>();
builder.Services.AddSingleton<BrightPAS.Web.Integration.DowntimeGate>();
builder.Services.AddScoped<BrightPAS.Web.Integration.DowntimePack>();
builder.Services.AddScoped<BrightPAS.Web.Integration.RecordsData>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.RecordsWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.AnalyticsWorker>();
builder.Services.AddSingleton<BrightPAS.Modules.Quality.IIndicatorCalculators, BrightPAS.Web.Integration.QualityIndicatorCalculators>();
builder.Services.AddScoped<BrightPAS.Web.Integration.VideoArchive>();
// Procedure estimates (0.21.0, ADR 0034): printed estimate, mail through the Reminders mail server, held-email outbox worker.
builder.Services.AddSingleton<BrightPAS.Modules.Estimates.IEstimatePdf, BrightPAS.Web.Pdf.EstimatePdf>();
builder.Services.AddScoped<BrightPAS.Modules.Estimates.IEstimateMailer, BrightPAS.Web.Integration.EstimateMailer>();
builder.Services.AddScoped<BrightPAS.Web.Integration.EstimateInvoicer>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.EstimatesWorker>();
builder.Services.AddScoped<BrightPas.Accounting.IHostFeed, BrightPAS.Web.Integration.AccountingFeed>(); // ADR 0111: invoices and payments into the books
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.AccountingWorker>();
// Patient triage (0.22.0, ADR 0035): booking hold until sign-off, re-triage scan.
builder.Services.AddScoped<BrightPAS.Core.Modules.IBookingConfirmGate, BrightPAS.Web.Integration.TriageBookingGate>();
// Medicines and medicine safety (0.27.0, ADR 0040): checks before a medicine is charted in the eMR.
builder.Services.AddScoped<BrightPAS.Web.Integration.MedicineFactsProvider>();
builder.Services.AddScoped<BrightPAS.Core.Modules.IMedicineSafetyCheck, BrightPAS.Web.Integration.MedicineSafetyGate>();
builder.Services.AddHttpClient("nzf", c => { c.Timeout = TimeSpan.FromMinutes(5); c.DefaultRequestHeaders.UserAgent.ParseAdd("BrightPAS-NZF-import"); });
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.NzfWorker>();
// E-consent (0.29.0, ADR 0042): signed consent PDF; optional booking gate (off by default).
builder.Services.AddSingleton<BrightPAS.Modules.Consent.IConsentPdf, BrightPAS.Web.Pdf.ConsentPdf>();
builder.Services.AddScoped<BrightPAS.Core.Modules.IBookingConfirmGate, BrightPAS.Web.Integration.ConsentBookingGate>();
// Online payments and statements (0.30.0, ADR 0043)
builder.Services.AddSingleton<BrightPAS.Modules.Payments.IStatementPdf, BrightPAS.Web.Pdf.StatementPdf>();
builder.Services.AddSingleton<BrightPAS.Modules.Payments.IWindcaveApi, BrightPAS.Web.Integration.HttpWindcaveApi>();
builder.Services.AddHttpClient("windcave", c => c.Timeout = TimeSpan.FromSeconds(30));
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.PaymentsWorker>();
// Imaging (PACS) (0.37.0, ADR 0050): watched network folder for DICOM files (the vendor link comes later).
builder.Services.AddSingleton<BrightPAS.Web.Integration.ImagingFolderWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob(sp => sp.GetRequiredService<BrightPAS.Web.Integration.ImagingFolderWorker>(), "ImagingFolderWorker");
// Prescribing and barcode medicine checks (0.31.0, ADR 0044): the barcode check runs with the medicine checks; prescription PDF; NZePS client.
builder.Services.AddScoped<BrightPAS.Core.Modules.IMedicineSafetyCheck, BrightPAS.Web.Integration.BcmaGate>();
builder.Services.AddSingleton<BrightPAS.Modules.Prescribing.IPrescriptionPdf, BrightPAS.Web.Pdf.PrescriptionPdf>();
builder.Services.AddSingleton<BrightPAS.Modules.Prescribing.INzepsApi, BrightPAS.Web.Integration.HttpNzepsApi>();
builder.Services.AddHttpClient("nzeps", c => c.Timeout = TimeSpan.FromSeconds(30));
// Bookings from specialists' rooms (0.28.0, ADR 0041): email the rooms contact when the booking office asks, accepts or declines; watched folder for practice-system files.
builder.Services.AddScoped<BrightPAS.Modules.EBookings.IEBookingNotifier, BrightPAS.Web.Integration.EBookingEmailNotifier>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.EBookingFolderWorker>();
builder.Services.AddScoped<BrightPAS.Modules.FollowUp.IOperationFacts, BrightPAS.Web.Integration.OperationFactsProvider>();
builder.Services.AddScoped<BrightPAS.Modules.Forms.IFormDataSink, BrightPAS.Web.Integration.FormDataSink>();
builder.Services.AddScoped<BrightPAS.Modules.Research.IDatasetSource, BrightPAS.Web.Reporting.EpisodesDataset>();
builder.Services.AddScoped<BrightPAS.Modules.Research.IDatasetSource, BrightPAS.Web.Reporting.SsiDataset>();
builder.Services.AddScoped<BrightPAS.Modules.Research.IDatasetSource, BrightPAS.Web.Reporting.FollowUpDataset>();
builder.Services.AddScoped<BrightPAS.Web.Journey.JourneyService>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.TriageWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.FollowUpWorker>();
builder.Services.AddHttpClient("messaging", c => c.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient("ai", c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddHttpClient("xero", c => c.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient("identity", c => c.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpClient(BrightPAS.Web.Security.MicrosoftSignInService.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpClient("funder", c => c.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddSingleton<BrightPAS.Modules.Claims.IXeroApi, BrightPAS.Web.Integration.HttpXeroApi>();
builder.Services.AddSingleton<BrightPAS.Modules.Claims.ITerminalApi, BrightPAS.Web.Integration.HttpTerminalApi>();
builder.Services.AddSingleton<BrightPAS.Modules.Claims.IFunderApi, BrightPAS.Web.Integration.FhirFunderApi>();
builder.Services.AddSingleton<BrightPAS.Web.Integration.HealthNzIdentityClient>();
builder.Services.AddScoped<BrightPAS.Web.Integration.SimulatorIdentityClient>();
builder.Services.AddScoped<BrightPAS.Web.Integration.HealthIdentityService>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.ClaimsWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.MessagingHost>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Api.BatchJobWorker>(); // 0.52.0
builder.Services.AddSingleton<BrightPAS.Web.Integration.EndoscopyDicomHost>();
builder.Services.AddSingleton<BrightPAS.Web.Integration.ScribeEngines>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob(sp => sp.GetRequiredService<BrightPAS.Web.Integration.EndoscopyDicomHost>(), "EndoscopyDicomHost");
builder.Services.AddSingleton<BrightPAS.Web.Integration.PacsDicomHost>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob(sp => sp.GetRequiredService<BrightPAS.Web.Integration.PacsDicomHost>(), "PacsDicomHost");
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.DevicesWorker>();
if (!builder.Environment.IsEnvironment("Testing")) builder.Services.AddBackgroundJob<BrightPAS.Web.Integration.CssdLogWatcher>();
builder.Services.AddPasAuthentication(builder.Environment);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var apiPerMinute = builder.Configuration.GetValue("Security:ApiRequestsPerMinute", 1500);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // 0.78.0 (ADR 0095): flood protection for the whole API – per signed-in session (a hospital's staff share one internet address),
    // otherwise per address. Generous for people; a script hammering the server is slowed to a stop. 0 turns it off.
    if (apiPerMinute > 0)
        o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        {
            if (!ctx.Request.Path.StartsWithSegments("/api")) return RateLimitPartition.GetNoLimiter("static");
            var session = ctx.Request.Cookies["__Host-brightpas"] ?? ctx.Request.Cookies["brightpas"];
            var key = session is { Length: > 20 } ? "s:" + session[^20..] : "a:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown");
            return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions { PermitLimit = apiPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
        });
    // Sign-in and set-up: per client IP (security test 0.26.0 – a single shared window let one attacker block every user's sign-in).
    // Per-account guessing is stopped separately by lockout after 5 failures.
    o.AddPolicy("setup", ctx => RateLimitPartition.GetFixedWindowLimiter("setup:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter("auth:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // Patient-facing questionnaire links: per client IP. Kept separate from vendor callbacks so a burst of
    // SMS delivery receipts can never lock patients out of their forms (and vice versa).
    // 0.46.0: screen formats and words (/api/regional, /api/i18n) are fetched on every page load by every computer behind the
    // hospital's one internet address, so they get a generous limit of their own (they hold no patient or staff information).
    o.AddPolicy("formats", ctx => RateLimitPartition.GetFixedWindowLimiter("formats:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 3000, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("patient-links", ctx => RateLimitPartition.GetFixedWindowLimiter("links:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 40, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // Patient portal links: per client IP, separate from questionnaire links.
    o.AddPolicy("patient-portal", ctx => RateLimitPartition.GetFixedWindowLimiter("portal:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // 0.85.0 monitoring tools reading /metrics: per client IP.
    // 0.86.0 SCIM user sync from an identity provider: per client IP, sized for a full sync.
    o.AddPolicy("scim", ctx => RateLimitPartition.GetFixedWindowLimiter("scim:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("metrics", ctx => RateLimitPartition.GetFixedWindowLimiter("metrics:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // SMS vendor callbacks (replies and delivery receipts): per client IP, sized for vendor bursts.
    o.AddPolicy("vendor-callbacks", ctx => RateLimitPartition.GetFixedWindowLimiter("hooks:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // Inbound REST interfaces (other systems posting messages): per client IP, sized for interface volumes.
    // MCP server for AI tools: per client IP.
    o.AddPolicy("mcp", ctx => RateLimitPartition.GetFixedWindowLimiter("mcp:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // 0.47.0 FHIR API (other systems on the staff network): per client IP.
    o.AddPolicy("fhir", ctx => RateLimitPartition.GetFixedWindowLimiter("fhir:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("integration-in", ctx => RateLimitPartition.GetFixedWindowLimiter("in:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 600, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    // NHI/HPI lookups: per signed-in user, protecting the Health NZ quota and limiting bulk look-ups of identities.
    o.AddPolicy("lookups", ctx => RateLimitPartition.GetFixedWindowLimiter("nhi:" + (ctx.User.Identity?.Name ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// 0.38.0: every database context type, for "Move the database" (copies each one's tables).
builder.Services.AddSingleton(new BrightPAS.Web.Database.PasContextCatalogue(builder.Services.Select(d => d.ServiceType)
    .Where(t => typeof(DbContext).IsAssignableFrom(t) && t != typeof(DbContext) && !t.IsAbstract).Distinct().ToList(), dbProvider, switchFile));
builder.Services.AddSingleton<BrightPAS.Web.Database.DatabaseMoveService>();
var app = builder.Build();
FellowOakDicom.DicomSetupBuilder.UseServiceProvider(BrightPAS.Web.Integration.DicomRuntime.UnderTest ? BrightPAS.Web.Integration.DicomRuntime.Shared : app.Services);

// Idempotent start-up seeding: default roles and, on a brand-new installation, the TDS organisation structure.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<RoleSeeder>().EnsureDefaultRolesAsync();
    var core = scope.ServiceProvider.GetRequiredService<PasDbContext>();
    if (!await core.Organisations.AnyAsync())
    {
        core.Organisations.Add(BrightPAS.Core.Organisation.TdsDefaultSetup.Create());
        await core.SaveChangesAsync();
    }
    await scope.ServiceProvider.GetRequiredService<BrightPAS.Web.Licensing.LicensingService>().RefreshAsync(heartbeat: true);
}

// 0.78.0 (ADR 0095): check this copy's program files against the vendor-signed list before taking requests.
if (BrightPAS.Web.Security.ProgramIntegrity.Result(app.Environment.ContentRootPath, force: true) is { Status: "fail" } badFiles)
    app.Logger.LogCritical("PROGRAM FILES CHANGED – possible tampering: {Detail}", badFiles.Detail);
app.UsePasErrorHandling();
// 0.87.0 (ADR 0104): behind a Kubernetes ingress or load balancer that ends HTTPS, believe its X-Forwarded-Proto – only from the listed
// proxy networks (Hosting:ProxyNetworks, e.g. 10.0.0.0/8). The client address itself is still worked out by RemoteAccessService.
if (builder.Configuration["Hosting:ProxyNetworks"] is { Length: > 0 } proxyNets)
{
    var fo = new Microsoft.AspNetCore.Builder.ForwardedHeadersOptions { ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto };
    fo.KnownIPNetworks.Clear(); fo.KnownProxies.Clear();
    foreach (var n in proxyNets.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        if (System.Net.IPNetwork.TryParse(n, out var net)) fo.KnownIPNetworks.Add(net);
    app.UseForwardedHeaders(fo);
}
app.UseHttpsOnly(builder.Configuration.GetValue("Https:Port", 443), builder.Configuration.GetValue("Hosting:PlainHealthProbes", false));
app.UsePatientGateway(); // 0.42: the gateway port answers the gateway only, and only patient addresses
app.UseRemoteAccess(); // 0.40.0: real client address behind a tunnel; some areas on site only
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "no-referrer";
    h["Permissions-Policy"] = "camera=(self), microphone=(self), geolocation=()"; // camera: endoscopy capture card; microphone: BrightPAS Scribe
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
app.UseAccountingPageFallback(); // ADR 0110
app.UseAuthentication();
app.UseAuthorization();
BrightPAS.Web.Database.DatabaseMoveGuard.UseDatabaseMoveGuard(app); // 0.38.0: while a database copy runs, changes are refused so the copy is complete
app.Use(async (ctx, next) => // 0.85.0: recovery mode – areas not yet restored say "coming back soon"
{
    if (await ctx.RequestServices.GetRequiredService<BrightPAS.Web.Security.RecoveryGate>().HeldAsync(ctx.Request.Path, ctx.RequestAborted) is { } held)
    {
        ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await ctx.Response.WriteAsJsonAsync(new { errors = new[] { held }, recovering = true });
        return;
    }
    await next();
});
app.Use(async (ctx, next) => // 0.66.0: read-only mode during a declared downtime
{
    if (BrightPAS.Web.Integration.DowntimeGate.IsChange(ctx.Request) && await ctx.RequestServices.GetRequiredService<BrightPAS.Web.Integration.DowntimeGate>().StateAsync(ctx.RequestAborted) is { ReadOnly: true } dt)
    {
        ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await ctx.Response.WriteAsJsonAsync(new { errors = new[] { $"BrightPAS is read-only during downtime ({dt.Reason}). Use paper forms and enter them afterwards." } });
        return;
    }
    await next();
});

// Website log for administrators (no patient data is written to the log).
app.MapGet("/api/admin/logs", (string? level, int? take, IConfiguration config) =>
    Results.Ok(BrightPAS.Web.Security.PasLogging.Recent(config, level ?? "WRN", Math.Clamp(take ?? 200, 1, 1000)))).RequireAuthorization(Permissions.UsersManage);

// Liveness check used by the installer and monitoring.
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "BrightPAS", version = typeof(Program).Assembly.GetName().Version?.ToString() })).AllowAnonymous();

// First administrator set-up (one-time code from the installer; MFA required before the code is used up).
app.MapGet("/api/setup/status", async (PasDbContext core, Microsoft.AspNetCore.Identity.UserManager<PasUser> users) =>
{
    var state = await core.SetupState.SingleOrDefaultAsync(s => s.Id == 1);
    var adminReady = (await users.GetUsersInRoleAsync(DefaultRoles.SystemAdministrator)).Any(u => u.TwoFactorEnabled);
    // Demonstration systems only (never set on a real installation): show the shared demo sign-in details on the sign-in page.
    var demoSettings = await core.Settings.AsNoTracking().Where(x => x.Key == BrightPAS.Web.Demo.DemoDataSeeder.StateKey || x.Key == "demo.banner" || x.Key == "training.copy").ToDictionaryAsync(x => x.Key, x => x.Value);
    var demoState = demoSettings.GetValueOrDefault(BrightPAS.Web.Demo.DemoDataSeeder.StateKey) ?? (demoSettings.GetValueOrDefault("demo.banner") == "true" ? "done" : null);
    object? demo = demoState is null ? null : new
    {
        state = demoState,
        password = demoState == "done" ? BrightPAS.Web.Demo.DemoAccounts.Password : null,
        authenticatorSecret = demoState == "done" ? BrightPAS.Web.Demo.DemoAccounts.TotpSecret : null,
        accounts = demoState == "done" ? BrightPAS.Web.Demo.DemoAccounts.All.Select(a => new { a.UserName, a.DisplayName, a.Purpose }) : null
    };
    return Results.Ok(new { firstAdminNeeded = demoState is null && !adminReady && state?.BootstrapCodeHash is not null && state.BootstrapCodeUsedAt is null, demo, trainingCopy = demoSettings.GetValueOrDefault("training.copy") == "on" });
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
app.MapOidcSignIn(); // 0.48.0
app.MapAuditForwarding();
app.MapDataResidency();
BrightPAS.Web.Privacy.ComplianceEndpoints.MapCompliance(app);
app.MapBatchJobs();
app.MapSystemHealth();
app.MapPatientEndpoints();
app.MapOrganisationEndpoints();
app.MapAdminEndpoints();
app.MapDisplayEndpoints();
app.MapLanguageEndpoints();
app.MapRegionalEndpoints();
app.MapHospitalEndpoints();
BrightPAS.Web.Fhir.FhirEndpoints.MapFhirEndpoints(app); // 0.47.0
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
app.MapEdEndpoints();
app.MapBedsEndpoints();
app.MapOutpatientsEndpoints();
app.MapPharmacyEndpoints();
app.MapRadiologyEndpoints();
app.MapLisEndpoints();
app.MapRevenueEndpoints();
app.MapDrgEndpoints();
app.MapEmpiEndpoints();
app.MapAnalyticsEndpoints();
app.MapPublicHealthEndpoints();
app.MapServicesEndpoints();
app.MapRecordsEndpoints();
app.MapDicomEndpoints();
app.MapDicomWebEndpoints();
app.MapOrdersEndpoints();
app.MapSpecialtiesEndpoints(); // 0.70.0
app.MapMedicineEndpoints(); // 0.71.0
app.MapPackEndpoints(); // 0.72.0
app.MapAppsEndpoints(); // 0.73.0
app.MapCareEndpoints(); // 0.74.0
app.MapInteropEndpoints(); // 0.75.0
app.MapInsightEndpoints(); // 0.76.0
app.MapPerformanceEndpoints(); // 0.77.0
app.MapAdoptionEndpoints(); // 0.79.0
app.MapLabRequestEndpoints(); // 0.80.0
app.MapEngagementEndpoints(); // 0.81.0
app.MapEquityEndpoints(); // 0.82.0
app.MapSmartEndpoints(); // 0.83.0
app.MapSafetyEndpoints(); // 0.84.0
app.MapStudiesEndpoints(); // 0.88.0
app.MapAgedCareEndpoints(); // 0.91.0
app.MapAccounting(); // ADR 0110: screens and API of the shared accounting library
app.MapResearch2Endpoints(); // 0.89.0
app.MapResilienceEndpoints(); // 0.85.0
app.MapAccessEndpoints(); // 0.86.0
BrightPAS.Web.Privacy.OncReadiness.MapOncEndpoints(app);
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
catch (Exception ex) when (ex is not OperationCanceledException) { BrightPAS.Web.Security.PasLogging.StartupFailed(ex, builder.Configuration); throw; }

/// <summary>Request body for POST /api/setup/first-admin/start.</summary>
internal sealed record StartFirstAdmin(string Code, string UserName, string DisplayName, string Password);
/// <summary>Request body for POST /api/setup/first-admin/complete.</summary>
internal sealed record CompleteFirstAdmin(string Code, string UserName, string TotpCode);

/// <summary>Starts the web site: registers modules, security, workers and endpoints. The order of the middleware matters.</summary>
public partial class Program;
