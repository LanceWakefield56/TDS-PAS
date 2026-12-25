# BrightPAS.Modules.AgedCare

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Aged care module. Residents and their level of care, when each interRAI assessment is due, results brought in from the licensed interRAI system, and care plans with reviews. The Rehabilitation module. Rehabilitation episodes, the patient's own goals scored with goal attainment scaling, therapy sessions, outcome measures, team meetings and an outcomes report.

## [AgedCareModel.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareModel.cs)

| Name | Kind | Note |
|---|---|---|
| AgedCareModule | class | The Aged care module. Residents and their level of care, when each interRAI assessment is due, results brought in from the licensed interRAI system, and care plans with reviews. |
| RehabModule | class | The Rehabilitation module. Rehabilitation episodes, the patient's own goals scored with goal attainment scaling, therapy sessions, outcome measures, team meetings and an outcomes report. |
| CareLevel | enum | Choices for Resident.Level, LevelChange.From, LevelChange.To and others. |
| ResidentFunding | enum | Choices for Resident.Funding and ResidentEdit.Funding. |
| ResidentStatus | enum | Someone who comes back gets a new Resident row; the old one stays as Left. |
| LeftReason | enum | Choices for Resident.LeftReason and LeaveEdit.Reason. |
| InterRaiKind | enum | Which interRAI instrument was used (names only). LTCF is the one used in long-term care. |
| AssessmentReason | enum | Choices for Assessment.Reason and AssessmentEdit.Reason. |
| PlanStatus | enum | Draft can be edited; Active is signed and in use (one at a time); Replaced is kept for the record. |
| PlanKind | enum | Initial covers the first weeks until the assessment is done; LongTerm follows the assessment and is reviewed regularly. |
| Resident | class | One stay in the aged care home. The person is the patient in the Patients module (PatientId, checked by the service; there is no database foreign key). |
| LevelChange | class | History of the level of care. The current level is on the resident. |
| Assessment | class | One interRAI assessment, done in the licensed system. Never add questions or answers here: see ADR 0108. |
| AssessmentResult | class | One result as the licensed system reported it: a scale and its score, or an area flagged for the care plan. |
| CarePlan | class | One version of a care plan. Version counts up for each resident. |
| CarePlanItem | class | One line of a care plan: the need, the goal and the support to give. |
| PlanReview | class | A review of the plan in use. NextDue is copied to CarePlan.ReviewDue when it is later. |
| AgeSetting | class | Periods as key and value. Keys and defaults are in AgedCareService.SettingsAsync; a missing key means the default. |
| AgeCounter | class | Single row with the next resident number (AC00001). It is changed in the same save as the new resident. |
| AgeDbContext | class | Database context for the schema "age". Lengths not set here default to 200 (AcDb.Conventions). |
| RehabSetting | enum | Choices for RehabEpisode.Setting and EpisodeEdit.Setting. |
| RehabCondition | enum | Choices for RehabEpisode.Condition and EpisodeEdit.Condition. |
| RehabFunder | enum | Choices for RehabEpisode.Funder and EpisodeEdit.Funder. |
| LivingPlace | enum | Choices for RehabEpisode.LivedBefore, RehabEpisode.WentTo, EpisodeEdit.LivedBefore and others. |
| EpisodeStatus | enum | Choices for RehabEpisode.Status. |
| Discipline | enum | Choices for RehabGoal.Lead, TherapySession.Discipline, GoalEdit.Lead and others. |
| GoalArea | enum | Areas of life a goal can be about. These are our own headings, not taken from a licensed instrument. |
| SessionOutcome | enum | Choices for TherapySession.Outcome and SessionEdit.Outcome. |
| MeasurePoint | enum | Choices for RehabMeasure.Point and MeasureEdit.Point. |
| MeasureKind | enum | Outcome measures kept as a single number. The two FIM totals are typed in from an accredited assessor's own score sheet. |
| RehabEpisode | class | One period of rehabilitation. A patient has at most one active episode. |
| RehabGoal | class | A goal in an episode. Current and ScoredOn repeat the newest GoalScore, so lists need no extra query. |
| GoalScore | class | Every score given to a goal, kept as history. |
| TherapySession | class | One therapy session, or the reason it did not happen (Minutes is then 0). |
| RehabMeasure | class | One outcome measure value. Allowed ranges and units are in RehabService.Range. |
| TeamMeeting | class | A team or family meeting and what was decided. |
| RehSetting | class | Settings as key and value. Not used yet; kept so a first setting needs no migration. |
| RehCounter | class | Single row with the next episode number (RH00001). |
| RehDbContext | class | Database context for the schema "reh". |
| AcDb | class | Shared by both contexts: text enums, default length 200, and the conversions SQLite needs in unit tests. A new enum must be added to the list. |
| AgeDbContextFactory | class | Lets the `dotnet ef` command make migrations for the Aged care module. |
| RehDbContextFactory | class | Lets the dotnet ef tool create RehDbContext when a migration is made. Not used when BrightPAS runs. |

## [AgedCareService.cs](../../src/Modules/BrightPAS.Modules.AgedCare/AgedCareService.cs)

| Name | Kind | Note |
|---|---|---|
| Ac | class | Small helpers shared by the aged care and rehab services: trim to the column length, show a name, show a date. |
| AgedCareSettings | record | The periods an administrator can change. WarnDays is how early something shows as "due soon". |
| ResidentEdit | record | What the resident form sends to be saved. Id is empty for a new resident. |
| LevelEdit | record | Request body for POST /api/agedcare/{id:guid}/level. |
| ChangeEdit | record | Request body for POST /api/agedcare/{id:guid}/change. |
| LeaveEdit | record | Request body for POST /api/agedcare/{id:guid}/leave. |
| ResultEdit | record | Part of AssessmentEdit.Results. |
| AssessmentEdit | record | Request body for POST /api/agedcare/assessments. |
| PlanItemEdit | record | Part of PlanEdit.Items. |
| PlanEdit | record | Request body for POST /api/agedcare/plans. |
| ReviewEdit | record | Request body for POST /api/agedcare/plans/{id:guid}/review. |
| DueItem | record | Something with a date. State is Overdue, Soon or Later. |
| ResidentRow | record | Returned by AgedCareService.RowsAsync, AgedCareService.ListAsync and others. |
| PlanView | record | A plan with its reviews. NotCovered lists areas the last assessment flagged that no line of the plan answers. |
| ResidentDetail | record | Returned by AgedCareService.GetAsync. |
| AgedCareSummary | record | Returned by AgedCareService.SummaryAsync. |
| ImportLine | record | One assessment found in a results file. Problem is null when it can be saved. |
| ImportResult | record | Returned by AgedCareService.ImportAsync. |
| AgedCareService | class | Aged care (0.91.0, ADR 0108). Keeps who lives here, their level of care, and when the interRAI assessment and care plan are due (age-related residential care agreement D16: assessment and nurse-written care plan within 21 days of admission, then at least every six months or when the resident's condition changes). The periods are settings. The assessment itself is done in the licensed interRAI system: only its date, assessor and results are kept here. BrightPAS shows which flagged areas the care plan has not covered; the nurse decides. |

## [RehabService.cs](../../src/Modules/BrightPAS.Modules.AgedCare/RehabService.cs)

| Name | Kind | Note |
|---|---|---|
| EpisodeEdit | record | What the rehab episode form sends to be saved. Id is empty for a new episode. |
| GoalEdit | record | Request body for POST /api/rehab/goals. |
| ScoreEdit | record | Request body for POST /api/rehab/goals/{id:guid}/score. |
| StopEdit | record | Request body for POST /api/rehab/goals/{id:guid}/stop. |
| SessionEdit | record | Request body for POST /api/rehab/sessions. |
| MeasureEdit | record | Request body for POST /api/rehab/measures. |
| MeetingEdit | record | Request body for POST /api/rehab/meetings. |
| EndEdit | record | Request body for POST /api/rehab/{id:guid}/end. |
| EpisodeRow | record | Returned by RehabService.RowsAsync, RehabService.ListAsync and others. |
| MeasureRow | record | First and latest value of one measure. Better is null when there is no change to judge. |
| EpisodeDetail | record | Returned by RehabService.GetAsync. |
| OutcomeEpisode | record | Part of OutcomeReport.Episodes. |
| OutcomeGroup | record | Part of OutcomeReport.Groups. |
| OutcomeReport | record | Returned by RehabService.OutcomesAsync. |
| RehabService | class | Rehabilitation (0.91.0, ADR 0108). An episode has the patient's own goals, each scored from −2 to +2 against the expected level (0), and the goals together give one goal attainment T-score (Kiresuk and Sherman 1968): 50 means goals were met as expected. The FIM is a licensed instrument: only the totals from an accredited assessor's own score sheet are kept. BrightPAS shows progress; the team decides. |

## Tables

- [age.AssessmentResults](../data-dictionary/age.md#ageassessmentresults)
- [age.Assessments](../data-dictionary/age.md#ageassessments)
- [age.CarePlanItems](../data-dictionary/age.md#agecareplanitems)
- [age.CarePlans](../data-dictionary/age.md#agecareplans)
- [age.Counter](../data-dictionary/age.md#agecounter)
- [age.LevelChanges](../data-dictionary/age.md#agelevelchanges)
- [age.PlanReviews](../data-dictionary/age.md#ageplanreviews)
- [age.Residents](../data-dictionary/age.md#ageresidents)
- [age.Settings](../data-dictionary/age.md#agesettings)
- [reh.Counter](../data-dictionary/reh.md#rehcounter)
- [reh.Episodes](../data-dictionary/reh.md#rehepisodes)
- [reh.GoalScores](../data-dictionary/reh.md#rehgoalscores)
- [reh.Goals](../data-dictionary/reh.md#rehgoals)
- [reh.Measures](../data-dictionary/reh.md#rehmeasures)
- [reh.Meetings](../data-dictionary/reh.md#rehmeetings)
- [reh.Sessions](../data-dictionary/reh.md#rehsessions)
- [reh.Settings](../data-dictionary/reh.md#rehsettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/agedcare/` | AgeAny | AgedCareModule.Id | AgedCareService.ListAsync |
| POST `/api/agedcare/` | AgeWriteAny | AgedCareModule.Id | AgedCareService.SaveAsync |
| POST `/api/agedcare/assessments` | AgeWriteAny | AgedCareModule.Id | AgedCareService.RecordAssessmentAsync |
| POST `/api/agedcare/import` | AgeManage | AgedCareModule.Id | AgedCareService.ImportAsync |
| GET `/api/agedcare/patient/{patientId:guid}` | AgeAny | AgedCareModule.Id | AgedCareService.ForPatientAsync |
| POST `/api/agedcare/plans` | AgeWriteAny | AgedCareModule.Id | AgedCareService.SavePlanAsync |
| POST `/api/agedcare/plans/{id:guid}/review` | AgeSign | AgedCareModule.Id | AgedCareService.ReviewPlanAsync |
| POST `/api/agedcare/plans/{id:guid}/sign` | AgeSign | AgedCareModule.Id | AgedCareService.SignPlanAsync |
| GET `/api/agedcare/settings` | AgeAny | AgedCareModule.Id | AgedCareService.SettingsAsync |
| POST `/api/agedcare/settings` | AgeManage | AgedCareModule.Id | AgedCareService.SaveSettingsAsync |
| GET `/api/agedcare/summary` | AgeAny | AgedCareModule.Id | AgedCareService.SummaryAsync |
| GET `/api/agedcare/{id:guid}` | AgeAny | AgedCareModule.Id | AgedCareService.GetAsync |
| POST `/api/agedcare/{id:guid}/change` | AgeWriteAny | AgedCareModule.Id | AgedCareService.RecordChangeAsync |
| POST `/api/agedcare/{id:guid}/leave` | AgeWriteAny | AgedCareModule.Id | AgedCareService.LeaveAsync |
| POST `/api/agedcare/{id:guid}/level` | AgeWriteAny | AgedCareModule.Id | AgedCareService.ChangeLevelAsync |
| GET `/api/rehab/` | RehAny | RehabModule.Id | RehabService.ListAsync |
| POST `/api/rehab/` | RehWriteAny | RehabModule.Id | RehabService.SaveAsync |
| POST `/api/rehab/goals` | RehWriteAny | RehabModule.Id | RehabService.SaveGoalAsync |
| POST `/api/rehab/goals/{id:guid}/score` | RehWriteAny | RehabModule.Id | RehabService.ScoreGoalAsync |
| POST `/api/rehab/goals/{id:guid}/stop` | RehWriteAny | RehabModule.Id | RehabService.StopGoalAsync |
| POST `/api/rehab/measures` | RehWriteAny | RehabModule.Id | RehabService.RecordMeasureAsync |
| POST `/api/rehab/meetings` | RehWriteAny | RehabModule.Id | RehabService.RecordMeetingAsync |
| GET `/api/rehab/outcomes` | RehManage | RehabModule.Id | RehabService.OutcomesAsync |
| POST `/api/rehab/outcomes/download` | RehManage | RehabModule.Id | RehabService.OutcomesAsync, SecureExportService.ExportAsync |
| GET `/api/rehab/patient/{patientId:guid}` | RehAny | RehabModule.Id | RehabService.ForPatientAsync |
| POST `/api/rehab/sessions` | RehWriteAny | RehabModule.Id | RehabService.RecordSessionAsync |
| GET `/api/rehab/{id:guid}` | RehAny | RehabModule.Id | RehabService.GetAsync |
| POST `/api/rehab/{id:guid}/end` | RehWriteAny | RehabModule.Id | RehabService.EndAsync |
