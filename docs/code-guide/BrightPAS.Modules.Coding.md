# BrightPAS.Modules.Coding

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Clinical coding and statutory reporting (0.20.0, ADR 0033; spec 7.11): a coder workbench for ICD-10-AM/ACHI/ACS (NZ edition, Twelfth Edition from 1 July 2023 – clinical coding system 16) with Australian Coding Standard and New Zealand convention edit checks, procedure picklists, a coding advice library (IHACPA rules and FAQs with their NZ review status, NZ conventions), the National Minimum Dataset private hospital load file (NMDS) with submission log and resubmission, and the National Booking Reporting System batch file (NBRS file version V04.0, specification 4.5) with pre-submission checks and acknowledgement (.NBK) import.

## [CodingChecks.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingChecks.cs)

| Name | Kind | Note |
|---|---|---|
| CheckLevel | enum | Choices for CodingCheck.Level. |
| CodingCheck | record | One edit-check result. Rule names the standard or requirement it comes from. |
| EventFacts | record | What the checks need to know about the patient and the event. |
| CodingChecks | class | Coder edit checks: NMDS load file rules, the Australian Coding Standards that are checkable from the codes (ACS 0031 anaesthesia, ACS 0049 never-assign codes, ACS 2001 external causes with injuries) and the New Zealand Clinical Coding Conventions and NMDS Reporting Requirements (July 2023 v1.1: Z03.6 needs substance, place and activity; free text for complications, injuries and external causes; mesh brand/size/type; gender reaffirming surgery from 1 July 2025). Errors stop the event being marked coded; warnings do not. |

## [CodingModel.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingModel.cs)

| Name | Kind | Note |
|---|---|---|
| CodingModule | class | Clinical coding and statutory reporting (0.20.0, ADR 0033; spec 7.11): a coder workbench for ICD-10-AM/ACHI/ACS (NZ edition, Twelfth Edition from 1 July 2023 – clinical coding system 16) with Australian Coding Standard and New Zealand convention edit checks, procedure picklists, a coding advice library (IHACPA rules and FAQs with their NZ review status, NZ conventions), the National Minimum Dataset private hospital load file (NMDS) with submission log and resubmission, and the National Booking Reporting System batch file (NBRS file version V04.0, specification 4.5) with pre-submission checks and acknowledgement (.NBK) import. |
| ClinicalCode | class | One clinical code from the Health NZ clinical code table (ICD-10-AM diagnoses, external causes and morphology; ACHI procedures). Imported by an administrator from the file Health NZ supplies (the classification is licensed – BrightPAS does not ship it). |
| ProcedureMap | class | Surgeon-friendly term → codes (the theatre procedure list maps through its code). |
| AdviceSource | enum | Choices for CodingAdvice.Source and AdviceEdit.Source. |
| CodingAdvice | class | Coding advice library. IHACPA advice published for Thirteenth Edition (July 2025 on) does not apply in NZ until Health NZ reviews it; AppliesToNz records that review. Advice is linked to code prefixes and shown to the coder when one of them is used. |
| ClinicianRegistration | class | Medical Council (or other board) registration for NBRS clinical responsibility and assessor codes. |
| CodingStatus | enum | Choices for CodedEpisode.Status. |
| CodedEpisode | class | One hospital event (an eMR episode) to be coded and reported. |
| CodedItem | class | A = principal diagnosis, B = other diagnosis, O = procedure, E = external cause (NMDS diagnosis type). |
| SubmissionStatus | enum | Choices for NmdsSubmission.Status and NbrsBatch.Status. |
| NmdsSubmission | class | An NMDS load file (AAA0YYMM.CSV) and its history. |
| NmdsSubmissionEvent | class | One coded episode included in an NMDS file. |
| NbrsEntry | class | A booking system entry reported to NBRS (publicly funded elective outsourced to TDS). |
| NbrsResult | enum | Choices for NbrsEvent.Result. |
| NbrsEvent | class | One BE record: a status change (01 booked, 20 exited …) or a data change / delete / erase. |
| NbrsBatch | class | A file sent to the National Booking Reporting System (NBRS). |
| CodingSettings | class | Clinical coding and national collection settings (one row). |
| CodingDbContext | class | Database tables of the Coding & statutory reporting module and how they are stored (keys, lengths, indexes). |
| CodingDbContextFactory | class | Lets the dotnet ef tool create CodingDbContext when a migration is made. Not used when BrightPAS runs. |

## [CodingService.cs](../../src/Modules/BrightPAS.Modules.Coding/CodingService.cs)

| Name | Kind | Note |
|---|---|---|
| CodingSettingsEdit | record | Request body for PUT /api/coding/settings. |
| ItemEdit | record | Part of CodingSave.Items. |
| CodingSave | record | Request body for PUT /api/coding/events/{id:guid}. |
| AdviceEdit | record | Request body for POST /api/coding/advice. |
| ProcedureMapEdit | record | Request body for POST /api/coding/picklist. |
| Workbench | record | Everything the workbench shows for one event. |
| CodeImportResult | record | Returned by CodingService.ImportCodesAsync. |
| CodingService | class | Coder workbench, code tables, advice library and the queue of events to code (spec 7.11). |
| CodingService.QueueRow | record | Returned by CodingService.QueueAsync. |
| CodingService.Summary | record | Returned by CodingService.SummaryAsync. |
| Csv | class | Minimal RFC 4180 CSV reader (quoted fields, doubled quotes, CR/LF). |

## [NbrsService.cs](../../src/Modules/BrightPAS.Modules.Coding/NbrsService.cs)

| Name | Kind | Note |
|---|---|---|
| NbrsEntryEdit | record | Request body for POST /api/coding/nbrs/entries. |
| NbrsEventEdit | record | Request body for POST /api/coding/nbrs/entries/{id:guid}/events. |
| NbrsAck | record | Result of loading a Health NZ acknowledgement file. |
| NbrsService | class | National Booking Reporting System (file specification document 4.5, file version V04.0). Builds the comma-delimited ASCII batch (CR LF; a BH header then one BE record per event) named AAA00001.NBR with gap-free sequence numbers per environment (CMPL compliance testing, PROD production), checks each event locally against the NBRS error conditions it can (E1, E6–E9, E18, E26, E37, E38–E48 …), and reads the acknowledgement file (.NBK: AH, AC/RJ with ER/WN) back onto each event. |

## [NmdsService.cs](../../src/Modules/BrightPAS.Modules.Coding/NmdsService.cs)

| Name | Kind | Note |
|---|---|---|
| NmdsRecord | record | One record for the private hospital load file. |
| NmdsPreview | record | Returned by NmdsService.PreviewAsync. |
| NmdsService | class | National Minimum Dataset – private hospitals load file (Health NZ "Private Hospitals Load File Format"): a CSV named AAA0YYMM.CSV (hospital acronym, then 0 and the year and month of the latest discharge in the file), character fields in double quotes, one row per event with repeating diagnosis/procedure/accident groups (type, description, code, coding system, date). A submission log keeps each file; events Health NZ reports back with errors are corrected and go in the next file (same record id, so the event is replaced). |

## Tables

- [coding.Advice](../data-dictionary/coding.md#codingadvice)
- [coding.Codes](../data-dictionary/coding.md#codingcodes)
- [coding.Episodes](../data-dictionary/coding.md#codingepisodes)
- [coding.Items](../data-dictionary/coding.md#codingitems)
- [coding.NbrsBatches](../data-dictionary/coding.md#codingnbrsbatches)
- [coding.NbrsEntries](../data-dictionary/coding.md#codingnbrsentries)
- [coding.NbrsEvents](../data-dictionary/coding.md#codingnbrsevents)
- [coding.ProcedureMaps](../data-dictionary/coding.md#codingproceduremaps)
- [coding.Registrations](../data-dictionary/coding.md#codingregistrations)
- [coding.Settings](../data-dictionary/coding.md#codingsettings)
- [coding.SubmissionEvents](../data-dictionary/coding.md#codingsubmissionevents)
- [coding.Submissions](../data-dictionary/coding.md#codingsubmissions)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/coding/advice` | CodingAny | CodingModule.Id | CodingService.AdviceAsync |
| POST `/api/coding/advice` | CodingManage | CodingModule.Id | CodingService.SaveAdviceAsync |
| PUT `/api/coding/clinicians/{id:guid}` | CodingManage | CodingModule.Id | CodingService.SaveRegistrationAsync |
| GET `/api/coding/codes` | CodingAny | CodingModule.Id | CodingService.SearchCodesAsync |
| POST `/api/coding/codes/import` | CodingManage | CodingModule.Id | CodingService.ImportCodesAsync |
| GET `/api/coding/events/{id:guid}` | CodingAny | CodingModule.Id | CodingService.WorkbenchAsync |
| PUT `/api/coding/events/{id:guid}` | CodingCode | CodingModule.Id | CodingService.SaveAsync |
| POST `/api/coding/events/{id:guid}/health-nz-error` | CodingCode | CodingModule.Id | CodingService.RecordHealthNzErrorAsync |
| POST `/api/coding/events/{id:guid}/reportable` | CodingCode | CodingModule.Id | CodingService.SetReportableAsync |
| POST `/api/coding/nbrs/acknowledgement` | CodingSubmit | CodingModule.Id | NbrsService.ImportAckAsync |
| GET `/api/coding/nbrs/batches` | CodingAny | CodingModule.Id | NbrsService.BatchesAsync |
| POST `/api/coding/nbrs/batches` | CodingSubmit | CodingModule.Id | NbrsService.CreateBatchAsync |
| POST `/api/coding/nbrs/batches/{id:guid}/download` | CodingSubmit | CodingModule.Id | NbrsService.BatchAsync, SecureExportService.ExportAsync |
| GET `/api/coding/nbrs/draft/{waitlistId:guid}` | CodingCode | CodingModule.Id | NbrsService.DraftFromWaitlistAsync |
| GET `/api/coding/nbrs/entries` | CodingAny | CodingModule.Id | NbrsService.EntriesAsync |
| POST `/api/coding/nbrs/entries` | CodingCode | CodingModule.Id | NbrsService.SaveEntryAsync |
| GET `/api/coding/nbrs/entries/{id:guid}/defaults` | CodingCode | CodingModule.Id | NbrsService.BookingDatesAsync, NbrsService.ClientSystemIdAsync |
| POST `/api/coding/nbrs/entries/{id:guid}/events` | CodingCode | CodingModule.Id | NbrsService.AddEventAsync |
| DELETE `/api/coding/nbrs/events/{id:guid}` | CodingCode | CodingModule.Id | NbrsService.RemovePendingAsync |
| GET `/api/coding/nbrs/waitlist` | CodingAny | CodingModule.Id | NbrsService.UnreportedWaitlistAsync |
| GET `/api/coding/nmds/files` | CodingAny | CodingModule.Id | NmdsService.FilesAsync |
| POST `/api/coding/nmds/files` | CodingSubmit | CodingModule.Id | NmdsService.CreateAsync |
| POST `/api/coding/nmds/files/{id:guid}/download` | CodingSubmit | CodingModule.Id | NmdsService.FileAsync, SecureExportService.ExportAsync |
| POST `/api/coding/nmds/files/{id:guid}/mark` | CodingSubmit | CodingModule.Id | NmdsService.MarkAsync |
| GET `/api/coding/nmds/preview` | CodingSubmit | CodingModule.Id | NmdsService.PreviewAsync |
| GET `/api/coding/picklist` | CodingAny | CodingModule.Id | CodingService.ProcedureMapsAsync |
| POST `/api/coding/picklist` | CodingManage | CodingModule.Id | CodingService.SaveProcedureMapAsync |
| GET `/api/coding/queue` | CodingAny | CodingModule.Id | CodingService.QueueAsync |
| GET `/api/coding/settings` | CodingAny | CodingModule.Id | CodingService.SettingsAsync |
| PUT `/api/coding/settings` | CodingManage | CodingModule.Id | CodingService.SaveSettingsAsync |
| GET `/api/coding/summary` | CodingAny | CodingModule.Id | CodingService.SummaryAsync |
