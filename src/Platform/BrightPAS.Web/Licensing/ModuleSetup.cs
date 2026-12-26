using Microsoft.EntityFrameworkCore;
using BrightPAS.Core.Audit;
using BrightPAS.Core.Data;
using BrightPAS.Core.Organisation;
using BrightPAS.Core.Setup;
using BrightPAS.Identity;
using BrightPAS.Licensing;

namespace BrightPAS.Web.Licensing;

/// <summary>
/// One step of a module's guided set-up. <see cref="Ok"/> is worked out live from the system's settings and data,
/// so the wizard always shows the truth. Optional steps can be skipped; required ones must pass before the module is marked set up.
/// </summary>
public sealed record SetupCheck(string Key, string Title, string Explanation, bool Ok, string Status, bool Optional,
    string? ActionLabel = null, string? ActionLink = null, string? ActionPermission = null, string? WhoCanDoIt = null);

/// <summary>Whether a module is licensed, set up and ready.</summary>
public enum ModuleState { NotLicensed, NeedsSetUp, Active, ReadOnly, ComingLater }

/// <summary>Returned by ModuleSetupService.ListAsync.</summary>
public sealed record ModuleRow(string Id, string Name, string Description, bool Available, string Access, string State, DateTimeOffset? SetUpAt, string? SetUpBy,
    int? RequiredStepsOpen, bool HasWizard, string? SkippedChecks);

/// <summary>Module set-up wizards (ADR 0014): one installer, licence unlocks, each module guided through its own set-up inside BrightPAS.</summary>
public sealed class ModuleSetupService(PasDbContext core, LicenceCache licence, AuditWriter audit, TimeProvider clock, IServiceProvider sp, IConfiguration config)
{
    /// <summary>Modules that are built and have a set-up wizard.</summary>
    public static readonly string[] WithWizard = ["accreditation", "agedcare", "rehab", "trialsafety", "trialmeds", "biobank", "researchfinance", "researchdata", "studies", "studyvisits", "theatre", "referrals", "labs", "forms", "billing", "reminders", "letters", "rostering", "credentialing", "portal", "messaging", "assets", "emr", "endoscopy", "scribe", "devices", "quality", "reporting", "estimates", "triage", "medicines", "followup", "claims", "ebookings", "consent", "payments", "prescribing", "imaging", "nursing", "ed", "beds", "outpatients", "pharmacy", "radiology", "lis", "revenue", "drg", "empi", "analytics", "publichealth", "services", "records", "dicom", "orders", "maternity", "icu", "oncology", "mentalhealth", "renal", "bloodbank", "cardiology", "medicine", "packs", "staffapp", "kiosk", "nursecall", "flow", "community", "endoflife", "pastoral", "exchange", "terminology", "openehr", "reports", "warehouse", "governance", "returns", "dataquality", "benchmarking", "costing", "registries", "pophealth", "awareness", "training", "helpdesk", "migration", "erp", "labrequests", "selfbook", "esign", "contact", "proxy", "medcerts", "recordreq", "eligibility", "equity", "aubilling", "wardaudits", "visitors", "staffhealth", "aiassist", "pumps", "alarms", "cabinets", "medrec", "safeguarding", "clinicalphotos", "theatreutil"];

    public async Task<IReadOnlyDictionary<string, bool>> SetUpModulesAsync(CancellationToken ct = default) =>
        (await core.ModuleSetup.AsNoTracking().Select(m => m.ModuleId).ToListAsync(ct)).ToDictionary(m => m, _ => true, StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<ModuleRow>> ListAsync(CancellationToken ct = default)
    {
        var done = await core.ModuleSetup.AsNoTracking().ToDictionaryAsync(m => m.ModuleId, StringComparer.OrdinalIgnoreCase, ct);
        var status = licence.Status;
        var list = new List<ModuleRow>();
        foreach (var m in ProductModules.All)
        {
            var access = status.AccessTo(m.Id);
            var setUp = done.GetValueOrDefault(m.Id);
            var state = !m.Available ? ModuleState.ComingLater
                : access == ModuleAccess.None ? ModuleState.NotLicensed
                : access == ModuleAccess.ReadOnly ? ModuleState.ReadOnly
                : setUp is null ? ModuleState.NeedsSetUp : ModuleState.Active;
            int? open = null;
            if (m.Available && access != ModuleAccess.None && WithWizard.Contains(m.Id))
                open = (await ChecksAsync(m.Id, ct)).Count(c => !c.Ok && !c.Optional);
            list.Add(new ModuleRow(m.Id, m.Name, m.Description, m.Available, access.ToString(), state.ToString(), setUp?.SetUpAt, setUp?.SetUpBy,
                open, WithWizard.Contains(m.Id), setUp?.SkippedChecks));
        }
        return list;
    }

    /// <summary>The live set-up checks of a module. Add each new module here.</summary>
    public async Task<IReadOnlyList<SetupCheck>> ChecksAsync(string moduleId, CancellationToken ct = default) => moduleId switch
    {
        "theatre" => await TheatreChecksAsync(ct),
        "referrals" => await ReferralsChecksAsync(ct),
        "labs" => await LabsChecksAsync(ct),
        "forms" => FormsChecks(),
        "billing" => await BillingChecksAsync(ct),
        "reminders" => await RemindersChecksAsync(ct),
        "letters" => await LettersChecksAsync(ct),
        "rostering" => await RosterChecksAsync(ct),
        "credentialing" => await CredentialingChecksAsync(ct),
        "portal" => await PortalChecksAsync(ct),
        "messaging" => await MessagingChecksAsync(ct),
        "assets" => await AssetsChecksAsync(ct),
        "emr" => await EmrChecksAsync(ct),
        "endoscopy" => await EndoChecksAsync(ct),
        "scribe" => await ScribeChecksAsync(ct),
        "devices" => await DevicesChecksAsync(ct),
        "quality" => await QualityChecksAsync(ct),
        "reporting" => await CodingChecksAsync(ct),
        "estimates" => await EstimatesChecksAsync(ct),
        "triage" => await TriageChecksAsync(ct),
        "medicines" => await MedicinesChecksAsync(ct),
        "ebookings" => await EBookingsChecksAsync(ct),
        "consent" => await ConsentChecksAsync(ct),
        "payments" => await PaymentsChecksAsync(ct),
        "imaging" => await ImagingChecksAsync(ct),
        "nursing" => await NursingChecksAsync(ct),
        "ed" => await EdChecksAsync(ct),
        "beds" => await BedsChecksAsync(ct),
        "outpatients" => await OutpatientsChecksAsync(ct),
        "pharmacy" => await PharmacyChecksAsync(ct),
        "radiology" => await RadiologyChecksAsync(ct),
        "lis" => await LisChecksAsync(ct),
        "revenue" => await RevenueChecksAsync(ct),
        "drg" => await DrgChecksAsync(ct),
        "empi" => await EmpiChecksAsync(ct),
        "analytics" => await AnalyticsChecksAsync(ct),
        "publichealth" => await PublicHealthChecksAsync(ct),
        "services" => await ServicesChecksAsync(ct),
        "records" => await RecordsChecksAsync(ct),
        "dicom" => await DicomChecksAsync(ct),
        "orders" => await OrdersChecksAsync(ct),
        "maternity" or "icu" or "mentalhealth" => SpecialtyChecks(moduleId),
        "oncology" => await OncologyChecksAsync(ct),
        "renal" or "cardiology" or "medicine" => MedicineChecks(moduleId),
        "bloodbank" => await BloodBankChecksAsync(ct),
        "packs" => await PacksChecksAsync(ct),
        "staffapp" => await StaffAppChecksAsync(ct),
        "kiosk" => await KioskChecksAsync(ct),
        "nursecall" => await NurseCallChecksAsync(ct),
        "flow" => FlowChecks(),
        "community" => CommunityChecks(),
        "endoflife" => EndOfLifeChecks(),
        "pastoral" => await PastoralChecksAsync(ct),
        "exchange" => await ExchangeChecksAsync(ct),
        "terminology" => await TerminologyChecksAsync(ct),
        "openehr" => await OpenEhrChecksAsync(ct),
        "reports" => ReportsChecks(),
        "warehouse" => await WarehouseChecksAsync(ct),
        "governance" => await GovernanceChecksAsync(ct),
        "returns" => ReturnsChecks(),
        "dataquality" => DataQualityChecks(),
        "benchmarking" => await BenchmarkingChecksAsync(ct),
        "costing" => await CostingChecksAsync(ct),
        "registries" => RegistryChecks(),
        "pophealth" => await PopulationChecksAsync(ct),
        "awareness" => await AwarenessChecksAsync(ct),
        "training" => await TrainingChecksAsync(ct),
        "helpdesk" => HelpdeskChecks(),
        "migration" => MigrationChecks(),
        "erp" => await ErpChecksAsync(ct),
        "labrequests" => await LabRequestChecksAsync(ct),
        "selfbook" => await SelfBookChecksAsync(ct),
        "esign" => await ESignChecksAsync(ct),
        "contact" => ContactChecks(),
        "proxy" => ProxyChecks(),
        "medcerts" => await MedCertChecksAsync(ct),
        "recordreq" => RecordRequestChecks(),
        "eligibility" => EligibilityChecks(),
        "equity" => EquityChecks(),
        "aubilling" => await AuBillingChecksAsync(ct),
        "wardaudits" => WardAuditChecks(),
        "visitors" => await VisitorChecksAsync(ct),
        "staffhealth" => StaffHealthChecks(),
        "aiassist" => await AiAssistChecksAsync(ct),
        "pumps" => await PumpChecksAsync(ct),
        "alarms" => await AlarmChecksAsync(ct),
        "cabinets" => await CabinetChecksAsync(ct),
        "medrec" => MedRecChecks(),
        "safeguarding" => await SafeguardingChecksAsync(ct),
        "clinicalphotos" => ClinicalPhotoChecks(),
        "theatreutil" => await TheatreUtilChecksAsync(ct),
        "accreditation" => await AccreditationChecksAsync(ct),
        "agedcare" => await AgedCareChecksAsync(ct),
        "rehab" => await RehabChecksAsync(ct),
        "studies" => await StudiesChecksAsync(ct),
        "studyvisits" => await StudyVisitChecksAsync(ct),
        "trialsafety" => TrialSafetyChecks(),
        "trialmeds" => await TrialMedChecksAsync(ct),
        "biobank" => BiobankChecks(),
        "researchfinance" => ResearchFinanceChecks(),
        "researchdata" => ResearchDataChecks(),
        "prescribing" => await PrescribingChecksAsync(ct),
        "followup" => await FollowUpChecksAsync(ct),
        "claims" => await ClaimsChecksAsync(ct),
        _ => []
    };

    public async Task<(bool Ok, string? Error)> CompleteAsync(string moduleId, string user, CancellationToken ct = default)
    {
        var m = ProductModules.Find(moduleId);
        if (m is null || !m.Available || !WithWizard.Contains(m.Id)) return (false, "This module has no set-up.");
        if (licence.Status.AccessTo(m.Id) != ModuleAccess.Full) return (false, $"The {m.Name} module is not licensed. Load a licence that includes it first.");
        var checks = await ChecksAsync(m.Id, ct);
        var missing = checks.Where(c => !c.Ok && !c.Optional).ToList();
        if (missing.Count > 0) return (false, "Finish these steps first: " + string.Join("; ", missing.Select(c => c.Title)) + ".");
        var skipped = string.Join("; ", checks.Where(c => !c.Ok && c.Optional).Select(c => c.Title));
        var row = await core.ModuleSetup.SingleOrDefaultAsync(x => x.ModuleId == m.Id, ct);
        if (row is null) core.ModuleSetup.Add(row = new ModuleSetupState { ModuleId = m.Id });
        row.SetUpAt = clock.GetUtcNow(); row.SetUpBy = user; row.SkippedChecks = skipped.Length == 0 ? null : skipped[..Math.Min(skipped.Length, 1000)];
        await core.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ModuleSetUp", "Module", m.Id, reason: skipped.Length == 0 ? "All steps complete" : $"Optional steps skipped: {skipped}", ct: ct);
        return (true, null);
    }

    public async Task<string?> ReopenAsync(string moduleId, string user, CancellationToken ct = default)
    {
        var row = await core.ModuleSetup.SingleOrDefaultAsync(x => x.ModuleId == moduleId, ct);
        if (row is null) return "This module has not been set up yet.";
        core.ModuleSetup.Remove(row);
        await core.SaveChangesAsync(ct);
        await audit.WriteAsync(user, "ModuleSetUpReopened", "Module", moduleId, ct: ct);
        return null;
    }

    // ------------------------------------------------------------------ per-module checks

    private T Svc<T>() where T : notnull => sp.GetRequiredService<T>();

    private async Task<IReadOnlyList<SetupCheck>> TheatreChecksAsync(CancellationToken ct)
    {
        var rooms = await core.Locations.AsNoTracking().CountAsync(l => l.IsActive && (l.Type == LocationType.Theatre || l.Type == LocationType.ProcedureRoom), ct);
        var lists = await Svc<BrightPAS.Modules.Theatre.TheatreDbContext>().Sessions.AsNoTracking().CountAsync(ct);
        var bookers = await UsersWithAsync(Permissions.TheatreBook, ct);
        return
        [
            new("rooms", "Theatres and procedure rooms", "At least one active theatre or procedure room is needed to create theatre lists. TDS's rooms were created at installation.",
                rooms > 0, rooms > 0 ? $"{rooms} active room(s)." : "No active theatre or procedure room.", false),
            new("bookers", "Staff who can book", "Reception, nurses, surgeons or PAs need user accounts with booking rights.",
                bookers > 0, bookers > 0 ? $"{bookers} user(s) can book theatre." : "No user can book theatre yet.", false, "Add user accounts", "/admin/users", Permissions.UsersManage),
            new("clinicians", "Clinician register", "Add TDS's surgeons, endoscopists and anaesthetists so they can be picked on lists instead of typed.",
                await core.Clinicians.AnyAsync(c => c.IsActive, ct), $"{await core.Clinicians.CountAsync(c => c.IsActive, ct)} active clinician(s).", true,
                "Open clinicians", "/admin/organisation?tab=clinicians", Permissions.OrganisationManage),
            new("procedures", "Procedure catalogue", "Add the procedures TDS does, with usual times, so bookings fill in the duration and anaesthetic.",
                await core.Procedures.AnyAsync(p => p.IsActive, ct), $"{await core.Procedures.CountAsync(p => p.IsActive, ct)} procedure(s).", true,
                "Open procedures", "/admin/organisation?tab=procedures", Permissions.OrganisationManage),
            new("templates", "Regular list templates", "Set up each surgeon's regular lists (e.g. every Tuesday morning) so lists can be created for weeks ahead in one go.",
                await Svc<BrightPAS.Modules.Theatre.TheatreDbContext>().Templates.AnyAsync(t => t.IsActive, ct), "Optional.", true,
                "Open list templates", "/theatre/templates", Permissions.TheatreManage),
            new("first-list", "Create the first theatre list", "Create a list (theatre, date, times, surgeon) so bookings can be made. Optional during set-up.",
                lists > 0, lists > 0 ? $"{lists} list(s) created." : "No theatre lists yet.", true, "Open Theatre lists", "/theatre", Permissions.TheatreManage, "Reception or System Administrator"),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> ReferralsChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Referrals.ReferralService>();
        var s = await svc.SettingsAsync(ct);
        var theatre = licence.Status.AccessTo("theatre") == ModuleAccess.Full;
        var triagers = await UsersWithAsync(Permissions.ReferralsTriage, ct);
        var managers = await UsersWithAsync(Permissions.ReferralsManage, ct);
        return
        [
            new("targets", "Waiting-time targets", $"Each priority has a target number of days from the decision to treat. Current: urgent {s.UrgentDays}, semi-urgent {s.SemiUrgentDays}, routine {s.RoutineDays} days. Confirm or change them.",
                s.UpdatedAt is not null, s.UpdatedAt is not null ? $"Confirmed by {s.UpdatedBy} on {s.UpdatedAt:d MMM yyyy}." : "Not yet confirmed.", false, "Review targets", "/admin/referral-targets", Permissions.ModulesManage),
            new("theatre", "Theatre bookings module", "Booking from the waitlist uses the Theatre bookings module.",
                theatre, theatre ? "Licensed." : "Not licensed: the waitlist works, but patients must be booked by hand.", true),
            new("triagers", "Clinicians who triage", "Surgeons or endoscopists accept or decline referrals. They need user accounts in the Surgeon / Endoscopist role.",
                triagers > 0, triagers > 0 ? $"{triagers} user(s) can triage referrals." : "No user can triage referrals yet.", false, "Add user accounts", "/admin/users", Permissions.UsersManage),
            new("managers", "Staff who manage the waitlist", "Reception, nurses or PAs record referrals and manage the waitlist.",
                managers > 0, managers > 0 ? $"{managers} user(s) can manage the waitlist." : "No user can manage the waitlist yet.", false, "Add user accounts", "/admin/users", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> LettersChecksAsync(CancellationToken ct)
    {
        var site = await Svc<BrightPAS.Core.Organisation.OrganisationService>().MainSiteAsync(ct);
        var addressOk = site is { } x && !string.IsNullOrWhiteSpace(x.Site.AddressLine1) && !string.IsNullOrWhiteSpace(x.Site.City) && !string.IsNullOrWhiteSpace(x.Site.Phone);
        var letters = Svc<BrightPAS.Modules.Letters.LetterService>();
        var templates = (await letters.TemplatesAsync(activeOnly: true, ct)).Count;
        var db = Svc<BrightPAS.Modules.Letters.LettersDbContext>();
        var practices = await db.Practices.CountAsync(p => p.IsActive, ct);
        var hl = await letters.SettingsAsync(ct);
        var writers = await UsersWithAsync(Permissions.LettersWrite, ct);
        return
        [
            new("clinic", "Clinic address and phone (letterhead)", "Printed at the top of every letter and used in the {ClinicAddress} and {ClinicPhone} placeholders.",
                addressOk, addressOk ? $"{site!.Value.Site.AddressLine1}, {site.Value.Site.City} · {site.Value.Site.Phone}" : "Address or phone missing.", false,
                "Open clinic details", "/admin/organisation", Permissions.OrganisationManage),
            new("templates", "Letter templates", "Standard templates (appointment, admission, GP notification, referral received/declined) are built in. Review the wording.",
                templates > 0, $"{templates} active template(s).", false, "Open templates", "/admin/letters", Permissions.LettersTemplates),
            new("writers", "Staff who write letters", "Reception, nurses, surgeons or PAs write and send letters.",
                writers > 0, writers > 0 ? $"{writers} user(s) can write letters." : "No user can write letters yet.", false, "Add user accounts", "/admin/users", Permissions.UsersManage),
            new("practices", "GP practices", "Add the GP practices TDS writes to (with HPI facility number and HealthLink EDI). Patients are linked to their practice by its HPI facility number.",
                practices > 0, $"{practices} practice(s).", true, "Open GP practices", "/admin/letters?tab=practices", Permissions.LettersTemplates),
            new("healthlink", "HealthLink connection", "Letters to GPs go through HealthLink. Test mode records messages without sending; 'Folder' mode hands them to the HealthLink messaging client on this server.",
                hl.Mode == BrightPAS.Modules.Letters.HealthLinkMode.FolderDrop, hl.Mode switch
                {
                    BrightPAS.Modules.Letters.HealthLinkMode.FolderDrop => $"Connected via folder as {hl.SenderEdi}.",
                    BrightPAS.Modules.Letters.HealthLinkMode.TestOutbox => "TEST MODE – letters to GPs are recorded, not sent. Print them meanwhile.",
                    _ => "Off – print letters to GPs."
                }, true, "Open HealthLink settings", "/admin/letters?tab=healthlink", Permissions.LettersTemplates, "IT / Integration Administrator"),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> RosterChecksAsync(CancellationToken ct)
    {
        var db = Svc<BrightPAS.Modules.Rostering.RosterDbContext>();
        var staff = await db.Staff.CountAsync(s => s.IsActive, ct);
        var linked = await db.Staff.CountAsync(s => s.IsActive && s.UserName != null, ct);
        var templates = await db.Templates.CountAsync(t => t.IsActive, ct);
        var managers = await UsersWithAsync(Permissions.RosterManage, ct);
        return
        [
            new("managers", "Who writes the roster", "Give the person who does the roster the 'Roster Manager' role (User accounts). They add staff, shifts and approve leave.",
                managers > 0, managers > 0 ? $"{managers} user(s) can manage the roster." : "Nobody can manage the roster yet.", false, "Open user accounts", "/admin/users", Permissions.UsersManage),
            new("staff", "Staff list", "Add the people who are rostered, with their role, colour and contracted hours.",
                staff > 0, $"{staff} staff member(s).", false, null, null, null, "Roster Manager (Roster › Staff)"),
            new("linked", "Link staff to their BrightPAS accounts", "Linked staff see their own shifts and can request leave in BrightPAS.",
                linked > 0, $"{linked} of {staff} linked.", true, null, null, null, "Roster Manager (Roster › Staff)"),
            new("templates", "Regular shifts", "Set up each person's usual weekly shifts, then create the roster weeks ahead in one step.",
                templates > 0, $"{templates} regular shift(s).", true, null, null, null, "Roster Manager (Roster › Regular shifts)"),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> CredentialingChecksAsync(CancellationToken ct)
    {
        var db = Svc<BrightPAS.Modules.Credentialing.CredDbContext>();
        var clinicians = await core.Clinicians.CountAsync(c => c.IsActive, ct);
        var withCreds = await db.Credentials.Where(c => c.IsActive).Select(c => c.ClinicianId).Distinct().CountAsync(ct);
        var privs = await db.Privileges.Where(p => p.IsActive).Select(p => p.ClinicianId).Distinct().CountAsync(ct);
        var managers = await UsersWithAsync(Permissions.CredentialingManage, ct);
        return
        [
            new("clinicians", "Clinician register", "Credentials are recorded against the clinicians in Organisation set-up › Clinicians.",
                clinicians > 0, $"{clinicians} active clinician(s).", false, "Open organisation set-up", "/admin/organisation", Permissions.OrganisationManage),
            new("managers", "Who keeps credentials up to date", "Give the credentialing administrator a role with 'Record credentials' (System Administrator has it).",
                managers > 0, $"{managers} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("credentials", "Record current credentials", "Enter each clinician's APC, indemnity and TDS approval with expiry dates. Bookings warn when one has expired.",
                withCreds > 0, $"{withCreds} of {clinicians} clinician(s) have credentials recorded.", false, "Open credentialing", "/credentialing", Permissions.CredentialingManage),
            new("privileges", "Scope of practice", "Record what each surgeon/endoscopist is approved to do at TDS (whole service or individual procedures).",
                privs > 0, $"{privs} clinician(s) with scope recorded.", true, "Open credentialing", "/credentialing", Permissions.CredentialingManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> EmrChecksAsync(CancellationToken ct)
    {
        var db = Svc<BrightPAS.Modules.Emr.EmrDbContext>();
        var writers = await UsersWithAsync(Permissions.EmrWrite, ct);
        var cdKeepers = await UsersWithAsync(Permissions.EmrControlledDrugs, ct);
        var drugs = await db.ControlledDrugs.CountAsync(d => d.IsActive, ct);
        var templates = (await Svc<BrightPAS.Modules.Emr.EmrService>().TemplatesAsync(ct)).Count;
        return
        [
            new("staff", "Clinical staff can write the record", "Nurses, surgeons and anaesthetists need 'Record assessments, checklist…' (given to those roles by default).",
                writers > 0, $"{writers} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("cdkeepers", "Controlled drug register keepers", "At least one nurse or anaesthetist keeps the register (receive, waste, stock check).",
                cdKeepers > 0, $"{cdKeepers} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("drugs", "Controlled drugs in the register", "Add each controlled drug, strength and form TDS holds, with its opening balance (witnessed).",
                drugs > 0, $"{drugs} drug(s).", true, "Open clinical record", "/emr?tab=cd", Permissions.EmrControlledDrugs),
            new("templates", "Note templates", "Operation note, discharge summary and patient instructions templates (defaults supplied; change them to TDS's wording).",
                templates > 0, $"{templates} template(s).", true, "Open clinical record", "/emr", Permissions.EmrWrite),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> ScribeChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Scribe.ScribeService>();
        var s = await svc.SettingsAsync(ct);
        var approved = (await svc.TemplatesAsync(ct)).Count(t => t.Status == BrightPAS.Modules.Scribe.TemplateStatus.Approved);
        var users = await UsersWithAsync(Permissions.ScribeUse, ct);
        var approvers = await UsersWithAsync(Permissions.ScribeApprove, ct);
        var terms = (await svc.DictionaryAsync(ct)).Count;
        var (audioOk, audioDetail) = Svc<BrightPAS.Modules.Scribe.AudioStore>().Check();
        var cloud = s.Speech == BrightPAS.Modules.Scribe.SpeechMode.Cloud || s.Draft == BrightPAS.Modules.Scribe.DraftMode.CloudClaude;
        return
        [
            new("audio", "Audio folder (encrypted)", "Consultation audio is kept encrypted in the scribe folder until the note is signed.", audioOk, audioDetail, false, "Open scribe settings", "/scribe?tab=settings", Permissions.ScribeManage),
            new("users", "Clinicians can use the scribe", "Nurses, surgeons and anaesthetists get 'Use AI dictation and the ambient scribe' by default.", users > 0, $"{users} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("templates", "Approved templates", "At least one template approved by clinical governance (defaults supplied – review them).", approved > 0, $"{approved} approved.", false, "Open scribe templates", "/scribe?tab=templates", Permissions.ScribeApprove),
            new("approvers", "Someone can approve templates", "Clinical governance approves scribe templates (given to Surgeon / Endoscopist by default).", approvers > 0, $"{approvers} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("speech", "Speech engine", "Optional: an on-site speech server (option A/B) for dictation and transcription. Without it, the scribe can still use Medow or pasted drafts.",
                s.Speech != BrightPAS.Modules.Scribe.SpeechMode.Off, s.Speech == BrightPAS.Modules.Scribe.SpeechMode.Off ? "Not set up." : $"{s.Speech} – {s.SpeechUrl}", true, "Open scribe settings", "/scribe?tab=settings", Permissions.ScribeManage),
            new("privacy", "Privacy approval for cloud processing", "Cloud speech or drafting needs the PIA addendum / supplier assessment reference (identifiers are removed before drafting).",
                !cloud || s.CloudPrivacyReference is not null, cloud ? s.CloudPrivacyReference ?? "Missing" : "No cloud processing.", false, "Open scribe settings", "/scribe?tab=settings", Permissions.ScribeManage),
            new("dictionary", "TDS custom dictionary", "Clinician, place, medicine and te reo Māori terms (starter list supplied – add TDS names).", terms > 0, $"{terms} term(s).", true, "Open dictionary", "/scribe?tab=dictionary", Permissions.ScribeManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> DevicesChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Devices.DeviceService>();
        var s = await svc.SettingsAsync(ct);
        var monitors = (await svc.MonitorsAsync(ct)).Count(m => m.IsActive);
        var ifaces = licence.Status.AccessTo("messaging") != ModuleAccess.None ? await Svc<BrightPAS.Modules.Messaging.MsgDbContext>().Interfaces.AsNoTracking().Where(i => i.IsActive).ToListAsync(ct) : [];
        var monIn = ifaces.Any(i => i.Handler == BrightPAS.Modules.Messaging.InboundHandler.DeviceObservations);
        var ssIn = ifaces.Any(i => i.Handler == BrightPAS.Modules.Messaging.InboundHandler.AnaesthesiaRecord);
        var ssOut = ifaces.Any(i => i.Code == s.SaferSleepOutCode && i.Direction == BrightPAS.Modules.Messaging.InterfaceDirection.Outbound);
        var users = await UsersWithAsync(Permissions.DevicesUse, ct);
        return
        [
            new("engine", "Messaging engine", "Monitor results and SaferSleep messages arrive through the messaging engine (Messaging & integration module).",
                licence.Status.AccessTo("messaging") == ModuleAccess.Full, licence.Status.AccessTo("messaging") == ModuleAccess.Full ? "Licensed." : "Not licensed – devices cannot connect.", false, "Open modules", "/admin/modules", Permissions.ModulesManage),
            new("monitor-in", "Monitor gateway interface", "An inbound MLLP interface with the handler 'Bedside monitors' that the GE CARESCAPE Gateway sends HL7 results to (allow only the gateway's IP address).",
                monIn, monIn ? "Set up." : "Not set up.", false, "Open interfaces", "/messaging/interfaces", Permissions.IntegrationManage),
            new("monitors", "Monitors registered", "Each monitor from the equipment register, with the bed label or id the gateway sends.",
                monitors > 0, $"{monitors} monitor(s).", false, "Open devices", "/devices?tab=monitors", Permissions.DevicesManage),
            new("users", "Nurses can validate readings", "Nurses and anaesthetists get 'Connect patients to bedside monitors, validate readings…' by default.",
                users > 0, $"{users} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("safersleep", "SaferSleep interface", "Optional: switch on SaferSleep, with an outbound MLLP interface (patient and booking to SaferSleep) and an inbound one with the handler 'SaferSleep anaesthetic record'. Confirm the message profile with SaferSleep.",
                s.SaferSleepEnabled && ssIn && ssOut, !s.SaferSleepEnabled ? "Off." : $"Out: {(ssOut ? s.SaferSleepOutCode : "missing")}; in: {(ssIn ? "set up" : "missing")}.", true, "Open device settings", "/devices?tab=settings", Permissions.DevicesManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> ClaimsChecksAsync(CancellationToken ct)
    {
        var claims = Svc<BrightPAS.Modules.Claims.ClaimsService>();
        var funders = await claims.FundersAsync(true, ct);
        var withNumber = funders.Count(f => f.ProviderNumber is not null);
        var xero = await Svc<BrightPAS.Modules.Claims.XeroService>().SettingsAsync(ct);
        var term = await Svc<BrightPAS.Modules.Claims.TerminalService>().SettingsAsync(ct);
        var id = await Svc<BrightPAS.Web.Integration.HealthIdentityService>().SettingsAsync(ct);
        var staff = await UsersWithAsync(Permissions.ClaimsManage, ct);
        var desk = await UsersWithAsync(Permissions.PaymentsTake, ct);
        return
        [
            new("funders", "Funders and provider numbers", "Check the funder list (ACC and the insurers TDS claims from) and enter TDS's provider number with each. Mark which need prior approval.",
                funders.Count > 0 && withNumber > 0, funders.Count == 0 ? "No funders yet." : $"{funders.Count} funder(s), {withNumber} with a provider number.", false, "Open funders", "/claims/settings", Permissions.ClaimsAdmin),
            new("people", "Who claims and who takes payments", "Finance makes claims and imports remittances; reception takes EFTPOS payments (Finance and Reception roles, or adjust roles).",
                staff > 0 && desk > 0, $"{staff} can claim, {desk} can take payments.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("xero", "Xero", "Choose file mode (export a CSV to import in Xero) or API mode (connect a Xero app). Set the sales account and GST tax types to match TDS's chart of accounts.",
                xero.Mode != BrightPAS.Modules.Claims.XeroMode.Off, xero.Mode == BrightPAS.Modules.Claims.XeroMode.Off ? "Off." : $"{xero.Mode} mode, sales account {xero.SalesAccountCode}.", true, "Open Xero settings", "/claims/settings?tab=xero", Permissions.ClaimsAdmin),
            new("terminal", "EFTPOS terminal", "Manual: staff key the amount into the terminal and record the result. A direct terminal integration needs a merchant agreement (Windcave/Verifone).",
                true, $"{term.TerminalProvider}{(term.TerminalId is null ? "" : " – " + term.TerminalId)}.", true, "Open terminal settings", "/claims/settings?tab=terminal", Permissions.ClaimsAdmin),
            new("nhi", "NHI and HPI lookups", "Live lookups need a Health NZ integration agreement (client ID and secret, test then production). Until then, check NHIs on the Health NZ portal and import the GP practice list from a file.",
                id.Mode == BrightPAS.Modules.Claims.IdentityMode.Live, id.Mode.ToString() + (id.LastError is null ? "" : " – last error: " + id.LastError), true, "Open identity settings", "/claims/settings?tab=identity", Permissions.ClaimsAdmin),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> FollowUpChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.FollowUp.FollowUpService>();
        var plans = await svc.PlansAsync(ct);
        var s = await svc.SettingsAsync(ct);
        var callers = await UsersWithAsync(Permissions.FollowUpRecord, ct);
        var leads = await UsersWithAsync(Permissions.FollowUpSsi, ct);
        return
        [
            new("plans", "Follow-up plans agreed", "Start from the example plans (next-day call, day-5 wound check, day-30 SSI check – day 90 with an implant) and agree them with the clinical team; one plan must be the default.",
                plans.Any(p => p.IsDefault && p.IsActive), plans.Count == 0 ? "No plans yet." : $"{plans.Count} plan(s){(plans.Any(p => p.IsDefault && p.IsActive) ? "" : " – no active default plan")}.", false, "Open plans", "/followup/plans", Permissions.FollowUpPlans),
            new("people", "Nurses who follow up, and the infection prevention lead", "Nurses make the calls; the infection prevention lead confirms SSI classification (Quality Manager role or adjust roles).",
                callers > 0 && leads > 0, $"{callers} can follow up, {leads} can confirm SSIs.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("links", "Patient check-in texts", "Set the public web address so check-in links can be sent automatically (needs SMS/email set up in Reminders) and the duty nurse mobile for alerts.",
                s.PublicUrl is not null || !s.SendCheckInLinks, s.PublicUrl is null ? (s.SendCheckInLinks ? "Public web address not set – links are not sent." : "Check-in texts switched off.") : $"Links to {s.PublicUrl}; duty mobile {(s.DutyMobile is null ? "not set" : "set")}.", true, "Open settings", "/followup/plans?tab=settings", Permissions.FollowUpPlans),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> TriageChecksAsync(CancellationToken ct)
    {
        var db = Svc<BrightPAS.Modules.Triage.TriageDbContext>();
        var approved = await db.RuleSets.AsNoTracking().Where(r => r.Status == BrightPAS.Modules.Triage.RuleSetStatus.Approved).Select(r => new { r.Version, r.ApprovedBy, r.ApprovedAt, r.IsExample }).SingleOrDefaultAsync(ct);
        var anyRules = await db.RuleSets.AnyAsync(ct);
        var assessors = await UsersWithAsync(Permissions.TriageAssess, ct);
        var reviewers = await UsersWithAsync(Permissions.TriageReview, ct);
        var approvers = await UsersWithAsync(Permissions.TriageApprove, ct);
        var s = await Svc<BrightPAS.Modules.Triage.TriageService>().SettingsAsync(ct);
        return
        [
            new("rules", "Suitability rules reviewed and approved", "Start from the example rules, change every limit to TDS's agreed criteria with the anaesthetists, then approve (Triage › Rules). Until then triage shows scores only.",
                approved is not null, approved is null ? (anyRules ? "A draft exists – not yet approved." : "No rule set yet.") : $"Version {approved.Version} approved by {approved.ApprovedBy} {(approved.ApprovedAt is { } at ? BrightPAS.Core.NzTime.ToNz(at).ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture) : "")}.",
                false, "Open rules", "/triage/rules", Permissions.TriageRules),
            new("people", "Triage nurses, reviewers and approvers", "Nurses triage; anaesthetists review, confirm ASA and approve rules (adjust in roles).",
                assessors > 0 && reviewers > 0 && approvers > 0, $"{assessors} can triage, {reviewers} can review, {approvers} can approve rules.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("hold", "Booking hold", "Bookings stay at ‘Booked’ until triage is signed off as suitable. Choose all bookings or only some procedures.",
                true, s.HoldBookingUntilSignedOff ? $"On for {(s.HoldProcedures ?? "all procedures")}." : "Off.", true, "Open settings", "/triage/rules?tab=settings", Permissions.TriageRules),
            new("questionnaire", "Pre-admission questionnaire", "Triage reads the patient's questionnaire (PAQ-2). Send links from the booking or the patient record (Forms module).",
                true, "PAQ-2 in use.", true, "Open forms", "/forms", Permissions.FormsSend),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> ConsentChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Consent.ConsentService>();
        var s = await svc.SettingsAsync(ct);
        var published = await Svc<BrightPAS.Modules.Consent.ConsentDbContext>().Sheets.CountAsync(x => x.Status == BrightPAS.Modules.Consent.SheetStatus.Published, ct);
        var approvers = await UsersWithAsync(Permissions.ConsentApprove, ct);
        var confirmers = await UsersWithAsync(Permissions.ConsentConfirm, ct);
        var reminders = await Svc<BrightPAS.Modules.Reminders.ReminderService>().SettingsAsync(ct);
        return
        [
            new("sheets", "Procedure information sheets", "Write an information sheet for each common procedure (what it is, benefits, risks and how often they happen, alternatives, recovery, videos). A second clinician approves each one before it is used.",
                published > 0, $"{published} published.", false, "Open sheets", "/consent?tab=sheets", Permissions.ConsentSheets),
            new("approvers", "Clinicians who approve sheets and confirm consent", "Surgeons approve sheets; surgeons, anaesthetists and nurses confirm consent with the patient on the day (adjust in roles).",
                approvers > 0 && confirmers > 0, $"{approvers} can approve sheets; {confirmers} can confirm on the day.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("url", "Public web address for patient links", "The address patients use from home to open their consent link (the same published address as the patient portal).",
                s.PublicUrl is not null, s.PublicUrl ?? "Not set.", false, "Open settings", "/consent?tab=settings", Permissions.ConsentSheets),
            new("sending", "Text and email sending", "Consent links are sent by text and email through Reminders. Without it, staff copy the link and give it to the patient.",
                reminders.SmsProvider is not (BrightPAS.Modules.Reminders.SmsProvider.TestOutbox or BrightPAS.Modules.Reminders.SmsProvider.Off) || reminders.EmailProvider is not (BrightPAS.Modules.Reminders.EmailProvider.TestOutbox or BrightPAS.Modules.Reminders.EmailProvider.Off), "Uses the Reminders settings.", true, "Open reminders", "/reminders", Permissions.RemindersManage),
            new("gate", "Require signed consent before confirming a booking", "Optional: theatre cannot confirm a booking until the consent is signed. Off by default.",
                s.RequireBeforeConfirm, s.RequireBeforeConfirm ? "On." : "Off.", true, "Open settings", "/consent?tab=settings", Permissions.ConsentSheets),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> ImagingChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Pacs.ImagingService>();
        var s = await svc.SettingsAsync(ct);
        var (folderOk, folderDetail) = await Svc<BrightPAS.Modules.Pacs.ImagingStore>().CheckAsync(ct);
        var watched = s.ImportFolder is { } f && Directory.Exists(f);
        var viewers = await UsersWithAsync(Permissions.ImagingView, ct);
        var filers = await UsersWithAsync(Permissions.ImagingImport, ct);
        return
        [
            new("folder", "Imaging folder", "Where X-ray and scan files are kept on the server (plan the disk space: a CT can be several hundred MB). Back it up with the database.",
                folderOk, folderDetail, false, "Open settings", "/imaging?tab=settings", Permissions.ImagingManage),
            new("watched", "Watched network folder (optional)", "A share the X-ray or scanning machine, or a radiology provider, saves DICOM files to. BrightPAS takes them in every minute. Without one, staff upload files or a CD on the Imaging page.",
                watched, s.ImportFolder is null ? "Not set – staff upload files." : watched ? s.ImportFolder : $"{s.ImportFolder} not found or not readable by the BrightPAS service account.", true, "Open settings", "/imaging?tab=settings", Permissions.ImagingManage),
            new("staff", "Staff who view and file images", "Surgeons, anaesthetists and nurses view images; nurses, surgeons and reception file pictures that could not be matched (adjust in roles).",
                viewers > 0 && filers > 0, $"{viewers} can view, {filers} can file.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> PublicHealthChecksAsync(CancellationToken ct)
    {
        var ph = Svc<BrightPAS.Modules.PublicHealth.PublicHealthService>();
        var s = await ph.SettingsAsync(ct);
        var conditions = (await ph.ConditionsAsync(ct)).Count(c => c.IsActive);
        var vaccines = (await Svc<BrightPAS.Modules.PublicHealth.ImmunisationService>().VaccinesAsync(ct)).Count(v => v.IsActive);
        var ipc = await UsersWithAsync(Permissions.PhInfection, ct);
        return
        [
            new("authority", "Health authority", "Who receives notifications of notifiable diseases (in New Zealand, the Medical Officer of Health), with phone and email.",
                !string.IsNullOrWhiteSpace(s.Authority), s.Authority ?? "Not set.", false, "Open set-up", "/publichealth?tab=setup", Permissions.PhManage),
            new("conditions", "Notifiable conditions", "The country's list of notifiable diseases and how fast each must be notified (starter lists for NZ, Australia and the UK).",
                conditions > 0, $"{conditions} condition(s).", false, "Open set-up", "/publichealth?tab=setup", Permissions.PhManage),
            new("ipc", "Infection control staff", "Staff who record organisms, isolation and outbreaks.",
                ipc > 0, $"{ipc} user(s).", false, "Open users", "/admin/users", Permissions.UsersManage),
            new("vaccines", "Vaccines", "Vaccines given here, and the immunisation register files are sent to.",
                vaccines > 0, $"{vaccines} vaccine(s); register {s.Register}.", true, "Open set-up", "/publichealth?tab=setup", Permissions.PhManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> DicomChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Dicom.DicomNodeService>();
        var s = await svc.SettingsAsync(ct);
        var nodes = (await svc.NodesAsync(ct)).Count(n => n.IsActive);
        var imaging = licence.Status.AccessTo(BrightPAS.Modules.Pacs.ImagingModule.Id) == ModuleAccess.Full;
        return
        [
            new("imaging", "Imaging (PACS) licensed", "DICOM services serve the Imaging archive, so the Imaging module must be licensed too.",
                imaging, imaging ? "Licensed." : "Not licensed.", false, "Licences", "/admin/licence", Permissions.ModulesManage),
            new("node", "BrightPAS's DICOM node", "BrightPAS's AE title and port (and TLS certificate), switched on so other systems can connect.",
                s.Enabled, s.Enabled ? $"{s.AeTitle} on port {s.Port}{(s.Tls ? " (TLS)" : "")}." : "Off.", false, "Open set-up", "/dicom?tab=setup", Permissions.DcmManage),
            new("nodes", "Registered nodes", "The modalities, PACS and viewers BrightPAS talks to: AE title, address, port and what each may do.",
                nodes > 0, $"{nodes} node(s).", false, "Open nodes", "/dicom?tab=nodes", Permissions.DcmManage),
            new("web", "DICOMweb (optional)", "Lets viewers and AI tools use QIDO-RS, WADO-RS and STOW-RS over HTTPS with a signed-in BrightPAS account.",
                s.DicomWeb, s.DicomWeb ? "On." : "Off.", true, "Open set-up", "/dicom?tab=setup", Permissions.DcmManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> OrdersChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Orders.OrderService>();
        var sets = (await svc.SetsAsync(true, ct)).Count;
        var paths = (await svc.PathwaysAsync(true, ct)).Count;
        var s = await svc.SettingsAsync(ct);
        return
        [
            new("sets", "Order sets", "Groups of orders chosen together, e.g. pre-assessment bloods; lab, imaging and medicine codes match the LIS, radiology and pharmacy catalogues.",
                sets > 0, $"{sets} order set(s).", false, "Open order sets", "/orders?tab=sets", Permissions.OrdManage),
            new("alerts", "Decision-support alerts", "High-risk VTE, falls and readmission assessments and amber or red sepsis screens raise an alert for a clinician. Check the rules against local policy first.",
                s.AlertsOn, s.AlertsOn ? "On." : "Off.", false, "Open set-up", "/orders?tab=setup", Permissions.OrdManage),
            new("pathways", "Care pathways (optional)", "Day-by-day steps for common procedures, with variances recorded.",
                paths > 0, $"{paths} pathway(s).", true, "Open pathways", "/orders?tab=pathways", Permissions.OrdManage),
        ];
    }

    private static IReadOnlyList<SetupCheck> SpecialtyChecks(string module) => module switch
    {
        "maternity" => [new("roles", "Who can record", "Nurses and doctors can book pregnancies and record visits and births; give midwives the Nurse role or add Maternity permissions to a role. Check the warning limits (blood pressure, fetal heart, blood loss) against local guidance.",
            true, "Ready.", true, "Open roles", "/admin/roles", Permissions.UsersManage)],
        "icu" => [new("roles", "Who can record", "Nurses, anaesthetists and doctors can admit, score and discharge. SOFA is worked out from the day's worst values; clinicians decide.",
            true, "Ready.", true, "Open roles", "/admin/roles", Permissions.UsersManage)],
        _ => [new("legal", "Legal statuses", "The list starts with NZ Mental Health Act statuses; other wording can be typed. Check review dates follow local law.",
            true, "Ready.", true, "Open mental health", "/mentalhealth", Permissions.MhWrite)],
    };

    private static IReadOnlyList<SetupCheck> MedicineChecks(string module) => module switch
    {
        "renal" => [new("limits", "Session warnings", "Weight gain over 4%, finishing 1 kg from dry weight, URR under 65% and Kt/V under 1.2 are flagged. Check against your renal unit's targets.",
            true, "Ready.", true, "Open dialysis", "/renal", Permissions.RenWrite)],
        "cardiology" => [new("roles", "Who can record", "Doctors record procedures and devices; nurses and allied health can see them. Add cardiology permissions to physiologist roles as needed.",
            true, "Ready.", true, "Open roles", "/admin/roles", Permissions.UsersManage)],
        _ => [new("scores", "Scores", "CURB-65, ABCD², Child-Pugh, eGFR and Wells PE. Check the advice wording against local guidance.",
            true, "Ready.", true, "Open scores", "/medscores", Permissions.MedScore)],
    };

    private async Task<IReadOnlyList<SetupCheck>> StaffAppChecksAsync(CancellationToken ct)
    {
        var rota = (await Svc<BrightPAS.Modules.Apps.StaffAppService>().RotaAsync(BrightPAS.Core.NzTime.Today(clock), 7, ct)).Count;
        return
        [
            new("rota", "On-call rota", "Put who is on call (and a backup) for each team, so pages reach the right person and escalate if not answered.",
                rota > 0, $"{rota} on-call entr(ies) this week.", false, "Open on-call", "/staffapp?tab=oncall", Permissions.StaffAppRota),
            new("phones", "Phones", "Staff open BrightPAS on their phone and add it to the home screen (the installable app from 0.40). Messages stay on the server, not on the phone.",
                true, "Ready.", true, "Open staff app", "/staffapp", Permissions.StaffAppUse),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> KioskChecksAsync(CancellationToken ct)
    {
        var places = (await Svc<BrightPAS.Modules.Apps.KioskService>().PlacesAsync(ct)).Count(p => p.IsActive);
        return
        [
            new("places", "Places and directions", "Add Reception and each clinic area with plain directions; the kiosk sends patients to the place that matches their clinic.",
                places > 0, $"{places} place(s).", false, "Open places", "/kiosk?tab=places", Permissions.KioskManage),
            new("device", "Kiosk device", "Make a user with the Kiosk device role for each kiosk, sign it in once and open /kiosk/screen in full-screen mode. It can only check patients in.",
                true, "Check before go-live.", true, "Open users", "/admin/users", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> NurseCallChecksAsync(CancellationToken ct)
    {
        var tags = (await Svc<BrightPAS.Modules.Apps.NurseCallService>().TagsAsync(null, ct)).Count;
        return
        [
            new("feed", "Nurse call and location feeds", "Your nurse call, location (RTLS) and wearable systems send event lines to /api/nursecall/import as an Integration Administrator, or staff import a file of the same lines.",
                true, "Set up with your vendors.", true, "Open nurse call", "/nursecall?tab=import", Permissions.NcManage),
            new("tags", "Location tags", "Register each tag (staff badge, patient wristband or equipment) so sightings show who or what it is.",
                tags > 0, $"{tags} tag(s).", true, "Open tags", "/nursecall?tab=tags", Permissions.NcManage),
        ];
    }

    private IReadOnlyList<SetupCheck> FlowChecks() =>
    [
        new("parts", "What the command centre shows", "The command centre shows beds, ED, clinics and home care when those modules are licensed. Without bed management it can only show home care and clinics.",
            licence.Status.AccessTo("beds") == ModuleAccess.Full, licence.Status.AccessTo("beds") == ModuleAccess.Full ? "Bed management is on." : "Bed management is not licensed.", true, "Open command centre", "/flow", Permissions.FlowView),
        new("levels", "Escalation plan", "Agree what each level (Normal, Busy, Pressure, Critical) means and who acts; BrightPAS suggests a level from occupancy and waits, the duty manager sets it.",
            true, "Check before go-live.", true, "Open command centre", "/flow", Permissions.FlowManage),
    ];

    private static IReadOnlyList<SetupCheck> CommunityChecks() =>
    [
        new("limits", "Home reading warning limits", "Home readings warn outside fixed limits (heart rate under 40 or over 120, oxygen under 92%, temperature under 35 or 38 °C or more, breathing under 8 or over 24, systolic under 90 or over 180). Check these with your clinical lead.",
            true, "Check before go-live.", true, "Open home care", "/community", Permissions.CommView),
    ];

    private static IReadOnlyList<SetupCheck> EndOfLifeChecks() =>
    [
        new("policy", "Resuscitation and death policies", "Match the resuscitation decision wording, review dates and the death and mortuary steps to your hospital's policy and the coroner's rules.",
            true, "Check before go-live.", true, "Open end of life", "/endoflife", Permissions.EolView),
        new("donation", "Donation referral contacts", "Agree how and when staff refer to the organ and tissue donation service, and who the coordinator is.",
            true, "Check before go-live.", true, "Open end of life", "/endoflife?tab=donation", Permissions.EolView),
    ];

    private async Task<IReadOnlyList<SetupCheck>> PastoralChecksAsync(CancellationToken ct)
    {
        var vols = (await Svc<BrightPAS.Modules.Care.PastoralService>().VolunteersAsync(ct)).Count;
        return
        [
            new("volunteers", "Volunteer register", "Add volunteers with their roles and safety check dates; shifts can't be logged once a check has expired.",
                vols > 0, $"{vols} volunteer(s).", true, "Open volunteers", "/pastoral?tab=volunteers", Permissions.PastManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> ExchangeChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Interop.ExchangeService>().SettingsAsync(ct);
        return
        [
            new("network", "Exchange connection", "Join your national exchange (conformance and agreements first), then set its address and switch sending on. Until then summaries are saved as files to send another way.",
                s.Enabled, s.Enabled ? $"Sending to {BrightPAS.Modules.Interop.ExchangeService.NetworkName(s.Network)}." : "Files only.", true, "Open record exchange", "/exchange?tab=settings", Permissions.XchgManage),
            new("optout", "Opt-out process", "Agree how staff record a patient's wish not to share; BrightPAS refuses to share for patients who opted out.",
                true, "Check before go-live.", true, "Open record exchange", "/exchange", Permissions.XchgView),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> TerminologyChecksAsync(CancellationToken ct)
    {
        var systems = await Svc<BrightPAS.Modules.Interop.TerminologyService>().SystemsAsync(ct);
        var real = systems.Count(x => !x.System.IsDemo && x.Concepts > 0);
        return
        [
            new("releases", "Licensed code releases", "Load your licensed releases (SNOMED CT from your national release centre, ICD, LOINC) as code,display,parent,active files. BrightPAS ships no licensed content; demo codes are marked as demo.",
                real > 0, $"{real} code system(s) loaded.", true, "Open terminology", "/terminology?tab=systems", Permissions.TermManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> OpenEhrChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Interop.OpenEhrService>().SettingsAsync(ct);
        return
        [
            new("cdr", "Clinical data repository", "Set your openEHR repository address (REST API, FLAT format) and upload the two BrightPAS templates to it, then switch sending on. Until then compositions are saved as files.",
                s.Enabled, s.Enabled ? "Sending is on." : "Files only.", true, "Open openEHR", "/openehr?tab=settings", Permissions.EhrManage),
        ];
    }

    private static IReadOnlyList<SetupCheck> ReportsChecks() =>
    [
        new("access", "Who sees patient details", "Only roles with \"See patient details in reports\" see names, numbers and dates of birth; everyone else gets counts and totals. Check the roles before go-live.",
            true, "Check before go-live.", true, "Open roles", "/admin/roles", Permissions.UsersManage),
    ];

    private async Task<IReadOnlyList<SetupCheck>> WarehouseChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Insight.WarehouseService>().SettingsAsync(ct);
        return
        [
            new("nightly", "Nightly load", "Switch the nightly load on so the warehouse stays up to date. Give BI tools a read-only database login for the dw schema.",
                s.NightlyLoad, s.NightlyLoad ? $"Every night from {s.LoadHour}:00, last {s.DaysBack} days." : "Off: load by hand.", true, "Open data warehouse", "/warehouse", Permissions.DwManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> GovernanceChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Insight.GovernanceService>().CatalogueAsync(ct)).Count;
        return
        [
            new("catalogue", "Data catalogue", "Record an owner, classification and how long it is kept for each dataset. Mark a dataset Restricted to need an approved access request.",
                n > 0, $"{n} of {BrightPAS.Web.Integration.ReportDatasets.All.Count} dataset(s) recorded.", true, "Open data governance", "/governance", Permissions.GovManage),
        ];
    }

    private static IReadOnlyList<SetupCheck> DataQualityChecks() =>
    [
        new("owners", "Who fixes what", "Agree who fixes each kind of problem (front desk, coders, finance) and run the checks each month.",
            true, "Check before go-live.", true, "Open data quality", "/dataquality", Permissions.DqView),
    ];

    private async Task<IReadOnlyList<SetupCheck>> BenchmarkingChecksAsync(CancellationToken ct)
    {
        var real = (await Svc<BrightPAS.Modules.Performance.BenchmarkService>().ListAsync(ct)).Count(b => !b.IsDemo);
        return
        [
            new("figures", "Peer figures", "Load peer or national figures (from your network, national reports or a benchmarking club) as a file. Demo figures are marked as such.",
                real > 0, $"{real} figure(s) loaded.", true, "Open benchmarking", "/benchmarking", Permissions.BenchManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> CostingChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Performance.CostingService>().RatesAsync(ct)).Count(r => r.Active);
        return
        [
            new("rates", "Cost rates", "Enter your rates from the general ledger (cost per theatre minute, per case, per bed-day, per ED visit and hour). Review them each year.",
                n > 0, $"{n} active rate(s).", true, "Open costing", "/costing?tab=rates", Permissions.CostManage),
        ];
    }

    // 0.79.0 (ADR 0096)
    private async Task<IReadOnlyList<SetupCheck>> AwarenessChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Adoption.AwarenessService>();
        var s = await svc.SettingsAsync(ct);
        var campaigns = (await svc.CampaignsAsync(ct)).Count;
        return
        [
            new("lessons", "Security lessons for every staff member", "Every role does seven short lessons (fake emails, dodgy links, phone scams, USB sticks, passwords, tailgating, reporting) and refreshes them every year. Tell staff on day one.",
                true, $"Refreshed every {s.RefreshMonths} months.", true, "Open security awareness", "/awareness", Permissions.AwLearn),
            new("alerts", "Unusual-activity alerts", "Alerts when someone opens many records, downloads a lot or keeps failing to sign in. Check the alert levels suit your hospital, and decide who looks at them.",
                s.AlertsOn, s.AlertsOn ? "On." : "Off.", true, "Open security awareness", "/awareness?tab=alerts", Permissions.AwManage),
            new("practice", "Practice phishing emails", "Agree with your managers and staff representatives before the first practice email. Results are for coaching, not blame.",
                campaigns > 0, $"{campaigns} practice run(s).", false, "Open security awareness", "/awareness?tab=practice", Permissions.AwManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> TrainingChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Adoption.TrainingService>().CoursesAsync(true, ct)).Count;
        return [new("courses", "Courses", "Load the starter courses (using BrightPAS safely, patient privacy, downtime) and adapt them to your own policies, or write your own.",
            n > 0, $"{n} active course(s).", true, "Open training", "/training?tab=courses", Permissions.LmsManage)];
    }

    private static IReadOnlyList<SetupCheck> HelpdeskChecks() =>
        [new("team", "Support team", "Give the support team the \"Work on helpdesk tickets\" permission (Administration › Roles). Response targets: urgent 2 h, high 8 h, normal 24 h, low 72 h.",
            true, "Read before use.", true, "Open helpdesk", "/helpdesk", Permissions.HdWork)];

    private static IReadOnlyList<SetupCheck> MigrationChecks() =>
        [new("plan", "Migration plan", "Download the template, fill it from the old system, and check the file first. Import into a test copy before the live system; you can undo a batch within 30 days.",
            true, "Read before use.", true, "Open data migration", "/migration", Permissions.MigRun)];

    private async Task<IReadOnlyList<SetupCheck>> LabRequestChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.LabRequests.LabRequestService>();
        var labs = await svc.DestinationsAsync(true, ct);
        var s = await svc.SettingsAsync(ct);
        return
        [
            new("labs", "Laboratories", "Add each laboratory you send blood tests to and how requests reach it: printed form, HL7 order file, HealthLink outbox, or your own laboratory.",
                labs.Count > 0, $"{labs.Count} laboratory(ies).", true, "Open lab requests", "/labrequests?tab=setup", Permissions.LreqManage),
            new("default", "Default laboratory", "Choose the laboratory most requests go to. Standing orders use it when they have none of their own.",
                s.DefaultDestinationId is not null, s.DefaultDestinationId is null ? "Not chosen yet." : "Chosen.", true, "Open lab requests", "/labrequests?tab=setup", Permissions.LreqManage),
            new("check", "Check with the laboratory", "Send a test order and print a form and tube labels; ask the laboratory to confirm they read the barcode and the order file before you use it for patients.",
                true, "Read before use.", true, "Open lab requests", "/labrequests", Permissions.LreqRequest),
        ];
    }

    // 0.81.0 patient engagement
    private async Task<IReadOnlyList<SetupCheck>> ESignChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Engagement.ESignService>().ListAsync(null, false, ct)).Count;
        return
        [
            new("portal", "Patient address for signing links", "Signing links are opened by patients from home. They use the same patients' address as the portal (Settings › Patient gateway). Without it, sign in person only.",
                licence.Status.AccessTo("portal") != ModuleAccess.None, licence.Status.AccessTo("portal") != ModuleAccess.None ? "Portal licensed." : "Portal not licensed – in-person signing only.", true, "Open portal settings", "/portal/requests", Permissions.PortalManage),
            new("try", "Try a signature", "Send a test PDF for signing in person and check the signed copy on the patient record.", n > 0, $"{n} signing request(s).", true, "Open e-signature", "/esign", Permissions.EsgSend),
        ];
    }

    private IReadOnlyList<SetupCheck> ContactChecks()
    {
        var reminders = licence.Status.AccessTo("reminders") == ModuleAccess.Full;
        var portal = licence.Status.AccessTo("portal") != ModuleAccess.None;
        return
        [
            new("reminders", "Text and email for campaigns", "Reminder campaigns are sent through the Reminders module's outbox (opt-outs and the bulk-send hold apply).", reminders, reminders ? "Reminders licensed." : "Reminders not licensed – calls and chat only.", true, "Open SMS & email", "/reminders", Permissions.RemindersManage),
            new("chat", "Web chat from the portal", "Patients start a chat from their portal link. Give the Contact centre role permission to the staff who answer.", portal, portal ? "Portal licensed." : "Portal not licensed – no web chat.", true, "Open contact centre", "/contact", Permissions.CcWork),
        ];
    }

    private IReadOnlyList<SetupCheck> ProxyChecks()
    {
        var portal = licence.Status.AccessTo("portal") != ModuleAccess.None;
        return [new("portal", "Patient portal", "Family and carer links open the patient portal with only the areas you allow.", portal, portal ? "Portal licensed." : "The portal must be licensed.", false, "Open modules", "/admin/modules", Permissions.ModulesManage)];
    }

    private async Task<IReadOnlyList<SetupCheck>> MedCertChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Engagement.MedCertService>().ListAsync(null, ct)).Count;
        return [new("try", "Issue a test certificate", "Issue one to a test patient, check the PDF with your clinicians and void it. Each certificate needs the clinician's registration number.", n > 0, $"{n} certificate(s).", true, "Open medical certificates", "/medcerts", Permissions.McIssue)];
    }

    private static IReadOnlyList<SetupCheck> RecordRequestChecks() =>
        [new("people", "Who does the release check", "A second person (usually the privacy officer) checks the authority and documents before release. Give them the release permission.", true, "Privacy officer role has it by default.", true, "Open roles", "/admin/roles", Permissions.UsersManage)];

    private static IReadOnlyList<SetupCheck> EligibilityChecks() =>
        [new("who", "Who checks eligibility", "Front desk staff check eligibility at booking (category and the document seen); finance runs non-resident accounts. Accidents are covered by ACC whatever the residency.", true, "Reception and nurses check; Finance runs accounts.", true, "Open eligibility", "/eligibility", Permissions.EligCheck)];

    private static IReadOnlyList<SetupCheck> EquityChecks() =>
        [new("kaupapa", "Agree how ethnicity is asked", "Ethnicity is self-identified (HISO 10001): ask the patient using the standard question, record up to six, and confirm it on the Equity tab. Talk with your Māori health advisors about whānau roles and reporting.", true, "Standard question in use.", true, "Open equity", "/equity", Permissions.EqReport)];

    private async Task<IReadOnlyList<SetupCheck>> AuBillingChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Equity.AuBillingService>();
        var items = (await svc.ItemsAsync(null, ct)).Count(i => !i.IsDemo);
        return
        [
            new("pl", "Load the Prescribed List", "Import the current Prescribed List of Medical Devices and Human Tissue Products (CSV: code, name, sponsor, group, benefit). Load each update (March, July, November).", items > 0, $"{items} item(s) loaded.", true, "Open Australian billing", "/aubilling", Permissions.AubManage),
            new("pbs", "Check the PBS amounts", "Check the co-payments and safety net thresholds each 1 January.", true, "See Australian billing › Settings.", true, "Open Australian billing", "/aubilling", Permissions.AubManage),
            new("terminal", "HICAPS / Tyro", "Claims are made on the terminal; type the answer in or import the terminal's end-of-day export file.", true, "Import from file.", true, "Open Australian billing", "/aubilling", Permissions.AubClaim),
        ];
    }

    private static IReadOnlyList<SetupCheck> WardAuditChecks() =>
        [new("plan", "Plan the audits", "Agree how often each ward does hand hygiene, chart and environment audits (for example monthly), and who follows up actions.", true, "Built-in forms ready.", true, "Open ward audits", "/wardaudits", Permissions.WaManage)];

    private async Task<IReadOnlyList<SetupCheck>> VisitorChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Equity.VisitorService>().WardsAsync(ct)).Count;
        var ic = licence.Status.AccessTo("publichealth") != ModuleAccess.None;
        return
        [
            new("rules", "Set visiting rules per ward", "Visiting hours, visitors per patient and per ward, and the limit during an outbreak.", n > 0, $"{n} ward(s) set up.", false, "Open visitors", "/visitors", Permissions.VisManage),
            new("ic", "Outbreaks from infection control", "When infection control declares an outbreak naming a ward, that ward's outbreak limit applies automatically.", ic, ic ? "Infection control licensed." : "Not licensed – switch outbreak limits on by hand.", true, "Open visitors", "/visitors", Permissions.VisManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> AiAssistChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Smart.AiAssistantService>().SettingsAsync(ct);
        return
        [
            new("engine", "Choose the AI engine", "Built-in uses no AI (it sorts and quotes the record). An on-site model keeps everything in the hospital. A cloud model only sees de-identified text and needs a privacy assessment first.", true, $"Engine: {s.Mode}.", true, "Open AI assistant", "/aiassist", Permissions.AiaManage),
            new("govern", "Agree how drafts are checked", "Every answer is a draft with its sources; the clinician accepts, edits or rejects it. Review the usage report (rejected and unsupported answers) at your clinical governance meeting.", true, "Usage report ready.", true, "Open AI assistant", "/aiassist", Permissions.AiaManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> PumpChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Smart.PumpService>();
        var drugs = (await svc.LibraryAsync(false, ct)).Count; var pumps = (await svc.PumpsAsync(ct)).Count;
        return
        [
            new("library", "Load the drug library", "Pharmacy loads the same drug library as the pumps (CSV: drug, care area, concentration, text, unit, soft and hard limits) and keeps them in step.", drugs > 0, $"{drugs} drug entries.", false, "Open smart pumps", "/pumps", Permissions.PumpManage),
            new("pumps", "List the pumps", "Add each pump's serial number, model and ward so orders can be sent to it.", pumps > 0, $"{pumps} pump(s).", false, "Open smart pumps", "/pumps", Permissions.PumpManage),
            new("gateway", "Pump gateway", "Send programming messages (HL7) to the pump vendor's gateway, or save them as files; read pump events back from the gateway's file.", true, "Messages and files ready.", true, "Open smart pumps", "/pumps", Permissions.PumpManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> AlarmChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Smart.AlarmService>().RulesAsync(ct)).Count(r => r.IsActive);
        return
        [
            new("rules", "Set routing rules", "For each source and ward, say who gets the alarm first, second and third, and how long before it moves on.", n > 0, $"{n} rule(s).", false, "Open alarm routing", "/alarms", Permissions.AlmManage),
            new("phones", "Phones", "Nurses see their alarms in the staff app (My alarms). Alarms from middleware come in by file or the alarm API.", true, "My alarms ready.", true, "Open alarm routing", "/alarms", Permissions.AlmManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> CabinetChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Smart.CabinetService>().CabinetsAsync(ct)).Count;
        return
        [
            new("cabinets", "List the cabinets and pockets", "Add each cabinet or robot with its pockets, medicines and par levels.", n > 0, $"{n} cabinet(s).", false, "Open dispensing cabinets", "/cabinets", Permissions.AdcManage),
            new("files", "Cabinet files", "Read each cabinet's transaction file in (duplicates are skipped) and send it the patient medicines list.", true, "Import and export ready.", true, "Open dispensing cabinets", "/cabinets", Permissions.AdcManage),
        ];
    }

    private IReadOnlyList<SetupCheck> MedRecChecks()
    {
        var rx = licence.Status.AccessTo("prescribing") == ModuleAccess.Full;
        return
        [
            new("roles", "Who reconciles", "Nurses, doctors and pharmacists can record home medicines and reconcile; pharmacists also read files and see the report.", true, "Roles ready.", false, "Open users", "/admin/users", Permissions.UsersManage),
            new("chart", "Compare with the chart", "With prescribing licensed, gaps between the home list and the medicines charted are shown.", rx, rx ? "Prescribing is on." : "Prescribing is not licensed – no chart comparison.", true, "Open medicines reconciliation", "/medrec", Permissions.MrecView),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> SafeguardingChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Safety.SafeguardingService>().SettingsAsync(ct);
        return
        [
            new("settings", "Who to screen and how often", "Set the youngest age to screen, how often to screen again, and how often restraint checks are due.", true, $"Age {s.MinAge}+, every {s.RescreenMonths} months, checks every {s.CheckMinutes} min.", true, "Open safeguarding", "/safeguarding", Permissions.SgManage),
            new("lead", "Name the safeguarding lead", "Only people with 'safeguarding.view' (the Quality manager role by default) can read what was said in a screen.", true, "Quality manager role ready.", false, "Open users", "/admin/users", Permissions.UsersManage),
        ];
    }

    private static IReadOnlyList<SetupCheck> ClinicalPhotoChecks() =>
        [new("phones", "Take photos on a phone", "Open BrightPAS on a hospital phone or tablet; photos go straight into the record and are not kept on the device.", true, "Ready.", true, "Open clinical photos", "/photos", Permissions.CphTake)];

    private async Task<IReadOnlyList<SetupCheck>> AgedCareChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.AgedCare.AgedCareService>();
        var residents = (await svc.ListAsync(false, ct)).Count;
        var s = await svc.SettingsAsync(ct);
        return
        [
            new("residents", "Add your residents", "Add each resident with their level of care, funding and admission date. Due dates are worked out from there.", residents > 0, $"{residents} resident(s).", false, "Open aged care", "/agedcare", Permissions.AgeWrite),
            new("times", "Check how often things are due", "Set from the age-related residential care agreement: change them if your contract differs.", true, $"First assessment {s.FirstAssessmentDays} days, then every {s.RoutineMonths} months; care plan {s.PlanDays} days, reviewed every {s.PlanReviewMonths} months.", true, "Open aged care", "/agedcare", Permissions.AgeManage),
            new("interrai", "Keep using your interRAI system", "interRAI assessments are licensed, so they are done in the approved interRAI software. BrightPAS keeps the date, the assessor and the results; type them in or bring in a results file.", true, "Ready.", true, "Open aged care", "/agedcare", Permissions.AgeManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> RehabChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.AgedCare.RehabService>().ListAsync(true, ct)).Count;
        return
        [
            new("episodes", "Start your first rehab episode", "Add the patient, why they need rehab, the lead clinician and the weekly therapy target, then agree the goals.", n > 0, $"{n} rehab episode(s).", false, "Open rehab", "/rehab", Permissions.RehWrite),
            new("fim", "FIM scores need accredited assessors", "The FIM is licensed. BrightPAS keeps only the two totals, typed in from an accredited assessor's own score sheet.", true, "Ready.", true, "Open rehab", "/rehab", Permissions.RehWrite),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> StudiesChecksAsync(CancellationToken ct)
    {
        var list = await Svc<BrightPAS.Modules.Studies.StudyService>().ListAsync(false, ct);
        var blocked = list.Count(s => s.Status == nameof(BrightPAS.Modules.Studies.StudyStatus.Recruiting) && s.Blockers.Count > 0);
        return
        [
            new("studies", "Add your studies", "Add each study with its registry number, sponsor, principal investigator and current consent form version.", list.Count > 0, $"{list.Count} open stud(ies).", false, "Open research studies", "/studies", Permissions.StdManage),
            new("approvals", "Record ethics and locality approvals", "A study recruits only with current ethics and locality approvals (and Māori consultation when it uses Māori data). Expiry reminders show 60 days ahead.", blocked == 0, blocked == 0 ? "No recruiting study is missing an approval." : $"{blocked} recruiting stud(ies) missing an approval.", false, "Open research studies", "/studies", Permissions.StdManage),
            new("role", "Give research staff their role", "The Research coordinator role finds, consents and enrols participants. Surgeons can enrol; nurses see the banner.", true, "Research coordinator role ready.", false, "Open users", "/admin/users", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> StudyVisitChecksAsync(CancellationToken ct)
    {
        var studies = await Svc<BrightPAS.Modules.Studies.StudyService>().ListAsync(false, ct);
        var visits = Svc<BrightPAS.Modules.Studies.StudyVisitService>();
        var withSchedule = 0;
        foreach (var s in studies) if ((await visits.ScheduleAsync(s.Id, ct)).Count > 0) withSchedule++;
        return
        [
            new("schedule", "Set each study's visit schedule", "Add the protocol's visits (day and window) and mark each test or procedure as paid by the sponsor or the hospital.", studies.Count == 0 || withSchedule > 0, $"{withSchedule} of {studies.Count} stud(ies) have a schedule.", true, "Open study visits", "/studyvisits", Permissions.StvManage),
        ];
    }

    private static IReadOnlyList<SetupCheck> TrialSafetyChecks() =>
    [
        new("who", "Agree who records and reports", "Doctors and nurses record adverse events; research coordinators record what was sent to the sponsor, regulator and ethics committee. The clocks start when the site first knows.", true, "Ready.", false, "Open trial adverse events", "/trialsafety", Permissions.TsafRecord),
        new("regulator", "Set each study's regulator", "Choose Medsafe, TGA, MHRA or FDA on each serious event so the 7 or 15-day regulator clock shows. BrightPAS keeps the record; the sponsor's own system still sends the report.", true, "Ready.", true, "Open trial adverse events", "/trialsafety", Permissions.TsafReport),
    ];

    private async Task<IReadOnlyList<SetupCheck>> TrialMedChecksAsync(CancellationToken ct)
    {
        var kits = await Svc<BrightPAS.Modules.Studies.TmedDbContext>().Kits.AsNoTracking().CountAsync(ct);
        return
        [
            new("receive", "Receive your trial kits", "Scan or type each kit number as the shipment arrives. Kits stay apart from hospital stock and are never used for other patients.", kits > 0, $"{kits} kit(s) received.", true, "Open trial medicines", "/trialmeds", Permissions.TmedManage),
            new("unblind", "Agree who may unblind", "Only pharmacists and doctors can unblind a kit in an emergency. Every unblinding is recorded with the reason.", true, "Ready.", false, "Open users", "/admin/users", Permissions.UsersManage),
        ];
    }

    private static IReadOnlyList<SetupCheck> BiobankChecks() =>
    [
        new("freezers", "Name your freezers", "Use the same freezer, rack and box names as the labels on them. One sample per position.", true, "Ready.", true, "Open biobank", "/biobank", Permissions.BioManage),
        new("consent", "Check consent after withdrawals", "When a participant withdraws, samples they no longer allow are flagged to destroy. Run the consent check after any bulk change.", true, "Ready.", true, "Open biobank", "/biobank", Permissions.BioManage),
    ];

    private static IReadOnlyList<SetupCheck> ResearchFinanceChecks() =>
    [
        new("budget", "Enter each study's budget", "Add the per-participant, per-visit, fixed and overhead lines from the clinical trial agreement, and which grant or sponsor pays each.", true, "Ready.", true, "Open research finance", "/researchfinance", Permissions.RfinManage),
    ];

    private static IReadOnlyList<SetupCheck> ResearchDataChecks() =>
    [
        new("monitors", "Add outside monitors as users", "Give each sponsor or CRO monitor a user with the Research monitor role, then grant access to one study with an end date.", true, "Ready.", true, "Open research data", "/researchdata", Permissions.RdatManage),
        new("tre", "Agree who approves research projects", "The privacy officer approves trusted research environment projects. Only counts leave; groups under 5 are hidden.", true, "Ready.", false, "Open research data", "/researchdata", Permissions.RdatManage),
    ];

    private async Task<IReadOnlyList<SetupCheck>> TheatreUtilChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Safety.TheatreUtilService>().SettingsAsync(ct);
        return
        [
            new("times", "Record theatre in and out times", "Utilisation uses the in and out times recorded on each case on the theatre list.", true, "Uses the theatre list.", false, "Open theatre", "/theatre", Permissions.TheatreView),
            new("targets", "Targets", "Set the utilisation target, turnaround and late-start grace.", true, $"Target {s.TargetPercent}%, turnaround {s.TurnaroundMinutes} min, grace {s.LateStartGraceMinutes} min.", true, "Open theatre utilisation", "/theatreutil", Permissions.TuManage),
        ];
    }

    private static IReadOnlyList<SetupCheck> StaffHealthChecks() =>
        [new("role", "Give occupational health their role", "Only the Occupational health role sees staff health records. Every staff member sees their own and can report a needlestick.", true, "Occupational health role ready.", false, "Open users", "/admin/users", Permissions.UsersManage)];

    private async Task<IReadOnlyList<SetupCheck>> SelfBookChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.LabRequests.SelfBookService>();
        var n = (await svc.OnlineClinicsAsync(ct)).Count;
        var s = await svc.SettingsAsync(ct);
        return
        [
            new("clinics", "Clinics open for online booking", "Choose which clinics patients and specialists' rooms may book online, how far ahead and how much notice you need.",
                n > 0, $"{n} clinic(s).", true, "Open booking", "/booking?tab=online", Permissions.SbkManage),
            new("switch", "Online booking switched on", "Online booking is off until you switch it on for patients (from the portal), for specialists' rooms, or both.",
                s.PatientsOn || s.RoomsOn, s.PatientsOn || s.RoomsOn ? $"Patients {(s.PatientsOn ? "on" : "off")}, rooms {(s.RoomsOn ? "on" : "off")}." : "Off.", true, "Open booking", "/booking?tab=online", Permissions.SbkManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> ErpChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Adoption.ErpService>().SettingsAsync(ct);
        return [new("system", "Finance system and account codes", "Choose Oracle, SAP or Workday and enter your company and account codes. Load the first file into a test company and check it against your system's import template.",
            s.UpdatedAt is not null, s.UpdatedAt is null ? "Not set yet." : $"{s.System}.", true, "Open finance links", "/erp", Permissions.ErpManage)];
    }

    private async Task<IReadOnlyList<SetupCheck>> PopulationChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Performance.PopulationHealthService>().ProgrammesAsync(ct)).Count(p => p.IsActive);
        return
        [
            new("programmes", "Screening and follow-up programmes", "Load the starter programmes or add your own, then check the ages, intervals and \"done\" words against your country's current national programmes.",
                n > 0, $"{n} active programme(s).", true, "Open population health", "/pophealth?tab=programmes", Permissions.PopManage),
            new("risk", "Risk score", "The risk score is a simple count to sort lists (age, admissions, ED visits, social needs, overdue programmes). It is not a validated clinical score.",
                true, "Read before use.", true, "Open population health", "/pophealth?tab=risk", Permissions.PopView),
        ];
    }

    private static IReadOnlyList<SetupCheck> RegistryChecks() =>
    [
        new("dictionary", "Registry data dictionaries", "The question sets are demonstrations. Match each to the registry's current data dictionary and agree how patients can opt out.",
            true, "Check before go-live.", true, "Open registries", "/registries", Permissions.RegView),
    ];

    private static IReadOnlyList<SetupCheck> ReturnsChecks() =>
    [
        new("layout", "Official specification", "The layouts are demonstrations based on public specifications. Check each field against your state, commissioner or data program's current specification before sending.",
            true, "Check before go-live.", true, "Open government returns", "/returns", Permissions.RetView),
    ];

    private async Task<IReadOnlyList<SetupCheck>> PacksChecksAsync(CancellationToken ct)
    {
        var on = (await Svc<BrightPAS.Modules.Packs.PackService>().CatalogueAsync(ct)).Count(p => p.IsOn);
        return
        [
            new("packs", "Packs in use", "Turn off the packs your hospital doesn't use, so staff only see their own specialty's forms.",
                on > 0, $"{on} pack(s) on.", false, "Open packs", "/packs?tab=settings", Permissions.PacksManage),
            new("wording", "Questionnaire wording", "Oxford knee and hip, SNOT-22 and IPSS wording belongs to their authors; check your licence to use them and the advice wording against local guidance.",
                true, "Check before go-live.", true, "Open packs", "/packs", Permissions.PacksView),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> BloodBankChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Medicine.BloodBankService>().StockAsync(ct)).Count;
        return
        [
            new("stock", "Blood stock", "Receive units from the blood service (unit number, product, group, expiry) so they can be issued. Only compatible units are offered.",
                n > 0, $"{n} unit(s) in stock.", false, "Open blood stock", "/bloodbank?tab=stock", Permissions.BbLab),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> OncologyChecksAsync(CancellationToken ct)
    {
        var n = (await Svc<BrightPAS.Modules.Specialties.OncologyService>().RegimensAsync(true, ct)).Count;
        return
        [
            new("regimens", "Regimen library", "Chemotherapy regimens with doses per m² or flat doses, cycles and interval. Check each against your cancer service's approved protocols before use.",
                n > 0, $"{n} regimen(s).", false, "Open regimens", "/oncology?tab=regimens", Permissions.OncManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> RecordsChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Records.DowntimeService>().SettingsAsync(ct);
        var rules = (await Svc<BrightPAS.Modules.Records.RetentionService>().RulesAsync(ct)).Count(r => r.IsActive && r.Country == BrightPAS.Core.Regional.CountryCode);
        return
        [
            new("packs", "Downtime packs (optional)", "How often an encrypted copy of the day's lists is written, where, and the password wards use to open it. Recommended; without it packs can still be downloaded by hand.",
                s.PackMinutes > 0 && s.PackPassword is not null, s.PackMinutes > 0 ? $"Every {s.PackMinutes} min to {s.PackFolder}." : "Off.", true, "Open set-up", "/records?tab=setup", Permissions.RecManage),
            new("rules", "Retention rules", "How long records are kept in this country (starter rules for NZ, Australia, the UK and the US).",
                rules > 0, $"{rules} rule(s).", false, "Open set-up", "/records?tab=setup", Permissions.RecManage),
            new("scan", "Scan folder (optional)", "A folder the scanner saves to; BrightPAS reads it every minute. Uploading in the browser works without it.",
                !string.IsNullOrWhiteSpace(s.ScanFolder), s.ScanFolder ?? "Not set (upload only).", true, "Open set-up", "/records?tab=setup", Permissions.RecManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> ServicesChecksAsync(CancellationToken ct)
    {
        var supply = Svc<BrightPAS.Modules.Services.SupplyService>();
        var stores = await supply.StoresAsync(ct);
        var items = (await supply.ItemsAsync(ct)).Count(i => i.IsActive);
        var staff = await UsersWithAsync(Permissions.SvcWork, ct);
        var central = stores.Any(s => s.IsCentral && s.IsActive);
        return
        [
            new("stores", "Stores", "The central store and each ward's supply cupboard.",
                central && stores.Any(s => !s.IsCentral && s.IsActive), central ? $"{stores.Count(s => s.IsActive)} store(s)." : "No central store yet.", false, "Open set-up", "/services?tab=setup", Permissions.SvcManage),
            new("items", "Items and par levels", "What is stocked (with barcodes) and how much each ward should hold; items can be loaded from a CSV file.",
                items > 0, $"{items} item(s).", false, "Open set-up", "/services?tab=setup", Permissions.SvcManage),
            new("staff", "Porters, cleaners, store and kitchen staff", "Give them the \"Support services\" role so they can take and finish jobs.",
                staff > 0, $"{staff} user(s).", false, "Open users", "/admin/users", Permissions.UsersManage),
            new("targets", "Response targets", "How quickly porter and cleaning jobs should start, and the ambulance handover target.",
                true, "Set (defaults 30 / 60 / 30 minutes).", true, "Open set-up", "/services?tab=setup", Permissions.SvcManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> AnalyticsChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Analytics.AnalyticsService>();
        var measures = svc.Measures.Count;
        var s = await svc.SettingsAsync(ct);
        var targets = (await svc.TargetsAsync(ct)).Count;
        var viewers = await UsersWithAsync(Permissions.AnalyticsView, ct);
        return
        [
            new("measures", "Measures", "Figures come from the licensed modules; a module that is not licensed adds no measures.",
                measures > 0, $"{measures} measure(s) available.", false, "Open analytics", "/analytics", Permissions.AnalyticsView),
            new("viewers", "Who sees the figures", "Managers and leads who look at the boards.",
                viewers > 0, $"{viewers} user(s).", false, "Open users", "/admin/users", Permissions.UsersManage),
            new("targets", "Targets", "Goals that colour tiles green, amber or red.",
                targets > 0, $"{targets} target(s).", true, "Open targets", "/analytics?tab=setup", Permissions.AnalyticsManage),
            new("nightly", "Nightly figures", "Last night's figures are worked out after the set hour.",
                true, $"After {s.SnapshotHour}:00; last run {(s.LastRunAt is { } t ? BrightPAS.Core.NzTime.ToNz(t).ToString("d MMM HH:mm", System.Globalization.CultureInfo.InvariantCulture) : "not yet")}.", true, "Open settings", "/analytics?tab=setup", Permissions.AnalyticsManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> EmpiChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Empi.EmpiService>();
        var sources = (await svc.SourcesAsync(ct)).Count(x => x.IsActive);
        var s = await svc.SettingsAsync(ct);
        var linkers = await UsersWithAsync(Permissions.EmpiLink, ct);
        return
        [
            new("sources", "Other systems", "Each system that sends patient identities (another hospital, a lab, a GP or regional system) with its assigning authority.",
                sources > 0, $"{sources} system(s).", false, "Open systems", "/empi?tab=setup", Permissions.EmpiManage),
            new("reviewers", "Reviewers", "Staff who review possible matches (health information or privacy staff).",
                linkers > 0, $"{linkers} user(s).", false, "Open users", "/admin/users", Permissions.UsersManage),
            new("scores", "Match scores", "The score that sends a possible match to the review list, and whether high scores link automatically (off by default).",
                true, $"Review at {s.ReviewScore}; automatic linking {(s.AutoLink ? $"on at {s.AutoLinkScore}" : "off")}.", true, "Open settings", "/empi?tab=setup", Permissions.EmpiManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> DrgChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Drg.DrgService>();
        var versions = await svc.VersionsAsync(ct);
        var current = versions.FirstOrDefault(v => v.IsCurrent);
        return
        [
            new("tables", "Grouper tables", "A grouper version with its DRG table (weights, average stay, trim points) and grouping rules, loaded from the hospital's licensed files.",
                versions.Any(v => v.Groups > 0 && v.Rules > 0), $"{versions.Count} version(s).", false, "Open tables", "/drg?tab=tables", Permissions.DrgManage),
            new("current", "Version in use", "The grouper version used to group episodes and its price for one cost weight.",
                current is not null, current is null ? "Not chosen." : $"{current.Code} at {current.BasePrice} {current.Currency}", false, "Open tables", "/drg?tab=tables", Permissions.DrgManage),
            new("demo", "Official tables", "Demo tables are for practice only; load the official licensed tables (or use an official grouper program) before real funding figures.",
                current is null || !current.IsDemo, current?.IsDemo == true ? "Using the demo table." : "OK", true, "Open tables", "/drg?tab=tables", Permissions.DrgManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> RevenueChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Revenue.RevenueService>();
        var payers = (await svc.PayersAsync(ct)).Count(p => p.IsActive);
        var fees = (await svc.FeesAsync(ct)).Count(f => f.IsActive);
        var s = await svc.SettingsAsync(ct);
        return
        [
            new("payers", "Payers", "Each insurer or government payer with its country, claim file format and filing limit.",
                payers > 0, $"{payers} payer(s).", false, "Open payers", "/revenue?tab=setup", Permissions.RcmManage),
            new("fees", "Fee schedules", "Item codes and amounts for each country (MBS, CPT/HCPCS, insurer codes).",
                fees > 0, $"{fees} fee item(s).", false, "Open fees", "/revenue?tab=setup", Permissions.RcmManage),
            new("billing", "Billing identifiers", "The organisation's billing name and number (and US tax ID) used in claim files.",
                s.BillingName is not null && s.BillingNumber is not null, s.BillingNumber is null ? "Not set." : $"{s.BillingName} {s.BillingNumber}", true, "Open settings", "/revenue?tab=settings", Permissions.RcmManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> LisChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Lis.LisService>();
        var tests = await svc.TestsAsync(ct);
        var active = tests.Count(t => t.IsActive);
        var ranges = tests.Count(t => t.IsActive && !t.IsText && t.RefLow is null && t.RefHigh is null);
        var scientists = await UsersWithAsync(Permissions.LisAuthorise, ct);
        return
        [
            new("tests", "Test list", "Each test with its department, specimen and container, units, turnaround and reference and critical limits.",
                active > 0, $"{active} test(s).", false, "Open tests", "/lis?tab=setup", Permissions.LisManage),
            new("ranges", "Reference ranges", "Number tests need a reference range so high and low results are flagged.",
                active > 0 && ranges == 0, ranges == 0 ? "All number tests have a range." : $"{ranges} number test(s) without a range.", true, "Open tests", "/lis?tab=setup", Permissions.LisManage),
            new("staff", "Who authorises", "Scientists check and authorise results (adjust in roles).",
                scientists > 0, $"{scientists} scientist(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> RadiologyChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Radiology.RadiologyService>();
        var rooms = (await svc.RoomsAsync(ct)).Count(r => r.IsActive);
        var exams = (await svc.ExamsAsync(ct)).Count(e => e.IsActive);
        var radiographers = await UsersWithAsync(Permissions.RisPerform, ct);
        var radiologists = await UsersWithAsync(Permissions.RisReport, ct);
        return
        [
            new("rooms", "Imaging rooms", "Each room with the type of imaging done there (X-ray, CT, ultrasound, MRI…).",
                rooms > 0, $"{rooms} room(s).", false, "Open rooms", "/radiology?tab=setup", Permissions.RisManage),
            new("exams", "Examination list", "The examinations you do, with the type of imaging, body part, room time and whether contrast is used.",
                exams > 0, $"{exams} examination(s).", false, "Open examinations", "/radiology?tab=setup", Permissions.RisManage),
            new("staff", "Who uses it", "Radiographers record examinations; radiologists vet orders and report (adjust in roles).",
                radiographers > 0 && radiologists > 0, $"{radiographers} radiographer(s), {radiologists} radiologist(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> PharmacyChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Pharmacy.PharmacyService>();
        var locs = (await svc.LocationsAsync(ct)).Where(l => l.IsActive).ToList();
        var stores = locs.Count(l => l.Kind == BrightPAS.Modules.Pharmacy.LocationKind.Pharmacy);
        var items = (await svc.ItemsAsync(ct)).Count(i => i.IsActive);
        var checkers = await UsersWithAsync(Permissions.PharmCheck, ct);
        var dispensers = await UsersWithAsync(Permissions.PharmDispense, ct);
        return
        [
            new("locations", "Stock locations", "At least one pharmacy store, then the ward, theatre and clinic cupboards that hold stock.",
                stores > 0, $"{stores} pharmacy store(s), {locs.Count - stores} other location(s).", false, "Open locations", "/pharmacy?tab=setup", Permissions.PharmManage),
            new("items", "Stock items", "Each medicine the pharmacy holds: form, strength, unit, whether it is a controlled drug, and the reorder level.",
                items > 0, $"{items} item(s).", false, "Open items", "/pharmacy?tab=setup", Permissions.PharmManage),
            new("staff", "Who uses it", "Pharmacists check requests; pharmacy staff dispense and keep stock; nurses and doctors ask for medicines (adjust in roles).",
                checkers > 0 && dispensers > 0, $"{checkers} can check, {dispensers} can dispense.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> OutpatientsChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Outpatients.OutpatientService>();
        var clinics = (await svc.ClinicsAsync(ct)).Count(c => c.IsActive);
        var s = await svc.SettingsAsync(ct);
        var bookers = await UsersWithAsync(Permissions.OpdBook, ct);
        var clinicians = await UsersWithAsync(Permissions.OpdClinical, ct);
        return
        [
            new("clinics", "Clinics", "Each clinic with its specialty, clinician, place, usual visit type (in person, video or phone) and visit lengths. Then add sessions (date and times) to book into.",
                clinics > 0, $"{clinics} clinic(s).", false, "Open clinics", "/outpatients?tab=clinics", Permissions.OpdManage),
            new("video", "Video visits (optional)", "The link of your own video service with {room} where the room name goes (for example your Teams, Zoom or Jitsi room address). Without it, video visits can still be booked but no link is shown.",
                s.VideoUrlTemplate is not null, s.VideoUrlTemplate is not null ? "Set." : "Not set.", true, "Open settings", "/outpatients?tab=settings", Permissions.OpdManage),
            new("staff", "Who uses it", "Reception books and marks arrivals; clinicians and clinic nurses start visits and record outcomes (adjust in roles).",
                bookers > 0 && clinicians > 0, $"{bookers} can book, {clinicians} can see patients.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> BedsChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Beds.BedService>();
        var wards = (await svc.WardsAsync(ct)).Count(w => w.IsActive);
        var beds = (await svc.BedsAsync(ct: ct)).Count(b => b.IsActive);
        var s = await svc.SettingsAsync(ct);
        var writers = await UsersWithAsync(Permissions.BedsWrite, ct);
        var requesters = await UsersWithAsync(Permissions.BedsRequest, ct);
        return
        [
            new("wards", "Wards and beds", "Each ward and its beds (name or number, and features such as single room or isolation), so the bed board shows every bed.",
                wards > 0 && beds > 0, $"{wards} ward(s), {beds} bed(s).", false, "Open wards and beds", "/beds?tab=wards", Permissions.BedsManage),
            new("targets", "Warnings", "How long a patient may wait for a bed before it is flagged, and the occupancy shown as busy (85 % is the usual safe level).",
                s.UpdatedAt is not null, s.UpdatedAt is not null ? $"Wait {s.RequestWaitHours} h, busy at {s.OccupancyWarnPercent} %." : "Defaults in use – check them.", true, "Open settings", "/beds?tab=settings", Permissions.BedsManage),
            new("staff", "Who uses it", "Doctors and ED staff ask for beds; the bed manager, ward clerks and nurses admit, move and discharge (adjust in roles).",
                writers > 0 && requesters > 0, $"{requesters} can ask for a bed, {writers} can admit, move and discharge.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> EdChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Ed.EdService>().SettingsAsync(ct);
        var bays = BrightPAS.Modules.Ed.EdService.BayList(s).Count;
        var triage = await UsersWithAsync(Permissions.EdWrite, ct);
        var arrive = await UsersWithAsync(Permissions.EdArrive, ct);
        return
        [
            new("bays", "Bays and areas", "The beds, chairs and rooms patients are placed in, so the board shows who is where.",
                bays > 0, bays > 0 ? $"{bays} bay(s)." : "None yet.", false, "Open settings", "/ed?tab=settings", Permissions.EdManage),
            new("targets", "Triage scale and targets", "The triage scale in use and the longest wait for each category, plus the time-in-department target. Defaults follow the Australasian Triage Scale and a 6-hour stay.",
                s.UpdatedAt is not null, s.UpdatedAt is not null ? $"{s.ScaleName}, {s.StayTargetHours} h stay." : "Defaults in use – check them.", true, "Open settings", "/ed?tab=settings", Permissions.EdManage),
            new("staff", "Who uses it", "Reception books patients in; nurses triage; nurses and doctors place, see and discharge patients (adjust in roles).",
                triage > 0 && arrive > 0, $"{arrive} can book in, {triage} can triage and treat.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> NursingChecksAsync(CancellationToken ct)
    {
        var db = Svc<BrightPAS.Modules.Nursing.NursingDbContext>();
        var settingsSaved = await db.Settings.AnyAsync(ct);
        var rostered = await Svc<BrightPAS.Modules.Rostering.RosterDbContext>().Staff.CountAsync(s => s.IsActive, ct);
        var types = await db.ItemTypes.CountAsync(t => t.IsActive && t.RequiredFor != null, ct);
        var pathways = await db.Templates.CountAsync(t => t.Status == BrightPAS.Modules.Nursing.TemplateStatus.Approved, ct);
        var nurses = await UsersWithAsync(Permissions.NursingWrite, ct);
        var keepers = await UsersWithAsync(Permissions.NursingStaff, ct);
        return
        [
            new("rules", "Staffing rules", "Nurses per theatre, patients per nurse in recovery and on the ward, recovery times by anaesthetic, minimum nurses and ward places. BrightPAS uses these to suggest how many nurses each half hour needs – the nurse in charge decides.",
                settingsSaved, settingsSaved ? "Saved." : "Not saved yet – the defaults are being used.", false, "Open settings", "/nursing?tab=settings", Permissions.NursingManage),
            new("roster", "Staff on the roster", "The staffing screen compares what the lists need with the people rostered (Rostering module).",
                rostered > 0, $"{rostered} active staff.", false, "Open roster", "/roster", Permissions.RosterManage),
            new("records", "Required staff records", "Which records each role must hold (APC, BLS, competencies, annual review…) so BrightPAS can show what is due and warn about people rostered with something out of date.",
                types > 0, $"{types} required record type(s).", true, "Open staff records", "/nursing?tab=staff", Permissions.NursingStaff),
            new("pathways", "Nursing pathways (optional)", "Approved nursing pathways for your common procedures. A second person approves each one.",
                pathways > 0, $"{pathways} approved.", true, "Open pathways", "/nursing?tab=pathways", Permissions.NursingManage),
            new("staff", "Who uses it", "Nurses write handover, food orders and pathways; the roster manager keeps staff records and confidential staff health (adjust in roles).",
                nurses > 0 && keepers > 0, $"{nurses} can write ward records, {keepers} keep staff records.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> PrescribingChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Prescribing.BcmaService>().SettingsAsync(ct);
        var prescribers = (await Svc<BrightPAS.Modules.Prescribing.PrescriptionService>().PrescribersAsync(ct)).Count(p => p.IsActive);
        var gtins = await Svc<BrightPAS.Modules.Medicines.MedicinesDbContext>().Gtins.CountAsync(ct);
        var nzepsReady = s.Provider != BrightPAS.Modules.Prescribing.NzepsProvider.Nzeps || s.NzepsUrl is not null && s.NzepsKeyProtected is not null;
        return
        [
            new("prescribers", "Prescribers", "Add each doctor or nurse practitioner who writes prescriptions, with their HPI person number (CPN) and registration.",
                prescribers > 0, $"{prescribers} prescriber(s).", false, "Open prescribers", "/prescribing?tab=prescribers", Permissions.RxManage),
            new("barcodes", "Medicine pack barcodes", "The barcode check needs each medicine's pack barcode (GTIN) in the medicines list – from the NZULM file or scanned in.",
                gtins > 0, $"{gtins} barcode(s) in the medicines list.", false, "Open medicines", "/medicines", Permissions.MedicinesCatalogue),
            new("bcma", "Barcode check when giving medicines", "Off, Advise (shown, never blocks) or Enforce (a stop needs a reason). Start with Advise; print wristbands with barcodes first.",
                s.BcmaMode != BrightPAS.Modules.Prescribing.BcmaMode.Off, s.BcmaMode.ToString() + ".", true, "Open settings", "/prescribing?tab=settings", Permissions.RxManage),
            new("nzeps", "NZ electronic prescription service", "Print only, Simulator (training) or NZePS. Connecting needs Health NZ's agreement and keys; until then prescriptions are printed with the barcode.",
                s.Provider != BrightPAS.Modules.Prescribing.NzepsProvider.Off && nzepsReady, s.Provider switch { BrightPAS.Modules.Prescribing.NzepsProvider.Off => "Print only.", BrightPAS.Modules.Prescribing.NzepsProvider.Simulator => "Simulator (nothing is sent).", _ => nzepsReady ? "NZePS." : "NZePS – address or key missing." },
                true, "Open settings", "/prescribing?tab=settings", Permissions.RxManage),
            new("facility", "TDS's HPI facility id", "Printed and sent on every prescription.", s.FacilityHpi is not null, s.FacilityHpi ?? "Not set.", false, "Open settings", "/prescribing?tab=settings", Permissions.RxManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> PaymentsChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.Payments.PaymentLinkService>().SettingsAsync(ct);
        var reminders = await Svc<BrightPAS.Modules.Reminders.ReminderService>().SettingsAsync(ct);
        var finance = await UsersWithAsync(Permissions.OnlinePayManage, ct);
        var windcaveReady = s.Provider != BrightPAS.Modules.Payments.GatewayProvider.Windcave || s.WindcaveUser is not null && s.WindcaveKeyProtected is not null;
        return
        [
            new("provider", "Payment provider", "Choose how patients pay by card online. Windcave needs a merchant agreement and API key from Windcave; the Simulator is for training (no money moves).",
                s.Provider != BrightPAS.Modules.Payments.GatewayProvider.Off && windcaveReady, s.Provider switch { BrightPAS.Modules.Payments.GatewayProvider.Off => "Off.", BrightPAS.Modules.Payments.GatewayProvider.Simulator => "Simulator (training – no money moves).", _ => windcaveReady ? "Windcave." : "Windcave – API user or key missing." },
                false, "Open settings", "/payments?tab=settings", Permissions.OnlinePaySettings),
            new("url", "Public web address for payment links", "The address patients use from home to open their payment link (the same published address as the patient portal).",
                s.PublicUrl is not null, s.PublicUrl ?? "Not set.", false, "Open settings", "/payments?tab=settings", Permissions.OnlinePaySettings),
            new("staff", "Staff who send links and statements", "Finance and reception send payment links; Finance prepares statements (adjust in roles).",
                finance > 0, $"{finance} can send links and statements.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("sending", "Text and email sending", "Payment links and statements are sent by text and email through Reminders. Without it, staff copy the link and statements are posted.",
                reminders.SmsProvider is not (BrightPAS.Modules.Reminders.SmsProvider.TestOutbox or BrightPAS.Modules.Reminders.SmsProvider.Off) || reminders.EmailProvider is not (BrightPAS.Modules.Reminders.EmailProvider.TestOutbox or BrightPAS.Modules.Reminders.EmailProvider.Off), "Uses the Reminders settings.", true, "Open reminders", "/reminders", Permissions.RemindersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> EBookingsChecksAsync(CancellationToken ct)
    {
        var s = await Svc<BrightPAS.Modules.EBookings.EBookingService>().SettingsAsync(ct);
        var office = await UsersWithAsync(Permissions.EBookingsManage, ct);
        var rooms = await UsersWithAsync(Permissions.EBookingsSend, ct);
        var linked = await Svc<PasDbContext>().Clinicians.CountAsync(c => c.IsActive && c.UserName != null, ct)
                     + await Svc<BrightPAS.Modules.Portal.PortalDbContext>().Delegates.Select(d => d.ClinicianId).Distinct().CountAsync(ct);
        return
        [
            new("office", "Booking office", "Who reviews the requests (Reception / Booking by default – adjust in roles).", office > 0, $"{office} can review requests.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("rooms", "Specialists and practice assistants", "Give each specialist or PA a BrightPAS account with the Specialist (portal only), Surgeon or PA role, then link the specialist to their account on the clinician register, or the PA to their specialist in the portal (Portal › Delegates).",
                rooms > 0 && linked > 0, $"{rooms} accounts can send requests; {linked} specialist link(s).", false, "Open users", "/admin/users", Permissions.UsersManage),
            new("folder", "Folder for practice-system files", "Optional: practices whose own system can export a booking (BrightPAS JSON or HL7 REF^I12) save files into this shared folder; BrightPAS imports them every two minutes.",
                s.WatchFolder is not null, s.WatchFolder ?? "Not set.", true, "Open settings", "/rooms-bookings?tab=settings", Permissions.EBookingsManage),
            new("email", "Email the rooms", "Optional: email the rooms contact (no patient details) when the booking office asks a question, accepts or declines. Needs Reminders email set up.",
                s.EmailRooms, s.EmailRooms ? "On." : "Off.", true, "Open settings", "/rooms-bookings?tab=settings", Permissions.EBookingsManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> MedicinesChecksAsync(CancellationToken ct)
    {
        var db = Svc<BrightPAS.Modules.Medicines.MedicinesDbContext>();
        var formulary = await db.Medicines.CountAsync(m => m.IsActive && m.OnFormulary, ct);
        var all = await db.Medicines.CountAsync(m => m.IsActive, ct);
        var nzulm = await db.ImportRuns.Where(r => r.Source == "NZULM").OrderByDescending(r => r.ImportedAt).Select(r => (DateTimeOffset?)r.ImportedAt).FirstOrDefaultAsync(ct);
        var approved = await db.RuleSets.AsNoTracking().Where(r => r.Status == BrightPAS.Modules.Medicines.MedRuleSetStatus.Approved).Select(r => new { r.Version, r.ApprovedBy, r.ApprovedAt }).SingleOrDefaultAsync(ct);
        var anyRules = await db.RuleSets.AnyAsync(ct);
        var approvers = await UsersWithAsync(Permissions.MedicinesApprove, ct);
        var s = await Svc<BrightPAS.Modules.Medicines.MedicineSafetyService>().SettingsAsync(ct);
        static string D(DateTimeOffset at) => BrightPAS.Core.NzTime.ToNz(at).ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
        return
        [
            new("list", "TDS medicines list", "The medicines TDS gives, with strengths, so doses can be worked out. Load the starter list and edit it, or import TDS's own list (Medicines › Medicines list).",
                formulary > 0, $"{formulary} on the TDS list, {all} in total.", false, "Open medicines", "/medicines", Permissions.MedicinesCatalogue),
            new("nzulm", "NZULM monthly file", "Optional: the free NZ Universal List of Medicines (request the monthly files from NZULM), imported with a saved column layout. Gives every NZ medicine name and NZMT code.",
                nzulm is not null, nzulm is { } n ? $"Last imported {D(n)}." : "Not imported.", true, "Open import", "/medicines?tab=import", Permissions.MedicinesCatalogue),
            new("rules", "Medicine rules reviewed and approved", "Start from the example rules and check every dose limit, allergy group and interaction against the NZ Formulary and data sheets with the anaesthetists and pharmacist, then approve (Medicines › Rules). Until then only allergies to the same medicine are checked.",
                approved is not null, approved is null ? (anyRules ? "A draft exists – not yet approved." : "No rule set yet.") : $"Version {approved.Version} approved by {approved.ApprovedBy} {(approved.ApprovedAt is { } at ? D(at) : "")}.",
                false, "Open rules", "/medicines?tab=rules", Permissions.MedicinesRules),
            new("people", "Rule approvers", "Anaesthetists approve the medicine rules by default (adjust in roles).", approvers > 0, $"{approvers} can approve.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("reactions", "Reaction reports to Medsafe", "Staff report suspected reactions from the patient's record. BrightPAS emails them to the address in Reaction reports › Settings, through the mail server in Reminders › Settings; without one, use an Outlook draft or Medsafe's web form.",
                true, $"Reports go to {await Svc<BrightPAS.Modules.Medicines.ReactionService>().EmailAddressAsync(ct)}.", true, "Open reaction reports", "/reactions", Permissions.MedicinesReactions),
            new("mode", "How strict the checks are", "Advise shows what the checks find; Enforce also needs a reason before giving a medicine the checks stop. Start with Advise, then Enforce once the rules are approved.",
                s.Mode != BrightPAS.Modules.Medicines.CheckMode.Off, s.Mode.ToString() + ".", true, "Open settings", "/medicines?tab=settings", Permissions.MedicinesApprove),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> EstimatesChecksAsync(CancellationToken ct)
    {
        var db = Svc<BrightPAS.Modules.Estimates.EstDbContext>();
        var procs = await db.Procedures.CountAsync(p => p.IsActive, ct);
        var noFacility = await db.Procedures.CountAsync(p => p.IsActive && p.Facility == null, ct);
        var withFee = await db.SurgeonFees.Select(f => f.ProcedureId).Distinct().ToListAsync(ct);
        var missingFees = await db.Procedures.Where(p => p.IsActive && !withFee.Contains(p.Id)).OrderBy(p => p.Code).Select(p => p.Code).ToListAsync(ct);
        var surgeons = await db.Surgeons.CountAsync(x => x.IsActive, ct);
        var builders = await UsersWithAsync(Permissions.EstimatesBuild, ct);
        var admins = await UsersWithAsync(Permissions.EstimatesManage, ct);
        var s = await Svc<BrightPAS.Modules.Estimates.EstimateService>().SettingsAsync(ct);
        var mail = await Svc<BrightPAS.Modules.Estimates.IEstimateMailer>().ConfigurationProblemAsync(ct);
        return
        [
            new("pricing", "Price list imported", "Import the ‘Export’ tab of Estimates - Facility & Anaesthetist.xlsx (Estimates › Admin › Import pricing), or add procedures by hand.",
                procs > 0, $"{procs} active procedure(s); {noFacility} without a facility fee.", false, "Import pricing", "/estimates/admin?tab=import", Permissions.EstimatesManage),
            new("fees", "Surgeon fees", "Each procedure needs an ‘All surgeons’ fee (and any surgeon-specific fees) or the estimate shows ‘To be advised’ for the surgeon.",
                procs > 0 && missingFees.Count == 0, missingFees.Count == 0 ? "Every active procedure has a surgeon fee." : $"No surgeon fee yet: {string.Join(", ", missingFees.Take(12))}{(missingFees.Count > 12 ? $" and {missingFees.Count - 12} more" : "")}.",
                true, "Open procedures", "/estimates/admin?tab=procedures", Permissions.EstimatesManage),
            new("surgeons", "Surgeons", "The surgeons who appear on estimates, with their specialties.", surgeons > 0, $"{surgeons} surgeon(s).", false, "Open surgeons", "/estimates/admin?tab=surgeons", Permissions.EstimatesManage),
            new("staff", "Who builds and manages estimates", "Reception gets ‘Build estimates’ and Finance gets both by default – adjust in roles.",
                builders > 0 && admins > 0, $"{builders} can build, {admins} can manage.", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("wording", "Terms, wording and bank account", "Check the printed terms, payment wording, bank account and contact details.",
                s.BankAccount.Length > 0 && s.Terms.Length > 0, s.BankAccount, false, "Open settings", "/estimates/admin?tab=settings", Permissions.EstimatesManage),
            new("email", "Email", s.SendMode == BrightPAS.Modules.Estimates.SendMode.SendFromApp ? "Send from BrightPAS uses the Reminders mail server." : "Outlook drafts need no mail server; ‘Send from BrightPAS’ uses the Reminders mail server.",
                s.SendMode == BrightPAS.Modules.Estimates.SendMode.OutlookDraft || mail is null, mail ?? "Ready.", s.SendMode == BrightPAS.Modules.Estimates.SendMode.OutlookDraft, "Open reminders settings", "/reminders?tab=settings", Permissions.RemindersManage),
            new("incisive", "Incisive scans folder", "The share where ‘Save to Incisive’ puts the PDF (a \\\\server\\share path the website's account can write to).",
                !string.IsNullOrWhiteSpace(s.IncisiveFolder), s.IncisiveFolder ?? "Not set.", true, "Open settings", "/estimates/admin?tab=settings", Permissions.EstimatesManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> QualityChecksAsync(CancellationToken ct)
    {
        var q = Svc<BrightPAS.Modules.Quality.QualityDbContext>();
        var managers = await UsersWithAsync(Permissions.QualityManage, ct);
        var reporters = await UsersWithAsync(Permissions.QualityReport, ct);
        var indicators = await q.Indicators.CountAsync(i => i.IsActive && i.Target != null, ct);
        var risks = await q.Risks.CountAsync(r => !r.IsHazard, ct);
        var policies = await q.Policies.CountAsync(p => p.IsActive, ct);
        var s = await Svc<BrightPAS.Modules.Quality.QualityService>().SettingsAsync(ct);
        return
        [
            new("manager", "Quality manager", "At least one person with 'Triage and investigate incidents…' (the Quality Manager role) to triage incidents within a working day.",
                managers > 0, $"{managers} user(s).", false, "Open users", "/admin/users", Permissions.UsersManage),
            new("reporters", "Every staff member can report an incident", "Clinical, reception, CSSD, finance and other staff roles get 'Report incidents' by default.",
                reporters > 1, $"{reporters} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("escalation", "Who is alerted about serious events", "Names or roles alerted about SAC 1–2 and Always Report and Review events (shown on each such incident).",
                !string.IsNullOrWhiteSpace(s.EscalateTo) && s.UpdatedBy.Length > 0, s.UpdatedBy.Length > 0 ? s.EscalateTo : "Not confirmed.", false, "Open quality settings", "/quality?tab=settings", Permissions.QualityManage),
            new("indicators", "Indicator targets", "The starter indicators have suggested targets – Clinical Governance confirms or changes them.",
                indicators > 0, $"{indicators} indicator(s) with a target.", false, "Open indicators", "/quality?tab=indicators", Permissions.QualityManage),
            new("risks", "Risk register", "Enter TDS's current risks (or import them from the existing register).", risks > 0, $"{risks} risk(s).", true, "Open risks", "/quality?tab=risks", Permissions.QualityManage),
            new("policies", "Policies and procedures", "Upload your policies and procedures (many at once if you like) or link to where they are kept, and mark those staff must read and acknowledge.", policies > 0, $"{policies} document(s).", true, "Open policies", "/policies", Permissions.QualityManage),
            new("approvers", "Someone else approves policies", "A policy file is approved by a second person. At least two people need 'Approve policy files', because nobody can approve a file they uploaded.",
                await UsersWithAsync(Permissions.PolicyApprove, ct) > 1, $"{await UsersWithAsync(Permissions.PolicyApprove, ct)} user(s) can approve.", true, "Open users", "/admin/users", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> AccreditationChecksAsync(CancellationToken ct)
    {
        var list = await Svc<BrightPAS.Modules.Quality.AccreditationService>().ListAsync(ct);
        var active = list.Where(s => s.Standard.IsActive).ToList();
        return
        [
            new("standards", "Choose your standards", "Add the standards you are audited against. The clause lists give numbers and our own short descriptions only.", active.Count > 0, $"{active.Count} standard(s).", false, "Open accreditation", "/accreditation", Permissions.AccrManage),
            new("copies", "Keep your own copy of each standard", "Standards are copyright. Buy a copy, check the clause list against it, and record where it is kept.",
                active.Count > 0 && active.All(s => !string.IsNullOrWhiteSpace(s.Standard.OwnCopy)), $"{active.Count(s => !string.IsNullOrWhiteSpace(s.Standard.OwnCopy))} of {active.Count} recorded.", true, "Open accreditation", "/accreditation", Permissions.AccrManage),
            new("evidence", "Link your evidence", "Link policies, certificates and records to the clauses they prove. The gap list shows what is left.", active.Any(s => s.Ready > 0), $"{active.Sum(s => s.Ready)} clause(s) ready, {active.Sum(s => s.Gaps)} gap(s).", true, "Open accreditation", "/accreditation", Permissions.AccrManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> CodingChecksAsync(CancellationToken ct)
    {
        var coding = Svc<BrightPAS.Modules.Coding.CodingService>();
        var s = await coding.SettingsAsync(ct);
        var codes = await coding.CodeCountAsync(ct);
        var coders = await UsersWithAsync(Permissions.CodingCode, ct);
        var submitters = await UsersWithAsync(Permissions.CodingSubmit, ct);
        var db = Svc<BrightPAS.Modules.Coding.CodingDbContext>();
        var picklist = await db.ProcedureMaps.CountAsync(ct);
        var advice = await db.Advice.CountAsync(ct);
        var regs = await db.Registrations.CountAsync(ct);
        return
        [
            new("codes", "Clinical code table", $"Import the {s.EditionName} code table Health NZ supplies (the classification is licensed – BrightPAS does not include it).",
                codes > 0, $"{codes} active code(s) for system {s.CodingSystem}.", false, "Open code tables", "/coding?tab=tables", Permissions.CodingManage),
            new("identifiers", "Health NZ identifiers", "Health agency, health agency facility (HAF) code and the three-letter file acronym, allocated by Health NZ.",
                s.HealthAgencyCode is not null && s.FacilityCode is not null && s.FileAcronym is not null, s.HealthAgencyCode is null ? "Not set." : $"{s.HealthAgencyCode} / {s.FacilityCode} / {s.FileAcronym}",
                false, "Open coding settings", "/coding?tab=settings", Permissions.CodingManage),
            new("purchasers", "Purchaser codes and contracted events", "Confirm the purchaser code for each payment type and whether TDS or the District reports Health NZ contracted events (the contract says).",
                s.UpdatedBy.Length > 0, s.UpdatedBy.Length > 0 ? $"Confirmed by {s.UpdatedBy}." : "Not confirmed.", false, "Open coding settings", "/coding?tab=settings", Permissions.CodingManage),
            new("coders", "Coder and submitter", "At least one person who codes (Clinical Coder role) and one who can send files to Health NZ.",
                coders > 0 && submitters > 0, $"{coders} coder(s), {submitters} submitter(s).", false, "Open users", "/admin/users", Permissions.UsersManage),
            new("picklist", "Procedure picklist", "Map TDS's common procedures to ACHI codes so the workbench offers them.", picklist > 0, $"{picklist} entr(ies).", true, "Open picklist", "/coding?tab=tables", Permissions.CodingManage),
            new("advice", "Coding advice library", "NZ conventions and reviewed IHACPA rules relevant to TDS – shown to the coder when a linked code is used.", advice > 0, $"{advice} item(s).", true, "Open advice", "/coding?tab=advice", Permissions.CodingManage),
            new("registrations", "Clinician registrations (NBRS)", "Medical Council numbers for surgeons, needed for NBRS clinical responsibility codes (only if TDS reports to NBRS).",
                regs > 0, $"{regs} clinician(s).", true, "Open clinicians", "/coding?tab=nbrs", Permissions.CodingManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> EndoChecksAsync(CancellationToken ct)
    {
        var signers = await UsersWithAsync(Permissions.EndoSign, ct);
        var writers = await UsersWithAsync(Permissions.EndoWrite, ct);
        var (mediaOk, mediaDetail) = await Svc<BrightPAS.Modules.Endoscopy.MediaStore>().CheckAsync(ct);
        var s = await BrightPAS.Web.Api.EndoscopyEndpoints.SettingsAsync(Svc<BrightPAS.Core.Setup.SettingsService>(), Svc<BrightPAS.Modules.Endoscopy.MediaStore>());
        var dicom = Svc<BrightPAS.Web.Integration.EndoscopyDicomHost>().Status;
        var advice = (await Svc<BrightPAS.Modules.Endoscopy.EndoService>().AdviceAsync(ct)).Count;
        var scopes = licence.Status.AccessTo("assets") != ModuleAccess.None
            ? await Svc<BrightPAS.Modules.Assets.AssetsDbContext>().Equipment.CountAsync(e => e.Category == BrightPAS.Modules.Assets.EquipmentCategory.Endoscope && e.Status == BrightPAS.Modules.Assets.EquipmentStatus.InService, ct) : 0;
        return
        [
            new("media", "Picture and video folder", "Pictures and videos are kept as files on the server (allow plenty of space – a 10-minute HD video is about 500 MB). The website's app pool must be able to write to it.",
                mediaOk, mediaDetail, false, "Open endoscopy settings", "/endoscopy?tab=settings", Permissions.EndoManage),
            new("signers", "Endoscopists can sign reports", "Endoscopists need 'Sign and amend endoscopy reports' (given to the Surgeon / Endoscopist role by default).",
                signers > 0, $"{signers} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("writers", "Endoscopy nurses can document", "Nurses need 'Document procedures, capture pictures…' (given to the Nurse role by default).",
                writers > 0, $"{writers} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("tower", "Olympus tower connection (DICOM)", "Optional: turn on the DICOM node so the tower shows today's worklist and sends pictures/videos. Without it, use a capture card and the capture screen.",
                s.DicomEnabled && dicom.Listening, s.DicomEnabled ? (dicom.Listening ? $"Listening on port {dicom.Port} as {dicom.AeTitle}." : dicom.Error ?? "Starting…") : "Off – capture screen only.", true, "Open endoscopy settings", "/endoscopy?tab=settings", Permissions.EndoManage),
            new("scopes", "Endoscopes in the asset register", "Optional (needs Assets & CSSD): add each gastroscope and colonoscope so scope use is traced to the patient and a scope that is not ready is flagged.",
                scopes > 0, $"{scopes} scope(s).", true, "Open assets", "/assets", Permissions.AssetsManage),
            new("advice", "Patient report wording", "Plain-language text for patient reports (defaults supplied – change them to TDS's wording and phone numbers).",
                advice > 0, $"{advice} text(s).", true, "Open endoscopy settings", "/endoscopy?tab=settings", Permissions.EndoManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> AssetsChecksAsync(CancellationToken ct)
    {
        var db = Svc<BrightPAS.Modules.Assets.AssetsDbContext>();
        var equipment = await db.Equipment.CountAsync(e => e.Status != BrightPAS.Modules.Assets.EquipmentStatus.Retired, ct);
        var machines = await db.Equipment.CountAsync(e => e.Category == BrightPAS.Modules.Assets.EquipmentCategory.Washer || e.Category == BrightPAS.Modules.Assets.EquipmentCategory.Steriliser, ct);
        var plans = await db.Plans.CountAsync(ct);
        var sets = await db.TraySets.CountAsync(t => t.IsActive && t.Items.Count > 0, ct);
        var trays = await db.Trays.CountAsync(ct);
        var releasers = await UsersWithAsync(Permissions.CssdRelease, ct);
        var stock = await db.StockItems.CountAsync(i => i.IsActive, ct);
        return
        [
            new("equipment", "Equipment register", "Add the equipment TDS looks after, with its asset number, serial number, room and risk class.",
                equipment > 0, $"{equipment} item(s).", false, "Open assets", "/assets", Permissions.AssetsManage),
            new("machines", "Washer and steriliser", "Add the washer-disinfector and steriliser(s) as equipment so their loads can be recorded and traced.",
                machines > 0, $"{machines} machine(s).", false, "Open assets", "/assets", Permissions.AssetsManage),
            new("plans", "Planned maintenance", "Set the PPM, calibration and test-and-tag schedule so BrightPAS warns before checks are due.",
                plans > 0, $"{plans} schedule(s).", true, "Open assets", "/assets", Permissions.AssetsManage),
            new("trays", "Tray catalogue and barcodes", "Enter each tray with its contents list (count sheet) and add the physical trays to get their barcodes.",
                sets > 0 && trays > 0, $"{sets} tray type(s) with contents, {trays} barcoded tray(s).", false, "Open CSSD", "/cssd?tab=trays", Permissions.AssetsManage),
            new("release", "Who releases loads", "At least one person needs 'Release or fail steriliser loads' (CSSD Technician has it).",
                releasers > 0, $"{releasers} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("stock", "Stock and implants", "Add consumables and implants with reorder levels if TDS will use stock and purchasing.",
                stock > 0, $"{stock} stock item(s).", true, "Open stock", "/stock", Permissions.AssetsManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> PortalChecksAsync(CancellationToken ct)
    {
        var linked = await core.Clinicians.CountAsync(c => c.IsActive && c.UserName != null, ct);
        var delegates = await Svc<BrightPAS.Modules.Portal.PortalDbContext>().Delegates.CountAsync(ct);
        var staff = await UsersWithAsync(Permissions.PortalManage, ct);
        return
        [
            new("staff", "Who sends patient links and answers requests", "Reception has 'Send patient portal links' by default.",
                staff > 0, $"{staff} user(s).", false, "Open roles", "/admin/roles", Permissions.UsersManage),
            new("specialists", "Specialists linked to their accounts", "In Organisation set-up › Clinicians, enter each specialist's BrightPAS user name. Give visiting specialists the 'Specialist (portal only)' role.",
                linked > 0, $"{linked} clinician(s) linked to a user account.", true, "Open organisation set-up", "/admin/organisation", Permissions.OrganisationManage),
            new("pas", "Practice assistants", "Link each PA to the specialist(s) they work for (User accounts › PA links).",
                delegates > 0, $"{delegates} PA link(s).", true, "Open user accounts", "/admin/users", Permissions.UsersManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> MessagingChecksAsync(CancellationToken ct)
    {
        var db = Svc<BrightPAS.Modules.Messaging.MsgDbContext>();
        var admins = await UsersWithAsync(Permissions.IntegrationManage, ct);
        var viewers = await UsersWithAsync(Permissions.MessagingView, ct);
        var ifaces = await db.Interfaces.AsNoTracking().CountAsync(i => i.IsActive && i.Transport != BrightPAS.Modules.Messaging.Transport.Monitored, ct);
        var flows = await db.Flows.AsNoTracking().CountAsync(f => f.IsActive, ct);
        var settings = await db.Settings.AsNoTracking().SingleOrDefaultAsync(ct);
        var listeners = await db.Interfaces.AsNoTracking().Where(i => i.IsActive && (i.Transport == BrightPAS.Modules.Messaging.Transport.MllpListen)).Select(i => i.Id).ToListAsync(ct);
        var open = listeners.Count == 0 ? 0 : await db.Interfaces.AsNoTracking().CountAsync(i => listeners.Contains(i.Id) && !db.AllowedClients.Any(c => c.InterfaceId == i.Id), ct);
        return
        [
            new("admins", "Integration administrators", "Give the people who set up interfaces the 'Integration Administrator' role. A second person approves mapping changes before they go live.",
                admins >= 2, $"{admins} user(s) can change interfaces{(admins == 1 ? " – add a second so changes can be approved" : "")}.", false, "Open user accounts", "/admin/users", Permissions.UsersManage),
            new("viewers", "Who watches the dashboard", "Interface problems show on the messaging dashboard. Viewing a message's content is audited.",
                viewers > 0, $"{viewers} user(s) can see the dashboard.", true, "Open user accounts", "/admin/users", Permissions.UsersManage),
            new("interfaces", "Connections", "Add each connection: lab results (MLLP), devices (DICOM), partner APIs (REST), folders, or outbound systems.",
                ifaces > 0, $"{ifaces} active interface(s).", true, "Open interfaces", "/messaging/interfaces", Permissions.IntegrationManage),
            new("allowed", "Only known systems can connect", "Every MLLP listener should list the IP addresses allowed to connect; DICOM devices must be registered by IP and AE title.",
                open == 0, open == 0 ? "All listeners are restricted." : $"{open} MLLP listener(s) accept any computer.", true, "Open interfaces", "/messaging/interfaces", Permissions.IntegrationManage),
            new("flows", "Message flows", "Draw a flow for each message path (input → filters → mapper → outputs) and test it with a sample message before switching it on.",
                flows > 0, $"{flows} active flow(s).", true, "Open flows", "/messaging/flows", Permissions.IntegrationManage),
            new("alerts", "Alert email", "Who is emailed when an interface stops or messages fail (needs the reminders email sender).",
                !string.IsNullOrWhiteSpace(settings?.AlertEmail), settings?.AlertEmail is { } a ? $"Alerts go to {a}." : "No alert email set.", true, "Open messaging settings", "/messaging/settings", Permissions.IntegrationManage),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> LabsChecksAsync(CancellationToken ct)
    {
        var port = config.GetValue("Labs:Mllp:Port", 0);
        var allowed = config["Labs:Mllp:AllowedClients"];
        var received = await Svc<BrightPAS.Modules.Labs.LabsDbContext>().Messages.AsNoTracking().CountAsync(ct);
        var viewers = await UsersWithAsync(Permissions.LabsView, ct);
        return
        [
            new("mllp", "Laboratory connection (HL7 over MLLP)", "Results arrive automatically when the lab's interface engine sends to this server. The port is set by Setup (--mllp-port). Optional: results can also be imported by hand.",
                port > 0, port > 0 ? $"Listening on port {port}{(string.IsNullOrWhiteSpace(allowed) ? " – WARNING: no allowed laboratory address, so every connection is refused; set it with --mllp-allowed" : $" (allowed: {allowed})")}." : "Not switched on.", true, null, null, null, "IT – re-run Setup with --mllp-port"),
            new("test", "Import a test result", "Import a synthetic test message to check results file to the right patient.",
                received > 0, received > 0 ? $"{received} message(s) received." : "No messages yet.", true, "Open Interfaces", "/admin/interfaces", Permissions.IntegrationManage, "Integration Administrator"),
            new("viewers", "Clinicians who see results", "Nurses, anaesthetists and surgeons see the results inbox.",
                viewers > 0, viewers > 0 ? $"{viewers} user(s) can view results." : "No user can view results yet.", false, "Add user accounts", "/admin/users", Permissions.UsersManage),
        ];
    }

    private static IReadOnlyList<SetupCheck> FormsChecks() =>
    [
        new("questionnaire", "Health questionnaire", $"The standard pre-admission questionnaire (version {BrightPAS.Modules.Forms.Questionnaire.Version}) is built in.", true, "Ready.", false),
        new("links", "Sending links by SMS or email", "Questionnaire links can be sent automatically when the SMS & email reminders module is licensed and set up; otherwise staff copy the link.",
            true, "Links can always be copied; sending uses the reminders module.", true),
    ];

    private async Task<IReadOnlyList<SetupCheck>> BillingChecksAsync(CancellationToken ct)
    {
        var db = Svc<BrightPAS.Modules.Billing.BillingDbContext>();
        var s = await db.Settings.AsNoTracking().SingleOrDefaultAsync(ct);
        var fees = await db.Fees.AsNoTracking().CountAsync(f => f.IsActive, ct);
        const string finance = "Finance";
        return
        [
            new("gst", "GST number", "Printed on estimates and invoices (tax invoices need it).", !string.IsNullOrWhiteSpace(s?.GstNumber),
                string.IsNullOrWhiteSpace(s?.GstNumber) ? "Not entered." : $"GST number {s!.GstNumber}.", false, "Open billing settings", "/billing?tab=settings", Permissions.BillingFees, finance),
            new("bank", "Bank account for payments", "Printed on invoices so patients can pay by bank transfer.", !string.IsNullOrWhiteSpace(s?.BankAccount),
                string.IsNullOrWhiteSpace(s?.BankAccount) ? "Not entered." : "Entered.", false, "Open billing settings", "/billing?tab=settings", Permissions.BillingFees, finance),
            new("split", "Clinician fee split", $"Default split of procedure fees: surgeon {s?.SurgeonPercent ?? 40}%, anaesthetist {s?.AnaesthetistPercent ?? 20}%, remainder to TDS. Change it in billing settings if needed.",
                true, "Using the shown percentages.", true, "Open billing settings", "/billing?tab=settings", Permissions.BillingFees, finance),
            new("fees", "Fee schedule", "Add TDS's fees (procedure, facility, consumables), or load the example schedule and edit it.", fees > 0,
                fees > 0 ? $"{fees} active fee(s)." : "No fees yet.", false, "Open fee schedule", "/billing?tab=fees", Permissions.BillingFees, finance),
        ];
    }

    private async Task<IReadOnlyList<SetupCheck>> RemindersChecksAsync(CancellationToken ct)
    {
        var svc = Svc<BrightPAS.Modules.Reminders.ReminderService>();
        var db = Svc<BrightPAS.Modules.Reminders.RemindersDbContext>();
        var s = await svc.SettingsAsync(ct);
        var problems = await svc.ProblemsAsync(ct);
        var smsProblem = problems.FirstOrDefault(p => p.Contains("SMS", StringComparison.OrdinalIgnoreCase) || p.Contains("Modica", StringComparison.OrdinalIgnoreCase));
        var emailProblem = problems.FirstOrDefault(p => (p.Contains("mail", StringComparison.OrdinalIgnoreCase) || p.Contains("SMTP", StringComparison.OrdinalIgnoreCase)) && !p.StartsWith("TEST MODE", StringComparison.Ordinal));
        var smsOk = s.SmsProvider != BrightPAS.Modules.Reminders.SmsProvider.Off && (smsProblem is null || smsProblem.StartsWith("TEST MODE", StringComparison.Ordinal));
        var emailOk = s.EmailProvider != BrightPAS.Modules.Reminders.EmailProvider.Off && emailProblem is null;
        var testMode = s.SmsProvider == BrightPAS.Modules.Reminders.SmsProvider.TestOutbox || s.EmailProvider == BrightPAS.Modules.Reminders.EmailProvider.TestOutbox;
        var tested = await db.Messages.AsNoTracking().AnyAsync(m => m.Kind == BrightPAS.Modules.Reminders.MessageKind.Test
            && (m.Status == BrightPAS.Modules.Reminders.MessageStatus.Sent || m.Status == BrightPAS.Modules.Reminders.MessageStatus.Delivered), ct);
        const string link = "/reminders?tab=settings";
        return
        [
            new("clinic", "Clinic name and phone", "Shown in every message so patients know who it is from and who to call.",
                !string.IsNullOrWhiteSpace(s.ClinicName) && !string.IsNullOrWhiteSpace(s.ClinicPhone),
                string.IsNullOrWhiteSpace(s.ClinicPhone) ? "Clinic phone number not entered." : $"{s.ClinicName}, {s.ClinicPhone}.", false, "Open settings", link, Permissions.RemindersManage),
            new("sms", "SMS vendor", "Choose the SMS vendor (Modica by default) and enter the account details from the vendor. 'Test outbox' records messages without sending them.",
                smsOk, s.SmsProvider == BrightPAS.Modules.Reminders.SmsProvider.Off ? "SMS is switched off." : smsProblem is { } sp2 && !sp2.StartsWith("TEST MODE", StringComparison.Ordinal) ? sp2 : $"{s.SmsProvider} configured.",
                s.SmsProvider == BrightPAS.Modules.Reminders.SmsProvider.Off, "Open settings", link, Permissions.RemindersManage),
            new("email", "Email (SMTP)", "Email copies of reminders and questionnaire links go through TDS's mail server (Microsoft 365 / Exchange). Optional if TDS only uses SMS.",
                emailOk, s.EmailProvider == BrightPAS.Modules.Reminders.EmailProvider.Off ? "Email is switched off." : emailProblem ?? $"{s.EmailProvider} configured.", true, "Open settings", link, Permissions.RemindersManage),
            new("test", "Send a test message", "Send a test SMS or email to your own phone or mailbox from the settings page, and check it arrives.",
                tested, tested ? "A test message was sent successfully." : "No successful test message yet.", false, "Open settings", link, Permissions.RemindersManage),
            new("mode", "Live sending", "While in test mode, messages are recorded in the outbox but not sent to patients. Switch to the real vendor before go-live.",
                !testMode && smsOk, testMode ? "TEST MODE – nothing is sent to patients." : !smsOk ? "Nothing is sent until the SMS vendor is set up." : "Live: messages are sent to patients.", true, "Open settings", link, Permissions.RemindersManage),
        ];
    }

    private async Task<int> UsersWithAsync(string permission, CancellationToken ct)
    {
        var id = Svc<PasIdentityDbContext>();
        var roleIds = await id.RoleClaims.AsNoTracking().Where(c => c.ClaimType == Permissions.ClaimType && c.ClaimValue == permission).Select(c => c.RoleId).ToListAsync(ct);
        return await id.UserRoles.AsNoTracking().Where(ur => roleIds.Contains(ur.RoleId))
            .Join(id.Users.AsNoTracking().Where(u => u.IsActive), ur => ur.UserId, u => u.Id, (ur, u) => u.Id).Distinct().CountAsync(ct);
    }
}
