# Changelog

## 0.93.0 – (not yet released) – **Reaction reports to Medsafe**
- **Report a reaction (ADR 0110, guide H110, part of Medicines):** doctors, nurses, pharmacists and quality managers can report a suspected reaction to a medicine or vaccine for any patient, from the patient's page or the new Reaction reports page. Before this, only research participants' reactions could be reported.
- **Less typing:** medicines already on the record (given here, on the chart, taken at home) are added with one press. Allergies, weight and the reporter's details are filled in.
- **Sending:** BrightPAS emails the PDF to Medsafe, makes an Outlook draft, or opens Medsafe's web form; each report sent is recorded. A change after sending asks for a follow-up report that quotes Medsafe's reference.
- **Privacy:** the report shows initials, age and sex. The NHI and date of birth are added only when ticked. Test patients can't be emailed to Medsafe.
- **Allergy alert:** make one from the report with one press (staff who may manage alerts).
- Reports not yet sent show on My list. New permission medicines.reactions.
- Medsafe can't take electronic (E2B) files from hospitals yet; the report is a PDF.
- Smart pumps: a half-typed dose is no longer sent for checking while you type.
- Demo reports, tests (ReactionTests, ReactionWebTests) and robot area "Reaction reports" (2 steps).

## 0.92.0 – (not yet released) – **Policies and accreditation**
- **Policies and procedures (ADR 0109, guide H109, part of Quality):** upload the documents themselves (PDF, Word, Excel, PowerPoint, pictures) with full version history. A second person approves each version; staff only ever see the current one. Files with macros are refused.
- **Find a policy:** a new page for all staff with search in titles and inside the files; capitals and macrons don't matter. Documents can be kept to managers only.
- **Reviews:** a list of what is due or waiting, reviews recorded with their result, and one reminder email a week if you want it.
- **First load:** upload many files at once; BrightPAS guesses the code, title and version from each file name for you to check.
- **Accreditation (new licence "accreditation"):** ten starter clause lists (Ngā Paerewa, ISO 9001 and 14001 in the old and new editions, 27001, 15189, 13485, 45001, 22301) or your own; evidence, your own assessment and an owner for each clause; a gap list; corrective actions; and a password-protected evidence pack for auditors.
- Standards are copyright: BrightPAS holds clause numbers and our own short descriptions only. Each hospital needs its own copy, and should check the clause list against it.
- Demo policies and standards, tests (AccreditationTests, AccreditationWebTests) and robot area "Policies and accreditation" (5 steps).

## 0.91.0 – (not yet released) – **Aged care and rehab**
- **Aged care (ADR 0108, guide H108, licence "agedcare"):** residents with room, level of care, funding, agreement and attorney; a due list for interRAI assessments (21 days, then 6 months, sooner after a change in condition), care plans and reviews – all periods can be changed.
- **interRAI results:** typed in, or brought in from a file that is checked before anything is saved. BrightPAS holds no interRAI questions or scoring, because those need a licence from interRAI; assessments stay in the approved interRAI system.
- **Care plans:** initial and long-term plans with versions, signed by a nurse; flagged areas the plan doesn't cover are listed.
- **Rehabilitation (licence "rehab"):** episodes, the patient's goals in their own words with goal attainment scoring, therapy time against a weekly target, outcome measures (FIM totals only), team and family meetings, and an outcomes report with CSV.
- Demo residents and rehab patients, banner on the patient record, tests (AgedCareTests, AgedCareWebTests) and robot area "Aged care and rehab" (6 steps).
- **Notes for developers and a full data dictionary:** a plain note on every class, table, column, longer function and screen; a developer guide, a code guide with one page per project, a list of all web addresses, and a data dictionary of every table and column made from the code (also as Excel in each release). `scripts/generate-docs.sh` rewrites them; the tests and the release script stop a build when a note is missing. No change to how BrightPAS works.

## 0.90.0 – (not yet released) – **Loose ends**
- **HealthLink lab orders (ADR 0107, guide H107):** orders are checked against HISO 10008.2 before they are sent (NHI, requester, laboratory's HealthLink account, coded tests) – "Check the order message" shows the order and any problems. The laboratory's acknowledgements are read from its HealthLink inbox folder and mark each order accepted or rejected with the reason; a rejected order can be sent again.
- **Safety reports for Medsafe:** the CIOMS form (the international adverse reaction report) as a PDF for any trial adverse event, with the suspect medicine details; email it to Medsafe CARM (carmreport@health.govt.nz), the sponsor or ethics, or make an Outlook draft – it is recorded as sent. Reports sent by the CARM web form, Ethics RM or EFT record how.
- **Automatic failover:** the patient gateway switches to a standby server when the main one stops and back again after 30 seconds (Setup `gateway-package --standby-address`, `gateway-standby`). Setup `--sql-listener` connects through an Always On listener; System health › Resilience says whether automatic database failover is ready and what is missing.
- **Smart cards:** set the card authority that issues staff cards; "Check my card" shows what the server reads from a card and why it would or wouldn't sign in. Setup now sets IIS to accept card certificates on the card sign-in address only.
- **Robot:** sign-ins are paced (4 a minute) so the robot no longer trips the sign-in limit. New robot area "Loose ends" (2 steps); tests for HealthLink checks and acknowledgements, CIOMS, gateway failover, standby files, listener connection strings, failover readiness and smart cards with made-up certificates.

## 0.89.0 – (not yet released) – **Research 2**
- **Trial adverse events (ADR 0106, guide H106, licence "trialsafety"):** record adverse events in participants; SAEs and SUSARs worked out from seriousness, causality and expectedness; sponsor 24-hour and regulator 7/15-day clocks (Medsafe, TGA, MHRA, FDA) with overdue warnings and a report text for the sponsor's form.
- **Trial medicines (licence "trialmeds"):** kits kept apart from hospital stock with blinded labels; dispense by kit, returns, destruction and accountability; temperature excursions quarantine kits until the sponsor decides; emergency unblinding needs a reason and is logged.
- **Samples and biobank (licence "biobank"):** samples by freezer, rack, box and position, every move logged; future-use samples need consent; withdrawing consent flags samples to destroy straight away.
- **Research finance (licence "researchfinance"):** study budgets and grant lines against the work done; sponsor invoices made from sponsor-paid study visit items, each item billed once.
- **Research data (licence "researchdata"):** REDCap and CDISC ODM exports for sponsors; outside monitors see one study (initials and year of birth) until a set date; a trusted research environment that gives counts only, with groups under 5 hidden; OMOP exports with test patients left out.
- New role Research monitor (demo user `monitor`), demo data, tests (Research2Tests, Research2WebTests) and robot area "Research 2" (6 steps). This completes the build list.

## 0.88.0 – (not yet released) – **Research 1**
- **Research studies (ADR 0105, guide H105, licence "studies"):** a study register linked to ANZCTR, ClinicalTrials.gov and EU registries; ethics, locality and Māori consultation approvals with 60-day end reminders; a study can't recruit without current approvals.
- **Research consent:** enrol on the current consent form only; a new form version flags everyone for re-consent; withdrawal records how far it goes (no more visits, no more data, remove everything); "happy to be contacted about research" per patient.
- **Finding patients:** patients booked for theatre who match age, sex and procedure – people who said no are left out, every search is recorded; BrightPAS suggests, the team decides.
- **Participant banner** on the patient record (study, number, arm, investigator, re-consent needed).
- **Study visits (licence "studyvisits"):** visits from the protocol schedule with windows; each test marked sponsor or hospital paid; out-of-window visits need a note; billing split report and a "who pays" check for billing staff.
- **Māori data sovereignty and publications:** CARE statement, governance group, Māori participants, publications acknowledging Māori participation and results shared back.
- New role Research coordinator (demo user `research`), demo studies, tests (StudiesTests, StudiesWebTests) and robot area "Research" (6 steps).

## 0.87.0 – (not yet released) – **Deployment**
- **Code signing (ADR 0104, guide H104):** releases are signed – with Azure Trusted Signing once it is bought, and until then with the BrightPAS self-signed certificate. The public certificate and a short Group Policy guide for hospital IT come with each release.
- **Silent installs:** `Setup.exe silent-package` makes an Intune / Configuration Manager package (install, uninstall, detection rule) from saved answers. `Setup.exe database` sets up just the database, on Windows or Linux.
- **Command-line support:** `Setup.exe admin` – status, users, unlock, reset two-step sign-in, deactivate/activate, settings – works when the website is down, every change audited.
- **Citrix and printers:** print locations give each area its own wristband and label printer; computers are found by address, or staff pick the location in the top bar (or a `?location=` link on Citrix).
- **Linux, containers and Kubernetes:** container image, docker-compose, Kubernetes files (database job, rolling updates, health probes, autoscaling, network policy), key protection by certificate on Linux.
- **Hosted service:** one database and one app copy per customer, made with a script; the customer shows on System health and monitoring.
- Demo print locations, tests (DeploymentWebTests, DeploymentSetupTests) and robot area "Deployment" (2 steps).

## 0.86.0 – (not yet released) – **Security and access**
- **Passkeys (base system, ADR 0103, guide H103):** sign in with a fingerprint, face or device PIN – nothing to type and nothing to phish. Each person adds their own under My sign-in.
- **Smart cards and badge tap-and-go:** staff smart card (certificate) sign-in; on site, a badge tap plus a short PIN gets staff back in during the shift after a full sign-in.
- **User sync (SCIM 2.0):** Microsoft Entra ID, Okta and others create accounts, update names, add people to roles and switch accounts off when staff leave. Admin-type roles are never given by sync.
- **Access reviews:** managers confirm everyone still needs their access; closing the review carries out the decisions. Privileged accounts listed; unused accounts can be locked automatically.
- **Encryption keys:** change keys now or on a schedule; optional Azure Key Vault for keys and secrets.
- **Each release:** a vulnerability scan report, and code signing when the certificate is supplied.
- All new options are off by default. Demo data, tests (AccessWebTests) and robot area "Security and access" (3 steps).

## 0.85.0 – (not yet released) – **Resilience**
- **Critical systems recovery order (base system, ADR 0102, guide H102):** the hospital chooses which BrightPAS areas and outside systems come back first after an outage or cyber attack – tier, targets, owner, paper fallback – with a printable runbook.
- **Recovery mode:** during a recovery, parts not yet restored say "coming back soon" with the fallback, and come back one by one as they are marked restored; a log and a report against the targets.
- **Disaster recovery drills:** restores, failovers, vault restores and rehearsals recorded against the targets; Always On replica state where available.
- **Upgrades without downtime:** take a web server out of the load balancer (/health/ready), upgrade it, bring it back; Setup keeps the previous version and `Setup.exe rollback` puts it back.
- **Monitoring:** /metrics for monitoring tools (token, on site only) and alert rules shown on System health.
- **Training copy:** `Setup.exe training-copy` restores the latest backup with made-up patient details, interfaces off and a TRAINING COPY banner.
- Demo data, tests (ResilienceWebTests, ResilienceSetupTests) and robot area "Resilience" (3 steps).

## 0.84.0 – (not yet released) – **Clinical safety**
- **Medicines reconciliation (licence "medrec", ADR 0101, guide H101):** home medicines with their source, a decision for each on admission and discharge (reason needed to change, hold or stop), gaps against the chart, discharge medicines list, file import, report.
- **Safeguarding (licence "safeguarding"):** family violence and child protection screening with encrypted notes only the safeguarding lead reads, a discreet safety alert, screens due this week; restraint and seclusion register with less restrictive options, timed checks, debriefs and reports.
- **Clinical photos (licence "clinicalphotos"):** wound and clinical photos from a phone into the record – location data removed, encrypted, consent recorded, wound sizes and trend, withdrawn never deleted.
- **Theatre utilisation (licence "theatreutil"):** used vs scheduled time, late starts, overruns, unused time, turnaround and cancellations by list, surgeon and theatre; delay reasons; suggested list order with predicted finish.
- Demo data, tests (SafetyTests, SafetyWebTests) and robot area "Clinical safety" (6 steps).

## 0.83.0 – (not yet released) – **AI and devices**
- **AI assistant (licence "aiassist", ADR 0100, guide H100):** summarise a record, answer a question, draft a note or match orders, with the record items each answer rests on; built-in (no AI), on-site or cloud (de-identified) engines; the asker accepts, edits or rejects; usage report.
- **Smart pumps (licence "pumps"):** drug library with soft and hard limits, infusion orders worked out to a rate, second check past a soft limit, HL7 programming message or file, pump events checked against the order (a different rate raises an alarm).
- **Alarm routing (licence "alarms"):** rules by source, ward and alarm type; first, second and third person with escalation; My alarms, ward board and report; nurse calls and pump alarms flow in.
- **Dispensing cabinets (licence "cabinets"):** pockets, removals, witnessed controlled-drug waste, overrides and count differences reviewed by pharmacy, refill list, cabinet files in and patient list out.
- Build list: the old 0.83 was split – clinical safety (G4, G6, G7, G10) is now 0.84; later releases move on by one (research is 0.88–0.89).
- Demo data, tests (SmartTests, SmartWebTests) and robot area "AI and devices" (5 steps).

## 0.82.0 – (not yet released) – **Equity, funding and workplace**
- **Funding eligibility (licence "eligibility", ADR 0099, guide H99):** eligibility checks following the NZ Eligibility Direction (visa expiry needed and tracked), checks running out soon, non-resident accounts with insurer guarantee, deposit, invoice and payment, and "cleared to book".
- **Equity (licence "equity"):** whānau contacts, iwi/hapū/marae, ethnicity reviews, prioritised ethnicity (HISO 10001 order), data quality checks and an equity report of did-not-attend rates by group.
- **Australian billing (licence "aubilling"):** Prescribed List items and uses, health fund terminal claims (HICAPS, Tyro, Easyclaim) answered by hand or from the terminal file, PBS co-payments and safety-net tally.
- **Ward audits (licence "wardaudits"):** hand hygiene, chart and environment audits on a tablet with scores, actions, a summary for the quality team and a hand hygiene CSV.
- **Visitors (licence "visitors"):** visiting rules per ward, sign-in/out, screening, outbreak limits (from infection control), allowed with a reason, contact tracing export.
- **Staff health (licence "staffhealth"):** vaccinations, needlestick/exposure reports with follow-ups, mask fit tests, due list; new role "Occupational health" (demo user occhealth).
- Demo data, tests (EquityTests, EquityWebTests) and robot area "Equity, funding and workplace" (7 steps).

## 0.81.0 – (not yet released) – **Patient engagement**
- **E-signature (licence "esign", ADR 0098, guide H98):** send any document in the record for signing, in person on a signature pad or by a portal link (date of birth check, lock-out after 5 wrong tries); signers in order; a signed copy with a signing certificate page is added to the record.
- **Contact centre (licence "contact"):** call log with call-backs, web chat from the patient portal, SMS/email campaigns sent through the Reminders queue (preferences and STOP opt-outs respected).
- **Proxy access (licence "proxy", needs the portal):** family, carers, parents and attorneys get their own portal link with chosen parts, evidence, an end date and revoke; every use audited.
- **Medical certificates (licence "medcerts"):** six kinds, PDF with number, optional release to the portal, void with a reason.
- **Record requests (licence "recordreq"):** third-party requests with authority, due date, fee, documents and withheld pages, a second-person check and a password-protected release pack.
- **US certification readiness** page (Administration): a self-check, not certification.
- Build list: the old 0.81 was split – equity, funding and workplace (G1, G2, G3, G8, G13, G15) is now 0.82; later releases move on by one (research is 0.87–0.88).
- Demo data: signed and waiting signing requests, calls, chats, a draft campaign, a proxy, two certificates and a record request. Tests: EngagementTests, EngagementWebTests. Robot: "Patient engagement" (screens, e-sign by link, proxy, certificate, contact centre, record request).

## 0.80.0 – (not yet released) – **Blood tests, booking and the training suite**
- **Lab requests (licence "labrequests", ADR 0097, guide H97):** NZ-style request forms with a barcode (NHI, HPI, ACC/funding, copies to the GP), tube labels for the label printer, custom request sheets from CSV, electronic orders as HL7 files or into the own lab, results matched back by request number, copies to print, release to the patient portal, standing orders with a recall list.
- **Laboratory (LIS):** reference ranges by age and sex, delta checks and test panels.
- **Booking (licence "selfbook"):** short-notice list to fill cancelled times; patients book free clinic times in the portal and specialists' rooms book by NHI, date of birth and family name (both off by default).
- **Training suite (licence "training"):** tutorials inside the real screens – Show me (demo), Guide me (highlighted, checked step by step) and Practice (on the practice patient); learning paths by role; ability tests with hands-on tasks and questions, retakes and PDF certificates; a manager view of team progress.
- Build list: the old 0.80 was split – e-signature, contact centre, ONC readiness and the 16 Dec gaps are now 0.81; later releases move on by one (research is 0.86–0.87).
- Demo data: laboratories, sheets, requests (one with results back and a GP copy), standing INR order, online clinic, short-notice patients, tutorials done, a passed test with a certificate and one not yet passed. Tests: LabRequestsTests, LabRequestsWebTests, TrainingSuiteWebTests. Robot: "Blood tests and booking" and "Training suite" (demo, guided tutorial, test task, certificates); new robot option `--area`.

## 0.79.0 – (not yet released) – **People-proofing, service and adoption**
- **SQL Server on a private port (ADR 0096, guide H96):** Setup moves a local SQL Server off 1433 to an uncommon port, forces encryption, turns SQL Browser off and lets only the BrightPAS server through the firewall (Setup menu 16, `--sql-port`). System health checks it.
- **Harder attack tests:** code guessing locks accounts, forged session cookies refused, protected exports and vault capsules resist password guessing; attack robot checks forged sessions and closed SQL ports.
- **Security awareness (licence "awareness"):** 7 short lessons with quizzes, practice phishing emails, "Report something suspicious" for everyone, unusual-activity alerts, a warning before leaving BrightPAS by a link, reminders when lessons are due.
- **Training (licence "training"):** courses by role with quizzes and refresh dates, starter courses, who-has-done-what.
- **IT helpdesk (licence "helpdesk"):** tickets with targets; suspicious reports become high-priority security tickets.
- **Data migration (licence "migration"):** check an old-system patient file, import, undo within 30 days.
- **Finance, HR and payroll links (licence "erp"):** journal and worked-hours files for Oracle, SAP, Workday or CSV.
- Demo data: lessons done and overdue, a practice email opened by one person and reported by another, a phone-scam report, an alert, starter courses, three tickets, a checked migration file. Tests: AdoptionTests, AdoptionWebTests, AttackTests.BruteForce, installer and vault tests; robot area "Security awareness, training, helpdesk, migration and finance links".

## 0.78.0 – (not yet released) – **Security hardening and test robots**
- **Attack tests (ADR 0095, guide H95), run every build:** every role tried against everything above it; every endpoint fuzzed with hostile input (no crashes, leaks or slow answers); password guessing, sprays, session cookies, sign-out, headers, request floods; one hospital trying to see another's patients; no way from the website to the Galactica Vault.
- **Attack robot for installed servers** (`--only attack`) and **GUI flows robot** (`--only flows`: menus, tabs, pop-ups, Back, focus).
- **Hardening found by the robots:** bad input answers politely (400/404/409) instead of crashing; API flood limit; record-level hospital checks for ED visits and theatre bookings; menus regrouped; "Open patient" hidden without permission.
- **SQL Server lockdown by Setup:** risky features off, server audit, least-privilege website account (no backup, schema changes or audit deletes), sa disabled when safe; TDE offered after install; encrypted backups.
- **Galactica Vault:** nightly write-once encrypted copy of patient, finance and key data in its own format, own keys on a USB vault card, hash-chained, unreachable from the website; verify and restore from Setup.
- **Tamper checks:** signed list of program files checked at start and on System health; screens minified without source maps.

## 0.77.0 – (not yet released) – **Quality, costing and population health**
- **Five new modules (ADR 0094, guide H94), each its own licence:** Data quality, Benchmarking, Patient-level costing, Registry submissions, Population health.
- **Data quality:** every licensed dataset checked for missing, wrong and contradictory values; a score per check, dataset and run, with the records to fix.
- **Benchmarking:** peer and national figures loaded from files, shown beside our own indicator figures for the same period as better, similar or worse.
- **Costing:** cost rates per theatre minute, case, bed-day, admission, ED visit and hour; each case costed line by line and compared with its invoice.
- **Registries:** joint replacement, hernia and colonoscopy cases found from theatre lists, questions answered and checked, opt-outs left out, ready cases sent as a file.
- **Population health:** screening, follow-up and vaccine programmes (starter set: bowel, cervical, breast, flu 65+, colonoscopy after polyp removal) with overdue lists; a simple, explained risk score; social needs tracked to referral; outreach lists with contact results, downloaded without test patients.
- **Electronic public health reporting:** lab results looked through for notifiable organisms and drafted as notifications (by hand, or hourly when switched on – off by default); drafts sent as HL7 v2 lab reports or a FHIR bundle.
- Demo data: a data quality run, demo peer figures, six cost rates and a costing run, registry cases with one answered, starter programmes, two social needs and a bowel screening outreach list. Tests: services and web API with role checks. Robot: scores, comparison, costing, registry batch, overdue and outreach lists, lab check and electronic sending.

## 0.76.0 – (not yet released) – **Reporting platform**
- **Four new modules (ADR 0093, guide H93), each its own licence:** Report builder, Data warehouse and BI, Data governance, Government returns (other countries).
- **Report builder:** pick a dataset (patients, theatre cases, admissions, ED attendances, invoices), columns and filters, or group by a column (dates by day, month or year) with counts, totals or averages; save and share reports; export to CSV or Excel. Names, numbers and dates of birth only for people allowed to see them.
- **Data warehouse:** daily counts and money totals from every licensed module in one table, reloaded safely; nightly load (off by default); Power BI and Tableau connection files.
- **Data governance:** a catalogue of datasets (classification, owner, retention, lawful basis); restricted datasets need an access request approved by someone else.
- **Government returns:** admitted patient returns in Australian, UK and US layouts (demonstration layouts – check against the official specification), every field checked, downloaded and recorded when sent.
- Demo data: three saved reports, a catalogue with restricted invoices (finance approved, quality waiting), 30 days in the warehouse, an Australian return. Tests: engine, services, web API with role checks. Robot: report built on screen, guards, warehouse load, return.

## 0.75.0 – (not yet released) – **Interoperability**
- **Three new modules (ADR 0092, guide H92), each its own licence:** National record exchange, Terminology service, openEHR.
- **Record exchange:** share a patient or discharge summary (FHIR document) – downloaded as a protected file, or sent to the national exchange once set up; patient opt-outs; summaries received from other providers are matched by NHI or national number and listed for a clinician to review.
- **Terminology:** code systems, loading codes from files, search, look-up with broader and narrower codes, value sets, maps (e.g. local code to ICD-10), and checks.
- **openEHR:** an EHR id per patient; allergy list and vital signs compositions (FLAT JSON) to download or send to your repository.
- Demo data: a small demo code set (marked not official), a shared summary, two received summaries, an opt-out, two compositions. Tests: services, web API with role checks. Robot: summary and opt-out, received summaries, code check and translation on screen, openEHR composition.

## 0.74.0 – (not yet released) – **Flow, community and care**
- **Four new modules (ADR 0091, guide H91), each its own licence:** Patient flow command centre, Home care and virtual wards, End of life (deaths and donation), Chaplaincy (volunteers and feedback).
- **Command centre:** beds, ED, today's clinics and home care on one screen; BrightPAS suggests an escalation level (Normal, Busy, Pressure, Critical) and the duty manager sets it with a reason and actions.
- **Home care and virtual wards:** enrol patients, plan visits and calls, home readings with warning signs, escalate back to hospital.
- **End of life:** advance care plans, resuscitation decisions with review dates, recording a death, the mortuary register (porters can update it but can't see the clinical record), organ, tissue and eye donation referrals.
- **Chaplaincy and feedback:** chaplain requests and visits, volunteer register with safety checks and hours, compliments and survey responses with totals.
- Demo data for all four. Tests: services, web API with role checks. Robot: escalation level set on screen, home reading warning, porter and mortuary, compliment and chaplain request.

## 0.73.0 – (not yet released) – **Apps and devices**
- **Three new modules (ADR 0090, guide H90), each its own licence:** Staff app, Patient kiosk, Nurse call (with locations and wearables).
- **Staff app:** secure messages between staff, on-call rota with a backup, pages to whoever is on call that must be acknowledged – passed to the backup after 2, 5 or 15 minutes by priority. Switchboard view for rota keepers. Works on phones through the installable app.
- **Patient kiosk:** new Kiosk device role; patients check in with family name and date of birth on `/kiosk/screen`, today's clinic appointments are marked arrived, and they're told where to go. Staff see today's check-ins, places and directions, and interpreter bookings.
- **Nurse call:** calls waiting and response times, where tagged staff, patients and equipment were last seen, wearable readings with warning signs; systems or files send event lines.
- Demo data: transfusion and other demo times now follow the clock, so the latest observation is always the newest whatever time the demo is made.
- Demo data for all three (kiosk user "kiosk"). Tests: services, web API with role checks. Robot: page acknowledged on screen, kiosk check-in, nurse call.

## 0.72.0 – (not yet released) – **Surgical and clinic packs**
- **New module "Specialty packs" (ADR 0089, guide H89, licence "packs"):** twelve packs of forms and scores, built from one catalogue, kept in the patient's record.
- **Packs:** gynaecology (pregnancy check, prolapse stage), general surgery (Clavien-Dindo), endoscopy (Boston bowel prep, caecum, withdrawal time), urology (IPSS), orthopaedics (Oxford knee and hip), ENT (SNOT-22), eye (vision and eye pressure), plastics (flap check), vascular (ABPI), paediatrics (weight-based pain relief dose), dental (DMFT tooth chart), physiotherapy (pain, Timed Up and Go, knee bend).
- Warning signs for each (e.g. eye pressure over 21, ABPI under 0.8, flap concern, falls risk). Recent list per pack. Managers can turn packs off.
- Blood bank: the latest transfusion observations now always show the newest (the list could show an older one).
- Demo data for seven packs. Tests: sums, answer checks, packs turned off, web API with role checks. Robot: physio review on screen; demo ABPI; bowel prep score.

## 0.71.0 – (not yet released) – **Medical specialties 2**
- **Four new modules (ADR 0088, guide H88), each its own licence:** Renal dialysis, Blood bank and transfusion, Cardiology, General medicine scores.
- **Renal dialysis:** dialysis patients (access, dry weight, days, chair), today's list, sessions with weights, blood pressure, URR and Kt/V, and warnings for weight gain, dry weight, low clearance and blood pressure.
- **Blood bank:** group and screen (72 hours, flags a group that differs from an earlier sample), blood stock with expiry, only compatible units offered, two-person bedside check of the wristband and unit number before starting, observations with reaction signs, stop or return.
- **Cardiology:** ECG, echo, angiogram, PCI, pacemaker and other tests with LVEF and AF warnings; implanted devices with checks due; CHA₂DS₂-VASc, HAS-BLED and HEART scores.
- **Medicine scores:** CURB-65, ABCD², Child-Pugh, eGFR (CKD-EPI 2021) and Wells PE kept in the patient's record.
- Sepsis advice says "quick SOFA score" in full.
- CSSD was already covered by the Assets module. Demo data for all four. Tests: maths, services, web API with role checks. Robot: transfusion observations on screen; dialysis list, blood stock, device checks, CURB-65.

## 0.70.0 – (not yet released) – **Medical specialties 1**
- **Four new modules (ADR 0087, guide H87), each its own licence:** Maternity, Intensive care, Oncology, Mental health.
- **Maternity:** book a pregnancy (due date from the last period or a scan), antenatal visits that flag high blood pressure, possible pre-eclampsia, fetal heart and size concerns, births with blood loss, Apgar, weight and preterm warnings; caseload and births list.
- **Intensive care:** ICU board, daily SOFA score worked out from the day's worst values (rising scores flagged), fluids in and out with today's balance, discharge.
- **Oncology:** chemotherapy regimen library, treatment plans with doses worked out from body surface area, a second clinician checks every plan before the first cycle, cycles with dose changes and toxicity, MDT discussions, cycles due.
- **Mental health:** episodes with legal status and review dates, observation level, risk assessments with review dates, HoNOS scores, leave and return; caseload shows what is due.
- Demo data for all four. Tests: clinical maths, each service, the web API with role checks. Robot: ICU fluid on screen; antenatal warnings, chemotherapy second check rule, mental health reviews.

## 0.69.0 – (not yet released) – **Orders and decision support**
- **New module (ADR 0086, guide H86, licence "orders").** Menu: Orders and alerts.
- **One place to order** tests, imaging, medicines and care. Lab, imaging and medicine orders with a catalogue code go straight to the laboratory, radiology and pharmacy modules when they are licensed; the rest wait on a worklist.
- **Order sets** (e.g. pre-assessment bloods, knee arthroscopy day of surgery) and **care pathways** with day-by-day steps, overdue steps and recorded variances.
- **Decision support:** VTE, falls, sepsis screen and readmission (LACE) assessments with scores and advice; high risk (and amber/red sepsis) raises an alert that a clinician acknowledges with what was done. Today's theatre patients show when VTE and falls checks are due. Rules are simplified from published tools: check against local policy.
- Tests: scoring rules, sets, orders, pathways, alerts; over the web: orders reaching the lab, sepsis alert and acknowledgement, permissions. Robot: acknowledge the demo VTE alert; sepsis red flags alert and a CRP order sent to the lab.

## 0.68.0 – (not yet released) – **Multi-hospital**
- **ADR 0085, guide H85.** Administration › Hospitals (base system, no new licence).
- **Each hospital's own time zone and currency** (empty = the organisation's, so one-hospital installs are unchanged). Clocks and money for a hospital use its own settings (SiteClock).
- **Staff by hospital:** choose which hospitals each person works at and their home hospital. Staff with none set work everywhere.
- **Separate lists by hospital** (off by default): theatre lists and the ED board show only the hospitals a person works at; administrators see all.
- **Use and licence report per hospital:** staff, sign-ins, theatres, theatre lists, bookings and ED visits, with licence use.
- Demo: Richmond clinic as a second hospital and a closed Sydney example (Australia/Sydney, AUD).
- Imaging study detail no longer repeats "BrightPAS" in brackets for pictures filed automatically.
- Robot fixes: endoscopy tower test moved to port 11119 (11113 is the imaging DICOM node), DICOM echo check, records destruction waits for the approval.

## 0.67.0 – (not yet released) – **Full DICOM services**
- **New module (ADR 0084, guide H84, licence "dicom")**, working with Imaging (PACS).
- **BrightPAS as a DICOM node:** registered modalities, PACS and viewers can echo, send pictures, query (patient and study level), retrieve (C-MOVE and C-GET), take the Modality Worklist and report performed steps (MPPS). Unknown systems are refused. Optional TLS.
- **Calling other systems:** echo a node, send a study, look up studies on another PACS and bring them into BrightPAS.
- **DICOMweb** (QIDO-RS, WADO-RS, STOW-RS) for signed-in staff, off until switched on.
- **Reports as DICOM structured reports**, and **de-identified copies** of a study for teaching or research (encrypted download).
- Activity log of every DICOM conversation (90 days) and the performed steps list.
- Tests: settings and nodes, MPPS rules, query levels, worklist, SR, de-identification; over the network: echo, store, find, get, MPPS, unknown caller refused, DICOMweb. Robot: X-ray room echo/store/find, activity and performed steps, echo of the reporting workstation.

## 0.66.0 – (not yet released) – **Records and continuity**
- **New module (ADR 0083, guide H83, licence "records").**
- **Scanning:** print a cover sheet for the patient; scans uploaded or dropped into a scan folder are filed to that patient's documents automatically by the code on the sheet. Others wait in the scan inbox to be filed or rejected. Files are checked, stored encrypted and duplicates refused.
- **Downtime:** declare planned or unplanned downtime; read-only downtime stops all changes with a clear message and a red banner. Paper records made during downtime are listed to enter afterwards.
- **Downtime packs:** a password-protected ZIP of inpatients, today's theatre lists, the ED board, diets and alerts written every few minutes to a folder (off until set), or downloaded on demand.
- **Retention:** keeping rules by country (NZ, Australia, UK, US starters), a daily review of records due, keep longer, archive (protected ZIP), and destruction with two people – switched off by default – with a destruction register.
- Tests: cover-sheet filing, duplicates and file checks, read-only downtime, recovery list, packs, retention dates, keep/archive/two-person destruction. Robot: scan by cover sheet, read-only downtime, archive and destruction.

## 0.65.0 – (not yet released) – **Supply and support services**
- **New module (ADR 0082, guide H82, licence "services")** with a new default role **Support services** (demo account `support`).
- **Ward supplies:** central store and ward cupboards, items with barcodes (GTIN checked) loaded from CSV, par levels; a ward count makes a top-up requisition for everything below par; the store prints a pick list, picks (what it can supply) and delivers, which adds to the ward's stock.
- **Porters and cleaning:** jobs with priority, who is doing it, start and finish; response time against targets (porter 30, cleaning 60 minutes by default) and the share on time. With bed management, every bed left "Being cleaned" becomes a cleaning job and finishing it frees the bed.
- **Meals and diets:** one current diet order per patient with IDDSI food (3–7) and drink (0–4) levels and food allergies for the kitchen; the kitchen meal list by ward with a count per diet.
- **Patient transport and ambulance handover:** bookings with needs (stretcher, oxygen, escort…), provider reference, collected and arrived; ambulance arrivals with the crew's ISBAR handover and the time to handover against a 30-minute target.
- Tests: count and top-up, pick and deliver, GTIN check, job times and medians, diet replacement and levels, transport order, handover times, merge. Robot: top-up and delivery, bed cleaning frees the bed, minced diet, ambulance handover.

## 0.64.0 – (not yet released) – **Public health, infection control and immunisation**
- **New module (ADR 0081, guide H81, licence "publichealth")**, the first of the grouped releases.
- **Notifiable diseases:** country starter lists (NZ, Australia, UK) with how fast each must be notified. Notifications get a number and a due time; overdue ones are marked. Record them as notified by phone (the person spoken to is required), email, online form or a notification file, then acknowledged or withdrawn with a reason. Test patients are never put in the file.
- **Infection control:** alert organisms (colonised or infected, hospital-acquired), isolation with contact, droplet or airborne precautions and an infection alert on the patient until isolation ends, clearing with a reason, outbreaks, and figures.
- **Contact tracing:** patients who shared a ward with the case are found from the bed history and tracked through screening.
- **Immunisations:** doses checked (number of doses, dates, batch and expiry), history from elsewhere, national register file (NIR, AIR, NIMS) and the register's answer read back; rejected doses corrected and resent.
- Tests: notification times, sending, file, withdrawal; isolation alerts, outbreaks, contacts, clearing, merge; immunisation checks, register file and answers. Robot: phone notification, contact tracing, flu vaccine.

## 0.63.0 – (not yet released) – **Analytics and dashboards**
- **New module: Analytics (ADR 0080, guide H80, licence "analytics"):** one place to see how the hospital is doing day by day. 21 measures from the licensed modules: new patients, theatre cases, list use and day-of-surgery cancellations, ED arrivals, stays under 6 hours and wait to be seen, bed occupancy, admissions and discharges, outpatient attendance and did-not-attend, imaging exams and report time, lab requests and turnaround, items dispensed, charges and claim payments, casemix episodes and weight.
- **Daily figures** are worked out each night (after 02:00 by default) and kept for 3 years; managers can work a period out again after correcting records.
- **Board:** totals or daily averages for the period with the period before and a small trend; a tile opens its daily values. **Targets** turn tiles green, amber or red.
- **Dashboards:** everyone keeps their own; managers share them. **Export** the figures as CSV (protected ZIP).
- Tests: periods, re-runs, targets by direction, tiles, dashboards, export, nightly run. Robot: shared overview with a fortnight of figures, a target and working the week out again, a personal dashboard.

## 0.62.0 – (not yet released) – **Master patient index (EMPI)**
- **New module: Master patient index (ADR 0079, guide H79, licence "empi"):** keeps the numbers other systems use for a patient (other campuses, community labs, GP and regional systems) and links them to one BrightPAS record.
- **Matching:** each incoming identity is scored against the register on health number, birth date, names (including sound-alike spellings and swapped names), sex, postcode and phone. Possible matches go to a review list with the reasons; "not the same person" is remembered. Automatic linking of high scores is off by default and always needs the health number to match.
- **Duplicates in the register:** a scan finds records that are probably the same person; "same person" asks for a merge, which a second person approves in Identity checks.
- **Look up** a patient from another system's number, with all their numbers. Identities arrive through the API (for interfaces) or a CSV file.
- **Security update:** Microsoft ASP.NET Core and EF Core packages updated to 10.0.16 (a moderate advisory for Identity EF Core 10.0.14).
- Tests: match scores, automatic linking, review, not-the-same, link and unlink by hand, files, duplicate scan into the merge check, cross-reference, figures, merge. Robot: link a misspelt lab identity; find a duplicate registration and ask to merge.

## 0.61.0 – (not yet released) – **DRG groupers and casemix**
- **New module: DRG and casemix (ADR 0078, guide H78, licence "drg"):** groups inpatient episodes to DRGs with cost weights for funding and comparison. Grouper versions per country (AR-DRG, MS-DRG, HRG, WIESNZ) with the price for one cost weight; the hospital loads its licensed DRG table and grouping rules from CSV files.
- **Episodes** come from Coding when both are licensed (Bring in coded episodes), or are added by hand. The first matching rule gives the DRG; the weight is adjusted for same-day, short and long stays, and funding is worked out. Each episode shows how its DRG was reached; episodes that cannot be grouped say why.
- **Official grouper programs:** export episodes for the official grouper and read its results back.
- **Figures:** total cost weight, casemix index, funding, outliers, top DRGs with average against expected stay, cost weight by MDC.
- Demo data uses a small illustrative table, marked "Demo table – not official".
- Tests: rule order, complications, age, same-day / short / long stay weights, table and rule files, version in use, official grouper files, refresh from coding, figures, merge. Robot: group a waiting episode and see why another cannot be grouped; casemix figures.

## 0.60.0 – (not yet released) – **Revenue cycle by country**
- **New module: Revenue cycle (ADR 0077, guide H77, licence "revenue"):** billing for hospitals outside New Zealand. Payers per country (government, insurers) with their claim file format and filing limit; fee schedules by code set (US CPT/HCPCS, Australian MBS, local codes).
- **Charges and claims:** charges per patient with diagnoses (ICD-10), provider and member numbers; days left to file shown. Make claims groups open charges; each claim is checked before it is sent (US NPI, ICD-10 and CPT formats, billing NPI and tax id; Australian MBS item and provider number; member numbers by country) and claims with problems are held back.
- **Claim files:** US X12 837P, Australian Medicare CSV or a generic CSV, downloaded through the secure export.
- **Remittance:** read an X12 835 or CSV file; claims become paid, part paid or denied with the reason in plain words. Denied claims can be appealed, corrected and resent, written off or passed to the patient.
- **Figures:** claims by state, paid, denied, denial reasons and ageing.
- New Zealand billing and claims are unchanged.
- Tests: checks by country, claim file contents, remittance, appeal and resend, figures, merge. Robot: make claims and a claim file, appeal a denied claim.

## 0.59.0 – (not yet released) – **Laboratory (LIS)**
- **New module: Laboratory (ADR 0076, guide H76, licence "lis"):** the hospital's own laboratory. Test orders with one or more tests; the nurse records the specimen as collected; the lab receives it (or rejects it with a reason such as haemolysed); results are entered on the bench or imported from an analyser file; a scientist authorises them.
- **Flags:** low, high and critical from each test's limits. A critical result can only be authorised once the person told is recorded. Amendments after authorising need a reason and keep the old value.
- **Quality control:** control runs with Westgard limits (2 SD warning, 3 SD fail; a fail needs a note). Optional setting (off by default): only authorise after a passing control run today.
- **Worklists** (to collect, to receive, bench, to authorise) with turnaround targets and overdue work first. **Figures:** turnaround, late results, rejected specimens and reasons, QC fails.
- **Works with Laboratory results:** when both are licensed, authorised results file into the results inbox for the doctor to acknowledge.
- New default role **Laboratory scientist** (demo account `scientist`).
- Radiology: the "Close" button after booking is now "Done" (the robot found two buttons named Close).
- Tests: flags and limits, order steps, rejection, critical authorisation, amendments, analyser file, QC gate, figures, merge. Robot: collect, receive–results–critical authorise, failed QC needs a note.

## 0.58.0 – (not yet released) – **Radiology (RIS)**
- **New module: Radiology (ADR 0075, guide H75, licence "radiology"):** imaging orders from wards, clinics, ED and outside referrers with a clinical question and priority; a radiologist vets each order (accept with a protocol, or say why not); radiology books it into a room that does that type of imaging, with no double booking; the patient arrives and the radiographer records the examination (dose, contrast, pregnancy check).
- **Reports:** findings and conclusion; a critical result must record who was told and when; addenda are added with the time and never change the report.
- **Pregnancy check:** before X-ray, CT and other ionising examinations for people of birth sex female aged 12–55 (setting, on by default).
- **Reporting list** with targets per priority (routine 48 h, urgent 4 h, immediate 1 h) and overdue reports at the top. **Figures:** orders, waits, time to report, late reports, critical results, by type of imaging.
- **Works with Imaging (PACS):** when both are licensed, booking an order puts it on the imaging worklist so the images file to the patient.
- New default roles **Radiographer** and **Radiologist** (demo accounts `radiographer`, `radiologist`).
- Tests: order steps, vetting, room and overlap rules, pregnancy check, dose and contrast, critical report, addenda, turnaround, figures, settings, merge. Robot: vet, book–arrive–examine, critical report.

## 0.57.0 – (not yet released) – **Pharmacy**
- **New module: Pharmacy (ADR 0074, guide H74, licence "pharmacy"):** pharmacy stock in the store and in ward, theatre and clinic cupboards, by batch and expiry date. Receive, move, waste (with a reason) and count stock; every change is recorded. Stock is used first-expiry-first-out and expired stock is never used.
- **Controlled drugs:** a named second person for every movement, and a controlled drug register per medicine and location with the running balance.
- **Requests:** wards, discharge, clinics, ED and theatre ask for a patient's medicine; a pharmacist checks it (or says why not), pharmacy dispenses it and it is marked collected. Urgent requests go to the top; late ones are flagged.
- **Alerts:** below the reorder level, expiring soon, expired. **Figures:** requests, dispensed, time to dispense, waste, most dispensed.
- New default role **Pharmacist** (demo account `pharmacist`).
- Tests: stock rules (batches, first-expiry-first-out, waste, counts, expiry, reorder), controlled drug witness and register, request steps, figures, settings, merge. Robot: check and dispense, a ward request, the controlled drug register.

## 0.56.0 – (not yet released) – **Outpatients and telehealth**
- **New module: Outpatients (ADR 0073, guide H73, licence "outpatients"):** clinics and clinic sessions, and a clinic day screen showing every appointment – booked, arrived, in consult, completed, did not attend or cancelled.
- **Book, arrive, see, outcome:** reception books new, follow-up or procedure visits into free times (in person, video or phone); patients arrive; the clinician starts the visit and records the outcome – discharged, follow-up in a number of weeks, waiting list, admission requested, or referred on.
- **Telehealth:** video visits get their own private room and a link built from the hospital's own video service (set in Settings). Opening a link is recorded.
- **Follow-ups due:** patients due back in the next weeks, overdue ones highlighted.
- **Beds link:** when both modules are licensed, "admission requested" asks for a bed automatically.
- **Figures:** appointments, attended, did-not-attend rate, video and phone share, new vs follow-up, outcomes.
- Tests: session rules, booking and clashes, visit steps, follow-ups, figures, settings, patient merge. Robot: clinic visit with outcome, and booking a video visit.

## 0.55.0 – (not yet released) – **Bed management and admissions**
- **New module: Beds & admissions (ADR 0072, guide H72, licence "beds"):** the bed board shows every ward and bed – free, occupied, being cleaned or closed – who is in each bed, how long they have been in, and their expected discharge date. Wards over the busy level (default 85 %) are highlighted.
- **Admit, move, discharge:** ask for a bed (from ED, planned, theatre, clinic, transfer or direct, with specialty, consultant and needs such as a single room), place the patient in a free bed or admit straight away, move them to another bed, set the expected date home, and discharge (home, another hospital, care facility, hospice, self-discharge, died). A bed goes to "being cleaned" when a patient leaves and back to free when marked clean. Every step is recorded.
- **Waiting for a bed:** the list of patients waiting, longest first, flagged after a set number of hours (default 4).
- **ED link:** when both modules are licensed, a decision to admit in ED asks for a bed automatically, and placing that patient in a bed closes the ED visit as admitted.
- **Figures:** admissions, discharges, average stay, median wait for a bed, discharges before 11 am, occupancy from the midnight count, and where patients went.
- Tests: the bed rules from request to discharge, board counts and flags, figures (stays, waits, midnights), settings, patient merge. Robot: bed board, and placing the ED patient in a bed closes the ED visit.

## 0.54.0 – (not yet released) – **Emergency department**
- **New module: Emergency department (ADR 0071, guide H71, licence "ed"):** the ED board shows everyone in the department – triage category, bay, clinician, status and time in ED – with category 1 at the top, then patients not yet triaged, then the rest. Waits longer than the category target, triage not done within 10 minutes, and stays over the time-in-department target are highlighted.
- **Book in, triage, bay, seen, admit, depart:** reception books patients in (how they arrived and why); nurses triage (1–5, re-triage recorded) and place them in a bay; the clinician who saw them and when; decision to admit to a team or ward; how they left (home, admitted, transferred, left without being seen, left against advice, died).
- **Figures:** attendances, % within the stay target, median stay, left without being seen, admitted, and seen in time for each category, for any period.
- **Settings:** triage scale and target minutes per category (default Australasian Triage Scale), stay target (default 6 hours), bays. Guided set-up in Modules.
- Tests: visit rules in order, board order and flags, figures, settings checks, patient merge. Robot: board and booking in + triage on screen.

## 0.53.0 – (not yet released) – **Pre-admission consent, confirmed on admission**
- **Two steps (ADR 0070, guide H70):** what the patient signs at home is now called the **pre-admission consent** (preliminary). On the day it must be **confirmed on admission**: the clinician doing the procedure goes through it with the patient and the patient signs again (on the screen or on a printed copy). BrightPAS records who confirmed it and when.
- **NZ consent rules built in:** confirming needs every right-6 point ticked (condition, options including doing nothing, risks, recovery, costs, who is doing it and any students or observers, tissue, questions answered – the list is set per country in Consent › Settings), a note of the discussion, and a tick that the patient can consent right now (otherwise delay the procedure). Students/observers agreed or declined, the patient's wish about tissue and any interpreter are recorded and printed on the PDF.
- **Anaesthetist's own consent:** the anaesthetist records their discussion separately; flagged on the day for a general anaesthetic or sedation if missing.
- **Time to decide:** flagged when the pre-admission consent was signed less than a set number of days before the procedure (default 1).
- **Theatre:** the theatre list and day board warn "Consent not confirmed on admission". New optional setting (off by default): a patient cannot go into theatre until the consent is confirmed on admission. The theatre checklist item is now "Consent confirmed on admission".
- Tests: re-signing required, every refusal (not able to consent, missing points, no clinician, no note, no signature), anaesthetic consent, too-late flag, per-country list, theatre gate. Robot confirms on admission with the full checklist.

## 0.52.0 – (not yet released) – **Scheduled batch jobs (extract, transform, load)**
- **Messaging › Batch jobs (ADR 0069, guide H69):** copy rows on a schedule from another database (SELECT) or from CSV/Excel files dropped in a folder, through a mapping, to any interface – one message per row or one CSV/Excel file. Every few minutes, daily at a set time (daylight saving handled) or on demand; run history with rows read, sent and rejected and why. Runs on one server in a web farm.
- Robot: the Arabic right-to-left check waits for the page to turn (it read the direction too early).
- Tests: folder rows mapped to HL7 one message each, Excel rows into one CSV, bad files set aside, schedule checks, daily time across daylight saving.

## 0.51.0 – (not yet released) – **Integration engine: CSV, Excel, Word and PDF**
- **New formats in the messaging engine (ADR 0068, guide H68):** CSV and other delimited text (comma, tab, pipe, semicolon), Excel (.xlsx), Word (.docx) and PDF, beside HL7 v2, FHIR, JSON, CDA/XML, X12 and DICOM. Folder interfaces read and write these files; no Microsoft Office is needed on the server.
- **Rows map like repeating segments:** `row[*].Result` can become one OBX per row, one FHIR entry per row or one JSON array item per row – and the other way round (e.g. JSON results to a CSV file).
- Excel dates are read as dates; Word tables become tab-separated lines; PDFs are read from their text layer and written as plain documents. Oversized or malformed files are refused safely.
- Tests: separators, quotes and line breaks, CSV ↔ HL7 and JSON → CSV mappings, Excel and Word round trips, Excel dates, zip-bomb refusal.

## 0.50.0 – (not yet released) – **Compliance map and privacy requests**
- **Administration › Compliance (ADR 0067, guide H67):** 17 security and privacy controls mapped to ISO/IEC 27001:2022, the NZ Information Security Manual, the Australian ISM, the NHS Data Security and Protection Toolkit and HIPAA, each with how BrightPAS meets it, who is responsible and its live state on this system (backups, encryption, audit copy, break-glass reviews, overdue privacy requests…). Download for the assessor as an encrypted CSV.
- **Administration › Privacy requests:** record requests for a copy, correction, deletion or restriction and privacy complaints; the due date follows the country's law (NZ 20 working days – weekends, the Christmas break and national holidays skipped; AU and US 30 days; UK one month); extensions need a reason; closing needs an outcome; overdue ones are flagged.
- **Patient's copy:** for an access request, an encrypted file with the patient's record and who has viewed or changed it.
- Tests: NZ working days (Easter, Mondayised ANZAC, King's Birthday, Labour Day, Christmas break), other countries' periods, controls map access and contents, privacy request rules and audit.

## 0.49.0 – (not yet released) – **Several web servers, hospital number prefix, load test**
- **Web farm (ADR 0066, guide H66):** two or more BrightPAS web servers can share one database behind a load balancer. Background jobs (messages, reminders, folder watchers, interfaces) run on one server at a time and move to another within about 90 seconds if it stops – never twice. Sign-ins with Microsoft 365 or single sign-on finish on whichever server answers. Encryption keys can be shared with a certificate. One server works exactly as before.
- **System health › Servers:** every server, its role and version, and warnings when no server runs background jobs, when several servers use one database without farm mode, or versions differ.
- **Hospital number prefix** (Regional settings): new hospital numbers can start with the organisation's own letters instead of TDS. Existing numbers stay; search finds both.
- **Load test tool** (BrightPAS-LoadTest): many simulated staff using everyday screens at once, with speed per screen and a pass/fail target.
- Tests: background lease taken, renewed and handed over; shared sign-in state used once; single-server jobs unchanged; servers on System health; prefix rules.

## 0.48.0 – (not yet released) – **Government-ready security: single sign-on, audit copy, data residency, accessibility**
- **Single sign-on with any identity provider (ADR 0065, guide H65):** Okta, Google Workspace, Keycloak, AD FS, NHS CIS2 and other OpenID Connect services, next to the Microsoft 365 button. Same safety rules: never creates accounts, links only by a verified email, roles stay in BrightPAS, BrightPAS's own code still asked unless the provider's MFA is trusted. Off by default.
- **Audit copy to the security team's monitoring (SIEM):** every audit event, once and in order, as syslog (TLS) or as files in a folder. Ids only – no names or clinical text – and each event's hash so the copy can be checked. Administration › Security › Audit copy.
- **Administration › Data residency:** every outside connection, what it sends and where it goes. "Keep patient information in <country>" switches cloud AI and cloud speech services off and stops them being switched on.
- **Accessibility statement** (header link): what BrightPAS does to meet WCAG 2.2 AA, known gaps and how to report a problem.
- Tests: single sign-on settings, good/forged/replayed/unverified sign-ins, audit copy to a folder and to a syslog server, syslog format, data residency access and switch.

## 0.47.0 – (not yet released) – **FHIR R4 and SMART on FHIR**
- **FHIR R4 read API (ADR 0064, guide H64)** at `/fhir/r4`: Patient, Practitioner, Organization, Location, AllergyIntolerance and (with Theatre) Appointment – read and search, JSON (application/fhir+json), CapabilityStatement at `/fhir/r4/metadata`. Patients carry MRN, NHI or the country's national number (Medicare/IHI, NHS number, MBI) with the standard identifier systems, preferred language, and merged records point to the surviving one.
- **SMART on FHIR Backend Services:** other systems get one-hour tokens from `/fhir/r4/auth/token` by signing a JWT with their own key (RS384/ES384, replay-protected) or, if they cannot, with a client secret. Discovery at `/fhir/r4/.well-known/smart-configuration`. Each system only gets the resources ticked for it.
- **Administration › FHIR access:** switch the API on (off by default), add systems (paste their public key, or get a secret shown once), see when each was last used, switch one off (its tokens stop at once).
- Every patient a system reads is in the audit log under the system's name. No searching the whole register: a patient search needs a name, identifier or date of birth.
- Fix (found by the robot): screen formats and words (`/api/regional`, `/api/i18n`) now have their own generous request limit and are cached, so busy wards behind one internet address no longer get "too many requests".
- Tests: signed-key and secret sign-in, scopes narrowed, replayed and wrongly signed assertions refused, patient read and search, audit entries, switching a system off, API off by default.

## 0.46.0 – (not yet released) – **Patient documents in the patient's language, right-to-left screens**
- **Preferred language per patient (ADR 0063, guide H63):** recorded at registration and in Edit contact; shown on the patient page.
- **Consent forms and statements print in the patient's language** when Administration › Regional settings › "Patient documents in the patient's language" is on (off by default). Spanish (Spain, Mexico), French, German, Portuguese (Brazil) and Te Reo Māori are ready; dates use the language's month names; money stays in the organisation's currency. Clinical text written by staff (information sheets, answers) prints as written. Chinese, Japanese, Korean, Hindi and Arabic print in English until fonts for those scripts are added.
- Document texts are in the same catalogues as the screens, so Administration › Languages (download/upload for a translator) covers them too, and the organisation's own translations win.
- **Right-to-left:** the screen layout now mirrors properly in Arabic (margins, borders, alignment, pop-up panels use logical sides).
- Statement and estimate PDFs show money in the organisation's currency (were always "$"). PDF footers name the country's privacy law (HIPC, Privacy Act 1988, UK GDPR, HIPAA).
- Fix: outside New Zealand, Edit contact no longer insists on a 4-digit postcode or an NZ GP practice number.
- Tests: document texts per language (with placeholders), when documents switch language, a Spanish statement renders, patients' language saved, changed and checked.

## 0.45.0 – (not yet released) – **Country packs: New Zealand, Australia, United Kingdom, United States**
- **Country packs (ADR 0062, guide H62):** choosing the country on Administration › Regional settings now also brings its rules. New Zealand works exactly as before.
- **Health numbers checked by country:** Australia – Medicare number (check digit, issue number) or IHI (16 digits, Luhn); UK – NHS number (modulus 11); US – Medicare Beneficiary Identifier (MBI format). Patient registration asks for the country's number (the NHI field shows only in New Zealand), refuses wrong ones in plain words, warns about the same number twice, and patient search finds it.
- **Postcodes by country:** 4 digits (NZ, AU), UK postcodes (e.g. SW1A 1AA), US ZIP codes (10001 or 10001-1234).
- **Phone numbers:** local numbers are turned into international form with the country's code (+64, +61, +44, +1); text messages go to the country's mobiles.
- **Words on English screens:** "NHI" becomes the country's number (Medicare, NHS no., MBI), "Postcode" becomes "ZIP code" in the US, and "call 111" becomes the country's emergency number (000, 999, 911).
- Regional settings show the country pack (health number, postcode, phone code, emergency number).
- Tests: every country's health number, postcode and phone rules (published test numbers), emergency numbers.

## 0.44.0 – (not yet released) – **Money, tax and time zone by country**
- **Administration › Regional settings (ADR 0061, guide H61):** country (New Zealand, Australia, United Kingdom, United States), currency (19 offered), the name of the sales tax (GST, VAT, Sales tax…) and the time zone. Picking a country fills in its usual values. New Zealand is the default – nothing changes until someone saves.
- Money on screens, patient pages, statements, estimates, letters and messages uses the organisation's currency (e.g. £1,234.50, or NZ$ when the currency is not the country's own).
- Dates and times everywhere follow the organisation's time zone, with daylight saving (still called "NZ time" in the code; same rules).
- English screens say the tax by its own name (VAT instead of GST in the UK); statement and estimate PDFs too.
- Formats are read by the sign-in and patient pages before sign-in (`GET /api/regional`, formats only, rate-limited, through the patient gateway too). Every web server re-reads the settings each minute.
- One time zone for the whole organisation for now; a time zone per hospital comes with multi-hospital (0.49).
- Tests: currency symbols and decimals per country, date order per country, daylight saving in Sydney and London, wrong values refused in plain words, only administrators change the settings, formats readable before sign-in.

## 0.43.0 – (not yet released) – **Languages**
- **Screens in 16 languages (ADR 0060, guide H60):** English (New Zealand, Australia, UK, US), Te Reo Māori, Spanish (Spain and Mexico), French, German, Portuguese (Brazil), Chinese (Simplified and Traditional), Japanese, Korean, Hindi and Arabic (right to left). Pick yours under **Display & help**; it follows you to any computer. The sign-in page and every patient page (questionnaire, check-in, e-consent, payment, portal) have their own language choice and start in the browser's language.
- **Starting language** for everyone who has not chosen (Administration › Look & tips).
- **Machine drafts, clearly marked:** menus, sign-in, common buttons and all patient pages come translated; a note says it is a machine translation until a translator has checked it. US English uses American spelling and "OR" for theatre.
- **Administration › Languages:** how much of each language is translated; download every screen text for a translator (CSV, opens in Excel) and upload the finished file; find and fix a single text. Your translations win over the drafts.
- Dates and numbers follow the chosen language (still New Zealand time; money stays NZ dollars until 0.44).
- Error messages from the server are shown translated where the same sentence is in the language.
- Tests: translations saved, changed and removed per language; wrong language and lost placeholders refused; starting language and personal choice; only administrators change translations; the translations address is public, rate-limited and allowed through the patient gateway. Test robot: **Languages** steps (nurse switches to French and back, sign-in in Spanish and right-to-left Arabic, Languages page).

## 0.42.0 – (not yet released) – **Patient gateway, guided Setup by site size, licensed-only tables**
- **Name back to BrightPAS – Patient & Hospital Management System:** the BrightHMS rename from 0.39 is reversed everywhere – screens (sign-in shows "Patient & Hospital Management System"), installer (`BrightPAS-Setup-<version>.exe`), IIS site and app pool, Windows services, default database `BrightPAS`, licence label, test robot (demo authenticator key `BRIGHTPASDEMOKEY` again), code projects and documents. Licence files with the BrightHMS label still load. Servers with a BrightHMS test install: uninstall it with its own Setup first, then install BrightPAS fresh.
- **Patient gateway (ADR 0059, guide H59):** patients' questionnaires, follow-up check-ins, e-consent, payments and the patient portal can be used from home without the main BrightPAS server ever being on the internet. A small second server in a DMZ (Windows Server 2025, workgroup, Cloudflare Tunnel – no open ports) forwards patient pages and nothing else. The main server answers it only on port 8443, only from its address and only with its certificate (both directions checked); sign-in, staff screens and administration answer "not found" through it. Its log never records patient link codes.
- **Setup → 10 / 11 / 12:** make the gateway package on the main server (password-protected, certificates made for you), install the gateway on the DMZ server (IIS, TLS check, certificates, the gateway itself, an end-to-end link test), or switch back to a single server. System health shows the gateway link and warns 60 days before its certificates expire.
- **Guided Setup:** Setup → 2 first asks a few questions – size of site (small/medium/large), what this server is (all-in-one, app server, SQL Server, patient gateway), Active Directory, where SQL Server is, patient pages from the internet, staff access from outside, backups (and the NAS user when there is no domain), sites and the website certificate – shows what it will do, then does only that. Answers are saved without passwords and can be reused for repeat, silent and multi-server installs (`--answers`). `check --answers` says whether a server suits its role (processors, memory, disk, domain, SQL Server).
- **No domain:** the NAS copy of the backups signs in with a NAS user whose password is stored encrypted for that server only. Adding a domain later: run Setup again and answer Yes – BrightPAS then uses a group managed service account and the NAS the computer account.
- **Licensed-only tables:** Setup creates the database tables only for the modules in the licence (`--licence`, or the licence loaded in BrightPAS) plus the core platform; a new module's tables are added by running Setup again; upgrades keep every existing table; reporting views for absent modules are left out. BrightPAS keeps a licensed module switched off, with a "run Setup" message, until its tables exist. Without a licence every module gets tables, as before.
- Patient pages no longer ask the server who is signed in, and the staff app's offline helper is not installed on them.
- Setup's IIS step now changes only the staff port, so a gateway port on the same site survives upgrades.
- Tests: gateway forwarding over real mutual TLS (patient addresses forwarded with the patient's address and no cookies; staff addresses never reach the main server; a main server with another certificate refused), the gateway port's checks, every real endpoint checked against the patient address list, gateway package and settings, guided answers and sizing checks, licensed-only tables against SQL Server (partial licence, adding a module, a licence that drops one, a tampered licence), and BrightPAS running on a partial database.

## 0.41.0 – (not yet released) – **Ready for go-live: backups, encryption, key recovery**
- **Backups (spec 4.6, ADR 0058, guide H58):** BrightPAS Setup → 6 sets up a full backup every night, log backups every hour (or as chosen), a second copy on another server or share, and removal after 14 days – as Windows scheduled tasks (works on SQL Server Express too), running with only the rights backups need. Every backup is checksummed and verified.
- **Weekly restore test:** every Sunday (or Setup → 7) the newest backup and its log backups are really restored into a scratch database, checked (DBCC CHECKDB) and compared with the live database, then removed.
- **Encryption at rest:** Setup → 8 switches on SQL Server database encryption (TDE, AES-256); the certificate is backed up with a password first. Backups are encrypted too.
- **Key recovery:** documents and stored passwords are encrypted with keys locked to the server. BrightPAS now keeps a sealed copy of those keys in the database (so every backup carries it) that only your offline recovery file and passphrase can open. Set it up on System health; on a replacement server Setup → 9 recovers the keys.
- **System health** (Administration): backups, second copy, log backups, restore test, encryption, key recovery, licence, failed messages, disk space – each with what to do.
- **E-consent fix:** ticking "I have read this" quickly could lose a tick (two saves at once), so the patient saw "Read 7 of 8" and could not sign. Fixed on the server and in the page.
- **Release extras:** software bill of materials (every NuGet and npm package, CycloneDX), support runbook and go-live checklist (Word).
- Setup security test: backup and encryption hints now point to Setup → 6 and → 8.
- Test robot: **Go-live readiness** step (System health, key recovery, nurse refused).

## 0.40.0 – (not yet released) – **Phone access and security**
- **Patient details on lists follow the person's role (ADR 0057, guide H57).** New permission "See patient names and details on lists and the calendar". Without it, lists, the calendar, My day and the day board show initials and the last three NHI characters only; the list's own surgeon and anaesthetist always see their lists in full; phone, payment and deposit need booking permission. Done on the server, so nothing hidden reaches the phone. New role **Theatre staff (lists only)**; CSSD technicians can now see the day's lists (initials only). Roles an administrator made keep seeing details after the upgrade.
- **Who looked is recorded:** opening a booking is logged as a view of that patient; each list or calendar load that showed patient details is logged with its dates and number of cases.
- **My day** (new, phone first): today's lists by room and clinic appointments, tap a case for details, my shifts this week, who is on today. **Add to home screen** – BrightPAS installs like an app; nothing is stored on the phone.
- **Roster roles** you can change: Scrub Nurse, Circulating Nurse, Surgeon, Anaesthetist, Recovery Nurse, Anaesthetic Technician, Specialist Nurse, Specialist, CSSD Technician, Admin to start with; add, rename or retire them (Roster › Roles). Each person has a usual role; each shift or regular shift can have its own. Shift areas suggest your rooms (theatres, clinics) plus Recovery, CSSD and Admin. Procedure rooms are shown as "Clinic".
- **Sign in with Microsoft 365** (Security settings): staff, and contractors invited as guests, sign in with their Microsoft account; linked to the BrightPAS account with the same email, never creates accounts; BrightPAS still asks for its code unless you choose to accept Microsoft's two-step sign-in.
- **Access from outside** (Security settings): works behind Cloudflare Access/Tunnel or the VPN; the real address is taken from the tunnel; administration, integration, audit, billing and research can be kept on site or VPN only (default). Patient links always work. A banner shows when you are connected from outside.
- **No calendar feeds**: calendars are only shown inside BrightPAS (checked by a test).
- Reporting view vRosterShift gains RosterRole. Demo data: roster roles, contractor account **contractor** (lists only), Clinic 1.
- Test robot: **Phone access** steps (contractor sees initials on My day; nurse sees names; contractor cannot open patients; roster roles tab; admin settings for Microsoft sign-in and access from outside).

## 0.39.0 – (not yet released) – **Ward & nursing**
- **Renamed BrightPAS to BrightHMS (hospital management system)** everywhere: screens, installer, licence, documents, code projects, the default database name, the IIS site and app pool, and the Windows services. Licence files issued under the old name still load. Earlier test installs: uninstall the BrightPAS version first, then install BrightHMS fresh (the upgrade does not carry the old site, services or database across). The test robot's demo authenticator key is now `BRIGHTHMSDEMOKEY`. *(Reversed in 0.42.0: the name is BrightPAS again.)* Plan for multi-campus hospitals in ADR 0056.
- **Nursing workforce and ward care module (ADR 0055, guide H55)** – licence "nursing"; "Ward & nursing" under Day of surgery. Ideas from a review of a nursing workforce product; nothing copied.
  - **Staffing:** nurses needed for each half hour of the day, worked out from the theatre lists (admission, theatre, recovery, ward stay by anaesthetic type, extra care for older patients), against nurses rostered (leave taken off). Shows short half hours, ward places running out, and whether someone on shift holds a current recovery, sedation or endoscopy record. Ratios and times in Settings.
  - **Handover sheet** per day: patients, alerts, food, outstanding pathway steps, loans and ISBAR notes (routine / watch / urgent, ongoing notes carry over). Urgent notes acknowledged by a second nurse. Prints.
  - **Food and drink orders** and a **kitchen sheet** with allergies; "served" blocked while nil by mouth. Requiring an order is a gate, off by default.
  - **Discharge times and delays:** expected home time per patient, delay reasons; **capacity report** (late reasons, late by surgeon, stay by anaesthetic, patients per hour).
  - **Nursing pathways** per procedure: versioned, approved by a second person; marked step by step with reasons when not done; patient copy; variance report and pathways left unmarked.
  - **Staff records:** registrations, training, competencies and reviews with expiry and who must hold them; due/overdue/missing list; sick leave and hours/training cost. **Staff health** kept separately with its own permission, every look recorded.
  - **Equipment loans** (crutches, cold therapy units, slings…): lend, due back, overdue, take back with condition, withdraw/restore.
  - **Allied health and specialist nurse registers:** services (physiotherapy, dietitian, stoma nurse… per campus or all), referrals with priority and waiting days, contacts with time, activity, consumables and cost or why not done, group sessions, workload by service, clinician and activity. New role **Allied Health Professional** and permission "Allied health and specialist nurse records" (nurses get it too).
  - **Several campuses:** a campus picker (only when there is more than one) on every Ward & nursing screen; each campus can have its own staffing rules; roster shifts and regular shifts carry a campus (blank = counts everywhere, with a warning on multi-campus sites).
  - **Plan for large hospitals (ADR 0056):** what already scales and the gaps in order – inpatient wards and beds, campus-scoped access, time zone/country packs, single sign-on, running on several servers, hospital clinical modules, FHIR and standards.
  - Set-up wizard, demo data, patient merge, self-test entries, reporting foreign keys.
- Test robot: **Ward & nursing** steps (staffing screen, handover acknowledged by a second nurse, pathways and kitchen sheet, lend and take back, physiotherapy contact counted in workload, permission limits). New demo account **physio**.

## 0.38.0 – (not yet released) – **Look & tips for everyone; move the database**
- **Display & help** (top bar, everyone): look **Automatic** (follows Windows light/dark), **Light**, **Dark** or **Bold** (strongest contrast), **text size** Normal / Large / Larger, and **tips** on or off. Applied at once and saved for the person's account, so it follows them to any computer (ADR 0051, guide H51).
- **Tips:** small **?** bubbles beside headings and fields, and short tips at the top of key screens (Home, patient search and registration, theatre lists, invoices, waitlist, tasks, user accounts, licence) – "Got it" hides one; Display & help brings them back.
- **Go to… (Ctrl+K):** type part of any screen's name and press Enter – only screens in your own menu. **Skip to the page** link for keyboard users; Windows "reduce motion" respected; the whole colour scheme now runs through one set of colours so every screen follows the chosen look (print stays light).
- **Administration › Look & tips** (Organisation set-up permission): the starting look, text size and tips for everyone without their own choice; "Give everyone the starting look" clears personal choices.
- **Administration › Move the database** (new permission "Move the database", System Administrator): copy everything to an empty database on **another SQL Server** (built with Setup's own scripts) or on **PostgreSQL 14+ (preview)**, check every table's row count, then **switch** (type SWITCH; BrightPAS restarts on the new database). The old database is never changed; changes are paused while copying and until you switch or cancel. Going back: delete appsettings.Database.json and recycle the site.
- **PostgreSQL support (preview):** `Database:Provider = PostgreSql`; searches ignore upper/lower case as on SQL Server; times kept as the same moments (UTC).
- Test robot: **Look, tips & database** steps (dark look and larger text kept after reload, tips off/on, Ctrl+K, Move the database administrator-only and a wrong server explained).
## Unreleased – **Setup fetches missing software**
- **Setup.exe installs what is missing**: IIS Windows features (Windows Server, or Windows 10/11 for testing; files from Windows Update or an `sxs` folder next to Setup.exe), the newest **.NET 10 Hosting Bundle** (from Microsoft's release list), the **Visual C++ Redistributable** (for scanned-document text), and on a single server with no SQL Server, **SQL Server Express** after asking (`--install-sql-express` for unattended installs). An existing SQL Server is never changed.
- Every download is checked before it runs: Microsoft's SHA-512 (Hosting Bundle) and a valid Microsoft Authenticode signature (all). Files next to Setup.exe are used first; `--offline` never downloads (USB/share fallback).
- `Setup.exe check` now says when Setup will install something for you.

## 0.37.0 – (not yet released) – **Imaging (PACS)**
- **Imaging module (ADR 0050, guide H50)** – licence "imaging"; permissions View / File and request / Settings and delete (surgeons and nurses view and file, anaesthetists view, reception files, the system administrator has settings); "Imaging (X-ray, scans)" under Day of surgery.
  - **X-rays and scans (DICOM)** kept as received in the imaging folder and linked to the patient and episode (booking). Each picture is kept once.
  - **In from:** upload (files, a ZIP, or the whole folder of a CD/USB from a radiology provider) or a **watched network folder** checked every minute (files moved to processed\ or failed\).
  - **Filed by itself** by an imaging request's number (accession), or by NHI/MRN with the same date of birth (can be switched off); anything else waits in **To match**, where staff file it (a different date of birth must be confirmed).
  - **Imaging requests** give a number to write on the radiology form; images carrying it go straight to the patient and episode. Ready to serve a GE (or other) machine's worklist later.
  - **Viewer** in the browser: series and thumbnails, scroll through a stack, brightness/contrast and CT presets, invert, zoom and pan. Report or note per study. Encrypted export of the original DICOM files. Delete keeps who/why.
  - Patient record panel, set-up wizard, demo data (three invented X-rays and two requests), patient merge, self-test entries, reporting foreign keys.
- Test robot: **Imaging (PACS)** steps (upload with a request number; unknown patient to match; viewer; reception and anaesthetist limits).

## 0.36.0 – 2026-11-28 – **Early warning score on the day and anaesthetist reviews**
- **Early warning score in triage (ADR 0049, guide H43)** – Triage rules › Settings: switch on "Use the early warning score from observations taken on the day". Observations on admission with a score of 5 or more (setting), or any single observation scoring 3, re-run triage and suggest an anaesthetist review before surgery; lower scores add "repeat observations". Off until switched on.
- **Anaesthetist reviews** – on a triage: **Book review** with an anaesthetist by video (join link from the meeting link in settings), phone or in person, before the surgery date, no double-booking. The anaesthetist records what the review found; staff can mark did not attend or cancel. New worklist tab "Reviews booked".
- Demo data: early warning score switched on, a video review done, a phone review booked.
- Test robot: books a video review and checks only the anaesthetist can record it.

## 0.35.0 – 2026-11-28 – **Tasks, workflow steps and encrypted links**
- **Tasks (ADR 0048, guide H42)** – new Tasks screen for everyone: My tasks, Late, All open, Finished. **I'll do it** takes a task; **Done** or **Not needed** (with a reason) finishes it. **New task** makes one for a role, with an optional time limit and a role to pass it to if late. Kept with who did what and when. New permission "Work on tasks" (every role).
- **Flow designer** – two new steps: **Task** (makes a task when a message arrives; the title can use message fields like {PID-5.1}) and **Wait** (holds the message for a set time, then carries on). Test runs show what would happen.
- **Escalation** – a late task moves to its escalation role once, marked urgent. Checked every 30 seconds.
- **Encrypted links** – HL7 (MLLP) and DICOM connections can use TLS 1.2/1.3 with certificates from the Windows certificate store; partners are pinned by thumbprint. Endoscopy DICOM node too. Off unless switched on.
- Demo data: a partner-lab flow that makes a task for reception (late ones move to the nurses), two staff tasks.
- Test robot: takes and finishes a task, checks a late flow task escalated, makes a task.

## 0.34.0 – 2026-11-28 – **Direct insurer claiming, linked EFTPOS and Xero**
- **Direct claiming (ADR 0047, guide H41)** – Claims settings › Funders › Direct claiming: Off (claim file or portal), Training simulator or Connected (FHIR, needs the funder's provider agreement, address and key).
  - Ready claims: **Send straight to the funder**. Draft prior approvals: **Send straight to funder**. Answers come back by themselves every 15 minutes (or **Check funders now**): accepted, rejected, part paid, paid – payments go onto the invoice; approvals get the funder's reference, amount and valid-until date.
  - If the funder can't be reached the claim stays ready and can still go by file.
- **Linked EFTPOS terminal (Windcave)** – the amount goes to the terminal by itself and the result comes back (card type and last four digits only). Needs a Windcave merchant agreement and HIT user and key.
  - **Refund to card** on an approved EFTPOS payment (Finance): up to what is left, with a reason; comes off the invoice. Settlement shows refunds.
- **Credit notes** – on an issued invoice: Credit note takes money off without a payment (numbered CN000001…).
- **Xero** – contacts matched by name and email (or made) once and remembered; credit notes sent and allocated to the invoice (or as credit lines in the import file); refunds listed once to record by hand.
- Demo data: Southern Cross on the claiming simulator with a prior approval sent, a goodwill credit note.
- Test robot: refund to card and credit note; prior approval sent straight to Southern Cross and answered.

## 0.33.0 – 2026-11-28 – **Estimate follow-up**
- **Estimate follow-up (ADR 0046, guide H40)** – Before surgery › Estimate follow-up, and a Follow-up box on each issued estimate:
  - **Where each estimate is up to:** waiting to hear, accepted, declined (with the reason), insurer approval requested / approved (approval number) / declined, deposit paid, booked, invoiced, expired – with the history of who recorded what and when, and an optional date to follow up again.
  - **Lists:** to chase (nothing heard after 7 days, insurer not answered, accepted but not booked, follow-up date reached), running out (within 14 days), accepted – to book or invoice, expired, all open. Estimates past their valid-until date are marked expired each day.
  - **Make invoice:** a draft invoice in Invoices & payments from an accepted estimate – the same lines and prices, the insurer and approval number, a note of the deposit paid.
  - **Report:** issued, accepted, declined, booked and expired estimates, value accepted, accept rate and days to accept – by surgeon, procedure, funding and month.
- Demo data: an accepted estimate with a deposit, one waiting for insurer approval (to chase today), one declined.
- Test robot: records an insurer approval and makes an invoice from an accepted estimate.

## 0.32.0 – 2026-11-28 – **Refunds, payment plans and automatic statements**
- **Online payments extras (ADR 0045, guide H39)**:
  - **Refunds:** refund part or all of an online payment back to the card (Windcave refund, or the simulator). Money that never went on an invoice goes back first (and clears Needs attention); the rest comes off the invoices it paid. New permission "Refund online payments" (Finance). Refunds tab.
  - **Payment plans:** weekly, fortnightly or monthly instalments for one or more invoices (up to 24). Any payment on those invoices counts – desk, online or bank. Shows what is paid, what is still to pay, the next date and whether the patient is behind; completes itself when paid off. Reminder with a payment link before each instalment.
  - **Every day, automatically** (after 9 am, or "Run the daily round now"): statements prepared (and sent if wanted) on a chosen day of the month; first and second overdue reminders after the due date, once each per invoice; payment plan reminders. All off until switched on.
  - **Insurer shortfalls** (optional): what is left on an insurer invoice after the insurer has paid goes on statements, reminders and plans.
  - Patients keeping up with a payment plan are left off statements and overdue reminders.
- Reminders: new message kinds "Overdue reminder" and "Payment plan reminder"; templates can use {Amount} and {InvoiceNumber}.
- Billing: refunds recorded as negative payments.
- Demo data: a refund and a payment plan; overdue reminders at 14 and 28 days; shortfalls on.
- Test robot: refund through the simulator, payment plan instalments, reception cannot refund or make plans.

## 0.31.0 – 2026-11-28 – **Prescribing and barcode medicine checks**
- **Prescribing module (ADR 0044, guide H38)** – licence "prescribing"; permissions View / Prescribe / Manage (Anaesthetist all three, Surgeon View and Prescribe, Nurse View, System administrator Manage); "Prescribing" under Day of surgery.
  - **Medicine chart:** prescribers order medicines on the episode (once, regular or as needed, how often, what for); nurses press Give to chart against an order; once-only orders are then Given; stop with a reason.
  - **Barcode check when giving a medicine:** scan the wristband and the pack (GS1 DataMatrix or linear barcode). Right patient, right medicine (or same ingredients – check the dose), not expired, ordered. Off / Advise / Enforce (default Off); someone else's wristband can never be overridden. Batch and expiry kept with the record. Barcode check report (how often scanned, every stop and override).
  - **Prescriptions to take home:** from the clinical record (Discharge). Registered prescribers only (HPI CPN), signed by the prescriber, printed with the NZePS barcode, sent to NZePS when connected (Simulator for training), a FHIR copy to a folder as the fallback, send again, cancel (also in NZePS). Controlled drugs always need a written signature.
  - Set-up wizard, demo data (prescribers, chart orders, barcode checks, one sent and one draft prescription), patient merge, self-test entries, reporting foreign keys.
- Test robot: **Prescribing** steps (surgeon signs and prints; nurse barcode check incl. wrong wristband; reception cannot prescribe).
- Also in this release – **Easier editing**:
  - **Edit and add forms open in a pop-up window** (`components/Modal.tsx`, the browser's own dialog) instead of further down the page, where pressing Edit looked like it did nothing. About 40 forms on 25 screens: organisation set-up, fees, medicines, roster, regular theatre lists, letters, practices, printers, credentialing, CSSD, assets, stock, suppliers, scribe, messaging interfaces and tables, funders, estimates admin, follow-up plans, coding (NBRS, advice, picklist), monitors, outbox confirmations and patient contact details. Esc, Cancel or × closes; the page behind is dimmed. Full screen on phones.
  - Forms that are always on the page for adding (endoscopy findings, polyps, tattoos, biopsies; scribe dictionary; coding picklist) stay in place for adding and open in a pop-up when Edit is pressed.
  - Test robot: the explorer also recognises open pop-ups (`dialog[open]`) and reloads the page before pressing the next button.

## 0.30.0 – 2026-11-28 – **Online payments and statements**
- **Online payments module (ADR 0043, guide H37)** – licence "payments"; permissions View / Send links and statements / Settings (Finance all three; Reception View and Send); "Online payments" under After surgery.
  - **Payment links:** from an invoice (Pay online › Send payment link, or make a link to copy). The patient opens it on any device, enters their date of birth (five tries then a 30-minute lock), sees what is owing and pays all or part by card on the provider's own page – card numbers never reach BrightPAS.
  - **Providers:** Windcave hosted payment page (REST API, key stored protected) or the Simulator for training. The result is always read back from the provider; a background check settles payments the patient never came back from.
  - **Applied automatically** to the invoice(s), oldest first, exactly once; money that cannot be applied (e.g. paid at the desk meanwhile) is listed under **Needs attention** to refund or apply by hand.
  - **Statements:** prepare a run for all self-funded balances, check it, then send – by email or text with a payment link, or in one PDF to print and post (each with its own payment link). Statement PDF for staff and for the patient through their link.
  - Set-up wizard, demo data (simulator payments and a statement run), patient merge, self-test entries, reporting foreign keys.
- Reminders: new message kinds "Payment link" and "Statement" (text and email templates).
- Fixed (0.29.0): the consent booking gate caused a start-up loop in the web app's services (found by running the tests against SQL Server).
- Test robot: **Online payments** steps (Finance sends a link; patient pays on a phone through the simulator; statements to post print; reception cannot change the settings).

## 0.29.0 – 2026-11-25 – **E-consent and patient education**
- **E-consent module (ADR 0042, guide H36)** – licence "consent"; permissions View / Prepare and send / Confirm on the day / Write sheets / Approve sheets; "Consent" under Before surgery.
  - **Information sheets:** what the procedure is, benefits, risks with how often they happen (serious risks first), alternatives, without the procedure, anaesthetic, getting ready, recovery, videos and web pages. Versioned; a second clinician approves before patients see a sheet; approved sheets never change (new version instead). Three example sheets (example wording only).
  - **Consent per booking:** "To prepare" lists upcoming bookings without a consent with the suggested sheet; add risks for this patient and a note; send by text and email (secure link + date of birth, five tries then a 30-minute lock), or copy the link.
  - **Patient page:** read each section and tick it, watch the videos, ask the surgeon's team a question (answered on the page), sign with a typed name and optional drawn signature – or a parent, guardian, welfare guardian or EPOA attorney signs; interpreter recorded. Withdraw at any time.
  - **Paper consent** scanned in; **signed PDF** filed in the patient record and replaced by the confirmed copy; **confirm on the day** ticks the theatre consent check; withdrawal clears it.
  - Points to check (question waiting, not signed close to the day, link expired, under 16, representative, interpreter), journey step and My list to-dos, optional "signed before confirming a booking" gate (off), set-up wizard, demo data, patient merge, self-test entries, reporting foreign keys.
- Reminders: new message kind "Consent link" (text and email templates).
- Test robot: **E-consent** steps (nurse sends; patient reads and signs on a phone; nurse confirms; reception cannot approve a sheet).

## 0.28.0 – 2026-11-25 – **Bookings from specialists' rooms**
- **Bookings from rooms module (ADR 0041, guide H35)** – licence "ebookings"; permissions Send booking requests (Surgeon, PA, Specialist portal) and Manage booking requests (Reception / Booking); "Bookings from rooms" under Before surgery.
  - **Portal:** specialists and PAs send a booking request from the specialist portal – patient, procedure (from TDS's list or typed), side, anaesthetic, minutes, urgency, funding and approval/claim number, dates wanted and days to avoid, clinical notes, pre-op details (weight, height, BMI, ASA, diabetes, sleep apnoea, blood thinners, allergies, responsible adult, consent) and up to 8 letters/scans. They see each request's status, answer TDS's questions, add files, withdraw, and see the waitlist status and booked date once accepted. A possible duplicate must be confirmed.
  - **Booking office:** list by To do / Waiting for the rooms / Accepted / Declined; "points to check" for day-surgery suitability and missing paperwork; ask the rooms a question; match the patient (same NHI or same date of birth and name – a different NHI is refused) or register them from the request; **accept onto the waitlist** (referral and waitlist entry created, the rooms' dates and pre-op details in the waitlist notes, files filed in the patient record) or decline with a reason. Requests received by phone or fax can be entered here. My list shows requests to check.
  - **Files from practice systems:** BrightPAS booking JSON (example file to give practices) or HL7 v2 REF^I12 referrals – upload, or a watched share/USB folder checked every two minutes; the same rooms reference is never imported twice.
  - Optional email to the rooms contact when TDS asks, accepts or declines (no patient details; uses the Reminders email settings).
  - Set-up wizard, demo data (requests at every stage, an HL7 import), patient merge, self-test entries, reporting foreign keys.
- IIS upload limit raised from 50 MB to 130 MB (web.config and Setup) so NZ Formulary PDFs up to 120 MB import on IIS; other pages keep the app's normal 30 MB limit.
- Demo data: the medicines step picks the patient's original penicillin allergy (a second, date-dependent alert from the questionnaire made loading fail on some days).
- Test robot: **Bookings from rooms** steps (PA answers a question, sends a request with a letter; booking office registers and accepts; HL7 import; PA can't see the office list or another specialist's request).

## 0.27.0 – 2026-11-25 – **Medicines and medicine safety: dose limits, allergy groups and interactions**
- **Medicines module (ADR 0040, guide H34)** – licence "medicines"; permissions View / Medicines list / Rules / Approve rules; Medicines under Day of surgery.
  - **Medicines list:** starter list of about 45 day-surgery medicines with strengths, TDS's own entries (ingredients, strength per tablet/vial or per mL, usual route, pack barcodes), other names for ingredients (Panadol, lignocaine, Augmentin…). **Import** the free NZULM monthly file (or TDS's own list) with a column layout chosen once and saved; medicines missing from a full file are made inactive.
  - **Rules:** versioned and clinician-approved like the triage rules – dose limits (per dose, per 24 hours across every product, per kg, hours apart, by route and age), allergy groups (penicillins, cephalosporins, NSAIDs, opioids…), cross-reactions (penicillin → cephalosporin) and interactions (QT, serotonin, sedation, bleeding, Parkinson's, sugammadex and contraception…). Example rules ship as a draft, **not clinically approved**.
  - **Checks when charting:** the clinical record checks each medicine as it is typed – allergies (by link, name or other name), dose limits with the 24-hour total from every episode (SaferSleep filings included), weight from triage or the questionnaire, too soon / possible double dose, interactions with medicines already given and the patient's own medicines from the questionnaire. Anything that couldn't be checked is said. **Advise** (default: shown, never blocked) or **Enforce** (a stop needs a reason). Every check is kept with its findings and any reason; the medicines list shows "checked – clear", "warnings" or "given despite a stop".
  - **Allergy links:** link a patient's allergy alert to an ingredient or group on the patient page, so checks don't depend on the wording.
  - Report (stops and overrides), set-up wizard, demo data (rules approved for demonstration only, a linked penicillin allergy, checks), patient merge, self-test entries, barcode lookup ready for barcode medicine administration.
- **NZ Formulary import (NZF and NZFC):** import the monthly PDFs (upload, a watched share/USB folder, or automatic download on the first working day of the month, default address nzf.org.nz/home/downloadpdf). BrightPAS reads every drug monograph – indications, contra-indications, cautions, renal and hepatic impairment, pregnancy, breast-feeding, adverse effects, patient advice, dosing by indication/route/age/weight, preparations – and adds the drug names and synonyms to the medicines list. NZF real release 173: 1,464 monographs and 4,698 dosing lines in 23 s; NZFC 972 monographs. Shown under Medicines › NZ Formulary and linked from the medicine check; where TDS has no dose limit the check shows the NZF dosing (information only); **Suggest from NZF** fills a draft rule set with limits for the TDS list (highest per route and age/weight band) for clinicians to tick and approve. Dose limits can now have a body-weight band.
- NZULM carries no dosing or interaction information (clinical decision support is in the licensed NZ Formulary), so the rules are TDS's own until a licensed source is added.
- SaferSleep: no change needed – HL7 results, file import and a watched folder have been in place since 0.17/0.18.
- Audit log: writers now queue on one database lock, so two staff saving at the same moment no longer deadlock (an occasional failed page load under the robot's load).
- Test robot: **Medicines & medicine safety** steps (live check, enforce with/without a reason, patient panel, barcode, nurse can't approve).

## 0.26.0 – 2026-11-24 – **Claims, Xero, EFTPOS and NHI/HPI**
- **Claims & payments module (spec 7.12, ADR 0039, guide H33)** – permissions View / Manage / Settings, Take payments, NHI & HPI lookups; "ACC & insurer claims" under After surgery.
  - **Prior approvals:** request, record the funder's answer (approved, part approved, declined with reason), valid-until; expired automatically.
  - **Claims from invoices:** one click from an issued ACC/insurer invoice; plain-English checks that say how to fix each problem (NHI, ACC claim number, membership number, prior approval granted, still valid, covers the amount); claim file per funder (encrypted) or "sent on the portal"; funder's answer; close without payment.
  - **Remittances:** import the funder's CSV – paid lines are recorded on the invoice, declined lines reject the claim, unmatched lines are kept to follow up; a file can't be imported twice. Aged claims by funder.
  - **Xero:** file of issued invoices to import in Xero, or a direct connection that sends invoices and payments; each goes once; earlier files can be downloaded again.
  - **EFTPOS:** take payment on the invoice – stand-alone terminal (record the receipt) or training simulator; only the last four digits are kept; daily settlement.
  - **NHI & HPI:** "Check with the NHI" on the patient page (accept address/contact changes; name and date of birth need an identity correction); find practitioners and GP practices in the HPI; import the GP practice list from a file when there's no connection.
- Journey: the "Paid" step for funder invoices follows the claim; My list shows claims to fix and approvals to send.
- **Security testing (report: "BrightPAS 0.26.0 – Security test report"):** new authenticated penetration and denial-of-service test `tools/security/pentest.py` (63 tests) alongside the Setup self-test. Fixed: sign-in and set-up rate limits now per client address (one attacker could block everyone's sign-in); signing out revokes the session (a copied cookie no longer works); each authenticator code works once per account; NHI/HPI connection settings readable only with Claims Settings.
- Full robot run fixes: Claims settings opens for administrators (terminal card types); Form designer is only reachable by designers/approvers (fillers use their forms from the patient page); version links are 24 px tall; coding checks read "Must fix" / "Check" instead of "Error"; follow-up check-in scenario waits for the outbox hold and send cycle.
- Triage: a link to a triage that has since been re-run (new answers arrived) opens the current one instead of a read-only old record.
- Demo data: completed EMR records are written as at 5 pm so loading the demo late in the morning no longer fails ("time cannot be in the future").
- Demo: funders with provider numbers, approvals, claims at every stage, a remittance, an EFTPOS payment, Xero in file mode, training terminal and NHI simulator.

## 0.25.0 – 2026-11-24 – **Send safety, de-identified reports, form designer**
- **Outbox (spec 7.19, ADR 0038, guide H32):** messages wait 2 minutes (bulk reminders 10) so they can be stopped – **Undo send**; chosen message types need a second person to release them; **Send now** for urgent messages (audited); Outbox page with what's waiting and what went in the last 7 days.
- **Sent to the wrong person (7.20.3):** recall if still waiting, otherwise a correction notice to the same number/email (no patient details); letters get a retraction letter drafted; a privacy incident opens in Quality for the Privacy Officer's notifiable-breach assessment.
- **Right recipient (7.20.1):** HealthLink letters to a practice that isn't the patient's GP of record need a reason; attachments naming another NHI are stopped; plain-words confirmation before sending. New Quality indicator "Misdirection near misses".
- **De-identified reports (7.21):** extracts of operations, SSIs and follow-up as pseudonymised (study IDs, key kept by the Privacy Officer), de-identified (age bands, month/year, regions, coded clinicians, no free text, re-identification check) or aggregate (small cells and the cells that would reveal them suppressed); Privacy Officer approval for patient-level extracts; ethics reference for research; Māori data governance note for ethnicity; watermarked, encrypted, logged downloads.
- **Form designer (7.23):** design any form (text, numbers with ranges, dates, yes/no, pick lists with scores, signatures, calculations such as BMI and scores, NHI check), show/hide logic, sections; answers flow into the record (allergies → alerts, measurements → triage); versions with testing, Clinical Governance approval for clinical forms and licence check for licensed forms; import from CSV question lists, FHIR Questionnaires and fillable PDFs; FHIR export; fill in on the patient page; print.
- Demo: pre-op nursing assessment and CSSD daily checks forms; a Board extract and a research request for the Privacy Officer.

## 0.24.0 – 2026-11-24 – **Post-op follow-up and SSI surveillance**
- **Follow-up module (ADR 0037, guide H31, spec 7.26)** – permissions View / Record / Plans / Confirm SSI / Report; Follow-up in the main menu.
  - **Plans:** next-working-day call, day-5 wound check by text, day-30 SSI check (90 with an implant), extra call for high-risk patients; first matching plan by procedure, else default. Example plans – agree with the clinical team.
  - **Contacts made at discharge** on NZ clinic days (public holidays and Nelson Anniversary Day skipped); worklists Due today / Overdue / Concerns / Escalations / Next 2 weeks / Calendar / Unreachable / Done.
  - **Call script** (pain, nausea, bleeding, wound, fever, eating, bowels/bladder, mobility, medicines, antibiotics, GP/ED visits, return to work, satisfaction); no answer → tried again next clinic day, unreachable after the plan's attempts; escalations (advice, GP, return to TDS, surgeon, ED) tracked until closed; Quality incident from a contact.
  - **Patient check-in by text/email:** secret link + date of birth (locks after 5 tries); warning answers put a call back on today's list and text the duty nurse (no patient details); unanswered links become phone calls.
  - **SSI surveillance:** suspected SSI from the wound answers → record with onset, signs, source, treatment and the operation's risk factors (wound class, skin prep, duration, antibiotic timing, temperature, ASA, BMI, diabetes, implant); classified superficial / deep / organ-space by the infection prevention lead; Quality incident; SSI-yyyy-nnn numbers.
  - **GP letter** asking for wound infections within 30/90 days (drafted automatically); report (completion, concerns, escalations, returns, satisfaction, SSI rate by procedure and surgeon); Quality indicators for SSI and follow-up completion; encrypted SSI export file.
- Answers and risk factors are stored one per row (3NF). Journey and My list show follow-up calls, concerns, escalations and SSIs to classify.

## 0.23.0 – 2026-11-23 – **Patient journey: the whole system follows the patient**
- **Journey on every patient page (ADR 0036, guide H30)** – referral → waitlist → estimate → questionnaire → triage → booked → reminders → admitted → theatre → recovery → discharged → follow-up → paid → coded, each stage done / to do now / waiting / stopped / later, with **one big "next step" button** that opens the right screen; other episodes and "start something new" (referral, estimate, theatre date, clinic appointment).
- **My list** (home page) – everything you can act on across every module, grouped Theatre today / Before surgery / After surgery, most urgent first, with "Start here". Only shows what your role can do.
- **Theatre day board** – today's patients in Coming in / Admitted / In theatre / Recovery / Gone home, one tap to move on, alerts, triage outcome and precautions on each card; refreshes every 30 seconds.
- **Simpler menu** – My list, Patients, Theatre day; everything else in groups (Before surgery, Day of surgery, After surgery, Running TDS, Administration) that open on the page you're on.
- An invoice started from the journey is linked to the booking. Robot: each role's list is followed without the menu.

## 0.22.0 – 2026-11-23 – **Triage & suitability**
- **Triage & suitability module (ADR 0035, guide H29, spec 7.25)** – initial and post-booking triage; permissions *View*, *Assess*, *Review* and rule *Edit*/*Approve*; demo account **fgrant** (anaesthetist) and **nurse**.
  - **Risk profile:** BMI, STOP-BANG, Clinical Frailty Scale, VTE (Caprini subset), RCRI and a suggested ASA with reasons; findings with the rule that fired; missing information; precautions; what changed since the last triage.
  - **Facts** from the patient record, the questionnaire (now PAQ-2: snoring/apnoea, neck size, stairs, recent heart attack or stroke, home oxygen, GLP-1 medicines), labs from the last 6 months and staff findings (override patient answers with a reason).
  - **Versioned suitability rules and medicine prompts:** draft, clinical approval with an approval record, retire. Example rules shipped as a draft – not clinically approved.
  - **Sign-off:** BrightPAS suggests, a clinician decides; a different outcome needs a reason; anaesthetist-only outcomes and ASA confirmation; sets the questionnaire's triage colour.
  - **Re-triage** on new answers, new results, booking changes and old sign-offs (every 5 minutes); history kept; "got worse" worklist.
  - **Booking hold:** optional – a booking cannot be confirmed until triage is signed off as suitable (all or listed procedures).
  - Worklists, patient panel, theatre-list badge with precautions, report; set-up wizard, demo data, robot steps, patient merge.

## 0.21.0 – 2026-11-23 – **Procedure estimates: TDS Estimates moved into BrightPAS**
- **Procedure estimates module (ADR 0034, guide H28, spec 7.24)** – TDS's estimate builder (standalone TDS Estimates v1.5) as a licensed BrightPAS module; permissions *Build estimates* (Reception, Finance) and *Manage estimates* (Finance); demo account **finance** (Grace Liu).
  - **Builder:** form on the left (patient, funding, procedure, add-ons, other charges, "if required" lines, manual fees, notes), live totals and warnings on the right; Save draft / Save & issue / PDF / Email… / Save to Incisive / Duplicate / Cancel / Save as template. Start from a template.
  - **Same rules and totals as v1.5:** facility/surgeon/anaesthetist/consumables, surgeon fees per surgeon or "All surgeons", surgeon and all-in add-ons itemised, included add-ons can't be charged twice, special packages, $90 per started 15 extra minutes, 100%/200% multiplier, 50% deposit 14 days before, valid 3 months, EST-yymmdd-NHI references. All 69 procedure totals and the v1.5 self-test scenarios are unit tests against TDS's real price list.
  - **Printed estimate** in the v1.5 layout with the TDS logo and footer; a PDF copy kept (encrypted) when issued and on every later change.
  - **Email safety:** right-recipient checks, confirm tick, PDF password (patients DOB DDMMYY by default, insurers none), Outlook draft or send through the Reminders mail server with a **10-minute hold** in the Estimate outbox (stop / send now); editing an estimate stops its held email.
  - **Patient link:** New estimate from a patient record (prefilled; returning patients' insurer carried over); estimates listed on the patient page.
  - **Admin:** templates, procedures with surgeon fees and internal costing, surgeons, add-ons, specialties, stock and charge-out, pricing and stock spreadsheet imports (difference list, approval, warnings, scheduled future prices, price-change impact), downloads in the same layouts, settings and wording; safe delete (used items can only be hidden).
  - Set-up wizard, demo data (TDS's price list and stock list), robot steps, patient merge.

## 0.20.0 – 2026-11-16 – **Clinical coding and statutory reporting (spec 7.11): NMDS and NBRS** – and endoscopy video retention with an encrypted archive
- **Coding & statutory reporting module (ADR 0033, guide H27)** – new role **Clinical Coder** (demo account **coder**):
  - **Coder workbench** for ICD-10-AM/ACHI/ACS **Twelfth Edition** (NZ, clinical coding system 16): every discharged event joins the queue with its purchaser code; code search by code or words; the procedure picklist offers the usual codes for the booked procedure; **edit checks** – one principal diagnosis, code table type/validity, ACS 0049 never-assign codes, sex and age edits, dates, ACS 0031 anaesthesia (and no 92513), ACS 2001 external causes with injuries, and the **NZ Clinical Coding Conventions and NMDS Reporting Requirements** (Z03.6 with substance, place and activity; free text for complications, injuries and external causes; mesh details; gender reaffirming surgery from 1 July 2025). Errors stop "coded"; warnings do not.
  - **Advice library** with each item's **NZ review status** – IHACPA advice for Thirteenth Edition is shown only once Health NZ has reviewed it for Twelfth Edition coding.
  - **Code table import** (the licensed table Health NZ supplies, CSV) – a new edition is an import and a setting, not a rebuild.
  - **NMDS private hospitals load file** (AAA0YYMM.CSV, Health NZ layout) with pre-submission checks, a submission log, Health NZ error recording and **resubmission** with the same record id; contracted Health NZ events are left to the District unless TDS reports them (NZ convention on ACS 0029); events past 21 days flagged.
  - **NBRS** (file specification 4.5, V04.0): entries from Health NZ funded waitlist entries, booked/certainty/deferred/rebooked/exit/change/delete/erase events checked against the NBRS error conditions, **AAA00001.NBR batches** with gap-free CMPL/PROD numbering, and **acknowledgement (.NBK) import**. Clinician Medical Council numbers for clinical responsibility codes.
  - Files download through the secure export (AES-256 ZIP); module set-up wizard; demo data (sample codes only); test robot steps.
- **Endoscopy video retention:** videos are kept **30 days** by default, then deleted after an **AES-256 encrypted copy** is written to the archive folder (network share or USB drive on the server) with the archive password; without folder/password, or if the copy fails, videos are kept and the settings page says how many are waiting. Single videos can be archived any time.
- "Coming later" licence entry is now **Claims & payments** (ACC and insurer claims, Xero, EFTPOS, NHI/HPI lookups).

## 0.19.1 – 2026-11-16 – **Monitor feed checked against the GE CARESCAPE Gateway Technical Manual (software 2.2)**
- **GE's own message form accepted** as well as IHE PCD-01: the parameter names in the manual's Appendix E (HR, SPO2-%, SPO2-R, NBP-S/D/M, AR1–8 and ABP1–8 arterial pressures, CO2-EX, CO2-RR, TP1-1/TP1-2) and GE's units ("mm (hg)", "cel"). A second SpO2 probe is not taken. End-tidal CO2 sent as a **percentage** is converted to mmHg using the barometric pressure in the same message (760 mmHg if none).
- **Readings the gateway back-collects** (up to 8 hours held by a monitor while it was offline) are now kept, and filed to whichever patient was connected at the time of each reading – never to the patient connected now. Before, the live feed dropped anything older than the last reading. Values the gateway sends again are kept once.
- **End of daylight saving:** the gateway repeats wall-clock timestamps in the 02:00 hour. On the live feed a timestamp with no offset in that hour is now placed by when it arrived, so the second 02:xx is not filed an hour early (and dropped). Files imported later keep the first occurrence.
- A caret in the gateway's HIS mapping (it arrives doubled, UNIT^^BED) still matches the monitor.
- Checked, no change needed: the gateway connects to BrightPAS as the TCP client (BrightPAS listens on the monitor interface); collection intervals on the gateway are 1–60 minutes, so the 5/15-minute chart intervals work with a 1- or 5-minute gateway setting.
- **Olympus CV-1500:** Olympus's own sales sheet lists still pictures as TIFF (standard) or JPEG (low quality) to portable memory, an image filing system or a server, SDI video outputs and remote control of a recorder – it does not mention DICOM. BrightPAS already takes both routes (DICOM node, and TIFF/JPEG from USB or a watched folder), so nothing changes until Olympus confirms which the tower uses.
- **SaferSleep:** no public interface specification – the record profile stays BrightPAS's own until SaferSleep supply theirs.

## 0.19.0 – 2026-11-16 – **Quality management, incidents and complaints (spec 7.12, 7.14)** – also releases 0.18.0 below
- **Quality module (ADR 0031, guide H25):**
  - **Incidents:** any staff member reports from the menu; triage with HQSC **SAC 1–4**; SAC 1–2 and Always Report and Review events escalate with HQSC notification due; **open disclosure** record; external notifications (HQSC, ACC treatment injury, Medsafe, HDC, Health NZ, WorkSafe, Privacy Commissioner, Coroner).
  - **Complaints:** Code of Rights Right 10 clock in working days (weekends, NZ public holidays with Mondayisation, Matariki, 25 Dec–15 Jan excluded; extra closed days in settings) – acknowledge within 5, decide within 10, extension +20; HDC/advocacy flags. Compliments recorded.
  - **Risk register** (5×5 matrix with bands), **corrective actions** (owner, due date, sign-off by a second person), **policies** with per-version read acknowledgement.
  - **Indicators:** built-in library calculated from BrightPAS data (day-of-surgery cancellation, transfers, Surgical Safety Checklist, counts, falls, SAC 1–2, complaint acknowledgement, caecal intubation and adenoma detection rates and more) with SPC charts (p/u/c, 3σ, shift and trend rules), red/amber/green targets and equity grouping.
  - Quality pack PDF through the secure export; patient merge; reporting views; module set-up wizard; Quality Manager role; demo data and account **quality**.
- **Daylight saving and leap years everywhere (ADR 0032):** one NZ time helper on every server whatever its time zone – the missing hour in September and the repeated hour in April are handled; steriliser cycles and night shifts across the change keep their real length (a night shift is paid 8 h or 10 h on change nights); date filters, reports and reporting views use NZ days; ages with a 29 February birthday count from 1 March in a common year; a machine record dated 29 February in a common year is refused. Screens show NZ time even on a PC set to another zone.
- **CSSD:** a cycle record imported from the machine arrives without its contents – scan the trays onto the load (new **Contents** box on the load); it cannot be released until they are listed.
- Test robot: **Quality** steps; offline import adds a real steriliser record.
- Not yet: patient surveys/PROMs, SSI surveillance, M&M, PDSA cycles and internal audit forms – these will be built on the form designer (0.22.0).

## 0.18.0 – 2026-11-16 – **Import from file when a connection is down (USB stick, network share)**
- **Every device and outside system can be fed from a file** when its network link is down (ADR 0030, guide H24). Imported messages go the same way as live ones – through the messaging interface for that module when there is one – so matching, checks, acknowledgement and audit are identical, and anything already received is not filed twice.
  - **Lab results:** Lab results › Import from file (HL7, many results per file, MLLP-framed or batched, or a ZIP). A **Watch a folder** interface can take results the lab saves to a share (demo: lab-share).
  - **Monitors:** Monitors & SaferSleep › Import from file – a gateway export is filed to whichever patient was connected to each monitor *at the time of each reading*; the monitor is not shown as online.
  - **SaferSleep:** records exported to a file are matched and filed like live ones.
  - **Endoscopy:** Pictures to match › Import DICOM files from the tower (USB export, ZIP with DICOMDIR); a procedure's Upload also takes a DICOM file; Settings › **Import folder** watches a share the tower saves to and moves files to processed\ or failed\. Videos are no longer stored twice when the same DICOM arrives again.
  - **Scribe:** a recording from a dictaphone or phone can be uploaded to a session instead of recording live (consent still required).
  - **Messaging:** Import from file on every inbound interface (any format it takes).
  - **CSSD steriliser cycle records:** CSSD › Loads › Cycle records (USB) – the steriliser's own cycle files (tested with TDS's Sterilizer 1 records) become loads waiting for release with the temperature/pressure **curve** and BrightPAS's checks: plateau time at or above the set temperature against the set hold, plateau within set +3 °C, and saturated steam (temperature vs pressure, ±2 °C). A cycle already held is skipped. A **log folder** can be watched instead.
- Watched folders now split HL7 files with many messages into separate messages.
- Test robot: **Offline import (USB / share)** steps – lab file on screen (and again: already held), lab share, monitor export, SaferSleep file, tower DICOM ZIP, endoscopy import folder, dictaphone recording.

## 0.17.0 – 2026-11-14 – **Devices & SaferSleep: bedside monitor feeds with nurse validation, and the anaesthetic record interface (foundations)**
- **Devices & SaferSleep module (ADR 0029, spec 6 and 7.6):** built on the messaging engine, so allowed-IP lists, the message store and the message viewer apply.
  - **Bedside monitors (GE CARESCAPE B450 / B1x5 through the CARESCAPE Gateway):** vital signs arrive as HL7 ORU (IEEE 11073 codes; plain labels accepted) – heart rate, pulse, SpO2, NIBP, arterial pressure, respiratory rate, temperature, end-tidal CO2. Units are normalised, impossible values are discarded as artefact, and readings are kept at most every 30 seconds. A monitor BrightPAS does not know is **refused**, so a gateway set-up fault is seen.
  - **Connecting a patient:** on the clinical record's new **Monitor & anaesthesia** tab a nurse chooses the monitor at the bedside, sees its live values, and connects. One patient per monitor and one monitor per patient – enforced by the database. Moving from theatre to recovery swaps the monitor in one step. A monitor that is admitted to a different NHI cannot be connected. Monitors disconnect by themselves at discharge. Optional automatic connection when the monitor sends the NHI of an admitted patient.
  - **Nothing is charted until a nurse validates it:** every 5 minutes in theatre and recovery (15 on the ward; settings) a reading is offered. The nurse ticks the values to accept, adds consciousness, pain, oxygen and sedation, and presses **Validate and chart** – it becomes a normal observation marked *Device* with the early warning score – or **Don't chart** with a reason (artefact, probe off). Trend chart of the monitor values on the episode.
  - **SaferSleep out:** the admitted patient and booking are sent as ADT (A01 on admission or on entering theatre, A08 on request, A03 on discharge) with NHI, name, date of birth, location, surgeon, anaesthetist, planned procedure and recorded allergies. When no allergy is recorded nothing is said about allergies.
  - **SaferSleep in:** the completed anaesthetic record (drugs, infusions, events, vital signs and the PDF) is matched by the visit number BrightPAS sent (else NHI and a single admission that day) and filed: PDF in the patient's documents, a signed anaesthetic note, and the drugs in the medicines list marked *SaferSleep*. A **correction** replaces the earlier filing; a resent message is not filed twice; a record whose NHI does not fit the visit is **refused**; anything unmatched waits under **Monitors & SaferSleep › SaferSleep** to be filed by hand (only that patient's episodes are offered).
  - **Monitors & SaferSleep** page: monitors with live status (online/offline, connected patient, NHI mismatch warning), interfaces, anaesthetic records, settings. Module set-up wizard, patient merge, standards self-test, reporting views vDeviceCapture and vAnaestheticDrug, demonstration monitors and records. New permissions: devices.use (Nurse, Anaesthetist), devices.manage (System Administrator).
  - **Not included, on purpose:** waveforms and alarms. BrightPAS is a record; the monitor and central station remain the alarm system.
- The HL7 layouts are BrightPAS interface profiles built from the standards. **Before go-live** capture real messages from TDS's CARESCAPE Gateway and agree the record layout with SaferSleep (mapping changes only).
- Release build now **fails if any dependency has a known vulnerability** (NuGet and npm audit).
- **Hardening and review (before release):**
  - **.NET code analysis is part of the build:** recommended rules plus every security and reliability rule; any finding fails the build. Rules turned off on purpose are listed with the reason in `.editorconfig`. All findings were fixed: culture-safe string comparisons, the security self-test's deliberate old-TLS probe scoped and documented, a certificate leak in the self-test fixed.
  - **Every process runs in New Zealand English** (web, Setup, test robot, licence tools), so the server's regional settings cannot change number or date formats in HL7, CSV or JSON.
  - **Listeners that file clinical data now fail closed:** an MLLP interface that hands messages to a module (lab results, monitors, SaferSleep) must list the systems allowed to connect, and with no list it refuses everyone (previously anyone could connect). The old Labs:Mllp listener does the same. A lab interface created from settings at upgrade with no allowed address is created switched off.
  - **Licences signed with the development key are refused by a build that contains the production key** (the development private key is in the source). Licensing:AllowDevelopmentKey can still switch it on for a test server.
  - Patch updates: Microsoft.Data.SqlClient 7.1.2, Microsoft.Extensions.Http 10.0.14, test SDK 18.12.
  - **Accessibility clean-up of older pages** (the robot's remaining warnings): column headings on the printer, document and totals tables; the referral list opens a row with a real button; calendar and roster entries at least 24 px and no longer cut off; better contrast on switched-off interfaces and roster entries; larger expand/collapse buttons in the message and mapping trees.
  - **Specification aligned with the build:** bedside monitors added to spec 4.7, section 6 and 7.6; Appendix C updated; new `docs/spec-traceability.md` links every specification section to its code, decision record and tests, and lists where the build differs.
- Test robot: **virtual GE monitor gateway and virtual SaferSleep** – admits a demonstration patient, connects a monitor on screen, checks nothing is charted before validation, validates, wrong-NHI monitor refused, unknown monitor and impossible values refused, ADT received by SaferSleep, record with PDF filed, correction, duplicate, wrong patient, and an unmatched record filed by hand.

## 0.16.0 – 2026-11-14 – **BrightPAS Scribe: AI dictation and ambient documentation (foundations)**
- **BrightPAS Scribe module (ADR 0028, spec 7.22 / 7.17):** everything the scribe writes is a **draft** until the clinician checks and signs it.
  - **Ambient scribe:** Start scribe from the clinical record (or Scribe › new session) → **patient consent** (this visit, or standing and withdrawable; product named) → record from a headset/desk microphone (encrypted, saved every few seconds) → **transcribe** → **draft** from a TDS template → **review screen** with the draft beside the transcript (hover a sentence to see where it came from; set speakers) and **safety checks** (doses, "units", trailing zeros, look-alike/sound-alike medicines, laterality, words the engine was unsure of) → confirm and **sign**. The signed note is filed as a PDF in the patient's documents and, with a booking, as a signed note in the clinical record marked **AI-assisted** with the engines and % edited. Audio is deleted on signing (or after a retention period).
  - **Dictation:** a Dictate button on note fields (clinical record notes, endoscopy conclusion/recommendations/patient advice) – voice commands ("new paragraph", "full stop", "comma", "scratch that", "next field"), TDS dictionary and NZ spelling, with the same safety warnings.
  - **NZ language:** NZ/AU spelling corrections (anaesthetic, oesophagus, haemorrhage …), te reo Māori kupu and place names with macrons, and a **TDS custom dictionary** (clinicians, medicines, procedures, places; "sounds like" corrections) – clinician names added automatically on the demo system.
  - **Engines (spec 7.22.3):** speech = Off, on site (any OpenAI-compatible transcription server, e.g. Whisper) or cloud; drafting = **template only (no AI)**, on-site language model (OpenAI-compatible chat) or **Claude API with a de-identified transcript** (names, NHI, MRN, date of birth, phone, address replaced by tokens and put back only inside BrightPAS). Cloud processing needs the privacy assessment reference recorded.
  - **Templates** (consultation, pre-anaesthetic, triage call, pre-admission call, discharge summary, GP letter, patient instructions, post-op review) with versioning and **clinical governance approval** (not by the author); unapproved templates cannot be used.
  - **Medow Health option (spec 7.17):** switch on only after the PIA addendum, HISF supplier assessment and data processing agreement are recorded; sends only minimum data (first name, age, sex, procedure, alert types); drafts return by a **bearer-token API** (/api/scribe/inbound) or paste, as unsigned drafts marked Medow Health.
  - **Accuracy audit:** % of the draft changed before signing, per clinician and engine; every session, consent, draft and signature audit-logged; reporting view vScribeSession.
  - Module set-up wizard, patient merge, standards self-test, demonstration sessions. New permissions: scribe.use (Nurse, Anaesthetist, Surgeon / Endoscopist), scribe.approve (Surgeon / Endoscopist), scribe.manage (System Administrator). The browser may use the microphone on BrightPAS pages.
- Test robot: **virtual speech server and language model** – ambient session through the screens with the browser's virtual microphone (consent, record, transcribe, draft, safety checks, sign), cloud drafting checked for de-identification, dictation with NZ spelling/te reo/voice commands, Medow draft with token (wrong token refused).

## 0.15.1 – 2026-11-14 – **Endoscopy: NBSP extract, report to GP by HealthLink, drawing on pictures, 4K/MP4 capture, TIFF**
- **Bowel screening (NBSP):** Endoscopy › Bowel screening tab lists screening colonoscopies with the programme dataset (caecal intubation, BBPS, withdrawal, polyps seen/removed/retrieved, largest polyp, adenomas and advanced adenomas, serrated lesions, cancer suspected/confirmed, tattoos, complications, surveillance) and what is missing for each (NBSP number, signing, histology). **Download NBSP extract** gives an encrypted CSV (field layout to confirm with the National Screening Unit); exported procedures are marked.
- **Report to the GP by HealthLink:** a signed report can be sent with one click – a final covering letter (conclusion, recommendations, follow-up, histology to follow) with the **report PDF with pictures embedded in the HL7 REF^I12 (OBX ED)**; shown on the report with the letter number and HealthLink acknowledgement. Amending a report allows a corrected one to be sent. Letters gain PDF attachments (letters.LetterAttachments).
- **Drawing on pictures:** Draw on picture – arrow, circle, pen and text labels in five colours with undo; saved as an annotated copy linked to the original (never changed), which takes the original's place in the reports.
- **Capture quality:** choose 720p, 1080p or **4K**; the screen shows what the capture device is actually sending; recordings prefer **MP4 (H.264)** (WebM where the browser cannot) at 4/8/25 Mbit/s by resolution. Works with any capture device Windows shows as a camera (USB 4K boxes, internal cards, pass-through between tower and screen).
- **TIFF pictures:** TIFF uploads (and TIFF from capture boxes) are converted to PNG for viewing and reports; the original TIFF is kept and can be downloaded. Baseline 8-bit greyscale/RGB, uncompressed, LZW or PackBits.
- Messaging folder writer no longer fails when a file with the same name is still waiting in the folder (adds a suffix).
- Test robot: TIFF upload, drawing an arrow, endoscopy report to GP by virtual HealthLink (PDF inside the message), NBSP extract.

## 0.15.0 – 2026-11-14 – **Endoscopy: EndoBASE-style reporting with pictures and video from the Olympus tower**
- **Endoscopy module (ADR 0027, spec 7.18):** one procedure per endoscopy booking (gastroscopy, colonoscopy, flexible sigmoidoscopy, bidirectional), opened from **Endoscopy** (today's list) or **Endoscopy report** on a theatre list.
  - **Pictures and video from the tower:** a DICOM node for the Olympus towers – **worklist** (the tower shows today's patients with BrightPAS accession numbers), **storage** (JPEG, uncompressed and MPEG-4 video become pictures/videos on the procedure) and **MPPS** (start/end times). Pictures for an unknown patient wait in **Pictures to match**. Towers are accepted by their asset network address or AE title.
  - **Capture screen** for towers without DICOM: the capture card shows as a camera in the browser – live video, **Take picture** (Space / foot pedal), **Start/stop recording** (R) with video saved in chunks as it records; upload pictures or video from a file.
  - **Structured record (minimum standard terminology):** indications (incl. NBSP positive FIT), consent, sedation (medicines shown from the clinical record), scopes and tower (scope use recorded against the patient in Assets & CSSD; a scope that is not ready is refused), CO₂/water/ScopeGuide; gastroscopy extent, retroflexion, times and photo-documentation; colonoscopy extent, caecal landmarks, **Boston Bowel Preparation Scale**, withdrawal time (live timer), rectal retroflexion, reason if incomplete; modified Gloucester comfort.
  - **Findings** with grades (LA oesophagitis, Prague C&M, Forrest, Mayo, haemorrhoids …); **polyps** (site, distance, size, Paris, NICE/JNET, technique incl. EMR lift, en bloc/piecemeal, retrieval, pot, completeness, clips); **tattoos** (site, ink, volume, position to the lesion, linked polyp); **biopsies and therapy** (Sydney, coeliac, Seattle, random colonic; clips, banding, dilatation, APC …); complications.
  - **Pictures:** site, caption, link to polyp/finding, choose for the clinical and/or patient report; videos play in the browser; delete keeps who/when/why.
  - **Sign** with hard stops for the minimum dataset (extent, times, landmarks, BBPS, comfort, specimen pots, conclusion); **amend** with a reason; **histology** added after signing.
  - **Reports with pictures:** clinical report (for the record, GP and referrer) and a plain-language **patient report** (what we found, pictures, polyp/biopsy/tattoo advice, sedation and when to get help – wording editable in Settings); protected PDF download or saved to the patient's documents.
  - **Quality indicators** per endoscopist: caecal intubation, adenoma and serrated detection, polyp detection and retrieval, withdrawal time, adequate prep, discomfort, rectal retroflexion, complications; gastroscopy D2, retroflexion, ≥ 7 min, photo-documentation; targets set by TDS. Surveillance suggestion from polyp number/size/histology (to confirm clinically).
  - Video retention setting; module set-up wizard; patient merge; standards self-test; reporting views vEndoscopyProcedure, vEndoscopyPolyp; demonstration data (12 procedures with findings, polyps, histology, tattoos, biopsies and invented pictures).
  - New permissions: endoscopy.view, endoscopy.write (Nurse, Surgeon / Endoscopist), endoscopy.sign (Surgeon / Endoscopist), endoscopy.manage (System Administrator).
- The browser may now use the camera on BrightPAS pages (Permissions-Policy camera=self) – needed for the capture screen.
- Setup writes the media folder (Endoscopy:MediaPath = data folder\endoscopy).
- Demonstration messaging DICOM interface moved to port 11114 (the endoscopy node uses 11112).
- Test robot: **virtual Olympus tower** (DICOM echo, worklist, picture, MPPS, unmatched picture), **virtual capture card** (browser fake camera: two pictures and a recorded video) and both endoscopy reports checked for pictures.

## 0.14.0 – 2026-11-14 – **Clinical record (eMR): admission, safety checklist, theatre record, observations, medicines, discharge**
- **Clinical record module (ADR 0026, spec 7.7):** one episode per theatre/procedure booking, opened from **Clinical record** (today's patients) or the **Clinical record** link on a theatre list.
  - **Admission & risk:** nursing admission (identity band, allergies, fasting, escort); VTE (Caprini-based), falls, pressure injury (Braden), Clinical Frailty Scale and delirium (4AT) with live scores and advice. Admit needs the nursing admission.
  - **Surgical Safety Checklist (WHO / HQSC):** Sign In, Time Out, Sign Out in order; every item confirmed and each role named; Sign Out refused while counts are wrong.
  - **Theatre record:** times (in, anaesthetic, knife to skin, closure, out), position and pressure care, skin prep, diathermy unit and pad site, tourniquet, smoke evacuation, wound class, drains, dressings.
  - **Counts and specimens:** initial/additional/closing/final counts with second checker; discrepancies must be resolved; numbered specimens collected → sent → received by the lab.
  - **Observations** with an early warning score (NEWS-style bands – confirm against the HQSC NZ EWS chart before clinical use) and escalation wording; the source field is ready for monitor feeds (0.17.0).
  - **Medicines and fluids:** medicines given (barcode optional), **controlled drug register** with witnessed entries and running balance, fluid balance, blood products (two checkers, cold chain, reactions).
  - **Notes:** nursing, medical, operation, anaesthetic, discharge and patient-instruction notes from templates; draft or signed; amendments keep the original.
  - **Discharge:** criteria confirmed; escort home and overnight carer required after sedation/anaesthesia (or a recorded override); doctor review needed when the last EWS is above 2; Sign Out must be complete; emergency transfer to hospital recorded.
  - Patient merge, module set-up wizard, standards self-test, reporting views (vEpisode, vControlledDrugRegister), demonstration data (controlled drugs, six completed records, today's admitted patients).
  - New permissions: emr.view, emr.write, emr.controlled-drugs (Nurse and Anaesthetist all three; Surgeon view and write).
- Test robot: Clinical record page added; clinical buttons (admit, checklist, sign note, discharge, transfer) are never pressed by the explorer.
- Fix: reporting view for the controlled drug register failed to install (column named By).

## 0.13.0 – 2026-11-14 – **Assets & CSSD: equipment, sterile traceability, endoscopes, stock and purchasing**
- **Assets & CSSD module (ADR 0025, spec 7.9):**
  - **Equipment register:** asset number, category (incl. washers, sterilisers, AERs, endoscopes, patient monitors, endoscopy towers), make/model/serial, room, supplier, value, warranty, risk class, network address for devices that will connect. Planned maintenance, calibration, **electrical test-and-tag (AS/NZS 3760)**, biomedical checks and validation with due-date warnings. **Out-of-service lockout** by anyone who finds a fault; a failed electrical test locks the item out automatically and it cannot return to service until a passed test is recorded. Out-of-service machines cannot run loads.
  - **CSSD traceability (AS/NZS 5369:2023):** tray catalogue with contents lists; barcoded trays; Dirty → Washed → Packed (contents checked) → Sterile (use-by date) → Issued to a theatre case → Dirty, enforced. Washer, steam, low-temperature and AER loads entered by hand or **read from the machine's log file (Belimed and similar)**, with the raw log kept. **Parametric release** (good machine cycle, chemical/biological indicators, temperature; optional second person); a failed load quarantines its trays and raises a nonconformance. Tray labels to the Zebra printer. **Recall by load** quarantines stock and lists every patient/case; tracing by tray or patient.
  - **Endoscopes:** leak test, manual clean, AER cycle, drying cabinet, use on a patient, microbiology and repairs; "Ready" only after leak test and AER since last use and within the storage time (72 h default); failures quarantine and raise a nonconformance.
  - **Loan and trial sets:** expected → received → checked → reprocessed → used → returned (reprocess before return).
  - **Nonconformance / CAPA:** raised automatically or by hand; root cause and corrective action needed to close.
  - **Stock and implants:** lots and expiry, first-expiry-first-out use, stocktake adjustments, **implant records against the patient** (lot, serial, site) with recall by product and lot.
  - **Purchasing:** reorder alerts create draft orders per supplier; approval (purchasing.approve); goods receipt with lot/expiry; supplier invoices matched to goods received ($1 / 1 %); **Xero bills CSV** export.
  - Patient record panel "Sterile items, scopes & implants"; module set-up wizard; demonstration data (machines, six scopes, GE CARESCAPE monitors, Olympus tower, trays with contents, loads, a load waiting for release, a quarantined scope, a locked-out warmer, stock, an order, an invoice and an implant); reporting views vTrayTrace, vImplant, vMaintenanceDue; self-test suite; test-robot scenario "Virtual washer (Belimed log)".
  - New permissions: assets.view, assets.manage, cssd.process, cssd.release, stock.manage, purchasing.approve.
- Fix: the demonstration loader could fail on some days of the week ("theatre: no lists were created") and created fewer interface messages at weekends.
- Test robot: SMS quiet hours are switched off during the device tests (messages sent at night were held), and dangerous CSSD/stock buttons are never pressed by the explorer.
- Started: the clinical record (eMR) engine for 0.14.0 – services and tests only, not in the app yet.
- Tests: 301 + robot (full run on a fresh demonstration database: 1 problem – a log table 3 px too wide, fixed).

## 0.12.4 – 2026-11-13 – **Test robot: every page, every role, virtual devices and outside systems**
- **BrightPAS Test Robot (ADR 0024)** – new tool in the release (`BrightPAS-TestBot-0.12.4.zip`, Installation Guide Part E11). Run on the server against a **demonstration** system (it refuses anything else): it signs in as every demo account through the screens, opens every menu page and the record pages linked from them, presses tabs and harmless buttons, fills in and saves every form it can open, checks hidden pages cannot be reached by typing the address, checks sign-in refusals, and checks how screens read (WCAG 2.2 AA accessibility rules with axe-core, error text/record ids/code words on staff screens, NZ dates, one obvious main button, labelled fields, text and tap-target size, heading matches menu, page fits the window, speed, tablet and phone sizes).
- **Virtual devices and outside systems** run inside the robot, reached through BrightPAS's normal settings: a Modica-compatible SMS company with virtual phones (texts received, delivery receipts, patient replies, every due reminder checked), an email server with inboxes, Zebra wristband/label printers (labels checked and drawn as pictures), a DYMO printer, a document scanner (text recognition must read the scan), a barcode scanner, HealthLink (REF^I12 checked, acknowledgement returned, letter must show Acknowledged), a laboratory sending a result over MLLP, the patient portal opened from the SMS on a phone, and protected exports (AES ZIP, password-protected PDF, Xero timesheet). Settings changed for the tests are put back. Output: report.html with problems, warnings, device outputs and a picture of every screen, plus a zip to send to Claude.
- Fixes found by the robot:
  - **Send test** on SMS & email settings answered "Something went wrong" (500) although the message was sent (test messages have no patient). The test-message list (`?patientId=` empty) now finds them.
  - **Anaesthetists could not open Pre-admission forms** (menu offered it, server refused): staff who triage forms can now list them; sending still needs forms.send. The home-page count works for them too.
  - Pages typed into the address bar by someone without access crashed with a script error (e.g. Audit log, User accounts); every guarded page now says **Not available to you** without calling the server.
  - Back links and buttons offered to roles that cannot use them: "← Theatre lists" / "← Letters" for the System Administrator; **Record transfer** for the Privacy Officer (needs patient.edit).
  - Wide tables (Audit log, User accounts) no longer make the whole page scroll sideways.
  - Editing a regular theatre-list template still showed the previous error message.
  - Accessibility: link and calendar colours darkened to pass contrast; set-up progress bars, the licence file picker and reply/note boxes have labels; scrolling tables reachable by keyboard; tick boxes 24 px; calendar text 12 px.
  - Patient record: document date and uploader moved under the title so the list fits the card; portal shows "with Dr X, Procedure room 1 (endoscopy)" instead of doubled brackets; "Lab test import" heading matches the menu.
- New: named "any of" permission policies (`Permissions.AnyOf`), checked by the endpoint security test.
- Tests: 292 + the robot's full run against a fresh demonstration database.

## 0.12.3 – 2026-11-11 – **Demonstration system: everything already set up**
- **Demonstration data (ADR 0023):** Setup asks "Load demonstration data?" (or `--demo-data`). On a NEW database (default BrightPAS_Demo) the website creates an invented, fully set-up practice through the normal services: 22 staff accounts (one or more per role), clinicians with credentials and scope of practice, procedures and fees, about 90 test patients (Z NHIs) with alerts, documents (searchable referral and consent PDFs), GP practices and preferences, three months of theatre lists from regular templates (finished cases with theatre times, trays and scopes; today's lists in progress; future bookings with checklists, deposits and tentative bookings; cancellations and DNAs), clinic appointments, referrals (to triage, accepted, declined, withdrawn) and the waitlist (booked, waiting, on hold), pre-admission questionnaires (sent, to triage, triaged), estimates, invoices, part payments and overdue accounts, lab results (normal, abnormal, acknowledged, one unmatched), letters (drafts, printed, GP letters via HealthLink test mode), SMS reminders and replies in test mode, portal links, a PA link and portal requests, the roster with leave and a shift swap, an identity correction and a patient merge waiting for the Privacy Officer, and the messaging engine with interfaces, a translation table, live mappings, a mapping change awaiting second-person approval, flows and message traffic. Every module is marked set up by its own wizard checks.
- Demo systems show a purple **DEMONSTRATION SYSTEM** bar on every page, and the sign-in page lists the demo accounts with the shared password and authenticator key. Setup prints the same details at the end. Refused on any database that already has user accounts.
- Fix: **Send a test message** (SMS & email › Settings) failed on SQL Server because test messages have no patient (foreign key added in 0.10) – this also stopped the SMS & email set-up wizard from finishing. Test messages are now stored without a patient.
- Fix: the home page greeting used "Dr" instead of the first name.

## 0.12.2 – 2026-11-10 – **Text recognition can no longer stop the website**
- Fix: on a server without the Visual C++ Redistributable, the text-recognition (OCR) engine crashed the whole website about 15 seconds after start (HTTP Error 500.30). OCR now runs each page in a separate short-lived helper process: if the engine cannot start or crashes, the website keeps running, OCR pauses for 30 minutes and Security & printers shows the reason with **Try again**.
- **Logging and error trapping (ADR 0022):** the website now writes its own daily log file (C:\ProgramData\BrightPAS\logs\BrightPAS-Web-YYYYMMDD.log, kept 30 days, 20 MB per file) as well as warnings/errors to the Windows Event Log. Every request gets a reference (header X-BrightPAS-Ref); any unexpected error shows the user "Something went wrong … reference ABC12345" and logs the full detail under that reference. Start-up failures (also written to BrightPAS-Web-startup-error-*.log), unhandled background errors and failing background workers are always logged, and one failing worker no longer stops the website. Slow (> 5 s) and failed requests are logged. **No patient data in logs:** SQL parameter values are never logged, secret link tokens/callback keys in URLs are masked, request bodies are not logged.
- **Website log screen** (Security & printers, System Administrator): recent errors/warnings with detail, searchable by reference. Setup option 5 now collects the website logs too.
- Fix: the security self-test reported a false FAIL for "GET /api/waitlist/export -> 404" (that address only accepts POST).

## 0.12.1 – 2026-11-10 – **Test builds: licence keys switched off**
- Until BrightPAS is near production, licence keys and activation are not enforced: every built module is available straight after install, with a "Test build – licence keys switched off" bar and a note on Licence & modules. Module set-up wizards still guide each module. Licence checking comes back with the setting `Licensing:Enforce = true` (all licence code and its tests are kept; the automated tests run with enforcement on).

## 0.12.0 – 2026-11-10 – **Messaging & integration engine (TDS's own Rhapsody/MuleSoft-style engine)**
- **Messaging & integration engine module (ADR 0021):** one encrypted message store for every message in and out, with readable views, step history, search (interface, NHI, reference, date), replay/resend with a reason (audited), queues with automatic retry (1 min → 4 h back-off) and a "gave up" list, a live dashboard per interface (running, volumes, waiting, failed), and alerts (failures in a row, gave up, quiet for N hours, listener stopped) shown on screen and emailed to the support contact (no patient details).
- **Connections (communication points), all set up in the app:** HL7 over MLLP (listen with IP allow-list / send with ACK), **DICOM node** (C-STORE and C-ECHO for devices registered by IP + AE title; optional archive of the original files), **REST API in** (`/api/integration/in/{code}` with a per-interface key) and **REST/FHIR out**, folders (watch / write), and the **SQL connector** (read another database with a SELECT and watermark; write with a parameterised INSERT/UPDATE/EXEC – single statements only, values only ever as @parameters, connection strings encrypted). Test-connection button and "send a test message" simulator on every interface.
- **Formats:** HL7 v2, FHIR/JSON, **DICOM** (header as the DICOM JSON model; DICOM files in and out), **CDA/XML**, **X12 EDI**, text. Messages are matched to patients by NHI.
- **Visual flow designer (like Rhapsody routes / MuleSoft flows):** drag inputs, filters, Yes/No decisions, mappers and outputs onto a canvas and wire them; checks catch loops, missing connections and format mismatches. **Test harness** runs the flow as drawn (even unsaved, optionally with draft mappings) against a pasted sample or a DICOM file and shows the path taken and the output at every step – nothing is stored or sent.
- **Mapping designer:** input and output shown as readable trees (HL7 "PID-5 Patient name", DICOM "(0010,0010) PatientName"); drag a field onto a rule; functions (copy, fixed value, translate, date format, join, split, part, case, default, clear) with optional conditions and repeating segments (OBX[*]); live output preview with validation. Versions: draft → sent for approval → **approved by a second person** → live; instant rollback to an earlier version. **Translation tables** with CSV import/export.
- **AI troubleshooting assistant (off by default):** every message has a built-in "Why?" explanation that never leaves BrightPAS. Administrators can switch on an AI assistant (Claude API by default) only after recording the privacy assessment reference; it receives a **de-identified summary** only (message shape without values, redacted errors, flow and mapping rules), which is shown before sending and recorded in the audit log.
- **MCP server for AI tools** (`/api/mcp`): read-only engine status, failed messages with redacted errors, flows and explanations; never message content or patient identifiers; per-tool bearer tokens (hashed, expiring, revocable); every call audited.
- Lab results (MLLP), HealthLink letters, SMS and email now show on the same dashboard; the lab MLLP port from appsettings becomes the **labs-in** interface automatically.
- New role permission **messaging.view**; the Integration Administrator role manages the engine. DICOM library fo-dicom 5.2.6 (MS-PL). Database script 14-messaging.sql; the reporting script is now 90-reporting.sql (runs last).
- Tests: 289 + browser walk-throughs (interface editor, drag-and-drop mapping, second-person approval, flow drawn on the canvas, DICOM → HL7 ORM through the REST interface to a folder, MCP, real DICOM C-ECHO/C-STORE).

## 0.11.0 – 2026-11-09 – **Password-protected PDFs, searchable scans, portal links by SMS**
- **PDF letters and reports (ADR 0020):** letters (**Download PDF**, drafts marked "DRAFT – NOT SENT"), the emergency transfer pack, the theatre day list and the waitlist report can be downloaded as **AES-256 password-protected PDFs** that open in any PDF reader. Export dialogs offer PDF or the encrypted ZIP where both make sense; the administrator's "protection required" rule and minimum password length apply to both, and every download is audited with whether it was protected. Fonts are embedded (Liberation Sans).
- **Text recognition (OCR) on documents:** uploaded and scanned documents (PDF, JPEG, PNG, TIFF) are read in the background – a PDF's own text first, otherwise the scanned pages through Tesseract OCR. The text is **stored encrypted** like the document. **Search inside documents** on the patient record (per patient, audited) with a snippet and match count; each document shows "Searchable", "Reading text…", "No text found" or "Text not read". Security & printers shows OCR progress, any engine problem and **Try failed documents again**. Existing documents are queued on upgrade.
- **Patient portal links by SMS:** staff tick **Send by SMS / email** when creating a link (shown on screen only if neither is ticked). New administrator option **Send a portal link by SMS automatically when a procedure is booked** (theatre and waitlist bookings; only when the patient has no active link; quiet hours apply). The link itself is never stored in the message log ("[portal link]") and cannot be resent – a new link replaces any queued one.
- **Pre-admission questionnaire and estimate in the portal:** the patient sees whether their health questionnaire is needed, started or received and can start/continue it straight from the portal; an issued, unexpired estimate shows its lines, GST and total with **I accept this estimate** (sets the estimate to Accepted and adds a portal request for staff).
- Tests: 274 + browser walk-through (PDF downloads checked for AES-256, OCR of a scanned image then search, auto-SMS on booking, estimate accept, questionnaire from the portal).

## 0.10.2 – 2026-11-09 – **Clinicians and rooms by reference (third normal form)**
- Theatre lists and regular list templates store **SurgeonId / AnaesthetistId**, clinic appointments **ClinicianId**, referrals and the waitlist **SpecialistId** – all linked to the clinician register with foreign keys. Theatre lists no longer copy the room name (looked up from the room). Renaming a clinician or a room now shows everywhere straight away.
- Screens pick clinicians from the register (new list, regular lists, appointments, referrals, add/edit waitlist); the waitlist filter and "this specialist's lists first" use the id. Letters, SMS/email, portals, transfer pack, NBRS, credentialing checks and the reporting views look names up.
- Upgrade: every name already typed on lists, templates, appointments, referrals and the waitlist is matched to the clinician register; names not in the register are added as **inactive** clinicians (type Other) so nothing is lost – tidy them in Organisation set-up › Clinicians.
- Fix: very long audit reasons (e.g. several credential warnings accepted together) are shortened instead of failing the booking.
- Installer test now also fails if any theatre/referrals table stores a clinician or room name. Tests: 264.

## 0.10.1 – 2026-11-08 – **Database design, DYMO labels, 7-Zip**
- **Database (ADR 0019):** every table has a clustered primary key (no heaps) – now enforced by an installer test against SQL Server; indexes added on every lookup/foreign-key column (audit by user and by record, bookings, letters, reminders, roster, portal…); foreign keys within each module and **across modules** (all patient references → patients.Patients, booking references → theatre.Bookings, rooms → core.Locations, credentials/PA links → core.Clinicians); all trusted.
- **Normalisation (1NF/3NF):** booking checklist (was a comma-separated list) → `theatre.BookingChecks` (who ticked it, when); questionnaire answers and flags (were JSON) → `forms.Answers` / `forms.Flags`; required credentials → `cred.RequiredTypes`. Upgrade copies existing data across. Remaining name snapshots listed in the data dictionary (planned: clinician IDs instead of names).
- **Reporting (new script 14-reporting.sql):** schemas `reporting` and `maintenance`; views vPatient, vTheatreCase, vAppointment, vWaitlist, vInvoiceSummary, vCredentialStatus, vRosterShift, vAuditDaily; procedures usp_TheatreList, usp_WaitlistOverdue, usp_CredentialExpiries, usp_RosterHours, usp_InvoicesOutstanding, usp_PatientAccessReport (Privacy Officer); `maintenance.usp_IndexMaintenance` (schedule weekly); database role **brightpas_reporting** (views + reporting procedures only, no table access).
- **DYMO LabelWriter support:** printers can be Zebra (network ZPL) or DYMO (USB on the workstation). DYMO patient labels open in the browser sized to the label stock (11352, 11354, 99010, 99012, 99014) with name, DOB, NHI, MRN, allergy flag and a Code 128 barcode, and print through the Windows driver. Audited.
- **7-Zip:** Security & printers shows a "Download 7-Zip" link (official site) and deployment tip; export dialogs link to it.
- Tests: 262 + browser walk-through.

## 0.10.0 – 2026-11-08 – **Patient records, portals, credentialing, secure exports**
- **Secure exports (ADR 0018):** every export (waitlist, NBRS, payroll, transfer pack) is an AES-256 encrypted, password-protected ZIP by default. Administrators choose "required" (default) or "optional", the minimum password length, upload size and portal link lifetime – in the app (**Security & printers**), not at install. Every export is audited with whether it was protected.
- **Documents & scanning:** attach PDF/JPEG/PNG/TIFF scans and photos to a patient (or booking). File type checked from the content, contents encrypted at rest (Data Protection), SHA-256 tamper check, every opening audited, removal needs a reason (soft delete). Phones/tablets can scan with the camera.
- **Patient identity correction & merge:** name/DOB/sex/NHI corrections and duplicate merges need a second person (Privacy Officer; requester cannot approve). Merges move bookings, appointments, forms, invoices, lab results, referrals, waitlist, letters, SMS, portal items, documents and alerts to the kept record; re-runnable if interrupted. Merged records disappear from search.
- **Wristbands & labels (Zebra ZPL):** network printers set up by the administrator (port 9100); wristband with name, DOB, NHI, MRN, Code 128 barcode and ALLERGY flag; patient labels; ZPL download for USB printers.
- **Emergency transfer pack:** one page from every module (demographics, alerts, procedure, pre-admission flags, labs, GP, documents) with an SBAR handover; transfer recorded; print or protected export.
- **Roster:** shift swaps and give-aways (colleague accepts, roster manager approves); payroll ID and Xero earnings rate per staff member; **Xero payroll timesheet export**.
- **NBRS extract** for publicly funded waitlist entries, with Health NZ codes set by an administrator and a problem list (e.g. missing NHI). Layout to be confirmed against the current NBRS file specification.
- **Credentialing module (new, licensed):** APC, vocational scope, indemnity, TDS approval and other credentials with expiry; scope of practice per service/procedure; status dashboard; **theatre bookings warn** when a credential has expired by the case date or the procedure is outside scope (accepted warnings are audited).
- **Specialist, PA & patient portals module (now available):** read-only portal for specialists (linked by user name) and their PAs – own theatre cases, clinics, waitlist, patient documents; other patients refused. Patient portal: secret link + date of birth (5 tries then 30-minute lock), upcoming procedure and appointments, requests (change/cancel/question/update details) answered by staff, document upload (5 a day, 10 MB). New role **Specialist (portal only)**; Reception can send links.
- **Staff offboarding:** one step switches off sign-in, removes future shifts (listed for cover), stops regular shifts, closes swaps/leave, deactivates roster and clinician entries, removes PA links – audited.
- HealthLink/EDI stays an in-app administrator setting (Letter templates → HealthLink); Theatre 2 and extra rooms via Organisation set-up.
- Self-test: "HTTPS-only site" accepts the port-80 redirect binding (0.9.2 fix carried forward); new module suites for Credentialing and Portals; patient suite covers documents, merges, printing and exports.
- Installer: 12-credentialing.sql, 13-portal.sql; core, patients, roster and referrals schema updates. Guide: H13–H16.
- Tests: 258 + browser walk-through on SQL Server (documents, correction, merge, transfer export, printers, credentialing, offboarding, specialist portal, patient portal, swaps, payroll export, NBRS).

## 0.9.2 – 2026-11-08 – Self-test fix
- Self-test IIS "HTTPS-only site" accepts the port-80 redirect binding (was a false FAIL). No app changes.

## 0.9.1 – 2026-11-08 – Always open the secure page
- Typing `BRIGHTPAS-SRV` or `http://BRIGHTPAS-SRV` now lands on `https://BRIGHTPAS-SRV` instead of "can't reach this page". Setup binds port 80 to the BrightPAS site, but BrightPAS answers plain HTTP **only** with a permanent redirect to https:// (GET/HEAD) and refuses everything else (HTTP 403 "https_required") – no page, sign-in or patient data ever travels unencrypted. HSTS then keeps the browser on https://. `--no-http-redirect` keeps port 80 closed; if another IIS site already uses port 80, Setup leaves it alone and says so.
- Replaced ASP.NET's UseHttpsRedirection (which silently does nothing under IIS when it cannot find the HTTPS port) with an explicit HTTPS-only rule; Setup writes `Https:Port`.
- Self-test: "Unencrypted HTTP disabled" now checks that http:// redirects to https:// and that a sign-in sent over plain HTTP is refused.
- Tests: 244.

## 0.9.0 – 2026-11-08 – **Booking calendar & rostering** (TeamUp replacement)
- **Calendar (ADR 0017):** week/day view of theatre cases and clinic appointments, coloured by clinician, tentative bookings striped, theatre lists in the all-day row; click an empty time to book.
- **Clinic appointments:** consultations, follow-ups, phone calls and pre-admission visits, NO CHARGE flag, tentative, arrived/completed/DNA/cancel; warnings for clashes with the clinician's appointments or theatre lists.
- **Booking details (TeamUp fields):** tentative, payment type, deposit required, check list, "entered in Incisive and Xero", theatre time in/out, trays needed/used, loan instruments & consumables, scope ID (audited).
- **Rostering module:** staff with colours and contracted hours; shifts and all-day entries (office days), tentative shifts striped; regular shifts → roster weeks ahead; leave requests by staff and approval by the roster manager (shows shifts needing cover); hours vs contracted; print. New **Roster Manager** role. Clinicians get a calendar colour.
- Installer: 11-roster.sql; theatre and core schema updates. Guide: H4d, H12.
- Tests: 243 + browser walk-through (calendar, appointments, booking details, roster, leave).

## 0.8.0 – 2026-11-08 – **Administration & set-up**; **Letters & HealthLink**
- **Organisation set-up (ADR 0015):** clinic details for the letterhead (address, phone, HPI numbers); theatres and rooms (switch Theatre 2 on, add procedure rooms); clinician register with HPI CPN; procedure catalogue with usual time, anaesthetic, side-required and fee code (example list included).
- **Regular theatre lists:** templates per surgeon/day/room (weekly or every 2–4 weeks) and "Create lists" for up to 26 weeks; clashes skipped.
- **Roles & permissions:** tick what each role may do, create roles; System Administrator keeps user/module administration; removed default permissions are no longer re-added at start-up.
- **Pick-lists:** theatre lists, bookings, referrals and the waitlist suggest clinicians and procedures; picking a procedure fills in its time and anaesthetic; side is enforced where required.
- **Patient record:** contact details and GP practice can now be edited (audited).
- **Letters & documents module (ADR 0016):** templates with placeholders, drafts from patient/booking/referral, finalise (locks), print with letterhead, void; GP practices; send to GPs via **HealthLink** (HL7 REF^I12; test mode, folder hand-off to the HealthLink client with acknowledgements, or off); letters panel on the patient record; referral letters from the referral screen; guided set-up.
- Fixed: SQL Server could not sort list templates by weekday (found in the browser walk-through).
- Installer: 10-letters.sql; core and theatre schema updates. Guide: G9, H1c, H4c, H11.
- Tests: 238 + browser walk-through (organisation set-up, roles, templates, catalogue booking, GP letter → HealthLink).

## 0.7.0 – 2026-11-07 – **Licence & modules redesign**; **Referrals & waitlist**; self-test fixes
- **Fixed:** "Install licence" seemed to do nothing – the result was shown at the top of the page, out of sight. New **Load licence file** button installs at once and shows the result right under it; paste option kept.
- **Licence & modules (ADR 0014):** one installer for everything; the licence unlocks modules; each module shows *Not licensed / Needs set-up / Active / Read-only*, with a **guided set-up** whose steps are checked live (users, settings, test message, fee schedule…). Modules appear in staff menus once set up; menu badge and home-page notice for administrators.
- **Referrals & waitlist module:** referral intake (source, referrer + HPI, specialist, funder and approval number), specialist triage (accept → waitlist, decline with reason), waitlist with Urgent/Semi-urgent/Routine targets (30/90/120 days, configurable), overdue and due-soon flags, hold (with automatic end) / resume / remove with reasons, **book from the waitlist** onto a theatre list with surgeon/target-date/overrun warnings, automatic return to the waitlist when a booking is cancelled or not attended, completion on discharge, CSV export (formula-injection safe, audited), patient-record panel, home-page counts. New permissions referrals.view/manage/triage added to roles.
- **Security fixes (from the 0.6.0 sandbox log):** patient questionnaire links and SMS vendor callbacks now have **separate rate limits** (a burst of delivery receipts can no longer lock patients out); the callback **key is checked before the licence**, so a wrong key reveals nothing. Self-test: link probe runs before the throttle probe and accepts 404/429; callback results report the real status codes.
- Installer: schema script 09-referrals.sql and core ModuleSetup table; guide: G7–G8 (licence, module set-up), H1b, H4b, upgrade notes.
- Tests: 226 (+ browser walk-through of licence load, wizards, referral → triage → waitlist → booking).

## 0.6.0 – 2026-11-07 – **SMS & email reminders**; security testing in every module
- **Reminders module (ADR 0012):** booking confirmations, day-before reminders, questionnaire links by SMS/email, two-way replies (YES confirms the booking; NO goes to staff; STOP/START opt-out), quiet hours, re-check before sending, retries, per-patient preferences (texts/email allowed, English/te reo Māori), editable wording with placeholder checks (no clinical detail), outbox and replies screens, patient-record panel, test mode with simulated replies.
- **Vendor choice:** Modica is the default; another HTTP SMS vendor, test mode or off can be chosen in Setup (`--sms-provider`, `--email-provider`, or the new install questions) or later on the settings screen. Email via SMTP (Microsoft 365 relay). Vendor passwords encrypted, write-only.
- **Security (ADR 0013):** secure-by-default fallback authorization; CSRF check before sign-in checks; endpoint security inventory test that attacks every endpoint of every module (anonymous, forged, low-privilege) and fails the build on any unprotected or un-gated endpoint; per-module security suites in the self-test (build fails if a module has none); reminders callback probes and encrypted-secret checks; report now has **Security by module** and **Standards coverage** (OWASP ASVS, HISO 10029 HISF, Privacy Act IPP 5 / HIPC Rule 5).
- Installer: schema script 08-reminders.sql; vendor defaults written to appsettings and applied to existing installs; guide: Setup questions, reminders test checklist, Modica appendix, security section.
- Tests: 217.

## 0.5.6 – 2026-11-07 – Installer fix (folder permissions)
- **Fixed:** step 10 "Access to the path … Microsoft.Identity.Client.dll is denied" was a permissions fault, not a locked file (no worker process was running). The folder lock-down in 0.5.0–0.5.5 applied its rule to every existing file with `/T`, leaving those files without an Administrators entry – Setup (and diagnostics) could not even read web.config or older logs.
- Step 10 now first **repairs** both folders (take ownership for Administrators, reset all files to inherit, clear read-only), then copies files. If a file is still blocked it stops the IIS services (W3SVC, WAS), ends worker processes, retries, and starts IIS again.
- Folder lock-down rewritten: permissions are set once on each top folder and everything below inherits; icacls output is logged and failures stop Setup; a final check proves Administrators can write/read and the app pool account is present.
- Tests: 161.

## 0.5.5 – 2026-11-07 – Installer fix (re-install over a running site)
- **Fixed:** step 10 failed with "Access to the path 'C:\Program Files\BrightPAS\Web\Microsoft.Identity.Client.dll' is denied" when the website was already installed and running – its files were locked. Setup now takes the site offline (`app_offline.htm`), stops the app pool and waits until its worker process has exited (ending it after 90 s if needed), then copies files one by one with retries, clearing read-only flags. The site comes back online in the next step.
- Step 9 now only starts the app pool if Windows needs that to recognise its account.
- Tests: 159.

## 0.5.4 – 2026-11-07 – Installer fix (wrong ASP.NET Core Module location)
- **Fixed:** 0.5.3 looked for the ASP.NET Core Module V2 in `System32\inetsrv`, but it is installed under `%ProgramFiles%\IIS\Asp.Net Core Module\V2`, so Setup reported it missing even after a successful Hosting Bundle repair. Setup (and diagnostics) now read the module's registration in IIS `applicationHost.config` and check that the DLL it points to exists. The 0.5.3 diagnosis of the web failure was based on this wrong check.
- Tests: 156.

## 0.5.3 – 2026-11-07 – Installer fix (ASP.NET Core Module missing from IIS)
- **Fixed:** the website could not run because the ASP.NET Core Module was not in IIS, yet Setup reported the Hosting Bundle as "already installed". Cause: the Hosting Bundle had been installed before IIS, and Setup only checked a registry key. Setup now checks the module DLL and its IIS registration, and **repairs** the Hosting Bundle automatically (`/repair`) when `dotnet-hosting-10.x.x-win.exe` is next to Setup.exe; otherwise it explains how to repair it by hand.
- **Fixed:** diagnostics zip left out the Setup logs. Files are now read even while open, failures are recorded in `collection-notes.txt`, and logs next to Setup.exe are included. Diagnostics also report the module DLL / IIS registration / installed Hosting Bundle and the website's actual response to https://localhost/health.
- Tests: 153.

## 0.5.2 – 2026-11-07 – Installer fix (PowerShell scripts never ran)
- **Fixed (serious):** every Setup PowerShell step (install IIS, TLS hardening, IIS hardening, app pool, site, certificate) reported "Done" without running. Scripts were piped to `powershell -Command -`, which silently skips multi-line blocks and still exits 0. Scripts now run from a temporary `.ps1` file with `-File`, and must print a completion marker – exit code 0 without the marker is treated as a failure. **Anyone who ran 0.5.0/0.5.1 must re-run Setup: TLS and IIS hardening were not applied.**
- **Fixed:** step 9 failed with SQL error 15401 "Windows NT user or group 'IIS APPPOOL\BrightPAS' not found" (consequence of the above). The app pool step now creates and starts the pool and waits until Windows recognises its account before creating the SQL login.
- Tests: real PowerShell (pwsh) runs multi-line and failing scripts in CI; marker logic and app-pool script covered. 149 tests.

## 0.5.1 – 2026-11-07 – Installer fix
- **Fixed:** Setup failed at step 5 "Create the PAS database" with `TypeLoadException` (SqlClient native SNI, Windows only). Cause: Setup.exe was published trimmed, which broke SqlClient's native interop on Windows; Linux tests use the managed SNI and could not catch it. Setup is now published **untrimmed** (larger exe). Regression tests assert the publish settings.
- No database, web or licence changes. Re-running Setup over a part-finished 0.5.0 install is safe (steps 1–4 are repeatable).

## 0.5.0 – 2026-11-07 (Phase 0/1) – **BrightPAS**, licensing and four paid modules
- **Renamed BrightPAS** everywhere (projects, UI, installer, IIS site/app pool, database default, paths, `BRIGHTPAS_SQL_PASSWORD`).
- **Licensing (ADR 0009):** ECDSA-signed licence files locked to an installation code; modules enabled per licence (base/paid split decided commercially); optional online activation with a licence server (binding, revocation, offline grace); clock-rollback detection; active-user limit; **licence problems make modules read-only, never hide clinical data**. Licence & modules admin page. Tools: `BrightPAS-LicenceManager` (keygen, issue, inspect) and `BrightPAS-LicenceServer`. Sandbox licence (all modules, development key) shipped for testing.
- **Lab results module (ADR 0010):** HL7 ORU^R01 over MLLP or import; ACKs; duplicate and corrected-result handling; matching by NHI/MRN with date of birth and family-name checks; unmatched queue with audited manual matching; inbox with abnormal highlighting and acknowledgement; results on the patient record. Interfaces page with sample-message generator.
- **Theatre bookings module:** theatre lists per active theatre/room, bookings with side, duration and anaesthetic, planned times with turnover, overrun and double-booking warnings, status flow (booked → discharged, cancel with reason, DNA), reorder, printable day list.
- **Pre-admission forms module (ADR 0011):** secure patient link + date of birth (lockout, expiry), mobile-friendly PAQ-1 questionnaire with save-and-return, automatic Green/Amber/Red flags, nurse triage with outcome and one-step allergy alert.
- **Estimates & invoices module:** fee schedule (example items for sandbox), default 40/20/remainder split with per-item overrides, GST, estimate → invoice, numbering, payments (part paid/paid), void rules, printable tax invoice (internal split hidden on print).
- **UI:** phone layout (☰ menu, tables as cards), licence banner, home page work counts and today's theatre summary, module panels on the patient record.
- **Installer:** schema scripts for labs/theatre/forms/billing; IIS Application Initialization + preload so background services keep running; self-test checks the licence and probes all new APIs and patient-link guessing.
- **Install guide** updated: licence step, test checklists for every module, MLLP appendix, licensing appendix.
- Tests: 141 automated (licensing 13, modules 19, web licence enforcement), plus browser end-to-end across all roles and modules.

## 0.3.0 – 2026-11-05 (Phase 0, increment 3) – product renamed **Galenica**
- **Renamed** to Galenica: projects, namespaces, UI, installer, IIS site/app pool, packages (Galenica-Setup, Galenica-Web), database default `Galenica`.
- **GUI (React + TypeScript):** first-time set-up wizard, sign-in with MFA and phone-app enrolment, recovery codes, "My work today", find/register/view patients, alerts, duplicate check, **user accounts** administration, **audit log** with integrity check.
- **Web sign-in:** cookie authentication (HttpOnly, Secure, SameSite=Strict, __Host- prefix, 15-minute idle timeout, account re-check every 2 minutes), permission-based API authorisation, CSRF header protection, rate limiting.
- **User administration:** create users with roles, change roles, deactivate/reactivate (last-admin and self protection), unlock, reset phone app (MFA), reset password – all audited.
- **Installer:** deploys the website to IIS (Hosting Bundle install, least-privilege database login, locked-down folders, HTTPS-only site with your or a self-signed certificate, health check); **single-server mode** (app connects as IIS APPPOOL\Galenica, no password); **verbose logging** with secret masking.
- **Security, penetration and audit self-test** built into Setup (ADR 0007), with HTML report.
- **Diagnostics collector** (Setup option 5 / `Setup.exe diagnostics`): one zip with Setup logs, security reports, Hosting Bundle log, filtered Windows event logs, IIS/certificate/firewall/permission settings and deployed config (passwords masked). Offered automatically when a run fails.
- **Installation guide** for a single server + Windows 11 workstation, written for junior IT (generated by `scripts/docs/install-guide.js`, shipped with each release).
- **Fixed (found by tests):** audit timestamps stored at millisecond precision so integrity checks re-verify after reload; HSTS header now also sent for https://localhost.
- Tests: 108 automated tests, plus browser end-to-end test and a self-test run against the app.

## 0.2.0 – 2026-11-02 (Phase 0, increment 2)
- **Identity:** accounts (ASP.NET Core Identity, schema `identity`), mandatory authenticator-app MFA with recovery codes, two-step sign-in, lockout after 5 failures, NIST-style password rules, 10 default roles with fine-grained permissions, break-glass access (reason, 30-minute limit, audit, review), first-administrator set-up with a one-time installer code.
- **Patients module:** patient register with NHI validation, MRN allocation (TDS0000001…), NHI and name/date-of-birth duplicate checks, macron-insensitive search (NHI, MRN, name, date of birth), alerts; every create/view audited.
- **Module loading** and per-module database schemas/migrations (`core`, `identity`, `patients`).
- **Web host:** wired to SQL Server; security headers; rate-limited first-administrator endpoints; start-up seeding of roles and the TDS organisation structure.
- **Setup.exe step 2 (install):** IIS install, TLS and IIS hardening (PowerShell), database creation, idempotent schema scripts, one-time first-admin code, preview mode, logs. ~16 MB.
- **Fixed:** audit writer now works with SQL Server's retry-on-failure strategy (found in end-to-end testing).
- **Verified end-to-end on SQL Server 2022:** Setup creates the database → web app starts on it → first administrator created with code + MFA → code cannot be reused.
- Tests: 80 (all passing, including SQL Server integration tests).

## 0.1.1 – 2026-11-02
- Verified against a real SQL Server 2022 (Developer edition container): the core migration applies cleanly and `core.AuditEvents` is created as an APPEND_ONLY_LEDGER_TABLE.
- New SQL Server integration tests (run when `PAS_TEST_SQLSERVER` is set): migrations, ledger table type, audit chain on SQL Server, **UPDATE and DELETE on audit records are rejected by the database**, organisation setup round-trip.
- Tests: 44 (30 core unit, 3 SQL Server integration, 11 installer), all passing.

## 0.1.0 – 2026-11-02 (Phase 0, increment 1)
- Module framework: module manifests, dependency-ordered install plan, circular/missing dependency detection, safe-disable check.
- Organisation model (Organisation → Site → Facility → Location) with TDS default setup; Theatre 2 configured but inactive.
- NHI validation for old (AAANNNC) and new (AAANNAX) formats; test NHIs (Z…) flagged.
- Tamper-evident audit: SHA-256 hash chain, audit writer, SQL Server 2022 append-only ledger table.
- Initial EF Core migration for schema `core` (SQL Server).
- Guided installer Setup.exe (self-contained, Windows) – step 1 prerequisite checks with plain-English fixes and a saved report.
- Tests: 41 automated tests (core 30, installer 11), all passing.
- Docs: data dictionary (core), ADR 0003 (audit), ADR 0004 (installer), installer guide.

## 0.0.1 – 2026-11-02
- Repository skeleton and documentation; specification v1.6.
