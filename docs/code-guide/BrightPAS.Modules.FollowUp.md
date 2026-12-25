# BrightPAS.Modules.FollowUp

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Post-operative follow-up and SSI surveillance module. Follow-up plans and calendar, call scripts, patient check-ins with alerts, escalations, SSI surveillance (CDC/HQSC), GP letters, rates and export.

## [FollowUpModel.cs](../../src/Modules/BrightPAS.Modules.FollowUp/FollowUpModel.cs)

| Name | Kind | Note |
|---|---|---|
| FollowUpModule | class | The Post-operative follow-up and SSI surveillance module. Follow-up plans and calendar, call scripts, patient check-ins with alerts, escalations, SSI surveillance (CDC/HQSC), GP letters, rates and export. |
| ContactKind | enum | What a contact is for. SSI checks run at day 30 (day 90 with an implant). |
| ContactMethod | enum | How the contact is made. PatientForm sends the check-in link (SMS/email); the answers come back on their own. |
| ContactStatus | enum | Choices for Contact.Status and RecordContact.Outcome. |
| Escalation | enum | Escalation after a contact – tracked until closed. |
| SsiSource | enum | Choices for SsiCase.Source and SsiOpen.Source. |
| SsiClass | enum | CDC/HQSC classification. Suspected until the infection prevention lead confirms it. |
| Plan | class | A follow-up plan for procedures matching any of the words (blank = default plan). Versioned by editing in place with an audit trail. |
| PlanStep | class | One contact in a follow-up plan: how many days after surgery, and how. |
| Contact | class | One planned contact with a patient after discharge. |
| SsiCase | class | An SSI surveillance record, linked to the operation, with the risk factors at the time. |
| ContactAnswer | class | One answer to the follow-up script (one row per question – no lists in a column). |
| SsiRiskFactor | class | A risk factor of the operation kept with the SSI record at the time it was opened. |
| FollowUpSettings | class | Settings for post-op follow-up (one row). |
| FollowUpDbContext | class | Database tables of the Post-operative follow-up and SSI surveillance module and how they are stored (keys, lengths, indexes). |
| FollowUpDbContextFactory | class | Lets the dotnet ef tool create FollowUpDbContext when a migration is made. Not used when BrightPAS runs. |

## [FollowUpScript.cs](../../src/Modules/BrightPAS.Modules.FollowUp/FollowUpScript.cs)

| Name | Kind | Note |
|---|---|---|
| Question | record | A question in the call script or the patient check-in. Type: yesno, scale (0–10), choice, text. |
| FollowUpScript | class | The follow-up script, the warning rules and the wound assessment (pure – change here only, with a test). Warning rules decide whether a patient's own answer alerts the duty nurse; the wound assessment decides whether to suggest an SSI surveillance record. Clinical wording to be approved by TDS. |

## [FollowUpService.cs](../../src/Modules/BrightPAS.Modules.FollowUp/FollowUpService.cs)

| Name | Kind | Note |
|---|---|---|
| OperationFacts | record | What BrightPAS knows about the operation, supplied by the clinical record, stock (implants) and triage. Implemented in the web app. |
| IOperationFacts | interface | What follow-up needs to know about an operation (implants, wound class, ASA) from other modules. |
| StepEdit | record | Part of PlanEdit.Steps. |
| PlanEdit | record | Request body for POST /api/followup/plans and PUT /api/followup/plans/{id:guid}. |
| RecordContact | record | Request body for POST /api/followup/contacts/{id:guid}/record. |
| ContactRow | record | Returned by FollowUpService.WorklistAsync. |
| PublicCheckIn | record | Returned by FollowUpService.PublicInfoAsync. |
| FollowUpService | class | Post-operative follow-up (spec 7.26, ADR 0037): plans → contacts at discharge (NZ working days, DST-safe dates), call script, patient check-in links, warning rules that alert the duty nurse, escalations tracked to closure, worklists and calendar. |
| FollowUpService.FollowUpReport | record | Returned by FollowUpService.ReportAsync. |
| FollowUpService.SsiRate | record | Part of FollowUpReport.Rates. |

## [SsiService.cs](../../src/Modules/BrightPAS.Modules.FollowUp/SsiService.cs)

| Name | Kind | Note |
|---|---|---|
| SsiOpen | record | Request body for POST /api/followup/ssi. |
| SsiService | class | SSI surveillance (spec 7.26.3, CDC/HQSC): suspected → confirmed superficial / deep / organ-space (or not an SSI) by the infection prevention lead, with the operation's risk factors kept at the time; confirmed SSIs can raise a Quality incident; CSV export for HQSC/private hospital reporting. |

## Tables

- [followup.ContactAnswers](../data-dictionary/followup.md#followupcontactanswers)
- [followup.Contacts](../data-dictionary/followup.md#followupcontacts)
- [followup.PlanSteps](../data-dictionary/followup.md#followupplansteps)
- [followup.Plans](../data-dictionary/followup.md#followupplans)
- [followup.Settings](../data-dictionary/followup.md#followupsettings)
- [followup.SsiCases](../data-dictionary/followup.md#followupssicases)
- [followup.SsiRiskFactors](../data-dictionary/followup.md#followupssiriskfactors)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/c/{token}/` | public | FollowUpModule.Id | FollowUpService.PublicInfoAsync |
| POST `/api/c/{token}/open` | public | FollowUpModule.Id | FollowUpService.VerifyAsync, FollowUpService.PublicInfoAsync |
| POST `/api/c/{token}/submit` | public | FollowUpModule.Id | FollowUpService.SubmitAsync |
| GET `/api/followup/contacts/{id:guid}` | FollowUpAny | FollowUpModule.Id | FollowUpService.GetAsync, FollowUpService.WorklistAsync, SsiService.ListAsync |
| POST `/api/followup/contacts/{id:guid}/assign` | FollowUpRecord | FollowUpModule.Id | FollowUpService.AssignAsync |
| POST `/api/followup/contacts/{id:guid}/cancel` | FollowUpRecord | FollowUpModule.Id | FollowUpService.CancelAsync |
| POST `/api/followup/contacts/{id:guid}/close-escalation` | FollowUpRecord | FollowUpModule.Id | FollowUpService.CloseEscalationAsync |
| POST `/api/followup/contacts/{id:guid}/incident` | FollowUpRecord | FollowUpModule.Id | FollowUpService.RaiseIncidentAsync |
| POST `/api/followup/contacts/{id:guid}/record` | FollowUpRecord | FollowUpModule.Id | FollowUpService.RecordAsync |
| POST `/api/followup/contacts/{id:guid}/reschedule` | FollowUpRecord | FollowUpModule.Id | FollowUpService.RescheduleAsync |
| POST `/api/followup/contacts/{id:guid}/send-link` | FollowUpRecord | FollowUpModule.Id | FollowUpService.SendLinkNowAsync |
| GET `/api/followup/plans` | FollowUpAny | FollowUpModule.Id | FollowUpService.PlansAsync |
| POST `/api/followup/plans` | FollowUpPlans | FollowUpModule.Id | FollowUpService.SavePlanAsync |
| POST `/api/followup/plans/examples` | FollowUpPlans | FollowUpModule.Id | FollowUpService.SeedExamplesAsync |
| PUT `/api/followup/plans/{id:guid}` | FollowUpPlans | FollowUpModule.Id | FollowUpService.SavePlanAsync |
| GET `/api/followup/report` | FollowUpReport | FollowUpModule.Id | FollowUpService.ReportAsync |
| GET `/api/followup/settings` | FollowUpAny | FollowUpModule.Id | FollowUpService.SettingsAsync |
| PUT `/api/followup/settings` | FollowUpPlans | FollowUpModule.Id | FollowUpService.SaveSettingsAsync |
| GET `/api/followup/ssi` | FollowUpAny | FollowUpModule.Id | SsiService.ListAsync |
| POST `/api/followup/ssi` | FollowUpRecord | FollowUpModule.Id | SsiService.OpenAsync |
| POST `/api/followup/ssi/export` | FollowUpReport | FollowUpModule.Id | SsiService.ExportCsvAsync, SecureExportService.ExportAsync |
| GET `/api/followup/ssi/{id:guid}` | FollowUpAny | FollowUpModule.Id | SsiService.GetAsync |
| POST `/api/followup/ssi/{id:guid}/confirm` | FollowUpSsi | FollowUpModule.Id | SsiService.ConfirmAsync |
| POST `/api/followup/ssi/{id:guid}/incident` | FollowUpSsi | FollowUpModule.Id | SsiService.RaiseIncidentAsync |
| GET `/api/followup/worklist` | FollowUpAny | FollowUpModule.Id | FollowUpService.WorklistAsync |
