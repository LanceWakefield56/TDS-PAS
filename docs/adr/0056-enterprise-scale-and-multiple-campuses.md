# ADR 0056 – From day-surgery unit to multi-campus hospital: where BrightPAS stands and what is still needed

Status: Accepted as the plan (0.39.0); rename done in 0.39. Each item below becomes its own release with its own ADR.

## Context
Lance (29 Nov 2026): BrightPAS is a product for sale. Tasman Day Surgery is the pilot. It has to work for a small day-stay unit and for a large hospital group with several campuses, and he asked for it to be renamed BrightHMS because it is more than a patient administration system. This ADR records what already scales, what 0.39 adds, and the gaps, in priority order, so later releases are built toward the same target.

## Already in place
- **Organisation › Site (campus) › Facility › Location** in Core; theatre sessions are booked against locations, so every list already belongs to a campus.
- Licensed modules (ADR 0009) with a guided set-up per module (ADR 0014): a small unit licenses only what it uses.
- SQL Server, and PostgreSQL as a preview (ADR 0051); Move the database between servers.
- Role-based permissions with named policies on every endpoint, audit of every change and of sensitive reads, break-glass.
- HL7 v2 (MLLP, TLS), DICOM, file-import fallbacks for every link; workflow tasks and flows (ADR 0048).

## Added in 0.39
- **Ward & nursing per campus:** a campus picker (only when there is more than one campus). Staffing, handover, kitchen sheet, capacity and loans can be filtered by campus. Each campus can have its own staffing rules; a campus without its own uses the default.
- **Roster shifts and regular shifts carry a campus.** A shift with no campus counts at every campus, and the staffing screen warns when that happens on a multi-campus site.
- **Allied health and specialist nurse registers** (services per campus or all, referrals, contacts, workload).

## Gaps, in the order to build them
1. **Inpatient wards and beds (ADT).** Wards with beds and bed types, admit / transfer / discharge / leave, a live bed board per campus, expected discharge and bed requests, isolation flags. HL7 ADT out. This is the biggest step from day stay to hospital. Ward & nursing staffing then counts beds as well as theatre lists.
2. **Campus-scoped access.** Give each user one or more campuses. Lists, worklists and reports default to the user's campuses, and an option blocks other campuses entirely (break-glass to cross). Add campus to the remaining modules that don't follow a theatre location yet: referrals, waitlist, billing entity, stock, assets, CSSD, quality.
3. **Time zone and country per organisation.** `NzTime` assumes New Zealand. Before selling outside NZ, the time zone becomes a setting for the organisation (or campus). Country packs cover identifiers (NHI/HPI and equivalents), funders and claiming, coding sets, and address and phone formats.
4. **Single sign-on.** OpenID Connect / SAML (Microsoft Entra ID and others) alongside the current passphrase + authenticator. Provision users and roles from groups.
5. **Running at scale.** Several web servers behind a load balancer. Background workers (19 hosted services) take a database lease so only one server runs each job. Shared data-protection keys and cache. SQL Server Always On, or PostgreSQL with replicas. Read-only replica for reports. Archive or partition the audit and message logs. A load test of 1,000+ concurrent users and millions of patients goes in the release checks.
6. **Several organisations on one installation (optional).** Separate legal entities (a hospital group with private and public arms) share patients but keep billing, numbering and branding apart. Decide later between one database per organisation and a tenant column.
7. **Hospital clinical modules still missing:** outpatient clinics (clinic templates, check-in, letters), inpatient medication chart / eMAR (building on prescribing and barcode checks), emergency department, pharmacy dispensing and stock, observations charting on wards (beyond the day-of-surgery EMR), maternity, ICU and mental health. Order to be set by the first hospital customer.
8. **Standards for buyers:** HL7 FHIR R4 API (Patient, Encounter, Appointment, Observation…), national system links per country, accessibility statement (WCAG 2.2 AA), ISO 27001 / SOC 2 evidence, independent pen test, high-availability and disaster-recovery runbook, per-bed / per-campus licensing.

## Naming
Decided by Lance (29 Nov 2026): rename fully from BrightPAS to **BrightHMS** (hospital management system), code included: projects and namespaces (`BrightPAS.*`), installer, default database, IIS site and services, licence label, documents and screens. Licence files with the old label still load. Kept on purpose: the server name BRIGHTPAS-SRV, the `PAS_TEST_SQLSERVER` variable and internal `Pas…` identifiers. The GitHub repository name is Lance's to change.

**Update (6 Dec 2026, 0.42.0):** Lance reversed the rename. The product is **BrightPAS – Patient & Hospital Management System** again, everywhere (code, installer, database, services, licence label, screens, documents). Licence files with the BrightHMS label still load. The enterprise and multi-campus plan in this ADR is unchanged.

## Consequences
- New features are designed campus-aware from the start (a nullable campus, where blank means every campus, so single-site installs see no change).
- Anything NZ-specific is kept behind a setting or a country pack, not hard-coded.
- TDS stays the pilot. Demo data stays a single campus, and tests cover several campuses.
