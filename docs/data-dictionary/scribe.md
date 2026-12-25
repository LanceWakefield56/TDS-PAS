# Schema `scribe`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## scribe.Consents

Patient consent to AI recording: per session or a standing preference (withdrawable). Names the product.

Patient information: **Yes**. Class `ScribeConsent` in [ScribeModel.cs](../../src/Modules/BrightPAS.Modules.Scribe/ScribeModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Given | bit | No | True when the patient agreed. |
| Standing | bit | No | True when it covers later visits too. |
| Product | nvarchar(20) | No | Which scribe product it covers. Values: Off, BrightPas, Medow. |
| RecordedBy | nvarchar(100) | No | User who recorded this. |
| RecordedAt | datetimeoffset | No | When this was recorded in BrightPAS. |
| WithdrawnBy | nvarchar(100) | Yes | User who withdrawn it. |
| WithdrawnAt | datetimeoffset | Yes | When it was withdrawn. |

- Index: PatientId, RecordedAt

**Rules and history.** **scribe.Consents**: PatientId, Given, Standing, Product, RecordedBy/At, WithdrawnBy/At.

## scribe.DictionaryTerms

TDS custom dictionary: names, medicines, procedures, places and te reo Māori kupu, with what the speech engine tends to hear instead.

Patient information: **No link**. Class `DictionaryTerm` in [ScribeModel.cs](../../src/Modules/BrightPAS.Modules.Scribe/ScribeModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Term | nvarchar(100) | No | Unique. |
| SoundsLike | nvarchar(300) | Yes | Comma-separated. |
| Category | nvarchar(30) | No | Group it is listed under. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |

- Index: Category
- Unique: Term

**Rules and history.** **scribe.DictionaryTerms**: Term (unique), SoundsLike (comma-separated), Category, UpdatedBy/At. P

## scribe.DraftSentences

A drafted sentence and the transcript segments it came from (review screen links each sentence to its source).

Patient information: **Yes**. Class `DraftSentence` in [ScribeModel.cs](../../src/Modules/BrightPAS.Modules.Scribe/ScribeModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **SessionId** (key) | uniqueidentifier | No | Link to scribe.Sessions. |
| **Seq** (key) | int | No | Position in the draft. |
| Section | nvarchar(100) | No | Section of the note. |
| Text | nvarchar(2000) | No | The wording. |
| Sources | nvarchar(200) | Yes | Segment numbers. |

**Rules and history.** **scribe.DraftSentences** (SessionId, Seq): Section, Text, Sources (segment numbers).

## scribe.Sessions

A recorded consultation, its transcript and the drafted note.

Patient information: **Yes**. Class `ScribeSession` in [ScribeModel.cs](../../src/Modules/BrightPAS.Modules.Scribe/ScribeModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| Context | nvarchar(20) | No | Kind of consultation. Values: Consultation, PreAnaesthetic, PreAdmission, TriageCall, PostOpReview, Discharge, FollowUpCall. |
| TemplateId | uniqueidentifier | No | Link to scribe.Templates. |
| TemplateVersion | int | No | Version of the template. |
| Provider | nvarchar(20) | No | Which scribe was used. Values: Off, BrightPas, Medow. |
| Status | nvarchar(12) | No | Recording, Recorded, Transcribed, Drafted, Signed, Discarded. Values: Recording, Recorded, Transcribed, Drafted, Signed, Discarded. |
| Clinician | nvarchar(100) | No | Clinician name. |
| ConsentId | uniqueidentifier | Yes | Link to scribe.Consents. |
| AudioFolder | nvarchar(100) | Yes | Folder of the encrypted audio. |
| AudioType | nvarchar(60) | Yes | File type of the audio. |
| AudioChunks | int | No | Number of audio pieces. |
| AudioBytes | bigint | No | Size of the audio in bytes. |
| DurationSeconds | decimal(9,1) | Yes | Length in seconds. |
| AudioDeletedAt | datetimeoffset | Yes | When the audio was deleted. |
| SpeechEngine | nvarchar(100) | Yes | Engine that made the transcript. |
| DraftEngine | nvarchar(100) | Yes | Engine that wrote the draft. |
| DeIdentified | bit | No | True when names were removed before drafting. |
| Draft | nvarchar(max) | Yes | The draft note. |
| SignedText | nvarchar(max) | Yes | The note as signed. |
| SignedBy | nvarchar(100) | Yes | User who signed it. |
| SignedAt | datetimeoffset | Yes | When it was signed. |
| EditPercent | decimal(5,1) | Yes | How much the clinician changed the AI draft before signing (0–100 %, word level) – accuracy audit. |
| NoteId | uniqueidentifier | Yes | Link to emr.Notes. |
| DocumentId | uniqueidentifier | Yes | Link to patients.Documents. |
| DiscardReason | nvarchar(300) | Yes | Why it was thrown away. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |

- Index: BookingId
- Index: Clinician, Status
- Index: ConsentId
- Index: DocumentId
- Index: NoteId
- Index: PatientId
- Index: TemplateId

**Rules and history.** **scribe.Sessions**: PatientId, BookingId, Context, TemplateId, TemplateVersion, Provider, Status (Recording, Recorded, Transcribed, Drafted, Signed, Discarded), Clinician, ConsentId, AudioFolder, AudioType, AudioChunks, AudioBytes, DurationSeconds, AudioDeletedAt, SpeechEngine, DraftEngine, DeIdentified, Draft, SignedText, SignedBy/At, EditPercent, NoteId, DocumentId, DiscardReason, CreatedAt, UpdatedAt.

## scribe.Settings

Settings for the scribe (one row).

Patient information: **No link**. Class `ScribeSettings` in [ScribeModel.cs](../../src/Modules/BrightPAS.Modules.Scribe/ScribeModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Provider | nvarchar(20) | No | Off, BrightPas, Medow. Values: Off, BrightPas, Medow. |
| Speech | nvarchar(20) | No | Off, OnSite, Cloud. Values: Off, OnSite, Cloud. |
| SpeechUrl | nvarchar(300) | Yes | Web address of the speech service. |
| SpeechModel | nvarchar(100) | Yes | Speech model name. |
| SpeechKey | varbinary(max) | Yes | Encrypted. |
| Draft | nvarchar(20) | No | TemplateOnly, OnSite, CloudClaude. Values: TemplateOnly, OnSite, CloudClaude. |
| DraftUrl | nvarchar(300) | Yes | Web address of the drafting service. |
| DraftModel | nvarchar(100) | Yes | Drafting model name. |
| DraftKey | varbinary(max) | Yes | Encrypted. |
| CloudPrivacyReference | nvarchar(200) | Yes | Privacy impact assessment addendum / supplier assessment reference for any cloud processing (speech or drafting). |
| CloudApprovedBy | nvarchar(100) | Yes | User who approved cloud use. |
| CloudApprovedAt | datetimeoffset | Yes | When cloud use was approved. |
| MedowPiaReference | nvarchar(200) | Yes | Reference of the Medow privacy assessment. |
| MedowSupplierAssessment | nvarchar(200) | Yes | Reference of the Medow supplier assessment. |
| MedowAgreementReference | nvarchar(200) | Yes | Reference of the Medow agreement. |
| MedowLaunchUrl | nvarchar(300) | Yes | Web address that opens Medow. |
| InboundTokenHash | nvarchar(64) | Yes | SHA-256 of the bearer token Medow (or another external scribe) uses to return drafts. |
| MedowApprovedBy | nvarchar(100) | Yes | User who approved Medow. |
| MedowApprovedAt | datetimeoffset | Yes | When Medow was approved. |
| AudioRetentionDays | int | No | 0 = delete audio as soon as the note is signed or discarded; otherwise keep for this many days (e.g. for accuracy audits). |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |

**Rules and history.** **scribe.Settings** (single row): Provider (Off, BrightPas, Medow), Speech (Off, OnSite, Cloud), SpeechUrl, SpeechModel, SpeechKey (encrypted), Draft (TemplateOnly, OnSite, CloudClaude), DraftUrl, DraftModel, DraftKey (encrypted), CloudPrivacyReference, CloudApprovedBy/At, MedowPiaReference, MedowSupplierAssessment, MedowAgreementReference, MedowLaunchUrl, InboundTokenHash (SHA-256), MedowApprovedBy/At, AudioRetentionDays, UpdatedBy/At. P

## scribe.Templates

The sections of a drafted note.

Patient information: **No link**. Class `ScribeTemplate` in [ScribeModel.cs](../../src/Modules/BrightPAS.Modules.Scribe/ScribeModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Code | nvarchar(30) | No | Unique. |
| Name | nvarchar(100) | No | Name shown on screen. |
| Context | nvarchar(20) | No | Kind of consultation it is for. Values: Consultation, PreAnaesthetic, PreAdmission, TriageCall, PostOpReview, Discharge, FollowUpCall. |
| Sections | nvarchar(4000) | No | One section per line: "Heading: what to put here". |
| Version | int | No | Version number, starting at 1. |
| Status | nvarchar(10) | No | Draft, Approved, Retired. Values: Draft, Approved, Retired. |
| ApprovedBy | nvarchar(100) | Yes | User who approved it. |
| ApprovedAt | datetimeoffset | Yes | When it was approved. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |

- Index: Context, Status
- Unique: Code

**Rules and history.** **scribe.Templates**: Code (unique), Name, Context, Sections ("Heading: instruction" per line), Version, Status (Draft, Approved, Retired), ApprovedBy/At, UpdatedBy/At. P

## scribe.TranscriptSegments

One piece of speech in a transcript.

Patient information: **Yes**. Class `TranscriptSegment` in [ScribeModel.cs](../../src/Modules/BrightPAS.Modules.Scribe/ScribeModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **SessionId** (key) | uniqueidentifier | No | Link to scribe.Sessions. |
| **Seq** (key) | int | No | Position in the transcript. |
| Speaker | nvarchar(30) | No | Who spoke. |
| StartSeconds | decimal(9,2) | No | Start, in seconds from the beginning. |
| EndSeconds | decimal(9,2) | No | End, in seconds from the beginning. |
| Text | nvarchar(4000) | No | The wording. |
| Confidence | decimal(4,3) | Yes | How sure the engine was, 0 to 1. |

**Rules and history.** **scribe.TranscriptSegments** (SessionId, Seq): Speaker, StartSeconds, EndSeconds, Text, Confidence.
