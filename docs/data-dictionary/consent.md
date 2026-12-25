# Schema `consent`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## consent.Consents

Consent for one booking.

Patient information: **Yes**. Class `ConsentRecord` in [ConsentModel.cs](../../src/Modules/BrightPAS.Modules.Consent/ConsentModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | No link | Theatre booking (theatre.Bookings). |
| SheetId | uniqueidentifier | No link | Link to consent.Sheets. |
| Status | nvarchar(20) | No link | Where the record is in its life; see the values. Values: Draft, Sent, Signed, Confirmed, Withdrawn. |
| Method | nvarchar(20) | No link | Online/Paper. Values: Online, Paper. |
| Procedure | nvarchar(300) | No link | Procedure name. |
| Laterality | nvarchar(20) | No link | Side of the body. Values: NotApplicable, Left, Right, Bilateral. |
| ClinicianId | uniqueidentifier | Yes | Surgeon or endoscopist doing the procedure (core.Clinicians). |
| ClinicianName | nvarchar(150) | Yes | Clinician who takes the consent. |
| Snapshot | nvarchar(max) | No link | The sheet as the patient saw it (JSON): later edits to the sheet never change a consent. |
| ExtraRisks | nvarchar(2000) | Yes | Risks that apply to this patient in particular (one per line), added by the surgeon's team. |
| NoteToPatient | nvarchar(1000) | Yes | Message shown to the patient with the information sheet. |
| TokenHash | nvarchar(64) | Yes | SHA-256 of the secret link; the link itself is never stored. |
| LinkSentAt | datetimeoffset | Yes | When the patient's link was last sent. |
| LinkExpiresAt | datetimeoffset | Yes | When the link stops working. |
| FailedAttempts | int | No link | Wrong tries since the last success. |
| LockedUntil | datetimeoffset | Yes | Locked until this time after too many wrong tries. |
| OpenedAt | datetimeoffset | Yes | When it was opened. |
| SectionsRead | nvarchar(200) | Yes | Sections the patient marked as read (comma separated keys). |
| Signer | nvarchar(20) | Yes | Who signed: the patient or someone for them. Values: Patient, Parent, WelfareGuardian, Epoa, Other. |
| SignerName | nvarchar(150) | Yes | Name of the person who signed. |
| SignerRelationship | nvarchar(100) | Yes | Relationship to the patient when signing for them. |
| Interpreter | nvarchar(150) | Yes | Interpreter who helped. |
| SignatureImage | varbinary(max) | Yes | Drawn signature (PNG), encrypted like patient documents. |
| SignedAt | datetimeoffset | Yes | When it was signed. |
| SignedBy | nvarchar(100) | Yes | User who signed it. |
| DocumentId | uniqueidentifier | Yes | The signed PDF filed in the patient record (patients.Documents). |
| ConfirmedAt | datetimeoffset | Yes | When it was confirmed. |
| ConfirmedBy | nvarchar(100) | Yes | User who confirmed it. |
| ConfirmNote | nvarchar(1000) | Yes | Note written when the clinician confirmed. |
| AdmissionSignerName | nvarchar(150) | Yes | 0.53.0: on admission the patient (or their representative) signs again. Who signed on the day. |
| AdmissionSignature | varbinary(max) | Yes | 0.53.0: the signature drawn on admission (PNG), encrypted like patient documents. |
| AdmissionSignedOnPaper | bit | No link | 0.53.0: the patient signed a printed copy on admission instead of drawing on the screen (scan it into the record). |
| AdmissionClinician | nvarchar(150) | Yes | 0.53.0: the clinician doing the procedure who went through the consent with the patient (NZ: the performing clinician is responsible). |
| AdmissionItemsCovered | nvarchar(300) | Yes | 0.53.0: what was gone through on admission (comma separated keys from AdmissionItems). |
| AdmissionInterpreter | nvarchar(150) | Yes | Interpreter who helped on admission. |
| ObserversAgreed | bit | Yes | 0.53.0: students or observers – true agreed, false declined, null not asked / none present. |
| TissueWish | nvarchar(200) | Yes | 0.53.0: what the patient wants done with any tissue removed (dispose, return, keep for tests…). |
| AnaestheticConfirmedBy | nvarchar(100) | Yes | User who confirmed the anaesthetic consent. |
| AnaesthetistName | nvarchar(150) | Yes | Anaesthetist who took the anaesthetic consent. |
| AnaestheticConfirmedAt | datetimeoffset | Yes | When the anaesthetic consent was confirmed. |
| AnaestheticNote | nvarchar(1000) | Yes | Note about the anaesthetic consent. |
| WithdrawnAt | datetimeoffset | Yes | When it was withdrawn. |
| WithdrawnBy | nvarchar(100) | Yes | User who withdrawn it. |
| WithdrawnReason | nvarchar(500) | Yes | Why it was withdrawn. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: BookingId
- Index: ClinicianId
- Index: DocumentId
- Index: PatientId
- Index: SheetId
- Index: Status
- Index: TokenHash
- Unique: Number

**Rules and history.** Consent for one booking: the sheet as read (Snapshot JSON), link, signature, confirmation, withdrawal. Id, Number (unique), PatientId → patients.Patients, BookingId → theatre.Bookings, SheetId → Sheets, Status, Method (Online/Paper), ClinicianId → core.Clinicians, ExtraRisks, TokenHash, LinkExpiresAt, FailedAttempts, LockedUntil, SectionsRead, Signer, SignerName, SignerRelationship, Interpreter, SignatureImage (encrypted), SignedAt, DocumentId → patients.Documents, ConfirmedAt/By, WithdrawnAt/By/Reason

**consent.Consents** adds: AdmissionSignerName, AdmissionSignature (encrypted PNG), AdmissionSignedOnPaper, AdmissionClinician (clinician doing the procedure), AdmissionItemsCovered (keys gone through), AdmissionInterpreter, ObserversAgreed (null = not asked), TissueWish, AnaesthetistName, AnaestheticNote, AnaestheticConfirmedAt/By. Status Signed = pre-admission consent; Confirmed = confirmed on admission (ConfirmedAt/By).

## consent.Links

A video or web page the patient can watch or read (opens outside BrightPAS).

Patient information: **No link**. Class `SheetLink` in [ConsentModel.cs](../../src/Modules/BrightPAS.Modules.Consent/ConsentModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| SheetId | uniqueidentifier | No link | Link to consent.Sheets. |
| Order | int | No link | Position in the list, lowest first. |
| Title | nvarchar(150) | No link | Title shown on screen. |
| Url | nvarchar(500) | No link | Web address. |

- Index: SheetId, Order

**Rules and history.** Videos and web pages on a sheet. Id, SheetId → Sheets, Order, Title, Url

## consent.Questions

A question from the patient and the answer from the surgeon's team (shown to the patient when they open the link again).

Patient information: **Yes**. Class `ConsentQuestion` in [ConsentModel.cs](../../src/Modules/BrightPAS.Modules.Consent/ConsentModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ConsentId | uniqueidentifier | No link | Link to consent.Consents. |
| Text | nvarchar(1000) | No link | The wording. |
| AskedAt | datetimeoffset | No link | When it was asked. |
| Answer | nvarchar(2000) | Yes | The clinician's answer. |
| AnsweredAt | datetimeoffset | Yes | When it was answered. |
| AnsweredBy | nvarchar(100) | Yes | User who answered it. |

- Index: ConsentId, AskedAt

**Rules and history.** Patient questions and the team's answers. Id, ConsentId → Consents, Text, AskedAt, Answer, AnsweredAt, AnsweredBy

## consent.Risks

One risk listed on an information sheet.

Patient information: **No link**. Class `SheetRisk` in [ConsentModel.cs](../../src/Modules/BrightPAS.Modules.Consent/ConsentModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| SheetId | uniqueidentifier | No link | Link to consent.Sheets. |
| Order | int | No link | Position in the list, lowest first. |
| Text | nvarchar(500) | No link | The wording. |
| Frequency | nvarchar(20) | No link | Common/Uncommon/Rare/VeryRare. Values: Common, Uncommon, Rare, VeryRare. |
| Serious | bit | No link | A serious risk (death, disability, further surgery) – always shown, even when rare. |

- Index: SheetId, Order

**Rules and history.** Risks on a sheet. Id, SheetId → Sheets, Order, Text, Frequency (Common/Uncommon/Rare/VeryRare), Serious

## consent.Settings

Settings for e-consent (one row).

Patient information: **No link**. Class `ConsentSettings` in [ConsentModel.cs](../../src/Modules/BrightPAS.Modules.Consent/ConsentModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| NextNumber | int | No link | The next reference number to hand out. |
| PublicUrl | nvarchar(300) | Yes | The address patients use to open links from outside, e.g. https://portal.tasmandaysurgery.co.nz. |
| LinkDays | int | No link | Days a patient's link works. |
| RequireBeforeConfirm | bit | No link | Off by default: a theatre booking cannot be confirmed until the consent is signed. |
| RequireConfirmBeforeTheatre | bit | No link | 0.53.0, off by default: a patient cannot go into theatre until the consent is confirmed on admission (otherwise the theatre list warns). |
| AdmissionItems | nvarchar(300) | No link | 0.53.0: what must be gone through on admission (comma separated keys). Default: NZ Code of Rights, right 6. Change per country. |
| MinDaysBefore | int | No link | 0.53.0: flag a pre-admission consent signed fewer than this many days before the procedure (time to think, talk to whānau). |
| PrepareDaysAhead | int | No link | Bookings this many days ahead appear on the "To prepare" list. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** Next number, public web address, link days, booking gate, days ahead for "To prepare". Id = 1

**consent.Settings** adds: RequireConfirmBeforeTheatre (off), AdmissionItems (default condition,options,risks,recovery,costs,who,tissue,questions – per country), MinDaysBefore (default 1).

## consent.Sheets

A procedure information sheet (one version). The text the patient reads before they sign.

Patient information: **No link**. Class `ConsentSheet` in [ConsentModel.cs](../../src/Modules/BrightPAS.Modules.Consent/ConsentModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(30) | No link | Groups the versions of one sheet, e.g. LAPCHOLE. |
| Version | int | No link | Unique. |
| Status | nvarchar(20) | No link | Draft/Published/Retired. Values: Draft, Published, Retired. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| ProcedureWords | nvarchar(300) | Yes | Words that pick this sheet for a booking's procedure (comma separated, any one matches), e.g. "cholecystectomy, gallbladder". |
| About | nvarchar(4000) | No link | What the procedure is. |
| Benefits | nvarchar(4000) | No link | Expected benefits. |
| Alternatives | nvarchar(4000) | No link | Other choices. |
| NoTreatment | nvarchar(4000) | No link | What may happen without treatment. |
| Anaesthetic | nvarchar(4000) | Yes | What the patient is told about the anaesthetic. |
| Preparation | nvarchar(4000) | Yes | How to get ready. |
| Recovery | nvarchar(4000) | Yes | What to expect afterwards. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |
| ApprovedAt | datetimeoffset | Yes | When it was approved. |
| ApprovedBy | nvarchar(100) | Yes | User who approved it. |
| ApprovalNote | nvarchar(500) | Yes | Note written by the approver. |
| RetiredAt | datetimeoffset | Yes | When it was retired. |

- Index: Status
- Unique: Code, Version

**Rules and history.** Procedure information sheets, one row per version. Id, Code + Version (unique), Status (Draft/Published/Retired), Name, ProcedureWords, About, Benefits, Alternatives, NoTreatment, Anaesthetic, Preparation, Recovery, UpdatedBy, ApprovedBy/At, RetiredAt
