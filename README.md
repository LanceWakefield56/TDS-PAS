# BrightPAS – Patient & Hospital Management System

A locally hosted patient and hospital management system (called BrightHMS in test builds 0.39–0.41), piloted at Tasman Day Surgery, with eMR, billing, rostering, assets/CSSD, quality management, endoscopy, and a TDS-developed messaging and workflow engine.

- **Specification:** v1.9 (BrightPAS). The master copy is kept as section files in the TDS-PAS OneDrive folder (`Specification\v1.9\`); Appendix C there records what each release has built. Earlier Word versions are in `docs/spec/`.
- **Status:** 0.93.0 in progress – reaction reports to Medsafe for any patient, by email, Outlook draft or web form (ADR 0110); 0.92 policies and accreditation (policy files with versions, approval, reviews and search; standards, evidence, gap list and evidence pack – ADR 0109); 0.91 aged care and rehab (residents, interRAI due dates and results, signed care plans; rehab goals, therapy and outcomes – ADR 0108); 0.90 loose ends (HealthLink lab order checks and acknowledgements, CIOMS safety reports for Medsafe, automatic failover for the patient gateway and an Always On database, smart card authority and "check my card"); 0.89 was the last build-list release (0.89 research 2 – trial adverse events with sponsor and regulator clocks, trial medicines with blinded kits and audited unblinding, biobank with consent checks, research budgets and sponsor invoices, REDCap/CDISC exports, outside monitor access, a trusted research environment and OMOP exports; 0.88 research 1 – study register with ethics, locality and Māori consultation approvals, research consent and re-consent, eligible patients, participant banner, study visits with sponsor/hospital billing split, Māori data sovereignty and publications; 0.87 deployment – code signing (Azure Trusted Signing or the BrightPAS self-signed certificate), silent Intune/SCCM packages, command-line admin, database-only set-up on Windows or Linux, print locations for Citrix, Linux containers, Kubernetes and a hosted service; 0.86 security and access – passkeys, smart card and badge sign-in, user sync from Microsoft Entra (SCIM), access reviews, auto-lock, key rotation and Azure Key Vault, vulnerability report and code signing in each release; 0.85 resilience – business-chosen recovery order and recovery mode, drills, upgrades without downtime, monitoring, training copies; 0.84 clinical safety – medicines reconciliation, family violence screening and restraint register, clinical photos, theatre utilisation; 0.83 AI and devices – AI assistant with sources, smart infusion pumps, alarm routing to phones, dispensing cabinets; 0.82 equity, funding and workplace – funding eligibility and non-resident accounts, whānau/iwi and equity report, Australian billing (Prescribed List, fund terminals, PBS), ward audits, visitor sign-in with outbreak limits, staff health; 0.81 patient engagement – e-signature, contact centre and web chat, campaigns, proxy portal access, medical certificates, third-party record requests, US certification self-check; 0.80 blood tests, booking and the training suite – lab request forms, tube labels, electronic orders, results copies and release, standing orders, short-notice list, online booking, in-screen tutorials, ability tests and certificates; 0.79 people-proofing, service and adoption – private SQL port, harder attack tests, security awareness and practice phishing, training, helpdesk, data migration, Oracle/SAP/Workday files; 0.78 security hardening and test robots – attack robot, GUI flows robot, SQL Server lockdown, Galactica Vault, tamper checks; 0.77 quality, costing and population health – data quality scores, benchmarking, patient-level costing, registry submissions, population health, electronic public health reporting; 0.76 reporting platform – report builder, data warehouse and BI, data governance, government returns for other countries; 0.75 interoperability – national record exchange, terminology service, openEHR; 0.74 flow, community and care – command centre, home care and virtual wards, end of life and donation, chaplaincy and feedback; 0.73 apps and devices – staff app, patient kiosk, nurse call; 0.72 surgical and clinic packs – twelve specialty packs of forms and scores; 0.71 medical specialties 2 – renal dialysis, blood bank, cardiology, medicine scores; 0.70 medical specialties 1 – maternity, ICU, oncology, mental health; 0.69 orders and decision support; 0.68 multi-hospital; 0.67 full DICOM services; 0.66 records and continuity; 0.65 supply and support services; 0.64 public health, infection control and immunisation; 0.63 analytics and dashboards; 0.62 master patient index; 0.61 DRG groupers and casemix; 0.60 revenue cycle by country; 0.59 laboratory (LIS); 0.58 radiology (RIS); 0.57 pharmacy; 0.56 outpatients and telehealth; 0.55 bed management and admissions; 0.54 emergency department; 0.53 pre-admission consent confirmed on admission; 0.52 scheduled batch jobs; 0.51 integration engine reads and writes CSV, Excel, Word and PDF; 0.50 compliance controls map and privacy requests; 0.49 several web servers, hospital number prefix, load test; 0.48 single sign-on, audit copy to SIEM, data residency, accessibility statement; 0.47 FHIR R4 + SMART Backend Services; 0.46 patient documents in the patient's language + right-to-left; 0.45 country packs NZ/AU/UK/US; 0.44 money, tax and time zone by country; 0.43 languages; 0.37 Imaging, 0.38 look & tips and Move the database incl. PostgreSQL preview, 0.39 Ward & nursing, 0.40 Phone access and security, 0.41 backups, encryption and key recovery, 0.42 patient gateway, guided Setup and licensed-only tables); latest release 0.36.0 – a test build on demonstration data. **Nothing is live.** Every module still needs sandbox testing on Windows, an independent security review and clinical sign-off before real patient data (see "Before production" below).
- **Owner:** Tasman Day Surgery. Product owner: Lance Wakefield.
- **What is built:** see `CHANGELOG.md` (one entry per release), `docs/adr/` (one decision record per module or design decision) and `docs/spec-traceability.md` (every specification section → code → tests, and where the build differs from the specification).

## Structure

| Folder | Contents |
|---|---|
| `src/Platform/BrightPAS.Core` | Shared core: identity, audit, organisation model, patients, module framework |
| `src/Platform/BrightPAS.Identity` | Accounts, MFA, roles/permissions, break-glass, first-admin set-up |
| `src/Platform/BrightPAS.Shared` | Small shared helpers (also used by Setup) |
| `src/Platform/BrightPAS.Messaging` | Messaging and workflow engine (HL7, FHIR, DICOM, workflows) |
| `src/Platform/BrightPAS.Web` | Web host (IIS / ASP.NET Core) |
| `src/Modules/` | One self-contained project per module |
| `src/Installer/BrightPAS.Setup` | Guided platform and module installers |
| `tools/` | Test robot (virtual devices), Licence Manager, developer end-to-end helpers |
| `tests/` | Automated tests (SQL Server integration tests run when `PAS_TEST_SQLSERVER` is set) |
| `scripts/` | Build helpers (e.g. regenerate installer schema scripts) |
| `docs/` | Specification, developer guide (start here), code guide, data dictionary, decision records (ADRs), backlog |

## Technology

C# / .NET 10 (LTS), ASP.NET Core minimal APIs on IIS, EF Core with one database schema per module, SQL Server 2022, React + TypeScript (Vite). HL7 v2 (own parser, MLLP), DICOM (fo-dicom 5.2.6), PDFs (PDFsharp-MigraDoc 6.2.0, pinned). No third-party integration engine.

## Build, test, release

| Step | Command |
|---|---|
| Build | `dotnet build BrightPAS.slnx` (0 warnings; .NET code analysis with all security and reliability rules fails the build on any finding); UI: `npm ci && npm run build` in `src/Platform/BrightPAS.Web/ClientApp` |
| Tests | `dotnet test BrightPAS.slnx` – set `PAS_TEST_SQLSERVER` to also run the SQL Server tests (required before a release) |
| Source style | `dotnet format whitespace BrightPAS.slnx --verify-no-changes` (rules in `.editorconfig`) |
| Database scripts | `scripts/generate-db-scripts.sh` after any EF migration (idempotent scripts the installer runs) |
| Notes and data dictionary | `scripts/generate-docs.sh` after any code change; `scripts/generate-docs.sh check` lists missing notes (stops a release) |
| Test robot | `tools/BrightPAS.TestBot` against a fresh demonstration database – every page, role, form and virtual device (README there) |
| Release | `scripts/build-release.sh` – stops if any dependency has a known vulnerability or the source style check fails |

New module: follow the checklist in `docs/developer-guide.md` (licence gate, named permissions, set-up wizard, patient merge, demonstration data, standards self-test, tests, test robot).

## Before production

The automated tests and the test robot prove the build behaves as designed on demonstration data. They do not replace:

- Installation and the test robot run on the Windows sandbox, then a restore-tested backup and TDE (spec 4.6).
- An independent penetration test and code signing of the installer (spec Appendix C.2).
- Real-device checks: Olympus CV-1500 DICOM options, GE CARESCAPE Gateway and SaferSleep message layouts, Zebra/DYMO stock, HealthLink, Modica, the laboratory.
- Clinical governance sign-off: early warning score bands, checklists, monitor chart intervals, scribe templates, endoscopy wording, and the medicine rules (dose limits, allergy groups, interactions) checked against current NZ references.
- The NZULM monthly medicines file (free, requested from NZULM) imported with a confirmed column layout; a licensed drug database if TDS wants broader interaction cover.
- Privacy impact assessment for each module that handles health information, and the production licence key pair.

## Interim source control (until Azure DevOps)

See `docs/adr/0002-interim-source-control.md`. In short: the full Git history lives in **`TDS-PAS.bundle`** in the TDS-PAS OneDrive folder, with a plain source snapshot in **`TDS-PAS-source-latest.zip`**. Do not create a `.git` folder inside OneDrive.

## Rules

- Synthetic test data only. Never put real patient, staff or financial data in this repository.
- Every change: tests pass, the data dictionary and docs are updated, and an entry is added to `CHANGELOG.md`.
