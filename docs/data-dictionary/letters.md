# Schema `letters`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## letters.LetterAttachments

A PDF sent with a letter (0.15.1: endoscopy report to the GP by HealthLink, embedded as OBX ED).

Patient information: **Yes**. Class `LetterAttachment` in [LettersModel.cs](../../src/Modules/BrightPAS.Modules.Letters/LettersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **LetterId** (key) | uniqueidentifier | No link | PK, FK letters.Letters. |
| FileName | nvarchar(200) | No link | Name of the file as it was given. |
| ContentType | nvarchar(60) | No link | File type, for example application/pdf. |
| Content | varbinary(max) | No link | Varbinary. |

**Rules and history.** **letters.LetterAttachments**: LetterId (PK, FK letters.Letters), FileName, ContentType, Content (varbinary) – PDF sent with a letter (OBX ED in HealthLink). R

## letters.Letters

A letter. The text is filled in from the template when the draft is made, can be edited while Draft, and is locked once Final.

Patient information: **Yes**. Class `Letter` in [LettersModel.cs](../../src/Modules/BrightPAS.Modules.Letters/LettersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | L000001…. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| TemplateCode | nvarchar(30) | No link | Template used. |
| TemplateVersion | int | No link | Version of the template. |
| Kind | nvarchar(30) | No link | Which kind it is; see the values. Values: Appointment, Admission, GpNotification, ReferralAcknowledgement, ReferralDeclined, Custom. |
| Recipient | nvarchar(20) | No link | Kind of recipient; see the values. Values: Patient, Gp, Referrer, Other. |
| RecipientName | nvarchar(200) | No link | Name of the recipient. |
| RecipientAddress | nvarchar(500) | Yes | Address of the recipient. |
| GpPracticeId | uniqueidentifier | Yes | Link to letters.Practices. |
| Subject | nvarchar(200) | No link | Subject line. |
| Body | nvarchar(max) | No link | Locked when Final. |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| ReferralId | uniqueidentifier | Yes | Link to referrals.Referrals. |
| Status | nvarchar(20) | No link | Draft/Final/Sent/Acknowledged/Failed/Void. Values: Draft, Final, Sent, Acknowledged, Failed, Void. |
| Channel | nvarchar(20) | No link | Print/HealthLink. Values: None, Print, HealthLink. |
| PrintCount | int | No link | How many times it was printed. |
| MessageControlId | nvarchar(30) | Yes | HL7 MSH-10. |
| AckCode | nvarchar(5) | Yes | HealthLink answer code. |
| AckText | nvarchar(500) | Yes | HealthLink answer text. |
| AckAt | datetimeoffset | Yes | When the answer came. |
| VoidReason | nvarchar(300) | Yes | Why it was made void. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| Author | nvarchar(150) | Yes | Person who wrote it. |
| FinalisedAt | datetimeoffset | Yes | When it was finalised. |
| FinalisedBy | nvarchar(100) | Yes | User who finalised it. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| WrongRecipientAt | datetimeoffset | Yes | Reported as sent to the wrong person (spec 7.20.3) – a privacy incident is opened and a retraction letter drafted. |
| WrongRecipientReason | nvarchar(500) | Yes | How it came to be sent to the wrong person. |
| CorrectionForId | uniqueidentifier | Yes | → Letters. → letters.Letters. |
| SentBy | nvarchar(100) | Yes | User who sent it. |

- Index: BookingId
- Index: CorrectionForId
- Index: GpPracticeId
- Index: MessageControlId
- Index: PatientId
- Index: ReferralId
- Index: Status, CreatedAt
- Unique: Number

**Rules and history.** Number (L000001…), PatientId, TemplateCode/Version, Kind, Recipient, RecipientName/Address, GpPracticeId, Subject, Body (locked when Final), BookingId, ReferralId, Status (Draft/Final/Sent/Acknowledged/Failed/Void), Channel (Print/HealthLink), PrintCount, MessageControlId (HL7 MSH-10), AckCode/AckText/AckAt, VoidReason, CreatedAt/By, Author, FinalisedAt/By, SentAt/By.

**letters.Letters** (new columns): WrongRecipientAt, WrongRecipientReason, CorrectionForId (→ Letters). New default template RETRACT.

## letters.Practices

A GP practice (or other provider) that receives letters. Matched to patients by HPI facility id.

Patient information: **No link**. Class `GpPractice` in [LettersModel.cs](../../src/Modules/BrightPAS.Modules.Letters/LettersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| HpiFacilityId | nvarchar(10) | Yes | Unique when set. |
| HealthLinkEdi | nvarchar(20) | Yes | HealthLink EDI account of the practice (e.g. "stokemed"). |
| AddressLine1 | nvarchar(150) | Yes | First line of the address. |
| AddressLine2 | nvarchar(150) | Yes | Second line of the address. |
| City | nvarchar(100) | Yes | City or town. |
| Postcode | nvarchar(10) | Yes | Postcode. |
| Phone | nvarchar(30) | Yes | Phone number. |
| Email | nvarchar(200) | Yes | Email address. |
| PreferredChannel | nvarchar(20) | No link | HealthLink/Post/Email. Values: HealthLink, Post, Email. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: HpiFacilityId (only rows where [HpiFacilityId] IS NOT NULL)

**Rules and history.** GP practice: Name, HpiFacilityId (unique when set), HealthLinkEdi, address, Phone, Email, PreferredChannel (HealthLink/Post/Email), IsActive.

## letters.Settings

HealthLink connection (single row). FolderDrop writes HL7 files for the HealthLink messaging client to send and reads acknowledgements back.

Patient information: **No link**. Class `HealthLinkSettings` in [LettersModel.cs](../../src/Modules/BrightPAS.Modules.Letters/LettersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Mode | nvarchar(20) | No link | Off/TestOutbox/FolderDrop. Values: Off, TestOutbox, FolderDrop. |
| SenderEdi | nvarchar(20) | Yes | TDS's own HealthLink EDI account. |
| OutboxFolder | nvarchar(260) | Yes | Folder HealthLink picks letters up from. |
| InboxFolder | nvarchar(260) | Yes | Folder HealthLink puts answers in. |
| NextControlNumber | int | No link | Next message number. |
| NextLetterNumber | int | No link | Next letter number. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** (single row). HealthLink Mode (Off/TestOutbox/FolderDrop), SenderEdi, OutboxFolder, InboxFolder, NextControlNumber, NextLetterNumber, UpdatedAt/By.

## letters.Templates

A template for letters.

Patient information: **No link**. Class `LetterTemplate` in [LettersModel.cs](../../src/Modules/BrightPAS.Modules.Letters/LettersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(30) | No link | Unique. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Kind | nvarchar(30) | No link | Appointment/Admission/GpNotification/ReferralAcknowledgement/ReferralDeclined/Custom. Values: Appointment, Admission, GpNotification, ReferralAcknowledgement, ReferralDeclined, Custom. |
| Recipient | nvarchar(20) | No link | Patient/Gp/Referrer/Other. Values: Patient, Gp, Referrer, Other. |
| Subject | nvarchar(200) | No link | Subject line. |
| Body | nvarchar(max) | No link | Placeholders in {Braces}, whitelisted. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| Version | int | No link | Version number, starting at 1. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

- Unique: Code

**Rules and history.** Code (unique), Name, Kind (Appointment/Admission/GpNotification/ReferralAcknowledgement/ReferralDeclined/Custom), Recipient (Patient/Gp/Referrer/Other), Subject, Body (placeholders in {Braces}, whitelisted), IsActive, Version, UpdatedAt/By.
