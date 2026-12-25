# BrightPAS.Modules.Outpatients

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Outpatients and telehealth (0.56.0, ADR 0073). Clinics (specialty, clinician, place, usual visit type), clinic sessions on a date with slot lengths, appointments in person, by video or by phone, arrival and seen times, outcomes (discharge, follow-up in N weeks, waiting list, bed request, referred on), did-not-attend and cancellations, follow-ups that are due, and clinic figures. Video visits use the organisation's own video service through a link template (no video is carried by BrightPAS).

## [OutpatientService.cs](../../src/Modules/BrightPAS.Modules.Outpatients/OutpatientService.cs)

| Name | Kind | Note |
|---|---|---|
| ClinicInput | record | Request body for POST /api/outpatients/clinics. |
| SessionInput | record | Request body for POST /api/outpatients/sessions. |
| BookInput | record | Request body for POST /api/outpatients/appointments. |
| OutcomeInput | record | Request body for POST /api/outpatients/appointments/{id:guid}/complete. |
| SettingsInput | record | Request body for PUT /api/outpatients/settings. |
| ApptRow | record | Part of SessionRow.Appointments. |
| SessionRow | record | Returned by OutpatientService.DayAsync. |
| FollowUpDue | record | Returned by OutpatientService.FollowUpsDueAsync. |
| OpdStats | record | Returned by OutpatientService.StatsAsync. |
| OutpatientService | class | Clinics, sessions, appointments (in person, video, phone), outcomes and follow-ups (0.56.0, ADR 0073). |

## [OutpatientsModel.cs](../../src/Modules/BrightPAS.Modules.Outpatients/OutpatientsModel.cs)

| Name | Kind | Note |
|---|---|---|
| OutpatientsModule | class | Outpatients and telehealth (0.56.0, ADR 0073). Clinics (specialty, clinician, place, usual visit type), clinic sessions on a date with slot lengths, appointments in person, by video or by phone, arrival and seen times, outcomes (discharge, follow-up in N weeks, waiting list, bed request, referred on), did-not-attend and cancellations, follow-ups that are due, and clinic figures. Video visits use the organisation's own video service through a link template (no video is carried by BrightPAS). |
| VisitMode | enum | Choices for ClinicInput.DefaultMode, BookInput.Mode, Clinic.DefaultMode and others. |
| VisitKind | enum | Choices for BookInput.Kind and Appointment.Kind. |
| SessionStatus | enum | Choices for ClinicSession.Status. |
| AppointmentStatus | enum | Booked → Arrived (in person) → InConsult → Completed; or DidNotAttend / Cancelled. |
| VisitOutcome | enum | Choices for OutcomeInput.Outcome and Appointment.Outcome. |
| Clinic | class | An outpatient clinic. |
| ClinicSession | class | One clinic on one day. |
| Appointment | class | An outpatient appointment. |
| OpdSettings | class | Settings and next number for outpatients (one row). |
| OpdDbContext | class | Database tables of the Outpatients and telehealth module and how they are stored (keys, lengths, indexes). |
| OpdDbContextFactory | class | Lets the dotnet ef tool create OpdDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [opd.Appointments](../data-dictionary/opd.md#opdappointments)
- [opd.Clinics](../data-dictionary/opd.md#opdclinics)
- [opd.Sessions](../data-dictionary/opd.md#opdsessions)
- [opd.Settings](../data-dictionary/opd.md#opdsettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/outpatients/appointments` | AnyOf(OpdBook, OpdManage) | OutpatientsModule.Id | OutpatientService.BookAsync |
| POST `/api/outpatients/appointments/{id:guid}/arrive` | AnyOf(OpdBook, OpdManage) | OutpatientsModule.Id | OutpatientService.ArriveAsync |
| POST `/api/outpatients/appointments/{id:guid}/cancel` | AnyOf(OpdBook, OpdManage) | OutpatientsModule.Id | OutpatientService.CancelAsync |
| POST `/api/outpatients/appointments/{id:guid}/complete` | OpdClinical | OutpatientsModule.Id | OutpatientService.CompleteAsync, ClinicBedsLink.AfterOutcomeAsync |
| POST `/api/outpatients/appointments/{id:guid}/dna` | AnyOf(OpdBook, OpdManage) | OutpatientsModule.Id | OutpatientService.DidNotAttendAsync |
| POST `/api/outpatients/appointments/{id:guid}/start` | OpdClinical | OutpatientsModule.Id | OutpatientService.StartAsync |
| GET `/api/outpatients/appointments/{id:guid}/video` | AnyOf(OpdBook, OpdClinical, OpdManage) | OutpatientsModule.Id | OutpatientService.VideoLinkAsync |
| GET `/api/outpatients/clinics` | OpdManage | OutpatientsModule.Id | OutpatientService.ClinicsAsync |
| POST `/api/outpatients/clinics` | OpdManage | OutpatientsModule.Id | OutpatientService.SaveClinicAsync |
| GET `/api/outpatients/day` | OpdAny | OutpatientsModule.Id | OutpatientService.DayAsync |
| GET `/api/outpatients/followups` | OpdAny | OutpatientsModule.Id | OutpatientService.FollowUpsDueAsync |
| GET `/api/outpatients/meta` | OpdAny | OutpatientsModule.Id | OutpatientService.SettingsAsync, OutpatientService.ClinicsAsync |
| GET `/api/outpatients/patient/{patientId:guid}` | OpdAny | OutpatientsModule.Id | OutpatientService.ForPatientAsync |
| POST `/api/outpatients/sessions` | OpdManage | OutpatientsModule.Id | OutpatientService.AddSessionAsync |
| POST `/api/outpatients/sessions/{id:guid}/cancel` | OpdManage | OutpatientsModule.Id | OutpatientService.CancelSessionAsync |
| GET `/api/outpatients/sessions/{id:guid}/free` | OpdAny | OutpatientsModule.Id | OutpatientService.FreeTimesAsync |
| GET `/api/outpatients/settings` | OpdManage | OutpatientsModule.Id | OutpatientService.SettingsAsync |
| PUT `/api/outpatients/settings` | OpdManage | OutpatientsModule.Id | OutpatientService.SaveSettingsAsync |
| GET `/api/outpatients/stats` | OpdAny | OutpatientsModule.Id | OutpatientService.StatsAsync |
| GET `/api/selfbook/clinics` | SbkAny | SelfBookModule.Id | SelfBookService.OnlineClinicsAsync, OutpatientService.ClinicsAsync |
