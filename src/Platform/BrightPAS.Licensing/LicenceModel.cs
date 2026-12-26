using System.Text.Json.Serialization;

namespace BrightPAS.Licensing;

/// <summary>
/// The signed content of a BrightPAS licence. Issued by the vendor's Licence Manager, verified by every installation.
/// Any change to this content breaks the signature.
/// </summary>
public sealed record LicenceDocument
{
    public int Format { get; init; } = 1;
    public required string LicenceId { get; init; }
    public required string Customer { get; init; }
    public string? Site { get; init; }
    /// <summary>Production, Evaluation or Sandbox.</summary>
    public string Edition { get; init; } = LicenceEditions.Production;
    public DateTimeOffset IssuedAt { get; init; }
    /// <summary>Last day the licence is valid (inclusive, New Zealand time).</summary>
    public DateOnly ExpiresOn { get; init; }
    /// <summary>The installation code this licence is locked to; null for an unbound sandbox/evaluation licence.</summary>
    public string? InstallationCode { get; init; }
    public int? MaxUsers { get; init; }
    /// <summary>Licensed module ids, or "*" for every module.</summary>
    public IReadOnlyList<string> Modules { get; init; } = [];
    /// <summary>Days after expiry during which modules keep working (with warnings) before becoming read-only.</summary>
    public int GraceDays { get; init; } = 14;
    public ActivationSettings? Activation { get; init; }

    public bool Covers(string moduleId) =>
        Modules.Any(m => m == "*" || m.Equals(moduleId, StringComparison.OrdinalIgnoreCase));
}

/// <summary>The licence editions that can be sold.</summary>
public static class LicenceEditions
{
    public const string Production = "Production";
    public const string Evaluation = "Evaluation";
    public const string Sandbox = "Sandbox";
}

/// <summary>Optional online activation: the installation checks in with the vendor's licence server.</summary>
public sealed record ActivationSettings
{
    public required string Url { get; init; }
    /// <summary>How often the installation checks in.</summary>
    public int CheckInDays { get; init; } = 7;
    /// <summary>How long modules keep working when the licence server cannot be reached.</summary>
    public int OfflineGraceDays { get; init; } = 30;
}

/// <summary>Signed reply from the licence server confirming a licence is active on an installation.</summary>
public sealed record ActivationToken
{
    public int Format { get; init; } = 1;
    public required string LicenceId { get; init; }
    public required string InstallationCode { get; init; }
    public DateTimeOffset IssuedAt { get; init; }
    public DateTimeOffset ValidUntil { get; init; }
}

/// <summary>Choices for LicenceStatus.Modules.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ModuleAccess>))]
public enum ModuleAccess { None, ReadOnly, Full }

/// <summary>Choices for LicenceStatus.Health.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LicenceHealth>))]
public enum LicenceHealth { Missing, Valid, ExpiringSoon, InGrace, Expired, Invalid, WrongInstallation, ActivationOverdue, ClockProblem }

/// <summary>A product module that can be licensed. Modules not yet built are listed so licences can include them in advance.</summary>
public sealed record ProductModule(string Id, string Name, string Description, bool Available);

/// <summary>Every module BrightPAS can license: its id, name and whether it is available. Add new modules here.</summary>
public static class ProductModules
{
    public static readonly IReadOnlyList<ProductModule> All =
    [
        new("labs", "Lab results", "HL7 lab and histology results, clinician inbox and acknowledgement.", true),
        new("theatre", "Theatre bookings", "Theatre lists, procedure bookings and the day's list.", true),
        new("referrals", "Referrals & waitlist", "Referral intake and triage, the surgical waitlist with target dates, and booking theatre from the waitlist.", true),
        new("forms", "Pre-admission forms", "Online patient health questionnaire and nurse triage.", true),
        new("billing", "Estimates & invoices", "Fee schedule, estimates, invoices, payments and fee splits.", true),
        new("triage", "Patient triage and suitability", "Risk scores (BMI, STOP-BANG, frailty, VTE, cardiac risk, suggested ASA), clinician-approved day-surgery suitability rules and medicine prompts, risk profile with recommendation and sign-off, re-triage after booking and a booking hold.", true),
        new("followup", "Post-op follow-up and SSI surveillance", "Follow-up plans and calendar, call scripts, patient check-in texts with alerts, escalations tracked to closure, SSI surveillance (CDC/HQSC) with GP letters, rates, SPC and HQSC export.", true),
        new("estimates", "Procedure estimates", "Patient cost estimates from the procedure price list (facility, surgeon, anaesthetist, consumables, add-ons, special packages, extended time), templates, warnings, the printed estimate, email with a hold period and right-patient checks, Incisive export and pricing spreadsheet imports.", true),
        new("medicines", "Medicines and medicine safety", "Medicines list (NZULM monthly files and TDS's own list, barcodes), clinician-approved dose limits, allergy groups, cross-reactions and interactions, checks every time a medicine is charted with override reasons, and allergy alerts linked to medicines.", true),
        new("ebookings", "Bookings from specialists' rooms", "Specialists and their practice assistants send booking requests (patient, procedure, funding, dates, pre-op details, referral letter and consent) through the portal, or their practice system sends JSON or HL7 REF^I12 files; the booking office reviews them onto the waitlist.", true),
        new("consent", "E-consent and patient education", "Clinician-approved procedure information sheets (what it is, benefits, risks and how often, alternatives, recovery, videos), consent sent to the patient by a secure link, questions to the surgeon, signing online or on paper (or by a parent, guardian or attorney), a signed PDF in the patient record and confirmation on the day.", true),
        new("payments", "Online payments and statements", "Patients pay invoices by card from a secure link (Windcave hosted payment page – card numbers never reach BrightPAS); payments are put on the invoices automatically; statements for self-funded balances by email, text or post.", true),
        new("imaging", "Imaging (PACS)", "X-rays and scans (DICOM) stored with the patient and episode and shown in the browser: upload files, a ZIP or a whole CD, or a watched network folder; automatic matching by request accession number or NHI and date of birth; imaging requests with accession numbers ready for a later GE/vendor link.", true),
        new("nursing", "Nursing workforce and ward care", "Nurses needed for each half hour of the day worked out from the theatre lists against the roster and staff skills, the ISBAR handover sheet, nursing pathways per procedure with variances, food and drink orders and the kitchen sheet, expected discharge times and delay reasons with a day-capacity report, staff training, competencies and confidential staff health, and equipment lent to patients.", true),
        new("outpatients", "Outpatients and telehealth", "Clinics and clinic sessions, appointments in person, by video or by phone, arrivals and waits, visit outcomes (discharge, follow-up, waiting list, bed request, referred on), follow-ups due, did-not-attend and clinic figures. Video visits use your own video service.", true),
        new("pharmacy", "Pharmacy", "Pharmacy stock by location and batch with expiry dates, receiving, moving, wasting and counting stock, a controlled drug register with a second-person check, dispensing requests from wards, discharge, clinics and ED with a pharmacist check, stock alerts and figures.", true),
        new("radiology", "Radiology (RIS)", "Imaging orders from wards, clinics, ED and outside referrers, radiologist vetting, booking into imaging rooms, examinations with dose, contrast and pregnancy check, radiology reports with critical results, addenda, reporting turnaround and figures. Works with Imaging (PACS) when both are licensed.", true),
        new("lis", "Laboratory (LIS)", "The hospital's own laboratory: test orders, specimen collection and receipt, bench results and analyser files, high/low and critical flags, daily quality control with Westgard limits, authorisation by a scientist with critical results phoned through, amendments and turnaround figures. Authorised results file into Laboratory results when both are licensed.", true),
        new("revenue", "Revenue cycle", "Claiming by country for Australia, the United Kingdom and the United States (and NZ insurers): payers and fee schedules, charge capture with diagnosis codes, claims checked against the country's rules and written as claim files (US X12 837P, Australian Medicare claim file, insurer files), remittances read back (X12 835 or CSV), denials worklist with reason codes, receivables ageing and filing-limit warnings.", true),
        new("drg", "DRG groupers and casemix", "Grouper versions per country (AR-DRG, MS-DRG, HRG, WIESNZ) loaded from the hospital's licensed tables, grouping of coded episodes with same-day, short-stay and long-stay outlier weights, funding at the base price, export to and results from official grouper programs, and casemix figures (casemix index, top DRGs, outliers).", true),
        new("empi", "Master patient index (EMPI)", "Patient identities from other systems (other hospitals, labs, GP and regional systems) linked to one patient: weighted match scoring on health number, birth date, names, sex, postcode and phone, a review list, optional automatic linking, a scan for duplicates in the register (sent to the merge check) and cross-reference look-up.", true),
        new("analytics", "Analytics and dashboards", "Daily figures across the licensed modules (registrations, theatre cases and list use, ED arrivals and stays, bed occupancy, outpatient attendance and did-not-attend, imaging and lab turnaround, dispensing, charges and payments, casemix weight) kept night by night, with trends, green/amber/red targets, personal and shared dashboards and CSV export.", true),
        new("dicom", "DICOM services", "The imaging archive as a full DICOM node: other systems echo, send, query and retrieve (C-STORE, C-FIND, C-MOVE, C-GET), modalities take the worklist and report performed steps (MPPS); BrightPAS echoes, sends to, queries and retrieves from other nodes; DICOMweb (QIDO-RS, WADO-RS, STOW-RS); reports as DICOM structured reports; de-identified copies; TLS. Works with Imaging (PACS).", true),
        new("orders", "Orders and decision support", "One place to order tests, imaging, medicines and care, sent on to the laboratory, radiology and pharmacy modules when licensed; order sets; care pathways with variances; VTE, falls, sepsis and readmission risk assessments that raise alerts for a clinician to act on.", true),
        new("maternity", "Maternity", "Pregnancies with due dates and gestation, antenatal visits that flag raised blood pressure, protein, fetal heart and size concerns, births and babies with Apgar and blood loss warnings.", true),
        new("icu", "Intensive care", "ICU board, stays, daily SOFA scores worked out from the day's worst values, fluid balance in and out.", true),
        new("oncology", "Oncology", "Chemotherapy regimen library, treatment plans with body-surface-area doses checked by a second clinician, cycles with dose changes and toxicity grades, MDT meetings.", true),
        new("mentalhealth", "Mental health", "Episodes with legal status and review dates, observation levels, risk assessments with review dates, HoNOS outcome scores, leave and return.", true),
        new("renal", "Renal dialysis", "Dialysis patients with access, dry weight and schedule; the day's chairs; sessions with weights, blood pressure, URR and Kt/V, and warnings for weight gain, low clearance and low blood pressure.", true),
        new("bloodbank", "Blood bank and transfusion", "Group and screen with wrong-blood-in-tube check, blood stock and expiry, issue of compatible units only, two-person bedside check, transfusion observations and reaction signs.", true),
        new("cardiology", "Cardiology", "ECG, echo, angiogram, PCI, pacemaker and other procedures with LVEF warnings; implanted devices with checks due; CHA2DS2-VASc, HAS-BLED and HEART scores.", true),
        new("staffapp", "Staff app", "Secure staff messages on phones and computers, on-call rotas, and pages that must be acknowledged – escalated to the backup if not (2, 5 or 15 minutes by priority).", true),
        new("kiosk", "Patient kiosk", "Self check-in by family name and date of birth for today's clinic appointments, directions to the clinic, today's check-ins and interpreter bookings.", true),
        new("nursecall", "Nurse call, locations and wearables", "Nurse call events and response times, where tagged staff, patients and equipment were last seen, and wearable readings with warning signs; events by interface or file.", true),
        new("flow", "Patient flow command centre", "Live capacity across beds, ED, clinics and home care on one screen, a suggested escalation level, and the level and actions set by the duty manager.", true),
        new("community", "Home care and virtual wards", "Patients cared for at home: programmes, planned visits and calls, home readings with warning signs, and escalation back to hospital.", true),
        new("endoflife", "End of life, deaths and donation", "Advance care plans, resuscitation decisions with review dates, recording a death, the mortuary register, and organ and tissue donation referrals.", true),
        new("pastoral", "Chaplaincy, volunteers and feedback", "Chaplain and spiritual care requests, the volunteer register with safety checks and hours, and compliments and patient feedback.", true),
        new("exchange", "National record exchange", "Send a patient summary (FHIR document) to the national exchange, take in summaries from other providers for clinical review, and record opt-outs.", true),
        new("terminology", "Terminology service", "Code systems (SNOMED CT, ICD, LOINC, local), value sets and maps: look up, check and translate codes; load your own licensed releases from files.", true),
        new("awareness", "Security awareness", "Short security lessons and quizzes for every staff member, practice phishing emails, a \"report something suspicious\" button and alerts when an account behaves unusually.", true),
        new("training", "Staff training", "Courses with quizzes, required by role and refreshed on a schedule; who has done what and who is overdue.", true),
        new("helpdesk", "Helpdesk", "Staff raise problems and questions from any screen; support tracks them to resolution with response times by priority.", true),
        new("migration", "Data migration", "Bring patients across from an old system: check the file first, import, and undo a batch within 30 days.", true),
        new("erp", "Finance, HR and payroll links", "Journals and time sheets as import files for Oracle, SAP and Workday, alongside Xero.", true),
        new("labrequests", "Lab requests", "Blood test requests to any laboratory: NZ request forms with a barcode, tube labels, the lab's own request sheets, electronic orders, copies of results to GPs, results released to patients and standing orders.", true),
        new("selfbook", "Online booking and short-notice list", "Patients and specialists' rooms book free clinic times online; a short-notice list fills cancelled times quickly.", true),
        new("esign", "E-signature", "Sign any patient document on screen or from the portal: patient, staff, witness and interpreter signatures, a signed copy with a signing certificate and a tamper check.", true),
        new("contact", "Patient contact centre", "Call screens for calls in and out and call-backs, web chat with patients from the portal, and reminder campaigns by text or email.", true),
        new("proxy", "Family and carer portal access", "Parents, carers and attorneys get their own portal link for a patient, limited to what is allowed, with an expiry and a record of every use.", true),
        new("medcerts", "Medical certificates", "Medical certificates and sick notes: unfit for work, light duties, fit to return, carer's leave; numbered, printed and shared to the portal.", true),
        new("recordreq", "Third-party record requests", "Record requests from lawyers, police, insurers, ACC and others: authority checks, due dates, fees, withheld pages with reasons and a protected release pack.", true),
        new("eligibility", "Funding eligibility and non-resident billing", "Checks eligibility for publicly funded care with evidence and expiry, and runs non-resident and tourist accounts: insurer guarantees, deposits, invoices.", true),
        new("equity", "Māori and Pacific health equity", "Whānau contacts and roles, iwi affiliation, ethnicity to HISO 10001 with a quality check, and equity reports by prioritised ethnicity.", true),
        new("aubilling", "Australian private billing", "Prescribed List (prostheses) items with benefits, HICAPS and Tyro health fund claims, and PBS dispensing with co-payments and safety net.", true),
        new("wardaudits", "Ward audits", "Hand hygiene, chart and ward environment audits on a tablet, scores by ward and month, follow-up actions and a hand hygiene export.", true),
        new("visitors", "Visitor sign-in", "Visitor sign-in and out with visiting hours, limits per patient and ward, outbreak limits, health screening and contact tracing.", true),
        new("aiassist", "AI assistant", "Summaries of the record, answers to questions with sources shown, and draft notes and orders for clinicians to check; built-in (no AI), on-site or de-identified cloud engines.", true),
        new("pumps", "Smart infusion pumps", "Drug library with soft and hard limits, infusion orders worked out to a rate and sent to the pump (HL7 or file), pump events checked against the order.", true),
        new("alarms", "Alarm routing", "Alarms from nurse call, pumps and monitors sent to the right nurse's phone by ward and priority, with escalation and a full record.", true),
        new("cabinets", "Dispensing cabinets", "Automated dispensing cabinets and pharmacy robots (Omnicell, Pyxis): pocket stock, removals, witnessed waste, overrides, discrepancies, refills and cabinet files.", true),
        new("medrec", "Medicines reconciliation", "Home medicines from the patient, whānau, GP or pharmacy, a decision for each on admission and discharge, gaps against the chart and a discharge medicines list.", true),
        new("safeguarding", "Safeguarding", "Family violence and child protection screening kept private, and a restraint and seclusion register with timed checks, debriefs and reports.", true),
        new("clinicalphotos", "Clinical photos", "Wound and clinical photos from a phone straight into the record: encrypted, location data removed, consent recorded and wound sizes tracked.", true),
        new("theatreutil", "Theatre utilisation", "Late starts, overruns, unused time, turnaround and cancellations by list, surgeon and theatre, delay reasons, and a suggested list order.", true),
        new("agedcare", "Aged care", "Residents and their level of care, interRAI assessment due dates and results brought in from the licensed interRAI system, and care plans with nurse sign-off and reviews.", true),
        new("rehab", "Rehabilitation", "Rehab episodes, the patient's own goals with goal attainment scoring, therapy sessions, outcome measures, team meetings and an outcomes report.", true),
        new("studies", "Research studies", "Study register linked to ANZCTR, ClinicalTrials.gov and EU, ethics and locality approvals with expiry reminders, research consent and withdrawal, eligible patients, a participant banner, Māori data sovereignty and publications.", true),
        new("studyvisits", "Study visits", "Study visits from the protocol with their windows, each item marked sponsor or hospital paid, and a billing split so trial work is not charged to the patient.", true),
        new("trialsafety", "Trial safety", "Adverse events, SAEs and SUSARs with causality and expectedness, the sponsor 24-hour and regulator 7/15-day clocks, and reports to Medsafe, TGA, MHRA or FDA.", true),
        new("trialmeds", "Trial medicines", "Trial kits kept apart from hospital stock, blinded labels, dispensing by kit, temperature excursions, returns and accountability, and audited emergency unblinding.", true),
        new("biobank", "Biobank", "Research samples by freezer, rack, box and position, every move logged, and consent checks that flag samples for destruction when consent is withdrawn.", true),
        new("researchfinance", "Research finance", "Study budgets and grant costing, budget against actual, and sponsor invoices made from the sponsor-paid visit items done.", true),
        new("researchdata", "Research data", "Sponsor exports (REDCap CSV, CDISC ODM), time-limited remote monitor access to one study, a trusted research environment with small numbers hidden, and OMOP CDM exports.", true),
        new("staffhealth", "Staff health", "Occupational health: staff vaccinations, needlestick and body fluid exposures with follow-up, and mask fit testing.", true),
        new("dataquality", "Data quality", "Checks every dataset for missing, wrong and contradictory values, scores each one and lists the records to fix.", true),
        new("benchmarking", "Benchmarking", "Compare your clinical indicators with peer and national figures loaded from files: better, similar or worse.", true),
        new("costing", "Patient-level costing", "Cost each theatre case, ward stay and ED visit from your cost rates, line by line, and compare cost with what was invoiced.", true),
        new("pophealth", "Population health", "Who is overdue for screening, follow-up or vaccines, who is at highest risk, social needs (housing, food, transport…) and outreach lists to contact them.", true),
        new("registries", "Registry submissions", "Find cases for clinical registries (joint replacement, hernia, colonoscopy), answer the registry questions, check them and send as files.", true),
        new("reports", "Report builder", "Build your own reports from BrightPAS data: pick a dataset, columns, filters and totals; save, share and export them to CSV or Excel (patient details only for people allowed to see them).", true),
        new("warehouse", "Data warehouse and BI", "Daily facts from every licensed module loaded into one table each night, with ready-made Power BI and Tableau connection files.", true),
        new("governance", "Data governance", "A data catalogue (owner, classification, lawful basis, how long it is kept) and access requests, decided by someone else, for restricted datasets.", true),
        new("returns", "Government returns (other countries)", "Admitted patient returns in Australian, UK and US layouts built from discharges: checked field by field, downloaded and recorded when sent.", true),
        new("openehr", "openEHR", "An openEHR EHR id per patient, compositions from BrightPAS records in FLAT JSON, and sending them to your clinical data repository.", true),
        new("packs", "Surgical and clinic packs", "Specialty forms and scores: gynaecology, general surgery (Clavien-Dindo), endoscopy (Boston bowel prep), urology (IPSS), orthopaedics (Oxford knee and hip), ENT (SNOT-22), eye (vision and pressure), plastics (flap checks), vascular (ABPI), paediatrics (weight-based doses), dental (DMFT tooth chart) and physiotherapy. Each pack can be turned off.", true),
        new("medicine", "General medicine and smaller specialties", "CURB-65, ABCD2, Child-Pugh, eGFR (CKD-EPI 2021) and Wells PE scores kept in the patient's record, for respiratory, stroke, liver, kidney and clotting care.", true),
        new("records", "Records and continuity", "Scanning inbox with printed cover sheets (the code on the sheet files the scan to the patient) and a scan folder; downtime: declared outages, read-only mode, encrypted downtime packs written to a folder, and the paper records to enter afterwards; retention rules by country, the review list, keep, encrypted archive and destruction with a second person's approval and a destruction register.", true),
        new("services", "Supply and support services", "Ward stores with par levels, counts and top-up requisitions to the central store (pick, deliver); porter and cleaning jobs with response times (beds left for cleaning on the bed board become cleaning jobs and are freed when done); diet orders with IDDSI food and drink levels and the kitchen meal list; patient transport bookings and ambulance handover times.", true),
        new("publichealth", "Public health, infection control and immunisation", "Notifiable diseases with country starter lists, due times and notification files for the health authority; infection prevention and control with alert organisms, isolation and a patient alert, outbreaks and contact tracing from the bed history; immunisation records with national register files and the register's answers read back.", true),
        new("beds", "Bed management and admissions", "Wards and beds with their state (free, occupied, being cleaned, closed), bed requests from ED, theatre and clinics, admit / move / discharge (ADT) with expected discharge dates, the bed board, waits for a bed, occupancy and length of stay.", true),
        new("ed", "Emergency department", "The ED board: arrivals (walk-in, ambulance…), five-level triage (Australasian Triage Scale by default, set per country) with target times, bays and the treating clinician, seen-by times, decisions to admit, discharge or transfer, waits and time-in-ED targets (NZ 6 hours) with monthly figures.", true),
        new("prescribing", "Prescribing and barcode medicine checks", "Medicine orders on the chart, barcode checks when giving medicines (right patient, right medicine, in date, ordered), and discharge prescriptions printed with the NZePS barcode and sent to the NZ electronic prescription service.", true),
        new("emr", "Clinical record (eMR)", "Perioperative and nursing record: risk screens, Surgical Safety Checklist, intra-op record and counts, observations with early warning score, medicines and controlled drugs, blood products, notes and discharge.", true),
        new("rostering", "Rostering", "Staff rosters: shifts, regular shifts, leave and hours (replaces TeamUp).", true),
        new("assets", "Assets & CSSD", "Equipment register and maintenance, sterile instrument (AS/NZS 5369) and endoscope traceability, loan sets, stock, implants and purchasing.", true),
        new("quality", "Quality management", "Incidents (HQSC SAC, open disclosure), complaints to Right 10 timeframes, compliments, risk and hazard registers, corrective actions, policies and procedures (upload, approval, versions, reviews, search, read-and-acknowledge), quality indicators with SPC and an equity view, governance pack.", true),
        new("accreditation", "Accreditation", "The standards you are audited against (Ngā Paerewa, ISO 9001, 27001, 15189, 13485, 14001, 45001, 22301 or your own list), evidence for each clause, a gap list with corrective actions, and an evidence pack for auditors.", true),
        new("endoscopy", "Endoscopy", "Endoscopy reporting like EndoBASE: pictures and video from the Olympus tower (DICOM worklist or capture card), gastroscopy and colonoscopy terminology, polyps, tattoos, biopsies, histology, clinical and patient reports with pictures, quality indicators.", true),
        new("scribe", "BrightPAS Scribe", "AI dictation in every note field and an ambient scribe (with consent) that drafts notes from TDS templates; on-site or cloud engines; Medow Health option.", true),
        new("devices", "Devices & SaferSleep", "Bedside monitors (GE CARESCAPE) feeding vital signs for nurse validation into the chart, and the SaferSleep anaesthesia interface: patient and booking out, anaesthetic record (drugs, events, vital signs, PDF) back into the episode.", true),
        new("messaging", "Messaging & integration engine", "TDS's own integration engine: HL7, FHIR, DICOM, CDA/XML, X12 and REST interfaces; visual message flows, mappings and translation tables with a test harness; message store, retries, monitoring and alerts.", true),
        new("reminders", "SMS & email reminders", "Booking confirmations, reminders, questionnaire links and two-way SMS replies.", true),
        new("portal", "Specialist, PA & patient portals", "Read-only portal for specialists and their practice assistants; secure patient portal (appointments, requests, document upload).", true),
        new("credentialing", "Credentialing", "Clinician credentials and scope of practice, expiry alerts, and checks when booking theatre.", true),
        new("letters", "Letters & documents", "Letter templates, letters to patients, GPs and referrers, printing, and GP messaging via HealthLink.", true),
        new("reporting", "Coding & statutory reporting", "Clinical coding (ICD-10-AM/ACHI/ACS, NZ edition) with edit checks and advice, NMDS private hospital load file and NBRS batches to Health NZ with submission log and resubmission.", true),
        new("claims", "Claims & payments", "ACC and health insurer prior approvals and claims, remittances, Xero, EFTPOS and NHI/HPI lookups.", true),
    ];

    public static ProductModule? Find(string id) => All.FirstOrDefault(m => m.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
}

/// <summary>The result of checking a licence: overall health, per-module access, and plain-English messages.</summary>
public sealed record LicenceStatus(
    LicenceHealth Health,
    LicenceDocument? Licence,
    IReadOnlyDictionary<string, ModuleAccess> Modules,
    IReadOnlyList<string> Messages,
    bool SignedWithDevelopmentKey)
{
    public ModuleAccess AccessTo(string moduleId) =>
        Modules.TryGetValue(moduleId, out var a) ? a : ModuleAccess.None;

    public static LicenceStatus None(string message) =>
        new(LicenceHealth.Missing, null, new Dictionary<string, ModuleAccess>(), [message], false);
}
