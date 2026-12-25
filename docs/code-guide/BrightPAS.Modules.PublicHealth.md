# BrightPAS.Modules.PublicHealth

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Public health, infection prevention and control, and immunisation (0.64.0, ADR 0081). Notifiable diseases are recorded against a list of conditions with how fast the health authority must be told, sent as a file or by hand and tracked to acknowledgement. Infection control keeps organisms (colonised or infected, hospital-acquired or not), isolation with a patient alert, outbreaks and contact tracing from the bed history. Immunisations are recorded (given here or elsewhere) and sent to the national register as a file, with the register's answer read back. Off unless licensed.

## [ElectronicReporting.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/ElectronicReporting.cs)

| Name | Kind | Note |
|---|---|---|
| LabFinding | record | A lab result to look at for notifiable organisms (from the laboratory system or the labs inbox). |
| ElectronicReportingService | class | Electronic public health reporting (0.77.0, ADR 0094): lab results are looked through for notifiable organisms and a draft notification is made for each new find (electronic lab reporting); drafts are sent to the health authority as HL7 v2 (ORU^R01) or FHIR R4 messages (electronic case reports). The clinician still confirms; withdrawing works as for any notification. Test patients are never sent. |

## [ImmunisationService.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/ImmunisationService.cs)

| Name | Kind | Note |
|---|---|---|
| VaccineInput | record | Request body for POST /api/publichealth/vaccines. |
| ImmunisationInput | record | Request body for POST /api/publichealth/immunisations. |
| ImmunisationRow | record | Returned by ImmunisationService.RecordsAsync. |
| RegisterResult | record | Returned by ImmunisationService.ReadResponseAsync. |
| ImmunisationService | class | Immunisation records and national register files (0.64.0, ADR 0081). |

## [InfectionService.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/InfectionService.cs)

| Name | Kind | Note |
|---|---|---|
| InfectionInput | record | Request body for POST /api/publichealth/infections. |
| OutbreakInput | record | Request body for POST /api/publichealth/outbreaks. |
| ContactFound | record | Input to InfectionService.AddContactsAsync. |
| InfectionRow | record | Returned by InfectionService.InfectionsAsync. |
| OutbreakRow | record | Returned by InfectionService.OutbreaksAsync. |
| ContactRow | record | Returned by InfectionService.ContactsAsync. |
| OrganismCount | record | Input to InfectionService.InfectionStats. |
| InfectionStats | record | Returned by InfectionService.StatsAsync. |
| InfectionService | class | Infection prevention and control (0.64.0, ADR 0081): organisms, isolation with a patient alert, outbreaks and contact tracing. |

## [PublicHealthModel.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/PublicHealthModel.cs)

| Name | Kind | Note |
|---|---|---|
| PublicHealthModule | class | Public health, infection prevention and control, and immunisation (0.64.0, ADR 0081). Notifiable diseases are recorded against a list of conditions with how fast the health authority must be told, sent as a file or by hand and tracked to acknowledgement. Infection control keeps organisms (colonised or infected, hospital-acquired or not), isolation with a patient alert, outbreaks and contact tracing from the bed history. Immunisations are recorded (given here or elsewhere) and sent to the national register as a file, with the register's answer read back. Off unless licensed. |
| Urgency | enum | How fast the health authority must be told. |
| Precaution | enum | Choices for InfectionInput.Precaution, PhCondition.Precaution, IcInfection.Precaution and others. |
| NotificationStatus | enum | Choices for PhNotification.Status. |
| InfectionKind | enum | Choices for InfectionInput.Kind and IcInfection.Kind. |
| ContactStatus | enum | Choices for IcContact.Status. |
| RegisterStatus | enum | Choices for ImmRecord.Register. |
| PhCondition | class | A notifiable condition (country list, editable). |
| PhNotification | class | A notification of a notifiable disease to the health authority (in NZ the Medical Officer of Health). |
| IcInfection | class | An organism found in a patient (alert organism or infection). |
| IcOutbreak | class | An outbreak of infection. |
| IcContact | class | A patient who shared a ward with an infected patient. |
| ImmVaccine | class | A vaccine in the catalogue. |
| ImmRecord | class | A vaccine given to a patient. |
| PhSettings | class | Settings and next number for public health reporting (one row). |
| PhDbContext | class | Database tables of the Public health, infection control and immunisation module and how they are stored (keys, lengths, indexes). |
| PhDbContextFactory | class | Lets the dotnet ef tool create PhDbContext when a migration is made. Not used when BrightPAS runs. |

## [PublicHealthService.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/PublicHealthService.cs)

| Name | Kind | Note |
|---|---|---|
| PhSettingsInput | record | Request body for PUT /api/publichealth/settings. |
| ConditionInput | record | Request body for POST /api/publichealth/conditions. |
| NotificationInput | record | Request body for POST /api/publichealth/notifications. |
| SentInput | record | Request body for POST /api/publichealth/notifications/{id:guid}/sent. |
| PatientBrief | record | Returned by Ph.PatientsAsync. |
| NotificationRow | record | Returned by PublicHealthService.NotificationsAsync. |
| Ph | class | Shared look-ups for the public health services. |
| PublicHealthService | class | Notifiable diseases (0.64.0, ADR 0081): the condition list, notifications to the health authority and settings. |

## Tables

- [ph.Conditions](../data-dictionary/ph.md#phconditions)
- [ph.Contacts](../data-dictionary/ph.md#phcontacts)
- [ph.Immunisations](../data-dictionary/ph.md#phimmunisations)
- [ph.Infections](../data-dictionary/ph.md#phinfections)
- [ph.Notifications](../data-dictionary/ph.md#phnotifications)
- [ph.Outbreaks](../data-dictionary/ph.md#phoutbreaks)
- [ph.Settings](../data-dictionary/ph.md#phsettings)
- [ph.Vaccines](../data-dictionary/ph.md#phvaccines)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/publichealth/conditions` | PhManage | PublicHealthModule.Id | PublicHealthService.SaveConditionAsync |
| POST `/api/publichealth/conditions/starter` | PhManage | PublicHealthModule.Id | PublicHealthService.LoadStarterAsync |
| GET `/api/publichealth/contacts` | PhAny | PublicHealthModule.Id | InfectionService.ContactsAsync |
| POST `/api/publichealth/contacts/{id:guid}` | infection | PublicHealthModule.Id | InfectionService.SetContactAsync |
| GET `/api/publichealth/immunisations` | PhAny | PublicHealthModule.Id | ImmunisationService.RecordsAsync |
| POST `/api/publichealth/immunisations` | immunise | PublicHealthModule.Id | ImmunisationService.RecordAsync |
| POST `/api/publichealth/immunisations/{id:guid}/correct` | immunise | PublicHealthModule.Id | ImmunisationService.CorrectAsync |
| GET `/api/publichealth/infections` | PhAny | PublicHealthModule.Id | InfectionService.InfectionsAsync |
| POST `/api/publichealth/infections` | infection | PublicHealthModule.Id | InfectionService.RecordAsync |
| GET `/api/publichealth/infections/stats` | PhAny | PublicHealthModule.Id | InfectionService.StatsAsync |
| POST `/api/publichealth/infections/{id:guid}/clear` | infection | PublicHealthModule.Id | InfectionService.ClearAsync |
| GET `/api/publichealth/infections/{id:guid}/contacts` | PhAny | PublicHealthModule.Id | InfectionService.ContactsAsync |
| POST `/api/publichealth/infections/{id:guid}/end-isolation` | infection | PublicHealthModule.Id | InfectionService.EndIsolationAsync |
| POST `/api/publichealth/infections/{id:guid}/isolate` | infection | PublicHealthModule.Id | InfectionService.IsolateAsync |
| POST `/api/publichealth/infections/{id:guid}/outbreak` | infection | PublicHealthModule.Id | InfectionService.LinkToOutbreakAsync |
| GET `/api/publichealth/meta` | PhAny | PublicHealthModule.Id | PublicHealthService.SettingsAsync, PublicHealthService.ConditionsAsync, ImmunisationService.VaccinesAsync |
| GET `/api/publichealth/notifications` | PhAny | PublicHealthModule.Id | PublicHealthService.NotificationsAsync |
| POST `/api/publichealth/notifications` | notify | PublicHealthModule.Id | PublicHealthService.NotifyAsync |
| POST `/api/publichealth/notifications/electronic` | notify | PublicHealthModule.Id | ElectronicReportingService.SendAsync, SecureExportService.ExportAsync |
| POST `/api/publichealth/notifications/file` | notify | PublicHealthModule.Id | PublicHealthService.NotificationFileAsync, SecureExportService.ExportAsync |
| POST `/api/publichealth/notifications/from-labs` | notify | PublicHealthModule.Id | ElectronicReportingService.FromLabsAsync |
| POST `/api/publichealth/notifications/{id:guid}/acknowledge` | notify | PublicHealthModule.Id | PublicHealthService.AcknowledgeAsync |
| POST `/api/publichealth/notifications/{id:guid}/sent` | notify | PublicHealthModule.Id | PublicHealthService.MarkSentAsync |
| POST `/api/publichealth/notifications/{id:guid}/withdraw` | notify | PublicHealthModule.Id | PublicHealthService.WithdrawAsync |
| GET `/api/publichealth/outbreaks` | PhAny | PublicHealthModule.Id | InfectionService.OutbreaksAsync |
| POST `/api/publichealth/outbreaks` | infection | PublicHealthModule.Id | InfectionService.SaveOutbreakAsync |
| POST `/api/publichealth/outbreaks/{id:guid}/close` | infection | PublicHealthModule.Id | InfectionService.CloseOutbreakAsync |
| POST `/api/publichealth/register/file` | PhManage | PublicHealthModule.Id | ImmunisationService.RegisterFileAsync, SecureExportService.ExportAsync |
| POST `/api/publichealth/register/response` | PhManage | PublicHealthModule.Id | ImmunisationService.ReadResponseAsync |
| PUT `/api/publichealth/settings` | PhManage | PublicHealthModule.Id | PublicHealthService.SaveSettingsAsync |
| POST `/api/publichealth/vaccines` | PhManage | PublicHealthModule.Id | ImmunisationService.SaveVaccineAsync |
| POST `/api/publichealth/vaccines/starter` | PhManage | PublicHealthModule.Id | ImmunisationService.LoadStarterAsync |
