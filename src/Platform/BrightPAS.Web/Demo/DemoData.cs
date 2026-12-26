using BrightPAS.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BrightPAS.Core.Data;
using BrightPAS.Core.Organisation;
using BrightPAS.Core.Patients;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using BrightPAS.Modules.Billing;
using BrightPAS.Modules.Forms;
using BrightPAS.Modules.Labs;
using BrightPAS.Modules.Patients;
using BrightPAS.Modules.Referrals;
using BrightPAS.Modules.Theatre;
using Ast = BrightPAS.Modules.Assets;
using Cred = BrightPAS.Modules.Credentialing;
using Emr = BrightPAS.Modules.Emr;
using Endo = BrightPAS.Modules.Endoscopy;
using Scr = BrightPAS.Modules.Scribe;
using Dev = BrightPAS.Modules.Devices;
using Qm = BrightPAS.Modules.Quality;
using Cod = BrightPAS.Modules.Coding;
using Est = BrightPAS.Modules.Estimates;
using Let = BrightPAS.Modules.Letters;
using EdM = BrightPAS.Modules.Ed;
using BedM = BrightPAS.Modules.Beds;
using Opd = BrightPAS.Modules.Outpatients;
using Ph = BrightPAS.Modules.Pharmacy;
using Ris = BrightPAS.Modules.Radiology;
using Lis = BrightPAS.Modules.Lis;
using Rcm = BrightPAS.Modules.Revenue;
using DrgM = BrightPAS.Modules.Drg;
using EmpiM = BrightPAS.Modules.Empi;
using PhM = BrightPAS.Modules.PublicHealth;
using Msg = BrightPAS.Modules.Messaging;
using Por = BrightPAS.Modules.Portal;
using Rem = BrightPAS.Modules.Reminders;
using Ros = BrightPAS.Modules.Rostering;
using Meds = BrightPAS.Modules.Medicines;
using EB = BrightPAS.Modules.EBookings;
using Nur = BrightPAS.Modules.Nursing;

using Ord = BrightPAS.Modules.Orders;
using Spec = BrightPAS.Modules.Specialties;
using Medi = BrightPAS.Modules.Medicine;
namespace BrightPAS.Web.Demo;

/// <summary>Sign-in details for the demonstration accounts (shown by Setup and on the sign-in page of a demo system).</summary>
public static class DemoAccounts
{
    /// <summary>Every demonstration account uses this password.</summary>
    public const string Password = "Demo-Passphrase-2026";
    /// <summary>Shared authenticator-app secret (base32) for every demonstration account – add it once to an authenticator app.</summary>
    public const string TotpSecret = "BRIGHTPASDEMOKEY";
    public static string OtpAuthUri => $"otpauth://totp/BrightPAS%20demo?secret={TotpSecret}&issuer=BrightPAS%20demo&digits=6&period=30";

    /// <summary>One demonstration account: user name, name and roles.</summary>
    public sealed record Account(string UserName, string DisplayName, string[] Roles, string Purpose);

    public static readonly IReadOnlyList<Account> All =
    [
        new("admin", "Sam Carter (System Administrator)", [DefaultRoles.SystemAdministrator], "Set-up, users, modules, organisation"),
        new("privacy", "Jo Ellis (Privacy Officer)", [DefaultRoles.PrivacyOfficer], "Audit, break-glass review, merges"),
        new("reception", "Kiri Walker", [DefaultRoles.Reception], "Front desk: patients, bookings, letters, portal links"),
        new("reception2", "Megan Doyle", [DefaultRoles.Reception], "Second receptionist"),
        new("nurse", "Hana Ruawai RN", [DefaultRoles.Nurse], "Pre-admission, day-of-surgery, results"),
        new("nurse2", "Claire Bishop RN", [DefaultRoles.Nurse], "Theatre nurse"),
        new("nurse3", "Ana Faleolo RN", [DefaultRoles.Nurse], "Recovery nurse"),
        new("hreid", "Dr Hamish Reid", [DefaultRoles.Surgeon], "General surgeon"),
        new("pnatarajan", "Dr Priya Natarajan", [DefaultRoles.Surgeon], "General / colorectal surgeon and endoscopist"),
        new("twhitaker", "Dr Tom Whitaker", [DefaultRoles.Surgeon], "Orthopaedic hand surgeon"),
        new("mtipene", "Dr Mereana Tipene", [DefaultRoles.Surgeon], "Plastic surgeon"),
        new("slindqvist", "Dr Sarah Lindqvist", [DefaultRoles.Surgeon], "Gastroenterologist (endoscopy)"),
        new("bkowalski", "Dr Ben Kowalski", [DefaultRoles.Anaesthetist], "Anaesthetist"),
        new("fgrant", "Dr Fiona Grant", [DefaultRoles.Anaesthetist], "Anaesthetist"),
        new("rmehta", "Dr Raj Mehta", [DefaultRoles.Anaesthetist], "Anaesthetist (endoscopy sedation)"),
        new("cssd", "Lee Turner", [DefaultRoles.CssdTechnician], "Sterile services technician"),
        new("finance", "Grace Liu", [DefaultRoles.Finance], "Estimates, invoices, payments, fees"),
        new("pa", "Rachel Moore", [DefaultRoles.PracticeAssistant], "PA for Dr Reid and Dr Whitaker"),
        new("integration", "Chris Patel", [DefaultRoles.IntegrationAdministrator], "Interfaces, mappings, flows"),
        new("integration2", "Dana Fox", [DefaultRoles.IntegrationAdministrator], "Second approver for mapping changes"),
        new("roster", "Julie Martin", [DefaultRoles.RosterManager, DefaultRoles.Nurse], "Nurse manager – writes the roster"),
        new("loconnor", "Dr Liam O'Connor", [DefaultRoles.SpecialistPortal], "Visiting urologist (portal only)"),
        new("quality", "Morgan Hayes (Quality Manager)", [DefaultRoles.QualityManager], "Incidents, complaints, risks, actions, policies, indicators"),
        new("coder", "Ana Fale (Clinical Coder)", [DefaultRoles.ClinicalCoder], "Clinical coding, NMDS and NBRS files"),
        new("physio", "Sam Tane (Physiotherapist)", [DefaultRoles.AlliedHealth], "Allied health: referrals and contacts"),
        new("pharmacist", "Priya Shah (Pharmacist)", [DefaultRoles.Pharmacist], "Pharmacy: checks, dispensing, stock and controlled drugs"),
        new("radiographer", "Kim Lee (Radiographer)", [DefaultRoles.Radiographer], "Radiology: day list, arrivals, examinations"),
        new("radiologist", "Dr Maya Singh (Radiologist)", [DefaultRoles.Radiologist], "Radiology: vetting and reports"),
        new("scientist", "Alex Morgan (Laboratory scientist)", [DefaultRoles.Scientist], "Laboratory: specimens, results, quality control, authorisation"),
        new("support", "Sione Taufa (Support services)", [DefaultRoles.SupportServices], "Porter, cleaning, store and kitchen jobs"),
        new("occhealth", "Mere Tipene (Occupational health)", [DefaultRoles.OccupationalHealth], "Staff health: vaccinations, exposures, mask fit tests"),
        new("research", "Aroha Ngata (Research coordinator)", [DefaultRoles.ResearchCoordinator], "Research: studies, approvals, consent, study visits"),
        new("monitor", "Sam Patel (Research monitor, sponsor CRO)", [DefaultRoles.ResearchMonitor], "Outside study monitor: one study, initials and year of birth only"),
        new("contractor", "Pat Rivers (contract scrub nurse)", [DefaultRoles.TheatreStaff], "Contractor: My day, lists with initials only, own shifts"),
        new("kiosk", "Front entrance kiosk", [DefaultRoles.KioskDevice], "Patient self check-in kiosk (opens /kiosk/screen)"),
    ];
}

/// <summary>
/// Fills an EMPTY BrightPAS database with a realistic, fully set-up demonstration practice (all names, numbers and
/// people are invented; NHIs are test-range Z numbers). Everything is created through the same services the screens use,
/// so the data passes the same checks as data typed in by staff. Never runs on a database that already has users.
/// </summary>
public sealed class DemoDataSeeder(IServiceProvider sp, ILogger<DemoDataSeeder> log)
{
    public const string StateKey = "demo.state";          // requested | running | done | failed
    public const string DetailKey = "demo.detail";
    public const string Actor = "demo-loader";

    private readonly TimeProvider _clock = sp.GetRequiredService<TimeProvider>();
    private readonly Random _rng = new(20261111);
    private DateOnly _today;
    private readonly Dictionary<string, Guid> _clin = [];
    private readonly Dictionary<string, Guid> _loc = [];
    private readonly List<Patient> _patients = [];
    private readonly Dictionary<Guid, string> _practiceOf = [];

    private T S<T>() where T : notnull => sp.GetRequiredService<T>();

    /// <summary>What the demonstration data contains, written to the log.</summary>
    public sealed record Summary(int Users, int Patients, int Sessions, int Bookings, int Referrals, int Invoices, int Letters, int LabReports, int Messages);

    /// <summary>Fills a new system with invented patients and activity, using the same services as the screens. Refuses when any account exists.</summary>
    public async Task<Summary> RunAsync(CancellationToken ct = default)
    {
        var users = S<UserManager<PasUser>>();
        if (await users.Users.AnyAsync(ct)) throw new InvalidOperationException("Demonstration data can only be loaded into a new, empty BrightPAS database (this one already has user accounts).");
        _today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
        var start = _today.AddDays(-70);

        using (At(start.AddDays(-14), 9))
        {
            await OrganisationAsync(ct);
            await UsersAsync(ct);
            await SettingsAsync(ct);
            await GpPracticesAsync(ct);
            await PatientsAsync(ct);
            await CredentialingAsync(ct);
            await RosterSetupAsync(start, ct);
            await TheatreTemplatesAsync(start, ct);
        }
        await ReferralsAsync(ct);
        await BookingsAsync(ct);
        await AppointmentsAsync(ct);
        await FormsAsync(ct);
        await BillingAsync(ct);
        await LabsAsync(ct);
        await LettersAsync(ct);
        await PatientRecordsAsync(ct);
        await PortalAsync(ct);
        await EBookingsAsync(ct);
        await RosterActivityAsync(ct);
        await AssetsAsync(ct);
        await MedicinesAsync(ct);
        await EmrAsync(ct);
        await EndoscopyAsync(ct);
        await ScribeAsync(ct);
        await MessagingAsync(ct);
        await DevicesAsync(ct);
        await QualityAsync(ct);
        await CodingAsync(ct);
        await EstimatesAsync(ct);
        await TriageAsync(ct);
        await FollowUpAsync(ct);
        await ConsentAsync(ct);
        await PaymentsAsync(ct);
        await ImagingAsync(ct);
        await NursingAsync(ct);
        await EdAsync(ct);
        await BedsAsync(ct);
        await OutpatientsAsync(ct);
        await PharmacyAsync(ct);
        await RadiologyAsync(ct);
        await LaboratoryAsync(ct);
        await RevenueAsync(ct);
        await DrgAsync(ct);
        await EmpiAsync(ct);
        await PrescribingAsync(ct);
        await SafetyFormsResearchAsync(ct);
        await ClaimsAsync(ct);
        await RemindersAsync(ct);
        await PublicHealthAsync(ct);
        await ServicesAsync(ct);
        await RecordsAsync(ct);
        await DicomAsync(ct);
        await HospitalsAsync(ct);
        await OrdersAsync(ct);
        await SpecialtiesAsync(ct);
        await MedicineAsync(ct);
        await PacksAsync(ct);
        await AppsAsync(ct);
        await CareAsync(ct);
        await InteropAsync(ct);
        await InsightAsync(ct);
        await PerformanceAsync(ct);
        await AdoptionAsync(ct);
        await BloodTestsAndBookingAsync(ct);
        await EngagementAsync(ct);
        await EquityAsync(ct);
        await SmartAsync(ct);
        await SafetyAsync(ct);
        await StudiesAsync(ct);
        await AgedCareAsync(ct);
        await AccreditationAsync(ct);
        await ResilienceAsync(ct);
        await AccessAsync(ct);
        await DeploymentAsync(ct);
        await AnalyticsAsync(ct);
        await CompleteModuleSetupAsync(ct);

        var core = S<PasDbContext>();
        var summary = new Summary(await users.Users.CountAsync(ct), _patients.Count,
            await S<TheatreDbContext>().Sessions.CountAsync(ct), await S<TheatreDbContext>().Bookings.CountAsync(ct),
            await S<ReferralsDbContext>().Referrals.CountAsync(ct), await S<BillingDbContext>().Documents.CountAsync(d => d.Kind == DocumentKind.Invoice, ct),
            await S<Let.LettersDbContext>().Letters.CountAsync(ct), await S<LabsDbContext>().Reports.CountAsync(ct), await S<Msg.MsgDbContext>().Messages.CountAsync(ct));
        log.LogInformation("Demonstration data loaded: {Summary}", summary);
        return summary;
    }

    // ------------------------------------------------------------------ helpers

    private IDisposable At(DateOnly date, int hour, int minute = 0)
    {
        var local = date.ToDateTime(new TimeOnly(hour, minute));
        return DemoClock.At(NzTime.FromLocal(local));
    }

    private static void Ok(IReadOnlyList<string> errors, string what)
    {
        if (errors.Count > 0) throw new InvalidOperationException($"Demo data – {what}: {string.Join(" ", errors)}");
    }
    private static T Got<T>((T? Value, IReadOnlyList<string> Errors) r, string what) where T : class =>
        r.Value ?? throw new InvalidOperationException($"Demo data – {what}: {string.Join(" ", r.Errors)}");
    private static int Got((int? Value, IReadOnlyList<string> Errors) r, string what) =>
        r.Value ?? throw new InvalidOperationException($"Demo data – {what}: {string.Join(" ", r.Errors)}");
    private static void Ok(string? error, string what) { if (error is not null) throw new InvalidOperationException($"Demo data – {what}: {error}"); }
    private static T Must<T>(T? value, IReadOnlyList<string> errors, string what) where T : class
    {
        Ok(errors, what);
        return value ?? throw new InvalidOperationException($"Demo data – {what}: nothing was created.");
    }

    private T Pick<T>(IReadOnlyList<T> list) => list[_rng.Next(list.Count)];
    private bool Chance(double p) => _rng.NextDouble() < p;
    private static bool Weekday(DateOnly d) => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    // ------------------------------------------------------------------ organisation, users, settings

    private async Task OrganisationAsync(CancellationToken ct)
    {
        var org = S<OrganisationService>();
        Ok(await org.UpdateDetailsAsync(new OrganisationDetails("Tasman Day Surgery (DEMO)", "G00DEM-O", "Tasman Day Surgery – main site", "F00DEM-O",
            "1 Demonstration Way", null, "Richmond", "Nelson", "7020", "03 555 0100", "reception@demo.brightpas.nz"), Actor, ct), "organisation details");

        var core = S<PasDbContext>();
        var surgical = await core.Facilities.SingleAsync(f => f.Type == FacilityType.SurgicalSuite, ct);
        var site = await core.Sites.FirstAsync(ct);
        var endo = new Facility { SiteId = site.Id, Name = "Endoscopy suite", Type = FacilityType.Endoscopy };
        var clinic = new Facility { SiteId = site.Id, Name = "Outpatient clinic", Type = FacilityType.Clinic };
        core.Facilities.AddRange(endo, clinic);
        await core.SaveChangesAsync(ct);
        Ok((await org.SaveLocationAsync(new LocationEdit(null, endo.Id, "PR1", "Clinic 1 (endoscopy)", LocationType.ProcedureRoom, true, 15), Actor, ct)).Error, "procedure room");
        Ok((await org.SaveLocationAsync(new LocationEdit(null, clinic.Id, "CR1", "Consult room 1", LocationType.ConsultRoom, true, 60), Actor, ct)).Error, "consult room 1");
        Ok((await org.SaveLocationAsync(new LocationEdit(null, clinic.Id, "CR2", "Consult room 2", LocationType.ConsultRoom, true, 61), Actor, ct)).Error, "consult room 2");
        foreach (var l in await core.Locations.AsNoTracking().ToListAsync(ct)) _loc[l.Code] = l.Id;

        (string Key, string Name, ClinicianType Type, string Specialty, string Cpn, string Practice, string? User)[] people =
        [
            ("reid", "Dr Hamish Reid", ClinicianType.Surgeon, "General surgery", "11DEMA", "Reid Surgical (demo)", "hreid"),
            ("natarajan", "Dr Priya Natarajan", ClinicianType.Surgeon, "Colorectal surgery and endoscopy", "12DEMB", "Nelson Colorectal (demo)", "pnatarajan"),
            ("whitaker", "Dr Tom Whitaker", ClinicianType.Surgeon, "Orthopaedic hand surgery", "13DEMC", "Top of the South Hand Clinic (demo)", "twhitaker"),
            ("tipene", "Dr Mereana Tipene", ClinicianType.Surgeon, "Plastic and reconstructive surgery", "14DEMD", "Tipene Plastics (demo)", "mtipene"),
            ("lindqvist", "Dr Sarah Lindqvist", ClinicianType.Endoscopist, "Gastroenterology", "15DEME", "Tasman Gastro (demo)", "slindqvist"),
            ("oconnor", "Dr Liam O'Connor", ClinicianType.Surgeon, "Urology (visiting)", "16DEMF", "Marlborough Urology (demo)", "loconnor"),
            ("kowalski", "Dr Ben Kowalski", ClinicianType.Anaesthetist, "Anaesthesia", "21DEMG", "Nelson Anaesthetic Group (demo)", "bkowalski"),
            ("grant", "Dr Fiona Grant", ClinicianType.Anaesthetist, "Anaesthesia", "22DEMH", "Nelson Anaesthetic Group (demo)", "fgrant"),
            ("mehta", "Dr Raj Mehta", ClinicianType.Anaesthetist, "Anaesthesia and sedation", "23DEMJ", "Nelson Anaesthetic Group (demo)", "rmehta"),
        ];
        var colour = 0;
        foreach (var p in people)
        {
            var (c, errors) = await org.SaveClinicianAsync(new ClinicianEdit(null, p.Name, p.Type, p.Specialty, p.Cpn, "03 555 01" + (20 + colour), $"{p.Key}@demo.brightpas.nz",
                p.Practice, p.User, true, colour++), Actor, ct);
            _clin[p.Key] = Must(c, errors, "clinician " + p.Name).Id;
        }

        await org.AddExampleProceduresAsync(Actor, ct);
        (string Code, string Name, string Service, int Min, string An, bool Side)[] more =
        [
            ("TRIGGER", "Trigger finger release", "Surgical", 20, "Local", true),
            ("DUPUY", "Dupuytren's fasciectomy", "Surgical", 60, "Regional", true),
            ("GANGLION", "Excision of ganglion", "Surgical", 30, "Regional", true),
            ("BCC", "Excision of basal cell carcinoma with flap repair", "Surgical", 45, "Local", false),
            ("BLEPH", "Upper eyelid blepharoplasty", "Surgical", 60, "Local", false),
            ("SCAR", "Scar revision", "Surgical", 45, "General", false),
            ("CYSTO", "Flexible cystoscopy", "Surgical", 20, "Local", false),
            ("VASECT", "Vasectomy", "Surgical", 30, "Local", false),
            ("PILONID", "Pilonidal sinus excision", "Surgical", 45, "General", false),
            ("POLYPECT", "Colonoscopy with polypectomy", "Endoscopy", 45, "Sedation", false),
        ];
        foreach (var m in more)
            Ok((await org.SaveProcedureAsync(new ProcedureEdit(null, m.Code, m.Name, m.Service, m.Min, m.An, m.Side, null, true), Actor, ct)).Errors, "procedure " + m.Code);
        var fees = new Dictionary<string, string>
        {
            ["COLON"] = "COLON",
            ["GASTRO"] = "GASTRO",
            ["CARPAL"] = "CTR",
            ["INGHERNIA"] = "HERNIA",
            ["POLYPECT"] = "COLON",
            ["GASTROCOL"] = "GASTROCOL",
            ["LAPCHOLE"] = "LAPCHOLE",
            ["UMBHERNIA"] = "UMBHERNIA",
            ["SKINLES"] = "SKINLES",
            ["TRIGGER"] = "TRIGGER",
            ["BCC"] = "BCC",
            ["FLEXSIG"] = "FLEXSIG"
        };
        foreach (var p in await core.Procedures.Where(p => fees.Keys.Contains(p.Code)).ToListAsync(ct)) p.FeeCode = fees[p.Code];
        await core.SaveChangesAsync(ct);
    }

    private async Task UsersAsync(CancellationToken ct)
    {
        var users = S<UserManager<PasUser>>();
        var now = _clock.GetUtcNow();
        foreach (var a in DemoAccounts.All)
        {
            var u = new PasUser { UserName = a.UserName, DisplayName = a.DisplayName, Email = $"{a.UserName}@demo.brightpas.nz", EmailConfirmed = true, CreatedAt = now };
            var r = await users.CreateAsync(u, DemoAccounts.Password);
            if (!r.Succeeded) throw new InvalidOperationException($"Demo data – user {a.UserName}: {string.Join(" ", r.Errors.Select(e => e.Description))}");
            foreach (var role in a.Roles) { var rr = await users.AddToRoleAsync(u, role); if (!rr.Succeeded) throw new InvalidOperationException($"Demo data – role {role}: {string.Join(" ", rr.Errors.Select(e => e.Description))}"); }
            await users.SetAuthenticationTokenAsync(u, "[AspNetUserStore]", "AuthenticatorKey", DemoAccounts.TotpSecret);
            await users.SetTwoFactorEnabledAsync(u, true);
        }
        // The installer's one-time first-administrator code is no longer needed.
        var core = S<PasDbContext>();
        var state = await core.SetupState.SingleOrDefaultAsync(s => s.Id == 1, ct);
        if (state is null) core.SetupState.Add(state = new SetupState());
        state.BootstrapCodeUsedAt = now;
        await core.SaveChangesAsync(ct);
        await S<BrightPAS.Core.Audit.AuditWriter>().WriteAsync(Actor, "Create", "User", "demo", reason: $"{DemoAccounts.All.Count} demonstration accounts", ct: ct);
    }

    private async Task SettingsAsync(CancellationToken ct)
    {
        var settings = S<SettingsService>();
        await settings.SetAsync("demo.banner", "true", Actor, ct);

        var billing = S<BillingService>();
        Ok(await billing.UpdateSettingsAsync(40, 20, 15, 30, 20, "123-456-789", "02-0800-0123456-000 (DEMO)", Actor, ct), "billing settings");
        await billing.SeedExampleFeesAsync(ct);
        foreach (var f in new[]
                 {
                     new FeeItem { Code = "LAPCHOLE", Description = "Laparoscopic cholecystectomy – procedure fee", Price = 4200m, Split = true },
                     new FeeItem { Code = "UMBHERNIA", Description = "Umbilical hernia repair – procedure fee", Price = 2600m, Split = true },
                     new FeeItem { Code = "SKINLES", Description = "Excision of skin lesion – procedure fee", Price = 690m, Split = true },
                     new FeeItem { Code = "TRIGGER", Description = "Trigger finger release – procedure fee", Price = 1250m, Split = true },
                     new FeeItem { Code = "BCC", Description = "BCC excision with flap – procedure fee", Price = 1650m, Split = true },
                     new FeeItem { Code = "FLEXSIG", Description = "Flexible sigmoidoscopy – procedure fee", Price = 780m, Split = true },
                     new FeeItem { Code = "GASTROCOL", Description = "Gastroscopy and colonoscopy – procedure fee", Price = 2150m, Split = true },
                     new FeeItem { Code = "CONSULT", Description = "Specialist consultation", Price = 260m, Split = true, SurgeonPercent = 100, AnaesthetistPercent = 0 },
                     new FeeItem { Code = "ANAES-REV", Description = "Pre-anaesthetic review", Price = 180m, Split = true, SurgeonPercent = 0, AnaesthetistPercent = 100 },
                 })
            Ok(await billing.SaveFeeAsync(f, Actor, ct), "fee " + f.Code);

        Ok(await S<ReferralService>().UpdateSettingsAsync(30, 90, 120, Actor, ct), "waiting-time targets");
        Ok(await S<ReferralService>().UpdateNbrsCodesAsync(new ReferralService.NbrsCodes("DEMO", "DEMO1", "S00", "M10"), Actor, ct), "NBRS codes");

        await S<Let.LetterService>().EnsureDefaultTemplatesAsync(ct);
        Ok(await S<Let.HealthLinkService>().UpdateSettingsAsync(new Let.HealthLinkSettingsEdit(Let.HealthLinkMode.TestOutbox, "tdsdemo", null, null), Actor, ct), "HealthLink settings");

        var labels = S<LabelService>();
        Ok(await labels.SavePrinterAsync(new PrinterEdit(null, "Admissions wristbands (Zebra)", PrinterKind.Wristband, "192.168.1.160", 9100, 300, 25, 254, true, true), Actor, ct), "wristband printer");
        Ok(await labels.SavePrinterAsync(new PrinterEdit(null, "Reception labels (Zebra)", PrinterKind.Label, "192.168.1.161", 9100, 203, 57, 32, true, true), Actor, ct), "label printer");
        Ok(await labels.SavePrinterAsync(new PrinterEdit(null, "Nurses' station labels (DYMO)", PrinterKind.Label, "", 0, 300, 57, 32, false, true, PrinterLanguage.Dymo, "11354"), Actor, ct), "DYMO printer");
    }

    private static readonly (string Name, string Hpi, string Edi, string Address, string City)[] Practices =
    [
        ("Richmond Family Health (demo)", "F0DEM1-A", "richfam", "20 Queen Street", "Richmond"),
        ("Stoke Medical Centre (demo)", "F0DEM2-B", "stokemc", "5 Main Road", "Stoke"),
        ("Nelson City Doctors (demo)", "F0DEM3-C", "nelcity", "100 Hardy Street", "Nelson"),
        ("Motueka Health (demo)", "F0DEM4-D", "motuhlth", "12 High Street", "Motueka"),
        ("Brightwater Medical (demo)", "F0DEM5-E", "brightmd", "3 Ellis Street", "Brightwater"),
        ("Wakefield Health Centre (demo)", "F0DEM6-F", "wakehc", "40 Edward Street", "Wakefield"),
    ];

    private async Task GpPracticesAsync(CancellationToken ct)
    {
        var letters = S<Let.LetterService>();
        foreach (var p in Practices)
            Ok(await letters.SavePracticeAsync(new Let.PracticeEdit(null, p.Name, p.Hpi, p.Edi, p.Address, null, p.City, "70" + _rng.Next(10, 99), "03 555 02" + _rng.Next(10, 99),
                $"{p.Edi}@demo.brightpas.nz", Let.DeliveryChannel.HealthLink, true), Actor, ct), "GP practice " + p.Name);
    }

    // ------------------------------------------------------------------ patients

    private static readonly (string Family, string Given, char Sex, string Eth)[] People =
    [
        ("Ngātai", "Aroha Mere", 'F', "21"), ("Thompson", "James Robert", 'M', "11"), ("Wilson", "Sophie Anne", 'F', "11"), ("Te Huia", "Rawiri", 'M', "21"),
        ("Smith", "Margaret Joy", 'F', "11"), ("Faleafa", "Sione", 'M', "31"), ("Patel", "Anjali", 'F', "43"), ("Brown", "David John", 'M', "11"),
        ("Chen", "Wei", 'M', "42"), ("Taylor", "Emma Louise", 'F', "11"), ("Parata", "Hēmi", 'M', "21"), ("Anderson", "Lucy", 'F', "11"),
        ("Williams", "Peter Graham", 'M', "11"), ("Tuilagi", "Mele", 'F', "31"), ("Kim", "Ji-woo", 'F', "44"), ("Jones", "Michael", 'M', "11"),
        ("Walker", "Ruth Elizabeth", 'F', "11"), ("Tapsell", "Wiremu", 'M', "21"), ("Singh", "Harpreet", 'M', "43"), ("Martin", "Olivia", 'F', "11"),
        ("Robinson", "Gary", 'M', "11"), ("Hohaia", "Moana", 'F', "21"), ("Clarke", "Barbara", 'F', "11"), ("Nguyen", "Minh", 'M', "41"),
        ("Hall", "Christopher", 'M', "11"), ("Pōtiki", "Tania", 'F', "21"), ("Young", "Kevin", 'M', "11"), ("Lauina", "Losa", 'F', "31"),
        ("Wright", "Helen Mary", 'F', "11"), ("King", "Andrew", 'M', "11"), ("Reihana", "Ngaio", 'F', "21"), ("Scott", "Daniel", 'M', "11"),
        ("Green", "Judith", 'F', "11"), ("Baker", "Stephen Paul", 'M', "11"), ("Wang", "Li", 'F', "42"), ("Adams", "Rebecca", 'F', "11"),
        ("Tamihana", "Pita", 'M', "21"), ("Mitchell", "Susan", 'F', "11"), ("Campbell", "Ian", 'M', "11"), ("Fonoti", "Tavita", 'M', "31"),
        ("Evans", "Natalie", 'F', "11"), ("Turner", "Graeme", 'M', "11"), ("Kereama", "Huia", 'F', "21"), ("Phillips", "Mark", 'M', "11"),
        ("Hughes", "Catherine", 'F', "11"), ("Sharma", "Rohan", 'M', "43"), ("Edwards", "Jennifer", 'F', "11"), ("Collins", "Brian", 'M', "11"),
        ("Rangi", "Mihi", 'F', "21"), ("Stewart", "Alan", 'M', "11"), ("Morris", "Diane", 'F', "11"), ("Lealaiauloto", "Ioane", 'M', "31"),
        ("Murphy", "Kathleen", 'F', "11"), ("Cook", "Trevor", 'M', "11"), ("Wairau", "Kahu", 'M', "21"), ("Rogers", "Pamela", 'F', "11"),
        ("Bell", "Nigel", 'M', "11"), ("Liu", "Mei", 'F', "42"), ("Ward", "Sharon", 'F', "11"), ("Cooper", "Grant", 'M', "11"),
        ("Rāwiri", "Anahera", 'F', "21"), ("Richardson", "Philip", 'M', "11"), ("Cox", "Joanne", 'F', "11"), ("Howard", "Raymond", 'M', "11"),
        ("Fifita", "Salote", 'F', "33"), ("Gray", "Malcolm", 'M', "11"), ("Hēnare", "Tui", 'F', "21"), ("Watson", "Lynette", 'F', "11"),
        ("Brooks", "Craig", 'M', "11"), ("Kaur", "Simran", 'F', "43"), ("Kelly", "Sean", 'M', "11"), ("Price", "Wendy", 'F', "11"),
        ("Ruatapu", "Manaia", 'M', "21"), ("Bennett", "Fiona", 'F', "11"), ("Wood", "Russell", 'M', "11"), ("Ross", "Heather", 'F', "11"),
        ("Takerei", "Ataahua", 'F', "21"), ("Jenkins", "Dennis", 'M', "11"), ("Perry", "Carol", 'F', "11"), ("Powell", "Neil", 'M', "11"),
        ("Tupou", "Viliami", 'M', "33"), ("Long", "Gillian", 'F', "11"), ("Hunter", "Jason", 'M', "11"), ("Paewai", "Kiri", 'F', "21"),
        ("Foster", "Elaine", 'F', "11"), ("Simmonds", "Bruce", 'M', "11"), ("Ellis", "Toni", 'F', "11"), ("Matthews", "Owen", 'M', "11"),
        ("Hira", "Rongo", 'M', "21"), ("Fraser", "Moira", 'F', "11"),
    ];

    private static readonly string[] Streets = ["Kōwhai Street", "Totara Avenue", "Rimu Place", "Queen Street", "Salisbury Road", "Champion Road", "Main Road",
        "Hill Street", "Oxford Street", "Wensley Road", "Bateup Road", "Lower Queen Street", "Ranzau Road", "Pomona Road", "Aniseed Valley Road"];
    private static readonly (string Suburb, string City, string Postcode, int Practice)[] Places =
    [
        ("Richmond", "Richmond", "7020", 0), ("Stoke", "Nelson", "7011", 1), ("Tāhunanui", "Nelson", "7011", 2), ("Nelson South", "Nelson", "7010", 2),
        ("Atawhai", "Nelson", "7010", 2), ("Motueka", "Motueka", "7120", 3), ("Māpua", "Māpua", "7005", 3), ("Brightwater", "Brightwater", "7022", 4),
        ("Wakefield", "Wakefield", "7025", 5), ("Hope", "Richmond", "7020", 0),
    ];

    /// <summary>Valid test-range NHIs (they start with Z and pass the check-digit rule), generated in a fixed order.</summary>
    private static IEnumerable<string> TestNhis()
    {
        const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        foreach (var a in letters)
            foreach (var b in letters)
                for (var n = 100; n < 10000; n += 37)
                {
                    var nhi = $"Z{a}{b}{n:D4}";
                    var v = NhiValidator.Validate(nhi);
                    if (v.IsValid && v.IsTestNumber) yield return nhi;
                }
    }

    private async Task PatientsAsync(CancellationToken ct)
    {
        var svc = S<PatientService>();
        using var nhis = TestNhis().Where((_, i) => i % 3 == 0).GetEnumerator();
        var i = 0;
        foreach (var p in People)
        {
            nhis.MoveNext();
            var place = Places[i % Places.Length];
            var age = 22 + _rng.Next(0, 62);
            var dob = _today.AddYears(-age).AddDays(-_rng.Next(0, 360));
            var given = p.Given.Split(' ')[0];
            var reg = new PatientRegistration(p.Family, p.Given, dob, p.Sex == 'F' ? BirthSex.Female : BirthSex.Male,
                Nhi: i % 23 == 22 ? null : nhis.Current, PreferredName: i % 9 == 4 ? given[..Math.Min(given.Length, 4)] : null,
                MobilePhone: $"021 555 {1000 + i * 7:D4}", HomePhone: i % 4 == 0 ? $"03 544 {2000 + i:D4}" : null,
                Email: i % 3 == 0 ? null : $"{given.ToLowerInvariant().Replace("ā", "a").Replace("ē", "e").Replace("ō", "o")}.{i}@example.nz",
                AddressLine1: $"{1 + _rng.Next(1, 220)} {Streets[_rng.Next(Streets.Length)]}", Suburb: place.Suburb, City: place.City, Postcode: place.Postcode,
                EthnicityCodes: [p.Eth switch { "11" => "11111", "21" => "21111", "31" => "31111", "33" => "33111", "41" => "41411", "42" => "42111", "43" => "43111", "44" => "44311", _ => "61199" }], GpPracticeHpiFacilityId: Practices[place.Practice].Hpi, ConfirmedNotDuplicate: true);
            var r = await svc.RegisterAsync(reg, "reception", ct);
            var patient = Must(r.Patient, r.Errors, $"patient {p.Family}");
            _patients.Add(patient);
            _practiceOf[patient.Id] = Practices[place.Practice].Name;
            i++;
        }
        // Alerts staff would have recorded.
        await svc.AddAlertAsync(_patients[2].Id, AlertType.Allergy, AlertSeverity.Critical, "Penicillin – anaphylaxis (2015)", "nurse", ct);
        await svc.AddAlertAsync(_patients[7].Id, AlertType.Allergy, AlertSeverity.Warning, "Latex – contact dermatitis", "nurse", ct);
        await svc.AddAlertAsync(_patients[12].Id, AlertType.Infection, AlertSeverity.Warning, "MRSA carrier – screened positive 2025; contact precautions", "nurse", ct);
        await svc.AddAlertAsync(_patients[19].Id, AlertType.Clinical, AlertSeverity.Critical, "Difficult airway – grade 4 view; video laryngoscope", "bkowalski", ct);
        await svc.AddAlertAsync(_patients[25].Id, AlertType.Allergy, AlertSeverity.Warning, "Codeine – severe vomiting", "nurse", ct);
        await svc.AddAlertAsync(_patients[31].Id, AlertType.Clinical, AlertSeverity.Warning, "Type 1 diabetes – insulin pump; first on list", "nurse", ct);
        await svc.AddAlertAsync(_patients[40].Id, AlertType.Safety, AlertSeverity.Information, "Hard of hearing – face patient when speaking", "reception", ct);
        await svc.AddAlertAsync(_patients[48].Id, AlertType.Administrative, AlertSeverity.Information, "Prefers contact by email, not phone", "reception", ct);
        await svc.AddAlertAsync(_patients[55].Id, AlertType.Clinical, AlertSeverity.Warning, "Malignant hyperthermia – family history; trigger-free anaesthetic", "fgrant", ct);
    }

    private Patient P(int i) => _patients[i % _patients.Count];

    // ------------------------------------------------------------------ credentialing

    private async Task CredentialingAsync(CancellationToken ct)
    {
        var svc = S<Cred.CredentialingService>();
        Ok(await svc.UpdateSettingsAsync(new Cred.CredSettingsEdit([Cred.CredentialType.Apc, Cred.CredentialType.Indemnity, Cred.CredentialType.CredentialingApproval], 60, true), Actor, ct), "credentialing settings");
        var n = 0;
        foreach (var (key, id) in _clin)
        {
            n++;
            var apcExpiry = key == "tipene" ? _today.AddDays(21) : new DateOnly(_today.Month >= 4 ? _today.Year + 1 : _today.Year, 3, 31);
            var indemnityExpiry = key == "oconnor" ? _today.AddDays(-5) : _today.AddMonths(4 + n);
            Ok(await svc.SaveCredentialAsync(new Cred.CredentialEdit(null, id, Cred.CredentialType.Apc, $"APC-{2026}-{1000 + n}", "Medical Council of New Zealand", apcExpiry.AddYears(-1).AddDays(1), apcExpiry, null, true), Actor, ct), "APC " + key);
            Ok(await svc.SaveCredentialAsync(new Cred.CredentialEdit(null, id, Cred.CredentialType.Indemnity, $"MPS-{50000 + n * 13}", "Medical Protection Society", indemnityExpiry.AddYears(-1), indemnityExpiry, null, true), Actor, ct), "indemnity " + key);
            Ok(await svc.SaveCredentialAsync(new Cred.CredentialEdit(null, id, Cred.CredentialType.CredentialingApproval, $"TDS-CR-{n:D3}", "TDS Credentialing Committee", _today.AddYears(-1).AddDays(-n * 9), _today.AddYears(2).AddDays(-n * 9), null, true), Actor, ct), "approval " + key);
            if (key is "kowalski" or "grant" or "mehta")
                Ok(await svc.SaveCredentialAsync(new Cred.CredentialEdit(null, id, Cred.CredentialType.Resuscitation, "ACLS", "NZ Resuscitation Council", _today.AddMonths(-8), _today.AddMonths(16), null, true), Actor, ct), "resus " + key);
        }
        foreach (var (key, service, review) in new[] { ("reid", "Surgical", 300), ("natarajan", "Surgical", 200), ("natarajan", "Endoscopy", 200), ("whitaker", "Surgical", 400), ("tipene", "Surgical", 150),
                     ("lindqvist", "Endoscopy", 500), ("oconnor", "Surgical", 30) })
            Ok(await svc.SavePrivilegeAsync(new Cred.PrivilegeEdit(null, _clin[key], service, null, _today.AddYears(-1), _today.AddDays(review), key == "oconnor" ? "Cystoscopy and vasectomy only" : null, true), Actor, ct), "scope " + key);
    }

    // ------------------------------------------------------------------ rostering

    private readonly Dictionary<string, Guid> _staff = [];

    private async Task RosterSetupAsync(DateOnly start, CancellationToken ct)
    {
        var svc = S<Ros.RosterService>();
        // 0.40.0: each person's usual roster role (Scrub Nurse, Recovery Nurse…); Pat is a contractor who sees lists with initials only.
        (string Key, string Name, Ros.StaffRole Role, string? User, decimal Hours, Guid? RosterRole)[] staff =
        [
            ("julie", "Julie Martin", Ros.StaffRole.Manager, "roster", 40, null), ("hana", "Hana Ruawai", Ros.StaffRole.Nurse, "nurse", 40, Ros.DefaultRosterRoles.SpecialistNurse),
            ("claire", "Claire Bishop", Ros.StaffRole.Nurse, "nurse2", 32, Ros.DefaultRosterRoles.ScrubNurse), ("ana", "Ana Faleolo", Ros.StaffRole.Nurse, "nurse3", 32, Ros.DefaultRosterRoles.RecoveryNurse),
            ("mark", "Mark Dunn", Ros.StaffRole.AnaestheticTechnician, null, 40, Ros.DefaultRosterRoles.AnaestheticTechnician), ("tia", "Tia Rāwhiti", Ros.StaffRole.AnaestheticTechnician, null, 24, Ros.DefaultRosterRoles.AnaestheticTechnician),
            ("sue", "Sue Hart", Ros.StaffRole.HealthCareAssistant, null, 30, null), ("kiri", "Kiri Walker", Ros.StaffRole.Reception, "reception", 40, Ros.DefaultRosterRoles.Admin),
            ("megan", "Megan Doyle", Ros.StaffRole.Reception, "reception2", 20, Ros.DefaultRosterRoles.Admin), ("lee", "Lee Turner", Ros.StaffRole.Cssd, "cssd", 40, Ros.DefaultRosterRoles.CssdTechnician),
            ("pat", "Pat Rivers", Ros.StaffRole.Nurse, "contractor", 24, Ros.DefaultRosterRoles.CirculatingNurse),
        ];
        var colour = 0;
        foreach (var s in staff)
        {
            var (m, errors) = await svc.SaveStaffAsync(new Ros.StaffEdit(null, s.Name, s.Role, s.User, colour++ % 12, s.Hours, $"027 555 {3000 + colour:D4}", true, $"EMP{100 + colour}", "Ordinary Hours", s.RosterRole), Actor, ct);
            _staff[s.Key] = Must(m, errors, "staff " + s.Name).Id;
        }
        var days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        async Task Template(string key, DayOfWeek d, int sh, int sm, int eh, int em, string area) =>
            Ok(await svc.SaveTemplateAsync(new Ros.ShiftTemplateEdit(null, _staff[key], d, false, new TimeOnly(sh, sm), new TimeOnly(eh, em), 30, area, 1, start, null, true), Actor, ct), "regular shift " + key);
        foreach (var d in days)
        {
            await Template("julie", d, 8, 0, 16, 30, "Management");
            await Template("hana", d, 7, 0, 15, 30, "Pre-admission");
            await Template("mark", d, 7, 15, 15, 45, "Theatre 1");
            await Template("kiri", d, 7, 30, 16, 0, "Reception");
            await Template("lee", d, 7, 30, 16, 0, "CSSD");
            if (d != DayOfWeek.Friday) await Template("claire", d, 7, 30, 16, 0, "Theatre 1");
            if (d != DayOfWeek.Monday) await Template("ana", d, 8, 30, 17, 0, "Recovery");
            if (d is DayOfWeek.Tuesday or DayOfWeek.Wednesday or DayOfWeek.Friday) await Template("tia", d, 7, 30, 13, 0, "Clinic 1");
            if (d is DayOfWeek.Monday or DayOfWeek.Wednesday or DayOfWeek.Thursday) await Template("sue", d, 8, 0, 14, 30, "Stage 2 recovery");
            if (d is DayOfWeek.Monday or DayOfWeek.Thursday) await Template("megan", d, 12, 0, 17, 0, "Reception");
            if (d is DayOfWeek.Tuesday or DayOfWeek.Thursday or DayOfWeek.Friday) await Template("pat", d, 7, 30, 16, 0, "Theatre 1");
        }
        // A roster role TDS added itself (admin-editable roles, 0.40.0).
        Ok((await svc.SaveRoleAsync(new Ros.RosterRoleEdit(null, "Health Care Assistant", 0, true), Actor, ct)).Errors, "roster role");
        var created = 0;
        for (var from = start; from <= _today.AddDays(42); from = from.AddDays(56))
        {
            var to = from.AddDays(55) > _today.AddDays(42) ? _today.AddDays(42) : from.AddDays(55);
            var (c, skipped) = await svc.GenerateAsync(from, to, Actor, ct);
            if (c == 0 && skipped.Count > 0 && skipped[0].StartsWith("Choose", StringComparison.Ordinal)) throw new InvalidOperationException("Demo data – roster: " + skipped[0]);
            created += c;
        }
        if (created == 0) throw new InvalidOperationException("Demo data – roster: no shifts were created.");
    }

    // ------------------------------------------------------------------ Clinical record (0.14.0)
    // ------------------------------------------------------------------ Medicines and medicine safety (0.27.0)
    private async Task MedicinesAsync(CancellationToken ct)
    {
        var cat = S<Meds.MedicineCatalogue>();
        await cat.LoadStarterAsync(Actor, ct);
        Ok((await cat.SaveAsync(null, new Meds.MedicineEdit("Cefazolin 2 g injection (Kefzol pack, demo barcode)", null, "injection", "IV", false, true, [new("cefazolin", 2000, "mg", null)], ["09400000000016"]), Actor, ct)).Errors, "demo barcode medicine");
        var rules = S<Meds.MedicineRulesService>();
        var rs = await rules.SeedExampleAsync("fgrant", ct) ?? throw new InvalidOperationException("Demo data – medicine rules already exist.");
        Ok(await rules.ApproveAsync(rs.Id, "fgrant", "Anaesthetist", "DEMONSTRATION ONLY – not a clinical approval. TDS's anaesthetists and pharmacist must check every rule before real use.", ct), "approve demo medicine rules");
        var safety = S<Meds.MedicineSafetyService>();
        // The penicillin allergy is linked to the penicillin group; the codeine one is left to be read from its words.
        var pen = _patients[2];
        var alert = await S<PatientsDbContext>().Alerts.AsNoTracking().Where(a => a.PatientId == pen.Id && a.Type == AlertType.Allergy).OrderBy(a => a.RecordedAt).FirstAsync(ct);
        Ok(await safety.LinkAsync(alert.Id, pen.Id, "group:PEN", "nurse", ct), "link allergy");
        // A few checks for the report: a stop overridden with a reason, and a warning.
        var facts = S<BrightPAS.Web.Integration.MedicineFactsProvider>();
        var now = _clock.GetUtcNow();
        var r1 = await safety.CheckAsync(new Meds.SafetyRequest(pen.Id, null, "Amoxicillin 500 mg capsule", "1 capsule", "Oral", now, null, null, null, null, "nurse", true), await facts.ForAsync(pen.Id, now, ct), ct);
        if (r1.Result != Meds.CheckResult.Warnings) throw new InvalidOperationException("Demo data – expected the penicillin check to warn.");
        var r2 = await safety.CheckAsync(new Meds.SafetyRequest(pen.Id, null, "Flucloxacillin 500 mg capsule", "1 capsule", "Oral", now, null, null, null, "Allergy service letter 2024: penicillin skin test negative", "fgrant", true), await facts.ForAsync(pen.Id, now, ct), ct);
        if (r2.Result != Meds.CheckResult.Overridden) throw new InvalidOperationException("Demo data – expected the flucloxacillin check to be recorded as an override.");
        await safety.CheckAsync(new Meds.SafetyRequest(pen.Id, null, "Cefazolin 2 g injection", "2 g", "IV", now, null, null, null, null, "nurse", true), await facts.ForAsync(pen.Id, now, ct), ct);
        var cod = _patients[25];
        await safety.CheckAsync(new Meds.SafetyRequest(cod.Id, null, "Oxycodone 5 mg capsule", "1 capsule", "Oral", now, null, null, null, null, "nurse", true), await facts.ForAsync(cod.Id, now, ct), ct);

        // Reaction reports (0.93.0): one sent on Medsafe's web form, one vaccine reaction still to send. Demo patients are test patients, so neither can be emailed.
        var reactions = S<Meds.ReactionService>();
        var today = NzTime.Today(_clock);
        Meds.ReactionMedicineEdit Line(string name, Meds.ReactionMedicineRole role, string dose, string route, int daysAgo, bool vaccine = false, string? batch = null, string? why = null) =>
            new(name, vaccine, role, batch, dose, route, today.AddDays(-daysAgo), today.AddDays(-daysAgo), why);
        var (rash, e1) = await reactions.SaveAsync(null, new(pen.Id, "Widespread itchy rash (DEMO)", "Started 20 minutes after the dose. Settled in 4 hours with loratadine.", today.AddDays(-12), today.AddDays(-12), Meds.ReactionOutcome.Recovered, [],
            null, null, null, 72, 168, "Penicillin allergy on record.", false, "Demo Nurse", "Nurse", "03 555 0100", "nurse@example.org",
            [Line("Cefazolin 2 g injection", Meds.ReactionMedicineRole.Suspect, "2 g once", "IV", 12, why: "Preventing infection"), Line("Paracetamol 1 g", Meds.ReactionMedicineRole.Concomitant, "1 g once", "Oral", 12)]), "nurse", ct);
        Ok(e1, "reaction report");
        Ok(await reactions.RecordSentAsync(rash!.Value, Meds.ReactionSendMethod.WebForm, null, "DEMO-0001", "nurse", ct), "reaction report sent");
        Ok((await reactions.SaveAsync(null, new(cod.Id, "Fainted after vaccination (DEMO)", "Kept overnight to watch.", today.AddDays(-2), today.AddDays(-2), Meds.ReactionOutcome.Recovered, [Meds.ReactionSeriousness.Hospital],
            null, null, null, null, null, null, false, "Demo Nurse", "Nurse", null, "nurse@example.org",
            [Line("Influenza vaccine", Meds.ReactionMedicineRole.Suspect, "0.5 mL once", "IM", 2, vaccine: true, batch: "DEMO123")]), "nurse", ct)).Errors, "vaccine reaction report");
    }

    private async Task EmrAsync(CancellationToken ct)
    {
        var svc = S<Emr.EmrService>();
        const string Witness = "Demo Witness RN";
        var drugs = new Dictionary<string, Guid>();
        foreach (var (name, strength, form, qty) in new[] { ("Fentanyl", "100 microgram/2 mL", "ampoule", 20), ("Morphine", "10 mg/mL", "ampoule", 10), ("Midazolam", "5 mg/5 mL", "ampoule", 20), ("Oxycodone", "5 mg", "tablet", 40) })
        {
            var (d, err) = await svc.AddControlledDrugAsync(name, strength, form, Actor, ct);
            Ok(err, "controlled drug " + name);
            drugs[name] = d!.Id;
            Ok(await svc.RegisterAsync(new Emr.CdRequest(d.Id, Emr.CdMovement.Received, qty, Witness, "Pharmacy order " + _rng.Next(1000, 9999)), Actor, ct), "CD received");
        }
        var team = new Dictionary<string, string> { ["Nurse"] = "Demo Scrub RN", ["Anaesthetist"] = "Demo Anaesthetist", ["Surgeon"] = "Demo Surgeon" };
        // Completed records for recent finished cases.
        foreach (var (b, sess, _) in _done.OrderByDescending(x => x.Session.Date).Take(6))
        {
            using var late = At(sess.Date, 17); // the record is written after the list, whatever time the demo is loaded
            var e = await svc.EpisodeAsync(b.Id, b.PatientId, Actor, ct);
            var sed = b.Anaesthetic is not (AnaestheticType.Local or AnaestheticType.None);
            Ok((await svc.AssessAsync(e.Id, new Emr.AssessmentRequest(Emr.AssessmentKind.NursingAdmission, new Dictionary<string, string> { ["id_band"] = "yes", ["allergies_checked"] = "None known", ["fasting_from"] = "02:00", ["escort_name"] = "Family member" }, null), Actor, ct)).Errors, "nursing admission");
            Ok(await svc.AdmitAsync(e.Id, sed, Actor, ct), "admit");
            Ok((await svc.AssessAsync(e.Id, new Emr.AssessmentRequest(Emr.AssessmentKind.Vte, new Dictionary<string, string> { ["age"] = "55", ["major_surgery"] = "yes" }, "Mechanical prophylaxis (stockings)"), Actor, ct)).Errors, "VTE");
            Ok((await svc.AssessAsync(e.Id, new Emr.AssessmentRequest(Emr.AssessmentKind.Falls, new Dictionary<string, string> { ["sedation"] = sed ? "yes" : "no", ["age"] = "55" }, null), Actor, ct)).Errors, "falls");
            foreach (var phase in new[] { Emr.CheckPhase.SignIn, Emr.CheckPhase.TimeOut })
                Ok((await svc.CompleteCheckAsync(e.Id, new Emr.CheckRequest(phase, Emr.EmrService.CheckItems[phase].Select(i => i.Key).ToList(), team, null), Actor, ct)).Errors, "checklist " + phase);
            var t0 = NzTime.FromLocal(sess.Date.ToDateTime(new TimeOnly(9, 0))).AddMinutes(_rng.Next(0, 120));
            Ok((await svc.SaveIntraopAsync(e.Id, new Emr.IntraopEdit(t0, t0.AddMinutes(5), t0.AddMinutes(15), t0.AddMinutes(55), t0.AddMinutes(65), "Supine", "Gel head ring, heel pads", "Chlorhexidine 2% in alcohol",
                "ELEC-01", "Left thigh", true, null, null, null, null, true, "Clean", null, "Island dressing", null), Actor, ct)).Errors, "intraop");
            foreach (var stage in new[] { Emr.CountStage.Initial, Emr.CountStage.Final })
                foreach (var (item, n) in new[] { ("Swabs", 10), ("Sharps", 4) })
                    Ok((await svc.CountAsync(e.Id, new Emr.CountRequest(stage, item, n, n, "Demo Circulating RN"), Actor, ct)).Error, "count");
            Ok((await svc.CompleteCheckAsync(e.Id, new Emr.CheckRequest(Emr.CheckPhase.SignOut, Emr.EmrService.CheckItems[Emr.CheckPhase.SignOut].Select(i => i.Key).ToList(), team, null), Actor, ct)).Errors, "sign out");
            Ok((await svc.GiveAsync(e.Id, new Emr.MedicationRequest("Cefazolin", "2 g", "IV", t0.AddMinutes(8), null, null, null, null), Actor, ct)).Error, "medication");
            if (sed) Ok((await svc.GiveAsync(e.Id, new Emr.MedicationRequest("Fentanyl", "50 microgram", "IV", t0.AddMinutes(6), null, drugs["Fentanyl"], Witness, null), Actor, ct)).Error, "CD given");
            Ok(await svc.FluidAsync(e.Id, new Emr.FluidRequest(t0.AddMinutes(60), true, "IV", 500), Actor, ct), "fluids");
            foreach (var m in new[] { 75, 105 })
                Ok((await svc.ObserveAsync(e.Id, new Emr.ObservationRequest(t0.AddMinutes(m), 14, 97, false, null, 124, 78, 72, 36.6m, "A", 2, 0), Actor, ct)).Errors, "observations");
            Ok((await svc.NoteAsync(e.Id, new Emr.NoteRequest(Emr.NoteKind.OperationNote, $"{b.Procedure}. Uncomplicated. Haemostasis secured. Counts correct.", true, null), Actor, ct)).Error, "op note");
            Ok(await svc.DischargeAsync(e.Id, new Emr.DischargeRequest("Family member", "021 555 0101", "Family member", true, null, true, "Home", sess.Date.AddDays(1)), Actor, ct), "discharge");
        }
        // Today's patients (if any list runs today): admitted with the nursing admission done.
        foreach (var (b, _, _) in _upcoming.Where(x => x.Session.Date == _today).Take(2))
        {
            var e = await svc.EpisodeAsync(b.Id, b.PatientId, Actor, ct);
            Ok((await svc.AssessAsync(e.Id, new Emr.AssessmentRequest(Emr.AssessmentKind.NursingAdmission, new Dictionary<string, string> { ["id_band"] = "yes", ["allergies_checked"] = "None known", ["fasting_from"] = "06:00", ["escort_name"] = "Partner" }, null), Actor, ct)).Errors, "nursing admission today");
            Ok(await svc.AdmitAsync(e.Id, b.Anaesthetic is not (AnaestheticType.Local or AnaestheticType.None), Actor, ct), "admit today");
        }
    }

    // ------------------------------------------------------------------ BrightPAS Scribe (0.16.0)
    private async Task ScribeAsync(CancellationToken ct)
    {
        var svc = S<Scr.ScribeService>();
        var templates = await svc.TemplatesAsync(ct);
        await svc.DictionaryAsync(ct);
        foreach (var c in await S<PasDbContext>().Clinicians.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct))
        {
            var surname = c.Name.Split(' ').Last();
            var (_, err) = await svc.SaveTermAsync(null, new Scr.TermEdit(c.Name, surname.Length > 3 ? $"doctor {surname.ToLowerInvariant()}" : null, "Clinician"), Actor, ct);
            if (err is not null && !err.Contains("already")) throw new InvalidOperationException("Demo data – scribe dictionary: " + err);
        }
        var consult = templates.Single(t => t.Code == "CONSULT");
        var cases = _done.OrderByDescending(d => d.Session.Date).Skip(2).Take(4).ToList();
        var n = 0;
        foreach (var (b, _, _) in cases)
        {
            var (sess, errs) = await svc.StartAsync(new Scr.NewSession(b.PatientId, b.Id, Scr.ScribeContext.Consultation, consult.Id), Actor, ct);
            Ok(errs, "scribe session");
            Ok((await svc.RecordConsentAsync(b.PatientId, sess!.Id, true, n == 0, Actor, ct)).Error, "scribe consent");
            Scr.Segment Seg(int i, string who, string text, decimal start) => new(i, who, start, start + 6, text, i == 4 ? 0.52m : 0.93m);
            var segs = new List<Scr.Segment>
            {
                Seg(1, "Clinician", $"Kia ora, thanks for coming in. Your GP referred you about {b.Procedure.ToLowerInvariant()}.", 0),
                Seg(2, "Patient", "Yes, it has been bothering me for about six months, mostly in the evenings.", 7),
                Seg(3, "Clinician", "Any allergies, and what medicines are you taking?", 14),
                Seg(4, "Patient", "No allergies. I take metformin 500 mg twice a day and aspirin.", 20),
                Seg(5, "Clinician", "On examination there is mild tenderness on the right side. We talked about the procedure, the risks of bleeding and infection, and you would like to go ahead.", 27),
                Seg(6, "Patient", "Yes please. My wife will drive me home.", 40),
                Seg(7, "Clinician", "I'll book you in, stop the aspirin seven days before, and we'll see you two weeks after.", 46),
            };
            await svc.SaveTranscriptAsync(sess.Id, segs, "pas-speech large-v3 (demo)", Actor, ct);
            var draft = new List<Scr.DraftedSentence>
            {
                new("Reason for referral", $"GP referral regarding {b.Procedure.ToLowerInvariant()}.", [1]),
                new("History", "Symptoms for about six months, mainly in the evenings.", [2]),
                new("Medicines and allergies", "No known allergies. Metformin 500 mg twice daily; aspirin.", [3, 4]),
                new("Examination", "Mild tenderness on the right side.", [5]),
                new("Discussion", "Procedure, risks of bleeding and infection discussed; patient wishes to proceed.", [5, 6]),
                new("Plan", "Book procedure. Stop aspirin 7 days before. Escort home arranged (wife). Review 2 weeks after.", [6, 7]),
            };
            await svc.SaveDraftAsync(sess.Id, draft, "pas-speech llama-3.1-70b (demo)", false, Actor, ct);
            if (n < 3)
            {
                var text = Scr.ScribeText.Render(draft) + (n == 1 ? "\nPatient given written information." : "");
                Ok((await svc.SignAsync(sess.Id, n == 2 ? text.Replace("Mild tenderness on the right side.", "Mild right iliac fossa tenderness, no guarding.") : text, Actor, ct)).Error, "scribe sign");
            }
            n++;
        }
    }

    // ------------------------------------------------------------------ Endoscopy (0.15.0)
    private async Task EndoscopyAsync(CancellationToken ct)
    {
        var svc = S<Endo.EndoService>();
        var names = await S<PasDbContext>().Clinicians.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var scopes = await S<Ast.AssetsDbContext>().Equipment.AsNoTracking().Where(e => e.Category == Ast.EquipmentCategory.Endoscope).OrderBy(e => e.AssetNumber).ToListAsync(ct);
        var tower = await S<Ast.AssetsDbContext>().Equipment.AsNoTracking().Where(e => e.Category == Ast.EquipmentCategory.EndoscopyTower).Select(e => (Guid?)e.Id).FirstOrDefaultAsync(ct);
        Guid? Scope(string prefix) => scopes.FirstOrDefault(x => (x.Model ?? "").StartsWith(prefix, StringComparison.Ordinal))?.Id;
        var cases = _done.Where(d => Endo.Terminology.Guess(d.Booking.Procedure) is not null).OrderByDescending(d => d.Session.Date).ThenBy(d => d.Booking.Order).Take(12).ToList();
        if (cases.Count == 0) return;
        var n = 0;
        foreach (var (b, sess, _) in cases)
        {
            var kind = Endo.Terminology.Guess(b.Procedure)!.Value;
            var p = await svc.EnsureAsync(b.Id, b.PatientId, b.Procedure, sess.SurgeonId, names.GetValueOrDefault(sess.SurgeonId), sess.Date, Actor, ct);
            var up = Endo.Terminology.HasUpper(kind); var low = Endo.Terminology.HasLower(kind); var col = Endo.Terminology.IsColonoscopy(kind);
            var ind = new List<string>();
            if (up) ind.Add(new[] { "Dyspepsia", "Reflux", "IdaUpper", "BarrettSurveillance" }[n % 4]);
            if (low) ind.Add(n % 3 == 0 ? "PositiveFit" : new[] { "RectalBleeding", "ChangeInBowelHabit", "PolypSurveillance" }[n % 3]);
            Ok(await svc.UpdateDetailsAsync(p.Id, new Endo.DetailsEdit(kind, sess.SurgeonId, names.GetValueOrDefault(sess.SurgeonId), "Demo Endoscopy RN, Demo Assistant",
                up ? Scope("GIF") : null, low ? Scope("CF") : null, tower, low && n % 3 == 0, low && n % 3 == 0 ? $"NBSP{_rng.Next(100000, 999999)}" : null, ind, null, true,
                Endo.SedationKind.Conscious, "Midazolam and fentanyl", true, false, false, n % 2 == 0, false), Actor, ct), "endoscopy details");
            var t0 = NzTime.FromLocal(sess.Date.ToDateTime(b.TheatreIn ?? sess.StartTime.AddMinutes(30 * b.Order)));
            var lowStart = up ? t0.AddMinutes(10) : t0;
            var reached = !col || n % 7 != 5;
            var withdrawal = 6 + _rng.Next(0, 9) + (n % 6 == 4 ? -2 : 0);
            Ok((await svc.UpdateProcedureAsync(p.Id, new Endo.ProcedureEdit(
                up ? t0 : null, up ? t0.AddMinutes(7 + _rng.Next(0, 4)) : null, up ? Endo.UpperExtent.D2 : null, up ? true : null, up ? true : null,
                low ? lowStart : null, col && reached ? lowStart.AddMinutes(8 + _rng.Next(0, 8)) : null, null, low ? lowStart.AddMinutes((col ? 16 : 10) + withdrawal) : null,
                low ? (col ? (reached ? (n % 4 == 0 ? Endo.LowerExtent.TerminalIleum : Endo.LowerExtent.Caecum) : Endo.LowerExtent.HepaticFlexure) : Endo.LowerExtent.Descending) : null,
                col && reached ? true : null, col && reached ? true : null, col && reached ? n % 4 == 0 : null, col && reached ? true : null,
                col ? 2 + n % 2 : null, col ? 2 + (n + 1) % 2 : null, col ? (n % 7 == 5 ? 1 : 3) : null, low ? true : null,
                col && !reached ? "Poor bowel preparation in the right colon" : null, 1 + n % 3), Actor, ct)).Errors, "endoscopy procedure");
            var findings = new List<string>();
            if (up)
            {
                var (kindF, grade, site) = (n % 4) switch { 0 => ("Gastritis", (string?)null, "Antrum"), 1 => ("Oesophagitis", (string?)"LA A", "LowerOesophagus"), 2 => ("HiatusHernia", (string?)"< 2 cm", "Goj"), _ => ("Barretts", (string?)"C1M2", "LowerOesophagus") };
                Ok((await svc.SaveFindingAsync(p.Id, null, new Endo.FindingEdit(site, kindF, grade, null, null), Actor, ct)).Errors, "finding");
                Ok((await svc.SaveInterventionAsync(p.Id, null, new Endo.InterventionEdit("Biopsy", kindF == "Barretts" ? "LowerOesophagus" : "Antrum", kindF == "Barretts" ? 8 : 4, "B1", kindF == "Barretts" ? "Barrett's (Seattle)" : "Sydney protocol", null, null), Actor, ct)).Errors, "biopsy");
                if (kindF == "Gastritis") Ok((await svc.SaveInterventionAsync(p.Id, null, new Endo.InterventionEdit("Clo", "Antrum", 1, null, null, null, "Negative"), Actor, ct)).Errors, "CLO");
                findings.Add(Endo.Terminology.FindingLabel(kindF) + (grade is null ? "" : $" ({grade})"));
            }
            var polyps = new List<Endo.Polyp>();
            if (low)
            {
                if (n % 3 != 1) Ok((await svc.SaveFindingAsync(p.Id, null, new Endo.FindingEdit("Sigmoid", "Diverticulosis", "Mild", null, null), Actor, ct)).Errors, "finding");
                var count = n % 5 == 0 ? 0 : 1 + n % 3;
                for (var i = 0; i < count; i++)
                {
                    var big = n % 4 == 3 && i == 0;
                    var site = new[] { "Ascending", "Transverse", "Sigmoid", "Rectum", "Descending" }[(n + i) % 5];
                    var (polyp, pe) = await svc.SavePolypAsync(p.Id, null, new Endo.PolypEdit(site, site == "Rectum" ? 8 : site == "Sigmoid" ? 25 : null, big ? 22 : 3 + _rng.Next(0, 6), big ? "LST-G" : i % 2 == 0 ? "Is" : "IIa",
                        big ? "2" : "2", null, big ? "Emr" : "ColdSnare", big ? true : null, big ? "Piecemeal" : "EnBloc", "Yes", $"P{i + 1}", "Yes", big ? 2 : 0, big, null), Actor, ct);
                    polyps.Add(Must(polyp, pe, "polyp"));
                    if (big) Ok((await svc.SaveTattooAsync(p.Id, null, new Endo.TattooEdit(site, null, "Distal", "Spot (carbon particle suspension)", 1.5m, 3, polyp!.Id, "EMR site for surveillance"), Actor, ct)).Errors, "tattoo");
                }
                if (n % 3 == 0) Ok((await svc.SaveFindingAsync(p.Id, null, new Endo.FindingEdit("Anus", "Haemorrhoids", "Grade 1", null, null), Actor, ct)).Errors, "finding");
            }
            // Pictures (invented): landmarks plus one per polyp; the first few in each report.
            var pics = new List<(Guid Id, string Site, string Caption, Guid? Polyp)>();
            async Task Pic(string site, string caption, bool polypLook, Guid? polypId)
            {
                var (m, err) = await svc.AddImageAsync(p.Id, Endo.Imaging.DemoPicture(_rng.Next(), polypLook), Endo.MediaSource.Dicom, "tower CV1500_PR1", null, ct);
                Ok(err, "demo picture");
                pics.Add((m!.Id, site, caption, polypId));
            }
            if (up) { await Pic("Goj", "Z-line", false, null); await Pic("Antrum", "Antrum", false, null); await Pic("D2", "D2", false, null); }
            if (col && reached) { await Pic("Caecum", "Appendiceal orifice", false, null); await Pic("Caecum", "Ileocaecal valve", false, null); }
            foreach (var x in polyps) await Pic(x.Site, $"Polyp {x.Number} – {x.SizeMm} mm {x.Paris}", true, x.Id);
            if (low) await Pic("Rectum", "Rectal retroflexion", false, null);
            var k = 0;
            foreach (var (id, site, caption, pid) in pics)
            {
                Ok(await svc.UpdateMediaAsync(id, new Endo.MediaEdit(site, caption, k < 6, pid is not null || k < 2, null, null, pid), Actor, ct), "picture details");
                k++;
            }
            // Histology for the older cases (results back); the newest stay "awaited".
            if (n >= 3)
                foreach (var x in polyps)
                    Ok(await svc.HistologyAsync(x.Id, new Endo.HistologyEdit(x.SizeMm >= 20 ? "TubulovillousAdenoma" : (n + x.Number) % 3 == 0 ? "Hyperplastic" : (n + x.Number) % 4 == 0 ? "SessileSerrated" : "TubularAdenoma",
                        x.SizeMm >= 20 ? "Low" : "None", null), "pathology", ct), "histology");
            var diagnosis = string.Join("; ", findings.Concat(polyps.Count > 0 ? [$"{polyps.Count} polyp(s) removed"] : []).DefaultIfEmpty("Normal examination")) + ".";
            Ok(await svc.UpdateReportAsync(p.Id, new Endo.ReportEdit("None", null, diagnosis, polyps.Count > 0 ? "Await histology. Surveillance as per the result." : "No further endoscopic follow-up needed for this indication.",
                up && findings.Any(f => f.StartsWith("Barrett", StringComparison.Ordinal)) ? "Repeat gastroscopy for Barrett's surveillance in 3 years." : null, polyps.Any(x => x.SizeMm >= 20) ? 6 : null,
                polyps.Count > 0 ? "We will write to you and your GP with the laboratory results." : null), Actor, ct), "endoscopy report");
            if (n != 0) Ok(await svc.SignAsync(p.Id, Actor, ct), "sign endoscopy");
            n++;
        }
    }

    // ------------------------------------------------------------------ Assets & CSSD (0.13.0)
    private async Task AssetsAsync(CancellationToken ct)
    {
        var eq = S<Ast.EquipmentService>();
        var cssd = S<Ast.CssdService>();
        var stock = S<Ast.StockService>();
        var now = _clock.GetUtcNow();
        Guid Sup(string name, string? xero, string email) => Must(eq.SaveSupplierAsync(new Ast.SupplierEdit(null, name, "Orders desk", email, "0800 555 0" + _rng.Next(100, 999), xero, true), Actor, ct).GetAwaiter().GetResult().Supplier, [], name).Id;
        var medSup = Sup("Medical Supplies NZ (demo)", "Medical Supplies NZ Ltd", "orders@medsupplies.example.nz");
        var belimed = Sup("Belimed NZ (demo)", "Belimed NZ", "service@belimed.example.nz");
        var olympus = Sup("Olympus NZ (demo)", "Olympus NZ", "service@olympus.example.nz");
        var loans = Sup("Ortho Loans NZ (demo)", null, "loans@ortholoans.example.nz");

        async Task<Guid> E(string no, string name, Ast.EquipmentCategory cat, string make, string model, string? room, Ast.RiskClass risk, Guid? sup, decimal? value, string? ip = null)
        {
            var (row, errors) = await eq.SaveAsync(new Ast.EquipmentEdit(null, no, name, cat, make, model, "SN" + _rng.Next(100000, 999999), room is null ? null : _loc[room], cat is Ast.EquipmentCategory.Washer or Ast.EquipmentCategory.Steriliser or Ast.EquipmentCategory.Aer or Ast.EquipmentCategory.DryingCabinet or Ast.EquipmentCategory.Endoscope ? "CSSD" : "Theatre",
                sup, _today.AddYears(-3).AddDays(-_rng.Next(0, 700)), value, _today.AddYears(1).AddDays(_rng.Next(-500, 300)), risk, ip, null), Actor, ct);
            return Must(row, errors, "equipment " + no).Id;
        }
        var washer = await E("WD-01", "Washer-disinfector", Ast.EquipmentCategory.Washer, "Belimed", "WD 290 IQ", null, Ast.RiskClass.High, belimed, 85000);
        var steriliser = await E("ST-01", "Sterilizer 1", Ast.EquipmentCategory.Steriliser, "Belimed", "MST-V 6-6-9", null, Ast.RiskClass.High, belimed, 120000);
        var aer = await E("AER-01", "Endoscope reprocessor", Ast.EquipmentCategory.Aer, "Olympus", "OER-Elite", null, Ast.RiskClass.High, olympus, 60000);
        await E("DRY-01", "Scope drying cabinet", Ast.EquipmentCategory.DryingCabinet, "Olympus", "ETD-Dry", null, Ast.RiskClass.Medium, olympus, 25000);
        var scopes = new List<Guid>();
        foreach (var (no, name, model) in new[] { ("GIF-H190-01", "Gastroscope 1", "GIF-H190"), ("GIF-H190-02", "Gastroscope 2", "GIF-H190"), ("GIF-H190-03", "Gastroscope 3", "GIF-H190"),
                     ("CF-HQ190L-1", "Colonoscope 1", "CF-HQ190L"), ("CF-HQ190L-2", "Colonoscope 2", "CF-HQ190L"), ("CF-HQ190L-3", "Colonoscope 3", "CF-HQ190L") })
            scopes.Add(await E(no, name, Ast.EquipmentCategory.Endoscope, "Olympus", model, null, Ast.RiskClass.High, olympus, 45000));
        await E("TOWER-01", "Endoscopy video tower", Ast.EquipmentCategory.EndoscopyTower, "Olympus", "EVIS X1 CV-1500", "PR1", Ast.RiskClass.High, olympus, 150000, "192.168.1.150");
        var mon1 = await E("MON-01", "Patient monitor – theatre", Ast.EquipmentCategory.Monitor, "GE HealthCare", "CARESCAPE B450", "TH1", Ast.RiskClass.High, medSup, 28000, "192.168.1.171");
        var mon2 = await E("MON-02", "Patient monitor – recovery 1", Ast.EquipmentCategory.Monitor, "GE HealthCare", "CARESCAPE B155", null, Ast.RiskClass.High, medSup, 12000, "192.168.1.172");
        var diathermy = await E("ELEC-01", "Diathermy generator", Ast.EquipmentCategory.Electromedical, "Medtronic", "Valleylab FT10", "TH1", Ast.RiskClass.High, medSup, 38000);
        var suction = await E("ELEC-02", "Theatre suction unit", Ast.EquipmentCategory.Electromedical, "Medela", "Basic 30", "TH1", Ast.RiskClass.Medium, medSup, 3500);
        var warmer = await E("ELEC-03", "Patient warming unit", Ast.EquipmentCategory.Electromedical, "3M", "Bair Hugger 675", "TH1", Ast.RiskClass.Medium, medSup, 4200);
        await E("FURN-01", "Operating table", Ast.EquipmentCategory.Furniture, "Maquet", "Alphamaxx", "TH1", Ast.RiskClass.Medium, medSup, 90000);

        foreach (var id in new[] { mon1, mon2, diathermy, suction, warmer })
        {
            Ok(await eq.SavePlanAsync(new Ast.PlanEdit(id, Ast.MaintenanceKind.TestAndTag, 12, _today.AddDays(_rng.Next(20, 300)), "Nelson Electrical Testing (demo)"), Actor, ct), "test and tag plan");
            Ok((await eq.RecordAsync(new Ast.MaintenanceEdit(id, Ast.MaintenanceKind.TestAndTag, _today.AddMonths(-_rng.Next(2, 10)), "Nelson Electrical Testing (demo)", true, "T-" + _rng.Next(1000, 9999), null), Actor, ct)).Errors, "test and tag");
        }
        foreach (var id in new[] { washer, steriliser, aer })
        {
            Ok(await eq.SavePlanAsync(new Ast.PlanEdit(id, Ast.MaintenanceKind.Ppm, 6, _today.AddDays(_rng.Next(15, 150)), id == aer ? "Olympus NZ (demo)" : "Belimed NZ (demo)"), Actor, ct), "PPM plan");
            Ok(await eq.SavePlanAsync(new Ast.PlanEdit(id, Ast.MaintenanceKind.Validation, 12, _today.AddDays(_rng.Next(60, 330)), "Sterile Validation Services (demo)"), Actor, ct), "validation plan");
            Ok((await eq.RecordAsync(new Ast.MaintenanceEdit(id, Ast.MaintenanceKind.Ppm, _today.AddMonths(-4), id == aer ? "Olympus NZ (demo)" : "Belimed NZ (demo)", true, null, "Six-monthly service"), Actor, ct)).Errors, "PPM record");
        }
        Ok(await eq.SavePlanAsync(new Ast.PlanEdit(suction, Ast.MaintenanceKind.Ppm, 12, _today.AddDays(-12), "Medela service (demo)"), Actor, ct), "overdue PPM");
        Ok(await eq.SavePlanAsync(new Ast.PlanEdit(mon1, Ast.MaintenanceKind.Calibration, 12, _today.AddDays(18), "GE HealthCare service (demo)"), Actor, ct), "calibration due soon");
        Ok((await eq.RecordAsync(new Ast.MaintenanceEdit(warmer, Ast.MaintenanceKind.TestAndTag, _today.AddDays(-2), "Nelson Electrical Testing (demo)", false, null, "Insulation resistance failed – cracked hose housing"), Actor, ct)).Errors, "failed test and tag");

        // Tray catalogue (names match the theatre records) and two barcoded trays each.
        var sets = new (string Code, string Name, string Spec, string[] Items)[]
        {
            ("GENERAL", "General set", "General surgery", ["2 Mayo scissors", "2 Metzenbaum scissors", "6 Artery forceps (curved)", "2 Toothed dissecting forceps", "2 Non-toothed dissecting forceps", "1 Needle holder", "2 Langenbeck retractors", "1 Scalpel handle no. 3", "1 Gallipot", "1 Kidney dish"]),
            ("LAPCHOLE", "Lap chole set", "General surgery", ["2 Maryland grasper", "2 Atraumatic grasper", "1 Hook diathermy", "1 Clip applier (medium-large)", "1 Suction-irrigation probe", "2 10 mm trocar", "2 5 mm trocar", "1 Veress needle"]),
            ("ANORECTAL", "Anorectal set", "Colorectal", ["1 Eisenhammer retractor", "1 Proctoscope", "2 Allis forceps", "1 Probe set", "1 Needle holder"]),
            ("HAND", "Hand set", "Orthopaedics (hand)", ["1 Tourniquet set", "2 Skin hooks", "1 Senn retractor pair", "1 Tenotomy scissors", "2 Mosquito forceps", "1 Adson forceps"]),
            ("PLASTICS", "Plastics fine set", "Plastics", ["2 Iris scissors", "2 Adson-Brown forceps", "1 Castroviejo needle holder", "4 Fine skin hooks", "1 Jeweller's forceps"]),
            ("MINOR", "Minor set", "General", ["1 Scissors", "2 Artery forceps", "1 Dissecting forceps", "1 Needle holder", "1 Scalpel handle"]),
        };
        foreach (var t in sets)
        {
            var set = Must((await cssd.SaveTraySetAsync(new Ast.TraySetEdit(null, t.Code, t.Name, t.Spec, 90, true,
                t.Items.Select(i => { var sp = i.IndexOf(' '); return new Ast.TrayItemEdit(i[(sp + 1)..], int.Parse(i[..sp], System.Globalization.CultureInfo.InvariantCulture)); }).ToList()), Actor, ct)).Set, [], "tray " + t.Code);
            Ok((await cssd.AddTraysAsync(set.Id, 2, Actor, ct)).Error, "trays " + t.Code);
        }
        var all = sets.SelectMany(t => new[] { $"{t.Code}-01", $"{t.Code}-02" }).ToList();
        // Wash, pack and sterilise every tray (yesterday), in loads of four.
        var start = now.AddDays(-1).AddHours(-6);
        foreach (var chunk in all.Chunk(6))
        {
            var (wash, we) = await cssd.CreateCycleAsync(new Ast.CycleEdit(washer, Ast.CycleKind.Wash, (4400 + _rng.Next(1, 99)).ToString(System.Globalization.CultureInfo.InvariantCulture), "Instruments Standard", start, start.AddMinutes(55), 93.2m, 300, null, 3050, true,
                Ast.IndicatorResult.NotUsed, Ast.IndicatorResult.NotUsed, false, chunk, null), "Manual", null, "cssd", ct);
            Ok((await cssd.ReleaseAsync(Must(wash, we, "wash load").Id, true, null, "cssd", ct)).Ok ? null : "release wash", "wash release");
            foreach (var b in chunk) Ok(await cssd.PackAsync(b, true, null, "cssd", ct), "pack " + b);
            start = start.AddMinutes(70);
        }
        var sterile = all.Where(b => !b.StartsWith("MINOR-02", StringComparison.Ordinal)).ToList();
        foreach (var chunk in sterile.Chunk(4))
        {
            var (steam, se) = await cssd.CreateCycleAsync(new Ast.CycleEdit(steriliser, Ast.CycleKind.Steam, (8800 + _rng.Next(1, 99)).ToString(System.Globalization.CultureInfo.InvariantCulture), "134 °C 4 min wrapped", start, start.AddMinutes(48), 134.3m, 240, 212, null, true,
                Ast.IndicatorResult.Pass, Ast.IndicatorResult.Pass, chunk[0] == sterile[0], chunk, [new Ast.CycleItemEdit("Steri packs (dressing, suture removal)", 6)]), "Manual", null, "cssd", ct);
            Ok((await cssd.ReleaseAsync(Must(steam, se, "steam load").Id, true, null, "cssd", ct)).Ok ? null : "release steam", "steam release");
            start = start.AddMinutes(60);
        }
        // Today: one load waiting for release (BI incubating).
        var (pending, pe) = await cssd.CreateCycleAsync(new Ast.CycleEdit(steriliser, Ast.CycleKind.Steam, "8899", "134 °C 4 min wrapped", now.AddMinutes(-50), now.AddMinutes(-5), 134.1m, 240, 211, null, true,
            Ast.IndicatorResult.Pass, Ast.IndicatorResult.Pending, false, ["MINOR-02"], [new Ast.CycleItemEdit("Steri packs", 4)]), "Manual", null, "cssd", ct);
        Must(pending, pe, "pending load");

        // Issue trays to recent cases (set-to-patient traceability) and bring most back dirty.
        var recent = _done.Where(d => d.Session.Type == SessionType.Surgical).OrderByDescending(d => d.Session.Date).Take(5).ToList();
        var issueable = new Queue<string>(sterile.Where(b => b.EndsWith("-01", StringComparison.Ordinal)));
        foreach (var (b, _, _) in recent)
        {
            if (issueable.Count == 0) break;
            var code = issueable.Dequeue();
            Ok((await cssd.IssueAsync(code, b.Id, b.PatientId, "nurse2", ct)).Error, "issue " + code);
            if (issueable.Count % 2 == 0) Ok(await cssd.ReturnDirtyAsync(code, "cssd", ct), "return " + code);
        }

        // Endoscopes: reprocessed and ready, one used today, one past storage time, one quarantined after a failed leak test.
        for (var n = 0; n < scopes.Count; n++)
        {
            var sc = scopes[n];
            var t0 = n == 4 ? now.AddDays(-5) : now.AddHours(-20 + n);
            foreach (var (kind, passed, mins) in new[] { (Ast.ScopeEventKind.LeakTest, (bool?)true, 0), (Ast.ScopeEventKind.ManualClean, null, 10), (Ast.ScopeEventKind.AerCycle, true, 40), (Ast.ScopeEventKind.DryingIn, null, 75) })
                Ok((await cssd.RecordScopeEventAsync(new Ast.ScopeEventEdit(sc, kind, passed, null, null, null, kind == Ast.ScopeEventKind.AerCycle ? $"AER cycle {5500 + n}" : null, t0.AddMinutes(mins)), "cssd", ct)).Error, "scope event");
        }
        var endo = _done.Where(d => d.Session.Type == SessionType.Endoscopy).OrderByDescending(d => d.Session.Date).FirstOrDefault();
        if (endo.Booking is not null)
            Ok((await cssd.RecordScopeEventAsync(new Ast.ScopeEventEdit(scopes[0], Ast.ScopeEventKind.Use, null, null, endo.Booking.Id, endo.Booking.PatientId, null, now.AddMinutes(-30)), "nurse", ct)).Error, "scope use");
        Ok((await cssd.RecordScopeEventAsync(new Ast.ScopeEventEdit(scopes[5], Ast.ScopeEventKind.LeakTest, false, null, null, null, "Leak at the bending section rubber", now.AddMinutes(-20)), "cssd", ct)).Error, "scope leak fail");

        // Loan sets.
        var (loan1, l1e) = await cssd.SaveLoanAsync(new Ast.LoanEdit(null, loans, "Mini C-arm hand fixation set (loan)", 42, recent.FirstOrDefault().Booking?.Id), "cssd", ct);
        Ok(await cssd.AdvanceLoanAsync(Must(loan1, l1e, "loan").Id, Ast.LoanStatus.Received, null, null, "cssd", ct), "loan received");
        var (loan2, l2e) = await cssd.SaveLoanAsync(new Ast.LoanEdit(null, loans, "Small fragment set (trial)", 65, null), "cssd", ct);
        Must(loan2, l2e, "loan 2");

        // Stock, an order received and invoiced, a draft reorder, and an implant used on a hernia repair.
        Ast.StockItem Item(string code, string name, string unit, bool implant, int reorder, int qty, decimal cost) =>
            Must(stock.SaveItemAsync(new Ast.StockItemEdit(null, code, name, unit, implant, medSup, code + "-MS", reorder, qty, cost, "310", true), Actor, ct).GetAwaiter().GetResult().Item, [], code);
        var mesh = Item("MESH-1515", "Polypropylene hernia mesh 15 × 15 cm", "each", true, 3, 5, 145m);
        var clips = Item("CLIP-ML", "Ligating clips medium-large (cartridge)", "box", false, 4, 10, 62m);
        var gauze = Item("GAUZE-10", "Gauze swabs 10 × 10 (pk 10)", "pack", false, 50, 200, 1.85m);
        var indicators = Item("BI-STEAM", "Steam biological indicators (box 25)", "box", false, 2, 4, 210m);
        Item("SUT-30V", "Absorbable suture 3/0 (box 12)", "box", false, 6, 12, 96m);
        var (po, poe) = await stock.CreateOrderAsync(medSup, [new Ast.OrderLineEdit(mesh.Id, 5, null), new Ast.OrderLineEdit(clips.Id, 10, null), new Ast.OrderLineEdit(gauze.Id, 200, null), new Ast.OrderLineEdit(indicators.Id, 4, null)], "Monthly order", "cssd", ct);
        var order = Must(po, poe, "order");
        Ok(await stock.SetOrderStatusAsync(order.Id, Ast.PoStatus.Approved, "finance", ct), "approve order");
        Ok(await stock.SetOrderStatusAsync(order.Id, Ast.PoStatus.Sent, "cssd", ct), "send order");
        var lines = (await stock.OrdersAsync(true, ct)).Single(o => o.Id == order.Id).Items;
        Ok(await stock.ReceiveAsync(order.Id, lines.Select(l => new Ast.ReceiptLine(l.Id, l.Quantity, "L" + _rng.Next(10000, 99999), l.Code == "GAUZE-10" ? null : _today.AddMonths(_rng.Next(8, 30)))).ToList(), "cssd", ct), "receive order");
        var total = lines.Sum(l => l.Quantity * l.UnitCost);
        Ok((await stock.AddInvoiceAsync(order.Id, new Ast.InvoiceRequest("MSNZ-" + _rng.Next(20000, 29999), _today.AddDays(-1), _today.AddDays(19), total), "finance", ct)).Error, "invoice");
        Ok(await stock.UseAsync(new Ast.UseRequest(gauze.Id, 180, null, null, null, "Theatre use this month"), "nurse2", ct), "gauze use");
        Ok(await stock.UseAsync(new Ast.UseRequest(clips.Id, 7, null, null, null, "Theatre use this month"), "nurse2", ct), "clip use");
        var hernia = _done.FirstOrDefault(d => d.Booking.Procedure.Contains("hernia", StringComparison.OrdinalIgnoreCase));
        if (hernia.Booking is not null)
        {
            var lot = (await stock.LotsAsync(mesh.Id, ct))[0];
            Ok((await stock.RecordImplantAsync(new Ast.ImplantRequest(mesh.Id, lot.Id, null, "SN-" + _rng.Next(100000, 999999), "Demo Medical", "Left inguinal", hernia.Booking.PatientId, hernia.Booking.Id,
                hernia.Session.Date), "nurse2", ct)).Error, "implant");
        }
        await stock.DraftReordersAsync("cssd", ct);
        Ok((await cssd.RaiseAsync(new Ast.NcEdit(null, "Instrument damage", "Hand set: one Senn retractor found bent at inspection.", null, null, null, "Removed from tray, replacement ordered.", null, null, null), "cssd", ct)).Errors, "nonconformance");
    }

    private async Task RosterActivityAsync(CancellationToken ct)
    {
        var svc = S<Ros.RosterService>();
        Ros.Leave Leave((Ros.Leave? Leave, IReadOnlyList<string> Errors) r, string what) => Must(r.Leave, r.Errors, what);
        Monday(out var nextMonday);
        using (At(_today.AddDays(-20), 10))
        {
            var annual = Leave(await svc.RequestLeaveAsync(new Ros.LeaveRequest(_staff["claire"], nextMonday, nextMonday.AddDays(4), Ros.LeaveType.Annual, "Family wedding in Auckland"), "nurse2", ct), "annual leave");
            Ok((await svc.DecideLeaveAsync(annual.Id, Ros.LeaveStatus.Approved, "roster", ct)).Error, "approve leave");
            var sick = Leave(await svc.RequestLeaveAsync(new Ros.LeaveRequest(_staff["ana"], _today.AddDays(-12), _today.AddDays(-12), Ros.LeaveType.Sick, null), "roster", ct), "sick leave");
            Ok((await svc.DecideLeaveAsync(sick.Id, Ros.LeaveStatus.Approved, "roster", ct)).Error, "approve sick leave");
        }
        using (At(_today.AddDays(-2), 14))
        {
            Leave(await svc.RequestLeaveAsync(new Ros.LeaveRequest(_staff["hana"], nextMonday.AddDays(21), nextMonday.AddDays(25), Ros.LeaveType.Training, "Perioperative nursing conference"), "nurse", ct), "training leave");
            Leave(await svc.RequestLeaveAsync(new Ros.LeaveRequest(_staff["kiri"], nextMonday.AddDays(14), nextMonday.AddDays(14), Ros.LeaveType.Annual, "Appointment"), "reception", ct), "annual leave request");
            var mine = (await svc.ShiftsAsync(_today.AddDays(3), _today.AddDays(12), _staff["ana"], ct)).FirstOrDefault(x => x.Date.DayOfWeek is DayOfWeek.Tuesday or DayOfWeek.Friday);
            if (mine is not null)
                Ok((await svc.RequestSwapAsync(new Ros.SwapCreate(mine.Id, _staff["sue"], null, "Could you take this one? School event."), _staff["ana"], "nurse3", ct)).Errors, "shift swap");
        }
    }

    private void Monday(out DateOnly nextMonday)
    {
        nextMonday = _today.AddDays(1);
        while (nextMonday.DayOfWeek != DayOfWeek.Monday) nextMonday = nextMonday.AddDays(1);
    }

    // ------------------------------------------------------------------ theatre

    private async Task TheatreTemplatesAsync(DateOnly start, CancellationToken ct)
    {
        var svc = S<TheatreService>();
        (string Room, DayOfWeek Day, int Sh, int Sm, int Eh, int Em, SessionType Type, string Surgeon, string Anaes, int Every)[] lists =
        [
            ("TH1", DayOfWeek.Monday, 8, 0, 12, 30, SessionType.Surgical, "reid", "kowalski", 1),
            ("TH1", DayOfWeek.Monday, 13, 0, 17, 0, SessionType.Surgical, "whitaker", "grant", 1),
            ("TH1", DayOfWeek.Tuesday, 8, 0, 13, 0, SessionType.Surgical, "natarajan", "kowalski", 1),
            ("PR1", DayOfWeek.Tuesday, 8, 0, 12, 0, SessionType.Endoscopy, "lindqvist", "mehta", 1),
            ("TH1", DayOfWeek.Wednesday, 8, 30, 12, 30, SessionType.Surgical, "tipene", "grant", 1),
            ("PR1", DayOfWeek.Wednesday, 13, 0, 17, 0, SessionType.Endoscopy, "natarajan", "mehta", 1),
            ("TH1", DayOfWeek.Thursday, 8, 0, 16, 30, SessionType.Surgical, "reid", "kowalski", 1),
            ("PR1", DayOfWeek.Friday, 8, 0, 12, 0, SessionType.Endoscopy, "lindqvist", "mehta", 1),
            ("TH1", DayOfWeek.Friday, 8, 0, 12, 0, SessionType.Surgical, "whitaker", "grant", 2),
            ("TH1", DayOfWeek.Friday, 13, 0, 16, 0, SessionType.Surgical, "oconnor", "grant", 4),
        ];
        var monday = start;
        while (monday.DayOfWeek != DayOfWeek.Monday) monday = monday.AddDays(-1);
        foreach (var l in lists)
            Ok((await svc.SaveTemplateAsync(new TemplateEdit(null, _loc[l.Room], l.Day, new TimeOnly(l.Sh, l.Sm), new TimeOnly(l.Eh, l.Em), l.Type, _clin[l.Surgeon], _clin[l.Anaes], l.Every, monday, null, true), Actor, ct)).Error, "list template");
        var made = 0;
        for (var from = start; from <= _today.AddDays(42); from = from.AddDays(56))
        {
            var to = from.AddDays(55) > _today.AddDays(42) ? _today.AddDays(42) : from.AddDays(55);
            var result = await svc.GenerateFromTemplatesAsync(from, to, Actor, ct);
            // A short last window (e.g. a weekend) can legitimately create nothing – only fail if no lists are made at all (0.13.0 fix: the
            // demonstration loader failed on some days of the week).
            made += result.Created;
        }
        if (made == 0) throw new InvalidOperationException("Demo data – theatre: no lists were created.");
        // One list cancelled because the surgeon was away.
        var core = S<TheatreDbContext>();
        var away = await core.Sessions.Where(s => s.Date > _today.AddDays(14) && s.SurgeonId == _clin["tipene"]).OrderBy(s => s.Date).FirstOrDefaultAsync(ct);
        if (away is not null) Ok(await svc.CancelSessionAsync(away.Id, "reception", ct), "cancel list");
    }

    private static readonly Dictionary<string, (string Name, int Min, AnaestheticType An, bool Side, string? Fee)[]> Repertoire = new()
    {
        ["reid"] = [("Laparoscopic cholecystectomy", 75, AnaestheticType.General, false, "LAPCHOLE"), ("Inguinal hernia repair", 60, AnaestheticType.General, true, "HERNIA"),
                    ("Umbilical hernia repair", 45, AnaestheticType.General, false, "UMBHERNIA"), ("Excision of skin lesion", 20, AnaestheticType.Local, false, "SKINLES"),
                    ("Pilonidal sinus excision", 45, AnaestheticType.General, false, null)],
        ["natarajan"] = [("Haemorrhoidectomy", 30, AnaestheticType.General, false, null), ("Inguinal hernia repair", 60, AnaestheticType.General, true, "HERNIA"),
                         ("Laparoscopic cholecystectomy", 75, AnaestheticType.General, false, "LAPCHOLE"), ("Colonoscopy", 30, AnaestheticType.Sedation, false, "COLON"),
                         ("Colonoscopy with polypectomy", 45, AnaestheticType.Sedation, false, "COLON"), ("Flexible sigmoidoscopy", 20, AnaestheticType.None, false, "FLEXSIG")],
        ["whitaker"] = [("Carpal tunnel release", 20, AnaestheticType.Local, true, "CTR"), ("Trigger finger release", 20, AnaestheticType.Local, true, "TRIGGER"),
                        ("Dupuytren's fasciectomy", 60, AnaestheticType.Regional, true, null), ("Excision of ganglion", 30, AnaestheticType.Regional, true, null)],
        ["tipene"] = [("Excision of basal cell carcinoma with flap repair", 45, AnaestheticType.Local, false, "BCC"), ("Upper eyelid blepharoplasty", 60, AnaestheticType.Local, false, null),
                      ("Scar revision", 45, AnaestheticType.General, false, null), ("Excision of skin lesion", 20, AnaestheticType.Local, false, "SKINLES")],
        ["lindqvist"] = [("Colonoscopy", 30, AnaestheticType.Sedation, false, "COLON"), ("Gastroscopy", 15, AnaestheticType.Sedation, false, "GASTRO"),
                         ("Gastroscopy and colonoscopy", 45, AnaestheticType.Sedation, false, "GASTROCOL"), ("Colonoscopy with polypectomy", 45, AnaestheticType.Sedation, false, "COLON")],
        ["oconnor"] = [("Flexible cystoscopy", 20, AnaestheticType.Local, false, null), ("Vasectomy", 30, AnaestheticType.Local, false, null)],
    };

    private string KeyOf(Guid clinicianId) => _clin.First(c => c.Value == clinicianId).Key;

    private readonly List<(TheatreBooking Booking, TheatreSession Session, string Fee)> _done = [];
    private readonly List<(TheatreBooking Booking, TheatreSession Session, string Fee)> _upcoming = [];
    private readonly Dictionary<Guid, Guid> _referralOfPatient = [];

    private async Task ReferralsAsync(CancellationToken ct)
    {
        var svc = S<ReferralService>();
        var theatre = S<TheatreDbContext>();
        var sessions = await theatre.Sessions.AsNoTracking().Where(s => !s.IsCancelled && s.Date > _today.AddDays(2)).OrderBy(s => s.Date).ToListAsync(ct);
        (int Patient, string Specialist, ServiceType Service, Funder Funder, string Reason, string Proc, Laterality Side, AnaestheticType An, int Min, Priority Pri, string Outcome)[] items =
        [
            (60, "reid", ServiceType.Surgical, Funder.Insurer, "Symptomatic gallstones, two episodes of biliary colic", "Laparoscopic cholecystectomy", Laterality.NotApplicable, AnaestheticType.General, 75, Priority.SemiUrgent, "book"),
            (61, "reid", ServiceType.Surgical, Funder.SelfPay, "Painful right inguinal hernia, reducible", "Inguinal hernia repair", Laterality.Right, AnaestheticType.General, 60, Priority.Routine, "book"),
            (62, "whitaker", ServiceType.Surgical, Funder.Acc, "Left carpal tunnel syndrome, nerve conduction confirmed", "Carpal tunnel release", Laterality.Left, AnaestheticType.Local, 20, Priority.Routine, "book"),
            (63, "lindqvist", ServiceType.Endoscopy, Funder.HealthNz, "Positive bowel screening FIT test", "Colonoscopy", Laterality.NotApplicable, AnaestheticType.Sedation, 30, Priority.Urgent, "book"),
            (64, "lindqvist", ServiceType.Endoscopy, Funder.Insurer, "Dyspepsia not responding to PPI, age over 55", "Gastroscopy", Laterality.NotApplicable, AnaestheticType.Sedation, 15, Priority.SemiUrgent, "book"),
            (65, "tipene", ServiceType.Surgical, Funder.SelfPay, "Biopsy-proven BCC left cheek", "Excision of basal cell carcinoma with flap repair", Laterality.NotApplicable, AnaestheticType.Local, 45, Priority.SemiUrgent, "book"),
            (66, "natarajan", ServiceType.Surgical, Funder.Insurer, "Grade 3 haemorrhoids, bleeding", "Haemorrhoidectomy", Laterality.NotApplicable, AnaestheticType.General, 30, Priority.Routine, "wait"),
            (67, "whitaker", ServiceType.Surgical, Funder.SelfPay, "Dupuytren's contracture right ring finger, 40° MCPJ", "Dupuytren's fasciectomy", Laterality.Right, AnaestheticType.Regional, 60, Priority.Routine, "wait"),
            (68, "reid", ServiceType.Surgical, Funder.Insurer, "Umbilical hernia, enlarging", "Umbilical hernia repair", Laterality.NotApplicable, AnaestheticType.General, 45, Priority.Routine, "wait"),
            (69, "lindqvist", ServiceType.Endoscopy, Funder.HealthNz, "Iron deficiency anaemia", "Gastroscopy and colonoscopy", Laterality.NotApplicable, AnaestheticType.Sedation, 45, Priority.Urgent, "wait"),
            (70, "tipene", ServiceType.Surgical, Funder.SelfPay, "Dermatochalasis affecting vision", "Upper eyelid blepharoplasty", Laterality.NotApplicable, AnaestheticType.Local, 60, Priority.Routine, "hold"),
            (71, "natarajan", ServiceType.Endoscopy, Funder.Insurer, "Change in bowel habit, family history of bowel cancer", "Colonoscopy", Laterality.NotApplicable, AnaestheticType.Sedation, 30, Priority.SemiUrgent, "wait"),
            (72, "whitaker", ServiceType.Surgical, Funder.Acc, "Ganglion right wrist, painful", "Excision of ganglion", Laterality.Right, AnaestheticType.Regional, 30, Priority.Routine, "wait"),
            (73, "reid", ServiceType.Surgical, Funder.SelfPay, "Sebaceous cyst back, recurrent infection", "Excision of skin lesion", Laterality.NotApplicable, AnaestheticType.Local, 20, Priority.Routine, "decline"),
            (74, "lindqvist", ServiceType.Endoscopy, Funder.HealthNz, "Abdominal pain – already under Nelson Hospital gastroenterology", "Colonoscopy", Laterality.NotApplicable, AnaestheticType.Sedation, 30, Priority.Routine, "decline"),
            (75, "tipene", ServiceType.Surgical, Funder.SelfPay, "Scar revision abdomen", "Scar revision", Laterality.NotApplicable, AnaestheticType.General, 45, Priority.Routine, "withdraw"),
            (76, "reid", ServiceType.Surgical, Funder.Insurer, "Left inguinal hernia, intermittent pain", "", Laterality.NotApplicable, AnaestheticType.General, 0, Priority.Routine, "triage"),
            (77, "whitaker", ServiceType.Surgical, Funder.Acc, "Trigger finger right middle finger after injury", "", Laterality.NotApplicable, AnaestheticType.General, 0, Priority.Routine, "triage"),
            (78, "lindqvist", ServiceType.Endoscopy, Funder.HealthNz, "Positive FIT – bowel screening programme", "", Laterality.NotApplicable, AnaestheticType.General, 0, Priority.Routine, "triage"),
            (79, "natarajan", ServiceType.Surgical, Funder.SelfPay, "Perianal abscess history, ?fistula", "", Laterality.NotApplicable, AnaestheticType.General, 0, Priority.Routine, "triage"),
            (80, "oconnor", ServiceType.Surgical, Funder.SelfPay, "Requests vasectomy", "", Laterality.NotApplicable, AnaestheticType.General, 0, Priority.Routine, "triage"),
            (81, "tipene", ServiceType.Surgical, Funder.SelfPay, "Changing pigmented lesion left shoulder", "", Laterality.NotApplicable, AnaestheticType.General, 0, Priority.Routine, "triage"),
        ];
        var gps = new[] { ("Dr Anna Whyte", "Richmond Family Health (demo)", "31ABCD"), ("Dr Paul Ngata", "Stoke Medical Centre (demo)", "32ABCE"), ("Dr Lisa Moana", "Nelson City Doctors (demo)", "33ABCF"),
                          ("Dr Gareth Lloyd", "Motueka Health (demo)", "34ABCG"), ("Dr Kate Oliver", "Brightwater Medical (demo)", "35ABCH") };
        var n = 0;
        foreach (var it in items)
        {
            n++;
            var patient = P(it.Patient);
            var received = _today.AddDays(-(items.Length - n) * 2 - 3);
            var gp = gps[n % gps.Length];
            Referral referral;
            using (At(received, 10, 15))
            {
                var source = it.Funder switch { Funder.Acc => ReferralSource.Acc, Funder.HealthNz => ReferralSource.HealthNz, _ => ReferralSource.GeneralPractice };
                var (r, errors) = await svc.CreateReferralAsync(new NewReferral(patient.Id, received, source, gp.Item1, gp.Item2, gp.Item3, _clin[it.Specialist], it.Service, it.Funder,
                    it.Funder switch { Funder.Acc => $"ACC{4000000 + n * 731}", Funder.Insurer => $"SX-{88000 + n}", _ => null }, it.Reason), "reception", ct);
                referral = Must(r, errors, "referral");
            }
            _referralOfPatient[patient.Id] = referral.Id;
            if (it.Outcome == "triage") continue;
            using (At(received.AddDays(3), 16, 30))
            {
                var user = DemoAccounts.All.First(a => a.DisplayName == (_clinName(it.Specialist))).UserName;
                if (it.Outcome == "decline")
                {
                    Ok((await svc.TriageAsync(referral.Id, new TriageDecision(false, null, it.Patient == 74 ? "Already under the care of Health NZ gastroenterology; please refer back there." : "Can be managed in general practice (minor surgery).",
                        null, Laterality.NotApplicable, AnaestheticType.General, 0, Priority.Routine, null), user, ct)).Errors, "decline referral");
                    continue;
                }
                if (it.Outcome == "withdraw") { Ok(await svc.WithdrawReferralAsync(referral.Id, "Patient decided not to proceed", "reception", ct), "withdraw referral"); continue; }
                var (entry, errs) = await svc.TriageAsync(referral.Id, new TriageDecision(true, "Seen in clinic; consented.", null, it.Proc, it.Side, it.An, it.Min, it.Pri, received.AddDays(3)), user, ct);
                var e = Must(entry, errs, "accept referral");
                if (it.Outcome == "hold") Ok(await svc.HoldAsync(e.Id, true, "Patient travelling overseas", _today.AddDays(45), "reception", ct), "hold");
                if (it.Outcome == "book")
                {
                    var session = sessions.Where(s => s.SurgeonId == _clin[it.Specialist] && s.Date >= _today.AddDays(5)).Skip(n % 2).FirstOrDefault()
                        ?? throw new InvalidOperationException("Demo data – no list for waitlist booking.");
                    var res = await svc.BookAsync(e.Id, session.Id, acceptWarnings: true, "reception", ct);
                    Ok(res.Errors, "book from waitlist");
                }
            }
        }
        // Patients added straight to the waitlist (seen in clinic, no referral letter).
        using (At(_today.AddDays(-9), 11))
            foreach (var (pi, key, proc, min, an, svcType) in new[] { (82, "reid", "Inguinal hernia repair", 60, AnaestheticType.General, ServiceType.Surgical), (83, "lindqvist", "Colonoscopy", 30, AnaestheticType.Sedation, ServiceType.Endoscopy),
                         (84, "whitaker", "Carpal tunnel release", 20, AnaestheticType.Local, ServiceType.Surgical) })
                Ok((await svc.AddToWaitlistAsync(new NewWaitlistEntry(P(pi).Id, proc, proc.Contains("hernia") || proc.Contains("Carpal") ? Laterality.Left : Laterality.NotApplicable, an, min, svcType, _clin[key],
                    Funder.SelfPay, Priority.Routine, _today.AddDays(-9), "Added at clinic"), "reception", null, ct)).Errors, "waitlist entry");
    }

    private string _clinName(string key) => key switch
    {
        "reid" => "Dr Hamish Reid",
        "natarajan" => "Dr Priya Natarajan",
        "whitaker" => "Dr Tom Whitaker",
        "tipene" => "Dr Mereana Tipene",
        "lindqvist" => "Dr Sarah Lindqvist",
        "oconnor" => "Dr Liam O'Connor",
        "kowalski" => "Dr Ben Kowalski",
        "grant" => "Dr Fiona Grant",
        _ => "Dr Raj Mehta"
    };

    private async Task BookingsAsync(CancellationToken ct)
    {
        var svc = S<TheatreService>();
        var tdb = S<TheatreDbContext>();
        var sessions = await tdb.Sessions.AsNoTracking().Where(s => !s.IsCancelled).OrderBy(s => s.Date).ThenBy(s => s.StartTime).ToListAsync(ct);
        var busy = new HashSet<(Guid, DateOnly)>((await tdb.Bookings.AsNoTracking().Join(tdb.Sessions, b => b.SessionId, s => s.Id, (b, s) => new { b.PatientId, s.Date }).ToListAsync(ct))
            .Select(x => (x.PatientId, x.Date)));
        var pool = Enumerable.Range(0, 60).ToList(); // referral patients (60+) are booked through the waitlist
        var next = 0;
        var trays = new Dictionary<string, string>
        {
            ["reid"] = "General set; Lap chole set",
            ["natarajan"] = "Anorectal set; General set",
            ["whitaker"] = "Hand set",
            ["tipene"] = "Plastics fine set",
            ["oconnor"] = "Minor set",
            ["lindqvist"] = ""
        };

        foreach (var s in sessions)
        {
            var key = KeyOf(s.SurgeonId);
            var daysAhead = s.Date.DayNumber - _today.DayNumber;
            var fill = daysAhead <= 7 ? 0.9 : daysAhead <= 21 ? 0.7 : 0.4;
            var capacity = (int)(s.EndTime - s.StartTime).TotalMinutes;
            var existing = await tdb.Bookings.Where(b => b.SessionId == s.Id && b.Status != BookingStatus.Cancelled).SumAsync(b => b.DurationMinutes + TheatreService.TurnoverMinutes, ct);
            var used = existing;
            var order = 0;
            var created = new List<(TheatreBooking, string)>();
            while (true)
            {
                var proc = Pick(Repertoire[key]);
                if (s.Type == SessionType.Endoscopy && proc.An is not (AnaestheticType.Sedation or AnaestheticType.None)) continue;
                if (s.Type == SessionType.Surgical && key == "natarajan" && proc.An == AnaestheticType.Sedation) continue;
                if (used + proc.Min + TheatreService.TurnoverMinutes > capacity * fill) break;
                int pi = -1;
                for (var tries = 0; tries < pool.Count; tries++)
                {
                    var cand = pool[(next + tries) % pool.Count];
                    if (!busy.Contains((P(cand).Id, s.Date)) && !(daysAhead < 0 && _done.Count(d => d.Booking.PatientId == P(cand).Id) >= 2)) { pi = cand; next = (next + tries + 1) % pool.Count; break; }
                }
                if (pi < 0) break;
                var patient = P(pi);
                var payment = proc.Fee is null && key == "whitaker" ? PaymentType.Acc : (PaymentType)new[] { 1, 2, 2, 3, 1, 2, 4 }[_rng.Next(7)];
                var side = proc.Side ? (Chance(0.5) ? Laterality.Left : Laterality.Right) : Laterality.NotApplicable;
                var bookedOn = daysAhead < 0 ? s.Date.AddDays(-14 - _rng.Next(0, 20)) : _today.AddDays(-_rng.Next(1, 25));
                if (bookedOn > _today) bookedOn = _today;
                TheatreBooking booking;
                using (At(bookedOn, 9 + _rng.Next(0, 7), _rng.Next(0, 59)))
                {
                    var r = await svc.BookAsync(new NewBooking(s.Id, patient.Id, proc.Name, side, proc.Min, proc.An, null, AcceptWarnings: true, payment, IsTentative: daysAhead > 21 && Chance(0.2)), "reception", ct);
                    booking = Must(r.Booking, r.Errors, "booking");
                }
                busy.Add((patient.Id, s.Date));
                used += proc.Min + TheatreService.TurnoverMinutes;
                created.Add((booking, proc.Fee ?? "FAC-TH30"));
                order++;
            }
            // Bookings made through the waitlist on this list.
            foreach (var b in await tdb.Bookings.Where(b => b.SessionId == s.Id).ToListAsync(ct))
                if (created.All(c => c.Item1.Id != b.Id)) created.Add((b, FeeFor(b.Procedure)));

            await ProgressAsync(svc, s, created, key, trays.GetValueOrDefault(key, ""), daysAhead, ct);
        }
    }

    private static string FeeFor(string procedure) => procedure switch
    {
        var p when p.StartsWith("Colonoscopy", StringComparison.Ordinal) => "COLON",
        "Gastroscopy" => "GASTRO",
        "Gastroscopy and colonoscopy" => "GASTROCOL",
        "Carpal tunnel release" => "CTR",
        "Inguinal hernia repair" => "HERNIA",
        "Laparoscopic cholecystectomy" => "LAPCHOLE",
        "Excision of basal cell carcinoma with flap repair" => "BCC",
        _ => "FAC-TH30"
    };

    /// <summary>Moves each booking through the day like staff would: arrived, in theatre, recovery, discharged (with theatre times), or cancelled/DNA.</summary>
    private async Task ProgressAsync(TheatreService svc, TheatreSession s, List<(TheatreBooking Booking, string Fee)> list, string key, string trays, int daysAhead, CancellationToken ct)
    {
        var t = s.StartTime;
        var i = 0;
        foreach (var (b, fee) in list.OrderBy(x => x.Booking.Order))
        {
            i++;
            var checks = new List<string> { "consent", "form", "adult" };
            if (b.Payment is PaymentType.Insurer or PaymentType.Acc) checks.Add("approval");
            if (b.Payment == PaymentType.SelfFunded) checks.Add("estimate");
            if (b.Anaesthetic == AnaestheticType.General) checks.Add("anaesthetic");
            var scope = s.Type == SessionType.Endoscopy ? (b.Procedure.StartsWith("Gastro", StringComparison.Ordinal) ? "GIF-H190-0" : "CF-HQ190L-") + (1 + i % 3) : null;

            if (daysAhead > 0)
            {
                if (daysAhead <= 7) Ok(await svc.SetStatusAsync(b.Id, BookingStatus.Confirmed, null, "reception", ct), "confirm");
                var ticked = daysAhead <= 3 ? checks : daysAhead <= 14 ? checks.Take(2).ToList() : [];
                Ok(await svc.UpdateDetailsAsync(b.Id, new BookingDetails(b.IsTentative, b.Payment, b.Payment == PaymentType.SelfFunded && daysAhead <= 14 ? "Deposit $500 paid (EFTPOS)" : null, ticked, false,
                    null, null, trays.Length > 0 ? trays : null, null, null, null, null), "reception", ct), "booking details");
                _upcoming.Add((b, s, fee));
                continue;
            }
            if (daysAhead < 0 && Chance(0.05))
            {
                using (At(s.Date.AddDays(-2), 11)) Ok(await svc.SetStatusAsync(b.Id, BookingStatus.Cancelled, Pick(new[] { "Unwell – COVID positive", "Patient request – work commitments", "Surgeon request – further imaging needed" }), "reception", ct), "cancel");
                continue;
            }
            if (daysAhead < 0 && Chance(0.02))
            {
                using (At(s.Date, 12)) Ok(await svc.SetStatusAsync(b.Id, BookingStatus.DidNotAttend, null, "reception", ct), "DNA");
                continue;
            }
            var tin = t.AddMinutes(5);
            var tout = tin.AddMinutes(Math.Max(10, b.DurationMinutes + _rng.Next(-8, 15)));
            t = tout.AddMinutes(TheatreService.TurnoverMinutes);
            // Today: the list is in progress.
            var now = TimeOnly.FromDateTime(_clock.GetLocalNow().DateTime);
            var stage = daysAhead < 0 ? 4 : tout.AddMinutes(60) <= now ? 4 : tout <= now ? 3 : tin <= now ? 2 : tin.AddMinutes(-60) <= now ? 1 : 0;
            if (stage == 0) { Ok(await svc.SetStatusAsync(b.Id, BookingStatus.Confirmed, null, "reception", ct), "confirm today"); continue; }
            using (At(s.Date, Math.Max(6, tin.Hour - 1), tin.Minute)) Ok(await svc.SetStatusAsync(b.Id, BookingStatus.Arrived, null, "reception", ct), "arrived");
            if (stage >= 2) using (At(s.Date, tin.Hour, tin.Minute)) Ok(await svc.SetStatusAsync(b.Id, BookingStatus.InTheatre, null, "nurse2", ct), "in theatre");
            if (stage >= 3) using (At(s.Date, tout.Hour, tout.Minute)) Ok(await svc.SetStatusAsync(b.Id, BookingStatus.Recovery, null, "nurse2", ct), "recovery");
            var discharge = tout.AddMinutes(60 + _rng.Next(0, 60));
            if (stage >= 4) using (At(s.Date, discharge.Hour, discharge.Minute)) Ok(await svc.SetStatusAsync(b.Id, BookingStatus.Discharged, null, "nurse3", ct), "discharged");
            using (At(s.Date, discharge.Hour, discharge.Minute))
                Ok(await svc.UpdateDetailsAsync(b.Id, new BookingDetails(false, b.Payment, null, checks, false, stage >= 3 ? tin : null, stage >= 3 ? tout : null,
                    trays.Length > 0 ? trays : null, stage >= 3 && trays.Length > 0 ? trays : null, key == "whitaker" && i == 1 ? "Mini C-arm (loan)" : null, scope, null), "nurse2", ct), "theatre record");
            if (stage >= 4) _done.Add((b, s, fee));
        }
    }

    private async Task AppointmentsAsync(CancellationToken ct)
    {
        var svc = S<TheatreService>();
        var slots = new[] { (9, 0), (9, 30), (10, 0), (10, 30), (11, 0), (14, 0), (14, 30), (15, 0) };
        var specialists = new[] { "reid", "natarajan", "whitaker", "tipene", "lindqvist" };
        var n = 0;
        for (var d = _today.AddDays(-28); d <= _today.AddDays(28); d = d.AddDays(1))
        {
            if (!Weekday(d) || d.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Thursday) continue;
            var key = specialists[d.DayNumber % specialists.Length];
            foreach (var (h, m) in slots.Where((_, i) => (i + d.Day) % 3 != 0))
            {
                n++;
                var patient = P(n % 5 == 0 ? 60 + n % 25 : n * 7 % 85);
                var kind = n % 5 == 0 ? AppointmentKind.FollowUp : n % 11 == 0 ? AppointmentKind.PhoneCall : n % 7 == 0 ? AppointmentKind.PreAdmission : AppointmentKind.Consultation;
                (Appointment? Appointment, IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings) r;
                using (At(d < _today ? d.AddDays(-10) : _today.AddDays(-3), 10))
                    r = await svc.BookAppointmentAsync(new NewAppointment(patient.Id, d, new TimeOnly(h, m), kind == AppointmentKind.PhoneCall ? 15 : 30, kind,
                        kind == AppointmentKind.PreAdmission ? _clin["kowalski"] : _clin[key], kind == AppointmentKind.PhoneCall ? null : _loc[n % 2 == 0 ? "CR1" : "CR2"],
                        kind == AppointmentKind.FollowUp, n % 13 == 0 && d > _today, null, AcceptWarnings: true), "reception", ct);
                if (r.Appointment is null) continue; // clash with another appointment – skip
                var status = d < _today ? (n % 17 == 0 ? AppointmentStatus.DidNotAttend : n % 19 == 0 ? AppointmentStatus.Cancelled : AppointmentStatus.Completed)
                    : d == _today && h < _clock.GetLocalNow().Hour ? AppointmentStatus.Arrived : d <= _today.AddDays(2) ? AppointmentStatus.Confirmed : AppointmentStatus.Booked;
                if (status != AppointmentStatus.Booked)
                    using (At(d, h, m))
                        Ok(await svc.UpdateAppointmentAsync(r.Appointment.Id, status, status == AppointmentStatus.Cancelled ? "Patient rescheduled" : null, false, null, "reception", ct), "appointment status");
            }
        }
    }

    // ------------------------------------------------------------------ forms, billing, labs, letters

    private static Dictionary<string, string> Answers(int i)
    {
        var a = new Dictionary<string, string>
        {
            ["height_cm"] = (155 + i % 30).ToString(),
            ["weight_kg"] = (58 + i * 3 % 40).ToString(),
            ["support_person"] = "Partner – 021 555 0199",
            ["lives_alone"] = i % 6 == 0 ? "Yes" : "No",
            ["heart"] = "No",
            ["pacemaker"] = "No",
            ["high_bp"] = i % 3 == 0 ? "Yes" : "No",
            ["lung"] = "No",
            ["sleep_apnoea"] = "No",
            ["diabetes"] = i % 7 == 0 ? "Yes – tablets" : "No",
            ["kidney_liver"] = "No",
            ["stroke"] = "No",
            ["bleeding"] = "No",
            ["infection"] = "No",
            ["pregnant"] = "Not applicable",
            ["blood_thinners"] = i % 5 == 0 ? "Yes" : "No",
            ["herbal"] = "No",
            ["allergies"] = i % 4 == 0 ? "Yes" : "No",
            ["latex"] = "No",
            ["anaesthetic_problems"] = "No",
            ["family_mh"] = "No",
            ["teeth"] = "No",
            ["neck"] = "No",
            ["smoking"] = i % 8 == 0 ? "Smoke" : "Never",
            ["alcohol"] = "1–10",
            ["mobility"] = "Independently",
            ["interpreter"] = "No",
            ["confirm"] = "Yes",
            ["medications"] = i % 3 == 0 ? "Cilazapril 2.5 mg daily" : "None",
        };
        if (a["blood_thinners"] == "Yes") a["blood_thinners_details"] = "Aspirin 100 mg daily";
        if (a["allergies"] == "Yes") a["allergies_details"] = "Penicillin – rash";
        if (i == 9) { a["pacemaker"] = "Yes"; a["heart"] = "Yes"; a["heart_details"] = "Pacemaker 2023 for heart block"; }
        // PAQ-2 triage questions (0.22.0)
        a["snoring_loud"] = i % 4 == 1 ? "Yes" : "No";
        a["daytime_tired"] = i % 5 == 1 ? "Yes" : "No";
        a["observed_apnoea"] = i == 6 ? "Yes" : "No";
        a["stairs"] = i == 11 ? "No" : "Yes";
        a["recent_cardiac_stroke"] = "No";
        a["home_oxygen"] = "No";
        a["glp1"] = i == 8 ? "Yes" : "No";
        if (i == 8) { a["glp1_details"] = "Ozempic 1 mg on Sundays"; a["weight_kg"] = "128"; a["height_cm"] = "172"; }
        if (i == 6) { a["neck_cm"] = "44"; a["sleep_apnoea"] = "Yes"; a["cpap_use"] = "No"; }
        return a;
    }

    private async Task FormsAsync(CancellationToken ct)
    {
        var svc = S<FormService>();
        var i = 0;
        foreach (var (b, s, _) in _upcoming.Where(u => u.Session.Date <= _today.AddDays(16)).OrderBy(u => u.Session.Date))
        {
            i++;
            var patient = _patients.FirstOrDefault(p => p.Id == b.PatientId) ?? await S<PatientsDbContext>().Patients.AsNoTracking().SingleAsync(p => p.Id == b.PatientId, ct);
            FormRequest req; string token;
            using (At(s.Date.AddDays(-12) < _today ? s.Date.AddDays(-12) : _today, 10))
            {
                var (r, tk, err) = await svc.CreateAsync(patient.Id, b.Id, "nurse", ct);
                Ok(err, "questionnaire link");
                req = r!; token = tk!;
            }
            if (i % 5 == 4) continue; // not opened yet
            using (At(s.Date.AddDays(-10) < _today ? s.Date.AddDays(-10) : _today, 19))
            {
                Ok((await svc.VerifyAsync(token, patient.DateOfBirth, ct)).Error, "verify link");
                var (ok, errors) = await svc.SubmitAsync(token, patient.DateOfBirth, Answers(i), true, ct);
                if (!ok) Ok(errors, "submit questionnaire");
            }
            if (s.Date > _today.AddDays(6) || i == 9) continue; // still to triage
            var rows = await svc.ListAsync("to-triage", patient.Id, ct);
            var row = rows.Count > 0 ? rows[0] : null;
            if (row is null) continue;
            using (At(s.Date.AddDays(-6) < _today ? s.Date.AddDays(-6) : _today, 11))
                Ok(await svc.TriageAsync(row.Id, Enum.Parse<TriageCategory>(row.Suggested ?? "Green"), row.Suggested == "Green" ? "Fit for day surgery" : "Discussed with anaesthetist – proceed",
                    row.Suggested == "Green" ? null : "Phoned patient to confirm details", addAllergyAlert: Answers(i)["allergies"] == "Yes", "nurse", ct), "triage questionnaire");
        }
    }

    /// <summary>Triage (0.22.0): the example rules approved for the demo only, triage of the upcoming bookings, and sign-offs by a nurse and an anaesthetist.</summary>
    private async Task TriageAsync(CancellationToken ct)
    {
        var rules = S<BrightPAS.Modules.Triage.TriageRulesService>();
        var rs = await rules.SeedExampleAsync("fgrant", ct);
        if (rs is null) return;
        Ok(await rules.ApproveAsync(rs.Id, "DEMONSTRATION ONLY – not a clinical approval. TDS's anaesthetists must review the rules before real use.", "fgrant", "Anaesthetist", ct), "approve demo rules");
        var svc = S<BrightPAS.Modules.Triage.TriageService>();
        await svc.ScanAsync(ct);
        var open = await svc.WorklistAsync("open", ct);
        var n = 0;
        foreach (var w in open.Where(w => w.Suggested <= BrightPAS.Modules.Triage.TriageOutcome.SuitableWithPrecautions && w.ProcedureDate <= _today.AddDays(5)).Take(6))
        {
            Ok(await svc.SignOffAsync(w.Id, new(w.Suggested, null, null, "Questionnaire reviewed; phoned patient to confirm escort.", null), false, "nurse", "Nurse", ct), "triage sign-off");
            n++;
        }
        // 0.36.0: early warning score on the day switched on; anaesthetist video reviews.
        var ts = await svc.SettingsAsync(ct);
        (ts.EwsOnTheDay, ts.EwsReviewAt, ts.VideoLinkTemplate) = (true, 5, "https://meet.example.nz/tds-{code}");
        Ok(await svc.SaveSettingsAsync(ts, "fgrant", ct), "triage settings");
        var rv = S<BrightPAS.Modules.Triage.ReviewService>();
        var grant = (await rv.AnaesthetistsAsync(ct)).First(c => c.UserName == "fgrant");
        var reviews = open.Where(w => w.Suggested == BrightPAS.Modules.Triage.TriageOutcome.AnaesthetistReview).ToList();
        var review = reviews.FirstOrDefault();
        if (review is not null)
        {
            BrightPAS.Modules.Triage.Review? r1;
            using (At(_today.AddDays(-1), 9))
            {
                (r1, var re1) = await rv.BookAsync(new(review.Id, grant.Id, BrightPAS.Modules.Triage.ReviewMode.Video, _today.ToDateTime(new TimeOnly(8, 0)), null, null, "Pacemaker / cardiac history"), "nurse", ct);
                Ok(re1, "review booked");
            }
            using (At(_today, 8, 20))
                Ok(await rv.FinishAsync(r1!.Id, new(BrightPAS.Modules.Triage.ReviewStatus.Done, "Video review: device checked last month, exercise tolerance good. Suitable with precautions."), "fgrant", ct), "review done");
        }
        // A second one waiting for review gets a phone appointment tomorrow.
        if (reviews.Skip(1).FirstOrDefault() is { } next && (next.ProcedureDate is null || next.ProcedureDate > _today.AddDays(1)))
            Ok((await rv.BookAsync(new(next.Id, grant.Id, BrightPAS.Modules.Triage.ReviewMode.Phone, _today.AddDays(1).ToDateTime(new TimeOnly(12, 30)), null, "021 555 0142", "Discuss sleep apnoea and CPAP"), "nurse", ct)).Errors, "phone review");
        if (review is not null)
            Ok(await svc.SignOffAsync(review.Id, new(BrightPAS.Modules.Triage.TriageOutcome.SuitableWithPrecautions, 3, "First on the list; device check on admission", "Reviewed in pre-assessment clinic.", "Reviewed by anaesthetist – suitable with precautions"), true, "fgrant", "Anaesthetist", ct), "anaesthetist sign-off");
        // Today's patients with observations: an early warning score of 5 on admission re-runs triage (anaesthetist to review).
        var emrDb = S<Emr.EmrDbContext>();
        var todayIds = _upcoming.Where(x => x.Session.Date == _today).Select(x => x.Booking.Id).ToList();
        var todayEp = await emrDb.Episodes.AsNoTracking().Where(e => todayIds.Contains(e.BookingId)).OrderBy(e => e.Id).FirstOrDefaultAsync(ct);
        if (todayEp is not null)
        {
            Ok((await S<Emr.EmrService>().ObserveAsync(todayEp.Id, new Emr.ObservationRequest(_clock.GetUtcNow(), 22, 95, false, null, 105, 70, 112, 37.2m, "A", 1, 0), "nurse", ct)).Errors, "EWS observations");
            await svc.ScanAsync(ct);
        }
    }

    /// <summary>0.25.0: outbox hold (short in the demo), form designer forms and an entry, de-identified extracts.</summary>
    private async Task SafetyFormsResearchAsync(CancellationToken ct)
    {
        // Outbox: 10 seconds in the demo so the test robot's text messages arrive quickly (real default 2 minutes).
        Ok(await S<BrightPAS.Modules.Reminders.ReminderService>().SaveSafetyAsync(10, 600, null, "admin", ct), "outbox settings");

        var fd = S<BrightPAS.Modules.Forms.FormDesignerService>();
        static BrightPAS.Modules.Forms.FieldEdit F(string key, string label, BrightPAS.Modules.Forms.FieldType t, bool req = false, string? section = null, string? showKey = null, string? showVal = null, string? calc = null, string? maps = null, decimal? min = null, decimal? max = null, params string[] opts) =>
            new(key, section, label, t, req, min, max, showKey, showVal, calc, maps, null, [.. opts.Select(o => { var i = o.LastIndexOf('='); return i > 0 ? new BrightPAS.Modules.Forms.OptionEdit(o[..i], int.Parse(o[(i + 1)..], System.Globalization.CultureInfo.InvariantCulture)) : new BrightPAS.Modules.Forms.OptionEdit(o, null); })]);
        var (preop, e1) = await fd.CreateAsync("NPA", "Pre-operative nursing assessment", BrightPAS.Modules.Forms.FormCategory.Clinical, BrightPAS.Modules.Forms.DesignSource.Designer,
        [
            F("h1", "Measurements", BrightPAS.Modules.Forms.FieldType.Heading, section: "Measurements"),
            F("weight", "Weight (kg)", BrightPAS.Modules.Forms.FieldType.Number, true, "Measurements", maps: "weight_kg", min: 20, max: 300),
            F("height", "Height (cm)", BrightPAS.Modules.Forms.FieldType.Number, true, "Measurements", maps: "height_cm", min: 100, max: 230),
            F("bmi", "BMI", BrightPAS.Modules.Forms.FieldType.Calculated, section: "Measurements", calc: "bmi(weight,height)"),
            F("bp_sys", "Blood pressure – systolic", BrightPAS.Modules.Forms.FieldType.Number, false, "Measurements", maps: "bp_sys", min: 60, max: 260),
            F("allergies", "Any allergies?", BrightPAS.Modules.Forms.FieldType.YesNo, true, "Allergies"),
            F("allergy_detail", "Allergy and reaction", BrightPAS.Modules.Forms.FieldType.Text, true, "Allergies", "allergies", "yes", maps: "allergy"),
            F("fasting", "Fasting from", BrightPAS.Modules.Forms.FieldType.Choice, true, "On the day", opts: ["Midnight", "06:00", "Clear fluids until 2 hours before"]),
            F("escort", "Responsible adult for 24 hours confirmed", BrightPAS.Modules.Forms.FieldType.YesNo, true, "On the day"),
            F("signed", "Nurse", BrightPAS.Modules.Forms.FieldType.Signature, true, "On the day"),
        ], "quality", ct);
        Ok(e1, "pre-op form");
        Ok(await fd.PublishAsync(preop!.Id, true, "DEMONSTRATION ONLY – Clinical Governance approval to be recorded for real forms.", "fgrant", ct), "publish pre-op form");
        var (cssd, e2) = await fd.CreateAsync("CSSD-DAILY", "CSSD daily start-up checks", BrightPAS.Modules.Forms.FormCategory.Cssd, BrightPAS.Modules.Forms.DesignSource.Designer,
        [
            F("bd", "Bowie-Dick test passed (Sterilizer 1)", BrightPAS.Modules.Forms.FieldType.YesNo, true), F("leak", "Leak test passed", BrightPAS.Modules.Forms.FieldType.YesNo, true),
            F("washer", "Washer daily check done", BrightPAS.Modules.Forms.FieldType.YesNo, true), F("fault", "What was wrong?", BrightPAS.Modules.Forms.FieldType.LongText, true, showKey: "bd", showVal: "no"),
            F("score", "Checks passed", BrightPAS.Modules.Forms.FieldType.Calculated, calc: "count(bd,leak,washer)"), F("tech", "Technician", BrightPAS.Modules.Forms.FieldType.Signature, true),
        ], "quality", ct);
        Ok(e2, "CSSD form");
        Ok(await fd.PublishAsync(cssd!.Id, false, null, "quality", ct), "publish CSSD form");
        var (entry, e3) = await fd.StartAsync(preop.Id, _patients[3].Id, null, "nurse", ct);
        Ok(e3, "start pre-op entry");
        Ok((await fd.SaveEntryAsync(entry!.Id, new Dictionary<string, string> { ["weight"] = "82", ["height"] = "171", ["bp_sys"] = "132", ["allergies"] = "no", ["fasting"] = "Midnight", ["escort"] = "yes", ["signed"] = "Claire Bishop RN" }, true, "nurse", ct)).Errors, "pre-op entry");

        // De-identified reporting: a Board aggregate (released) and a research request waiting for the Privacy Officer.
        var rx = S<BrightPAS.Modules.Research.ExtractService>();
        var (agg, e4) = await rx.CreateAsync(new("Operations by procedure – Board", "episodes", BrightPAS.Modules.Research.DeidLevel.Aggregate, _today.AddDays(-365), _today, BrightPAS.Modules.Research.ExtractPurpose.Board,
            "TDS Board", null, null, 5, false, ["procedure", "sex"]), "quality", ct);
        Ok(e4, "aggregate extract");
        await rx.ReleaseAsync(agg!.Id, "quality", ct);
        Ok((await rx.CreateAsync(new("Hernia outcomes study", "episodes", BrightPAS.Modules.Research.DeidLevel.Pseudonymised, _today.AddDays(-365), _today, BrightPAS.Modules.Research.ExtractPurpose.Research,
            "Dr Ben Hall (investigator)", "HDEC 2026 FULL 0001 (DEMONSTRATION)", null, 5, false, ["date_of_birth", "sex", "procedure", "operation_date", "outcome", "triage_outcome"]), "quality", ct)).Errors, "research extract");
    }

    private async Task ClaimsAsync(CancellationToken ct)
    {
        var cl = S<BrightPAS.Modules.Claims.ClaimsService>();
        await cl.SeedFundersAsync(ct);
        var funders = await cl.FundersAsync(true, ct);
        foreach (var f in funders)
            Ok((await cl.SaveFunderAsync(new(f.Id, f.Code, f.Name, f.Kind, f.SubmitBy, f.PriorApprovalRequired, f.Kind == BrightPAS.Modules.Claims.FunderKind.Acc ? null : $"claims@{f.Code.ToLowerInvariant()}.example.nz",
                $"TDS-{f.Code}-0042", true, "DEMONSTRATION provider number"), "admin", ct)).Error, "funder");
        Guid Funder(string? payerName) => funders.Single(f => f.Code == (payerName switch { "Southern Cross" => "SX", "nib" => "NIB", "AIA" => "AIA", "Partners Life" => "PL", "ACC" => "ACC", _ => "HNZ" })).Id;
        Ok(await S<BrightPAS.Modules.Claims.XeroService>().SaveSettingsAsync(new(BrightPAS.Modules.Claims.XeroMode.File, "200", "OUTPUT2", "NONE", null, null, null, null, null), "admin", ct), "xero");
        Ok(await S<BrightPAS.Modules.Claims.TerminalService>().SaveSettingsAsync(BrightPAS.Modules.Claims.TerminalProvider.Simulator, "DEMO-T1", "admin", ct), "terminal");
        Ok(await S<BrightPAS.Web.Integration.HealthIdentityService>().SaveSettingsAsync(new(BrightPAS.Modules.Claims.IdentityMode.Simulator, null, null, null, null, null), "admin", ct), "identity");

        // Claims for insurer/ACC invoices still owing: approval → claim → ready; most sent in a claim file; one paid by remittance, one declined.
        var owing = await S<BillingDbContext>().Documents.AsNoTracking().Include(d => d.Lines).Include(d => d.Payments)
            .Where(d => d.Kind == DocumentKind.Invoice && (d.Payer == Payer.Insurer || d.Payer == Payer.Acc) && (d.Status == DocumentStatus.Issued || d.Status == DocumentStatus.PartPaid))
            .OrderBy(d => d.IssuedOn).Take(8).ToListAsync(ct);
        var made = new List<(BrightPAS.Modules.Claims.Claim Claim, Guid Funder)>();
        var n = 0;
        foreach (var d in owing)
        {
            n++;
            var fid = Funder(d.PayerName);
            var bal = BillingService.Calculate(d).Balance;
            var issued = d.IssuedOn ?? _today;
            using (At(issued.AddDays(-14), 10))
            {
                var (pa, e) = await cl.CreateApprovalAsync(new(d.PatientId, d.BookingId, fid, d.Payer == Payer.Insurer ? d.PayerReference : null, d.Payer == Payer.Acc ? $"DM{4100000 + n}" : null,
                    d.Lines.FirstOrDefault()?.Description ?? "Day surgery", bal, null), "reception", ct);
                Ok(e, "prior approval");
                Ok(await cl.MarkRequestedAsync(pa!.Id, "reception", ct), "approval requested");
                Ok(await cl.DecideApprovalAsync(pa.Id, new(BrightPAS.Modules.Claims.ApprovalStatus.Approved, $"APP-{60000 + n}", bal, _today.AddDays(60), null), "finance", ct), "approval decided");
                if (n == 8) continue; // one invoice without a claim yet – shows on the journey as "make the claim"
                using (At(issued, 15))
                {
                    var (c, ce) = await cl.CreateFromInvoiceAsync(d.Id, fid, null, d.Payer == Payer.Acc ? $"DM{4100000 + n}" : null, pa.Id, "finance", ct);
                    Ok(ce, "claim");
                    if (n != 7) Ok((await cl.MarkReadyAsync(c!.Id, null, null, null, "finance", ct)).Error, "claim ready");
                    made.Add((c!, fid));
                }
            }
        }
        using (At(_today.AddDays(-5), 9))
            foreach (var fid in made.Take(5).Select(m => m.Funder).Distinct())
                await cl.BuildBatchAsync(fid, "finance", ct); // no-op when none of that funder's claims are ready
        var sent = (await cl.ClaimsAsync(BrightPAS.Modules.Claims.ClaimStatus.Submitted, null, null, ct)).OrderBy(r => r.Claim.Number).ToList();
        if (sent.Count >= 2)
            using (At(_today.AddDays(-1), 11))
            {
                var paid = sent[0].Claim; var declined = sent[1].Claim;
                var csv = $"Claim Reference,Amount Paid,Outcome,Reason\n{paid.Number},{paid.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)},Paid,\n";
                Ok((await cl.ImportRemittanceAsync(paid.FunderId, "remittance-demo-1.csv", csv, "finance", ct)).Errors, "remittance");
                if (declined.FunderId == paid.FunderId)
                    Ok((await cl.ImportRemittanceAsync(declined.FunderId, "remittance-demo-2.csv", $"Claim Reference,Amount Paid,Outcome,Reason\n{declined.Number},0,Declined,Pre-existing condition – policy exclusion 4.2\n", "finance", ct)).Errors, "decline");
                else Ok(await cl.RecordResponseAsync(declined.Id, false, "Pre-existing condition – policy exclusion 4.2", "finance", ct), "decline");
            }

        // Prior approvals waiting for upcoming insurer bookings.
        var k = 0;
        foreach (var (b, _, _) in _upcoming.Where(u => u.Booking.Payment == PaymentType.Insurer).Take(3))
        {
            k++;
            var (pa, e) = await cl.CreateApprovalAsync(new(b.PatientId, b.Id, Funder("Southern Cross"), $"SX{55000 + k}", null, b.Procedure, 2800m + k * 150, null), "reception", ct);
            Ok(e, "upcoming approval");
            if (k > 1) Ok(await cl.MarkRequestedAsync(pa!.Id, "reception", ct), "upcoming approval requested");
        }

        // 0.34.0: Southern Cross on direct claiming (training simulator); the first upcoming approval goes straight to them.
        var direct = S<BrightPAS.Modules.Claims.DirectClaimService>();
        Ok(await direct.SaveApiAsync(Funder("Southern Cross"), new(BrightPAS.Modules.Claims.FunderApi.Simulator, null, null), "admin", ct), "direct claiming");
        var draftPa = (await cl.ApprovalsAsync(null, null, true, ct)).Where(a => a.Status == BrightPAS.Modules.Claims.ApprovalStatus.Draft && a.FunderId == Funder("Southern Cross")).OrderBy(a => a.Number).FirstOrDefault();
        if (draftPa is not null) Ok(await direct.RequestApprovalAsync(draftPa.Id, "reception", ct), "direct approval");

        // A self-funded invoice paid at the desk by EFTPOS (simulator), and one waiting at the terminal.
        var self = await S<BillingDbContext>().Documents.AsNoTracking().Include(d => d.Lines).Include(d => d.Payments)
            .Where(d => d.Kind == DocumentKind.Invoice && d.Payer == Payer.SelfFunded && (d.Status == DocumentStatus.Issued || d.Status == DocumentStatus.PartPaid)).OrderBy(d => d.IssuedOn).Take(1).ToListAsync(ct);
        var term = S<BrightPAS.Modules.Claims.TerminalService>();
        foreach (var d in self)
            using (At(_today, 9, 30))
            {
                var bal = BillingService.Calculate(d).Balance;
                var (t, e) = await term.StartAsync(d.Id, Math.Min(200m, bal), "reception", ct);
                Ok(e, "eftpos");
            }

        // 0.34.0: a goodwill credit note on another self-funded invoice.
        var other = await S<BillingDbContext>().Documents.AsNoTracking()
            .Where(d => d.Kind == DocumentKind.Invoice && d.Payer == Payer.SelfFunded && d.Status == DocumentStatus.Issued).OrderByDescending(d => d.IssuedOn).ThenBy(d => d.Number).FirstOrDefaultAsync(ct);
        if (other is not null && !self.Any(x => x.Id == other.Id))
            using (At(_today, 10))
                Ok((await S<BillingService>().CreditNoteAsync(other.Id, 25m, "Goodwill – late start on the day", "finance", ct)).Error, "credit note");
    }

    private async Task FollowUpAsync(CancellationToken ct)
    {
        var fu = S<BrightPAS.Modules.FollowUp.FollowUpService>();
        await fu.SeedExamplesAsync("quality", ct);
        var st = await fu.SettingsAsync(ct);
        Ok(await fu.SaveSettingsAsync(new BrightPAS.Modules.FollowUp.FollowUpSettings { PublicUrl = "https://localhost:5001", DutyMobile = "021 555 0100", SendCheckInLinks = true, LinkDays = st.LinkDays, GpLetter = true }, "quality", ct), "follow-up settings");
        await fu.ScanAsync(ct);
        // Record a realistic spread of calls: most fine, one concern escalated to the GP, one unanswered, one suspected wound infection.
        var due = (await fu.WorklistAsync("overdue", ct: ct)).Concat(await fu.WorklistAsync("today", ct: ct)).Where(c => c.Method == "Phone").OrderBy(c => c.DueOn).ToList();
        var fine = new Dictionary<string, string> { ["pain"] = "2", ["pain_relief_working"] = "yes", ["nausea"] = "No", ["bleeding"] = "None", ["wound_red"] = "no", ["wound_swollen"] = "no", ["wound_discharge"] = "Nothing", ["wound_open"] = "no", ["fever"] = "no", ["eating"] = "yes", ["bowels_bladder"] = "yes", ["mobility"] = "yes", ["satisfaction"] = "9" };
        for (var k = 0; k < due.Count; k++)
        {
            var c = due[k];
            if (k == 1)
            {
                var r = await fu.RecordAsync(c.Id, new(BrightPAS.Modules.FollowUp.ContactStatus.Done, "Phone", new Dictionary<string, string>(fine) { ["pain"] = "8", ["pain_relief_working"] = "no" }, BrightPAS.Modules.FollowUp.Escalation.GpReview, "Advised to see GP today for stronger pain relief; GP practice phoned.", null), "nurse", ct);
                Ok(r.Errors, "follow-up escalation");
            }
            else if (k == 2) Ok((await fu.RecordAsync(c.Id, new(BrightPAS.Modules.FollowUp.ContactStatus.NoAnswer, "Phone", null, BrightPAS.Modules.FollowUp.Escalation.None, null, "Voicemail left."), "nurse", ct)).Errors, "follow-up no answer");
            else if (k == 3)
            {
                var r = await fu.RecordAsync(c.Id, new(BrightPAS.Modules.FollowUp.ContactStatus.Done, "Phone", new Dictionary<string, string>(fine) { ["wound_red"] = "yes", ["wound_swollen"] = "yes", ["wound_discharge"] = "Cloudy, yellow/green or smelly", ["fever"] = "yes" },
                    BrightPAS.Modules.FollowUp.Escalation.ReturnToTds, "Wound review at TDS tomorrow 9:00 with the surgeon; swab to be taken.", null), "nurse", ct);
                Ok(r.Errors, "follow-up wound");
                var (ssi, errors) = await S<BrightPAS.Modules.FollowUp.SsiService>().OpenAsync(new(c.BookingId, c.Id, _today.AddDays(-1) < c.OperationDate ? c.OperationDate : _today.AddDays(-1), r.Signs, BrightPAS.Modules.FollowUp.SsiSource.Patient, false, false, false, null), "nurse", ct);
                Ok(errors, "open SSI");
            }
            else if (k < 10) Ok((await fu.RecordAsync(c.Id, new(BrightPAS.Modules.FollowUp.ContactStatus.Done, "Phone", fine, BrightPAS.Modules.FollowUp.Escalation.None, null, null), "nurse", ct)).Errors, "follow-up call");
        }
    }

    /// <summary>E-consent (0.29.0): example sheets approved by a second surgeon, and consents at every stage for upcoming bookings (whatever the weekday).</summary>
    private async Task ConsentAsync(CancellationToken ct)
    {
        var sheets = S<BrightPAS.Modules.Consent.ConsentSheetService>();
        await sheets.SeedExamplesAsync("hreid", ct);
        foreach (var sh in await sheets.ListAsync(false, ct))
            if (sh.Status == BrightPAS.Modules.Consent.SheetStatus.Draft) Ok(await sheets.ApproveAsync(sh.Id, "Approved for demonstration only", "pnatarajan", ct), "approve consent sheet");
        var svc = S<BrightPAS.Modules.Consent.ConsentService>();
        Ok(await svc.SaveSettingsAsync("https://localhost:5001", 14, false, 28, "admin", ct), "consent settings");
        var todo = (await svc.ToPrepareAsync(ct)).Where(r => r.SuggestedSheetId is not null).ToList();
        var pdb = S<PatientsDbContext>();
        for (var k = 0; k < todo.Count && k < 7; k++)
        {
            var r = todo[k];
            var (c, errors) = await svc.PrepareAsync(r.BookingId, r.SuggestedSheetId!.Value, k == 2 ? "Higher chance of bleeding because you take a blood thinner (apixaban)." : null, null, "nurse", ct);
            Ok(errors, "prepare consent");
            if (k == 0) continue; // prepared, not sent
            if (k == 5)
            {
                var (paper, pe) = await svc.RecordPaperAsync(new(r.BookingId, null, BrightPAS.Modules.Consent.SignerKind.Patient, r.Patient.Split(", ").Reverse().Aggregate((a, b) => a + " " + b), null, null, _today,
                    "consent-paper.pdf", Convert.ToBase64String(DemoPaperConsent)), "reception", ct);
                Ok(pe, "paper consent");
                continue;
            }
            var (link, _, se) = await svc.SendAsync(c!.Id, "nurse", ct);
            Ok(se, "send consent");
            if (k == 1) continue; // waiting for the patient
            var token = link!.Split("/e/")[1];
            var dob = (await pdb.Patients.AsNoTracking().SingleAsync(p => p.Id == r.PatientId, ct)).DateOfBirth;
            var (open, _, patient) = await svc.VerifyAsync(token, dob, ct: ct);
            foreach (var sec in (await svc.ViewAsync(open!, patient!, ct)).Sections) Ok((await svc.MarkReadAsync(token, dob, sec.Key, ct)).Error, "read consent");
            if (k == 3) { Ok(await svc.AskAsync(token, dob, "How long will I need off work afterwards?", ct), "consent question"); continue; } // question waiting
            if (k == 6) { Ok(await svc.PatientWithdrawAsync(token, dob, "I would like to talk it over with my family first.", ct), "consent withdrawn"); continue; }
            var name = $"{patient!.GivenNames} {patient.FamilyName}";
            Ok(await svc.SignAsync(token, dob, new(BrightPAS.Modules.Consent.SignerKind.Patient, name, null, null, null, true, true, true), ct), "sign consent");
            if (k == 4 && r.SurgeryDate == _today) Ok(await svc.ConfirmAsync(c.Id, new BrightPAS.Modules.Consent.ConfirmInput("Gone through with the patient on admission: procedure, options, risks, recovery and costs; questions answered.", c.SignerName, null, true,
                c.ClinicianName ?? "Surgeon", [.. BrightPAS.Modules.Consent.AdmissionItems.All.Select(a => a.Key)], true), "nurse", ct), "confirm consent");
        }
    }

    /// <summary>Online payments (simulator) and one statement run: an open link, a part payment, a full payment, a declined card.</summary>
    private async Task PaymentsAsync(CancellationToken ct)
    {
        var svc = S<BrightPAS.Modules.Payments.PaymentLinkService>();
        Ok(await svc.SaveSettingsAsync(new(BrightPAS.Modules.Payments.GatewayProvider.Simulator, "https://localhost:5001", 30, 10m, null, null, null, 5m,
            "Demonstration system – invented data only.", 0, false, 14, 28, true, 2), "admin", ct), "payment settings");
        var owing = await S<BillingDbContext>().Documents.AsNoTracking().Include(d => d.Lines).Include(d => d.Payments)
            .Where(d => d.Kind == DocumentKind.Invoice && d.Payer == Payer.SelfFunded && (d.Status == DocumentStatus.Issued || d.Status == DocumentStatus.PartPaid))
            .OrderBy(d => d.IssuedOn).ThenBy(d => d.Number).Skip(1).Take(4).ToListAsync(ct);
        var pdb = S<PatientsDbContext>();
        Guid? refundable = null;
        for (var k = 0; k < owing.Count; k++)
        {
            var inv = owing[k];
            var (link, _, error) = await svc.CreateForInvoiceAsync(inv.Id, true, "finance", ct);
            Ok(error, "payment link");
            if (k == 0) continue; // sent, not paid yet
            var token = link!.Split("/pay/")[1];
            var dob = (await pdb.Patients.AsNoTracking().SingleAsync(p => p.Id == inv.PatientId, ct)).DateOfBirth;
            var balance = BillingService.Calculate(inv).Balance;
            var amount = k == 1 ? Math.Min(50m, balance) : balance;
            var (url, se) = await svc.StartAsync(token, dob, amount, ct);
            Ok(se, "start online payment");
            Ok((await svc.SimulateAsync(token, url!.Split("ref=")[1], k == 3 ? "decline" : "approve", ct)).Error, "simulated payment");
            if (k == 2) refundable = inv.Id;
        }
        // 0.32.0: a part refund back to the card, and a payment plan for the oldest self-funded balance.
        if (refundable is { } rid && (await svc.PaymentsAsync("approved", rid, ct)).FirstOrDefault() is { } paid)
            Ok((await S<BrightPAS.Modules.Payments.RefundService>().RefundAsync(paid.Id, Math.Min(20m, paid.Amount), "Charged for a test that was not done (demo)", "finance", ct)).Error, "refund");
        var first = await S<BillingDbContext>().Documents.AsNoTracking().Include(d => d.Lines).Include(d => d.Payments)
            .Where(d => d.Kind == DocumentKind.Invoice && d.Payer == Payer.SelfFunded && (d.Status == DocumentStatus.Issued || d.Status == DocumentStatus.PartPaid))
            .OrderBy(d => d.IssuedOn).ThenBy(d => d.Number).FirstOrDefaultAsync(ct);
        if (first is not null && BillingService.Calculate(first).Balance >= 40m)
            Ok((await S<BrightPAS.Modules.Payments.PlanService>().CreateAsync(new(first.PatientId, [first.Id], Math.Ceiling(BillingService.Calculate(first).Balance / 4m), BrightPAS.Modules.Payments.PlanFrequency.Fortnightly,
                _today.AddDays(7), "Agreed with the patient by phone (demo)"), "finance", ct)).Errors, "payment plan");
        var st = S<BrightPAS.Modules.Payments.StatementService>();
        var (run, re) = await st.PrepareAsync(_today, "finance", ct);
        if (run is null) return; // nothing owing (should not happen with the demo invoices)
        Ok(re, "prepare statements");
        Ok((await st.SendAsync(run.Id, "finance", ct)).Error, "send statements");
    }

    /// <summary>
    /// Imaging (PACS): invented X-rays as real DICOM files – one filed by a request's accession number to a past episode (hand/wrist surgeon's patient),
    /// one filed automatically by MRN and date of birth, one from an outside provider waiting in To match, and one request still waiting for images.
    /// </summary>
    private async Task ImagingAsync(CancellationToken ct)
    {
        var svc = S<BrightPAS.Modules.Pacs.ImagingService>();
        Ok(await svc.SaveSettingsAsync(new(null, null, true), "admin", ct), "imaging settings");
        var theatre = S<TheatreDbContext>();
        var pdb = S<PatientsDbContext>();
        var past = await (from b in theatre.Bookings.AsNoTracking()
                          join se in theatre.Sessions.AsNoTracking() on b.SessionId equals se.Id
                          where se.Date < _today && b.Status == BrightPAS.Modules.Theatre.BookingStatus.Discharged
                          orderby se.Date descending, b.Order
                          select new { b.Id, b.PatientId, se.Date, b.Procedure }).Take(2).ToListAsync(ct);
        var next = await (from b in theatre.Bookings.AsNoTracking()
                          join se in theatre.Sessions.AsNoTracking() on b.SessionId equals se.Id
                          where se.Date > _today && b.Status != BrightPAS.Modules.Theatre.BookingStatus.Cancelled
                          orderby se.Date, b.Order
                          select new { b.Id, b.PatientId, se.Date, b.Procedure }).FirstOrDefaultAsync(ct);
        if (past.Count < 2) return;
        static BrightPAS.Modules.Pacs.DemoDicom.Patient Who(Patient p) =>
            new(p.Nhi ?? p.Mrn, $"{p.FamilyName.ToUpperInvariant()}^{p.GivenNames}", p.DateOfBirth, p.Sex.ToString() switch { "Male" => "M", "Female" => "F", _ => "O" });

        // 1. Requested in BrightPAS for a past episode; the pictures carry the accession number.
        var p1 = await pdb.Patients.AsNoTracking().SingleAsync(p => p.Id == past[0].PatientId, ct);
        var (req, errors) = await svc.CreateRequestAsync(new(p1.Id, past[0].Id, "DX", "Pre-operative X-ray (demonstration)", "HAND", "Demonstration request – invented.", null), "nurse", ct);
        Ok(errors, "imaging request");
        var study1 = BrightPAS.Modules.Pacs.ImagingDicom.NewUid();
        var series1 = BrightPAS.Modules.Pacs.ImagingDicom.NewUid();
        for (var i = 1; i <= 2; i++)
            Ok((await svc.StoreAsync(BrightPAS.Modules.Pacs.DemoDicom.Xray(Who(p1), study1, series1, req!.AccessionNumber, past[0].Date.AddDays(-7), "DX", "HAND", "Hand and wrist (demonstration)", i, 10 + i), BrightPAS.Modules.Pacs.ImageSource.Demo, "demo data", ct)).Error, "imaging study 1");

        // 2. From the radiology provider's share with the patient's NHI/MRN and date of birth: filed automatically.
        var p2 = await pdb.Patients.AsNoTracking().SingleAsync(p => p.Id == past[1].PatientId, ct);
        var r2 = await svc.StoreAsync(BrightPAS.Modules.Pacs.DemoDicom.Xray(Who(p2), BrightPAS.Modules.Pacs.ImagingDicom.NewUid(), BrightPAS.Modules.Pacs.ImagingDicom.NewUid(), "RAD1234", past[1].Date.AddDays(-14), "CR", "CHEST", "Chest PA (demonstration)", 1, 21),
            BrightPAS.Modules.Pacs.ImageSource.Demo, "demo data", ct);
        Ok(r2.Error, "imaging study 2");
        if (r2.StudyId is { } sid2) Ok(await svc.SaveReportAsync(sid2, "Demonstration report – invented. Heart size normal. Lungs clear. No acute bony abnormality.", "hreid", ct), "imaging report");

        // 3. An outside patient ID the system does not know: waits in To match.
        Ok((await svc.StoreAsync(BrightPAS.Modules.Pacs.DemoDicom.Xray(new("EXT-44718", "PARATA^Hemi", new DateOnly(1971, 2, 28), "M"), BrightPAS.Modules.Pacs.ImagingDicom.NewUid(), BrightPAS.Modules.Pacs.ImagingDicom.NewUid(), null, _today.AddDays(-3), "DX", "KNEE", "Left knee (demonstration)", 1, 31),
            BrightPAS.Modules.Pacs.ImageSource.Demo, "demo data", ct)).Error, "imaging study 3");

        // 4. A request still waiting for images (for the next booking).
        if (next is not null)
            Ok((await svc.CreateRequestAsync(new(next.PatientId, next.Id, "DX", "Chest PA (demonstration)", "CHEST", "Demonstration request – invented.", null), "nurse", ct)).Errors, "imaging request 2");
    }

    // ------------------------------------------------------------------ Nursing workforce and ward care (0.39.0)
    /// <summary>
    /// Staffing rules, staff record types and records (some overdue, one due soon, one missing), confidential staff health, two approved pathways and a draft,
    /// handover, food orders and pathways for the next list day, discharge delay reasons and finished pathways on recent past lists, and loan equipment.
    /// Dates come from the lists found, so nothing depends on the weekday.
    /// </summary>
    /// <summary>Outpatients (0.56.0): two clinics; today's session (arrived, with the clinician, done, did not attend – written directly so it works at any time of day);
    /// tomorrow's session booked in person, by video and by phone; earlier visits whose follow-ups are now due (one overdue).</summary>
    /// <summary>0.58.0: X-ray, CT and ultrasound rooms, an examination list and orders in every state (one critical result, one report overdue).
    /// Past steps use fixed offsets from today; bookings ahead are for tomorrow so they never fall in the past.</summary>
    private async Task RadiologyAsync(CancellationToken ct)
    {
        var ris = S<Ris.RadiologyService>();
        Ris.RisRoom Room(string code, string name, string mod) { var (r, e) = ris.SaveRoomAsync(new(null, code, name, mod, null, true), "admin", ct).GetAwaiter().GetResult(); return Must(r, e, "imaging room"); }
        var xr = Room("XR1", "X-ray room 1", "DX");
        var ctRoom = Room("CT1", "CT scanner", "CT");
        var us = Room("US1", "Ultrasound room", "US");
        Ris.RisExam Exam(string code, string name, string mod, string part, int min, bool contrast) { var (x, e) = ris.SaveExamAsync(new(null, code, name, mod, part, min, contrast, true), "admin", ct).GetAwaiter().GetResult(); return Must(x, e, "examination"); }
        var cxr = Exam("CXR", "Chest X-ray PA", "DX", "CHEST", 10, false);
        var knee = Exam("KNEEXR", "Knee X-ray AP and lateral", "DX", "KNEE", 10, false);
        var ctAbd = Exam("CTAP", "CT abdomen and pelvis with contrast", "CT", "ABDOMEN", 20, true);
        var ctHead = Exam("CTHEAD", "CT head", "CT", "HEAD", 15, false);
        var usAbd = Exam("USABD", "Ultrasound abdomen", "US", "ABDOMEN", 30, false);
        var usDvt = Exam("USDVT", "Ultrasound leg veins (DVT)", "US", "LEG", 30, false);
        Guid Order(int p, Ris.RisExam x, Ris.Priority pr, Ris.OrderSource src, string q, string by)
        {
            var (o, e) = ris.OrderAsync(new(_patients[p].Id, x.Id, pr, src, q, "Dr Hamish Reid"), by, ct).GetAwaiter().GetResult();
            return Must(o, e, "radiology order").Id;
        }
        Ris.PregnancyCheck Preg(Ris.RisExam x) => x.Modality == "US" ? Ris.PregnancyCheck.NotNeeded : Ris.PregnancyCheck.NotPregnant;
        async Task DoneAsync(Guid id, Ris.RisExam x, Ris.RisRoom room, DateOnly day, int hour, decimal? dose, string? unit)
        {
            using (At(day, hour))
            {
                Ok(await ris.VetAsync(id, true, null, "radiologist", ct), "vet");
                Ok(await ris.BookAsync(id, new(room.Id, day, new(hour, 30)), "radiographer", ct), "book");
            }
            using (At(day, hour, 35))
            {
                Ok(await ris.ArriveAsync(id, "radiographer", ct), "arrive");
                Ok(await ris.PerformAsync(id, new(dose, unit, x.UsesContrast, Preg(x), null), "radiographer", ct), "perform");
            }
        }
        using (At(_today.AddDays(-2), 8)) { var a = Order(70, cxr, Ris.Priority.Routine, Ris.OrderSource.Outpatient, "Pre-operative chest X-ray – smoker, 40 pack-years", "hreid"); _risA = a; }
        await DoneAsync(_risA, cxr, xr, _today.AddDays(-2), 9, 0.12m, "Gy·cm²");
        using (At(_today.AddDays(-2), 13)) Ok(await ris.ReportAsync(_risA, new("Heart size normal. Lungs clear. No pleural effusion. No focal bony lesion.", "Normal chest X-ray.", false, null), "radiologist", ct), "report");
        using (At(_today.AddDays(-1), 7)) { _risA = Order(71, ctHead, Ris.Priority.Stat, Ris.OrderSource.Emergency, "Fall on warfarin, GCS 14 – bleed?", "hreid"); }
        await DoneAsync(_risA, ctHead, ctRoom, _today.AddDays(-1), 8, 950m, "mGy·cm");
        using (At(_today.AddDays(-1), 8, 50)) Ok(await ris.ReportAsync(_risA, new("Small acute right subdural haematoma, 6 mm, no midline shift.", "Acute right subdural haematoma.", true, "Dr Hamish Reid (on-call surgeon), by phone"), "radiologist", ct), "critical report");
        using (At(_today.AddDays(-1), 11)) { _risA = Order(72, ctAbd, Ris.Priority.Urgent, Ris.OrderSource.Inpatient, "Day 3 after bowel resection, fever and pain – collection or leak?", "hreid"); }
        await DoneAsync(_risA, ctAbd, ctRoom, _today.AddDays(-1), 14, 620m, "mGy·cm");
        using (At(_today.AddDays(-1), 16)) { _risA = Order(73, usAbd, Ris.Priority.Routine, Ris.OrderSource.Outpatient, "Right upper quadrant pain after meals – gallstones?", "hreid"); }
        await DoneAsync(_risA, usAbd, us, _today.AddDays(-1), 17, null, null);
        using (At(_today.AddDays(-1), 9))
        {
            var k = Order(74, knee, Ris.Priority.Routine, Ris.OrderSource.Outpatient, "Knee pain and locking after a twisting injury", "hreid");
            Ok(await ris.VetAsync(k, true, null, "radiologist", ct), "vet");
            var d = Order(75, usDvt, Ris.Priority.Urgent, Ris.OrderSource.Inpatient, "Swollen left calf after hip replacement – DVT?", "hreid");
            Ok(await ris.VetAsync(d, true, "Left leg, full length", "radiologist", ct), "vet");
            var c = Order(76, ctAbd, Ris.Priority.Routine, Ris.OrderSource.Outpatient, "Staging of colon cancer", "hreid");
            Ok(await ris.VetAsync(c, true, "Portal venous phase, oral contrast", "radiologist", ct), "vet");
            var r = Order(79, ctHead, Ris.Priority.Routine, Ris.OrderSource.Outpatient, "Headaches for 2 weeks", "hreid");
            Ok(await ris.VetAsync(r, false, "Not indicated without red flags – clinical review first", "radiologist", ct), "reject");
            _risB = (k, d);
        }
        Ok(await ris.BookAsync(_risB.Knee, new(xr.Id, _today.AddDays(1), new(10, 0)), "radiographer", ct), "book");
        Ok(await ris.BookAsync(_risB.Dvt, new(us.Id, _today.AddDays(1), new(11, 0)), "radiographer", ct), "book");
        Order(77, cxr, Ris.Priority.Urgent, Ris.OrderSource.Emergency, "Fever and cough – pneumonia?", "hreid");
        Order(78, usDvt, Ris.Priority.Routine, Ris.OrderSource.Outpatient, "Varicose veins – reflux study", "hreid");
    }

    private Guid _risA;

    /// <summary>0.59.0: a test list (biochemistry, haematology, coagulation, urine culture), yesterday's quality control (one failed run fixed and
    /// passed), and orders in every state: authorised (one critical potassium, one culture), an urgent blood count overdue on the bench, one waiting to
    /// authorise, one collected, one rejected, one cancelled, and two to collect. All steps use fixed offsets from today.</summary>
    private async Task LaboratoryAsync(CancellationToken ct)
    {
        var lab = S<Lis.LisService>();
        Lis.LisTest T(string code, string name, string dept, string spec, string? cont, string? unit, int dp, decimal? lo, decimal? hi, decimal? cl, decimal? ch, int tat, bool text = false)
        {
            var (t, e) = lab.SaveTestAsync(new(null, code, name, dept, spec, cont, text, unit, dp, lo, hi, cl, ch, tat, true), "admin", ct).GetAwaiter().GetResult();
            return Must(t, e, "laboratory test");
        }
        var na = T("NA", "Sodium", "Biochemistry", "Blood", "SST (gold)", "mmol/L", 0, 135, 145, 120, 160, 4);
        var k = T("K", "Potassium", "Biochemistry", "Blood", "SST (gold)", "mmol/L", 1, 3.5m, 5.2m, 2.5m, 6.5m, 4);
        var cr = T("CREAT", "Creatinine", "Biochemistry", "Blood", "SST (gold)", "umol/L", 0, 45, 90, null, null, 4);
        var crp = T("CRP", "C-reactive protein", "Biochemistry", "Blood", "SST (gold)", "mg/L", 0, null, 5, null, null, 4);
        var glu = T("GLU", "Glucose", "Biochemistry", "Blood", "Fluoride (grey)", "mmol/L", 1, 3.5m, 7.8m, 2.5m, 25, 4);
        var hb = T("HB", "Haemoglobin", "Haematology", "Blood", "EDTA (purple)", "g/L", 0, 115, 165, 70, 200, 2);
        var wcc = T("WCC", "White cell count", "Haematology", "Blood", "EDTA (purple)", "x10^9/L", 1, 4.0m, 11.0m, 1.0m, 30, 2);
        var plt = T("PLT", "Platelets", "Haematology", "Blood", "EDTA (purple)", "x10^9/L", 0, 150, 400, 50, 1000, 2);
        var inr = T("INR", "INR", "Coagulation", "Blood", "Citrate (blue)", null, 1, 0.8m, 1.2m, null, 5.0m, 2);
        var ucul = T("UCUL", "Urine culture", "Microbiology", "Urine", "Sterile container", null, 0, null, null, null, null, 72, text: true);
        Guid Order(int p, Lis.LisPriority pr, Lis.LisSource src, string? notes, params Lis.LisTest[] tests)
        {
            var (o, e) = lab.OrderAsync(new(P(p).Id, [.. tests.Select(t => t.Id)], pr, src, notes, "Dr Hamish Reid"), "hreid", ct).GetAwaiter().GetResult();
            return Must(o, e, "laboratory order").Id;
        }
        async Task InLabAsync(Guid id, DateOnly day, int hour)
        {
            using (At(day, hour)) Ok(await lab.CollectAsync(id, "nurse", ct), "collect");
            using (At(day, hour, 30)) Ok(await lab.ReceiveAsync(id, "scientist", ct), "receive");
        }
        async Task QcAsync(Lis.QcInput q)
        {
            var (row, e) = await lab.RecordQcAsync(q, "scientist", ct);
            Must(row, e is null ? [] : [e], "quality control run");
        }
        var d2 = _today.AddDays(-2);
        var d1 = _today.AddDays(-1);
        using (At(d1, 7, 30))
        {
            foreach (var (t, target, sd, v) in new[] { (na, 140m, 2m, 141m), (k, 4.5m, 0.15m, 4.55m), (hb, 130m, 3m, 128m), (wcc, 7.0m, 0.4m, 7.1m) })
                await QcAsync(new(t.Id, "Normal", target, sd, v, null));
            await QcAsync(new(cr.Id, "Normal", 80m, 3m, 91m, "Recalibrated after a reagent lot change"));
        }
        using (At(d1, 8)) await QcAsync(new(cr.Id, "Normal", 80m, 3m, 81m, null));

        using (At(d2, 8)) _lisA = Order(80, Lis.LisPriority.Routine, Lis.LisSource.Outpatient, "Pre-operative bloods", na, k, cr);
        await InLabAsync(_lisA, d2, 9);
        using (At(d2, 10))
        {
            Ok(await lab.EnterAsync(_lisA, [new(na.Id, 139, null), new(k.Id, 4.2m, null), new(cr.Id, 76, null)], "scientist", ct: ct), "results");
            Ok(await lab.AuthoriseAsync(_lisA, new(null, null), "scientist", ct), "authorise");
        }
        using (At(d1, 6)) _lisA = Order(81, Lis.LisPriority.Urgent, Lis.LisSource.Inpatient, "On ACE inhibitor and spironolactone – potassium?", na, k, cr);
        await InLabAsync(_lisA, d1, 6);
        using (At(d1, 7, 15))
        {
            Ok(await lab.EnterAsync(_lisA, [new(na.Id, 136, null), new(k.Id, 6.8m, null), new(cr.Id, 142, null)], "scientist", "analyser", ct), "results");
            Ok(await lab.AuthoriseAsync(_lisA, new("Not haemolysed. Repeat suggested.", "Dr Hamish Reid (on-call surgeon), by phone"), "scientist", ct), "authorise critical");
        }
        using (At(d2, 11)) _lisA = Order(88, Lis.LisPriority.Routine, Lis.LisSource.Outpatient, "Dysuria and frequency", ucul);
        await InLabAsync(_lisA, d2, 11);
        using (At(d1, 12))
        {
            Ok(await lab.EnterAsync(_lisA, [new(ucul.Id, null, "No significant growth.")], "scientist", ct: ct), "culture");
            Ok(await lab.AuthoriseAsync(_lisA, new(null, null), "scientist", ct), "authorise culture");
        }
        using (At(d1, 14)) _lisA = Order(82, Lis.LisPriority.Urgent, Lis.LisSource.Emergency, "Rectal bleeding – haemoglobin?", hb, wcc, plt);
        await InLabAsync(_lisA, d1, 14);
        using (At(d1, 15)) Ok(await lab.EnterAsync(_lisA, [new(hb.Id, 92, null)], "scientist", ct: ct), "partial");
        using (At(d1, 16)) _lisA = Order(83, Lis.LisPriority.Routine, Lis.LisSource.Inpatient, "Day 2 after laparotomy, fever", crp, wcc, hb);
        await InLabAsync(_lisA, d1, 16);
        using (At(d1, 17)) Ok(await lab.EnterAsync(_lisA, [new(crp.Id, 85, null), new(wcc.Id, 14.2m, null), new(hb.Id, 118, null)], "scientist", "analyser", ct), "results");
        using (At(d1, 18)) { var c = Order(84, Lis.LisPriority.Routine, Lis.LisSource.Outpatient, "Warfarin monitoring", inr); Ok(await lab.CollectAsync(c, "nurse", ct), "collect"); }
        Guid rej;
        using (At(d1, 9)) rej = Order(85, Lis.LisPriority.Routine, Lis.LisSource.Outpatient, "Annual diabetes review", glu, k);
        await InLabAsync(rej, d1, 9);
        using (At(d1, 9, 40)) Ok(await lab.RejectAsync(rej, "Haemolysed – recollect", "scientist", ct), "reject");
        using (At(d1, 10)) { var x = Order(89, Lis.LisPriority.Routine, Lis.LisSource.Outpatient, null, glu); Ok(await lab.CancelAsync(x, "Duplicate request", "hreid", ct), "cancel"); }
        using (At(d1, 19))
        {
            Order(86, Lis.LisPriority.Routine, Lis.LisSource.Inpatient, "Pre-op bloods – check before theatre", hb, k);
            Order(87, Lis.LisPriority.Urgent, Lis.LisSource.Inpatient, "Weak and dizzy, on diuretics – electrolytes?", na, k, cr);
        }
    }

    private Guid _lisA;

    /// <summary>0.60.0: example payers and fee schedules for the United States, Australia, the United Kingdom and New Zealand, billing identifiers,
    /// and claims in every state: a US claim paid from an 835-style remittance, one denied (not medically necessary), a US draft missing its
    /// diagnosis, an Australian Medicare claim waiting for payment, and an open US charge ready to claim. All dates are fixed offsets from today.</summary>
    private async Task RevenueAsync(CancellationToken ct)
    {
        var rc = S<Rcm.RevenueService>();
        Ok(await rc.SaveSettingsAsync(new("Tasman Day Surgery (demo)", "1234567893", "12-3456789", 14), "admin", ct), "revenue settings");
        Rcm.RcmPayer Payer(string code, string name, string country, Rcm.PayerKind kind, Rcm.ClaimFormat f, string? number, int days, bool national)
        {
            var (p, e) = rc.SavePayerAsync(new(null, code, name, country, kind, f, number, days, national, true), "admin", ct).GetAwaiter().GetResult();
            return Must(p, e, "payer");
        }
        Rcm.RcmFee Fee(string country, string sys, string code, string desc, decimal amount, string cur)
        {
            var (f, e) = rc.SaveFeeAsync(new(null, country, sys, code, desc, amount, cur, true), "admin", ct).GetAwaiter().GetResult();
            return Must(f, e, "fee");
        }
        var usGov = Payer("USMCR", "Medicare Part B – demo contractor (US)", "US", Rcm.PayerKind.Government, Rcm.ClaimFormat.UsX12837P, "DEMO01", 365, true);
        Payer("USPLAN", "Demo Health Plan (US)", "US", Rcm.PayerKind.Insurer, Rcm.ClaimFormat.UsX12837P, "DEMO02", 90, false);
        var auMcr = Payer("AUMCR", "Medicare – demo (Australia)", "AU", Rcm.PayerKind.Government, Rcm.ClaimFormat.AuMedicare, null, 730, true);
        Payer("AUFUND", "Demo Health Fund (Australia)", "AU", Rcm.PayerKind.Insurer, Rcm.ClaimFormat.Csv, null, 180, false);
        Payer("GBINS", "Demo Insurer (United Kingdom)", "GB", Rcm.PayerKind.Insurer, Rcm.ClaimFormat.Csv, null, 180, false);
        var visit = Fee("US", "CPT", "99213", "Office visit, established patient", 120m, "USD");
        var colon = Fee("US", "CPT", "45378", "Colonoscopy, diagnostic", 850m, "USD");
        var egd = Fee("US", "CPT", "43239", "Upper GI endoscopy with biopsy", 700m, "USD");
        var auColon = Fee("AU", "MBS", "32222", "Colonoscopy (item example)", 371.55m, "AUD");
        Fee("AU", "MBS", "23", "Consultation level B (item example)", 41.40m, "AUD");
        Fee("GB", "GB", "COLON01", "Colonoscopy package", 1450m, "GBP");
        Guid Charge(int p, Rcm.RcmPayer payer, Rcm.RcmFee fee, int daysAgo, string? dx, string prov, string member)
        {
            var (c, e) = rc.AddChargeAsync(new(P(p).Id, payer.Id, fee.Id, _today.AddDays(-daysAgo), 1, dx, "Dr Priya Natarajan", prov, member), "finance", ct).GetAwaiter().GetResult();
            return Must(c, e, "charge").Id;
        }
        var d30 = _today.AddDays(-30);
        using (At(d30, 9))
        {
            Charge(90, usGov, visit, 31, "K63.5", "1234567893", "1EG4-TE5-MK73");
            Charge(90, usGov, colon, 31, "K63.5", "1234567893", "1EG4-TE5-MK73");
            Charge(91, usGov, egd, 31, "R10.13", "1234567893", "1EG4-TE5-MK73");
            Charge(93, auMcr, auColon, 30, null, "2426741A", "2123 45670 1");
            await rc.MakeClaimsAsync(null, "finance", ct);
        }
        using (At(d30, 10))
        {
            var r1 = await rc.SubmitAsync(usGov.Id, "finance", ct);
            if (r1.Batch is null) throw new InvalidOperationException("Demo US claim file failed: " + string.Join("; ", r1.Problems));
            var r2 = await rc.SubmitAsync(auMcr.Id, "finance", ct);
            if (r2.Batch is null) throw new InvalidOperationException("Demo AU claim file failed: " + string.Join("; ", r2.Problems));
        }
        var claims = await rc.ClaimsAsync("submitted", null, ct);
        var paid = claims.Single(c => c.Country == "US" && c.Total == 970m).Number;
        var denied = claims.Single(c => c.Country == "US" && c.Total == 700m).Number;
        using (At(_today.AddDays(-12), 11)) await rc.RemittanceAsync($"claim,paid,code\n{paid},970.00,\n{denied},0,CO-50", "finance", ct);
        using (At(_today.AddDays(-5), 9))
        {
            Charge(92, usGov, visit, 6, null, "1234567893", "1EG4-TE5-MK73");
            await rc.MakeClaimsAsync(usGov.Id, "finance", ct);
        }
        using (At(_today.AddDays(-2), 9)) Charge(94, usGov, colon, 3, "Z12.11", "1234567893", "1EG4-TE5-MK73");
    }
    /// <summary>0.61.0: an illustrative AR-DRG-style demo table (not official), grouping rules, the version in use and grouped episodes: same day, inlier,
    /// complications, long stay, short stay, one that cannot be grouped and one waiting to be grouped (added before the version was chosen).</summary>
    private async Task DrgAsync(CancellationToken ct)
    {
        var dg = S<DrgM.DrgService>();
        var (v, ve) = await dg.SaveVersionAsync(new(null, "DEMO-AR", "Demo AR-DRG style table (illustrative only)", "AU", "AUD", 7000m, true,
            "Demo weights for practice. Load the official licensed AR-DRG tables (IHACPA) before real funding figures.", IsDemo: true), "admin", ct);
        var ver = Must(v, ve, "DRG version");
        var g = await dg.ImportGroupsAsync(ver.Id, """
            code,title,mdc,weight,sameday,alos,lowtrim,hightrim,perdiem
            G46B,Gastroscopy (demo),06,0.45,0.33,1.1,1,4,0.1
            G48A,Colonoscopy with complications (demo),06,1.2,0.62,3.5,1,10,0.15
            G48B,Colonoscopy (demo),06,0.55,0.38,1.2,1,5,0.12
            H08A,Laparoscopic cholecystectomy with complications (demo),07,2.6,,4.2,2,14,0.25
            H08B,Laparoscopic cholecystectomy (demo),07,1.45,0.95,1.8,1,6,0.2
            I04B,Knee replacement (demo),08,3.4,,4.0,2,12,0.3
            F62B,Heart failure (demo),05,1.05,0.2,4.0,2,13,0.18
            """, "admin", ct);
        if (g.Problems.Count > 0) throw new InvalidOperationException("Demo DRG table: " + string.Join("; ", g.Problems));
        var r = await dg.ImportRulesAsync(ver.Id, """
            sequence,drg,diagnoses,procedures,complications,min,agefrom,ageto
            10,I04B,M17,49518,,0,,
            20,H08A,K80;K81,30445,E11;I50;N18;J44,1,,
            30,H08B,K80;K81,30445,,0,,
            40,G48A,,32090;32093,E11;I50;N18;J44,1,,
            50,G48B,,32090;32093,,0,,
            60,G46B,,30473,,0,,
            70,F62B,I50,,,0,,
            """, "admin", ct);
        if (r.Problems.Count > 0) throw new InvalidOperationException("Demo DRG rules: " + string.Join("; ", r.Problems));
        void Ep(int p, int daysAgo, int los, string pdx, string? other, string? procs)
        {
            var (e, errs) = dg.AddEpisodeAsync(new(P(p).Id, null, _today.AddDays(-daysAgo - los), _today.AddDays(-daysAgo), "Home", pdx, other, procs), "coder", ct).GetAwaiter().GetResult();
            Must(e, errs, "DRG episode");
        }
        Ep(101, 4, 0, "K29.7", null, "30473-01");
        Ok(await dg.UseVersionAsync(ver.Id, "admin", ct), "DRG version in use");
        Ep(95, 20, 0, "K63.5", null, "32090-00");
        Ep(96, 15, 1, "K80.20", null, "30445-00");
        Ep(97, 12, 3, "K80.20", "E11.9", "30445-00");
        Ep(98, 9, 16, "M17.1", "I10", "49518-00");
        Ep(99, 6, 1, "I50.0", null, null);
        Ep(100, 3, 2, "R69", null, null);
    }
    /// <summary>0.62.0: two other systems (a community lab and another campus), automatic linking on for the demo, identities that link
    /// automatically (same NHI), two that need review (no NHI; one first name misspelt), one with no match, and a second registration of a
    /// patient without an NHI (first name spelt differently) for the duplicate scan to find. Test-NHI patients are never paired with real ones.</summary>
    /// <summary>0.64.0: NZ notifiable conditions and common vaccines; a whooping cough notification waiting to be phoned through (Barbara Clarke,
    /// the one demo patient without a test NHI, so she would appear in authority and register files); a campylobacter notification already sent;
    /// influenza in the medical ward patient in M2 (isolated – contacts can be traced from the bed history); a norovirus outbreak on the surgical
    /// ward with two hospital-acquired cases; MRSA colonisation cleared; flu and Tdap doses.</summary>
    private async Task PublicHealthAsync(CancellationToken ct)
    {
        var ph = S<BrightPAS.Modules.PublicHealth.PublicHealthService>();
        var ic = S<BrightPAS.Modules.PublicHealth.InfectionService>();
        var imm = S<BrightPAS.Modules.PublicHealth.ImmunisationService>();
        Ok(await ph.SaveSettingsAsync(new("Medical Officer of Health, Nelson Marlborough (demo)", "03 000 0000", "moh.demo@example.org", "NIR", true), "admin", ct), "public health settings");
        await ph.LoadStarterAsync("NZ", "admin", ct);
        await imm.LoadStarterAsync("admin", ct);
        var cond = (await ph.ConditionsAsync(ct)).ToDictionary(c => c.Code, c => c.Id);
        Must((await ph.NotifyAsync(new(_patients[22].Id, cond["PERT"], "Probable", _today.AddDays(-5), "Paroxysmal cough two weeks; PCR sent."), "nurse", ct)).Notification, [], "notification");
        var (sent, e1) = await ph.NotifyAsync(new(P(26).Id, cond["CAMPY"], "Confirmed", _today.AddDays(-4), "Lab confirmed."), "nurse", ct);
        Ok(await ph.MarkSentAsync(Must(sent, e1, "notification").Id, new("Phone", "Public health nurse (demo)"), "nurse", ct), "notification sent");

        Must((await ic.RecordAsync(new(P(44).Id, "Influenza", PhM.InfectionKind.Infection, false, "Respiratory", "Medical ward", PhM.Precaution.Droplet, true), "quality", ct)).Infection, [], "influenza");
        var (ob, eo) = await ic.SaveOutbreakAsync(new(null, "Surgical ward norovirus (demo)", "Norovirus", "Surgical ward", "Ward closed to admissions; enhanced cleaning; staff exclusion 48 h after symptoms."), "quality", ct);
        var outbreak = Must(ob, eo, "outbreak");
        foreach (var p in new[] { 41, 42 })
        {
            var (i, ei) = await ic.RecordAsync(new(P(p).Id, "Norovirus", PhM.InfectionKind.Infection, true, "Gastrointestinal", "Surgical ward", PhM.Precaution.Contact, true), "quality", ct);
            Ok(await ic.LinkToOutbreakAsync(Must(i, ei, "norovirus").Id, outbreak.Id, "quality", ct), "outbreak link");
        }
        var (mrsa, em) = await ic.RecordAsync(new(P(50).Id, "MRSA", PhM.InfectionKind.Colonised, false, "Nose swab", null, PhM.Precaution.Contact, true), "quality", ct);
        Ok(await ic.ClearAsync(Must(mrsa, em, "MRSA").Id, "Three negative screens a week apart.", "quality", ct), "MRSA cleared");

        var vac = (await imm.VaccinesAsync(ct)).ToDictionary(v => v.Code, v => v.Id);
        Must((await imm.RecordAsync(new(_patients[22].Id, vac["FLU"], 1, _today.AddDays(-2), "FLU-DEMO-01", _today.AddMonths(6), "Left arm", true, "Hana Ruawai RN", null), "nurse", ct)).Record, [], "flu");
        Must((await imm.RecordAsync(new(P(44).Id, vac["FLU"], 1, _today.AddDays(-1), "FLU-DEMO-01", _today.AddMonths(6), "Right arm", true, "Hana Ruawai RN", null), "nurse", ct)).Record, [], "flu");
        Must((await imm.RecordAsync(new(P(41).Id, vac["TDAP"], 1, _today.AddYears(-3), null, null, null, false, null, "From GP record"), "nurse", ct)).Record, [], "tdap history");
    }

    /// <summary>0.67.0: BrightPAS's DICOM node switched on (port 11113, DICOMweb on), an X-ray room and a viewing workstation registered, and two performed steps.</summary>
    /// <summary>0.69.0: order sets, a pathway with a patient on it, orders (one sent to the lab), and assessments that raised alerts.</summary>
    private async Task OrdersAsync(CancellationToken ct)
    {
        var svc = S<BrightPAS.Modules.Orders.OrderService>();
        var ds = S<BrightPAS.Modules.Orders.DecisionService>();
        var link = S<BrightPAS.Web.Integration.OrdersLink>();
        Ord.OrderKind Lab = Ord.OrderKind.Lab, Img = Ord.OrderKind.Imaging, Med = Ord.OrderKind.Medicine, Nurse = Ord.OrderKind.Nursing;
        var pre = Must((await svc.SaveSetAsync(new(null, "Pre-assessment bloods (over 60 or on medicines)", "Usual bloods before a general anaesthetic.", "Anaesthesia", true,
            [new(Lab, "NA", "Sodium", null, true), new(Lab, "K", "Potassium", null, true), new(Lab, "CREAT", "Creatinine", null, true), new(Lab, "GLU", "Glucose", "Fasting if diabetic", false)]), "admin", ct)).Set, [], "order set pre-assessment");
        Must((await svc.SaveSetAsync(new(null, "Knee arthroscopy – day of surgery", "Standard orders for a day-case knee arthroscopy.", "Orthopaedics", true,
            [new(Img, "KNEEXR", "Knee X-ray AP and lateral", "If not done in the last 3 months", false), new(Med, "CEFAZ1G", "Cefazolin 2 g IV at induction", "Prophylaxis", true),
             new(Med, "ENOX40", "Enoxaparin 40 mg subcut", "Only if the VTE assessment advises it", false), new(Nurse, null, "Mobilise with physio before discharge", null, true),
             new(Nurse, null, "Ice and elevate", "20 minutes every 2 hours", true)]), "admin", ct)).Set, [], "order set knee");
        var path = Must((await svc.SavePathwayAsync(new(null, "Day-case knee arthroscopy", "From the day of surgery to the wound check.", true,
            [new(0, "Walking with crutches before going home"), new(0, "Pain under control on oral medicines"), new(1, "Phone call: pain, wound, mobility"), new(14, "Wound check and suture removal")]), "admin", ct)).Pathway, [], "pathway");
        var pt = P(4);
        using (At(_today.AddDays(-1), 9))
        {
            var (pp, e1) = await svc.StartPathwayAsync(new(pt.Id, path.Id, _today.AddDays(-1)), "nurse", ct);
            Ok(e1, "start pathway");
            var steps = path.Steps.OrderBy(x => x.Day).ThenBy(x => x.Sort).ToList();
            Ok(await svc.RecordStepAsync(pp!.Id, new(steps[0].Id, false, null), "nurse", ct), "pathway step");
            Ok(await svc.RecordStepAsync(pp.Id, new(steps[1].Id, true, "Needed IV paracetamol; went home 2 hours later than planned."), "nurse", ct), "pathway variance");
            var (placed, e2) = await svc.PlaceAsync(new(pt.Id, pre.Id, [new(Lab, "NA", "Sodium", null, Ord.OrderPriority.Routine), new(Lab, "K", "Potassium", null, Ord.OrderPriority.Routine)]), "nurse", ct);
            Ok(e2, "place set orders");
            await link.SendAsync(placed, "nurse", ct);
            var (_, e3) = await svc.PlaceAsync(new(P(6).Id, null, [new(Nurse, null, "Check blood glucose before and after the procedure", "Type 2 diabetes on metformin", Ord.OrderPriority.Urgent)]), "nurse", ct);
            Ok(e3, "place care order");
        }
        using (At(_today, 7, 30))
        {
            Ok((await ds.AssessAsync(new(P(4).Id, Ord.AssessmentKind.Vte, new() { ["age60"] = "true", ["obese"] = "true", ["longSurgery"] = "true", ["immobile"] = "true" }), "nurse", ct)).Errors, "VTE assessment");
            Ok((await ds.AssessAsync(new(P(8).Id, Ord.AssessmentKind.Falls, new() { ["age65"] = "true", ["unsteady"] = "true" }), "nurse", ct)).Errors, "falls assessment");
            Ok((await ds.AssessAsync(new(P(9).Id, Ord.AssessmentKind.Sepsis, new() { ["infection"] = "true", ["respRate"] = "24", ["systolic"] = "98", ["heartRate"] = "112", ["temperature"] = "38.6", ["spo2"] = "95" }), "nurse", ct)).Errors, "sepsis screen");
        }
    }

    /// <summary>0.70.0: maternity, ICU, oncology and mental health examples, all dated from today so any weekday works.</summary>
    private async Task SpecialtiesAsync(CancellationToken ct)
    {
        var women = _patients.Where(p => p.Sex == BirthSex.Female).OrderByDescending(p => p.DateOfBirth).Take(3).ToList();
        var mat = S<Spec.MaternityService>();
        using (At(_today.AddDays(-90), 10))
        {
            var preg = Got(await mat.StartAsync(new(women[0].Id, _today.AddDays(-200), null, 2, 1, "Hana Ruawai RN (midwife)", "Previous caesarean section"), "nurse", ct), "pregnancy");
            Got(await mat.VisitAsync(preg.Id, new(_today.AddDays(-90), 118, 72, null, 150, 0, false, "Booking visit, all well."), "nurse", ct), "booking visit");
            using (At(_today.AddDays(-1), 11))
                Got(await mat.VisitAsync(preg.Id, new(_today.AddDays(-1), 146, 94, 30, 142, 2, false, "Headache for two days."), "nurse", ct), "visit with raised BP");
            var term = Got(await mat.StartAsync(new(women[1].Id, _today.AddDays(-275), null, 1, 0, "Dr Priya Natarajan", null), "nurse", ct), "pregnancy 2");
            using (At(_today.AddDays(-1), 4, 20))
                Got(await mat.BirthAsync(term.Id, new(_clock.GetUtcNow(), Spec.BirthMode.Vaginal, "Female", 3420, 8, 9, 650, "Third stage managed actively."), "nurse", ct), "birth");
        }

        var icu = S<Spec.IcuService>();
        using (At(_today.AddDays(-2), 22))
        {
            var stay = Got(await icu.AdmitAsync(new(P(30).Id, "ICU 1", "Sepsis from a perforated bowel after surgery"), "bkowalski", ct), "ICU stay");
            Got(await icu.ScoreAsync(stay.Id, new(_today.AddDays(-2), 220, true, 140, 22, 65, 2, 13, 150, 900), "bkowalski", ct), "SOFA 1");
            Ok(await icu.FluidAsync(stay.Id, new(1500, "IV Plasma-Lyte"), "nurse", ct), "fluid in");
            using (At(_today, 8))
            {
                Got(await icu.ScoreAsync(stay.Id, new(_today, 180, true, 95, 35, 62, 3, 11, 210, 450), "bkowalski", ct), "SOFA 2");
                Ok(await icu.FluidAsync(stay.Id, new(1000, "IV Plasma-Lyte"), "nurse", ct), "fluid in today");
                Ok(await icu.FluidAsync(stay.Id, new(-350, "Urine"), "nurse", ct), "fluid out today");
            }
        }

        var onc = S<Spec.OncologyService>();
        using (At(_today.AddDays(-7), 9))
        {
            var dose = (string drug, decimal mg, bool perM2, string route, string days) => new Spec.RegimenDrugInput(drug, mg, perM2, route, days);
            var folfox = Got(await onc.SaveRegimenAsync(new(null, "FOLFOX (modified 6)", "Colorectal", 12, 14, true,
                [dose("Oxaliplatin", 85, true, "IV", "1"), dose("Folinic acid", 350, false, "IV", "1"), dose("Fluorouracil bolus", 400, true, "IV", "1"), dose("Fluorouracil infusion", 2400, true, "IV over 46 h", "1")]), "admin", ct), "regimen FOLFOX");
            Got(await onc.SaveRegimenAsync(new(null, "AC (breast)", "Breast", 4, 21, true, [dose("Doxorubicin", 60, true, "IV", "1"), dose("Cyclophosphamide", 600, true, "IV", "1")]), "admin", ct), "regimen AC");
            var pt = P(12);
            var plan = Got(await onc.PlanAsync(new(pt.Id, folfox.Id, "Adjuvant", 172, 81.5m, _today.AddDays(-7)), "pnatarajan", ct), "chemo plan");
            Ok(await onc.ApproveAsync(plan.Id, "hreid", ct), "plan second check");
            Ok(await onc.CycleAsync(plan.Id, new(1, _today.AddDays(-7), Spec.CycleStatus.Given, 100, 1, "Cold-induced tingling in fingers", null), "nurse", ct), "cycle 1");
            Got(await onc.MdtAsync(new(pt.Id, _today.AddDays(-14), "Colorectal", "Adjuvant chemotherapy after right hemicolectomy (pT3 N1)?", "Recommend 6 months adjuvant FOLFOX.", "Surgeon, oncologist, radiologist, pathologist, nurse specialist"), "pnatarajan", ct), "MDT");
        }

        var mh = S<Spec.MentalHealthService>();
        using (At(_today.AddDays(-10), 14))
        {
            var ep = Got(await mh.OpenAsync(new(P(18).Id, _today.AddDays(-10), "Acute inpatient", "Compulsory treatment order – inpatient", _today.AddDays(4), Spec.ObservationLevel.Intermittent, "Ana Faleolo RN"), "nurse", ct), "MH episode");
            Ok(await mh.RiskAsync(ep.Id, new("High", "Low", "Medium", "Intermittent observations; remove ligature risks; daily review with the team.", _today.AddDays(-3)), "nurse", ct), "MH risk");
            Got(await mh.HonosAsync(ep.Id, new([2, 3, 1, 0, 1, 2, 3, 2, 2, 1, 1, 2], "Admission"), "nurse", ct), "HoNOS");
            var ep2 = Got(await mh.OpenAsync(new(P(19).Id, _today.AddDays(-10), "Community mental health", "Voluntary", null, Spec.ObservationLevel.General, "Claire Bishop RN"), "nurse", ct), "MH episode 2");
            using (At(_today.AddDays(-1), 10))
                Ok(await mh.LeaveAsync(ep2.Id, new(_clock.GetUtcNow(), _clock.GetUtcNow().AddHours(6), "Day leave with family; back by 4 pm."), "nurse", ct), "MH leave");
        }
    }

    /// <summary>0.71.0: dialysis (every weekday has someone due), blood stock with one transfusion running, cardiology and medicine scores.</summary>
    private async Task MedicineAsync(CancellationToken ct)
    {
        var ren = S<Medi.RenalService>();
        Medi.RenPatient a, b;
        using (At(_today.AddDays(-30), 9))
        {
            a = Got(await ren.SaveAsync(new(P(40).Id, Medi.DialysisModality.Haemodialysis, "Left arm fistula", 72.5m, "Mon,Wed,Fri", "Morning", "Chair 1", null, Medi.RenalStatus.Active), "nurse", ct), "renal A");
            b = Got(await ren.SaveAsync(new(P(41).Id, Medi.DialysisModality.Haemodiafiltration, "Right tunnelled line", 64m, "Tue,Thu,Sat", "Afternoon", "Chair 2", "Line care per protocol.", Medi.RenalStatus.Active), "nurse", ct), "renal B");
            Got(await ren.SaveAsync(new(P(42).Id, Medi.DialysisModality.Haemodialysis, "Left arm graft", 88m, "Sun,Wed", "Evening", "Chair 3", null, Medi.RenalStatus.Active), "nurse", ct), "renal C");
        }
        using (At(_today.AddDays(-4), 12))
            Got(await ren.SessionAsync(a.Id, new(_today.AddDays(-4), null, 74.6m, 72.6m, 240, 152, 128, 24.5m, 7.8m, null), "nurse", ct), "dialysis session 1");
        using (At(_today.AddDays(-2), 12))
            Got(await ren.SessionAsync(a.Id, new(_today.AddDays(-2), null, 76.1m, 73.9m, 225, 184, 86, 26m, 10.9m, "Cramp in the last hour; saline given."), "nurse", ct), "dialysis session 2");
        using (At(_today.AddDays(-1), 15))
            Got(await ren.SessionAsync(b.Id, new(_today.AddDays(-1), null, 66.2m, 64.1m, 240, 138, 120, 21m, 6.1m, null), "nurse", ct), "dialysis session 3");

        var bb = S<Medi.BloodBankService>();
        var pt = P(43);
        Medi.BbUnit issueMe;
        var bbNow = _clock.GetUtcNow();
        using (DemoClock.At(bbNow.AddMinutes(-90)))
        {
            var exp = _today.AddDays(20);
            issueMe = Got(await bb.ReceiveAsync(new("G0601 26 100001", Medi.BloodProduct.RedCells, "A Pos", exp), "scientist", ct), "unit 1");
            Got(await bb.ReceiveAsync(new("G0601 26 100002", Medi.BloodProduct.RedCells, "O Neg", exp), "scientist", ct), "unit 2");
            Got(await bb.ReceiveAsync(new("G0601 26 100003", Medi.BloodProduct.RedCells, "O Pos", _today.AddDays(2)), "scientist", ct), "unit 3");
            Got(await bb.ReceiveAsync(new("G0601 26 100004", Medi.BloodProduct.RedCells, "B Neg", exp), "scientist", ct), "unit 4");
            Got(await bb.ReceiveAsync(new("G0601 26 200001", Medi.BloodProduct.Plasma, "AB Pos", _today.AddDays(300)), "scientist", ct), "plasma");
            Got(await bb.ReceiveAsync(new("G0601 26 300001", Medi.BloodProduct.Platelets, "A Pos", _today.AddDays(4)), "scientist", ct), "platelets");
            Got(await bb.GroupAsync(new(pt.Id, "A Pos", false, null, bbNow.AddHours(-2), null), "scientist", ct), "group and screen");
            var t = Got(await bb.IssueAsync(new(pt.Id, issueMe.Id, "Symptomatic anaemia, Hb 68 g/L"), "scientist", ct), "issue");
            using (DemoClock.At(bbNow.AddMinutes(-60)))
            {
                Ok(await bb.StartAsync(t.Id, new("nurse2", pt.Nhi ?? pt.Mrn, issueMe.UnitNumber), "nurse", ct), "bedside check");
                Got(await bb.ObserveAsync(t.Id, new("Before", 36.8m, 82, 124, 16), "nurse", ct), "obs before");
            }
            using (DemoClock.At(bbNow.AddMinutes(-45)))
                Got(await bb.ObserveAsync(t.Id, new("15 minutes", 37.0m, 86, 122, 16), "nurse", ct), "obs 15 min");
        }

        var card = S<Medi.CardiologyService>();
        var cp = P(44);
        using (At(_today.AddDays(-3), 10))
        {
            Got(await card.ProcedureAsync(new(cp.Id, Medi.CardTestKind.Ecg, _today.AddDays(-3), "Atrial fibrillation, rate 96", null, "AF with controlled ventricular rate; no acute ST changes.", "Cardiac physiologist"), "slindqvist", ct), "ECG");
            Got(await card.ProcedureAsync(new(cp.Id, Medi.CardTestKind.Echo, _today.AddDays(-3), null, 32, "Dilated left ventricle with global hypokinesis; moderate mitral regurgitation.", "Echo sonographer"), "slindqvist", ct), "echo");
            Got(await card.DeviceAsync(new(null, P(45).Id, "Pacemaker", "Medtronic", "Azure XT DR", "PZX604512S", _today.AddMonths(-12).AddDays(10), true, 12, null, true, "Dual chamber for complete heart block."), "slindqvist", ct), "pacemaker");
            Got(await card.ScoreAsync(new(cp.Id, "Cha2ds2Vasc", new() { ["chf"] = "true", ["hypertension"] = "true" }), "slindqvist", ct), "CHA2DS2-VASc");
        }

        var med = S<Medi.MedicineScoreService>();
        using (At(_today.AddDays(-1), 16))
        {
            Got(await med.ScoreAsync(new(P(46).Id, "Curb65", new() { ["confusion"] = "false", ["urea"] = "8.4", ["resp"] = "28", ["systolic"] = "102", ["diastolic"] = "58" }), "hreid", ct), "CURB-65");
            Got(await med.ScoreAsync(new(P(40).Id, "Egfr", new() { ["creatinine"] = "612" }), "nurse", ct), "eGFR");
        }
    }

    /// <summary>0.73.0: an on-call rota for the coming week, a staff conversation and pages, kiosk places, a check-in and an interpreter booking,
    /// nurse calls, location tags and wearable readings.</summary>
    private async Task AppsAsync(CancellationToken ct)
    {
        var sa = S<BrightPAS.Modules.Apps.StaffAppService>();
        using (At(_today, 7))
            for (var d = -1; d < 7; d++)
            {
                Got(await sa.SetOnCallAsync(new("General surgery registrar", _today.AddDays(d), "hreid", "twhitaker"), "roster", ct), "on call surgery");
                Got(await sa.SetOnCallAsync(new("Anaesthetist on call", _today.AddDays(d), "bkowalski", "fgrant"), "roster", ct), "on call anaesthesia");
                Got(await sa.SetOnCallAsync(new("Duty nurse manager", _today.AddDays(d), "roster", "nurse"), "roster", ct), "on call nursing");
            }
        var t0 = _clock.GetUtcNow().AddMinutes(-90);
        using (DemoClock.At(t0))
        {
            var c = Got(await sa.StartAsync(new("Bed 4 drain output", P(53).Id, ["hreid"], "Drain has 250 ml fresh blood since 6am. BP stable. Can you review this morning?"), "nurse", ct), "conversation");
            using (DemoClock.At(t0.AddMinutes(10)))
                Ok(await sa.PostAsync(c.Id, "Thanks – I'll see them after the ward round, about 9:30.", "hreid", ct), "reply");
            var pg = Got(await sa.PageAsync(new("Anaesthetist on call", BrightPAS.Modules.Apps.PagePriority.Urgent, "Pre-op patient with new chest pain in admissions, please review.", P(54).Id, "ext 4410"), "nurse", ct), "page 1");
            using (DemoClock.At(t0.AddMinutes(3)))
                Ok(await sa.AckAsync(pg.Id, "bkowalski", ct), "page ack");
        }
        using (DemoClock.At(t0.AddMinutes(60)))
            Got(await sa.PageAsync(new("General surgery registrar", BrightPAS.Modules.Apps.PagePriority.Routine, "Discharge letter needs signing for room 6.", null, "ext 4402"), "nurse", ct), "page 2");

        var k = S<BrightPAS.Modules.Apps.KioskService>();
        using (At(_today, 7))
        {
            Got(await k.SavePlaceAsync(new(null, "Reception", "The main desk, straight ahead from the front doors.", null, true), "admin", ct), "place reception");
            Got(await k.SavePlaceAsync(new(null, "Outpatient waiting room", "Turn left past reception; the waiting room is the second door on the right. Take a seat – we'll call your name.", "clinic", true), "admin", ct), "place clinic");
            Got(await k.SavePlaceAsync(new(null, "Day surgery admissions", "Take the lift to level 1 and follow the green signs.", "surgery admission", true), "admin", ct), "place admissions");
        }
        using (DemoClock.At(_clock.GetUtcNow().AddMinutes(-10)))
            await k.RecordAsync(P(50).Id, "kiosk", "General surgery clinic 08:30", true, "General surgery clinic", ct);
        using (At(_today, 7, 30))
            Got(await k.InterpreterAsync(new(null, P(54).Id, "Samoan", NzTime.FromLocal(_today.AddDays(1), new TimeOnly(10, 0)), 60, "Pre-anaesthetic clinic", true, BrightPAS.Modules.Apps.InterpreterStatus.Requested, null), "reception", ct), "interpreter");

        var nc = S<BrightPAS.Modules.Apps.NurseCallService>();
        var today = _clock.GetUtcNow().AddMinutes(-150);
        string[] lines =
        [
            $"call,Room 3 Bed 1,Call,{today.AddMinutes(10):O}", $"answer,Room 3 Bed 1,{today.AddMinutes(13):O}",
            $"call,Room 5,Bathroom,{today.AddMinutes(40):O}", $"answer,Room 5,{today.AddMinutes(46):O}",
            $"call,Room 2 Bed 2,Emergency,{today.AddMinutes(75):O}", $"answer,Room 2 Bed 2,{today.AddMinutes(76):O}",
            $"call,Room 6,Call,{today.AddMinutes(120):O}",
        ];
        using (DemoClock.At(_clock.GetUtcNow().AddMinutes(-5)))
        {
            Got(await nc.SaveTagAsync(new(null, "ST-0101", BrightPAS.Modules.Apps.TagKind.Staff, "Julie Martin (nurse manager)", null, true), "integration", ct), "tag staff");
            Got(await nc.SaveTagAsync(new(null, "EQ-2001", BrightPAS.Modules.Apps.TagKind.Equipment, "Bladder scanner 1", null, true), "integration", ct), "tag scanner");
            Got(await nc.SaveTagAsync(new(null, "EQ-2002", BrightPAS.Modules.Apps.TagKind.Equipment, "Infusion pump 7", null, true), "integration", ct), "tag pump");
            Got(await nc.SaveTagAsync(new(null, "PT-3001", BrightPAS.Modules.Apps.TagKind.Patient, "Patient wristband", P(55).Id, true), "integration", ct), "tag patient");
            var seen = new[] { $"seen,ST-0101,Ward 2 office,{today.AddMinutes(90):O}", $"seen,EQ-2001,Recovery bay 3,{today.AddMinutes(95):O}", $"seen,EQ-2002,Ward 2 store,{today.AddMinutes(60):O}", $"seen,PT-3001,Room 4,{today.AddMinutes(100):O}" };
            var readings = new[] { $"reading,{P(55).Mrn},HeartRate,134,{today.AddMinutes(100):O},Wristband W-14", $"reading,{P(55).Mrn},SpO2,95,{today.AddMinutes(100):O},Wristband W-14", $"reading,{P(55).Mrn},Temperature,37.2,{today.AddMinutes(100):O},Wristband W-14" };
            Ok((await nc.ImportAsync(string.Join("\n", lines.Concat(seen).Concat(readings)), "integration", ct)).Errors, "nurse call import");
        }
    }

    /// <summary>0.77.0: a data quality run, demo peer figures (marked demo), cost rates and a costing run for the last 30 days, and registry cases
    /// found for the last 60 days with one hernia case answered (sending stays with the quality manager).</summary>
    /// <summary>0.80.0: LIS ranges by sex, a delta check and panels; laboratories, an imported request sheet, lab requests in each state, a result that came
    /// back for one of our requests (with a GP copy to print, released to the patient's portal), a standing INR order due soon; online booking switched on
    /// for one clinic, a short-notice list and a cancelled clinic time tomorrow. Times are offsets from now, so it works on any day.</summary>
    private async Task BloodTestsAndBookingAsync(CancellationToken ct)
    {
        var lis = S<Lis.LisService>();
        var tests = await lis.TestsAsync(ct);
        Lis.LisTest Test(string code) => tests.Single(t => t.Code == code);
        Ok(await lis.SaveRangesAsync(Test("HB").Id, [new("F", 16, 0, 115, 155, 70, 200), new("M", 16, 0, 130, 175, 70, 200), new(null, 0, 16, 105, 140, 70, 200)], "admin", ct), "LIS ranges");
        Ok(await lis.SetDeltaAsync(Test("K").Id, 25, "admin", ct), "delta check");
        Ok(await lis.SetDeltaAsync(Test("CREAT").Id, 30, "admin", ct), "delta check");
        Ok(await lis.SavePanelAsync(new(null, "UE", "Electrolytes and renal", "NA,K,CREAT", true), "admin", ct), "LIS panel");
        Ok(await lis.SavePanelAsync(new(null, "FBC", "Full blood count", "HB,WCC,PLT", true), "admin", ct), "LIS panel");

        var lr = S<BrightPAS.Modules.LabRequests.LabRequestService>();
        var awanui = Got(await lr.SaveDestinationAsync(new(null, "AWANUI", "Awanui Labs Nelson", BrightPAS.Modules.LabRequests.DestinationKind.Print, null, "DELTA", "AWANUI-NELSON", true), "admin", ct), "laboratory");
        var medlab = Got(await lr.SaveDestinationAsync(new(null, "MEDLAB", "Medlab Central", BrightPAS.Modules.LabRequests.DestinationKind.Print, null, null, null, true), "admin", ct), "laboratory");
        Got(await lr.SaveDestinationAsync(new(null, "OWNLAB", "TDS laboratory", BrightPAS.Modules.LabRequests.DestinationKind.OwnLab, null, null, null, true), "admin", ct), "laboratory");
        Ok(await lr.SaveSettingsAsync(new("TDS", awanui.Id, 3, null), "admin", ct), "lab request settings");
        var (items, sheetErrors) = BrightPAS.Modules.LabRequests.LabRequestService.ParseSheet(
            "Section,Code,Name,Tube\nHaematology,FBC,Full blood count,EDTA (lavender)\nHaematology,INR,INR,Citrate (blue)\nChemistry,RENAL,Renal function,SST (gold)\nChemistry,LFT,Liver function,SST (gold)\nChemistry,HBA1C,HbA1c,EDTA (lavender)\nChemistry,LIPIDS,Lipids,SST (gold)\nMicrobiology,MSU,Urine culture,Urine (yellow)\n");
        Ok(sheetErrors, "request sheet");
        Got(await lr.SaveSheetAsync(new(null, "Medlab community request form", medlab.Id, items, true, "medlab-request-form.csv"), "admin", ct), "request sheet");

        BrightPAS.Modules.LabRequests.LabRequest Req(int p, string[] codes, BrightPAS.Modules.LabRequests.RequestPriority pr, BrightPAS.Modules.LabRequests.RequestFunding f, string? acc, string notes,
            BrightPAS.Modules.LabRequests.CopyTo[]? copies = null) =>
            Got(lr.CreateAsync(new(P(p).Id, awanui.Id, null, codes, pr, f == BrightPAS.Modules.LabRequests.RequestFunding.Public && codes.Contains("GLUF"), f, acc, null, notes, "Dr Hamish Reid", "11DEM", copies), "hreid", ct).GetAwaiter().GetResult(), "lab request");
        var now = _clock.GetUtcNow();
        using (DemoClock.At(now.AddMinutes(-40))) Req(30, ["CBC", "CRP"], BrightPAS.Modules.LabRequests.RequestPriority.Urgent, BrightPAS.Modules.LabRequests.RequestFunding.Public, null, "Fever after surgery – ?wound infection");
        using (DemoClock.At(now.AddHours(-3))) Req(31, ["GLUF", "LIPID", "HBA1C"], BrightPAS.Modules.LabRequests.RequestPriority.Routine, BrightPAS.Modules.LabRequests.RequestFunding.Public, null, "Annual diabetes review");
        using (DemoClock.At(now.AddDays(-1)))
        {
            var acc = Req(32, ["CBC", "ELEC"], BrightPAS.Modules.LabRequests.RequestPriority.Routine, BrightPAS.Modules.LabRequests.RequestFunding.Acc, "AB12345", "Pre-op bloods – ACC knee arthroscopy");
            Ok(await lr.SendAsync(acc.Id, "reception", null, ct), "send lab request");
        }
        // A result that came back for one of our requests: copy to the GP (to print) and released to the patient.
        var pr = Enumerable.Range(33, 20).Select(P).First(x => x.Nhi is not null && x.DateOfBirth.Year > 1950);
        var prIndex = _patients.IndexOf(pr);
        BrightPAS.Modules.LabRequests.LabRequest back;
        using (DemoClock.At(now.AddDays(-2)))
        {
            back = Req(prIndex, ["CBC", "FERR"], BrightPAS.Modules.LabRequests.RequestPriority.Routine, BrightPAS.Modules.LabRequests.RequestFunding.Private, null, "Tired – ?iron deficiency",
                [new("Dr Mere Tipene (GP)", "22DEM", "Nelson Family Health", null)]);
            Ok(await lr.SendAsync(back.Id, "reception", null, ct), "send lab request");
        }
        var at = now.AddHours(-6);
        var raw = Oru("DL27001", pr.Nhi!, pr.FamilyName, pr.GivenNames, pr.DateOfBirth, pr.Sex == BirthSex.Female ? 'F' : 'M', at, "Full blood count", "CBC",
            [("718-7", "Haemoglobin", "132", "g/L", "115-155", "N"), ("6690-2", "White cells", "6.1", "x10*9/L", "4.0-11.0", "N"), ("777-3", "Platelets", "241", "x10*9/L", "150-400", "N"), ("2276-4", "Ferritin", "64", "ug/L", "20-300", "N")])
            .Replace("OBR|1|TDSDL27001|", $"OBR|1|{back.Number}|", StringComparison.Ordinal);
        var ingest = await S<LabService>().IngestAsync(raw, "Delta lab (demo)", "lab-interface", ct);
        if (ingest.Outcome != LabMessageOutcome.Accepted) throw new InvalidOperationException("Demo data – lab request result: " + ingest.Error);
        await S<BrightPAS.Web.Integration.LabRequestLinks>().ScanResultsAsync(now.AddDays(-1), ct);
        await lr.SendCopiesAsync((_, _) => Task.FromResult<string?>(null), ct);
        Ok(await lr.ReleaseAsync(ingest.ReportIds[0], pr.Id, "Your blood count and iron levels are normal – no action needed.", "hreid", ct), "release result");
        Got(await lr.CreateStandingAsync(new(P(34).Id, "Monthly INR (warfarin)", ["INR"], awanui.Id, 28, 6, _today.AddDays(2), null, "Warfarin for atrial fibrillation – target INR 2–3", "Dr Hamish Reid", "11DEM"), "hreid", ct), "standing order");
        Got(await lr.CreateStandingAsync(new(P(35).Id, "3-monthly HbA1c", ["HBA1C"], awanui.Id, 91, 4, _today.AddDays(40), null, "Type 2 diabetes", "Dr Hamish Reid", null), "hreid", ct), "standing order");

        // Booking: the general surgery clinic open online (patients and rooms, follow-ups only), a session next week, a short-notice list, a freed time tomorrow.
        var opd = S<Opd.OutpatientService>();
        var clinics = await opd.ClinicsAsync(ct);
        var gsurg = clinics.Single(c => c.Code == "GSURG");
        var preop = clinics.Single(c => c.Code == "PREOP");
        Got(await opd.AddSessionAsync(new(gsurg.Id, _today.AddDays(7), new(9, 0), new(12, 0), null), "admin", ct), "clinic session");
        var sb = S<BrightPAS.Modules.LabRequests.SelfBookService>();
        await sb.SaveSettingsAsync(new(true, true), "admin", ct);
        Ok(await sb.SaveOnlineClinicAsync(new(gsurg.Id, true, true, false, 28, 24, "Follow-up visits only. For a first visit your GP sends a referral."), "admin", ct), "online clinic");
        var tomorrow = (await opd.DayAsync(_today.AddDays(1), preop.Id, null, ct)).Single();
        var gone = Got(await opd.BookAsync(new(tomorrow.Id, P(36).Id, new(11, 0), Opd.VisitKind.New, Opd.VisitMode.InPerson, "Pre-anaesthetic assessment – hernia"), "reception", ct), "appointment");
        Ok(await opd.CancelAsync(gone.Id, "Patient unwell – will rebook", "reception", ct), "cancel appointment");
        Got(await sb.AddShortNoticeAsync(new(P(37).Id, BrightPAS.Modules.LabRequests.ShortNoticeKind.Clinic, preop.Id, null, null, 30, 2, "1234567", "Lives 5 minutes away – happy to come any time"), "reception", ct), "short-notice entry");
        Got(await sb.AddShortNoticeAsync(new(P(38).Id, BrightPAS.Modules.LabRequests.ShortNoticeKind.Theatre, null, "Mr Tom Whitaker", "Laparoscopic cholecystectomy", 90, 48, "12345", "Pre-assessed and ready"), "reception", ct), "short-notice entry");
    }

    /// <summary>0.81.0: a signed and a waiting e-signature request, calls, chats and a draft campaign, a carer's portal link, medical certificates and a record request waiting for its check.</summary>
    // 0.82.0 equity, funding and workplace. Times are relative to now (never a weekday or a date).
    /// <summary>0.83.0 AI and devices: an accepted AI summary, a demo pump drug library with a running infusion, alarm rules and alarms, and two cabinets with an override and a count to review.</summary>
    /// <summary>A small demo photo (a pink-to-red gradient PNG) – real photos come from a phone camera.</summary>
    private static byte[] DemoPng(int w, int h)
    {
        static void Chunk(Stream o, string type, byte[] data)
        {
            var len = new[] { (byte)(data.Length >> 24), (byte)(data.Length >> 16), (byte)(data.Length >> 8), (byte)data.Length };
            o.Write(len);
            var td = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
            o.Write(td);
            var crc = 0xFFFFFFFFu;
            foreach (var bt in td)
            {
                crc ^= bt;
                for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
            crc ^= 0xFFFFFFFFu;
            o.Write([(byte)(crc >> 24), (byte)(crc >> 16), (byte)(crc >> 8), (byte)crc]);
        }
        using var raw = new MemoryStream();
        for (var y = 0; y < h; y++)
        {
            raw.WriteByte(0);
            for (var x = 0; x < w; x++)
            {
                var d = Math.Sqrt(Math.Pow(x - w / 2.0, 2) + Math.Pow(y - h / 2.0, 2)) / (w / 2.0);
                raw.Write([(byte)Math.Clamp(250 - 40 * d, 0, 255), (byte)Math.Clamp(120 + 90 * d, 0, 255), (byte)Math.Clamp(130 + 80 * d, 0, 255)]);
            }
        }
        using var z = new MemoryStream();
        using (var zs = new System.IO.Compression.ZLibStream(z, System.IO.Compression.CompressionLevel.Optimal, true)) raw.WriteTo(zs);
        using var o = new MemoryStream();
        o.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        Chunk(o, "IHDR", [(byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, 2, 0, 0, 0]);
        Chunk(o, "IDAT", z.ToArray());
        Chunk(o, "IEND", []);
        return o.ToArray();
    }

    /// <summary>0.85.0: the suggested recovery order, a past rehearsal measured against the targets, two drills and the suggested alert rules.</summary>
    /// <summary>0.86.0: passkeys and badge tap on, a badge for the nurse (PIN 2468), user sync ready but off, and an access review under way.</summary>
    /// <summary>0.87.0 (ADR 0104): two print locations – the admissions desk (found by address) and the nurses' station (picked by hand, e.g. on Citrix).</summary>
    private async Task DeploymentAsync(CancellationToken ct)
    {
        var printers = await S<LabelService>().PrintersAsync(true, ct);
        Guid? P(string name) => printers.FirstOrDefault(p => p.Name == name)?.Id;
        var locations = S<BrightPAS.Web.Security.PrintLocationService>();
        Ok(await locations.SaveAsync(new(null, "ADM-DESK", "Admissions desk", "192.168.1.0/25", P("Admissions wristbands (Zebra)"), P("Reception labels (Zebra)"), "ADM-LASER01", true), "admin", ct), "print location");
        Ok(await locations.SaveAsync(new(null, "NURSES", "Nurses' station", "", P("Admissions wristbands (Zebra)"), P("Nurses' station labels (DYMO)"), "NURSES-LASER", true), "admin", ct), "print location");
    }

    private async Task AccessAsync(CancellationToken ct)
    {
        var access = S<BrightPAS.Web.Security.AccessService>();
        await access.SaveSettingsAsync(new(Passkeys: true, SmartCard: false, CardRevocationCheck: true, Badge: true, BadgeShiftHours: 12, AutoLockDays: 0, KeyRotationDays: 90), "admin");
        await access.AddCredentialAsync(new("badge", "nurse", "DEMO-BADGE-0001", "2468", "Demo ward badge"), "admin");
        await access.AddCredentialAsync(new("badge", "nurse2", "DEMO-BADGE-0002", "1357", "Demo theatre badge"), "admin");
        await S<BrightPAS.Web.Security.ScimService>().SaveAsync(false, DefaultRoles.Nurse, "admin");
        var (_, review) = await access.StartReviewAsync(new("Quarterly access check", "all", NzTime.NzDate(_clock.GetUtcNow()).AddDays(14)), "admin");
        if (review is null) return;
        foreach (var i in await access.ItemsAsync(review.Id))
        {
            if (i.UserName is "nurse" or "reception" or "finance" or "admin")
                await access.DecideAsync(review.Id, new(i.Id, "Keep", null, null), "quality");
            else if (i.UserName == "reception2")
                await access.DecideAsync(review.Id, new(i.Id, "Deactivate", null, "Demo: left in November – decision applies when the review is closed."), "quality");
        }
    }

    private async Task ResilienceAsync(CancellationToken ct)
    {
        var res = S<BrightPAS.Web.Security.ResilienceService>();
        await res.LoadSuggestedAsync("admin", ct);
        var db = S<PasDbContext>();
        var systems = await db.RecoverySystems.OrderBy(x => x.Order).ToListAsync(ct);
        var start = _clock.GetUtcNow().AddDays(-30).AddHours(-3);
        var inc = new BrightPAS.Core.Resilience.RecoveryIncident
        {
            Id = Guid.NewGuid(),
            Number = "RC000001",
            Title = "Rehearsal: server room power failure",
            Kind = "Rehearsal",
            IsRehearsal = true,
            StartedAt = start,
            StartedBy = "admin",
            EndedAt = start.AddHours(5),
            EndedBy = "admin",
            Summary = "All tier 1 areas back within target except laboratory (supplier slow to restart the results feed)."
        };
        db.RecoveryIncidents.Add(inc);
        db.RecoveryEvents.Add(new() { IncidentId = inc.Id, At = start, Kind = "Started", By = "admin", Note = "Rehearsal: server room power failure" });
        var at = start.AddMinutes(10);
        foreach (var x in systems.Where(x => x.Kind == "area"))
        {
            db.RecoveryEvents.Add(new() { IncidentId = inc.Id, SystemId = x.Id, At = start, Kind = "Down", By = "admin" });
            at = at.AddMinutes(x.Name.StartsWith("Laboratory", StringComparison.Ordinal) ? 95 : 12);
            db.RecoveryEvents.Add(new() { IncidentId = inc.Id, SystemId = x.Id, At = at, Kind = "Restored", By = "admin" });
        }
        db.RecoveryEvents.Add(new() { IncidentId = inc.Id, At = inc.EndedAt.Value, Kind = "Ended", By = "admin", Note = inc.Summary });
        db.RestoreDrills.Add(new() { Id = Guid.NewGuid(), Kind = "Backup restore", StartedAt = _clock.GetUtcNow().AddDays(-25), Minutes = 48, DataLossMinutes = 15, Passed = true, By = "admin", Notes = "Restored last night's backup and the logs onto the standby server; integrity check passed." });
        db.RestoreDrills.Add(new() { Id = Guid.NewGuid(), Kind = "Recovery order rehearsal", StartedAt = start, Minutes = 300, DataLossMinutes = 0, Passed = true, By = "admin", Notes = "RC000001." });
        await db.SaveChangesAsync(ct);
        var metrics = S<BrightPAS.Web.Security.MetricsService>();
        await metrics.LoadSuggestedRulesAsync(ct);
        await metrics.EvaluateAsync(ct);
    }

    private async Task AgedCareAsync(CancellationToken ct)
    {
        // Aged care (0.91.0): four residents – up to date with one flagged area not yet in the plan, overdue for the six-month assessment, changed
        // condition, and just admitted. The result names are made up for the demo: no interRAI wording is shipped.
        var old = _patients.OrderBy(p => p.DateOfBirth).ThenBy(p => p.Mrn, StringComparer.Ordinal).Take(8).ToList();
        var ac = S<BrightPAS.Modules.AgedCare.AgedCareService>();
        async Task<Guid> Resident(int pi, string room, BrightPAS.Modules.AgedCare.CareLevel level, BrightPAS.Modules.AgedCare.ResidentFunding funding, int daysAgo, bool agreement, string? attorney)
        {
            var (id, errors) = await ac.SaveAsync(new(null, old[pi].Id, room, level, funding, $"NASC-DEMO-{pi}", _today.AddDays(-daysAgo), agreement ? _today.AddDays(-daysAgo) : null, "Dr Priya Nair (DEMO)", attorney, attorney is not null), "nurse", ct);
            Ok(errors, "resident");
            return id!.Value;
        }
        async Task Assess(Guid r, BrightPAS.Modules.AgedCare.InterRaiKind kind, BrightPAS.Modules.AgedCare.AssessmentReason reason, int daysAgo, params BrightPAS.Modules.AgedCare.ResultEdit[] results) =>
            Ok((await ac.RecordAssessmentAsync(new(r, kind, reason, _today.AddDays(-daysAgo), "Marama Hohepa RN (DEMO)", $"DEMO-{daysAgo}", null, results), "nurse", ct)).Errors, "assessment");
        async Task Plan(Guid r, BrightPAS.Modules.AgedCare.PlanKind kind, bool sign, params BrightPAS.Modules.AgedCare.PlanItemEdit[] items)
        {
            var (id, errors) = await ac.SavePlanAsync(new(null, r, kind, "Likes the garden and the radio in the morning. Karakia before meals.", "Daughter, by phone", items), "nurse", ct);
            Ok(errors, "care plan");
            if (sign) Ok(await ac.SignPlanAsync(id!.Value, "nurse", ct), "sign care plan");
        }
        var settled = await Resident(0, "A1", BrightPAS.Modules.AgedCare.CareLevel.RestHome, BrightPAS.Modules.AgedCare.ResidentFunding.Subsidised, 60, true, null);
        await Assess(settled, BrightPAS.Modules.AgedCare.InterRaiKind.HomeCare, BrightPAS.Modules.AgedCare.AssessmentReason.BeforeAdmission, 90);
        await Assess(settled, BrightPAS.Modules.AgedCare.InterRaiKind.LongTermCare, BrightPAS.Modules.AgedCare.AssessmentReason.Admission, 45,
            new("Demo area: falls", "2", true), new("Demo area: eating", "1", true), new("Demo scale: mood", "0", false));
        await Plan(settled, BrightPAS.Modules.AgedCare.PlanKind.LongTerm, true,
            new BrightPAS.Modules.AgedCare.PlanItemEdit("Unsteady when getting up", "Walk to meals safely every day", "Walking frame within reach. One person beside for the first steps. Strength class twice a week.", "Demo area: falls"));
        var late = await Resident(1, "A2", BrightPAS.Modules.AgedCare.CareLevel.Hospital, BrightPAS.Modules.AgedCare.ResidentFunding.Subsidised, 260, true, "Ruth Tamihana (daughter)");
        await Assess(late, BrightPAS.Modules.AgedCare.InterRaiKind.LongTermCare, BrightPAS.Modules.AgedCare.AssessmentReason.Admission, 245, new BrightPAS.Modules.AgedCare.ResultEdit("Demo scale: daily living", "4", false));
        await Plan(late, BrightPAS.Modules.AgedCare.PlanKind.LongTerm, true, new BrightPAS.Modules.AgedCare.PlanItemEdit("Needs two people to move", "No skin damage", "Turn every four hours. Hoist for transfers.", null));
        var changed = await Resident(2, "B1", BrightPAS.Modules.AgedCare.CareLevel.Dementia, BrightPAS.Modules.AgedCare.ResidentFunding.Private, 120, true, "Hemi Walker (son)");
        await Assess(changed, BrightPAS.Modules.AgedCare.InterRaiKind.LongTermCare, BrightPAS.Modules.AgedCare.AssessmentReason.Admission, 105, new BrightPAS.Modules.AgedCare.ResultEdit("Demo area: sleep", "1", true));
        await Plan(changed, BrightPAS.Modules.AgedCare.PlanKind.LongTerm, false, new BrightPAS.Modules.AgedCare.PlanItemEdit("Awake at night", "Sleep six hours", "Quiet routine from 7 pm. No caffeine after lunch.", "Demo area: sleep"));
        Ok(await ac.RecordChangeAsync(changed, new(_today.AddDays(-3), "Not eating, more confused since the weekend"), "nurse", ct), "change in condition");
        await Resident(3, "B2", BrightPAS.Modules.AgedCare.CareLevel.RestHome, BrightPAS.Modules.AgedCare.ResidentFunding.Subsidised, 2, false, null);

        // Rehab (0.91.0): a stroke episode under way, a hip fracture just started with no goals, and two finished ones for the outcomes report.
        var rh = S<BrightPAS.Modules.AgedCare.RehabService>();
        async Task<Guid> Episode(int pi, BrightPAS.Modules.AgedCare.RehabCondition condition, string details, int daysAgo, BrightPAS.Modules.AgedCare.RehabFunder funder, int weekly)
        {
            var (id, errors) = await rh.SaveAsync(new(null, old[pi].Id, BrightPAS.Modules.AgedCare.RehabSetting.Inpatient, condition, details, _today.AddDays(-daysAgo - 9), _today.AddDays(-daysAgo - 3), _today.AddDays(-daysAgo),
                _today.AddDays(28 - daysAgo), "Dr Tom Fraser (DEMO)", funder, funder == BrightPAS.Modules.AgedCare.RehabFunder.Acc ? "ACC-DEMO-1" : null, BrightPAS.Modules.AgedCare.LivingPlace.OwnHome, weekly), "physio", ct);
            Ok(errors, "rehab episode");
            return id!.Value;
        }
        async Task<Guid> Goal(Guid ep, BrightPAS.Modules.AgedCare.GoalArea area, string own, string goal, BrightPAS.Modules.AgedCare.Discipline lead, int inDays)
        {
            var (id, errors) = await rh.SaveGoalAsync(new(null, ep, area, own, goal, _today.AddDays(inDays), lead, 2, 2, -1), "physio", ct);
            Ok(errors, "goal");
            return id!.Value;
        }
        async Task Measure(Guid ep, BrightPAS.Modules.AgedCare.MeasureKind kind, BrightPAS.Modules.AgedCare.MeasurePoint point, int daysAgo, decimal value) =>
            Ok(await rh.RecordMeasureAsync(new(ep, kind, point, _today.AddDays(-daysAgo), value, "Sam Tane (DEMO)"), "physio", ct), "measure");

        var stroke = await Episode(4, BrightPAS.Modules.AgedCare.RehabCondition.Stroke, "Left side weakness", 12, BrightPAS.Modules.AgedCare.RehabFunder.HealthNz, 300);
        var walk = await Goal(stroke, BrightPAS.Modules.AgedCare.GoalArea.Moving, "I want to walk to the letterbox", "Walk 50 metres outside with a stick and nobody helping", BrightPAS.Modules.AgedCare.Discipline.Physiotherapy, 10);
        await Goal(stroke, BrightPAS.Modules.AgedCare.GoalArea.SelfCare, "I want to make my own cup of tea", "Make a hot drink safely in the therapy kitchen, three days in a row", BrightPAS.Modules.AgedCare.Discipline.OccupationalTherapy, 14);
        Ok(await rh.ScoreGoalAsync(walk, new(_today.AddDays(-1), 0, "50 metres today with a stick"), "physio", ct), "goal score");
        await Measure(stroke, BrightPAS.Modules.AgedCare.MeasureKind.TimedUpAndGo, BrightPAS.Modules.AgedCare.MeasurePoint.Start, 12, 38m);
        await Measure(stroke, BrightPAS.Modules.AgedCare.MeasureKind.TimedUpAndGo, BrightPAS.Modules.AgedCare.MeasurePoint.Progress, 2, 24m);
        foreach (var back in new[] { 1, 2, 4, 5 })
            Ok(await rh.RecordSessionAsync(new(stroke, _today.AddDays(-back), back % 2 == 0 ? BrightPAS.Modules.AgedCare.Discipline.Physiotherapy : BrightPAS.Modules.AgedCare.Discipline.OccupationalTherapy, 45, BrightPAS.Modules.AgedCare.SessionOutcome.Done, null), "physio", ct), "therapy");
        Ok(await rh.RecordMeetingAsync(new(stroke, _today.AddDays(-5), true, "Dr Fraser, Sam Tane, patient and family", "Home visit next week. Aim for home with a rail in the shower.", _today.AddDays(5)), "physio", ct), "team meeting");
        await Episode(5, BrightPAS.Modules.AgedCare.RehabCondition.Fracture, "Hip fracture, pinned", 3, BrightPAS.Modules.AgedCare.RehabFunder.Acc, 200);
        foreach (var (pi, score, end) in new[] { (6, 1, 84m), (7, 0, 78m) })
        {
            var ended = await Episode(pi, BrightPAS.Modules.AgedCare.RehabCondition.Fracture, "Hip fracture", 60, BrightPAS.Modules.AgedCare.RehabFunder.Acc, 200);
            var g = await Goal(ended, BrightPAS.Modules.AgedCare.GoalArea.HomeAndCommunity, "I want to go home", "Manage the front steps with a rail", BrightPAS.Modules.AgedCare.Discipline.Physiotherapy, -40);
            await Measure(ended, BrightPAS.Modules.AgedCare.MeasureKind.FimMotorTotal, BrightPAS.Modules.AgedCare.MeasurePoint.Start, 59, 55m);
            await Measure(ended, BrightPAS.Modules.AgedCare.MeasureKind.FimMotorTotal, BrightPAS.Modules.AgedCare.MeasurePoint.End, 36, end);
            Ok(await rh.ScoreGoalAsync(g, new(_today.AddDays(-36), score, null), "physio", ct), "goal score");
            Ok(await rh.EndAsync(ended, new(_today.AddDays(-35), BrightPAS.Modules.AgedCare.LivingPlace.OwnHome, "Home with a walking frame and district nurse visits."), "physio", ct), "end rehab");
        }
    }

    private async Task StudiesAsync(CancellationToken ct)
    {
        // Research (0.88.0): a recruiting colonoscopy study that uses Māori data (ethics ends in 40 days, so a reminder shows), two participants
        // (one on an old consent version, so re-consent is flagged), one withdrawn, a "no research contact" patient, a visit schedule with
        // a sponsor/hospital split and a baseline visit done; and a registry study still setting up (no locality approval yet).
        var st = S<BrightPAS.Modules.Studies.StudyService>();
        BrightPAS.Modules.Studies.StudyEdit Bowel(Guid? id, BrightPAS.Modules.Studies.StudyStatus status, string consent) => new(id, "BOWEL-PREP (DEMO)",
            "Low-volume versus standard bowel preparation before day-case colonoscopy: a randomised trial (DEMO)", BrightPAS.Modules.Studies.TrialRegistry.Anzctr, "ACTRN12626000123456",
            BrightPAS.Modules.Studies.StudyKind.Interventional, "Phase 4", "Te Tauihu Gut Health Trust (DEMO)", "Dr Anika Lindqvist", "Research office, ext 4410", status, 120, consent, 40, 80,
            BrightPAS.Modules.Studies.StudySex.Any, "colonoscopy", "Previous bowel resection; pregnancy; kidney disease stage 4 or 5", true,
            "Collective benefit: results shared with Te Tauihu iwi health board. Authority to control: Māori data governed by the Kaitiaki group. Responsibility: annual hui. Ethics: no secondary use without approval.",
            "Kaitiaki Rangahau group (DEMO)", "Randomised bowel prep – check the arm before giving prep instructions.");
        var (bowel, be) = await st.SaveAsync(Bowel(null, BrightPAS.Modules.Studies.StudyStatus.SettingUp, "v2.0"), "research", ct);
        Ok(be, "study");
        Ok(await st.SaveApprovalAsync(new(null, bowel!.Value, BrightPAS.Modules.Studies.ApprovalKind.Ethics, "HDEC Northern B (DEMO)", "2025 FULL 12345", "v1", _today.AddDays(-400), _today.AddDays(-325), _today.AddDays(40), BrightPAS.Modules.Studies.ApprovalStatus.Approved, null), "research", ct), "approval");
        Ok(await st.SaveApprovalAsync(new(null, bowel.Value, BrightPAS.Modules.Studies.ApprovalKind.Locality, "Research office (DEMO)", "LA-2025-031", null, _today.AddDays(-320), _today.AddDays(-300), _today.AddDays(400), BrightPAS.Modules.Studies.ApprovalStatus.Approved, null), "research", ct), "approval");
        Ok(await st.SaveApprovalAsync(new(null, bowel.Value, BrightPAS.Modules.Studies.ApprovalKind.MaoriConsultation, "Māori health advisor (DEMO)", "MC-2025-07", null, _today.AddDays(-340), _today.AddDays(-330), null, BrightPAS.Modules.Studies.ApprovalStatus.Approved, "Supported with conditions: results back to the iwi health board."), "research", ct), "approval");
        Ok((await st.SaveAsync(Bowel(bowel, BrightPAS.Modules.Studies.StudyStatus.Recruiting, "v2.0"), "research", ct)).Errors, "study recruiting");

        // The visit schedule before anyone is enrolled, so enrolment makes the visits.
        var sv = S<BrightPAS.Modules.Studies.StudyVisitService>();
        Ok(await sv.SaveScheduleAsync(new(null, bowel.Value, "Baseline (procedure day)", 0, 0, 0,
            [new("Research questionnaire", BrightPAS.Modules.Studies.PaidBy.Sponsor, 80m), new("Study bowel preparation kit", BrightPAS.Modules.Studies.PaidBy.Sponsor, 45m),
             new("Colonoscopy", BrightPAS.Modules.Studies.PaidBy.Hospital, 1450m)]), "research", ct), "schedule");
        Ok(await sv.SaveScheduleAsync(new(null, bowel.Value, "Day 7 phone call", 7, 1, 3, [new("Research phone follow-up", BrightPAS.Modules.Studies.PaidBy.Sponsor, 60m)]), "research", ct), "schedule");
        Ok(await sv.SaveScheduleAsync(new(null, bowel.Value, "Day 30 review", 30, 3, 7,
            [new("Full blood count and electrolytes", BrightPAS.Modules.Studies.PaidBy.Sponsor, 35m), new("Clinic review", BrightPAS.Modules.Studies.PaidBy.Hospital, 180m)]), "research", ct), "schedule");

        async Task<Guid> Enrol(int pi, string version, string? arm)
        {
            var (id, errors) = await st.EnrolAsync(new(bowel.Value, P(pi).Id, version, _today, BrightPAS.Modules.Studies.ConsentMethod.Written, "Aroha Ngata", true, pi == 81, arm), "research", ct);
            Ok(errors, "enrol");
            await sv.MakeVisitsAsync(id!.Value, "research", ct);
            return id.Value;
        }
        var first = await Enrol(80, "v2.0", "Low volume");
        await Enrol(81, "v2.0", "Standard");
        var third = await Enrol(82, "v2.0", "Low volume");
        Ok((await st.EndAsync(third, new(BrightPAS.Modules.Studies.ParticipantStatus.Withdrawn, _today, BrightPAS.Modules.Studies.WithdrawScope.NoMoreVisits, "Moving away – happy for data so far to be used"), "research", ct)).Errors, "withdraw");
        await sv.CancelDueAsync(third, "research", ct);
        // A new consent form: everyone still enrolled must re-consent; the second participant already has.
        Ok((await st.SaveAsync(Bowel(bowel, BrightPAS.Modules.Studies.StudyStatus.Recruiting, "v3.0"), "research", ct)).Errors, "consent version");
        var second = (await st.GetAsync(bowel.Value, ct))!.Participants.First(p => p.PatientId == P(81).Id).Id;
        Ok(await st.ReconsentAsync(second, new("v3.0", _today, BrightPAS.Modules.Studies.ConsentMethod.Written, "Aroha Ngata"), "research", ct), "reconsent");
        Ok(await st.SetContactAsync(new(P(83).Id, false, "Does not want to be approached about research"), "reception", ct), "contact preference");
        Ok(await st.SetContactAsync(new(P(84).Id, true, null), "reception", ct), "contact preference");
        var baseline = (await sv.VisitsAsync(null, P(80).Id, null, null, ct)).First(v => v.Name.StartsWith("Baseline", StringComparison.Ordinal));
        Ok(await sv.RecordAsync(baseline.Id, new(BrightPAS.Modules.Studies.VisitStatus.Done, _today, baseline.Items.Select(i => i.Id).ToList(), null), "nurse", ct), "study visit");

        Ok(await st.SavePublicationAsync(new(null, bowel.Value, "Feasibility of low-volume bowel preparation in a regional day-surgery unit: a pilot (DEMO)", "NZ Medical Journal (DEMO)",
            _today.Year - 1, "10.5555/demo.2025.001", true, true, false, null), "research", ct), "publication");

        var (hernia, he) = await st.SaveAsync(new(null, "HERNIA-MESH (DEMO)", "Long-term outcomes of mesh hernia repair: a multi-centre registry study (DEMO)",
            BrightPAS.Modules.Studies.TrialRegistry.ClinicalTrialsGov, "NCT06123456", BrightPAS.Modules.Studies.StudyKind.Registry, null, "Australasian Hernia Registry (DEMO)", "Dr James Reid",
            null, BrightPAS.Modules.Studies.StudyStatus.SettingUp, 300, "v1.0", 18, null, BrightPAS.Modules.Studies.StudySex.Any, "hernia", null, false, null, null, null), "research", ct);
        Ok(he, "study");
        Ok(await st.SaveApprovalAsync(new(null, hernia!.Value, BrightPAS.Modules.Studies.ApprovalKind.Ethics, "HDEC Central (DEMO)", "2026 EXP 22001", "v1", _today.AddDays(-60), _today.AddDays(-20), _today.AddYears(3), BrightPAS.Modules.Studies.ApprovalStatus.Approved, null), "research", ct), "approval");
        Ok(await st.SaveApprovalAsync(new(null, hernia.Value, BrightPAS.Modules.Studies.ApprovalKind.Locality, "Research office (DEMO)", null, null, _today.AddDays(-10), null, null, BrightPAS.Modules.Studies.ApprovalStatus.Pending, "Waiting for the contract"), "research", ct), "approval");

        await Research2Async(bowel.Value, first, second, ct);
    }

    private async Task Research2Async(Guid bowel, Guid first, Guid second, CancellationToken ct)
    {
        // Research 2 (0.89.0): a mild expected event, a SUSAR sent to the sponsor (regulator clock running), trial kits with two dispensed,
        // two stored samples (one kept for future use), a budget with a grant line, a sponsor invoice, a monitor grant and an approved TRE project.
        var now = _clock.GetUtcNow();
        var ae = S<BrightPAS.Modules.Studies.AdverseEventService>();
        var (a1, ae1) = await ae.RecordAsync(new(first, "Nausea after bowel preparation (DEMO)", "Settled with anti-nausea medicine", _today, now.AddHours(-3), BrightPAS.Modules.Studies.AeSeverity.Mild, false, null,
            BrightPAS.Modules.Studies.Causality.Probable, true, "None", null), "nurse", ct);
        Ok(ae1, "adverse event");
        Ok(await ae.OutcomeAsync(a1!.Value, new(BrightPAS.Modules.Studies.AeOutcome.Recovered, _today, "None"), "nurse", ct), "adverse event outcome");
        var (a2, ae2) = await ae.RecordAsync(new(second, "Low blood pressure needing overnight stay (DEMO)", "Dizzy and BP 82/50 in recovery; IV fluids, kept overnight", _today, now.AddHours(-20),
            BrightPAS.Modules.Studies.AeSeverity.Severe, true, "Hospital stay", BrightPAS.Modules.Studies.Causality.Possible, false, "Study prep stopped", BrightPAS.Modules.Studies.Regulator.Medsafe), "bkowalski", ct);
        Ok(ae2, "SUSAR");
        Ok(await ae.ReportAsync(a2!.Value, new(BrightPAS.Modules.Studies.ReportTo.Sponsor, false, now.AddHours(-18), "SPONSOR-SAE-0007 (DEMO)"), "research", ct), "sponsor report");

        var tm = S<BrightPAS.Modules.Studies.TrialMedService>();
        Ok((await tm.ReceiveAsync(new(bowel, ["BP-1001", "BP-1002", "BP-1003"], "Low-volume preparation (DEMO)", "LOT-A12", _today.AddDays(180), 1, "Pharmacy trial cupboard"), "pharmacist", ct)).Errors, "kits");
        Ok((await tm.ReceiveAsync(new(bowel, ["BP-1004", "BP-1005", "BP-1006"], "Standard preparation (DEMO)", "LOT-B07", _today.AddDays(180), 1, "Pharmacy trial cupboard"), "pharmacist", ct)).Errors, "kits");
        var kits = await tm.KitsAsync(bowel, ct);
        Ok(await tm.DispenseAsync(kits.First(k => k.KitNumber == "BP-1001").Id, first, "pharmacist", ct), "dispense");
        Ok(await tm.DispenseAsync(kits.First(k => k.KitNumber == "BP-1004").Id, second, "pharmacist", ct), "dispense");

        var bio = S<BrightPAS.Modules.Studies.BiobankService>();
        Ok((await bio.CollectAsync(new(second, BrightPAS.Modules.Studies.SampleKind.Serum, 2m, "mL", now.AddHours(-26), true, "Freezer A (-80)", "R1", "B1", "A1", null), "research", ct)).Errors, "sample");
        Ok((await bio.CollectAsync(new(second, BrightPAS.Modules.Studies.SampleKind.Plasma, 2m, "mL", now.AddHours(-26), false, "Freezer A (-80)", "R1", "B1", "A2", null), "research", ct)).Errors, "sample");
        Ok((await bio.CollectAsync(new(first, BrightPAS.Modules.Studies.SampleKind.Stool, 5m, "g", now.AddHours(-30), false, "Freezer A (-80)", "R1", "B1", "A3", null), "research", ct)).Errors, "sample");

        var fin = S<BrightPAS.Modules.Studies.ResearchFinanceService>();
        Ok(await fin.SaveLineAsync(new(null, bowel, "Per participant fee", BrightPAS.Modules.Studies.BudgetKind.PerParticipant, 900m, 120, null), "research", ct), "budget");
        Ok(await fin.SaveLineAsync(new(null, bowel, "Study start-up (ethics, pharmacy set-up)", BrightPAS.Modules.Studies.BudgetKind.Fixed, 6500m, 1, null), "research", ct), "budget");
        Ok(await fin.SaveLineAsync(new(null, bowel, "Research nurse time", BrightPAS.Modules.Studies.BudgetKind.Fixed, 38000m, 1, "HRC project grant (DEMO)"), "research", ct), "budget");
        Ok(await fin.SaveLineAsync(new(null, bowel, "Hospital overhead", BrightPAS.Modules.Studies.BudgetKind.Overhead, 16000m, 1, null), "research", ct), "budget");
        Ok((await fin.InvoiceAsync(bowel, _today.AddDays(-30), _today, "research", ct)).Errors, "sponsor invoice");

        var rd = S<BrightPAS.Modules.Studies.ResearchDataService>();
        Ok(await rd.GrantAsync(new(bowel, "monitor", "Te Tauihu Gut Health Trust CRO (DEMO)", _today.AddDays(90)), "privacy", ct), "monitor grant");
        var (proj, pe) = await rd.RequestAsync(new("Colonoscopy numbers by age and region (DEMO)", "Plan recruitment for the next bowel study", "2026 EXP 30001", null), "research", ct);
        Ok(pe, "research project");
        Ok(await rd.DecideAsync(proj!.Value, true, _today.AddDays(180), "privacy", ct), "research project approval");
    }

    private async Task SafetyAsync(CancellationToken ct)
    {
        // Medicines reconciliation: one patient reconciled on admission (metformin held for fasting), one waiting.
        var mr = S<BrightPAS.Modules.Safety.MedRecService>();
        foreach (var (pi, med, dose, freq, src) in new[]
        {
            (70, "Metformin", "500 mg", "twice daily", BrightPAS.Modules.Safety.MedSource.Patient), (70, "Cilazapril", "2.5 mg", "daily", BrightPAS.Modules.Safety.MedSource.GeneralPractice),
            (70, "Atorvastatin", "40 mg", "at night", BrightPAS.Modules.Safety.MedSource.Pharmacy), (71, "Levothyroxine", "100 mcg", "daily", BrightPAS.Modules.Safety.MedSource.Patient),
            (71, "Omeprazole", "20 mg", "daily", BrightPAS.Modules.Safety.MedSource.Pharmacy),
        })
            Ok(await mr.SaveHomeMedAsync(new(null, P(pi).Id, med, dose, "oral", freq, src, _today.AddDays(-1), null), "nurse", ct), "home medicine");
        var home = await mr.HomeMedsAsync(P(70).Id, ct);
        Ok((await mr.CompleteAsync(new(P(70).Id, BrightPAS.Modules.Safety.RecStage.Admission, ["Patient", "GP practice"], null,
            home.Select(h => new BrightPAS.Modules.Safety.RecItemSubmit(h.Id, h.Medicine, null, h.Medicine == "Metformin" ? BrightPAS.Modules.Safety.RecDecision.Withhold : BrightPAS.Modules.Safety.RecDecision.Continue,
                h.Medicine == "Metformin" ? "Fasting for surgery – restart when eating" : null)).ToList()), "bkowalski", ct)).Errors, "reconciliation");

        // Safeguarding: two screens (one asked, one not – not alone), an open restraint event with a check, and one ended and debriefed.
        var sg = S<BrightPAS.Modules.Safety.SafeguardingService>();
        Ok((await sg.RecordAsync(new(P(72).Id, BrightPAS.Modules.Safety.ScreenKind.FamilyViolence, true, null, false, BrightPAS.Modules.Safety.RiskLevel.None, null, null), "nurse", ct)).Errors, "screen");
        Ok((await sg.RecordAsync(new(P(73).Id, BrightPAS.Modules.Safety.ScreenKind.FamilyViolence, false, BrightPAS.Modules.Safety.NotAskedReason.NotAlone, false, BrightPAS.Modules.Safety.RiskLevel.None, null, "Partner stayed – ask at the next visit."), "nurse", ct)).Errors, "screen");
        var rs = S<BrightPAS.Modules.Safety.RestraintService>();
        var (r1, re1) = await rs.StartAsync(new(P(74).Id, BrightPAS.Modules.Safety.RestraintKind.Physical, "Surgical ward", "Delirium after anaesthetic – pulling at the IV line", "Reassurance, low lighting, whānau at the bedside, line covered", "Dr Ben Hall"), "nurse", ct);
        Ok(re1, "restraint");
        Ok(await rs.CheckAsync(r1!.Value, new(true, true, true, "Settling"), "nurse", ct), "restraint check");
        var (r2, re2) = await rs.StartAsync(new(P(75).Id, BrightPAS.Modules.Safety.RestraintKind.Environmental, "Recovery", "Climbing out of bed after sedation", "One-to-one nursing, bed lowered", "Charge nurse"), "nurse2", ct);
        Ok(re2, "restraint");
        Ok(await rs.EndAsync(r2!.Value, new("Settled after 10 minutes", false), "nurse2", ct), "restraint end");
        Ok(await rs.DebriefAsync(r2.Value, "Patient did not remember; family told. Lower the bed earlier next time.", "nurse2", ct), "restraint debrief");

        // Clinical photos: a pressure injury photographed twice, getting smaller.
        var ph = S<BrightPAS.Modules.Safety.ClinicalPhotoService>();
        var (w, we) = await ph.SaveWoundAsync(new(null, P(76).Id, BrightPAS.Modules.Safety.PhotoKind.PressureInjury, "Sacrum", "Stage 2", _today.AddDays(-7), null), "nurse", ct);
        Ok(we, "wound");
        Ok((await ph.UploadAsync(new(P(76).Id, w, BrightPAS.Modules.Safety.PhotoKind.PressureInjury, "Sacrum", BrightPAS.Modules.Safety.PhotoConsent.Verbal, 32, 24, 3, "First photo"), DemoPng(96, 72), "nurse", ct)).Errors, "photo");
        Ok((await ph.UploadAsync(new(P(76).Id, w, BrightPAS.Modules.Safety.PhotoKind.PressureInjury, "Sacrum", BrightPAS.Modules.Safety.PhotoConsent.Verbal, 22, 16, 2, "Healing well"), DemoPng(72, 56), "nurse", ct)).Errors, "photo");

        // Theatre utilisation: two delay reasons on the most recent past list (times come from the theatre list itself).
        var th = S<BrightPAS.Modules.Theatre.TheatreDbContext>();
        var last = await th.Sessions.AsNoTracking().Where(x => x.Date < _today && !x.IsCancelled && x.Bookings.Any(b => b.TheatreIn != null)).OrderByDescending(x => x.Date).FirstOrDefaultAsync(ct);
        if (last is not null)
        {
            var tu = S<BrightPAS.Modules.Safety.TheatreUtilService>();
            Ok(await tu.RecordDelayAsync(new(last.Id, null, 12, BrightPAS.Modules.Safety.DelayReason.PatientNotReady, "Consent form not signed"), "nurse2", ct), "delay");
            Ok(await tu.RecordDelayAsync(new(last.Id, null, 8, BrightPAS.Modules.Safety.DelayReason.EquipmentOrTrays, "Tray from CSSD late"), "nurse2", ct), "delay");
        }
    }

    private async Task SmartAsync(CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        // AI assistant (built-in engine – no AI): a summary an anaesthetist accepted.
        var ai = S<BrightPAS.Modules.Smart.AiAssistantService>();
        var facts = await S<BrightPAS.Web.Integration.RecordDigest>().FactsAsync(P(66).Id, ct);
        var (ar, ae) = await ai.AskAsync(new(P(66).Id, BrightPAS.Modules.Smart.AssistKind.Summary, null), facts, [], "bkowalski", ct);
        Ok(ae, "AI summary");
        Ok(await ai.DecideAsync(ar!.Id, new(true, null, null), "bkowalski", ct), "AI decision");

        // Smart pumps: a demo drug library (illustrative limits – load your own), four pumps and two infusions.
        var pu = S<BrightPAS.Modules.Smart.PumpService>();
        foreach (var d in new BrightPAS.Modules.Smart.DrugEdit[]
        {
            new(null, "Noradrenaline (DEMO)", "ICU", 80m, "4 mg in 50 mL", BrightPAS.Modules.Smart.DoseUnit.McgPerKgPerMin, 0.02m, 0.5m, 0.01m, 1m, true),
            new(null, "Insulin (DEMO)", "ICU", 1m, "50 units in 50 mL", BrightPAS.Modules.Smart.DoseUnit.UnitsPerHour, 0.5m, 10m, 0.1m, 20m, true),
            new(null, "Heparin (DEMO)", "Surgical ward", 500m, "25,000 units in 50 mL", BrightPAS.Modules.Smart.DoseUnit.UnitsPerHour, 500m, 2000m, 100m, 2500m, true),
            new(null, "Propofol 1% (DEMO)", "Theatre", 10m, "10 mg/mL", BrightPAS.Modules.Smart.DoseUnit.MgPerKgPerHour, 1m, 6m, 0.5m, 12m, true),
            new(null, "Sodium chloride 0.9% (DEMO)", "Surgical ward", 1m, "1000 mL bag", BrightPAS.Modules.Smart.DoseUnit.MlPerHour, 10m, 250m, 1m, 999m, true),
        })
            Ok(await pu.SaveDrugAsync(d, "pharmacist", ct), "pump drug");
        foreach (var (serial, ward, bed) in new[] { ("PUMP-001", "ICU", "Bed 1"), ("PUMP-002", "ICU", "Bed 2"), ("PUMP-003", "Surgical ward", "Bed 4"), ("PUMP-004", "Recovery", "Bay 2") })
            Ok(await pu.SavePumpAsync(new(null, serial, "Demo smart pump", ward, bed, true), "pharmacist", ct), "pump");

        // Alarm routing rules (set up before the pump events so a rate difference raises an alarm).
        var al = S<BrightPAS.Modules.Smart.AlarmService>();
        foreach (var r in new BrightPAS.Modules.Smart.AlarmRuleEdit[]
        {
            new(null, "Emergency calls", BrightPAS.Modules.Smart.AlarmSource.NurseCall, "Emergency", null, BrightPAS.Modules.Smart.AlarmPriority.High, "Nurse", "Anaesthetist", "user:roster", 30, true),
            new(null, "All nurse calls", BrightPAS.Modules.Smart.AlarmSource.NurseCall, null, null, BrightPAS.Modules.Smart.AlarmPriority.Medium, "Nurse", "user:roster", null, 120, true),
            new(null, "Pump alarms", BrightPAS.Modules.Smart.AlarmSource.Pump, null, null, BrightPAS.Modules.Smart.AlarmPriority.High, "Nurse", "Anaesthetist", null, 60, true),
            new(null, "ICU monitors", BrightPAS.Modules.Smart.AlarmSource.Monitor, null, "ICU", BrightPAS.Modules.Smart.AlarmPriority.High, "Nurse", "Anaesthetist", null, 45, true),
        })
            Ok(await al.SaveRuleAsync(r, "admin", ct), "alarm rule");

        var lib = await pu.LibraryAsync(false, ct);
        var nor = lib.Single(d => d.Drug.StartsWith("Noradrenaline", StringComparison.Ordinal));
        var ins = lib.Single(d => d.Drug.StartsWith("Insulin", StringComparison.Ordinal));
        var (o1, oe1) = await pu.OrderAsync(new(P(66).Id, nor.Id, 0.1m, 70m, 50m, "ICU", null, null), "bkowalski", ct);
        Ok(oe1, "pump order");
        Ok((await pu.SendAsync(o1!.Id, "PUMP-001", "nurse", ct)).Errors, "pump send");
        var t0 = now.AddMinutes(-50).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture);
        var t1 = now.AddMinutes(-20).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture);
        Ok((await pu.ImportEventsAsync($"serial,time,event,rate,volume,message\nPUMP-001,{t0},start,5.25,0,\nPUMP-001,{t1},rate,6.5,3.1,Rate changed at the pump", "integration", ct)).Errors, "pump events");
        Ok((await pu.OrderAsync(new(P(67).Id, ins.Id, 2m, null, 50m, "ICU", null, null), "fgrant", ct)).Errors, "pump order");

        // Alarms: an ICU monitor alarm that was answered and an open nurse call.
        var (m1, me1) = await al.RaiseAsync(new(BrightPAS.Modules.Smart.AlarmSource.Monitor, "SpO2 low", "ICU", "Bed 2", P(67).Id, "MON-ICU-2", "SpO2 88%", null), "integration", ct);
        Ok(me1, "alarm");
        Ok(await al.AckAsync(m1!.Id, "nurse", ct), "alarm ack");
        Ok((await al.RaiseAsync(new(BrightPAS.Modules.Smart.AlarmSource.NurseCall, "Call", "Surgical ward", "Bed 6", P(68).Id, null, "Patient call bell", null), "integration", ct)).Errors, "alarm");

        // Dispensing cabinets: a ward cabinet, a recovery cabinet and the pharmacy robot.
        var cb = S<BrightPAS.Modules.Smart.CabinetService>();
        Ok(await cb.SaveCabinetAsync(new(null, "SURG-1", "Surgical ward", BrightPAS.Modules.Smart.CabinetVendor.Omnicell, false, true), "pharmacist", ct), "cabinet");
        Ok(await cb.SaveCabinetAsync(new(null, "REC-1", "Recovery", BrightPAS.Modules.Smart.CabinetVendor.Pyxis, false, true), "pharmacist", ct), "cabinet");
        Ok(await cb.SaveCabinetAsync(new(null, "PHARM-ROBOT", "Pharmacy", BrightPAS.Modules.Smart.CabinetVendor.Swisslog, true, true), "pharmacist", ct), "cabinet");
        var cabs = await cb.CabinetsAsync(ct);
        var surg = cabs.Single(c => c.Name == "SURG-1"); var rec = cabs.Single(c => c.Name == "REC-1");
        foreach (var (cab, pocket, med, controlled, par, stock) in new[]
        {
            (surg.Id, "A1", "Morphine 10 mg/mL injection", true, 10, 10), (surg.Id, "A2", "Oxycodone 5 mg capsule", true, 20, 20), (surg.Id, "B1", "Paracetamol 500 mg tablet", false, 50, 30),
            (surg.Id, "B2", "Ondansetron 4 mg tablet", false, 20, 8), (surg.Id, "C1", "Cefazolin 1 g injection", false, 10, 10), (rec.Id, "A1", "Fentanyl 100 mcg/2 mL injection", true, 10, 10),
        })
            Ok(await cb.SavePocketAsync(new(null, cab, pocket, med, controlled, par, stock), "pharmacist", ct), "cabinet pocket");
        var sp = await cb.PocketsAsync(surg.Id, ct);
        var morphine = sp.Single(p => p.Pocket == "A1"); var oxy = sp.Single(p => p.Pocket == "A2");
        using (DemoClock.At(now.AddHours(-3)))
        {
            Ok((await cb.RecordAsync(new(morphine.Id, BrightPAS.Modules.Smart.CabinetAction.Remove, 1, P(68).Id, true, "Severe pain after surgery; order not yet checked by pharmacy", null, null), "nurse", null, null, ct)).Errors, "cabinet override");
            Ok((await cb.RecordAsync(new(morphine.Id, BrightPAS.Modules.Smart.CabinetAction.Waste, 1, P(68).Id, false, null, "nurse2", null), "nurse", null, null, ct)).Errors, "cabinet waste");
            Ok((await cb.RecordAsync(new(oxy.Id, BrightPAS.Modules.Smart.CabinetAction.Count, 0, null, false, null, null, 19), "nurse2", null, null, ct)).Errors, "cabinet count");
        }
    }

    private async Task EquityAsync(CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var today = NzTime.Today(_clock);

        // Eligibility: a citizen, a work visa running out soon, and two non-resident accounts.
        var el = S<BrightPAS.Modules.Equity.EligibilityService>();
        Ok((await el.CheckAsync(new(P(54).Id, BrightPAS.Modules.Equity.EligibilityBasis.Citizen, "NZ passport", "LA123456", null, false, false, null), "reception", ct)).Errors, "eligibility");
        Ok((await el.CheckAsync(new(P(55).Id, BrightPAS.Modules.Equity.EligibilityBasis.WorkVisaTwoYears, "Work visa label in passport", "WV998877", today.AddDays(20), true, false, null), "reception", ct)).Errors, "eligibility");
        var (a1, ea1) = await el.OpenAccountAsync(new(P(56).Id, "Knee arthroscopy", "Germany", "Allianz Travel (DEMO)", "AZ-55102", "claims@example.invalid", 6800, 3400, false, "Tourist, injured skiing – not an ACC-covered treatment plan."), "finance", ct);
        Ok(ea1, "non-resident account");
        var (a2, ea2) = await el.OpenAccountAsync(new(P(57).Id, "Colonoscopy", "United States", "Travel Guard (DEMO)", "TG-7781", null, 2900, 0, false, null), "finance", ct);
        Ok(ea2, "non-resident account");
        Ok(await el.StepAsync(a2!.Id, new("guarantee", null, "GOP-2026-114"), "finance", ct), "guarantee");

        // Equity: whānau, iwi and ethnicity confirmed.
        var eq = S<BrightPAS.Modules.Equity.EquityService>();
        var w = P(58);
        Ok((await eq.AddWhanauAsync(new(w.Id, "Moana Te Rangi", "Aunty", BrightPAS.Modules.Equity.WhanauRole.SupportPerson, "021 555 0181", null, "Ngāti Kahungunu", true, "Comes to all appointments."), "reception", ct)).Errors, "whānau");
        Ok((await eq.AddWhanauAsync(new(w.Id, "Matiu Te Rangi", "Koro", BrightPAS.Modules.Equity.WhanauRole.Kaumatua, "06 555 0182", null, "Ngāti Kahungunu", false, "Please include in big decisions."), "reception", ct)).Errors, "whānau");
        Ok(await eq.SetIwiAsync(w.Id, [new("Ngāti Kahungunu", null, null)], "reception", ct), "iwi");
        Ok(await eq.ReviewEthnicityAsync(w.Id, true, "In person", "reception", ct), "ethnicity review");
        Ok((await eq.AddWhanauAsync(new(P(59).Id, "Sina Faleolo", "Daughter", BrightPAS.Modules.Equity.WhanauRole.Interpreter, "022 555 0190", null, null, true, "Interprets Samoan."), "reception", ct)).Errors, "whānau");

        // Australian billing: demo Prescribed List items (not official), a use in theatre, fund claims and a PBS dispense.
        var au = S<BrightPAS.Modules.Equity.AuBillingService>();
        foreach (var (code, name, sponsor, grp, benefit) in new[] { ("DEMO001", "Knee prosthesis – total, cemented (DEMO)", "Demo Ortho Pty Ltd", "Hip and knee", 4250.00m), ("DEMO002", "Hernia mesh – lightweight (DEMO)", "Demo Surgical", "General", 210.00m),
            ("DEMO003", "Suture anchor (DEMO)", "Demo Ortho Pty Ltd", "Arthroscopy", 395.00m), ("DEMO004", "Intraocular lens – monofocal (DEMO)", "Demo Vision", "Ophthalmic", 300.00m) })
            Ok(await au.AddItemAsync(new(code, name, sponsor, grp, benefit), true, ct), "prescribed list item");
        var lens = (await au.ItemsAsync("DEMO004", ct)).Single();
        Ok((await au.RecordUseAsync(new(P(60).Id, lens.Id, 1, "IOL-55821", "Dr Sarah Chen", today), "nurse2", ct)).Errors, "prescribed list use");
        var (c1, ec1) = await au.NewClaimAsync(new(P(61).Id, BrightPAS.Modules.Equity.FundTerminal.Hicaps, "HCF (DEMO)", "40512345", "01", "104", 180m), "reception", ct);
        Ok(ec1, "fund claim");
        Ok(await au.AnswerAsync(c1!.Id, new(true, 132.50m, "00", "Approved", "HC-7781"), "reception", ct), "fund answer");
        Ok((await au.NewClaimAsync(new(P(62).Id, BrightPAS.Modules.Equity.FundTerminal.Tyro, "Bupa (DEMO)", "99012345", "02", "105", 95m), "reception", ct)).Errors, "fund claim");
        Ok((await au.DispenseAsync(new(P(63).Id, "1234X", "Paracetamol 500 mg tablets (DEMO item)", 100, 0, false, false, 14.20m), "pharmacist", ct)).Errors, "PBS");

        // Ward audits: a hand hygiene audit and an environment audit with a follow-up action, done this morning (or yesterday).
        var wa = S<BrightPAS.Modules.Equity.WardAuditService>();
        using (DemoClock.At(now.AddHours(-20)))
        {
            var (hh, eh) = await wa.StartAsync("handhygiene", "Surgical ward", "nurse", ct);
            Ok(eh, "audit");
            Ok(await wa.FinishAsync(hh!.Id, null, [new(1, BrightPAS.Modules.Equity.HhRole.Nurse, BrightPAS.Modules.Equity.HhAction.Rub, false), new(2, BrightPAS.Modules.Equity.HhRole.Nurse, BrightPAS.Modules.Equity.HhAction.Rub, true),
                new(4, BrightPAS.Modules.Equity.HhRole.Doctor, BrightPAS.Modules.Equity.HhAction.Missed, false), new(5, BrightPAS.Modules.Equity.HhRole.HealthcareAssistant, BrightPAS.Modules.Equity.HhAction.Wash, false),
                new(1, BrightPAS.Modules.Equity.HhRole.Doctor, BrightPAS.Modules.Equity.HhAction.Rub, false)], null, "Good overall; one missed moment 4.", "nurse", ct), "audit");
            var (env, ee) = await wa.StartAsync("environment", "Medical ward", "quality", ct);
            Ok(ee, "audit");
            var keys = BrightPAS.Modules.Equity.AuditCatalogue.Find("environment")!.Questions.Select(q => q.Key).ToList();
            Ok(await wa.FinishAsync(env!.Id, keys.Select(k => new BrightPAS.Modules.Equity.ResponseEdit(k, k == "sharps" ? BrightPAS.Modules.Equity.AuditAnswer.No : BrightPAS.Modules.Equity.AuditAnswer.Yes, k == "sharps" ? "Bin in bay 2 over the line" : null)).ToList(),
                null, [new("Replace the sharps bin in bay 2 and remind staff of the fill line", "Charge nurse, Medical ward", today.AddDays(7))], null, "quality", ct), "audit");
        }

        // Visitors: rules for both wards (the surgical ward has the demo norovirus outbreak open), two visitors in now.
        var vis = S<BrightPAS.Modules.Equity.VisitorService>();
        Ok(await vis.SaveRuleAsync(new("Surgical ward", new TimeOnly(10, 0), new TimeOnly(20, 0), 2, 20, 1, false, true, "Norovirus outbreak: one visitor per patient."), "quality", ct), "visit rule");
        Ok(await vis.SaveRuleAsync(new("Medical ward", new TimeOnly(8, 0), new TimeOnly(20, 0), 2, 30, 1, false, true, null), "quality", ct), "visit rule");
        var visitAt = NzTime.FromLocal(today, new TimeOnly(11, 0));
        if (visitAt > now) visitAt = visitAt.AddDays(-1);
        using (DemoClock.At(visitAt))
        {
            var v = P(64);
            Ok((await vis.SignInAsync(new("Medical ward", v.Id, "Wiremu Parata", "021 555 0164", "Son", false, false, null), "reception", ct)).Errors, "visitor");
            Ok((await vis.SignInAsync(new("Medical ward", v.Id, "Rangi Parata", "021 555 0165", "Wife", false, false, null), "reception", ct)).Errors, "visitor");
            Ok((await vis.SignInAsync(new("Medical ward", v.Id, "Jack Smith", "021 555 0166", "Friend", true, false, null), "reception", ct)).Errors, "visitor (refused, unwell)");
        }

        // Staff health: flu vaccinations (one due soon), fit tests (one failed) and a needlestick with its first follow-up done.
        var sh = S<BrightPAS.Modules.Equity.StaffHealthService>();
        Ok((await sh.AddVaccinationAsync(new("nurse", "Hana Ruawai RN", BrightPAS.Modules.Equity.Vaccine.Influenza, null, today.AddMonths(-11).AddDays(-20), false, false, null, "Given on site", null), "occhealth", ct)).Errors, "vaccination");
        Ok((await sh.AddVaccinationAsync(new("nurse", "Hana Ruawai RN", BrightPAS.Modules.Equity.Vaccine.HepatitisB, "Course complete", null, true, false, null, "Anti-HBs above 10", null), "occhealth", ct)).Errors, "vaccination");
        Ok((await sh.AddVaccinationAsync(new("nurse2", "Claire Bishop RN", BrightPAS.Modules.Equity.Vaccine.Influenza, null, today.AddMonths(-2), false, false, null, "Given on site", null), "occhealth", ct)).Errors, "vaccination");
        Ok((await sh.AddFitTestAsync(new("nurse", "Hana Ruawai RN", "3M 1870+ (DEMO)", "Regular", "Qualitative", BrightPAS.Modules.Equity.FitResult.Pass, null, today.AddMonths(-6)), "occhealth", ct)).Errors, "fit test");
        Ok((await sh.AddFitTestAsync(new("nurse2", "Claire Bishop RN", "3M 1870+ (DEMO)", "Regular", "Qualitative", BrightPAS.Modules.Equity.FitResult.Fail, null, today.AddDays(-3)), "occhealth", ct)).Errors, "fit test");
        var (x, ex) = await sh.ReportExposureAsync(new("nurse2", "Claire Bishop RN", now.AddDays(-10), BrightPAS.Modules.Equity.ExposureKind.Needlestick, "Theatre 2", "Hollow-bore needle after local anaesthetic, through glove.", P(65).Id, true, true, "DEMO-ACC-1"), "nurse2", ct);
        Ok(ex, "exposure");
        var first = (await sh.RecordAsync("nurse2", ct)).FollowUps.OrderBy(f => f.DueOn).First();
        Ok(await sh.FollowUpDoneAsync(first.Id, "Baseline bloods taken (staff and source, with consent)", "occhealth", ct), "follow-up");
    }

    private async Task EngagementAsync(CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var docs = S<DocumentService>();
        var lh = new Pdf.LetterheadData("Tasman Day Surgery (DEMO)", "1 Demonstration Way, Richmond", "03 555 0100", null);
        async Task<PatientDocument> Doc(Patient p, string title, string body, DocumentCategory cat)
        {
            var pdf = Pdf.PdfReports.Letter(lh, new Pdf.LetterData($"DEMO-{title.Length}{p.Mrn}", $"{p.GivenNames} {p.FamilyName}", null, title, body, now, false, "Tasman Day Surgery"), null);
            return Must((await docs.AddAsync(new NewPatientDocument(p.Id, null, cat, title, "document.pdf", Convert.ToBase64String(pdf), DocumentSource.Upload), "reception", ct: ct)).Document,
                [], "engagement document");
        }
        var sig = Convert.ToBase64String(Pdf.BarcodePng.Code128("SIGNATURE"));

        // E-signature: an agreement signed in person (patient + witness) with its signed copy, and one waiting for the patient's link.
        var es = S<BrightPAS.Modules.Engagement.ESignService>();
        var p1 = P(40);
        var d1 = await Doc(p1, "Agreement to treatment and fees", "I agree to the planned procedure and understand the estimate of fees given to me.\n\nI understand I can ask questions at any time.", DocumentCategory.Consent);
        var (r1, _, e1) = await es.CreateAsync(new(p1.Id, d1.Id, null, [new($"{p1.GivenNames} {p1.FamilyName}", BrightPAS.Modules.Engagement.SignerRole.Patient, BrightPAS.Modules.Engagement.SignVia.InPerson),
            new("Rachel Moana (nurse)", BrightPAS.Modules.Engagement.SignerRole.Witness, BrightPAS.Modules.Engagement.SignVia.InPerson)]), "reception", ct);
        Ok(e1, "signing request");
        foreach (var signer in await es.SignersAsync(r1!.Id, ct))
            Ok((await es.SignAsync(signer.Id, new(signer.Name, sig, true), "reception", "DEMO-PC", ct)).Error, "signature");
        Ok(await BrightPAS.Web.Api.EngagementEndpoints.FinishSigningAsync(sp, r1.Id, "reception"), "signed copy");
        var p2 = P(41);
        var d2 = await Doc(p2, "Photography consent", "I agree to clinical photographs being taken for my record.", DocumentCategory.Consent);
        Ok((await es.CreateAsync(new(p2.Id, d2.Id, null, [new($"{p2.GivenNames} {p2.FamilyName}", BrightPAS.Modules.Engagement.SignerRole.Patient, BrightPAS.Modules.Engagement.SignVia.Portal)]), "reception", ct)).Errors, "signing request");

        // Contact centre: calls today (one call-back overdue), a chat answered and one waiting, a draft campaign.
        var cc = S<BrightPAS.Modules.Engagement.ContactCentreService>();
        using (DemoClock.At(now.AddHours(-3)))
            Ok((await cc.LogCallAsync(new(BrightPAS.Modules.Engagement.CallDirection.Inbound, P(42).Id, $"{P(42).GivenNames} {P(42).FamilyName}", P(42).MobilePhone, BrightPAS.Modules.Engagement.CallReason.Booking, "Asked about parking and arrival time.", false, null, null, 180), "reception", ct)).Errors, "call");
        using (DemoClock.At(now.AddHours(-2)))
            Ok((await cc.LogCallAsync(new(BrightPAS.Modules.Engagement.CallDirection.Inbound, P(43).Id, "Daughter of the patient", "021 555 0199", BrightPAS.Modules.Engagement.CallReason.Results, "Wants to know if the biopsy result is back. Nurse to call back.", true, now.AddHours(-1), "nurse", 240), "reception", ct)).Errors, "call");
        using (DemoClock.At(now.AddHours(-1)))
            Ok((await cc.LogCallAsync(new(BrightPAS.Modules.Engagement.CallDirection.Outbound, P(44).Id, $"{P(44).GivenNames} {P(44).FamilyName}", P(44).MobilePhone, BrightPAS.Modules.Engagement.CallReason.Billing, "Explained the insurer's part of the estimate.", false, null, null, 300), "finance", ct)).Errors, "call");
        BrightPAS.Modules.Engagement.ChatThread? chat;
        using (DemoClock.At(now.AddMinutes(-50)))
        {
            var (t, e) = await cc.PatientWriteAsync(P(45).Id, "Patient", null, "Fasting", "Can I have a cup of tea before my colonoscopy tomorrow morning?", ct);
            Ok(e, "chat"); chat = t!;
        }
        using (DemoClock.At(now.AddMinutes(-45)))
            Ok(await cc.StaffWriteAsync(chat.Id, "Clear fluids are fine until 2 hours before your arrival time – black tea with no milk is OK.", "nurse", "Rachel Moana (nurse)", ct), "chat reply");
        using (DemoClock.At(now.AddMinutes(-10)))
            Ok((await cc.PatientWriteAsync(P(46).Id, "Patient", null, "Invoice", "I think I was charged twice for my appointment – can someone check?", ct)).Error, "chat");
        var targets = new[] { P(47), P(48), P(49) }.Select(p => new BrightPAS.Modules.Engagement.CampaignTargetRow(p.Id, $"{p.GivenNames} {p.FamilyName}", p.MobilePhone, p.Email, false)).ToList();
        Ok((await cc.CreateCampaignAsync(new("Flu vaccination clinic", BrightPAS.Modules.Engagement.CampaignChannel.Sms, "Kia ora {name}, flu vaccinations are available at Tasman Day Surgery this month. Phone 03 555 0100 to book. Reply STOP to opt out.", "3 chosen patients", null, [.. targets.Select(t => t.PatientId)]), targets, "admin", ct)).Errors, "campaign");

        // Family and carer access: a daughter with appointments, results and messages for her father.
        Ok((await S<BrightPAS.Modules.Engagement.ProxyService>().GrantAsync(new(P(50).Id, "Mere Ngata", "Daughter", "021 555 0123", null, BrightPAS.Modules.Engagement.ProxyAuthority.PatientConsent,
            "Patient signed the family access form at reception", [BrightPAS.Modules.Engagement.ProxyScopes.Appointments, BrightPAS.Modules.Engagement.ProxyScopes.Results, BrightPAS.Modules.Engagement.ProxyScopes.Messages], _today.AddMonths(6)), "reception", ct)).Errors, "proxy access");

        // Medical certificates: off work after surgery (shared to the portal) and fit to return.
        var mc = S<BrightPAS.Modules.Engagement.MedCertService>();
        Ok((await mc.IssueAsync(new(P(51).Id, BrightPAS.Modules.Engagement.CertKind.UnfitForWork, _today, _today.AddDays(6), "Recovery after day surgery", false, null, null, "Dr Hamish Reid", "11DEM", true), "hreid", ct)).Errors, "medical certificate");
        Ok((await mc.IssueAsync(new(P(52).Id, BrightPAS.Modules.Engagement.CertKind.FitToReturn, _today.AddDays(1), _today.AddDays(1), "Recovered after hernia repair", false, null, null, "Dr Hamish Reid", "11DEM", false), "hreid", ct)).Errors, "medical certificate");

        // Record requests: an ACC request with the patient's consent, documents chosen, waiting for the privacy officer's check.
        var rr = S<BrightPAS.Modules.Engagement.RecordRequestService>();
        var p3 = P(53);
        var d3 = await Doc(p3, "Operation note", "Arthroscopy of the right knee. Findings: medial meniscal tear. Procedure: partial meniscectomy.", DocumentCategory.Clinical);
        var req = Got(await rr.CreateAsync(new(p3.Id, BrightPAS.Modules.Engagement.RequesterType.Acc, "ACC claims team", "ACC", "claims@demo.acc.example", BrightPAS.Modules.Engagement.RequestAuthority.PatientConsent, "ACC45 signed", "Operation note and discharge summary for the knee injury claim.", _today.AddDays(-3), 0m), "reception", ct), "record request");
        Ok(await rr.SetItemsAsync(req.Id, [new(d3.Id, true, null, null)], "reception", ct), "record request documents");
    }

    /// <summary>0.79.0: security lessons done by some staff, a practice phishing run, a report, an alert, starter courses, helpdesk tickets, a checked migration file and finance codes.</summary>
    private async Task AdoptionAsync(CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var aw = S<BrightPAS.Modules.Adoption.AwarenessService>();
        int[] Right(BrightPAS.Modules.Adoption.Lesson l) => [.. l.Questions.Select(q => q.Answer)];
        foreach (var (user, done, daysAgo) in new[] { ("admin", 7, 20), ("privacy", 7, 40), ("reception", 3, 10), ("nurse", 5, 400), ("finance", 7, 5) })
            foreach (var l in BrightPAS.Modules.Adoption.AwarenessContent.Lessons.Take(done))
                using (DemoClock.At(now.AddDays(-daysAgo)))
                    Ok((await aw.SubmitAsync(user, l.Key, Right(l), ct)).Error, "security lesson");
        var links = S<BrightPAS.Web.Integration.AdoptionLinks>();
        var staff = (await links.StaffAsync(null, ct)).Where(s => s.UserName is "reception" or "nurse" or "finance" or "scientist" or "pharmacist").ToList();
        BrightPAS.Modules.Adoption.AwCampaign? run;
        using (DemoClock.At(now.AddDays(-6)))
        {
            var (c, e) = await aw.CreateCampaignAsync("November practice – parcel delivery", "parcel", "Demo staff", staff, "privacy", ct);
            Ok(e, "practice phishing");
            run = c!;
            await aw.MarkSentAsync(run.Id, [.. run.Targets.Select(t => t.Id)], "privacy", ct);
        }
        var nurseT = run.Targets.Single(t => t.UserName == "nurse");
        using (DemoClock.At(now.AddDays(-6).AddHours(2))) await aw.OpenedAsync(nurseT.Token, "nurse", ct);
        var finT = run.Targets.Single(t => t.UserName == "finance");
        using (DemoClock.At(now.AddDays(-6).AddHours(1)))
            Ok((await aw.ReportAsync(new(BrightPAS.Modules.Adoption.ReportKind.Email, "Parcel email asking for a delivery fee.", finT.Code), "finance", ct)).Error, "practice report");
        using (DemoClock.At(now.AddDays(-2)))
            Ok((await aw.ReportAsync(new(BrightPAS.Modules.Adoption.ReportKind.Phone, "Caller said they were from IT and asked for my sign-in code. I hung up.", null), "reception", ct)).Error, "suspicious call");
        using (DemoClock.At(now.AddHours(-5)))
            await aw.AddAlertsAsync([new("scientist", "Many records opened", "212 patient records opened in an hour (alert level 150). Demo alert.", 212)], ct);

        var lms = S<BrightPAS.Modules.Adoption.TrainingService>();
        using (DemoClock.At(now.AddDays(-30))) await lms.StarterAsync("quality", ct);
        var courses = await lms.CoursesAsync(true, ct);
        foreach (var (user, n) in new[] { ("admin", 3), ("reception", 2), ("nurse", 1) })
            foreach (var c in courses.Take(n))
                using (DemoClock.At(now.AddDays(-12)))
                    Ok((await lms.SubmitAsync(c.Id, user, [.. BrightPAS.Modules.Adoption.Quiz.Parse(c.QuestionsJson).Select(q => q.Answer)], ct)).Error, "course");

        // 0.80.0 training suite: tutorials done, a passed ability test with a certificate (reception) and one not yet passed (nurse).
        var suite = S<BrightPAS.Modules.Adoption.TrainingSuiteService>();
        var adoptLinks = S<BrightPAS.Web.Integration.AdoptionLinks>();
        foreach (var (user, key, mode) in new[] { ("reception", "getting-around", BrightPAS.Modules.Adoption.TutorialMode.Watch), ("reception", "getting-around", BrightPAS.Modules.Adoption.TutorialMode.Guided), ("reception", "find-patient", BrightPAS.Modules.Adoption.TutorialMode.Practice), ("nurse", "getting-around", BrightPAS.Modules.Adoption.TutorialMode.Watch), ("nurse", "find-patient", BrightPAS.Modules.Adoption.TutorialMode.Guided) })
            using (DemoClock.At(now.AddDays(-9)))
                Ok(await suite.RecordRunAsync(user, key, new(mode, BrightPAS.Modules.Adoption.TrainingCatalogue.Tutorial(key)!.Steps.Count, null), ct), "tutorial run");
        foreach (var (user, test, pass) in new[] { ("reception", "FRONT-DESK", true), ("nurse", "BASICS", false) })
        {
            var def = BrightPAS.Modules.Adoption.TrainingCatalogue.Test(test)!;
            using (DemoClock.At(now.AddDays(-8)))
            {
                var (att, tasks, err) = await suite.StartTestAsync(user, user == "reception" ? "Kiri Walker" : "Hana Ruawai RN", test, await adoptLinks.RolesOfAsync(user, ct), adoptLinks.Licensed, ct);
                Ok(err, "ability test start");
                foreach (var k in tasks.Take(pass ? tasks.Count : 1))
                    Ok(await suite.RecordRunAsync(user, k, new(BrightPAS.Modules.Adoption.TutorialMode.Test, BrightPAS.Modules.Adoption.TrainingCatalogue.Tutorial(k)!.Steps.Count, att!.Id), ct), "test task");
                Ok((await suite.FinishTestAsync(att!.Id, user, [.. def.Questions.Select(q => pass ? q.Answer : 0)], adoptLinks.Licensed, ct)).Error, "ability test finish");
            }
        }

        var hd = S<BrightPAS.Modules.Adoption.HelpdeskService>();
        using (DemoClock.At(now.AddDays(-3)))
        {
            var (t1, e1) = await hd.RaiseAsync(new("Label printer in pre-op prints blank labels", "Started this morning; other printers fine.", BrightPAS.Modules.Adoption.TicketCategory.Fault, BrightPAS.Modules.Adoption.TicketPriority.High, "BrightPAS demo, /patients"), "nurse", ct);
            Ok(e1, "ticket");
            Ok(await hd.NoteAsync(t1!.Id, "New ribbon fitted – please try again.", false, "admin", ct), "ticket note");
            Ok(await hd.UpdateAsync(t1.Id, new(BrightPAS.Modules.Adoption.TicketStatus.Resolved, BrightPAS.Modules.Adoption.TicketPriority.High, "admin", "Ribbon replaced."), "admin", ct), "ticket resolved");
        }
        using (DemoClock.At(now.AddHours(-20)))
            Ok((await hd.RaiseAsync(new("How do I add a second insurer to an invoice?", null, BrightPAS.Modules.Adoption.TicketCategory.Question, BrightPAS.Modules.Adoption.TicketPriority.Normal, null), "finance", ct)).Error, "ticket");
        using (DemoClock.At(now.AddHours(-1)))
            Ok((await hd.RaiseAsync(new("New starter needs a sign-in", "Sam Brown starts Monday in reception.", BrightPAS.Modules.Adoption.TicketCategory.Access, BrightPAS.Modules.Adoption.TicketPriority.Normal, null), "reception", ct)).Error, "ticket");

        var csv = BrightPAS.Modules.Adoption.MigrationService.Template
            + $"Demo-Migrate,Alice,1975-03-14,F,,021 555 0101,,,,,,Nelson,7010,OLD-001\r\nDemo-Migrate,Bruno,1982-11-02,M,,,,,,,,Richmond,7020,OLD-002\r\nDemo-Migrate,Carla,not a date,F,,,,,,,,,,OLD-003\r\n";
        using (DemoClock.At(now.AddDays(-1)))
            Ok((await S<BrightPAS.Modules.Adoption.MigrationService>().CheckAsync("old-system-patients.csv", csv, "admin", ct)).Error, "migration check");

        Ok(await S<BrightPAS.Modules.Adoption.ErpService>().SaveSettingsAsync(new(BrightPAS.Modules.Adoption.ErpSystem.Generic, "TDS", "NZD", "1200", "4000", "2200", "1000", "THEATRE", "BrightPAS", "Regular"), "finance", ct), "finance codes");
    }

    private async Task PerformanceAsync(CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var today = NzTime.Today(_clock);
        using (DemoClock.At(now.AddHours(-3)))
            await S<BrightPAS.Modules.Performance.DataQualityService>().RunAsync(S<BrightPAS.Modules.Insight.IReportData>(), today.AddDays(-30), today, "quality", ct);
        var links = S<BrightPAS.Web.Integration.PerformanceLinks>();
        var keys = links.Indicators.Select(i => i.Key).ToList();
        var from = today.AddDays(-90).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var to = today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        using (DemoClock.At(now.AddDays(-1)))
        {
            var r = await S<BrightPAS.Modules.Performance.BenchmarkService>().ImportAsync(
                $"dosc,Demo peer day-surgery units,{from},{to},2.5,lower,Demo figures – not real\nssc,Demo peer day-surgery units,{from},{to},98,higher,Demo figures – not real\n"
                + $"transfer,Demo peer day-surgery units,{from},{to},0.8,lower,Demo figures – not real\ncir,Demo national endoscopy,{from},{to},95,higher,Demo figures – not real", keys, "quality", true, ct);
            Ok(r.Errors, "benchmarks");
        }
        var cost = S<BrightPAS.Modules.Performance.CostingService>();
        using (DemoClock.At(now.AddDays(-2)))
        {
            foreach (var (code, name, driver, rate, pool) in new[]
            {
                ("THMIN", "Theatre minute (staff and room)", BrightPAS.Modules.Performance.CostDriver.TheatreMinute, 28m, "Theatre"),
                ("THCASE", "Theatre case (consumables, sterile services)", BrightPAS.Modules.Performance.CostDriver.TheatreCase, 420m, "Theatre"),
                ("BEDDAY", "Ward bed-day", BrightPAS.Modules.Performance.CostDriver.BedDay, 1150m, "Wards"),
                ("ADMIT", "Admission (admin, pharmacy, cleaning)", BrightPAS.Modules.Performance.CostDriver.Admission, 260m, "Wards"),
                ("EDVISIT", "ED attendance", BrightPAS.Modules.Performance.CostDriver.EdAttendance, 380m, "Emergency"),
                ("EDHOUR", "ED hour", BrightPAS.Modules.Performance.CostDriver.EdHour, 95m, "Emergency"),
            })
                Ok(await cost.SaveRateAsync(new(null, code, name, driver, rate, pool, true), "finance", ct), "cost rate");
        }
        using (DemoClock.At(now.AddHours(-2)))
            await cost.RunAsync(today.AddDays(-30), today, await links.CostEventsAsync(today.AddDays(-30), today, ct), "finance", ct);
        var reg = S<BrightPAS.Modules.Performance.RegistryService>();
        using (DemoClock.At(now.AddHours(-1)))
        {
            await reg.FindAsync(await links.RegistryCasesAsync(today.AddDays(-60), today, ct), "nurse", ct);
            var hl = await reg.ListAsync("HERNIA", ct);
            if (hl.Count > 0)
                Got(await reg.SaveAsync(hl[0].Id, new() { ["type"] = "Inguinal", ["approach"] = "Laparoscopic", ["mesh"] = "Yes", ["recurrent"] = "No" }, "nurse", ct), "registry answers");
        }
        // Population health: starter programmes, two social needs and an outreach list for bowel screening.
        var pop = S<BrightPAS.Modules.Performance.PopulationHealthService>();
        var popLinks = S<BrightPAS.Web.Integration.PopulationLinks>();
        using (DemoClock.At(now.AddMinutes(-50)))
        {
            await pop.LoadStarterAsync("quality", ct);
            Ok((await pop.AddNeedAsync(P(3).Id, "Transport", "No car; lives 40 km away – needs help getting to appointments.", "nurse", ct)).Error, "social need");
            var (housing, e) = await pop.AddNeedAsync(P(8).Id, "Housing", "Cold, damp rental.", "nurse", ct);
            Ok(e, "social need");
            Ok(await pop.UpdateNeedAsync(housing!.Id, BrightPAS.Modules.Performance.NeedStatus.Referred, "Healthy Homes programme", null, "nurse", ct), "social need referral");
            var due = await pop.OverdueAsync("BOWEL", await popLinks.PeopleAsync(ct), await popLinks.EventsAsync(ct), 0, ct);
            if (due.Count > 0)
            {
                var (list, le) = await pop.CreateListAsync("Bowel screening – overdue", "BOWEL", due.Take(15).Select(r => (r.PatientId, $"BOWEL due {r.Due:dd/MM/yyyy}")).ToList(), "nurse", ct);
                Ok(le, "outreach list");
                Ok(await pop.UpdateItemAsync(list!.Items[0].Id, BrightPAS.Modules.Performance.OutreachStatus.Booked, "Booked for screening kit.", "nurse", ct), "outreach contact");
            }
        }
    }

    /// <summary>0.76.0: shared saved reports, a data catalogue with one restricted dataset (finance approved, quality waiting), the last 30 days
    /// loaded into the warehouse (nightly load stays off) and an Australian return built for the last 30 days (test patients are left out).</summary>
    private async Task InsightAsync(CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var today = NzTime.Today(_clock);
        var data = S<BrightPAS.Modules.Insight.IReportData>();
        var known = BrightPAS.Web.Integration.ReportDatasets.All;
        var rpt = S<BrightPAS.Modules.Insight.ReportService>();
        BrightPAS.Modules.Insight.DatasetInfo Ds(string id) => known.Single(d => d.Id == id);
        using (DemoClock.At(now.AddDays(-3)))
        {
            Got(await rpt.SaveAsync(new(null, "Theatre cases by surgeon", true, new("theatre", GroupBy: "surgeon", SortBy: "count", Descending: true, Days: 90)), Ds("theatre"), "quality", false, ct), "report 1");
            Got(await rpt.SaveAsync(new(null, "ED attendances by triage category", true, new("ed", GroupBy: "triage", Days: 30)), Ds("ed"), "quality", false, ct), "report 2");
            Got(await rpt.SaveAsync(new(null, "Invoices by payer", false, new("invoices", GroupBy: "payer", Measure: "sum", MeasureColumn: "total", Days: 365)), Ds("invoices"), "finance", false, ct), "report 3");
        }
        var gov = S<BrightPAS.Modules.Insight.GovernanceService>();
        using (DemoClock.At(now.AddDays(-2)))
        {
            Ok(await gov.SaveAsync(new("patients", BrightPAS.Modules.Insight.Classification.Confidential, "Privacy officer", "Health records manager", 10, "Health Information Privacy Code 2020, rule 11 (care of the patient)", "Names and NHIs only for staff caring for the patient."), known, "privacy", ct), "catalogue patients");
            Ok(await gov.SaveAsync(new("admissions", BrightPAS.Modules.Insight.Classification.Confidential, "Director of nursing", null, 10, "Health care and statutory reporting", null), known, "privacy", ct), "catalogue admissions");
            Ok(await gov.SaveAsync(new("invoices", BrightPAS.Modules.Insight.Classification.Restricted, "Finance manager", null, 7, "Tax Administration Act 1994 (7 years)", "Patient money matters: access by request."), known, "privacy", ct), "catalogue invoices");
            var fin = Got(await gov.RequestAsync(new("invoices", "Month-end debtor and payer reports for the board."), known, "finance", ct), "request finance");
            Ok(await gov.DecideAsync(fin.Id, new(true, today.AddYears(1), "Approved for month-end reporting."), "privacy", ct), "approve finance");
            Got(await gov.RequestAsync(new("invoices", "Cost of complications for the quality committee."), known, "quality", ct), "request quality");
        }
        using (DemoClock.At(now.AddHours(-2)))
        {
            var r = await S<BrightPAS.Modules.Insight.WarehouseService>().LoadAsync(data, today.AddDays(-30), today, "integration", ct);
            if (r.Problems.Count > 0) throw new InvalidOperationException("Demo data – warehouse: " + string.Join("; ", r.Problems));
        }
        if (data.Datasets.Any(d => d.Id == "admissions"))
        {
            var adm = Ds("admissions");
            var di = adm.IndexOf("discharged");
            var ti = adm.IndexOf("test");
            var rows = (await data.LoadAsync("admissions", today.AddDays(-30), today, ct)).Where(r => r[di] is DateOnly d && d >= today.AddDays(-30) && r[ti] as string != "Yes").ToList();
            using (DemoClock.At(now.AddHours(-1)))
                Got(await S<BrightPAS.Modules.Insight.ReturnsService>().CreateAsync("AU-APC", today.AddDays(-30), today, adm, rows, "coder", ct), "return");
        }
    }

    /// <summary>0.75.0: a small demonstration code set (marked as demo, not official) with maps and a value set; a shared summary,
    /// received summaries (one matched by NHI, one not), an opt-out; openEHR compositions (sending stays off).</summary>
    private async Task InteropAsync(CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var term = S<BrightPAS.Modules.Interop.TerminologyService>();
        using (DemoClock.At(now.AddDays(-10)))
        {
            Got(await term.SaveSystemAsync(new(null, "LOCAL", "BrightPAS demo problem list", "urn:brightpas:demo:problems", "2026-12", true), "admin", ct), "local codes");
            Got(await term.SaveSystemAsync(new(null, "ICD10", "ICD-10 (demo extract)", "http://hl7.org/fhir/sid/icd-10", "demo", true), "admin", ct), "icd codes");
            Ok((await term.ImportConceptsAsync("LOCAL", "code,display,parent,active\nPROB,Problem,,1\nPROB-RESP,Respiratory problem,PROB,1\nPROB-ASTH,Asthma,PROB-RESP,1\nPROB-COPD,Chronic obstructive pulmonary disease,PROB-RESP,1\nPROB-DM2,Type 2 diabetes,PROB,1\nPROB-HTN,High blood pressure,PROB,1\nPROB-PEN,Penicillin allergy,PROB,1\nPROB-OLD,Chest trouble (old code),PROB-RESP,0", "admin", ct)).Errors, "local import");
            Ok((await term.ImportConceptsAsync("ICD10", "J45,Asthma\nJ44,Other chronic obstructive pulmonary disease\nE11,Type 2 diabetes mellitus\nI10,Essential (primary) hypertension\nZ88.0,\"Personal history of allergy to penicillin\"", "admin", ct)).Errors, "icd import");
            foreach (var (a, b) in new[] { ("PROB-ASTH", "J45"), ("PROB-COPD", "J44"), ("PROB-DM2", "E11"), ("PROB-HTN", "I10"), ("PROB-PEN", "Z88.0") })
                Ok(await term.AddMapAsync(new("LOCAL", a, "ICD10", b, BrightPAS.Modules.Interop.MapRelationship.Equivalent), ct), "map");
            Got(await term.SaveValueSetAsync(new(null, "Respiratory problems", "Problems that qualify for the respiratory virtual ward.", ["LOCAL|PROB-RESP"]), "admin", ct), "value set");
        }

        var x = S<BrightPAS.Modules.Interop.ExchangeService>();
        using (DemoClock.At(now.AddHours(-6)))
        {
            Got(await S<BrightPAS.Web.Integration.InteropLinks>().CreateShareAsync(P(56).Id, BrightPAS.Modules.Interop.ShareKind.Summary, "nurse", ct), "share");
            Ok(await x.SetOptOutAsync(P(60).Id, true, "Asked not to share their record with other providers.", "reception", ct), "opt out");
            var nhi = P(57).Nhi is { } n ? $",\"identifier\":[{{\"system\":\"{BrightPAS.Modules.Interop.ExchangeService.NhiSystem}\",\"value\":\"{n}\"}}]" : "";
            Got(await x.ReceiveAsync("{\"resourceType\":\"Bundle\",\"type\":\"document\",\"entry\":[{\"resource\":{\"resourceType\":\"Patient\"" + nhi + "}},"
                + "{\"resource\":{\"resourceType\":\"AllergyIntolerance\",\"code\":{\"text\":\"Codeine\"},\"criticality\":\"low\"}},"
                + "{\"resource\":{\"resourceType\":\"MedicationStatement\",\"medicationCodeableConcept\":{\"text\":\"Metformin 500 mg twice daily\"}}},"
                + "{\"resource\":{\"resourceType\":\"Condition\",\"code\":{\"text\":\"Type 2 diabetes\"}}}]}", "Nelson Bays general practice", null, "reception", ct), "received 1");
            Got(await x.ReceiveAsync("{\"resourceType\":\"Bundle\",\"type\":\"collection\",\"entry\":[{\"resource\":{\"resourceType\":\"Patient\",\"identifier\":[{\"system\":\"urn:other\",\"value\":\"UNKNOWN-1\"}]}},"
                + "{\"resource\":{\"resourceType\":\"Condition\",\"code\":{\"coding\":[{\"display\":\"Hypertension\"}]}}}]}", "Christchurch Hospital discharge", null, "reception", ct), "received 2");
        }

        var ehr = S<BrightPAS.Modules.Interop.OpenEhrService>();
        using (DemoClock.At(now.AddHours(-1)))
        {
            Got(await ehr.AllergyListAsync(P(58).Id, "hreid", ct), "openehr allergies");
            Got(await S<BrightPAS.Web.Integration.InteropLinks>().VitalsAsync(P(56).Id, "nurse", ct), "openehr vitals");
        }
    }

    /// <summary>0.74.0: escalation level, home care and virtual ward patients with readings, an advance care plan and resuscitation decision,
    /// a recent death in the mortuary register, a donation referral, chaplaincy requests, volunteers and feedback. Times are relative to now.</summary>
    private async Task CareAsync(CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var flow = S<BrightPAS.Modules.Care.FlowService>();
        using (DemoClock.At(now.AddHours(-26)))
            Got(await flow.SetAsync(new(BrightPAS.Modules.Care.FlowLevel.Busy, "Wards over 90% with three patients waiting in ED.", "Extra discharge round at 11:00; transit lounge open."), "nurse", ct), "escalation busy");
        using (DemoClock.At(now.AddHours(-3)))
            Got(await flow.SetAsync(new(BrightPAS.Modules.Care.FlowLevel.Normal, "Discharges done; beds available.", null), "nurse", ct), "escalation normal");

        var comm = S<BrightPAS.Modules.Care.CommunityService>();
        using (DemoClock.At(now.AddDays(-3)))
        {
            var e1 = Got(await comm.EnrolAsync(new(P(56).Id, BrightPAS.Modules.Care.CareKind.VirtualWard, "Respiratory virtual ward", NzTime.Today(_clock).AddDays(-3), "Home oxygen saturation and heart rate twice a day; daily video call with the respiratory nurse.", "Oxygen under 92% twice in a row, or more breathless.", "Dr H Reid"), "nurse", ct), "virtual ward 1");
            var e2 = Got(await comm.EnrolAsync(new(P(57).Id, BrightPAS.Modules.Care.CareKind.HomeCare, "Post-operative home care", NzTime.Today(_clock).AddDays(-3), "Wound check and dressing every second day; pain and temperature by phone daily.", "Temperature 38 °C or more, or wound redness.", null), "nurse", ct), "home care 1");
            using (DemoClock.At(now.AddHours(-30)))
            {
                Got(await comm.ReadingAsync(e1.Id, new("SpO2", 94, null), "nurse", ct), "reading 1");
                Got(await comm.ReadingAsync(e1.Id, new("HeartRate", 88, null), "nurse", ct), "reading 2");
            }
            using (DemoClock.At(now.AddHours(-2)))
            {
                Got(await comm.ReadingAsync(e1.Id, new("SpO2", 90, null), "nurse", ct), "reading 3");
                Got(await comm.ReadingAsync(e1.Id, new("HeartRate", 104, null), "nurse", ct), "reading 4");
                Got(await comm.ReadingAsync(e2.Id, new("Temperature", 37.1m, null), "nurse", ct), "reading 5");
            }
            using (DemoClock.At(now.AddHours(-1)))
            {
                Got(await comm.PlanContactAsync(e1.Id, new(BrightPAS.Modules.Care.ContactKind.Video, now.AddMinutes(-30)), ct), "contact 1");
                Got(await comm.PlanContactAsync(e2.Id, new(BrightPAS.Modules.Care.ContactKind.HomeVisit, now.AddHours(3)), ct), "contact 2");
            }
        }

        var eol = S<BrightPAS.Modules.Care.EndOfLifeService>();
        using (DemoClock.At(now.AddDays(-5)))
        {
            Got(await eol.PlanAsync(new(P(58).Id, "I want to be kept comfortable and to go home if I can. No more operations.", "Home", "Daughter, Mere (enduring power of attorney)", "Scanned to records, 2026", NzTime.Today(_clock).AddDays(-5)), "hreid", ct), "care plan");
            Got(await eol.ResusAsync(new(P(58).Id, BrightPAS.Modules.Care.ResusDecision.NotForCpr, "Ward-based care; no ICU admission.", "Advanced heart failure; CPR would not work and would cause harm.", "Patient and daughter", NzTime.Today(_clock).AddDays(3)), "hreid", ct), "resus decision");
        }
        var died = now.AddHours(-20);
        using (DemoClock.At(died.AddMinutes(40)))
        {
            var d = Got(await eol.DeathAsync(new(P(59).Id, died, "Ward 2, room 7", true, died.AddMinutes(25), false, "Peaceful; family present."), "nurse", ct), "death");
            using (DemoClock.At(died.AddHours(2)))
                Ok(await eol.MortuaryAsync(d.Id, new(died.AddHours(2), "Bay 2", null, null, null), "support", ct), "mortuary in");
            Got(await eol.DonationAsync(new(null, P(59).Id, BrightPAS.Modules.Care.DonationKind.Eye, "Organ Donation NZ coordinator", BrightPAS.Modules.Care.DonationOutcome.Pending, "Family agreed to be contacted."), "nurse", ct), "donation");
        }

        var past = S<BrightPAS.Modules.Care.PastoralService>();
        using (DemoClock.At(now.AddHours(-4)))
        {
            Got(await past.RequestAsync(new(P(58).Id, "Anglican", "Would like a visit and prayer with his daughter this afternoon.", false), "nurse", ct), "chaplain request");
            Got(await past.RequestAsync(new(P(56).Id, null, "Wants someone to talk to about her worries before going home.", false), "physio", ct), "chaplain request 2");
            var v1 = Got(await past.VolunteerAsync(new(null, "Margaret Hill", "021 555 0101", "Ward visitor, guide", NzTime.Today(_clock).AddYears(-1), NzTime.Today(_clock).AddYears(2), true), "quality", ct), "volunteer 1");
            Got(await past.VolunteerAsync(new(null, "Tama Ruawai", null, "Hospital guide", NzTime.Today(_clock).AddYears(-3), NzTime.Today(_clock).AddDays(20), true), "quality", ct), "volunteer 2");
            Ok(await past.ShiftAsync(v1.Id, new(NzTime.Today(_clock).AddDays(-7), 3, "Main entrance"), "quality", ct), "shift");
            Got(await past.FeedbackAsync(new(BrightPAS.Modules.Care.FeedbackKind.Compliment, "Day surgery", 5, true, "Every nurse explained what was happening. Thank you!", "Julie", null), "reception", ct), "feedback 1");
            Got(await past.FeedbackAsync(new(BrightPAS.Modules.Care.FeedbackKind.Survey, "Outpatients", 4, true, "Waited 20 minutes past my time, but the doctor was great.", null, null), "reception", ct), "feedback 2");
            Got(await past.FeedbackAsync(new(BrightPAS.Modules.Care.FeedbackKind.Survey, "Ward 2", 3, false, "Noisy at night.", null, null), "reception", ct), "feedback 3");
        }
    }

    /// <summary>0.72.0: a few specialty pack records (gynae, endoscopy, orthopaedics, physio, vascular, eye, dental) so each pack has something to show.</summary>
    private async Task PacksAsync(CancellationToken ct)
    {
        var svc = S<BrightPAS.Modules.Packs.PackService>();
        Dictionary<string, string> A(params (string K, string V)[] kv) => kv.ToDictionary(x => x.K, x => x.V, StringComparer.Ordinal);
        Dictionary<string, string> Same(string prefix, int n, string v) => Enumerable.Range(1, n).ToDictionary(i => $"{prefix}{i}", _ => v, StringComparer.Ordinal);
        using (At(_today.AddDays(-2), 9))
        {
            Got(await svc.SaveAsync(new(P(47).Id, "gynae", "PregnancyCheck", A(("test", "Negative")), null), "nurse", ct), "pregnancy check");
            Got(await svc.SaveAsync(new(P(48).Id, "endoscopy", "Bbps", A(("right", "1"), ("transverse", "2"), ("left", "2"), ("caecum", "true"), ("withdrawal", "8")), "Solid stool in the caecum."), "hreid", ct), "bowel prep");
        }
        using (At(_today.AddDays(-1), 11))
        {
            var knee = Same("q", 12, "2");
            knee["q1"] = "1"; knee["q8"] = "1";
            Got(await svc.SaveAsync(new(P(49).Id, "ortho", "OxfordKnee", knee, "Pre-op baseline."), "hreid", ct), "Oxford knee");
            Got(await svc.SaveAsync(new(P(49).Id, "physio", "PhysioReview", A(("pain", "5"), ("tug", "15.2"), ("kneeFlexion", "85")), null), "nurse", ct), "physio review");
            Got(await svc.SaveAsync(new(P(50).Id, "vascular", "Abpi", A(("brachialRight", "142"), ("brachialLeft", "136"), ("rightDp", "128"), ("rightPt", "134"), ("leftDp", "84"), ("leftPt", "90")), "Leg ulcer clinic."), "nurse", ct), "ABPI");
        }
        using (At(_today, 9))
        {
            Got(await svc.SaveAsync(new(P(51).Id, "eye", "EyeCheck", A(("vaRight", "6/9"), ("vaLeft", "6/12"), ("iopRight", "18"), ("iopLeft", "24")), null), "nurse", ct), "eye check");
            Got(await svc.SaveAsync(new(P(52).Id, "dental", "ToothChart", A(("decayed", "16, 26"), ("missing", "36"), ("filled", "46, 47")), null), "hreid", ct), "tooth chart");
        }
    }

    /// <summary>0.68.0: a second hospital (Richmond clinic), a closed example hospital in Sydney with its own time zone and currency, and
    /// one staff member who works at Richmond only. Lists stay together (separation off) so every other demo works as before.</summary>
    private async Task HospitalsAsync(CancellationToken ct)
    {
        var svc = S<BrightPAS.Web.Api.HospitalService>();
        var core = S<PasDbContext>();
        var main = await core.Sites.AsNoTracking().OrderBy(s => s.Name).FirstAsync(ct);
        Ok((await svc.SaveAsync(new(main.Id, main.Name, "NSN", null, null, main.HpiFacilityId, main.AddressLine1, main.City, main.Postcode, main.Phone), "admin", ct)).Errors, "main hospital code");
        var (rch, e1) = await svc.SaveAsync(new(null, "Tasman Day Surgery – Richmond clinic", "RCH", null, null, null, "12 Queen Street", "Richmond", "7020", "03 555 0200"), "admin", ct);
        Ok(e1, "Richmond hospital");
        var (_, e2) = await svc.SaveAsync(new(null, "Harbour Day Hospital, Sydney (example)", "SYD", "Australia/Sydney", "AUD", null, "1 Example Street", "Sydney", "2000", null, IsActive: false), "admin", ct);
        Ok(e2, "Sydney example hospital");
        Ok(await svc.SetStaffAsync(new("physio", [rch!.Value], rch), "admin", ct), "physio at Richmond");
        Ok(await svc.SetStaffAsync(new("nurse", [main.Id, rch.Value], main.Id), "admin", ct), "nurse at both");
    }

    private async Task DicomAsync(CancellationToken ct)
    {
        var svc = S<BrightPAS.Modules.Dicom.DicomNodeService>();
        Ok(await svc.SaveSettingsAsync(new(true, "BRIGHTPAS", 11113, false, null, true, null), "admin", ct), "dicom settings");
        Must((await svc.SaveNodeAsync(new(null, "X-ray room 1", "XRAY1", "127.0.0.1", 11114, false, true, true, false, true), "admin", ct)).Node, [], "x-ray node");
        Must((await svc.SaveNodeAsync(new(null, "Reporting workstation", "VIEWER1", "127.0.0.1", 11115, false, false, true, true, true), "admin", ct)).Node, [], "viewer node");
        using (At(_today.AddDays(-1), 9))
        {
            Ok((await svc.MppsCreateAsync(new("2.25.6701", "XRAY1", "DEMO-MPPS-1", null, "DX", P(12).Nhi ?? P(12).Mrn, "Chest X-ray PA"), null, ct)).Error, "mpps");
            Ok((await svc.MppsSetAsync("2.25.6701", "COMPLETED", 2, null, ct)).Error, "mpps done");
            Ok((await svc.MppsCreateAsync(new("2.25.6702", "XRAY1", "DEMO-MPPS-2", null, "DX", P(13).Nhi ?? P(13).Mrn, "Left wrist X-ray"), null, ct)).Error, "mpps");
            Ok((await svc.MppsSetAsync("2.25.6702", "DISCONTINUED", 0, "Patient unable to continue", ct)).Error, "mpps stopped");
            await svc.LogAsync(BrightPAS.Modules.Dicom.DcmDirection.In, "C-ECHO", "XRAY1 127.0.0.1", true, 0, null, ct);
        }
    }

    /// <summary>0.66.0: NZ retention rule, a patient last seen 12 years ago (due for review), and last night's downtime with paper records to enter.</summary>
    private async Task RecordsAsync(CancellationToken ct)
    {
        var ret = S<BrightPAS.Modules.Records.RetentionService>();
        var dt = S<BrightPAS.Modules.Records.DowntimeService>();
        await ret.LoadStarterAsync("NZ", "admin", ct);
        using (At(_today.AddYears(-12), 10))
        {
            var r = await S<PatientService>().RegisterAsync(new PatientRegistration("Historic", "Rowena", new DateOnly(1948, 6, 14), BirthSex.Female, City: "Nelson", ConfirmedNotDuplicate: true), "reception", ct);
            Must(r.Patient, r.Errors, "historic patient");
        }
        await ret.ReviewAsync(await S<BrightPAS.Web.Integration.RecordsData>().LastContactAsync(ct), "NZ", "admin", ct);
        BrightPAS.Modules.Records.RecDowntime down;
        using (At(_today.AddDays(-1), 2))
            down = Must((await dt.DeclareAsync(new(BrightPAS.Modules.Records.DowntimeKind.Unplanned, "Network outage to the server room (demo)", false), "admin", ct)).Downtime, [], "downtime");
        using (At(_today.AddDays(-1), 3))
        {
            var (i1, e1) = await dt.AddRecoveryAsync(down.Id, new(P(43).Id, "Paper medicine chart 02:00–03:30"), "nurse", ct);
            Must(i1, e1, "recovery item");
            Must((await dt.AddRecoveryAsync(down.Id, new(P(44).Id, "Paper observations chart"), "nurse", ct)).Item, [], "recovery item");
            Ok(await dt.RecoveryDoneAsync(i1!.Id, "nurse", ct), "recovery done");
        }
        using (At(_today.AddDays(-1), 4))
            Ok(await dt.EndAsync(down.Id, "Switch replaced; two paper charts to enter.", "admin", ct), "downtime end");
    }

    /// <summary>0.65.0: stores and par levels with a top-up requisition, porter and cleaning jobs, diet orders, transport and an ambulance arrival.</summary>
    private async Task ServicesAsync(CancellationToken ct)
    {
        var supply = S<BrightPAS.Modules.Services.SupplyService>();
        var jobs = S<BrightPAS.Modules.Services.JobService>();
        var diets = S<BrightPAS.Modules.Services.DietService>();
        var transport = S<BrightPAS.Modules.Services.TransportService>();
        Must((await supply.SaveStoreAsync(new(null, "CENTRAL", "Central store", true, true), "admin", ct)).Store, [], "central store");
        var surg = Must((await supply.SaveStoreAsync(new(null, "SURG", "Surgical ward cupboard", false, true), "admin", ct)).Store, [], "store");
        var med = Must((await supply.SaveStoreAsync(new(null, "MED", "Medical ward cupboard", false, true), "admin", ct)).Store, [], "store");
        var (added, _, ie) = await supply.ImportItemsAsync(string.Join('\n', BrightPAS.Modules.Services.SupplyService.ItemsHeader,
            "GLV-M,Nitrile gloves medium,box of 100,9400000000016,9.50", "GLV-L,Nitrile gloves large,box of 100,9400000000023,9.50", "SYR-10,Syringe 10 mL,each,9400000000030,0.18",
            "IVC-20,IV cannula 20G,each,9400000000047,2.40", "DRS-10,Adhesive dressing 10 x 10 cm,each,9400000000054,0.65", "SAL-10,Sodium chloride 0.9% 10 mL flush,each,,0.35",
            "WIP-AL,Alcohol wipes,box of 200,,4.20", "PAD-IN,Incontinence pads,pack of 20,,12.80"), "admin", ct);
        Ok(ie, "items");
        if (added == 0) return;
        var items = await supply.ItemsAsync(ct);
        foreach (var (store, mult) in new[] { (surg, 1), (med, 2) })
            foreach (var i in items) Ok(await supply.SetParAsync(new(store.Id, i.Id, i.Unit.StartsWith("each", StringComparison.Ordinal) ? 50 * mult : 4 * mult), "admin", ct), "par");
        // Surgical ward counted and topped up; the central store has picked it. Medical ward counted with no top-up yet.
        var (surgReq, se) = await supply.CountAsync(surg.Id, items.Select((i, n) => new BrightPAS.Modules.Services.CountLine(i.Id, n % 2 == 0 ? 10 : 2)).ToList(), true, "nurse", ct);
        Ok(await supply.PickAsync(Must(surgReq, se, "top-up").Id, [], "support", ct), "pick");
        Ok((await supply.CountAsync(med.Id, items.Select(i => new BrightPAS.Modules.Services.CountLine(i.Id, i.Unit.StartsWith("each", StringComparison.Ordinal) ? 40 : 3)).ToList(), false, "nurse", ct)).Errors, "count");
        Must((await supply.RequestAsync(new(med.Id, [new(items.First(i => i.Code == "PAD-IN").Id, 6)], "Extra pads for bay 2"), "nurse", ct: ct)).Requisition, [], "requisition");

        Ok(await jobs.SaveSettingsAsync(new(30, 60, 30), "admin", ct), "service targets");
        var (j1, je1) = await jobs.RequestAsync(new(BrightPAS.Modules.Services.JobKind.Porter, P(43).Id, "Medical ward M1", "Radiology", "Wheelchair", "Chest X-ray", BrightPAS.Modules.Services.JobPriority.Routine), "nurse", ct: ct);
        Must(j1, je1, "porter job");
        var (j2, je2) = await jobs.RequestAsync(new(BrightPAS.Modules.Services.JobKind.Porter, null, "Surgical ward", "Laboratory", "Specimen", "Blood cultures x2", BrightPAS.Modules.Services.JobPriority.Urgent), "nurse", ct: ct);
        Ok(await jobs.AssignAsync(Must(j2, je2, "porter job").Id, "Sione Taufa", "support", ct), "assign");
        Ok(await jobs.StartAsync(j2!.Id, "support", ct), "start");
        Ok((await jobs.DoneAsync(j2.Id, "support", ct)).Error, "done");
        var (j3, je3) = await jobs.RequestAsync(new(BrightPAS.Modules.Services.JobKind.Cleaning, null, "Day surgery unit corridor", null, "Spill", "Water by the lift", BrightPAS.Modules.Services.JobPriority.Urgent), "nurse", ct: ct);
        Ok(await jobs.StartAsync(Must(j3, je3, "cleaning job").Id, "support", ct), "start");
        await S<BrightPAS.Web.Integration.BedCleaningLink>().SyncAsync("admin", ct);

        Must((await diets.OrderAsync(new(P(43).Id, "Diabetic", null, null, null, "Snack at 21:00", "Medical ward", "M1"), "nurse", ct)).Diet, [], "diet");
        Must((await diets.OrderAsync(new(P(44).Id, "Soft", 6, 2, null, "Speech-language therapist review pending", "Medical ward", "M2"), "nurse", ct)).Diet, [], "diet");
        Must((await diets.OrderAsync(new(P(40).Id, "Vegetarian", null, null, "Peanuts", null, "Surgical ward", "S1"), "nurse", ct)).Diet, [], "diet");
        Must((await diets.OrderAsync(new(P(41).Id, "Clear fluids", null, null, null, "Day 1 after surgery", "Surgical ward", "S2"), "nurse", ct)).Diet, [], "diet");

        var tomorrow = NzTime.FromLocal(_today.AddDays(1), new TimeOnly(10, 0));
        var (t1, te1) = await transport.RequestAsync(new(P(42).Id, "Surgical ward S3", "Home, Richmond", BrightPAS.Modules.Services.TransportMode.PatientTransport, "Wheelchair, Escort", tomorrow, "Lives alone; key safe."), "nurse", ct);
        Ok(await transport.BookAsync(Must(t1, te1, "transport").Id, new("St John patient transport (demo)", "PT-DEMO-1"), "nurse", ct), "book");
        Must((await transport.RequestAsync(new(P(44).Id, "Medical ward M2", "Regional hospital – CT", BrightPAS.Modules.Services.TransportMode.Ambulance, "Stretcher, Oxygen, Infection precautions", tomorrow.AddHours(3), null), "nurse", ct)).Transport, [], "transport");
        var now = S<TimeProvider>().GetUtcNow();
        Must((await transport.ArriveAsync(new(null, "Unknown man, about 60 (demo)", "St John (demo)", "INC-DEMO-2", now.AddMinutes(-20), "I: chest pain 1 h. S: STEMI ruled out on scene ECG. B: hypertension. A: obs stable, aspirin given. R: ED review."), "nurse", ct)).Handover, [], "handover");
    }

    /// <summary>0.63.0: a shared "Hospital overview" dashboard, a few targets and the last two weeks of figures worked out from the demo data.</summary>
    private async Task AnalyticsAsync(CancellationToken ct)
    {
        var an = S<BrightPAS.Modules.Analytics.AnalyticsService>();
        if (an.Measures.Count == 0) return;
        Ok(await an.SaveTargetAsync(new("ed.within6h", 95, 90), "admin", ct), "analytics target");
        Ok(await an.SaveTargetAsync(new("theatre.utilisation", 85, 75), "admin", ct), "analytics target");
        Ok(await an.SaveTargetAsync(new("opd.dna", 5, 8), "admin", ct), "analytics target");
        Ok(await an.SaveTargetAsync(new("beds.occupancy", 85, 92), "admin", ct), "analytics target");
        var keys = new[] { "patients.new", "theatre.cases", "theatre.utilisation", "theatre.dosc", "ed.arrivals", "ed.within6h", "beds.occupancy", "opd.attended", "opd.dna", "lis.tat", "rcm.charges" }
            .Where(k => an.Measures.Any(m => m.Key == k)).ToList();
        Ok((await an.SaveDashboardAsync(new(null, "Hospital overview", keys, true), "admin", true, ct)).Errors, "analytics dashboard");
        var r = await an.TakeAsync(_today.AddDays(-14), _today.AddDays(-1), "system", ct);
        Ok(r.Problems, "analytics figures");
    }

    private async Task EmpiAsync(CancellationToken ct)
    {
        var em = S<EmpiM.EmpiService>();
        Must((await em.SaveSourceAsync(new(null, "LAB", "Nelson community laboratory (demo)", "urn:demo:lab", true), "admin", ct)).Source, [], "EMPI source");
        Must((await em.SaveSourceAsync(new(null, "NORTH", "North campus PAS (demo)", "urn:demo:north-pas", true), "admin", ct)).Source, [], "EMPI source");
        Ok(await em.SaveSettingsAsync(new(true, 18, 8), "admin", ct), "EMPI settings");
        string Sx(Patient p) => p.Sex == BirthSex.Female ? "F" : "M";
        async Task Id(string src, string local, Patient p, string? given = null, bool withNhi = true) =>
            Ok((await em.ReceiveAsync(new(src, local, p.FamilyName, given ?? p.GivenNames, p.DateOfBirth, Sx(p), withNhi ? p.Nhi : null, p.Postcode, null), "integration", ct)).Errors, "EMPI identity");
        using (At(_today.AddDays(-3), 10))
        {
            await Id("LAB", "L-1001", P(15));
            await Id("LAB", "L-1002", P(16));
            await Id("NORTH", "N-5501", P(17));
            await Id("LAB", "L-1003", P(18), given: "Harpret", withNhi: false);
            await Id("LAB", "L-1004", P(19), withNhi: false);
            Ok((await em.ReceiveAsync(new("NORTH", "N-5502", "Unmatched", "Demo Person", new DateOnly(1951, 2, 3), "M", null, null, null), "integration", ct)).Errors, "EMPI identity");
        }
        using (At(_today.AddDays(-2), 14))
        {
            var original = P(22); // registered without an NHI (not a test-NHI patient), like the second registration
            var r = await S<PatientService>().RegisterAsync(new PatientRegistration(original.FamilyName, "Barbra", original.DateOfBirth, original.Sex, MobilePhone: original.MobilePhone,
                City: original.City, ConfirmedNotDuplicate: true), "reception2", ct);
            Must(r.Patient, r.Errors, "second registration for the EMPI scan");
        }
    }

    private (Guid Knee, Guid Dvt) _risB;

    /// <summary>0.57.0: pharmacy store, ward and theatre cupboards, stock with batches (one low, one expiring, one expired), controlled drugs with a
    /// register, and requests in every state. Past events use fixed offsets from today; today's requests are made at the real time.</summary>
    private async Task PharmacyAsync(CancellationToken ct)
    {
        var ph = S<Ph.PharmacyService>();
        const string Witness = "Demo Witness RN";
        Ph.PharmLocation Loc(string code, string name, Ph.LocationKind kind) { var (l, e) = ph.SaveLocationAsync(new(null, code, name, kind, null, true), "admin", ct).GetAwaiter().GetResult(); return Must(l, e, "pharmacy location"); }
        var store = Loc("PHARM", "Pharmacy store", Ph.LocationKind.Pharmacy);
        var ward = Loc("WARD1", "Surgical ward cupboard", Ph.LocationKind.Ward);
        var theatre = Loc("THTR", "Theatre drug cupboard", Ph.LocationKind.Theatre);
        Ph.PharmItem Item(string code, string name, string form, string strength, string unit, int pack, bool cd, int reorder) { var (i, e) = ph.SaveItemAsync(new(null, code, name, form, strength, unit, pack, cd, reorder, null, true), "admin", ct).GetAwaiter().GetResult(); return Must(i, e, "pharmacy item"); }
        var para = Item("PARA500", "Paracetamol", "tablet", "500 mg", "tablet", 100, false, 200);
        var ibu = Item("IBU400", "Ibuprofen", "tablet", "400 mg", "tablet", 30, false, 100);
        var amox = Item("AMOX500", "Amoxicillin", "capsule", "500 mg", "capsule", 20, false, 50);
        var cefaz = Item("CEFAZ1G", "Cefazolin", "injection", "1 g", "vial", 10, false, 20);
        var ondan = Item("ONDAN4", "Ondansetron", "tablet", "4 mg", "tablet", 10, false, 30);
        var enox = Item("ENOX40", "Enoxaparin", "injection", "40 mg", "syringe", 10, false, 20);
        var oxy = Item("OXY5", "Oxycodone", "capsule", "5 mg", "capsule", 20, true, 20);
        var fent = Item("FENT100", "Fentanyl", "injection", "100 microgram/2 mL", "ampoule", 10, true, 10);

        using (At(_today.AddDays(-60), 10)) Ok(await ph.ReceiveAsync(new(ondan.Id, store.Id, "ON09", _today.AddDays(-3), 12, "Demo wholesaler PO-1001", null), "pharmacist", ct), "receive");
        using (At(_today.AddDays(-10), 10))
        {
            Ok(await ph.ReceiveAsync(new(para.Id, store.Id, "PA2311", _today.AddDays(400), 1000, "Demo wholesaler PO-1042", null), "pharmacist", ct), "receive");
            Ok(await ph.ReceiveAsync(new(ibu.Id, store.Id, "IB118", _today.AddDays(300), 60, "Demo wholesaler PO-1042", null), "pharmacist", ct), "receive");
            Ok(await ph.ReceiveAsync(new(amox.Id, store.Id, "AM551", _today.AddDays(20), 40, "Demo wholesaler PO-1042", null), "pharmacist", ct), "receive");
            Ok(await ph.ReceiveAsync(new(amox.Id, store.Id, "AM602", _today.AddDays(500), 100, "Demo wholesaler PO-1042", null), "pharmacist", ct), "receive");
            Ok(await ph.ReceiveAsync(new(cefaz.Id, store.Id, "CZ77", _today.AddDays(200), 50, "Demo wholesaler PO-1042", null), "pharmacist", ct), "receive");
            Ok(await ph.ReceiveAsync(new(ondan.Id, store.Id, "ON15", _today.AddDays(365), 100, "Demo wholesaler PO-1042", null), "pharmacist", ct), "receive");
            Ok(await ph.ReceiveAsync(new(enox.Id, store.Id, "EN3", _today.AddDays(250), 30, "Demo wholesaler PO-1042", null), "pharmacist", ct), "receive");
            Ok(await ph.ReceiveAsync(new(oxy.Id, store.Id, "OX451", _today.AddDays(600), 100, "Demo wholesaler PO-1043 (CD)", Witness), "pharmacist", ct), "receive CD");
            Ok(await ph.ReceiveAsync(new(fent.Id, store.Id, "FE20", _today.AddDays(400), 20, "Demo wholesaler PO-1043 (CD)", Witness), "pharmacist", ct), "receive CD");
        }
        using (At(_today.AddDays(-7), 11))
        {
            Ok(await ph.TransferAsync(new(para.Id, store.Id, ward.Id, 200, null, null, "Ward top-up"), "pharmacist", ct), "transfer");
            Ok(await ph.TransferAsync(new(oxy.Id, store.Id, ward.Id, 20, null, Witness, "Ward CD top-up"), "pharmacist", ct), "transfer CD");
            Ok(await ph.TransferAsync(new(fent.Id, store.Id, theatre.Id, 10, null, Witness, "Theatre CD top-up"), "pharmacist", ct), "transfer CD");
        }
        var fentBatch = (await ph.StockAsync(theatre.Id, ct)).Single(r => r.ItemId == fent.Id).Batches[0].BatchId;
        using (At(_today.AddDays(-2), 15)) Ok(await ph.WasteAsync(new(theatre.Id, fentBatch, 1, "Part ampoule not used (50 microgram discarded)", Witness), "pharmacist", ct), "waste CD");
        var paraWard = (await ph.StockAsync(ward.Id, ct)).Single(r => r.ItemId == para.Id).Batches[0].BatchId;
        using (At(_today.AddDays(-1), 16)) Ok((await ph.CountAsync(new(ward.Id, paraWard, 195, "Weekly count – 5 used from ward stock", null), "pharmacist", ct)).Errors, "count");

        Guid Req(int p, Ph.PharmItem item, int qty, string directions, Ph.RequestSource source, bool urgent, string by)
        {
            var (q, e) = ph.RequestAsync(new(_patients[p].Id, item.Id, qty, directions, source, urgent, null), by, ct).GetAwaiter().GetResult();
            return Must(q, e, "pharmacy request").Id;
        }
        using (At(_today.AddDays(-3), 9))
        {
            var a = Req(60, amox, 20, "1 capsule three times a day for 7 days", Ph.RequestSource.Discharge, false, "hreid");
            Ok(await ph.CheckAsync(a, true, null, "pharmacist", ct), "check");
            Ok(await ph.DispenseAsync(a, null, "pharmacist", ct), "dispense");
            Ok(await ph.CollectAsync(a, "nurse", ct), "collect");
            var b = Req(61, oxy, 10, "1 capsule every 4–6 hours if needed for pain, max 4 a day", Ph.RequestSource.Discharge, false, "hreid");
            Ok(await ph.CheckAsync(b, true, "Short supply only – GP to review", "pharmacist", ct), "check");
            Ok(await ph.DispenseAsync(b, Witness, "pharmacist", ct), "dispense CD");
            Ok(await ph.CollectAsync(b, "nurse", ct), "collect");
        }
        using (At(_today.AddDays(-1), 10))
        {
            var r = Req(66, ibu, 20, "1 tablet three times a day with food", Ph.RequestSource.Discharge, false, "hreid");
            Ok(await ph.CheckAsync(r, false, "Patient reports NSAID allergy – ask the prescriber for an alternative", "pharmacist", ct), "reject");
        }
        var c = Req(62, para, 16, "2 tablets four times a day if needed, max 8 a day", Ph.RequestSource.Discharge, false, "hreid");
        Ok(await ph.CheckAsync(c, true, null, "pharmacist", ct), "check");
        Ok(await ph.DispenseAsync(c, null, "pharmacist", ct), "dispense");
        var d = Req(63, ondan, 4, "1 tablet every 8 hours if needed for nausea", Ph.RequestSource.Ward, false, "nurse");
        Ok(await ph.CheckAsync(d, true, null, "pharmacist", ct), "check");
        Req(64, cefaz, 2, "2 g IV at induction", Ph.RequestSource.Theatre, true, "nurse");
        Req(65, ibu, 20, "1 tablet three times a day with food for 5 days", Ph.RequestSource.Outpatient, false, "hreid");
    }

    private async Task OutpatientsAsync(CancellationToken ct)
    {
        var opd = S<Opd.OutpatientService>();
        Ok(await opd.SaveSettingsAsync(new("https://video.example.org/{room}", 28), "admin", ct), "outpatient settings");
        var (surg, e1) = await opd.SaveClinicAsync(new(null, "GSURG", "General surgery clinic", "General surgery", "Dr Ben Hall", "Consulting room 1", null, Opd.VisitMode.InPerson, 30, 15, true), "admin", ct);
        var surgery = Must(surg, e1, "clinic");
        var (pre, e2) = await opd.SaveClinicAsync(new(null, "PREOP", "Pre-anaesthetic clinic", "Anaesthesia", "Dr Fiona Grant", "Consulting room 2", null, Opd.VisitMode.Video, 30, 15, true), "admin", ct);
        var preop = Must(pre, e2, "clinic");
        var (today, e3) = await opd.AddSessionAsync(new(surgery.Id, _today, new(8, 0), new(17, 0), null), "admin", ct);
        var todaySession = Must(today, e3, "clinic session");
        var (tomorrow, e4) = await opd.AddSessionAsync(new(preop.Id, _today.AddDays(1), new(9, 0), new(12, 0), null), "admin", ct);
        var tomorrowSession = Must(tomorrow, e4, "clinic session");

        var db = S<Opd.OpdDbContext>();
        var set = await opd.SettingsAsync(ct);
        var now = _clock.GetUtcNow();
        Opd.Appointment Appt(Guid session, Guid clinic, int p, DateTimeOffset at, Opd.VisitKind kind, Opd.AppointmentStatus status, string reason)
        {
            var a = new Opd.Appointment
            {
                Number = $"OP{set.NextNumber++:D6}",
                SessionId = session,
                ClinicId = clinic,
                PatientId = _patients[p].Id,
                StartsAt = at,
                Minutes = kind == Opd.VisitKind.New ? 30 : 15,
                Kind = kind,
                Mode = Opd.VisitMode.InPerson,
                Reason = reason,
                Status = status,
                CreatedAt = at.AddDays(-14),
                CreatedBy = "reception",
            };
            db.Appointments.Add(a);
            return a;
        }
        var day = NzTime.FromLocal(_today, new TimeOnly(8, 0));
        var arrived = Appt(todaySession.Id, surgery.Id, 50, day.AddMinutes(30), Opd.VisitKind.New, Opd.AppointmentStatus.Arrived, "Gallstones – referral from GP");
        arrived.ArrivedAt = now.AddMinutes(-10);
        var withDoc = Appt(todaySession.Id, surgery.Id, 51, day.AddMinutes(60), Opd.VisitKind.FollowUp, Opd.AppointmentStatus.InConsult, "Wound check after hernia repair");
        (withDoc.ArrivedAt, withDoc.SeenAt, withDoc.SeenBy) = (now.AddMinutes(-25), now.AddMinutes(-5), "bhall");
        var done = Appt(todaySession.Id, surgery.Id, 52, day, Opd.VisitKind.FollowUp, Opd.AppointmentStatus.Completed, "Review after colonoscopy");
        (done.ArrivedAt, done.SeenAt, done.CompletedAt, done.CompletedBy, done.Outcome, done.OutcomeNote) = (now.AddMinutes(-60), now.AddMinutes(-50), now.AddMinutes(-40), "bhall", Opd.VisitOutcome.Discharged, "Back to GP.");
        Appt(todaySession.Id, surgery.Id, 53, day.AddMinutes(90), Opd.VisitKind.New, Opd.AppointmentStatus.DidNotAttend, "Lump on back");
        Appt(todaySession.Id, surgery.Id, 54, day.AddMinutes(120), Opd.VisitKind.New, Opd.AppointmentStatus.Booked, "Varicose veins");
        // Earlier visits (sessions in the past are written directly): follow-ups now due.
        foreach (var (p, weeksAgo, weeks) in new[] { (55, 5, 6), (56, 10, 4) })
        {
            var date = _today.AddDays(-7 * weeksAgo);
            var past = new Opd.ClinicSession { ClinicId = surgery.Id, Date = date, Start = new(9, 0), End = new(12, 0), Clinician = "Dr Ben Hall", CreatedAt = now.AddDays(-7 * weeksAgo - 14), CreatedBy = "admin" };
            db.Sessions.Add(past);
            var at = NzTime.FromLocal(date, new TimeOnly(9, 0));
            var a = Appt(past.Id, surgery.Id, p, at, Opd.VisitKind.New, Opd.AppointmentStatus.Completed, "Hernia");
            (a.ArrivedAt, a.SeenAt, a.CompletedAt, a.CompletedBy, a.Outcome, a.FollowUpWeeks) = (at, at.AddMinutes(5), at.AddMinutes(30), "bhall", Opd.VisitOutcome.FollowUp, weeks);
        }
        await db.SaveChangesAsync(ct);

        async Task Book(int p, TimeOnly t, Opd.VisitKind kind, Opd.VisitMode mode, string reason)
        {
            var (a, errors) = await opd.BookAsync(new(tomorrowSession.Id, _patients[p].Id, t, kind, mode, reason), "reception", ct);
            Must(a, errors, "appointment");
        }
        await Book(57, new(9, 0), Opd.VisitKind.New, Opd.VisitMode.Video, "Pre-anaesthetic assessment – knee replacement");
        await Book(58, new(9, 30), Opd.VisitKind.New, Opd.VisitMode.Phone, "Pre-anaesthetic assessment – cataract");
        await Book(59, new(10, 0), Opd.VisitKind.New, Opd.VisitMode.InPerson, "Pre-anaesthetic assessment – sleep apnoea");
    }

    /// <summary>Bed management (0.55.0): two wards, patients in beds (one due home today), a bed being cleaned, a closed bed, and two waiting for a bed (one from ED).</summary>
    private async Task BedsAsync(CancellationToken ct)
    {
        var beds = S<BedM.BedService>();
        Ok(await beds.SaveSettingsAsync(new(4, 85), "admin", ct), "bed settings");
        async Task<List<Guid>> Ward(string code, string name, string specialty, int sort, params string[] bedCodes)
        {
            var (w, errors) = await beds.SaveWardAsync(new(null, code, name, specialty, null, true, sort), "admin", ct);
            var ward = Must(w, errors, "ward " + code);
            var ids = new List<Guid>();
            for (var i = 0; i < bedCodes.Length; i++)
            {
                var (b, e) = await beds.SaveBedAsync(new(null, ward.Id, bedCodes[i], i == 0 ? "Single room, Isolation" : null, true, i), "admin", ct);
                ids.Add(Must(b, e, "bed " + bedCodes[i]).Id);
            }
            return ids;
        }
        var surg = await Ward("SURG", "Surgical ward", "General surgery", 10, "S1", "S2", "S3", "S4", "S5", "S6", "S7", "S8");
        var med = await Ward("MED", "Medical ward", "General medicine", 20, "M1", "M2", "M3", "M4", "M5", "M6");
        async Task<Guid> In(int p, string specialty, string consultant, Guid bed, string reason)
        {
            var (a, errors) = await beds.RequestAsync(new(_patients[p].Id, BedM.AdmissionSource.Elective, specialty, consultant, reason, null), "reception", bed, ct);
            return Must(a, errors, "admission").Id;
        }
        var a1 = await In(40, "General surgery", "Dr Ben Hall", surg[1], "Laparoscopic cholecystectomy");
        await In(41, "General surgery", "Dr Ben Hall", surg[2], "Hernia repair, overnight stay");
        await In(42, "Orthopaedics", "Dr Ben Hall", surg[3], "Knee replacement");
        await In(43, "General medicine", "Dr L. Ngata", med[0], "Cellulitis, IV antibiotics");
        await In(44, "General medicine", "Dr L. Ngata", med[1], "Pneumonia");
        Ok(await beds.ExpectedDischargeAsync(a1, _today, "nurse", ct), "expected discharge");
        var gone = await In(45, "General medicine", "Dr L. Ngata", med[2], "Chest infection");
        Ok(await beds.DischargeAsync(gone, new(BedM.DischargeDestination.Home, "Oral antibiotics, GP review in a week."), "nurse", ct), "discharge"); // M3 now being cleaned
        Ok(await beds.SetBedStateAsync(surg[7], BedM.BedState.Closed, "Bed frame repair", "nurse", ct), "close bed");
        var (w1, e1) = await beds.RequestAsync(new(_patients[46].Id, BedM.AdmissionSource.Direct, "General medicine", "Dr L. Ngata", "Falls at home, needs assessment", "Low bed"), "nurse", ct: ct);
        Must(w1, e1, "bed request");
        // The ED chest-pain patient (decision to admit to Cardiology) waits for a bed, linked to the ED visit.
        var ed = S<EdM.EdService>();
        var chest = (await ed.BoardAsync(ct: ct)).Single(r => r.PatientId == _patients[30].Id);
        var (w2, e2) = await beds.RequestAsync(new(_patients[30].Id, BedM.AdmissionSource.Emergency, "Cardiology", "Dr A. Patel", chest.Complaint, "Cardiac monitoring", chest.Id), "nurse", ct: ct);
        Must(w2, e2, "ED bed request");
    }

    /// <summary>Emergency department (0.54.0): bays and five patients in the department at different stages; one has already gone home.</summary>
    private async Task EdAsync(CancellationToken ct)
    {
        var ed = S<EdM.EdService>();
        Ok(await ed.SaveSettingsAsync(new("Australasian Triage Scale", [0, 10, 30, 60, 120], 6, "Resus 1, Resus 2, Bed 1, Bed 2, Bed 3, Bed 4, Chair 1, Chair 2, Waiting room"), "admin", ct), "ED settings");
        async Task<Guid> Arrive(int p, EdM.ArrivalMode mode, string complaint)
        {
            var (a, errors) = await ed.ArriveAsync(new(_patients[p].Id, mode, complaint), "reception", ct);
            return Must(a, errors, "ED arrival").Id;
        }
        var chest = await Arrive(30, EdM.ArrivalMode.Ambulance, "Central chest pain, 1 hour");
        Ok(await ed.TriageAsync(chest, 2, "Pale, sweaty. ECG done at triage.", "nurse", ct), "ED triage");
        Ok(await ed.AssignAsync(chest, "Resus 1", "Dr A. Patel", "nurse", ct), "ED bay");
        Ok(await ed.SeenAsync(chest, "Dr A. Patel", "nurse", ct), "ED seen");
        Ok(await ed.DecideAdmitAsync(chest, "Cardiology", "nurse", ct), "ED admit");
        var wrist = await Arrive(31, EdM.ArrivalMode.WalkIn, "Fall on outstretched hand, sore wrist");
        Ok(await ed.TriageAsync(wrist, 4, "Swelling, no deformity. Analgesia given.", "nurse", ct), "ED triage");
        Ok(await ed.AssignAsync(wrist, "Chair 1", null, "nurse", ct), "ED bay");
        var fever = await Arrive(32, EdM.ArrivalMode.Referral, "Fever and cough, sent by GP");
        Ok(await ed.TriageAsync(fever, 3, null, "nurse", ct), "ED triage");
        Ok(await ed.AssignAsync(fever, "Bed 2", "Dr L. Ngata", "nurse", ct), "ED bay");
        Ok(await ed.SeenAsync(fever, "Dr L. Ngata", "nurse", ct), "ED seen");
        await Arrive(33, EdM.ArrivalMode.WalkIn, "Cut finger, kitchen knife");
        var home = await Arrive(34, EdM.ArrivalMode.WalkIn, "Insect bite, swelling");
        Ok(await ed.TriageAsync(home, 5, null, "nurse", ct), "ED triage");
        Ok(await ed.SeenAsync(home, "Dr L. Ngata", "nurse", ct), "ED seen");
        Ok(await ed.DepartAsync(home, new(EdM.EdOutcome.Discharged, "Antihistamine, advice given.", null), "nurse", ct), "ED depart");
    }

    private async Task NursingAsync(CancellationToken ct)
    {
        var staffing = S<Nur.StaffingService>();
        var s = await staffing.SettingsAsync(ct: ct);
        Ok(await staffing.SaveSettingsAsync(new(s.TheatreNurses, s.AnaestheticTechnicians, s.Stage1PatientsPerNurse, s.SedationPatientsPerNurse, s.WardPatientsPerNurse, s.AdmitMinutesBefore,
            s.Stage1MinutesGeneral, s.Stage1MinutesRegional, s.Stage1MinutesSedation, s.Stage1MinutesLocal, s.Stage2MinutesGeneral, s.Stage2MinutesRegional, s.Stage2MinutesSedation,
            s.Stage2MinutesLocal, s.ExtraCareAge, s.ExtraCareFactor, s.MinimumNurses, 8, s.LateDischargeMinutes, false, s.DueSoonDays), "admin", ct: ct), "nursing settings");

        // Staff record types and records.
        var records = S<Nur.StaffRecordsService>();
        async Task<Guid> Type(string name, Nur.StaffItemCategory c, int? months, string? required, string? skill)
        {
            var (t, errors) = await records.SaveTypeAsync(new(null, name, c, months, required, skill, true), "roster", ct);
            return Must(t, errors, "staff record type " + name).Id;
        }
        var apc = await Type("Annual practising certificate (APC)", Nur.StaffItemCategory.Registration, 12, "Nurse,Manager", null);
        var bls = await Type("Basic life support (BLS)", Nur.StaffItemCategory.Training, 12, "Nurse,Manager,AnaestheticTechnician,HealthCareAssistant", "Resuscitation");
        var als = await Type("Advanced life support (ALS)", Nur.StaffItemCategory.Training, 24, null, "Resuscitation");
        var sedation = await Type("Sedation competency", Nur.StaffItemCategory.Competency, 24, null, "Sedation");
        var pacu = await Type("Recovery (PACU) competency", Nur.StaffItemCategory.Competency, 36, null, "Recovery");
        var endo = await Type("Endoscopy competency", Nur.StaffItemCategory.Competency, 36, null, "Endoscopy");
        var atReg = await Type("Anaesthetic technician registration", Nur.StaffItemCategory.Registration, 12, "AnaestheticTechnician", "Anaesthetic assistance");
        var review = await Type("Annual performance review", Nur.StaffItemCategory.Review, 12, "Nurse,AnaestheticTechnician,HealthCareAssistant", null);
        await Type("Hand hygiene in-service", Nur.StaffItemCategory.Training, null, null, null);
        async Task Item(string staff, Guid type, int daysAgo, string? reference = null, decimal? hours = null, decimal? cost = null) =>
            Ok((await records.AddItemAsync(new(_staff[staff], type, _today.AddDays(-daysAgo), null, reference, hours, cost, null), "roster", ct)).Errors, "staff record " + staff);
        foreach (var n in new[] { "julie", "hana", "claire", "ana" })
        {
            await Item(n, apc, n == "claire" ? 340 : 120, "NCNZ " + (40000 + _rng.Next(9999)));
            await Item(n, bls, 90 + _rng.Next(150), "BLS course", 4, 95);
            await Item(n, review, 60 + _rng.Next(200));
        }
        await Item("julie", als, 300, "NZRC CORE Advanced", 8, 420);
        await Item("ana", als, 200, "NZRC CORE Advanced", 8, 420);
        await Item("ana", pacu, 400);
        await Item("hana", pacu, 700);
        await Item("claire", sedation, 150);
        await Item("ana", sedation, 500);
        await Item("claire", endo, 600);
        await Item("mark", atReg, 100, "MRTB AT");
        await Item("mark", bls, 50, "BLS course", 4, 95);
        await Item("mark", review, 100);
        await Item("tia", atReg, 200, "MRTB AT");
        await Item("tia", bls, 400, "BLS course", 4, 95); // expired – shows as overdue
        await Item("tia", review, 30);
        await Item("sue", bls, 120, "BLS course", 4, 95); // no annual review – shows as missing
        foreach (var n in new[] { "hana", "claire", "ana", "sue" }) await Item(n, (await records.TypesAsync(ct)).Single(t => t.Name.StartsWith("Hand hygiene", StringComparison.Ordinal)).Id, 20, null, 1, 0);
        Ok((await records.AddHealthAsync(new(_staff["hana"], Nur.StaffHealthKind.Immunisation, _today.AddDays(-45), "Influenza vaccine 2026 (demonstration).", null), "roster", ct)).Errors, "staff health 1");
        Ok((await records.AddHealthAsync(new(_staff["sue"], Nur.StaffHealthKind.Injury, _today.AddDays(-10), "Strained lower back moving a recliner – light duties for two weeks (demonstration).", _today.AddDays(4)), "roster", ct)).Errors, "staff health 2");

        // Pathways: written by the charge nurse, approved by the nurse manager.
        var paths = S<Nur.PathwayService>();
        Nur.StepInput St(Nur.PathwayPhase ph, string text, string? patient = null, bool required = true) => new(ph, text, required, patient, null);
        var (endoPath, e1) = await paths.CreateTemplateAsync(new("Colonoscopy and gastroscopy (sedation)", "colonoscopy,gastroscopy,endoscopy,polypectomy", "Demonstration pathway – invented.",
        [
            St(Nur.PathwayPhase.PreAdmission, "Bowel preparation instructions sent and understood", "Follow the bowel preparation instructions we send you."),
            St(Nur.PathwayPhase.Admission, "Fasting, escort and overnight carer confirmed", "Bring someone to take you home and stay with you overnight."),
            St(Nur.PathwayPhase.Admission, "IV cannula; allergies and anticoagulants checked"),
            St(Nur.PathwayPhase.Recovery, "Observations within range for 30 minutes after sedation"),
            St(Nur.PathwayPhase.Ward, "Eating and drinking without nausea", "You can eat and drink once you are awake."),
            St(Nur.PathwayPhase.Discharge, "Results and written instructions given to patient and escort", "We will explain what was found and give you written instructions."),
            St(Nur.PathwayPhase.FollowUp, "Next-day phone call", "A nurse will phone you the next working day.", false),
        ]), "nurse", ct);
        Ok(e1, "pathway 1");
        Ok(await paths.ApproveAsync(endoPath!.Value, "roster", ct), "approve pathway 1");
        var (kneePath, e2) = await paths.CreateTemplateAsync(new("Knee and shoulder arthroscopy (general anaesthetic)", "arthroscopy,knee,shoulder,menisc,acl", "Demonstration pathway – invented.",
        [
            St(Nur.PathwayPhase.Admission, "Site marked and consent checked"),
            St(Nur.PathwayPhase.Admission, "VTE risk assessed and stockings fitted"),
            St(Nur.PathwayPhase.Recovery, "Pain score 3 or less before stage 2", "We will keep you comfortable before you move to the lounge."),
            St(Nur.PathwayPhase.Recovery, "Circulation and sensation checked below the operation"),
            St(Nur.PathwayPhase.Ward, "Walking safely with crutches if needed", "A nurse will check you can walk safely, with crutches if you need them."),
            St(Nur.PathwayPhase.Discharge, "Ice, elevation and pain relief explained", "Use ice and keep your leg or arm up; take pain relief as written."),
        ]), "nurse", ct);
        Ok(e2, "pathway 2");
        Ok(await paths.ApproveAsync(kneePath!.Value, "roster", ct), "approve pathway 2");
        Ok((await paths.CreateTemplateAsync(new("Carpal tunnel release (local)", "carpal tunnel", "Draft waiting for approval (demonstration).",
            [St(Nur.PathwayPhase.Admission, "Site marked"), St(Nur.PathwayPhase.Discharge, "Hand elevation and dressing care explained", "Keep your hand up and the dressing dry.")]), "nurse", ct)).Errors, "pathway 3 draft");

        var ward = S<Nur.WardService>();
        var theatre = S<TheatreDbContext>();
        var listDays = await theatre.Sessions.AsNoTracking().Where(x => !x.IsCancelled && x.Bookings.Any()).Select(x => x.Date).Distinct().OrderBy(d => d).ToListAsync(ct);

        // Recent past lists: delay reasons for late discharges, finished pathways (one left unmarked for the audit list).
        var leftUnmarked = false;
        foreach (var day in listDays.Where(d => d < _today).TakeLast(12))
        {
            foreach (var p in await staffing.PlansAsync(day, ct: ct))
            {
                if (p.LateMinutes is not null)
                    using (At(day, 15)) Ok(await ward.SaveDischargeAsync(new(p.BookingId, null, false, Pick(Nur.WardService.DelayReasons.Where(r => r != "Other").ToList()), null), "nurse3", ct), "delay reason");
                var template = p.Procedure.Contains("scop", StringComparison.OrdinalIgnoreCase) && !p.Procedure.Contains("arthro", StringComparison.OrdinalIgnoreCase) ? endoPath
                    : p.Procedure.Contains("arthroscop", StringComparison.OrdinalIgnoreCase) ? kneePath : (Guid?)null;
                if (template is null || p.DischargedAt is null) continue;
                Guid pw;
                using (At(day, 7, 30)) { var (id, err) = await paths.StartAsync(new(p.BookingId, template.Value), "nurse", ct); Ok(err, "start pathway"); pw = id!.Value; }
                var view = (await paths.PathwayAsync(pw, ct))!;
                var skip = !leftUnmarked;
                using (At(day, 13))
                {
                    foreach (var step in view.Steps.Where(x => x.StepId is not null))
                    {
                        if (skip && step.Phase == nameof(Nur.PathwayPhase.Discharge)) continue;
                        var notDone = _rng.Next(8) == 0;
                        Ok(await paths.MarkAsync(pw, new(step.StepId, null, notDone ? Nur.StepOutcome.NotDone : Nur.StepOutcome.Done,
                            notDone ? Pick(Nur.PathwayService.VarianceCauses.Where(c => c != "Other").ToList()) : null, notDone ? "Demonstration variance." : null), "nurse3", ct), "mark pathway");
                    }
                    if (skip) leftUnmarked = true;
                    else Ok(await paths.EndAsync(pw, false, null, "nurse3", ct), "complete pathway");
                }
            }
        }

        // The next list day from today: handover, food orders, a pathway and a nurse-set discharge time.
        var next = listDays.FirstOrDefault(d => d >= _today);
        if (next != default)
        {
            var plans = await staffing.PlansAsync(next, ct: ct);
            using (At(next < _today.AddDays(1) ? _today : next.AddDays(-1), 16))
            {
                Ok((await ward.AddHandoverAsync(new(null, null, next, Nur.HandoverArea.Shift, Nur.HandoverPriority.Watch, "Recliner 3 footrest sticking – reported to maintenance (demonstration).",
                    null, null, "Use recliners 1, 2 and 4–8 until fixed.", true), "nurse", ct)).Errors, "handover shift");
                var i = 0;
                foreach (var p in plans.Take(5))
                {
                    Ok(await ward.SaveDietAsync(new(p.BookingId, i % 3 == 1 ? "Vegetarian" : i % 3 == 2 ? "Light" : "Normal", i == 2 ? ["Gluten free"] : null, i % 2 == 0 ? "Tea, milk" : "Water", false, null), "nurse", ct), "food order");
                    if (i == 0)
                        Ok((await ward.AddHandoverAsync(new(null, p.BookingId, next, Nur.HandoverArea.Admission, Nur.HandoverPriority.Urgent, "Lives alone – escort confirmed but overnight carer not yet arranged (demonstration).",
                            "Pre-admission call yesterday.", "Otherwise well.", "Confirm overnight carer before sedation.", false), "nurse", ct)).Errors, "handover urgent");
                    if (i == 1)
                    {
                        Ok((await ward.AddHandoverAsync(new(null, p.BookingId, next, Nur.HandoverArea.Ward, Nur.HandoverPriority.Routine, "Hard of hearing – speak on the left side (demonstration).",
                            null, null, null, true), "nurse", ct)).Errors, "handover ongoing");
                        Ok(await ward.SaveDischargeAsync(new(p.BookingId, p.ExpectedDischarge.AddMinutes(30), true, null, null), "nurse", ct), "discharge plan");
                    }
                    var t = p.Procedure.Contains("arthroscop", StringComparison.OrdinalIgnoreCase) ? kneePath
                        : p.Procedure.Contains("scop", StringComparison.OrdinalIgnoreCase) ? endoPath : (Guid?)null;
                    if (t is not null && (await paths.ForBookingAsync(p.BookingId, ct)).Count == 0) Ok((await paths.StartAsync(new(p.BookingId, t.Value), "nurse", ct)).Error, "next-day pathway");
                    i++;
                }
            }
        }

        // Equipment lent to patients.
        var loans = S<Nur.LoanService>();
        var items = new List<Guid>();
        foreach (var (name, cat, tag) in new[] { ("Crutches (pair)", "Mobility", "CR-01"), ("Crutches (pair)", "Mobility", "CR-02"), ("Crutches (pair)", "Mobility", "CR-03"),
                     ("Cold therapy unit", "Cold therapy", "CT-01"), ("Cold therapy unit", "Cold therapy", "CT-02"), ("Arm sling", "Support and slings", "SL-01"),
                     ("Arm sling", "Support and slings", "SL-02"), ("Shower stool", "Bathroom", "SH-01") })
        {
            var (item, errors) = await loans.SaveItemAsync(new(null, name, cat, tag, null), "nurse", ct);
            items.Add(Must(item, errors, "loan item " + tag).Id);
        }
        var discharged = await (from b in theatre.Bookings.AsNoTracking()
                                join se in theatre.Sessions.AsNoTracking() on b.SessionId equals se.Id
                                where se.Date < _today && b.Status == BookingStatus.Discharged
                                orderby se.Date descending
                                select new { b.Id, b.PatientId, se.Date }).Take(3).ToListAsync(ct);
        if (discharged.Count == 3)
        {
            using (At(discharged[0].Date, 14)) Ok(await loans.LendAsync(new(items[0], discharged[0].PatientId, discharged[0].Id, discharged[0].Date.AddDays(14), null), "nurse3", ct), "loan 1");
            using (At(discharged[2].Date, 14)) Ok(await loans.LendAsync(new(items[3], discharged[2].PatientId, discharged[2].Id, discharged[2].Date.AddDays(1), "Return the next day (demonstration)."), "nurse3", ct), "loan 2");
            using (At(discharged[1].Date, 14)) Ok(await loans.LendAsync(new(items[5], discharged[1].PatientId, discharged[1].Id, discharged[1].Date.AddDays(7), null), "nurse3", ct), "loan 3");
            var back = (await loans.LoansAsync(discharged[1].PatientId, ct)).First(l => l.ReturnedAt is null);
            Ok(await loans.ReturnAsync(back.Id, new("Good", false, null), "nurse", ct), "loan return");
        }
        Ok(await loans.WithdrawAsync(items[7], "Leg cracked – replace (demonstration).", "nurse", ct), "loan withdraw");

        // Allied health and specialist nurse registers: services, referrals (urgent, waiting, being seen, closed), contacts incl. a not-done one and a group class.
        var care = S<Nur.CareTeamService>();
        Guid Svc((Nur.CareService? s, IReadOnlyList<string> e) r, string what) => Must(r.s, r.e, what).Id;
        var physio = Svc(await care.SaveServiceAsync(new(null, "Physiotherapy", Nur.CareDiscipline.AlliedHealth, "Assessment,Treatment,Education,Group session,Phone or video contact", null, true), "admin", ct), "physio");
        Svc(await care.SaveServiceAsync(new(null, "Occupational therapy", Nur.CareDiscipline.AlliedHealth, null, null, true), "admin", ct), "OT");
        var diet = Svc(await care.SaveServiceAsync(new(null, "Dietitian", Nur.CareDiscipline.AlliedHealth, null, null, true), "admin", ct), "dietitian");
        var stoma = Svc(await care.SaveServiceAsync(new(null, "Stoma nurse", Nur.CareDiscipline.SpecialistNurse, null, null, true), "admin", ct), "stoma");
        Svc(await care.SaveServiceAsync(new(null, "Wound care nurse", Nur.CareDiscipline.SpecialistNurse, null, null, true), "admin", ct), "wound");
        Svc(await care.SaveServiceAsync(new(null, "Infection prevention nurse", Nur.CareDiscipline.SpecialistNurse, null, null, true), "admin", ct), "IPC");
        Guid Ref((Nur.CareReferral? r, IReadOnlyList<string> e) x, string what) => Must(x.r, x.e, what).Id;
        Guid r1, r2, r3, r4;
        using (At(_today.AddDays(-6), 10)) r1 = Ref(await care.ReferAsync(new(physio, _patients[3].Id, null, Nur.CarePriority.Routine, "Mobilise and crutch training after knee arthroscopy (demonstration)."), "nurse", ct), "ref 1");
        using (At(_today.AddDays(-5), 11)) r2 = Ref(await care.ReferAsync(new(diet, _patients[8].Id, null, Nur.CarePriority.Soon, "Low appetite and weight loss before bowel surgery (demonstration)."), "nurse", ct), "ref 2");
        using (At(_today.AddDays(-3), 9)) r3 = Ref(await care.ReferAsync(new(stoma, _patients[12].Id, null, Nur.CarePriority.Routine, "Stoma siting and teaching (demonstration)."), "hreid", ct), "ref 3");
        using (At(_today.AddDays(-1), 15)) r4 = Ref(await care.ReferAsync(new(physio, _patients[19].Id, null, Nur.CarePriority.Urgent, "Falls risk – unsteady after sedation (demonstration)."), "nurse", ct), "ref 4");
        using (At(_today.AddDays(-5), 14)) Ok((await care.RecordAsync(new(physio, r1, null, null, null, _today.AddDays(-5), "Assessment", 45, 1, true, null, "Crutches fitted", null, null), "physio", ct)).Errors, "contact 1");
        using (At(_today.AddDays(-2), 14)) Ok((await care.RecordAsync(new(physio, r1, null, null, null, _today.AddDays(-2), "Treatment", 30, 1, true, null, null, null, "Stairs practised."), "physio", ct)).Errors, "contact 2");
        using (At(_today.AddDays(-4), 10)) Ok((await care.RecordAsync(new(diet, r2, null, null, null, _today.AddDays(-4), "Assessment", 0, 1, false, Nur.CareTeamService.NotDoneReasons[0], null, null, null), "nurse", ct)).Errors, "contact 3");
        using (At(_today.AddDays(-2), 11)) Ok((await care.RecordAsync(new(stoma, r3, null, null, null, _today.AddDays(-2), "Education", 60, 1, true, null, "Stoma starter kit", 45m, null), "nurse", ct)).Errors, "contact 4");
        using (At(_today.AddDays(-1), 9)) Ok(await care.CloseAsync(r3, false, "Confident with stoma care; community stoma nurse informed (demonstration).", "nurse", ct), "close ref 3");
        using (At(_today.AddDays(-3), 16)) Ok((await care.RecordAsync(new(physio, null, null, null, null, _today.AddDays(-3), "Group session", 60, 6, true, null, null, null, "Pre-operative knee class (demonstration)."), "physio", ct)).Errors, "group class");
        _ = r4;
    }

    // ------------------------------------------------------------------ Prescribing and barcode medicine checks (0.31.0)
    private async Task PrescribingAsync(CancellationToken ct)
    {
        var rx = S<BrightPAS.Modules.Prescribing.PrescriptionService>();
        Ok(await rx.SaveSettingsAsync(new(BrightPAS.Modules.Prescribing.BcmaMode.Advise, false, BrightPAS.Modules.Prescribing.NzepsProvider.Simulator, null, null, null, "F99999-D", null), "admin", ct), "prescribing settings");
        foreach (var (user, name, cpn, scope) in new[] { ("hreid", "Dr Hamish Reid", "11HRDA", "Medical practitioner"), ("pnatarajan", "Dr Priya Natarajan", "22PNTA", "Medical practitioner"),
                     ("fgrant", "Dr Fiona Grant", "33FGRA", "Medical practitioner"), ("bkowalski", "Dr Ben Kowalski", "44BKWA", "Medical practitioner") })
            Ok((await rx.SavePrescriberAsync(null, new(user, name, cpn, "DEMO", scope, true), "admin", ct)).Errors, "prescriber " + user);
        var emr = S<Emr.EmrDbContext>();
        var episodes = await emr.Episodes.AsNoTracking().Where(e => e.Stage == Emr.EpisodeStage.Discharged).ToListAsync(ct);
        episodes = [.. episodes.OrderByDescending(e => e.DischargedAt).Take(3)];
        var db = S<BrightPAS.Modules.Prescribing.RxDbContext>();
        var cef = await S<Meds.MedicinesDbContext>().Gtins.AsNoTracking().Where(g => g.Gtin == "09400000000016").Select(g => (Guid?)g.MedicineId).FirstOrDefaultAsync(ct);
        var k = 0;
        foreach (var e in episodes)
        {
            var at = e.AdmittedAt ?? e.DischargedAt ?? _clock.GetUtcNow();
            // Orders written on the day (history): cefazolin once (given) and paracetamol as needed (stopped at discharge).
            db.Orders.Add(new BrightPAS.Modules.Prescribing.MedOrder
            {
                PatientId = e.PatientId,
                EpisodeId = e.Id,
                MedicineId = cef,
                Medicine = "Cefazolin 2 g injection",
                Dose = "2 g",
                Route = "IV",
                Kind = BrightPAS.Modules.Prescribing.OrderKind.Once,
                Indication = "Surgical prophylaxis",
                Status = BrightPAS.Modules.Prescribing.OrderStatus.Given,
                PrescribedAt = at,
                PrescribedBy = "fgrant",
                TimesGiven = 1,
                LastGivenAt = at.AddMinutes(30)
            });
            db.Orders.Add(new BrightPAS.Modules.Prescribing.MedOrder
            {
                PatientId = e.PatientId,
                EpisodeId = e.Id,
                Medicine = "Paracetamol 1 g tablet",
                Dose = "1 g",
                Route = "Oral",
                Kind = BrightPAS.Modules.Prescribing.OrderKind.AsNeeded,
                Frequency = "6-hourly, max 4 g in 24 h",
                Indication = "Pain",
                Status = BrightPAS.Modules.Prescribing.OrderStatus.Stopped,
                PrescribedAt = at,
                PrescribedBy = "fgrant",
                StoppedAt = e.DischargedAt,
                StoppedBy = "hreid",
                StopReason = "Discharged home"
            });
            var med = await emr.Medications.AsNoTracking().Where(m => m.EpisodeId == e.Id && m.Medicine == "Cefazolin").Select(m => (Guid?)m.Id).FirstOrDefaultAsync(ct);
            db.Scans.Add(new BrightPAS.Modules.Prescribing.BcmaScan
            {
                PatientId = e.PatientId,
                EpisodeId = e.Id,
                MedicationId = med,
                Medicine = "Cefazolin",
                At = at.AddMinutes(30),
                User = "nurse2",
                Mode = BrightPAS.Modules.Prescribing.BcmaMode.Advise,
                PatientScanned = true,
                PatientMatched = true,
                PackScanned = k != 1,
                Gtin = k != 1 ? "09400000000016" : null,
                Batch = k != 1 ? "DEMO" + (k + 1) : null,
                Expiry = k != 1 ? _today.AddMonths(18) : null,
                PackMatched = k != 1 ? true : null,
                Result = k == 1 ? BrightPAS.Modules.Prescribing.BcmaResult.Warnings : BrightPAS.Modules.Prescribing.BcmaResult.Clear,
                Findings = k == 1 ? "Info: Wristband scanned – right patient.\nWarn: The medicine pack was not scanned." : "Info: Wristband scanned – right patient.\nInfo: Pack scanned – Cefazolin 2 g injection."
            });
            k++;
        }
        await db.SaveChangesAsync(ct);
        // Discharge prescriptions for the two most recent: one sent through the simulator, one still a draft for the prescriber to sign.
        for (var i = 0; i < Math.Min(2, episodes.Count); i++)
        {
            var e = episodes[i];
            var (p, errors) = await rx.CreateAsync(new(e.PatientId, e.Id, "DEMONSTRATION – invented prescription.",
                [new(null, "Paracetamol 500 mg tablet", "Take 2 tablets every 6 hours when needed for pain. No more than 8 tablets in 24 hours.", 40, "tablet", 0, false),
                 new(null, "Ibuprofen 400 mg tablet", "Take 1 tablet three times a day with food for 3 days, then when needed.", 15, "tablet", 0, false)]), "hreid", ct);
            Ok(errors, "demo prescription");
            if (i == 0) Ok((await rx.SignAsync(p!.Id, "hreid", ct)).Error, "sign demo prescription");
        }
    }

    /// <summary>A one-page PDF standing in for a scanned paper consent form.</summary>
    private static readonly byte[] DemoPaperConsent = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n2 0 obj<</Type/Pages/Kids[3 0 R]/Count 1>>endobj\n3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 595 842]>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF\n");

    private async Task BillingAsync(CancellationToken ct)
    {
        var svc = S<BillingService>();
        var i = 0;
        foreach (var (b, s, fee) in _done.OrderBy(d => d.Session.Date))
        {
            i++;
            var payer = b.Payment switch { PaymentType.Insurer => Payer.Insurer, PaymentType.Acc => Payer.Acc, PaymentType.HealthNz => Payer.HealthNz, _ => Payer.SelfFunded };
            var lines = new List<LineInput> { new("FAC-DAY", null, 1, null), new(fee, null, fee == "FAC-TH30" ? Math.Max(1, b.DurationMinutes / 30) : 1, null), new("CONS", null, 1, null) };
            if (b.Procedure.Contains("polypectomy") || b.Procedure.Contains("BCC") || b.Procedure.Contains("lesion")) lines.Add(new("HISTO", null, 1, null));
            var surgeon = _clinName(KeyOf(s.SurgeonId));
            var anaes = s.AnaesthetistId is { } a ? _clinName(KeyOf(a)) : null;
            var insurer = payer == Payer.Insurer ? Pick(new[] { "Southern Cross", "nib", "AIA", "Partners Life" }) : payer == Payer.Acc ? "ACC" : payer == Payer.HealthNz ? "Health NZ Nelson Marlborough" : null;
            var ref_ = payer switch { Payer.Insurer => $"PA{700000 + i * 17}", Payer.Acc => $"ACC{4100000 + i * 29}", Payer.HealthNz => $"HNZ-{9000 + i}", _ => null };
            BillingDocument inv;
            if (payer == Payer.SelfFunded && i % 2 == 0)
            {
                BillingDocument est;
                using (At(s.Date.AddDays(-20), 11))
                {
                    var (e, errors) = await svc.CreateAsync(DocumentKind.Estimate, new NewDocument(b.PatientId, payer, insurer, ref_, surgeon, anaes, "Estimate valid 30 days", lines, b.Id), "finance", ct);
                    est = Must(e, errors, "estimate");
                    Ok(await svc.SetStatusAsync(est.Id, DocumentStatus.Issued, null, "finance", ct), "issue estimate");
                }
                using (At(s.Date.AddDays(-16), 15)) Ok(await svc.SetStatusAsync(est.Id, DocumentStatus.Accepted, null, "reception", ct), "accept estimate");
                using (At(s.Date.AddDays(1), 10)) { var (x, err) = await svc.InvoiceFromEstimateAsync(est.Id, "finance", ct); Ok(err, "invoice from estimate"); inv = x!; }
            }
            else
                using (At(s.Date.AddDays(1), 10))
                {
                    var (x, errors) = await svc.CreateAsync(DocumentKind.Invoice, new NewDocument(b.PatientId, payer, insurer, ref_, surgeon, anaes, null, lines, b.Id), "finance", ct);
                    inv = Must(x, errors, "invoice");
                }
            using (At(s.Date.AddDays(1), 10, 30)) Ok(await svc.SetStatusAsync(inv.Id, DocumentStatus.Issued, null, "finance", ct), "issue invoice");
            var total = (await svc.GetAsync(inv.Id, "finance", null, ct)) is { } d ? BillingService.Calculate(d).Total : 0m;
            var age = _today.DayNumber - s.Date.DayNumber;
            var method = payer switch { Payer.Insurer => PaymentMethod.Insurer, Payer.Acc => PaymentMethod.Acc, Payer.HealthNz => PaymentMethod.BankTransfer, _ => i % 3 == 0 ? PaymentMethod.CreditCard : PaymentMethod.Eftpos };
            if (age > 25 || (age > 6 && i % 3 != 0))
            {
                var paidOn = s.Date.AddDays(Math.Min(age, 5 + i % 20));
                if (i % 9 == 0)
                {
                    using (At(paidOn, 14)) Ok(await svc.RecordPaymentAsync(inv.Id, new NewPayment(paidOn, Math.Round(total * 0.6m, 2), method, ref_ ?? "EFTPOS"), "finance", ct), "part payment");
                }
                else if (!(age > 40 && i % 11 == 0)) // a couple left overdue
                    using (At(paidOn, 14)) Ok(await svc.RecordPaymentAsync(inv.Id, new NewPayment(paidOn, total, method, ref_ ?? (method == PaymentMethod.Eftpos ? "EFTPOS" : "Visa")), "finance", ct), "payment");
            }
        }
        // Estimates for upcoming self-funded surgery: issued, accepted and one declined.
        var j = 0;
        foreach (var (b, s, fee) in _upcoming.Where(u => u.Booking.Payment is PaymentType.SelfFunded or PaymentType.Insurer).Take(18))
        {
            j++;
            using (At(_today.AddDays(-10 + Math.Min(9, j / 2)), 11))
            {
                var payer = b.Payment == PaymentType.Insurer ? Payer.Insurer : Payer.SelfFunded;
                var (e, errors) = await svc.CreateAsync(DocumentKind.Estimate, new NewDocument(b.PatientId, payer, payer == Payer.Insurer ? "Southern Cross" : null, payer == Payer.Insurer ? $"PA{810000 + j}" : null,
                    _clinName(KeyOf(s.SurgeonId)), s.AnaesthetistId is { } a ? _clinName(KeyOf(a)) : null, null,
                    [new("FAC-DAY", null, 1, null), new(fee, null, fee == "FAC-TH30" ? Math.Max(1, b.DurationMinutes / 30) : 1, null), new("CONS", null, 1, null)], b.Id), "finance", ct);
                var est = Must(e, errors, "upcoming estimate");
                if (j % 6 == 5) continue; // draft
                Ok(await svc.SetStatusAsync(est.Id, DocumentStatus.Issued, null, "finance", ct), "issue upcoming estimate");
                if (j % 3 == 0) Ok(await svc.SetStatusAsync(est.Id, DocumentStatus.Accepted, null, "reception", ct), "accept upcoming estimate");
                if (j == 7) Ok(await svc.SetStatusAsync(est.Id, DocumentStatus.Declined, null, "reception", ct), "decline estimate");
            }
        }
        // Consultation invoices.
        using (At(_today.AddDays(-5), 16))
            for (var k = 0; k < 6; k++)
            {
                var (x, errors) = await svc.CreateAsync(DocumentKind.Invoice, new NewDocument(P(60 + k).Id, Payer.SelfFunded, null, null, _clinName(Pick(new[] { "reid", "whitaker", "tipene" })), null, null,
                    [new("CONSULT", null, 1, null)]), "finance", ct);
                var inv = Must(x, errors, "consult invoice");
                Ok(await svc.SetStatusAsync(inv.Id, DocumentStatus.Issued, null, "finance", ct), "issue consult invoice");
                if (k % 2 == 0) Ok(await svc.RecordPaymentAsync(inv.Id, new NewPayment(_today.AddDays(-5), 299m, PaymentMethod.Eftpos, "EFTPOS"), "reception", ct), "consult payment");
            }
    }

    private static string Oru(string control, string nhi, string family, string given, DateOnly dob, char sex, DateTimeOffset at, string test, string code, IEnumerable<(string Code, string Name, string Value, string Units, string Range, string Flag)> obs, string? note = null, string status = "F") =>
        $"MSH|^~\\&|DELTA|AWANUI-NELSON|BrightPAS|TDS|{at:yyyyMMddHHmm}||ORU^R01|{control}|P|2.4\r" +
        $"PID|1||{nhi}^^^NHI^NHI||{family.ToUpperInvariant()}^{given}||{dob:yyyyMMdd}|{sex}\r" +
        $"OBR|1|TDS{control}|{control}A|{code}^{test}|||{at.AddHours(-20):yyyyMMddHHmm}|||||||||11DEMA^REID^HAMISH^^^DR||||||{at:yyyyMMddHHmm}|||{status}\r" +
        string.Concat(obs.Select((o, i) => $"OBX|{i + 1}|{(o.Units.Length == 0 && !decimal.TryParse(o.Value, out _) ? "FT" : "NM")}|{o.Code}^{o.Name}||{o.Value}|{o.Units}|{o.Range}|{o.Flag}|||F\r")) +
        (note is null ? "" : $"NTE|1||{note}\r");

    private async Task LabsAsync(CancellationToken ct)
    {
        var svc = S<LabService>();
        var n = 0;
        var subjects = _upcoming.Where(u => u.Session.Date <= _today.AddDays(10)).Select(u => u.Booking.PatientId).Distinct().Take(10)
            .Concat(_done.Where(d => d.Booking.Procedure.Contains("polypectomy") || d.Booking.Procedure.Contains("lesion") || d.Booking.Procedure.Contains("carcinoma")).Select(d => d.Booking.PatientId).Distinct().Take(5)).ToList();
        foreach (var pid in subjects)
        {
            n++;
            var p = await S<PatientsDbContext>().Patients.AsNoTracking().SingleAsync(x => x.Id == pid, ct);
            if (p.Nhi is null) continue;
            var at = NzTime.FromLocal(_today.AddDays(-(n % 9) - 1).ToDateTime(new TimeOnly(10 + n % 6, 15)));
            var sex = p.Sex == BirthSex.Female ? 'F' : 'M';
            string raw = n switch
            {
                <= 10 when n % 3 == 1 => Oru($"DL{26000 + n}", p.Nhi, p.FamilyName, p.GivenNames, p.DateOfBirth, sex, at, "Full blood count", "CBC",
                    [("718-7", "Haemoglobin", n == 4 ? "98" : "138", "g/L", "115-155", n == 4 ? "L" : "N"), ("6690-2", "White cells", "6.8", "x10*9/L", "4.0-11.0", "N"), ("777-3", "Platelets", "254", "x10*9/L", "150-400", "N")],
                    n == 4 ? "Mild anaemia – suggest iron studies" : null),
                <= 10 when n % 3 == 2 => Oru($"DL{26000 + n}", p.Nhi, p.FamilyName, p.GivenNames, p.DateOfBirth, sex, at, "Renal function and electrolytes", "U&E",
                    [("2951-2", "Sodium", "139", "mmol/L", "135-145", "N"), ("2823-3", "Potassium", n == 5 ? "5.9" : "4.2", "mmol/L", "3.5-5.2", n == 5 ? "H" : "N"), ("2160-0", "Creatinine", "84", "umol/L", "45-90", "N"),
                     ("33914-3", "eGFR", ">90", "mL/min/1.73m2", ">60", "N")]),
                <= 10 => Oru($"DL{26000 + n}", p.Nhi, p.FamilyName, p.GivenNames, p.DateOfBirth, sex, at, "Coagulation screen", "COAG",
                    [("34714-6", "INR", n == 6 ? "2.6" : "1.0", "", "0.8-1.2", n == 6 ? "H" : "N"), ("14979-9", "APTT", "29", "s", "25-37", "N")], n == 6 ? "Patient on warfarin?" : null),
                _ => Oru($"DL{26000 + n}", p.Nhi, p.FamilyName, p.GivenNames, p.DateOfBirth, sex, at, "Histology", "HISTO",
                    [("22637-3", "Pathology report", n % 2 == 0 ? "Tubular adenoma with low-grade dysplasia. Completely excised." : "Basal cell carcinoma, nodular type. Margins clear (closest 2 mm).", "", "", "N")]),
            };
            var r = await svc.IngestAsync(raw, "Delta lab (demo)", "lab-interface", ct);
            if (r.Outcome != LabMessageOutcome.Accepted) throw new InvalidOperationException("Demo data – lab result: " + r.Error);
            if (n % 9 > 3)
                foreach (var id in r.ReportIds)
                    using (At(DateOnly.FromDateTime(at.Date).AddDays(1) > _today ? _today : DateOnly.FromDateTime(at.Date).AddDays(1), 9)) Ok(await svc.AcknowledgeAsync(id, n > 10 ? "hreid" : "nurse", n == 4 ? "Iron studies requested" : "Reviewed", ct), "acknowledge result");
        }
        // One result the lab sent for someone who is not a TDS patient (needs matching by hand).
        var unknown = Oru("DL26999", "ZZZ0024", "UNKNOWN", "Pat", new DateOnly(1971, 3, 3), 'F', _clock.GetUtcNow().AddHours(-5), "Full blood count", "CBC",
            [("718-7", "Haemoglobin", "131", "g/L", "115-155", "N")]);
        await svc.IngestAsync(unknown, "Delta lab (demo)", "lab-interface", ct);
    }

    private async Task LettersAsync(CancellationToken ct)
    {
        var letters = S<Let.LetterService>();
        var hl = S<Let.HealthLinkService>();
        var refs = await S<ReferralsDbContext>().Referrals.AsNoTracking().ToListAsync(ct);
        foreach (var r in refs.Where(r => r.Status is ReferralStatus.Accepted or ReferralStatus.Declined))
            using (At(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(r.TriagedAt ?? _clock.GetUtcNow(), _clock.LocalTimeZone).DateTime), 17))
            {
                var (l, errors) = await letters.CreateDraftAsync(new Let.NewLetter(r.PatientId, r.Status == ReferralStatus.Accepted ? "REFACK" : "REFDEC", null, r.Id), "reception", null, ct);
                var letter = Must(l, errors, "referral letter");
                Ok(await letters.FinaliseAsync(letter.Id, "reception", ct), "finalise letter");
                Ok(await letters.RecordPrintAsync(letter.Id, "reception", ct), "print letter");
            }
        var i = 0;
        foreach (var (b, s, _) in _upcoming.OrderBy(u => u.Session.Date).Take(16))
        {
            i++;
            using (At(_today.AddDays(-Math.Min(8, i)), 15))
            {
                var (l, errors) = await letters.CreateDraftAsync(new Let.NewLetter(b.PatientId, i % 2 == 0 ? "APPT" : "ADMIT", b.Id, null), "reception", null, ct);
                var letter = Must(l, errors, "booking letter");
                if (i % 5 == 0) continue; // draft waiting to be checked
                Ok(await letters.FinaliseAsync(letter.Id, "reception", ct), "finalise booking letter");
                Ok(await letters.RecordPrintAsync(letter.Id, "reception", ct), "print booking letter");
                if (i % 3 != 0) continue;
                var (gl, gerrors) = await letters.CreateDraftAsync(new Let.NewLetter(b.PatientId, "GPBOOK", b.Id, null), "reception", null, ct);
                var gp = Must(gl, gerrors, "GP letter");
                Ok(await letters.FinaliseAsync(gp.Id, "reception", ct), "finalise GP letter");
                var (ok, msg) = await hl.SendAsync(gp.Id, "reception", ct);
                if (!ok) log.LogInformation("Demo GP letter not sent: {Message}", msg);
            }
        }
    }

    // ------------------------------------------------------------------ patient records, portal

    private async Task PatientRecordsAsync(CancellationToken ct)
    {
        var docs = S<DocumentService>();
        var org = (await S<OrganisationService>().MainSiteAsync(ct))!.Value;
        var lh = new Pdf.LetterheadData("Richmond Family Health (demo)", "20 Queen Street, Richmond 7020", "03 555 0211", "richfam@demo.brightpas.nz");
        var refs = await S<ReferralsDbContext>().Referrals.AsNoTracking().OrderBy(r => r.ReceivedOn).ToListAsync(ct);
        var k = 0;
        foreach (var r in refs.Take(12))
        {
            k++;
            var p = await S<PatientsDbContext>().Patients.AsNoTracking().SingleAsync(x => x.Id == r.PatientId, ct);
            var body = $"Dear {_clinName(KeyOf(r.SpecialistId))}\n\nRe: {p.GivenNames} {p.FamilyName}, DOB {p.DateOfBirth:d MMM yyyy}, NHI {p.Nhi ?? "not known"}\n\n" +
                       $"Thank you for seeing this patient. {r.Reason}.\n\nPast history: hypertension, well controlled. Medicines: cilazapril 2.5 mg daily. No known drug allergies.\n\n" +
                       "I would be grateful for your assessment and management.\n\nKind regards\n\n" + r.ReferrerName;
            var pdf = Pdf.PdfReports.Letter(lh, new Pdf.LetterData($"GP-{r.Number}", _clinName(KeyOf(r.SpecialistId)), org.Site.Name, "Referral", body, new DateTimeOffset(r.ReceivedOn.ToDateTime(new TimeOnly(9, 0))), false, r.ReferrerName), null);
            using (At(r.ReceivedOn, 10, 20))
                Ok((await docs.AddAsync(new NewPatientDocument(r.PatientId, null, DocumentCategory.Referral, $"GP referral {r.Number}", $"referral-{r.Number}.pdf", Convert.ToBase64String(pdf), DocumentSource.Scan), "reception", ct: ct)).Errors, "referral document");
        }
        foreach (var (b, s, _) in _done.Take(6))
        {
            var pdf = Pdf.PdfReports.Letter(new Pdf.LetterheadData("Tasman Day Surgery (DEMO)", "1 Demonstration Way, Richmond", "03 555 0100", null),
                new Pdf.LetterData($"CONSENT-{b.Id.ToString()[..6]}", "Patient", null, "Consent to treatment", $"I consent to: {b.Procedure}.\n\nRisks discussed: bleeding, infection, pain, need for further surgery.\n\nSigned by the patient and {_clinName(KeyOf(s.SurgeonId))}.",
                NzTime.FromLocal(s.Date.ToDateTime(new TimeOnly(7, 30))), false, _clinName(KeyOf(s.SurgeonId))), null);
            using (At(s.Date, 7, 45))
                Ok((await docs.AddAsync(new NewPatientDocument(b.PatientId, b.Id, DocumentCategory.Consent, "Signed consent", "consent.pdf", Convert.ToBase64String(pdf), DocumentSource.Scan), "nurse", ct: ct)).Errors, "consent document");
        }

        // Identity work for the Privacy Officer: a spelling correction and a likely duplicate registration.
        var ids = S<IdentityService>();
        using (At(_today.AddDays(-1), 11))
        {
            Ok((await ids.RequestCorrectionAsync(new CorrectionRequest(P(14).Id, null, "Ji-woo Grace", null, null, null, false, "Patient advised her middle name was missed at registration", "Driver licence sighted"), "reception", ct)).Errors, "identity correction");
            var original = P(45); // registered without an NHI, like the duplicate
            var r = await S<PatientService>().RegisterAsync(new PatientRegistration(original.FamilyName, original.GivenNames.Split(' ')[0], original.DateOfBirth, original.Sex, MobilePhone: original.MobilePhone,
                City: original.City, ConfirmedNotDuplicate: true), "reception2", ct);
            var dup = Must(r.Patient, r.Errors, "duplicate registration");
            Ok((await ids.RequestMergeAsync(new MergeRequest(original.Id, dup.Id, "Registered twice at front desk – same DOB, mobile and address"), "reception", ct)).Errors, "merge request");
        }
    }

    // ------------------------------------------------------------------ bookings from specialists' rooms (0.28.0)

    private async Task EBookingsAsync(CancellationToken ct)
    {
        var svc = S<EB.EBookingService>();
        var reid = _clin["reid"]; var whitaker = _clin["whitaker"];
        var mine = new[] { reid, whitaker };
        var lh = new Pdf.LetterheadData("Nelson Surgical Rooms (demo)", "12 Hardy Street, Nelson 7010", "03 555 0300", "bookings@nelsonsurgical.demo.brightpas.nz");
        string Letter(string to, string re, string text, string from) => Convert.ToBase64String(Pdf.PdfReports.Letter(lh,
            new Pdf.LetterData("ROOMS", to, "Tasman Day Surgery", "Booking request", $"Re: {re}\n\n{text}\n\nKind regards\n\n{from}", _clock.GetUtcNow(), false, from), null));
        var newNhis = TestNhis().Where((_, i) => i % 3 == 1).Take(3).ToList();
        EB.EBookingInput Input(Guid spec, string? nhi, string family, string given, DateOnly dob, BirthSex sex, string procedure, int minutes, Funder funder, string? funderRef, string? insurer,
            int asa, decimal weight, decimal height, string? allergies, bool consent, string notes, Laterality side = Laterality.NotApplicable, bool anticoag = false, string? files = null) =>
            new(spec, "Nelson Surgical Rooms (demo)", "Rachel Moore", "03 555 0300", "bookings@nelsonsurgical.demo.brightpas.nz", nhi, family, given, dob, sex, "021 555 0" + dob.Day.ToString("00", System.Globalization.CultureInfo.InvariantCulture) + "1",
                null, "4 Demo Street", "Stoke", "Nelson", "7011", null, ServiceType.Surgical, null, procedure, side, AnaestheticType.General, minutes, Priority.Routine, funder, funderRef, insurer,
                _today.AddDays(10), _today.AddDays(70), "Prefers mornings; away the week of " + _today.AddDays(30).ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture), notes,
                weight, height, asa, false, false, anticoag, anticoag ? "Apixaban 5 mg twice daily" : null, allergies, asa > 1 ? "Hypertension" : null, true, consent, consent ? _today.AddDays(-12) : null,
                null, files is null ? null : [new EB.EBookingFileInput(DocumentCategory.Referral, "booking-letter.pdf", files)]);

        // 1. A new patient, waiting for the booking office (with the rooms' letter).
        using (At(_today.AddDays(-1), 9, 40))
        {
            var r = await svc.SubmitAsync(Input(reid, newNhis[0], "Hollis", "Margaret Anne", new DateOnly(1961, 4, 18), BirthSex.Female, "Laparoscopic cholecystectomy", 75, Funder.Insurer, "SX-448120", "Southern Cross",
                2, 84, 165, null, true, "Recurrent biliary colic, ultrasound-proven gallstones. Fit and well otherwise.",
                files: Letter("Tasman Day Surgery booking office", "Margaret Hollis – laparoscopic cholecystectomy", "Please book Mrs Hollis for a laparoscopic cholecystectomy. Southern Cross approval attached.", "Dr Hamish Reid")),
                EB.EBookingSource.Portal, "pa", mine, ct);
            Ok(r.Errors, "booking request 1");
        }
        // 2. An existing patient – the booking office has asked about the blood thinner.
        var known = _patients[8];
        using (At(_today.AddDays(-3), 14, 5))
        {
            var r = await svc.SubmitAsync(Input(whitaker, known.Nhi, known.FamilyName, known.GivenNames, known.DateOfBirth, known.Sex, "Carpal tunnel release", 30, Funder.SelfPay, null, null,
                3, 96, 172, "Penicillin – rash", true, "Severe right carpal tunnel syndrome, nerve conduction confirmed.", Laterality.Right, anticoag: true), EB.EBookingSource.Portal, "pa", mine, ct);
            var req = Must(r.Request, r.Errors, "booking request 2");
            using (At(_today.AddDays(-2), 10, 15))
                Ok(await svc.AddMessageAsync(req.Id, "Thanks – who is managing the apixaban stopping plan, and has a cardiologist been involved? We need this before booking.", true, "reception", null, ct), "query");
        }
        // 3. Accepted onto the waitlist (matched to the registered patient, letter filed).
        var acc = _patients[11];
        using (At(_today.AddDays(-6), 11, 0))
        {
            var r = await svc.SubmitAsync(Input(reid, acc.Nhi, acc.FamilyName, acc.GivenNames, acc.DateOfBirth, acc.Sex, "Inguinal hernia repair (laparoscopic)", 60, Funder.Acc, "ACC-7731045", null,
                1, 78, 180, null, true, "Right inguinal hernia after lifting at work. ACC claim accepted.", Laterality.Right,
                files: Letter("Tasman Day Surgery booking office", $"{acc.GivenNames} {acc.FamilyName} – hernia repair", "ACC claim accepted. Please book at the next available list.", "Dr Hamish Reid")),
                EB.EBookingSource.Portal, "pa", mine, ct);
            var req = Must(r.Request, r.Errors, "booking request 3");
            using (At(_today.AddDays(-5), 9, 30))
            {
                Ok(await svc.MatchPatientAsync(req.Id, acc.Id, "reception", ct), "match patient");
                var (_, errors) = await svc.AcceptAsync(req.Id, new EB.EBookingAccept(null, Laterality.Right, AnaestheticType.General, 60, Priority.Routine, "Booked from rooms request"), "reception", ct);
                Ok(errors, "accept booking request");
            }
        }
        // 4. Declined.
        using (At(_today.AddDays(-8), 15, 20))
        {
            var r = await svc.SubmitAsync(Input(whitaker, newNhis[1], "Brennan", "Owen", new DateOnly(1948, 9, 2), BirthSex.Male, "Total shoulder replacement", 150, Funder.Insurer, null, "nib",
                4, 121, 178, null, false, "Severe glenohumeral arthritis. Home oxygen at night."), EB.EBookingSource.Portal, "pa", mine, ct);
            var req = Must(r.Request, r.Errors, "booking request 4");
            using (At(_today.AddDays(-7), 9, 10))
                Ok(await svc.DeclineAsync(req.Id, "ASA 4 with home oxygen – not suitable for day surgery at TDS. Please refer to Nelson Hospital.", "reception", ct), "decline");
        }
        // 5. From a practice system: an HL7 REF^I12 dropped into the folder (imported here directly).
        using (At(_today, 7, 50))
        {
            var dob = new DateOnly(1979, 11, 23);
            var hl7 = string.Join("\r", [
                $"MSH|^~\\&|GASTROPMS|TASMAN GASTRO|BRIGHTPAS|TDS|{_today:yyyyMMdd}0745||REF^I12^REF_I12|GP{_today:yyyyMMdd}01|P|2.4",
                $"RF1|A|R|SURG|||TG-55120|{_today:yyyyMMdd}||||TG-55120",
                $"PRD|RP|Lindqvist^Sarah^^^Dr|||03 555 0410^^^gastro@demo.brightpas.nz||15DEME",
                $"PRD|RT|Lindqvist^Sarah^^^Dr|||||15DEME",
                $"PID|1||{newNhis[2]}^^^NHI^NH||Tane^Wiremu^James||{dob:yyyyMMdd}|M|||22 Example Road^^Richmond^^7020||021 555 0123",
                "PR1|1||COLON^Colonoscopy",
                "DG1|1||K92.1^Iron deficiency anaemia",
                "AL1|1|DA|^Latex",
                "OBX|1|NM|29463-7^Body weight||88|kg",
                "OBX|2|NM|8302-2^Body height||176|cm",
                "NTE|1||Positive FIT from the bowel screening programme.",
                "IN1|1|SC|SX|Southern Cross||||||||||PA-90210",
            ]);
            var imp = await S<EB.EBookingImporter>().ImportAsync("tasman-gastro-20261125.hl7", System.Text.Encoding.UTF8.GetBytes(hl7), "", ct);
            Ok(imp.Problems, "HL7 booking import");
        }
    }

    private async Task PortalAsync(CancellationToken ct)
    {
        var portal = S<Por.PortalService>();
        Ok(await portal.AddDelegateAsync("pa", _clin["reid"], Actor, ct), "PA link");
        Ok(await portal.AddDelegateAsync("pa", _clin["whitaker"], Actor, ct), "PA link");
        var i = 0;
        foreach (var (b, s, _) in _upcoming.Where(u => u.Session.Date > _today.AddDays(3)).Take(5))
        {
            i++;
            var p = await S<PatientsDbContext>().Patients.AsNoTracking().SingleAsync(x => x.Id == b.PatientId, ct);
            using (At(_today.AddDays(-3), 12))
            {
                var (token, _, err) = await portal.CreateLinkAsync(p.Id, "reception", ct: ct);
                Ok(err, "portal link");
                if (i > 2) continue;
                var (access, _, openErr) = await portal.OpenAsync(token!, p.DateOfBirth, "203.0.113.10", ct);
                if (access is null) throw new InvalidOperationException("Demo data – portal open: " + openErr);
                var (req, rerr) = await portal.AddRequestAsync(access, p.Id, i == 1
                    ? new Por.PortalRequestCreate(Por.PortalRequestKind.ChangeAppointment, b.Id, "Could I please have a later time on the day? I need to drop the kids at school.")
                    : new Por.PortalRequestCreate(Por.PortalRequestKind.Question, b.Id, "Can I take my usual blood pressure tablet on the morning of surgery?"), ct);
                Ok(rerr, "portal request");
                if (i == 2) Ok(await portal.HandleRequestAsync(req!.Id, Por.PortalRequestStatus.Done, "Yes – take it with a sip of water at 6 am. Nurse Hana.", "nurse", ct), "answer portal request");
            }
        }
    }

    // ------------------------------------------------------------------ Devices & SaferSleep (0.17.0)
    private async Task DevicesAsync(CancellationToken ct)
    {
        var msg = S<Msg.MessagingService>();
        Msg.Interface I((Msg.Interface? Interface, IReadOnlyList<string> Errors) r, string what) => Must(r.Interface, r.Errors, what);
        I(await msg.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "ge-monitors-in", "GE CARESCAPE Gateway – monitor results (MLLP)", Msg.InterfaceDirection.Inbound, Msg.Transport.MllpListen, Msg.MessageFormat.Hl7v2,
            Msg.InboundHandler.DeviceObservations, null, 12580, null, null, null, null, [new Msg.ClientEdit("192.168.1.170", null, "GE CARESCAPE Gateway"), new Msg.ClientEdit("127.0.0.1", null, "This server (testing / test robot)")],
            true, 5, null, "Vital signs from the B450 and B1x5 monitors (HL7 ORU, IEEE 11073 codes)."), "integration", ct), "monitor interface");
        I(await msg.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "safersleep-in", "SaferSleep anaesthetic records (MLLP)", Msg.InterfaceDirection.Inbound, Msg.Transport.MllpListen, Msg.MessageFormat.Hl7v2,
            Msg.InboundHandler.AnaesthesiaRecord, null, 12581, null, null, null, null, [new Msg.ClientEdit("192.168.1.175", null, "SaferSleep server"), new Msg.ClientEdit("127.0.0.1", null, "This server (testing / test robot)")],
            true, 3, null, "Completed anaesthetic record (drugs, events, vital signs, PDF)."), "integration", ct), "SaferSleep in");
        I(await msg.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "safersleep-out", "SaferSleep – patient and booking (ADT)", Msg.InterfaceDirection.Outbound, Msg.Transport.MllpSend, Msg.MessageFormat.Hl7v2,
            Msg.InboundHandler.None, "127.0.0.1", 12582, null, null, null, null, null, true, 5, null, "Demo: points at this server, where the test robot's virtual SaferSleep listens. Change to the SaferSleep server."), "integration", ct), "SaferSleep out");

        var dev = S<Dev.DeviceService>();
        Ok(await dev.SaveSettingsAsync(new Dev.DeviceSettingsEdit(5, 5, 15, 30, 120, 24, 48, true, true, "safersleep-out", "SAFERSLEEP", "TDS", Dev.SendAdtOn.Admission, true), "integration", ct), "device settings");
        var mons = await S<Ast.AssetsDbContext>().Equipment.AsNoTracking().Where(e => e.Category == Ast.EquipmentCategory.Monitor).OrderBy(e => e.AssetNumber).ToListAsync(ct);
        var codes = new[] { "THEATRE1/OR1", "PACU/BAY1", "PACU/BAY2" };
        var monitorIds = new List<Guid>();
        for (var i = 0; i < mons.Count && i < codes.Length; i++)
        {
            var (m, err) = await dev.SaveMonitorAsync(null, mons[i].Id, codes[i], true, "integration", ct);
            Ok(err, "monitor " + codes[i]);
            monitorIds.Add(m!.Id);
        }

        // Anaesthetic records from SaferSleep for recent finished cases, and a recovery monitor trend for two of them.
        var emr = S<Emr.EmrDbContext>();
        var done = await emr.Episodes.AsNoTracking().Where(e => e.Stage == Emr.EpisodeStage.Discharged && e.SedationOrAnaesthesia).ToListAsync(ct);
        var intra = await emr.Intraop.AsNoTracking().Where(x => x.AnaestheticStartAt != null).ToDictionaryAsync(x => x.EpisodeId, x => x.AnaestheticStartAt!.Value, ct);
        var pdb = S<PatientsDbContext>();
        var ana = S<Dev.AnaesthesiaService>();
        var ddb = S<Dev.DevicesDbContext>();
        var n = 0;
        foreach (var e in done.Where(e => intra.ContainsKey(e.Id)).OrderBy(e => e.AdmittedAt))
        {
            var p = await pdb.Patients.AsNoTracking().SingleAsync(x => x.Id == e.PatientId, ct);
            if (p.Nhi is null) continue;
            var t0 = intra[e.Id];
            n++;
            var hl7 = Dev.SimplePdf.SaferSleepOru($"SSDEMO{n:D4}", $"SS-{t0:yyMMdd}-{n:D3}", e.Id.ToString("N"), p.Nhi, p.FamilyName, p.GivenNames, t0, false,
                [(1, "Midazolam", "2", "mg", "IV"), (2, "Fentanyl", "100", "microgram", "IV"), (3, "Propofol", "200", "mg", "IV"), (8, "Cefazolin", "2", "g", "IV"), (30, "Ondansetron", "4", "mg", "IV"), (45, "Paracetamol", "1", "g", "IV")],
                "6 mg/kg/h");
            var r = await ana.IngestAsync(hl7, null, "safersleep-in:demo", ct);
            if (!r.Accepted || !r.Filed) throw new InvalidOperationException($"Demo data – SaferSleep record: {r.Error ?? "not filed"}");
            if (n <= 2 && monitorIds.Count > 1)
            {
                var start = t0.AddMinutes(62);
                var a = new Dev.Association { MonitorId = monitorIds[1], EpisodeId = e.Id, PatientId = e.PatientId, StartedAt = start, StartedBy = "Ana Faleolo RN", EndedAt = start.AddMinutes(60), EndedBy = "Ana Faleolo RN" };
                ddb.Associations.Add(a);
                for (var m = 0; m <= 60; m++)
                {
                    var at = start.AddMinutes(m);
                    ddb.Readings.Add(new Dev.Reading { MonitorId = a.MonitorId, AssociationId = a.Id, At = at, Code = "HR", Value = 78 - m / 6 + _rng.Next(-3, 4), Unit = "/min" });
                    ddb.Readings.Add(new Dev.Reading { MonitorId = a.MonitorId, AssociationId = a.Id, At = at, Code = "SpO2", Value = Math.Min(100, 95 + m / 20 + _rng.Next(0, 2)), Unit = "%" });
                    ddb.Readings.Add(new Dev.Reading { MonitorId = a.MonitorId, AssociationId = a.Id, At = at, Code = "RR", Value = 14 + _rng.Next(-2, 3), Unit = "/min" });
                    if (m % 5 == 0)
                    {
                        ddb.Readings.Add(new Dev.Reading { MonitorId = a.MonitorId, AssociationId = a.Id, At = at, Code = "NIBP-S", Value = 128 - m / 4 + _rng.Next(-5, 6), Unit = "mmHg" });
                        ddb.Readings.Add(new Dev.Reading { MonitorId = a.MonitorId, AssociationId = a.Id, At = at, Code = "NIBP-D", Value = 78 + _rng.Next(-4, 5), Unit = "mmHg" });
                    }
                }
                ddb.Captures.Add(new Dev.Capture
                {
                    AssociationId = a.Id,
                    EpisodeId = e.Id,
                    MonitorId = a.MonitorId,
                    At = start.AddMinutes(20),
                    HeartRate = 44,
                    SpO2 = 72,
                    SystolicBp = 126,
                    DiastolicBp = 80,
                    RespiratoryRate = 14,
                    Status = Dev.CaptureStatus.Rejected,
                    DecidedBy = "Ana Faleolo RN",
                    DecidedAt = start.AddMinutes(21),
                    RejectReason = "Artefact – SpO2 probe slipped off finger"
                });
                await ddb.SaveChangesAsync(ct);
            }
            if (n >= 4) break;
        }
    }

    // ------------------------------------------------------------------ Quality management (0.19.0)
    private async Task QualityAsync(CancellationToken ct)
    {
        var q = S<Qm.QualityService>();
        var ind = S<Qm.IndicatorService>();
        Ok(await q.SaveSettingsAsync("General Manager; Clinical Governance chair; Director of Nursing", null, "quality", ct), "quality settings");
        await ind.SeedStarterAsync(ct);
        var pdb = S<PatientsDbContext>();
        var pts = await pdb.Patients.AsNoTracking().Where(p => p.MergedIntoId == null).OrderBy(p => p.Mrn).Take(6).Select(p => p.Id).ToListAsync(ct);
        var mon = await S<Ast.AssetsDbContext>().Equipment.AsNoTracking().Where(e => e.Category == Ast.EquipmentCategory.Monitor).Select(e => (Guid?)e.Id).FirstOrDefaultAsync(ct);
        var now = _clock.GetUtcNow();
        async Task<Qm.Incident> Report(int daysAgo, string user, Qm.IncidentCategory c, Qm.Harm h, string where, string what, Guid? patient, bool anon = false, Guid? eq = null)
        {
            using (DemoClock.At(now.AddDays(-daysAgo)))
            {
                var (i, e) = await q.ReportAsync(new Qm.IncidentReport(now.AddDays(-daysAgo).AddHours(-2), where, c, what, "Patient checked and made safe; team informed.", patient, null, eq, null, h, anon), user, ct);
                return Must(i, e, "incident");
            }
        }
        // A closed fall with learning, an open SAC 2 medication event awaiting disclosure, a device near miss, an untriaged anonymous report, a staff sharps injury.
        var fall = await Report(40, "nurse3", Qm.IncidentCategory.Fall, Qm.Harm.Minor, "Recovery (stage 2)", "Patient stood up to go to the bathroom 30 minutes after sedation without calling for help and slid to the floor; small graze to the left elbow.", pts.ElementAtOrDefault(0));
        Ok(await q.TriageAsync(fall.Id, new Qm.IncidentTriage(4, Qm.Harm.Minor, false, "Morgan Hayes", []), "quality", ct), "triage fall");
        Ok(await q.FindingsAsync(fall.Id, new Qm.IncidentFindings("Falls risk not re-assessed after sedation; call bell out of reach.", "Busy list; bell clipped to the wall side of the chair.", "After sedation, re-check falls risk and put the call bell in the patient's hand before leaving the bedside."), "quality", ct), "findings fall");
        Ok(await q.DiscloseAsync(fall.Id, new Qm.DisclosureEdit(now.AddDays(-40), "Patient and husband", "In person", "Apologised; explained what happened and the graze care."), "nurse3", ct), "disclosure fall");
        var (fa, fe) = await q.NewActionAsync(new Qm.ActionEdit(Qm.ActionSource.Incident, fall.Id, null, "Add post-sedation falls re-check to the recovery discharge checklist", null, "Clinical nurse manager", _today.AddDays(1)), "quality", ct);
        var fallAction = Must(fa, fe, "fall action");
        Ok(await q.ActionDoneAsync(fallAction.Id, "Checklist v3 issued 12 Oct; staff briefed at handover (sign-in sheet in the quality folder).", "roster", ct), "action done");
        Ok(await q.ActionVerifyAsync(fallAction.Id, "quality", ct), "action verified");
        Ok(await q.CloseIncidentAsync(fall.Id, "quality", ct), "close fall");

        var med = await Report(6, "nurse2", Qm.IncidentCategory.Medication, Qm.Harm.Moderate, "Theatre 1", "Second dose of prophylactic antibiotic given in recovery – the theatre dose had not been charted. Patient developed a rash, treated with antihistamine.", pts.ElementAtOrDefault(1));
        Ok(await q.TriageAsync(med.Id, new Qm.IncidentTriage(2, Qm.Harm.Moderate, false, "Morgan Hayes", [Qm.Agency.Hqsc]), "quality", ct), "triage med");
        Ok((await q.NewActionAsync(new Qm.ActionEdit(Qm.ActionSource.Incident, med.Id, null, "Review antibiotic charting at Time Out and Sign Out with the anaesthetists", null, "Dr Ben Kowalski", _today.AddDays(21)), "quality", ct)).Errors, "med action");

        await Report(3, "cssd", Qm.IncidentCategory.EquipmentDevice, Qm.Harm.None, "CSSD", "Steriliser printout showed a temperature dip in the hold phase; load quarantined before release. Near miss.", null, eq: mon);
        await Report(1, "reception", Qm.IncidentCategory.InformationPrivacy, Qm.Harm.None, "Reception", "Appointment letter for one patient was put in the envelope of another; returned unopened by the recipient.", pts.ElementAtOrDefault(2), anon: true);
        var sharps = await Report(12, "nurse", Qm.IncidentCategory.StaffInjury, Qm.Harm.Minor, "Theatre 1", "Needlestick from a used suture needle during counting; blood-borne virus protocol followed.", null);
        Ok(await q.TriageAsync(sharps.Id, new Qm.IncidentTriage(3, Qm.Harm.Minor, false, "Morgan Hayes", [Qm.Agency.WorkSafe]), "quality", ct), "triage sharps");

        // Complaints: one acknowledged and decided on time and closed, one waiting for acknowledgement.
        var (c1, e1) = await q.NewComplaintAsync(new Qm.ComplaintEdit(_today.AddDays(-30), "Email", "Mr R. Thompson", "r.thompson@example.nz", pts.ElementAtOrDefault(3), "Unhappy that his procedure was cancelled on the morning with no explanation.", "Waiting time", "Morgan Hayes", null), "quality", ct);
        var comp = Must(c1, e1, "complaint");
        Ok(await q.ComplaintStepAsync(comp.Id, new Qm.ComplaintStep("acknowledge", _today.AddDays(-28), null, null, null, null), "quality", ct), "ack");
        Ok(await q.ComplaintStepAsync(comp.Id, new Qm.ComplaintStep("respond", _today.AddDays(-20), "Apologised; explained the emergency that delayed the list and rebooked at the patient's convenience. Advised of the right to contact the HDC and the Advocacy Service.", Qm.ComplaintOutcome.PartlyUpheld, false, false), "quality", ct), "respond");
        Ok((await q.NewActionAsync(new Qm.ActionEdit(Qm.ActionSource.Complaint, comp.Id, null, "Phone every patient whose list is cancelled on the day before 9 am", null, "Theatre manager", _today.AddDays(30)), "quality", ct)).Errors, "complaint action");
        Ok((await q.NewComplaintAsync(new Qm.ComplaintEdit(_today.AddDays(-1), "Letter", "Mrs S. Patel", null, pts.ElementAtOrDefault(4), "Invoice was higher than the estimate she was given.", "Billing / cost", "Morgan Hayes", null), "quality", ct)).Errors, "complaint 2");
        Ok((await q.ComplimentAsync(new Qm.ComplimentEdit(_today.AddDays(-5), "Patient (card)", "Recovery team", "Thank you all for making me feel so calm and cared for."), "quality", ct)).Errors, "compliment");

        // Risks and hazards.
        Qm.RiskEdit R(bool hz, string t, Qm.RiskCategory c, string owner, int l, int k, string controls, int? rl, int? rk, string? loc = null) =>
            new(hz, t, c, t, owner, l, k, controls, rl, rk, loc, null, _today.AddMonths(3), Qm.RiskStatus.Open);
        foreach (var r in new[]
        {
            R(false, "Cyber attack or ransomware takes the PAS offline", Qm.RiskCategory.InformationTechnology, "General Manager", 3, 5, "Immutable backups, MFA, EDR, offline downtime forms; import from file for devices.", 2, 4),
            R(false, "Single anaesthetist cover – list cancellations if unwell", Qm.RiskCategory.Operational, "Clinical director", 3, 3, "Locum agreement; roster review monthly.", 2, 3),
            R(false, "Emergency transfer to Nelson Hospital delayed", Qm.RiskCategory.Clinical, "Director of Nursing", 2, 5, "Transfer pack, St John agreement, annual simulation.", 1, 5),
            R(false, "Loss of key CSSD technician knowledge", Qm.RiskCategory.People, "General Manager", 3, 3, "Cross-training; written procedures in the policy register.", 2, 2),
            R(true, "Manual handling – patient transfers from theatre table", Qm.RiskCategory.HealthAndSafety, "Director of Nursing", 3, 3, "Slide sheets, minimum two staff, annual training.", 2, 2, "Theatre 1"),
            R(true, "Hot surfaces and steam – steriliser door", Qm.RiskCategory.HealthAndSafety, "CSSD lead", 2, 3, "Heat-resistant gloves; signage; door interlock checked at service.", 1, 2, "CSSD"),
        }) Ok((await q.SaveRiskAsync(null, r, "quality", ct)).Errors, "risk " + r.Title);

        // Policy register (documents live in SharePoint) with some acknowledgements.
        var docs = new List<Qm.PolicyDocument>();
        foreach (var (code, title, ver, owner, ack, months) in new[]
        {
            ("TDS-5.9", "Emergency blood collection procedure", "2.1", "Director of Nursing", true, 10),
            ("TDS-3.2", "Falls prevention and management", "4.0", "Clinical nurse manager", true, 4),
            ("TDS-4.1", "Incident management and open disclosure", "3.0", "Quality manager", true, 14),
            ("TDS-1.6", "Complaints management (Right 10)", "2.0", "Quality manager", false, -1),
            ("TDS-6.4", "Infection prevention – surgical site infection surveillance", "1.3", "IPC nurse", true, 8),
        })
        {
            var (d, de) = await q.SavePolicyAsync(null, new Qm.PolicyEdit(code, title, ver, owner, $"https://tasmandaysurgery.sharepoint.com/sites/policies/{code}.pdf", _today.AddMonths(months), ack, true), "quality", ct);
            docs.Add(Must(d, de, "policy " + code));
        }
        foreach (var u in new[] { "nurse", "nurse2", "nurse3", "roster" }) Ok(await q.AcknowledgeAsync(docs[0].Id, u, ct), "ack policy");
        Ok(await q.AcknowledgeAsync(docs[1].Id, "nurse", ct), "ack policy 2");

        // Patient satisfaction (entered monthly until surveys are built in).
        var psat = (await ind.ListAsync(false, ct)).Single(i => i.Code == "PSAT");
        var first = new DateOnly(_today.Year, _today.Month, 1);
        for (var m = 6; m >= 1; m--) Ok(await ind.EnterValueAsync(psat.Id, first.AddMonths(-m), 92 + _rng.Next(0, 8), 100, "quality", ct), "psat");
    }

    // ------------------------------------------------------------------ policies and accreditation (0.92.0, ADR 0109)
    /// <summary>A one-page Word file, so searching inside files works straight after loading (PDFs are read by the background job).</summary>
    private static string DemoDocx(params string[] paragraphs)
    {
        using var ms = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            void Add(string name, string text) { using var w = new StreamWriter(zip.CreateEntry(name).Open()); w.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + text); }
            Add("[Content_Types].xml", "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/></Types>");
            Add("_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/></Relationships>");
            Add("word/document.xml", "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>"
                + string.Concat(paragraphs.Select(x => $"<w:p><w:r><w:t>{System.Security.SecurityElement.Escape(x)}</w:t></w:r></w:p>")) + "</w:body></w:document>");
        }
        return Convert.ToBase64String(ms.ToArray());
    }

    private static string DemoPdf(string title, params string[] paragraphs)
    {
        var doc = Pdf.PdfReports.NewDocument(title);
        doc.LastSection.AddParagraph(title).Format.Font.Bold = true;
        foreach (var x in paragraphs) doc.LastSection.AddParagraph(x);
        return Convert.ToBase64String(Pdf.PdfReports.Render(doc, null));
    }

    /// <summary>
    /// Files for the policies QualityAsync made, and two standards. The robot (ScenariosAccreditation.cs) relies on: TDS-6.4 version 1.4 waiting for
    /// approval, TDS-9.1 for managers only, "tourniquet" inside TDS-5.9 only, NZS 8134 clause 4.2 without evidence, and TDS-1.6 past its review date.
    /// </summary>
    private async Task AccreditationAsync(CancellationToken ct)
    {
        var q = S<Qm.QualityService>(); var f = S<Qm.PolicyFileService>(); var acc = S<Qm.AccreditationService>();
        var docs = (await q.PoliciesAsync(ct)).ToDictionary(p => p.Code, p => p.Id);
        const string demo = "Demonstration document. Not for clinical use.";
        async Task<Guid> Upload(string code, string ver, string file, string content, string? change, DateOnly? approvedOn = null)
        {
            var (id, e) = await f.UploadAsync(docs[code], new Qm.PolicyUpload(ver, file, content, change, approvedOn, approvedOn is null ? null : "Clinical Governance Committee"), "quality", ct);
            Ok(e, "policy file " + code);
            return id!.Value;
        }
        // Replaced version, then the current one approved in BrightPAS by a second person.
        using (At(_today.AddMonths(-14), 9)) await Upload("TDS-5.9", "2.0", "TDS-5.9 Emergency blood collection v2.0.docx", DemoDocx("Emergency blood collection procedure", demo, "Two people check the unit against the patient's wristband."), null, _today.AddMonths(-20));
        using (At(_today.AddMonths(-2), 10))
        {
            var v = await Upload("TDS-5.9", "2.1", "TDS-5.9 Emergency blood collection v2.1.docx", DemoDocx("Emergency blood collection procedure", demo, "Two people check the unit against the patient's wristband.", "Release the tourniquet before the needle is taken out.", "Kōrero with the whānau before the transfusion where time allows."), "Added the tourniquet step.");
            Ok(await f.DecideAsync(v, true, "Agreed at Clinical Governance.", "privacy", ct), "approve policy");
        }
        await Upload("TDS-3.2", "4.0", "TDS-3.2 Falls prevention v4.0.pdf", DemoPdf("Falls prevention and management", demo, "Check falls risk again after sedation. Put the call bell in the patient's hand."), null, _today.AddMonths(-20));
        await Upload("TDS-4.1", "3.0", "TDS-4.1 Incident management v3.0.docx", DemoDocx("Incident management and open disclosure", demo, "Report every incident the same day. Tell the patient and their whānau what happened."), null, _today.AddMonths(-10));
        Ok(await f.ReviewAsync(docs["TDS-4.1"], new Qm.PolicyReviewEdit(false, "Checked against the current notification rules; no change.", _today.AddMonths(14)), "quality", ct), "policy review");
        await Upload("TDS-6.4", "1.4", "TDS-6.4 Surgical site infection surveillance v1.4.docx", DemoDocx("Surgical site infection surveillance", demo, "Phone each patient 30 days after surgery."), "Follow-up call moved from 14 to 30 days.");
        var (m, me) = await q.SavePolicyAsync(null, new Qm.PolicyEdit("TDS-9.1", "Staff concerns and performance", "1.0", "General Manager", null, _today.AddMonths(20), false, true, Qm.PolicyKind.Procedure, "People", 24, true), "quality", ct);
        docs["TDS-9.1"] = Must(m, me, "managers' policy").Id;
        await Upload("TDS-9.1", "1.0", "TDS-9.1 Staff concerns v1.0.docx", DemoDocx("Staff concerns and performance", demo, "Managers only."), null, _today.AddMonths(-4));

        async Task<Dictionary<string, Guid>> Standard(string key, string? certificate, int auditInDays)
        {
            var (id, e) = await acc.AddStarterAsync(key, "quality", ct);
            Ok(e, "standard " + key);
            var d = (await acc.GetAsync(id!.Value, ct))!;
            Ok((await acc.SaveAsync(new Qm.StandardEdit(id, d.Row.Standard.Code, d.Row.Standard.Name, "Morgan Hayes", certificate is null ? null : "Demo Audit Agency", certificate, certificate is null ? null : _today.AddMonths(11), _today.AddDays(auditInDays), "Quality office, shelf 2 (demo)"), "quality", ct)).Errors, "certificate");
            return d.Clauses.ToDictionary(c => c.Number, c => c.Id);
        }
        async Task Prove(Guid clause, Qm.EvidenceEdit ev, Qm.ClauseAssessment a, string? note = null, string? owner = null)
        {
            Ok(await acc.AddEvidenceAsync(clause, ev, "quality", ct), "evidence");
            var c = await S<Qm.AccreditationDbContext>().Clauses.AsNoTracking().SingleAsync(x => x.Id == clause, ct);
            Ok(await acc.SaveClauseAsync(clause, new Qm.ClauseEdit(c.Description, true, null, owner, a, note), "quality", ct), "assessment");
        }
        Qm.EvidenceEdit Doc(string code) => new(Qm.EvidenceKind.Policy, docs[code], null, null, null);
        Qm.EvidenceEdit Page(string link, string note) => new(Qm.EvidenceKind.Link, null, null, link, note);

        var nz = await Standard("ngapaerewa", "DEMO-8134", 75);
        await Prove(nz["1.8"], Doc("TDS-1.6"), Qm.ClauseAssessment.Met, "Right 10 dates are worked out in the complaints register.", "Morgan Hayes");
        await Prove(nz["2.2"], Doc("TDS-4.1"), Qm.ClauseAssessment.Met, "Incidents, risks and actions are followed up monthly.", "Morgan Hayes");
        Ok(await acc.AddEvidenceAsync(nz["2.2"], Page("/quality?tab=risks", "Risk register"), "quality", ct), "risk evidence");
        await Prove(nz["2.4"], Doc("TDS-9.1"), Qm.ClauseAssessment.PartlyMet, "Yearly reviews are done for nursing, not yet for reception.", "General Manager");
        using (At(_today.AddMonths(-14), 9)) await Prove(nz["3.2"], Doc("TDS-3.2"), Qm.ClauseAssessment.Met);
        await Prove(nz["5.4"], Doc("TDS-6.4"), Qm.ClauseAssessment.Met, null, "IPC nurse");
        var (cert, ce) = await acc.UploadAsync(new Qm.EvidenceUpload("Building warrant of fitness (demo)", "warrant of fitness.pdf", DemoPdf("Building warrant of fitness (demonstration)", demo), _today.AddDays(-12)), "quality", ct);
        Ok(ce, "evidence file");
        await Prove(nz["4.1"], new(Qm.EvidenceKind.File, null, cert, null, null), Qm.ClauseAssessment.Met, null, "General Manager");
        Ok(await acc.SaveClauseAsync(nz["6.4"], new Qm.ClauseEdit("Seclusion", false, "Day surgery: seclusion is never used.", null, Qm.ClauseAssessment.NotAssessed, null), "quality", ct), "does not apply");

        var iso = await Standard("iso9001-2026", null, 200);
        await Prove(iso["7.5"], Page("/policies", "Policies and procedures, with versions and approval"), Qm.ClauseAssessment.Met);
    }

    // ------------------------------------------------------------------ messaging engine
    private async Task MessagingAsync(CancellationToken ct)
    {
        var svc = S<Msg.MessagingService>();
        var maps = S<Msg.MappingService>();
        var flows = S<Msg.FlowService>();
        Ok(await svc.SaveSettingsAsync(new Msg.SettingsEdit(5, "it-alerts@demo.brightpas.nz", true), "integration", ct), "messaging settings");

        var keys = sp.GetRequiredService<IConfiguration>()["DataProtection:KeysPath"];
        var root = Path.Combine(string.IsNullOrWhiteSpace(keys) ? Path.GetTempPath() : Path.GetDirectoryName(Path.GetFullPath(keys.TrimEnd('\\', '/')))!, "demo-interfaces");
        string Dir(string name) { var d = Path.Combine(root, name); Directory.CreateDirectory(d); return d; }

        Msg.Interface I((Msg.Interface? Interface, IReadOnlyList<string> Errors) r, string what) => Must(r.Interface, r.Errors, what);
        var mllp = I(await svc.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "lab-mllp", "Delta lab results (MLLP)", Msg.InterfaceDirection.Inbound, Msg.Transport.MllpListen, Msg.MessageFormat.Hl7v2,
            Msg.InboundHandler.LabResults, null, 12575, null, null, null, null, [new Msg.ClientEdit("192.168.1.140", null, "Delta lab interface engine"), new Msg.ClientEdit("127.0.0.1", null, "This server (testing)")],
            true, 3, 24, "Results from the community laboratory."), "integration", ct), "MLLP interface");
        var dicom = I(await svc.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "endo-dicom", "Endoscopy tower images (DICOM)", Msg.InterfaceDirection.Inbound, Msg.Transport.DicomListen, Msg.MessageFormat.Dicom,
            Msg.InboundHandler.None, null, 11114, null, null, null, "BRIGHTPAS", [new Msg.ClientEdit("192.168.1.150", "ENDOTOWER1", "Clinic 1 tower"), new Msg.ClientEdit("127.0.0.1", "TESTSCU", "Testing from this server")],
            true, 3, null, "Image headers from the endoscopy stack."), "integration", ct), "DICOM interface");
        var api = I(await svc.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "lab-api", "Partner results (REST)", Msg.InterfaceDirection.Inbound, Msg.Transport.HttpReceive, Msg.MessageFormat.Hl7v2,
            Msg.InboundHandler.None, null, null, null, null, "demo-" + Guid.NewGuid().ToString("N"), null, null, true, 3, null, "Posted to /api/integration/in/lab-api with the interface key."), "integration", ct), "REST interface");
        var pacs = I(await svc.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "pacs-out", "Clinical record feed (HL7 folder)", Msg.InterfaceDirection.Outbound, Msg.Transport.FolderWrite, Msg.MessageFormat.Hl7v2,
            Msg.InboundHandler.None, null, null, Dir("out-hl7"), null, null, null, null, true, 3, null, "Demo: files are written to the demo-interfaces folder."), "integration", ct), "HL7 folder interface");
        var archive = I(await svc.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "results-json", "Results archive (JSON folder)", Msg.InterfaceDirection.Outbound, Msg.Transport.FolderWrite, Msg.MessageFormat.Json,
            Msg.InboundHandler.None, null, null, Dir("out-json"), null, null, null, null, true, 3, null, null), "integration", ct), "JSON folder interface");
        I(await svc.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "scan-in", "Scanned results drop folder", Msg.InterfaceDirection.Inbound, Msg.Transport.FolderWatch, Msg.MessageFormat.Hl7v2,
            Msg.InboundHandler.None, null, null, Dir("in"), null, null, null, null, true, 3, null, "Drop .hl7 files here to test."), "integration", ct), "folder watch interface");
        // Offline fallback (0.18.0): if the laboratory's MLLP link is down, it (or IT) saves the results to this share and BrightPAS files them from there.
        I(await svc.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "lab-share", "Lab results from a network share (fallback)", Msg.InterfaceDirection.Inbound, Msg.Transport.FolderWatch, Msg.MessageFormat.Hl7v2,
            Msg.InboundHandler.LabResults, null, null, Dir("lab-share"), null, null, null, null, true, 3, null, "Used when the MLLP link is down: HL7 files saved here are filed as lab results (many messages per file allowed)."), "integration", ct), "lab share interface");
        await S<SettingsService>().SetAsync(BrightPAS.Web.Api.EndoscopyEndpoints.ImportFolderKey, Dir("endoscopy-share"), "integration", ct);
        I(await svc.SaveInterfaceAsync(new Msg.InterfaceEdit(null, "fhir-partner", "Insurer FHIR API (not live yet)", Msg.InterfaceDirection.Outbound, Msg.Transport.HttpPost, Msg.MessageFormat.Json,
            Msg.InboundHandler.None, null, null, null, "https://partner.example.nz/fhir", null, null, null, false, 3, null, "Switched off until the insurer gives us test credentials."), "integration", ct), "HTTP interface");

        var (table, terr) = await maps.SaveTableAsync(new Msg.TableEdit(null, "HL7 sex to FHIR gender", "Administrative sex codes", Msg.MissingCode.UseDefault, "unknown",
            [new("F", "female", null), new("M", "male", null), new("O", "other", null), new("U", "unknown", null)]), "integration", ct);
        var sexTable = Must(table, terr, "translation table");

        const string sampleOru = "MSH|^~\\&|DELTA|AWANUI-NELSON|BrightPAS|TDS|202611101030||ORU^R01|SAMPLE1|P|2.4\rPID|1||ZZZ0016^^^NHI^NHI||TEST^Aroha^Mere||19800517|F\r" +
                                 "OBR|1|ORD1|ACC1|CBC^Full blood count\rOBX|1|NM|718-7^Haemoglobin||132|g/L|115-155|N|||F\rOBX|2|NM|777-3^Platelets||250|x10*9/L|150-400|N|||F\r";
        async Task<Guid> LiveMapping(string name, Msg.MessageFormat from, Msg.MessageFormat to, string template, string sample, IReadOnlyList<Msg.RuleEdit> rules)
        {
            var (m, errors) = await maps.CreateMappingAsync(new Msg.NewMappingEdit(name, from, to, null), "integration", ct);
            var mapping = Must(m, errors, "mapping " + name);
            var v = (await maps.MappingAsync(mapping.Id, null, ct))!.Selected;
            Ok(await maps.SaveDraftAsync(v.Id, new Msg.VersionEdit(Msg.StartFrom.Template, template, sample, "First version", rules, []), "integration", ct), "mapping rules " + name);
            Ok(await maps.SubmitAsync(v.Id, "integration", ct), "submit mapping");
            Ok(await maps.ApproveAsync(v.Id, "integration2", true, ct), "approve mapping");
            return mapping.Id;
        }
        Msg.RuleEdit R(string target, string? source, Msg.RuleFunction f = Msg.RuleFunction.Copy, string? arg = null, Guid? t = null) => new(target, source, f, arg, t, null, null, null);
        var oruToJson = await LiveMapping("Lab result to JSON archive", Msg.MessageFormat.Hl7v2, Msg.MessageFormat.Json, "{}", sampleOru,
        [
            R("resourceType", null, Msg.RuleFunction.Constant, "LabReport"), R("patient.nhi", "PID-3.1"), R("patient.name", "PID-5.2 + PID-5.1", Msg.RuleFunction.Join, " "),
            R("patient.gender", "PID-8", Msg.RuleFunction.Translate, null, sexTable.Id), R("patient.birthDate", "PID-7", Msg.RuleFunction.Date, "yyyyMMdd>yyyy-MM-dd"),
            R("test", "OBR-4.2"), R("accession", "OBR-3"), R("results[*].code", "OBX[*]-3.1"), R("results[*].name", "OBX[*]-3.2"), R("results[*].value", "OBX[*]-5"), R("results[*].units", "OBX[*]-6"),
        ]);
        const string sampleDicom = """{ "00080050": { "vr": "SH", "Value": ["ACC456"] }, "00080060": { "vr": "CS", "Value": ["ES"] }, "00081030": { "vr": "LO", "Value": ["Colonoscopy"] }, "00100010": { "vr": "PN", "Value": [{ "Alphabetic": "TEST^Aroha^Mere" }] }, "00100020": { "vr": "LO", "Value": ["ZZZ0016"] }, "00100030": { "vr": "DA", "Value": ["19800517"] }, "00100040": { "vr": "CS", "Value": ["F"] } }""";
        var dicomToHl7 = await LiveMapping("Endoscopy image to HL7 ORU", Msg.MessageFormat.Dicom, Msg.MessageFormat.Hl7v2, "MSH|^~\\&|BrightPAS|TDS|||||ORU^R01||P|2.4\rPID|1\rOBR|1\rOBX|1|TX\r", sampleDicom,
        [
            R("PID-3.1", "PatientID"), R("PID-3.5", null, Msg.RuleFunction.Constant, "NHI"), R("PID-5.1", "PatientName", Msg.RuleFunction.Split, "^|1"), R("PID-5.2", "PatientName", Msg.RuleFunction.Split, "^|2"),
            R("PID-7", "PatientBirthDate"), R("PID-8", "PatientSex"), R("OBR-3", "AccessionNumber"), R("OBR-4.2", "StudyDescription"), R("MSH-10", "AccessionNumber"),
            R("OBX-5", "Modality"),
        ]);
        // A change waiting for the second person to approve (shows the approval queue).
        var (draft, derr) = await maps.NewDraftAsync(oruToJson, (await maps.MappingAsync(oruToJson, null, ct))!.Selected.Id, "integration", ct);
        Ok(derr, "new mapping draft");
        Ok(await maps.SaveDraftAsync(draft!.Id, new Msg.VersionEdit(Msg.StartFrom.Template, "{}", sampleOru, "Add reference range",
            [R("resourceType", null, Msg.RuleFunction.Constant, "LabReport"), R("patient.nhi", "PID-3.1"), R("patient.name", "PID-5.2 + PID-5.1", Msg.RuleFunction.Join, " "),
             R("patient.gender", "PID-8", Msg.RuleFunction.Translate, null, sexTable.Id), R("test", "OBR-4.2"), R("accession", "OBR-3"), R("results[*].code", "OBX[*]-3.1"),
             R("results[*].value", "OBX[*]-5"), R("results[*].units", "OBX[*]-6"), R("results[*].range", "OBX[*]-7")], []), "integration", ct), "draft rules");
        Ok(await maps.SubmitAsync(draft.Id, "integration", ct), "submit draft");

        Msg.NodeEdit N(string k, Msg.NodeKind kind, int x, int y, Guid? iface = null, Guid? map = null, params Msg.FilterEdit[] c) => new(k, kind, k switch
        {
            "in" => "Receive",
            "isOru" => "Result message?",
            "map" => "To JSON",
            "json" => "Archive",
            "hl7" => "Clinical feed",
            "img" => "To HL7",
            _ => k
        }, x, y, iface, map, Msg.MatchMode.All, c);
        var (f1, e1) = await flows.SaveAsync(new Msg.FlowEdit(null, "Partner lab results", "REST results: archive as JSON, everything else to the clinical feed.", true,
            [N("in", Msg.NodeKind.Input, 40, 120, api.Id), N("isOru", Msg.NodeKind.Decision, 260, 120, c: new Msg.FilterEdit("MSH-9.1", Msg.ConditionOperator.Equals, "ORU")),
             N("map", Msg.NodeKind.Mapper, 480, 60, map: oruToJson), N("json", Msg.NodeKind.Output, 700, 60, archive.Id), N("hl7", Msg.NodeKind.Output, 480, 220, pacs.Id)],
            [new("in", "isOru", Msg.EdgeBranch.Next), new("isOru", "map", Msg.EdgeBranch.Yes), new("map", "json", Msg.EdgeBranch.Next), new("isOru", "hl7", Msg.EdgeBranch.No)]), "integration", ct);
        var flow1 = Must(f1, e1, "flow 1");
        var (f2, e2) = await flows.SaveAsync(new Msg.FlowEdit(null, "Endoscopy images to clinical record", "DICOM image headers become HL7 ORU messages.", true,
            [N("in", Msg.NodeKind.Input, 40, 120, dicom.Id), N("img", Msg.NodeKind.Mapper, 280, 120, map: dicomToHl7), N("hl7", Msg.NodeKind.Output, 520, 120, pacs.Id)],
            [new("in", "img", Msg.EdgeBranch.Next), new("img", "hl7", Msg.EdgeBranch.Next)]), "integration", ct);
        Must(f2, e2, "flow 2");
        // 0.35.0 workflow: a patient-details change from the partner lab becomes a task for reception (escalates to the nurse in charge after 4 hours).
        var (f3, e3) = await flows.SaveAsync(new Msg.FlowEdit(null, "Partner lab patient changes", "ADT updates from the partner lab: reception checks the patient's details.", true,
            [N("in", Msg.NodeKind.Input, 40, 120, api.Id), new("adt", Msg.NodeKind.Filter, "Patient update?", 260, 120, null, null, Msg.MatchMode.All, [new Msg.FilterEdit("MSH-9.1", Msg.ConditionOperator.Equals, "ADT")]),
             new("task", Msg.NodeKind.Task, "Reception checks", 480, 120, null, null, Msg.MatchMode.All, null, "Check the details the partner lab sent for {PID-5.1}, {PID-5.2} ({PID-3.1})", DefaultRoles.Reception, 240, DefaultRoles.Nurse)],
            [new("in", "adt", Msg.EdgeBranch.Next), new("adt", "task", Msg.EdgeBranch.Next)]), "integration", ct);
        Must(f3, e3, "flow 3");

        // Traffic: results posted by the partner lab and images from the endoscopy tower over the last few days.
        var n = 0;
        foreach (var (b, s, _) in _done.OrderByDescending(d => d.Session.Date).Take(12))
        {
            n++;
            var p = await S<PatientsDbContext>().Patients.AsNoTracking().SingleAsync(x => x.Id == b.PatientId, ct);
            if (p.Nhi is null) continue;
            var sex = p.Sex == BirthSex.Female ? "F" : "M";
            using (At(s.Date, 15, n))
            {
                string content; Msg.Interface iface; Guid flowId;
                if (s.Type == SessionType.Endoscopy)
                {
                    content = $$"""{ "00080050": { "vr": "SH", "Value": ["ES{{b.Id.ToString()[..8].ToUpperInvariant()}}"] }, "00080060": { "vr": "CS", "Value": ["ES"] }, "00081030": { "vr": "LO", "Value": ["{{b.Procedure}}"] }, "00100010": { "vr": "PN", "Value": [{ "Alphabetic": "{{p.FamilyName.ToUpperInvariant()}}^{{p.GivenNames.Split(' ')[0]}}" }] }, "00100020": { "vr": "LO", "Value": ["{{p.Nhi}}"] }, "00100030": { "vr": "DA", "Value": ["{{p.DateOfBirth:yyyyMMdd}}"] }, "00100040": { "vr": "CS", "Value": ["{{sex}}"] } }""";
                    iface = dicom; flowId = f2!.Id;
                }
                else
                {
                    content = n % 4 == 0
                        ? $"MSH|^~\\&|PARTNER|LAB|BrightPAS|TDS|{s.Date:yyyyMMdd}1500||ADT^A08|ADT{n}|P|2.4\rPID|1||{p.Nhi}^^^NHI^NHI||{p.FamilyName.ToUpperInvariant()}^{p.GivenNames.Split(' ')[0]}||{p.DateOfBirth:yyyyMMdd}|{sex}\r"
                        : Oru($"PL{n:D4}", p.Nhi, p.FamilyName, p.GivenNames.Split(' ')[0], p.DateOfBirth, sex[0], NzTime.FromLocal(s.Date.ToDateTime(new TimeOnly(15, 0))), "Full blood count", "CBC",
                            [("718-7", "Haemoglobin", (120 + n).ToString(), "g/L", "115-155", "N"), ("777-3", "Platelets", "240", "x10*9/L", "150-400", "N")]);
                    iface = api; flowId = flow1.Id;
                }
                var msg = await svc.ReceiveAsync(iface, content, iface.Code == "endo-dicom" ? "ENDOTOWER1@192.168.1.150" : "203.0.113.25", null, ct);
                await svc.CompleteInboundAsync(msg.Id, Msg.MessageStatus.Processed, iface.Transport == Msg.Transport.HttpReceive ? "AA" : null, null, null, null, ct);
                await flows.ProcessAsync(msg, svc.ContentOf(msg), ct);
            }
        }
        // Staff tasks: one for reception with no time limit, one for nurses that is done.
        var work = S<Msg.WorkflowService>();
        var roleNames = DefaultRoles.Definitions.Keys.ToList();
        var (t1, te1) = await work.CreateAsync(new Msg.TaskEdit("Ring the insurer about the pre-approval for tomorrow's list", "Southern Cross – ask for the approval number.", DefaultRoles.Reception, null, null), roleNames, "reception", ct);
        Ok(te1, "task 1");
        var (t2, te2) = await work.CreateAsync(new Msg.TaskEdit("Restock the recovery bay emergency trolley", null, DefaultRoles.Nurse, 120, null, Msg.WorkTaskPriority.Urgent), roleNames, "nurse", ct);
        Ok(te2, "task 2");
        Ok(await work.FinishAsync(t2!.Id, true, "Restocked and checked.", [DefaultRoles.Nurse], "nurse", false, ct), "task 2 done");
        // An MCP connection for AI tools (token not kept – create a new one in Messaging › MCP to use it).
        Ok((await S<Msg.McpService>().CreateAsync("Claude Desktop (demo)", 30, "integration", ct)).Error, "MCP client");
    }

    // ------------------------------------------------------------------ reminders

    private async Task RemindersAsync(CancellationToken ct)
    {
        var svc = S<Rem.ReminderService>();
        await svc.EnsureTemplatesAsync(ct);
        Ok(await svc.UpdateSettingsAsync(new Rem.ReminderService.SettingsUpdate(Rem.SmsProvider.TestOutbox, Rem.EmailProvider.TestOutbox, true, true, true, 10, 60,
            new TimeOnly(20, 0), new TimeOnly(8, 0), "Tasman Day Surgery (DEMO)", "03 555 0100", null, null, null, null, null, null, null, null, null, 587, true, null, null,
            "reception@demo.brightpas.nz", "Tasman Day Surgery (DEMO)"), "admin", ct), "reminder settings");
        await svc.QueueTestAsync(Rem.Channel.Sms, "+64215550000", "admin", ct);
        await svc.QueueTestAsync(Rem.Channel.Email, "admin@demo.brightpas.nz", "admin", ct);
        await svc.SendDueAsync(ct);
        await svc.SetPreferenceAsync(P(48).Id, false, true, "en", "reception", ct);
        // Booking confirmations and day-before reminders for upcoming bookings (test outbox: recorded, not sent).
        await svc.RunCycleAsync(ct);
        // Patients replying to their reminders.
        var sent = (await svc.MessagesAsync(null, null, ct)).Where(m => m.Channel == "Sms" && m.Kind != "Test").Take(4).ToList();
        var replies = new[] { "YES", "Yes see you then", "C", "Can I change to the afternoon?" };
        for (var i = 0; i < sent.Count; i++)
        {
            var p = await S<PatientsDbContext>().Patients.AsNoTracking().SingleAsync(x => x.Id == sent[i].PatientId, ct);
            if (p.MobilePhone is null) continue;
            await svc.HandleReplyAsync("+64" + new string(p.MobilePhone.Where(char.IsDigit).ToArray()).TrimStart('0'), replies[i], "TestOutbox", $"demo-reply-{i}", null, ct);
        }
    }

    // ------------------------------------------------------------------ module set-up

    // ------------------------------------------------------------------ Coding & statutory reporting (0.20.0)
    /// <summary>Procedure estimates (0.21.0): TDS's own price list and stock list (the spreadsheets the module imports), surgeons linked to the demo clinicians, and a few estimates.</summary>
    private async Task EstimatesAsync(CancellationToken ct)
    {
        var imp = S<Est.EstimateImport>();
        var asm = typeof(DemoDataSeeder).Assembly;
        Stream Res(string name) => asm.GetManifestResourceStream(asm.GetManifestResourceNames().Single(n => n.EndsWith("Demo.Estimates." + name, StringComparison.Ordinal)))!;
        await using (var f = Res("pricing.xlsx"))
        {
            var pv = await imp.PreviewPricingAsync(f, "Estimates - Facility & Anaesthetist.xlsx", ct);
            Ok(pv.Errors, "estimates pricing");
            await imp.ApplyPricingAsync(pv, true, true, false, "finance", ct);
        }
        await using (var f = Res("stock.xlsx"))
        {
            var pv = await imp.PreviewStockAsync(f, "TDS Suppliers and vendors stock prices.xlsx", ct);
            Ok(pv.Errors, "estimates stock");
            await imp.ApplyStockAsync(pv, "finance", ct);
        }
        var cat = S<Est.EstimateCatalogue>();
        var specs = (await cat.SpecialtiesAsync(ct)).ToDictionary(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);
        Guid[] Specs(params string[] names) => [.. names.Select(n => specs.TryGetValue(n, out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty)];
        foreach (var (name, notes) in new[] { ("Infusion", "Medication is charged in addition. Payment for the cost of medication must be made at least 10 days prior to your infusion so it can be ordered in time – delay in payment could postpone treatment. Please use ‘Infusion’ as the reference and your surname as the code."), ("Dental", "Teeth: ") })
            if (specs.TryGetValue(name, out var id)) Ok((await cat.SaveSpecialtyAsync(id, new Est.SpecialtyEdit(name, notes, true), "finance", ct)).Error, "specialty " + name);
        var surgeons = new Dictionary<ClinicianType, Guid>();
        var first = true;
        foreach (var c in await S<PasDbContext>().Clinicians.AsNoTracking().Where(c => c.IsActive && (c.Type == ClinicianType.Surgeon || c.Type == ClinicianType.Endoscopist)).OrderBy(c => c.Name).ToListAsync(ct))
        {
            var sp = c.Type == ClinicianType.Endoscopist ? Specs("Endoscopy") : first ? Specs("General Surgery", "Gynaecology", "Skin", "Veins") : Specs("General Surgery", "Skin");
            first = false;
            var (sid, err) = await cat.SaveSurgeonAsync(null, new Est.SurgeonEdit(c.Name, c.Id, true, sp), "finance", ct);
            Ok(err, "estimates surgeon");
            surgeons.TryAdd(c.Type, sid!.Value);
        }
        var svc = S<Est.EstimateService>();
        await svc.SeedTemplatesOnceAsync("finance", ct);
        var procs = (await cat.ProceduresAsync(ct)).ToDictionary(p => p.Code, StringComparer.Ordinal);
        var s = await svc.SettingsAsync(ct);
        s.IncisiveFolder = Path.Combine(Path.GetTempPath(), "BrightPAS-demo-incisive");
        Ok(await cat.SaveSettingsAsync(s, "finance", ct), "estimate settings");
        var people = _patients.Where(p => p.MergedIntoId is null).Take(4).ToList();
        if (people.Count < 3 || !procs.TryGetValue("GYN-001", out var gyn) || !procs.TryGetValue("GEN-011", out var hernia)) return;

        // 1. Issued self-funding colonoscopy from a template (biopsies required, polypectomy if required).
        var tpl = (await svc.TemplatesAsync(true, null, ct)).First(t => t.Name.StartsWith("Colonoscopy + biopsies", StringComparison.Ordinal));
        var f1 = await svc.ApplyTemplateAsync(tpl.Id, await svc.FromPatientAsync(people[0].Id, ct), ct);
        f1.SurgeonId = surgeons.GetValueOrDefault(ClinicianType.Endoscopist, surgeons.Values.First());
        (f1.ProcedureDate, f1.PreparedBy, f1.Email) = (_today.AddDays(24), "Grace Liu", f1.Email ?? "demo.patient@example.nz");
        var e1 = await svc.SaveAsync(null, f1, true, "finance", ct);
        Ok(e1.Errors, "estimate 1");
        // 2. Insured hysteroscopy with sharp resection, issued.
        var f2 = await svc.FromPatientAsync(people[1].Id, ct);
        (f2.ProcedureId, f2.Anaesthetic, f2.Funding, f2.Insurer, f2.PolicyNumber, f2.ProcedureDate, f2.PreparedBy) =
            (gyn.Id, gyn.DefaultAnaesthetic, Est.Funding.Insurance, "Southern Cross", "SX-4471920", _today.AddDays(35), "Grace Liu");
        f2.SurgeonId = surgeons.GetValueOrDefault(ClinicianType.Surgeon);
        f2.Inputs.AddOns.Add(new Est.AddOnChoice { Code = "GYN-A01" });
        var e2 = await svc.SaveAsync(null, f2, true, "finance", ct);
        Ok(e2.Errors, "estimate 2");
        // 3. Draft hernia repair (mesh if required) still being prepared.
        var f3 = await svc.FromPatientAsync(people[2].Id, ct);
        (f3.ProcedureId, f3.Anaesthetic, f3.PreparedBy) = (hernia.Id, hernia.DefaultAnaesthetic, "Grace Liu");
        f3.Inputs.AddOns.Add(new Est.AddOnChoice { Code = "GEN-A05", IfRequired = true });
        Ok((await svc.SaveAsync(null, f3, false, "finance", ct)).Errors, "estimate 3");
        // 0.33.0 follow-up: estimate 1 accepted and the deposit paid; estimate 2 sent to the insurer, chase today; a fourth declined.
        var fu = S<Est.EstimateFollowUpService>();
        Ok(await fu.SetAsync(e1.Estimate!.Id, new(Est.EstFollowUp.Accepted, "Accepted by email", null, null, null, null, null), "finance", ct), "estimate 1 accepted");
        Ok(await fu.SetAsync(e1.Estimate.Id, new(Est.EstFollowUp.DepositPaid, null, null, null, Math.Min(500m, e1.Estimate.Subtotal), _today, null), "finance", ct), "estimate 1 deposit");
        Ok(await fu.SetAsync(e2.Estimate!.Id, new(Est.EstFollowUp.ApprovalRequested, "Emailed to Southern Cross for prior approval", _today, null, null, null, null), "finance", ct), "estimate 2 approval");
        if (people.Count > 3)
        {
            var f4 = await svc.FromPatientAsync(people[3].Id, ct);
            (f4.ProcedureId, f4.Anaesthetic, f4.PreparedBy) = (hernia.Id, hernia.DefaultAnaesthetic, "Grace Liu");
            var e4 = await svc.SaveAsync(null, f4, true, "finance", ct);
            Ok(e4.Errors, "estimate 4");
            Ok(await fu.SetAsync(e4.Estimate!.Id, new(Est.EstFollowUp.Declined, "Chose to wait for the public list", null, null, null, null, null), "finance", ct), "estimate 4 declined");
        }
    }

    private async Task CodingAsync(CancellationToken ct)
    {
        var coding = S<Cod.CodingService>();
        // Demonstration identifiers (not Health NZ allocations) and the NZ purchaser codes.
        Ok(await coding.SaveSettingsAsync(new Cod.CodingSettingsEdit("D001", "D001", "DMO", "06", "06", "A0", "35", "06", false, 21, "D001", "CMPL", "16", "ICD-10-AM/ACHI/ACS Twelfth Edition"), "coder", ct), "coding settings");
        // A small DEMONSTRATION sample of codes with BrightPAS's own short descriptions – the real code table is licensed and imported from Health NZ.
        var sample = "clinical_code_system,clinical_code,clinical_code_type,clinical_code_description,sex_flag\r\n" + string.Join("\r\n", new[]
        {
            "16,K635,A,Polyp of colon (demo),", "16,Z121,V,Screening for neoplasm of intestinal tract (demo),", "16,D509,A,Iron deficiency anaemia unspecified (demo),",
            "16,R195,A,Other faecal abnormalities (demo),", "16,K802,A,Calculus of gallbladder without cholecystitis (demo),", "16,K4090,A,Unilateral inguinal hernia (demo),",
            "16,G560,A,Carpal tunnel syndrome (demo),", "16,C443,A,Malignant neoplasm of skin of face (demo),", "16,N800,A,Endometriosis of uterus (demo),F",
            "16,3209000,O,Colonoscopy to caecum (demo),", "16,3209300,O,Colonoscopy with polypectomy (demo),", "16,3047300,O,Panendoscopy to duodenum (demo),",
            "16,3044500,O,Laparoscopic cholecystectomy (demo),", "16,3933100,O,Release of carpal tunnel (demo),", "16,9251529,O,Sedation (demo),", "16,9251429,O,General anaesthesia (demo),",
            "16,W19,E,Unspecified fall (demo),", "16,Y9209,E,Home (demo),", "16,U739,E,Unspecified activity (demo),",
        }) + "\r\n";
        await coding.ImportCodesAsync(sample, "admin", ct);
        foreach (var (term, label, codes, dx) in new[]
        {
            ("COLON", "Colonoscopy", "32090-00 92515-29", "Z12.1"), ("POLYPECT", "Colonoscopy with polypectomy", "32093-00 92515-29", "K63.5"),
            ("GASTRO", "Gastroscopy", "30473-00 92515-29", "D50.9"), ("GASTROCOL", "Gastroscopy and colonoscopy", "30473-00 32090-00 92515-29", "D50.9"),
            ("LAPCHOLE", "Laparoscopic cholecystectomy", "30445-00 92514-29", "K80.2"), ("CARPAL", "Carpal tunnel release", "39331-00", "G56.0"),
        })
            Ok((await coding.SaveProcedureMapAsync(new Cod.ProcedureMapEdit(null, term, label, codes, dx), "admin", ct)).Errors, "picklist " + term);
        foreach (var a in Cod.CodingService.StarterAdvice()) Ok((await coding.SaveAdviceAsync(a, "admin", ct)).Errors, "advice " + a.Reference);
        var n = 10000;
        foreach (var c in await S<PasDbContext>().Clinicians.AsNoTracking().Where(c => c.Type == ClinicianType.Surgeon).ToListAsync(ct))
            Ok(await coding.SaveRegistrationAsync(c.Id, "MC", (n++).ToString(System.Globalization.CultureInfo.InvariantCulture), "admin", ct), "registration");
        // The discharged demo events: the first is coded, the next started.
        var queue = await coding.QueueAsync("open", ct);
        foreach (var (row, i) in queue.OrderByDescending(r => r.Procedure.Contains("olonoscopy", StringComparison.OrdinalIgnoreCase)).Take(2).Select((r, i) => (r, i)))
        {
            var w = await coding.WorkbenchAsync(row.Id, ct);
            var on = w.Episode.DischargeDate;
            var items = new List<Cod.ItemEdit> { new("A", "K63.5", "Sigmoid polyp 6 mm (demo)", null), new("O", "32093-00", "Colonoscopy to caecum, cold snare polypectomy", on), new("O", "92515-29", "IV sedation", on) };
            var (e, _, errors) = await coding.SaveAsync(row.Id, new Cod.CodingSave(w.Episode.Version, w.Episode.PurchaserCode, "R", "DR", "Demonstration coding", i == 0 ? items : items.Take(1).ToList(), i == 0), "coder", ct);
            if (e is null) throw new InvalidOperationException("Demo data – coding: " + string.Join(" ", errors));
        }
    }

    private async Task CompleteModuleSetupAsync(CancellationToken ct)
    {
        var setup = S<Licensing.ModuleSetupService>();
        var problems = new List<string>();
        foreach (var id in Licensing.ModuleSetupService.WithWizard)
        {
            var (ok, error) = await setup.CompleteAsync(id, "admin", ct);
            if (!ok) problems.Add($"{id}: {error}");
        }
        if (problems.Count > 0) throw new InvalidOperationException("Demo data – module set-up: " + string.Join(" | ", problems));
    }
}
