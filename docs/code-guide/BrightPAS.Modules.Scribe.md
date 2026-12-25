# BrightPAS.Modules.Scribe

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

BrightPAS Scribe (spec 7.22, ADR 0028): AI dictation in free-text fields and an ambient scribe that records a consultation (with consent), transcribes it and drafts a note from a TDS-approved template. Drafts only – a clinician reviews and signs. The speech engine and drafting engine are pluggable (on site or cloud, with de-identification for cloud). Medow Health can be chosen instead (spec 7.17).

## [AudioStore.cs](../../src/Modules/BrightPAS.Modules.Scribe/AudioStore.cs)

| Name | Kind | Note |
|---|---|---|
| AudioStore | class | Consultation audio, encrypted at rest (Data Protection, same as patient documents) in numbered parts under the scribe folder (config Scribe:AudioPath, default &lt;data>\scribe written by Setup). Deleted when the note is signed or discarded, or after the retention period. |

## [ScribeModel.cs](../../src/Modules/BrightPAS.Modules.Scribe/ScribeModel.cs)

| Name | Kind | Note |
|---|---|---|
| ScribeModule | class | BrightPAS Scribe (spec 7.22, ADR 0028): AI dictation in free-text fields and an ambient scribe that records a consultation (with consent), transcribes it and drafts a note from a TDS-approved template. Drafts only – a clinician reviews and signs. The speech engine and drafting engine are pluggable (on site or cloud, with de-identification for cloud). Medow Health can be chosen instead (spec 7.17). |
| ScribeProvider | enum | Choices for ScribeSettings.Provider, ScribeConsent.Product, ScribeSession.Provider and others. |
| SpeechMode | enum | Speech to text: Off, an OpenAI-compatible transcription server on site (e.g. Whisper), or a cloud service (audio leaves TDS – needs approval). |
| DraftMode | enum | Drafting: template only (no AI), an on-site language model (OpenAI-compatible chat), or the Claude API with a de-identified transcript. |
| ScribeContext | enum | Choices for ScribeTemplate.Context, ScribeSession.Context, TemplateEdit.Context and others. |
| SessionStatus | enum | Choices for ScribeSession.Status. |
| TemplateStatus | enum | Choices for ScribeTemplate.Status. |
| ScribeSettings | class | Settings for the scribe (one row). |
| ScribeTemplate | class | The sections of a drafted note. |
| DictionaryTerm | class | TDS custom dictionary: names, medicines, procedures, places and te reo Māori kupu, with what the speech engine tends to hear instead. |
| ScribeConsent | class | Patient consent to AI recording: per session or a standing preference (withdrawable). Names the product. |
| ScribeSession | class | A recorded consultation, its transcript and the drafted note. |
| TranscriptSegment | class | One piece of speech in a transcript. |
| DraftSentence | class | A drafted sentence and the transcript segments it came from (review screen links each sentence to its source). |
| ScribeDbContext | class | Database tables of the BrightPAS Scribe module and how they are stored (keys, lengths, indexes). |
| ScribeDbContextFactory | class | Lets the dotnet ef tool create ScribeDbContext when a migration is made. Not used when BrightPAS runs. |

## [ScribeService.cs](../../src/Modules/BrightPAS.Modules.Scribe/ScribeService.cs)

| Name | Kind | Note |
|---|---|---|
| SettingsEdit | record | Request body for PUT /api/scribe/settings. |
| SettingsView | record | Returned by ScribeService.SettingsAsync. |
| TemplateEdit | record | Request body for POST /api/scribe/templates and PUT /api/scribe/templates/{id:guid}. |
| TermEdit | record | Request body for POST /api/scribe/dictionary and PUT /api/scribe/dictionary/{id:guid}. |
| NewSession | record | Request body for POST /api/scribe/sessions. |
| Engine | record | Returned by ScribeService.EnginesAsync, and passed to ScribeEngines.TranscribeAsync. |
| AccuracyRow | record | Returned by ScribeService.AccuracyAsync. |
| ScribeService | class | BrightPAS Scribe state: settings, templates with governance approval, the custom dictionary, AI-recording consent and sessions. Every action is audited. |

## [ScribeText.cs](../../src/Modules/BrightPAS.Modules.Scribe/ScribeText.cs)

| Name | Kind | Note |
|---|---|---|
| Highlight | record | Returned by ScribeService.HighlightsAsync and ScribeText.Check. |
| Segment | record | Returned by ScribeService.SegmentsAsync, and passed to ScribeService.SaveTranscriptAsync. |
| DraftedSentence | record | Returned by ScribeText.TemplateOnly and ScribeText.ParseDraft, and passed to ScribeService.SaveDraftAsync. |
| DictationResult | record | Returned by ScribeService.DictationAsync and ScribeText.Dictation. |
| ScribeText | class | Pure text processing for BrightPAS Scribe: voice commands, custom dictionary and NZ spelling corrections, safety highlighting (doses, units, look-alike/sound-alike medicines, laterality, low-confidence words), de-identification for cloud drafting, the template-only drafter, prompts and parsing of AI drafts, and the edit measure for accuracy audits. |
| ScribeText.Identity | record | Input to ScribeText.DeIdentify. |

## Tables

- [scribe.Consents](../data-dictionary/scribe.md#scribeconsents)
- [scribe.DictionaryTerms](../data-dictionary/scribe.md#scribedictionaryterms)
- [scribe.DraftSentences](../data-dictionary/scribe.md#scribedraftsentences)
- [scribe.Sessions](../data-dictionary/scribe.md#scribesessions)
- [scribe.Settings](../data-dictionary/scribe.md#scribesettings)
- [scribe.Templates](../data-dictionary/scribe.md#scribetemplates)
- [scribe.TranscriptSegments](../data-dictionary/scribe.md#scribetranscriptsegments)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/scribe/accuracy` | ScribeAny | ScribeModule.Id | ScribeService.AccuracyAsync |
| POST `/api/scribe/consent` | ScribeUse | ScribeModule.Id | ScribeService.RecordConsentAsync |
| GET `/api/scribe/consent/{patientId:guid}` | ScribeUse | ScribeModule.Id | ScribeService.StandingConsentAsync |
| POST `/api/scribe/consent/{patientId:guid}/withdraw` | ScribeUse | ScribeModule.Id | ScribeService.WithdrawAsync |
| POST `/api/scribe/dictate` | ScribeUse | ScribeModule.Id | ScribeService.EnginesAsync, ScribeService.DictionaryAsync, ScribeService.DictationAsync |
| GET `/api/scribe/dictionary` | ScribeAny | ScribeModule.Id | ScribeService.DictionaryAsync |
| POST `/api/scribe/dictionary` | ScribeManage | ScribeModule.Id | ScribeService.SaveTermAsync |
| DELETE `/api/scribe/dictionary/{id:guid}` | ScribeManage | ScribeModule.Id | ScribeService.DeleteTermAsync |
| PUT `/api/scribe/dictionary/{id:guid}` | ScribeManage | ScribeModule.Id | ScribeService.SaveTermAsync |
| POST `/api/scribe/inbound` | public | ScribeModule.Id | ScribeService.InboundTokenOkAsync, ScribeService.ExternalDraftAsync |
| GET `/api/scribe/sessions` | ScribeUse | ScribeModule.Id | ScribeService.SessionsAsync |
| POST `/api/scribe/sessions` | ScribeUse | ScribeModule.Id | ScribeService.StartAsync |
| POST `/api/scribe/sessions/{id:guid}/audio/{seq:int}` | ScribeUse | ScribeModule.Id | ScribeService.AppendAudioAsync |
| POST `/api/scribe/sessions/{id:guid}/check` | ScribeUse | ScribeModule.Id | ScribeService.HighlightsAsync |
| POST `/api/scribe/sessions/{id:guid}/discard` | ScribeUse | ScribeModule.Id | ScribeService.DiscardAsync |
| POST `/api/scribe/sessions/{id:guid}/draft` | ScribeUse | ScribeModule.Id | ScribeService.FindAsync, ScribeService.SegmentsAsync, ScribeService.TemplatesAsync |
| POST `/api/scribe/sessions/{id:guid}/paste` | ScribeUse | ScribeModule.Id | ScribeService.FindAsync, ScribeService.ExternalDraftAsync |
| POST `/api/scribe/sessions/{id:guid}/recording` | ScribeUse | ScribeModule.Id | ScribeService.UploadRecordingAsync |
| PUT `/api/scribe/sessions/{id:guid}/speaker` | ScribeUse | ScribeModule.Id | ScribeService.SetSpeakerAsync |
| POST `/api/scribe/sessions/{id:guid}/stop` | ScribeUse | ScribeModule.Id | ScribeService.StopAsync |
| POST `/api/scribe/sessions/{id:guid}/transcribe` | ScribeUse | ScribeModule.Id | ScribeService.FindAsync, ScribeService.EnginesAsync, ScribeService.AudioAsync |
| GET `/api/scribe/settings` | ScribeManage | ScribeModule.Id | AudioStore.Check, ScribeService.SettingsAsync |
| PUT `/api/scribe/settings` | ScribeManage | ScribeModule.Id | ScribeService.SaveSettingsAsync |
| POST `/api/scribe/settings/token` | ScribeManage | ScribeModule.Id | ScribeService.NewInboundTokenAsync |
| GET `/api/scribe/status` | ScribeUse | ScribeModule.Id | ScribeService.SettingsAsync |
| GET `/api/scribe/templates` | ScribeAny | ScribeModule.Id | ScribeService.TemplatesAsync |
| POST `/api/scribe/templates` | ScribeManage | ScribeModule.Id | ScribeService.SaveTemplateAsync |
| PUT `/api/scribe/templates/{id:guid}` | ScribeManage | ScribeModule.Id | ScribeService.SaveTemplateAsync |
| POST `/api/scribe/templates/{id:guid}/approve` | ScribeApprove | ScribeModule.Id | ScribeService.ApproveTemplateAsync |
