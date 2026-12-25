# Schema `std`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## std.Approvals

An ethics or other approval of a study.

Patient information: **No link**. Class `Approval` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StudyId | uniqueidentifier | No link | Link to std.Studies. |
| Kind | nvarchar(30) | No link | Which kind it is; see the values. Values: Ethics, Locality, MaoriConsultation, Amendment, ProgressReport, Other. |
| Committee | nvarchar(200) | No link | Committee that gave it. |
| Reference | nvarchar(60) | Yes | Reference given by the other party. |
| Version | nvarchar(40) | Yes | Version number, starting at 1. |
| SubmittedOn | date | Yes | Date it was submitted. |
| DecidedOn | date | Yes | Date it was decided. |
| ExpiresOn | date | Yes | Date it stops being valid. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Pending, Approved, Declined, Withdrawn. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No link | User who recorded this. |

- Index: ExpiresOn
- Index: StudyId, Kind

**Rules and history.** StudyId, Kind Ethics/Locality/MaoriConsultation/Amendment/ProgressReport/Other, Committee, Reference, Version, SubmittedOn, DecidedOn, ExpiresOn, Status Pending/Approved/Declined/Withdrawn, Notes, RecordedAt/By

## std.ContactPreferences

A patient's answer to "Are you happy to be contacted about research?" – a "No" keeps them out of every eligible-patient search.

Patient information: **Yes**. Class `ContactPreference` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **PatientId** (key) | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Happy | bit | No link | True when the patient is happy to be asked about research. |
| Note | nvarchar(300) | Yes | Free-text note. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No link | User who recorded this. |

**Rules and history.** PatientId key, Happy, Note, RecordedAt/By

## std.Counter

The next reference number of the Research studies module (one row).

Patient information: **No link**. Class `StdCounter` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |

## std.Participants

A patient taking part in a study.

Patient information: **Yes**. Class `Participant` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StudyId | uniqueidentifier | No link | Link to std.Studies. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| StudyNumber | nvarchar(30) | No link | The participant's number in the study. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Screening, Enrolled, ScreenFailed, Withdrawn, Completed. |
| Arm | nvarchar(60) | Yes | Study arm, if it may be known. |
| ConsentVersion | nvarchar(40) | Yes | Version of the consent form signed. |
| ConsentedOn | date | Yes | Date it was consented. |
| Method | nvarchar(30) | Yes | How consent was given. Values: Written, Electronic, VerbalWitnessed, Proxy. |
| ConsentTakenBy | nvarchar(200) | Yes | Person who took the consent. |
| FutureContact | bit | No link | True when they may be asked about later studies. |
| SamplesForFutureUse | bit | No link | True when samples may be used in later studies. |
| EnrolledOn | date | Yes | Date it was enrolled. |
| EndedOn | date | Yes | Date it was ended. |
| Scope | nvarchar(30) | Yes | What they agreed to. Values: NoMoreVisits, NoMoreData, RemoveAll. |
| EndReason | nvarchar(500) | Yes | Why it ended. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No link | User who last changed the row. |

- Index: PatientId
- Unique: StudyId, PatientId
- Unique: StudyNumber

**Rules and history.** StudyId+PatientId unique, StudyNumber unique ST00001-001, Status Screening/Enrolled/ScreenFailed/Withdrawn/Completed, Arm, ConsentVersion, ConsentedOn, Method Written/Electronic/VerbalWitnessed/Proxy, ConsentTakenBy, FutureContact, SamplesForFutureUse, EnrolledOn, EndedOn, Scope NoMoreVisits/NoMoreData/RemoveAll, EndReason, UpdatedAt/By

## std.Publications

A publication from a study.

Patient information: **No link**. Class `Publication` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StudyId | uniqueidentifier | No link | Link to std.Studies. |
| Title | nvarchar(400) | No link | Title shown on screen. |
| Journal | nvarchar(200) | Yes | Journal. |
| Year | int | No link | Year published. |
| Doi | nvarchar(100) | Yes | DOI of the paper. |
| MaoriAcknowledged | bit | No link | True when Māori contributors were acknowledged. |
| SharedWithParticipants | bit | No link | True when participants were told the results. |
| SharedWithCommunity | bit | No link | True when the community was told the results. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |
| RecordedBy | nvarchar(200) | No link | User who recorded this. |

- Index: StudyId

**Rules and history.** StudyId, Title, Journal, Year, Doi, MaoriAcknowledged, SharedWithParticipants, SharedWithCommunity, Notes, RecordedAt/By

## std.Settings

One setting of the Research studies module: a name and its value.

Patient information: **No link**. Class `StdSetting` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(60) | No link | Name of the setting. |
| Value | nvarchar(500) | No link | The value. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | Yes | User who last changed the row. |

## std.Studies

A research study in the register.

Patient information: **No link**. Class `Study` in [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Reference number shown to users. |
| ShortTitle | nvarchar(60) | No link | Short title. |
| Title | nvarchar(400) | No link | Title shown on screen. |
| Registry | nvarchar(30) | No link | Trial registry. Values: None, Anzctr, ClinicalTrialsGov, EuCtr, Isrctn, Other. |
| RegistryId | nvarchar(40) | Yes | Number in the trial registry. |
| Kind | nvarchar(30) | No link | Which kind it is; see the values. Values: Interventional, Observational, Registry, Tissue, Other. |
| Phase | nvarchar(20) | Yes | Trial phase. |
| Sponsor | nvarchar(200) | No link | Sponsor. |
| PrincipalInvestigator | nvarchar(200) | No link | Principal investigator. |
| CoordinatorContact | nvarchar(200) | Yes | How to reach the coordinator. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: SettingUp, Recruiting, Paused, ClosedToRecruitment, FollowUp, Completed, Stopped. |
| TargetRecruits | int | No link | Number of participants wanted. |
| ConsentVersion | nvarchar(40) | No link | Current version of the consent form. |
| MinAge | int | Yes | Youngest age. |
| MaxAge | int | Yes | Oldest age. |
| Sex | nvarchar(30) | No link | Sex that can take part. Values: Any, Female, Male. |
| ProcedureContains | nvarchar(400) | Yes | Booked procedure text that makes a patient worth a look (comma separated, any match), e.g. "colonoscopy, polypectomy". |
| Exclusions | nvarchar(1000) | Yes | Who cannot take part. |
| MaoriData | bit | No link | The study collects or uses Māori data: Māori consultation approval is needed before recruiting, and the CARE statement is shown. |
| CareStatement | nvarchar(2000) | Yes | What clinical staff need to know about care during the study. |
| DataGovernanceGroup | nvarchar(200) | Yes | Group that governs the data. |
| BannerNote | nvarchar(300) | Yes | What staff should know when they open the record of a participant (shown on the banner). |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(200) | No link | User who created the row. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No link | User who last changed the row. |

- Index: Status
- Unique: Number

**Rules and history.** Number ST00001 unique, ShortTitle, Title, Registry None/Anzctr/ClinicalTrialsGov/EuCtr/Isrctn/Other, RegistryId, Kind Interventional/Observational/Registry/Tissue/Other, Phase, Sponsor, PrincipalInvestigator, CoordinatorContact, Status SettingUp/Recruiting/Paused/ClosedToRecruitment/FollowUp/Completed/Stopped, TargetRecruits, ConsentVersion, MinAge, MaxAge, Sex Any/Female/Male, ProcedureContains, Exclusions, MaoriData, CareStatement, DataGovernanceGroup, BannerNote, CreatedAt/By, UpdatedAt/By
