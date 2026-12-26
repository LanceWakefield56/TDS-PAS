# Data Dictionary

Schema `core` (platform). Sensitivity: **P** = public/configuration, **I** = internal, **R** = restricted (patient-identifiable). An Excel version will be generated from the model as the system grows.

## core.Organisations
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| Id | uniqueidentifier | No | Primary key | P |
| Name | nvarchar(200) | No | Legal organisation name | P |
| HpiOrganisationId | nvarchar(20) | Yes | HPI organisation identifier (maps to FHIR Organization.identifier) | P |

## core.Sites
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| Id | uniqueidentifier | No | Primary key | P |
| OrganisationId | uniqueidentifier | No | FK → Organisations | P |
| Name | nvarchar(200) | No | Site name | P |
| HpiFacilityId | nvarchar(20) | Yes | HPI facility identifier (FHIR Location.identifier; NMDS facility code) | P |
| IsActive | bit | No | Inactive sites are hidden from booking | P |

## core.Facilities
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| Id | uniqueidentifier | No | Primary key | P |
| SiteId | uniqueidentifier | No | FK → Sites | P |
| Name | nvarchar(200) | No | Functional area name | P |
| Type | nvarchar(30) | No | SurgicalSuite, Endoscopy, Recovery, Cssd, Clinic, Administration | P |
| IsActive | bit | No | Active flag | P |

## core.Locations
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| Id | uniqueidentifier | No | Primary key | P |
| FacilityId | uniqueidentifier | No | FK → Facilities | P |
| Code | nvarchar(20) | No | Short code, unique within the facility (e.g. TH1); used as DICOM scheduled station / room | P |
| Name | nvarchar(200) | No | Display name | P |
| Type | nvarchar(30) | No | Theatre, ProcedureRoom, PacuBay, Stage2Recovery, ConsultRoom, CssdZone, Office | P |
| IsActive | bit | No | Inactive locations (e.g. future Theatre 2) cannot be booked | P |
| SortOrder | int | No | Display order | P |

## core.AuditEvents (SQL Server append-only LEDGER table)
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| Sequence | bigint | No | Primary key; gap-free, assigned by the application | I |
| OccurredAt | datetimeoffset | No | When the action happened (UTC offset stored) | I |
| UserId | nvarchar(100) | No | User who acted | I |
| Action | nvarchar(50) | No | View, Create, Update, Print, Export, BreakGlass, Login, … | I |
| EntityType | nvarchar(100) | No | Type of record acted on | I |
| EntityId | nvarchar(100) | No | Id of record acted on | I |
| PatientId | nvarchar(100) | Yes | Patient concerned (for patient access reports) | R |
| Reason | nvarchar(500) | Yes | Stated reason (mandatory for break-glass) | R |
| Workstation | nvarchar(100) | Yes | Device/workstation name | I |
| PreviousHash | nvarchar(64) | No | Hash of previous record (chain) | I |
| Hash | nvarchar(64) | No | SHA-256 of this record + previous hash | I |

Retention: at least 10 years. Records are never updated or deleted (enforced by the ledger table and application).

## core.KeyEscrow (0.41.0)
Sealed copy of the Data Protection key ring for recovery on a replacement server (ADR 0058). One row (Id = 1).
Columns: Id (PK, 1), PublicKey (recovery public key, PEM), Fingerprint (16 hex), SetUpAt, SetUpBy, Sealed (JSON envelope: RSA-OAEP-SHA256-wrapped AES-256-GCM key + ciphertext of the key ring XML; null until keys exist), SealedAt, KeyIds (comma-separated key ids sealed), KeyCount. The recovery private key and passphrase are never stored.
Setup writes backup and encryption results to core.Settings: backup.lastFull, backup.lastLog, backup.lastResult, backup.lastError, backup.lastFailedAt, backup.lastFile, backup.lastSizeMb, backup.folder, backup.copyFolder, backup.keepDays, backup.logEveryMinutes, backup.lastRestoreTest, backup.lastRestoreResult, backup.lastRestoreDetail, security.tde.enabledAt, security.tde.certificateBackup, security.tde.certificateBackedUpAt.

0.42.0 (ADR 0059) – no new tables. Setup writes the patient gateway and site answers to core.Settings: gateway.mode (single/gateway), gateway.port, gateway.address (the gateway's IP), gateway.clientThumbprint (SHA-256 of the gateway's client certificate), gateway.clientCertExpires, gateway.serverCertExpires, patients.publicUrl (address patients' links start with), setup.size, setup.role.<server>, setup.activeDirectory, setup.offSiteAccess, setup.sites. Which tables exist depends on the licence (BrightPAS.Shared.ModuleTables): core, identity, patients, reporting and maintenance always; each module's schema only when licensed (or when it already exists).

## core.Translations (0.43.0)
The organisation's own translations of screen texts (ADR 0060), entered on Administration › Languages or uploaded from a translator's CSV; they win over the machine drafts built into the web app.
Columns: Language (PK part, e.g. fr-FR, max 16), TextHash (PK part, SHA-256 hex of the English text), Text (the English text, max 4000), Value (the translation, max 4000), UpdatedAt, UpdatedBy. No patient or staff information.

## core.FhirClients, core.FhirTokens, core.FhirJtis (0.47.0)
Systems allowed to read through the FHIR API (ADR 0064). FhirClients: Id, Name, ClientId (unique, sent by the system), SecretHash (SHA-256, only for secret clients), PublicKeyPem (private_key_jwt), Scopes (space-separated, e.g. system/Patient.read), IsActive, CreatedAt/By, LastUsedAt. FhirTokens: TokenHash (PK, SHA-256), ClientId, Scopes, ExpiresAt (one hour; removed a day later). FhirJtis: Id (client id + JWT jti, PK), ExpiresAt – stops a signed assertion being used twice. Setting fhir.enabled = on/off (default off). **Restricted:** secrets are stored only as hashes.

## core.PrivacyRequests (0.50.0)
ADR 0067. Id, Kind (Access/Correction/Deletion/Restriction/Complaint/Other), PatientId (optional, patients.Patients.Id – no FK), RequestedBy (who asked and on what authority), Details, ReceivedOn, DueOn (by country: NZ 20 working days, AU/US 30 days, UK one month), ExtendedTo, ExtensionReason, Status (Open/Extended/Completed/Refused/Withdrawn), Outcome, CreatedAt/By, ClosedAt/By. **Restricted:** may name the patient's representative.

## core.ServerNodes, core.ClusterLeases, core.SharedCache (0.49.0)
ADR 0066. ServerNodes: Name (PK, server name or Cluster:NodeName), Role (all/web), Version, StartedAt, LastSeenAt (heartbeat every 30 s; rows unseen for 7 days removed), RunsBackground. ClusterLeases: Name (PK, "background"), Holder (server name), ExpiresAt (90 s, renewed every 30 s). SharedCache: Key (PK, e.g. oidc-signin:<state>), Value (varbinary, ≤ 8000; sign-in hand-off state – no patient data), ExpiresAt (minutes). Setting patients.mrnPrefix (hospital number prefix, default TDS).

## aw – Security awareness (0.79.0)
ADR 0096. Completions (UserName, LessonKey, Score, Total, Passed, At); Campaigns (Name, Template, Audience, Status Draft/Sent/Closed, CreatedBy/At, SentAt) and Targets (CampaignId, UserName, Email, Token – the practice link, Code PR-XXXXXX, SentAt, OpenedAt, ReportedAt); Reports (Kind, Details, PracticeCode, IsPractice, ReportedBy, At, Status, Outcome, CheckedBy, TicketNumber); Alerts (UserName, Kind, Detail, Count, At, Status, ClosedBy, Note); Settings (one row: RefreshMonths, AlertsOn, ViewsPerHour, ExportsPerHour, FailedSignInsPerHour, LastScan).

## lms – Training (0.79.0)
Courses (Code unique, Title, Summary, Body, QuestionsJson, Roles comma list – blank = everyone, RefreshMonths – 0 = once, Active, UpdatedBy/At); Completions (CourseId, UserName, Score, Total, Passed, At). 0.80.0 (ADR 0097): TutorialRuns (UserName, TutorialKey, Mode Watch/Guided/Practice/Test, StepsDone, StepsTotal, Completed, AttemptId, At); AbilityAttempts (UserName, DisplayName, TestKey, TestTitle, StartedAt, FinishedAt, QuizScore/Total, TasksDone/Total, Percent, Passed, CertificateNo CERT-000001 unique, ValidUntil); Settings (one row: RetakeWaitHours, CertificateMonths, UpdatedBy/At). Tutorials and tests themselves are defined in code (TrainingSuite.cs).

## std – Research studies (0.88.0)
ADR 0105 (licence studies). Studies (Number ST00001 unique, ShortTitle, Title, Registry None/Anzctr/ClinicalTrialsGov/EuCtr/Isrctn/Other, RegistryId, Kind Interventional/Observational/Registry/Tissue/Other, Phase, Sponsor, PrincipalInvestigator, CoordinatorContact, Status SettingUp/Recruiting/Paused/ClosedToRecruitment/FollowUp/Completed/Stopped, TargetRecruits, ConsentVersion, MinAge, MaxAge, Sex Any/Female/Male, ProcedureContains, Exclusions, MaoriData, CareStatement, DataGovernanceGroup, BannerNote, CreatedAt/By, UpdatedAt/By); Approvals (StudyId, Kind Ethics/Locality/MaoriConsultation/Amendment/ProgressReport/Other, Committee, Reference, Version, SubmittedOn, DecidedOn, ExpiresOn, Status Pending/Approved/Declined/Withdrawn, Notes, RecordedAt/By); Participants (StudyId+PatientId unique, StudyNumber unique ST00001-001, Status Screening/Enrolled/ScreenFailed/Withdrawn/Completed, Arm, ConsentVersion, ConsentedOn, Method Written/Electronic/VerbalWitnessed/Proxy, ConsentTakenBy, FutureContact, SamplesForFutureUse, EnrolledOn, EndedOn, Scope NoMoreVisits/NoMoreData/RemoveAll, EndReason, UpdatedAt/By); ContactPreferences (PatientId key, Happy, Note, RecordedAt/By); Publications (StudyId, Title, Journal, Year, Doi, MaoriAcknowledged, SharedWithParticipants, SharedWithCommunity, Notes, RecordedAt/By); Settings; Counter.

## stv – Study visits (0.88.0)
ADR 0105 (licence studyvisits, needs studies). Schedule (StudyId, Name, Day after enrolment, WindowBefore, WindowAfter); ScheduleItems (ScheduleVisitId, Item, PaidBy Sponsor/Hospital, Price); Visits (StudyId, ParticipantId, PatientId, ScheduleVisitId, Name, Due, WindowFrom, WindowTo, Status Due/Done/Missed/Cancelled, DoneOn, DoneBy, Notes); VisitItems (VisitId, Item, PaidBy, Price, Done – copied from the schedule).

## age – Aged care (0.91.0)
ADR 0108 (licence agedcare). No interRAI questions, codes or scoring are held. Residents (Number AC00001, PatientId, Room, Level RestHome/Hospital/Dementia/Psychogeriatric/ShortStay, Funding, NascReference, AdmittedOn, AgreementSignedOn, Doctor, Attorney, AttorneyActive, Status Current/Left, LeftOn, LeftReason, ChangeOn, ChangeNote – a change in condition waiting for an assessment); LevelChanges (ResidentId, From, To, On, NascReference, Reason); Assessments (ResidentId, Kind – instrument name only, Reason, AssessedOn, Assessor, Reference in the licensed system, Summary, Imported); AssessmentResults (AssessmentId, Name, Score, Flagged – as reported by the licensed system); CarePlans (ResidentId, Version, Kind Initial/LongTerm, Status Draft/Active/Replaced, AssessmentId, AboutMe, FamilyInvolved, SignedOn/By, ReviewDue); CarePlanItems (PlanId, Order, Need, Goal, Support, FromResult); PlanReviews (PlanId, On, Outcome, FamilyInvolved, NextDue); Settings (firstDays, routineMonths, changeDays, planDays, planReviewMonths, preAdmissionMonths, warnDays); Counter.

## reh – Rehabilitation (0.91.0)
ADR 0108 (licence rehab). Episodes (Number, PatientId, Setting Inpatient/DayProgramme/Community, Condition, Diagnosis, OnsetOn, ReferredOn, StartedOn, PlannedEnd, LeadClinician, Funder, FunderReference, LivedBefore, WeeklyMinutes – 0 = no target, Status Active/Ended, EndedOn, WentTo, EndSummary); Goals (EpisodeId, Area, OwnWords, Goal, TargetOn, Lead, Importance 0–3, Difficulty 0–3, Baseline, Current −2 to +2, ScoredOn, Stopped, StopReason); GoalScores (GoalId, On, Score, Note, ScoredBy); Sessions (EpisodeId, On, Discipline, Minutes, Outcome, Note); Measures (EpisodeId, Kind – FIM as totals only, Point Start/Progress/End, On, Value, Assessor); Meetings (EpisodeId, On, WithFamily, Present, Notes, NextOn); Settings; Counter.

## accr – Accreditation (0.92.0)
ADR 0109 (licence accreditation, needs quality). Clause numbers and our own short descriptions only; never the wording of a standard. Clauses sort by Order, which is worked out again whenever clauses are added. Evidence.PolicyId points to quality.Policies (always the current version; the foreign key is in 90-reporting.sql). Files.Content is encrypted and its Sha256 is checked on opening. The state of a clause (ready, needs attention, gap) is not stored: GapRules works it out each time, because it changes with the date.

## tsaf – Trial adverse events (0.89.0)
ADR 0106 (licence trialsafety, needs studies). Events (Number AE00001, StudyId, ParticipantId, PatientId, Term, Description, Onset, AwareAt, Severity Mild/Moderate/Severe/LifeThreatening/Death, Serious, SeriousReason, Causality NotRelated/Unlikely/Possible/Probable/Definite, Expected, Outcome Ongoing/Recovered/RecoveredWithSequelae/Fatal/Unknown, ResolvedOn, ActionTaken, Regulator Medsafe/Tga/Mhra/Fda/Ema, RecordedAt, RecordedBy); Reports (EventId, To Sponsor/Regulator/Ethics, FollowUp, SentAt, Reference, SentBy, Method – 0.90 how it was sent, Recipient – 0.90 address); Counter. 0.90.0 (ADR 0107, migration Cioms090): Events gain the CIOMS I details SuspectDrug, Dose, Route, Indication, TherapyFrom, TherapyTo, Dechallenge/Rechallenge Unknown/Yes/No/NotApplicable, Concomitant, History.

## tmed – Trial medicines (0.89.0)
ADR 0106 (licence trialmeds, needs studies). Kits (StudyId, KitNumber unique per study, BlindedLabel, Treatment – hidden, shown only by unblinding, Lot, Expiry, Units, Location, Status InStock/Quarantined/Dispensed/Returned/Destroyed/Expired, ParticipantId, PatientId, DispensedAt/By, UnitsReturned, ReturnedAt, Note, ReceivedAt/By); Excursions (StudyId, Location, From, To, MaxTemp, KitsQuarantined, SponsorDecision, RecordedBy); Unblindings (KitId, ParticipantId, Reason, At, By).

## bio – Samples and biobank (0.89.0)
ADR 0106 (licence biobank, needs studies). Samples (Barcode unique, StudyId, ParticipantId, PatientId, Kind Blood/Serum/Plasma/Tissue/Stool/Urine/Dna/Other, Volume, Unit, CollectedAt/By, FutureUse, Freezer, Rack, Box, Position – one sample per position, Status Stored/Out/Used/Shipped/Destroyed/ToDestroy); Moves (SampleId, To, Where, Note, At, By).

## rfin – Research finance (0.89.0)
ADR 0106 (licence researchfinance, needs studies and studyvisits). Budget (StudyId, Item, Kind PerParticipant/PerVisit/Fixed/Overhead, Amount, Quantity, Funder – blank = sponsor); Invoices (Number RI00001, StudyId, From, To, Total, Status Draft/Sent/Paid/Cancelled, CreatedAt/By, PaidOn); InvoiceLines (InvoiceId, VisitItemId – stv.VisitItems, billed once, StudyNumber, Visit, Item, DoneOn, Amount); Counter.

## rdat – Research data (0.89.0)
ADR 0106 (licence researchdata, needs studies). Monitors (StudyId, UserName – a Research monitor user, Organisation, Until, Revoked, GrantedAt/By); Projects (Title, Purpose, EthicsReference, StudyId, Researcher, Status Requested/Approved/Declined/Closed, Until, DecidedBy/At, Queries, RequestedAt). Export files (REDCap, ODM, OMOP) are made on request and not stored.

## patients – Print locations (0.87.0)
ADR 0104 (base system). patients.PrintLocations (Code unique, up to 20 – picked in the top bar or sent as X-BrightPAS-Location; Name; IpRanges – comma-separated CIDR or single addresses, empty = picked by hand only; WristbandPrinterId, LabelPrinterId – patients.Printers, null = default; DocumentPrinter – Windows/Citrix printer name shown to staff; IsActive; UpdatedAt/By). Audit: Setup admin changes are written as user "setup-admin" (actions UserUnlocked, UserMfaReset, UserDeactivated, UserReactivated, SettingChanged). Settings files, not in the database: Hosting:Customer, Hosting:ProxyNetworks, Hosting:PlainHealthProbes, DataProtection:CertificatePath (+ BRIGHTPAS_DP_CERT_PASSWORD).

## core/identity – Security and access (0.86.0)
ADR 0103 (base system). identity.AspNetUserPasskeys (CredentialId PK varbinary(1024), UserId, Data – JSON public key, sign count, name, created; ASP.NET Identity schema v3) and AspNetUsers.LastFullSignInAt (last password+code, passkey, smart card or Microsoft 365 sign-in; a badge tap needs one within the shift). core.StaffCredentials (Kind card/badge, UserName, ValueHash – SHA-256 of thumbprint or badge number, Hint – last 4, PinHash – PBKDF2, Label, IsActive, CreatedAt/By, LastUsedAt, FailedPins; unique Kind+ValueHash); core.AccessReviews (Number AR000001 unique, Name, Scope all/privileged, StartedAt/By, DueDate, Status Open/Closed, ClosedAt/By); core.AccessReviewItems (ReviewId, UserName, DisplayName, Roles, LastSignInAt, Privileged, Reviewer, Decision Keep/RemoveRoles/Deactivate, RemoveRoles, Note, DecidedBy/At, Applied). Settings: security.passkeys, security.smartcard, security.cardRevocationCheck, security.badge, security.badgeShiftHours, security.autoLockDays, security.keyRotationDays, security.keysRotatedAt, scim.on, scim.tokenHash (SHA-256), scim.startRole.

## core – Resilience (0.85.0)
ADR 0102 (base system, schema core). RecoverySystems (Kind area/outside, Name, Tier 1–3, Order, RtoMinutes, RpoMinutes, Owner, Fallback, Routes – API addresses held back in recovery mode, Status Up/Down/Restoring/Restored, StatusAt/By, IsActive); RecoveryIncidents (Number RC000001 unique, Title, Kind Outage/Cyber attack/Rehearsal, IsRehearsal, StartedAt/By, EndedAt/By, Summary); RecoveryEvents (IncidentId, SystemId, At, Kind Started/Down/Restoring/Restored/Up/Note/Ended, By, Note); RestoreDrills (Kind, StartedAt, Minutes, DataLossMinutes, Passed, By, Notes); AlertRules (Name, Metric, Op > or <, Threshold, Severity Warning/Critical, IsActive, FiringSince, LastValue, CheckedAt); ServerNodes.Draining. Settings: resilience.recoveryMode, resilience.drillEveryDays, metrics.tokenHash (SHA-256), training.copy (set only in a training copy).

## mrec – Medicines reconciliation (0.84.0)
ADR 0101. HomeMeds (PatientId, Medicine, Dose, Route, Frequency, Source Patient/Whanau/GeneralPractice/Pharmacy/NationalRecord/Other, LastTaken, Notes, IsActive, RecordedAt/By); Reconciliations (PatientId, Stage Admission/Discharge, SourcesChecked, Notes, CompletedAt/By); Items (ReconciliationId, HomeMedId, Medicine, Dose, Decision Continue/Change/Withhold/Stop/New, Reason).

## sg – Safeguarding (0.84.0)
ADR 0101. Screenings (PatientId, Kind FamilyViolence/ChildProtection, Asked, NotAsked NotAlone/Declined/TooUnwell/NeedsInterpreter/Other, Disclosed, Risk None/Low/Medium/High, Actions, NotesCipher – encrypted, At, By); Restraints (Number RS000001, PatientId, Kind Physical/Mechanical/Environmental/Seclusion, Ward, Reason, LessRestrictiveTried, AuthorisedBy, StartedAt/By, EndedAt, EndNote, Injury, DebriefAt/By, Debrief); Checks (EventId, At, By, Breathing, Circulation, Comfort, Note); Settings (minAge, rescreenMonths, checkMinutes); Counter.

## cph – Clinical photos (0.84.0)
ADR 0101. Wounds (PatientId, Kind Wound/PressureInjury/SurgicalSite/Skin/Burn/Other, Site, Stage, FoundOn, HealedOn, CreatedAt/By); Photos (PatientId, WoundId, Kind, BodySite, ContentType, Cipher – encrypted, metadata removed, Sha256, Bytes, Consent Verbal/Written/BestInterests, LengthMm, WidthMm, DepthMm, Note, TakenAt/By, Withdrawn, WithdrawnReason/By).

## tu – Theatre utilisation (0.84.0)
ADR 0101. Delays (SessionId, BookingId, Minutes, Reason PatientNotReady/SurgeonLate/AnaesthetistLate/EquipmentOrTrays/BedOrWard/Staffing/PreviousCaseOverran/Other, Note, At, By); Settings (targetPercent, turnaroundMinutes, lateGraceMinutes). Utilisation itself is worked out from theatre.Bookings TheatreIn/TheatreOut.

## aia – AI assistant (0.83.0)
ADR 0100. Requests (Number AI000001, PatientId, Kind Summary/Question/DraftNote/DraftOrders, Question, Answer, Sources – "n|kind|date|text" lines, Unsupported, Engine, Mode BuiltIn/OnSite/Cloud, DeIdentified, Status Draft/Accepted/Rejected, FinalText, Feedback, At, By, DecidedAt/By); Settings (mode, url, model, key – encrypted, privacy, kind.*); Counter.

## pump – Smart pumps (0.83.0)
ADR 0100. Library (Drug, CareArea, Concentration per mL, ConcentrationText, Unit MlPerHour/McgPerKgPerMin/MgPerHour/UnitsPerHour/McgPerMin/MgPerKgPerHour, SoftMin, SoftMax, HardMin, HardMax, IsActive, UpdatedAt/By); Pumps (Serial, Model, Ward, Bed, IsActive, LastSeenAt); Orders (Number PO000001, PatientId, DrugId, Drug, ConcentrationText, Dose, Unit, WeightKg, RateMlPerHour, VolumeMl, Ward, PumpSerial, Status Ordered/Sent/Running/Paused/Stopped/Completed/Cancelled, LimitWarning, OverrideReason, CheckedBy, VolumeInfused, OrderedAt/By, SentAt, EndedAt); Events (OrderId, PumpSerial, At, Kind, Rate, VolumeInfused, Message, Mismatch); Counter.

## alm – Alarm routing (0.83.0)
ADR 0100. Rules (Name, Source NurseCall/Pump/Monitor/Bed/Other, TypeContains, Ward, Priority High/Medium/Low, First, Second, Third – role or user:name, EscalateAfterSeconds, IsActive, UpdatedAt); Alarms (Number AL000001, Source, Type, Ward, Bed, PatientId, Device, Message, Priority, RuleId, Level, SentTo, Status Sent/Acknowledged/Escalated/Cleared/NoRoute, RaisedAt, LevelAt, AckAt/By, ClearedAt/By); Deliveries (AlarmId, Level, To, At); Counter.

## adc – Dispensing cabinets (0.83.0)
ADR 0100. Cabinets (Name, Ward, Vendor Omnicell/Pyxis/Swisslog/Other, IsRobot, IsActive, LastFileAt); Pockets (CabinetId, Pocket, Medicine, Controlled, Par, Stock, UpdatedAt); Transactions (CabinetId, PocketId, Action Remove/Return/Waste/Refill/Count, Quantity, PatientId, Override, OverrideReason, Witness, Counted, Expected, ExternalRef, At, By, Reviewed, ReviewedBy, ReviewNote).

## elig – Funding eligibility (0.82.0)
ADR 0099. Checks (PatientId, Basis, Outcome Eligible/NotEligible/Unsure, DocumentNumber, VisaExpires, CheckedOn, ValidUntil, Notes, At, By); Accounts (Number NR000001, PatientId, Country, Insurer, PolicyNumber, InsurerContact, GuaranteeRef, Estimate, Deposit, DepositPaid, Invoiced, Paid, Status, AccCovered, Notes, CreatedAt, UpdatedAt/By); Counter.

## eq – Equity (0.82.0)
ADR 0099. Whanau (PatientId, Name, Role, Phone, Email, Iwi, IsPrimary – one per patient, Notes, IsActive, UpdatedAt); Iwi (PatientId, Iwi, Hapu, Marae, Order – up to 5); EthnicityReviews (PatientId, SelfIdentified, ReviewedOn, By).

## aub – Australian billing (0.82.0)
ADR 0099. PlItems (BillingCode, Name, Sponsor, Benefit, IsDemo, IsActive); PlUses (PatientId, ItemId, UsedOn, Quantity, Serial, Surgeon, Benefit, ClaimRef); TerminalClaims (Number HC000001, PatientId, Terminal Hicaps/Tyro/Easyclaim, Fund, MemberNumber, MemberRef, Items, Fee, Benefit, Gap, Status Pending/Approved/Declined/Cancelled, ResponseCode/Text, TerminalRef, At, AnsweredAt); PbsDispenses (PatientId, Medicine, Quantity, Repeats, Concessional, SafetyNet, Dpmq, PatientCharge, Government, DispensedOn); Settings (pbs.general, pbs.concessional, pbs.safetynet.*); Counter.

## wa – Ward audits (0.82.0)
ADR 0099. Runs (Number WA000001, Template handhygiene/chart/environment, Ward, StartedAt, FinishedAt, Score, Possible, Auditor, Notes); Responses (RunId, Question, Answer Yes/No/NotApplicable, Comment); HandHygiene (RunId, Moment 1–5, Role, Action Rub/Wash/Missed, Gloves); Actions (RunId, Text, Owner, DueOn, DoneAt/By); Counter.

## vis – Visitors (0.82.0)
ADR 0099. Rules (Ward, OpenFrom, OpenTo, MaxPerPatient, MaxOnWard, OutbreakMaxPerPatient, OutbreakOn, Screening, Note, UpdatedAt); Visits (Ward, PatientId, VisitorName, Phone, Relationship, In, Out, Screened, Allowed, RefusedReason, OutsideHours, By).

## sh – Staff health (0.82.0)
ADR 0099. Vaccinations (StaffKey, Vaccine, Dose, GivenOn, Immune, Declined, DeclineReason, Evidence, NextDueOn, At, By); Exposures (Number EX000001, StaffKey, StaffName, HappenedAt, Kind, Location, Description, SourcePatientId, SourceKnown, FirstAidDone, AccClaim, Closed, At); ExposureFollowUps (ExposureId, Step, DueOn, DoneOn, Result); FitTests (StaffKey, Mask, Size, Result Pass/Fail, FitFactor, TestedOn, DueOn); Counter. Role "Occupational health" (staffhealth.manage).

## esg – E-signature (0.81.0)
ADR 0098. Requests (Number ES000001, PatientId, DocumentId, Title, Status Waiting/Signed/Cancelled, SignedDocumentId, CreatedAt/By, CompletedAt, CancelReason); Signers (RequestId, Order, Name, Role Patient/Staff/Witness/Interpreter/Guardian, Via InPerson/Portal, TokenHash, TokenExpiresAt – 14 days, SignedAt, TypedName, Workstation, RecordedBy, FailedAttempts, LockedUntil).

## cc – Contact centre (0.81.0)
ADR 0098. Calls (Number, Direction, PatientId, CallerName, Phone, Reason Booking/Results/Billing/Clinical/Prescription/Complaint/General, Notes, Outcome, Status Open/CallBack/Done, CallBackBy, AssignedTo, Seconds, At, TakenBy, ClosedAt/By); Chats (PatientId, StartedBy, Topic, Status Waiting/Open/Closed, AssignedTo, StartedAt, LastAt, ClosedAt); ChatMessages (ThreadId, FromPatient, By, Text, At); Campaigns (Name, Channel Sms/Email, Message, Audience, Status Draft/Sent, Targets, Sent, Skipped, CreatedAt/By, SentAt/By); CampaignTargets (CampaignId, PatientId, To, Status, At).

## prx – Proxy portal access (0.81.0)
ADR 0098. Grants (PatientId, Name, Relationship, Mobile, Email, Authority PatientConsent/Parent/EnduringPowerOfAttorney/WelfareGuardian/Other, Evidence, Scopes – appointments,results,messages,forms,billing,documents, ExpiresOn – at most 12 months, TokenHash, FailedAttempts, LockedUntil, LastUsedAt, Uses, Status Active/Revoked, CreatedAt/By, RevokedAt/By, RevokeReason).

## mc – Medical certificates (0.81.0)
ADR 0098. Certificates (Number, PatientId, Kind UnfitForWork/LightDuties/FitToReturn/UnfitForStudy/CarersLeave/FitToFly, From, To, Reason, ShowReason, Restrictions, CaringFor, ClinicianName, Registration, SharedToPortal, IssuedAt/By, VoidedAt/By, VoidReason).

## rr – Record requests (0.81.0)
ADR 0098. Requests (Number, PatientId, RequesterType Lawyer/Police/Insurer/Acc/Coroner/OtherProvider/Employer/Other, RequesterName, Organisation, Contact, Authority PatientConsent/Warrant/Statutory/CourtOrder/Other, AuthorityRef, Scope, ReceivedOn, DueOn, Status Received/Checking/AwaitingFee/Ready/Released/Refused/Withdrawn, Fee, FeePaid, PaidOn, RefusalReason, ReleasedAt/By, CreatedAt/By, CheckedBy); Items (RequestId, DocumentId, Title, Include, WithholdPages, WithholdReason).

## lreq – Lab requests (0.80.0)
ADR 0097. Destinations (Code, Name, Kind Print/Hl7File/OwnLab, Folder, ReceivingApp, ReceivingFacility, IsActive); Sheets (Code, Name, DestinationId, ItemsJson – section/code/name/tube per test, ImportedFrom, IsActive, UpdatedBy/At); Requests (Number RQ000001 – also the barcode and HL7 placer number, PatientId, DestinationId, SheetId, TestsJson, Priority, Fasting, Funding Public/Private/Acc/Insurer/Overseas, AccClaim, InsurerRef, ClinicalNotes, RequesterName, RequesterHpi, CopiesJson (up to 5), Status, CreatedBy/At, SentAt, SentFile, StandingOrderId, CancelReason); StandingOrders (Number, PatientId, TestsJson, DestinationId, EveryDays, Remaining, NextDue, EndsOn, Reason, requester, Active, CreatedBy/At, LastMade); Copies (RequestId, ReportId, ToName, ToHpi, ToEdi, Status, CreatedAt, SentAt, FileName); Releases (ReportId, PatientId, ReleasedBy/At, Note – what the patient sees in the portal); Settings (one row: NextNumber, Facility, DefaultDestinationId, MakeDaysAhead, CopiesFolder). **Restricted:** patient clinical information.
0.90.0 (ADR 0107, migration LabAcks090): Destinations.AckFolder (HealthLink inbox for acknowledgements); Requests.ControlId (MSH-10 of the last order sent, RQ000001-1), Ack None/Accepted/Rejected/Error, AckAt, AckText (the laboratory's reason).

## sbk – Online booking and short-notice list (0.80.0)
ADR 0097. OnlineClinics (ClinicId, ForPatients, ForRooms, NewPatients, DaysAhead, MinNoticeHours, Note); ShortNotice (PatientId, Kind Clinic/Theatre, ClinicId, Surgeon, Procedure, Minutes, NoticeHours, Days – weekday digits, Note, Status, AddedBy/At, LastOfferAt); Offers (EntryId, Slot, SessionId, Time, By/At, Outcome, AppointmentId); Bookings (AppointmentId, PatientId, Via patient/rooms, By, At); Settings (one row: PatientsOn, RoomsOn – both off by default).

## hd – IT helpdesk (0.79.0)
Tickets (Number HD-000001 unique, Subject, Details, Category, Priority, Status, RaisedBy, AssignedTo, CreatedAt, DueAt, ResolvedAt, Resolution, SupportInfo – browser and page); Notes (TicketId, By, At, Text, Internal – IT only).

## mig – Data migration (0.79.0)
Batches (FileName, Status Checked/Imported/Undone, Rows, Ready, Duplicates, Errors, Imported, Problems, Content – cleared after import, CheckedBy/At, ImportedBy/At); Rows (BatchId, PatientId, Mrn, OldId) – what an undo removes.

## erp – Finance, HR and payroll links (0.79.0)
Settings (one row: System Oracle/Sap/Workday/Generic, Company, Currency, Receivables/Sales/Tax/Bank accounts, CostCentre, JournalSource, TimeCode); Exports (Kind Journal/Time, System, FromDay, ToDay, Lines, Total, FileName, CreatedBy/At).

## core.Settings – Galactica Vault (0.78.0)
`vault.lastRun`, `vault.lastResult`, `vault.lastRows`, `vault.lastTables`, `vault.keyId` – written by Setup's nightly archive; shown on System health. The vault folder path is never stored in the database.

## core.Settings – single sign-on, audit copy, data residency (0.48.0)
0.48.0 (ADR 0065) – no new tables. auth.oidc.enabled, auth.oidc.button, auth.oidc.issuer, auth.oidc.clientId, auth.oidc.clientSecret (**Restricted:** encrypted with the data protection key), auth.oidc.publicUrl, auth.oidc.trustMfa, auth.oidc.scopes; audit.forward.mode (off/file/syslog), audit.forward.folder, audit.forward.host, audit.forward.port, audit.forward.tls, audit.forward.lastSequence (last audit Sequence sent), audit.forward.lastSentAt, audit.forward.lastError; residency.strict (on/off, default off). Users signed in with single sign-on get an AspNetUserLogins row with provider "OIDC" and key "<issuer>|<sub>".

## core.Settings – regional keys (0.44.0)
| Key | Value |
|---|---|
| regional.country | NZ, AU, GB or US (default NZ) |
| regional.currency | ISO 4217 code, e.g. NZD, AUD, GBP, USD (default: the country's) |
| regional.timeZone | IANA or Windows time zone name, e.g. Pacific/Auckland (default: the country's) |
| regional.patientDocuments | on/off (0.46.0, default off): print patient documents in the patient's preferred language |
| regional.taxName | Name of the sales tax shown on screens and documents, e.g. GST, VAT (max 20) |

## core.Settings – look and tips keys (0.38.0)
| Key | Value |
|---|---|
| ui.defaults | JSON {theme: auto/light/dark/bold, textSize: normal/large/larger, tips: true/false, language (0.43.0): e.g. en-NZ, fr-FR or null} – the starting look and language (Administration › Look & tips) |
| ui.user.<32 hex> | JSON, same shape – one person's own choice; the key is the first 32 hex characters of SHA-256 of the upper-cased user name (no name in the key) |

On PostgreSQL (0.38.0 preview) every text column is citext and every DateTimeOffset is stored as UTC (timestamp with time zone); otherwise the tables are the same as on SQL Server.

## core.SetupState (single row, Id = 1)
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| Id | int | No | Always 1 (check constraint) | I |
| BootstrapCodeHash | nvarchar(200) | Yes | PBKDF2-SHA256 hash of the one-time first-administrator code (code itself never stored) | I |
| BootstrapCodeCreatedAt | datetimeoffset | Yes | Code expires 7 days after this | I |
| BootstrapCodeUsedAt | datetimeoffset | Yes | Set when the first administrator completed MFA enrolment | I |
| InstalledVersion | nvarchar(50) | Yes | Platform version last installed by Setup | P |
| InstalledAt | datetimeoffset | Yes | When Setup last ran | P |

# Schema `identity`

Standard ASP.NET Core Identity tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`). Passwords are stored only as salted PBKDF2 hashes; authenticator keys and recovery codes are held in `AspNetUserTokens`. Permissions are role claims of type `pas:perm`.

## identity.AspNetUsers – PAS additions
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| DisplayName | nvarchar(200) | No | Name shown in the application | I |
| IsActive | bit | No | Inactive accounts cannot sign in (leavers) | I |
| CreatedAt | datetimeoffset | No | Account creation time | I |
| LastSignInAt | datetimeoffset | Yes | Last successful sign-in (password + MFA) | I |
| HpiCpn | nvarchar(20) | Yes | HPI Common Person Number for registered practitioners (FHIR Practitioner.identifier) | I |
| TwoFactorEnabled | bit | No | Must be true before the account can be used | I |

## identity.BreakGlassGrants
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| Id | uniqueidentifier | No | Primary key | I |
| UserId | uniqueidentifier | No | User granted emergency access | I |
| PatientId | nvarchar(100) | No | Patient record accessed | R |
| Reason | nvarchar(500) | No | Mandatory reason (≥ 10 characters) | R |
| GrantedAt / ExpiresAt | datetimeoffset | No | Access lasts 30 minutes | I |
| ReviewStatus | nvarchar(20) | No | Pending, Appropriate, Inappropriate | I |
| ReviewedBy / ReviewedAt / ReviewNotes | various | Yes | Privacy Officer review | R |

# Schema `patients`

## patients.Patients
| Column | Type | Null | Description | Sensitivity | Mapping |
|---|---|---|---|---|---|
| Id | uniqueidentifier | No | Primary key | I | FHIR Patient.id |
| Mrn | nvarchar(20) | No | TDS record number, unique (TDS0000001…) | R | Patient.identifier (local) |
| Nhi | nchar(7) | Yes | NHI, validated (HISO 10046), unique when present | R | Patient.identifier (NHI); HL7 PID-3 |
| Language | nvarchar(16) | Yes | 0.46.0: preferred language (e.g. es-MX); consent and statement PDFs print in it when regional.patientDocuments is on | I | Patient.communication.language |
| NationalId | nvarchar(20) | Yes | 0.45.0: national health number outside New Zealand (AU Medicare/IHI, UK NHS number, US MBI), checked by the country pack, stored without spaces, unique when present | R | Patient.identifier |
| FamilyName / GivenNames / PreferredName | nvarchar | No/No/Yes | Names as given (macrons kept) | R | Patient.name; PID-5 |
| FamilyNameSearch / GivenNamesSearch | nvarchar | No | Upper-case, macron-free search keys | R | – |
| DateOfBirth | date | No | Date of birth | R | Patient.birthDate; PID-7; NMDS |
| Sex | nvarchar(15) | No | Unknown, Female, Male, Indeterminate | R | Patient.extension (sex at birth); PID-8 |
| Gender | nvarchar(50) | Yes | Gender as stated (HISO gender code set to be configured) | R | Patient.gender |
| MobilePhone / HomePhone / Email | nvarchar | Yes | Contact details (reminders) | R | Patient.telecom; PID-13 |
| AddressLine1/2, Suburb, City, Postcode | nvarchar | Yes | Residential address (NZDep lookup later) | R | Patient.address; PID-11 |
| GpPracticeHpiFacilityId | nvarchar(20) | Yes | Enrolled GP practice (HPI) | R | Patient.generalPractitioner |
| IsTestPatient | bit | No | True for test NHIs (Z…) – excluded from reporting | I | – |
| CreatedAt / CreatedBy / UpdatedAt | various | – | Record history | I | – |

Planned: NHI, contact and address columns encrypted with SQL Server Always Encrypted (spec 5).

## patients.PatientEthnicities
| Column | Type | Null | Description | Mapping |
|---|---|---|---|---|
| PatientId | uniqueidentifier | No | FK → Patients (part of key) | – |
| Order | int | No | 1–6, order given by the patient (part of key) | – |
| Code | nvarchar(5) | No | HISO 10001:2017 level-4 ethnicity code | Patient.extension (ethnicity); NMDS |

## patients.Alerts
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| Id | uniqueidentifier | No | Primary key | I |
| PatientId | uniqueidentifier | No | FK → Patients | R |
| Type | nvarchar(20) | No | Allergy, Infection, Clinical, Safety, Administrative | R |
| Severity | nvarchar(20) | No | Information, Warning, Critical | R |
| Description | nvarchar(500) | No | Alert text | R |
| IsActive | bit | No | Current alert | R |
| RecordedBy / RecordedAt | various | No | Who recorded it and when | I |

## patients.MrnCounter (single row)
| Column | Type | Description |
|---|---|---|
| Id | int | Always 1 |
| NextValue | bigint | Next MRN number (concurrency-checked) |


## core.Sites (0.8.0 additions)
AddressLine1/2, Suburb, City, Postcode, Phone, Email – the clinic letterhead and {Clinic…} placeholders.

## core.Clinicians
Name (unique, as printed), Type (Surgeon/Anaesthetist/Endoscopist/Physician/Other), Specialty, HpiCpn (2 digits + 4 letters), Phone, Email, PracticeName, UserName (optional link to a BrightPAS account), IsActive.

## core.Procedures
Code (unique), Name, Service (Surgical/Endoscopy), DefaultMinutes, DefaultAnaesthetic, SideRequired, FeeCode, IsActive.

## core.ModuleSetup
One row per module that has completed its guided set-up (ADR 0014). ModuleId (PK, e.g. `referrals`), SetUpAt, SetUpBy, SkippedChecks (optional steps not done at the time). No row = "Needs set-up".

## core.LicenceState (single row, Id = 1)
| Column | Type | Notes |
|---|---|---|
| InstallationId | uniqueidentifier | Random; with the server's machine id forms the installation code (ADR 0009) |
| LicenceText | nvarchar(max) | Signed licence file as installed |
| LicenceInstalledAt / LicenceInstalledBy | datetimeoffset / nvarchar(100) | |
| ActivationText | nvarchar(max) | Latest signed activation token from the licence server |
| ActivationCheckedAt / ActivationError | datetimeoffset / nvarchar(500) | |
| LastKnownModules | nvarchar(500) | Modules of the last valid licence – kept viewable if the licence later fails |
| LastSeenAt | datetimeoffset | Updated every 15 min; clock-rollback detection |

## labs.Messages
Every inbound HL7 message as received. Id, ReceivedAt, Source (MLLP/Upload), ControlId (MSH-10), SendingFacility (MSH-4), MessageType (MSH-9), Raw (nvarchar(max)), Outcome (Accepted/Duplicate/Rejected), Error, ReceivedBy.

## labs.Reports
One OBR. PatientId (null = unmatched), MatchStatus (Matched/Unmatched/ManuallyMatched), MatchNote, MatchedBy; patient as sent (PatientNhi, PatientMrn, PatientFamilyName, PatientGivenNames, PatientDateOfBirth); Laboratory, PlacerOrderNumber (OBR-2), AccessionNumber (OBR-3), TestCode/TestName (OBR-4), RequestedBy/RequestedByCode (OBR-16), CollectedAt (OBR-7), ReportedAt (OBR-22), ResultStatus (OBR-25: Preliminary/Final/Corrected/Cancelled/Partial), IsAbnormal, Comment (NTE), ReceivedAt, SupersededById, AcknowledgedAt/By/Comment. Code systems: NZPOCS/LOINC for tests (spec 7.15).

## labs.Observations
One OBX. Sequence, Code/Name (OBX-3), ValueType (OBX-2), Value (OBX-5, repetitions joined by new lines), Units (OBX-6), ReferenceRange (OBX-7), Flag (OBX-8: H, L, HH, LL, A, AA, N), Comment (NTE after the OBX).

## theatre.Sessions
Theatre list: LocationId (core.Locations – active Theatre/ProcedureRoom only), LocationName, Date, StartTime, EndTime, Type (Surgical/Endoscopy/Mixed), Surgeon, Anaesthetist, Notes, IsCancelled, CreatedAt/By. No overlapping lists in one room.

## theatre.Bookings
SessionId, PatientId, Order, Procedure, Laterality (NotApplicable/Left/Right/Bilateral), DurationMinutes (5–720), Anaesthetic (General/Sedation/Regional/Local/None), Status (Booked → Confirmed → Arrived → InTheatre → Recovery → Discharged; Cancelled/DidNotAttend), StatusAt, CancelReason (required to cancel), Notes, CreatedAt/By. Planned times are calculated (list start + durations + 10-minute turnover).

## forms.Requests
Pre-admission questionnaire link: PatientId, BookingId, DefinitionVersion (PAQ-1), TokenHash (SHA-256 hex, unique), CreatedAt/By, ExpiresAt (14 days), Status (Sent/Opened/Submitted/Triaged/Cancelled/Expired), FailedAttempts, LockedUntil, OpenedAt, SubmittedAt, AnswersJson (question id → answer; "_details" suffix for details), FlagsJson ([{level, text}]), SuggestedCategory, TriageCategory (Green/Amber/Red), TriageOutcome, TriageNotes, TriagedBy/At.

## billing.Settings (single row)
SurgeonPercent (default 40), AnaesthetistPercent (20), GstPercent (15), EstimateValidDays (30), PaymentTermsDays (20), GstNumber, BankAccount, NextEstimateNumber, NextInvoiceNumber (concurrency tokens).

## billing.Fees
Code (unique, upper case), Description, Price (excl GST, decimal(12,2)), GstApplicable, Split (procedure fee shared with clinicians), SurgeonPercent/AnaesthetistPercent (optional per-item override), IsActive.

## billing.Documents
Estimate or invoice: Kind, Number (EST-000001 at creation; INV-000001 when issued), PatientId, BookingId, SourceEstimateId, Payer (SelfFunded/Insurer/Acc/HealthNz/Other), PayerName, PayerReference, Surgeon, Anaesthetist, Status (Draft/Issued/Accepted/Declined/Expired/Invoiced/PartPaid/Paid/Void), GstPercent (snapshot), CreatedAt/By, IssuedOn, DueOn (estimate valid-until / invoice due), Notes, VoidReason.

## billing.Lines
DocumentId, Sequence, Code, Description, Quantity, UnitPrice, GstApplicable, SurgeonPercent, AnaesthetistPercent (snapshots). Shares: surgeon = net × surgeon %, anaesthetist = net × anaesthetist %, facility = remainder; GST per line, rounded to cents (away from zero).

## billing.Payments
DocumentId, PaidOn, Amount, Method (Eftpos/CreditCard/BankTransfer/Insurer/Acc/Cash/Other), Reference, RecordedAt/By. Payments cannot exceed the balance; invoices with payments cannot be voided.

- 0.34.0: Method CreditNote (Reference starts with the credit note number CN000001); billing.Settings.NextCreditNoteNumber.

## reminders.Settings (single row, Id = 1)
SMS vendor (`Modica` default, `GenericHttp`, `TestOutbox`, `Off`), email sender (`Smtp`, `TestOutbox`, `Off`), what to send, next-day send hour, arrival lead minutes, quiet hours, clinic name/phone, `ConfirmationsFrom`, Modica URL/application/mask, generic vendor URL/header/body template, SMTP host/port/STARTTLS/user/from. **Restricted:** `*Protected` columns hold Data Protection–encrypted secrets (Modica password, vendor auth value, SMTP password, callback key).

## reminders.Templates
Kind (BookingConfirmation, DayBeforeReminder, FormLink, ReplyConfirmed, ReplyCancelRequested, OptOutConfirmed, Test) × Channel (Sms, Email) × Language (en, mi) – unique. Subject (email), Body (≤612 chars SMS, ≤4000 email), IsActive, UpdatedAt/By. Placeholders only from the allowed list (no clinical detail).

## reminders.Preferences
PatientId (PK), AllowSms, AllowEmail, Language (en/mi), UpdatedAt/By. No row = SMS and email allowed, English.

## reminders.OptOuts
Channel + Address (E.164 mobile or lower-case email; unique), CreatedAt, Source (e.g. "SMS reply STOP" or staff user). UEMA 2007 unsubscribe register.

## reminders.Messages
Outbound message: PatientId (null for test messages sent from the settings page – 0.12.3; otherwise FK to patients.Patients), BookingId, AppointmentDate, Kind, Channel, Address, Subject, Body (questionnaire link replaced by "[questionnaire link]"), SecretLink (**Restricted**, cleared when sent/closed), Status (Queued, Sending, Sent, Delivered, Failed, Cancelled, Suppressed), IgnoreQuietHours, Provider, ProviderMessageId, Attempts, NextAttemptAt, LastError, DedupeKey (unique when set), CreatedAt/By, SentAt, DeliveredAt. **Clinical-adjacent:** contact details and appointment dates.

## reminders.Replies
Inbound SMS: From (E.164), Body, ReceivedAt, Provider, ProviderMessageId, ReplyToProviderId, MatchedMessageId, PatientId, BookingId, Meaning (Confirm, Cancel, OptOut, OptIn, Unknown), ActionTaken, Status (New, Handled), HandledBy/At, Note.


## referrals.Referrals
A referral letter. Number (R000001…, unique), PatientId, ReceivedOn, Source (GeneralPractice/Specialist/SelfReferral/HealthNz/Acc/Insurer/Other), ReferrerName, ReferrerOrganisation, ReferrerHpi (HPI CPN or facility id), Specialist, Service (Surgical/Endoscopy), Funder (SelfPay/Insurer/Acc/HealthNz/Other), FunderReference (insurer approval, ACC claim, Health NZ referral id), Reason, Status (Received/Accepted/Declined/Withdrawn), TriagedAt/By, TriageNotes, DeclineReason, CreatedAt/By.

## referrals.Waitlist
A patient waiting for a procedure. ReferralId (null when added directly), PatientId, Procedure, Laterality, Anaesthetic, DurationMinutes, Service, Specialist, Funder (HealthNz = publicly funded, NBRS-reportable), Priority (Urgent/SemiUrgent/Routine), AddedOn (decision to treat – start of waiting time), TargetDate (AddedOn + target days for the priority), Status (Waiting/OnHold/Booked/Completed/Removed), HoldReason, HoldUntil (hold ends automatically), BookingId (theatre.Bookings), BookedFor, RemovedReason, Notes, StatusAt, CreatedAt/By. A cancelled or did-not-attend theatre booking returns the entry to Waiting; a discharged booking completes it.

## referrals.Settings (single row, Id = 1)
Target days per priority: UrgentDays (30), SemiUrgentDays (90), RoutineDays (120 – Health NZ's 4-month planned-care target); NextReferralNumber; UpdatedAt/By (set when an administrator confirms the targets in the set-up).

## theatre.Templates
Recurring list: LocationId, DayOfWeek, StartTime, EndTime, Type, Surgeon, Anaesthetist, EveryWeeks (1–8, counted from StartsOn), StartsOn, EndsOn, IsActive, CreatedAt/By.

## letters.Practices
GP practice: Name, HpiFacilityId (unique when set), HealthLinkEdi, address, Phone, Email, PreferredChannel (HealthLink/Post/Email), IsActive.

## letters.Templates
Code (unique), Name, Kind (Appointment/Admission/GpNotification/ReferralAcknowledgement/ReferralDeclined/Custom), Recipient (Patient/Gp/Referrer/Other), Subject, Body (placeholders in {Braces}, whitelisted), IsActive, Version, UpdatedAt/By.

## letters.Letters
Number (L000001…), PatientId, TemplateCode/Version, Kind, Recipient, RecipientName/Address, GpPracticeId, Subject, Body (locked when Final), BookingId, ReferralId, Status (Draft/Final/Sent/Acknowledged/Failed/Void), Channel (Print/HealthLink), PrintCount, MessageControlId (HL7 MSH-10), AckCode/AckText/AckAt, VoidReason, CreatedAt/By, Author, FinalisedAt/By, SentAt/By.

## letters.Settings (single row)
HealthLink Mode (Off/TestOutbox/FolderDrop), SenderEdi, OutboxFolder, InboxFolder, NextControlNumber, NextLetterNumber, UpdatedAt/By.

## theatre.Bookings (0.9.0 additions)
IsTentative, Payment (NotSet/SelfFunded/Insurer/Acc/HealthNz/NoCharge), DepositNote, Checklist (comma list: consent, form, estimate, approval, tests, anaesthetic, adult), BilledExternally, TheatreIn, TheatreOut, TraysNeeded, TraysUsed, LoanItems, ScopeId.

## theatre.Appointments
Clinic appointment: PatientId, Date, StartTime, DurationMinutes, Kind (Consultation/FollowUp/PhoneCall/PreAdmission/Other), Clinician, LocationId, NoCharge, IsTentative, Status (Booked/Confirmed/Arrived/Completed/Cancelled/DidNotAttend), CancelReason, Notes, CreatedAt/By.

## core.Clinicians (0.9.0)
Colour – calendar colour index 0–11.

## roster.Staff
Name (unique), Role, UserName (link to BrightPAS account), Colour (0–11), ContractedHours (per week), Phone, IsActive.

## roster.Shifts
StaffId, Date, AllDay, Start, End, BreakMinutes, Area, IsTentative, Note, CreatedAt/By. No overlapping timed shifts per person.

## roster.Templates
Regular shift: StaffId, DayOfWeek, AllDay, Start, End, BreakMinutes, Area, EveryWeeks, StartsOn, EndsOn, IsActive.

## roster.Roles (0.40.0)
Roster roles – the job on a shift (Scrub Nurse, Circulating Nurse, Recovery Nurse…). Admin-editable; seeded with fixed ids (6f1d1a10-0400-4000-8000-0000000000NN). Never grants access.
Columns: Id (PK), Name (60, unique), SortOrder, IsActive. Referenced by roster.Staff.DefaultRosterRoleId, roster.Shifts.RosterRoleId and roster.Templates.RosterRoleId (FK, restrict; indexed).

## roster.Leave
StaffId, From, To, Type (Annual/Sick/Training/Parental/Other), Status (Requested/Approved/Declined/Cancelled), Note, RequestedAt/By, DecidedAt/By.

## 0.10.0 additions

### core.Settings
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| Key | nvarchar(60) | No | PK, e.g. export.protection, export.minPasswordLength, documents.maxUploadMegabytes, portal.linkDays; demonstration systems only (0.12.3): demo.state (requested/running/done/failed, set by Setup --demo-data), demo.detail (summary or error), demo.banner (true = DEMONSTRATION SYSTEM bar) | P |
| Value | nvarchar(500) | No | Setting value | P |
| UpdatedAt / UpdatedBy | datetimeoffset / nvarchar(100) | No | Last change | I |

### patients.Patients (new column)
| MergedIntoId | uniqueidentifier | Yes | Survivor record when this record was merged; hidden from search | R |

### patients.Documents
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| Id, PatientId, BookingId | uniqueidentifier | No/No/Yes | Keys | R |
| Category / Source | nvarchar(20)/(10) | No | Referral…Other / Upload, Scan, Portal | I |
| Title, FileName, ContentType, SizeBytes | | No | Description of the file | R |
| Sha256 | nvarchar(64) | No | Hash of the original file (tamper check) | I |
| Content | varbinary(max) | No | Encrypted contents (Data Protection) | R |
| UploadedAt/By, IsDeleted, DeletedReason/By/At | | | Audit fields; removal is a soft delete | I |

### patients.DocumentTexts (0.11.0)
| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| DocumentId | uniqueidentifier | No | PK and FK → patients.Documents (cascade) | R |
| Status | nvarchar(10) | No | Pending, Done, NoText, Failed (indexed) | I |
| Method | nvarchar(10) | Yes | text (PDF text layer) or ocr | I |
| Content | varbinary(max) | Yes | Extracted text, **encrypted** (Data Protection) | R |
| CharCount, Attempts | int | No | Size of text; tries so far (max 3) | I |
| Message | nvarchar(300) | Yes | Last problem | I |
| ProcessedAt | datetimeoffset | Yes | When last read | I |

### patients.Corrections
Requested identity change: PatientId, New* fields, ClearNhi, Before (summary), Reason, Evidence, Status (Pending/Approved/Rejected/Cancelled), RequestedAt/By, DecidedAt/By, DecisionNote. **R**

### patients.Merges
SurvivorId, DuplicateId, DuplicateSummary, Reason, Status, RequestedAt/By, DecidedAt/By, DecisionNote, CompletedAt, Result (what moved). **R**

### patients.Printers
Name, Kind (Wristband/Label), Host, Port, Dpi, WidthMm, LengthMm, IsDefault, IsActive. **P**

### patients.Transfers
PatientId, BookingId, ReceivingFacility, Reason, Situation, Background, Assessment, Recommendation, Escort, TransportMode, CreatedAt/By. **R**

### roster.Staff (new columns) / roster.Swaps
PayrollCode, EarningsRate (I). Swaps: ShiftId, FromStaffId, ToStaffId, OfferedShiftId, Status (Requested/Accepted/Approved/Declined/Cancelled), Note, RequestedAt/By, AcceptedAt/By, DecidedAt/By, DecisionNote (I).

### referrals.Settings (new columns)
NbrsAgencyCode, NbrsFacilityCode, NbrsSpecialtySurgical, NbrsSpecialtyEndoscopy (P).

### cred.Credentials / cred.Privileges / cred.Settings
Credentials: ClinicianId, Type (Apc, VocationalScope, Indemnity, CredentialingApproval, Resuscitation, Other), Reference, Issuer, IssuedOn, ExpiresOn, Notes, VerifiedBy/At, IsActive (I). Privileges: ClinicianId, Service, ProcedureCode (null = whole service), ApprovedOn, ReviewDue, Conditions, ApprovedBy, IsActive (I). Settings: RequiredTypes, WarningDays, CheckPrivileges (P).

### portal.Access / portal.Requests / portal.Delegates
Access: PatientId, TokenHash (SHA-256; token never stored), CreatedAt/By, ExpiresAt, RevokedAt/By, FailedAttempts, LockedUntil, LastUsedAt, UploadsToday, UploadDay (R). Requests: PatientId, AccessId, Kind, BookingId, Message, Status, CreatedAt, HandledAt/By, Response (R). Delegates: UserName (PA), ClinicianId, CreatedAt/By (I).


## 0.10.1 – normalisation and reporting
- **theatre.BookingChecks** (BookingId, ItemKey) PK; CheckedAt, CheckedBy – replaces Bookings.Checklist (comma-separated). I
- **forms.Answers** (RequestId, QuestionKey) PK; Value – replaces Requests.AnswersJson. R
- **forms.Flags** (RequestId, Sequence) PK; Level, Text – replaces Requests.FlagsJson (flags as shown to the triage nurse). R
- **cred.RequiredTypes** (Type) PK – replaces Settings.RequiredTypes (comma-separated). P
- **patients.Printers**: + Language (Zpl/Dymo), MediaCode (DYMO stock). P
- **reporting.*** views/procedures and **maintenance.*** procedures: see 90-reporting.sql (was 14-reporting.sql); role brightpas_reporting.

### Normal-form review
All tables have a single-purpose primary key; repeating groups removed (1NF); no partial dependencies on composite keys (2NF). Intentional point-in-time copies (not 3NF violations in meaning, as they record what was true then): billing.Documents.Surgeon/Anaesthetist and Lines.Description, patients.Corrections.Before, patients.Merges.DuplicateSummary, letters.Letters.Author/RecipientName/RecipientAddress. Closed in 0.10.2: clinicians and rooms are referenced by id only – see below.


## 0.10.2 – clinician and room references
| Table | Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|---|
| theatre.Sessions | SurgeonId | uniqueidentifier | No | FK → core.Clinicians (replaces Surgeon text) | I |
| theatre.Sessions | AnaesthetistId | uniqueidentifier | Yes | FK → core.Clinicians (replaces Anaesthetist text) | I |
| theatre.Sessions | (LocationName removed) | | | Room name now read from core.Locations via LocationId | |
| theatre.Templates | SurgeonId / AnaesthetistId | uniqueidentifier | No / Yes | FK → core.Clinicians | I |
| theatre.Appointments | ClinicianId | uniqueidentifier | No | FK → core.Clinicians (replaces Clinician text) | I |
| referrals.Referrals | SpecialistId | uniqueidentifier | No | FK → core.Clinicians (replaces Specialist text) | I |
| referrals.Waitlist | SpecialistId | uniqueidentifier | No | FK → core.Clinicians (replaces Specialist text) | I |

## 0.12.0 – messaging engine (schema msg)
Sensitivity: **R** restricted (patient data), **I** internal, **S** secret (encrypted).

| Table | Key columns and meaning |
|---|---|
| msg.Interfaces | Id, Code (unique), Name, Direction (Inbound/Outbound), Transport (MllpListen, MllpSend, FolderWatch, FolderWrite, HttpPost, HttpReceive, DicomListen, SqlQuery, SqlWrite, Monitored), Format (Hl7v2, Fhir, Json, Dicom, Xml, X12, Text; 0.51.0: Csv, Xlsx, Docx, Pdf), Handler (None, LabResults), Host, Port, FolderPath, Url, AeTitle, SqlText, PollSeconds, WatermarkColumn, **Secret** (S – auth header / REST key / SQL connection string, encrypted), SystemKey (monitored modules), IsActive, AlertAfterFailures, SilentAlertHours, Notes, Created/Updated At/By; 0.35.0: UseTls, CertificateThumbprint, PeerThumbprint (thumbprints only – keys stay in the Windows store). **I** |
| msg.BatchJobs | 0.52.0 (ADR 0069): Id, Name, SourceKind (sql/folder), ConnectionInterfaceId (SQL interface whose connection is used), SqlText, FolderPath, FileFormat (Csv/Xlsx), MappingId, DestinationInterfaceId, OneFile, EveryMinutes, DailyAt (HH:mm local), IsActive, NextRunAt, LastRunAt, LastStatus, CreatedAt/By. **I** |
| msg.BatchRuns | 0.52.0: Id, JobId, StartedAt, FinishedAt, RowsRead, RowsSent, RowsRejected, Status, Detail (first 20 reasons – may quote row values), StartedBy. **I** |
| msg.AllowedClients | InterfaceId → Interfaces; Address (IP), AeTitle (DICOM devices), Description. **I** |
| msg.States | InterfaceId (PK/FK); Watermark, LastPolledAt, LastRows, LastError (SQL polling). **I** |
| msg.Messages | Id, InterfaceId, Direction, Status (Received, Processed, Queued, Sending, Sent, Failed, DeadLetter, Filtered, Recorded, Rejected), MessageType, ControlId, Reference (accession/order/letter), PatientId → patients.Patients, Nhi, **Content** (R, encrypted), Sha256, SizeBytes, Attempts, NextAttemptAt, LastError, AckCode, AckText, ParentId → Messages (routed/replayed from), FlowId → Flows, CreatedAt/By, CompletedAt. **R** |
| msg.Events | MessageId → Messages (cascade); At, Step, Detail – each step a message went through. **R** (details may name codes) |
| msg.Flows | Id, Name (unique), Description, IsActive, UpdatedAt/By. **I** |
| msg.Nodes | FlowId → Flows; Kind (Input, Filter, Decision, Mapper, Output, Task, Wait), Label, X, Y (canvas), InterfaceId, MappingId, Match (All/Any); 0.35.0: TaskTitle, TaskRole, DueMinutes, EscalateToRole, WaitMinutes. **I** |
| msg.Tasks (0.35.0) | Number (unique T000001), Title, Detail, Role, AssignedTo, Priority (Normal, Urgent), Status (Open, Done, Cancelled), DueAt, EscalateToRole, EscalatedAt, EscalatedFrom, PatientId, MessageId → Messages, FlowId → Flows, Source (Staff, Flow), Outcome, CreatedAt/By, DoneAt/By. **R** |
| msg.FlowWaits (0.35.0) | FlowId → Flows, MessageId → Messages, NodeKey, Content (message held), Format, DueAt, Status (Waiting, Released), CreatedAt, ReleasedAt. **R** |
| msg.Conditions | NodeId → Nodes; Sequence, Source (path), Operator, Value. **I** |
| msg.Edges | FlowId; FromNodeId, ToNodeId → Nodes; Branch (Next, Yes, No). **I** |
| msg.Mappings | Id, Name (unique), SourceFormat, TargetFormat, Description, CreatedAt/By. **I** |
| msg.Versions | MappingId; Number (unique per mapping), Status (Draft, AwaitingApproval, Live, Retired), StartFrom, Template, SampleInput (synthetic only), ChangeNote, Edited/Submitted/Approved By/At. **I** |
| msg.Rules | VersionId; Sequence, Target, Source, Function, Argument, TranslationTableId → Tables, ConditionSource/Operator/Value. **I** |
| msg.Filters | VersionId; Sequence, Source, Operator, Value. **I** |
| msg.Tables / msg.Entries | Translation tables: Name (unique), Description, WhenMissing (PassThrough/Blank/UseDefault/Reject), DefaultValue; entries FromCode (unique per table) → ToCode, Description. **I** |
| msg.Alerts | InterfaceId; Kind (Failures, DeadLetter, Silent, Stopped), Detail, RaisedAt, NotifiedAt, ClearedAt/By. **I** |
| msg.McpClients | Name, **TokenHash** (SHA-256 only), IsActive, ExpiresAt, LastUsedAt, CreatedAt/By. **S** |
| msg.Settings (single row) | MaxAttempts, AlertEmail, RequireSecondApprover, AiEnabled, AiEndpoint, AiModel, **AiKey** (S, encrypted), AiPrivacyReference, AiApprovedBy/At; NextTaskNumber (0.35.0). **I** |

Cross-schema FKs (90-reporting.sql): msg.Messages.PatientId and msg.Tasks.PatientId → patients.Patients.

## 0.13.0 – Assets & CSSD (schema assets)
Classification letters as above (P = public/configuration, I = internal, R = restricted patient-linked). Cross-schema keys (90-reporting.sql): Equipment.LocationId → core.Locations; TrayIssues, ScopeEvents, StockMovements, Implants PatientId → patients.Patients and BookingId → theatre.Bookings; LoanSets.BookingId → theatre.Bookings.
- **assets.Suppliers**: Name (unique), ContactName, Email, Phone, XeroContactName (name used on Xero bills), IsActive. I
- **assets.Equipment**: AssetNumber (unique, upper case), Name, Category (Electromedical, Monitor, Washer, Steriliser, Aer, DryingCabinet, Endoscope, EndoscopyTower, Instrument, Furniture, It, Other), Make, Model, SerialNumber, LocationId, Owner, SupplierId, PurchasedOn, Value, WarrantyUntil, Risk (Low/Medium/High), Status (InService/OutOfService/Retired), OutOfServiceReason, LockedOutBy/At, NetworkAddress (devices that connect to BrightPAS), Notes, CreatedAt. I
- **assets.MaintenancePlans** (EquipmentId, Kind) unique: Kind (Ppm, Calibration, TestAndTag, BiomedicalSafety, Validation), IntervalMonths, NextDue, DoneBy. I
- **assets.MaintenanceRecords**: EquipmentId, Kind (+ Repair), DoneOn, DoneBy, Passed, TagNumber, Notes, RecordedBy/At. A failed test-and-tag, biomedical check or calibration locks the equipment out. I
- **assets.TraySets** (Code unique, Name, Specialty, ShelfLifeDays, IsActive) / **assets.TrayItems** (TraySetId, Sort, Description, Quantity): tray catalogue and count sheet. P
- **assets.Trays**: Barcode (unique, CODE-nn), TraySetId, Status (Dirty, Washed, Packed, Sterile, Issued, Quarantine, Retired), LastCycleId (steriliser load), SterileUntil, PackedBy/At, Notes, UpdatedAt. I
- **assets.Cycles**: LoadNumber (unique, W/S/L/A + yyMMdd-nnn), MachineId → Equipment, Kind (Wash, Steam, LowTemperature, Aer), MachineCycleNumber, Program, StartedAt, EndedAt, MaxTemperatureC, HoldSeconds, PressureKpa, A0, MachinePassed, ChemicalIndicator / BiologicalIndicator (NotUsed, Pending, Pass, Fail), BowieDickTest, Release (Pending, Released, Failed), ReleasedBy/At, ReleaseNote, Operator, Source ("Manual" or log file name), RawLog (machine log as received). I
- **assets.CycleItems**: CycleId, TrayInstanceId (or Description + Quantity for packs/devices). I
- **assets.TrayIssues**: TrayInstanceId, CycleId, BookingId, PatientId, IssuedAt/By, ReturnedAt – set-to-patient traceability and recall by load. R
- **assets.ScopeEvents**: ScopeId → Equipment, Kind (Use, LeakTest, ManualClean, AerCycle, DryingIn, DryingOut, MicroSample, Repair, Quarantine), At, By, Passed, CycleId, BookingId, PatientId, Notes. R
- **assets.LoanSets**: Number (unique), SupplierId, Description, ItemCount, BookingId, Status (Expected, Received, Checked, Reprocessed, Used, Returned), ReceivedAt, CheckedBy, CheckNotes, CycleId, ReturnedAt, UpdatedAt. I
- **assets.Nonconformances**: Number (unique), RaisedOn/By, Category, Description, CycleId, TrayInstanceId, EquipmentId, ImmediateAction, RootCause, CorrectiveAction, PreventiveAction, Status (Open, ActionsAgreed, Closed), ClosedBy/At. I
- **assets.StockItems**: Code (unique), Name, Unit, IsImplant, SupplierId, SupplierCode, ReorderLevel, ReorderQuantity, UnitCost, AccountCode (Xero), IsActive. P
- **assets.StockLots** (StockItemId, Lot) unique: Expiry, OnHand, ReceivedOn. I
- **assets.StockMovements**: StockItemId, LotId, Quantity (+/-), Kind (Receipt, Use, Adjust, Expired, Return), BookingId, PatientId, PurchaseOrderId, Reason, At, By. R
- **assets.Implants**: PatientId, BookingId, StockItemId, LotId, Lot, SerialNumber, Manufacturer, Site, ImplantedOn, RecordedBy/At – implant registry for recalls. R
- **assets.PurchaseOrders** (Number unique, SupplierId, Status Draft/Approved/Sent/PartReceived/Received/Invoiced/Cancelled, CreatedBy/At, ApprovedBy/At, Notes) / **assets.PurchaseOrderLines** (StockItemId, Quantity, UnitCost, QuantityReceived). I
- **assets.SupplierInvoices**: PurchaseOrderId, InvoiceNumber, InvoiceDate, DueDate, AmountExGst, Matched (within $1 or 1 % of goods received, or difference accepted), MatchNote, ExportedToXeroAt, RecordedBy/At. I
- **assets.Settings** (Id = 1): ScopeStorageHours (72), MaintenanceWarningDays (30), ReleaseNeedsSecondPerson, NextLoad/NextNc/NextPo/NextLoan counters. P
- Reporting views: **reporting.vTrayTrace**, **reporting.vImplant**, **reporting.vMaintenanceDue**.

## 0.14.0 – Clinical record (schema emr)
Cross-schema keys (90-reporting.sql): Episodes.BookingId → theatre.Bookings, Episodes.PatientId → patients.Patients. All tables R unless marked.
- **emr.Episodes**: BookingId (unique), PatientId, Stage, SedationOrAnaesthesia, AdmittedAt/By, EscortName, EscortPhone, OvernightCarer, EscortConfirmed, EscortOverrideReason, DischargedAt/By, DischargeDestination, FollowUpCallOn.
- **emr.Assessments** / **emr.AssessmentAnswers**: Kind (NursingAdmission, Vte, Falls, PressureInjury, Frailty, Delirium), Score, Risk (Low/Moderate/High), Actions, RecordedBy/At; answers as Key/Value.
- **emr.SafetyChecks** / **SafetyCheckItems** / **SafetyCheckTeam**: Phase (SignIn, TimeOut, SignOut), CompletedAt/By, Notes; confirmed item keys; Role + Name of each team member.
- **emr.IntraopRecords**: one per episode – theatre times, position, positioning aids, skin prep, diathermy unit/pad site/skin after, tourniquet site/pressure/on/off, smoke evacuation, wound class, drains, dressings, notes, UpdatedBy/At.
- **emr.Counts**: Stage (Initial, Additional, Closing, Final), Item, Expected, Counted, CountedBy, CheckedBy, At, Resolved, ResolutionNote.
- **emr.Specimens**: Number (per episode), Site, Test, Container, Status (Collected, Sent, ReceivedByLab), Courier, CollectedBy/At.
- **emr.Observations**: At, RespiratoryRate, SpO2, OnOxygen, OxygenLitres, SystolicBp, DiastolicBp, HeartRate, TemperatureC, Consciousness (ACVPU), Pain, Sedation, Ews, Escalation, Source (Manual/Device), DeviceId → assets.Equipment, RecordedBy.
- **emr.MedicationsGiven**: Medicine, Dose, Route, GivenAt, GivenBy, Barcode, ControlledDrugId, WitnessedBy, Notes.
- **emr.ControlledDrugs** (Name, Strength, Form, Balance, IsActive) / **emr.ControlledDrugRegister** (Movement: Received, Administered, Wasted, Returned, Correction; Quantity, BalanceAfter, By, WitnessedBy, Reference, MedicationId/PatientId when administered). I/R
- **emr.FluidBalance**: At, IsInput, Kind, Millilitres, RecordedBy.
- **emr.BloodUnits**: UnitNumber, Product, ReceivedAt, ColdChainOk, CheckedBy1/2, StartedAt, StoppedAt, Reaction, ReactionDetails, Returned.
- **emr.Notes**: Kind (Nursing, Medical, OperationNote, Anaesthetic, Discharge, PatientInstructions), Text, Author, At, Signed, AmendsNoteId.
- **emr.Templates**: Name, Kind, Body (placeholders {procedure}, {surgeon}, {anaesthetist}, {date}, {clinic_phone}). P
- Views: reporting.vEpisode, reporting.vControlledDrugRegister.

## 0.15.0 – Endoscopy (schema endo)
Cross-schema keys (90-reporting.sql): Procedures.PatientId → patients.Patients, BookingId → theatre.Bookings, EndoscopistId → core.Clinicians, UpperScopeId/LowerScopeId/TowerId → assets.Equipment, Media.PatientId → patients.Patients. All tables R unless marked.
- **endo.Procedures**: BookingId (unique), PatientId, Kind (Gastroscopy, Colonoscopy, FlexibleSigmoidoscopy, Bidirectional), Status (Planned, InProgress, Completed, Signed), EndoscopistId/Name, Assistants, UpperScopeId, LowerScopeId, TowerId, AccessionNumber (unique, E+yyMMdd+nnnn), StudyInstanceUid, NbspScreening, NbspNumber, OtherIndication, ConsentConfirmed, Sedation, SedationNotes, Co2, WaterAssisted, ScopeGuide, PositionChange, AbdominalPressure; UpperStartAt, UpperEndAt, UpperExtent (Oesophagus, Stomach, D1, D2, Failed), Retroflexion, UpperPhotoDocumentation; InsertedAt, CaecumAt, WithdrawalStartAt, EndedAt, LowerExtent (Rectum … Caecum, TerminalIleum, Anastomosis), AppendicealOrifice, IleocaecalValve, TerminalIleum, CaecumPhotographed, BbpsRight/Transverse/Left (0–3), RectalRetroflexion, IncompleteReason, Comfort (Gloucester 1–5), Complication, ComplicationDetails, Diagnosis, Recommendations, FollowUp, SurveillanceMonths, PatientAdvice, MppsUid, SignedBy/At, Created/Updated By/At.
- **endo.ProcedureIndications** (ProcedureId, Code) PK both.
- **endo.Findings**: ProcedureId, Number, Site, Kind, Grade, SizeMm, Description.
- **endo.Polyps**: ProcedureId, Number, Site, DistanceCm, SizeMm, Paris, Nice, Jnet, Technique, Lifted, Resection (EnBloc, Piecemeal, NotRemoved), Retrieved (Yes, No, Partial, NotApplicable), Pot, Complete (Yes, No, Uncertain), Clips, Tattooed, Notes, Histology, Dysplasia (None, Low, High), HistologyNotes, HistologyBy/At.
- **endo.Tattoos**: ProcedureId, Site, DistanceCm, Position (Distal, Proximal, Both, Opposite wall), Ink, VolumeMl, Injections, PolypId, Reason.
- **endo.Interventions**: ProcedureId, Kind (Biopsy, Clo, Clip, Banding, Dilatation, Apc, Injection, Haemostasis, ForeignBody, Other), Site, Count, Pot, Purpose, Details, Result.
- **endo.Media**: ProcedureId (null = unmatched), PatientId, Kind (Image, Video), Source (CaptureStation, Dicom, Upload), Status (Recording, Ready, Deleted), FileName (relative to the media folder), ContentType, Bytes, Sha256, Chunks, CapturedAt/By, DurationSeconds, Site, Caption, InReport, InPatientReport, Sort, FindingId, PolypId, SopInstanceUid (unique when set), DicomPatientId, DicomPatientName, DicomAccession, DeletedBy/At, DeleteReason.
- **endo.AdviceTexts**: Key (unique), Title, Body, UpdatedBy/At – patient report wording. P
- Settings (core.Settings): endo.mediaPath, endo.dicom.enabled/port/aeTitle/callingAes/anyTower, endo.videoRetentionDays, endo.target.* (cir, adr, withdrawal, retrieval, prep, comfort, upper). P
- Views: reporting.vEndoscopyProcedure, reporting.vEndoscopyPolyp.

### 0.15.1 additions
- endo.Procedures: GpLetterId → letters.Letters (report sent to GP), NbspExportedAt.
- endo.Media: AnnotatedFromId → endo.Media (annotated copy of), OriginalFileName, OriginalContentType (e.g. the TIFF a PNG was made from).
- **letters.LetterAttachments**: LetterId (PK, FK letters.Letters), FileName, ContentType, Content (varbinary) – PDF sent with a letter (OBX ED in HealthLink). R

## 0.16.0 – BrightPAS Scribe (schema scribe)
Cross-schema keys (90-reporting.sql): Sessions.PatientId → patients.Patients, BookingId → theatre.Bookings, NoteId → emr.Notes, DocumentId → patients.Documents; Consents.PatientId → patients.Patients. All tables R unless marked.
- **scribe.Settings** (single row): Provider (Off, BrightPas, Medow), Speech (Off, OnSite, Cloud), SpeechUrl, SpeechModel, SpeechKey (encrypted), Draft (TemplateOnly, OnSite, CloudClaude), DraftUrl, DraftModel, DraftKey (encrypted), CloudPrivacyReference, CloudApprovedBy/At, MedowPiaReference, MedowSupplierAssessment, MedowAgreementReference, MedowLaunchUrl, InboundTokenHash (SHA-256), MedowApprovedBy/At, AudioRetentionDays, UpdatedBy/At. P
- **scribe.Templates**: Code (unique), Name, Context, Sections ("Heading: instruction" per line), Version, Status (Draft, Approved, Retired), ApprovedBy/At, UpdatedBy/At. P
- **scribe.DictionaryTerms**: Term (unique), SoundsLike (comma-separated), Category, UpdatedBy/At. P
- **scribe.Consents**: PatientId, Given, Standing, Product, RecordedBy/At, WithdrawnBy/At.
- **scribe.Sessions**: PatientId, BookingId, Context, TemplateId, TemplateVersion, Provider, Status (Recording, Recorded, Transcribed, Drafted, Signed, Discarded), Clinician, ConsentId, AudioFolder, AudioType, AudioChunks, AudioBytes, DurationSeconds, AudioDeletedAt, SpeechEngine, DraftEngine, DeIdentified, Draft, SignedText, SignedBy/At, EditPercent, NoteId, DocumentId, DiscardReason, CreatedAt, UpdatedAt.
- **scribe.TranscriptSegments** (SessionId, Seq): Speaker, StartSeconds, EndSeconds, Text, Confidence.
- **scribe.DraftSentences** (SessionId, Seq): Section, Text, Sources (segment numbers).
- View: reporting.vScribeSession. Audio files: <data>\scribe\<session>\nnnnn.part (encrypted).

## 0.17.0 – Devices & SaferSleep (schema devices)
Cross-schema keys (90-reporting.sql): Monitors.EquipmentId → assets.Equipment; Associations.EpisodeId → emr.Episodes, PatientId → patients.Patients; Captures.EpisodeId → emr.Episodes, ObservationId → emr.Observations; AnaestheticRecords.EpisodeId → emr.Episodes, PatientId → patients.Patients, DocumentId → patients.Documents, NoteId → emr.Notes; AdtSends.EpisodeId → emr.Episodes. All tables R unless marked.
- **devices.Settings** (single row): TheatreChartMinutes, RecoveryChartMinutes, WardChartMinutes, StoreEverySeconds, OfflineAfterSeconds, UnassociatedKeepHours, KeepMonitorMessagesHours, AutoConnectByNhi, SaferSleepEnabled, SaferSleepOutCode (messaging interface), SaferSleepApplication, SaferSleepFacility, SendOn (Admission, InTheatre), FileDrugsToEmr, UpdatedAt/By. P
- **devices.Monitors**: EquipmentId (unique), Code (unique – the gateway's bed label or equipment id, upper case, "/" separated), IsActive, LastSeenAt, LastNhi (the NHI the monitor last sent), CreatedAt/By.
- **devices.Associations** (a patient connected to a monitor): MonitorId, EpisodeId, PatientId, StartedAt/By, Method (Manual, Monitor NHI), EndedAt/By. Unique filtered indexes UX_Associations_OpenMonitor and UX_Associations_OpenEpisode (WHERE EndedAt IS NULL): one open connection per monitor and per episode.
- **devices.Readings** (bigint identity; downsampled monitor values): MonitorId, AssociationId (null = no patient connected; deleted after UnassociatedKeepHours), At, Code (HR, PR, SpO2, NIBP-S/D/M, ART-S/D/M, RR, Temp, EtCO2), Value, Unit.
- **devices.Captures** (a reading offered to the chart): AssociationId, EpisodeId, MonitorId, At, HeartRate, SpO2, SystolicBp, DiastolicBp, MeanBp, RespiratoryRate, TemperatureC, EtCo2 (mmHg), Status (Pending, Validated, Rejected), ObservationId (the eMR observation created on validation), DecidedBy/At, RejectReason.
- **devices.AnaestheticRecords**: EpisodeId and PatientId (null = unmatched), CaseNumber (SaferSleep's, same across corrections), ControlId (unique – duplicate detection), IsCorrection, SupersededById (self), Nhi (as sent), Anaesthetist, StartAt, EndAt, Asa, Technique, Airway, Comments, DocumentId, NoteId, MessageId (messaging store), ReceivedAt.
- **devices.AnaestheticDrugs** (RecordId): At, Name, Dose, Unit, Route, Rate (infusions), Code. **devices.AnaestheticEvents** (RecordId): At, Text. **devices.AnaestheticVitals** (RecordId): At, Code, Value, Unit.
- **devices.AdtSends**: EpisodeId, Event (A01, A08, A03), At, By, MessageId, Error.
- **emr.MedicationsGiven** (new columns): Source (Manual, SaferSleep), ExternalRef (the external record's case number – replaced as a set on correction).
- **msg.Interfaces.Handler**: new values DeviceObservations and AnaesthesiaRecord.
- Views: reporting.vDeviceCapture (what was offered and what nurses did with it), reporting.vAnaestheticDrug (drugs from current records).

## 0.19.0 – Quality (schema quality)
Cross-schema keys (90-reporting.sql): Incidents.PatientId, Complaints.PatientId → patients.Patients; Incidents.BookingId → scheduling.Bookings; Incidents.EquipmentId, Risks.EquipmentId → assets.Equipment.
- **quality.Incidents**: Number (unique, INC-yyyy-nnnn), ReportedAt/By, OccurredAt, Location, Category (Fall, Medication, ClinicalCare, SurgicalProcedural, Anaesthetic, Infection, EquipmentDevice, InformationPrivacy, Staff…), Description, ImmediateAction, PatientId, BookingId, EquipmentId, StaffInvolved, Harm (None–Death), Sac (1–4, null until triaged), AlwaysReport, Status (Reported, Triaged, Investigating, Actions, Closed), Investigator, TriagedBy/At, EscalatedAt, Findings, ContributingFactors, LearningSummary, ClosedBy/At.
- **quality.Disclosures** (IncidentId): At, By, PersonTold, Method, Notes. **quality.Notifications** (IncidentId, Agency – unique together): NotifiedAt/By, Reference. Agency: Hqsc, AccTreatmentInjury, Medsafe, Hdc, HealthNz, WorkSafe, PrivacyCommissioner, Coroner.
- **quality.Complaints**: Number (unique), ReceivedOn, ReceivedVia, Complainant, Contact, PatientId, Summary, Category, Status (Received, Acknowledged, Investigating, Responded, Closed), AcknowledgeBy, AcknowledgedOn, DecideBy, ExtensionNotifiedOn, ExtensionReason, RespondedOn, Outcome (Upheld, PartlyUpheld, NotUpheld, Withdrawn), Response, HdcReferral, AdvocacyInvolved, IncidentId, Owner, CreatedAt/By.
- **quality.Compliments**: ReceivedOn, From, StaffNamed, Text, SharedAt, CreatedBy.
- **quality.Risks**: Number (unique), IsHazard, Title, Category, Description, Owner, Likelihood, Consequence (1–5), Controls, ResidualLikelihood, ResidualConsequence, Location, EquipmentId, ReviewBy, Status (Open, Monitoring, Closed), UpdatedAt/By.
- **quality.CorrectiveActions**: Number (unique), Source (Incident, Complaint, InternalAudit, DaaAudit, Risk, Feedback, Other), SourceId, SourceRef, Title, Detail, Owner, DueOn, Status (Open, Done, Verified), Evidence, DoneAt/By, VerifiedAt/By (must differ from DoneBy), CreatedAt/By.
- **quality.Policies**: Code (unique), Title, Version, Owner, Link, ReviewBy, RequiresAcknowledgement, IsActive, UpdatedAt/By; 0.92.0: Kind, Area, ReviewMonths, ManagersOnly, CurrentVersionId (null = the document is only a link; checked on save so two approvals can't both win). **quality.PolicyVersions** (0.92.0): DocumentId, Version, Status (Waiting, Current, Superseded, Returned, Withdrawn), the encrypted file and its encrypted search text, who uploaded and decided; rows are never deleted. **quality.PolicyReviews** (0.92.0): one row per review. **quality.PolicyAcknowledgements**: DocumentId, Version, UserName (unique together), At.
- **quality.Indicators**: Code (unique), Name, Definition, Numerator, Denominator, Calculator (built-in code or null = manual), Scale (100 = %, 1000 = per 1,000), Direction, Target, AlertAt, Owner, Source, IsActive, Sort. **quality.IndicatorValues**: IndicatorId, Month (unique together), NumeratorValue, DenominatorValue, EnteredBy/At.
- **quality.Settings** (single row): EscalateTo, ExtraNonWorkingDays, UpdatedAt/By. **quality.Sequences**: Key, Next.
- Views: reporting.vIncident, reporting.vComplaint.


## 0.20.0 – Coding & statutory reporting (schema coding)
Cross-schema references (not enforced as keys): Episodes.EpisodeId → emr.Episodes; Episodes.PatientId, NbrsEntries.PatientId → patients.Patients; Episodes.BookingId → scheduling.Bookings; NbrsEntries.WaitlistEntryId → referrals.Waitlist; Registrations.ClinicianId → core.Clinicians.
- **coding.Codes**: System (2, e.g. 16), Code (8, no punctuation), Type (A diagnosis, B injury, E external cause, M morphology, O procedure, V supplementary) – unique together; Description, Sex (M/F), AgeFromYears, AgeToYears, NeverAssign (ACS 0049), NotPrincipal, IsActive.
- **coding.ProcedureMaps**: Term (unique – theatre procedure code or name), Label, ProcedureCodes (formatted, space-separated), DiagnosisCode, UpdatedAt/By.
- **coding.Advice**: Reference, Title, Source (IhacpaRule, IhacpaFaq, NzConvention, NmdsRequirement, Local), Edition, AppliesToNz, ReviewedOn, CodePrefixes, Summary, Link, IsActive, UpdatedAt/By.
- **coding.Registrations** (ClinicianId key): ProfessionalGroup (MC…), RegistrationNumber.
- **coding.Episodes**: EpisodeId (unique), PatientId, BookingId, AdmissionDate, DischargeDate, PurchaserCode (2), AdmissionSource (R/T), EventEndType (2), Status (ToCode, InProgress, Coded, Submitted, Rejected, NotReportable), NotReportableReason, CodedBy/At, CoderNote, SubmissionId, HealthNzError, Version (concurrency), CreatedAt. **coding.Items**: CodedEpisodeId + Sequence (unique), DiagnosisType (A/B/O/E/M), Code, Description (≤ 50, free text), Date.
- **coding.Submissions** (NMDS files): FileName, PeriodTo, Records, Content (the CSV), Status (Created, Sent, Accepted, Errors), IsResubmission, CreatedBy/At, SentBy/At, Notes. **coding.SubmissionEvents**: SubmissionId + CodedEpisodeId, RecordId.
- **coding.NbrsEntries**: FacilityCode + LocalId (unique), PatientId, WaitlistEntryId, BookingSource, ReferralDate, FirstAssessmentDate, CpacDate, CpacScore, CpacSystem, PurchaserCode, HealthSpecialty, ClinicalCode, ClinicalCodeType, DomicileCode, ProfessionalGroup, ResponsibilityCode, AssessorCode, AssessorGroup, StagedFlag, CreatedAt/By. **coding.NbrsEvents**: EntryId, Action (A/C/D/E), StatusCode, StatusDate, CertaintyDate, BookingMadeDate, BookedForDate, DeferredBy, ExitDate, ExitCategory, ContractAgency, TreatmentFacility, ClientSystemId, EventLocalId, BatchId, LineNumber, Result (Pending, Sent, Accepted, Rejected), Messages, CreatedAt/By. **coding.NbrsBatches**: Environment + Number (unique), FileName, Records, Content, Status, Accepted, Rejected, Warnings, CreatedAt/By, AcknowledgedAt.
- **coding.Settings** (single row): CodingSystem, EditionName, HealthAgencyCode, FacilityCode, FileAcronym, purchaser code per payment type, TdsReportsContractedEvents, ReportWithinDays, NbrsAgencyCode, NbrsEnvironment, NextNbrsBatchCmpl/Prod, UpdatedAt/By.
- **endo.Media** additions: ArchivedAt, ArchivedTo (encrypted archive copy). Settings keys endo.videoRetentionDays (blank = 30, "never"), endo.videoArchiveFolder, endo.videoArchiveFirst, endo.videoArchiveSecret (Data Protection encrypted).

## 0.21.0 – Procedure estimates (schema est)
Cross-schema references (not enforced as keys): Estimates.PatientId → patients.Patients; Surgeons.ClinicianId → core.Clinicians. Money is decimal(12,2) GST inclusive unless stated.
- **est.Specialties**: Name (unique), DefaultNotes (printed on new estimates), IsActive.
- **est.Procedures**: Code (unique, permanent once used), SpecialtyId, Group, Name, PrintTitle, Minutes, DefaultAnaesthetic (General, SedationAnaesthetist, SedationConsultant, Local, None), Facility, FacilitySpecial, Anaesthetist, AnaesthetistSpecial, ConsumablesLine, IncludedAddOnCodes (comma-separated add-on codes already in the fees), EffectiveFrom, IsActive, Source.
- **est.Surgeons**: Name (unique), ClinicianId, IsActive. **est.SurgeonSpecialties**: SurgeonId + SpecialtyId.
- **est.SurgeonFees**: ProcedureId, SurgeonId (null = All surgeons; one row per procedure and surgeon, one "All surgeons" row), Fee, SpecialFee, Notes.
- **est.AddOns**: Code (unique), SpecialtyId, Group (blank = whole specialty), Name, Fee, Type (Surgeon – adds to the surgeon fee; AllIn – own line), SurgeonId (only for this surgeon), Source, IsActive.
- **est.StockItems** (supplier prices, ex GST, internal only): Supplier, Reference, Name, PackPrice, UnitsPerPack, UnitPrice (12,4), InStockQty, NeededInHouse, WhereUsed, Issues, UpdatedAt. **est.ProcedureConsumables**: ProcedureId, StockItemId (or UnitCost), Description, Quantity.
- **est.PendingPrices**: ProcedureId, Field (Facility, FacilitySpecial, Anaesthetist, AnaesthetistSpecial, ConsumablesLine), NewValue, EffectiveFrom, CreatedBy/At, AppliedAt.
- **est.Estimates**: Ref (unique, EST-yymmdd-NHI or LASTNAME, -2…), EstimateDate, Status (Draft, Issued, Cancelled), PatientId, patient snapshot (FirstName, LastName, DateOfBirth, Nhi, Phone, Email lower-case, Address, Town, Postcode), Funding (SelfFunding, Insurance, NotYetKnown), Insurer, PolicyNumber, PriorApproval, ProcedureId + ProcedureCode/SpecialtyName/ProcedureName/Title snapshot, SurgeonId/SurgeonName, ProcedureDate, Anaesthetic, PlannedMinutes, UseSpecial, Multiplier (1 or 2), Facility/Surgeon/AnaesthetistOverride, InputsJson (add-ons, other charges, adjustment, "if required" lines), Notes, PreparedBy, Subtotal, Deposit, Balance, ValidUntil, CreatedBy/At, UpdatedBy/At, IssuedAt, EmailedAt, SentToIncisiveAt, CancelReason.
- **est.Estimates follow-up (0.33.0)**: FollowUp (Waiting, Accepted, Declined, ApprovalRequested, Approved, ApprovalDeclined, DepositPaid, Booked, Invoiced, Expired), FollowUpAt/By, NextActionOn, DeclineReason, DepositPaid, DepositPaidOn, BookingId, InvoiceId → billing.Documents (no FK across modules), InvoiceNumber. Settings: FollowUpDays, ExpiryWarningDays.
- **est.EstimateEvents (0.33.0)**: EstimateId → Estimates, Status, At, By, Note – the follow-up history.
- **est.EstimateLines** (printed snapshot): EstimateId + Sequence (unique), Kind (Fee, IfRequired), Label, Amount, DisplayText ("To be advised"), Note.
- **est.ArchivedPdfs**: EstimateId, CreatedAt/By, Reason (Issued, Changed after issue), FileName, PdfCipher (encrypted PDF).
- **est.Outbox**: EstimateId, EstimateRef, PatientName, Recipient (Patient, Insurer, Other), ToAddress, Subject, Body, AttachmentName, AttachmentCipher (encrypted; emptied when sent), PasswordProtected, Status (Held, Sent, Stopped, Failed), CreatedAt/By, SendAfter, SentAt, StoppedAt/By, Error, Attempts.
- **est.Templates**: Name, Description, ProcedureId, SurgeonId, Anaesthetic, PlannedMinutes, UseSpecial, overrides, InputsJson, Notes, Visible, Favourite, SortOrder, UsedCount, LastUsedAt, CreatedBy/At, UpdatedBy/At. **est.TemplateSurgeons**: TemplateId + SurgeonId (none = everyone).
- **est.Settings** (single row): GstRate, Loading, Markup, ExtendedTimePer15, ValidityMonths, DepositPercent, DepositDaysBefore, BalanceDaysAfter, SurgeonFeeLabel, BankAccount, Phone, Email, Address, Terms, SelfFundingText, InsuranceText, AcceptanceText, SendMode (OutlookDraft, SendFromApp), HoldMinutes, RequireIssued, PatientPassword (DobShort, DobLong, Nhi, Typed, None), InsurerSameAsPatient, email subjects/bodies and password hint lines, FromName, BccAddress, InsurerAddresses, IncisiveFolder, IncisiveFileName, ArchiveIssued, StaffCostPerMinute, OverheadPerCase, TemplatesSeeded.

## 0.22.0 – Triage & suitability (schema triage)
Cross-schema references (not enforced as keys): PatientId → patients.Patients; BookingId → theatre.Bookings; FormRequestId → forms.FormRequests.
- **triage.RuleSets**: Version (unique), Name, Status (Draft, Approved, Retired; one Approved – filtered unique index), IsExample, Notes, CreatedBy/At, ApprovedBy/Role/At, ApprovalNote, RetiredAt.
- **triage.SuitabilityRules**: RuleSetId, Code (unique in the set), Name, Fact, Operator (AtLeast, AtMost, Above, Below, IsYes, Equals, Missing), Threshold, TextValue, ProcedureContains, Anaesthetic, Outcome, Precaution, Explanation, SortOrder, IsActive.
- **triage.MedicineRules**: RuleSetId, Name, Keywords (comma separated), Instruction, Outcome, IsActive.
- **triage.Assessments**: PatientId, BookingId, FormRequestId, PreviousId, Trigger (Initial, NewAnswers, NewResult, BookingChanged, Stale, Manual, Observations – 0.36.0), TriggerDetail, Status (Open, SignedOff, Superseded), Procedure, Anaesthetic, ProcedureDate, RuleSetId/Version, RulesApproved, Bmi, StopBang, StopBangKnown, Frailty, Vte, Rcri, SuggestedAsa, ConfirmedAsa, FactsJson, StaffInputsJson, SuggestedOutcome, FinalOutcome, Precautions, Missing, ChangeSummary, Worse, Notes, OverrideReason, SignedOffBy/Role/At, CreatedBy/At.
- **triage.Findings**: AssessmentId + Sequence (key), Source (rule code, MED:, SCORE:, INFO:), Outcome, Text, Precaution.
- **triage.Settings** (single row): HoldBookingUntilSignedOff, HoldProcedures, RetriageAfterDays, SignOffDaysBefore, LastScanAt; 0.36.0: EwsOnTheDay, EwsReviewAt, VideoLinkTemplate, ReviewMinutes.
- **triage.Reviews (0.36.0)**: AssessmentId (→ Assessments, cascade), PatientId, BookingId, AnaesthetistId (core.Clinicians), AnaesthetistName, Mode (Video, Phone, InPerson), StartsAt, Minutes, Status (Booked, Done, DidNotAttend, Cancelled), JoinLink, Phone, Reason, Outcome, CreatedAt/By, DoneAt/By. Cross-schema FKs (90-reporting.sql): PatientId → patients.Patients, AnaesthetistId → core.Clinicians.

## 0.24.0 – Post-op follow-up & SSI (schema followup)
Cross-schema references (not enforced as keys): PatientId → patients.Patients; BookingId → theatre.Bookings; IncidentId → quality.Incidents.
- **followup.Plans**: Name (unique), ProcedureContains (comma-separated words), IsDefault (one – filtered unique index), IsActive, MaxAttempts, SortOrder, Notes, UpdatedBy/At.
- **followup.PlanSteps**: PlanId + Sequence (unique), Kind (Call, WoundCheck, Review, SsiCheck), Method (Phone, Clinic, Surgeon, PatientForm), Days, DaysWithImplant, WorkingDays (NZ clinic days), OnlyIfHighRisk, AssignTo, Label.
- **followup.Contacts**: PatientId, BookingId, PlanId, Procedure, OperationDate, Kind, Method, Label, DueOn, Status (Due, Done, NoAnswer, Unreachable, Cancelled), Attempts, MaxAttempts, AssignedTo, Concern, ConcernText, SuspectedSsi, Escalation (None, Advice, GpReview, ReturnToTds, SurgeonContacted, EmergencyDepartment), EscalationNote, EscalationClosedAt/By, EscalationOutcome, IncidentId, DoneBy/At/How, Notes, TokenHash (SHA-256 of the check-in link; unique), LinkSentAt, LinkExpiresAt, FailedAttempts, LockedUntil, AnsweredAt, CreatedAt/By.
- **followup.ContactAnswers**: ContactId + QuestionKey (key), Value.
- **followup.SsiCases**: Number (unique, SSI-yyyy-nnn), PatientId, BookingId, ContactId, Procedure, Surgeon, OperationDate, OnsetOn, Signs, Source (Patient, Gp, Surgeon, Readmission, Microbiology, Staff), Antibiotics, ReturnToTheatre, Readmitted, Microbiology, Class (Suspected, Superficial, Deep, OrganSpace, NotSsi), ConfirmedBy/At, ConfirmNote, SurveillanceDays (30/90), Implant, WoundClass, Asa, IncidentId, CreatedAt/By.
- **followup.SsiRiskFactors**: SsiCaseId + Name (key), Value (operation facts at the time: skin_prep, duration_minutes, antibiotic_prophylaxis, antibiotic_minutes_before_incision, first_recovery_temp_c, bmi, diabetes, precautions, implant, planned_minutes).
- **followup.Settings** (single row): DutyMobile, PublicUrl (https only), SendCheckInLinks, LinkDays, GpLetter, StartFrom, LastScanAt, NextSsiNumber.

## 0.25.0 – Send safety, de-identified reporting, form designer
- **reminders.Messages** (new columns): RequiresRelease, ReleasedBy/At, RecalledBy/At, RecallReason, WrongRecipientAt, CorrectionForId (→ Messages). **reminders.Settings**: HoldSeconds (120), BulkHoldSeconds (600), ReviewKinds.
- **letters.Letters** (new columns): WrongRecipientAt, WrongRecipientReason, CorrectionForId (→ Letters). New default template RETRACT.
- **research.Extracts**: Number (unique DX-yyyy-nnn), Title, Dataset, Level (Pseudonymised, DeIdentified, Aggregate), FromDate, ToDate, Purpose, Recipient, EthicsReference, MaoriDataGovernance, SmallCell, RemoveSmallGroups, Status (Draft, Submitted, Approved, Declined, Released), Rows, MinGroupSize, AtRiskRows, SuppressedCells, RequestedBy/At, DecidedBy/At, DecisionNote, ReleasedBy/At, Downloads. **research.ExtractColumns** (ExtractId + Column, Position). **research.StudyCodes** (ExtractId + PatientId, Code unique per extract) – the pseudonym linking key. **research.Settings** (NextNumber).
- **forms.Designs**: Code (unique), Name, Category (Clinical, Consent, Audit, Cssd, Admin, PatientQuestionnaire). **forms.DesignVersions**: DesignId + Version (unique), Status (Draft, Testing, Published – one per design, Retired), Source (Designer, Csv, Fhir, Pdf, Copy), Header, Footer, ThirdParty, LicenceNote, ApprovedBy/At, ApprovalNote, PublishedAt, RetiredAt. **forms.Fields**: VersionId + Key, Sequence, Section, Label, Type, Required, Min, Max, ShowIfKey, ShowIfValue, Calculation, MapsTo, Help. **forms.FieldOptions**: VersionId + FieldKey + Sequence, Value, Score. **forms.Entries**: VersionId, PatientId, BookingId, Status (InProgress, Completed, Voided), StartedBy/At, CompletedBy/At, VoidReason. **forms.EntryValues**: EntryId + FieldKey, Value.

## 0.26.0 – Claims, Xero, EFTPOS and NHI/HPI (schema `claims`)
- **claims.Funders**: Code (unique), Name, Kind (Acc, Insurer, HealthNz), SubmitBy (File, Portal, Api), PriorApprovalRequired, ClaimsEmail, ProviderNumber, IsActive, Notes. 0.34.0: Api (Off, Simulator, Fhir), ApiUrl, ApiKeyProtected (protected), LastApiAt, LastApiError.
- **claims.PriorApprovals**: Number (unique PA-yyyy-nnnn), PatientId, BookingId, FunderId (→ Funders), MemberNumber, AccClaimNumber, Procedure, AmountRequested, Status (Draft, Requested, Approved, PartApproved, Declined, Expired), ApprovalReference, ApprovedAmount, ValidUntil, Notes, CreatedAt/By, DecidedAt/By, ExternalReference (the funder's reference when sent directly, 0.34.0).
- **claims.Claims**: Number (unique CL-yyyy-nnnnn), InvoiceId (unique while not WrittenOff), PatientId, FunderId, PriorApprovalId, MemberNumber, AccClaimNumber, Status (Draft, Ready, Submitted, Accepted, Rejected, PartPaid, Paid, WrittenOff), Amount, Paid, BatchId (→ ClaimBatches), SubmittedAt/By, ResponseAt, ResponseText, CreatedAt/By, ExternalReference and LastCheckedAt (direct claiming, 0.34.0). **claims.ClaimLines** (ClaimId + Sequence; Code, Description, Amount incl GST – snapshot of the invoice).
- **claims.ClaimBatches**: FunderId, FileName, Claims, Total, CreatedAt/By (the file is rebuilt from its claims when downloaded again).
- **claims.Remittances**: FunderId, FileName, FileHash (SHA-256, unique – no double import), LineCount, Matched, Total, ImportedAt/By. **claims.RemittanceLines** (RemittanceId + Sequence; ClaimReference, Amount, Outcome, Reason, ClaimId, Result).
- **claims.XeroSettings** (single row): Mode (Off, File, Api), SalesAccountCode, GstTaxType, NoGstTaxType, PaymentAccountCode, TenantId, ClientId, ClientSecretProtected, RefreshTokenProtected (protected; rotated each use), LastSyncAt, LastError. **claims.XeroExports** (Mode, Invoices, Payments, FileName, Errors, CreatedAt/By). **claims.XeroLinks** (SourceType Invoice/Payment + SourceId key; ExportId, XeroId, ExportedAt).
- **claims.TerminalTransactions**: InvoiceId, Amount, Provider (Manual, Simulator), TerminalId, MerchantReference (unique), Status (Pending, Approved, Declined, Cancelled, Failed), AuthCode, CardType, Last4 (4 digits only – never a card number), ResponseText, StartedAt/By, CompletedAt, PaymentRecorded. 0.34.0: Provider Windcave; IsRefund, RefundOfId (→ TerminalTransactions), Reason, Refunded (total refunded on a purchase).
- **claims.XeroContacts (0.34.0)**: Key (unique: name and email in capitals), Name, XeroContactId, How (Matched, Created), At.
- **claims.IdentitySettings** (single row): Mode (Off, Simulator, Live), NhiBaseUrl, HpiBaseUrl, TokenUrl (https), ClientId, ClientSecretProtected, LastOkAt, LastError. **claims.Settings** (single row): NextClaim, NextApproval, TerminalProvider, TerminalId, WindcaveUrl, WindcaveUser, WindcaveKeyProtected (0.34.0).

## 0.27.0 – Medicines and medicine safety (schema `meds`)
| Table | Purpose | Key columns |
|---|---|---|
| Ingredients | Active ingredients (NZMT substance names, lower case, unique) | Id, Name, NzmtId |
| IngredientAliases | Other names for an ingredient (brand, older, overseas), unique | Id, IngredientId → Ingredients, Alias |
| Medicines | Products as given: name/strength/form, usual route, source TDS/NZULM/Example, on the TDS list, active | Id, Name, NzmtId (unique when set), Source, OnFormulary, IsActive |
| MedicineIngredients | Ingredient strength per dose unit, or per PerMl mL for liquids | (MedicineId, IngredientId), Amount, Unit, PerMl |
| MedicineGtins | Pack barcodes (GTIN-14) | Gtin, MedicineId |
| ImportProfiles | Saved column layouts for monthly file imports | Id, Name (unique), Source, *Column, DeactivateMissing |
| ImportRuns | Each file import: rows, added, updated, made inactive, problems | Id, FileName, Source, ImportedAt |
| RuleSets | Versioned medicine rules; one Approved (filtered unique index) | Id, Version (unique), Status, IsExample, ApprovedBy/At, ApprovalNote |
| DoseRules | Dose limits per ingredient, route and age band | Id, RuleSetId, Code, Ingredient, Route, MinAgeYears, MaxAgeYears, Unit, MaxSingle, MaxDaily, MaxSinglePerKg, MaxDailyPerKg, MinIntervalHours, Severity |
| Groups | Allergy and interaction classes | Id, RuleSetId, Code, Name, AllergyClass, SameGroupSeverity |
| GroupMembers | Ingredient members and keywords of a group | (GroupId, Term), IsKeyword |
| CrossReactions | Allergy to one group that may apply to another | Id, RuleSetId, FromGroup, ToGroup, Severity, Message |
| Interactions | Two ingredients/groups with an effect and advice | Id, RuleSetId, Code, TermA, TermB, Severity, Effect, Advice |
| AllergyLinks | Patient allergy alert → ingredient or group:CODE | AlertId → patients.Alerts, PatientId → patients.Patients, Term |
| Settings | Single row: Mode (Off/Advise/Enforce), CheckRegularMedicines, DuplicateWithinMinutes | Id = 1 |
| Checks | Each check of a medicine for a patient | Id, PatientId → patients.Patients, EpisodeId → emr.Episodes, MedicationId → emr.MedicationsGiven, MedicineId → Medicines, Result, OverrideReason, RuleSetVersion, Mode, CheckedAt, CheckedBy |
| CheckFindings | What a check found | (CheckId, Sequence), Kind, Severity, Text, RuleRef |
| NzfReleases | Each imported NZF/NZFC PDF; one current per edition | Id, Edition, ReleaseNumber, ReleaseDate, Sha256, IsCurrent, ImportedAt |
| NzfMonographs | Drug monographs of the current releases | Id, ReleaseId, Name, BaseName, Synonyms, Indications … PatientAdvice, OtherSections |
| NzfDoses | Dosing lines as published, with limits read from them | (MonographId, Sequence), Indication, Route, RouteCodes, Population, Dose, ages, weights, MaxSingle, MaxSinglePerKg, MaxDaily, MaxDailyPerKg, IntervalHours |
| NzfPreparations | Forms and strengths listed in a monograph | (MonographId, Sequence), Form, Strength, Subsidy |
| NzfSettings | Single row: download addresses, automatic download, watched folder, last check | Id = 1 |
DoseRules also has MinWeightKg / MaxWeightKg (body-weight band).

0.93.0 (ADR 0110) adds reaction reports: **ReactionReports** (Number RR00001 unique; PatientId → patients.Patients and AlertId → patients.Alerts, foreign keys in 90-reporting.sql; Seriousness is the sum of 1 Death, 2 LifeThreatening, 4 Hospital, 8 Disabling, 16 BirthDefect, 32 OtherImportant, and 0 = not serious; ChangedSinceSent = a follow-up is due), **ReactionMedicines** ((ReportId, Sequence); rows are replaced on every save), **ReactionSends** (one row per report sent; never changed, and they stop the report from being deleted), **ReactionCounters** (one row; the row is locked while a number is taken) and Settings.ReactionReportEmail (default carmreport@health.govt.nz). Reactions of research participants are in tsaf, not here.

## 0.28.0 – Bookings from specialists' rooms (schema `ebookings`)
| Table | Purpose | Key columns |
|---|---|---|
| Requests | Booking requests from the rooms: patient as sent, specialist, procedure, funding, dates, pre-op details, status, decision | Id, Number (unique), Status, Source (Portal/File/Hl7), ExternalRef, SpecialistId → core.Clinicians, PatientId → patients.Patients (once matched), ProcedureItemId → core.Procedures, ReferralId → referrals.Referrals, WaitlistEntryId → referrals.Waitlist |
| Files | Letters, consent and results sent with a request, encrypted at rest; filed in the patient record on acceptance | Id, RequestId → Requests, Category, FileName, ContentType, SizeBytes, Content, PatientDocumentId → patients.Documents |
| Messages | Questions and answers between the booking office and the rooms | Id, RequestId → Requests, FromTds, Author, Text, At |
| Settings | Next number, watched folder, email the rooms, largest file, instructions for the rooms, last folder check | Id = 1 |

## 0.29.0 – E-consent and patient education (schema `consent`)
| Table | Purpose | Key columns |
|---|---|---|
| Sheets | Procedure information sheets, one row per version | Id, Code + Version (unique), Status (Draft/Published/Retired), Name, ProcedureWords, About, Benefits, Alternatives, NoTreatment, Anaesthetic, Preparation, Recovery, UpdatedBy, ApprovedBy/At, RetiredAt |
| Risks | Risks on a sheet | Id, SheetId → Sheets, Order, Text, Frequency (Common/Uncommon/Rare/VeryRare), Serious |
| Links | Videos and web pages on a sheet | Id, SheetId → Sheets, Order, Title, Url |
| Consents | Consent for one booking: the sheet as read (Snapshot JSON), link, signature, confirmation, withdrawal | Id, Number (unique), PatientId → patients.Patients, BookingId → theatre.Bookings, SheetId → Sheets, Status, Method (Online/Paper), ClinicianId → core.Clinicians, ExtraRisks, TokenHash, LinkExpiresAt, FailedAttempts, LockedUntil, SectionsRead, Signer, SignerName, SignerRelationship, Interpreter, SignatureImage (encrypted), SignedAt, DocumentId → patients.Documents, ConfirmedAt/By, WithdrawnAt/By/Reason |
| Questions | Patient questions and the team's answers | Id, ConsentId → Consents, Text, AskedAt, Answer, AnsweredAt, AnsweredBy |
| Settings | Next number, public web address, link days, booking gate, days ahead for "To prepare" | Id = 1 |

## 0.31.0 – Prescribing and barcode medicine checks (schema `rx`)
| Table | Purpose | Key columns |
|---|---|---|
| Settings | Barcode check mode (Off/Advise/Enforce), warn without order, prescription sending (Off/Simulator/Nzeps), NZePS address/client id/key (protected), HPI facility id, copy folder, next prescription number | Id = 1 |
| Prescribers | Who may prescribe | Id, UserName (unique), Name, HpiCpn, Registration, Scope, IsActive |
| Orders | Medicine orders on the episode's chart | Id, PatientId → patients.Patients, EpisodeId → emr.Episodes, MedicineId → meds.Medicines, Medicine, Dose, Route, Kind (Once/Regular/AsNeeded), Frequency, Indication, Notes, Status (Active/Given/Stopped), PrescribedAt/By, StoppedAt/By, StopReason, TimesGiven, LastGivenAt |
| Scans | One barcode check when a medicine was about to be charted | Id, PatientId, EpisodeId, OrderId → Orders, MedicationId → emr.Medications, Medicine, At, User, Mode, PatientScanned, PatientMatched, PackScanned, Gtin, Batch, Expiry, Serial, PackMatched, Result (Clear/Warnings/Overridden/Stopped), OverrideReason, Findings |
| Prescriptions | Take-home prescriptions | Id, Number (unique, RX000001), NzepsId (unique, 18 characters), PatientId → patients.Patients, EpisodeId → emr.Episodes, PrescriberId → Prescribers, Status (Draft/Signed/Sent/Failed/Cancelled), Note, CreatedAt/By, SignedAt, SentAt, SendReference, SendError, CancelledAt/By, CancelReason, TimesPrinted |
| Items | Medicines on a prescription | Id, PrescriptionId → Prescriptions, MedicineId → meds.Medicines, Medicine, NzmtId, Directions, Quantity, Unit, Repeats, Controlled |

## 0.30.0 – Online payments and statements (schema `payments`)
| Table | Purpose | Key columns |
|---|---|---|
| Settings | Provider (Off/Simulator/Windcave), public web address, link days, minimum part-payment, Windcave address/user/key (protected), statement minimum and message, next statement number | Id = 1 |
| Links | Secret payment links (hash only) for one invoice or one statement | Id, PatientId → patients.Patients, InvoiceId → billing.Documents, StatementId → Statements, TokenHash (unique), Status (Open/Paid/Cancelled), CreatedAt/By, ExpiresAt, LastOpenedAt, FailedAttempts, LockedUntil, CancelledAt/By |
| Payments | Each online payment attempt | Id, PayLinkId → Links, PatientId → patients.Patients, Amount, Status (Started/Approved/Declined/Cancelled/Failed), Provider, SessionId, MerchantReference (unique), CardType, Last4, AuthCode, ResponseText, StartedAt, CompletedAt, NeedsAttention, AttentionReason, ResolvedAt/By/Note |
| Allocations | How an approved payment was split over invoices (one Billing payment each) | Id, OnlinePaymentId → Payments, InvoiceId → billing.Documents, InvoiceNumber, Amount |
| Runs | Statement runs | Id, StatementDate, CreatedAt/By, Count, Total, SentAt/By |
| Statements | One patient's statement: invoices owing on the statement date (Snapshot JSON) | Id, RunId → Runs, Number (unique, ST000001), PatientId → patients.Patients, StatementDate, TotalDue, Overdue, Delivery (Email/Sms/Post), Status (Prepared/Sent/Printed/NotSent), SentAt, Note |

## 0.37.0 – Imaging (PACS) (schema `imaging`)
| Table | Purpose | Key columns |
|---|---|---|
| Requests | Imaging requests made in BrightPAS (accession numbers for the radiology form or a later worklist) | Id, PatientId → patients.Patients, BookingId → theatre.Bookings, AccessionNumber (unique, X + yyMMdd + 4 digits), StudyInstanceUid, Modality, Examination, BodyPart, ClinicalNotes, WantedOn, Status (Requested/Done/Cancelled), StudyId, RequestedAt/By, CancelledAt/By |
| Studies | One DICOM study | Id, StudyInstanceUid (unique), Status (Unmatched/Filed/Deleted), PatientId → patients.Patients, BookingId → theatre.Bookings, RequestId → Requests, MatchedBy (Accession/PatientIdAndBirthDate/Person), AccessionNumber, StudyDate, Description, Modalities, BodyPart, ReferringPhysician, Institution, FilePatientId/Name/BirthDate/Sex (as in the images), Source (Upload/Folder/Network/Demo), ReceivedAt/By, FiledAt/By, ImageCount, Bytes, Report, ReportAt/By, DeletedAt/By/Reason |
| Series | DICOM series in a study | Id, StudyId → Studies, SeriesInstanceUid (unique), Modality, SeriesNumber, Description, BodyPart, ImageCount |
| Images | One DICOM object; the original file is in the imaging folder | Id, StudyId, SeriesId → Series, SopInstanceUid (unique), SopClassUid, InstanceNumber, Rows, Columns, Frames, Photometric, TransferSyntax, Viewable, WindowCentre, WindowWidth, PixelSpacing, FileName, Bytes, Sha256, ReceivedAt |

## 0.32.0 – Refunds, payment plans and overdue reminders (tables in `payments`)
- **payments.Refunds** – Card refunds of online payments. Id, Number (unique, RF000001), OnlinePaymentId → Payments, PatientId → patients.Patients, Amount, FromUnapplied, Reason, Status (Done/Failed), ProviderReference, Error, AppliedTo, CreatedAt/By
- **payments.Plans** – Payment plans. Id, Number (unique, PP000001), PatientId → patients.Patients, Total, Instalment, Frequency (Weekly/Fortnightly/Monthly), FirstDue, PaidAtStart, Status (Active/Completed/Cancelled), Note, CreatedAt/By, EndedAt/By, EndReason, LastReminderFor
- **payments.PlanInvoices** – Invoices on a plan. Id, PlanId → Plans, InvoiceId → billing.Documents (unique per plan)
- **payments.Overdue** – Overdue reminders sent (once per invoice and stage). Id, InvoiceId → billing.Documents, PatientId → patients.Patients, InvoiceNumber, Stage (1/2), Balance, SentAt, Messages

## 0.39.0 – Ward & nursing (schema `nursing`)
| Table | Purpose | Key columns |
|---|---|---|
| Settings | One row: staffing ratios and times | TheatreNurses, AnaestheticTechnicians, Stage1PatientsPerNurse, SedationPatientsPerNurse, WardPatientsPerNurse, AdmitMinutesBefore, Stage1Minutes*/Stage2Minutes* (General/Regional/Sedation/Local), ExtraCareAge, ExtraCareFactor, MinimumNurses, WardPlaces, LateDischargeMinutes, DietOrderRequired, DueSoonDays |
| Handover | Handover notes (ISBAR) | Id, PatientId → patients.Patients, BookingId → theatre.Bookings, Date, Area, Priority (Routine/Watch/Urgent), Situation, Background, Assessment, Recommendation, Ongoing, WrittenAt/By, AcknowledgedAt/By, EndedAt/By |
| Diets | Food and drink order per booking | Id, BookingId (unique) → theatre.Bookings, PatientId → patients.Patients, Diet, Extras, Drink, NilByMouth, Notes, OrderedAt/By, ServedAt/By |
| Discharges | Expected home time and delay reason per booking | Id, BookingId (unique) → theatre.Bookings, PatientId, ExpectedAt, ExtraCare, DelayReason, DelayNote, UpdatedAt/By |
| Templates / Steps | Versioned nursing pathways and their steps | Id, Name, Match, Version, Status (Draft/Approved/Retired), Notes, CreatedAt/By, ApprovedAt/By; Steps: TemplateId, Phase, Order, Text, Required, PatientText, PolicyLink |
| Pathways / Entries | A pathway in use for a booking; each step marked | Id, BookingId → theatre.Bookings, PatientId → patients.Patients, TemplateId, TemplateName, Version, Status (Active/Completed/Stopped), StopReason, StartedAt/By, EndedAt/By; Entries: PatientPathwayId, StepId, AddedText, Outcome (Done/NotDone/NotApplicable), VarianceCause, Note, At, By |
| ItemTypes / StaffItems | Kinds of staff record and each person's records | Name, Category, RenewMonths, RequiredFor (roles), Skill, IsActive; StaffItems: StaffId → roster.Staff, TypeId, AchievedOn, ExpiresOn, Reference, Hours, Cost, Notes, IsActive, RecordedAt/By |
| StaffHealth | Confidential staff health (own permission; reads audited) | Id, StaffId → roster.Staff, Kind, Date, Details, FollowUpOn, ClosedOn, RecordedAt/By |
| LoanItems / Loans | Equipment lent to patients | Name, Category, AssetTag (unique), Status (Available/OnLoan/Withdrawn), Notes, Withdrawn*; Loans: ItemId, PatientId → patients.Patients, BookingId → theatre.Bookings, LoanedAt/By, DueBack, ReturnedAt/By, ReturnCondition, Notes |
| CareServices | Allied health and specialist nurse services | Id, Name (unique), Discipline (AlliedHealth/SpecialistNurse), Activities, SiteId → core.Sites (blank = all), IsActive |
| CareReferrals | Referrals to a service | Id, ServiceId → CareServices, PatientId → patients.Patients, BookingId → theatre.Bookings, Priority (Routine/Soon/Urgent), Reason, ReferredAt/By, Status (Waiting/Seeing/Closed/Declined), AssignedTo, ClosedAt/By, Outcome |
| CareInterventions | Contacts (interventions) | Id, ServiceId, ReferralId → CareReferrals, PatientId (blank for a group), BookingId, SiteId → core.Sites, Date, Activity, Minutes, GroupSize, Completed, NotDoneReason, Consumables, ConsumablesCost, Notes, Clinician, RecordedAt |
| (0.39 campus columns) | Campus on settings, unit handover notes, loan items; roster Shifts and Templates | SiteId → core.Sites; blank = every campus. Settings.SiteId unique (row with none = default) |

0.32.0 also adds: Settings – NextRefundNumber, NextPlanNumber, AutoStatementDay, AutoSendStatements, OverdueFirstDays, OverdueSecondDays, IncludeShortfalls, PlanReminderDays, LastAutomationOn; Links – PlanId → Plans; Payments – TransactionId, Refunded; Allocations – Refunded.

## 0.53.0 – Pre-admission consent, confirmed on admission (schema `consent`)
- **consent.Consents** adds: AdmissionSignerName, AdmissionSignature (encrypted PNG), AdmissionSignedOnPaper, AdmissionClinician (clinician doing the procedure), AdmissionItemsCovered (keys gone through), AdmissionInterpreter, ObserversAgreed (null = not asked), TissueWish, AnaesthetistName, AnaestheticNote, AnaestheticConfirmedAt/By. Status Signed = pre-admission consent; Confirmed = confirmed on admission (ConfirmedAt/By).
- **consent.Settings** adds: RequireConfirmBeforeTheatre (off), AdmissionItems (default condition,options,risks,recovery,costs,who,tissue,questions – per country), MinDaysBefore (default 1).

## 0.54.0 – Emergency department (schema `ed`, licence "ed")
- **ed.Attendances:** Number (ED000001…, unique), PatientId, SiteId (optional), ArrivedAt, ArrivalMode (WalkIn/Ambulance/Helicopter/Police/Referral/Other), PresentingComplaint, TriageCategory (1–5), TriagedAt/By, TriageNote, Bay, Clinician, SeenAt/By, Status (Waiting/InTreatment/AwaitingBed/Departed), DecisionAt, ReferredTo (team, ward or hospital), Outcome (Discharged/Admitted/Transferred/LeftWithoutBeingSeen/LeftAgainstAdvice/Died), OutcomeNote, DepartedAt/By, CreatedAt/By.
- **ed.Settings** (one row): NextNumber, ScaleName (default Australasian Triage Scale), TargetMinutes (comma list for categories 1–5, default 0,10,30,60,120), StayTargetHours (default 6), Bays (comma list), UpdatedAt/By.

## 0.55.0 – Bed management and admissions (schema `beds`, licence "beds")
- **beds.Wards:** Code (unique, upper case), Name, SiteId (optional), Specialty, IsActive, SortOrder.
- **beds.Beds:** WardId, Code (unique per ward), Features, State (Available/Occupied/Cleaning/Closed), ClosedReason, StateSince, IsActive, SortOrder.
- **beds.Admissions:** Number (AD000001…, unique), PatientId, Source (Emergency/Elective/Theatre/Clinic/Transfer/Direct), EdAttendanceId (ED visit, optional), Specialty, Consultant, Reason, Needs, Status (Requested/Admitted/Discharged/Cancelled), RequestedAt/By, WardId, BedId, AdmittedAt/By, ExpectedDischarge (date), DischargedAt/By, Destination (Home/OtherHospital/CareFacility/Hospice/SelfDischarge/Died/Other), DischargeNote, CancelReason.
- **beds.Moves:** AdmissionId, FromBedId (null on admission), ToBedId, At, By, Reason – the ADT history.
- **beds.Settings** (one row): NextNumber, RequestWaitHours (default 4), OccupancyWarnPercent (default 85), UpdatedAt/By.

## 0.56.0 – Outpatients and telehealth (schema `opd`, licence "outpatients")
- **opd.Clinics:** Code (unique, upper case), Name, Specialty, Clinician, Location, SiteId (optional), DefaultMode (InPerson/Video/Phone), NewMinutes (default 30), FollowUpMinutes (default 15), IsActive.
- **opd.Sessions:** ClinicId, Date, Start, End, Clinician, Status (Open/Cancelled), CancelReason, CreatedAt/By.
- **opd.Appointments:** Number (OP000001…, unique), SessionId, ClinicId, PatientId, StartsAt, Minutes, Kind (New/FollowUp/Procedure), Mode, Reason, VideoRoom, Status (Booked/Arrived/InConsult/Completed/DidNotAttend/Cancelled), ArrivedAt, SeenAt/By, CompletedAt/By, Outcome (Discharged/FollowUp/AddedToWaitingList/AdmissionRequested/ReferredOn), FollowUpWeeks, OutcomeNote, CancelReason, CreatedAt/By, UpdatedAt/By.
- **opd.Settings** (one row): NextNumber, VideoUrlTemplate (https, contains {room}), FollowUpLookAheadDays (default 28), UpdatedAt/By.

## 0.57.0 – Pharmacy (schema `pharm`, licence "pharmacy")
- **pharm.Items:** Code (unique, upper case), Name, Form, Strength, Unit, PackSize, IsControlled, ReorderLevel (units in a pharmacy store), MedicineId (optional, medicines catalogue), IsActive.
- **pharm.Locations:** Code (unique), Name, Kind (Pharmacy/Ward/Theatre/Clinic/Other), SiteId (optional), IsActive.
- **pharm.Batches:** ItemId, BatchNumber (unique per item, upper case), Expiry.
- **pharm.Stock:** LocationId, ItemId, BatchId (unique per location), Quantity.
- **pharm.Movements:** At, By, Witness (controlled drugs), Kind (Receive/Transfer/Dispense/Waste/AdjustUp/AdjustDown), ItemId, BatchId, FromLocationId, ToLocationId, Quantity (positive), FromBalance/ToBalance (item total at that location after the movement – the controlled drug register), PatientId, RequestId, Reference (supplier/order or request number), Note (reason).
- **pharm.Requests:** Number (PH000001…, unique), PatientId, ItemId, Quantity, Directions, Source (Ward/Discharge/Outpatient/Emergency/Theatre/Other), Urgent, LocationId (stock taken from), Status (Requested/Checked/Dispensed/Collected/Rejected/Cancelled), RequestedAt/By, CheckedAt/By, CheckNote, DispensedAt/By, Witness, CollectedAt/By, CancelReason.
- **pharm.Settings** (one row): NextNumber, ExpiryWarnDays (default 90), RequireCheck (default on), TurnaroundMinutes (default 120), UpdatedAt/By.

## 0.77.0 – Quality, costing and population health (schemas `dq`, `bench`, `cost`, `reg`, `pop`; licences "dataquality", "benchmarking", "costing", "registries", "pophealth")
- **dq.Runs:** FromDay, ToDay, Score, Checked, Failed, At, By. **C** · **dq.Results:** RunId, Dataset, Rule, Name, Kind (Complete/Valid/Consistent), Checked, Failed, Score, Examples (record numbers to fix). **R**
- **bench.Benchmarks:** Indicator, PeerGroup, FromDay (unique together), ToDay, Value (per 100), Better (Lower/Higher), Source, IsDemo, ImportedAt/By. **P**
- **cost.Rates:** Code (unique), Name, Driver (TheatreMinute/TheatreCase/BedDay/Admission/EdAttendance/EdHour), Rate, Pool, Active, UpdatedAt/By. **C** · **cost.Runs:** FromDay, ToDay, Events, Cost, Revenue, At, By. **C** · **cost.Results:** RunId, PatientId, Kind (Theatre/Admission/Emergency), Reference, Day, Label, Lines, Cost, Revenue. **R**
- **reg.Submissions:** Registry (JOINT/HERNIA/ENDO), PatientId, BookingId, Procedure, OperationDate, Answers (JSON), Status (Draft/Ready/Sent/Excluded), Problems, ExcludedReason, CreatedAt/By, UpdatedAt/By, SentAt/By, Batch. **R**
- **pop.Programmes:** Code (unique), Name, Kind (Screening/FollowUp/Vaccine), Sex (Female/Male/null), MinAge, MaxAge, IntervalMonths, DoneWords, AfterWords, IsActive, UpdatedAt/By. **C** · **pop.Done:** PatientId, Programme, Day, Where, At, By. **R** · **pop.Needs:** PatientId, Need (Housing/Food/Transport/Money/Isolation/Safety/Caring/Other), Status (Open/Referred/Resolved), ReferredTo, Notes, CreatedAt/By, UpdatedAt/By. **R** · **pop.Lists:** Name, Programme, CreatedAt/By. **C** · **pop.Items:** ListId, PatientId (unique together), Reason, Status (ToContact/Contacted/Booked/Declined/Unreachable), Attempts, Notes, UpdatedAt/By. **R**
- **ph.Notifications (0.77 additions):** Source (Clinician/Lab), SourceRef (lab number/test + condition, so a result is notified once). · **ph.Settings (0.77 additions):** AutoFromLabs (off by default), ElectronicFormat (HL7v2/FHIR), LabsScannedAt.

## 0.76.0 – Reporting platform (schemas `rpt`, `dw`, `gov`, `ret`; licences "reports", "warehouse", "governance", "returns")
- **rpt.Reports:** Name, Dataset, Definition (JSON), Owner, Shared, CreatedAt, UpdatedAt. **C** · **rpt.Runs:** ReportId, Dataset, Rows, Exported, At, By. **C**
- **dw.Settings** (one row): NightlyLoad (default off), DaysBack (7), LoadHour (2), LastLoadedFor. **C** · **dw.Facts:** Day, Dataset, Dimension, Member (unique together), Count, Amount (aggregates, no patient detail). **C** · **dw.Loads:** FromDay, ToDay, Facts, StartedAt, FinishedAt, By, Problems. **C**
- **gov.Catalogue:** Dataset (key), Classification (Public/Internal/Confidential/Restricted), Owner, Steward, RetentionYears, LawfulBasis, Notes, UpdatedAt/By. **C** · **gov.Requests:** Dataset, RequestedBy, Purpose, Status (Pending/Approved/Declined/Withdrawn), RequestedAt, DecidedBy/At, ExpiresOn, Note. **C**
- **ret.Returns:** Format (AU-APC/UK-APC/US-IP), FromDay, ToDay, Status (Draft/Ready/Submitted/Withdrawn), Records, ProblemCount, Problems, FileText (patient-level return file), CreatedAt/By, SubmittedAt/By, Reference. **R**

## 0.75.0 – Interoperability (schemas `xchg`, `term`, `ehr`; licences "exchange", "terminology", "openehr")
- **xchg.Settings** (one row): Network (NzHie/AuMyHealthRecord/UkGpConnect/UsTefca/Other), Endpoint (https), Enabled (default off). **C** · **xchg.OptOuts:** PatientId (unique), Reason, At, By. **R**
- **xchg.Shares:** PatientId, Kind (Summary/Discharge), Destination, Document (FHIR Bundle JSON), Status (Ready/Sent/Failed/Withdrawn), CreatedAt/By, SentAt, Error. **R**
- **xchg.Received:** PatientId (when matched), MatchedBy (NHI/National number/Manual/None), Source, Document, Summary (plain lines), Status (New/Reviewed/Rejected), ReceivedAt/By, ReviewedAt/By, Note. **R**
- **term.Systems:** Code (unique, e.g. SNOMED), Name, Uri, Version, IsDemo. **P** · **term.Concepts:** SystemId, Code (unique per system), Display, Parent (code), Active. **P** · **term.ValueSets:** Name (unique), Purpose. **P** · **term.Members:** ValueSetId, SystemId, Code. **P** · **term.Maps:** FromSystemId, FromCode, ToSystemId, ToCode, Relationship (Equivalent/Broader/Narrower/Related). **P**
- **ehr.Settings** (one row): CdrUrl (https), Enabled (default off), SystemId. **C** · **ehr.Ehrs:** PatientId (unique), EhrId (unique). **R** · **ehr.Compositions:** PatientId, Template, Json (FLAT), Status (Ready/Sent/Failed), CreatedAt/By, SentAt, Uid, Error. **R**

## 0.74.0 – Flow, community and care (schemas `flow`, `comm`, `eol`, `pastoral`; licences "flow", "community", "endoflife", "pastoral")
- **flow.Escalations:** Level (Normal/Busy/Pressure/Critical), Reason, Actions, At, By. The newest row is the current level. **I**
- **comm.Enrolments:** PatientId, Kind (VirtualWard/HomeCare), Programme, StartedOn, EndedOn, Status (Active/Escalated/Discharged; one not discharged per patient), Plan, EscalationPlan, Lead. **R** · **comm.Contacts:** EnrolmentId, Kind (HomeVisit/Phone/Video), DueAt, DoneAt/By, Note. **R** · **comm.Readings:** EnrolmentId, Kind (HeartRate/SpO2/Temperature/RespRate/Systolic/Weight), Value, At, Warning, By. **R**
- **eol.CarePlans:** PatientId (unique), Wishes, PreferredPlace, Spokesperson, DocumentRef, ReviewedOn. **R** · **eol.ResusOrders:** PatientId, Decision (ForCpr/NotForCpr), Limits, Reason, DiscussedWith, MadeBy/At, ReviewOn, Status (Active/Ended), EndedBy/At, EndReason. **R**
- **eol.Deaths:** PatientId (unique), DiedAt, Place, Expected, VerifiedBy/At, CoronerReferred, CertifiedBy, MortuaryIn, MortuaryPlace, ReleasedAt, ReleasedTo, Notes. **R** · **eol.Donations:** PatientId, Kind (Organ/Tissue/Eye), ReferredAt/By, Coordinator, Outcome (Pending/Proceeded/NotSuitable/Declined), Note. **R**
- **pastoral.Requests:** PatientId, Faith, Request, Urgent, Status (Open/Visited/Closed), RequestedAt/By, VisitedAt/By, Note. **R** · **pastoral.Volunteers:** Name, Phone, Roles, CheckedOn, CheckExpires, IsActive. **P** · **pastoral.Shifts:** VolunteerId, Date, Hours, Area. **I** · **pastoral.Feedback:** Kind (Compliment/Survey), Area, Rating (1–5), WouldRecommend, Comment, StaffNamed, PatientId (optional), At, By. **R**

## 0.73.0 – Apps and devices (schemas `sapp`, `kiosk`, `ncall`; licences "staffapp", "kiosk", "nursecall")
- **sapp.Conversations:** Subject, PatientId, CreatedAt/By, LastAt. **sapp.Members:** ConversationId, UserName (unique per conversation), LastReadAt. **sapp.Messages:** ConversationId, At, By, Text. **R**
- **sapp.OnCall:** Team, Date (unique per team), UserName, Backup, UpdatedAt/By. **I**
- **sapp.Pages:** Team, To, Priority (Routine/Urgent/Emergency), Message, PatientId, CallBack, Status (Sent/Acknowledged/Escalated/Cancelled), SentAt/By, AckAt/By, EscalatedTo/At. **R**
- **kiosk.Places:** Name (unique), Directions, Match (clinic name text), IsActive. **P** · **kiosk.CheckIns:** PatientId, At, Kiosk, Detail, Arrived, PlaceName. **R** · **kiosk.Interpreters:** PatientId, Language, NeededAt, Minutes, For, InPerson, Status (Requested/Booked/Done/Cancelled), Interpreter. **R**
- **ncall.Calls:** Location, Kind (Call/Bathroom/StaffAssist/Emergency), RaisedAt, AnsweredAt/By, Source. **I** · **ncall.Tags:** Code (unique), Kind (Staff/Patient/Equipment), Label, PatientId, IsActive, Zone, SeenAt. **I** · **ncall.Sightings:** TagId, Zone, At. **I** · **ncall.Readings:** PatientId, Kind (HeartRate/SpO2/Temperature/RespRate), Value, At, Device, Warning. **R**

## 0.72.0 – Surgical and clinic packs (schema `pack`; licence "packs")
- **pack.Records:** PatientId, Pack (gynae/gensurg/endoscopy/urology/ortho/ent/eye/plastics/vascular/paeds/dental/physio), Form, Answers (JSON), Score, Result, Warnings, Note, At, By. **R**
- **pack.Settings:** Pack (key), IsOn, UpdatedAt/By. Packs are on unless a row turns them off. **P**

## 0.71.0 – Medical specialties 2 (schemas `ren`, `bb`, `card`, `med`; licences "renal", "bloodbank", "cardiology", "medicine")
- **ren.Patients:** PatientId (unique), Modality (Haemodialysis/Haemodiafiltration/Peritoneal), Access, DryWeightKg, Days (Mon,Wed,Fri), Shift, Chair, Notes, Status (Active/Transplanted/Stopped/Died), UpdatedAt/By.
- **ren.Sessions:** RenalPatientId, Date (unique per patient), Chair, PreWeightKg, PostWeightKg, Minutes, PreSystolic, PostSystolic, PreUrea, PostUrea, Urr, KtV, Complications, Warnings, At, By.
- **bb.Groups:** PatientId, BloodGroup (e.g. O Neg), AntibodiesFound, Antibodies, SampleAt, ValidUntil (+72 h), SpecialRequirements, At, By.
- **bb.Units:** UnitNumber (unique), Product (RedCells/Plasma/Platelets/Cryoprecipitate), BloodGroup, Expires, Status (Available/Reserved/Issued/Transfused/Returned/Discarded), PatientId, Note, ReceivedAt/By.
- **bb.Transfusions:** PatientId, UnitId, UnitNumber, Product, Indication, Status (Issued/Started/Completed/Stopped/Returned), IssuedAt/By, CheckedBy, SecondCheckBy, StartedAt, EndedAt, VolumeMl, Reaction, Note.
- **bb.Observations:** TransfusionId, At, Stage (Before/15 minutes/Hourly/End), Temperature, Pulse, Systolic, RespRate, Warnings, By.
- **card.Procedures:** PatientId, Kind (Ecg/Echo/ExerciseTest/Holter/Angiogram/Pci/Pacemaker/Icd/Cardioversion/Ablation), Date, Rhythm, Lvef, Findings, Operator, Warnings, At, By.
- **card.Devices:** PatientId, Kind, Maker, Model, Serial, Implanted, MriConditional, CheckMonths, LastCheck, NextCheck, IsActive, Note, UpdatedAt/By.
- **card.Scores / med.Scores:** PatientId, Kind, Answers (JSON), Score or Value, Result, Advice, At, By.

## 0.70.0 – Medical specialties 1 (schemas `mat`, `icu`, `onc`, `mh`; licences "maternity", "icu", "oncology", "mentalhealth")
- **mat.Pregnancies:** PatientId, LastPeriod, DueDate, DatedByScan, Gravida, Parity, Carer, RiskFactors, Status (Antenatal/Delivered/Ended), EndReason, CreatedAt/By.
- **mat.Visits:** PregnancyId, Date, GestationDays, Systolic, Diastolic, FundalHeightCm, FetalHeartRate, UrineProtein (0–4), ReducedMovements, Note, Warnings, At, By.
- **mat.Births:** PregnancyId, BornAt, GestationDays, Mode (Vaginal/Assisted/Caesarean), BabySex, WeightGrams, Apgar1, Apgar5, BloodLossMl, Note, BabyPatientId (patients.Patients), Warnings, RecordedAt/By.
- **icu.Stays:** PatientId, Bed, Reason, AdmittedAt/By, Status (Admitted/Discharged/Died), EndedAt/By, Destination.
- **icu.Scores:** StayId, Day (unique per stay), the day's worst PaO2/FiO2, Ventilated, Platelets, Bilirubin, MeanArterialPressure, Vasopressors (0–3), Gcs, Creatinine, UrineMlPerDay; parts Respiration, Coagulation, Liver, Cardiovascular, Neurological, Renal and Total; At, By.
- **icu.Fluids:** StayId, At, Ml (+ in, − out), What, By.
- **onc.Regimens / onc.RegimenDrugs:** Name (unique), Tumour, Cycles, IntervalDays, IsActive, UpdatedAt/By; drugs (Drug, Dose, PerSquareMetre, Route, Days, Sort).
- **onc.Plans:** PatientId, RegimenId, RegimenName, Intent, HeightCm, WeightKg, BodySurfaceArea, StartOn, Cycles, IntervalDays, Status (Active/Completed/Stopped), EndReason, CreatedAt/By, ApprovedAt/By (second clinician).
- **onc.Cycles:** PlanId, Number (unique per plan), Date, Status (Given/Delayed/Reduced/Omitted), DosePercent, ToxicityGrade (0–5), Toxicity, Note, At, By.
- **onc.Mdts:** PatientId, Date, Tumour, Question, Outcome, Attendees, At, By.
- **mh.Episodes:** PatientId, StartedOn, Team, LegalStatus, LegalReviewDue, Observation (General/Intermittent/Continuous), KeyWorker, Status (Open/Closed), ClosedAt, CloseReason, CreatedAt/By.
- **mh.Risks:** EpisodeId, SelfHarm, Others, Vulnerability (Low/Medium/High), Plan, ReviewBy, At, By.
- **mh.Honos:** EpisodeId, Items (12 scores, comma list), Total, Stage (Admission/Review/Discharge), At, By.
- **mh.Leave:** EpisodeId, From, Until, Conditions, ApprovedBy, ReturnedAt, ReturnNote.

## 0.69.0 – Orders and decision support (schema `ord`, licence "orders")
- **ord.Sets / ord.SetItems:** order sets (Name unique, Description, Specialty, IsActive) and their items (Kind Lab/Imaging/Medicine/Nursing/Referral/Diet/Other, Code = catalogue code in LIS/RIS/pharmacy, Text, Detail, Selected, Sort).
- **ord.Orders:** Number (OR000001, unique), PatientId, Kind, Code, Text, Detail, Priority (Routine/Urgent/Stat), Status (Requested/Sent/Done/Cancelled), SetId, OrderedAt/By, SentTo (lis/radiology/pharmacy), SentId, SentNumber, SendNote, EndedAt/By, EndReason.
- **ord.Pathways / ord.PathwaySteps:** pathway (Name unique, Description, IsActive) and steps (Day, Text, Sort). Steps are fixed once a patient is on the pathway.
- **ord.PatientPathways / ord.StepRecords:** PatientId, PathwayId, StartedOn, Status (Active/Completed/Stopped), Started/Ended by/at, EndReason; step records (StepId, Variance, Note, At, By; one per step).
- **ord.Assessments:** PatientId, Kind (Vte/Falls/Sepsis/Readmission), At, By, Answers (JSON), Score, Level (Low/Medium/High), Advice.
- **ord.Alerts:** PatientId, Kind, Level, Message, AssessmentId, RaisedAt, AckAt/By, AckNote.
- **ord.Settings** (one row): AlertsOn (on), AssessmentHours (24), SendToModules (on), NextNumber.

## 0.68.0 – Multi-hospital (schema `core`)
- **core.Sites** gains Code (12, unique when set), TimeZone (IANA name, empty = organisation's), Currency (ISO code, empty = organisation's).
- **core.StaffSites:** UserName, SiteId (core.Sites), IsHome. Unique (UserName, SiteId). No rows = works at every hospital.
- **core.Settings** `hospitals.separate` = on/off (off).

## 0.67.0 – Full DICOM services (schema `dcm`, licence "dicom")
- **dcm.Nodes:** Name, AeTitle (unique, 16), Host, Port, UseTls, MaySend, MayQuery, MayRetrieve, IsActive, LastEchoAt/Ok/Message, UpdatedAt/By.
- **dcm.Mpps:** SopInstanceUid (unique), AccessionNumber, StudyInstanceUid, Modality, PatientId (DICOM patient ID text), Description, Station (AE), Status (InProgress/Completed/Discontinued), StartedAt, EndedAt, Images, Reason, RequestId (imaging.Requests).
- **dcm.Activity:** At, Direction (In/Out), Operation, Party (AE and address or user), Ok, Count, Detail. Kept 90 days.
- **dcm.Settings** (one row): Enabled (off), AeTitle (BRIGHTPAS), Port (11113), Tls, Certificate, DicomWeb (off), WorklistModalities, UpdatedAt/By.

## 0.66.0 – Records and continuity (schema `rec`, licence "records")
- **rec.CoverSheets:** Code (BP- + 8, unique), PatientId, Category, Title, CreatedAt/By, UsedByItemId.
- **rec.ScanItems:** FileName, ContentType, SizeBytes, Sha256 (unique), Source (upload/folder), Content (**Restricted:** encrypted), Status (Waiting/Filed/Rejected), CoverCode, PatientId, DocumentId (documents), Note, ReceivedAt/By, DoneAt/By.
- **rec.Downtimes:** Kind (Planned/Unplanned), Reason, ReadOnly, StartedAt/By, EndedAt/By, Notes.
- **rec.RecoveryItems:** DowntimeId, PatientId, What, AddedAt/By, DoneAt/By.
- **rec.Rules:** Country, Name, Basis (LastContact/UntilAge), Years, Source, IsActive.
- **rec.Reviews:** PatientId (unique), LastContact, DueOn, Rule, Status (Due/Keep/Archived/DestroyRequested/Destroyed), Reason, KeepUntil, ArchivedAt/By, RequestedAt/By, ApprovedAt/By, DestroyedAt, Register (MRN, initials, birth year), UpdatedAt.
- **rec.Settings** (one row): ScanFolder, PackMinutes (0 = off), PackFolder, PackKeep (24), PackPassword (**Restricted:** encrypted), LastPackAt/File/Error, DestructionAllowed (off), LastReviewAt, UpdatedAt/By.

## 0.65.0 – Supply and support services (schema `svc`, licence "services")
- **svc.Stores:** Code (unique), Name, IsCentral (one), IsActive.
- **svc.Items:** Code (unique), Name, Unit, Gtin (GS1, check digit checked), UnitCost, IsActive.
- **svc.Pars:** StoreId, ItemId (unique pair), Par, OnHand, CountedAt/By.
- **svc.Requisitions:** Number (RQ-nnnnnn), StoreId, Status (Requested/Picked/Delivered/Cancelled), TopUp, RequestedAt/By, PickedAt/By, DeliveredAt/By, Note.
- **svc.RequisitionLines:** RequisitionId, ItemId, Quantity, Supplied.
- **svc.Jobs:** Number (PT-/CL-nnnnnn), Kind (Porter/Cleaning), PatientId, BedId (beds.Beds, no FK), From, To, Task, Detail, Priority, Status (Requested/Assigned/Started/Done/Cancelled), RequestedAt/By, AssignedTo/At, StartedAt, DoneAt, CancelReason.
- **svc.Diets:** PatientId, Diet, FoodLevel (IDDSI 3–7), DrinkLevel (IDDSI 0–4), Allergies, Notes, Ward, Bed, OrderedAt/By, EndedAt/By (one current per patient).
- **svc.Transports:** Number (TR-nnnnnn), PatientId, From, To, Mode, Needs, PickupAt, Status (Requested/Booked/Collected/Arrived/Cancelled), Provider, ProviderReference, Notes, timestamps, CancelReason.
- **svc.Handovers:** PatientId (or PatientName), Service, Incident, ArrivedAt, HandedOverAt, Summary (ISBAR), ReceivedBy, RecordedBy.
- **svc.Settings** (one row): PorterTargetMinutes 30, CleaningTargetMinutes 60, HandoverTargetMinutes 30, number counters, UpdatedAt/By.

## 0.64.0 – Public health, infection control and immunisation (schema `ph`, licence "publichealth")
- **ph.Conditions:** Code (unique), Name, Urgency (Immediate/Within24Hours/Within7Days), Precaution (Standard/Contact/Droplet/Airborne), IsActive.
- **ph.Notifications:** Number (PH-nnnnnn), PatientId, ConditionId, Certainty, OnsetDate, DiagnosedAt, DueBy, Notes, Status (Draft/Sent/Acknowledged/Withdrawn), CreatedAt/By, SentAt/By, SentHow, AuthorityReference, AcknowledgedAt, WithdrawnReason.
- **ph.Infections:** PatientId, Organism, Kind (Colonised/Infection), HospitalAcquired, Site, Ward, DetectedAt, Precaution, IsolationFrom/To, AlertId (patients.Alerts), ClearedAt/Reason, OutbreakId, CreatedAt/By.
- **ph.Outbreaks:** Name, Organism, Wards, Actions, DeclaredAt/By, ClosedAt/By.
- **ph.Contacts:** InfectionId, PatientId (unique per infection), Where, From, To, Status (ToScreen/Screened/Negative/Positive/NotNeeded), UpdatedAt/By.
- **ph.Vaccines:** Code (unique), Name, Protects, Doses, IsActive.
- **ph.Immunisations:** PatientId, VaccineId, Dose, GivenOn, Batch, Expiry, Site, GivenHere, GivenBy, Notes, Register (NotSent/Sent/Accepted/Rejected/NotForRegister), RegisterReference, RegisterMessage, SentAt, CreatedAt/By.
- **ph.Settings** (one row): Authority, AuthorityPhone, AuthorityEmail, Register (NIR), IsolationAlerts (on), LastNumber, UpdatedAt/By.

## 0.63.0 – Analytics (schema `analytics`, licence "analytics")
- **analytics.Snapshots:** MeasureKey, Day (NZ date), Value (18,2), TakenAt; unique per measure and day. Numbers only, no patient details.
- **analytics.Targets:** MeasureKey (key), Goal, Warn (optional warning level), UpdatedAt/By.
- **analytics.Dashboards:** Name, Measures (keys in order, comma separated), Owner, IsShared, CreatedAt, UpdatedAt.
- **analytics.Settings** (one row): SnapshotHour (2), KeepDays (1095), LastRunAt, UpdatedAt/By.

## 0.62.0 – Master patient index (schema `empi`, licence "empi")
- **empi.Sources:** Code (unique), Name, Authority (OID or URI), IsActive.
- **empi.Identities:** SourceId, LocalId (unique per source), FamilyName, GivenNames, DateOfBirth, Sex (F/M/U), HealthId, Postcode, Phone, PatientId (linked patient), State (Unlinked/Review/AutoLinked/Linked), Score, ReceivedAt, LinkedAt/By.
- **empi.Candidates:** IdentityId (identity–patient pair) or OtherPatientId (register duplicate), PatientId, Score, Reasons, Status (Open/Linked/NotSame/MergeRequested), FoundAt, DecidedAt/By, Note.
- **empi.Settings** (one row): AutoLink (default off), AutoLinkScore (18, at least 17), ReviewScore (8), UpdatedAt/By.

## 0.61.0 – DRG groupers and casemix (schema `drg`, licence "drg")
- **drg.Versions:** Code (unique, e.g. AR-DRG 11.0), Name, Country, Currency, BasePrice (price for one cost weight), IsDemo, IsActive, Notes.
- **drg.Groups:** VersionId, Code (unique per version), Title, Mdc, Weight, SameDayWeight, Alos, LowTrim, HighTrim (days), PerDiem (weight per day over the high trim point).
- **drg.Rules:** VersionId, Sequence (first match wins), DrgCode, Diagnoses (principal diagnosis code starts, ; separated), Procedures (code starts), Complications (code starts), MinComplications, AgeFrom, AgeTo.
- **drg.Episodes:** Source (coding/manual), SourceId (coded episode, unique), PatientId, Reference, AdmissionDate, DischargeDate, Sex, AgeYears, Separation (Home/Transfer/Died/Other), PrincipalDiagnosis, OtherDiagnoses, Procedures (codes without dots, ; separated), State (ToGroup/Grouped/Ungroupable), VersionId, DrgCode, DrgTitle, Mdc, Los, Band (SameDay/ShortStay/Inlier/LongStay), Weight, Funding, Trace, GroupedBy ("external" for official grouper results), GroupedAt, CreatedAt/By.
- **drg.Settings** (one row): ActiveVersionId, UpdatedAt/By.

## 0.60.0 – Revenue cycle (schema `rcm`, licence "revenue")
- **rcm.Payers:** Code (unique), Name, Country, Kind (Government/Insurer/Accident/Employer/Other), Format (Csv/AuMedicare/UsX12837P), PayerNumber, TimelyFilingDays (90), MemberIsNationalId, IsActive.
- **rcm.Fees:** Country, CodeSystem (CPT/HCPCS/MBS/local), Code (unique per country and code set), Description, Amount, Currency, IsActive.
- **rcm.Charges:** PatientId, PayerId, FeeId, ServiceDate, Units, Amount, Diagnoses (ICD-10, comma separated), Clinician, ProviderNumber (NPI or AU provider number), MemberNumber, Status (Open/Claimed/Paid/Denied/WrittenOff/PatientPays), ClaimId, CreatedAt/By.
- **rcm.Claims:** Number (CL000001…, unique), PatientId, PayerId, Status (Draft/Submitted/Paid/PartPaid/Denied/Appealed/WrittenOff/PatientPays), Total, Paid, Adjusted, MemberNumber, BatchId, CreatedAt, SubmittedAt, SettledAt, DenialCode (CARC), DenialText, Notes, Submissions.
- **rcm.Batches:** Number (B000001…, unique), PayerId, Format, Claims, Total, FileName, Content (the claim file), CreatedAt/By.
- **rcm.Settings** (one row): NextClaim, NextBatch, BillingNumber (NPI), BillingName, TaxId, FilingWarnDays (14), UpdatedAt/By.

## 0.59.0 – Laboratory (LIS) (schema `lis`, licence "lis")
- **lis.Tests:** Code (unique), Name, Department, Specimen, Container, IsText, Unit, Decimals, RefLow, RefHigh, CriticalLow, CriticalHigh, TurnaroundHours, IsActive.
- **lis.Orders:** Number (lab number LB000001…, unique), PatientId, Priority (Routine/Urgent/Stat), Source, ClinicalNotes, Requester, Status (Requested/Collected/Received/Resulted/Authorised/Rejected/Cancelled), RequestedAt/By, CollectedAt/By, ReceivedAt/By, RejectReason, AuthorisedAt/By, Comment, Critical, CriticalToldTo, CriticalToldAt, Amendments (time-stamped lines), CancelReason, FiledReportId (labs.Reports when filed).
- **lis.Results:** OrderId, TestId (unique per order), Value, Text, Flag (N/L/H/LL/HH), EnteredAt/By, Source (bench/analyser/amended).
- **lis.Qc:** TestId, Level, Target, Sd, Value, Outcome (Pass/Warn/Fail), Note, At, By.
- **lis.Settings** (one row): NextNumber, RequireQc (default off), UrgentHours (2), StatHours (1), UpdatedAt/By.

## 0.58.0 – Radiology (RIS) (schema `ris`, licence "radiology")
- **ris.Rooms:** Code (unique), Name, Modality (DICOM code), SiteId (optional), IsActive.
- **ris.Exams:** Code (unique), Name, Modality, BodyPart, Minutes (room time), UsesContrast, IsActive.
- **ris.Orders:** Number (accession RA000001…, unique), PatientId, ExamId, Priority (Routine/Urgent/Stat), Source (Inpatient/Outpatient/Emergency/Theatre/External), ClinicalQuestion, Referrer, Status (Requested/Vetted/Booked/Arrived/Performed/Reported/Rejected/Cancelled), RequestedAt/By, VettedAt/By, Protocol, RejectReason, RoomId, BookedFor, Minutes, ArrivedAt, PerformedAt/By, Dose, DoseUnit, ContrastGiven, Pregnancy (NotNeeded/NotPregnant/PregnantAgreed), PerformNote, Findings, Conclusion, Critical, CriticalToldTo, CriticalToldAt, ReportedAt/By, Addenda (time-stamped lines), AddendumAt, CancelReason, ImagingAccession (PACS request made at booking).
- **ris.Settings** (one row): NextNumber, RequireVetting (default on), RequirePregnancyCheck (default on), RoutineReportHours (48), UrgentReportHours (4), StatReportHours (1), UpdatedAt/By.

## Sign-in tables made by ASP.NET Core Identity
These tables belong to the framework, so their notes are here and not in our code.

### identity.AspNetUsers


| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| NormalizedUserName | | | Upper-case sign-in name used for searching. | I |
| NormalizedEmail | | | Upper-case email used for searching. | I |
| EmailConfirmed | | | True when the email address was confirmed. | I |
| PasswordHash | | | One-way hash of the password; the password is never stored. | I |
| SecurityStamp | | | Changes when the password or sign-in methods change, which ends other sessions. | I |
| ConcurrencyStamp | | | Changes on every save, so two people cannot overwrite each other. | I |
| PhoneNumber | | | Phone number. | I |
| PhoneNumberConfirmed | | | True when the phone number was confirmed. | I |
| LockoutEnd | | | Locked until this time. | I |
| LockoutEnabled | | | True when the account can be locked after failed sign-ins. | I |
| AccessFailedCount | | | Failed sign-ins since the last success. | I |

### identity.AspNetRoles


| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| NormalizedName | | | Upper-case name used for searching. | I |
| ConcurrencyStamp | | | Changes on every save, so two people cannot overwrite each other. | I |

### identity.AspNetRoleClaims
Permissions given to a role, one row each. ASP.NET Core Identity table.

| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| RoleId | | | The role. | I |
| ClaimType | | | Always the permission claim. | I |
| ClaimValue | | | Name of the permission. | I |

### identity.AspNetUserClaims
Extra facts held about one account. ASP.NET Core Identity table.

| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| UserId | | | The account. | I |
| ClaimType | | | Name of the fact. | I |
| ClaimValue | | | Its value. | I |

### identity.AspNetUserLogins
Links an account to an outside sign-in, such as Microsoft or single sign-on. ASP.NET Core Identity table.

| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| UserId | | | The account. | I |
| LoginProvider | | | Which outside sign-in. | I |
| ProviderKey | | | The person's id at that provider. | I |
| ProviderDisplayName | | | Name of the provider shown on screen. | I |

### identity.AspNetUserPasskeys
Passkeys registered by staff. ASP.NET Core Identity table.

| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| UserId | | | The account. | I |
| CredentialId | | | Id of the passkey. | I |
| Data | | | Public key, name and use count of the passkey (JSON). No secret is stored. | I |

### identity.AspNetUserRoles
Which accounts have which roles. ASP.NET Core Identity table.

| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| UserId | | | The account. | I |
| RoleId | | | The role. | I |

### identity.AspNetUserTokens
Tokens kept for an account, such as the two-step sign-in key and recovery codes. ASP.NET Core Identity table.

| Column | Type | Null | Description | Sensitivity |
|---|---|---|---|---|
| UserId | | | The account. | I |
| LoginProvider | | | Which part of the sign-in owns the token. | I |
| Name | | | Name of the token. | I |
| Value | | | The token. | I |
