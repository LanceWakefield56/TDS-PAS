namespace BrightPAS.Setup.Security;

/// <summary>
/// Maps every self-test finding to the module it protects and to the standards it gives evidence for, so the report can be
/// filed as audit evidence (DAA certification, HISF self-assessment, privacy impact assessment).
/// References are to chapters/domains, not to individual requirement numbers: the self-test is evidence towards a control,
/// not proof of full compliance (the independent penetration test is still required – spec 11.1).
/// </summary>
public static class Standards
{
    public const string AsvsAuth = "OWASP ASVS 4.0 V2 Authentication";
    public const string AsvsSession = "OWASP ASVS 4.0 V3 Session management";
    public const string AsvsAccess = "OWASP ASVS 4.0 V4 Access control";
    public const string AsvsInput = "OWASP ASVS 4.0 V5 Validation, sanitisation and encoding";
    public const string AsvsCrypto = "OWASP ASVS 4.0 V6 Stored cryptography";
    public const string AsvsErrors = "OWASP ASVS 4.0 V7 Error handling and logging";
    public const string AsvsData = "OWASP ASVS 4.0 V8 Data protection";
    public const string AsvsComms = "OWASP ASVS 4.0 V9 Communication";
    public const string AsvsLogic = "OWASP ASVS 4.0 V11 Business logic (anti-automation)";
    public const string AsvsFiles = "OWASP ASVS 4.0 V12 Files and resources";
    public const string AsvsApi = "OWASP ASVS 4.0 V13 API and web service";
    public const string AsvsConfig = "OWASP ASVS 4.0 V14 Configuration";
    public const string HisfAccess = "HISO 10029:2022 HISF – access control";
    public const string HisfIdentity = "HISO 10029:2022 HISF – identity and authentication";
    public const string HisfCrypto = "HISO 10029:2022 HISF – cryptography and secure communications";
    public const string HisfLogging = "HISO 10029:2022 HISF – logging and monitoring";
    public const string HisfHardening = "HISO 10029:2022 HISF – system hardening and vulnerability management";
    public const string HisfMalware = "HISO 10029:2022 HISF – malware protection";
    public const string HisfBackup = "HISO 10029:2022 HISF – backup and recovery";
    public const string HisfNetwork = "HISO 10029:2022 HISF – network security";
    public const string Ipp5 = "Privacy Act 2020 IPP 5 / HIPC 2020 Rule 5 – storage and security safeguards";

    public static readonly string[] All =
        [AsvsAuth, AsvsSession, AsvsAccess, AsvsInput, AsvsCrypto, AsvsErrors, AsvsData, AsvsComms, AsvsLogic, AsvsFiles, AsvsApi, AsvsConfig,
         HisfAccess, HisfIdentity, HisfCrypto, HisfLogging, HisfHardening, HisfMalware, HisfBackup, HisfNetwork, Ipp5];

    private static readonly (string[] Keys, string[] Controls)[] Rules =
    [
        (["login required", "requires sign-in", "anonymous", "permission", "low-privilege"], [AsvsAccess, AsvsApi, HisfAccess, Ipp5]),
        (["csrf", "forgery"], [AsvsAccess, AsvsSession]),
        (["injection", "xss", "script"], [AsvsInput, Ipp5]),
        (["callback key", "link guessing", "code guessing", "oversized", "malformed"], [AsvsAccess, AsvsLogic, AsvsApi]),
        (["password-guessing", "mfa", "multi-factor", "administrator", "sign-in", "password"], [AsvsAuth, HisfIdentity]),
        (["session", "cookie"], [AsvsSession]),
        (["certificate", "tls", "ssl", "https", "http disabled", "encryption in transit", "force encryption"], [AsvsComms, HisfCrypto]),
        (["header", "server details", "trace", "debug", "production mode"], [AsvsConfig, HisfHardening]),
        (["sensitive files", "path traversal", "directory"], [AsvsFiles, AsvsConfig]),
        (["error"], [AsvsErrors]),
        (["audit", "ledger", "integrity", "tamper"], [AsvsErrors, HisfLogging, Ipp5]),
        (["tde", "encrypted", "encryption at rest", "secret", "vendor password"], [AsvsCrypto, AsvsData, HisfCrypto, Ipp5]),
        (["backup", "recovery model"], [HisfBackup, Ipp5]),
        (["firewall", "rdp", "smb", "port"], [HisfNetwork, HisfHardening]),
        (["antivirus", "defender", "malware"], [HisfMalware]),
        (["patch", "update", "version"], [HisfHardening]),
        (["sa login", "xp_cmdshell", "database login", "least privilege", "db_owner", "sysadmin", "guest"], [AsvsConfig, HisfAccess, HisfHardening]),
        (["test patient", "licence", "sandbox"], [AsvsConfig]),
    ];

    public static IReadOnlyList<string> ControlsFor(string area, string test)
    {
        var text = (area + " " + test).ToLowerInvariant();
        var list = Rules.Where(r => r.Keys.Any(text.Contains)).SelectMany(r => r.Controls).Distinct().ToList();
        if (area.StartsWith("Server", StringComparison.OrdinalIgnoreCase) && list.Count == 0) list.Add(HisfHardening);
        if (area.StartsWith("Database", StringComparison.OrdinalIgnoreCase) && !list.Contains(Ipp5)) list.Add(Ipp5);
        return list;
    }

    private static readonly (string[] Keys, string Module)[] ModuleRules =
    [
        (["reminders", "sms", "callback"], "SMS & email reminders"),
        (["lab", "hl7"], "Lab results"),
        (["forms", "questionnaire", "patient link"], "Pre-admission forms"),
        (["referral", "waitlist"], "Referrals & waitlist"),
        (["letter", "healthlink"], "Letters & documents"),
        (["roster", "shift", "leave", "payroll", "swap"], "Rostering"),
        (["credential"], "Credentialing"),
        (["devices", "monitor", "safersleep", "anaesthetic record", "capture"], "Devices & SaferSleep"),
        (["quality", "incident", "complaint", "risk register", "corrective action", "policy", "accreditation"], "Quality management"),
        (["coding", "nmds", "nbrs", "clinical code", "statutory"], "Coding & statutory reporting"),
        (["procedure estimate", "price list", "surgeon fee", "incisive"], "Procedure estimates"),
        (["triage", "suitability", "risk profile"], "Patient triage and suitability"),
        (["medicine check", "dose limit", "nzulm", "allergy link", "api/medicines"], "Medicines and medicine safety"),
        (["booking request", "rooms booking", "ref^i12", "api/ebookings"], "Bookings from specialists' rooms"),
        (["consent", "information sheet", "api/consent", "api/e/"], "E-consent and patient education"),
        (["prescri", "bcma", "barcode check", "nzeps", "medicine order", "api/prescribing"], "Prescribing and barcode medicine checks"),
        (["online payment", "payment link", "statement", "windcave", "api/payments", "api/pay/"], "Online payments and statements"),
        (["pacs", "x-ray", "dicom", "imaging", "api/imaging"], "Imaging (PACS)"),
        (["nursing", "ward care", "kitchen sheet", "allied health", "specialist nurse", "api/nursing"], "Nursing workforce and ward care"),
        (["emergency department", "ed board", "triage category", "api/ed"], "Emergency department"),
        (["bed management", "bed board", "admission", "api/beds"], "Bed management and admissions"),
        (["outpatient", "clinic session", "telehealth", "api/outpatients"], "Outpatients and telehealth"),
        (["pharmacy", "dispens", "controlled drug register", "api/pharmacy"], "Pharmacy"),
        (["radiology", "ris", "vetting", "api/radiology"], "Radiology (RIS)"),
        (["laboratory", "lis", "specimen", "quality control", "api/lis"], "Laboratory (LIS)"),
        (["revenue cycle", "837", "835", "remittance", "denial", "api/revenue"], "Revenue cycle"),
        (["drg", "casemix", "cost weight", "grouper", "api/drg"], "DRG groupers and casemix"),
        (["empi", "master patient index", "cross-reference", "api/empi"], "Master patient index (EMPI)"),
        (["analytics", "dashboard", "target", "api/analytics"], "Analytics and dashboards"),
        (["scanning", "cover sheet", "downtime", "read-only", "retention", "destruction register", "api/records"], "Records and continuity"),
        (["dicom", "c-store", "c-find", "c-move", "c-get", "worklist", "mpps", "dicomweb", "structured report", "de-identif", "api/dicom"], "DICOM services"),
        (["order set", "order entry", "care pathway", "vte", "falls risk", "sepsis", "readmission", "api/orders"], "Orders and decision support"),
        (["maternity", "antenatal", "pregnan", "api/maternity"], "Maternity"),
        (["intensive care", "sofa", "fluid balance", "api/icu"], "Intensive care"),
        (["oncology", "chemotherapy", "regimen", "mdt", "api/oncology"], "Oncology"),
        (["mental health", "honos", "legal status", "api/mentalhealth"], "Mental health"),
        (["dialysis", "kt/v", "urr", "dry weight", "api/renal"], "Renal dialysis"),
        (["blood bank", "transfusion", "group and screen", "crossmatch", "api/bloodbank"], "Blood bank and transfusion"),
        (["cardiology", "ecg", "echo", "pacemaker", "cha2ds2", "api/cardiology"], "Cardiology"),
        (["curb-65", "abcd2", "child-pugh", "egfr", "wells", "api/medscores"], "General medicine and smaller specialties"),
        (["clavien", "bowel prep", "ipss", "oxford knee", "snot-22", "abpi", "dmft", "api/packs"], "Surgical and clinic packs"),
        (["staff app", "on call", "paging", "api/staffapp"], "Staff app"),
        (["kiosk", "check-in", "wayfinding", "interpreter", "api/kiosk"], "Patient kiosk"),
        (["data quality", "completeness", "api/dataquality"], "Data quality"),
        (["benchmark", "peer group", "api/benchmarking"], "Benchmarking"),
        (["patient-level costing", "cost rate", "api/costing"], "Patient-level costing"),
        (["registry", "joint replacement", "api/registries"], "Registry submissions"),
        (["population health", "screening programme", "outreach", "api/pophealth"], "Population health"),
        (["security awareness", "phishing", "report something suspicious", "api/awareness"], "Security awareness"),
        (["staff training", "course", "api/training"], "Staff training"),
        (["helpdesk", "ticket", "api/helpdesk"], "Helpdesk"),
        (["data migration", "import batch", "api/migration"], "Data migration"),
        (["oracle", "sap", "workday", "api/erp"], "Finance, HR and payroll links"),
        (["report builder", "saved report", "api/reports"], "Report builder"),
        (["data warehouse", "power bi", "tableau", "api/warehouse"], "Data warehouse and BI"),
        (["data governance", "data catalogue", "classification", "api/governance"], "Data governance"),
        (["government return", "admitted patient care", "api/returns"], "Government returns (other countries)"),
        (["record exchange", "patient summary", "api/exchange"], "National record exchange"),
        (["terminology", "value set", "snomed", "api/terminology"], "Terminology service"),
        (["openehr", "composition", "api/openehr"], "openEHR"),
        (["command centre", "escalation level", "api/flow"], "Patient flow command centre"),
        (["virtual ward", "home care", "api/community"], "Home care and virtual wards"),
        (["end of life", "resuscitation", "mortuary", "donation", "api/endoflife"], "End of life, deaths and donation"),
        (["chaplain", "volunteer", "feedback", "api/pastoral"], "Chaplaincy, volunteers and feedback"),
        (["nurse call", "rtls", "wearable", "api/nursecall"], "Nurse call, locations and wearables"),
        (["porter", "cleaning job", "requisition", "par level", "diet order", "patient transport", "ambulance handover", "api/services"], "Supply and support services"),
        (["notifiable", "infection control", "isolation", "outbreak", "immunisation", "api/publichealth"], "Public health, infection control and immunisation"),
        (["follow-up", "surgical site infection", "ssi"], "Post-op follow-up and SSI surveillance"),
        (["scribe", "dictation", "transcri", "ai-assisted", "consent to ai"], "BrightPAS Scribe"),
        (["endoscopy", "polyp", "colonoscopy", "gastroscopy", "worklist"], "Endoscopy"),
        (["emr", "episode", "checklist", "controlled drug", "observation"], "Clinical record (eMR)"),
        (["assets", "cssd", "steriliser", "tray", "scope", "implant", "stock", "purchase"], "Assets & CSSD"),
        (["messaging", "interface", "dicom", "mapping", "flow"], "Messaging & integration engine"),
        (["portal"], "Portals"),
        (["theatre"], "Theatre bookings"),
        (["billing", "invoice", "estimate"], "Estimates & invoices"),
        (["patients", "patient register"], "Patients"),
        (["audit"], "Audit (platform)"),
        (["licence"], "Licensing (platform)"),
    ];

    public static string ModuleFor(string area, string test)
    {
        var text = (area + " " + test).ToLowerInvariant();
        foreach (var (keys, module) in ModuleRules) if (keys.Any(text.Contains)) return module;
        return area.StartsWith("Server", StringComparison.OrdinalIgnoreCase) ? "Server" : area.StartsWith("Database", StringComparison.OrdinalIgnoreCase) ? "Database" : "Platform";
    }
}

/// <summary>
/// Black-box security checks for one licensed module. EVERY available module must have an entry (enforced by a build test),
/// so adding a module without security tests fails the build.
/// </summary>
public sealed record ModuleSuite(string ModuleId, string Name, string[] AnonymousReads, (string Method, string Path, string Body)[] AnonymousWrites);

/// <summary>The self-tests of each module, run from System health and after an installation.</summary>
public static class ModuleSuites
{
    public static readonly IReadOnlyList<ModuleSuite> All =
    [
        new("patients", "Patients", ["api/patients?q=a", "api/patients/" + Guid.Empty, $"api/patients/{Guid.Empty}/documents", $"api/patients/documents/{Guid.Empty}",
                "api/patients/identity-corrections", "api/patients/merges", $"api/patients/{Guid.Empty}/transfer-pack", "api/admin/security-settings"],
            [("POST", "api/patients", """{"familyName":"X","givenNames":"Y","dateOfBirth":"2000-01-01","sex":"Female"}"""), ("POST", $"api/patients/{Guid.Empty}/alerts", "{}"),
             ("POST", $"api/patients/{Guid.Empty}/documents", "{}"), ("POST", "api/patients/merges", "{}"), ("POST", $"api/patients/merges/{Guid.Empty}/decide", """{"approve":true}"""),
             ("POST", $"api/patients/{Guid.Empty}/print", "{}"), ("POST", "api/waitlist/export", "{}")]),
        new("labs", "Lab results", ["api/labs", "api/labs/unmatched", "api/labs/count"],
            [("POST", "api/labs/import", """{"message":"MSH|^~\\&|X|Y|Z|W|202601010000||ORU^R01|1|P|2.4"}"""), ("POST", $"api/labs/{Guid.Empty}/acknowledge", "{}")]),
        new("theatre", "Theatre bookings", ["api/theatre/locations", "api/theatre/sessions?from=2026-01-01", "api/theatre/calendar?from=2026-01-05&to=2026-01-11", "api/theatre/appointments?from=2026-01-05"],
            [("POST", "api/theatre/sessions", "{}"), ("POST", "api/theatre/bookings", "{}")]),
        new("forms", "Pre-admission forms", ["api/forms", "api/forms/definition"],
            [("POST", "api/forms", $$"""{"patientId":"{{Guid.Empty}}"}"""), ("POST", $"api/forms/{Guid.Empty}/triage", "{}")]),
        new("billing", "Estimates & invoices", ["api/billing/documents", "api/billing/settings", "api/billing/fees"],
            [("POST", "api/billing/fees", "{}"), ("PUT", "api/billing/settings", "{}")]),
        new("reminders", "SMS & email reminders", ["api/reminders/status", "api/reminders/messages", "api/reminders/replies", "api/reminders/settings", "api/reminders/templates"],
            [("POST", "api/reminders/test", """{"channel":"Sms","to":"0211234567"}"""), ("PUT", "api/reminders/settings", "{}"), ("POST", "api/reminders/simulate-reply", "{}")]),
        new("referrals", "Referrals & waitlist", ["api/referrals", "api/referrals/summary", "api/waitlist"],
            [("POST", "api/referrals", "{}"), ("POST", "api/waitlist", "{}"), ("POST", $"api/waitlist/{Guid.Empty}/book", "{}"), ("PUT", "api/referrals/settings", "{}")]),
        new("letters", "Letters & documents", ["api/letters", "api/letters/templates", "api/letters/practices", "api/letters/healthlink", "api/letters/admin/templates", $"api/letters/{Guid.Empty}"],
            [("POST", "api/letters", "{}"), ("POST", $"api/letters/{Guid.Empty}/send", "{}"), ("PUT", "api/letters/templates", "{}"), ("PUT", "api/letters/healthlink", "{}")]),
        new("rostering", "Rostering", ["api/roster/me", "api/roster/staff", "api/roster/shifts?from=2026-01-05&to=2026-01-11", "api/roster/leave", "api/roster/hours?from=2026-01-05&to=2026-01-11"],
            [("POST", "api/roster/staff", "{}"), ("POST", "api/roster/shifts", "{}"), ("POST", "api/roster/leave", "{}"), ("POST", $"api/roster/leave/{Guid.Empty}/decide", "{}"),
             ("POST", "api/roster/swaps", "{}"), ("POST", "api/roster/payroll-export", """{"from":"2026-01-05","to":"2026-01-18"}""")]),
        new("credentialing", "Credentialing", ["api/credentialing/status", "api/credentialing/settings", $"api/credentialing/clinicians/{Guid.Empty}"],
            [("POST", "api/credentialing/credentials", "{}"), ("POST", "api/credentialing/privileges", "{}"), ("PUT", "api/credentialing/settings", "{}")]),
        new("portal", "Specialist, PA & patient portals", ["api/portal/specialist", $"api/portal/specialist/patients/{Guid.Empty}", "api/portal/requests", "api/portal/delegates"],
            [("POST", $"api/portal/patients/{Guid.Empty}/link", "{}"), ("POST", "api/portal/delegates", "{}"), ("POST", $"api/portal/requests/{Guid.Empty}/handle", "{}")]),
        new("messaging", "Messaging & integration engine", ["api/messaging/dashboard", "api/messaging/interfaces", "api/messaging/messages", "api/messaging/flows", "api/messaging/mappings", "api/messaging/tables", "api/messaging/settings"],
            [("POST", "api/messaging/interfaces", "{}"), ("POST", "api/messaging/flows", "{}"), ("POST", "api/messaging/mappings", "{}"), ("POST", "api/messaging/tables", "{}"),
             ("POST", $"api/messaging/messages/{Guid.Empty}/replay", "{}"), ("POST", $"api/messaging/versions/{Guid.Empty}/approve", "{}"), ("PUT", "api/messaging/settings", "{}")]),
        new("assets", "Assets & CSSD", ["api/assets/dashboard", "api/assets/equipment", "api/assets/trays", "api/assets/cycles", "api/assets/scopes", "api/assets/stock", "api/assets/orders",
                $"api/assets/trace?patientId={Guid.Empty}", $"api/assets/implants?patientId={Guid.Empty}"],
            [("POST", "api/assets/equipment", "{}"), ("POST", "api/assets/cycles", "{}"), ("POST", $"api/assets/cycles/{Guid.Empty}/release", "{}"), ("POST", "api/assets/trays/issue", "{}"),
             ("POST", "api/assets/implants", "{}"), ("POST", $"api/assets/orders/{Guid.Empty}/approve", "{}"), ("POST", "api/assets/xero/bills", "{}")]),
        new("emr", "Clinical record (eMR)", ["api/emr/today", $"api/emr/bookings/{Guid.Empty}", "api/emr/controlled-drugs"],
            [("POST", $"api/emr/episodes/{Guid.Empty}/checks", "{}"), ("POST", $"api/emr/episodes/{Guid.Empty}/medications", "{}"), ("POST", "api/emr/controlled-drugs/register", "{}"),
             ("POST", $"api/emr/episodes/{Guid.Empty}/discharge", "{}")]),
        new("endoscopy", "Endoscopy", ["api/endoscopy/today", $"api/endoscopy/bookings/{Guid.Empty}", "api/endoscopy/kpis", $"api/endoscopy/media/{Guid.Empty}"],
            [("POST", $"api/endoscopy/procedures/{Guid.Empty}/polyps", "{}"), ("POST", $"api/endoscopy/procedures/{Guid.Empty}/sign", "{}"), ("POST", $"api/endoscopy/procedures/{Guid.Empty}/pictures", "{}"),
             ("PUT", "api/endoscopy/settings", "{}")]),
        new("scribe", "BrightPAS Scribe", ["api/scribe/status", "api/scribe/sessions", "api/scribe/templates", $"api/scribe/sessions/{Guid.Empty}"],
            [("POST", "api/scribe/dictate", "{}"), ("POST", "api/scribe/sessions", "{}"), ("POST", $"api/scribe/sessions/{Guid.Empty}/sign", "{}"), ("PUT", "api/scribe/settings", "{}")]),
        new("devices", "Devices & SaferSleep", ["api/devices/overview", $"api/devices/episodes/{Guid.Empty}", "api/devices/records"],
            [("POST", $"api/devices/episodes/{Guid.Empty}/connect", "{}"), ("POST", $"api/devices/captures/{Guid.Empty}/validate", "{}"), ("POST", $"api/devices/records/{Guid.Empty}/file", "{}"),
             ("PUT", "api/devices/settings", "{}")]),
        new("quality", "Quality management", ["api/quality/summary", "api/quality/incidents", $"api/quality/incidents/{Guid.Empty}", "api/quality/complaints", "api/quality/risks"],
            [("POST", "api/quality/incidents", "{}"), ("POST", $"api/quality/incidents/{Guid.Empty}/triage", "{}"), ("POST", "api/quality/complaints", "{}"), ("POST", "api/quality/pack", "{}"),
             ("PUT", "api/quality/settings", "{}")]),
        new("reporting", "Coding & statutory reporting", ["api/coding/summary", "api/coding/queue", $"api/coding/events/{Guid.Empty}", "api/coding/nmds/files", "api/coding/nbrs/entries"],
            [("PUT", $"api/coding/events/{Guid.Empty}", "{}"), ("POST", "api/coding/nmds/files", "{}"), ("POST", "api/coding/codes/import", "{}"), ("POST", "api/coding/nbrs/batches", "{}"),
             ("PUT", "api/coding/settings", "{}")]),
        new("estimates", "Procedure estimates", ["api/estimates/", "api/estimates/meta", $"api/estimates/{Guid.Empty}", "api/estimates/outbox", "api/estimates/admin/catalogue"],
            [("POST", "api/estimates/", "{}"), ("POST", $"api/estimates/{Guid.Empty}/email/send", "{}"), ("POST", "api/estimates/admin/import/pricing", "{}"), ("PUT", "api/estimates/admin/settings", "{}"),
             ("POST", $"api/estimates/{Guid.Empty}/incisive", "{}")]),
        new("triage", "Patient triage and suitability", ["api/triage/worklist", "api/triage/meta", $"api/triage/assessments/{Guid.Empty}", "api/triage/rulesets", "api/triage/settings"],
            [("POST", "api/triage/run", "{}"), ("POST", $"api/triage/assessments/{Guid.Empty}/sign-off", "{}"), ("POST", $"api/triage/rulesets/{Guid.Empty}/approve", "{}"), ("PUT", "api/triage/settings", "{}")]),
        new("medicines", "Medicines and medicine safety", ["api/medicines/search", "api/medicines/rules", "api/medicines/settings", "api/medicines/report", $"api/medicines/patients/{Guid.Empty}/checks"],
            [("POST", "api/medicines/catalogue", "{}"), ("POST", "api/medicines/import", "{}"), ("POST", $"api/medicines/rules/{Guid.Empty}/approve", "{}"), ("PUT", "api/medicines/settings", "{}"), ("POST", "api/medicines/check", "{}")]),
        new("ebookings", "Bookings from specialists' rooms", ["api/ebookings", "api/ebookings/settings", "api/ebookings/rooms"],
            [("POST", "api/ebookings/rooms", "{}"), ("POST", "api/ebookings/import", "{}"), ("PUT", "api/ebookings/settings", "{}"), ("POST", $"api/ebookings/{Guid.Empty}/accept", "{}")]),
        new("consent", "E-consent and patient education", ["api/consent", "api/consent/sheets", "api/consent/settings", "api/consent/prepare"],
            [("POST", "api/consent", "{}"), ("POST", "api/consent/sheets", "{}"), ("PUT", "api/consent/settings", "{}"), ("POST", $"api/consent/{Guid.Empty}/confirm", "{}"), ("POST", $"api/consent/sheets/{Guid.Empty}/approve", "{}")]),
        new("payments", "Online payments and statements", ["api/payments/links", "api/payments/online", "api/payments/settings", "api/payments/statements/runs"],
            [("POST", "api/payments/links", "{}"), ("PUT", "api/payments/settings", "{}"), ("POST", "api/payments/statements/runs", "{}"), ("POST", $"api/payments/statements/runs/{Guid.Empty}/send", "{}"), ("POST", $"api/payments/online/{Guid.Empty}/resolve", "{}")]),
        new("imaging", "Imaging (PACS)", ["api/imaging/studies", "api/imaging/requests", "api/imaging/settings", $"api/imaging/studies/{Guid.Empty}"],
            [("POST", "api/imaging/import", "{}"), ("POST", "api/imaging/requests", "{}"), ("PUT", "api/imaging/settings", "{}"), ("POST", $"api/imaging/studies/{Guid.Empty}/file", "{}"), ("PUT", $"api/imaging/studies/{Guid.Empty}/report", "{}")]),
        new("outpatients", "Outpatients and telehealth", ["api/outpatients/day", "api/outpatients/meta", "api/outpatients/stats", "api/outpatients/followups", "api/outpatients/clinics", "api/outpatients/settings"],
            [("POST", "api/outpatients/appointments", "{}"), ("POST", "api/outpatients/clinics", "{}"), ("POST", "api/outpatients/sessions", "{}"), ("PUT", "api/outpatients/settings", "{}"), ("POST", $"api/outpatients/appointments/{Guid.Empty}/complete", "{}"), ("POST", $"api/outpatients/appointments/{Guid.Empty}/cancel", "{}")]),
        new("radiology", "Radiology (RIS)", ["api/radiology/orders", "api/radiology/meta", "api/radiology/stats", "api/radiology/rooms", "api/radiology/exams", "api/radiology/settings"],
            [("POST", "api/radiology/orders", "{}"), ("POST", "api/radiology/rooms", "{}"), ("POST", "api/radiology/exams", "{}"), ("PUT", "api/radiology/settings", "{}"), ("POST", $"api/radiology/orders/{Guid.Empty}/report", "{}"), ("POST", $"api/radiology/orders/{Guid.Empty}/vet", "{}")]),
        new("lis", "Laboratory (LIS)", ["api/lis/orders", "api/lis/meta", "api/lis/stats", "api/lis/tests", "api/lis/qc", "api/lis/settings"],
            [("POST", "api/lis/orders", "{}"), ("POST", "api/lis/tests", "{}"), ("POST", "api/lis/qc", "{}"), ("PUT", "api/lis/settings", "{}"), ("POST", "api/lis/import", "{}"), ("POST", $"api/lis/orders/{Guid.Empty}/authorise", "{}"), ("POST", $"api/lis/orders/{Guid.Empty}/results", "{}")]),
        new("revenue", "Revenue cycle", ["api/revenue/meta", "api/revenue/charges", "api/revenue/claims", "api/revenue/batches", "api/revenue/stats", "api/revenue/payers", "api/revenue/fees", "api/revenue/settings"],
            [("POST", "api/revenue/charges", "{}"), ("POST", "api/revenue/claims/make", "{}"), ("POST", "api/revenue/remittance", "{}"), ("POST", "api/revenue/payers", "{}"), ("POST", "api/revenue/fees", "{}"), ("PUT", "api/revenue/settings", "{}"), ("POST", $"api/revenue/payers/{Guid.Empty}/submit", "{}"), ("POST", $"api/revenue/claims/{Guid.Empty}/appeal", "{}")]),
        new("empi", "Master patient index (EMPI)", ["api/empi/meta", "api/empi/identities", "api/empi/candidates", "api/empi/stats", "api/empi/sources"],
            [("POST", "api/empi/identities", "{}"), ("POST", "api/empi/import", "{}"), ("POST", "api/empi/scan", "{}"), ("POST", "api/empi/sources", "{}"), ("PUT", "api/empi/settings", "{}"), ("POST", $"api/empi/candidates/{Guid.Empty}/decide", "{}"), ("POST", $"api/empi/identities/{Guid.Empty}/link", "{}")]),
        new("publichealth", "Public health, infection control and immunisation", ["api/publichealth/meta", "api/publichealth/notifications", "api/publichealth/infections", "api/publichealth/infections/stats", "api/publichealth/outbreaks", "api/publichealth/contacts", "api/publichealth/immunisations"],
            [("POST", "api/publichealth/notifications", "{}"), ("POST", "api/publichealth/infections", "{}"), ("POST", "api/publichealth/outbreaks", "{}"), ("POST", "api/publichealth/immunisations", "{}"), ("POST", "api/publichealth/register/response", "{}"), ("PUT", "api/publichealth/settings", "{}"), ("POST", "api/publichealth/conditions", "{}"), ("POST", $"api/publichealth/infections/{Guid.Empty}/clear", "{}"), ("POST", $"api/publichealth/notifications/{Guid.Empty}/withdraw", "{}")]),
        new("records", "Records and continuity", ["api/records/meta", "api/records/scans", "api/records/downtime/history", "api/records/downtime/recovery", "api/records/retention"],
            [("POST", "api/records/scans", "{}"), ("POST", "api/records/coversheets", "{}"), ("POST", "api/records/downtime", "{}"), ("POST", "api/records/retention/review", "{}"), ("PUT", "api/records/settings", "{}"), ("PUT", "api/records/rules", "{}"), ("POST", $"api/records/retention/{Guid.Empty}/approve", "{}"), ("POST", $"api/records/scans/{Guid.Empty}/reject", "{}")]),
        new("renal", "Renal dialysis", ["api/renal/meta", "api/renal/day", "api/renal/patients"],
            [("POST", "api/renal/patients", "{}"), ("POST", $"api/renal/patients/{Guid.Empty}/sessions", "{}")]),
        new("bloodbank", "Blood bank and transfusion", ["api/bloodbank/meta", "api/bloodbank/stock", "api/bloodbank/active"],
            [("POST", "api/bloodbank/groups", "{}"), ("POST", "api/bloodbank/units", "{}"), ("POST", "api/bloodbank/issue", "{}"), ("POST", $"api/bloodbank/transfusions/{Guid.Empty}/start", "{}"), ("POST", $"api/bloodbank/transfusions/{Guid.Empty}/observations", "{}"), ("POST", $"api/bloodbank/transfusions/{Guid.Empty}/finish", "{}"), ("POST", $"api/bloodbank/units/{Guid.Empty}/discard", "{}")]),
        new("cardiology", "Cardiology", ["api/cardiology/meta", "api/cardiology/recent", "api/cardiology/devices/due"],
            [("POST", "api/cardiology/procedures", "{}"), ("POST", "api/cardiology/devices", "{}"), ("POST", $"api/cardiology/devices/{Guid.Empty}/checked", "{}"), ("POST", "api/cardiology/scores", "{}")]),
        new("medicine", "General medicine and smaller specialties", ["api/medscores/meta"],
            [("POST", "api/medscores/scores", "{}")]),
        new("packs", "Surgical and clinic packs", ["api/packs/catalogue", $"api/packs/patients/{Guid.Empty}", "api/packs/recent/gynae"],
            [("POST", "api/packs/records", "{}"), ("POST", "api/packs/settings/gynae", "{}")]),
        new("staffapp", "Staff app", ["api/staffapp/summary", "api/staffapp/conversations", "api/staffapp/oncall", "api/staffapp/pages/mine"],
            [("POST", "api/staffapp/conversations", "{}"), ("POST", "api/staffapp/oncall", "{}"), ("POST", "api/staffapp/pages", "{}"), ("POST", $"api/staffapp/pages/{Guid.Empty}/ack", "{}")]),
        new("kiosk", "Patient kiosk", ["api/kiosk/today", "api/kiosk/places", "api/kiosk/interpreters"],
            [("POST", "api/kiosk/checkin", "{}"), ("POST", "api/kiosk/places", "{}"), ("POST", "api/kiosk/interpreters", "{}")]),
        new("nursecall", "Nurse call, locations and wearables", ["api/nursecall/open", "api/nursecall/stats", "api/nursecall/tags", "api/nursecall/alerts"],
            [("POST", "api/nursecall/calls", "{}"), ("POST", "api/nursecall/readings", "{}"), ("POST", "api/nursecall/import", "{}")]),
        new("dataquality", "Data quality", ["api/dataquality"], [("POST", "api/dataquality/run", "{}")]),
        new("benchmarking", "Benchmarking", ["api/benchmarking"], [("POST", "api/benchmarking/import", "{}")]),
        new("costing", "Patient-level costing", ["api/costing/rates", "api/costing/runs"], [("POST", "api/costing/rates", "{}"), ("POST", "api/costing/runs", "{}")]),
        new("registries", "Registry submissions", ["api/registries"], [("POST", "api/registries/find", "{}")]),
        new("awareness", "Security awareness", ["api/awareness/campaigns", "api/awareness/alerts"], [("POST", "api/awareness/campaigns", "{}"), ("PUT", "api/awareness/settings", "{}")]),
        new("training", "Staff training", ["api/training/admin/courses"], [("POST", "api/training/admin/courses", "{}")]),
        new("helpdesk", "Helpdesk", ["api/helpdesk/summary"], [("PUT", "api/helpdesk/tickets/00000000-0000-0000-0000-000000000000", "{}")]),
        new("migration", "Data migration", ["api/migration/batches"], [("POST", "api/migration/check", "{}")]),
        new("erp", "Finance, HR and payroll links", ["api/erp/settings"], [("PUT", "api/erp/settings", "{}"), ("POST", "api/erp/journal", "{}")]),
        new("labrequests", "Lab requests", ["api/labrequests/requests", "api/labrequests/destinations"], [("POST", "api/labrequests/requests", "{}"), ("PUT", "api/labrequests/settings", "{}")]),
        new("selfbook", "Online booking and short-notice list", ["api/selfbook/shortnotice", "api/selfbook/clinics"], [("POST", "api/selfbook/shortnotice", "{}"), ("PUT", "api/selfbook/settings", "{}")]),
        new("esign", "E-signature", ["api/esign/requests"], [("POST", "api/esign/requests", "{}")]),
        new("contact", "Patient contact centre", ["api/contact/calls", "api/contact/chats", "api/contact/campaigns"], [("POST", "api/contact/calls", "{}"), ("POST", "api/contact/campaigns", "{}")]),
        new("proxy", "Family and carer portal access", ["api/proxy/grants"], [("POST", "api/proxy/grants", "{}")]),
        new("medcerts", "Medical certificates", ["api/medcerts/certificates"], [("POST", "api/medcerts/certificates", "{}")]),
        new("recordreq", "Third-party record requests", ["api/recordreq/requests"], [("POST", "api/recordreq/requests", "{}")]),
        new("eligibility", "Funding eligibility and non-resident billing", ["api/eligibility/accounts", "api/eligibility/expiring"], [("POST", "api/eligibility/checks", "{}"), ("POST", "api/eligibility/accounts", "{}")]),
        new("equity", "Māori and Pacific health equity", ["api/equity/quality", "api/equity/report"], [("POST", "api/equity/whanau", "{}")]),
        new("aubilling", "Australian private billing", ["api/aubilling/items", "api/aubilling/claims", "api/aubilling/settings"], [("POST", "api/aubilling/claims", "{}"), ("POST", "api/aubilling/pbs", "{}")]),
        new("wardaudits", "Ward audits", ["api/wardaudits/templates", "api/wardaudits/runs", "api/wardaudits/summary"], [("POST", "api/wardaudits/runs", "{}")]),
        new("visitors", "Visitor sign-in", ["api/visitors/wards", "api/visitors/current"], [("POST", "api/visitors/visits", "{}"), ("PUT", "api/visitors/rules", "{}")]),
        new("aiassist", "AI assistant", ["api/aiassist/settings", "api/aiassist/usage"], [("POST", "api/aiassist/ask", "{}")]),
        new("pumps", "Smart infusion pumps", ["api/pumps/library", "api/pumps/devices", "api/pumps/orders"], [("POST", "api/pumps/orders", "{}"), ("POST", "api/pumps/library", "{}")]),
        new("alarms", "Alarm routing", ["api/alarms/rules", "api/alarms/board", "api/alarms/mine"], [("POST", "api/alarms/raise", "{}"), ("POST", "api/alarms/rules", "{}")]),
        new("cabinets", "Dispensing cabinets", ["api/cabinets", "api/cabinets/refill", "api/cabinets/exceptions"], [("POST", "api/cabinets/use", "{}"), ("POST", "api/cabinets", "{}")]),
        new("medrec", "Medicines reconciliation", ["api/medrec/report?from=2026-01-01&to=2026-01-31", $"api/medrec/patients/{Guid.Empty}"], [("POST", "api/medrec/reconcile", "{}"), ("POST", "api/medrec/homemeds", "{}")]),
        new("safeguarding", "Safeguarding", ["api/safeguarding/settings", "api/safeguarding/due", "api/safeguarding/restraints"], [("POST", "api/safeguarding/screens", "{}"), ("POST", "api/safeguarding/restraints", "{}")]),
        new("clinicalphotos", "Clinical photos", [$"api/photos/patients/{Guid.Empty}", $"api/photos/photos/{Guid.Empty}/image"], [("POST", "api/photos/wounds", "{}")]),
        new("theatreutil", "Theatre utilisation", ["api/theatreutil/settings", "api/theatreutil/summary?from=2026-01-01&to=2026-01-31"], [("POST", "api/theatreutil/delays", "{}")]),
        new("studies", "Research studies", ["api/studies", "api/studies/reminders", $"api/studies/banner/{Guid.Empty}"], [("POST", "api/studies", "{}"), ("POST", "api/studies/enrol", "{}")]),
        new("studyvisits", "Study visits", ["api/studyvisits?from=2026-01-01&to=2026-01-31", "api/studyvisits/split?from=2026-01-01&to=2026-01-31"], [("POST", "api/studyvisits/schedule", "{}")]),
        new("accreditation", "Accreditation", ["api/accreditation", "api/accreditation/gaps", "api/accreditation/starters", "api/accreditation/files"], [("POST", "api/accreditation", "{}"), ("POST", "api/accreditation/starter", "{}")]),
        new("agedcare", "Aged care", ["api/agedcare", "api/agedcare/summary", "api/agedcare/settings"], [("POST", "api/agedcare", "{}"), ("POST", "api/agedcare/plans", "{}")]),
        new("rehab", "Rehabilitation", ["api/rehab", "api/rehab/outcomes?from=2026-01-01&to=2026-01-31"], [("POST", "api/rehab", "{}"), ("POST", "api/rehab/goals", "{}")]),
        new("trialsafety", "Trial adverse events", ["api/trialsafety", "api/trialsafety/studies"], [("POST", "api/trialsafety", "{}")]),
        new("trialmeds", "Trial medicines", ["api/trialmeds/studies", $"api/trialmeds/kits?studyId={Guid.Empty}"], [("POST", "api/trialmeds/receive", "{}"), ("POST", $"api/trialmeds/kits/{Guid.Empty}/unblind", "{}")]),
        new("biobank", "Samples and biobank", ["api/biobank", "api/biobank/studies"], [("POST", "api/biobank", "{}"), ("POST", "api/biobank/consent-check", "{}")]),
        new("researchfinance", "Research finance", ["api/researchfinance/studies", "api/researchfinance/invoices"], [("POST", "api/researchfinance/invoices", "{}")]),
        new("researchdata", "Research data", ["api/researchdata/studies", "api/researchdata/projects", "api/researchdata/monitor"], [("POST", "api/researchdata/redcap", "{}"), ("POST", "api/researchdata/omop", "{}")]),
        new("staffhealth", "Staff health", ["api/staffhealth/staff", "api/staffhealth/due"], [("POST", "api/staffhealth/vaccinations", "{}"), ("POST", "api/staffhealth/fittests", "{}")]),
        new("pophealth", "Population health", ["api/pophealth/programmes", "api/pophealth/outreach"], [("POST", "api/pophealth/programmes", "{}"), ("POST", "api/pophealth/needs", "{}")]),
        new("reports", "Report builder", ["api/reports/datasets", "api/reports/saved"], [("POST", "api/reports/saved", "{}"), ("POST", "api/reports/run", "{}")]),
        new("warehouse", "Data warehouse and BI", ["api/warehouse"], [("POST", "api/warehouse/load", "{}"), ("PUT", "api/warehouse/settings", "{}")]),
        new("governance", "Data governance", ["api/governance/catalogue", "api/governance/requests"], [("PUT", "api/governance/catalogue", "{}"), ("POST", "api/governance/requests", "{}")]),
        new("returns", "Government returns (other countries)", ["api/returns", "api/returns/formats"], [("POST", "api/returns", "{}")]),
        new("exchange", "National record exchange", ["api/exchange/settings", "api/exchange/shares", "api/exchange/inbox"],
            [("POST", "api/exchange/shares", "{}"), ("POST", "api/exchange/inbox", "{}"), ("PUT", "api/exchange/settings", "{}")]),
        new("terminology", "Terminology service", ["api/terminology/systems", "api/terminology/valuesets", "api/terminology/search"],
            [("POST", "api/terminology/systems", "{}"), ("POST", "api/terminology/maps", "{}"), ("POST", "api/terminology/valuesets", "{}")]),
        new("openehr", "openEHR", ["api/openehr/settings", "api/openehr/templates", "api/openehr/compositions"],
            [("POST", "api/openehr/compositions", "{}"), ("PUT", "api/openehr/settings", "{}")]),
        new("flow", "Patient flow command centre", ["api/flow/centre", "api/flow/history"], [("POST", "api/flow/level", "{}")]),
        new("community", "Home care and virtual wards", ["api/community/active", "api/community/due", "api/community/warnings"],
            [("POST", "api/community/enrolments", "{}"), ("POST", $"api/community/enrolments/{Guid.Empty}/readings", "{}")]),
        new("endoflife", "End of life, deaths and donation", ["api/endoflife/reviews", "api/endoflife/mortuary", "api/endoflife/donations"],
            [("POST", "api/endoflife/plans", "{}"), ("POST", "api/endoflife/resus", "{}"), ("POST", "api/endoflife/deaths", "{}"), ("POST", "api/endoflife/donations", "{}")]),
        new("pastoral", "Chaplaincy, volunteers and feedback", ["api/pastoral/requests", "api/pastoral/volunteers", "api/pastoral/responses"],
            [("POST", "api/pastoral/requests", "{}"), ("POST", "api/pastoral/volunteers", "{}"), ("POST", "api/pastoral/responses", "{}")]),
        new("maternity", "Maternity", ["api/maternity/meta", "api/maternity/caseload", "api/maternity/births"],
            [("POST", "api/maternity/pregnancies", "{}"), ("POST", $"api/maternity/pregnancies/{Guid.Empty}/visits", "{}"), ("POST", $"api/maternity/pregnancies/{Guid.Empty}/births", "{}"), ("POST", $"api/maternity/pregnancies/{Guid.Empty}/end", "{}")]),
        new("icu", "Intensive care", ["api/icu/meta", "api/icu/board"],
            [("POST", "api/icu/stays", "{}"), ("POST", $"api/icu/stays/{Guid.Empty}/scores", "{}"), ("POST", $"api/icu/stays/{Guid.Empty}/fluids", "{}"), ("POST", $"api/icu/stays/{Guid.Empty}/discharge", "{}")]),
        new("oncology", "Oncology", ["api/oncology/meta", "api/oncology/regimens", "api/oncology/due", "api/oncology/mdts"],
            [("POST", "api/oncology/regimens", "{}"), ("POST", "api/oncology/plans", "{}"), ("POST", $"api/oncology/plans/{Guid.Empty}/approve", "{}"), ("POST", $"api/oncology/plans/{Guid.Empty}/cycles", "{}"), ("POST", $"api/oncology/plans/{Guid.Empty}/stop", "{}"), ("POST", "api/oncology/mdts", "{}")]),
        new("mentalhealth", "Mental health", ["api/mentalhealth/meta", "api/mentalhealth/caseload"],
            [("POST", "api/mentalhealth/episodes", "{}"), ("PUT", $"api/mentalhealth/episodes/{Guid.Empty}", "{}"), ("POST", $"api/mentalhealth/episodes/{Guid.Empty}/risk", "{}"), ("POST", $"api/mentalhealth/episodes/{Guid.Empty}/honos", "{}"), ("POST", $"api/mentalhealth/episodes/{Guid.Empty}/leave", "{}"), ("POST", $"api/mentalhealth/leave/{Guid.Empty}/return", "{}"), ("POST", $"api/mentalhealth/episodes/{Guid.Empty}/close", "{}")]),
        new("orders", "Orders and decision support", ["api/orders/meta", "api/orders/sets", "api/orders/pathways", "api/orders/open", "api/orders/alerts", "api/orders/due"],
            [("PUT", "api/orders/settings", "{}"), ("POST", "api/orders/sets", "{}"), ("POST", "api/orders/pathways", "{}"), ("POST", "api/orders/place", "{}"), ("POST", "api/orders/assess", "{}"), ("POST", $"api/orders/alerts/{Guid.Empty}/ack", "{}"), ("POST", $"api/orders/{Guid.Empty}/cancel", "{}"), ("POST", "api/orders/pathways/start", "{}")]),
        new("dicom", "DICOM services", ["api/dicom/meta", "api/dicom/nodes", "api/dicom/activity", "api/dicom/mpps", "api/dicom/studies"],
            [("PUT", "api/dicom/settings", "{}"), ("POST", "api/dicom/nodes", "{}"), ("POST", $"api/dicom/nodes/{Guid.Empty}/echo", "{}"), ("POST", $"api/dicom/nodes/{Guid.Empty}/query", "{}"), ("POST", $"api/dicom/nodes/{Guid.Empty}/retrieve", "{}"), ("POST", $"api/dicom/studies/{Guid.Empty}/send", "{}"), ("POST", $"api/dicom/studies/{Guid.Empty}/sr", "{}"), ("POST", $"api/dicom/studies/{Guid.Empty}/deidentify", "{}")]),
        new("services", "Supply and support services", ["api/services/meta", "api/services/items", "api/services/requisitions", "api/services/jobs", "api/services/jobs/stats", "api/services/diets", "api/services/transport", "api/services/handovers"],
            [("POST", "api/services/requisitions", "{}"), ("POST", "api/services/jobs", "{}"), ("POST", "api/services/diets", "{}"), ("POST", "api/services/transport", "{}"), ("POST", "api/services/handovers", "{}"), ("PUT", "api/services/settings", "{}"), ("PUT", "api/services/items", "{}"), ("POST", $"api/services/jobs/{Guid.Empty}/cancel", "{}")]),
        new("analytics", "Analytics and dashboards", ["api/analytics/meta", "api/analytics/board", "api/analytics/dashboards", "api/analytics/targets"],
            [("POST", "api/analytics/dashboards", "{}"), ("POST", "api/analytics/refresh", "{}"), ("POST", "api/analytics/export", "{}"), ("PUT", "api/analytics/targets", "{}"), ("PUT", "api/analytics/settings", "{}"), ("POST", $"api/analytics/dashboards/{Guid.Empty}/remove", "{}")]),
        new("drg", "DRG groupers and casemix", ["api/drg/meta", "api/drg/episodes", "api/drg/stats", "api/drg/versions"],
            [("POST", "api/drg/episodes", "{}"), ("POST", "api/drg/group", "{}"), ("POST", "api/drg/versions", "{}"), ("POST", "api/drg/results", "{}"), ("POST", $"api/drg/versions/{Guid.Empty}/groups", "{}"), ("POST", $"api/drg/versions/{Guid.Empty}/use", "{}")]),
        new("pharmacy", "Pharmacy", ["api/pharmacy/queue", "api/pharmacy/meta", "api/pharmacy/stock", "api/pharmacy/alerts", "api/pharmacy/stats", "api/pharmacy/items", "api/pharmacy/settings"],
            [("POST", "api/pharmacy/requests", "{}"), ("POST", "api/pharmacy/items", "{}"), ("POST", "api/pharmacy/stock/receive", "{}"), ("PUT", "api/pharmacy/settings", "{}"), ("POST", $"api/pharmacy/requests/{Guid.Empty}/dispense", "{}"), ("POST", $"api/pharmacy/requests/{Guid.Empty}/check", "{}")]),
        new("beds", "Bed management and admissions", ["api/beds/board", "api/beds/meta", "api/beds/stats", "api/beds/wards", "api/beds/settings"],
            [("POST", "api/beds/requests", "{}"), ("POST", "api/beds/wards", "{}"), ("POST", "api/beds/beds", "{}"), ("PUT", "api/beds/settings", "{}"), ("POST", $"api/beds/admissions/{Guid.Empty}/admit", "{}"), ("POST", $"api/beds/admissions/{Guid.Empty}/discharge", "{}")]),
        new("ed", "Emergency department", ["api/ed/board", "api/ed/meta", "api/ed/stats", "api/ed/settings"],
            [("POST", "api/ed/arrive", "{}"), ("PUT", "api/ed/settings", "{}"), ("POST", $"api/ed/{Guid.Empty}/triage", "{}"), ("POST", $"api/ed/{Guid.Empty}/depart", "{}")]),
        new("nursing", "Nursing workforce and ward care", ["api/nursing/day", "api/nursing/handover", "api/nursing/kitchen", "api/nursing/staff-due", "api/nursing/staff-health", "api/nursing/settings", "api/nursing/care/worklist", "api/nursing/care/workload"],
            [("POST", "api/nursing/handover", "{}"), ("PUT", "api/nursing/diet", "{}"), ("PUT", "api/nursing/settings", "{}"), ("POST", "api/nursing/staff-health", "{}"), ("POST", "api/nursing/pathway-templates", "{}"), ("POST", "api/nursing/loans", "{}"), ("POST", "api/nursing/care/referrals", "{}"), ("POST", "api/nursing/care/contacts", "{}")]),
        new("prescribing", "Prescribing and barcode medicine checks", ["api/prescribing/settings", "api/prescribing/prescribers", "api/prescribing/prescriptions", "api/prescribing/report"],
            [("POST", "api/prescribing/prescriptions", "{}"), ("PUT", "api/prescribing/settings", "{}"), ("POST", "api/prescribing/prescribers", "{}"), ("POST", $"api/prescribing/episodes/{Guid.Empty}/orders", "{}"), ("POST", $"api/prescribing/prescriptions/{Guid.Empty}/sign", "{}")]),
        new("followup", "Post-op follow-up and SSI surveillance", ["api/followup/worklist", "api/followup/meta", $"api/followup/contacts/{Guid.Empty}", "api/followup/ssi", "api/followup/plans", "api/followup/report"],
            [($"POST", $"api/followup/contacts/{Guid.Empty}/record", "{}"), ("POST", "api/followup/ssi", "{}"), ("POST", $"api/followup/ssi/{Guid.Empty}/confirm", "{}"), ("PUT", "api/followup/settings", "{}"), ("POST", "api/followup/plans", "{}")]),
        new("claims", "Claims & payments", ["api/claims/", "api/claims/meta", $"api/claims/{Guid.Empty}", "api/claims/approvals", "api/claims/remittances", "api/claims/xero/settings", "api/identity/settings"],
            [("POST", "api/claims/", "{}"), ("POST", "api/claims/batches", "{}"), ("POST", "api/claims/remittances", "{}"), ("POST", "api/claims/terminal", "{}"), ("PUT", "api/claims/xero/settings", "{}"),
             ("POST", $"api/identity/nhi/{Guid.Empty}/accept", "{}")]),
    ];
}
