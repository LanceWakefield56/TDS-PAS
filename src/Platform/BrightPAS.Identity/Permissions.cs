namespace BrightPAS.Identity;

/// <summary>
/// Fine-grained permissions, stored as role claims of type <see cref="ClaimType"/>.
/// Modules add their own permissions as they are built.
/// </summary>
public static class Permissions
{
    public const string ClaimType = "pas:perm";
    /// <summary>Marks a default permission as already given to a role once (see RoleSeeder).</summary>
    public const string SeededClaimType = "pas:seeded";

    public const string PatientView = "patient.view";
    public const string PatientRegister = "patient.register";
    public const string PatientEdit = "patient.edit";
    public const string PatientMerge = "patient.merge";
    public const string PatientAlertsManage = "patient.alerts.manage";
    public const string BreakGlass = "patient.breakglass";
    public const string BreakGlassReview = "privacy.breakglass.review";
    public const string AuditView = "privacy.audit.view";
    public const string UsersManage = "admin.users.manage";
    public const string OrganisationManage = "admin.organisation.manage";
    public const string ModulesManage = "admin.modules.manage";
    public const string IntegrationManage = "admin.integration.manage";
    /// <summary>0.38.0: copy the database to another server (SQL Server or PostgreSQL), check it and switch BrightPAS over.</summary>
    public const string DatabaseMove = "admin.database.move";

    // Lab results module
    public const string LabsView = "labs.view";
    public const string LabsAcknowledge = "labs.acknowledge";
    public const string LabsMatch = "labs.match";
    // Theatre bookings module
    public const string TheatreView = "theatre.view";
    public const string TheatreBook = "theatre.book";
    public const string TheatreManage = "theatre.manage";
    /// <summary>0.40.0: see patient names, NHI, date of birth and notes on theatre lists, the calendar and the day board. Without it lists show
    /// initials and the last three NHI characters only (the list's own surgeon and anaesthetist always see their own lists in full).</summary>
    public const string TheatreDetails = "theatre.details";
    // Pre-admission forms module
    public const string FormsSend = "forms.send";
    public const string FormsTriage = "forms.triage";
    // Estimates & invoices module
    public const string BillingView = "billing.view";
    public const string BillingManage = "billing.manage";
    public const string BillingFees = "billing.fees";
    // SMS & email reminders module
    public const string RemindersView = "reminders.view";
    public const string RemindersManage = "reminders.manage";
    // Referrals & waitlist module
    public const string ReferralsView = "referrals.view";
    public const string ReferralsManage = "referrals.manage";
    public const string ReferralsTriage = "referrals.triage";
    // Letters & documents module
    public const string LettersView = "letters.view";
    public const string LettersWrite = "letters.write";
    public const string LettersTemplates = "letters.templates";
    // Rostering module
    public const string RosterView = "roster.view";
    public const string RosterManage = "roster.manage";
    // Credentialing module
    public const string CredentialingView = "credentialing.view";
    public const string CredentialingManage = "credentialing.manage";
    // Portals module
    public const string PortalSpecialist = "portal.specialist";
    public const string PortalManage = "portal.manage";
    // Messaging engine (changes use IntegrationManage)
    public const string MessagingView = "messaging.view";
    // Assets & CSSD module (0.13.0)
    public const string AssetsView = "assets.view";
    public const string AssetsManage = "assets.manage";
    public const string CssdProcess = "cssd.process";
    public const string CssdRelease = "cssd.release";
    public const string StockManage = "stock.manage";
    public const string PurchasingApprove = "purchasing.approve";
    // Clinical record (eMR) module (0.14.0)
    public const string EmrView = "emr.view";
    public const string EmrWrite = "emr.write";
    public const string EmrControlledDrugs = "emr.controlled-drugs";
    // Endoscopy module (0.15.0)
    public const string EndoView = "endoscopy.view";
    public const string EndoWrite = "endoscopy.write";
    public const string EndoSign = "endoscopy.sign";
    public const string EndoManage = "endoscopy.manage";
    // BrightPAS Scribe (0.16.0)
    public const string ScribeUse = "scribe.use";
    public const string ScribeApprove = "scribe.approve";
    public const string ScribeManage = "scribe.manage";
    // Devices & SaferSleep (0.17.0)
    public const string DevicesUse = "devices.use";
    public const string DevicesManage = "devices.manage";
    // Quality management (0.19.0)
    public const string QualityReport = "quality.report";
    public const string QualityView = "quality.view";
    public const string QualityManage = "quality.manage";
    /// <summary>Approve or return policy files uploaded by someone else (0.92.0).</summary>
    public const string PolicyApprove = "quality.policyapprove";
    // Accreditation (0.92.0)
    /// <summary>See standards, clauses, evidence and the gap list.</summary>
    public const string AccrView = "accreditation.view";
    /// <summary>Set up standards, assess clauses, add evidence and make the evidence pack.</summary>
    public const string AccrManage = "accreditation.manage";
    // Coding & statutory reporting (0.20.0)
    public const string CodingCode = "coding.code";
    public const string CodingSubmit = "coding.submit";
    public const string CodingManage = "coding.manage";
    // Procedure estimates module (0.21.0)
    public const string EstimatesBuild = "estimates.build";
    public const string EstimatesManage = "estimates.manage";
    // Patient triage and suitability module (0.22.0)
    public const string TriageView = "triage.view";
    public const string TriageAssess = "triage.assess";
    public const string TriageReview = "triage.review";
    public const string TriageRules = "triage.rules";
    public const string TriageApprove = "triage.approve";
    public const string FormsDesign = "forms.design";
    public const string FormsApprove = "forms.approve";
    public const string FormsFill = "forms.fill";
    public const string ResearchBuild = "research.build";
    public const string ResearchApprove = "research.approve";
    public const string FollowUpView = "followup.view";
    public const string FollowUpRecord = "followup.record";
    public const string FollowUpPlans = "followup.plans";
    public const string FollowUpSsi = "followup.ssi";
    public const string FollowUpReport = "followup.report";
    // Claims & payments (0.26.0)
    public const string ClaimsView = "claims.view";
    public const string ClaimsManage = "claims.manage";
    public const string ClaimsAdmin = "claims.admin";
    public const string PaymentsTake = "payments.take";
    public const string IdentityLookup = "identity.lookup";
    // Medicines and medicine safety (0.27.0)
    public const string MedicinesView = "medicines.view";
    public const string MedicinesCatalogue = "medicines.catalogue";
    public const string MedicinesRules = "medicines.rules";
    public const string MedicinesApprove = "medicines.approve";
    /// <summary>0.93.0: write reaction reports and send them to Medsafe.</summary>
    public const string MedicinesReactions = "medicines.reactions";
    // Bookings from specialists' rooms (0.28.0)
    public const string EBookingsSend = "ebookings.send";
    public const string EBookingsManage = "ebookings.manage";
    // E-consent and patient education (0.29.0)
    public const string ConsentView = "consent.view";
    public const string ConsentManage = "consent.manage";
    public const string ConsentConfirm = "consent.confirm";
    public const string ConsentSheets = "consent.sheets";
    public const string ConsentApprove = "consent.approve";
    // Online payments and statements (0.30.0)
    public const string OnlinePayView = "onlinepay.view";
    public const string OnlinePayManage = "onlinepay.manage";
    public const string OnlinePaySettings = "onlinepay.settings";
    // Imaging (PACS) (0.37.0)
    public const string ImagingView = "imaging.view";
    public const string ImagingImport = "imaging.import";
    public const string ImagingManage = "imaging.manage";
    // Nursing workforce and ward care (0.39.0)
    public const string NursingView = "nursing.view";
    public const string NursingWrite = "nursing.write";
    public const string NursingManage = "nursing.manage";
    /// <summary>Staff training, competency and registration records (not health).</summary>
    public const string NursingStaff = "nursing.staff";
    /// <summary>Confidential staff health records; every read is audited.</summary>
    public const string NursingStaffHealth = "nursing.staffhealth";
    /// <summary>Allied health and specialist nurse registers: refer, take, record contacts, close (0.39.0).</summary>
    public const string NursingCareTeam = "nursing.careteam";
    /// <summary>Refund card payments back to the card – online (0.32.0) and EFTPOS (0.34.0).</summary>
    public const string OnlinePayRefund = "onlinepay.refund";
    /// <summary>See and do the tasks for your roles (0.35.0 workflow). Every default role has it.</summary>
    public const string TasksWork = "tasks.work";
    /// <summary>Set up and cancel payment plans (0.32.0, Finance).</summary>
    public const string OnlinePayPlans = "onlinepay.plans";
    // Prescribing and barcode medicine checks (0.31.0)
    public const string RxView = "prescribing.view";
    public const string RxPrescribe = "prescribing.prescribe";
    public const string RxManage = "prescribing.manage";
    // Emergency department (0.54.0)
    public const string EdView = "ed.view";
    /// <summary>Book a patient in on arrival (reception / ED clerk).</summary>
    public const string EdArrive = "ed.arrive";
    /// <summary>Triage, bays, seen by, decisions and departure (ED nurses and doctors).</summary>
    public const string EdWrite = "ed.write";
    public const string EdManage = "ed.manage";

    // Bed management and admissions (0.55.0)
    public const string BedsView = "beds.view";
    /// <summary>Ask for a bed for a patient (ED, theatre, clinics).</summary>
    public const string BedsRequest = "beds.request";
    /// <summary>Admit into a bed, move, set the expected discharge, discharge, mark beds clean or closed (bed manager, ward clerks, nurses).</summary>
    public const string BedsWrite = "beds.write";
    /// <summary>Wards, beds and settings.</summary>
    public const string BedsManage = "beds.manage";

    // Outpatients and telehealth (0.56.0)
    public const string OpdView = "outpatients.view";
    /// <summary>Book, cancel, mark arrived or did not attend (reception, clinic clerks).</summary>
    public const string OpdBook = "outpatients.book";
    /// <summary>Start a visit and record its outcome (clinicians, clinic nurses).</summary>
    public const string OpdClinical = "outpatients.clinical";
    /// <summary>Clinics, sessions and settings.</summary>
    public const string OpdManage = "outpatients.manage";

    // Pharmacy (0.57.0)
    public const string PharmView = "pharmacy.view";
    /// <summary>Ask the pharmacy for a patient's medicine (ward nurses, doctors, clinics).</summary>
    public const string PharmRequest = "pharmacy.request";
    /// <summary>Dispense, receive, move, waste and count stock (pharmacy staff).</summary>
    public const string PharmDispense = "pharmacy.dispense";
    /// <summary>Pharmacist's clinical check of a request before it is dispensed.</summary>
    public const string PharmCheck = "pharmacy.check";
    /// <summary>Stock items, locations and settings.</summary>
    public const string PharmManage = "pharmacy.manage";

    // Radiology (RIS) (0.58.0)
    public const string RisView = "radiology.view";
    /// <summary>Order imaging for a patient (doctors, nurse practitioners, ED).</summary>
    public const string RisRequest = "radiology.request";
    /// <summary>Book, mark arrived and cancel (radiology reception).</summary>
    public const string RisBook = "radiology.book";
    /// <summary>Record the examination: dose, contrast, pregnancy check (radiographers).</summary>
    public const string RisPerform = "radiology.perform";
    /// <summary>Vet orders and write reports (radiologists).</summary>
    public const string RisReport = "radiology.report";
    /// <summary>Rooms, examination list and settings.</summary>
    public const string RisManage = "radiology.manage";

    // Laboratory (LIS) (0.59.0)
    public const string LisView = "lis.view";
    /// <summary>Order laboratory tests for a patient.</summary>
    public const string LisRequest = "lis.request";
    /// <summary>Record specimen collection (nurses, phlebotomists).</summary>
    public const string LisCollect = "lis.collect";
    /// <summary>Receive or reject specimens, enter and import results, run quality control (lab staff).</summary>
    public const string LisTest = "lis.test";
    /// <summary>Authorise and amend results (scientists).</summary>
    public const string LisAuthorise = "lis.authorise";
    /// <summary>Test list and settings.</summary>
    public const string LisManage = "lis.manage";

    // Revenue cycle (0.60.0)
    public const string RcmView = "revenue.view";
    /// <summary>Record charges for a patient (charge capture).</summary>
    public const string RcmCharge = "revenue.charge";
    /// <summary>Make and send claims, read remittances, work denials (billing staff).</summary>
    public const string RcmClaim = "revenue.claim";
    /// <summary>Payers, fee schedules and settings.</summary>
    public const string RcmManage = "revenue.manage";

    // DRG groupers and casemix (0.61.0)
    public const string DrgView = "drg.view";
    /// <summary>Add episodes, run the grouper, read official grouper results (clinical coders).</summary>
    public const string DrgGroup = "drg.group";
    /// <summary>Grouper versions, DRG tables and grouping rules.</summary>
    public const string DrgManage = "drg.manage";

    // Master patient index (0.62.0)
    public const string EmpiView = "empi.view";
    /// <summary>Review possible matches, link and unlink identities, scan for duplicates.</summary>
    public const string EmpiLink = "empi.link";
    /// <summary>Systems, settings and identity files.</summary>
    public const string EmpiManage = "empi.manage";

    // Analytics and dashboards (0.63.0)
    /// <summary>See boards and figures, keep own dashboards, export figures.</summary>
    public const string AnalyticsView = "analytics.view";
    /// <summary>Targets, shared dashboards, settings and working out figures again.</summary>
    public const string AnalyticsManage = "analytics.manage";

    // Public health, infection control and immunisation (0.64.0)
    public const string PhView = "publichealth.view";
    /// <summary>Notify notifiable diseases to the health authority.</summary>
    public const string PhNotify = "publichealth.notify";
    /// <summary>Infection prevention and control: organisms, isolation, outbreaks, contact tracing.</summary>
    public const string PhInfection = "publichealth.infection";
    /// <summary>Record immunisations.</summary>
    public const string PhImmunise = "publichealth.immunise";
    /// <summary>Condition and vaccine lists, register files, settings.</summary>
    public const string PhManage = "publichealth.manage";

    // DICOM services (0.67.0)
    /// <summary>See the DICOM node, registered nodes, activity and performed steps.</summary>
    public const string DcmView = "dicom.view";
    /// <summary>Echo, send studies to, query and retrieve from other nodes; structured reports; de-identified copies.</summary>
    public const string DcmUse = "dicom.use";
    /// <summary>Node settings (AE title, port, TLS, DICOMweb) and the registered nodes.</summary>
    public const string DcmManage = "dicom.manage";

    // Security people-proofing, service and adoption (0.79.0)
    /// <summary>Do the security lessons and report something suspicious (everyone).</summary>
    public const string AwLearn = "awareness.learn";
    /// <summary>Practice phishing, reports, unusual-activity alerts and everyone's progress.</summary>
    public const string AwManage = "awareness.manage";
    /// <summary>Do training courses (everyone).</summary>
    public const string LmsLearn = "training.learn";
    /// <summary>Write courses and see who is overdue.</summary>
    public const string LmsManage = "training.manage";
    /// <summary>Raise helpdesk tickets and follow your own (everyone).</summary>
    public const string HdRaise = "helpdesk.raise";
    /// <summary>Work on everyone's tickets (support team).</summary>
    public const string HdWork = "helpdesk.work";
    /// <summary>Check, import and undo data migration batches.</summary>
    public const string MigRun = "migration.run";
    /// <summary>Download journals and time sheets for the finance, HR or payroll system.</summary>
    public const string ErpExport = "erp.export";
    /// <summary>Set the finance system and account codes.</summary>
    public const string ErpManage = "erp.manage";

    // Equity, funding and workplace (0.82.0)
    /// <summary>Check and record a patient's eligibility for publicly funded care.</summary>
    public const string EligCheck = "eligibility.check";
    /// <summary>Non-resident accounts: insurer guarantees, deposits, invoices and payments.</summary>
    public const string EligManage = "eligibility.manage";
    /// <summary>See whānau contacts, iwi and ethnicity details.</summary>
    public const string EqView = "equity.view";
    /// <summary>Record whānau contacts, iwi and confirm ethnicity with the patient.</summary>
    public const string EqEdit = "equity.edit";
    /// <summary>Equity reports and the ethnicity data quality list.</summary>
    public const string EqReport = "equity.report";
    /// <summary>Australian billing: health fund terminal claims.</summary>
    public const string AubClaim = "aubilling.claim";
    /// <summary>Australian billing: record Prescribed List items used in theatre.</summary>
    public const string AubRecord = "aubilling.record";
    /// <summary>Australian billing: PBS dispensing.</summary>
    public const string AubPbs = "aubilling.pbs";
    /// <summary>Australian billing: Prescribed List, PBS amounts and terminal file imports.</summary>
    public const string AubManage = "aubilling.manage";
    /// <summary>Do ward audits (hand hygiene, charts, environment).</summary>
    public const string WaAudit = "wardaudits.audit";
    /// <summary>Ward audit results across wards, actions and the hand hygiene export.</summary>
    public const string WaManage = "wardaudits.manage";
    /// <summary>Sign visitors in and out.</summary>
    public const string VisDesk = "visitors.desk";
    /// <summary>Visiting rules, outbreak limits and the contact tracing list.</summary>
    public const string VisManage = "visitors.manage";
    /// <summary>See your own staff health record and report your own exposure.</summary>
    public const string ShSelf = "staffhealth.self";
    /// <summary>Occupational health: every staff member's vaccinations, exposures and fit tests.</summary>
    public const string ShManage = "staffhealth.manage";

    // Clinical safety (0.84.0)
    /// <summary>See a patient's home medicines and reconciliations.</summary>
    public const string MrecView = "medrec.view";
    /// <summary>Record home medicines and complete admission and discharge reconciliation.</summary>
    public const string MrecWrite = "medrec.write";
    /// <summary>Home medicine files and the reconciliation report.</summary>
    public const string MrecManage = "medrec.manage";
    /// <summary>Ask family violence and child protection screening questions and record the answer.</summary>
    public const string SgScreen = "safeguarding.screen";
    /// <summary>Read the private notes of safeguarding screens (safeguarding lead, social work).</summary>
    public const string SgView = "safeguarding.view";
    /// <summary>Start, check, end and debrief restraint and seclusion events.</summary>
    public const string SgRestraint = "safeguarding.restraint";
    /// <summary>Safeguarding settings and reports (counts only).</summary>
    public const string SgManage = "safeguarding.manage";
    /// <summary>See clinical photos and wounds.</summary>
    public const string CphView = "clinicalphotos.view";
    /// <summary>Take clinical photos and record wounds.</summary>
    public const string CphTake = "clinicalphotos.take";
    /// <summary>Withdraw a clinical photo (wrong patient, consent withdrawn).</summary>
    public const string CphManage = "clinicalphotos.manage";
    /// <summary>Theatre utilisation reports and suggested list order.</summary>
    public const string TuView = "theatreutil.view";
    /// <summary>Record theatre delays.</summary>
    public const string TuRecord = "theatreutil.record";
    /// <summary>Apply a list order and change utilisation settings.</summary>
    public const string TuManage = "theatreutil.manage";

    // Aged care and rehabilitation (0.91.0)
    /// <summary>See residents, assessments, care plans and what is due.</summary>
    public const string AgeView = "agedcare.view";
    /// <summary>Add residents, record assessments and changes, and draft care plans.</summary>
    public const string AgeWrite = "agedcare.write";
    /// <summary>Sign and review care plans (registered nurses).</summary>
    public const string AgeSign = "agedcare.sign";
    /// <summary>Change how often things are due and bring in interRAI results files.</summary>
    public const string AgeManage = "agedcare.manage";
    /// <summary>See rehab episodes, goals and progress.</summary>
    public const string RehView = "rehab.view";
    /// <summary>Run rehab episodes: goals, scores, therapy, measures and team meetings.</summary>
    public const string RehWrite = "rehab.write";
    /// <summary>See and export the rehab outcomes report.</summary>
    public const string RehManage = "rehab.manage";

    // Research 1 (0.88.0)
    /// <summary>See research studies, approvals, participants and the participant banner.</summary>
    public const string StdView = "studies.view";
    /// <summary>Find eligible patients, screen, consent, enrol, re-consent and withdraw participants.</summary>
    public const string StdEnrol = "studies.enrol";
    /// <summary>Add and change studies, approvals and publications; the Māori data sovereignty report.</summary>
    public const string StdManage = "studies.manage";
    /// <summary>Record study visits and see who pays for study items.</summary>
    public const string StvRecord = "studyvisits.record";
    /// <summary>Set the protocol visit schedule and see the billing split.</summary>
    public const string StvManage = "studyvisits.manage";

    // Research 2 (0.89.0)
    /// <summary>See adverse events in research participants and their report clocks.</summary>
    public const string TsafView = "trialsafety.view";
    /// <summary>Record an adverse event and its outcome.</summary>
    public const string TsafRecord = "trialsafety.record";
    /// <summary>Record reports sent to the sponsor, regulator and ethics committee.</summary>
    public const string TsafReport = "trialsafety.report";
    /// <summary>See trial kits and accountability.</summary>
    public const string TmedView = "trialmeds.view";
    /// <summary>Dispense a trial kit to a participant and take returns.</summary>
    public const string TmedDispense = "trialmeds.dispense";
    /// <summary>Receive, quarantine, release and destroy trial kits.</summary>
    public const string TmedManage = "trialmeds.manage";
    /// <summary>Emergency unblinding of a kit (audited).</summary>
    public const string TmedUnblind = "trialmeds.unblind";
    /// <summary>See research samples and where they are.</summary>
    public const string BioView = "biobank.view";
    /// <summary>Collect and store research samples.</summary>
    public const string BioCollect = "biobank.collect";
    /// <summary>Move, ship, use and destroy samples; run the consent check.</summary>
    public const string BioManage = "biobank.manage";
    /// <summary>See study budgets, actuals and sponsor invoices.</summary>
    public const string RfinView = "researchfinance.view";
    /// <summary>Change budgets and make sponsor invoices.</summary>
    public const string RfinManage = "researchfinance.manage";
    /// <summary>Make sponsor exports (REDCap, CDISC ODM).</summary>
    public const string RdatExport = "researchdata.export";
    /// <summary>Outside study monitor: see only the studies granted, until the grant ends.</summary>
    public const string RdatMonitor = "researchdata.monitor";
    /// <summary>Ask for and use trusted research environment projects (counts only).</summary>
    public const string RdatAnalyse = "researchdata.analyse";
    /// <summary>Grant monitor access, approve research projects and make OMOP exports.</summary>
    public const string RdatManage = "researchdata.manage";

    // AI and devices (0.83.0)
    /// <summary>Ask the AI assistant to summarise a record, answer a question or draft a note or orders.</summary>
    public const string AiaUse = "aiassist.use";
    /// <summary>AI assistant engine settings and the usage report.</summary>
    public const string AiaManage = "aiassist.manage";
    /// <summary>Order infusions for smart pumps.</summary>
    public const string PumpOrder = "pumps.order";
    /// <summary>Send infusion orders to pumps, see pump events and stop infusions.</summary>
    public const string PumpRun = "pumps.run";
    /// <summary>The pump drug library, the pump list and pump event files.</summary>
    public const string PumpManage = "pumps.manage";
    /// <summary>Receive and answer alarms sent to you or your role.</summary>
    public const string AlmMine = "alarms.mine";
    /// <summary>The ward alarm board and alarm reports.</summary>
    public const string AlmBoard = "alarms.board";
    /// <summary>Alarm routing rules and alarm files.</summary>
    public const string AlmManage = "alarms.manage";
    /// <summary>Record cabinet removals, returns, waste and counts.</summary>
    public const string AdcUse = "cabinets.use";
    /// <summary>Cabinets, pockets, refills, cabinet files and review of overrides and discrepancies.</summary>
    public const string AdcManage = "cabinets.manage";

    // Patient engagement (0.81.0)
    /// <summary>Send forms and documents for e-signature, and witness signing in person.</summary>
    public const string EsgSend = "esign.send";
    /// <summary>Cancel signing requests and see every request.</summary>
    public const string EsgManage = "esign.manage";
    /// <summary>Contact centre: log calls, answer web chat.</summary>
    public const string CcWork = "contact.work";
    /// <summary>Contact centre: reminder campaigns and call figures.</summary>
    public const string CcManage = "contact.manage";
    /// <summary>See who can act for a patient in the portal.</summary>
    public const string PrxView = "proxy.view";
    /// <summary>Give, renew and stop portal access for a parent, carer or attorney.</summary>
    public const string PrxManage = "proxy.manage";
    /// <summary>See medical certificates.</summary>
    public const string McView = "medcerts.view";
    /// <summary>Issue and void medical certificates and sick notes.</summary>
    public const string McIssue = "medcerts.issue";
    /// <summary>Log record requests, choose documents and redact pages.</summary>
    public const string RrWork = "recordreq.work";
    /// <summary>Second-person check and release of record requests.</summary>
    public const string RrRelease = "recordreq.release";

    // Blood tests and booking (0.80.0)
    /// <summary>Make, print and send lab requests and standing orders; print tube labels.</summary>
    public const string LreqRequest = "labrequests.request";
    /// <summary>Release results for patients to see in the portal; send and print result copies.</summary>
    public const string LreqRelease = "labrequests.release";
    /// <summary>Set up laboratories, request sheets and lab request settings.</summary>
    public const string LreqManage = "labrequests.manage";
    /// <summary>Work the short-notice list and see online bookings.</summary>
    public const string SbkBook = "selfbook.book";
    /// <summary>Open clinics for online booking and switch online booking on or off.</summary>
    public const string SbkManage = "selfbook.manage";
    /// <summary>Specialists' rooms: book free clinic times online for their patients.</summary>
    public const string SbkRooms = "selfbook.rooms";

    // Quality and costing (0.77.0)
    /// <summary>See data quality scores.</summary>
    public const string DqView = "dataquality.view";
    /// <summary>Run data quality checks and see the records to fix.</summary>
    public const string DqManage = "dataquality.manage";
    /// <summary>See benchmark comparisons.</summary>
    public const string BenchView = "benchmarking.view";
    /// <summary>Load and delete peer figures.</summary>
    public const string BenchManage = "benchmarking.manage";
    /// <summary>See patient-level costs.</summary>
    public const string CostView = "costing.view";
    /// <summary>Set cost rates and run costing.</summary>
    public const string CostManage = "costing.manage";
    /// <summary>See registry cases.</summary>
    public const string RegView = "registries.view";
    /// <summary>Find cases and answer registry questions.</summary>
    public const string RegRecord = "registries.record";
    /// <summary>Send registry batches and download them.</summary>
    public const string RegSend = "registries.send";
    /// <summary>See overdue lists, risk and social needs.</summary>
    public const string PopView = "pophealth.view";
    /// <summary>Set up screening and follow-up programmes.</summary>
    public const string PopManage = "pophealth.manage";
    /// <summary>Record social needs and work outreach lists (make lists, record contact, download).</summary>
    public const string PopOutreach = "pophealth.outreach";

    // Reporting platform (0.76.0)
    /// <summary>Build, run, save and export reports.</summary>
    public const string RptUse = "reports.use";
    /// <summary>See names, numbers and dates of birth in reports.</summary>
    public const string RptIdentifiable = "reports.identifiable";
    /// <summary>Change or delete anyone's reports; see the report run log.</summary>
    public const string RptManage = "reports.manage";
    /// <summary>See the warehouse facts and BI connection files.</summary>
    public const string DwView = "warehouse.view";
    /// <summary>Load the warehouse and set the nightly load.</summary>
    public const string DwManage = "warehouse.manage";
    /// <summary>See the data catalogue.</summary>
    public const string GovView = "governance.view";
    /// <summary>Ask for access to restricted datasets.</summary>
    public const string GovRequest = "governance.request";
    /// <summary>Edit the catalogue and decide access requests.</summary>
    public const string GovManage = "governance.manage";
    /// <summary>See government returns.</summary>
    public const string RetView = "returns.view";
    /// <summary>Build, check and download government returns.</summary>
    public const string RetPrepare = "returns.prepare";
    /// <summary>Record that a return was sent.</summary>
    public const string RetSubmit = "returns.submit";

    // Interoperability (0.75.0)
    /// <summary>See record exchange shares, opt-outs and received summaries.</summary>
    public const string XchgView = "exchange.view";
    /// <summary>Make and send a patient summary to the national exchange; record opt-outs.</summary>
    public const string XchgShare = "exchange.share";
    /// <summary>Take in summaries from other providers and review them.</summary>
    public const string XchgReceive = "exchange.receive";
    /// <summary>Exchange network and endpoint settings.</summary>
    public const string XchgManage = "exchange.manage";
    /// <summary>Look up, search, check and translate codes.</summary>
    public const string TermView = "terminology.view";
    /// <summary>Code systems, loading releases, value sets and maps.</summary>
    public const string TermManage = "terminology.manage";
    /// <summary>See openEHR ids and compositions.</summary>
    public const string EhrView = "openehr.view";
    /// <summary>Make and send openEHR compositions.</summary>
    public const string EhrCompose = "openehr.compose";
    /// <summary>openEHR repository settings.</summary>
    public const string EhrManage = "openehr.manage";

    // Flow, community and care (0.74.0)
    /// <summary>See the patient flow command centre and escalation history.</summary>
    public const string FlowView = "flow.view";
    /// <summary>Set the hospital's escalation level and actions.</summary>
    public const string FlowManage = "flow.manage";
    /// <summary>See home care and virtual ward patients, visits and readings.</summary>
    public const string CommView = "community.view";
    /// <summary>Enrol patients, plan and record visits and calls, enter home readings.</summary>
    public const string CommWrite = "community.write";
    /// <summary>See advance care plans, resuscitation decisions, deaths and donation referrals.</summary>
    public const string EolView = "endoflife.view";
    /// <summary>Record advance care plans, resuscitation decisions, deaths and donation referrals.</summary>
    public const string EolWrite = "endoflife.write";
    /// <summary>Mortuary register: in, certified, released.</summary>
    public const string EolMortuary = "endoflife.mortuary";
    /// <summary>See chaplaincy requests, volunteers and feedback.</summary>
    public const string PastView = "pastoral.view";
    /// <summary>Ask for a chaplain visit and record compliments and feedback.</summary>
    public const string PastRequest = "pastoral.request";
    /// <summary>Chaplains and volunteer coordinators: record visits, keep the volunteer register and hours.</summary>
    public const string PastManage = "pastoral.manage";

    // Apps and devices (0.73.0)
    /// <summary>Staff app: messages, see the on-call rota, send and acknowledge pages.</summary>
    public const string StaffAppUse = "staffapp.use";
    /// <summary>Keep the on-call rota and see all pages (switchboard).</summary>
    public const string StaffAppRota = "staffapp.rota";
    /// <summary>Patient kiosk device: check-in only.</summary>
    public const string KioskUse = "kiosk.use";
    /// <summary>Kiosk places and directions, today's check-ins and interpreter bookings.</summary>
    public const string KioskManage = "kiosk.manage";
    /// <summary>See nurse calls, where tagged people and equipment are, and wearable readings.</summary>
    public const string NcView = "nursecall.view";
    /// <summary>Answer nurse calls and record readings.</summary>
    public const string NcAnswer = "nursecall.answer";
    /// <summary>Register location tags and import events.</summary>
    public const string NcManage = "nursecall.manage";
    /// <summary>Send events from nurse call, location and wearable systems (interfaces).</summary>
    public const string NcFeed = "nursecall.feed";

    // Surgical and clinic packs (0.72.0)
    /// <summary>See specialty pack forms and records.</summary>
    public const string PacksView = "packs.view";
    /// <summary>Fill in specialty pack forms.</summary>
    public const string PacksRecord = "packs.record";
    /// <summary>Turn specialty packs on or off.</summary>
    public const string PacksManage = "packs.manage";

    // Medical specialties 2 (0.71.0)
    /// <summary>See dialysis patients and sessions.</summary>
    public const string RenView = "renal.view";
    /// <summary>Set up dialysis patients and record sessions.</summary>
    public const string RenWrite = "renal.write";
    /// <summary>See blood groups, stock and transfusions.</summary>
    public const string BbView = "bloodbank.view";
    /// <summary>Blood bank laboratory: group and screen, receive, issue and discard units.</summary>
    public const string BbLab = "bloodbank.lab";
    /// <summary>Give blood: bedside check, observations, finish or stop.</summary>
    public const string BbTransfuse = "bloodbank.transfuse";
    /// <summary>See cardiac tests, procedures, devices and scores.</summary>
    public const string CardView = "cardiology.view";
    /// <summary>Record cardiac tests, procedures, devices and scores.</summary>
    public const string CardWrite = "cardiology.write";
    /// <summary>See general medicine scores.</summary>
    public const string MedView = "medicine.view";
    /// <summary>Work out and save general medicine scores.</summary>
    public const string MedScore = "medicine.score";

    // Medical specialties 1 (0.70.0)
    /// <summary>See pregnancies, antenatal visits and births.</summary>
    public const string MatView = "maternity.view";
    /// <summary>Book pregnancies, record antenatal visits and births.</summary>
    public const string MatWrite = "maternity.write";
    /// <summary>See the intensive care board and stays.</summary>
    public const string IcuView = "icu.view";
    /// <summary>Admit to and discharge from ICU; record SOFA scores and fluids.</summary>
    public const string IcuWrite = "icu.write";
    /// <summary>See chemotherapy plans, cycles and MDT meetings.</summary>
    public const string OncView = "oncology.view";
    /// <summary>Start and approve chemotherapy plans; record MDT outcomes.</summary>
    public const string OncPrescribe = "oncology.prescribe";
    /// <summary>Record cycles given, delayed or reduced, with toxicity.</summary>
    public const string OncGive = "oncology.give";
    /// <summary>The regimen library.</summary>
    public const string OncManage = "oncology.manage";
    /// <summary>See mental health episodes, risk, HoNOS and leave.</summary>
    public const string MhView = "mentalhealth.view";
    /// <summary>Open episodes, record risk, HoNOS, observation level and leave.</summary>
    public const string MhWrite = "mentalhealth.write";

    // Orders and decision support (0.69.0)
    /// <summary>See orders, order sets, pathways, assessments and alerts.</summary>
    public const string OrdView = "orders.view";
    /// <summary>Place and finish orders; put patients on pathways and record steps.</summary>
    public const string OrdOrder = "orders.order";
    /// <summary>Do risk assessments (VTE, falls, sepsis, readmission) and acknowledge alerts.</summary>
    public const string OrdAssess = "orders.assess";
    /// <summary>Order sets, pathways and decision-support settings.</summary>
    public const string OrdManage = "orders.manage";

    // Security and access (0.86.0, base system)
    /// <summary>See sign-in options, smart cards and badges, privileged accounts and access reviews (Administration › Security and access).</summary>
    public const string AccessView = "access.view";
    /// <summary>Decide in access reviews: keep, remove roles or deactivate.</summary>
    public const string AccessReview = "access.review";
    /// <summary>Turn sign-in options on, register cards and badges, start/close reviews, auto-lock, user sync token, encryption key rotation.</summary>
    public const string AccessManage = "access.manage";

    // Resilience (0.85.0, base system)
    /// <summary>See the recovery order, recoveries, drills, web servers and monitoring (Administration › Resilience).</summary>
    public const string ResilienceView = "resilience.view";
    /// <summary>Run a recovery: start it, mark systems down/restoring/restored, recovery mode, notes, record drills.</summary>
    public const string ResilienceRecover = "resilience.recover";
    /// <summary>Choose the recovery order, targets and fallbacks; drain web servers; monitoring token and alert rules.</summary>
    public const string ResilienceManage = "resilience.manage";

    // Multi-hospital (0.68.0)
    /// <summary>See every hospital's lists when lists are separated by hospital (Administration › Hospitals).</summary>
    public const string HospitalsAllSites = "hospitals.allsites";

    // Records and continuity (0.66.0)
    /// <summary>See downtime and list paper records to enter afterwards.</summary>
    public const string RecView = "records.view";
    /// <summary>Scanning inbox and cover sheets.</summary>
    public const string RecScan = "records.scan";
    /// <summary>Declare and end downtime; download a downtime pack.</summary>
    public const string RecDowntime = "records.downtime";
    /// <summary>Retention review: keep, archive, ask for destruction, destruction register.</summary>
    public const string RecRetention = "records.retention";
    /// <summary>Settings, retention rules, approving destruction (a second person), pack password.</summary>
    public const string RecManage = "records.manage";

    // Supply and support services (0.65.0)
    public const string SvcView = "services.view";
    /// <summary>Ask for porters, cleaning, supplies, diets and patient transport; record ambulance arrivals.</summary>
    public const string SvcRequest = "services.request";
    /// <summary>Porters, cleaners, store and kitchen staff: take, start and finish jobs; pick and deliver requisitions.</summary>
    public const string SvcWork = "services.work";
    /// <summary>Stores, items, par levels and targets.</summary>
    public const string SvcManage = "services.manage";

    /// <summary>Policy name allowing ANY of the given permissions (0.12.4), e.g. forms listed for staff who send OR triage them. Registered in <see cref="AnyOfPolicies"/>.</summary>
    public static string AnyOf(params string[] permissions) => string.Join('|', permissions);

    /// <summary>Every "any of" policy used by an endpoint; each part must be a real permission (checked by the endpoint security test).</summary>
    public static readonly IReadOnlyList<string> AnyOfPolicies = [PolicyAny, AccrAny, AgeAny, AgeWriteAny, RehAny, RehWriteAny, TsafAny, TsafWrite, TmedAny, TmedWork, BioAny, BioWork, RfinAny, RdatAny, StdAny, StdEnrolAny, StvAny, StvWhoPays, AccessAny, AccessReviewAny, ResilienceAny, ResilienceRecoverAny, MrecAny, SgAny, RestraintAny, CphAny, TuAny, AiaAny, PumpAny, AlmAny, AdcAny, EligAny, EqAny, AubAny, WaAny, VisAny, ShAny, EsgAny, CcAny, PrxAny, McAny, RrAny, LreqAny, SbkAny, SbkAll, AnyOf(ErpExport, ErpManage), AnyOf(HdRaise, HdWork), AnyOf(PopView, PopManage, PopOutreach), AnyOf(DqView, DqManage), AnyOf(BenchView, BenchManage), AnyOf(CostView, CostManage), AnyOf(RegView, RegRecord, RegSend), AnyOf(RptUse, RptManage), AnyOf(DwView, DwManage), AnyOf(GovView, GovRequest, GovManage), AnyOf(GovRequest, GovManage), AnyOf(RetView, RetPrepare, RetSubmit), AnyOf(XchgView, XchgShare, XchgReceive, XchgManage), AnyOf(TermView, TermManage), AnyOf(EhrView, EhrCompose, EhrManage), AnyOf(FlowView, FlowManage), AnyOf(CommView, CommWrite), AnyOf(EolView, EolWrite), AnyOf(EolWrite, EolMortuary), AnyOf(EolView, EolWrite, EolMortuary), AnyOf(PastView, PastRequest, PastManage), AnyOf(PastRequest, PastManage), AnyOf(StaffAppUse, StaffAppRota), AnyOf(NcView, NcAnswer, NcManage), AnyOf(NcFeed, NcManage), AnyOf(PacksView, PacksRecord, PacksManage), AnyOf(RenView, RenWrite), AnyOf(BbView, BbLab, BbTransfuse), AnyOf(CardView, CardWrite), AnyOf(MedView, MedScore), AnyOf(MatView, MatWrite), AnyOf(IcuView, IcuWrite), AnyOf(OncView, OncPrescribe, OncGive, OncManage), AnyOf(MhView, MhWrite), AnyOf(OrdView, OrdOrder, OrdAssess, OrdManage), AnyOf(OrdOrder, OrdAssess), AnyOf(DcmView, DcmUse, DcmManage), AnyOf(DcmUse, DcmManage), AnyOf(RecView, RecScan, RecDowntime, RecRetention, RecManage), AnyOf(RecScan, RecManage), AnyOf(RecDowntime, RecManage), AnyOf(RecRetention, RecManage), AnyOf(SvcView, SvcRequest, SvcWork, SvcManage), AnyOf(SvcRequest, SvcWork, SvcManage), AnyOf(SvcWork, SvcManage), AnyOf(SvcRequest, SvcManage), AnyOf(PhView, PhNotify, PhInfection, PhImmunise, PhManage), AnyOf(PhNotify, PhManage), AnyOf(PhInfection, PhManage), AnyOf(PhImmunise, PhManage), AnyOf(AnalyticsView, AnalyticsManage), AnyOf(EmpiView, EmpiLink, EmpiManage), AnyOf(EmpiLink, EmpiManage), AnyOf(DrgView, DrgGroup, DrgManage), AnyOf(DrgGroup, DrgManage), AnyOf(FormsSend, FormsTriage), AnyOf(ScribeUse, ScribeApprove, ScribeManage), AnyOf(DevicesUse, DevicesManage), AnyOf(QualityView, QualityManage), AnyOf(CodingCode, CodingSubmit, CodingManage), AnyOf(EstimatesBuild, EstimatesManage), AnyOf(TriageView, TriageAssess, TriageReview, TriageRules), AnyOf(FollowUpView, FollowUpRecord, FollowUpPlans, FollowUpSsi, FollowUpReport), AnyOf(RemindersView, LettersView), AnyOf(ResearchBuild, ResearchApprove), AnyOf(FormsDesign, FormsFill, FormsApprove), AnyOf(FormsDesign, FormsApprove), AnyOf(ClaimsView, ClaimsManage, ClaimsAdmin), AnyOf(ClaimsManage, PaymentsTake), AnyOf(ClaimsManage, ClaimsAdmin), AnyOf(ClaimsManage, PaymentsTake, ClaimsAdmin), AnyOf(IdentityLookup, LettersTemplates), MedicinesAny, AnyOf(MedicinesRules, MedicinesApprove), AnyOf(ConsentView, ConsentManage, ConsentConfirm, ConsentSheets, ConsentApprove), AnyOf(ConsentSheets, ConsentApprove), AnyOf(OnlinePayView, OnlinePayManage, OnlinePaySettings), AnyOf(RxView, RxPrescribe, RxManage), AnyOf(ImagingView, ImagingImport, ImagingManage), AnyOf(ImagingView, ImagingImport), AnyOf(NursingView, NursingWrite, NursingManage), AnyOf(NursingStaff, NursingManage), AnyOf(NursingView, NursingStaff, NursingManage), AnyOf(NursingCareTeam, NursingView, NursingManage), AnyOf(NursingView, NursingStaff, NursingManage, NursingCareTeam), AnyOf(EdView, EdArrive, EdWrite, EdManage), AnyOf(EdArrive, EdWrite), AnyOf(BedsView, BedsRequest, BedsWrite, BedsManage), AnyOf(BedsRequest, BedsWrite), AnyOf(OpdView, OpdBook, OpdClinical, OpdManage), AnyOf(OpdBook, OpdManage), AnyOf(OpdBook, OpdClinical, OpdManage), AnyOf(PharmView, PharmRequest, PharmDispense, PharmCheck, PharmManage), AnyOf(PharmDispense, PharmManage), AnyOf(PharmDispense, PharmCheck, PharmManage), AnyOf(PharmRequest, PharmDispense, PharmCheck, PharmManage), AnyOf(RisView, RisRequest, RisBook, RisPerform, RisReport, RisManage), AnyOf(RisRequest, RisBook, RisReport, RisManage), AnyOf(RisBook, RisManage), AnyOf(RisBook, RisPerform, RisManage), AnyOf(RisRequest, RisBook, RisManage), AnyOf(LisView, LisRequest, LisCollect, LisTest, LisAuthorise, LisManage), AnyOf(LisTest, LisAuthorise), AnyOf(LisRequest, LisCollect, LisTest), AnyOf(LisTest, LisAuthorise, LisManage), AnyOf(RcmView, RcmCharge, RcmClaim, RcmManage), AnyOf(RcmCharge, RcmClaim)];
    /// <summary>Claims, approvals and remittances can be read by anyone with a claims permission.</summary>
    public static string ClaimsAny => AnyOf(ClaimsView, ClaimsManage, ClaimsAdmin);
    /// <summary>Scribe templates and dictionary can be read by clinicians, approvers and scribe administrators.</summary>
    public static string ScribeAny => AnyOf(ScribeUse, ScribeApprove, ScribeManage);
    /// <summary>Monitor status and the anaesthetic record can be read by clinicians using devices and by device administrators.</summary>
    public static string DevicesAny => AnyOf(DevicesUse, DevicesManage);
    public static string QualityAny => AnyOf(QualityView, QualityManage);
    /// <summary>People who may see policies that are not published to all staff: drafts, old versions and managers-only documents.</summary>
    public static string PolicyAny => AnyOf(QualityView, QualityManage, PolicyApprove);
    public static string AccrAny => AnyOf(AccrView, AccrManage);
    /// <summary>The coding queue, code search and advice can be read by coders, by staff who submit files and by coding administrators.</summary>
    public static string CodingAny => AnyOf(CodingCode, CodingSubmit, CodingManage);
    /// <summary>Estimates and the price list can be read by staff who build estimates and by estimates administrators.</summary>
    public static string EstimatesAny => AnyOf(EstimatesBuild, EstimatesManage);
    /// <summary>Triage results can be read by anyone who views, assesses, reviews or manages triage rules.</summary>
    public static string TriageAny => AnyOf(TriageView, TriageAssess, TriageReview, TriageRules);
    /// <summary>Follow-up worklists can be read by anyone with a follow-up permission.</summary>
    /// <summary>Consents and sheets can be read by anyone with a consent permission.</summary>
    public static string ConsentAny => AnyOf(ConsentView, ConsentManage, ConsentConfirm, ConsentSheets, ConsentApprove);
    public static string ConsentSheetsAny => AnyOf(ConsentSheets, ConsentApprove);
    public static string OnlinePayAny => AnyOf(OnlinePayView, OnlinePayManage, OnlinePaySettings);
    /// <summary>Studies and requests can be read by anyone with an imaging permission.</summary>
    public static string ImagingAny => AnyOf(ImagingView, ImagingImport, ImagingManage);
    /// <summary>The pictures themselves: clinicians who view and staff who file them (not the settings-only administrator).</summary>
    public static string ImagingSee => AnyOf(ImagingView, ImagingImport);
    public static string RxAny => AnyOf(RxView, RxPrescribe, RxManage);
    /// <summary>The day's staffing, handover, kitchen sheet, pathways and loans can be read by anyone with a ward permission.</summary>
    public static string NursingAny => AnyOf(NursingView, NursingWrite, NursingManage);
    /// <summary>Staff records and record types: staff record keepers and nursing administrators.</summary>
    public static string NursingStaffAny => AnyOf(NursingStaff, NursingManage);
    /// <summary>The roster-and-skills side (staffing day, skills on shift, reports) is also for roster managers who keep staff records.</summary>
    public static string NursingWorkforce => AnyOf(NursingView, NursingStaff, NursingManage);
    /// <summary>See the allied health and specialist nurse registers.</summary>
    public static string NursingCareAny => AnyOf(NursingCareTeam, NursingView, NursingManage);
    /// <summary>Anyone who uses Ward &amp; nursing (meta lists, campus list).</summary>
    public static string NursingAnyUse => AnyOf(NursingView, NursingStaff, NursingManage, NursingCareTeam);
    public static string FollowUpAny => AnyOf(FollowUpView, FollowUpRecord, FollowUpPlans, FollowUpSsi, FollowUpReport);
    /// <summary>The medicines list and the rules can be read by anyone with a medicines permission.</summary>
    public static string MedicinesAny => AnyOf(MedicinesView, MedicinesCatalogue, MedicinesRules, MedicinesApprove, MedicinesReactions);
    /// <summary>The check report is for rule editors and approvers.</summary>
    public static string MedicinesGovern => AnyOf(MedicinesRules, MedicinesApprove);
    /// <summary>Anyone who uses the ED board.</summary>
    public static string EdAny => AnyOf(EdView, EdArrive, EdWrite, EdManage);
    /// <summary>Anyone who uses the bed board.</summary>
    public static string BedsAny => AnyOf(BedsView, BedsRequest, BedsWrite, BedsManage);
    /// <summary>Anyone who uses outpatient clinics.</summary>
    public static string OpdAny => AnyOf(OpdView, OpdBook, OpdClinical, OpdManage);
    public static string PharmAny => AnyOf(PharmView, PharmRequest, PharmDispense, PharmCheck, PharmManage);
    public static string RisAny => AnyOf(RisView, RisRequest, RisBook, RisPerform, RisReport, RisManage);
    public static string RcmAny => AnyOf(RcmView, RcmCharge, RcmClaim, RcmManage);
    public static string DrgAny => AnyOf(DrgView, DrgGroup, DrgManage);
    public static string EmpiAny => AnyOf(EmpiView, EmpiLink, EmpiManage);
    public static string AnalyticsAny => AnyOf(AnalyticsView, AnalyticsManage);
    public static string RecAny => AnyOf(RecView, RecScan, RecDowntime, RecRetention, RecManage);
    public static string DcmAny => AnyOf(DcmView, DcmUse, DcmManage);
    public static string OrdAny => AnyOf(OrdView, OrdOrder, OrdAssess, OrdManage);
    public static string MatAny => AnyOf(MatView, MatWrite);
    public static string IcuAny => AnyOf(IcuView, IcuWrite);
    public static string OncAny => AnyOf(OncView, OncPrescribe, OncGive, OncManage);
    public static string MhAny => AnyOf(MhView, MhWrite);
    public static string DqAny => AnyOf(DqView, DqManage);
    public static string BenchAny => AnyOf(BenchView, BenchManage);
    public static string CostAny => AnyOf(CostView, CostManage);
    public static string RegAny => AnyOf(RegView, RegRecord, RegSend);
    public static string PopAny => AnyOf(PopView, PopManage, PopOutreach);
    public static string RptAny => AnyOf(RptUse, RptManage);
    public static string DwAny => AnyOf(DwView, DwManage);
    public static string GovAny => AnyOf(GovView, GovRequest, GovManage);
    public static string GovRequestAny => AnyOf(GovRequest, GovManage);
    public static string RetAny => AnyOf(RetView, RetPrepare, RetSubmit);
    public static string XchgAny => AnyOf(XchgView, XchgShare, XchgReceive, XchgManage);
    public static string TermAny => AnyOf(TermView, TermManage);
    public static string EhrAny => AnyOf(EhrView, EhrCompose, EhrManage);
    public static string FlowAny => AnyOf(FlowView, FlowManage);
    public static string CommAny => AnyOf(CommView, CommWrite);
    public static string EolAny => AnyOf(EolView, EolWrite, EolMortuary);
    public static string PastAny => AnyOf(PastView, PastRequest, PastManage);
    public static string StaffAppAny => AnyOf(StaffAppUse, StaffAppRota);
    public static string NcAny => AnyOf(NcView, NcAnswer, NcManage);
    public static string PacksAny => AnyOf(PacksView, PacksRecord, PacksManage);
    public static string RenAny => AnyOf(RenView, RenWrite);
    public static string BbAny => AnyOf(BbView, BbLab, BbTransfuse);
    public static string CardAny => AnyOf(CardView, CardWrite);
    public static string MedAny => AnyOf(MedView, MedScore);
    public static string SvcAny => AnyOf(SvcView, SvcRequest, SvcWork, SvcManage);
    public static string PhAny => AnyOf(PhView, PhNotify, PhInfection, PhImmunise, PhManage);
    public static string AccessAny => AnyOf(AccessView, AccessReview, AccessManage);
    public static string AccessReviewAny => AnyOf(AccessReview, AccessManage);
    public static string ResilienceAny => AnyOf(ResilienceView, ResilienceRecover, ResilienceManage);
    public static string ResilienceRecoverAny => AnyOf(ResilienceRecover, ResilienceManage);
    public static string MrecAny => AnyOf(MrecView, MrecWrite, MrecManage);
    public static string SgAny => AnyOf(SgScreen, SgView, SgManage);
    public static string RestraintAny => AnyOf(SgRestraint, SgManage);
    public static string CphAny => AnyOf(CphView, CphTake, CphManage);
    public static string TuAny => AnyOf(TuView, TuRecord, TuManage);
    public static string TsafAny => AnyOf(TsafView, TsafRecord, TsafReport);
    public static string TsafWrite => AnyOf(TsafRecord, TsafReport);
    public static string TmedAny => AnyOf(TmedView, TmedDispense, TmedManage, TmedUnblind);
    public static string TmedWork => AnyOf(TmedDispense, TmedManage);
    public static string BioAny => AnyOf(BioView, BioCollect, BioManage);
    public static string BioWork => AnyOf(BioCollect, BioManage);
    public static string RfinAny => AnyOf(RfinView, RfinManage);
    public static string RdatAny => AnyOf(RdatExport, RdatAnalyse, RdatManage);
    public static string AgeAny => AnyOf(AgeView, AgeWrite, AgeSign, AgeManage);
    public static string AgeWriteAny => AnyOf(AgeWrite, AgeSign);
    public static string RehAny => AnyOf(RehView, RehWrite, RehManage);
    public static string RehWriteAny => AnyOf(RehWrite, RehManage);
    public static string StdAny => AnyOf(StdView, StdEnrol, StdManage);
    public static string StdEnrolAny => AnyOf(StdEnrol, StdManage);
    public static string StvAny => AnyOf(StvRecord, StvManage);
    /// <summary>Who-pays for a patient's study items: study staff and billing.</summary>
    public static string StvWhoPays => AnyOf(StvRecord, StvManage, BillingView);
    public static string AiaAny => AnyOf(AiaUse, AiaManage);
    public static string PumpAny => AnyOf(PumpOrder, PumpRun, PumpManage);
    public static string AlmAny => AnyOf(AlmMine, AlmBoard, AlmManage);
    public static string AdcAny => AnyOf(AdcUse, AdcManage);
    public static string EligAny => AnyOf(EligCheck, EligManage);
    public static string EqAny => AnyOf(EqView, EqEdit, EqReport);
    public static string AubAny => AnyOf(AubClaim, AubRecord, AubPbs, AubManage);
    public static string WaAny => AnyOf(WaAudit, WaManage);
    public static string VisAny => AnyOf(VisDesk, VisManage);
    public static string ShAny => AnyOf(ShSelf, ShManage);
    public static string EsgAny => AnyOf(EsgSend, EsgManage);
    public static string CcAny => AnyOf(CcWork, CcManage);
    public static string PrxAny => AnyOf(PrxView, PrxManage);
    public static string McAny => AnyOf(McView, McIssue);
    public static string RrAny => AnyOf(RrWork, RrRelease);
    public static string LreqAny => AnyOf(LreqRequest, LreqRelease, LreqManage);
    public static string SbkAny => AnyOf(SbkBook, SbkManage);
    public static string SbkAll => AnyOf(SbkBook, SbkManage, SbkRooms);
    public static string LisAny => AnyOf(LisView, LisRequest, LisCollect, LisTest, LisAuthorise, LisManage);

    public static readonly IReadOnlyList<string> All =
    [
        AccessView, AccessReview, AccessManage,
        ResilienceView, ResilienceRecover, ResilienceManage,
        AgeView, AgeWrite, AgeSign, AgeManage, RehView, RehWrite, RehManage,
        StdView, StdEnrol, StdManage, StvRecord, StvManage,
        TsafView, TsafRecord, TsafReport, TmedView, TmedDispense, TmedManage, TmedUnblind, BioView, BioCollect, BioManage, RfinView, RfinManage, RdatExport, RdatMonitor, RdatAnalyse, RdatManage,
        MrecView, MrecWrite, MrecManage, SgScreen, SgView, SgRestraint, SgManage, CphView, CphTake, CphManage, TuView, TuRecord, TuManage,
        AiaUse, AiaManage, PumpOrder, PumpRun, PumpManage, AlmMine, AlmBoard, AlmManage, AdcUse, AdcManage,
        EligCheck, EligManage, EqView, EqEdit, EqReport, AubClaim, AubRecord, AubPbs, AubManage, WaAudit, WaManage, VisDesk, VisManage, ShSelf, ShManage,
        EsgSend, EsgManage, CcWork, CcManage, PrxView, PrxManage, McView, McIssue, RrWork, RrRelease,
        LreqRequest, LreqRelease, LreqManage, SbkBook, SbkManage, SbkRooms,
        AwLearn, AwManage, LmsLearn, LmsManage, HdRaise, HdWork, MigRun, ErpExport, ErpManage,
        DqView, DqManage, BenchView, BenchManage, CostView, CostManage, RegView, RegRecord, RegSend, PopView, PopManage, PopOutreach,
        RptUse, RptIdentifiable, RptManage, DwView, DwManage, GovView, GovRequest, GovManage, RetView, RetPrepare, RetSubmit,
        XchgView, XchgShare, XchgReceive, XchgManage, TermView, TermManage, EhrView, EhrCompose, EhrManage,
        FlowView, FlowManage, CommView, CommWrite, EolView, EolWrite, EolMortuary, PastView, PastRequest, PastManage,
        StaffAppUse, StaffAppRota, KioskUse, KioskManage, NcView, NcAnswer, NcManage, NcFeed, PacksView, PacksRecord, PacksManage, RenView, RenWrite, BbView, BbLab, BbTransfuse, CardView, CardWrite, MedView, MedScore,
        MedicinesReactions, MatView, MatWrite, IcuView, IcuWrite, OncView, OncPrescribe, OncGive, OncManage, MhView, MhWrite,
        PatientView, PatientRegister, PatientEdit, PatientMerge, PatientAlertsManage, BreakGlass, BreakGlassReview,
        AuditView, UsersManage, OrganisationManage, ModulesManage, IntegrationManage, DatabaseMove,
        LabsView, LabsAcknowledge, LabsMatch, TheatreView, TheatreDetails, TheatreBook, TheatreManage, FormsSend, FormsTriage,
        BillingView, BillingManage, BillingFees, RemindersView, RemindersManage, ReferralsView, ReferralsManage, ReferralsTriage, LettersView, LettersWrite, LettersTemplates, RosterView, RosterManage,
        CredentialingView, CredentialingManage, PortalSpecialist, PortalManage, MessagingView,
        AssetsView, AssetsManage, CssdProcess, CssdRelease, StockManage, PurchasingApprove, EmrView, EmrWrite, EmrControlledDrugs,
        EndoView, EndoWrite, EndoSign, EndoManage, ScribeUse, ScribeApprove, ScribeManage, DevicesUse, DevicesManage, QualityReport, QualityView, QualityManage, PolicyApprove, AccrView, AccrManage, CodingCode, CodingSubmit, CodingManage, EstimatesBuild, EstimatesManage, EBookingsSend, EBookingsManage, ConsentView, ConsentManage, ConsentConfirm, ConsentSheets, ConsentApprove, OnlinePayView, OnlinePayManage, OnlinePaySettings, OnlinePayRefund, OnlinePayPlans, TasksWork, RxView, RxPrescribe, RxManage, ImagingView, ImagingImport, ImagingManage, NursingView, NursingWrite, NursingManage, NursingStaff, NursingStaffHealth, NursingCareTeam, TriageView, TriageAssess, TriageReview, TriageRules, TriageApprove, FollowUpView, FollowUpRecord, FollowUpPlans, FollowUpSsi, FollowUpReport, ResearchBuild, ResearchApprove, FormsDesign, FormsApprove, FormsFill, ClaimsView, ClaimsManage, ClaimsAdmin, PaymentsTake, IdentityLookup, MedicinesView, MedicinesCatalogue, MedicinesRules, MedicinesApprove, EdView, EdArrive, EdWrite, EdManage, BedsView, BedsRequest, BedsWrite, BedsManage, OpdView, OpdBook, OpdClinical, OpdManage, PharmView, PharmRequest, PharmDispense, PharmCheck, PharmManage, RisView, RisRequest, RisBook, RisPerform, RisReport, RisManage, LisView, LisRequest, LisCollect, LisTest, LisAuthorise, LisManage, RcmView, RcmCharge, RcmClaim, RcmManage, DrgView, DrgGroup, DrgManage, EmpiView, EmpiLink, EmpiManage, AnalyticsView, AnalyticsManage, PhView, PhNotify, PhInfection, PhImmunise, PhManage, SvcView, SvcRequest, SvcWork, SvcManage, RecView, RecScan, RecDowntime, RecRetention, RecManage, DcmView, DcmUse, DcmManage, HospitalsAllSites, OrdView, OrdOrder, OrdAssess, OrdManage
    ];
}

/// <summary>Default roles created at installation. TDS can adjust role permissions afterwards.</summary>
public static class DefaultRoles
{
    public const string SystemAdministrator = "System Administrator";
    public const string PrivacyOfficer = "Privacy Officer";
    public const string Reception = "Reception / Booking";
    public const string Nurse = "Nurse";
    public const string Anaesthetist = "Anaesthetist";
    public const string Surgeon = "Surgeon / Endoscopist";
    public const string CssdTechnician = "CSSD Technician";
    public const string Finance = "Finance";
    public const string PracticeAssistant = "Practice Assistant (PA)";
    public const string IntegrationAdministrator = "Integration Administrator";
    public const string RosterManager = "Roster Manager";
    public const string SpecialistPortal = "Specialist (portal only)";
    public const string QualityManager = "Quality Manager";
    public const string ClinicalCoder = "Clinical Coder";
    public const string AlliedHealth = "Allied Health Professional";
    /// <summary>0.57.0: pharmacists and pharmacy technicians.</summary>
    public const string Pharmacist = "Pharmacist";
    /// <summary>0.58.0: radiographers (medical imaging technologists).</summary>
    public const string Radiographer = "Radiographer";
    /// <summary>0.58.0: radiologists.</summary>
    public const string Radiologist = "Radiologist";
    /// <summary>0.59.0: medical laboratory scientists and technicians.</summary>
    public const string Scientist = "Laboratory scientist";
    /// <summary>0.65.0: porters, cleaners, store and kitchen staff.</summary>
    public const string SupportServices = "Support services";
    /// <summary>0.40.0: rostered staff and contractors who need the day's lists and their shifts but not patient details.</summary>
    public const string TheatreStaff = "Theatre staff (lists only)";
    /// <summary>0.73.0: a patient kiosk signed in as a device – check-in only.</summary>
    public const string KioskDevice = "Kiosk device";
    /// <summary>0.82.0: occupational health nurse – staff vaccinations, exposures and fit tests, kept apart from managers.</summary>
    public const string OccupationalHealth = "Occupational health";
    /// <summary>0.88.0: research coordinator or research nurse – studies, approvals, consent and study visits.</summary>
    public const string ResearchCoordinator = "Research coordinator";
    /// <summary>0.89.0: an outside study monitor (sponsor or CRO) – sees only the studies granted, until the grant ends.</summary>
    public const string ResearchMonitor = "Research monitor";

    private static readonly string[] Clinical =
        [Permissions.QualityReport, Permissions.PatientView, Permissions.PatientEdit, Permissions.PatientAlertsManage, Permissions.BreakGlass,
         Permissions.LabsView, Permissions.LabsAcknowledge, Permissions.TheatreView, Permissions.TheatreDetails];

    /// <summary>Permissions every role gets (except kiosk devices): tasks, security lessons, training and asking IT for help. Declared before Definitions so it is set first.</summary>
    public static readonly string[] Everyone = [Permissions.ShSelf, Permissions.TasksWork, Permissions.AwLearn, Permissions.LmsLearn, Permissions.HdRaise];

    public static readonly IReadOnlyDictionary<string, (string Description, string[] Permissions)> Definitions = WithTasks(
        new Dictionary<string, (string, string[])>
        {
            [SystemAdministrator] = ("Manages users, organisation set-up and modules. No routine clinical access.",
                [Permissions.AccrView, Permissions.AgeView, Permissions.AgeManage, Permissions.RehView, Permissions.TsafView, Permissions.TmedView, Permissions.BioView, Permissions.RfinView, Permissions.RdatManage, Permissions.StdManage, Permissions.StvManage, Permissions.AccessView, Permissions.AccessReview, Permissions.AccessManage, Permissions.ResilienceView, Permissions.ResilienceRecover, Permissions.ResilienceManage, Permissions.MrecManage, Permissions.SgManage, Permissions.CphManage, Permissions.TuView, Permissions.TuManage, Permissions.AiaManage, Permissions.PumpManage, Permissions.AlmManage, Permissions.AlmBoard, Permissions.AdcManage, Permissions.VisManage, Permissions.EsgManage, Permissions.CcManage, Permissions.PrxView, Permissions.LreqManage, Permissions.SbkManage, Permissions.AwManage, Permissions.LmsManage, Permissions.HdWork, Permissions.MigRun, Permissions.ErpManage, Permissions.ErpExport, Permissions.DqView, Permissions.DqManage, Permissions.BenchView, Permissions.CostView, Permissions.RegView, Permissions.PopView, Permissions.RptUse, Permissions.RptManage, Permissions.DwView, Permissions.DwManage, Permissions.GovView, Permissions.GovRequest, Permissions.RetView, Permissions.XchgView, Permissions.XchgManage, Permissions.TermView, Permissions.TermManage, Permissions.EhrView, Permissions.EhrManage, Permissions.FlowView, Permissions.FlowManage, Permissions.PastView, Permissions.PastManage, Permissions.OncManage, Permissions.OncView, Permissions.OrdManage, Permissions.OrdView, Permissions.UsersManage, Permissions.OrganisationManage, Permissions.HospitalsAllSites, Permissions.ModulesManage, Permissions.RecManage, Permissions.RecDowntime, Permissions.RecScan, Permissions.DcmManage, Permissions.DcmView, Permissions.SvcView, Permissions.SvcManage, Permissions.DatabaseMove, Permissions.RxManage, Permissions.TheatreManage, Permissions.RemindersView, Permissions.RemindersManage,
                 Permissions.LettersTemplates, Permissions.CredentialingView, Permissions.CredentialingManage, Permissions.AssetsView, Permissions.AssetsManage, Permissions.EndoManage, Permissions.ScribeManage, Permissions.DevicesManage, Permissions.QualityReport, Permissions.CodingManage, Permissions.ClaimsAdmin, Permissions.MedicinesCatalogue, Permissions.ImagingManage, Permissions.NursingManage, Permissions.EdManage, Permissions.EdView, Permissions.BedsManage, Permissions.BedsView, Permissions.OpdManage, Permissions.OpdView, Permissions.PharmManage, Permissions.PharmView, Permissions.RisManage, Permissions.RisView, Permissions.LisManage, Permissions.LisView, Permissions.RcmManage, Permissions.RcmView, Permissions.DrgManage, Permissions.DrgView, Permissions.EmpiManage, Permissions.EmpiView, Permissions.AnalyticsManage, Permissions.AnalyticsView, Permissions.PhManage, Permissions.PhView]),
            [PrivacyOfficer] = ("Reviews break-glass use and audit reports; handles privacy requests; second-person check for identity corrections and merges.",
                [Permissions.PolicyApprove, Permissions.AccrView, Permissions.RdatManage, Permissions.EqReport, Permissions.PrxView, Permissions.PrxManage, Permissions.RrWork, Permissions.RrRelease, Permissions.McView, Permissions.AwManage, Permissions.DqView, Permissions.RptUse, Permissions.GovView, Permissions.GovManage, Permissions.AuditView, Permissions.BreakGlassReview, Permissions.RecRetention, Permissions.RecManage, Permissions.PatientView, Permissions.PatientMerge, Permissions.QualityReport, Permissions.QualityView, Permissions.ResearchBuild, Permissions.ResearchApprove, Permissions.EmpiView, Permissions.EmpiLink]),
            [Reception] = ("Registers patients and manages bookings.",
                [Permissions.AgeView, Permissions.EligCheck, Permissions.EqView, Permissions.EqEdit, Permissions.AubClaim, Permissions.VisDesk, Permissions.EsgSend, Permissions.CcWork, Permissions.PrxView, Permissions.PrxManage, Permissions.RrWork, Permissions.McView, Permissions.LreqRequest, Permissions.SbkBook, Permissions.XchgView, Permissions.XchgReceive, Permissions.FlowView, Permissions.PastView, Permissions.PastRequest, Permissions.StaffAppUse, Permissions.StaffAppRota, Permissions.KioskManage, Permissions.RecScan, Permissions.RecView, Permissions.PatientView, Permissions.PatientRegister, Permissions.PatientEdit, Permissions.TheatreView, Permissions.TheatreDetails, Permissions.TheatreBook,
                 Permissions.TheatreManage, Permissions.FormsSend, Permissions.BillingView, Permissions.BillingManage, Permissions.LabsMatch, Permissions.RemindersView,
                 Permissions.ReferralsView, Permissions.ReferralsManage, Permissions.LettersView, Permissions.LettersWrite, Permissions.RosterView, Permissions.PortalManage, Permissions.QualityReport, Permissions.EstimatesBuild, Permissions.ClaimsView, Permissions.ClaimsManage, Permissions.PaymentsTake, Permissions.IdentityLookup, Permissions.EBookingsManage, Permissions.ConsentView, Permissions.ConsentManage, Permissions.OnlinePayView, Permissions.OnlinePayManage, Permissions.ImagingImport, Permissions.EdView, Permissions.EdArrive, Permissions.BedsView, Permissions.BedsRequest, Permissions.BedsWrite, Permissions.OpdView, Permissions.OpdBook, Permissions.RisView, Permissions.RisBook, Permissions.RcmView, Permissions.RcmCharge]),
            [Nurse] = ("Clinical nursing access.", [Permissions.MedicinesReactions, Permissions.AgeView, Permissions.AgeWrite, Permissions.AgeSign, Permissions.RehView, Permissions.RehWrite, Permissions.TsafView, Permissions.TsafRecord, Permissions.BioView, Permissions.BioCollect, Permissions.StdView, Permissions.StvRecord, Permissions.MrecView, Permissions.MrecWrite, Permissions.SgScreen, Permissions.SgRestraint, Permissions.CphView, Permissions.CphTake, Permissions.TuView, Permissions.TuRecord, Permissions.AiaUse, Permissions.PumpRun, Permissions.AlmMine, Permissions.AlmBoard, Permissions.AdcUse, Permissions.EligCheck, Permissions.EqView, Permissions.EqEdit, Permissions.AubRecord, Permissions.WaAudit, Permissions.VisDesk, Permissions.EsgSend, Permissions.CcWork, Permissions.PrxView, Permissions.McView, Permissions.LreqRequest, Permissions.SbkBook, Permissions.RegView, Permissions.RegRecord, Permissions.PopView, Permissions.PopOutreach, Permissions.XchgView, Permissions.XchgShare, Permissions.XchgReceive, Permissions.TermView, Permissions.FlowView, Permissions.FlowManage, Permissions.CommView, Permissions.CommWrite, Permissions.EolView, Permissions.EolWrite, Permissions.EolMortuary, Permissions.PastView, Permissions.PastRequest, Permissions.StaffAppUse, Permissions.KioskManage, Permissions.NcView, Permissions.NcAnswer, Permissions.PacksView, Permissions.PacksRecord, Permissions.RenView, Permissions.RenWrite, Permissions.BbView, Permissions.BbTransfuse, Permissions.CardView, Permissions.MedView, Permissions.MedScore, Permissions.MatView, Permissions.MatWrite, Permissions.IcuView, Permissions.IcuWrite, Permissions.OncView, Permissions.OncGive, Permissions.MhView, Permissions.MhWrite, Permissions.OrdView, Permissions.OrdOrder, Permissions.OrdAssess, .. Clinical, Permissions.RecView, Permissions.SvcView, Permissions.SvcRequest, Permissions.PhView, Permissions.PhNotify, Permissions.PhImmunise, Permissions.IdentityLookup, Permissions.FormsFill, Permissions.TriageView, Permissions.TriageAssess, Permissions.FollowUpView, Permissions.FollowUpRecord, Permissions.PatientRegister, Permissions.TheatreBook, Permissions.FormsSend,
                 Permissions.FormsTriage, Permissions.LabsMatch, Permissions.RemindersView, Permissions.ReferralsView, Permissions.ReferralsManage,
                 Permissions.LettersView, Permissions.LettersWrite, Permissions.RosterView, Permissions.AssetsView, Permissions.CssdProcess, Permissions.StockManage, Permissions.EmrView, Permissions.EmrWrite, Permissions.EmrControlledDrugs, Permissions.EndoView, Permissions.EndoWrite, Permissions.ScribeUse, Permissions.DevicesUse, Permissions.MedicinesView, Permissions.ConsentView, Permissions.ConsentManage, Permissions.ConsentConfirm, Permissions.RxView, Permissions.ImagingView, Permissions.ImagingImport, Permissions.NursingView, Permissions.NursingWrite, Permissions.NursingCareTeam, Permissions.EdView, Permissions.EdArrive, Permissions.EdWrite, Permissions.BedsView, Permissions.BedsRequest, Permissions.BedsWrite, Permissions.OpdView, Permissions.OpdBook, Permissions.OpdClinical, Permissions.PharmView, Permissions.PharmRequest, Permissions.RisView, Permissions.RisRequest, Permissions.LisView, Permissions.LisRequest, Permissions.LisCollect]),
            [Anaesthetist] = ("Clinical access for anaesthetists.", [Permissions.MedicinesReactions, Permissions.MrecView, Permissions.MrecWrite, Permissions.CphView, Permissions.TuView, Permissions.AiaUse, Permissions.PumpOrder, Permissions.PumpRun, Permissions.AlmMine, Permissions.EqView, Permissions.EsgSend, Permissions.McView, Permissions.McIssue, Permissions.LreqRequest, Permissions.LreqRelease, Permissions.XchgView, Permissions.XchgReceive, Permissions.TermView, Permissions.FlowView, Permissions.CommView, Permissions.EolView, Permissions.EolWrite, Permissions.PastRequest, Permissions.StaffAppUse, Permissions.NcView, Permissions.PacksView, Permissions.PacksRecord, Permissions.BbView, Permissions.BbTransfuse, Permissions.CardView, Permissions.MedView, Permissions.MedScore, Permissions.MatView, Permissions.IcuView, Permissions.IcuWrite, Permissions.OrdView, Permissions.OrdOrder, Permissions.OrdAssess, .. Clinical, Permissions.PhView, Permissions.PhNotify, Permissions.FormsFill, Permissions.FormsApprove, Permissions.FollowUpView, Permissions.TriageView, Permissions.TriageAssess, Permissions.TriageReview, Permissions.TriageRules, Permissions.TriageApprove, Permissions.EmrView, Permissions.EmrWrite, Permissions.EmrControlledDrugs, Permissions.EndoView, Permissions.ScribeUse, Permissions.DevicesUse, Permissions.FormsTriage, Permissions.ReferralsView, Permissions.LettersView, Permissions.RosterView, Permissions.PortalSpecialist, Permissions.MedicinesView, Permissions.MedicinesCatalogue, Permissions.MedicinesRules, Permissions.MedicinesApprove, Permissions.ConsentView, Permissions.ConsentConfirm, Permissions.RxView, Permissions.RxPrescribe, Permissions.RxManage, Permissions.ImagingView, Permissions.EdView, Permissions.EdWrite, Permissions.BedsView, Permissions.BedsRequest, Permissions.OpdView, Permissions.OpdClinical, Permissions.PharmView, Permissions.PharmRequest, Permissions.RisView, Permissions.RisRequest, Permissions.LisView, Permissions.LisRequest]),
            [Surgeon] = ("Clinical access for surgeons and endoscopists.", [Permissions.MedicinesReactions, Permissions.AgeView, Permissions.RehView, Permissions.TsafView, Permissions.TsafRecord, Permissions.TmedView, Permissions.TmedUnblind, Permissions.StdView, Permissions.StdEnrol, Permissions.MrecView, Permissions.MrecWrite, Permissions.CphView, Permissions.CphTake, Permissions.TuView, Permissions.AiaUse, Permissions.PumpOrder, Permissions.EqView, Permissions.AubRecord, Permissions.EsgSend, Permissions.McView, Permissions.McIssue, Permissions.LreqRequest, Permissions.LreqRelease, Permissions.RegView, Permissions.RegRecord, Permissions.BenchView, Permissions.PopView, Permissions.XchgView, Permissions.XchgShare, Permissions.XchgReceive, Permissions.TermView, Permissions.EhrView, Permissions.EhrCompose, Permissions.FlowView, Permissions.CommView, Permissions.CommWrite, Permissions.EolView, Permissions.EolWrite, Permissions.PastView, Permissions.PastRequest, Permissions.StaffAppUse, Permissions.NcView, Permissions.PacksView, Permissions.PacksRecord, Permissions.RenView, Permissions.RenWrite, Permissions.BbView, Permissions.BbTransfuse, Permissions.CardView, Permissions.CardWrite, Permissions.MedView, Permissions.MedScore, Permissions.MatView, Permissions.MatWrite, Permissions.IcuView, Permissions.IcuWrite, Permissions.OncView, Permissions.OncPrescribe, Permissions.MhView, Permissions.MhWrite, Permissions.OrdView, Permissions.OrdOrder, Permissions.OrdAssess, .. Clinical, Permissions.PhView, Permissions.PhNotify, Permissions.FormsFill, Permissions.FollowUpView, Permissions.FollowUpRecord, Permissions.TriageView, Permissions.EmrView, Permissions.EmrWrite, Permissions.EndoView, Permissions.EndoWrite, Permissions.EndoSign, Permissions.ScribeUse, Permissions.ScribeApprove, Permissions.TheatreBook, Permissions.ReferralsView, Permissions.ReferralsManage, Permissions.ReferralsTriage,
                 Permissions.LettersView, Permissions.LettersWrite, Permissions.PortalSpecialist, Permissions.MedicinesView, Permissions.EBookingsSend, Permissions.ConsentView, Permissions.ConsentManage, Permissions.ConsentConfirm, Permissions.ConsentSheets, Permissions.ConsentApprove, Permissions.RxView, Permissions.RxPrescribe, Permissions.ImagingView, Permissions.ImagingImport, Permissions.EdView, Permissions.EdWrite, Permissions.BedsView, Permissions.BedsRequest, Permissions.OpdView, Permissions.OpdClinical, Permissions.PharmView, Permissions.PharmRequest, Permissions.RisView, Permissions.RisRequest, Permissions.LisView, Permissions.LisRequest]),
            [CssdTechnician] = ("Sterile services: trays, loads and traceability (patient view limited to traceability).",
                [Permissions.PatientView, Permissions.FormsFill, Permissions.RosterView, Permissions.TheatreView, Permissions.AssetsView, Permissions.AssetsManage, Permissions.CssdProcess, Permissions.CssdRelease, Permissions.StockManage, Permissions.QualityReport]),
            [Finance] = ("Billing, invoices and payments; procedure estimates and the estimates price list.", [Permissions.RfinView, Permissions.RfinManage, Permissions.EligCheck, Permissions.EligManage, Permissions.AubClaim, Permissions.AubManage, Permissions.ErpExport, Permissions.ErpManage, Permissions.CostView, Permissions.CostManage, Permissions.DqView, Permissions.RptUse, Permissions.DwView, Permissions.GovView, Permissions.GovRequest, Permissions.PatientView, Permissions.BillingView, Permissions.BillingManage, Permissions.BillingFees, Permissions.AssetsView, Permissions.PurchasingApprove, Permissions.QualityReport, Permissions.EstimatesBuild, Permissions.EstimatesManage, Permissions.ClaimsView, Permissions.ClaimsManage, Permissions.ClaimsAdmin, Permissions.PaymentsTake, Permissions.IdentityLookup, Permissions.OnlinePayView, Permissions.OnlinePayManage, Permissions.OnlinePaySettings, Permissions.OnlinePayRefund, Permissions.OnlinePayPlans, Permissions.RcmView, Permissions.RcmCharge, Permissions.RcmClaim, Permissions.DrgView]),
            [PracticeAssistant] = ("Specialist's practice assistant: bookings for their specialist's patients.",
                [Permissions.SbkRooms, Permissions.PatientView, Permissions.PatientRegister, Permissions.TheatreView, Permissions.TheatreDetails, Permissions.TheatreBook, Permissions.FormsSend, Permissions.LabsView,
                 Permissions.ReferralsView, Permissions.ReferralsManage, Permissions.LettersView, Permissions.LettersWrite, Permissions.PortalSpecialist, Permissions.EBookingsSend, Permissions.ConsentView, Permissions.ConsentManage]),
            [IntegrationAdministrator] = ("Manages interfaces, message flows, mappings and translation tables; sees message content (audited).",
                [Permissions.HdWork, Permissions.MigRun, Permissions.DwView, Permissions.DwManage, Permissions.GovView, Permissions.XchgView, Permissions.XchgReceive, Permissions.XchgManage, Permissions.TermView, Permissions.TermManage, Permissions.EhrView, Permissions.EhrCompose, Permissions.EhrManage, Permissions.NcFeed, Permissions.NcManage, Permissions.IntegrationManage, Permissions.MessagingView, Permissions.LettersView, Permissions.QualityReport]),
            [RosterManager] = ("Writes the staff roster and approves leave (no patient access).",
                [Permissions.ErpExport, Permissions.StaffAppUse, Permissions.StaffAppRota, Permissions.RosterView, Permissions.RosterManage, Permissions.QualityReport, Permissions.NursingStaff, Permissions.NursingStaffHealth, Permissions.NursingManage]),
            [SpecialistPortal] = ("Visiting specialist or PA: sees only their own TDS patients' lists, appointments, waitlist and documents, and sends booking requests.",
                [Permissions.SbkRooms, Permissions.PortalSpecialist, Permissions.EBookingsSend]),
            [QualityManager] = ("Runs the quality system: triages and investigates incidents, handles complaints, keeps the risk, hazard, action and policy registers and the quality indicators.",
                [Permissions.MedicinesReactions, Permissions.PolicyApprove, Permissions.AccrView, Permissions.AccrManage, Permissions.AgeView, Permissions.AgeManage, Permissions.RehView, Permissions.RehManage, Permissions.TsafView, Permissions.StdView, Permissions.AccessView, Permissions.AccessReview, Permissions.ResilienceView, Permissions.SgView, Permissions.SgManage, Permissions.MrecView, Permissions.MrecManage, Permissions.TuView, Permissions.AiaManage, Permissions.AlmBoard, Permissions.EqView, Permissions.EqReport, Permissions.WaAudit, Permissions.WaManage, Permissions.VisManage, Permissions.CcManage, Permissions.LmsManage, Permissions.PopView, Permissions.PopManage, Permissions.PopOutreach, Permissions.DqView, Permissions.DqManage, Permissions.BenchView, Permissions.BenchManage, Permissions.RegView, Permissions.RegRecord, Permissions.RegSend, Permissions.RptUse, Permissions.RptIdentifiable, Permissions.DwView, Permissions.GovView, Permissions.GovRequest, Permissions.FlowView, Permissions.EolView, Permissions.PastView, Permissions.PastRequest, Permissions.PastManage, Permissions.NcView, Permissions.PacksView, Permissions.RenView, Permissions.BbView, Permissions.CardView, Permissions.MedView, Permissions.MatView, Permissions.IcuView, Permissions.OncView, Permissions.MhView, Permissions.OrdView, Permissions.QualityReport, Permissions.QualityView, Permissions.QualityManage, Permissions.AnalyticsView, Permissions.PhInfection, Permissions.PhNotify, Permissions.PhView, Permissions.PatientView, Permissions.AssetsView, Permissions.FollowUpView, Permissions.FollowUpPlans, Permissions.FollowUpSsi, Permissions.FollowUpReport, Permissions.ResearchBuild, Permissions.FormsDesign, Permissions.FormsApprove, Permissions.FormsFill, Permissions.NursingView, Permissions.EdView, Permissions.BedsView, Permissions.OpdView, Permissions.PharmView, Permissions.RisView, Permissions.LisView]),
            [ClinicalCoder] = ("Codes discharged events in ICD-10-AM/ACHI/ACS, prepares and sends the NMDS and NBRS files to Health NZ and corrects returned errors (reads the clinical record).",
                [Permissions.EqReport, Permissions.DqView, Permissions.DqManage, Permissions.RegView, Permissions.RegRecord, Permissions.RptUse, Permissions.RptIdentifiable, Permissions.GovView, Permissions.GovRequest, Permissions.RetView, Permissions.RetPrepare, Permissions.RetSubmit, Permissions.TermView, Permissions.CodingCode, Permissions.CodingSubmit, Permissions.PatientView, Permissions.EmrView, Permissions.EndoView, Permissions.LabsView, Permissions.TheatreView, Permissions.TheatreDetails, Permissions.ReferralsView, Permissions.QualityReport, Permissions.RcmView, Permissions.RcmCharge, Permissions.DrgView, Permissions.DrgGroup]),
            [TheatreStaff] = ("Rostered staff and contractors: the day's lists (initials only), the calendar and their own shifts. No patient record access.",
                [Permissions.TheatreView, Permissions.RosterView]),
            [AlliedHealth] = ("Physiotherapists, occupational therapists, dietitians, social workers and other allied health staff: their referrals and contacts, and the patient record.",
                [Permissions.AgeView, Permissions.AgeWrite, Permissions.RehView, Permissions.RehWrite, Permissions.EqView, Permissions.EqEdit, Permissions.XchgView, Permissions.TermView, Permissions.CommView, Permissions.CommWrite, Permissions.EolView, Permissions.PastView, Permissions.PastRequest, Permissions.StaffAppUse, Permissions.NcView, Permissions.PacksView, Permissions.PacksRecord, Permissions.MedView, Permissions.CardView, Permissions.MatView, Permissions.IcuView, Permissions.OncView, Permissions.MhView, Permissions.OrdView, Permissions.OrdAssess, Permissions.PatientView, Permissions.PatientAlertsManage, Permissions.TheatreView, Permissions.TheatreDetails, Permissions.EmrView, Permissions.QualityReport, Permissions.NursingCareTeam]),
            [Pharmacist] = ("Pharmacists and pharmacy technicians: checks and dispenses medicines, keeps pharmacy stock and the controlled drug register.",
                [Permissions.MedicinesReactions, Permissions.TmedView, Permissions.TmedDispense, Permissions.TmedManage, Permissions.TmedUnblind, Permissions.MrecView, Permissions.MrecWrite, Permissions.MrecManage, Permissions.AiaUse, Permissions.PumpManage, Permissions.PumpRun, Permissions.AdcUse, Permissions.AdcManage, Permissions.AubPbs, Permissions.StaffAppUse, Permissions.OncView, Permissions.OrdView, Permissions.PatientView, Permissions.EmrView, Permissions.MedicinesView, Permissions.RxView, Permissions.QualityReport,
                 Permissions.PharmView, Permissions.PharmRequest, Permissions.PharmDispense, Permissions.PharmCheck, Permissions.PharmManage]),
            [Radiographer] = ("Radiographers: the imaging day list, arrivals and examinations (dose, contrast, pregnancy check).",
                [Permissions.StaffAppUse, Permissions.PatientView, Permissions.QualityReport, Permissions.ImagingView, Permissions.ImagingImport, Permissions.RisView, Permissions.RisBook, Permissions.RisPerform, Permissions.DcmView, Permissions.DcmUse]),
            [Radiologist] = ("Radiologists: vet imaging orders, write and add to reports, record critical results.",
                [Permissions.StaffAppUse, Permissions.PatientView, Permissions.EmrView, Permissions.LabsView, Permissions.QualityReport, Permissions.ImagingView, Permissions.RisView, Permissions.RisRequest, Permissions.RisReport, Permissions.DcmView, Permissions.DcmUse]),
            [Scientist] = ("Laboratory scientists and technicians: receive specimens, enter and import results, run quality control, authorise and amend results, phone critical results.",
                [Permissions.BioView, Permissions.BioCollect, Permissions.BioManage, Permissions.StaffAppUse, Permissions.BbView, Permissions.BbLab, Permissions.PatientView, Permissions.LabsView, Permissions.QualityReport, Permissions.LisView, Permissions.LisCollect, Permissions.LisTest, Permissions.LisAuthorise]),
            [OccupationalHealth] = ("Occupational health nurse: staff vaccinations and immunity, needlestick and body fluid exposures with follow-up, and mask fit testing. No other patient access.",
                [Permissions.ShManage, Permissions.PatientView]),
            [ResearchCoordinator] = ("Research coordinators and research nurses: the study register, approvals, finding and enrolling participants, consent and study visits.",
                [Permissions.TsafView, Permissions.TsafRecord, Permissions.TsafReport, Permissions.TmedView, Permissions.TmedDispense, Permissions.TmedManage, Permissions.BioView, Permissions.BioCollect, Permissions.BioManage, Permissions.RfinView, Permissions.RfinManage, Permissions.RdatExport, Permissions.RdatAnalyse, Permissions.StdView, Permissions.StdEnrol, Permissions.StdManage, Permissions.StvRecord, Permissions.StvManage, Permissions.PatientView, Permissions.TheatreView, Permissions.QualityReport, Permissions.StaffAppUse]),
            [ResearchMonitor] = ("Outside study monitors (sponsor or CRO): source data checks on the studies they are granted, until the grant ends. Initials and year of birth only.",
                [Permissions.RdatMonitor]),
            [KioskDevice] = ("A patient self check-in kiosk: finds today's appointment from family name and date of birth and shows where to go. Nothing else.",
                [Permissions.KioskUse]),
            [SupportServices] = ("Porters, cleaners, store and kitchen staff: porter and cleaning jobs, ward supply requisitions, the meal list and patient transport (no clinical record).",
                [Permissions.EolMortuary, Permissions.StaffAppUse, Permissions.SvcView, Permissions.SvcWork]),
        });

    // 0.35.0: every role can see and do the tasks for its role (except the kiosk device, 0.73.0).
    /// <summary>0.79.0: every staff role (not kiosks) does the security lessons and training, and can raise helpdesk tickets.</summary>

    private static Dictionary<string, (string, string[])> WithTasks(Dictionary<string, (string, string[])> d) =>
        d.ToDictionary(kv => kv.Key, kv => (kv.Value.Item1, kv.Key == KioskDevice ? kv.Value.Item2 : [.. kv.Value.Item2, .. Everyone.Where(p => !kv.Value.Item2.Contains(p))]));
}
