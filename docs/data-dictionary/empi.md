# Schema `empi`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## empi.Candidates

A possible match waiting for a person: an outside identity against a patient, or two patients in the register.

Patient information: **Yes**. Class `EmpiCandidate` in [EmpiModel.cs](../../src/Modules/BrightPAS.Modules.Empi/EmpiModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| IdentityId | uniqueidentifier | Yes | Set for identity–patient pairs. → empi.Identities. |
| OtherPatientId | uniqueidentifier | Yes | Second patient for register duplicates (PatientId is the other). |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Score | int | No link | How alike the two records are; higher is more alike. |
| Reasons | nvarchar(500) | No link | How the score was made, e.g. "NHI same +10; birth date same +5; family name sounds alike +2". |
| Status | nvarchar(16) | No link | Open/Linked/NotSame/MergeRequested. Values: Open, Linked, NotSame, MergeRequested. |
| FoundAt | datetimeoffset | No link | When it was found. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |
| Note | nvarchar(500) | Yes | Free-text note. |

- Index: IdentityId
- Index: PatientId
- Index: Status, Score

**Rules and history.** **empi.Candidates:** IdentityId (identity–patient pair) or OtherPatientId (register duplicate), PatientId, Score, Reasons, Status (Open/Linked/NotSame/MergeRequested), FoundAt, DecidedAt/By, Note.

## empi.Identities

A patient as another system knows them.

Patient information: **Yes**. Class `EmpiIdentity` in [EmpiModel.cs](../../src/Modules/BrightPAS.Modules.Empi/EmpiModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| SourceId | uniqueidentifier | No link | Link to empi.Sources. |
| LocalId | nvarchar(60) | No link | Unique per source. |
| FamilyName | nvarchar(100) | No link | Family name. |
| GivenNames | nvarchar(150) | No link | Given names. |
| DateOfBirth | date | Yes | Date of birth. |
| Sex | nvarchar(1) | No link | F, M or U. |
| HealthId | nvarchar(20) | Yes | NHI or national health number as sent. |
| Postcode | nvarchar(10) | Yes | Postcode. |
| Phone | nvarchar(20) | Yes | Phone number. |
| PatientId | uniqueidentifier | Yes | Linked patient. → patients.Patients. |
| State | nvarchar(12) | No link | Unlinked/Review/AutoLinked/Linked. Values: Unlinked, Review, AutoLinked, Linked. |
| Score | int | Yes | How alike it was to the person it was linked to. |
| ReceivedAt | datetimeoffset | No link | When BrightPAS received it. |
| LinkedAt | datetimeoffset | Yes | When it was linked. |
| LinkedBy | nvarchar(100) | Yes | User who linked it. |

- Index: PatientId
- Index: State
- Unique: SourceId, LocalId

**Rules and history.** **empi.Identities:** SourceId, LocalId (unique per source), FamilyName, GivenNames, DateOfBirth, Sex (F/M/U), HealthId, Postcode, Phone, PatientId (linked patient), State (Unlinked/Review/AutoLinked/Linked), Score, ReceivedAt, LinkedAt/By.

## empi.Settings

Settings for the master patient index (one row).

Patient information: **No link**. Class `EmpiSettings` in [EmpiModel.cs](../../src/Modules/BrightPAS.Modules.Empi/EmpiModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| AutoLink | bit | No link | Link without a person at or above AutoLinkScore (default off). |
| AutoLinkScore | int | No link | 18, at least 17. |
| ReviewScore | int | No link | Score from which a person must check the match. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **empi.Settings** (one row): AutoLink (default off), AutoLinkScore (18, at least 17), ReviewScore (8), UpdatedAt/By.

## empi.Sources

A system that holds patient identities (assigning authority).

Patient information: **No link**. Class `EmpiSource` in [EmpiModel.cs](../../src/Modules/BrightPAS.Modules.Empi/EmpiModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Authority | nvarchar(200) | Yes | Assigning authority (OID or URI) used in HL7 PID-3 and FHIR identifiers. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

**Rules and history.** **empi.Sources:** Code (unique), Name, Authority (OID or URI), IsActive.
