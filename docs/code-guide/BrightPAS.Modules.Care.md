# BrightPAS.Modules.Care

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Patient flow command centre module. Live capacity across beds, ED and clinics on one screen, predicted discharges, and the hospital's escalation level with actions. The Home care and virtual wards module. Patients cared for at home: programmes, planned visits and calls, home readings with warning signs, escalation back to hospital. The End of life, deaths and donation module. Advance care plans, resuscitation decisions, recording a death, the mortuary register, and organ and tissue donation referrals. The Chaplaincy, volunteers and feedback module. Chaplain and spiritual care requests, the volunteer register with checks and hours, and compliments and patient feedback.

## [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs)

| Name | Kind | Note |
|---|---|---|
| FlowModule | class | The Patient flow command centre module. Live capacity across beds, ED and clinics on one screen, predicted discharges, and the hospital's escalation level with actions. |
| CommunityModule | class | The Home care and virtual wards module. Patients cared for at home: programmes, planned visits and calls, home readings with warning signs, escalation back to hospital. |
| EndOfLifeModule | class | The End of life, deaths and donation module. Advance care plans, resuscitation decisions, recording a death, the mortuary register, and organ and tissue donation referrals. |
| PastoralModule | class | The Chaplaincy, volunteers and feedback module. Chaplain and spiritual care requests, the volunteer register with checks and hours, and compliments and patient feedback. |
| FlowLevel | enum | Choices for Escalation.Level and EscalationInput.Level. |
| Escalation | class | A capacity escalation: the level the hospital is at, why, and what was done. |
| FlowDbContext | class | Database tables of the Patient flow command centre module and how they are stored (keys, lengths, indexes). |
| CareKind | enum | Choices for Enrolment.Kind and EnrolInput.Kind. |
| EnrolmentStatus | enum | Choices for Enrolment.Status. |
| ContactKind | enum | Choices for CareContact.Kind and ContactInput.Kind. |
| Enrolment | class | A patient enrolled in a community or hospital-at-home programme. |
| CareContact | class | A phone call, visit or message with a patient in a community programme. |
| HomeReading | class | A measurement taken at home. |
| CommDbContext | class | Database tables of the Home care and virtual wards module and how they are stored (keys, lengths, indexes). |
| CarePlan | class | A patient's end-of-life care plan. |
| ResusDecision | enum | Choices for ResusOrder.Decision and ResusInput.Decision. |
| OrderStatus | enum | Choices for ResusOrder.Status. |
| ResusOrder | class | A resuscitation decision and any limits of treatment. |
| Death | class | The record of a death and what happened afterwards. |
| DonationKind | enum | Choices for DonationReferral.Kind and DonationInput.Kind. |
| DonationOutcome | enum | Choices for DonationReferral.Outcome and DonationInput.Outcome. |
| DonationReferral | class | A referral to the organ and tissue donation service. |
| EolDbContext | class | Database tables of the End of life, deaths and donation module and how they are stored (keys, lengths, indexes). |
| RequestStatus | enum | Choices for ChaplainRequest.Status. |
| ChaplainRequest | class | A request to see a chaplain or cultural support. |
| Volunteer | class | A volunteer. |
| VolunteerShift | class | Time worked by a volunteer. |
| FeedbackKind | enum | Choices for Feedback.Kind and FeedbackInput.Kind. |
| Feedback | class | Feedback from a patient or visitor. |
| PastDbContext | class | Database tables of the Chaplaincy, volunteers and feedback module and how they are stored (keys, lengths, indexes). |
| CareDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| FlowDbContextFactory | class | Lets the dotnet ef tool create FlowDbContext when a migration is made. Not used when BrightPAS runs. |
| CommDbContextFactory | class | Lets the dotnet ef tool create CommDbContext when a migration is made. Not used when BrightPAS runs. |
| EolDbContextFactory | class | Lets the dotnet ef tool create EolDbContext when a migration is made. Not used when BrightPAS runs. |
| PastDbContextFactory | class | Lets the dotnet ef tool create PastDbContext when a migration is made. Not used when BrightPAS runs. |

## [CareServices.cs](../../src/Modules/BrightPAS.Modules.Care/CareServices.cs)

| Name | Kind | Note |
|---|---|---|
| EscalationInput | record | Request body for POST /api/flow/level. |
| EnrolInput | record | Request body for POST /api/community/enrolments. |
| ContactInput | record | Request body for POST /api/community/enrolments/{id:guid}/contacts. |
| HomeReadingInput | record | Request body for POST /api/community/enrolments/{id:guid}/readings. |
| CarePlanInput | record | Request body for POST /api/endoflife/plans. |
| ResusInput | record | Request body for POST /api/endoflife/resus. |
| DeathInput | record | Request body for POST /api/endoflife/deaths. |
| MortuaryInput | record | Request body for POST /api/endoflife/mortuary/{id:guid}. |
| DonationInput | record | Request body for POST /api/endoflife/donations. |
| ChaplainInput | record | Request body for POST /api/pastoral/requests. |
| VolunteerInput | record | Request body for POST /api/pastoral/volunteers. |
| ShiftInput | record | Request body for POST /api/pastoral/volunteers/{id:guid}/shifts. |
| FeedbackInput | record | Request body for POST /api/pastoral/responses. |
| EolSummary | record | Returned by EndOfLifeService.SummaryAsync. |
| FeedbackStats | record | Returned by PastoralService.StatsAsync. |
| Txt | class | Small text helpers for this project: trims what users type to the length a column allows. |
| FlowService | class | Patient flow (0.74.0): the hospital's escalation level and a suggestion from live capacity. |
| CommunityService | class | Home care and virtual wards (0.74.0): enrolments, planned contacts and home readings with warnings. |
| EndOfLifeService | class | End of life (0.74.0): advance care plans, resuscitation decisions, deaths and the mortuary, donation referrals. |
| PastoralService | class | Chaplaincy, volunteers and feedback (0.74.0). |

## Tables

- [comm.Contacts](../data-dictionary/comm.md#commcontacts)
- [comm.Enrolments](../data-dictionary/comm.md#commenrolments)
- [comm.Readings](../data-dictionary/comm.md#commreadings)
- [eol.CarePlans](../data-dictionary/eol.md#eolcareplans)
- [eol.Deaths](../data-dictionary/eol.md#eoldeaths)
- [eol.Donations](../data-dictionary/eol.md#eoldonations)
- [eol.ResusOrders](../data-dictionary/eol.md#eolresusorders)
- [flow.Escalations](../data-dictionary/flow.md#flowescalations)
- [pastoral.Feedback](../data-dictionary/pastoral.md#pastoralfeedback)
- [pastoral.Requests](../data-dictionary/pastoral.md#pastoralrequests)
- [pastoral.Shifts](../data-dictionary/pastoral.md#pastoralshifts)
- [pastoral.Volunteers](../data-dictionary/pastoral.md#pastoralvolunteers)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/community/active` | any | CommunityModule.Id | CommunityService.ActiveAsync |
| POST `/api/community/contacts/{id:guid}/done` | CommWrite | CommunityModule.Id | CommunityService.ContactDoneAsync |
| GET `/api/community/due` | any | CommunityModule.Id | CommunityService.DueAsync |
| POST `/api/community/enrolments` | CommWrite | CommunityModule.Id | CommunityService.EnrolAsync |
| GET `/api/community/enrolments/{id:guid}` | any | CommunityModule.Id | CommunityService.DetailAsync |
| POST `/api/community/enrolments/{id:guid}/contacts` | CommWrite | CommunityModule.Id | CommunityService.PlanContactAsync |
| POST `/api/community/enrolments/{id:guid}/readings` | CommWrite | CommunityModule.Id | CommunityService.ReadingAsync |
| POST `/api/community/enrolments/{id:guid}/status` | CommWrite | CommunityModule.Id | CommunityService.StatusAsync |
| GET `/api/community/warnings` | any | CommunityModule.Id | CommunityService.WarningsAsync |
| POST `/api/endoflife/deaths` | EolWrite | EndOfLifeModule.Id | EndOfLifeService.DeathAsync |
| GET `/api/endoflife/donations` | clinical | EndOfLifeModule.Id | EndOfLifeService.DonationsAsync |
| POST `/api/endoflife/donations` | EolWrite | EndOfLifeModule.Id | EndOfLifeService.DonationAsync |
| GET `/api/endoflife/mortuary` | EolAny | EndOfLifeModule.Id | EndOfLifeService.RegisterAsync |
| POST `/api/endoflife/mortuary/{id:guid}` | AnyOf(EolWrite, EolMortuary) | EndOfLifeModule.Id | EndOfLifeService.MortuaryAsync |
| GET `/api/endoflife/patients/{id:guid}` | clinical | EndOfLifeModule.Id | EndOfLifeService.SummaryAsync |
| POST `/api/endoflife/plans` | EolWrite | EndOfLifeModule.Id | EndOfLifeService.PlanAsync |
| POST `/api/endoflife/resus` | EolWrite | EndOfLifeModule.Id | EndOfLifeService.ResusAsync |
| POST `/api/endoflife/resus/{id:guid}/end` | EolWrite | EndOfLifeModule.Id | EndOfLifeService.EndResusAsync |
| GET `/api/endoflife/reviews` | clinical | EndOfLifeModule.Id | EndOfLifeService.ReviewsDueAsync |
| GET `/api/flow/history` | FlowAny | FlowModule.Id | FlowService.HistoryAsync |
| POST `/api/flow/level` | FlowManage | FlowModule.Id | FlowService.SetAsync |
| POST `/api/mcp` | public | MessagingModule.Id | McpService.AuthenticateAsync, FlowService.FlowsAsync |
| GET `/api/messaging/flows` | View | MessagingModule.Id | FlowService.FlowsAsync |
| POST `/api/messaging/flows` | Manage | MessagingModule.Id | FlowService.SaveAsync |
| POST `/api/messaging/flows/check` | View | MessagingModule.Id | FlowService.CheckAsync |
| POST `/api/messaging/flows/test` | View | MessagingModule.Id | FlowService.TestAsync |
| GET `/api/messaging/flows/{id:guid}` | View | MessagingModule.Id | FlowService.FlowAsync |
| POST `/api/messaging/flows/{id:guid}/delete` | Manage | MessagingModule.Id | FlowService.DeleteAsync |
| GET `/api/pastoral/requests` | any | PastoralModule.Id | PastoralService.OpenRequestsAsync |
| POST `/api/pastoral/requests` | ask | PastoralModule.Id | PastoralService.RequestAsync |
| POST `/api/pastoral/requests/{id:guid}/visited` | PastManage | PastoralModule.Id | PastoralService.VisitedAsync |
| GET `/api/pastoral/responses` | any | PastoralModule.Id | PastoralService.StatsAsync, PastoralService.RecentFeedbackAsync |
| POST `/api/pastoral/responses` | ask | PastoralModule.Id | PastoralService.FeedbackAsync |
| GET `/api/pastoral/volunteers` | any | PastoralModule.Id | PastoralService.VolunteersAsync |
| POST `/api/pastoral/volunteers` | PastManage | PastoralModule.Id | PastoralService.VolunteerAsync |
| POST `/api/pastoral/volunteers/{id:guid}/shifts` | PastManage | PastoralModule.Id | PastoralService.ShiftAsync |
