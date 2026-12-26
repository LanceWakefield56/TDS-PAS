# Backlog

Status: ☐ to do · ◐ in progress · ☑ done

## Phase 0 – Foundations (started 2026-11-02, specification v1.6 approved)
- ☑ Enable NuGet package access for the build environment (api.nuget.org, globalcdn.nuget.org)
- ☑ Test projects (xUnit) – 41 tests
- ☑ SQL Server 2022 test container + opt-in integration tests (`PAS_TEST_SQLSERVER`)
- ☑ Module framework: manifest, dependency resolution, safe disable, module loading, per-module schemas and migrations
- ◐ Identity: accounts, TOTP MFA + recovery codes, lockout, password policy, roles/permissions, break-glass, first-admin bootstrap, cookie sign-in, user administration ☑ · passkeys/FIDO2, force password change at first sign-in, break-glass screen ☐
- ☑ Audit: hash chain + SQL Server append-only ledger table + writer (ADR 0003)
- ☑ Organisation model + TDS default setup (Theatre 1 active, Theatre 2 inactive) + initial migration
- ☑ Patients module: register, NHI validation, MRN, duplicate checks (macron-insensitive), search, alerts, audit
- ☐ Messaging and workflow engine core: message store, queues, retry, dashboard
- ☑ UI shell (React + TypeScript): set-up wizard, sign-in + MFA, My work today, patients, user accounts, audit log
- ☑ Security, penetration and audit self-test (ADR 0007)
- ☐ Setup Centre (browser-based module installer) · ☐ messaging engine core · ☑ TDE + backups (spec 4.6, 0.41)
- ◐ IIS/TLS hardening scripts in Setup ☑ · app security headers ☑ · verification in sandbox ☐
- ☑ Guided platform installer: checks, IIS install + hardening, database + schema, first-admin code, web deployment to IIS, single-server mode, verbose logging (ADR 0006, 0008)
- ☐ Developer guide and data dictionary generation

## Increment 0.5.0 (done)
- ☑ Renamed to **BrightPAS**
- ☑ Licensing: signed licence files, installation code, online activation + licence server, read-only safety rule, Licence Manager (ADR 0009)
- ☑ Lab results module: HL7 ORU via MLLP/import, safe matching, unmatched queue, inbox + acknowledgement (ADR 0010)
- ☑ Theatre bookings module: lists, bookings, planned times, overrun/double-booking warnings, status flow, print
- ☑ Pre-admission forms module: secure patient link + DOB, PAQ-1 questionnaire, auto-flags, nurse triage, allergy → alert (ADR 0011)
- ☑ Estimates & invoices module: fee schedule, 40/20/remainder split, GST, numbering, payments, print
- ☑ Phone-friendly layout; Interfaces page; self-test covers new APIs and licence

## Increment 0.6.0 (done)
- ☑ SMS & email reminders module, Modica default + vendor choice in Setup (ADR 0012)
- ☑ Security testing built into every module, mapped to standards (ADR 0013)

## Increment 0.7.0 (done)
- ☑ Licence & modules redesign: one-click licence load with visible result; module states; guided set-up per module with live checks (ADR 0014)
- ☑ Referrals & waitlist module: intake, triage accept/decline, waitlist with priority targets and overdue flags, hold/resume/remove, book theatre from the waitlist, sync with theatre status, CSV export, patient panel
- ☑ Self-test fixes from the 0.6.0 sandbox log: separate rate limits for patient links and SMS callbacks; callback key checked before the licence; probe order and reporting

## Increment 0.8.0 (done)
- ☑ Organisation set-up: clinic details, rooms, clinician register, procedure catalogue; regular list templates; role editing; patient contact/GP editing (ADR 0015)
- ☑ Letters & documents with HealthLink REF^I12 (ADR 0016)

## Increment 0.9.0 (done)
- ☑ Booking calendar, clinic appointments, TeamUp booking fields; Rostering module (ADR 0017)

## Increment 0.10.0 (done)
- ☑ Secure exports (AES-256 ZIP, admin policy), security settings in-app (ADR 0018)
- ☑ Documents & scanning; identity corrections + merge (second-person check); wristbands & labels (Zebra); emergency transfer pack
- ☑ Roster swaps + Xero payroll export; NBRS extract; staff offboarding
- ☑ Credentialing module; Specialist/PA & patient portals module

## Increment 0.10.1–0.10.2 (done)
- ☑ No heaps, indexes, cross-module FKs, reporting views/procedures (ADR 0019); DYMO labels; 7-Zip link; clinicians/rooms by id

## Increment 0.11.0 (done)
- ☑ Password-protected PDF letters/reports (AES-256) alongside encrypted ZIP; OCR + per-patient document search (ADR 0020)
- ☑ Portal link by SMS (manual + automatic on booking); questionnaire and estimate acceptance in the patient portal

## Increment 0.12.0 (done)
- ☑ Messaging & integration engine (ADR 0021): message store, queues/retry/dead letter, dashboard, alerts, replay; MLLP, DICOM node, REST in/out, folders, SQL connector; HL7/FHIR/JSON/DICOM/CDA-XML/X12
- ☑ Visual flow designer + test harness; mapping designer with versions, second-person approval, rollback; translation tables
- ☑ MCP server (read-only, no content); AI troubleshooting assistant (opt-in, de-identified) + built-in explainer

## Increment 0.12.4 (done)
- ☑ Test robot with virtual devices and outside systems (ADR 0024); fixes it found (send test 500, anaesthetist forms, typed-address guards, accessibility)

## Next
- ☑ Languages – 0.43.0 (ADR 0060): 16 languages, picker for staff and patients, translator download/upload, organisation translations
- ☑ Money, tax and time zone by country – 0.44.0 (ADR 0061): Administration › Regional settings (country, currency, tax name, time zone); per-hospital time zone with multi-hospital (0.49)
- ☑ Country packs NZ, AU, UK, US – 0.45.0 (ADR 0062): health number checks (NHI, Medicare/IHI, NHS number, MBI), postcodes, phone codes, emergency numbers
- ☑ Patient documents in the patient's language – 0.46.0 (ADR 0063): preferred language, consent + statement PDFs (Latin-alphabet languages), right-to-left screens
- ☑ FHIR R4 read API + SMART Backend Services – 0.47.0 (ADR 0064): Patient, Practitioner, Organization, Location, AllergyIntolerance, Appointment
- ☑ Single sign-on (any OIDC), audit copy to SIEM (syslog/file), data residency register + strict switch, accessibility statement – 0.48.0 (ADR 0065)
- ☑ Web farm (background-jobs lease, shared sign-in state, shared keys), servers on System health, hospital number prefix, load test tool – 0.49.0 (ADR 0066)
- ☑ Compliance controls map (ISO 27001, NZISM, ISM, DSPT, HIPAA) with live state, privacy requests register with legal due dates, patient's copy – 0.50.0 (ADR 0067)
- ☑ Integration engine formats: CSV/delimited, Excel, Word, PDF in folders and mappings – 0.51.0 (ADR 0068)
- ☑ Scheduled batch jobs (SSIS-style ETL) – 0.52.0 (ADR 0069)
- ☑ Pre-admission consent confirmed on admission (patient signs again, NZ right 6 checklist, anaesthetist's consent, theatre warning/gate) – 0.53.0 (ADR 0070)
- ☑ Emergency department module: board, book in, triage 1–5, bays, seen, decision to admit, outcomes, figures, targets – 0.54.0 (ADR 0071)
- ☑ Bed management and admissions: wards/beds, bed states, bed requests, admit/move/discharge, bed board, waits, occupancy, ED link – 0.55.0 (ADR 0072)
- ☑ Outpatients and telehealth: clinics, sessions, booking, video/phone visits, did-not-attend, outcomes, follow-ups due, beds link – 0.56.0 (ADR 0073)
- ☑ Pharmacy: stock by location and batch, expiry, receive/move/waste/count, controlled drug register, requests with pharmacist check, alerts, figures – 0.57.0 (ADR 0074)
- ☑ Radiology (RIS): orders, vetting, room booking, examination (dose, contrast, pregnancy check), reports, critical results, addenda, turnaround, PACS link – 0.58.0 (ADR 0075)
- ☑ Laboratory (LIS): orders, collection, receipt/rejection, bench and analyser-file results, flags, critical results, amendments, QC with Westgard limits, turnaround, results inbox link – 0.59.0 (ADR 0076)
- ☑ Revenue cycle by country: payers, fee schedules (CPT/HCPCS, MBS), charges, claim checks, US 837P / AU Medicare / CSV claim files, 835 remittance, denials, appeals, write-off, ageing – 0.60.0 (ADR 0077)
- ☑ DRG groupers and casemix: grouper versions per country, licensed DRG tables and rules (CSV), grouping coded episodes, same-day/short/long-stay weights, funding, official grouper export/results, casemix figures – 0.61.0 (ADR 0078)
- ☑ Master patient index (EMPI): other systems' numbers, weighted matching, review list, automatic linking (off by default), duplicate scan into the merge check, cross-reference – 0.62.0 (ADR 0079)
- ☑ Public health, infection control and immunisation: notifiable diseases with due times and files, organisms, isolation alerts, outbreaks, contact tracing from the bed history, immunisations with register files – 0.64.0 (ADR 0081)
- ☑ Supply and support services: ward supplies with par levels and top-up requisitions, porter and cleaning jobs with response times (bed cleaning from the bed board), diet orders with IDDSI levels and the meal list, patient transport and ambulance handover – 0.65.0 (ADR 0082)
- ☑ Records and continuity: scanning with cover sheets and a scan folder, downtime (read-only mode, paper recovery list, protected downtime packs), retention rules by country with review, archive and two-person destruction – 0.66.0 (ADR 0083)
- ☑ Full DICOM services: node with store, query, retrieve (C-MOVE/C-GET), worklist, MPPS, TLS; echo/send/query/retrieve to other nodes; DICOMweb; SR; de-identified copies – 0.67.0 (ADR 0084)
- ☑ Multi-hospital: time zone and currency per hospital, staff by hospital, lists separated by hospital, use and licence per hospital – 0.68.0 (ADR 0085)
- ☑ Orders and decision support: order entry to LIS/RIS/pharmacy, order sets, care pathways with variances, VTE/falls/sepsis/readmission alerts – 0.69.0 (ADR 0086)
- ☑ Medical specialties 1: maternity, intensive care (SOFA, fluids), oncology (BSA doses, second check, MDT), mental health (legal status, risk, HoNOS, leave) – 0.70.0 (ADR 0087)
- ☑ Apps and devices: staff app (messages, on-call paging with escalation), patient kiosk (check-in, directions, interpreters), nurse call, locations and wearables – 0.73.0 (ADR 0090)
- ☑ Flow, community and care: command centre with escalation level, home care and virtual wards, end of life (care plans, resuscitation decisions, deaths, mortuary, donation), chaplaincy, volunteers and feedback – 0.74.0 (ADR 0091)
- ☑ Security hardening and test robots: attack tests and robot (roles, fuzzing, sessions, floods, hospitals), GUI flows robot, SQL Server lockdown + TDE + encrypted backups, Galactica Vault, signed program-file check – 0.78.0 (ADR 0095)
- ☑ People-proofing, service and adoption (0.79.0, ADR 0096): SQL Server private port, brute-force/decryption attack tests, security awareness (lessons, practice phishing, report button, unusual-activity alerts, link warnings), training/LMS, IT helpdesk, data migration, Oracle/SAP/Workday journal and time files. Open: translated Word guides, remote-support tools, direct ERP APIs.
- ☑ Blood tests, booking and training suite (0.80.0, ADR 0097): lab requests to outside labs (NZ form, barcode, tube labels, HL7 orders, custom sheets, copies, release to portal, standing orders), LIS ranges/delta/panels, short-notice list, online booking for patients and rooms, in-screen tutorials (show me, guide me, practice), learning paths, ability tests, certificates, manager view. Open: HealthLink eOrder, recall texts, theatre self-booking, editable tutorials.
- ☑ Security and access (0.86.0, ADR 0103): passkeys, smart card and badge tap-and-go sign-in, SCIM 2.0 user sync, access reviews, privileged accounts list, auto-lock of unused accounts, key rotation + optional Azure Key Vault, vulnerability report and code-signing hook in each release. Open: buy a code-signing certificate, independent pen test, real card-reader test on site, manager emails for reviews.
- ☑ Research 1 (0.88.0, ADR 0105): study register (ANZCTR, ClinicalTrials.gov, EU), ethics/locality/Māori consultation approvals with reminders, research consent with re-consent and withdrawal scope, research contact preference, eligible patients from theatre bookings, participant banner, study visits with sponsor/hospital billing split and who pays, Māori data sovereignty report, publications. Not done: live registry link, emailed reminders, diagnosis/lab eligibility, sponsor invoicing (0.89).
- ☑ Loose ends (0.90.0, ADR 0107): HealthLink order checks (HISO 10008.2) and acknowledgements read back, CIOMS I safety reports by email/Outlook draft/download for Medsafe CARM, sponsor or ethics, patient gateway failover to standby servers, Always On listener and failover readiness, smart card authority and check my card, robot sign-in pacing. Not done: live HealthLink test with a laboratory, NZPOCS mapping, E2B/MedDRA, staff-side DR switch-over, failover tried on a real availability group, real card reader test.
- ☑ Policies and accreditation (0.92.0, ADR 0109): policy files with version history, second-person approval, reviews, weekly reminder and search inside files; standards with clause lists (Ngā Paerewa, ISO), evidence, gap list, corrective actions and evidence pack. Not done: approval in several steps, sign-in for outside auditors, SharePoint documents in search or the pack, check of the clause lists by an accreditation consultant.
- ☑ Reaction reports to Medsafe (0.93.0, ADR 0110): any patient, from the record, emailed as a PDF or recorded as sent another way, with follow-ups and an allergy alert. Not done: E2B files (Medsafe does not take them yet), MedDRA coding, medical device reports, reading Medsafe's reply email.
- ☑ Aged care and rehab (0.91.0, ADR 0108): residents, level of care, interRAI due dates and results (typed or CSV), signed care plans with reviews; rehab episodes, goal attainment scoring, therapy, measures, team meetings, outcomes report. Not done: interRAI assessments inside BrightPAS (needs an interRAI vendor licence), live link to the national interRAI system, AROC submission file, subsidy claims and resident accounts, check by an aged care provider.
- ☑ Research 2 (0.89.0, ADR 0106): trial adverse events with SAE/SUSAR clocks (sponsor 24 h, regulator 7/15 days), trial kits with blinded labels, excursions and audited unblinding, biobank with positions and consent checks, research budgets and sponsor invoices, REDCap/ODM exports, outside monitor access, trusted research environment (counts only, small cells hidden), OMOP exports. Not done: electronic regulator/sponsor submission, MedDRA coding, IWRS, temperature/freezer feeds, sample labels, invoices to Xero, live REDCap API, record-level TRE, fuller OMOP tables.
- ☑ Deployment (0.87.0, ADR 0104): code signing (Azure Trusted Signing support + BrightPAS self-signed certificate with Group Policy guide), Setup database / admin / silent-package commands (Intune, SCCM), print locations for Citrix and shared desktops, Linux container image, docker-compose, Kubernetes files, hosted one-database-per-customer overlays. Not done: MSI, shared-database multi-tenancy, OCR on Linux.
- ☑ Resilience (0.85.0, ADR 0102): business-chosen critical systems recovery order with recovery mode and runbook, recovery log and report, disaster recovery drills, server drain + /health/ready + Setup rollback, /metrics and alert rules, Setup training copy with made-up patient details. Open: automatic failover orchestration, OTLP push, paging on alerts, scrubbing free-text notes in training copies.
- ☑ Clinical safety (0.84.0, ADR 0101): medicines reconciliation on admission and discharge, family violence/child protection screening (private notes), restraint and seclusion register, clinical photos (location data removed, encrypted), theatre utilisation and suggested list order. Open: NZePS/GP medicines link, sending safeguarding referrals, automatic wound measurement.
- ☑ AI and devices (0.83.0, ADR 0100): AI assistant (summaries, questions, draft notes and orders with sources; built-in, on-site or de-identified cloud engine), smart pumps (library, limits, rate, HL7 message, events), alarm routing with escalation, dispensing cabinets. Open: live pump server, Vocera/Ascom phones, live cabinet interface, free-text notes to AI, placing drafted orders.
- ☑ Equity, funding and workplace (0.82.0, ADR 0099): funding eligibility + non-resident accounts, whānau/iwi/ethnicity + equity report, Australian billing (PL, fund terminals, PBS), ward audits, visitors with outbreak limits, staff health. Open: live HICAPS/Tyro/Easyclaim, PBS online claiming, family safety net, Hand Hygiene NZ upload, wider equity measures.
- ☑ Patient engagement (0.81.0, ADR 0098): e-signature on any document (in person or portal link), contact centre (calls, web chat, campaigns), proxy portal access, medical certificates, third-party record requests with withheld pages and a second-person check, US certification self-check. Open: C-CDA, Bulk FHIR, Direct, eCQM; word-level redaction; proxy requests/uploads.
- ☐ .NET obfuscation (commercial tool) and code signing certificate – 0.84 Deployment
- ☑ Quality and costing: data quality scores, benchmarking against peer figures, patient-level costing with margins, registry submissions (joint, hernia, colonoscopy), population health (overdue screening and follow-up, risk, social needs, outreach), electronic public health reporting (lab results → notifications, HL7 v2/FHIR) – 0.77.0 (ADR 0094)
- ☑ Reporting platform: report builder (datasets, filters, grouping, saved and shared reports, CSV/Excel), data warehouse with Power BI/Tableau files, data governance (catalogue, restricted datasets, access requests), government returns for AU/UK/US – 0.76.0 (ADR 0093)
- ☑ Interoperability: national record exchange (FHIR document summaries out, received summaries for review, opt-outs), terminology service (code systems, value sets, maps), openEHR compositions – 0.75.0 (ADR 0092)
- ☑ Surgical and clinic packs: gynae, general surgery, endoscopy, urology, orthopaedics, ENT, eye, plastics, vascular, paediatrics, dental, physiotherapy forms and scores – 0.72.0 (ADR 0089)
- ☑ Medical specialties 2: renal dialysis (URR, Kt/V), blood bank and transfusion (compatibility, two-person bedside check), cardiology (devices, CHA₂DS₂-VASc), medicine scores – 0.71.0 (ADR 0088)
- ☑ Analytics: daily figures across modules, trends, green/amber/red targets, personal and shared dashboards, CSV export – 0.63.0 (ADR 0080)
- ☐ Consent: observers/tissue choices on the patient's home link; separate anaesthetic information sheet
- ☐ Full build list, in order (clinical, IT, informatics, research and software gaps approved by Lance 7 Dec 2026): see docs/build-list.md
- ☐ Integration next: per-job watermarks, lookups/joins, several destinations, full DICOM services (C-FIND/MOVE/GET, MPPS, DICOMweb, SR)
- ☐ Privacy next: retention review list, Matariki dates, HISO 10029 column, PIA templates
- ☐ Multi-hospital next: per-hospital time zone and currency, staff and lists separated by hospital in one database, shared rate limits, read replicas for reports
- ☐ Next for government buyers: SAML 2.0, SCIM provisioning, external WCAG 2.2 audit, per-hospital residency
- ☐ FHIR, next: write (create/update) with clinical approval, Encounter/Observation/Condition/DocumentReference, SMART App Launch for staff apps, Bulk Data export ($export), country profiles (NZ Base, AU Core, UK Core, US Core) validation
- ☐ Documents, next: fonts for Chinese/Japanese/Korean/Hindi and Arabic shaping in PDFs, letters and estimates in the patient's language, Setup.exe messages translated, reminder messages per language
- ☐ Country packs, next: ethnicity code sets per country (NZ HISO 10001 only today), record number prefix (TDS…) configurable, claims/coding per country (with revenue cycle), address lookup per country
- ☐ Global plan (agreed with Lance 6 Dec 2026, plan doc https://claude.ai/artifact/FU3CequNRhKSFdjuMbLf6M): 0.44 currency, tax, locale and time zone per site; 0.45 country packs (NZ, Australia, then UK, US); 0.46 letters, PDFs, emails, SMS, installer and guide in any language + full right-to-left layout; 0.47 FHIR R4 + SMART on FHIR; 0.48 SSO, audit export, data residency, WCAG 2.2 AA; 0.49 scale-out and multi-hospital separation, load tests; 0.50 compliance evidence (ISO 27001, NZISM, ISM, DSPT, HIPAA) + privacy tools; 0.51–0.52 integration engine (any format incl. full DICOM)
- ☐ New modules after the plan: emergency department, bed management (ADT), outpatients/telehealth, pharmacy, radiology (RIS), laboratory (LIS), revenue cycle per country, DRG groupers, enterprise patient index, analytics/national returns, public health, supply chain, scanning, downtime copy; specialties (maternity, ICU, oncology, mental health, renal, blood bank, CSSD, cardiology, then the rest) and surgical packs for every specialty
- ☐ Languages follow-ups: professional translation + clinical review per language; whole-sentence keys where bold/links split a sentence; server messages, letters and PDFs (0.46)
- ☐ Test robot: calendar day columns with many overlapping bookings are unreadable (text cut to "0 T…") – needs a denser layout or a list view for busy days
- ☐ Test robot: DICOM C-ECHO/C-STORE virtual modality; REST interface (key) and folder interfaces; questionnaire completed end to end by the virtual patient; reset-demo option
- ☑ Assets & CSSD (spec 7.9) – 0.13.0 (ADR 0025)
- ☐ Assets & CSSD follow-ups: confirm Belimed WD 290 IQ log layout with a real file; scan trays at the theatre case screen; Xero API push for bills; ultrasonic cleaner cycles; label stock layout check on the real Zebra
- ☑ Clinical record (eMR) – 0.14.0 (ADR 0026)
- ☑ Endoscopy – 0.15.0 (ADR 0027)
- ☑ Endoscopy follow-ups – 0.15.1: NBSP extract, report to GP by HealthLink, drawing on pictures, 4K/MP4, TIFF
- ☐ Confirm CV-1500 DICOM options with Olympus NZ; confirm NBSP extract layout with the National Screening Unit
- ☑ BrightPAS Scribe foundations – 0.16.0 (ADR 0028)
- ☐ Scribe next: PAS-SPEECH server build and accuracy testing, NZMT dose checking, speaker diarisation, confirm Medow API
- ☑ Devices & SaferSleep foundations – 0.17.0 (ADR 0029)
- ☑ Monitor feed checked against the CARESCAPE Gateway Technical Manual: GE mnemonics/units, back-collection, DST repeated hour – 0.19.1
- ☑ Clinical coding and statutory reporting (spec 7.11): coder workbench, edit checks, advice library, NMDS load file, NBRS batches – 0.20.0 (ADR 0033)
- ☑ Endoscopy video retention 30 days with AES-256 archive to share/USB – 0.20.0
- ☑ Procedure estimates (TDS Estimates v1.5 moved in): builder, price list, add-ons, templates, PDF, email with hold and right-recipient checks, Incisive, imports – 0.21.0 (ADR 0034)
- ☑ Estimate follow-up statuses (accepted, declined, insurer approval, deposit paid, booked, invoiced, expired), chase and expiry lists, estimate → Billing invoice, report – 0.33.0 (ADR 0046)
- ☐ Estimates next: layout builder; standalone app on a shared library; open business items (Incisive naming, SMTP, Veins/skin graft/Dr Butcher/MyoSure fees, costing defaults)
- ☑ Triage & suitability (spec 7.25): risk profile and scores, versioned rules with clinical approval, re-triage, sign-off, booking hold – 0.22.0 (ADR 0035)
- ☑ Medicines & medicine safety: medicines list (starter list, TDS list and NZULM import with saved layouts, barcodes), versioned clinician-approved dose limits / allergy groups / cross-reactions / interactions, checks when charting (Advise/Enforce, override reasons), allergy links, report – 0.27.0 (ADR 0040)
- ☑ Bookings from specialists' rooms: portal requests with files, booking office review (points to check, questions, patient match/register, accept onto the waitlist, decline), JSON/HL7 REF^I12 file import and watched folder, optional rooms email – 0.28.0 (ADR 0041)
- ☑ E-consent and patient education: versioned clinician-approved information sheets, consent per booking sent by secure link, read/ask/sign (or representative, interpreter), paper scan, signed PDF in the record, confirm on the day (theatre check), withdraw, optional gate – 0.29.0 (ADR 0042)
- ☐ Consent next: TDS surgeons write and approve their own sheets; translated sheets (te reo Māori and others); anaesthesia consent sheet; surgeon e-signature; consent started from the specialist portal; clinical and legal review of the wording and process
- ☑ Online payments and statements: payment links (date of birth), Windcave hosted page or simulator, results read back from the provider, applied to invoices oldest first, needs-attention list, statement runs by email/text/post with payment links – 0.30.0 (ADR 0043)
- ☑ Refunds from BrightPAS, payment plans, automatic monthly statement runs, overdue reminders, insurer shortfall statements – 0.32.0 (ADR 0045)
- ☐ Payments next: Windcave merchant agreement and UAT test (including the refund permission on the REST user)
- ☐ Rooms bookings next: rooms pick a theatre slot from TDS's free time; HL7 ACK/RRI back to practice systems
- ☑ Prescribing and barcode medicine checks: medicine chart (orders), barcode check when giving (wristband, GS1 pack, expiry, order; Off/Advise/Enforce), report, take-home prescriptions with NZePS barcode, NZePS client (FHIR) / simulator / folder copy – 0.31.0 (ADR 0044)
- ☐ Prescribing next: Health NZ NZePS agreement, conformance testing and keys; confirm the prescription id generator; dispensed status back from NZePS; scan-to-chart from the pack barcode alone; regular-order dose times on the chart
- ☐ Medicines next: NZ Formulary licence check; TDS clinicians approve the medicine rules; confirm the NZULM file layout
- ☑ Triage: early warning score on the day (EMR observations) and anaesthetist video/phone review booking – 0.36.0 (ADR 0049)
- ☐ Triage next: TDS's anaesthetists agree and approve the rules and EWS thresholds; send review invitations by SMS/email
- ☑ Patient journey, My list, theatre day board, simpler menu – 0.23.0 (ADR 0036)
- ☑ Post-op follow-up and SSI surveillance (spec 7.26) – 0.24.0 (ADR 0037)
- ☐ Follow-up next: clinical approval of the script, warning rules and plans; HQSC programme data specification check before any submission; PROMs (with the form designer)
- ☑ Outbox hold/undo/release/send now, wrong-recipient recall and correction, right-recipient checks (7.19–7.20) – 0.25.0 (ADR 0038)
- ☑ De-identified reporting (7.21) – 0.25.0
- ☑ Form designer and import from CSV / FHIR / fillable PDF (7.23) – 0.25.0
- ☐ 0.25 next: scanned/Word form import with AI field detection; handwriting extraction from completed paper forms; SharePoint bulk import; body maps, photos, drawn signatures; designer forms on the patient portal/kiosk; scheduled saved reports; reporting replica; image de-identification
- ☑ Claims (prior approvals, claim files/portal, remittances), Xero (file and API), EFTPOS (manual/simulator), NHI/HPI lookups with file fallback – 0.26.0 (ADR 0039)
- ☑ Direct claiming (simulator + FHIR client), linked Windcave EFTPOS terminal with refunds to card, credit notes, Xero contact matching and credit notes – 0.34.0 (ADR 0047)
- ☐ 0.34 next: provider agreements and exact API layouts with ACC, Southern Cross and nib (then test the FHIR client against each); Windcave HIT merchant agreement and UAT test; Verifone; Health NZ NHI/HPI integration agreement and conformance testing; NHI search by name
- ☐ Coding next: obtain the Health NZ clinical code table and code tables (purchaser, specialty, facility, domicile, CPAC); NBSP extract layout; AR-DRG/WIES grouping if a contract needs it; NNPAC if TDS reports outpatient events
- ☐ Optional: ADT to the CARESCAPE Gateway so monitors can "Request Admit" the patient by unit and bed
- ☐ Devices next: capture real CARESCAPE Gateway messages and adjust the mapping; agree the anaesthetic record profile with SaferSleep; clinical sign-off of chart intervals and plausibility limits; Olympus tower status on the Monitors page; overdue-validation prompt on the whiteboard
- ☑ Import from file / watched share for every inbound connection – 0.18.0 (ADR 0030)
- ☐ Check offline import against real sample files (Delta lab queue, CARESCAPE export, Olympus USB export, SaferSleep export)
- ☑ CSSD steriliser cycle records from USB / log folder with curve and plateau checks – 0.19.0 (real Sterilizer 1 files)
- ☑ Daylight saving and leap years handled throughout – 0.19.0 (ADR 0032)
- ☑ Quality, incidents and complaints (spec 7.12, 7.14) – 0.19.0 (ADR 0031)
- ☐ Quality next (with the form designer, 0.25.0; SSI done in 0.24.0): patient surveys/PROMs, SSI surveillance, M&M review, PDSA cycles, internal audit forms; HQSC/ACC notification files when formats are confirmed
- ☑ Messaging: workflow tasks, timers and escalation; MLLP/DICOM over TLS; MWL/MPPS with TLS – 0.35.0 (ADR 0048)
- ☐ Messaging next: drag lines in mapper, C# extension scripts; confirm TLS support with each partner (lab engine, towers)
- ☐ PDF for remaining reports (NBRS problems list, payroll summary, audit extracts); letters PDF attached to HealthLink/email sends
- ☐ Confirm NBRS file layout with Health NZ; confirm Xero payroll import format (or Xero Payroll API)
- ☐ HealthLink: confirm message profile + EDI accounts with HealthLink; live test via the messaging client
- ☐ Sandbox: verify reminders UI end-to-end on Windows; live Modica test (needs Modica account + DMZ callback path)
- ☐ Modica REST v2 gateway; SMS delivery dashboards; te reo Māori templates (TDS to write/review)
- ☑ Dependency vulnerability scan in the release build (0.17.0)
- ◐ Security: SBOM in the build ☑ (0.41); TDE + backups ☑ (0.41); DAST (OWASP ZAP baseline) against the sandbox ☐
- ☐ Sandbox verification on Windows (IIS, PowerShell, MLLP) from Lance's logs
- ☐ MLLP over TLS; HL7 ORM orders out; lab inbox per requesting clinician (HPI CPN on user accounts)
- ☐ Xero export of invoices; ACC/insurer claim formats; refunds/credit notes
- ☐ Drag-and-drop theatre list ordering; theatre utilisation report; surgeon/anaesthetist as user links
- ☐ Production vendor key pair (Lance) + code signing of Setup.exe
- ☐ Passkeys/FIDO2, Setup Centre, messaging engine core

## Later phases
See the specification, section 11 (Delivery roadmap).
- ☑ Imaging (PACS): DICOM X-rays/scans with patient and episode, upload/CD/ZIP and watched folder, matching by request number or NHI + date of birth, To match, requests, browser viewer, export – 0.37.0 (ADR 0050)
- ☑ Ward & nursing: staffing per list against the roster, handover sheet, food orders and kitchen sheet, discharge delays and capacity report, nursing pathways with variances, staff records and confidential staff health, equipment loans – 0.39.0 (ADR 0055)
- ☑ Allied health and specialist nurse registers; Ward & nursing per campus; roster shifts carry a campus – 0.39.0 (ADR 0055)
- ☐ Enterprise path (ADR 0056): inpatient wards and beds (ADT, bed board), campus-scoped access, time zone/country packs, single sign-on, several web servers with worker leases, outpatient clinics, eMAR, ED, pharmacy, FHIR R4 API
- ☑ Phone access and security: patient detail on lists by role, views logged, My day (installable, nothing stored), roster roles, Microsoft 365 sign-in, access from outside with on-site-only areas, no calendar feeds – 0.40.0 (ADR 0057)
- ☑ E-consent: quick ticks lost a section ("Read 7 of 8") – real concurrency bug, fixed in 0.41.0
- ☑ Backups with restore test, TDE, key recovery, System health, SBOM, support runbook, go-live checklist – 0.41.0 (ADR 0058)
- ☑ Patient-facing split: patient gateway server in a DMZ (Cloudflare Tunnel, mutual TLS to port 8443, patient addresses only), guided Setup by site size and role with answer files, NAS sign-in without a domain, licensed-only tables – 0.42.0 (ADR 0059)
- ☐ 0.43 scale-out (large/enterprise): 2+ app servers behind a load balancer (Data Protection keys in the database, background jobs run once, shared files, distributed rate limits), SQL Always On, several gateways, SIEM log forwarding, AD CS certificates
- ☐ 0.44 multi-site and NZ public hospital readiness: module-by-module site audit, site-scoped permissions, site switcher, per-site settings, cross-site reporting; HISO 10029, HIPC 2020, Health NZ integrations, ethnicity data protocols, accessibility
- ☐ Pen test both servers (main + gateway) before go-live with outside patient links
- ☐ Go-live: install 0.41 on the Windows test VM and fix what Lance's logs show; full robot on Windows; independent penetration test; code signing; PIA
- ☐ TeamUp import: check a real TeamUp export (columns, custom fields, sub-calendars), then import future bookings with column mapping, preview and NHI matching
- ☐ Phone access next: push notifications for list changes (no patient details in the message), passkeys for phones, per-user device registration, Cloudflare Access JWT check as a second layer
- ☑ Look & tips (themes, text size, tip bubbles, Ctrl+K Go to) and Move the database (another SQL Server or PostgreSQL preview) – 0.38.0 (ADR 0051)
- ☐ PostgreSQL next: upgrade scripts for PostgreSQL (so upgrades need no move), reporting views on PostgreSQL, full robot run on PostgreSQL before any clinic uses it; Setup option to install against PostgreSQL
- ☐ Imaging next: GE (or other) DICOM link – C-STORE in, Modality Worklist from requests, MPPS; fo-dicom.Codecs for JPEG lossless/2000; measuring with pixel spacing; radiology report import (HL7 ORU); send images to a GE PACS (C-STORE out) or query/retrieve
