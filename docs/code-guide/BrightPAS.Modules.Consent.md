# BrightPAS.Modules.Consent

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

E-consent with patient education (0.29.0, ADR 0042). TDS keeps procedure information sheets (what the operation is, benefits, risks with how often they happen, alternatives, what happens without treatment, getting ready, recovery, videos and web pages), versioned and approved by a clinician. For each booking the surgeon's team prepares a consent from the sheet (adding risks that apply to this patient) and sends the patient a secret link (date of birth as a second factor). The patient reads each section, can ask the surgeon a question, and signs (themselves, or a parent / guardian / welfare guardian / EPOA attorney), with an interpreter recorded if one helped. A signed PDF is filed in the patient record. What the patient signs at home is the pre-admission consent (preliminary). On admission the surgeon or clinician goes through it with the patient, the patient signs again, and the consent is confirmed, which ticks the theatre "consent" check (0.53.0). Paper consent can be scanned in instead. The patient can withdraw at any time before surgery. BrightPAS records consent; the surgeon remains responsible for the consent discussion.

## [ConsentExamples.cs](../../src/Modules/BrightPAS.Modules.Consent/ConsentExamples.cs)

| Name | Kind | Note |
|---|---|---|
| ConsentExamples | class | Example information sheets for demonstration and tests. The wording is general patient information written for BrightPAS – NOT clinically reviewed. TDS's surgeons must rewrite and approve their own sheets (with their own figures) before patients see them. |

## [ConsentModel.cs](../../src/Modules/BrightPAS.Modules.Consent/ConsentModel.cs)

| Name | Kind | Note |
|---|---|---|
| ConsentModule | class | E-consent with patient education (0.29.0, ADR 0042). TDS keeps procedure information sheets (what the operation is, benefits, risks with how often they happen, alternatives, what happens without treatment, getting ready, recovery, videos and web pages), versioned and approved by a clinician. For each booking the surgeon's team prepares a consent from the sheet (adding risks that apply to this patient) and sends the patient a secret link (date of birth as a second factor). The patient reads each section, can ask the surgeon a question, and signs (themselves, or a parent / guardian / welfare guardian / EPOA attorney), with an interpreter recorded if one helped. A signed PDF is filed in the patient record. What the patient signs at home is the pre-admission consent (preliminary). On admission the surgeon or clinician goes through it with the patient, the patient signs again, and the consent is confirmed, which ticks the theatre "consent" check (0.53.0). Paper consent can be scanned in instead. The patient can withdraw at any time before surgery. BrightPAS records consent; the surgeon remains responsible for the consent discussion. |
| SheetStatus | enum | Draft: being written. Published: the one in use (one per code). Retired: replaced or withdrawn; kept because signed consents refer to it. |
| RiskFrequency | enum | How often a risk happens, in the words the Royal Colleges use (with the numbers shown to the patient). |
| ConsentSheet | class | A procedure information sheet (one version). The text the patient reads before they sign. |
| SheetRisk | class | One risk listed on an information sheet. |
| SheetLink | class | A video or web page the patient can watch or read (opens outside BrightPAS). |
| ConsentStatus | enum | Draft: prepared, not sent. Sent: the patient has the link. Signed: the pre-admission consent – the patient (or their representative) signed before coming in, online or on paper; it is preliminary. Confirmed: confirmed on admission – the surgeon or clinician went through it with the patient on the day and the patient signed again (0.53.0). Withdrawn: the patient withdrew consent, or staff cancelled it. |
| ConsentMethod | enum | Choices for ConsentRecord.Method. |
| SignerKind | enum | Who signed. Under-16s and people who cannot consent are signed for by a representative (NZ Code of Rights, right 7). |
| ConsentRecord | class | Consent for one booking. |
| ConsentQuestion | class | A question from the patient and the answer from the surgeon's team (shown to the patient when they open the link again). |
| ConsentSettings | class | Settings for e-consent (one row). |
| AdmissionItems | class | 0.53.0: what the clinician goes through with the patient on admission (NZ Code of Rights, right 6; MCNZ informed consent statement). |
| ConsentDbContext | class | Database tables of the E-consent and patient education module and how they are stored (keys, lengths, indexes). |
| ConsentDbContextFactory | class | Lets the dotnet ef tool create ConsentDbContext when a migration is made. Not used when BrightPAS runs. |

## [ConsentService.cs](../../src/Modules/BrightPAS.Modules.Consent/ConsentService.cs)

| Name | Kind | Note |
|---|---|---|
| SheetSnapshot | record | The sheet as the patient saw it, kept with the consent. |
| SnapshotRisk | record | Part of SheetSnapshot.Risks and ConsentSection.Risks. |
| SnapshotLink | record | Part of SheetSnapshot.Links and PublicView.Links. |
| ConsentSection | record | One section the patient reads (and marks as read) before signing. |
| ConfirmInput | record | Confirming on admission (0.53.0): who signed again, and either a drawn signature or a tick that they signed a printed copy. |
| SignInput | record | Input to ConsentService.SignAsync. |
| PaperInput | record | Request body for POST /api/consent/paper. |
| ConsentRow | record | Returned by ConsentService.ListAsync. |
| PrepareRow | record | A booking coming up that has no consent yet (the "To prepare" list). |
| ConsentPdfModel | record | Everything the signed PDF shows. |
| IConsentPdf | interface | Draws the signed consent as a PDF (MigraDoc in the web host). |
| ConsentService | class | Consent for a booking: prepare from a sheet, send the patient a secret link, the patient reads, asks and signs (or paper is scanned in), a clinician confirms on the day; withdrawn at any time before surgery. Every step is audited against the patient. |
| ConsentService.PublicView | record | Returned by ConsentService.ViewAsync. |
| ConsentService.QuestionAnswer | record | Part of PublicView.Questions. |

## [ConsentSheetService.cs](../../src/Modules/BrightPAS.Modules.Consent/ConsentSheetService.cs)

| Name | Kind | Note |
|---|---|---|
| RiskEdit | record | Input to ConsentSheetService.SheetEdit. |
| LinkEdit | record | Input to ConsentSheetService.SheetEdit. |
| SheetEdit | record | Returned by ConsentEndpoints.Edit, and passed to ConsentSheetService.Validate. |
| ConsentSheetService | class | Procedure information sheets: written as drafts, approved by a second clinician (consent.approve) and then published. Publishing a version retires the previous published version of the same code. Published and retired sheets never change – a new version is made from them instead. |

## Tables

- [consent.Consents](../data-dictionary/consent.md#consentconsents)
- [consent.Links](../data-dictionary/consent.md#consentlinks)
- [consent.Questions](../data-dictionary/consent.md#consentquestions)
- [consent.Risks](../data-dictionary/consent.md#consentrisks)
- [consent.Settings](../data-dictionary/consent.md#consentsettings)
- [consent.Sheets](../data-dictionary/consent.md#consentsheets)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/consent/` | ConsentAny | ConsentModule.Id | ConsentService.ListAsync |
| POST `/api/consent/` | ConsentManage | ConsentModule.Id | ConsentService.PrepareAsync |
| GET `/api/consent/booking/{bookingId:guid}` | ConsentAny | ConsentModule.Id | ConsentService.ForBookingAsync |
| GET `/api/consent/count` | ConsentAny | ConsentModule.Id | ConsentService.OpenQuestionsAsync |
| POST `/api/consent/paper` | ConsentManage | ConsentModule.Id | ConsentService.RecordPaperAsync |
| GET `/api/consent/prepare` | ConsentAny | ConsentModule.Id | ConsentService.ToPrepareAsync |
| POST `/api/consent/questions/{questionId:guid}/answer` | ConsentManage | ConsentModule.Id | ConsentService.AnswerAsync |
| GET `/api/consent/settings` | ConsentAny | ConsentModule.Id | ConsentService.SettingsAsync |
| PUT `/api/consent/settings` | ConsentSheetsAny | ConsentModule.Id | ConsentService.SaveSettingsAsync |
| GET `/api/consent/sheets` | ConsentAny | ConsentModule.Id | ConsentSheetService.ListAsync |
| POST `/api/consent/sheets` | ConsentSheets | ConsentModule.Id | ConsentSheetService.SaveDraftAsync |
| POST `/api/consent/sheets/examples` | ConsentSheets | ConsentModule.Id | ConsentSheetService.SeedExamplesAsync |
| GET `/api/consent/sheets/suggest` | ConsentAny | ConsentModule.Id | ConsentSheetService.SuggestAsync |
| GET `/api/consent/sheets/{id:guid}` | ConsentAny | ConsentModule.Id | ConsentSheetService.GetAsync |
| PUT `/api/consent/sheets/{id:guid}` | ConsentSheets | ConsentModule.Id | ConsentSheetService.GetAsync, ConsentSheetService.SaveDraftAsync |
| POST `/api/consent/sheets/{id:guid}/approve` | ConsentApprove | ConsentModule.Id | ConsentSheetService.ApproveAsync |
| POST `/api/consent/sheets/{id:guid}/new-version` | ConsentSheets | ConsentModule.Id | ConsentSheetService.NewVersionAsync |
| POST `/api/consent/sheets/{id:guid}/retire` | ConsentSheetsAny | ConsentModule.Id | ConsentSheetService.RetireAsync |
| GET `/api/consent/{id:guid}` | ConsentAny | ConsentModule.Id | ConsentService.GetAsync, ConsentService.FlagsForAsync |
| PUT `/api/consent/{id:guid}` | ConsentManage | ConsentModule.Id | ConsentService.EditDraftAsync |
| POST `/api/consent/{id:guid}/anaesthetic` | ConsentConfirm | ConsentModule.Id | ConsentService.ConfirmAnaestheticAsync |
| POST `/api/consent/{id:guid}/confirm` | ConsentConfirm | ConsentModule.Id | ConsentService.ConfirmAsync |
| GET `/api/consent/{id:guid}/pdf` | ConsentAny | ConsentModule.Id | ConsentService.GetAsync, ConsentService.PdfAsync |
| POST `/api/consent/{id:guid}/send` | ConsentManage | ConsentModule.Id | ConsentService.SendAsync |
| POST `/api/consent/{id:guid}/withdraw` | ConsentManage | ConsentModule.Id | ConsentService.WithdrawAsync |
| GET `/api/e/{token}/` | public | ConsentModule.Id | ConsentService.PublicStatusAsync |
| POST `/api/e/{token}/ask` | public | ConsentModule.Id | ConsentService.AskAsync |
| POST `/api/e/{token}/open` | public | ConsentModule.Id | ConsentService.VerifyAsync, ConsentService.ViewAsync |
| POST `/api/e/{token}/read` | public | ConsentModule.Id | ConsentService.MarkReadAsync |
| POST `/api/e/{token}/sign` | public | ConsentModule.Id | ConsentService.SignAsync |
| POST `/api/e/{token}/withdraw` | public | ConsentModule.Id | ConsentService.PatientWithdrawAsync |
