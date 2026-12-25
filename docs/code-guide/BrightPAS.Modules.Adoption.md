# BrightPAS.Modules.Adoption

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Security awareness module. Short security lessons and quizzes for every staff member, practice phishing emails, a "report this" button, and alerts when an account behaves unusually. The Staff training module. Courses with quizzes, in-screen tutorials (guided, watch-me and practice), learning paths by role, ability tests with certificates, and a manager view. The Helpdesk module. Staff raise problems and questions from any screen; IT and support track them to resolution with response times. The Data migration module. Bring patients across from an old system: check the file first, import, and undo a batch if needed. The Finance, HR and payroll links module. Journals and time sheets as import files for Oracle, SAP and Workday (alongside Xero).

## [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs)

| Name | Kind | Note |
|---|---|---|
| AwarenessModule | class | The Security awareness module. Short security lessons and quizzes for every staff member, practice phishing emails, a "report this" button, and alerts when an account behaves unusually. |
| TrainingModule | class | The Staff training module. Courses with quizzes, in-screen tutorials (guided, watch-me and practice), learning paths by role, ability tests with certificates, and a manager view. |
| HelpdeskModule | class | The Helpdesk module. Staff raise problems and questions from any screen; IT and support track them to resolution with response times. |
| MigrationModule | class | The Data migration module. Bring patients across from an old system: check the file first, import, and undo a batch if needed. |
| ErpModule | class | The Finance, HR and payroll links module. Journals and time sheets as import files for Oracle, SAP and Workday (alongside Xero). |
| Question | record | A quiz question: the answer is never sent to the browser. |
| ReportKind | enum | Choices for AwReport.Kind and ReportEdit.Kind. |
| ReportStatus | enum | Choices for AwReport.Status. |
| CampaignStatus | enum | Choices for AwCampaign.Status. |
| AlertStatus | enum | Choices for AwAlert.Status. |
| AwCompletion | class | A security lesson finished by a staff member. |
| AwCampaign | class | A practice phishing campaign sent to staff for training. |
| AwTarget | class | One staff member in a practice phishing campaign and what they did. |
| AwReport | class | A suspicious email reported by a staff member. |
| AwAlert | class | Unusual use of BrightPAS by one user in an hour, for a manager to check. |
| AwSettings | class | Limits that trigger an unusual-use alert (one row). |
| AwDbContext | class | Database tables of the Security awareness module and how they are stored (keys, lengths, indexes). |
| Course | class | A training course with its quiz. |
| CourseCompletion | class | A course finished by a staff member. |
| LmsDbContext | class | Database tables of the Staff training module and how they are stored (keys, lengths, indexes). |
| TicketCategory | enum | Choices for Ticket.Category and TicketEdit.Category. |
| TicketPriority | enum | Choices for Ticket.Priority, TicketEdit.Priority, TicketUpdate.Priority. |
| TicketStatus | enum | Choices for Ticket.Status and TicketUpdate.Status. |
| Ticket | class | A request to the IT helpdesk. |
| TicketNote | class | A note on a helpdesk ticket. |
| HdDbContext | class | Database tables of the Helpdesk module and how they are stored (keys, lengths, indexes). |
| BatchStatus | enum | Choices for MigBatch.Status. |
| MigBatch | class | One file of old records checked and brought in. |
| MigRow | class | A patient created by an import, so it can be undone. |
| MigDbContext | class | Database tables of the Data migration module and how they are stored (keys, lengths, indexes). |
| ErpSystem | enum | Choices for ErpSettings.System, ErpExport.System, ErpSettingsEdit.System. |
| ErpSettings | class | Link to the finance, HR or payroll system (one row). |
| ErpExport | class | A file of journals or time made for the finance or payroll system. |
| ErpDbContext | class | Database tables of the Finance, HR and payroll links module and how they are stored (keys, lengths, indexes). |
| AdoptDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| AwDbContextFactory | class | Lets the dotnet ef tool create AwDbContext when a migration is made. Not used when BrightPAS runs. |
| LmsDbContextFactory | class | Lets the dotnet ef tool create LmsDbContext when a migration is made. Not used when BrightPAS runs. |
| HdDbContextFactory | class | Lets the dotnet ef tool create HdDbContext when a migration is made. Not used when BrightPAS runs. |
| MigDbContextFactory | class | Lets the dotnet ef tool create MigDbContext when a migration is made. Not used when BrightPAS runs. |
| ErpDbContextFactory | class | Lets the dotnet ef tool create ErpDbContext when a migration is made. Not used when BrightPAS runs. |

## [AdoptionServices.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionServices.cs)

| Name | Kind | Note |
|---|---|---|
| QuizChoice | record | Input to Quiz.QuizQuestion. |
| QuizQuestion | record | Returned by Quiz.ForPerson. |
| QuizResult | record | Returned by Quiz.Mark, AwarenessService.SubmitAsync and others. |
| Quiz | class | Quiz marking shared by lessons and courses: pass = at least 80% (all of three questions). |
| LessonStatus | record | Returned by AwarenessService.MyLessonsAsync. |
| StaffMember | record | Returned by AdoptionLinks.StaffAsync, and passed to AwarenessService.ProgressAsync. |
| StaffProgress | record | Returned by AwarenessService.ProgressAsync. |
| AwSettingsEdit | record | Request body for PUT /api/awareness/settings. |
| ReportEdit | record | Request body for POST /api/awareness/reports. |
| AlertFinding | record | Returned by AwarenessService.Findings, and passed to AwarenessService.AddAlertsAsync. |
| AwarenessService | class | Security awareness (0.79.0, ADR 0096): lessons with quizzes refreshed yearly, practice phishing campaigns, "report something suspicious", and unusual-activity alerts. Practice results are for coaching, never blame. |
| CourseEdit | record | Request body for POST /api/training/admin/courses. |
| CourseStatus | record | Returned by TrainingService.MineAsync, and passed to TrainingSuiteService.PathAsync. |
| TrainingService | class | Staff training (0.79.0, ADR 0096): courses with quizzes, required by role and refreshed on a schedule. |
| TicketEdit | record | Request body for POST /api/helpdesk/tickets. |
| TicketUpdate | record | Request body for PUT /api/helpdesk/tickets/{id:guid}. |
| HelpdeskService | class | Helpdesk (0.79.0, ADR 0096): tickets with response times by priority; staff see their own, support sees all. |

## [AwarenessContent.cs](../../src/Modules/BrightPAS.Modules.Adoption/AwarenessContent.cs)

| Name | Kind | Note |
|---|---|---|
| Lesson | record | Returned by AwarenessContent.Find, and passed to AdoptionEndpoints.LessonView. |
| PracticeTemplate | record | A practice phishing message: what staff receive, and what it should have taught them when they open it. |
| AwarenessContent | class | Built-in security awareness lessons (0.79.0, ADR 0096). Short, plain and practical: it only takes one person clicking the wrong link to let an attacker in, so every staff member does these and refreshes them yearly. |

## [MigrationAndErp.cs](../../src/Modules/BrightPAS.Modules.Adoption/MigrationAndErp.cs)

| Name | Kind | Note |
|---|---|---|
| CsvText | class | Small RFC 4180 CSV reader (quoted fields, doubled quotes, commas and line breaks inside quotes). |
| MigrationRow | record | Returned by MigrationService.Read, and passed to MigrationService.DuplicatesAsync. |
| MigrationService | class | Data migration (0.79.0, ADR 0096): patients from an old system as a CSV file. Check first (nothing saved but the check), then import; a batch can be undone for 30 days as long as the patients have not been used since. |
| ErpSettingsEdit | record | Request body for PUT /api/erp/settings. |
| JournalLine | record | One general ledger line (debit or credit). |
| TimeLine | record | Hours worked by one person on one day. |
| ErpService | class | Finance, HR and payroll links (0.79.0, ADR 0096): journals and time sheets as import files for Oracle Fusion (general ledger interface and time cards), SAP S/4HANA (journal entry upload and CATS time) and Workday (EIB spreadsheets). The column layouts follow each product's standard import templates – check them against the customer's own configuration before the first load. |

## [TrainingSuite.cs](../../src/Modules/BrightPAS.Modules.Adoption/TrainingSuite.cs)

| Name | Kind | Note |
|---|---|---|
| TutorialStep | record | One step: the screen to be on, the thing to point at (CSS selector + optional visible text), what to say, and what the trainee does. |
| TutorialDef | record | One tutorial: its steps, who it is for and its test tasks. |
| AbilityTestDef | record | Hands-on tasks (tutorials done in test mode, with no hints) plus a quiz. |
| PathItem | record | Returned by TrainingCatalogue.PathFor. |
| TrainingCatalogue | class | The built-in tutorials, their steps and the ability tests, by role. |
| TutorialMode | enum | Choices for TutorialRun.Mode and RunEdit.Mode. |
| TutorialRun | class | One run of a guided tutorial by a staff member. |
| AbilityAttempt | class | One try at an ability test on the training copy. |
| LmsSettings | class | Settings for training (one row). |
| RunEdit | record | Request body for POST /api/training/tutorials/{key}/runs. |
| LmsSettingsEdit | record | Request body for PUT /api/training/admin/suite-settings. |
| TrainingSuiteService | class | Training suite service: tutorial runs, learning paths, ability tests and certificates. |

## Tables

- [aw.Alerts](../data-dictionary/aw.md#awalerts)
- [aw.Campaigns](../data-dictionary/aw.md#awcampaigns)
- [aw.Completions](../data-dictionary/aw.md#awcompletions)
- [aw.Reports](../data-dictionary/aw.md#awreports)
- [aw.Settings](../data-dictionary/aw.md#awsettings)
- [aw.Targets](../data-dictionary/aw.md#awtargets)
- [erp.Exports](../data-dictionary/erp.md#erpexports)
- [erp.Settings](../data-dictionary/erp.md#erpsettings)
- [hd.Notes](../data-dictionary/hd.md#hdnotes)
- [hd.Tickets](../data-dictionary/hd.md#hdtickets)
- [lms.AbilityAttempts](../data-dictionary/lms.md#lmsabilityattempts)
- [lms.Completions](../data-dictionary/lms.md#lmscompletions)
- [lms.Courses](../data-dictionary/lms.md#lmscourses)
- [lms.Settings](../data-dictionary/lms.md#lmssettings)
- [lms.TutorialRuns](../data-dictionary/lms.md#lmstutorialruns)
- [mig.Batches](../data-dictionary/mig.md#migbatches)
- [mig.Rows](../data-dictionary/mig.md#migrows)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/awareness/alerts` | AwManage | AwarenessModule.Id | AwarenessService.AlertsAsync |
| PUT `/api/awareness/alerts/{id:guid}` | AwManage | AwarenessModule.Id | AwarenessService.CloseAlertAsync |
| GET `/api/awareness/campaigns` | AwManage | AwarenessModule.Id | AwarenessService.CampaignsAsync |
| POST `/api/awareness/campaigns` | AwManage | AwarenessModule.Id | AwarenessService.CreateCampaignAsync |
| POST `/api/awareness/campaigns/{id:guid}/close` | AwManage | AwarenessModule.Id | AwarenessService.CloseCampaignAsync |
| POST `/api/awareness/campaigns/{id:guid}/download` | AwManage | AwarenessModule.Id | AwarenessService.CampaignAsync, AwarenessService.MarkSentAsync, SecureExportService.ExportAsync |
| POST `/api/awareness/campaigns/{id:guid}/send` | AwManage | AwarenessModule.Id | AwarenessService.CampaignAsync, AwarenessService.MarkSentAsync |
| GET `/api/awareness/lessons` | AwLearn | AwarenessModule.Id | AwarenessService.MyLessonsAsync |
| POST `/api/awareness/lessons/{key}` | AwLearn | AwarenessModule.Id | AwarenessService.SubmitAsync |
| POST `/api/awareness/practice/{token}` | AwLearn | AwarenessModule.Id | AwarenessService.OpenedAsync |
| GET `/api/awareness/progress` | AwManage | AwarenessModule.Id | AwarenessService.ProgressAsync |
| GET `/api/awareness/reports` | AwManage | AwarenessModule.Id | AwarenessService.ReportsAsync |
| POST `/api/awareness/reports` | AwLearn | AwarenessModule.Id | AwarenessService.ReportAsync, AwarenessService.LinkTicketAsync |
| PUT `/api/awareness/reports/{id:guid}` | AwManage | AwarenessModule.Id | AwarenessService.CheckReportAsync |
| GET `/api/awareness/settings` | AwManage | AwarenessModule.Id | AwarenessService.SettingsAsync |
| PUT `/api/awareness/settings` | AwManage | AwarenessModule.Id | AwarenessService.SaveSettingsAsync |
| GET `/api/erp/exports` | erpAny | ErpModule.Id | ErpService.ExportsAsync |
| POST `/api/erp/journal` | ErpExport | ErpModule.Id | ErpService.SettingsAsync, ErpService.RecordAsync, SecureExportService.ExportAsync |
| GET `/api/erp/settings` | erpAny | ErpModule.Id | ErpService.SettingsAsync |
| PUT `/api/erp/settings` | ErpManage | ErpModule.Id | ErpService.SaveSettingsAsync |
| POST `/api/erp/time` | ErpExport | ErpModule.Id | ErpService.SettingsAsync, ErpService.RecordAsync, SecureExportService.ExportAsync |
| GET `/api/helpdesk/summary` | HdWork | HelpdeskModule.Id | HelpdeskService.SummaryAsync |
| GET `/api/helpdesk/tickets` | hdAny | HelpdeskModule.Id | HelpdeskService.ListAsync |
| POST `/api/helpdesk/tickets` | hdAny | HelpdeskModule.Id | HelpdeskService.RaiseAsync |
| GET `/api/helpdesk/tickets/{id:guid}` | hdAny | HelpdeskModule.Id | HelpdeskService.GetAsync |
| PUT `/api/helpdesk/tickets/{id:guid}` | HdWork | HelpdeskModule.Id | HelpdeskService.UpdateAsync |
| POST `/api/helpdesk/tickets/{id:guid}/notes` | hdAny | HelpdeskModule.Id | HelpdeskService.GetAsync, HelpdeskService.NoteAsync |
| GET `/api/migration/batches` | MigRun | MigrationModule.Id | MigrationService.BatchesAsync |
| POST `/api/migration/batches/{id:guid}/import` | MigRun | MigrationModule.Id | MigrationService.ImportAsync |
| POST `/api/migration/batches/{id:guid}/undo` | MigRun | MigrationModule.Id | MigrationService.UndoAsync |
| POST `/api/migration/check` | MigRun | MigrationModule.Id | MigrationService.CheckAsync |
| GET `/api/training/admin/courses` | LmsManage | TrainingModule.Id | TrainingService.CoursesAsync |
| POST `/api/training/admin/courses` | LmsManage | TrainingModule.Id | TrainingService.SaveAsync |
| GET `/api/training/admin/matrix` | LmsManage | TrainingModule.Id | TrainingService.MatrixAsync |
| POST `/api/training/admin/starter` | LmsManage | TrainingModule.Id | TrainingService.StarterAsync |
| GET `/api/training/admin/suite-settings` | LmsManage | TrainingModule.Id | TrainingSuiteService.SettingsAsync |
| PUT `/api/training/admin/suite-settings` | LmsManage | TrainingModule.Id | TrainingSuiteService.SaveSettingsAsync |
| GET `/api/training/admin/team` | LmsManage | TrainingModule.Id | TrainingService.MineAsync, TrainingSuiteService.TeamAsync, TrainingSuiteService.AttemptsAsync |
| POST `/api/training/attempts/{id:guid}/finish` | LmsLearn | TrainingModule.Id | TrainingSuiteService.FinishTestAsync |
| GET `/api/training/attempts/{id:guid}/tasks` | LmsLearn | TrainingModule.Id | TrainingSuiteService.AttemptAsync |
| GET `/api/training/certificates` | LmsLearn | TrainingModule.Id | TrainingSuiteService.CertificatesAsync |
| POST `/api/training/certificates/{id:guid}/pdf` | LmsLearn | TrainingModule.Id | TrainingSuiteService.AttemptAsync, BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync, SecureExportService.ExportPdfAsync |
| GET `/api/training/courses` | LmsLearn | TrainingModule.Id | TrainingService.MineAsync |
| GET `/api/training/courses/{id:guid}` | LmsLearn | TrainingModule.Id | TrainingService.CourseAsync |
| POST `/api/training/courses/{id:guid}` | LmsLearn | TrainingModule.Id | TrainingService.SubmitAsync |
| GET `/api/training/path` | LmsLearn | TrainingModule.Id | TrainingSuiteService.PathAsync, TrainingService.MineAsync |
| GET `/api/training/tests` | LmsLearn | TrainingModule.Id | TrainingSuiteService.CertificatesAsync |
| POST `/api/training/tests/{key}/start` | LmsLearn | TrainingModule.Id | TrainingSuiteService.StartTestAsync |
| POST `/api/training/tutorials/{key}/runs` | LmsLearn | TrainingModule.Id | TrainingSuiteService.RecordRunAsync |
