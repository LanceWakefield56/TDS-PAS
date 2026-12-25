# BrightPAS.Modules.Safety

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Medicines reconciliation module. The patient's home medicines (from the patient, whānau, GP or pharmacy), a decision for each on admission and on discharge, gaps against the medicines charted, and a discharge medicines list. The Safeguarding module. Family violence and child protection screening (asked, disclosed, risk and actions, kept private), and a restraint and seclusion register with timed checks, debriefs and reports. The Clinical photos module. Wound and clinical photos taken on a phone straight into the record: encrypted, location data removed, consent recorded, wound sizes tracked over time. Nothing is kept on the phone. The Theatre utilisation module. Theatre use by list, surgeon and theatre: late starts, overruns, unused time, turnaround and on-the-day cancellations, with delay reasons and a suggested order for each list.

## [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs)

| Name | Kind | Note |
|---|---|---|
| MedRecModule | class | The Medicines reconciliation module. The patient's home medicines (from the patient, whānau, GP or pharmacy), a decision for each on admission and on discharge, gaps against the medicines charted, and a discharge medicines list. |
| SafeguardingModule | class | The Safeguarding module. Family violence and child protection screening (asked, disclosed, risk and actions, kept private), and a restraint and seclusion register with timed checks, debriefs and reports. |
| ClinicalPhotosModule | class | The Clinical photos module. Wound and clinical photos taken on a phone straight into the record: encrypted, location data removed, consent recorded, wound sizes tracked over time. Nothing is kept on the phone. |
| TheatreUtilModule | class | The Theatre utilisation module. Theatre use by list, surgeon and theatre: late starts, overruns, unused time, turnaround and on-the-day cancellations, with delay reasons and a suggested order for each list. |
| MedSource | enum | Choices for HomeMed.Source and HomeMedEdit.Source. |
| RecStage | enum | Choices for Reconciliation.Stage and RecSubmit.Stage. |
| RecDecision | enum | Choices for RecItem.Decision and RecItemSubmit.Decision. |
| HomeMed | class | A medicine the patient takes at home. |
| Reconciliation | class | A check of home medicines on admission or discharge. |
| RecItem | class | The decision about one medicine on admission or discharge. |
| MrecDbContext | class | Database tables of the Medicines reconciliation module and how they are stored (keys, lengths, indexes). |
| ScreenKind | enum | Choices for Screening.Kind and ScreenSubmit.Kind. |
| NotAskedReason | enum | Choices for Screening.NotAsked and ScreenSubmit.NotAsked. |
| RiskLevel | enum | Choices for Screening.Risk and ScreenSubmit.Risk. |
| RestraintKind | enum | Choices for RestraintEvent.Kind and RestraintStart.Kind. |
| Screening | class | A family violence or child protection screen. Notes are encrypted. |
| RestraintEvent | class | A use of restraint or seclusion. |
| RestraintCheck | class | A check on a patient in restraint or seclusion. |
| SgSetting | class | One setting of the Safeguarding module: a name and its value. |
| SgCounter | class | The next reference number of the Safeguarding module (one row). |
| SgDbContext | class | Database tables of the Safeguarding module and how they are stored (keys, lengths, indexes). |
| PhotoKind | enum | Choices for Wound.Kind, ClinicalPhoto.Kind, WoundEdit.Kind and others. |
| PhotoConsent | enum | Choices for ClinicalPhoto.Consent and PhotoUpload.Consent. |
| Wound | class | A wound or skin problem followed over time. |
| ClinicalPhoto | class | A clinical photo, stored encrypted with its location data removed. |
| CphDbContext | class | Database tables of the Clinical photos module and how they are stored (keys, lengths, indexes). |
| DelayReason | enum | Choices for TheatreDelay.Reason and DelaySubmit.Reason. |
| TheatreDelay | class | A delay in theatre and its reason. |
| TuSetting | class | One setting of the Theatre utilisation module: a name and its value. |
| TuDbContext | class | Database tables of the Theatre utilisation module and how they are stored (keys, lengths, indexes). |
| SftDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| MrecDbContextFactory | class | Lets the dotnet ef tool create MrecDbContext when a migration is made. Not used when BrightPAS runs. |
| SgDbContextFactory | class | Lets the dotnet ef tool create SgDbContext when a migration is made. Not used when BrightPAS runs. |
| CphDbContextFactory | class | Lets the dotnet ef tool create CphDbContext when a migration is made. Not used when BrightPAS runs. |
| TuDbContextFactory | class | Lets the dotnet ef tool create TuDbContext when a migration is made. Not used when BrightPAS runs. |

## [SafetyServices.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyServices.cs)

| Name | Kind | Note |
|---|---|---|
| Sf | class | Small helpers for this project: trimmed text, reference numbers, patient names and CSV lines. |
| HomeMedEdit | record | Request body for POST /api/medrec/homemeds. |
| RecItemSubmit | record | Part of RecSubmit.Items. |
| RecSubmit | record | Request body for POST /api/medrec/reconcile. |
| RecItemView | record | Part of RecSummary.Items. |
| RecSummary | record | Returned by MedRecService.Summary. |
| MedRecView | record | Returned by MedRecService.ViewAsync. |
| MedRecImportResult | record | Returned by MedRecService.ImportAsync. |
| MedRecReport | record | Returned by MedRecService.ReportAsync. |
| IChartedMedicines | interface | The medicines charted for an inpatient now (the web host reads prescribing orders). |
| NoChartedMedicines | class | Used when no medicine chart is installed: nothing is charted. |
| MedRecService | class | Home medicines reconciliation (0.84.0, ADR 0101). The home list is built from at least one source (best practice is two); on admission and on discharge every active home medicine gets a decision (continue, change, withhold, stop), and a change, hold or stop needs a reason. Gaps against the medicines charted are shown, never fixed automatically. A discharge reconciliation updates the home list. |
| ScreenSubmit | record | Request body for POST /api/safeguarding/screens. |
| ScreenView | record | Returned by SafeguardingService.ForPatientAsync. |
| ScreenDue | record | Returned by SafeguardingService.DueAsync. |
| SafeguardSettings | record | Request body for PUT /api/safeguarding/settings. |
| ScreenReport | record | Returned by SafeguardingService.ReportAsync. |
| SafeguardingService | class | Family violence and child protection screening (0.84.0, ADR 0101). Asked or not (with why), disclosed or not, risk and actions. Notes are encrypted and every view is logged. A disclosure with medium or high risk puts a plain "Safety" alert on the patient that says nothing about what was disclosed. Screening is offered to every adult on a list by default (the hospital sets the age and how often). |
| RestraintStart | record | Request body for POST /api/safeguarding/restraints. |
| RestraintCheckSubmit | record | Request body for POST /api/safeguarding/restraints/{id:guid}/checks. |
| RestraintEnd | record | Request body for POST /api/safeguarding/restraints/{id:guid}/end. |
| RestraintView | record | Returned by RestraintService.ListAsync. |
| RestraintReport | record | Returned by RestraintService.ReportAsync. |
| RestraintService | class | Restraint and seclusion register (0.84.0, ADR 0101; NZS 8134 restraint minimisation). Each event needs the reason, what less restrictive options were tried and who authorised it; checks are timed and flagged when overdue; every event gets a debrief after it ends. |
| WoundEdit | record | Request body for POST /api/photos/wounds. |
| PhotoUpload | record | Input to ClinicalPhotoService.UploadAsync. |
| PhotoView | record | Part of PatientPhotos.Photos. |
| WoundView | record | Part of PatientPhotos.Wounds. |
| PatientPhotos | record | Returned by ClinicalPhotoService.ForPatientAsync. |
| ClinicalPhotoService | class | Clinical photos (0.84.0, ADR 0101). Taken on a phone or tablet in the browser and sent straight in – nothing is saved on the device. Only JPEG and PNG are accepted; location and camera data are removed before the photo is encrypted and stored; every view is logged. Photos are never deleted, only withdrawn with a reason (they are part of the record). |
| TuSettings | record | Request body for PUT /api/theatreutil/settings. |
| SessionUse | record | Returned by TheatreUtilService.Measure, and passed to TheatreUtilService.Group. |
| UseGroup | record | Returned by TheatreUtilService.Group. |
| UseSummary | record | Returned by TheatreUtilService.SummaryAsync. |
| ListChoice | record | Returned by TheatreUtilService.ListsAsync. |
| DelaySubmit | record | Request body for POST /api/theatreutil/delays. |
| SuggestedCase | record | Part of ListSuggestion.Cases. |
| ListSuggestion | record | Returned by TheatreUtilService.SuggestAsync. |
| TheatreUtilService | class | Theatre utilisation (0.84.0, ADR 0101). Uses the theatre in/out times already recorded on each case: scheduled vs used minutes, late starts, overruns, unused time, turnaround and on-the-day cancellations, by list, surgeon and theatre, plus delay reasons. The suggested list order follows common rules (latex allergy and children first, infection last, general anaesthetics before local) and the procedure's real past times; staff choose whether to use it. |

## Tables

- [cph.Photos](../data-dictionary/cph.md#cphphotos)
- [cph.Wounds](../data-dictionary/cph.md#cphwounds)
- [mrec.HomeMeds](../data-dictionary/mrec.md#mrechomemeds)
- [mrec.Items](../data-dictionary/mrec.md#mrecitems)
- [mrec.Reconciliations](../data-dictionary/mrec.md#mrecreconciliations)
- [sg.Checks](../data-dictionary/sg.md#sgchecks)
- [sg.Counter](../data-dictionary/sg.md#sgcounter)
- [sg.Restraints](../data-dictionary/sg.md#sgrestraints)
- [sg.Screenings](../data-dictionary/sg.md#sgscreenings)
- [sg.Settings](../data-dictionary/sg.md#sgsettings)
- [tu.Delays](../data-dictionary/tu.md#tudelays)
- [tu.Settings](../data-dictionary/tu.md#tusettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/medrec/homemeds` | MrecWrite | MedRecModule.Id | MedRecService.SaveHomeMedAsync |
| POST `/api/medrec/import` | MrecManage | MedRecModule.Id | MedRecService.ImportAsync |
| GET `/api/medrec/patients/{id:guid}` | MrecAny | MedRecModule.Id | MedRecService.ViewAsync |
| GET `/api/medrec/patients/{id:guid}/discharge-list` | MrecAny | MedRecModule.Id | MedRecService.DischargeListAsync |
| POST `/api/medrec/reconcile` | MrecWrite | MedRecModule.Id | MedRecService.CompleteAsync |
| GET `/api/medrec/report` | MrecManage | MedRecModule.Id | MedRecService.ReportAsync |
| GET `/api/photos/patients/{id:guid}` | CphAny | ClinicalPhotosModule.Id | ClinicalPhotoService.ForPatientAsync |
| POST `/api/photos/photos` | CphTake | ClinicalPhotosModule.Id | ClinicalPhotoService.UploadAsync |
| GET `/api/photos/photos/{id:guid}/image` | CphAny | ClinicalPhotosModule.Id | ClinicalPhotoService.OpenAsync |
| POST `/api/photos/photos/{id:guid}/withdraw` | CphManage | ClinicalPhotosModule.Id | ClinicalPhotoService.WithdrawAsync |
| POST `/api/photos/wounds` | CphTake | ClinicalPhotosModule.Id | ClinicalPhotoService.SaveWoundAsync |
| GET `/api/safeguarding/due` | SgAny | SafeguardingModule.Id | SafeguardingService.DueAsync |
| GET `/api/safeguarding/patients/{id:guid}` | SgAny | SafeguardingModule.Id | SafeguardingService.ForPatientAsync |
| GET `/api/safeguarding/report` | SgManage | SafeguardingModule.Id | SafeguardingService.ReportAsync |
| GET `/api/safeguarding/restraints` | RestraintAny | SafeguardingModule.Id | RestraintService.ListAsync |
| POST `/api/safeguarding/restraints` | SgRestraint | SafeguardingModule.Id | RestraintService.StartAsync |
| POST `/api/safeguarding/restraints/download` | SgManage | SafeguardingModule.Id | RestraintService.ListAsync, SecureExportService.ExportAsync |
| GET `/api/safeguarding/restraints/report` | SgManage | SafeguardingModule.Id | RestraintService.ReportAsync |
| POST `/api/safeguarding/restraints/{id:guid}/checks` | SgRestraint | SafeguardingModule.Id | RestraintService.CheckAsync |
| POST `/api/safeguarding/restraints/{id:guid}/debrief` | RestraintAny | SafeguardingModule.Id | RestraintService.DebriefAsync |
| POST `/api/safeguarding/restraints/{id:guid}/end` | SgRestraint | SafeguardingModule.Id | RestraintService.EndAsync |
| POST `/api/safeguarding/screens` | SgScreen | SafeguardingModule.Id | SafeguardingService.RecordAsync |
| GET `/api/safeguarding/settings` | SgAny | SafeguardingModule.Id | SafeguardingService.SettingsAsync |
| PUT `/api/safeguarding/settings` | SgManage | SafeguardingModule.Id | SafeguardingService.SaveSettingsAsync |
| POST `/api/theatreutil/delays` | TuAny | TheatreUtilModule.Id | TheatreUtilService.RecordDelayAsync |
| POST `/api/theatreutil/download` | TuAny | TheatreUtilModule.Id | TheatreUtilService.SummaryAsync, SecureExportService.ExportAsync |
| GET `/api/theatreutil/lists` | TuAny | TheatreUtilModule.Id | TheatreUtilService.ListsAsync |
| GET `/api/theatreutil/sessions/{id:guid}/delays` | TuAny | TheatreUtilModule.Id | TheatreUtilService.DelaysAsync |
| POST `/api/theatreutil/sessions/{id:guid}/order` | TuManage | TheatreUtilModule.Id | TheatreUtilService.ApplyOrderAsync |
| GET `/api/theatreutil/sessions/{id:guid}/suggest` | TuAny | TheatreUtilModule.Id | TheatreUtilService.SuggestAsync |
| GET `/api/theatreutil/settings` | TuAny | TheatreUtilModule.Id | TheatreUtilService.SettingsAsync |
| PUT `/api/theatreutil/settings` | TuManage | TheatreUtilModule.Id | TheatreUtilService.SaveSettingsAsync |
| GET `/api/theatreutil/summary` | TuAny | TheatreUtilModule.Id | TheatreUtilService.SummaryAsync |
