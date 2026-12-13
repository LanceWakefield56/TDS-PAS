# Specification traceability – BrightPAS 0.18.0 against specification v1.9

This file links every section of the specification to the code that builds it, the decision record (ADR), and the automated tests and test robot steps that prove it. Update it in every release, alongside spec Appendix C (module status) and `CHANGELOG.md`.

Key: **Built** = in the test build, with automated tests and robot coverage, on demonstration data. **Foundations** = the workflow is built, but device or supplier message layouts are BrightPAS profiles until the supplier confirms them. **Partial** = some of the section is built (the gaps are listed). **Planned** = not started. **Operational** = met by installation, process or hardware, not by code.

Nothing is live. Every row still needs sandbox testing, security review and clinical sign-off (spec 11.1, 12) before real patient data.

## 4–5 Architecture, security and privacy

| Spec | Requirement | Status | Where it is built | Proof |
|---|---|---|---|---|
| 4.1–4.3 | Modular monolith, .NET LTS, SQL Server, React | Built | `src/Platform/*`, one project and one schema per module (`src/Modules/*`) | ModuleCatalogueTests, DatabaseDesignTests |
| 4.4–4.6 | Network zones, hardware, standby, immutable backups | Operational | Install guide H-sections; Setup's database step sets the full recovery model | Sandbox install (Lance) |
| 4.7 | Peripheral devices: scanners, Zebra/DYMO, microphones, capture cards, **bedside monitors** | Built / Foundations | Printing (Zpl/Dymo), barcode find, Scribe microphone, endoscopy capture, Devices module (monitors) | Robot: virtual Zebra, DYMO, scanner, barcode, microphone, capture card, GE gateway |
| 5 | MFA, roles and permissions, break-glass, tamper-evident audit | Built | `BrightPAS.Identity`, `BrightPAS.Core/Audit` (ADR 0003, 0005) | IdentityTests, AuditChainTests, EndpointSecurityTests, robot permission checks |
| 5 | Encrypted exports, least data | Built | `SecureExportService` (AES-256 ZIP/PDF) (ADR 0018) | SecureExportTests, robot exports |
| 5.1 | IIS/host/SQL hardening, TLS 1.2+ | Built | Setup steps HardenTls, HardenIis; security self-test (ADR 0006, 0007) | InstallerTests, StandardsTests, `Setup.exe security-test` |
| 5 | Secure coding | Built | .NET analysers (all security and reliability rules) fail the build; dependency audit fails the release; CSP without inline scripts or styles; CSRF header; rate limits | Build, `scripts/build-release.sh`, WebApiTests |

## 6 Interoperability

| Spec | Requirement | Status | Where it is built | Proof |
|---|---|---|---|---|
| 6 table – labs | HL7 ORU results | Built | Labs module, messaging engine handler LabResults (ADR 0010) | MessagingTests, robot virtual laboratory |
| 6 table – SaferSleep | ADT out; anaesthetic record (ORU + PDF) back | Foundations | Devices module: `DevicesWorker.SendAdtAsync`, `AnaesthesiaService` (ADR 0029) | DevicesTests, robot virtual SaferSleep |
| 6 table – patient monitors | Vital signs from the GE CARESCAPE Gateway (HL7 ORU), nurse validation before charting | Foundations | Devices module: `DeviceHl7.ParseMonitor`, `DeviceService` (ADR 0029) | DevicesTests, robot virtual GE gateway |
| 6 table – HealthLink | REF^I12 letters with PDF | Built | Letters module, `HealthLinkService` (ADR 0016) | AdminAndLettersTests, robot virtual HealthLink |
| 6 table – Modica, SMTP | SMS and email | Built | Reminders module gateways (ADR 0012) | RemindersTests, robot virtual phones and inbox |
| 6 table – Xero | Bills and payroll exports | Partial | CSV exports built; API push planned | Robot exports |
| 6 table – ACC, insurers, EFTPOS, NHI/HPI, Xero | – | Built with file/manual fallbacks (0.26.0); direct connections need agreements; NZePS planned | Modules/BrightPAS.Modules.Claims, Web/Integration/HealthIdentity.cs, Web/Integration/ClaimsIntegration.cs; ADR 0039 | ClaimsTests, robot Claims |
| 6 table – Medow, cloud AI | Optional scribe and drafting | Foundations | Scribe module (ADR 0028) | ScribeTests, robot Medow and cloud drafting |
| 6.1 | DICOM C-ECHO, MWL, MPPS, C-STORE | Built | Endoscopy DICOM node (ADR 0027); engine DICOM listener | EndoscopyDicomTests, robot virtual Olympus tower |
| 6.1 | Storage commitment, query/retrieve | Planned | – | – |
| 6.2.1 | Message store, queues, retry, dashboard, allowed senders | Built | Messaging module and `MessagingHost` (ADR 0021). From 0.17.0, listeners that file clinical data refuse all connections until their allowed list is set | MessagingTests, MessagingWebTests |
| 6.2.1 | Offline fallback: import from file / watched share for every inbound connection | Built | `MessageFile`, `FileImportService`, ImportEndpoints, EndoDicomImport (ADR 0030) | OfflineImportTests, robot offline import |
| 6.2.2 | Workflow engine with tasks and escalation | Planned | – | – |
| 6.2.3 | Visual flow and mapping designers, second-person approval | Built | Messaging UI and service | MessagingTests |
| 6.2.4 | Integrated or standalone engine | Partial | Integrated only | – |
| 6.3 | Regional and GP messaging profiles | Partial | HealthLink REF^I12 | – |

## 7 Modules

| Spec | Module | Status | Where it is built | Proof |
|---|---|---|---|---|
| 7.1 | Patient administration | Built | `BrightPAS.Modules.Patients`; merge participants | PatientServiceTests, PatientsSqlServerTests, robot |
| 7.2 | Referrals, waitlist, booking | Built | Referrals, Theatre (ADR 0017) | ReferralsTests, CalendarAndRosterTests |
| 7.3 | Questionnaires and triage | Built | Forms (ADR 0011) | ModuleTests, robot portal |
| 7.4 | Specialist, PA and patient portals | Built | Portal (ADR 0018, 0020); booking requests from the rooms (EBookings, ADR 0041) | PatientRecordsTests, EBookingsTests, robot portal on a phone, robot Bookings from rooms |
| 7.5 | Theatre and sessions | Built | Theatre | ModuleTests, CalendarAndRosterTests |
| 7.6 | Clinical record (eMR) | Partial | Emr (ADR 0026); monitor feed and SaferSleep filing (ADR 0029); medicine safety checks when charting (Medicines, ADR 0040) | EmrTests, DevicesTests, MedicinesTests, robot "Medicines & medicine safety". Gaps: NZePS, barcode medicine administration |
| 7.7 | Billing | Partial | Billing | ModuleTests. Gaps: ACC/insurer claims, Xero sync, EFTPOS |
| 7.8 | Rostering | Built | Rostering (ADR 0017) | CalendarAndRosterTests |
| 7.9 | Assets, CSSD, scopes, inventory | Built | Assets (ADR 0025) | AssetsTests, robot virtual washer |
| 7.10 | Communications and reminders | Built | Reminders (ADR 0012) | RemindersTests, robot |
| 7.11, 7.15 | Coding and statutory reporting | Built (0.20.0; ACC/insurer claims in "claims", AR-DRG/WIES, NBSP extract and NNPAC not yet) | Modules/BrightPAS.Modules.Coding, Web/Api/CodingEndpoints.cs, pages/Coding.tsx; ADR 0033 | CodingTests, robot Coding & statutory reporting |
| 7.12, 7.14 | Audit, certification, QMS; incidents, complaints, risk | Built (0.19.0; surveys, SSI, M&M, PDSA, audit forms with the form designer) | Modules/BrightPAS.Modules.Quality, Web/Api/QualityEndpoints.cs, pages/Quality.tsx; ADR 0031 | QualityTests, robot Quality |
| 7.13 | Credentialing | Built | Credentialing | ModuleTests |
| 7.16 | Letters and transfer pack | Built | Letters (ADR 0016) | AdminAndLettersTests |
| 7.17 | Optional external scribe (Medow) | Foundations | Scribe inbound API (ADR 0028) | ScribeTests, robot |
| 7.18 | Endoscopy (Endobase replacement) | Built | Endoscopy (ADR 0027) | EndoscopyTests, EndoscopyDicomTests, robot |
| 7.19–7.21 | Delayed send, right recipient, de-identified reporting | Partial (0.21.0: estimate emails only – hold period, stop, right-recipient checks) | Estimates (ADR 0034) | EstimatesTests |
| 7.22 | BrightPAS Scribe | Foundations | Scribe (ADR 0028) | ScribeTests, robot virtual speech server |
| 7.12 (claims) | ACC and insurer claims, payments, Xero | Built (0.26.0) | ClaimsService, XeroService, TerminalService, Web/Api/ClaimsEndpoints.cs, pages/Claims.tsx | ClaimsTests, robot Claims |
| 7.23 | Form designer and import | Planned | – | – |
| 7.19 | Delayed send and recall | Built (0.25.0) | Reminders hold/RecallAsync/ReleaseAsync/SendNowAsync/WrongRecipientAsync, Web/Api/OutboxEndpoints.cs, pages/Outbox.tsx; ADR 0038 | RemindersTests.Outbox_*, robot Send safety |
| 7.20 | Right information, right person | Built (0.25.0; patient banner and filing checks from earlier releases) | HealthLinkService.RecipientCheckAsync, LetterService.WrongRecipientAsync, indicator misdirect | robot Send safety |
| 7.21 | De-identified reporting | Built (0.25.0) | Modules/BrightPAS.Modules.Research (DeidEngine, ExtractService), Web/Reporting/DeidDatasets.cs, Web/Api/ResearchEndpoints.cs, pages/Research.tsx | ResearchTests, robot |
| 7.23 | Form designer and import | Built (0.25.0; AI/scan import in backlog) | Modules/BrightPAS.Modules.Forms/FormDesigner*.cs, Web/Integration/FormDesignerIntegration.cs, Web/Api/FormDesignerEndpoints.cs, pages/FormDesigner.tsx | FormDesignerTests, robot |
| 7.25 | Triage & suitability | Built (0.22.0; rules need clinical approval) | Modules/BrightPAS.Modules.Triage, Web/Api/TriageEndpoints.cs, Web/Integration/TriageIntegration.cs, pages/Triage.tsx; Theatre IBookingConfirmGate; ADR 0035 | TriageTests, robot Triage & suitability |
| 6.x | Usability: patient journey, My list, day board | Built (0.23.0) | Web/Journey/JourneyService.cs, Web/Api/JourneyEndpoints.cs, components/Journey.tsx, components/TodayList.tsx, pages/DayBoard.tsx; ADR 0036 | DemoDataTests (journey over all demo patients), robot Patient journey |
| 7.26 | Post-op follow-up & SSI | Built (0.24.0; script, rules and plans need clinical approval) | Modules/BrightPAS.Modules.FollowUp, Web/Api/FollowUpEndpoints.cs, Web/Integration/FollowUpIntegration.cs, pages/FollowUp.tsx; Quality indicators ssi/fucomplete; ADR 0037 | FollowUpTests, robot Follow-up & SSI |
| 7.24 | Procedure estimates | Built (0.21.0; follow-up statuses, estimate → invoice and reports not yet) | Modules/BrightPAS.Modules.Estimates, Web/Api/EstimatesEndpoints.cs, Web/Pdf/EstimatePdf.cs, pages/Estimates.tsx, pages/EstimatesAdmin.tsx; ADR 0034 | EstimatesTests, EstimatePdfTests, robot Procedure estimates |

## 8–13 Compliance, usability, delivery

| Spec | Requirement | Status | Proof |
|---|---|---|---|
| 8 | Standards matrix (HISF, Privacy Act, HQSC, ANZCA) | Partial | The standards self-test checks the controls the code can check (StandardsTests). Policy items stay with TDS |
| 9 | Usability: plain language, accessibility | Built | Robot accessibility checks (axe-core), phone and tablet sizes, plain-language checks (`Usability.cs`) |
| 10 | Non-functional (performance, availability, logging) | Partial | Serilog logging (ADR 0022), health checks. Load testing is planned |
| 11.5 | Testing strategy | Built | 330 automated tests; test robot (ADR 0024); upgrade test recipe |
| 12 | Governance and clinical safety | Operational | Clinical sign-off items are listed in README "Before production" |

## Where the build differs from the specification

| Item | Difference | Action |
|---|---|---|
| Bedside monitors (GE CARESCAPE) | Built at TDS's request in 0.17.0; checked against the Gateway Technical Manual in 0.19.1 (GE mnemonics, back-collection, DST). Spec v1.9 did not list them | Added to spec 4.7, the 6 interfaces table and 7.6 (spec changelog, 2026-11-15) |
| Monitor waveforms and alarms | Not stored or shown, by design: BrightPAS is a record, and the monitor and central station stay the alarm system | Recorded in ADR 0029 and spec 7.6 |
| DICOM MWL and MPPS | Built in the endoscopy node, not as a general engine service | Appendix C notes this |
| HL7 layouts (GE, SaferSleep) | BrightPAS interface profiles built from the standards | Confirm with real captures before go-live; mapping changes only |
| Import from file (0.18.0) | Added at TDS's request; spec v1.9 does not describe a file fallback | Add to spec 6.2.1 / 4.7 (spec changelog 2026-11-16) |
| Medicines list and medicine checks (0.27.0) | Added at TDS's request (no MIMS): NZULM import with a saved layout, TDS's own versioned dose/allergy-group/interaction rules, checks when charting (Advise/Enforce), allergy links. NZULM has no decision support, so the rules are TDS-owned | Add to spec 7.6 and Appendix C (spec changelog 2026-11-25); licensed source (NZ Formulary) later |
| Bookings from specialists' rooms (0.28.0) | Added at TDS's request (competitor review, 25 Nov 2026): portal booking requests, booking office review onto the waitlist, JSON/HL7 REF^I12 file import | Spec 7.2/7.4 updated in the v1.9 working copy; ADR 0041 |
| E-consent and patient education (0.29.0) | Added at TDS's request (25 Nov 2026): clinician-approved procedure information sheets, consent by secure link, paper scan, signed PDF, confirm on the day | New spec section needed in the v1.9 working copy (perioperative / consent); ADR 0042; ConsentTests, robot E-consent |
| Online payments and statements (0.30.0) | Added at TDS's request (28 Nov 2026): payment links, Windcave hosted page / simulator, automatic posting to invoices, statements by email/text/post | Extend spec 7.12 (claims and payments) in the v1.9 working copy; ADR 0043; PaymentsTests, StatementPdfTests, robot Online payments |
| Imaging (PACS) (0.37.0) | Added at TDS's request (28 Nov 2026): X-rays and scans with the patient and episode, upload and watched folder, matching, requests (accession numbers), browser viewer; vendor (GE) link later | New spec section for imaging in the v1.9 working copy; ADR 0050; ImagingTests; robot "Imaging (PACS)" |
| Prescribing and barcode medicine checks (0.31.0) | Added at TDS's request (28 Nov 2026): medicine chart, barcode check when giving (BCMA), take-home prescriptions with NZePS barcode and NZePS client | Extend spec 7.x (medicines, eMR) in the v1.9 working copy; ADR 0044; PrescribingTests, PrescriptionPdfTests, robot Prescribing |
| Refunds, payment plans, automatic statements (0.32.0) | Added at TDS's request (28 Nov 2026): card refunds, instalment plans, daily accounts round (statements, overdue and plan reminders), insurer shortfalls | Extend spec billing section in the v1.9 working copy; ADR 0045; PaymentsExtrasTests, robot Online payments |
| Triage EWS and anaesthetist reviews (0.36.0) | Agreed with TDS 28 Nov 2026: early warning score on the day re-runs triage; anaesthetist video/phone review booking | Extend spec 7.25 in the v1.9 working copy; ADR 0049; TriageTests (2 new); robot Triage review step |
| Workflow tasks and TLS links (0.35.0) | Agreed with TDS 28 Nov 2026: human tasks, timers, escalation in flows; MLLP/DICOM over TLS incl. endoscopy MWL/MPPS | Extend spec messaging section in the v1.9 working copy; ADR 0048; WorkflowTests (3); robot Tasks & workflow |
| Direct claiming, EFTPOS, Xero (0.34.0) | Agreed with TDS 28 Nov 2026: direct claims and prior approvals with ACC/Southern Cross/nib, linked Windcave terminal with refunds, credit notes, Xero contacts and credit notes | Extend spec 7.12 in the v1.9 working copy; ADR 0047; DirectClaimingTests (4), ClaimsTests; robot Claims steps |
| Estimate follow-up (0.33.0) | Added at TDS's request (28 Nov 2026): follow-up statuses, chase and expiry lists, invoice from an estimate, conversion report | Extend spec estimates section in the v1.9 working copy; ADR 0046; EstimatesTests (Follow_up_statuses_lists_expiry_and_report), robot Procedure estimates |
| Look & tips; Move the database (0.38.0) | Added at TDS's request (28 Nov 2026): themes (auto/light/dark/bold), text size, tip bubbles on/off, Ctrl+K Go to; copy to another SQL Server or PostgreSQL (preview), check, switch | ADR 0051; prefs.ts, components/Tip.tsx, DisplayMenu.tsx, GoTo.tsx, pages/Appearance.tsx, pages/DatabaseMove.tsx, Web/Database/DatabaseMoveService.cs, Core/Data/PasDatabase.cs | DatabaseMoveTests (SQL Server + PostgreSQL), EndpointSecurityTests; robot "Look, tips & database" |
| Ward & nursing (0.39.0) | Added at TDS's request (29 Nov 2026), ideas from a nursing workforce product review: staffing per half hour from lists vs roster and skills, ISBAR handover sheet, food orders/kitchen sheet, discharge delays and capacity report, versioned nursing pathways with variances, staff records and confidential staff health, equipment loans | ADR 0055; Modules/BrightPAS.Modules.Nursing, Web/Api/NursingEndpoints.cs, pages/Nursing.tsx, pages/NursingMore.tsx | NursingTests, EndpointSecurityTests; robot "Ward & nursing" |
| Allied health & specialist nurse registers; campuses (0.39.0) | Added at TDS's request (29 Nov 2026) for sale to larger hospitals: referrals, contacts, workload; Ward & nursing and roster per campus; enterprise plan | ADR 0055, ADR 0056; CareTeamService.cs, pages/NursingCare.tsx, Roster campus field | NursingTests (registers, campuses); robot "Ward & nursing" |
| Phone access and security (0.40.0) | Agreed with TDS 3 Dec 2026 (TeamUp comparison): patient detail on lists by role, views logged, My day (phone, installable, nothing stored), admin-editable roster roles, Microsoft 365 sign-in (Entra, guests), access from outside behind Cloudflare/VPN with on-site-only areas, no calendar feeds | ADR 0057; Web/Api/ListPrivacy.cs, Web/Security/RemoteAccess.cs, Web/Security/MicrosoftSignIn.cs, pages/MyDay.tsx, Roster roles (Rostering.cs, pages/Roster.tsx), public/sw.js | ListPrivacyTests, RemoteAccessTests, MicrosoftSignInTests, RosterRolesTests, EndpointSecurityTests (calendar feeds, public routes); robot "Phone access" |
| Backups, restore test, encryption at rest, key recovery, system health (0.41.0) | Spec 4.6 (backups, isolated copy), section 5 (encryption at rest); go-live readiness agreed 3 Dec 2026 | ADR 0058; Setup/Install/DatabaseCare.cs, Setup Program.cs (backup, backup-setup, restore-test, encrypt-database, restore-keys), Shared/KeyEscrow.cs, Web/Security/SystemHealth.cs, pages/SystemHealth.tsx, scripts/sbom.py, docs/support-runbook.md, docs/go-live-checklist.md | DatabaseCareTests (SQL Server: full+log backup, restore test with log replay, TDE, key recovery), KeyEscrowFormatTests, SystemHealthTests; robot "Go-live readiness" |
| Languages (0.43.0) | Global plan agreed with Lance 6 Dec 2026 (sold beyond NZ: language, currency and culture ready) – new spec section needed (internationalisation) | ADR 0060; ClientApp src/i18n (tx, catalogues), components/LanguagePicker.tsx, pages/Languages.tsx, scripts/i18n.mjs, Core/Localisation/Translation.cs, Web/Api/LanguageEndpoints.cs, DisplayEndpoints.cs (language) | TranslationTests (SQL Server), LanguageWebTests, EndpointSecurityTests, PatientGatewayWebTests; robot Languages |
| Money, tax and time zone by country (0.44.0) | Global plan agreed with Lance 6 Dec 2026 – new spec section needed (internationalisation) | ADR 0061; Core/Regional.cs, Core/NzTime.cs (Zone, UseZone), Web/Api/RegionalEndpoints.cs, ClientApp src/i18n (regional, localWords), pages/Regional.tsx; tests RegionalTests, RegionalWebTests |
| Country packs NZ, AU, UK, US (0.45.0) | Global plan agreed with Lance 6 Dec 2026 (country order NZ, AU, UK, US) – new spec section needed (internationalisation) | ADR 0062; Core/CountryPacks.cs, Patients PatientService (NationalId), Reminders Addresses (phone by country), ClientApp i18n packWords, PatientRegister/PatientView, pages/Regional.tsx; tests CountryPackTests |
| Patient documents in the patient's language, right-to-left (0.46.0) | Global plan agreed with Lance 6 Dec 2026 – new spec section needed (internationalisation) | ADR 0063; Web/Localisation/DocText.cs + document-texts.json, Pdf/ConsentPdf.cs, Pdf/StatementPdf.cs, Patients (Language), ClientApp styles.css (logical sides); tests DocTextTests, RegionalWebTests |
| FHIR R4 read API + SMART Backend Services (0.47.0) | Global plan agreed with Lance 6 Dec 2026 (government-ready interoperability) – spec section needed | ADR 0064; Core/Fhir/FhirAccess.cs, Web/Fhir/FhirServer.cs + FhirEndpoints.cs, pages/FhirAccess.tsx; tests FhirWebTests |
| SSO, audit copy, data residency, accessibility (0.48.0) | Global plan agreed with Lance 6 Dec 2026 (government-ready security) – spec section needed | ADR 0065; Web/Security/OidcSignIn.cs, AuditForwarding.cs, DataResidencyService.cs, Core/DataResidency.cs, pages/DataResidency.tsx, Accessibility.tsx; tests GovernmentReadyWebTests |
| Web farm, hospital number prefix, load test (0.49.0) | Global plan agreed with Lance 6 Dec 2026 (scale-out) – spec section needed | ADR 0066; Core/Cluster/ClusterModel.cs, Core/Patients/PatientNumbers.cs, Web/Cluster/ClusterServices.cs, tools/BrightPAS.LoadTest; tests ScaleOutWebTests, PatientNumbersTests |
| Compliance map, privacy requests (0.50.0) | Global plan agreed with Lance 6 Dec 2026 (compliance evidence, privacy tools) – spec section needed | ADR 0067; Core/Privacy/PrivacyRequests.cs, Web/Privacy/Compliance.cs, pages/Compliance.tsx, PrivacyRequests.tsx; tests ComplianceWebTests, PrivacyDeadlineTests |
| Integration engine – CSV, Excel, Word, PDF (0.51.0) | Lance 6 Dec 2026 (Rhapsody-style engine, any format) – extend spec messaging section | ADR 0068; Modules/Messaging/TableAndOfficeDocs.cs, MappingEngine.cs, Web/Integration/MessagingHost.cs; tests AnyFormatTests |
| Scheduled batch jobs (0.52.0) | Lance 6 Dec 2026 (SSIS-style workflows) – extend spec messaging section | ADR 0069; Modules/Messaging/BatchJobs.cs, Web/Api/BatchJobEndpoints.cs, pages/MessagingBatch.tsx; tests BatchJobTests |
| Pre-admission consent, confirmed on admission (0.53.0) | Lance 7 Dec 2026; NZ Code of Rights rights 6–7, MCNZ informed consent – extend spec e-consent section | ADR 0070; Modules/Consent/ConsentService.cs (ConfirmAsync, ConfirmAnaestheticAsync, TheatreGateAsync), Web/Integration/ConsentIntegration.cs, pages/Consent.tsx, TheatreLists.tsx, DayBoard.tsx; tests ConsentTests |
| Emergency department (0.54.0) | Build list A (Lance 6–7 Dec 2026); Australasian Triage Scale, 6-hour stay target | ADR 0071; Modules/Ed (EdService), Web/Api/EdEndpoints.cs, pages/Ed.tsx, 54-ed.sql; tests EdTests; robot ScenariosEd |
| Bed management and admissions (0.55.0) | Build list A (Lance 6–7 Dec 2026); ADT events, midnight census, 85 % occupancy | ADR 0072; Modules/Beds (BedService), Web/Api/BedsEndpoints.cs, Web/Integration/EdBedsLink.cs, pages/Beds.tsx, 55-beds.sql; tests BedsTests; robot ScenariosBeds |
| Outpatients and telehealth (0.56.0) | Build list A (Lance 6–7 Dec 2026); clinics, telehealth, DNA, follow-ups | ADR 0073; Modules/Outpatients (OutpatientService), Web/Api/OutpatientsEndpoints.cs, Web/Integration/ClinicBedsLink.cs, pages/Outpatients.tsx, 56-outpatients.sql; tests OutpatientsTests; robot ScenariosOutpatients |
| Pharmacy (0.57.0) | Build list A (Lance 6–7 Dec 2026); stock, expiry, controlled drugs, dispensing | ADR 0074; Modules/Pharmacy (PharmacyService), Web/Api/PharmacyEndpoints.cs, pages/Pharmacy.tsx, 57-pharmacy.sql; tests PharmacyTests; robot ScenariosPharmacy |
| Radiology (RIS) (0.58.0) | Build list A (Lance 6–7 Dec 2026); vetting, pregnancy check, critical results, turnaround | ADR 0075; Modules/Radiology (RadiologyService), Web/Api/RadiologyEndpoints.cs, Web/Integration/RisPacsLink.cs, pages/Radiology.tsx, 58-radiology.sql; tests RadiologyTests; robot ScenariosRadiology |
| Laboratory (LIS) (0.59.0) | Build list A (Lance 6–7 Dec 2026); specimens, critical results, QC, turnaround | ADR 0076; Modules/Lis (LisService), Web/Api/LisEndpoints.cs, Web/Integration/LisLabsLink.cs, Labs LabService.FileLocalAsync, pages/Lis.tsx, 59-lis.sql; tests LisTests; robot ScenariosLis |
| Revenue cycle by country (0.60.0) | Build list A (Lance 6–7 Dec 2026); US/AU/UK payers, claim files, denials | ADR 0077; Modules/Revenue (RevenueService, ClaimFiles), Web/Api/RevenueEndpoints.cs, pages/Revenue.tsx, 60-revenue.sql; tests RevenueTests; robot ScenariosRevenue |
| DRG groupers and casemix (0.61.0) | Build list A (Lance 6–7 Dec 2026); casemix funding by country | ADR 0078; Modules/Drg (Grouper, DrgService), Web/Api/DrgEndpoints.cs, Web/Integration/CodingDrgLink.cs, pages/Drg.tsx, 61-drg.sql; tests DrgTests; robot ScenariosDrg |
| Public health, infection control and immunisation (0.64.0) | Build list A public health, B5, B10 (grouped release, Lance 12 Dec 2026) | ADR 0081; Modules/PublicHealth (PublicHealthService, InfectionService, ImmunisationService), Web/Integration/InfectionContacts.cs, Web/Api/PublicHealthEndpoints.cs, pages/PublicHealth.tsx, 64-publichealth.sql; tests PublicHealthTests; robot ScenariosPublicHealth |
| Supply and support services (0.65.0) | Build list A supply chain, B9, F6 (grouped release, Lance 12 Dec 2026) | ADR 0082; Modules/Services (SupplyService, JobService, DietService, TransportService), Web/Integration/BedCleaningLink.cs, Web/Api/ServicesEndpoints.cs, pages/Services.tsx, 65-services.sql; tests ServicesTests; robot ScenariosServices |
| Records and continuity (0.66.0) | Build list A scanning, downtime, retention; C11 (grouped release, Lance 12 Dec 2026) | ADR 0083; Modules/Records (ScanService, DowntimeService, RetentionService), Web/Integration/RecordsLink.cs (DowntimeGate, DowntimePack, RecordsWorker), Web/Api/RecordsEndpoints.cs, Web/Pdf/CoverSheetPdf.cs, pages/Records.tsx, 66-records.sql; tests RecordsTests; robot ScenariosRecords |
| Full DICOM services (0.67.0) | Build list A full DICOM (Lance 6 Dec 2026) | ADR 0084; Modules/Dicom (DicomNodeService, DicomQuery, DicomScu, DicomSr, DicomDeidentifier), Web/Integration/PacsDicomNode.cs, Web/Api/DicomEndpoints.cs (incl. DICOMweb), pages/Dicom.tsx, 67-dicom.sql; tests DicomTests, DicomNodeWebTests; robot ScenariosDicom |
| Multi-hospital (0.68.0) | Build list A per-hospital time zone/currency, staff and list separation; C15 usage reports | ADR 0085; Core/Organisation/SiteClock.cs, NzTime.FromLocalIn, Web/Api/HospitalEndpoints.cs (HospitalService), ED board + theatre lists filtered, pages/Hospitals.tsx; test HospitalWebTests |
| Analytics and dashboards (0.63.0) | Build list A (Lance 6–7 Dec 2026); hospital-wide figures, trends and targets | ADR 0080; Modules/Analytics (AnalyticsService), Web/Integration/AnalyticsMeasures.cs (measures + nightly worker), Web/Api/AnalyticsEndpoints.cs, pages/Analytics.tsx, 63-analytics.sql; tests AnalyticsTests; robot ScenariosAnalytics |
| Master patient index (0.62.0) | Build list A (Lance 6–7 Dec 2026); identities across systems, duplicate management | ADR 0079; Modules/Empi (Matcher, EmpiService), Web/Api/EmpiEndpoints.cs, pages/Empi.tsx, 62-empi.sql; tests EmpiTests; robot ScenariosEmpi |
| Patient gateway (DMZ), guided Setup by site size, licensed-only tables (0.42.0) | Spec section 4 (deployment, security: no internet-facing clinical server), Appendix C (licensed modules); agreed with Lance 3 Dec 2026 | ADR 0059; src/Gateway/BrightPAS.Gateway, Shared/PatientRoutes.cs, Shared/ModuleTables.cs, Web/Security/PatientGateway.cs, Setup Install/GatewayLink.cs, GatewaySteps.cs, SetupAnswers.cs, NasCredential.cs, Steps.cs (ApplySchemaStep) | BrightPAS.Gateway.Tests (routes, mutual TLS forwarding), PatientGatewayWebTests, PartialLicenceWebTests, GatewaySetupTests (SQL Server) |
