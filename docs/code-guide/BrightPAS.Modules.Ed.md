# BrightPAS.Modules.Ed

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Emergency department (0.54.0, ADR 0071). The ED board: patients arriving (walk-in, ambulance…), triage on a five-level scale (Australasian Triage Scale by default – the scale's names and target times are settings, so other countries can use their own), bays and the treating clinician, seen-by times, decisions (discharge, admit, transfer, left without being seen) and departure. Waits over the triage target and stays over the time target (NZ shorter stays in ED: 6 hours) are shown on the board, with monthly figures. BrightPAS shows times; clinicians decide.

## [EdModel.cs](../../src/Modules/BrightPAS.Modules.Ed/EdModel.cs)

| Name | Kind | Note |
|---|---|---|
| EdModule | class | Emergency department (0.54.0, ADR 0071). The ED board: patients arriving (walk-in, ambulance…), triage on a five-level scale (Australasian Triage Scale by default – the scale's names and target times are settings, so other countries can use their own), bays and the treating clinician, seen-by times, decisions (discharge, admit, transfer, left without being seen) and departure. Waits over the triage target and stays over the time target (NZ shorter stays in ED: 6 hours) are shown on the board, with monthly figures. BrightPAS shows times; clinicians decide. |
| ArrivalMode | enum | Choices for EdAttendance.ArrivalMode and ArriveInput.Mode. |
| EdStatus | enum | Waiting: arrived, not yet seen. InTreatment: seen by a clinician. AwaitingBed: decision to admit, waiting for a bed. Departed: left ED. |
| EdOutcome | enum | Choices for EdAttendance.Outcome and DepartInput.Outcome. |
| EdAttendance | class | One visit to the emergency department. |
| EdSettings | class | ED settings (one row). Defaults: Australasian Triage Scale target times and NZ's 6-hour shorter stays target. |
| EdDbContext | class | Database tables of the Emergency department module and how they are stored (keys, lengths, indexes). |
| EdDbContextFactory | class | Lets the dotnet ef tool create EdDbContext when a migration is made. Not used when BrightPAS runs. |

## [EdService.cs](../../src/Modules/BrightPAS.Modules.Ed/EdService.cs)

| Name | Kind | Note |
|---|---|---|
| ArriveInput | record | Request body for POST /api/ed/arrive. |
| DepartInput | record | Request body for POST /api/ed/{id:guid}/depart. |
| SettingsInput | record | Request body for PUT /api/ed/settings. |
| BoardRow | record | A patient on the ED board, with how long they have waited and whether a target is passed. |
| CategoryStat | record | Part of EdStats.Categories. |
| EdStats | record | Returned by EdService.StatsAsync. |
| EdService | class | The ED board and its rules (0.54.0, ADR 0071). |

## Tables

- [ed.Attendances](../data-dictionary/ed.md#edattendances)
- [ed.Settings](../data-dictionary/ed.md#edsettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/ed/arrive` | AnyOf(EdArrive, EdWrite) | EdModule.Id | EdService.ArriveAsync |
| GET `/api/ed/board` | EdAny | EdModule.Id | EdService.BoardAsync, HospitalService.AllowedSitesAsync |
| GET `/api/ed/meta` | EdAny | EdModule.Id | EdService.SettingsAsync |
| GET `/api/ed/patient/{patientId:guid}` | EdAny | EdModule.Id | EdService.ForPatientAsync |
| GET `/api/ed/settings` | EdManage | EdModule.Id | EdService.SettingsAsync |
| PUT `/api/ed/settings` | EdManage | EdModule.Id | EdService.SaveSettingsAsync |
| GET `/api/ed/stats` | EdAny | EdModule.Id | EdService.StatsAsync |
| GET `/api/ed/{id:guid}` | EdAny | EdModule.Id | EdService.GetAsync, HospitalService.AllowedSitesAsync |
| POST `/api/ed/{id:guid}/admit` | EdWrite | EdModule.Id | EdService.DecideAdmitAsync, BrightPAS.Web.Integration.EdBedsLink.AfterEdDecisionAsync |
| POST `/api/ed/{id:guid}/assign` | EdWrite | EdModule.Id | EdService.AssignAsync |
| POST `/api/ed/{id:guid}/depart` | EdWrite | EdModule.Id | EdService.DepartAsync |
| POST `/api/ed/{id:guid}/seen` | EdWrite | EdModule.Id | EdService.SeenAsync |
| POST `/api/ed/{id:guid}/triage` | EdWrite | EdModule.Id | EdService.TriageAsync |
