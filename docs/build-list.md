# BrightPAS build list (agreed with Lance, 6–7 December 2026)

Built in this order, one release at a time, each with full tests and the robot. NZ keeps working exactly as now; new gates default off.
Release numbers are a guide and move as work is done.

## Grouped release plan (Lance agreed 12 Dec 2026: fewer, larger releases; reordered by Lance 14 Dec 2026: service, patient engagement and AI first, then resilience, security, deployment; research last)
The rest of sections A–F, grouped by theme. Each release still gets full tests, the robot and a full source bundle.
- **0.64 Public health and infection (done 0.64.0, ADR 0081):** notifiable diseases and public health reporting (A), infection control and outbreaks (B5), immunisation records and registers (B10).
- **0.65 Supply and support services (done 0.65.0, ADR 0082):** supply chain (A), porters, cleaning, meals and diet orders (B9), patient transport and ambulance handover (F6).
- **0.66 Records and continuity (done 0.66.0, ADR 0083):** document scanning (A), downtime procedures and read-only copies (A), retention review, archive and purge by country (A, C11).
- **0.67 Full DICOM services (done 0.67.0, ADR 0084)** (A): C-STORE/FIND/MOVE/GET/ECHO, worklist, MPPS, DICOMweb, SR, de-identify, TLS.
- **0.68 Multi-hospital (done 0.68.0, ADR 0085):** per-hospital time zone and currency, staff and list separation by hospital (A), usage and licence reports per site (C15).
- **0.69 Orders and decision support (done 0.69.0, ADR 0086):** unified order entry, order sets and care pathways (B1), sepsis, VTE, falls and readmission alerts (B2).
- **0.78 Security hardening and test robots (Lance 14 Dec, top priority):** attack robot run on every release (every endpoint × every role, fuzzing every input, one hospital reaching another's data, record swapping, sign-in and session attacks, denial of service), ransomware resilience (web database account can't alter tables, wipe the audit trail or touch backups), SQL Server locked down by Setup (TDE, encrypted backups, encrypted connections, least privilege, no sa, surface area reduced), GUI flow robot (every menu, page, tab, pop-up, Back button, keyboard, plain-English errors).
- **0.79 Service and adoption:** support tools (C12), helpdesk (F3), training (F2), data migration (F1), translated manuals (F4); links to finance, HR and payroll systems – Oracle, SAP, Workday – alongside Xero (Lance 14 Dec). **First (Lance 14 Dec): SQL Server on an uncommon, secure port** – Setup picks or asks for a non-default port, forces encrypted connections, turns SQL Browser off, firewall allows only the BrightPAS server; same for other services where sensible; attack robot checks it. **Also first (Lance 14 Dec): human risk and stronger attacks** – attack robot adds heavier brute force (passwords, codes, sessions, reset links) and decryption/key attacks (backups, vault capsules, exports, licence and keys); security awareness training built in (phishing emails, dodgy links, phone scams, USB, tailgating) with short lessons and quizzes, tracking who has done it and reminders; simulated phishing campaigns run by IT; "report this" button; controls that limit what one careless user can do (MFA everywhere, link and attachment warnings, least privilege, unusual-activity alerts). Update the security video with how many checks run and what they are.
- **0.80 Blood tests, booking and training suite (done 0.80.0, ADR 0097; split from the old 0.80 on 18 Dec because it was too big for one release):** blood tube labels with barcodes; NZ lab request forms (Awanui/Medlab style, NHI/HPI, ACC/funding) and import of custom request sheets; electronic lab orders out as HL7 ORM files (HealthLink eOrder connection still to come); result copies to GP/other doctors; patients see released results in the portal; standing/repeat orders with a recall list; age/sex reference ranges, delta checks, test panels; short-notice list to fill freed slots; online self-booking of free clinic times for patients and specialists' rooms. Full training suite: step-by-step tutorials inside the real screens, watch-me demos, practice mode on the practice patient, learning paths per role, ability tests (hands-on tasks + questions) with pass marks, retakes, certificates and a manager view.
- **0.81 Patient engagement and certification (done 0.81.0, ADR 0098; Lance 14 Dec, Oracle Health gaps; split 18 Dec because the list was too big for one release):** e-signature on any form, patient contact centre (call-centre screens, web chat, reminder campaigns), US ONC certification readiness, family/carer proxy portal access (G5), third-party record requests with redaction and fees (G11), medical certificates and sick notes (G12).
- **0.82 Equity, funding and workplace (done 0.82.0, ADR 0099; Lance 16 Dec, G gaps):** funding eligibility checks and tourist/non-resident billing (G1), Māori and Pacific equity – whānau contacts, ethnicity to HISO standard, equity reporting (G2), Australian private billing – prostheses list, HICAPS/Tyro, PBS (G3), ward audits on tablet (G8), visitor sign-in with outbreak limits (G13), staff health – vaccinations, needlestick, fit testing (G15).
- **0.83 AI and devices (done 0.83.0, ADR 0100; added by Lance 14 Dec, Oracle Health gaps; split 18 Dec because the list was too big for one release):** AI assistants (draft orders and notes, summarise a patient's history, answer questions about the record – clinicians decide), smart infusion pump orders, alarm routing to nurses' phones, automated dispensing cabinets and pharmacy robots – Omnicell, Pyxis (G14). Insurer software and device/pharma tools are left out.
- **0.84 Clinical safety (done 0.84.0, ADR 0101; Lance 16 Dec, G gaps):** home medicines reconciliation on admission and discharge (G4), family violence and child protection screening, restraint and seclusion register (G6), wound and clinical photos from the staff app (G7), theatre utilisation reports and suggested list order (G10).
- **0.85 Resilience (done 0.85.0, ADR 0102):** disaster recovery (C1), upgrades without downtime (C2), monitoring (C3), test and training copies (C7), critical systems recovery order (the business chooses which systems are critical so those come back first after a cyber attack or outage; recovery runbook follows that order).
- **0.86 Security and access (done 0.86.0, ADR 0103):** passkeys, smart cards, SCIM (C4), access reviews (C5), signed installers and scanning (C6), key vault (C10).
- **0.87 Deployment (done 0.87.0, ADR 0104; plus code signing – Azure Trusted Signing support and a self-signed certificate, Lance 19 Dec):** hosted multi-customer version (C8), silent install and admin tool (C9), Citrix and printers (C13), Linux and Kubernetes (C14).
- **0.88 Research 1 (done 0.88.0, ADR 0105):** study register (E1), ethics and governance (E2), research consent (E3), eligible patient finding (E4), participant banner (E5), study visits and billing split (E6), data sovereignty (E13), publications (E14).
- **0.89 Research 2 (done 0.89.0, ADR 0106):** adverse events (E7), trial medicines (E8), biobank (E9), research finance (E10), sponsor exports (E11), trusted research environment (E12), OMOP exports (D10).
- **0.90 Loose ends (done 0.90.0, ADR 0107; Lance 25 Dec "yes please"):** HealthLink lab order checks and acknowledgements, CIOMS safety reports for Medsafe, automatic failover (patient gateway standby, Always On listener, readiness check), smart card authority and "check my card", robot sign-in pacing.
- **0.91 Aged care and rehab (done 0.91.0, ADR 0108; Lance 25 Dec "yes please"):** residents and level of care, interRAI due dates and results (typed or from a file), signed care plans and reviews; rehab episodes, goals with goal attainment scoring, therapy, measures, team meetings and outcomes.
- **Accounting (built on its own branch, ADR 0110; Lance 26 Dec "Plug it into BrightPAS"):** the accounting app as a licensed module, with the same code still running on its own.
- **Accounting, missing features (same release, ADR 0111; Lance 26 Dec "Both lists"):** posting from BrightPAS, repeating, statements and reminders, bank payment files, approval, budgets; departments, assets, purchase orders, passwords on files.

## A. Global plan modules already approved (6 Dec 2026)
ED (done 0.54.0, ADR 0071); bed management / ADT (done 0.55.0, ADR 0072); outpatients and telehealth (done 0.56.0, ADR 0073); pharmacy (done 0.57.0, ADR 0074); radiology (RIS) (done 0.58.0, ADR 0075); laboratory (LIS) (done 0.59.0, ADR 0076); revenue cycle per country (done 0.60.0, ADR 0077); DRG
groupers (done 0.61.0, ADR 0078); EMPI (done 0.62.0, ADR 0079); analytics (done 0.63.0, ADR 0080); public health; supply chain; scanning; downtime; full DICOM services; per-hospital time zone/currency and
staff/list separation by hospital; retention review. Specialty packs: maternity, ICU, oncology, mental health, renal, blood bank, CSSD,
cardiology, then smaller; surgical packs: gynae, general surgery, endoscopy, urology, orthopaedics, ENT, eye, plastics, vascular, paediatrics
("every specialty").

## B. Clinical gaps versus global leaders (approved 7 Dec, "all of them")
1. Unified order entry and results, order sets and care pathways
2. Clinical decision alerts: sepsis, VTE, falls, readmission risk
3. National record exchange: NZ national health record, AU My Health Record, UK GP Connect, IHE XDS, US eligibility and prior authorisation
4. Staff mobile app: secure messaging, on-call paging, handover lists
5. Infection control: hospital-acquired infections, isolation, outbreak contact tracing
6. End of life: advance care plans, resuscitation (DNR) orders, deaths, mortuary
7. Patient app: kiosk check-in, wayfinding, interpreter booking, outcome surveys (PROMs)
8. Patient flow command centre: live capacity, predicted discharges
9. Support services: porters, cleaning, meals and diet orders
10. Immunisation records linked to national registers
11. Home and community care, remote monitoring, virtual wards
12. Research and clinical trials (see E)
13. Nurse call, real-time location (RTLS), wearables

## C. IT gaps (approved 7 Dec)
1. Disaster recovery: automatic failover (SQL Always On / replica), recovery targets, restore-drill tool
2. Upgrades without downtime: one web server at a time, one-click rollback
3. Monitoring: dashboards and alerts via OpenTelemetry, Azure Monitor, Prometheus
4. Stronger staff sign-in: passkeys, smart cards (NHS smartcard), tap-and-go badges, SCIM account provisioning from AD/Entra
5. Access reviews: manager sign-off of staff access, auto-lock unused accounts, privileged admin control
6. Security proof: SBOM (have), signed installers, automatic vulnerability scanning, yearly pen test
7. Test and training copies with fake names, one click
8. Cloud / hosted multi-customer version (Azure or AWS)
9. Silent install (MSI, Intune, SCCM) and a full command-line admin tool
10. Keys in a key vault or HSM, rotated on a schedule
11. Data lifecycle: archive and purge by country retention law; reporting copy of the database
12. Support tools: one-click support bundle, user status page, ServiceNow-style ticket links, uptime/SLA reports
13. Citrix and thin clients supported; central printer management
14. Linux servers, Docker, Kubernetes (PostgreSQL already in preview)
15. Usage and licence reports per site

## D. Health informatics and reporting gaps (approved 7 Dec)
1. Terminology service: SNOMED CT, LOINC, ICD-10-AM/CM, ICD-11, mapping, yearly updates
2. Government returns for other countries: AU AIHW/state, UK SUS/CDS, US CMS quality measures (country packs)
3. Self-service report builder with scheduled email
4. Data warehouse refreshed overnight, with data dictionary
5. Data quality checks and scores per ward/site (missing data, duplicates, coding errors)
6. Clinical indicators and benchmarking (readmissions, length of stay, returns to theatre, infection rates)
7. Power BI and Tableau connectors
8. Patient-level costing (staff time, supplies, theatre time)
9. Clinical registry submissions (joint, cancer, bowel screening) per country
10. OMOP research exports
11. openEHR support
12. Data governance: data owners, lineage

## E. Research gaps (approved 7 Dec)
1. Study register linked to ANZCTR, ClinicalTrials.gov, EU register
2. Ethics and site governance approvals, amendments, expiry reminders
3. Research e-consent, re-consent, withdrawal, "happy to be contacted" flag (builds on e-consent)
4. Eligible patient finding (alerts and searches, with consent)
5. Study participant banner on the patient record
6. Study visits from the protocol; trial-paid versus hospital-paid tests (no wrong billing)
7. Adverse event reporting to sponsor and regulator (TGA, Medsafe, MHRA, FDA)
8. Trial medicines: separate stock, blinded labels, dispensing and returns
9. Samples and biobank: collection to storage to use, consent rules, freezer locations
10. Research finance: budgets, per-visit sponsor invoicing, grant costing
11. Sponsor data exports (REDCap, Medidata) and remote monitor access
12. Trusted research environment (de-identified analysis inside BrightPAS)
13. Māori and Indigenous data sovereignty (CARE principles)
14. Publications and outputs linked to studies

## F. Software items from the last sweep (approved 7 Dec)
1. Data migration tool from old systems
2. Online role-based training (LMS) with pass tracking
3. Helpdesk / support ticketing with response times (SLAs)
4. Translated user and admin manuals
5. Dental, physiotherapy and other clinic notes
6. Patient transport and ambulance handover
7. Organ donation and transplant tracking
8. Volunteers, chaplaincy and spiritual care
9. Compliments and patient feedback surveys

## G. Gaps from the 16 Dec sweep (approved 16 Dec, "all of them")
1. Funding eligibility checks; tourist and non-resident billing via travel insurance (0.82)
2. Māori and Pacific equity: whānau contacts, ethnicity to HISO standard, reporting by ethnicity (0.82)
3. Australian private billing: prostheses list, HICAPS/Tyro, PBS (0.82; check 0.60 country billing first)
4. Home medicines reconciliation on admission and discharge (0.84)
5. Family/carer/attorney proxy access to the patient portal (0.81)
6. Family violence and child protection screening; restraint and seclusion register (0.84)
7. Wound and clinical photos from the staff app into the record (0.84)
8. Ward audits on a tablet: hand hygiene, chart and ward checks (0.82)
9. Aged care and rehab: interRAI assessments, rehab goals – own module (done 0.91.0, ADR 0108; interRAI due dates and results only, no licensed questions)
10. Theatre utilisation: start/finish, overruns, unused time, suggested list order (0.84)
11. Third-party record requests (lawyers, police, insurers, ACC) with redaction and fees (0.81)
12. Medical certificates and sick notes (0.81)
13. Visitor sign-in with limits during outbreaks (0.82)
14. Automated dispensing cabinets and pharmacy robots (Omnicell, Pyxis) (0.83)
15. Staff health: vaccinations, needlestick injuries, mask fit testing (0.82)

Company paperwork (clinical safety case, medical device registration, certificates, tender pack, contracts, pricing) is handled separately.
