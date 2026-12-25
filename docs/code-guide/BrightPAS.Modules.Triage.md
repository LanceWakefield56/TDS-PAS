# BrightPAS.Modules.Triage

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Patient triage and day-surgery suitability (0.22.0, spec 7.25, ADR 0035). Builds a risk profile from the pre-admission questionnaire, staff findings, the patient record and lab results: scores (BMI, STOP-BANG, clinical frailty, VTE, cardiac risk, suggested ASA), medicine prompts and versioned, clinician-approved suitability rules, giving a suggested outcome that a nurse or anaesthetist signs off. Re-triage runs when new information arrives or the booking changes. BrightPAS suggests; a clinician always decides.

## [ReviewService.cs](../../src/Modules/BrightPAS.Modules.Triage/ReviewService.cs)

| Name | Kind | Note |
|---|---|---|
| ReviewEdit | record | Booking an anaesthetist review. StartsAt is NZ local time. |
| ReviewFinish | record | Request body for POST /api/triage/reviews/{id:guid}/finish. |
| ReviewRow | record | Returned by ReviewService.ListAsync. |
| ReviewService | class | Anaesthetist reviews (0.36.0, ADR 0049): when triage suggests an anaesthetist review, staff book a video, phone or in-person appointment with an anaesthetist before the day of surgery. Video reviews get a join link from the meeting link set in Triage settings. The anaesthetist records the outcome; signing off triage stays a separate clinical step. |

## [TriageModel.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageModel.cs)

| Name | Kind | Note |
|---|---|---|
| TriageModule | class | Patient triage and day-surgery suitability (0.22.0, spec 7.25, ADR 0035). Builds a risk profile from the pre-admission questionnaire, staff findings, the patient record and lab results: scores (BMI, STOP-BANG, clinical frailty, VTE, cardiac risk, suggested ASA), medicine prompts and versioned, clinician-approved suitability rules, giving a suggested outcome that a nurse or anaesthetist signs off. Re-triage runs when new information arrives or the booking changes. BrightPAS suggests; a clinician always decides. |
| TriageOutcome | enum | Ordered from least to most serious – the suggested outcome is the most serious one any rule gives. |
| AssessmentStatus | enum | Choices for Assessment.Status and WorkItem.Status. |
| TriageTrigger | enum | Choices for Assessment.Trigger and WorkItem.Trigger. |
| ReviewMode | enum | Choices for ReviewEdit.Mode, ReviewRow.Mode, Review.Mode. |
| ReviewStatus | enum | Choices for ReviewFinish.Status, ReviewRow.Status, Review.Status. |
| RuleSetStatus | enum | Choices for RuleSet.Status. |
| RuleOperator | enum | How a rule compares a fact: a number limit, a yes answer, or missing information. |
| Outcomes | class | The words shown for each triage outcome. |
| RuleSet | class | A versioned set of suitability rules and medicine prompts. Only an approved set is used for real patients. |
| SuitabilityRule | class | A rule that decides whether a patient suits day surgery. |
| MedicineRule | class | A medicine prompt: when the patient's medicines mention one of the words, show the hold/stop instruction. |
| Assessment | class | One triage of a patient for a planned procedure. Each re-triage is a new row; the earlier one is superseded. |
| Finding | class | One rule that matched in a triage assessment. |
| TriageSettings | class | Module settings (single row). |
| Review | class | An anaesthetist review (video, phone or in person) booked from a triage assessment (0.36.0). |
| TriageDbContext | class | Database tables of the Patient triage and suitability module and how they are stored (keys, lengths, indexes). |
| TriageDbContextFactory | class | Lets the dotnet ef tool create TriageDbContext when a migration is made. Not used when BrightPAS runs. |

## [TriageRulesService.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageRulesService.cs)

| Name | Kind | Note |
|---|---|---|
| RuleEdit | record | Part of RuleSetEdit.Rules. |
| MedicineEdit | record | Part of RuleSetEdit.Medicines. |
| RuleSetEdit | record | Request body for PUT /api/triage/rulesets/{id:guid}. |
| TriageRulesService | class | Versioned suitability rule sets. A draft can be edited; approving it (a clinician with rule-approval permission, with a note) makes it the one used for patients and retires the previous one. An approved set never changes – edits start a new draft copy. |

## [TriageScoring.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageScoring.cs)

| Name | Kind | Note |
|---|---|---|
| TriageFacts | class | Everything known about the patient for triage, as text facts keyed like the questionnaire (height_cm, weight_kg, heart …) plus age, sex, procedure details, staff findings (cfs, bp_sys, hb, creatinine, neck_cm, past_vte, heart_failure, cancer …) and lab values. Staff findings override the patient's answer for the same fact. |
| ScoreLine | record | Part of TriageResult.Scores. |
| FindingResult | record | Part of TriageResult.Findings. |
| TriageResult | class | Returned by TriageScoring.Calculate, and passed to TriageScoring.Add. |
| TriageScoring | class | The triage calculation: scores, suggested ASA, medicine prompts and suitability rules. Pure – no database or clock – so the same result comes out on screen, in re-triage and in the tests. Scores use only the information available and say so; nothing here decides for a clinician. |

## [TriageService.cs](../../src/Modules/BrightPAS.Modules.Triage/TriageService.cs)

| Name | Kind | Note |
|---|---|---|
| StaffInput | record | Input to TriageService.RunAsync. |
| SignOffRequest | record | Request body for POST /api/triage/assessments/{id:guid}/sign-off. |
| WorkItem | record | Returned by TriageService.WorklistAsync. |
| TriageService | class | Triage assessments: build facts, calculate, re-triage, sign off, worklists, the booking gate and the re-triage scan. |
| TriageService.Planned | record | Returned by TriageService.PlannedAsync, and passed to TriageService.FactsAsync. |
| TriageService.EwsReading | record | Returned by TriageService.LatestEwsAsync. |
| TriageService.OutcomeCount | record | How many assessments had one outcome, for the triage report. |
| ScoreView | record | Returned by TriageService.ScoresOf. |

## Tables

- [triage.Assessments](../data-dictionary/triage.md#triageassessments)
- [triage.Findings](../data-dictionary/triage.md#triagefindings)
- [triage.MedicineRules](../data-dictionary/triage.md#triagemedicinerules)
- [triage.Reviews](../data-dictionary/triage.md#triagereviews)
- [triage.RuleSets](../data-dictionary/triage.md#triagerulesets)
- [triage.Settings](../data-dictionary/triage.md#triagesettings)
- [triage.SuitabilityRules](../data-dictionary/triage.md#triagesuitabilityrules)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/triage/anaesthetists` | TriageAny | TriageModule.Id | ReviewService.AnaesthetistsAsync |
| GET `/api/triage/assessments/{id:guid}` | TriageAny | TriageModule.Id | TriageService.GetAsync |
| POST `/api/triage/assessments/{id:guid}/inputs` | TriageAssess | TriageModule.Id | TriageService.GetAsync, TriageService.RunAsync |
| POST `/api/triage/assessments/{id:guid}/sign-off` | TriageAssess | TriageModule.Id | TriageService.SignOffAsync |
| GET `/api/triage/bookings` | TriageAny | TriageModule.Id | TriageService.ForBookingsAsync |
| GET `/api/triage/patients/{patientId:guid}` | TriageAny | TriageModule.Id | TriageService.HistoryAsync |
| GET `/api/triage/report` | TriageAny | TriageModule.Id | TriageService.ReportAsync |
| GET `/api/triage/reviews` | TriageAny | TriageModule.Id | ReviewService.ListAsync |
| POST `/api/triage/reviews` | TriageAssess | TriageModule.Id | ReviewService.BookAsync |
| POST `/api/triage/reviews/{id:guid}/finish` | TriageAssess | TriageModule.Id | ReviewService.FinishAsync |
| GET `/api/triage/rulesets` | TriageAny | TriageModule.Id | TriageRulesService.ListAsync |
| POST `/api/triage/rulesets/example` | TriageRules | TriageModule.Id | TriageRulesService.SeedExampleAsync |
| DELETE `/api/triage/rulesets/{id:guid}` | TriageRules | TriageModule.Id | TriageRulesService.DeleteDraftAsync |
| GET `/api/triage/rulesets/{id:guid}` | TriageAny | TriageModule.Id | TriageRulesService.GetAsync |
| PUT `/api/triage/rulesets/{id:guid}` | TriageRules | TriageModule.Id | TriageRulesService.SaveDraftAsync |
| POST `/api/triage/rulesets/{id:guid}/approve` | TriageApprove | TriageModule.Id | TriageRulesService.ApproveAsync |
| POST `/api/triage/rulesets/{id:guid}/copy` | TriageRules | TriageModule.Id | TriageRulesService.CopyAsync |
| POST `/api/triage/run` | TriageAssess | TriageModule.Id | TriageService.RunAsync |
| GET `/api/triage/settings` | TriageAny | TriageModule.Id | TriageService.SettingsAsync |
| PUT `/api/triage/settings` | TriageRules | TriageModule.Id | TriageService.SaveSettingsAsync |
| GET `/api/triage/worklist` | TriageAny | TriageModule.Id | TriageService.WorklistAsync |
