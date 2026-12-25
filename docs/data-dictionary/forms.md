# Schema `forms`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## forms.Answers

One answer to a pre-admission question.

Patient information: **Yes**. Class `FormAnswer` in [Forms.cs](../../src/Modules/BrightPAS.Modules.Forms/Forms.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **RequestId** (key) | uniqueidentifier | No link | Link to forms.Requests. |
| **QuestionKey** (key) | nvarchar(60) | No link | Which question. |
| Value | nvarchar(2000) | No link | Replaces Requests.AnswersJson. R. |

**Rules and history.** **forms.Answers** (RequestId, QuestionKey) PK; Value – replaces Requests.AnswersJson. R

## forms.DesignVersions

One version: draft → testing → published (clinical forms need Clinical Governance approval) → retired. Entries keep the version they started on.

Patient information: **No link**. Class `FormDesignVersion` in [FormDesignerModel.cs](../../src/Modules/BrightPAS.Modules.Forms/FormDesignerModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| DesignId | uniqueidentifier | No link | Link to forms.Designs. |
| Version | int | No link | Unique. |
| Status | nvarchar(12) | No link | Draft, Testing, Published – one per design, Retired. Values: Draft, Testing, Published, Retired. |
| Source | nvarchar(10) | No link | Designer, Csv, Fhir, Pdf, Copy. Values: Designer, Csv, Fhir, Pdf, Copy. |
| Header | nvarchar(500) | Yes | Text at the top of the form. |
| Footer | nvarchar(500) | Yes | Text at the bottom of the form. |
| ThirdParty | bit | No link | Third-party or licensed content (e.g. a licensed outcome measure): who holds the licence. Publishing a flagged form needs it. |
| LicenceNote | nvarchar(500) | Yes | Copyright or licence of the form. |
| ApprovedBy | nvarchar(100) | Yes | User who approved it. |
| ApprovedAt | datetimeoffset | Yes | When it was approved. |
| ApprovalNote | nvarchar(1000) | Yes | Note written by the approver. |
| PublishedAt | datetimeoffset | Yes | When it was published. |
| RetiredAt | datetimeoffset | Yes | When it was retired. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Unique: DesignId (only rows where [Status] = 'Published')
- Unique: DesignId, Version

**Rules and history.** **forms.Designs**: Code (unique), Name, Category (Clinical, Consent, Audit, Cssd, Admin, PatientQuestionnaire). **forms.DesignVersions**: DesignId + Version (unique), Status (Draft, Testing, Published – one per design, Retired), Source (Designer, Csv, Fhir, Pdf, Copy), Header, Footer, ThirdParty, LicenceNote, ApprovedBy/At, ApprovalNote, PublishedAt, RetiredAt. **forms.Fields**: VersionId + Key, Sequence, Section, Label, Type, Required, Min, Max, ShowIfKey, ShowIfValue, Calculation, MapsTo, Help. **forms.FieldOptions**: VersionId + FieldKey + Sequence, Value, Score. **forms.Entries**: VersionId, PatientId, BookingId, Status (InProgress, Completed, Voided), StartedBy/At, CompletedBy/At, VoidReason. **forms.EntryValues**: EntryId + FieldKey, Value.

## forms.Designs

A form (spec 7.23) – the code stays the same across versions.

Patient information: **No link**. Class `FormDesign` in [FormDesignerModel.cs](../../src/Modules/BrightPAS.Modules.Forms/FormDesignerModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(30) | No link | Unique. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| Category | nvarchar(24) | No link | Clinical, Consent, Audit, Cssd, Admin, PatientQuestionnaire. Values: Clinical, Consent, Audit, Cssd, Admin, PatientQuestionnaire. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Unique: Code

**Rules and history.** **forms.Designs**: Code (unique), Name, Category (Clinical, Consent, Audit, Cssd, Admin, PatientQuestionnaire). **forms.DesignVersions**: DesignId + Version (unique), Status (Draft, Testing, Published – one per design, Retired), Source (Designer, Csv, Fhir, Pdf, Copy), Header, Footer, ThirdParty, LicenceNote, ApprovedBy/At, ApprovalNote, PublishedAt, RetiredAt. **forms.Fields**: VersionId + Key, Sequence, Section, Label, Type, Required, Min, Max, ShowIfKey, ShowIfValue, Calculation, MapsTo, Help. **forms.FieldOptions**: VersionId + FieldKey + Sequence, Value, Score. **forms.Entries**: VersionId, PatientId, BookingId, Status (InProgress, Completed, Voided), StartedBy/At, CompletedBy/At, VoidReason. **forms.EntryValues**: EntryId + FieldKey, Value.

## forms.Entries

A filled-in form for a patient (or not, e.g. a CSSD checklist), on the version it started on.

Patient information: **Yes**. Class `FormEntry` in [FormDesignerModel.cs](../../src/Modules/BrightPAS.Modules.Forms/FormDesignerModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| VersionId | uniqueidentifier | No link | Link to forms.DesignVersions. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| Status | nvarchar(12) | No link | Draft, Testing, Published – one per design, Retired. Values: InProgress, Completed, Voided. |
| StartedBy | nvarchar(100) | No link | User who started it. |
| StartedAt | datetimeoffset | No link | When it started. |
| CompletedBy | nvarchar(100) | Yes | User who finished it. |
| CompletedAt | datetimeoffset | Yes | When it was finished. |
| VoidReason | nvarchar(500) | Yes | Why it was made void. |

- Index: BookingId
- Index: PatientId
- Index: VersionId

**Rules and history.** **forms.Designs**: Code (unique), Name, Category (Clinical, Consent, Audit, Cssd, Admin, PatientQuestionnaire). **forms.DesignVersions**: DesignId + Version (unique), Status (Draft, Testing, Published – one per design, Retired), Source (Designer, Csv, Fhir, Pdf, Copy), Header, Footer, ThirdParty, LicenceNote, ApprovedBy/At, ApprovalNote, PublishedAt, RetiredAt. **forms.Fields**: VersionId + Key, Sequence, Section, Label, Type, Required, Min, Max, ShowIfKey, ShowIfValue, Calculation, MapsTo, Help. **forms.FieldOptions**: VersionId + FieldKey + Sequence, Value, Score. **forms.Entries**: VersionId, PatientId, BookingId, Status (InProgress, Completed, Voided), StartedBy/At, CompletedBy/At, VoidReason. **forms.EntryValues**: EntryId + FieldKey, Value.

## forms.EntryValues

One answer on a filled-in form.

Patient information: **Yes**. Class `EntryValue` in [FormDesignerModel.cs](../../src/Modules/BrightPAS.Modules.Forms/FormDesignerModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **EntryId** (key) | uniqueidentifier | No link | Link to forms.Entries. |
| **FieldKey** (key) | nvarchar(40) | No link | Which field. |
| Value | nvarchar(4000) | No link | The value. |

**Rules and history.** **forms.Designs**: Code (unique), Name, Category (Clinical, Consent, Audit, Cssd, Admin, PatientQuestionnaire). **forms.DesignVersions**: DesignId + Version (unique), Status (Draft, Testing, Published – one per design, Retired), Source (Designer, Csv, Fhir, Pdf, Copy), Header, Footer, ThirdParty, LicenceNote, ApprovedBy/At, ApprovalNote, PublishedAt, RetiredAt. **forms.Fields**: VersionId + Key, Sequence, Section, Label, Type, Required, Min, Max, ShowIfKey, ShowIfValue, Calculation, MapsTo, Help. **forms.FieldOptions**: VersionId + FieldKey + Sequence, Value, Score. **forms.Entries**: VersionId, PatientId, BookingId, Status (InProgress, Completed, Voided), StartedBy/At, CompletedBy/At, VoidReason. **forms.EntryValues**: EntryId + FieldKey, Value.

## forms.FieldOptions

One choice of a field on a designed form.

Patient information: **No link**. Class `FieldOption` in [FormDesignerModel.cs](../../src/Modules/BrightPAS.Modules.Forms/FormDesignerModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **VersionId** (key) | uniqueidentifier | No link | The form version. |
| **FieldKey** (key) | nvarchar(40) | No link | Which field. |
| **Sequence** (key) | int | No link | Position in the list, lowest first. |
| Value | nvarchar(200) | No link | The value. |
| Score | int | Yes | Points the choice adds. |

**Rules and history.** **forms.Designs**: Code (unique), Name, Category (Clinical, Consent, Audit, Cssd, Admin, PatientQuestionnaire). **forms.DesignVersions**: DesignId + Version (unique), Status (Draft, Testing, Published – one per design, Retired), Source (Designer, Csv, Fhir, Pdf, Copy), Header, Footer, ThirdParty, LicenceNote, ApprovedBy/At, ApprovalNote, PublishedAt, RetiredAt. **forms.Fields**: VersionId + Key, Sequence, Section, Label, Type, Required, Min, Max, ShowIfKey, ShowIfValue, Calculation, MapsTo, Help. **forms.FieldOptions**: VersionId + FieldKey + Sequence, Value, Score. **forms.Entries**: VersionId, PatientId, BookingId, Status (InProgress, Completed, Voided), StartedBy/At, CompletedBy/At, VoidReason. **forms.EntryValues**: EntryId + FieldKey, Value.

## forms.Fields

One field on a designed form.

Patient information: **No link**. Class `FormField` in [FormDesignerModel.cs](../../src/Modules/BrightPAS.Modules.Forms/FormDesignerModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **VersionId** (key) | uniqueidentifier | No link | Link to forms.DesignVersions. |
| **Key** (key) | nvarchar(40) | No link | Name of the setting. |
| Sequence | int | No link | Position in the list, lowest first. |
| Section | nvarchar(100) | Yes | Section heading it sits under. |
| Label | nvarchar(300) | No link | Label shown on screen. |
| Type | nvarchar(12) | No link | Kind of field; see the values. Values: Heading, Text, LongText, Number, Date, YesNo, Choice, MultiChoice, Signature, Calculated, Nhi. |
| Required | bit | No link | True when it must be answered. |
| Min | decimal(12,3) | Yes | Lowest number allowed. |
| Max | decimal(12,3) | Yes | Highest number allowed. |
| ShowIfKey | nvarchar(40) | Yes | Show only when the field ShowIfKey has the value ShowIfValue. |
| ShowIfValue | nvarchar(100) | Yes | Shown only when the other field has this value. |
| Calculation | nvarchar(200) | Yes | Calculated fields: bmi(weight,height) · sum(a,b,…) (scores of choices, yes = 1) · count(a,b,…) (answers that are yes). |
| MapsTo | nvarchar(30) | Yes | The record data element the answer flows into (see FormLogic.DataElements). |
| Help | nvarchar(500) | Yes | Help text under the field. |

- Unique: VersionId, Sequence

**Rules and history.** **forms.Designs**: Code (unique), Name, Category (Clinical, Consent, Audit, Cssd, Admin, PatientQuestionnaire). **forms.DesignVersions**: DesignId + Version (unique), Status (Draft, Testing, Published – one per design, Retired), Source (Designer, Csv, Fhir, Pdf, Copy), Header, Footer, ThirdParty, LicenceNote, ApprovedBy/At, ApprovalNote, PublishedAt, RetiredAt. **forms.Fields**: VersionId + Key, Sequence, Section, Label, Type, Required, Min, Max, ShowIfKey, ShowIfValue, Calculation, MapsTo, Help. **forms.FieldOptions**: VersionId + FieldKey + Sequence, Value, Score. **forms.Entries**: VersionId, PatientId, BookingId, Status (InProgress, Completed, Voided), StartedBy/At, CompletedBy/At, VoidReason. **forms.EntryValues**: EntryId + FieldKey, Value.

## forms.Flags

A warning raised by the answers of a questionnaire.

Patient information: **Yes**. Class `FormFlagRow` in [Forms.cs](../../src/Modules/BrightPAS.Modules.Forms/Forms.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **RequestId** (key) | uniqueidentifier | No link | Link to forms.Requests. |
| **Sequence** (key) | int | No link | Position in the list, lowest first. |
| Level | nvarchar(10) | No link | How serious it is; see the values. |
| Text | nvarchar(300) | No link | Replaces Requests.FlagsJson (flags as shown to the triage nurse. |

**Rules and history.** **forms.Flags** (RequestId, Sequence) PK; Level, Text – replaces Requests.FlagsJson (flags as shown to the triage nurse). R

## forms.Requests

A pre-admission questionnaire sent to a patient.

Patient information: **Yes**. Class `FormRequest` in [Forms.cs](../../src/Modules/BrightPAS.Modules.Forms/Forms.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| DefinitionVersion | nvarchar(20) | No link | PAQ-1. |
| TokenHash | nvarchar(64) | No link | SHA-256 hex, unique. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| ExpiresAt | datetimeoffset | No link | 14 days. |
| Status | nvarchar(20) | No link | Sent/Opened/Submitted/Triaged/Cancelled/Expired. Values: Sent, Opened, Submitted, Triaged, Cancelled, Expired. |
| FailedAttempts | int | No link | Wrong tries since the last success. |
| LockedUntil | datetimeoffset | Yes | Locked until this time after too many wrong tries. |
| OpenedAt | datetimeoffset | Yes | When it was opened. |
| SubmittedAt | datetimeoffset | Yes | When it was submitted. |
| SuggestedCategory | nvarchar(10) | Yes | Triage category suggested from the answers. Values: Green, Amber, Red. |
| TriageCategory | nvarchar(10) | Yes | Green/Amber/Red. Values: Green, Amber, Red. |
| TriageOutcome | nvarchar(100) | Yes | What the nurse decided. |
| TriageNotes | nvarchar(2000) | Yes | The nurse's notes. |
| TriagedBy | nvarchar(100) | Yes | User who triaged it. |
| TriagedAt | datetimeoffset | Yes | When it was triaged. |

- Index: BookingId
- Index: PatientId
- Index: Status, SubmittedAt
- Unique: TokenHash

**Rules and history.** Pre-admission questionnaire link: PatientId, BookingId, DefinitionVersion (PAQ-1), TokenHash (SHA-256 hex, unique), CreatedAt/By, ExpiresAt (14 days), Status (Sent/Opened/Submitted/Triaged/Cancelled/Expired), FailedAttempts, LockedUntil, OpenedAt, SubmittedAt, AnswersJson (question id → answer; "_details" suffix for details), FlagsJson ([{level, text}]), SuggestedCategory, TriageCategory (Green/Amber/Red), TriageOutcome, TriageNotes, TriagedBy/At.
