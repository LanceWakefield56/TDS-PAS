# BrightPAS.Modules.Nursing

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Nursing workforce and ward care (0.39.0, ADR 0055). For the nurse in charge of a day-surgery unit: how many nurses each part of the day needs (worked out from the theatre lists) against who is rostered and their current skills; a shift handover sheet; nursing pathways per procedure with variances; patient food and drink orders and the kitchen sheet; expected discharge times, discharge delays and day capacity; staff training, competencies and confidential staff health; and equipment lent to patients. BrightPAS suggests numbers; the nurse in charge decides.

## [CareTeamModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/CareTeamModel.cs)

| Name | Kind | Note |
|---|---|---|
| CareDiscipline | enum | Choices for CareService.Discipline and CareServiceInput.Discipline. |
| CarePriority | enum | Choices for CareReferral.Priority and ReferralInput.Priority. |
| CareReferralStatus | enum | Choices for CareReferral.Status. |
| CareService | class | A service patients are referred to: physiotherapy, occupational therapy, dietitian, social work (allied health); stoma, wound care, pain, diabetes, infection prevention (specialist nurses). SiteId blank = every campus. |
| CareReferral | class | A patient referred to a service (optionally for one episode). Waiting → being seen → closed (or declined with a reason). |
| CareIntervention | class | One contact (intervention): who, what, how long, consumables used, or why it could not be done. A group session has no single patient. |

## [CareTeamService.cs](../../src/Modules/BrightPAS.Modules.Nursing/CareTeamService.cs)

| Name | Kind | Note |
|---|---|---|
| CareServiceInput | record | Request body for POST /api/nursing/care/services. |
| ReferralInput | record | Request body for POST /api/nursing/care/referrals. |
| InterventionInput | record | Request body for POST /api/nursing/care/contacts. |
| ReferralRow | record | Returned by CareTeamService.WorklistAsync, CareTeamService.PatientAsync and others. |
| InterventionRow | record | Returned by CareTeamService.PatientAsync, CareTeamService.ContactsAsync and others. |
| WorkloadLine | record | Returned by CareTeamService.Line. |
| WorkloadReport | record | Returned by CareTeamService.WorkloadAsync. |
| CareTeamService | class | Allied health and specialist nurse registers (0.39.0, ADR 0055). One engine for both: services (physiotherapy, dietitian, stoma nurse…), referrals with priority and waiting time, contacts (interventions) with time, activity, consumables and cost or why not done, group sessions, and workload reports by service, clinician and activity for workforce planning. Services can belong to one campus or all of them. |

## [LoanService.cs](../../src/Modules/BrightPAS.Modules.Nursing/LoanService.cs)

| Name | Kind | Note |
|---|---|---|
| LoanItemInput | record | Request body for POST /api/nursing/loan-items. |
| LendInput | record | Request body for POST /api/nursing/loans. |
| ReturnInput | record | Request body for POST /api/nursing/loans/{id:guid}/return. |
| LoanItemRow | record | Returned by LoanService.ItemsAsync. |
| LoanRow | record | Returned by LoanService.LoansAsync. |
| LoanService | class | Equipment lent to patients (0.39.0): crutches, cold therapy units, slings, shower stools… Lend to a patient (and episode) with a due-back date, take back with its condition, withdraw from use with a reason. Lists: on loan (overdue first), available, a patient's history and withdrawn items. |

## [NursingModel.cs](../../src/Modules/BrightPAS.Modules.Nursing/NursingModel.cs)

| Name | Kind | Note |
|---|---|---|
| NursingModule | class | Nursing workforce and ward care (0.39.0, ADR 0055). For the nurse in charge of a day-surgery unit: how many nurses each part of the day needs (worked out from the theatre lists) against who is rostered and their current skills; a shift handover sheet; nursing pathways per procedure with variances; patient food and drink orders and the kitchen sheet; expected discharge times, discharge delays and day capacity; staff training, competencies and confidential staff health; and equipment lent to patients. BrightPAS suggests numbers; the nurse in charge decides. |
| NursingSettings | class | Staffing rules and ward settings (one row). Defaults suit a small NZ day-surgery unit; TDS sets its own. |
| HandoverArea | enum | Choices for HandoverNote.Area and HandoverInput.Area. |
| HandoverPriority | enum | Choices for HandoverNote.Priority and HandoverInput.Priority. |
| HandoverNote | class | One handover entry in ISBAR form. Patient entries belong to a patient (and usually the day's booking); shift entries (no patient) are for the whole unit. "Ongoing" entries show on every later sheet until ended. Entries are never edited or deleted – a correction is a new entry. |
| DietOrder | class | Food and drink after the procedure, for the kitchen sheet. Allergies come from the patient's alerts, never typed here. |
| DischargePlan | class | Expected discharge time set by the nurse (otherwise worked out from the list) and, if late, why. |
| PathwayPhase | enum | Choices for PathwayStep.Phase and StepInput.Phase. |
| TemplateStatus | enum | Choices for PathwayTemplate.Status. |
| PatientPathwayStatus | enum | Choices for PatientPathway.Status. |
| StepOutcome | enum | Choices for PathwayEntry.Outcome and MarkInput.Outcome. |
| PathwayTemplate | class | A nursing pathway (care plan) for a procedure or group of procedures. Only drafts can be changed; approving retires the previous version. |
| PathwayStep | class | One step of a care pathway template. |
| PatientPathway | class | A pathway in use for one patient's episode (booking). Keeps the template version it started on. |
| PathwayEntry | class | One mark against a step (or an added action when StepId is empty). Append-only: the latest mark for a step counts. |
| StaffItemCategory | enum | Choices for StaffItemType.Category and ItemTypeInput.Category. |
| StaffItemType | class | A kind of staff record kept: APC, BLS, ALS, sedation competency, annual review… RequiredFor lists the roster roles that must hold it. |
| StaffItem | class | A record that a staff member achieved or holds an item (certificate number, course, review…). |
| StaffHealthKind | enum | Choices for StaffHealthEntry.Kind and HealthInput.Kind. |
| StaffHealthEntry | class | Confidential staff health record (separate permission; every read is audited). |
| LoanItemStatus | enum | Choices for LoanItem.Status. |
| LoanItem | class | Equipment TDS lends to patients to take home (crutches, cold therapy unit, sling, shower chair…). |
| PatientLoan | class | An item lent to a patient to take home. |
| NursingDbContext | class | Database tables of the Nursing workforce and ward care module and how they are stored (keys, lengths, indexes). |
| NursingDbContextFactory | class | Lets the dotnet ef tool create NursingDbContext when a migration is made. Not used when BrightPAS runs. |

## [PathwayService.cs](../../src/Modules/BrightPAS.Modules.Nursing/PathwayService.cs)

| Name | Kind | Note |
|---|---|---|
| StepInput | record | Part of TemplateInput.Steps. |
| TemplateInput | record | Request body for POST /api/nursing/pathway-templates and PUT /api/nursing/pathway-templates/{id:guid}. |
| TemplateRow | record | Returned by PathwayService.TemplatesAsync and PathwayService.SuggestAsync, and passed to PathwayService.Score. |
| StartInput | record | Request body for POST /api/nursing/pathways. |
| MarkInput | record | Request body for POST /api/nursing/pathways/{id:guid}/mark. |
| StepState | record | Part of PathwayView.Steps. |
| PathwayView | record | Returned by PathwayService.ForBookingAsync, PathwayService.PathwayAsync and others. |
| PatientCopy | record | Returned by PathwayService.PatientCopyAsync. |
| VarianceRow | record | Part of VarianceReport.ByCause. |
| StepVariance | record | Part of VarianceReport.BySteps. |
| UnmarkedRow | record | Part of VarianceReport.Unmarked. |
| VarianceReport | record | Returned by PathwayService.VarianceAsync. |
| PathwayService | class | Nursing pathways (care plans) per procedure (0.39.0): versioned templates (only drafts change; approving retires the old version), a pathway started for a patient's episode, each step marked done / not done (with a variance cause) / not applicable by the nurse, actions added, a patient copy in plain words, and the variance report with steps left unmarked after discharge. |

## [StaffRecordsService.cs](../../src/Modules/BrightPAS.Modules.Nursing/StaffRecordsService.cs)

| Name | Kind | Note |
|---|---|---|
| StaffStatus | record | Returned by StaffRecordsService.StatusForAsync. |
| ItemTypeInput | record | Request body for POST /api/nursing/staff-types. |
| StaffItemInput | record | Request body for POST /api/nursing/staff-items. |
| StaffItemRow | record | Returned by StaffRecordsService.ItemsAsync. |
| DueRow | record | One required item for one person: Current, DueSoon, Overdue or Missing. |
| HealthInput | record | Request body for POST /api/nursing/staff-health. |
| HealthRow | record | Returned by StaffRecordsService.HealthAsync. |
| SkillOnShift | record | Returned by StaffRecordsService.SkillOnShiftAsync. |
| SickRow | record | Returned by StaffRecordsService.SickLeaveAsync. |
| HoursRow | record | Returned by StaffRecordsService.HoursAsync. |
| StaffRecordsService | class | Staff training, competencies and confidential staff health (0.39.0): APC, indemnity, BLS/ALS, sedation and recovery competencies, in-service training and annual reviews, with what is due or overdue for each roster role; who on a shift holds a skill; sick-leave patterns and rostered against contracted hours. Staff health (immunisations, injuries, exposures, return-to-work) needs its own permission and every read is audited. |
| StaffRecordsService.StaffOption | record | Returned by StaffRecordsService.StaffAsync. |

## [StaffingService.cs](../../src/Modules/BrightPAS.Modules.Nursing/StaffingService.cs)

| Name | Kind | Note |
|---|---|---|
| PatientPlan | record | One patient's day worked out from the theatre list (or the actual theatre times once entered). |
| StaffingSlot | record | Half an hour of the day: nurses the workload needs against who is rostered. |
| RosteredPerson | record | Part of StaffingDay.Staff. |
| StaffingDay | record | Returned by StaffingService.DayAsync. |
| SettingsInput | record | Request body for PUT /api/nursing/settings. |
| StaffingService | class | Nurse staffing per list (0.39.0): works out, for every half hour of a day, how many nurses the theatre lists need – theatre rooms, first-stage recovery and the ward (admission and second stage) – using TDS's own ratios and times, then compares that with the roster (people on approved leave are left out) and checks the skills and current certificates of the people rostered. It only advises; the nurse in charge decides. |

## [WardService.cs](../../src/Modules/BrightPAS.Modules.Nursing/WardService.cs)

| Name | Kind | Note |
|---|---|---|
| HandoverInput | record | Request body for POST /api/nursing/handover. |
| HandoverRow | record | Returned by WardService.Row and WardService.PatientHandoverAsync. |
| SheetPatient | record | Part of HandoverSheet.Patients. |
| HandoverSheet | record | Returned by WardService.SheetAsync. |
| DietInput | record | Request body for PUT /api/nursing/diet. |
| KitchenRow | record | Returned by WardService.KitchenAsync. |
| DischargeInput | record | Request body for PUT /api/nursing/discharge. |
| DayCapacity | record | Part of CapacityReport.Days. |
| ReasonCount | record | Input to CareTeamService.WorkloadReport. |
| SurgeonLate | record | Part of CapacityReport.BySurgeon. |
| StayByAnaesthetic | record | Part of CapacityReport.Stay. |
| CapacityReport | record | Returned by WardService.CapacityAsync. |
| WardService | class | The ward side of the day (0.39.0): ISBAR handover entries and the handover sheet, food and drink orders and the kitchen sheet, expected discharge times and delay reasons, and the day-capacity and discharge-delay report. |

## Tables

- [nursing.CareInterventions](../data-dictionary/nursing.md#nursingcareinterventions)
- [nursing.CareReferrals](../data-dictionary/nursing.md#nursingcarereferrals)
- [nursing.CareServices](../data-dictionary/nursing.md#nursingcareservices)
- [nursing.Diets](../data-dictionary/nursing.md#nursingdiets)
- [nursing.Discharges](../data-dictionary/nursing.md#nursingdischarges)
- [nursing.Entries](../data-dictionary/nursing.md#nursingentries)
- [nursing.Handover](../data-dictionary/nursing.md#nursinghandover)
- [nursing.ItemTypes](../data-dictionary/nursing.md#nursingitemtypes)
- [nursing.LoanItems](../data-dictionary/nursing.md#nursingloanitems)
- [nursing.Loans](../data-dictionary/nursing.md#nursingloans)
- [nursing.Pathways](../data-dictionary/nursing.md#nursingpathways)
- [nursing.Settings](../data-dictionary/nursing.md#nursingsettings)
- [nursing.StaffHealth](../data-dictionary/nursing.md#nursingstaffhealth)
- [nursing.StaffItems](../data-dictionary/nursing.md#nursingstaffitems)
- [nursing.Steps](../data-dictionary/nursing.md#nursingsteps)
- [nursing.Templates](../data-dictionary/nursing.md#nursingtemplates)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/nursing/bookings/{bookingId:guid}/pathways` | NursingAny | NursingModule.Id | PathwayService.ForBookingAsync |
| GET `/api/nursing/capacity` | NursingAny | NursingModule.Id | WardService.CapacityAsync |
| GET `/api/nursing/care/contacts` | NursingCareAny | NursingModule.Id | CareTeamService.ContactsAsync |
| POST `/api/nursing/care/contacts` | NursingCareTeam | NursingModule.Id | CareTeamService.RecordAsync |
| POST `/api/nursing/care/referrals` | NursingCareTeam | NursingModule.Id | CareTeamService.ReferAsync |
| POST `/api/nursing/care/referrals/{id:guid}/close` | NursingCareTeam | NursingModule.Id | CareTeamService.CloseAsync |
| POST `/api/nursing/care/referrals/{id:guid}/take` | NursingCareTeam | NursingModule.Id | CareTeamService.TakeAsync |
| GET `/api/nursing/care/services` | NursingCareAny | NursingModule.Id | CareTeamService.ServicesAsync |
| POST `/api/nursing/care/services` | NursingManage | NursingModule.Id | CareTeamService.SaveServiceAsync |
| GET `/api/nursing/care/worklist` | NursingCareAny | NursingModule.Id | CareTeamService.WorklistAsync |
| GET `/api/nursing/care/workload` | NursingCareAny | NursingModule.Id | CareTeamService.WorkloadAsync |
| GET `/api/nursing/day` | NursingWorkforce | NursingModule.Id | StaffingService.DayAsync |
| PUT `/api/nursing/diet` | NursingWrite | NursingModule.Id | WardService.SaveDietAsync |
| POST `/api/nursing/diet/{bookingId:guid}/served` | NursingWrite | NursingModule.Id | WardService.ServedAsync |
| PUT `/api/nursing/discharge` | NursingWrite | NursingModule.Id | WardService.SaveDischargeAsync |
| GET `/api/nursing/handover` | NursingAny | NursingModule.Id | WardService.SheetAsync |
| POST `/api/nursing/handover` | NursingWrite | NursingModule.Id | WardService.AddHandoverAsync |
| POST `/api/nursing/handover/{id:guid}/acknowledge` | NursingWrite | NursingModule.Id | WardService.AcknowledgeAsync |
| POST `/api/nursing/handover/{id:guid}/end` | NursingWrite | NursingModule.Id | WardService.EndOngoingAsync |
| GET `/api/nursing/hr/hours` | NursingStaffAny | NursingModule.Id | StaffRecordsService.HoursAsync |
| GET `/api/nursing/hr/sick` | NursingStaffAny | NursingModule.Id | StaffRecordsService.SickLeaveAsync |
| GET `/api/nursing/kitchen` | NursingAny | NursingModule.Id | WardService.KitchenAsync |
| GET `/api/nursing/loan-items` | NursingAny | NursingModule.Id | LoanService.ItemsAsync |
| POST `/api/nursing/loan-items` | NursingWrite | NursingModule.Id | LoanService.SaveItemAsync |
| POST `/api/nursing/loan-items/{id:guid}/restore` | NursingManage | NursingModule.Id | LoanService.RestoreAsync |
| POST `/api/nursing/loan-items/{id:guid}/withdraw` | NursingWrite | NursingModule.Id | LoanService.WithdrawAsync |
| GET `/api/nursing/loans` | NursingAny | NursingModule.Id | LoanService.LoansAsync |
| POST `/api/nursing/loans` | NursingWrite | NursingModule.Id | LoanService.LendAsync |
| POST `/api/nursing/loans/{id:guid}/return` | NursingWrite | NursingModule.Id | LoanService.ReturnAsync |
| GET `/api/nursing/meta` | NursingAnyUse | NursingModule.Id | StaffingService.SettingsAsync, StaffingService.SitesAsync |
| GET `/api/nursing/pathway-suggest` | NursingAny | NursingModule.Id | PathwayService.SuggestAsync |
| GET `/api/nursing/pathway-templates` | NursingAny | NursingModule.Id | PathwayService.TemplatesAsync |
| POST `/api/nursing/pathway-templates` | NursingManage | NursingModule.Id | PathwayService.CreateTemplateAsync |
| GET `/api/nursing/pathway-templates/{id:guid}` | NursingAny | NursingModule.Id | PathwayService.TemplateAsync |
| PUT `/api/nursing/pathway-templates/{id:guid}` | NursingManage | NursingModule.Id | PathwayService.UpdateDraftAsync |
| POST `/api/nursing/pathway-templates/{id:guid}/approve` | NursingManage | NursingModule.Id | PathwayService.ApproveAsync |
| POST `/api/nursing/pathway-templates/{id:guid}/new-version` | NursingManage | NursingModule.Id | PathwayService.NewVersionAsync |
| POST `/api/nursing/pathway-templates/{id:guid}/retire` | NursingManage | NursingModule.Id | PathwayService.RetireAsync |
| GET `/api/nursing/pathway-variance` | NursingAny | NursingModule.Id | PathwayService.VarianceAsync |
| POST `/api/nursing/pathways` | NursingWrite | NursingModule.Id | PathwayService.StartAsync |
| GET `/api/nursing/pathways/{id:guid}` | NursingAny | NursingModule.Id | PathwayService.PathwayAsync |
| POST `/api/nursing/pathways/{id:guid}/end` | NursingWrite | NursingModule.Id | PathwayService.EndAsync |
| POST `/api/nursing/pathways/{id:guid}/mark` | NursingWrite | NursingModule.Id | PathwayService.MarkAsync |
| GET `/api/nursing/pathways/{id:guid}/patient-copy` | NursingAny | NursingModule.Id | PathwayService.PatientCopyAsync |
| GET `/api/nursing/patients/{patientId:guid}/care` | NursingCareAny | NursingModule.Id | CareTeamService.PatientAsync |
| GET `/api/nursing/patients/{patientId:guid}/handover` | NursingAny | NursingModule.Id | WardService.PatientHandoverAsync |
| GET `/api/nursing/settings` | NursingManage | NursingModule.Id | StaffingService.SettingsAsync |
| PUT `/api/nursing/settings` | NursingManage | NursingModule.Id | StaffingService.SaveSettingsAsync |
| GET `/api/nursing/skills` | NursingWorkforce | NursingModule.Id | StaffRecordsService.SkillOnShiftAsync |
| GET `/api/nursing/staff` | NursingStaffAny | NursingModule.Id | StaffRecordsService.StaffAsync |
| GET `/api/nursing/staff-due` | NursingStaffAny | NursingModule.Id | StaffRecordsService.DueAsync |
| GET `/api/nursing/staff-health` | NursingStaffHealth | NursingModule.Id | StaffRecordsService.HealthAsync |
| POST `/api/nursing/staff-health` | NursingStaffHealth | NursingModule.Id | StaffRecordsService.AddHealthAsync |
| POST `/api/nursing/staff-health/{id:guid}/close` | NursingStaffHealth | NursingModule.Id | StaffRecordsService.CloseHealthAsync |
| GET `/api/nursing/staff-items` | NursingStaffAny | NursingModule.Id | StaffRecordsService.ItemsAsync |
| POST `/api/nursing/staff-items` | NursingStaffAny | NursingModule.Id | StaffRecordsService.AddItemAsync |
| DELETE `/api/nursing/staff-items/{id:guid}` | NursingStaffAny | NursingModule.Id | StaffRecordsService.RemoveItemAsync |
| GET `/api/nursing/staff-types` | NursingStaffAny | NursingModule.Id | StaffRecordsService.TypesAsync |
| POST `/api/nursing/staff-types` | NursingStaffAny | NursingModule.Id | StaffRecordsService.SaveTypeAsync |
