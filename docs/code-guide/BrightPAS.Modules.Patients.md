# BrightPAS.Modules.Patients

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Base patients module: demographics, NHI, alerts, documents and patient merge (always licensed – part of the base system).

## [PatientModel.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientModel.cs)

| Name | Kind | Note |
|---|---|---|
| Patient | class | A registered patient. Identity fields follow HISO 10046; ethnicity follows HISO 10001. |
| BirthSex | enum | Choices for Patient.Sex, IdentityCorrection.NewSex, CorrectionRequest.Sex and others. |
| PatientEthnicity | class | Up to six ethnicities per patient, HISO 10001 level-4 (5-digit) codes, in the order given. |
| PatientAlert | class | An alert or allergy shown on the patient's banner. |
| AlertType | enum | Choices for PatientAlert.Type. |
| AlertSeverity | enum | Choices for PatientAlert.Severity. |
| MrnCounter | class | Single-row counter for MRN allocation. |

## [PatientRecords.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientRecords.cs)

| Name | Kind | Note |
|---|---|---|
| DocumentCategory | enum | Choices for PatientDocument.Category and NewPatientDocument.Category. |
| DocumentSource | enum | Choices for PatientDocument.Source and NewPatientDocument.Source. |
| PatientDocument | class | A document filed on a patient's record, stored encrypted. |
| IDocumentCipher | interface | Encrypts document contents at rest (the web host uses ASP.NET Data Protection; keys are DPAPI-protected on Windows). |
| TextStatus | enum | Choices for DocumentText.Status. |
| DocumentText | class | Searchable text of a document (text layer or OCR), encrypted like the document itself. |
| IDocumentTextExtractor | interface | Reads text from a document: PDF text layer first, OCR for scans and photos. Implemented in the web host. |
| DocumentHit | record | Returned by DocumentService.SearchAsync. |
| NewPatientDocument | record | Request body for POST /api/patients/{id:guid}/documents. |
| DocumentRow | record | Returned by DocumentService.ListAsync. |
| DocumentService | class | Files documents on a patient's record. Contents are encrypted before they are stored. |
| ChangeStatus | enum | Choices for IdentityCorrection.Status and PatientMerge.Status. |
| IdentityCorrection | class | A requested change to a patient's identity (name, date of birth, sex, NHI). Applied only after a second person approves. |
| PatientMerge | class | Merging a duplicate record into the surviving record. Everything recorded against the duplicate moves to the survivor. |
| CorrectionRequest | record | Request body for POST /api/patients/{id:guid}/identity-corrections. |
| MergeRequest | record | Request body for POST /api/patients/merges. |
| Decision | record | Request body for POST /api/patients/identity-corrections/{cid:guid}/decide and POST /api/patients/merges/{mid:guid}/decide. |
| IPatientMergeParticipant | interface | Moves a duplicate patient's records to the survivor in one module. Implemented per module in the web host. |
| IdentityService | class | Corrects patient identity details and merges duplicate records; every module moves its own rows through IPatientMergeParticipant. |
| PrinterKind | enum | Choices for LabelPrinter.Kind and PrinterEdit.Kind. |
| PrinterLanguage | enum | Zpl = Zebra network printer (BrightPAS sends to port 9100). Dymo = basic DYMO LabelWriter on the workstation (printed from the browser through the Windows driver). |
| LabelPrinter | class | A label or wristband printer. |
| PrinterEdit | record | Request body for POST /api/admin/printers. |
| DymoMedia | record | DYMO LabelWriter label stock BrightPAS can lay out (width × height in mm, as the label sits in the printer output). |
| Code128 | class | Code 128 (set B) barcode as bar positions in modules, for drawing as SVG in the browser. |
| PrintLocation | class | Builds ZPL for Zebra wristband and label printers and sends it to the printer (raw TCP 9100). |
| IPrinterRouting | interface | 0.87.0: picks the printer for the current workstation's print location. Optional: without it the default printers are used. |
| LabelService | class | Prints wristbands and labels on the ZPL printers. |
| TransferRecord | class | A patient transferred to another hospital. |
| TransferEdit | record | Request body for POST /api/patients/{id:guid}/transfers. |

## [PatientService.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientService.cs)

| Name | Kind | Note |
|---|---|---|
| PatientRegistration | record | Request body for POST /api/patients/. |
| ContactUpdate | record | Contact and GP details that reception and nurses keep up to date. Identity (name, date of birth, NHI) changes go through a separate, stricter process. |
| PossibleDuplicate | record | Returned by PatientService.DuplicatesByNhiAsync. |
| RegistrationResult | record | Returned by PatientService.RegisterAsync. |
| PatientService | class | Patient register: validated registration, duplicate checks, search and alerts, all audited. |

## [PatientsDbContext.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientsDbContext.cs)

| Name | Kind | Note |
|---|---|---|
| PatientsDbContext | class | Patients module database context (schema "patients"). |
| PatientsDbContextFactory | class | Lets the dotnet ef tool create PatientsDbContext when a migration is made. Not used when BrightPAS runs. |

## [PatientsModule.cs](../../src/Modules/BrightPAS.Modules.Patients/PatientsModule.cs)

| Name | Kind | Note |
|---|---|---|
| PatientsModule | class | Base patients module: demographics, NHI, alerts, documents and patient merge (always licensed – part of the base system). |

## Tables

- [patients.Alerts](../data-dictionary/patients.md#patientsalerts)
- [patients.Corrections](../data-dictionary/patients.md#patientscorrections)
- [patients.DocumentTexts](../data-dictionary/patients.md#patientsdocumenttexts)
- [patients.Documents](../data-dictionary/patients.md#patientsdocuments)
- [patients.Merges](../data-dictionary/patients.md#patientsmerges)
- [patients.MrnCounter](../data-dictionary/patients.md#patientsmrncounter)
- [patients.PatientEthnicities](../data-dictionary/patients.md#patientspatientethnicities)
- [patients.Patients](../data-dictionary/patients.md#patientspatients)
- [patients.PrintLocations](../data-dictionary/patients.md#patientsprintlocations)
- [patients.Printers](../data-dictionary/patients.md#patientsprinters)
- [patients.Transfers](../data-dictionary/patients.md#patientstransfers)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/admin/document-text` | UsersManage |  | DocumentService.TextSummaryAsync |
| POST `/api/admin/document-text/retry` | UsersManage |  | OutOfProcessOcrEngine.Resume, DocumentService.RetryFailedTextAsync |
| GET `/api/admin/printers` | OrganisationManage |  | LabelService.PrintersAsync |
| POST `/api/admin/printers` | OrganisationManage |  | LabelService.SavePrinterAsync |
| GET `/api/esign/requests/{id:guid}/document` | EsgAny | ESignModule.Id | ESignService.GetAsync, DocumentService.OpenAsync |
| POST `/api/labrequests/requests/{id:guid}/labels` | LreqRequest | LabRequestsModule.Id | LabRequestService.FindAsync, LabelService.PrinterAsync |
| POST `/api/medicines/reactions/{id:guid}/alert` | PatientAlertsManage | MedicinesModule.Id | ReactionService.FindAsync, PatientService.AddAlertAsync, ReactionService.LinkAlertAsync |
| POST `/api/my/{token}/documents` | public | PortalModule.Id | PortalService.TryCountUploadAsync, DocumentService.AddAsync |
| GET `/api/patients/` | PatientView |  | PatientService.SearchAsync |
| POST `/api/patients/` | PatientRegister |  | PatientService.RegisterAsync |
| GET `/api/patients/documents/{docId:guid}` | PatientView |  | DocumentService.OpenAsync |
| POST `/api/patients/documents/{docId:guid}/delete` | PatientEdit |  | DocumentService.DeleteAsync |
| GET `/api/patients/identity-corrections` | PatientMerge |  | IdentityService.CorrectionsAsync |
| POST `/api/patients/identity-corrections/{cid:guid}/decide` | PatientMerge |  | IdentityService.DecideCorrectionAsync |
| GET `/api/patients/merges` | PatientMerge |  | IdentityService.MergesAsync |
| POST `/api/patients/merges` | PatientEdit |  | IdentityService.RequestMergeAsync |
| POST `/api/patients/merges/{mid:guid}/decide` | PatientMerge |  | IdentityService.DecideMergeAsync |
| GET `/api/patients/printers` | PatientView |  | PrintLocationService.CurrentAsync, LabelService.PrintersAsync |
| GET `/api/patients/{id:guid}` | PatientView |  | PatientService.GetAsync |
| POST `/api/patients/{id:guid}/alerts` | PatientAlertsManage |  | PatientService.AddAlertAsync |
| PUT `/api/patients/{id:guid}/contact` | PatientEdit |  | PatientService.UpdateContactAsync |
| GET `/api/patients/{id:guid}/documents` | PatientView |  | DocumentService.ListAsync |
| POST `/api/patients/{id:guid}/documents` | PatientEdit |  | DocumentService.AddAsync, SettingsService.SecurityAsync |
| GET `/api/patients/{id:guid}/documents/search` | PatientView |  | DocumentService.SearchAsync |
| GET `/api/patients/{id:guid}/identity-corrections` | PatientView |  | IdentityService.CorrectionsAsync |
| POST `/api/patients/{id:guid}/identity-corrections` | PatientEdit |  | IdentityService.RequestCorrectionAsync |
| POST `/api/patients/{id:guid}/print` | PatientView |  | LabelService.PrintAsync |
| POST `/api/patients/{id:guid}/print/dymo` | PatientView |  | LabelService.DymoSheetAsync |
| POST `/api/patients/{id:guid}/print/zpl` | PatientView |  | LabelService.BuildAsync |
| GET `/api/portal/specialist/documents/{docId:guid}` | PortalSpecialist | PortalModule.Id | DocumentService.OpenAsync |
| GET `/api/portal/specialist/patients/{id:guid}` | PortalSpecialist | PortalModule.Id | PatientService.GetAsync, DocumentService.ListAsync |
| GET `/api/recordreq/requests/{id:guid}` | RrAny | RecordRequestsModule.Id | RecordRequestService.GetAsync, RecordRequestService.ItemsAsync, DocumentService.ListAsync |
| POST `/api/recordreq/requests/{id:guid}/pack` | RrRelease | RecordRequestsModule.Id | RecordRequestService.GetAsync, RecordRequestService.ItemsAsync, DocumentService.OpenAsync |
| POST `/api/s/{token}/document` | public | ESignModule.Id | ESignService.OpenByTokenAsync, DocumentService.OpenAsync |
