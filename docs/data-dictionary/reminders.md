# Schema `reminders`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## reminders.Messages

An SMS or email to a patient or staff member.

Patient information: **Yes**. Class `OutboundMessage` in [RemindersModel.cs](../../src/Modules/BrightPAS.Modules.Reminders/RemindersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | Yes | The patient the message is about; null for test messages sent from the settings page (0.12.3). → patients.Patients. |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| AppointmentDate | date | Yes | Date of the appointment it is about. |
| Kind | nvarchar(30) | No link | Which kind it is; see the values. Values: BookingConfirmation, DayBeforeReminder, FormLink, ReplyConfirmed, ReplyCancelRequested, OptOutConfirmed, Test, PortalLink, FollowUpCheckIn, ConsentLink, PaymentLink, Statement, OverdueReminder, PlanInstalment, Campaign. |
| Channel | nvarchar(10) | No link | SMS or email. Values: Sms, Email. |
| Address | nvarchar(200) | No link | Postal address. |
| Subject | nvarchar(200) | Yes | Subject line. |
| Body | nvarchar(4000) | No link | Questionnaire link replaced by "[questionnaire link]". |
| SecretLink | nvarchar(500) | Yes | Questionnaire links are secrets: removed from the stored text once sent. |
| Status | nvarchar(20) | No link | Queued, Sending, Sent, Delivered, Failed, Cancelled, Suppressed. Values: Queued, Sending, Sent, Delivered, Failed, Cancelled, Suppressed. |
| IgnoreQuietHours | bit | No link | Staff-triggered messages go straight away; automatic ones wait for the end of quiet hours. |
| Provider | nvarchar(30) | Yes | Service used to send it. |
| ProviderMessageId | nvarchar(100) | Yes | The service's message id. |
| Attempts | int | No link | How many times it has been tried. |
| NextAttemptAt | datetimeoffset | No link | When it is tried again. |
| LastError | nvarchar(1000) | Yes | Error message from the last failure. |
| DedupeKey | nvarchar(100) | Yes | Unique when set. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| DeliveredAt | datetimeoffset | Yes | When it was delivered. |
| RequiresRelease | bit | No link | True when staff must release it first. |
| ReleasedBy | nvarchar(100) | Yes | User who released it. |
| ReleasedAt | datetimeoffset | Yes | When it was released. |
| RecalledBy | nvarchar(100) | Yes | User who recalled it. |
| RecalledAt | datetimeoffset | Yes | When it was recalled. |
| RecallReason | nvarchar(500) | Yes | Why it was recalled. |
| WrongRecipientAt | datetimeoffset | Yes | When it was reported as sent to the wrong person. |
| CorrectionForId | uniqueidentifier | Yes | → Messages. → reminders.Messages. |

- Index: Address, CreatedAt
- Index: BookingId
- Index: CorrectionForId
- Index: PatientId
- Index: ProviderMessageId
- Index: Status, NextAttemptAt
- Unique: DedupeKey (only rows where [DedupeKey] IS NOT NULL)

**Rules and history.** Outbound message: PatientId (null for test messages sent from the settings page – 0.12.3; otherwise FK to patients.Patients), BookingId, AppointmentDate, Kind, Channel, Address, Subject, Body (questionnaire link replaced by "[questionnaire link]"), SecretLink (**Restricted**, cleared when sent/closed), Status (Queued, Sending, Sent, Delivered, Failed, Cancelled, Suppressed), IgnoreQuietHours, Provider, ProviderMessageId, Attempts, NextAttemptAt, LastError, DedupeKey (unique when set), CreatedAt/By, SentAt, DeliveredAt. **Clinical-adjacent:** contact details and appointment dates.

**reminders.Messages** (new columns): RequiresRelease, ReleasedBy/At, RecalledBy/At, RecallReason, WrongRecipientAt, CorrectionForId (→ Messages). **reminders.Settings**: HoldSeconds (120), BulkHoldSeconds (600), ReviewKinds.

## reminders.OptOuts

An address (mobile number or email) that must not be messaged (UEMA 2007 unsubscribe).

Patient information: **No link**. Class `OptOut` in [RemindersModel.cs](../../src/Modules/BrightPAS.Modules.Reminders/RemindersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Channel | nvarchar(10) | No link | SMS or email. Values: Sms, Email. |
| Address | nvarchar(200) | No link | E.164 mobile or lower-case email; unique. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| Source | nvarchar(100) | No link | E.g. "SMS reply STOP" or staff user. |

- Unique: Channel, Address

**Rules and history.** Channel + Address (E.164 mobile or lower-case email; unique), CreatedAt, Source (e.g. "SMS reply STOP" or staff user). UEMA 2007 unsubscribe register.

## reminders.Preferences

Per-patient communication preferences. No row means: SMS and email allowed, English.

Patient information: **Yes**. Class `ContactPreference` in [RemindersModel.cs](../../src/Modules/BrightPAS.Modules.Reminders/RemindersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **PatientId** (key) | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| AllowSms | bit | No link | True when the patient agrees to SMS. |
| AllowEmail | bit | No link | True when the patient agrees to email. |
| Language | nvarchar(5) | No link | En/mi. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** PatientId (PK), AllowSms, AllowEmail, Language (en/mi), UpdatedAt/By. No row = SMS and email allowed, English.

## reminders.Replies

A reply received from a patient.

Patient information: **Yes**. Class `InboundMessage` in [RemindersModel.cs](../../src/Modules/BrightPAS.Modules.Reminders/RemindersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| From | nvarchar(200) | No link | E.164. |
| Body | nvarchar(2000) | No link | Text of the reply. |
| ReceivedAt | datetimeoffset | No link | When BrightPAS received it. |
| Provider | nvarchar(30) | No link | Service that received it. |
| ProviderMessageId | nvarchar(100) | Yes | The service's message id. |
| ReplyToProviderId | nvarchar(100) | Yes | Id of the message it answers. |
| MatchedMessageId | uniqueidentifier | Yes | Link to reminders.Messages. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| Meaning | nvarchar(20) | No link | Confirm, Cancel, OptOut, OptIn, Unknown. Values: Confirm, Cancel, OptOut, OptIn, Unknown. |
| ActionTaken | nvarchar(300) | No link | What BrightPAS did with it. |
| Status | nvarchar(20) | No link | New, Handled. Values: New, Handled. |
| HandledBy | nvarchar(100) | Yes | User who handled it. |
| HandledAt | datetimeoffset | Yes | When it was handled. |
| Note | nvarchar(1000) | Yes | Free-text note. |

- Index: BookingId
- Index: MatchedMessageId
- Index: PatientId
- Index: ProviderMessageId
- Index: Status, ReceivedAt

**Rules and history.** Inbound SMS: From (E.164), Body, ReceivedAt, Provider, ProviderMessageId, ReplyToProviderId, MatchedMessageId, PatientId, BookingId, Meaning (Confirm, Cancel, OptOut, OptIn, Unknown), ActionTaken, Status (New, Handled), HandledBy/At, Note.

## reminders.Settings

Single settings row (Id 1). Secrets are stored encrypted with ISecretProtector and never returned to the browser.

Patient information: **No link**. Class `ReminderSettings` in [RemindersModel.cs](../../src/Modules/BrightPAS.Modules.Reminders/RemindersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| SmsProvider | nvarchar(20) | No link | Service that sends SMS. Values: Modica, GenericHttp, TestOutbox, Off. |
| EmailProvider | nvarchar(20) | No link | Service that sends email. Values: Smtp, TestOutbox, Off. |
| SendBookingConfirmation | bit | No link | True when bookings are confirmed. |
| HoldSeconds | int | No link | Seconds a message sent by a person waits in the outbox (undo possible). Spec 7.19.1 default 2 minutes. |
| BulkHoldSeconds | int | No link | Seconds bulk reminders (confirmations, day-before) wait before release. Default 10 minutes. |
| ReviewKinds | nvarchar(300) | Yes | Message kinds (comma separated) that a second person must release before they go. |
| SendDayBeforeReminder | bit | No link | True when a reminder goes out the day before. |
| SendEmailCopies | bit | No link | True when an email copy is sent too. |
| DayBeforeHour | int | No link | Local hour (0–23) from which next-day reminders are sent. |
| ArrivalLeadMinutes | int | No link | Arrival time shown to patients = planned start minus this many minutes. |
| QuietStart | time | No link | No messages are sent after this time. |
| QuietEnd | time | No link | Messages start again at this time. |
| ClinicName | nvarchar(100) | No link | Name used in messages. |
| ClinicPhone | nvarchar(30) | No link | Phone number used in messages. |
| ConfirmationsFrom | datetimeoffset | No link | Only bookings created after this moment get automatic confirmations (so switching on does not message every existing booking). |
| ModicaBaseUrl | nvarchar(200) | No link | Web address of Modica. |
| ModicaApplication | nvarchar(100) | Yes | Modica application name. |
| ModicaPasswordProtected | nvarchar(1000) | Yes | Modica password, encrypted. |
| ModicaMask | nvarchar(20) | Yes | Sender name shown on the SMS. |
| GenericUrl | nvarchar(300) | Yes | Web address of another SMS service. |
| GenericAuthHeader | nvarchar(100) | Yes | Name of the sign-in header. |
| GenericAuthValueProtected | nvarchar(1000) | Yes | Value of the sign-in header, encrypted. |
| GenericBodyTemplate | nvarchar(2000) | No link | Shape of the request to the service. |
| SmtpHost | nvarchar(200) | Yes | Mail server. |
| SmtpPort | int | No link | Mail server port. |
| SmtpStartTls | bit | No link | True when the mail link is encrypted. |
| SmtpUser | nvarchar(200) | Yes | Mail server user. |
| SmtpPasswordProtected | nvarchar(1000) | Yes | Mail server password, encrypted. |
| FromAddress | nvarchar(200) | Yes | Sender email address. |
| FromName | nvarchar(100) | No link | Sender name. |
| WebhookKeyProtected | nvarchar(1000) | Yes | Secret part of the vendor callback URLs (replies and delivery receipts). |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** (single row, Id = 1). SMS vendor (`Modica` default, `GenericHttp`, `TestOutbox`, `Off`), email sender (`Smtp`, `TestOutbox`, `Off`), what to send, next-day send hour, arrival lead minutes, quiet hours, clinic name/phone, `ConfirmationsFrom`, Modica URL/application/mask, generic vendor URL/header/body template, SMTP host/port/STARTTLS/user/from. **Restricted:** `*Protected` columns hold Data Protection–encrypted secrets (Modica password, vendor auth value, SMTP password, callback key).

**reminders.Messages** (new columns): RequiresRelease, ReleasedBy/At, RecalledBy/At, RecallReason, WrongRecipientAt, CorrectionForId (→ Messages). **reminders.Settings**: HoldSeconds (120), BulkHoldSeconds (600), ReviewKinds.

## reminders.Templates

The wording of a kind of message.

Patient information: **No link**. Class `MessageTemplate` in [RemindersModel.cs](../../src/Modules/BrightPAS.Modules.Reminders/RemindersModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(30) | No link | BookingConfirmation, DayBeforeReminder, FormLink, ReplyConfirmed, ReplyCancelRequested, OptOutConfirmed, Test. Values: BookingConfirmation, DayBeforeReminder, FormLink, ReplyConfirmed, ReplyCancelRequested, OptOutConfirmed, Test, PortalLink, FollowUpCheckIn, ConsentLink, PaymentLink, Statement, OverdueReminder, PlanInstalment, Campaign. |
| Channel | nvarchar(10) | No link | Sms, Email. Values: Sms, Email. |
| Language | nvarchar(5) | No link | "en" or "mi". Te reo Māori templates are written and checked by TDS before they are switched on. |
| Subject | nvarchar(200) | Yes | Email. |
| Body | nvarchar(4000) | No link | ≤612 chars SMS, ≤4000 email. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Unique: Kind, Channel, Language

**Rules and history.** Kind (BookingConfirmation, DayBeforeReminder, FormLink, ReplyConfirmed, ReplyCancelRequested, OptOutConfirmed, Test) × Channel (Sms, Email) × Language (en, mi) – unique. Subject (email), Body (≤612 chars SMS, ≤4000 email), IsActive, UpdatedAt/By. Placeholders only from the allowed list (no clinical detail).
