# BrightPAS.Modules.Letters

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Letters & documents module. Letter templates, letters to patients, GPs and referrers, printing and GP messaging via HealthLink.

## [HealthLinkService.cs](../../src/Modules/BrightPAS.Modules.Letters/HealthLinkService.cs)

| Name | Kind | Note |
|---|---|---|
| HealthLinkSettingsEdit | record | Request body for PUT /api/letters/healthlink. |
| HealthLinkService | class | Sends final letters to GP practices through HealthLink as HL7 v2.4 REF^I12 messages (the structure used for NZ referrals, status and discharge letters, HISO 10011.2) with the letter text in an OBX FT segment. FolderDrop mode writes one .hl7 file per letter into the outbox folder that the HealthLink messaging client sends, and reads ACK files back from the inbox folder. TestOutbox mode records the message without sending it. The exact HealthLink profile (segments, EDI addressing) must be confirmed with HealthLink before live use. |
| HealthLinkService.Ack | record | Returned by HealthLinkService.ParseAck. |

## [LetterService.cs](../../src/Modules/BrightPAS.Modules.Letters/LetterService.cs)

| Name | Kind | Note |
|---|---|---|
| TemplateEdit | record | Request body for PUT /api/letters/templates. |
| PracticeEdit | record | Request body for POST /api/letters/practices. |
| NewLetter | record | Request body for POST /api/letters/. |
| DraftEdit | record | Request body for PUT /api/letters/{id:guid}. |
| LetterRow | record | Returned by LetterService.ListAsync. |
| LetterService | class | Letters: templates with placeholders, drafts filled in from the patient/booking/referral, finalising (locks the text), printing and voiding. |

## [LettersModel.cs](../../src/Modules/BrightPAS.Modules.Letters/LettersModel.cs)

| Name | Kind | Note |
|---|---|---|
| LettersModule | class | The Letters & documents module. Letter templates, letters to patients, GPs and referrers, printing and GP messaging via HealthLink. |
| LetterKind | enum | Choices for TemplateEdit.Kind, LetterTemplate.Kind, Letter.Kind. |
| RecipientType | enum | Choices for TemplateEdit.Recipient, LetterTemplate.Recipient, Letter.Recipient. |
| LetterStatus | enum | Choices for Letter.Status. |
| LetterChannel | enum | Choices for Letter.Channel. |
| DeliveryChannel | enum | Choices for PracticeEdit.PreferredChannel and GpPractice.PreferredChannel. |
| HealthLinkMode | enum | Choices for HealthLinkSettingsEdit.Mode and HealthLinkSettings.Mode. |
| GpPractice | class | A GP practice (or other provider) that receives letters. Matched to patients by HPI facility id. |
| LetterTemplate | class | A template for letters. |
| Letter | class | A letter. The text is filled in from the template when the draft is made, can be edited while Draft, and is locked once Final. |
| LetterAttachment | class | A PDF sent with a letter (0.15.1: endoscopy report to the GP by HealthLink, embedded as OBX ED). |
| HealthLinkSettings | class | HealthLink connection (single row). FolderDrop writes HL7 files for the HealthLink messaging client to send and reads acknowledgements back. |
| LettersDbContext | class | Database tables of the Letters & documents module and how they are stored (keys, lengths, indexes). |
| LettersDbContextFactory | class | Lets the dotnet ef tool create LettersDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [letters.LetterAttachments](../data-dictionary/letters.md#lettersletterattachments)
- [letters.Letters](../data-dictionary/letters.md#lettersletters)
- [letters.Practices](../data-dictionary/letters.md#letterspractices)
- [letters.Settings](../data-dictionary/letters.md#letterssettings)
- [letters.Templates](../data-dictionary/letters.md#letterstemplates)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/letters/` | LettersView | LettersModule.Id | LetterService.ListAsync |
| POST `/api/letters/` | LettersWrite | LettersModule.Id | LetterService.CreateDraftAsync |
| GET `/api/letters/admin/practices` | LettersTemplates | LettersModule.Id | LetterService.PracticesAsync |
| GET `/api/letters/admin/templates` | LettersTemplates | LettersModule.Id | LetterService.TemplatesAsync |
| GET `/api/letters/healthlink` | LettersTemplates | LettersModule.Id | LetterService.SettingsAsync |
| PUT `/api/letters/healthlink` | LettersTemplates | LettersModule.Id | HealthLinkService.UpdateSettingsAsync |
| GET `/api/letters/practices` | LettersView | LettersModule.Id | LetterService.PracticesAsync |
| POST `/api/letters/practices` | LettersTemplates | LettersModule.Id | LetterService.SavePracticeAsync |
| GET `/api/letters/templates` | LettersView | LettersModule.Id | LetterService.TemplatesAsync |
| PUT `/api/letters/templates` | LettersTemplates | LettersModule.Id | LetterService.SaveTemplateAsync |
| GET `/api/letters/{id:guid}` | LettersView | LettersModule.Id | LetterService.GetAsync, LetterService.PracticesAsync |
| PUT `/api/letters/{id:guid}` | LettersWrite | LettersModule.Id | LetterService.UpdateDraftAsync |
| POST `/api/letters/{id:guid}/finalise` | LettersWrite | LettersModule.Id | LetterService.FinaliseAsync |
| POST `/api/letters/{id:guid}/pdf` | LettersView | LettersModule.Id | LetterService.GetAsync, BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync, BrightPAS.Web.Security.SecureExportService.ExportPdfAsync |
| POST `/api/letters/{id:guid}/printed` | LettersWrite | LettersModule.Id | LetterService.RecordPrintAsync |
| POST `/api/letters/{id:guid}/send` | LettersWrite | LettersModule.Id | HealthLinkService.SendAsync |
| POST `/api/letters/{id:guid}/void` | LettersWrite | LettersModule.Id | LetterService.VoidAsync |
| POST `/api/outbox/letters/{id:guid}/wrong-recipient` | LettersWrite |  | LetterService.WrongRecipientAsync |
