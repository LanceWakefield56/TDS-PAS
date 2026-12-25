# BrightPAS.Modules.Equity

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Funding eligibility and non-resident billing module. Checks whether a patient is eligible for publicly funded care (NZ Eligibility Direction categories), keeps the evidence and expiry, and runs billing for tourists and non-residents: travel insurer, guarantee of payment, deposits. The Māori and Pacific health equity module. Whānau contacts and their roles, iwi affiliation, ethnicity recorded to HISO 10001 with a data quality check, and equity reports by prioritised ethnicity. The Australian private billing module. Prescribed List (prostheses) items used in theatre with benefits, health fund claims on HICAPS or Tyro terminals (results imported from file), and PBS dispensing with co-payments and the safety net. The Ward audits module. Hand hygiene (5 moments), chart and ward environment audits done on a tablet, with scores by ward and month, actions to follow up, and a hand hygiene export. The Visitor sign-in module. Visitors sign in and out at the desk, with visiting hours, limits per patient and per ward, stricter limits during an outbreak, health screening questions and a visitor list for contact tracing. The Staff health module. Occupational health: staff vaccinations and immunity with due dates, needlestick and blood or body fluid exposures with follow-up blood tests, and mask fit testing. Seen only by occupational health; staff see their own.

## [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs)

| Name | Kind | Note |
|---|---|---|
| EligibilityModule | class | The Funding eligibility and non-resident billing module. Checks whether a patient is eligible for publicly funded care (NZ Eligibility Direction categories), keeps the evidence and expiry, and runs billing for tourists and non-residents: travel insurer, guarantee of payment, deposits. |
| EquityModule | class | The Māori and Pacific health equity module. Whānau contacts and their roles, iwi affiliation, ethnicity recorded to HISO 10001 with a data quality check, and equity reports by prioritised ethnicity. |
| AuBillingModule | class | The Australian private billing module. Prescribed List (prostheses) items used in theatre with benefits, health fund claims on HICAPS or Tyro terminals (results imported from file), and PBS dispensing with co-payments and the safety net. |
| WardAuditsModule | class | The Ward audits module. Hand hygiene (5 moments), chart and ward environment audits done on a tablet, with scores by ward and month, actions to follow up, and a hand hygiene export. |
| VisitorsModule | class | The Visitor sign-in module. Visitors sign in and out at the desk, with visiting hours, limits per patient and per ward, stricter limits during an outbreak, health screening questions and a visitor list for contact tracing. |
| StaffHealthModule | class | The Staff health module. Occupational health: staff vaccinations and immunity with due dates, needlestick and blood or body fluid exposures with follow-up blood tests, and mask fit testing. Seen only by occupational health; staff see their own. |
| EligibilityBasis | enum | The NZ Health and Disability Services Eligibility Direction 2011 categories (plus the reciprocal and not-eligible cases). |
| EligibilityOutcome | enum | Choices for EligibilityCheck.Outcome. |
| NonResidentStatus | enum | Choices for NonResidentAccount.Status. |
| EligibilityCheck | class | A check of whether a patient can have publicly funded care. |
| NonResidentAccount | class | The account of a patient who must pay because they are not eligible for public funding. |
| EligCounter | class | The next reference number of the Funding eligibility and non-resident billing module (one row). |
| EligDbContext | class | Database tables of the Funding eligibility and non-resident billing module and how they are stored (keys, lengths, indexes). |
| WhanauRole | enum | Choices for WhanauContact.Role and WhanauEdit.Role. |
| WhanauContact | class | A whānau contact who supports the patient. |
| IwiAffiliation | class | An iwi, hapū or marae the patient belongs to, given by the patient. |
| EthnicityReview | class | When and how a patient's ethnicity was last confirmed with them (HISO 10001: the person identifies their own ethnicity). |
| EqDbContext | class | Database tables of the Māori and Pacific health equity module and how they are stored (keys, lengths, indexes). |
| FundTerminal | enum | Choices for TerminalClaim.Terminal and TerminalClaimEdit.Terminal. |
| TerminalStatus | enum | Choices for TerminalClaim.Status. |
| PlItem | class | An item on the Prescribed List of Medical Devices and Human Tissue Products (the old Prostheses List). |
| PlUse | class | A Prescribed List item (prosthesis) used for a patient, to be claimed from the health fund. |
| TerminalClaim | class | A claim sent through a health fund terminal at the desk, and its answer. |
| PbsDispense | class | An item dispensed under the Australian Pharmaceutical Benefits Scheme, with the price split. |
| AubSetting | class | One setting of the Australian private billing module: a name and its value. |
| AubCounter | class | The next reference number of the Australian private billing module (one row). |
| AubDbContext | class | Database tables of the Australian private billing module and how they are stored (keys, lengths, indexes). |
| AuditAnswer | enum | Choices for AuditResponse.Answer and ResponseEdit.Answer. |
| HhAction | enum | Choices for HhObservation.Action and ObservationEdit.Action. |
| HhRole | enum | Choices for HhObservation.Role and ObservationEdit.Role. |
| AuditRun | class | One ward audit done with a template. |
| AuditResponse | class | One answer in a ward audit. |
| HhObservation | class | One hand hygiene moment seen in an audit. |
| AuditAction | class | Something to fix after a ward audit. |
| WaCounter | class | The next reference number of the Ward audits module (one row). |
| WaDbContext | class | Database tables of the Ward audits module and how they are stored (keys, lengths, indexes). |
| VisitRule | class | Visiting hours and limits for a ward. |
| Visit | class | A visitor signed in to see a patient. |
| VisDbContext | class | Database tables of the Visitor sign-in module and how they are stored (keys, lengths, indexes). |
| Vaccine | enum | Choices for StaffVaccination.Vaccine and VaccinationEdit.Vaccine. |
| ExposureKind | enum | Choices for Exposure.Kind and ExposureEdit.Kind. |
| FitResult | enum | Choices for FitTest.Result and FitTestEdit.Result. |
| StaffVaccination | class | A vaccination, immunity or refusal of a staff member. |
| Exposure | class | A needlestick or other exposure of a staff member. |
| ExposureFollowUp | class | A blood test or other step after an exposure. |
| FitTest | class | A mask fit test of a staff member. |
| ShCounter | class | The next reference number of the Staff health module (one row). |
| ShDbContext | class | Database tables of the Staff health module and how they are stored (keys, lengths, indexes). |
| EqtDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| EligDbContextFactory | class | Lets the dotnet ef tool create EligDbContext when a migration is made. Not used when BrightPAS runs. |
| EqDbContextFactory | class | Lets the dotnet ef tool create EqDbContext when a migration is made. Not used when BrightPAS runs. |
| AubDbContextFactory | class | Lets the dotnet ef tool create AubDbContext when a migration is made. Not used when BrightPAS runs. |
| WaDbContextFactory | class | Lets the dotnet ef tool create WaDbContext when a migration is made. Not used when BrightPAS runs. |
| VisDbContextFactory | class | Lets the dotnet ef tool create VisDbContext when a migration is made. Not used when BrightPAS runs. |
| ShDbContextFactory | class | Lets the dotnet ef tool create ShDbContext when a migration is made. Not used when BrightPAS runs. |

## [EquityServices.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityServices.cs)

| Name | Kind | Note |
|---|---|---|
| Eq | class | Small helpers for this project: trimmed text, reference numbers and money. |
| EligibilityEdit | record | Request body for POST /api/eligibility/checks. |
| NonResidentEdit | record | Request body for POST /api/eligibility/accounts. |
| AccountStep | record | Request body for POST /api/eligibility/accounts/{id:guid}/step. |
| EligibilityService | class | Funding eligibility (0.82.0, ADR 0099). The rules follow the NZ Health and Disability Services Eligibility Direction 2011: who is eligible for publicly funded care, who gets only immediately necessary care under a reciprocal agreement, and who pays. BrightPAS suggests the outcome from the category and the evidence seen; staff decide. Accident injuries are covered by ACC whatever the person's residency. |
| WhanauEdit | record | Request body for POST /api/equity/whanau. |
| IwiEdit | record | Input to EquityService.SetIwiAsync. |
| EthnicityCheckResult | record | Returned by EquityService.CheckCode, and passed to EquityService.PatientEquity. |
| EquityService | class | Māori and Pacific health equity (0.82.0, ADR 0099): whānau contacts with their role in care, iwi affiliation, a HISO 10001 ethnicity quality check and prioritised ethnicity for equity reporting (Māori, Pacific, Asian, MELAA, Other, European). |
| EquityService.PatientEquity | record | Returned by EquityService.ForPatientAsync. |
| EquityService.QualityRow | record | Input to EquityService.QualitySummary. |
| EquityService.QualitySummary | record | Returned by EquityService.QualityAsync. |
| PlItemEdit | record | Request body for POST /api/aubilling/items. |
| PlUseEdit | record | Request body for POST /api/aubilling/uses. |
| TerminalClaimEdit | record | Request body for POST /api/aubilling/claims. |
| TerminalAnswer | record | Request body for POST /api/aubilling/claims/{id:guid}/answer. |
| PbsEdit | record | Request body for POST /api/aubilling/pbs. |
| AuBillingService | class | Australian private billing (0.82.0, ADR 0099). Prescribed List items used in theatre with their benefit; health fund claims on HICAPS or Tyro terminals – the terminal's answer is typed in or imported from the terminal's export file (BrightPAS does not drive the terminal); and PBS dispensing with the patient co-payment (amounts are settings – check them each 1 January). |
| AuBillingService.SafetyNetTally | record | Returned by AuBillingService.TallyAsync. |
| AuditQuestion | record | Part of AuditTemplate.Questions. |
| AuditTemplate | record | Returned by AuditCatalogue.Find. |
| ResponseEdit | record | Input to WardAuditService.FinishAsync. |
| ObservationEdit | record | Input to WardAuditService.FinishAsync. |
| ActionEdit | record | Input to WardAuditService.FinishAsync. |
| AuditCatalogue | class | Ward audits (0.82.0, ADR 0099): the built-in audit forms and their scoring. |
| WardAuditService | class | Hand hygiene and ward audits: starts them, records answers, scores them and follows up actions. |
| WardAuditService.RunDetail | record | Returned by WardAuditService.DetailAsync. |
| WardAuditService.SummaryRow | record | Returned by WardAuditService.SummaryAsync. |
| VisitRuleEdit | record | Request body for PUT /api/visitors/rules. |
| SignInEdit | record | Request body for POST /api/visitors/visits. |
| IActiveOutbreaks | interface | Wards in an active outbreak (from infection control, when that module is licensed). |
| NoOutbreaks | class | Used when infection control is not installed: no ward has an outbreak. |
| VisitorService | class | Visitor sign-in (0.82.0, ADR 0099). Each ward has visiting hours, a limit per patient and per ward, and a stricter per-patient limit during an outbreak (switched on by hand or by an open outbreak in infection control that names the ward). Visitors who are unwell or a close contact are refused. A visit outside hours or over the limit needs a reason (for example end of life), recorded with who allowed it. |
| VisitorService.WardState | record | Returned by VisitorService.WardsAsync. |
| VaccinationEdit | record | Request body for POST /api/staffhealth/vaccinations. |
| ExposureEdit | record | Request body for POST /api/staffhealth/exposures. |
| FitTestEdit | record | Request body for POST /api/staffhealth/fittests. |
| DueItem | record | Returned by StaffHealthService.DueAsync, and passed to StaffHealthService.StaffRecord. |
| StaffHealthService | class | Staff health (0.82.0, ADR 0099): occupational health records kept apart from patient records and from managers. Vaccinations and immunity (flu due again after 12 months), blood and body fluid exposures with follow-up blood tests (baseline, 6 weeks, 3 months, and 6 months when the source is unknown), and mask fit tests (due again after 12 months, or straight away after a fail). Staff can see their own. |
| StaffHealthService.StaffRecord | record | Returned by StaffHealthService.RecordAsync. |
| StaffHealthService.StaffRow | record | Returned by StaffHealthService.StaffAsync. |

## Tables

- [aub.Counter](../data-dictionary/aub.md#aubcounter)
- [aub.PbsDispenses](../data-dictionary/aub.md#aubpbsdispenses)
- [aub.PlItems](../data-dictionary/aub.md#aubplitems)
- [aub.PlUses](../data-dictionary/aub.md#aubpluses)
- [aub.Settings](../data-dictionary/aub.md#aubsettings)
- [aub.TerminalClaims](../data-dictionary/aub.md#aubterminalclaims)
- [elig.Accounts](../data-dictionary/elig.md#eligaccounts)
- [elig.Checks](../data-dictionary/elig.md#eligchecks)
- [elig.Counter](../data-dictionary/elig.md#eligcounter)
- [eq.EthnicityReviews](../data-dictionary/eq.md#eqethnicityreviews)
- [eq.Iwi](../data-dictionary/eq.md#eqiwi)
- [eq.Whanau](../data-dictionary/eq.md#eqwhanau)
- [sh.Counter](../data-dictionary/sh.md#shcounter)
- [sh.ExposureFollowUps](../data-dictionary/sh.md#shexposurefollowups)
- [sh.Exposures](../data-dictionary/sh.md#shexposures)
- [sh.FitTests](../data-dictionary/sh.md#shfittests)
- [sh.Vaccinations](../data-dictionary/sh.md#shvaccinations)
- [vis.Rules](../data-dictionary/vis.md#visrules)
- [vis.Visits](../data-dictionary/vis.md#visvisits)
- [wa.Actions](../data-dictionary/wa.md#waactions)
- [wa.Counter](../data-dictionary/wa.md#wacounter)
- [wa.HandHygiene](../data-dictionary/wa.md#wahandhygiene)
- [wa.Responses](../data-dictionary/wa.md#waresponses)
- [wa.Runs](../data-dictionary/wa.md#waruns)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/aubilling/claims` | AubAny | AuBillingModule.Id | AuBillingService.ClaimsAsync |
| POST `/api/aubilling/claims` | AubClaim | AuBillingModule.Id | AuBillingService.NewClaimAsync |
| POST `/api/aubilling/claims/import` | AubManage | AuBillingModule.Id | AuBillingService.ImportAnswersAsync |
| POST `/api/aubilling/claims/{id:guid}/answer` | AubClaim | AuBillingModule.Id | AuBillingService.AnswerAsync |
| POST `/api/aubilling/claims/{id:guid}/cancel` | AubClaim | AuBillingModule.Id | AuBillingService.CancelClaimAsync |
| GET `/api/aubilling/items` | AubAny | AuBillingModule.Id | AuBillingService.ItemsAsync |
| POST `/api/aubilling/items` | AubManage | AuBillingModule.Id | AuBillingService.AddItemAsync |
| POST `/api/aubilling/items/import` | AubManage | AuBillingModule.Id | AuBillingService.ImportItemsAsync |
| GET `/api/aubilling/pbs` | AubAny | AuBillingModule.Id | AuBillingService.DispensesAsync |
| POST `/api/aubilling/pbs` | AubPbs | AuBillingModule.Id | AuBillingService.DispenseAsync |
| GET `/api/aubilling/pbs/tally` | AubAny | AuBillingModule.Id | AuBillingService.TallyAsync |
| GET `/api/aubilling/settings` | AubAny | AuBillingModule.Id | AuBillingService.SettingsAsync |
| PUT `/api/aubilling/settings` | AubManage | AuBillingModule.Id | AuBillingService.SaveSettingsAsync |
| GET `/api/aubilling/uses` | AubAny | AuBillingModule.Id | AuBillingService.UsesAsync |
| POST `/api/aubilling/uses` | AubRecord | AuBillingModule.Id | AuBillingService.RecordUseAsync |
| GET `/api/eligibility/accounts` | EligAny | EligibilityModule.Id | EligibilityService.AccountsAsync |
| POST `/api/eligibility/accounts` | EligManage | EligibilityModule.Id | EligibilityService.OpenAccountAsync |
| POST `/api/eligibility/accounts/{id:guid}/step` | EligManage | EligibilityModule.Id | EligibilityService.StepAsync |
| POST `/api/eligibility/checks` | EligCheck | EligibilityModule.Id | EligibilityService.CheckAsync |
| GET `/api/eligibility/expiring` | EligAny | EligibilityModule.Id | EligibilityService.ExpiringAsync |
| GET `/api/eligibility/patients/{id:guid}` | EligAny | EligibilityModule.Id | EligibilityService.CurrentAsync, EligibilityService.HistoryAsync, EligibilityService.AccountsAsync |
| GET `/api/equity/patients/{id:guid}` | EqAny | EquityModule.Id | EquityService.ForPatientAsync |
| PUT `/api/equity/patients/{id:guid}/iwi` | EqEdit | EquityModule.Id | EquityService.SetIwiAsync |
| POST `/api/equity/patients/{id:guid}/review` | EqEdit | EquityModule.Id | EquityService.ReviewEthnicityAsync |
| GET `/api/equity/quality` | EqReport | EquityModule.Id | EquityService.QualityAsync |
| POST `/api/equity/whanau` | EqEdit | EquityModule.Id | EquityService.AddWhanauAsync |
| POST `/api/equity/whanau/{id:guid}/remove` | EqEdit | EquityModule.Id | EquityService.RemoveWhanauAsync |
| GET `/api/staffhealth/due` | ShManage | StaffHealthModule.Id | StaffHealthService.DueAsync |
| POST `/api/staffhealth/exposures` | ShManage | StaffHealthModule.Id | StaffHealthService.ReportExposureAsync |
| POST `/api/staffhealth/exposures/{id:guid}/close` | ShManage | StaffHealthModule.Id | StaffHealthService.CloseExposureAsync |
| POST `/api/staffhealth/fittests` | ShManage | StaffHealthModule.Id | StaffHealthService.AddFitTestAsync |
| POST `/api/staffhealth/followups/{id:guid}/done` | ShManage | StaffHealthModule.Id | StaffHealthService.FollowUpDoneAsync |
| GET `/api/staffhealth/me` | ShAny | StaffHealthModule.Id | StaffHealthService.RecordAsync |
| POST `/api/staffhealth/me/exposure` | ShAny | StaffHealthModule.Id | StaffHealthService.ReportExposureAsync |
| GET `/api/staffhealth/staff` | ShManage | StaffHealthModule.Id | StaffHealthService.StaffAsync |
| GET `/api/staffhealth/staff/{key}` | ShManage | StaffHealthModule.Id | StaffHealthService.RecordAsync |
| POST `/api/staffhealth/vaccinations` | ShManage | StaffHealthModule.Id | StaffHealthService.AddVaccinationAsync |
| GET `/api/visitors/current` | VisAny | VisitorsModule.Id | VisitorService.CurrentAsync |
| PUT `/api/visitors/rules` | VisManage | VisitorsModule.Id | VisitorService.SaveRuleAsync |
| POST `/api/visitors/trace` | VisManage | VisitorsModule.Id | VisitorService.TraceAsync, SecureExportService.ExportAsync |
| POST `/api/visitors/visits` | VisDesk | VisitorsModule.Id | VisitorService.SignInAsync |
| POST `/api/visitors/visits/{id:guid}/out` | VisDesk | VisitorsModule.Id | VisitorService.SignOutAsync |
| GET `/api/visitors/wards` | VisAny | VisitorsModule.Id | VisitorService.WardsAsync |
| GET `/api/wardaudits/actions` | WaManage | WardAuditsModule.Id | WardAuditService.OpenActionsAsync |
| POST `/api/wardaudits/actions/{id:guid}/done` | WaManage | WardAuditsModule.Id | WardAuditService.DoneActionAsync |
| POST `/api/wardaudits/export/handhygiene` | WaManage | WardAuditsModule.Id | WardAuditService.HandHygieneCsvAsync, SecureExportService.ExportAsync |
| GET `/api/wardaudits/runs` | WaAny | WardAuditsModule.Id | WardAuditService.RunsAsync |
| POST `/api/wardaudits/runs` | WaAudit | WardAuditsModule.Id | WardAuditService.StartAsync |
| GET `/api/wardaudits/runs/{id:guid}` | WaAny | WardAuditsModule.Id | WardAuditService.DetailAsync |
| POST `/api/wardaudits/runs/{id:guid}/finish` | WaAudit | WardAuditsModule.Id | WardAuditService.DetailAsync, WardAuditService.FinishAsync |
| GET `/api/wardaudits/summary` | WaManage | WardAuditsModule.Id | WardAuditService.SummaryAsync |
