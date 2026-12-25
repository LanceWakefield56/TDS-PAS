# BrightPAS.Core

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The base every module uses: database set-up, audit trail, settings, NZ time, organisation and hospitals, and the contracts modules use to talk to each other.

## [Access/AccessModel.cs](../../src/Platform/BrightPAS.Core/Access/AccessModel.cs)

| Name | Kind | Note |
|---|---|---|
| StaffCredential | class | 0.86.0 (ADR 0103): a staff sign-in credential other than a password – a smart card (client certificate) or an ID badge (tap-and-go with a PIN, only on site and only after a full MFA sign-in that shift). Passkeys live in the identity schema. |
| AccessReview | class | An access review campaign: managers confirm each person still needs their roles. |
| AccessReviewItem | class | One account in a review, with the reviewer's decision. |

## [Audit/AuditChain.cs](../../src/Platform/BrightPAS.Core/Audit/AuditChain.cs)

| Name | Kind | Note |
|---|---|---|
| AuditChain | class | Hash chain for audit records: each record's hash covers its own content plus the previous record's hash, so any edit, deletion or re-ordering is detectable. |

## [Audit/AuditEvent.cs](../../src/Platform/BrightPAS.Core/Audit/AuditEvent.cs)

| Name | Kind | Note |
|---|---|---|
| AuditEvent | class | One audit record: who did what to which record, when, from where and why. Records are append-only and hash-chained; on SQL Server 2022 the table is also a ledger table. |

## [Audit/AuditQueryService.cs](../../src/Platform/BrightPAS.Core/Audit/AuditQueryService.cs)

| Name | Kind | Note |
|---|---|---|
| AuditIntegrityResult | record | Returned by AuditQueryService.VerifyAsync. |
| AuditQueryService | class | Read access to the audit log for the Privacy Officer, plus integrity verification of the hash chain. |

## [Audit/AuditWriter.cs](../../src/Platform/BrightPAS.Core/Audit/AuditWriter.cs)

| Name | Kind | Note |
|---|---|---|
| AuditWriter | class | Appends sealed audit events. Callers never edit or delete audit records. |

## [Cluster/ClusterModel.cs](../../src/Platform/BrightPAS.Core/Cluster/ClusterModel.cs)

| Name | Kind | Note |
|---|---|---|
| ClusterState | class | 0.49.0 (ADR 0066): how this web server takes part in a group of servers (web farm). Set from configuration at start-up. Single (default) = one server does everything, exactly as before. Farm = several servers behind a load balancer: every server answers screens; background jobs (messages, reminders, folder watchers, MLLP, DICOM…) run on one server at a time – the one holding the "background" lease – and move to another server within about 90 seconds if it stops. Role web = never runs background jobs. |
| ServerNode | class | A web server seen recently (heartbeat every 30 seconds) – shown on System health. |
| ClusterLease | class | Who holds a lease (the background-jobs lease in a web farm) and until when. |
| SharedCacheEntry | class | Short-lived shared state (sign-in hand-offs) so any server in a farm can finish what another started. |

## [CountryPacks.cs](../../src/Platform/BrightPAS.Core/CountryPacks.cs)

| Name | Kind | Note |
|---|---|---|
| CountryPacks | class | Country packs (0.45.0, ADR 0062): the rules that differ by country – the national health number and its check, postcodes, phone numbers and the emergency number. New Zealand's pack is exactly how BrightPAS has always worked. The organisation's country comes from Regional.CountryCode; order agreed with Lance: New Zealand, Australia, then United Kingdom and United States. |
| CountryPacks.Pack | record | Everything that differs by country: patient id, addresses, phone numbers, tax and wording. |

## [Data/PasDatabase.cs](../../src/Platform/BrightPAS.Core/Data/PasDatabase.cs)

| Name | Kind | Note |
|---|---|---|
| DatabaseProvider | enum | Which database server BrightPAS keeps its data in (0.38.0, ADR 0051). |
| PasDatabase | class | One place that points every BrightPAS database context at the chosen server. |
| PostgresModelCustomizer | class | Makes the PostgreSQL copy behave like SQL Server: text compares and searches ignore upper/lower case (citext, as SQL Server's default collation does) and index filters use PostgreSQL syntax. Runs after each context's own model set-up. |

## [Data/PasDbContext.cs](../../src/Platform/BrightPAS.Core/Data/PasDbContext.cs)

| Name | Kind | Note |
|---|---|---|
| PasDbContext | class | Core platform database context (schema "core"). Each module has its own schema and context. |

## [Data/PasDbContextFactory.cs](../../src/Platform/BrightPAS.Core/Data/PasDbContextFactory.cs)

| Name | Kind | Note |
|---|---|---|
| PasDbContextFactory | class | Design-time factory used only to generate migrations (no database connection is made). |

## [DataResidency.cs](../../src/Platform/BrightPAS.Core/DataResidency.cs)

| Name | Kind | Note |
|---|---|---|
| DataResidency | class | Data residency (0.48.0, ADR 0065). When strict, features that would send patient information to a cloud service – the AI troubleshooting assistant, cloud speech-to-text and cloud drafting in Scribe – are refused, on saving their settings and at the moment of use. Applied from core.Settings (residency.strict) by the regional worker every minute, like the regional settings. |

## [Fhir/FhirAccess.cs](../../src/Platform/BrightPAS.Core/Fhir/FhirAccess.cs)

| Name | Kind | Note |
|---|---|---|
| FhirClient | class | A system allowed to read BrightPAS through the FHIR R4 API (0.47.0, ADR 0064) using SMART Backend Services: it asks /fhir/r4/auth/token for a one-hour access token, proving itself with a signed JWT (private_key_jwt, preferred) or a client secret. |
| FhirToken | class | An issued access token (hash only) – valid for one hour. |
| FhirJti | class | A JWT assertion id already used (stops replay of a client's signed assertion). |
| FhirSecrets | class | Makes and checks the secrets and tokens of connected FHIR systems. Only hashes are stored. |

## [Integration/MessageTap.cs](../../src/Platform/BrightPAS.Core/Integration/MessageTap.cs)

| Name | Kind | Note |
|---|---|---|
| TappedMessage | record | A copy of traffic that another module sends or receives itself (HealthLink letters, SMS, email), recorded in the messaging engine's message store so every interface shows on one dashboard and one message viewer (ADR 0021). Content must not contain secrets (links, passwords). |
| IMessageTap | interface | Implemented by the messaging engine when it is installed. Callers resolve IEnumerable&lt;IMessageTap> so nothing is needed without it. Never throws. |
| MessageTapExtensions | class | Adds the message tap to the service collection. |

## [Localisation/Translation.cs](../../src/Platform/BrightPAS.Core/Localisation/Translation.cs)

| Name | Kind | Note |
|---|---|---|
| Translation | class | Languages (0.43.0): a translation of one English screen text, entered or imported by the organisation (for example from a professional translator). These win over the machine drafts shipped with BrightPAS. The English text is the key. |
| TranslationService | class | Finds screen and document text in the user's or patient's language, and falls back to English. |

## [Modules/IBookingConfirmGate.cs](../../src/Platform/BrightPAS.Core/Modules/IBookingConfirmGate.cs)

| Name | Kind | Note |
|---|---|---|
| IBookingConfirmGate | interface | A module that must agree before a theatre booking is confirmed (0.22.0: triage sign-off, spec 7.25.4). Returns null to allow, or the reason in plain English. Every registered gate is asked; the first refusal stops the confirmation. |

## [Modules/IMedicineSafetyCheck.cs](../../src/Platform/BrightPAS.Core/Modules/IMedicineSafetyCheck.cs)

| Name | Kind | Note |
|---|---|---|
| MedicineGiveCheck | record | A medicine about to be charted as given in the clinical record (0.27.0, ADR 0040). 0.31.0: the wristband scanned and the medicine order given against (ADR 0044). |
| MedicineCheckNote | record | One thing the check found: Kind (Allergy, Dose, Interaction, Duplicate, NotChecked), Severity (Stop, Warn, Info) and plain-English text. |
| MedicineCheckOutcome | record | Allowed = false only when the checks are enforced, something must stop and no override reason was given. |
| IMedicineSafetyCheck | interface | Medicine safety checks run before a medicine is charted as given (implemented by the Medicines module through the web app, only when it is licensed). The clinical record calls every registered check; the first refusal stops the charting. |

## [Modules/IPasModule.cs](../../src/Platform/BrightPAS.Core/Modules/IPasModule.cs)

| Name | Kind | Note |
|---|---|---|
| IPasModule | interface | Contract implemented by every PAS module. |

## [Modules/ModuleCatalogue.cs](../../src/Platform/BrightPAS.Core/Modules/ModuleCatalogue.cs)

| Name | Kind | Note |
|---|---|---|
| ModuleCatalogue | class | Holds the known module manifests and works out install order and safe enable/disable, so the Setup Centre can guide users without breaking dependencies. |

## [Modules/ModuleDependencyException.cs](../../src/Platform/BrightPAS.Core/Modules/ModuleDependencyException.cs)

| Name | Kind | Note |
|---|---|---|
| ModuleDependencyException | class | Raised when module dependencies are missing, circular or would be broken. |

## [Modules/ModuleManifest.cs](../../src/Platform/BrightPAS.Core/Modules/ModuleManifest.cs)

| Name | Kind | Note |
|---|---|---|
| ModuleManifest | record | Describes a PAS module: identity, version, database schema and the modules it depends on. Every module (Scheduling, Billing, Workforce, ...) publishes one manifest. |

## [Modules/ModuleServiceCollectionExtensions.cs](../../src/Platform/BrightPAS.Core/Modules/ModuleServiceCollectionExtensions.cs)

| Name | Kind | Note |
|---|---|---|
| PasDatabaseOptions | class | How every PAS database context connects. Each module passes its own schema for its migration history. |
| ModuleServiceCollectionExtensions | class | Registers the modules: calls each module's ConfigureServices once at start. |

## [NzTime.cs](../../src/Platform/BrightPAS.Core/NzTime.cs)

| Name | Kind | Note |
|---|---|---|
| NzTime | class | New Zealand time, the same on every server whatever its regional settings. Times are stored as UTC instants (DateTimeOffset); a wall-clock time is only turned into an instant here, so daylight saving is handled in one place: NZDT starts on the last Sunday of September (02:00 becomes 03:00 – the hour does not exist) and ends on the first Sunday of April (03:00 becomes 02:00 – the hour happens twice). Rules come from the operating system's time-zone database, so a law change arrives with Windows Update.A wall-clock time in the missing hour (e.g. 02:30 on the spring-forward night) is moved forward by the gap (03:30 NZDT), which is what a clock that was not changed would have shown.A wall-clock time in the repeated hour is taken as the first (daylight) occurrence unless the caller says the later one (e.g. the end of a cycle that started before the change).Durations are always worked out from instants, never from wall-clock times, so an overnight shift or a steriliser cycle across the change is 1 hour shorter or longer, as it really was. Calendar arithmetic uses DateOnly: leap years are built in (29 February exists in leap years only; adding a year to 29 February gives 28 February), and ages turn over on the birthday, or on 1 March for a 29 February birthday in a common year. |

## [Organisation/OrganisationModel.cs](../../src/Platform/BrightPAS.Core/Organisation/OrganisationModel.cs)

| Name | Kind | Note |
|---|---|---|
| Organisation | class | Top of the hierarchy: the legal organisation (e.g. Tasman Day Surgery). |
| Site | class | A physical site. Supports multi-site growth from day one. |
| Facility | class | A functional area within a site (e.g. surgical suite, CSSD, administration). |
| Location | class | A bookable or trackable place: theatre, procedure room, PACU bay, etc. |
| FacilityType | enum | Choices for Facility.Type. |
| LocationType | enum | Choices for Location.Type and LocationEdit.Type. |
| StaffSite | class | 0.68.0 (ADR 0085): which hospitals a staff member works at. Staff with no rows work at every hospital. |

## [Organisation/OrganisationService.cs](../../src/Platform/BrightPAS.Core/Organisation/OrganisationService.cs)

| Name | Kind | Note |
|---|---|---|
| OrganisationDetails | record | Request body for PUT /api/admin/organisation/. |
| LocationEdit | record | Request body for POST /api/admin/organisation/locations. |
| ClinicianEdit | record | Request body for POST /api/admin/organisation/clinicians. |
| ProcedureEdit | record | Request body for POST /api/admin/organisation/procedures. |
| OrganisationService | class | Organisation set-up screens: clinic details, theatres and rooms, clinician register and procedure catalogue. Every change is audited. |

## [Organisation/ReferenceData.cs](../../src/Platform/BrightPAS.Core/Organisation/ReferenceData.cs)

| Name | Kind | Note |
|---|---|---|
| ClinicianType | enum | Choices for ClinicianEdit.Type and Clinician.Type. |
| Clinician | class | A credentialed clinician who works at TDS (surgeon, anaesthetist, endoscopist). Used on theatre lists, referrals, the waitlist and letters instead of free text. HPI CPN = the practitioner's Common Person Number. |
| ProcedureItem | class | An entry in the procedure catalogue: picked when booking or waitlisting instead of typing. |

## [Organisation/SiteClock.cs](../../src/Platform/BrightPAS.Core/Organisation/SiteClock.cs)

| Name | Kind | Note |
|---|---|---|
| SiteClock | class | 0.68.0 (ADR 0085): each hospital's own time zone and currency. A hospital with none set uses the organisation's (Regional settings), so a single-hospital New Zealand install behaves exactly as before. Loaded at start-up and whenever a hospital is saved. |
| SiteClock.Entry | record | Returned by SiteClock.Of. |

## [Organisation/TdsDefaultSetup.cs](../../src/Platform/BrightPAS.Core/Organisation/TdsDefaultSetup.cs)

| Name | Kind | Note |
|---|---|---|
| TdsDefaultSetup | class | Default organisation structure offered by the installer for TDS. Staff can rename, add or deactivate anything afterwards through administration screens (no code changes). |

## [Patients/NhiValidator.cs](../../src/Platform/BrightPAS.Core/Patients/NhiValidator.cs)

| Name | Kind | Note |
|---|---|---|
| NhiFormat | enum | Choices for NhiValidationResult.Format. |
| NhiValidationResult | record | Returned by NhiValidator.Validate. |
| NhiValidator | class | Validates NHI numbers in both the old (AAANNNC) and new (AAANNAX) formats using the HISO 10046 check-character routine. A valid NHI is only well-formed: it does not prove the number belongs to the patient (always confirm against the NHI service). NHIs beginning with 'Z' are reserved for testing. |

## [Patients/PatientNumbers.cs](../../src/Platform/BrightPAS.Core/Patients/PatientNumbers.cs)

| Name | Kind | Note |
|---|---|---|
| PatientNumbers | class | 0.49.0 (ADR 0066): the hospital number (MRN) prefix – "TDS" by default (TDS0000001), set per organisation on Regional settings (patients.mrnPrefix). Existing numbers never change; the counter is shared, so numbers stay unique when the prefix changes. Also the assigning authority in HL7 PID-3. |

## [Privacy/PrivacyRequests.cs](../../src/Platform/BrightPAS.Core/Privacy/PrivacyRequests.cs)

| Name | Kind | Note |
|---|---|---|
| PrivacyRequest | class | 0.50.0 (ADR 0067): a request from a patient (or their representative) under privacy law – a copy of their information, a correction, deletion, restriction or a complaint. Kept so the Privacy Officer can answer on time and show it later. |
| PrivacyDeadlines | class | When a privacy request must be answered, by country (the organisation's Regional settings country). |

## [Regional.cs](../../src/Platform/BrightPAS.Core/Regional.cs)

| Name | Kind | Note |
|---|---|---|
| Regional | class | Regional settings (0.44.0): the organisation's country, currency, time zone and the name of its sales tax. Kept in core.Settings (regional.*), applied at start-up and whenever an administrator changes them (Administration › Regional settings), and re-read every minute so every web server in a farm agrees. Formats on the server (PDFs, letters, messages) use Culture: the country's English culture (en-NZ, en-AU, en-GB, en-US) with the currency's symbol. Machine formats (HL7, CSV, JSON) never depend on it – they use invariant formats. |
| Regional.Country | record | Returned by Regional.CountryOf. |

## [Resilience/ResilienceModel.cs](../../src/Platform/BrightPAS.Core/Resilience/ResilienceModel.cs)

| Name | Kind | Note |
|---|---|---|
| RecoverySystem | class | 0.85.0 (ADR 0102): one system in the business's chosen recovery order – a BrightPAS area (its screens) or an outside system (lab, PACS, Health NZ, email…). After a hack or outage systems come back in this order: tier 1 first. |
| RecoveryIncident | class | A recovery (or rehearsal): when it started, whether recovery mode is on, when it ended. |
| RecoveryEvent | class | One line in a recovery's log: a system went down, is being restored, is back, or a note. |
| RestoreDrill | class | A disaster recovery drill: a backup restore, failover, Galactica Vault restore or training copy, timed against the targets. |
| AlertRule | class | An alert rule on one of the /metrics numbers, checked every few minutes; also exported as Prometheus alert rules. |

## [Setup/LicenceState.cs](../../src/Platform/BrightPAS.Core/Setup/LicenceState.cs)

| Name | Kind | Note |
|---|---|---|
| LicenceState | class | Single-row licence state: the installation's random id (part of its installation code), the installed signed licence, the latest online activation token, and the last time the system ran (to detect the clock being wound back). |

## [Setup/ModuleSetupState.cs](../../src/Platform/BrightPAS.Core/Setup/ModuleSetupState.cs)

| Name | Kind | Note |
|---|---|---|
| ModuleSetupState | class | Records that a licensed module has been through its guided set-up (see ADR 0014). A licensed module without a row here shows as "Needs set-up" and is hidden from non-administrators' menus. |

## [Setup/SetupState.cs](../../src/Platform/BrightPAS.Core/Setup/SetupState.cs)

| Name | Kind | Note |
|---|---|---|
| SetupState | class | Single-row table tracking installation state, including the one-time first-admin code. |

## [Setup/SystemSetting.cs](../../src/Platform/BrightPAS.Core/Setup/SystemSetting.cs)

| Name | Kind | Note |
|---|---|---|
| SystemSetting | class | Administrator-controlled setting (key/value), changed in the app – not at install – and audited. |
| ExportProtection | enum | How exports (CSV, packs, reports, letters downloaded as files) protect patient information. |
| SecuritySettings | record | Request body for PUT /api/admin/security-settings. |
| SettingsService | class | Reads and writes core.Settings, the name and value settings of the whole system. |
| KeyEscrowRecord | class | 0.41.0 (ADR 0058): the sealed copy of the encryption key ring (one row). Sealed with the organisation's recovery public key; only the offline recovery key file and its passphrase can open it. Kept in the database so every database backup carries it. |

## Tables

- [core.AccessReviewItems](../data-dictionary/core.md#coreaccessreviewitems)
- [core.AccessReviews](../data-dictionary/core.md#coreaccessreviews)
- [core.AlertRules](../data-dictionary/core.md#corealertrules)
- [core.AuditEvents](../data-dictionary/core.md#coreauditevents)
- [core.Clinicians](../data-dictionary/core.md#coreclinicians)
- [core.ClusterLeases](../data-dictionary/core.md#coreclusterleases)
- [core.Facilities](../data-dictionary/core.md#corefacilities)
- [core.FhirClients](../data-dictionary/core.md#corefhirclients)
- [core.FhirJtis](../data-dictionary/core.md#corefhirjtis)
- [core.FhirTokens](../data-dictionary/core.md#corefhirtokens)
- [core.KeyEscrow](../data-dictionary/core.md#corekeyescrow)
- [core.LicenceState](../data-dictionary/core.md#corelicencestate)
- [core.Locations](../data-dictionary/core.md#corelocations)
- [core.ModuleSetup](../data-dictionary/core.md#coremodulesetup)
- [core.Organisations](../data-dictionary/core.md#coreorganisations)
- [core.PrivacyRequests](../data-dictionary/core.md#coreprivacyrequests)
- [core.Procedures](../data-dictionary/core.md#coreprocedures)
- [core.RecoveryEvents](../data-dictionary/core.md#corerecoveryevents)
- [core.RecoveryIncidents](../data-dictionary/core.md#corerecoveryincidents)
- [core.RecoverySystems](../data-dictionary/core.md#corerecoverysystems)
- [core.RestoreDrills](../data-dictionary/core.md#corerestoredrills)
- [core.ServerNodes](../data-dictionary/core.md#coreservernodes)
- [core.Settings](../data-dictionary/core.md#coresettings)
- [core.SetupState](../data-dictionary/core.md#coresetupstate)
- [core.SharedCache](../data-dictionary/core.md#coresharedcache)
- [core.Sites](../data-dictionary/core.md#coresites)
- [core.StaffCredentials](../data-dictionary/core.md#corestaffcredentials)
- [core.StaffSites](../data-dictionary/core.md#corestaffsites)
- [core.Translations](../data-dictionary/core.md#coretranslations)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| PUT `/api/admin/fhir/enabled` | OrganisationManage |  | SettingsService.SetAsync |
| GET `/api/admin/languages/` | OrganisationManage |  | TranslationService.CountsAsync |
| GET `/api/admin/languages/{language}` | OrganisationManage |  | TranslationService.ForLanguageAsync |
| PUT `/api/admin/languages/{language}` | OrganisationManage |  | TranslationService.SaveAsync |
| GET `/api/admin/organisation/` | OrganisationManage |  | OrganisationService.GetAsync |
| PUT `/api/admin/organisation/` | OrganisationManage |  | OrganisationService.UpdateDetailsAsync |
| GET `/api/admin/organisation/clinicians` | OrganisationManage |  | OrganisationService.CliniciansAsync |
| POST `/api/admin/organisation/clinicians` | OrganisationManage |  | OrganisationService.SaveClinicianAsync |
| POST `/api/admin/organisation/locations` | OrganisationManage |  | OrganisationService.SaveLocationAsync |
| GET `/api/admin/organisation/procedures` | OrganisationManage |  | OrganisationService.ProceduresAsync |
| POST `/api/admin/organisation/procedures` | OrganisationManage |  | OrganisationService.SaveProcedureAsync |
| POST `/api/admin/organisation/procedures/examples` | OrganisationManage |  | OrganisationService.AddExampleProceduresAsync |
| GET `/api/admin/security-settings` | UsersManage |  | SettingsService.SecurityAsync |
| PUT `/api/admin/security-settings` | UsersManage |  | SettingsService.UpdateSecurityAsync |
| GET `/api/audit/` | AuditView |  | AuditQueryService.SearchAsync |
| GET `/api/audit/verify` | AuditView |  | AuditQueryService.VerifyAsync |
| PUT `/api/endoscopy/settings` | EndoManage | EndoscopyModule.Id | SettingsService.SetAsync |
| GET `/api/export-policy` | signed in |  | SettingsService.SecurityAsync |
| GET `/api/i18n/{language}` | public |  | TranslationService.ForLanguageAsync |
| GET `/api/organisation/clinicians` | signed in |  | OrganisationService.CliniciansAsync |
| GET `/api/organisation/procedures` | signed in |  | OrganisationService.ProceduresAsync |
| POST `/api/patients/{id:guid}/documents` | PatientEdit |  | DocumentService.AddAsync, SettingsService.SecurityAsync |
| GET `/api/portal/settings` | UsersManage | PortalModule.Id | SettingsService.GetAsync |
| PUT `/api/portal/settings` | UsersManage | PortalModule.Id | SettingsService.SetAsync |
