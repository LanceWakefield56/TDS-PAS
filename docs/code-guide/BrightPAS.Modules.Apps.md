# BrightPAS.Modules.Apps

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Staff app module. Secure staff messages, on-call rotas and paging with acknowledgement and escalation, on phones as an installable app. The Patient kiosk module. Self check-in on a kiosk, directions to the clinic, and interpreter bookings. The Nurse call, locations and wearables module. Nurse call events and response times, where tagged staff, patients and equipment are, and wearable readings with warning signs.

## [AppsModel.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsModel.cs)

| Name | Kind | Note |
|---|---|---|
| StaffAppModule | class | The Staff app module. Secure staff messages, on-call rotas and paging with acknowledgement and escalation, on phones as an installable app. |
| KioskModule | class | The Patient kiosk module. Self check-in on a kiosk, directions to the clinic, and interpreter bookings. |
| NurseCallModule | class | The Nurse call, locations and wearables module. Nurse call events and response times, where tagged staff, patients and equipment are, and wearable readings with warning signs. |
| Conversation | class | A message thread between staff. |
| ConversationMember | class | A person in a staff conversation. |
| StaffMessage | class | One message in a staff conversation. |
| OnCall | class | Who is on call for a team on a date (with a backup for escalation). |
| PagePriority | enum | Choices for Page.Priority and PageInput.Priority. |
| PageStatus | enum | Choices for Page.Status. |
| Page | class | A page sent to a person or on-call team. |
| SappDbContext | class | Database tables of the Staff app module and how they are stored (keys, lengths, indexes). |
| Place | class | A place patients can be sent to, with plain directions; Match is part of a clinic name that sends people here. |
| CheckIn | class | A patient's check-in at a kiosk. |
| InterpreterStatus | enum | Choices for InterpreterBooking.Status and InterpreterInput.Status. |
| InterpreterBooking | class | An interpreter booked for a patient. |
| KioskDbContext | class | Database tables of the Patient kiosk module and how they are stored (keys, lengths, indexes). |
| CallKind | enum | Choices for NurseCall.Kind and CallInput.Kind. |
| NurseCall | class | A nurse call from a bed, and when it was answered. |
| TagKind | enum | Choices for Tag.Kind and TagInput.Kind. |
| Tag | class | A tracking tag on equipment or a person. |
| Sighting | class | Where a tracked tag was last seen. |
| Reading | class | A measurement sent by a connected device. |
| NcallDbContext | class | Database tables of the Nurse call, locations and wearables module and how they are stored (keys, lengths, indexes). |
| AppsDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| SappDbContextFactory | class | Lets the dotnet ef tool create SappDbContext when a migration is made. Not used when BrightPAS runs. |
| KioskDbContextFactory | class | Lets the dotnet ef tool create KioskDbContext when a migration is made. Not used when BrightPAS runs. |
| NcallDbContextFactory | class | Lets the dotnet ef tool create NcallDbContext when a migration is made. Not used when BrightPAS runs. |

## [AppsServices.cs](../../src/Modules/BrightPAS.Modules.Apps/AppsServices.cs)

| Name | Kind | Note |
|---|---|---|
| ConversationInput | record | Request body for POST /api/staffapp/conversations. |
| ConversationRow | record | Returned by StaffAppService.MineAsync. |
| OnCallInput | record | Request body for POST /api/staffapp/oncall. |
| PageInput | record | Request body for POST /api/staffapp/pages. |
| PlaceInput | record | Request body for POST /api/kiosk/places. |
| InterpreterInput | record | Request body for POST /api/kiosk/interpreters. |
| CallInput | record | Request body for POST /api/nursecall/calls. |
| TagInput | record | Request body for POST /api/nursecall/tags. |
| ReadingInput | record | Request body for POST /api/nursecall/readings. |
| CallStats | record | Returned by NurseCallService.StatsAsync. |
| Txt | class | Small text helpers for this project: trims what users type to the length a column allows. |
| StaffAppService | class | The staff app (0.73.0): secure messages between staff, on-call rotas, and pages that must be acknowledged (escalated to the backup if not). |
| KioskService | class | The patient kiosk (0.73.0): check-in by family name and date of birth, directions, interpreter bookings. |
| NurseCallService | class | Nurse call, real-time locations and wearables (0.73.0). Systems send events through the import (the same lines as a file), so a file always works too. |

## Tables

- [kiosk.CheckIns](../data-dictionary/kiosk.md#kioskcheckins)
- [kiosk.Interpreters](../data-dictionary/kiosk.md#kioskinterpreters)
- [kiosk.Places](../data-dictionary/kiosk.md#kioskplaces)
- [ncall.Calls](../data-dictionary/ncall.md#ncallcalls)
- [ncall.Readings](../data-dictionary/ncall.md#ncallreadings)
- [ncall.Sightings](../data-dictionary/ncall.md#ncallsightings)
- [ncall.Tags](../data-dictionary/ncall.md#ncalltags)
- [sapp.Conversations](../data-dictionary/sapp.md#sappconversations)
- [sapp.Members](../data-dictionary/sapp.md#sappmembers)
- [sapp.Messages](../data-dictionary/sapp.md#sappmessages)
- [sapp.OnCall](../data-dictionary/sapp.md#sapponcall)
- [sapp.Pages](../data-dictionary/sapp.md#sapppages)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/kiosk/interpreters` | KioskManage | KioskModule.Id | KioskService.InterpretersAsync |
| POST `/api/kiosk/interpreters` | KioskManage | KioskModule.Id | KioskService.InterpreterAsync |
| GET `/api/kiosk/places` | KioskManage | KioskModule.Id | KioskService.PlacesAsync |
| POST `/api/kiosk/places` | KioskManage | KioskModule.Id | KioskService.SavePlaceAsync |
| GET `/api/kiosk/today` | KioskManage | KioskModule.Id | KioskService.TodayAsync |
| GET `/api/nursecall/alerts` | any | NurseCallModule.Id | NurseCallService.AlertsAsync |
| POST `/api/nursecall/calls` | NcAnswer | NurseCallModule.Id | NurseCallService.RaiseAsync |
| POST `/api/nursecall/calls/{id:guid}/answer` | NcAnswer | NurseCallModule.Id | NurseCallService.AnswerAsync |
| POST `/api/nursecall/import` | AnyOf(NcFeed, NcManage) | NurseCallModule.Id | NurseCallService.ImportAsync |
| GET `/api/nursecall/open` | any | NurseCallModule.Id | NurseCallService.OpenAsync |
| GET `/api/nursecall/patients/{id:guid}/readings` | any | NurseCallModule.Id | NurseCallService.ReadingsAsync |
| POST `/api/nursecall/readings` | NcAnswer | NurseCallModule.Id | NurseCallService.ReadingAsync |
| GET `/api/nursecall/stats` | any | NurseCallModule.Id | NurseCallService.StatsAsync |
| GET `/api/nursecall/tags` | any | NurseCallModule.Id | NurseCallService.TagsAsync |
| POST `/api/nursecall/tags` | NcManage | NurseCallModule.Id | NurseCallService.SaveTagAsync |
| GET `/api/staffapp/conversations` | any | StaffAppModule.Id | StaffAppService.MineAsync |
| POST `/api/staffapp/conversations` | StaffAppUse | StaffAppModule.Id | StaffAppService.StartAsync |
| GET `/api/staffapp/conversations/{id:guid}` | any | StaffAppModule.Id | StaffAppService.ReadAsync |
| POST `/api/staffapp/conversations/{id:guid}/messages` | StaffAppUse | StaffAppModule.Id | StaffAppService.PostAsync |
| GET `/api/staffapp/oncall` | any | StaffAppModule.Id | StaffAppService.RotaAsync |
| POST `/api/staffapp/oncall` | StaffAppRota | StaffAppModule.Id | StaffAppService.SetOnCallAsync |
| POST `/api/staffapp/pages` | StaffAppUse | StaffAppModule.Id | StaffAppService.PageAsync |
| GET `/api/staffapp/pages/mine` | any | StaffAppModule.Id | StaffAppService.MyPagesAsync |
| GET `/api/staffapp/pages/recent` | StaffAppRota | StaffAppModule.Id | StaffAppService.RecentPagesAsync |
| POST `/api/staffapp/pages/{id:guid}/ack` | StaffAppUse | StaffAppModule.Id | StaffAppService.AckAsync |
| GET `/api/staffapp/summary` | any | StaffAppModule.Id | StaffAppService.MyPagesAsync, StaffAppService.UnreadAsync |
