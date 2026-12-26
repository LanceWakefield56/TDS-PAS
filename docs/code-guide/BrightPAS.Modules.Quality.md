# BrightPAS.Modules.Quality

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Accreditation (0.92.0, ADR 0109; licence "accreditation", needs quality): the standards the hospital is audited against, clause by clause, with the policies, files and links that prove each one, a gap list and an evidence pack for auditors. Standards are copyright: only clause numbers and BrightPAS's own short descriptions are held, never the wording of a standard. Quality management (0.19.0, ADR 0031; spec 7.12 and 7.14): incidents with HQSC SAC rating, investigation, open disclosure and external notifications; complaints to Right 10 of the Code of Rights timeframes; compliments; risk and hazard registers; corrective actions with closure sign-off; a policy register with read-and-acknowledge; and a configurable quality indicator library with SPC charts and an equity view.

## [AccreditationModel.cs](../../src/Modules/BrightPAS.Modules.Quality/AccreditationModel.cs)

| Name | Kind | Note |
|---|---|---|
| AccreditationModule | class | Accreditation (0.92.0, ADR 0109; licence "accreditation", needs quality): the standards the hospital is audited against, clause by clause, with the policies, files and links that prove each one, a gap list and an evidence pack for auditors. Standards are copyright: only clause numbers and BrightPAS's own short descriptions are held, never the wording of a standard. |
| ClauseAssessment | enum | Choices for Clause.Assessment: the hospital's own view, not an auditor's. |
| EvidenceKind | enum | Choices for Evidence.Kind. |
| Standard | class | A standard the hospital works to, e.g. Ngā Paerewa or ISO 9001. |
| Clause | class | One clause of a standard, by number, with the hospital's own assessment. |
| Evidence | class | One thing that proves a clause: a policy in the register, an uploaded file, a link or a note. |
| EvidenceFile | class | An evidence file that isn't a policy, e.g. a certificate, audit report or training record. One file can prove several clauses. |
| AccreditationDbContext | class | Database tables of the Accreditation module and how they are stored (keys, lengths, indexes). |
| AccreditationDbContextFactory | class | Lets the dotnet ef tool create AccreditationDbContext when a migration is made. Not used when BrightPAS runs. |

## [AccreditationService.cs](../../src/Modules/BrightPAS.Modules.Quality/AccreditationService.cs)

| Name | Kind | Note |
|---|---|---|
| StandardEdit | record | Request body for POST /api/accreditation. Id null = a new standard with no clauses yet. |
| ClauseEdit | record | Request body for POST /api/accreditation/clauses/{id:guid}. |
| EvidenceEdit | record | Request body for POST /api/accreditation/clauses/{id:guid}/evidence. For Kind File give FileId of a file already uploaded. |
| EvidenceUpload | record | Request body for POST /api/accreditation/files. |
| EvidenceFileRow | record | An evidence file without its contents, for lists. |
| EvidenceRow | record | One piece of evidence as shown on the screen. Problem says why it doesn't count or needs attention. |
| ClauseRow | record | A clause with its evidence and what is missing. |
| StandardRow | record | A standard with how many clauses are in each state. |
| StandardDetail | record | A standard with all its clauses. |
| GapRow | record | A line of the gap list across standards. |
| ClauseImport | record | What bringing in a clause list would do, or did. |
| PackFile | record | A file for the evidence pack with the name it gets there. |
| EvidencePack | record | Everything the evidence pack needs. FileNames gives the name in the pack for each policy or evidence file. |
| ClauseState | enum | How ready a clause is for an audit. |
| GapRules | class | The gap rules (pure; change only with a test). Gap: nothing usable proves the clause, or it was assessed as not met. Attention: partly met, not assessed, assessed over 12 months ago, or some evidence is out of date. Ready: everything else. |
| AccreditationService | class | Standards, clauses, evidence, gap list and evidence pack (0.92.0, ADR 0109). Evidence that is a policy always means its current version. |

## [Indicators.cs](../../src/Modules/BrightPAS.Modules.Quality/Indicators.cs)

| Name | Kind | Note |
|---|---|---|
| IndicatorCase | record | One case behind an indicator: a denominator case (an episode, a complaint …) and/or numerator events, with the patient's equity group (Māori, Pacific, Other, Not stated) and a link for drill-down. Built-in calculations produce these from live PAS data – no manual counting. |
| IIndicatorCalculators | interface | Built-in indicator calculations, provided by the web host (they read other modules' data, and only for licensed modules). |
| SeriesPoint | record | Returned by IndicatorService.Spc. |
| IndicatorSeries | record | Returned by IndicatorService.SeriesAsync. |
| IndicatorEdit | record | Request body for POST /api/quality/indicators and PUT /api/quality/indicators/{id:guid}. |
| IndicatorService | class | Quality indicator library (spec 7.14.1): definitions with targets, monthly series from built-in calculations or manual entry, statistical process control (p-chart for proportions, u-chart for rates per 1,000, c-chart for counts; signals for points outside 3-sigma limits, a shift of 8 points on one side of the centre line and a trend of 6 rising or falling), red/amber/green against the target and an equity split. |

## [OfficeFile.cs](../../src/Modules/BrightPAS.Modules.Quality/OfficeFile.cs)

| Name | Kind | Note |
|---|---|---|
| OfficeFile | class | Recognises the files policies come in and reads the words out of Word, Excel and PowerPoint files (0.92.0, ADR 0109). Pure functions: the type is found from the contents, never from the file name. Files with macros are refused. |

## [PolicyFileService.cs](../../src/Modules/BrightPAS.Modules.Quality/PolicyFileService.cs)

| Name | Kind | Note |
|---|---|---|
| PolicyUpload | record | Request body for POST /api/quality/policies/{id:guid}/versions. ApprovedOn and ApprovedBy are only for a file that was approved before it came into BrightPAS. |
| PolicyReviewEdit | record | Request body for POST /api/quality/policies/{id:guid}/reviews. |
| PolicyVersionRow | record | A version without its file, for lists. Returned by PolicyFileService.VersionsAsync. |
| PolicyHit | record | A document found by PolicyFileService.SearchAsync, with a few words around the first match. |
| PolicyFile | record | A file ready to open, returned by PolicyFileService.OpenAsync. |
| PolicyDueRow | record | A line of the "due" list: a document past or near its review date, or a file waiting for approval. |
| PolicyFileService | class | Policy files (0.92.0, ADR 0109): upload, approval by a second person, version history, reviews and searching inside the files. Always true: a document has at most one Current version; nobody approves a file they uploaded; no version is ever deleted; staff can only open the Current version of an active document that is not for managers only. |

## [QualityModel.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityModel.cs)

| Name | Kind | Note |
|---|---|---|
| QualityModule | class | Quality management (0.19.0, ADR 0031; spec 7.12 and 7.14): incidents with HQSC SAC rating, investigation, open disclosure and external notifications; complaints to Right 10 of the Code of Rights timeframes; compliments; risk and hazard registers; corrective actions with closure sign-off; a policy register with read-and-acknowledge; and a configurable quality indicator library with SPC charts and an equity view. |
| IncidentCategory | enum | Choices for Incident.Category and IncidentReport.Category. |
| Harm | enum | Choices for Incident.Harm, IncidentReport.Harm, IncidentTriage.Harm. |
| IncidentStatus | enum | Choices for Incident.Status. |
| Agency | enum | Choices for Notification.Agency and IncidentTriage.Notify. |
| Incident | class | An incident or near miss, its investigation and result. |
| Disclosure | class | Open disclosure: who was told, when, by whom, how, and the follow-up. |
| Notification | class | An external notification the incident needs (or has had). |
| ComplaintStatus | enum | Choices for Complaint.Status. |
| ComplaintOutcome | enum | Choices for Complaint.Outcome and ComplaintStep.Outcome. |
| Complaint | class | A complaint and how it was answered. |
| Compliment | class | A compliment from a patient or family. |
| RiskCategory | enum | Choices for Risk.Category and RiskEdit.Category. |
| RiskStatus | enum | Choices for Risk.Status and RiskEdit.Status. |
| Risk | class | A risk on the risk register. |
| ActionSource | enum | Choices for CorrectiveAction.Source and ActionEdit.Source. |
| ActionStatus | enum | Choices for CorrectiveAction.Status. |
| CorrectiveAction | class | An action to put a problem right. |
| PolicyKind | enum | Choices for PolicyDocument.Kind and PolicyEdit.Kind. |
| PolicyVersionStatus | enum | Choices for PolicyVersion.Status. Waiting → Current (approved) → Superseded; or Waiting → Returned / Withdrawn. Only one version of a document is Current. |
| PolicyTextStatus | enum | Choices for PolicyVersion.TextStatus: whether the words in the file can be searched yet. |
| PolicyDocument | class | A policy or procedure document in the register. The file itself is in PolicyVersion (0.92.0), or stays elsewhere and is linked. |
| PolicyVersion | class | One uploaded file of a policy document. Rows are never deleted, so an auditor can see every version and who approved it. |
| PolicyReview | class | A review that found the current version still right, or in need of a new version. |
| PolicyAcknowledgement | class | A staff member's confirmation that they read a version of a policy. |
| IndicatorDirection | enum | Choices for IndicatorEdit.Direction and Indicator.Direction. |
| Indicator | class | A quality indicator: definition, target and where its numbers come from (a built-in calculation or monthly manual entry). |
| IndicatorValue | class | Monthly figures for a manually entered indicator (e.g. patient satisfaction from an external survey). |
| QualitySettings | class | Settings and next numbers for quality (one row). |
| Sequence | class | Running numbers per register and year (INC-2026-0001 …). |
| QualityDbContext | class | Database tables of the Quality management module and how they are stored (keys, lengths, indexes). |
| QualityDbContextFactory | class | Lets the dotnet ef tool create QualityDbContext when a migration is made. Not used when BrightPAS runs. |

## [QualityService.cs](../../src/Modules/BrightPAS.Modules.Quality/QualityService.cs)

| Name | Kind | Note |
|---|---|---|
| IncidentReport | record | Request body for POST /api/quality/incidents. |
| IncidentTriage | record | Input to QualityService.TriageAsync. |
| IncidentFindings | record | Request body for POST /api/quality/incidents/{id:guid}/findings. |
| DisclosureEdit | record | Request body for POST /api/quality/incidents/{id:guid}/disclosures. |
| ComplaintEdit | record | Request body for POST /api/quality/complaints. |
| ComplaintStep | record | Request body for POST /api/quality/complaints/{id:guid}/step. |
| ComplimentEdit | record | Request body for POST /api/quality/compliments. |
| RiskEdit | record | Request body for POST /api/quality/risks and PUT /api/quality/risks/{id:guid}. |
| ActionEdit | record | Request body for POST /api/quality/actions. |
| PolicyEdit | record | Request body for POST /api/quality/policies and PUT /api/quality/policies/{id:guid}. |
| QualityService | class | Incidents, complaints, compliments, risks and hazards, corrective actions and the policy register (spec 7.12, 7.14.5–7.14.7). |

## [StarterStandards.cs](../../src/Modules/BrightPAS.Modules.Quality/StarterStandards.cs)

| Name | Kind | Note |
|---|---|---|
| StarterStandard | record | A clause list that comes with BrightPAS. Lines are "number\|short description". |
| StarterStandards | class | Starter clause lists (0.92.0, ADR 0109). COPYRIGHT RULE: the wording of a standard must never be put here. Each line is the clause number and a short description written by us; hospitals buy their own copies. The lists are a starting point, checked against public summaries in December 2026 – the hospital checks them against its own copy, and can change any description or bring in its own list as a CSV. ISO 9001 and ISO 14001 have both the 2015 and the 2026 editions, because certificates to the 2015 editions stay valid during the changeover. |

## [WorkingDays.cs](../../src/Modules/BrightPAS.Modules.Quality/WorkingDays.cs)

| Name | Kind | Note |
|---|---|---|
| WorkingDays | class | "Working day" as the Code of Health and Disability Services Consumers' Rights defines it (clause 4): any day except Saturday, Sunday, New Zealand public holidays and the period 25 December – 15 January. Used for the Right 10 complaint timeframes. Public holidays follow the Holidays Act 2003 (with Mondayisation) and the Te Kāhui o Matariki Public Holiday Act 2022 dates. Regional anniversary days and TDS closure days are added through Quality › Settings. |

## Tables

- [accr.Clauses](../data-dictionary/accr.md#accrclauses)
- [accr.Evidence](../data-dictionary/accr.md#accrevidence)
- [accr.Files](../data-dictionary/accr.md#accrfiles)
- [accr.Standards](../data-dictionary/accr.md#accrstandards)
- [quality.Complaints](../data-dictionary/quality.md#qualitycomplaints)
- [quality.Compliments](../data-dictionary/quality.md#qualitycompliments)
- [quality.CorrectiveActions](../data-dictionary/quality.md#qualitycorrectiveactions)
- [quality.Disclosures](../data-dictionary/quality.md#qualitydisclosures)
- [quality.Incidents](../data-dictionary/quality.md#qualityincidents)
- [quality.IndicatorValues](../data-dictionary/quality.md#qualityindicatorvalues)
- [quality.Indicators](../data-dictionary/quality.md#qualityindicators)
- [quality.Notifications](../data-dictionary/quality.md#qualitynotifications)
- [quality.Policies](../data-dictionary/quality.md#qualitypolicies)
- [quality.PolicyAcknowledgements](../data-dictionary/quality.md#qualitypolicyacknowledgements)
- [quality.PolicyReviews](../data-dictionary/quality.md#qualitypolicyreviews)
- [quality.PolicyVersions](../data-dictionary/quality.md#qualitypolicyversions)
- [quality.Risks](../data-dictionary/quality.md#qualityrisks)
- [quality.Sequences](../data-dictionary/quality.md#qualitysequences)
- [quality.Settings](../data-dictionary/quality.md#qualitysettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/accreditation/` | AccrAny | AccreditationModule.Id | AccreditationService.ListAsync |
| POST `/api/accreditation/` | AccrManage | AccreditationModule.Id | AccreditationService.SaveAsync |
| POST `/api/accreditation/clauses/{id:guid}` | AccrManage | AccreditationModule.Id | AccreditationService.SaveClauseAsync |
| POST `/api/accreditation/clauses/{id:guid}/action` | AccrManage | AccreditationModule.Id | AccreditationService.NewActionAsync |
| POST `/api/accreditation/clauses/{id:guid}/evidence` | AccrManage | AccreditationModule.Id | AccreditationService.AddEvidenceAsync |
| POST `/api/accreditation/evidence/{id:guid}/remove` | AccrManage | AccreditationModule.Id | AccreditationService.RemoveEvidenceAsync |
| GET `/api/accreditation/files` | AccrAny | AccreditationModule.Id | AccreditationService.FilesAsync |
| POST `/api/accreditation/files` | AccrManage | AccreditationModule.Id | AccreditationService.UploadAsync |
| GET `/api/accreditation/files/{id:guid}` | AccrAny | AccreditationModule.Id | AccreditationService.OpenFileAsync |
| GET `/api/accreditation/gaps` | AccrAny | AccreditationModule.Id | AccreditationService.GapsAsync |
| POST `/api/accreditation/gaps/download` | AccrManage | AccreditationModule.Id | AccreditationService.GapsAsync, SecureExportService.ExportAsync |
| GET `/api/accreditation/policies` | AccrManage | AccreditationModule.Id | QualityService.PoliciesAsync |
| GET `/api/accreditation/policyfile/{versionId:guid}` | AccrAny | AccreditationModule.Id | PolicyFileService.OpenAsync |
| POST `/api/accreditation/starter` | AccrManage | AccreditationModule.Id | AccreditationService.AddStarterAsync |
| GET `/api/accreditation/{id:guid}` | AccrAny | AccreditationModule.Id | AccreditationService.GetAsync |
| POST `/api/accreditation/{id:guid}/clauses` | AccrManage | AccreditationModule.Id | AccreditationService.ImportClausesAsync |
| POST `/api/accreditation/{id:guid}/pack` | AccrManage | AccreditationModule.Id | SecureExportService.ProblemAsync, AccreditationService.PackAsync, SecureExportService.ExportAsync |
| GET `/api/quality/actions` | QualityAny | QualityModule.Id | QualityService.ActionsAsync |
| POST `/api/quality/actions` | QualityManage | QualityModule.Id | QualityService.NewActionAsync |
| POST `/api/quality/actions/{id:guid}/done` | QualityManage | QualityModule.Id | QualityService.ActionDoneAsync |
| POST `/api/quality/actions/{id:guid}/verify` | QualityManage | QualityModule.Id | QualityService.ActionVerifyAsync |
| GET `/api/quality/complaints` | QualityAny | QualityModule.Id | QualityService.ComplaintsAsync, QualityService.Overdue |
| POST `/api/quality/complaints` | QualityManage | QualityModule.Id | QualityService.NewComplaintAsync |
| GET `/api/quality/complaints/{id:guid}` | QualityAny | QualityModule.Id | QualityService.Overdue, QualityService.ActionsAsync |
| POST `/api/quality/complaints/{id:guid}/step` | QualityManage | QualityModule.Id | QualityService.ComplaintStepAsync |
| GET `/api/quality/compliments` | QualityAny | QualityModule.Id | QualityService.ComplimentsAsync |
| POST `/api/quality/compliments` | QualityManage | QualityModule.Id | QualityService.ComplimentAsync |
| POST `/api/quality/compliments/{id:guid}/share` | QualityManage | QualityModule.Id | QualityService.ShareComplimentAsync |
| GET `/api/quality/incidents` | QualityAny | QualityModule.Id | QualityService.IncidentsAsync |
| POST `/api/quality/incidents` | QualityReport | QualityModule.Id | QualityService.ReportAsync |
| GET `/api/quality/incidents/{id:guid}` | QualityAny | QualityModule.Id | QualityService.IncidentAsync, QualityService.ActionsAsync, QualityService.SettingsAsync |
| POST `/api/quality/incidents/{id:guid}/close` | QualityManage | QualityModule.Id | QualityService.CloseIncidentAsync |
| POST `/api/quality/incidents/{id:guid}/disclosures` | QualityManage | QualityModule.Id | QualityService.DiscloseAsync |
| POST `/api/quality/incidents/{id:guid}/findings` | QualityManage | QualityModule.Id | QualityService.FindingsAsync |
| POST `/api/quality/incidents/{id:guid}/notifications/{agency}` | QualityManage | QualityModule.Id | QualityService.NotifiedAsync |
| POST `/api/quality/incidents/{id:guid}/triage` | QualityManage | QualityModule.Id | QualityService.TriageAsync |
| GET `/api/quality/indicators` | QualityAny | QualityModule.Id | IndicatorService.ListAsync |
| POST `/api/quality/indicators` | QualityManage | QualityModule.Id | IndicatorService.SaveAsync |
| PUT `/api/quality/indicators/{id:guid}` | QualityManage | QualityModule.Id | IndicatorService.SaveAsync |
| GET `/api/quality/indicators/{id:guid}/cases` | QualityManage | QualityModule.Id | IndicatorService.CasesAsync |
| GET `/api/quality/indicators/{id:guid}/series` | QualityAny | QualityModule.Id | IndicatorService.SeriesAsync |
| POST `/api/quality/indicators/{id:guid}/values` | QualityManage | QualityModule.Id | IndicatorService.EnterValueAsync |
| GET `/api/quality/my` | QualityReport | QualityModule.Id | QualityService.AcknowledgementsAsync, QualityService.PoliciesAsync |
| POST `/api/quality/pack` | QualityAny | QualityModule.Id | IndicatorService.ListAsync, IndicatorService.SeriesAsync, SecureExportService.ExportPdfAsync |
| GET `/api/quality/policies` | QualityReport | QualityModule.Id | QualityService.AcknowledgementsAsync, QualityService.PoliciesAsync |
| POST `/api/quality/policies` | QualityManage | QualityModule.Id | QualityService.SavePolicyAsync |
| GET `/api/quality/policies/due` | PolicyAny | QualityModule.Id | PolicyFileService.DueAsync |
| GET `/api/quality/policies/reminders` | QualityManage | QualityModule.Id | QualityService.SettingsAsync |
| PUT `/api/quality/policies/reminders` | QualityManage | QualityModule.Id | PolicyFileService.SaveReminderAsync |
| GET `/api/quality/policies/search` | QualityReport | QualityModule.Id | PolicyFileService.SearchAsync |
| POST `/api/quality/policies/versions/{versionId:guid}/decide` | PolicyApprove | QualityModule.Id | PolicyFileService.DecideAsync |
| GET `/api/quality/policies/versions/{versionId:guid}/file` | QualityReport | QualityModule.Id | PolicyFileService.OpenAsync |
| POST `/api/quality/policies/versions/{versionId:guid}/withdraw` | QualityManage | QualityModule.Id | PolicyFileService.WithdrawAsync |
| PUT `/api/quality/policies/{id:guid}` | QualityManage | QualityModule.Id | QualityService.SavePolicyAsync |
| POST `/api/quality/policies/{id:guid}/acknowledge` | QualityReport | QualityModule.Id | QualityService.AcknowledgeAsync |
| GET `/api/quality/policies/{id:guid}/acknowledgements` | QualityManage | QualityModule.Id | QualityService.AcknowledgementsAsync |
| GET `/api/quality/policies/{id:guid}/history` | PolicyAny | QualityModule.Id | PolicyFileService.VersionsAsync, PolicyFileService.ReviewsAsync, AccreditationService.UsedForAsync |
| POST `/api/quality/policies/{id:guid}/reviews` | QualityManage | QualityModule.Id | PolicyFileService.ReviewAsync |
| POST `/api/quality/policies/{id:guid}/versions` | QualityManage | QualityModule.Id | PolicyFileService.UploadAsync |
| GET `/api/quality/risks` | QualityAny | QualityModule.Id | QualityService.RisksAsync |
| POST `/api/quality/risks` | QualityManage | QualityModule.Id | QualityService.SaveRiskAsync |
| PUT `/api/quality/risks/{id:guid}` | QualityManage | QualityModule.Id | QualityService.SaveRiskAsync |
| GET `/api/quality/settings` | QualityManage | QualityModule.Id | QualityService.SettingsAsync |
| PUT `/api/quality/settings` | QualityManage | QualityModule.Id | QualityService.SaveSettingsAsync |
| GET `/api/quality/summary` | QualityAny | QualityModule.Id | QualityService.ComplaintsAsync, IndicatorService.ListAsync, IndicatorService.SeriesAsync |
