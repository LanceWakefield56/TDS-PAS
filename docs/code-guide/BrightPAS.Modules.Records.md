# BrightPAS.Modules.Records

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Records and continuity (0.66.0, ADR 0083). A scanning inbox with printed cover sheets (a cover code read from the scan files it to the right patient); downtime: declared outages, optional read-only mode, regular encrypted downtime packs written to a folder, and the list of paper records to enter afterwards; retention: rules by country, the review list of records past their retention date, keep, archive and (only when switched on, and with a second person's approval) destruction with a destruction register. Off unless licensed.

## [DowntimeService.cs](../../src/Modules/BrightPAS.Modules.Records/DowntimeService.cs)

| Name | Kind | Note |
|---|---|---|
| DeclareInput | record | Request body for POST /api/records/downtime. |
| RecoveryInput | record | Request body for POST /api/records/downtime/{id:guid}/recovery. |
| PackSettingsInput | record | Request body for PUT /api/records/settings. |
| RecoveryRow | record | Returned by DowntimeService.RecoveryAsync. |
| DowntimeRow | record | Returned by DowntimeService.HistoryAsync. |
| DowntimeService | class | Downtime (0.66.0, ADR 0083): declared outages with an optional read-only mode, the paper records to enter afterwards, and the settings for the downtime packs (encrypted copies of the day's lists written to a folder that wards can open when BrightPAS is down). |

## [RecordsModel.cs](../../src/Modules/BrightPAS.Modules.Records/RecordsModel.cs)

| Name | Kind | Note |
|---|---|---|
| RecordsModule | class | Records and continuity (0.66.0, ADR 0083). A scanning inbox with printed cover sheets (a cover code read from the scan files it to the right patient); downtime: declared outages, optional read-only mode, regular encrypted downtime packs written to a folder, and the list of paper records to enter afterwards; retention: rules by country, the review list of records past their retention date, keep, archive and (only when switched on, and with a second person's approval) destruction with a destruction register. Off unless licensed. |
| ScanStatus | enum | Choices for RecScanItem.Status. |
| DowntimeKind | enum | Choices for DeclareInput.Kind and RecDowntime.Kind. |
| RetentionBasis | enum | Choices for RecRetentionRule.Basis and RuleInput.Basis. |
| ReviewStatus | enum | Choices for RecReview.Status. |
| RecCoverSheet | class | A printed cover sheet: put on top of the paper before scanning; its code files the scan. |
| RecScanItem | class | A scanned file waiting in the inbox (from upload or the scan folder), until filed to a patient or rejected. |
| RecDowntime | class | A period when BrightPAS was not available and paper was used. |
| RecRecoveryItem | class | Something done on paper during downtime that must be entered into BrightPAS afterwards. |
| RecRetentionRule | class | How long a kind of record must be kept. |
| RecReview | class | One patient's retention review: when the record may go, and what was decided. |
| RecSettings | class | Settings and next numbers for records (one row). |
| RecDbContext | class | Database tables of the Records and continuity module and how they are stored (keys, lengths, indexes). |
| RecDbContextFactory | class | Lets the dotnet ef tool create RecDbContext when a migration is made. Not used when BrightPAS runs. |

## [RetentionService.cs](../../src/Modules/BrightPAS.Modules.Records/RetentionService.cs)

| Name | Kind | Note |
|---|---|---|
| RuleInput | record | Request body for PUT /api/records/rules. |
| KeepInput | record | Request body for POST /api/records/retention/{id:guid}/keep. |
| ReviewRow | record | Returned by RetentionService.ReviewsAsync. |
| RetentionService | class | Retention (0.66.0, ADR 0083): rules per country, a review list of records whose retention period has passed (from the last contact the web host works out across modules), and per record: keep for longer (with a reason), archive (an encrypted copy is downloaded and its hash kept), and destruction – only when switched on in settings, only after archiving, and only with a second person's approval. Destruction de-identifies the patient (names, numbers, contact details, alerts) and wipes their documents; the destruction register keeps the MRN, initials and birth year. |

## [ScanService.cs](../../src/Modules/BrightPAS.Modules.Records/ScanService.cs)

| Name | Kind | Note |
|---|---|---|
| PatientBrief | record | Returned by Rec.PatientsAsync. |
| CoverInput | record | Request body for POST /api/records/coversheets. |
| FileInput | record | Request body for POST /api/records/scans/{id:guid}/file. |
| ScanRow | record | Returned by ScanService.InboxAsync. |
| Rec | class | Shared look-ups for the records services. |
| ScanService | class | Scanning (0.66.0, ADR 0083): cover sheets with a code, and an inbox of scanned files (uploaded or from the scan folder). A file whose text (PDF text layer or OCR) holds an unused cover code is filed to that patient straight away; others wait to be filed by hand. |

## Tables

- [rec.CoverSheets](../data-dictionary/rec.md#reccoversheets)
- [rec.Downtimes](../data-dictionary/rec.md#recdowntimes)
- [rec.RecoveryItems](../data-dictionary/rec.md#recrecoveryitems)
- [rec.Reviews](../data-dictionary/rec.md#recreviews)
- [rec.Rules](../data-dictionary/rec.md#recrules)
- [rec.ScanItems](../data-dictionary/rec.md#recscanitems)
- [rec.Settings](../data-dictionary/rec.md#recsettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/records/coversheets` | scan | RecordsModule.Id | ScanService.CoverSheetAsync |
| GET `/api/records/coversheets/{id:guid}/pdf` | scan | RecordsModule.Id | ScanService.SheetAsync |
| POST `/api/records/downtime` | down | RecordsModule.Id | DowntimeService.DeclareAsync |
| GET `/api/records/downtime/history` | RecAny | RecordsModule.Id | DowntimeService.HistoryAsync |
| POST `/api/records/downtime/pack/write` | RecManage | RecordsModule.Id | DowntimeService.SettingsAsync |
| POST `/api/records/downtime/password` | RecManage | RecordsModule.Id | DowntimeService.PackPasswordAsync |
| GET `/api/records/downtime/recovery` | RecAny | RecordsModule.Id | DowntimeService.RecoveryAsync |
| POST `/api/records/downtime/recovery/{id:guid}/done` | RecAny | RecordsModule.Id | DowntimeService.RecoveryDoneAsync |
| POST `/api/records/downtime/{id:guid}/end` | down | RecordsModule.Id | DowntimeService.EndAsync |
| POST `/api/records/downtime/{id:guid}/recovery` | RecAny | RecordsModule.Id | DowntimeService.AddRecoveryAsync |
| GET `/api/records/meta` | RecAny | RecordsModule.Id | DowntimeService.SettingsAsync, RetentionService.RulesAsync, DowntimeService.CurrentAsync |
| GET `/api/records/retention` | keep | RecordsModule.Id | RetentionService.ReviewsAsync |
| POST `/api/records/retention/register` | keep | RecordsModule.Id | SecureExportService.ExportAsync, RetentionService.RegisterCsvAsync |
| POST `/api/records/retention/review` | keep | RecordsModule.Id | RetentionService.ReviewAsync |
| POST `/api/records/retention/{id:guid}/approve` | RecManage | RecordsModule.Id | RetentionService.ApproveDestroyAsync |
| POST `/api/records/retention/{id:guid}/archive` | keep | RecordsModule.Id | RetentionService.GetAsync, RetentionService.ArchivedAsync |
| POST `/api/records/retention/{id:guid}/cancel` | keep | RecordsModule.Id | RetentionService.CancelDestroyAsync |
| POST `/api/records/retention/{id:guid}/destroy` | keep | RecordsModule.Id | RetentionService.RequestDestroyAsync |
| POST `/api/records/retention/{id:guid}/keep` | keep | RecordsModule.Id | RetentionService.KeepAsync |
| PUT `/api/records/rules` | RecManage | RecordsModule.Id | RetentionService.SaveRuleAsync |
| POST `/api/records/rules/starter` | RecManage | RecordsModule.Id | RetentionService.LoadStarterAsync |
| GET `/api/records/scans` | scan | RecordsModule.Id | ScanService.InboxAsync |
| POST `/api/records/scans` | scan | RecordsModule.Id | ScanService.ReceiveAsync |
| GET `/api/records/scans/{id:guid}/file` | scan | RecordsModule.Id | ScanService.ContentAsync |
| POST `/api/records/scans/{id:guid}/file` | scan | RecordsModule.Id | ScanService.FileAsync |
| POST `/api/records/scans/{id:guid}/reject` | scan | RecordsModule.Id | ScanService.RejectAsync |
| PUT `/api/records/settings` | RecManage | RecordsModule.Id | DowntimeService.SavePackSettingsAsync |
| PUT `/api/records/settings/destruction` | RecManage | RecordsModule.Id | RetentionService.SetDestructionAsync |
