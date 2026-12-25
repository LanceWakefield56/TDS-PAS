# Schema `core`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## core.AccessReviewItems

One account in a review, with the reviewer's decision.

Patient information: **No link**. Class `AccessReviewItem` in [AccessModel.cs](../../src/Platform/BrightPAS.Core/Access/AccessModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ReviewId | uniqueidentifier | No link | Link to core.AccessReviews. |
| UserName | nvarchar(100) | No link | Sign-in name of the staff member. |
| DisplayName | nvarchar(200) | No link | Name of the staff member at the time of the review. |
| Roles | nvarchar(1000) | No link | Roles at the start of the review, comma separated. |
| LastSignInAt | datetimeoffset | Yes | When they last signed in. |
| Privileged | bit | No link | True when the account has administrator rights. |
| Reviewer | nvarchar(100) | Yes | Who should decide (a manager's user name); empty = any reviewer. |
| Decision | nvarchar(12) | Yes | Keep, RemoveRoles, Deactivate (empty = not decided yet). |
| RemoveRoles | nvarchar(1000) | Yes | For RemoveRoles: the roles to take away, comma separated. |
| Note | nvarchar(500) | Yes | Free-text note. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| Applied | bit | No link | True once the decision has been carried out. |

- Unique: ReviewId, UserName

## core.AccessReviews

An access review campaign: managers confirm each person still needs their roles.

Patient information: **No link**. Class `AccessReview` in [AccessModel.cs](../../src/Platform/BrightPAS.Core/Access/AccessModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(12) | No link | Reference number shown to users. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| Scope | nvarchar(12) | No link | "all" = every active account, "privileged" = accounts with admin-type permissions only. |
| StartedAt | datetimeoffset | No link | When it started. |
| StartedBy | nvarchar(100) | No link | User who started it. |
| DueDate | date | No link | Date all decisions are due. |
| Status | nvarchar(10) | No link | Open, Closed. |
| ClosedAt | datetimeoffset | Yes | When it was closed. |
| ClosedBy | nvarchar(100) | Yes | User who closed it. |

- Unique: Number

## core.AlertRules

An alert rule on one of the /metrics numbers, checked every few minutes; also exported as Prometheus alert rules.

Patient information: **No link**. Class `AlertRule` in [ResilienceModel.cs](../../src/Platform/BrightPAS.Core/Resilience/ResilienceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(120) | No link | Name shown on screen. |
| Metric | nvarchar(80) | No link | The measurement watched. |
| Op | nvarchar(2) | No link | ">" or "&lt;". |
| Threshold | float | No link | Value that sets the alert off. |
| Severity | nvarchar(10) | No link | Warning or Critical. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| FiringSince | datetimeoffset | Yes | When the alert started, or empty when all is well. |
| LastValue | float | Yes | The last value measured. |
| CheckedAt | datetimeoffset | Yes | When it was checked. |

**Rules and history.** Name, Metric, Op > or <, Threshold, Severity Warning/Critical, IsActive, FiringSince, LastValue, CheckedAt

## core.AuditEvents

One audit record: who did what to which record, when, from where and why. Records are append-only and hash-chained; on SQL Server 2022 the table is also a ledger table.

Patient information: **Yes**. Class `AuditEvent` in [AuditEvent.cs](../../src/Platform/BrightPAS.Core/Audit/AuditEvent.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Sequence** (key) | bigint | No link | Primary key; gap-free, assigned by the application |
| OccurredAt | datetimeoffset | No link | When the action happened (UTC offset stored) |
| UserId | nvarchar(100) | No link | User who acted |
| Action | nvarchar(50) | No link | e.g. View, Create, Update, Print, Export, BreakGlass, Login. |
| EntityType | nvarchar(100) | No link | Type of record acted on |
| EntityId | nvarchar(100) | No link | Id of record acted on |
| PatientId | nvarchar(100) | Yes | Patient concerned (for patient access reports) |
| Reason | nvarchar(500) | Yes | Stated reason (mandatory for break-glass) |
| Workstation | nvarchar(100) | Yes | Device/workstation name |
| PreviousHash | nvarchar(64) | No link | Hash of previous record (chain) |
| Hash | nvarchar(64) | No link | SHA-256 of this record + previous hash |

- Index: EntityType, EntityId
- Index: OccurredAt
- Index: PatientId
- Index: UserId, OccurredAt

**Rules and history.** (SQL Server append-only LEDGER table). Retention: at least 10 years. Records are never updated or deleted (enforced by the ledger table and application).

## core.Clinicians

A credentialed clinician who works at TDS (surgeon, anaesthetist, endoscopist). Used on theatre lists, referrals, the waitlist and letters instead of free text. HPI CPN = the practitioner's Common Person Number.

Patient information: **No link**. Class `Clinician` in [ReferenceData.cs](../../src/Platform/BrightPAS.Core/Organisation/ReferenceData.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Display name as used on lists and letters, e.g. "Dr Ben Hall". |
| Type | nvarchar(20) | No link | Surgeon/Anaesthetist/Endoscopist/Physician/Other. Values: Surgeon, Anaesthetist, Endoscopist, Physician, Other. |
| Specialty | nvarchar(100) | Yes | Clinical specialty. |
| HpiCpn | nvarchar(10) | Yes | 2 digits + 4 letters. |
| Phone | nvarchar(30) | Yes | Phone number. |
| Email | nvarchar(200) | Yes | Email address. |
| PracticeName | nvarchar(150) | Yes | The clinician's own practice (where letters and reports for their patients are sent). |
| UserName | nvarchar(100) | Yes | Optional link to the clinician's BrightPAS user account. |
| Colour | int | No link | Calendar colour (index into the 12-colour palette). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Name

**Rules and history.** Name (unique, as printed), Type (Surgeon/Anaesthetist/Endoscopist/Physician/Other), Specialty, HpiCpn (2 digits + 4 letters), Phone, Email, PracticeName, UserName (optional link to a BrightPAS account), IsActive.

(0.9.0). Colour – calendar colour index 0–11.

## core.ClusterLeases

Who holds a lease (the background-jobs lease in a web farm) and until when.

Patient information: **No link**. Class `ClusterLease` in [ClusterModel.cs](../../src/Platform/BrightPAS.Core/Cluster/ClusterModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Name** (key) | nvarchar(40) | No link | Name shown on screen. |
| Holder | nvarchar(100) | No link | Server that holds the lease now. |
| ExpiresAt | datetimeoffset | No link | When it stops being valid. |

## core.Facilities

A functional area within a site (e.g. surgical suite, CSSD, administration).

Patient information: **No link**. Class `Facility` in [OrganisationModel.cs](../../src/Platform/BrightPAS.Core/Organisation/OrganisationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key |
| SiteId | uniqueidentifier | No link | FK → Sites → core.Sites. |
| Name | nvarchar(200) | No link | Functional area name |
| Type | nvarchar(30) | No link | SurgicalSuite, Endoscopy, Recovery, Cssd, Clinic, Administration Values: SurgicalSuite, Endoscopy, Recovery, Cssd, Clinic, Administration. |
| IsActive | bit | No link | Active flag |

- Index: SiteId

## core.FhirClients

A system allowed to read BrightPAS through the FHIR R4 API (0.47.0, ADR 0064) using SMART Backend Services: it asks /fhir/r4/auth/token for a one-hour access token, proving itself with a signed JWT (private_key_jwt, preferred) or a client secret.

Patient information: **No link**. Class `FhirClient` in [FhirAccess.cs](../../src/Platform/BrightPAS.Core/Fhir/FhirAccess.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Client id + JWT jti, PK. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| ClientId | nvarchar(64) | No link | The client_id the system sends (random, shown to the administrator). |
| SecretHash | nvarchar(64) | Yes | SHA-256 of the client secret (client_secret_basic/post); null when the client signs with a key. |
| PublicKeyPem | nvarchar(4000) | Yes | PEM public key (RSA or EC P-384/P-256) for private_key_jwt. |
| Scopes | nvarchar(1000) | No link | Space-separated scopes it may be given, e.g. "system/Patient.read system/Appointment.read". |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| LastUsedAt | datetimeoffset | Yes | When it was last used. |

- Unique: ClientId

**Rules and history.** , core.FhirTokens, core.FhirJtis (0.47.0). Systems allowed to read through the FHIR API (ADR 0064). FhirClients: Id, Name, ClientId (unique, sent by the system), SecretHash (SHA-256, only for secret clients), PublicKeyPem (private_key_jwt), Scopes (space-separated, e.g. system/Patient.read), IsActive, CreatedAt/By, LastUsedAt. FhirTokens: TokenHash (PK, SHA-256), ClientId, Scopes, ExpiresAt (one hour; removed a day later). FhirJtis: Id (client id + JWT jti, PK), ExpiresAt – stops a signed assertion being used twice. Setting fhir.enabled = on/off (default off). **Restricted:** secrets are stored only as hashes.

## core.FhirJtis

A JWT assertion id already used (stops replay of a client's signed assertion).

Patient information: **No link**. Class `FhirJti` in [FhirAccess.cs](../../src/Platform/BrightPAS.Core/Fhir/FhirAccess.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | nvarchar(200) | No link | Primary key. |
| ExpiresAt | datetimeoffset | No link | When it stops being valid. |

- Index: ExpiresAt

## core.FhirTokens

An issued access token (hash only) – valid for one hour.

Patient information: **No link**. Class `FhirToken` in [FhirAccess.cs](../../src/Platform/BrightPAS.Core/Fhir/FhirAccess.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **TokenHash** (key) | nvarchar(64) | No link | SHA-256 of the secret link; the link itself is never stored. |
| ClientId | uniqueidentifier | No link | The connected system. |
| Scopes | nvarchar(1000) | No link | What it may read or write. |
| ExpiresAt | datetimeoffset | No link | When it stops being valid. |

- Index: ExpiresAt

## core.KeyEscrow

0.41.0 (ADR 0058): the sealed copy of the encryption key ring (one row). Sealed with the organisation's recovery public key; only the offline recovery key file and its passphrase can open it. Kept in the database so every database backup carries it.

Patient information: **No link**. Class `KeyEscrowRecord` in [SystemSetting.cs](../../src/Platform/BrightPAS.Core/Setup/SystemSetting.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | PK, 1. |
| PublicKey | nvarchar(max) | No link | Recovery public key, PEM. |
| Fingerprint | nvarchar(16) | No link | 16 hex. |
| SetUpAt | datetimeoffset | No link | When key recovery was set up. |
| SetUpBy | nvarchar(100) | No link | User who set up key recovery. |
| Sealed | nvarchar(max) | Yes | JSON envelope: RSA-OAEP-SHA256-wrapped AES-256-GCM key + ciphertext of the key ring XML; null until keys exist. |
| SealedAt | datetimeoffset | Yes | When it was sealed. |
| KeyIds | nvarchar(max) | Yes | Comma-separated key ids sealed. |
| KeyCount | int | No link | Number of keys sealed. |

**Rules and history.** (0.41.0). Sealed copy of the Data Protection key ring for recovery on a replacement server (ADR 0058). One row (Id = 1).
Columns: Id (PK, 1), PublicKey (recovery public key, PEM), Fingerprint (16 hex), SetUpAt, SetUpBy, Sealed (JSON envelope: RSA-OAEP-SHA256-wrapped AES-256-GCM key + ciphertext of the key ring XML; null until keys exist), SealedAt, KeyIds (comma-separated key ids sealed), KeyCount. The recovery private key and passphrase are never stored.
Setup writes backup and encryption results to core.Settings: backup.lastFull, backup.lastLog, backup.lastResult, backup.lastError, backup.lastFailedAt, backup.lastFile, backup.lastSizeMb, backup.folder, backup.copyFolder, backup.keepDays, backup.logEveryMinutes, backup.lastRestoreTest, backup.lastRestoreResult, backup.lastRestoreDetail, security.tde.enabledAt, security.tde.certificateBackup, security.tde.certificateBackedUpAt.

0.42.0 (ADR 0059) – no new tables. Setup writes the patient gateway and site answers to core.Settings: gateway.mode (single/gateway), gateway.port, gateway.address (the gateway's IP), gateway.clientThumbprint (SHA-256 of the gateway's client certificate), gateway.clientCertExpires, gateway.serverCertExpires, patients.publicUrl (address patients' links start with), setup.size, setup.role.<server>, setup.activeDirectory, setup.offSiteAccess, setup.sites. Which tables exist depends on the licence (BrightPAS.Shared.ModuleTables): core, identity, patients, reporting and maintenance always; each module's schema only when licensed (or when it already exists).

## core.LicenceState

Single-row licence state: the installation's random id (part of its installation code), the installed signed licence, the latest online activation token, and the last time the system ran (to detect the clock being wound back).

Patient information: **No link**. Class `LicenceState` in [LicenceState.cs](../../src/Platform/BrightPAS.Core/Setup/LicenceState.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| InstallationId | uniqueidentifier | No link | Id of this installation; the licence is made for it. |
| LicenceText | nvarchar(max) | Yes | The signed licence. |
| LicenceInstalledAt | datetimeoffset | Yes | When the licence was installed. |
| LicenceInstalledBy | nvarchar(100) | Yes | User who installed the licence. |
| ActivationText | nvarchar(max) | Yes | The signed activation. |
| ActivationCheckedAt | datetimeoffset | Yes | When activation was last checked. |
| ActivationError | nvarchar(500) | Yes | Error from the last check. |
| LastKnownModules | nvarchar(500) | Yes | Comma-separated module ids from the last valid licence, so a later licence problem keeps their data viewable. |
| LastSeenAt | datetimeoffset | Yes | Latest time seen, to notice a clock wound back. |

**Rules and history.** (single row, Id = 1).

## core.Locations

A bookable or trackable place: theatre, procedure room, PACU bay, etc.

Patient information: **No link**. Class `Location` in [OrganisationModel.cs](../../src/Platform/BrightPAS.Core/Organisation/OrganisationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key |
| FacilityId | uniqueidentifier | No link | FK → Facilities → core.Facilities. |
| Code | nvarchar(20) | No link | Short unique code within the site, e.g. TH1. |
| Name | nvarchar(200) | No link | Display name |
| Type | nvarchar(30) | No link | Theatre, ProcedureRoom, PacuBay, Stage2Recovery, ConsultRoom, CssdZone, Office Values: Theatre, ProcedureRoom, PacuBay, Stage2Recovery, ConsultRoom, CssdZone, Office. |
| IsActive | bit | No link | Inactive locations (e.g. a future Theatre 2) exist in configuration but cannot be booked. |
| SortOrder | int | No link | Display order |

- Unique: FacilityId, Code

## core.ModuleSetup

Records that a licensed module has been through its guided set-up (see ADR 0014). A licensed module without a row here shows as "Needs set-up" and is hidden from non-administrators' menus.

Patient information: **No link**. Class `ModuleSetupState` in [ModuleSetupState.cs](../../src/Platform/BrightPAS.Core/Setup/ModuleSetupState.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **ModuleId** (key) | nvarchar(40) | No link | PK, e.g. `referrals`. |
| SetUpAt | datetimeoffset | No link | When the guided set-up was finished. |
| SetUpBy | nvarchar(100) | No link | User who finished the set-up. |
| SkippedChecks | nvarchar(1000) | Yes | Checks that were not complete but accepted by the administrator (optional steps skipped). |

**Rules and history.** One row per module that has completed its guided set-up (ADR 0014). ModuleId (PK, e.g. `referrals`), SetUpAt, SetUpBy, SkippedChecks (optional steps not done at the time). No row = "Needs set-up".

## core.Organisations

Top of the hierarchy: the legal organisation (e.g. Tasman Day Surgery).

Patient information: **No link**. Class `Organisation` in [OrganisationModel.cs](../../src/Platform/BrightPAS.Core/Organisation/OrganisationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key |
| Name | nvarchar(200) | No link | Legal organisation name |
| HpiOrganisationId | nvarchar(20) | Yes | HPI organisation identifier, when registered. |

## core.PrivacyRequests

0.50.0 (ADR 0067): a request from a patient (or their representative) under privacy law – a copy of their information, a correction, deletion, restriction or a complaint. Kept so the Privacy Officer can answer on time and show it later.

Patient information: **Yes**. Class `PrivacyRequest` in [PrivacyRequests.cs](../../src/Platform/BrightPAS.Core/Privacy/PrivacyRequests.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(20) | No link | Access/Correction/Deletion/Restriction/Complaint/Other. |
| PatientId | uniqueidentifier | Yes | Optional, patients.Patients.Id – no FK. |
| RequestedBy | nvarchar(200) | No link | Who asked (the patient, or e.g. "Mary Smith (daughter, enduring power of attorney)"). |
| Details | nvarchar(2000) | No link | More detail. |
| ReceivedOn | date | No link | Date it was received. |
| DueOn | date | No link | By country: NZ 20 working days, AU/US 30 days, UK one month. |
| ExtendedTo | date | Yes | New due date after an extension. |
| ExtensionReason | nvarchar(500) | Yes | Why more time is needed. |
| Status | nvarchar(20) | No link | Open/Extended/Completed/Refused/Withdrawn. |
| Outcome | nvarchar(2000) | Yes | What the result was. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| ClosedAt | datetimeoffset | Yes | When it was closed. |
| ClosedBy | nvarchar(100) | Yes | User who closed it. |

- Index: PatientId
- Index: Status, DueOn

**Rules and history.** (0.50.0). ADR 0067. Id, Kind (Access/Correction/Deletion/Restriction/Complaint/Other), PatientId (optional, patients.Patients.Id – no FK), RequestedBy (who asked and on what authority), Details, ReceivedOn, DueOn (by country: NZ 20 working days, AU/US 30 days, UK one month), ExtendedTo, ExtensionReason, Status (Open/Extended/Completed/Refused/Withdrawn), Outcome, CreatedAt/By, ClosedAt/By. **Restricted:** may name the patient's representative.

## core.Procedures

An entry in the procedure catalogue: picked when booking or waitlisting instead of typing.

Patient information: **No link**. Class `ProcedureItem` in [ReferenceData.cs](../../src/Platform/BrightPAS.Core/Organisation/ReferenceData.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| Service | nvarchar(20) | No link | Surgical or Endoscopy. |
| DefaultMinutes | int | No link | Usual length in minutes. |
| DefaultAnaesthetic | nvarchar(20) | No link | General, Sedation, Regional, Local or None. |
| SideRequired | bit | No link | When true, a side (left/right/bilateral) must be chosen at booking. |
| FeeCode | nvarchar(20) | Yes | Optional fee schedule code (Estimates & invoices). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

**Rules and history.** Code (unique), Name, Service (Surgical/Endoscopy), DefaultMinutes, DefaultAnaesthetic, SideRequired, FeeCode, IsActive.

## core.RecoveryEvents

One line in a recovery's log: a system went down, is being restored, is back, or a note.

Patient information: **No link**. Class `RecoveryEvent` in [ResilienceModel.cs](../../src/Platform/BrightPAS.Core/Resilience/ResilienceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | bigint | No link | Primary key. |
| IncidentId | uniqueidentifier | No link | Link to core.RecoveryIncidents. |
| SystemId | uniqueidentifier | Yes | The system it is about. |
| At | datetimeoffset | No link | When it happened. |
| Kind | nvarchar(12) | No link | Which kind it is; see the values. |
| By | nvarchar(100) | No link | User who did it. |
| Note | nvarchar(1000) | Yes | Free-text note. |

- Index: IncidentId, At

**Rules and history.** IncidentId, SystemId, At, Kind Started/Down/Restoring/Restored/Up/Note/Ended, By, Note

## core.RecoveryIncidents

A recovery (or rehearsal): when it started, whether recovery mode is on, when it ended.

Patient information: **No link**. Class `RecoveryIncident` in [ResilienceModel.cs](../../src/Platform/BrightPAS.Core/Resilience/ResilienceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(12) | No link | Reference number shown to users. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| Kind | nvarchar(20) | No link | Outage, Cyber attack, Rehearsal. |
| IsRehearsal | bit | No link | True for a practice, false for a real outage. |
| StartedAt | datetimeoffset | No link | When it started. |
| StartedBy | nvarchar(100) | No link | User who started it. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |
| Summary | nvarchar(2000) | Yes | What happened. |

- Index: StartedAt
- Unique: Number

**Rules and history.** Number RC000001 unique, Title, Kind Outage/Cyber attack/Rehearsal, IsRehearsal, StartedAt/By, EndedAt/By, Summary

## core.RecoverySystems

0.85.0 (ADR 0102): one system in the business's chosen recovery order – a BrightPAS area (its screens) or an outside system (lab, PACS, Health NZ, email…). After a hack or outage systems come back in this order: tier 1 first.

Patient information: **No link**. Class `RecoverySystem` in [ResilienceModel.cs](../../src/Platform/BrightPAS.Core/Resilience/ResilienceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(10) | No link | "area" = part of BrightPAS (has route prefixes), "outside" = another system the hospital relies on. |
| Name | nvarchar(120) | No link | Name shown on screen. |
| Tier | int | No link | 1 = critical (needed within hours), 2 = important, 3 = can wait. |
| Order | int | No link | Position in the list, lowest first. |
| RtoMinutes | int | No link | Recovery time objective: how long the business can manage without it. |
| RpoMinutes | int | No link | Recovery point objective: how much recent data the business can afford to re-enter. |
| Owner | nvarchar(120) | Yes | Person responsible for the system. |
| Fallback | nvarchar(1000) | Yes | What staff do by hand until it is back (paper forms, phone the lab…). |
| Routes | nvarchar(1000) | Yes | For BrightPAS areas: the API addresses this area uses, comma separated (e.g. /api/theatre,/api/endoscopy). |
| Status | nvarchar(12) | No link | Up, Down, Restoring, Restored (checked by a person). |
| StatusAt | datetimeoffset | Yes | When the status last changed. |
| StatusBy | nvarchar(100) | Yes | User who last changed the status. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: Order

**Rules and history.** Kind area/outside, Name, Tier 1–3, Order, RtoMinutes, RpoMinutes, Owner, Fallback, Routes – API addresses held back in recovery mode, Status Up/Down/Restoring/Restored, StatusAt/By, IsActive

## core.RestoreDrills

A disaster recovery drill: a backup restore, failover, Galactica Vault restore or training copy, timed against the targets.

Patient information: **No link**. Class `RestoreDrill` in [ResilienceModel.cs](../../src/Platform/BrightPAS.Core/Resilience/ResilienceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(40) | No link | Which kind it is; see the values. |
| StartedAt | datetimeoffset | No link | When it started. |
| Minutes | int | No link | How many minutes. |
| DataLossMinutes | int | No link | How much recent data would have been lost (minutes between the last backup and the "failure"). |
| Passed | bit | No link | True when the check was passed. |
| By | nvarchar(100) | No link | User who did it. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |

- Index: StartedAt

**Rules and history.** Kind, StartedAt, Minutes, DataLossMinutes, Passed, By, Notes

## core.ServerNodes

A web server seen recently (heartbeat every 30 seconds) – shown on System health.

Patient information: **No link**. Class `ServerNode` in [ClusterModel.cs](../../src/Platform/BrightPAS.Core/Cluster/ClusterModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Name** (key) | nvarchar(100) | No link | PK, server name or Cluster:NodeName. |
| Role | nvarchar(20) | No link | All/web. |
| Version | nvarchar(40) | No link | Version number, starting at 1. |
| StartedAt | datetimeoffset | No link | When it started. |
| LastSeenAt | datetimeoffset | No link | Heartbeat every 30 s; rows unseen for 7 days removed. |
| RunsBackground | bit | No link | True when this server runs the background jobs. |
| Draining | bit | No link | 0.85.0: taken out of the load balancer for an upgrade or repair – /health/ready answers 503 so no new users arrive. |

**Rules and history.** , core.ClusterLeases, core.SharedCache (0.49.0). ADR 0066. ServerNodes: Name (PK, server name or Cluster:NodeName), Role (all/web), Version, StartedAt, LastSeenAt (heartbeat every 30 s; rows unseen for 7 days removed), RunsBackground. ClusterLeases: Name (PK, "background"), Holder (server name), ExpiresAt (90 s, renewed every 30 s). SharedCache: Key (PK, e.g. oidc-signin:<state>), Value (varbinary, ≤ 8000; sign-in hand-off state – no patient data), ExpiresAt (minutes). Setting patients.mrnPrefix (hospital number prefix, default TDS).

## core.Settings

Administrator-controlled setting (key/value), changed in the app – not at install – and audited.

Patient information: **No link**. Class `SystemSetting` in [SystemSetting.cs](../../src/Platform/BrightPAS.Core/Setup/SystemSetting.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(60) | No link | PK, e.g. export.protection, export.minPasswordLength, documents.maxUploadMegabytes, portal.linkDays; demonstration systems only (0.12.3): demo.state (requested/running/done/failed, set by Setup --demo-data), demo.detail (summary or error), demo.banner (true = DEMONSTRATION SYSTEM bar) |
| Value | nvarchar(500) | No link | Setting value |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** Galactica Vault (0.78.0). `vault.lastRun`, `vault.lastResult`, `vault.lastRows`, `vault.lastTables`, `vault.keyId` – written by Setup's nightly archive; shown on System health. The vault folder path is never stored in the database.

single sign-on, audit copy, data residency (0.48.0). 0.48.0 (ADR 0065) – no new tables. auth.oidc.enabled, auth.oidc.button, auth.oidc.issuer, auth.oidc.clientId, auth.oidc.clientSecret (**Restricted:** encrypted with the data protection key), auth.oidc.publicUrl, auth.oidc.trustMfa, auth.oidc.scopes; audit.forward.mode (off/file/syslog), audit.forward.folder, audit.forward.host, audit.forward.port, audit.forward.tls, audit.forward.lastSequence (last audit Sequence sent), audit.forward.lastSentAt, audit.forward.lastError; residency.strict (on/off, default off). Users signed in with single sign-on get an AspNetUserLogins row with provider "OIDC" and key "<issuer>|<sub>".

regional keys (0.44.0).

look and tips keys (0.38.0). On PostgreSQL (0.38.0 preview) every text column is citext and every DateTimeOffset is stored as UTC (timestamp with time zone); otherwise the tables are the same as on SQL Server.

**core.Settings** `hospitals.separate` = on/off (off).

## core.SetupState

Single-row table tracking installation state, including the one-time first-admin code.

Patient information: **No link**. Class `SetupState` in [SetupState.cs](../../src/Platform/BrightPAS.Core/Setup/SetupState.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Always 1 (check constraint) |
| BootstrapCodeHash | nvarchar(200) | Yes | PBKDF2-SHA256 hash of the one-time first-administrator code (code itself never stored) |
| BootstrapCodeCreatedAt | datetimeoffset | Yes | Code expires 7 days after this |
| BootstrapCodeUsedAt | datetimeoffset | Yes | Set when the first administrator completed MFA enrolment |
| InstalledVersion | nvarchar(50) | Yes | Platform version last installed by Setup |
| InstalledAt | datetimeoffset | Yes | When Setup last ran |

**Rules and history.** (single row, Id = 1). # Schema `identity`

Standard ASP.NET Core Identity tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`). Passwords are stored only as salted PBKDF2 hashes; authenticator keys and recovery codes are held in `AspNetUserTokens`. Permissions are role claims of type `pas:perm`.

## core.SharedCache

Short-lived shared state (sign-in hand-offs) so any server in a farm can finish what another started.

Patient information: **No link**. Class `SharedCacheEntry` in [ClusterModel.cs](../../src/Platform/BrightPAS.Core/Cluster/ClusterModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(200) | No link | Name of the setting. |
| Value | varbinary(8000) | No link | The value. |
| ExpiresAt | datetimeoffset | No link | When it stops being valid. |

- Index: ExpiresAt

## core.Sites

A physical site. Supports multi-site growth from day one.

Patient information: **No link**. Class `Site` in [OrganisationModel.cs](../../src/Platform/BrightPAS.Core/Organisation/OrganisationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key |
| OrganisationId | uniqueidentifier | No link | FK → Organisations → core.Organisations. |
| Name | nvarchar(200) | No link | Site name |
| HpiFacilityId | nvarchar(20) | Yes | HPI facility identifier, when registered. |
| AddressLine1 | nvarchar(150) | Yes | First line of the address. |
| AddressLine2 | nvarchar(150) | Yes | Second line of the address. |
| Suburb | nvarchar(100) | Yes | Suburb. |
| City | nvarchar(100) | Yes | City or town. |
| Postcode | nvarchar(10) | Yes | Postcode. |
| Phone | nvarchar(30) | Yes | Phone number. |
| Email | nvarchar(200) | Yes | The clinic letterhead and {Clinic…} placeholders. |
| IsActive | bit | No link | Inactive sites are hidden from booking |
| Code | nvarchar(12) | Yes | 0.68.0: short code shown on lists and badges, e.g. NSN or RCH. |
| TimeZone | nvarchar(64) | Yes | 0.68.0: this hospital's own time zone (IANA name); empty = the organisation's (Regional settings). |
| Currency | nvarchar(3) | Yes | 0.68.0: this hospital's own currency (ISO code); empty = the organisation's. |

- Index: OrganisationId

**Rules and history.** (0.8.0 additions). AddressLine1/2, Suburb, City, Postcode, Phone, Email – the clinic letterhead and {Clinic…} placeholders.

**core.Sites** gains Code (12, unique when set), TimeZone (IANA name, empty = organisation's), Currency (ISO code, empty = organisation's).

## core.StaffCredentials

0.86.0 (ADR 0103): a staff sign-in credential other than a password – a smart card (client certificate) or an ID badge (tap-and-go with a PIN, only on site and only after a full MFA sign-in that shift). Passkeys live in the identity schema.

Patient information: **No link**. Class `StaffCredential` in [AccessModel.cs](../../src/Platform/BrightPAS.Core/Access/AccessModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(10) | No link | "card" = smart card / client certificate, "badge" = ID badge (number read by the badge reader). |
| UserName | nvarchar(100) | No link | Sign-in name of the staff member. |
| ValueHash | nvarchar(64) | No link | SHA-256 (hex) of the certificate thumbprint or badge number – the raw value is never stored. |
| Hint | nvarchar(8) | No link | Last 4 characters, to tell cards apart on screen. |
| PinHash | nvarchar(200) | Yes | Badges: PIN hash (PBKDF2, as for passwords). |
| Label | nvarchar(100) | Yes | Label shown on screen. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| LastUsedAt | datetimeoffset | Yes | When it was last used. |
| FailedPins | int | No link | Wrong PIN tries since the last success. |

- Index: UserName
- Unique: Kind, ValueHash

## core.StaffSites

0.68.0 (ADR 0085): which hospitals a staff member works at. Staff with no rows work at every hospital.

Patient information: **No link**. Class `StaffSite` in [OrganisationModel.cs](../../src/Platform/BrightPAS.Core/Organisation/OrganisationModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| UserName | nvarchar(256) | No link | Sign-in name of the staff member. |
| SiteId | uniqueidentifier | No link | Core.Sites. → core.Sites. |
| IsHome | bit | No link | The hospital their lists open on. |

- Index: SiteId
- Unique: UserName, SiteId

**Rules and history.** **core.StaffSites:** UserName, SiteId (core.Sites), IsHome. Unique (UserName, SiteId). No rows = works at every hospital.

## core.Translations

Languages (0.43.0): a translation of one English screen text, entered or imported by the organisation (for example from a professional translator). These win over the machine drafts shipped with BrightPAS. The English text is the key.

Patient information: **No link**. Class `Translation` in [Translation.cs](../../src/Platform/BrightPAS.Core/Localisation/Translation.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Language** (key) | nvarchar(16) | No link | PK part, e.g. fr-FR, max 16. |
| **TextHash** (key) | nvarchar(64) | No link | SHA-256 of the English text (hex) – the English itself can be longer than an index allows. |
| Text | nvarchar(4000) | No link | The English text, max 4000. |
| Value | nvarchar(4000) | No link | The translation, max 4000. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** (0.43.0). The organisation's own translations of screen texts (ADR 0060), entered on Administration › Languages or uploaded from a translator's CSV; they win over the machine drafts built into the web app.
Columns: Language (PK part, e.g. fr-FR, max 16), TextHash (PK part, SHA-256 hex of the English text), Text (the English text, max 4000), Value (the translation, max 4000), UpdatedAt, UpdatedBy. No patient or staff information.
