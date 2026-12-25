# BrightPAS.Modules.Quality

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Quality management (0.19.0, ADR 0031; spec 7.12 and 7.14): incidents with HQSC SAC rating, investigation, open disclosure and external notifications; complaints to Right 10 of the Code of Rights timeframes; compliments; risk and hazard registers; corrective actions with closure sign-off; a policy register with read-and-acknowledge; and a configurable quality indicator library with SPC charts and an equity view.

## [Indicators.cs](../../src/Modules/BrightPAS.Modules.Quality/Indicators.cs)

| Name | Kind | Note |
|---|---|---|
| IndicatorCase | record | One case behind an indicator: a denominator case (an episode, a complaint …) and/or numerator events, with the patient's equity group (Māori, Pacific, Other, Not stated) and a link for drill-down. Built-in calculations produce these from live PAS data – no manual counting. |
| IIndicatorCalculators | interface | Built-in indicator calculations, provided by the web host (they read other modules' data, and only for licensed modules). |
| SeriesPoint | record | Returned by IndicatorService.Spc. |
| IndicatorSeries | record | Returned by IndicatorService.SeriesAsync. |
| IndicatorEdit | record | Request body for POST /api/quality/indicators and PUT /api/quality/indicators/{id:guid}. |
| IndicatorService | class | Quality indicator library (spec 7.14.1): definitions with targets, monthly series from built-in calculations or manual entry, statistical process control (p-chart for proportions, u-chart for rates per 1,000, c-chart for counts; signals for points outside 3-sigma limits, a shift of 8 points on one side of the centre line and a trend of 6 rising or falling), red/amber/green against the target and an equity split. |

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
| PolicyDocument | class | A policy or procedure document in the register. |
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

## [WorkingDays.cs](../../src/Modules/BrightPAS.Modules.Quality/WorkingDays.cs)

| Name | Kind | Note |
|---|---|---|
| WorkingDays | class | "Working day" as the Code of Health and Disability Services Consumers' Rights defines it (clause 4): any day except Saturday, Sunday, New Zealand public holidays and the period 25 December – 15 January. Used for the Right 10 complaint timeframes. Public holidays follow the Holidays Act 2003 (with Mondayisation) and the Te Kāhui o Matariki Public Holiday Act 2022 dates. Regional anniversary days and TDS closure days are added through Quality › Settings. |

## Tables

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
- [quality.Risks](../data-dictionary/quality.md#qualityrisks)
- [quality.Sequences](../data-dictionary/quality.md#qualitysequences)
- [quality.Settings](../data-dictionary/quality.md#qualitysettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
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
| PUT `/api/quality/policies/{id:guid}` | QualityManage | QualityModule.Id | QualityService.SavePolicyAsync |
| POST `/api/quality/policies/{id:guid}/acknowledge` | QualityReport | QualityModule.Id | QualityService.AcknowledgeAsync |
| GET `/api/quality/policies/{id:guid}/acknowledgements` | QualityManage | QualityModule.Id | QualityService.AcknowledgementsAsync |
| GET `/api/quality/risks` | QualityAny | QualityModule.Id | QualityService.RisksAsync |
| POST `/api/quality/risks` | QualityManage | QualityModule.Id | QualityService.SaveRiskAsync |
| PUT `/api/quality/risks/{id:guid}` | QualityManage | QualityModule.Id | QualityService.SaveRiskAsync |
| GET `/api/quality/settings` | QualityManage | QualityModule.Id | QualityService.SettingsAsync |
| PUT `/api/quality/settings` | QualityManage | QualityModule.Id | QualityService.SaveSettingsAsync |
| GET `/api/quality/summary` | QualityAny | QualityModule.Id | QualityService.ComplaintsAsync, IndicatorService.ListAsync, IndicatorService.SeriesAsync |
