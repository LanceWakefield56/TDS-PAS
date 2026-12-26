# BrightPAS.Modules.Reminders

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The SMS & email reminders module. Booking confirmations, reminders, questionnaire links and two-way SMS replies.

## [Gateways.cs](../../src/Modules/BrightPAS.Modules.Reminders/Gateways.cs)

| Name | Kind | Note |
|---|---|---|
| SendResult | record | Returned by ISmsGateway.SendAsync, IEmailGateway.SendAsync and others. |
| ISmsGateway | interface | An SMS vendor. Add a class and register it to support a new vendor; the settings screen picks one by Provider. |
| IEmailGateway | interface | Sends one email. Implemented by SMTP and by the test outbox. |
| ModicaGateway | class | Modica Mobile Gateway REST v1: POST {base}/messages with Basic auth (application name + password) and JSON { destination, content, reference, mask }. 201 Created returns the message id. Replies and delivery receipts arrive at BrightPAS callback URLs configured in Modica (see the installation guide). |
| GenericHttpGateway | class | Any other SMS vendor with an HTTP API: POSTs the configured JSON template ({to}, {message}, {reference}) with an optional auth header. |
| TestSmsGateway | class | Test mode: nothing leaves the server; the message is shown in the outbox as sent. |
| SmtpEmailGateway | class | Sends email through the mail server in the reminder settings. |
| TestEmailGateway | class | Keeps emails in the test outbox; nothing leaves BrightPAS. |
| Addresses | class | Phone and email helpers (country rules in BrightPAS.Core.CountryPacks since 0.45.0). |

## [ReminderService.cs](../../src/Modules/BrightPAS.Modules.Reminders/ReminderService.cs)

| Name | Kind | Note |
|---|---|---|
| ReminderDefaults | record | Installation defaults chosen in Setup (written to appsettings.Production.json). Used only when the settings row is first created. |
| MessageRow | record | Returned by ReminderService.MessagesAsync. |
| ReplyRow | record | Returned by ReminderService.RepliesAsync. |
| TemplateRow | record | Returned by ReminderService.TemplatesAsync. |
| PreferenceView | record | Returned by ReminderService.PreferenceAsync. |
| ReminderService | class | Queues, holds, sends and recalls SMS and email messages, and handles replies and opt-outs. |
| ReminderService.SettingsUpdate | record | Input to ReminderService.UpdateSettingsAsync. |
| ReminderService.Appointment | record | Returned by ReminderService.AppointmentsAsync, and passed to ReminderService.Values. |

## [RemindersModel.cs](../../src/Modules/BrightPAS.Modules.Reminders/RemindersModel.cs)

| Name | Kind | Note |
|---|---|---|
| RemindersModule | class | The SMS & email reminders module. Booking confirmations, reminders, questionnaire links and two-way SMS replies. |
| SmsProvider | enum | SMS vendor. Modica is the TDS default (spec 6); others can be chosen in Setup or on the settings screen without code changes. |
| EmailProvider | enum | Choices for SmtpEmailGateway.Provider, TestEmailGateway.Provider, ReminderDefaults.EmailProvider and others. |
| Channel | enum | Choices for MessageTemplate.Channel, OptOut.Channel, OutboundMessage.Channel. |
| MessageKind | enum | Choices for MessageTemplate.Kind and OutboundMessage.Kind. |
| MessageStatus | enum | Choices for OutboundMessage.Status. |
| ReplyMeaning | enum | Choices for InboundMessage.Meaning. |
| ReplyStatus | enum | Choices for InboundMessage.Status. |
| ReminderSettings | class | Single settings row (Id 1). Secrets are stored encrypted with ISecretProtector and never returned to the browser. |
| MessageTemplate | class | The wording of a kind of message. |
| ContactPreference | class | Per-patient communication preferences. No row means: SMS and email allowed, English. |
| OptOut | class | An address (mobile number or email) that must not be messaged (UEMA 2007 unsubscribe). |
| OutboundMessage | class | An SMS or email to a patient or staff member. |
| InboundMessage | class | A reply received from a patient. |
| RemindersDbContext | class | Database tables of the SMS & email reminders module and how they are stored (keys, lengths, indexes). |
| RemindersDbContextFactory | class | Lets the dotnet ef tool create RemindersDbContext when a migration is made. Not used when BrightPAS runs. |
| ISecretProtector | interface | Encrypts vendor passwords at rest. The web host implements it with ASP.NET Core Data Protection (DPAPI-protected keys). |

## Tables

- [reminders.Messages](../data-dictionary/reminders.md#remindersmessages)
- [reminders.OptOuts](../data-dictionary/reminders.md#remindersoptouts)
- [reminders.Preferences](../data-dictionary/reminders.md#reminderspreferences)
- [reminders.Replies](../data-dictionary/reminders.md#remindersreplies)
- [reminders.Settings](../data-dictionary/reminders.md#reminderssettings)
- [reminders.Templates](../data-dictionary/reminders.md#reminderstemplates)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/hooks/sms/{key}/inbound` | public | RemindersModule.Id | ReminderService.WebhookKeyMatchesAsync, ReminderService.SettingsAsync, ReminderService.HandleReplyAsync |
| POST `/api/hooks/sms/{key}/status` | public | RemindersModule.Id | ReminderService.WebhookKeyMatchesAsync, ReminderService.HandleDeliveryReceiptAsync |
| POST `/api/medicines/reactions/{id:guid}/email` | MedicinesReactions | MedicinesModule.Id | ReactionService.EmailAddressAsync, ReminderService.SettingsAsync, ReactionService.RecordSentAsync |
| POST `/api/outbox/messages/{id:guid}/recall` | RemindersView |  | ReminderService.RecallAsync |
| POST `/api/outbox/messages/{id:guid}/release` | RemindersView |  | ReminderService.ReleaseAsync |
| POST `/api/outbox/messages/{id:guid}/send-now` | RemindersManage |  | ReminderService.SendNowAsync |
| POST `/api/outbox/messages/{id:guid}/wrong-recipient` | RemindersView |  | ReminderService.WrongRecipientAsync |
| GET `/api/outbox/settings` | RemindersView |  | ReminderService.SettingsAsync |
| PUT `/api/outbox/settings` | RemindersManage |  | ReminderService.SaveSafetyAsync |
| GET `/api/reminders/messages` | RemindersView | RemindersModule.Id | ReminderService.MessagesAsync |
| POST `/api/reminders/messages/{id:guid}/cancel` | RemindersView | RemindersModule.Id | ReminderService.CancelAsync |
| POST `/api/reminders/messages/{id:guid}/retry` | RemindersView | RemindersModule.Id | ReminderService.RetryAsync |
| POST `/api/reminders/opt-outs` | RemindersView | RemindersModule.Id | ReminderService.SetOptOutAsync |
| GET `/api/reminders/patients/{id:guid}` | RemindersView | RemindersModule.Id | ReminderService.PreferenceAsync, ReminderService.MessagesAsync |
| PUT `/api/reminders/patients/{id:guid}` | RemindersView | RemindersModule.Id | ReminderService.SetPreferenceAsync |
| GET `/api/reminders/replies` | RemindersView | RemindersModule.Id | ReminderService.RepliesAsync |
| POST `/api/reminders/replies/{id:guid}/handled` | RemindersView | RemindersModule.Id | ReminderService.MarkReplyHandledAsync |
| POST `/api/reminders/run-now` | RemindersManage | RemindersModule.Id | ReminderService.RunCycleAsync |
| GET `/api/reminders/settings` | RemindersManage | RemindersModule.Id | ReminderService.SettingsAsync, ReminderService.WebhookKeyAsync |
| PUT `/api/reminders/settings` | RemindersManage | RemindersModule.Id | ReminderService.UpdateSettingsAsync |
| POST `/api/reminders/settings/rotate-callback-key` | RemindersManage | RemindersModule.Id | ReminderService.RotateWebhookKeyAsync |
| POST `/api/reminders/simulate-reply` | RemindersManage | RemindersModule.Id | ReminderService.SettingsAsync, ReminderService.HandleReplyAsync |
| GET `/api/reminders/status` | RemindersView | RemindersModule.Id | ReminderService.ProblemsAsync, ReminderService.CountsAsync |
| GET `/api/reminders/templates` | RemindersManage | RemindersModule.Id | ReminderService.TemplatesAsync |
| PUT `/api/reminders/templates` | RemindersManage | RemindersModule.Id | ReminderService.SaveTemplateAsync |
| POST `/api/reminders/test` | RemindersManage | RemindersModule.Id | ReminderService.QueueTestAsync, ReminderService.SendDueAsync, ReminderService.MessagesAsync |
