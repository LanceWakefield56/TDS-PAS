# BrightPAS.Modules.Radiology

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Radiology information system (0.58.0, ADR 0075). Imaging rooms by modality, an examination list (modality, body part, minutes, contrast), orders from wards, clinics, ED and outside referrers, radiologist vetting (protocol or reject), booking into a room, arrival, examination done (radiographer, dose, contrast, pregnancy check for ionising examinations), report (findings, conclusion, critical result told to someone), addenda, reporting worklist with turnaround targets, and figures. When the imaging (PACS) module is licensed, booking an order makes the matching imaging request so images file by accession number.

## [RadiologyModel.cs](../../src/Modules/BrightPAS.Modules.Radiology/RadiologyModel.cs)

| Name | Kind | Note |
|---|---|---|
| RadiologyModule | class | Radiology information system (0.58.0, ADR 0075). Imaging rooms by modality, an examination list (modality, body part, minutes, contrast), orders from wards, clinics, ED and outside referrers, radiologist vetting (protocol or reject), booking into a room, arrival, examination done (radiographer, dose, contrast, pregnancy check for ionising examinations), report (findings, conclusion, critical result told to someone), addenda, reporting worklist with turnaround targets, and figures. When the imaging (PACS) module is licensed, booking an order makes the matching imaging request so images file by accession number. |
| Priority | enum | Choices for RisOrder.Priority and OrderInput.Priority. |
| OrderSource | enum | Choices for RisOrder.Source and OrderInput.Source. |
| OrderStatus | enum | Requested → Vetted (radiologist) → Booked → Arrived → Performed → Reported; or Rejected (at vetting) / Cancelled. |
| PregnancyCheck | enum | Pregnancy check before an ionising examination: not needed (not applicable), confirmed not pregnant, or pregnant/possibly pregnant with the radiologist's agreement. |
| RisRoom | class | A radiology room. |
| RisExam | class | An examination radiology offers. |
| RisOrder | class | A radiology order from request to report. |
| RisSettings | class | Settings and next number for radiology (one row). |
| RisDbContext | class | Database tables of the Radiology (RIS) module and how they are stored (keys, lengths, indexes). |
| RisDbContextFactory | class | Lets the dotnet ef tool create RisDbContext when a migration is made. Not used when BrightPAS runs. |

## [RadiologyService.cs](../../src/Modules/BrightPAS.Modules.Radiology/RadiologyService.cs)

| Name | Kind | Note |
|---|---|---|
| RoomInput | record | Request body for POST /api/radiology/rooms. |
| ExamInput | record | Request body for POST /api/radiology/exams. |
| OrderInput | record | Request body for POST /api/radiology/orders. |
| BookInput | record | Request body for POST /api/radiology/orders/{id:guid}/book. |
| PerformInput | record | Request body for POST /api/radiology/orders/{id:guid}/perform. |
| ReportInput | record | Request body for POST /api/radiology/orders/{id:guid}/report. |
| RisSettingsInput | record | Request body for PUT /api/radiology/settings. |
| OrderRow | record | Returned by RadiologyService.ListAsync, RadiologyService.ForPatientAsync and others. |
| RisStats | record | Returned by RadiologyService.StatsAsync. |
| RadiologyService | class | Radiology orders from request to verified report (0.58.0, ADR 0075). |

## Tables

- [ris.Exams](../data-dictionary/ris.md#risexams)
- [ris.Orders](../data-dictionary/ris.md#risorders)
- [ris.Rooms](../data-dictionary/ris.md#risrooms)
- [ris.Settings](../data-dictionary/ris.md#rissettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/radiology/exams` | RisManage | RadiologyModule.Id | RadiologyService.ExamsAsync |
| POST `/api/radiology/exams` | RisManage | RadiologyModule.Id | RadiologyService.SaveExamAsync |
| GET `/api/radiology/meta` | RisAny | RadiologyModule.Id | RadiologyService.SettingsAsync, RadiologyService.ExamsAsync, RadiologyService.RoomsAsync |
| GET `/api/radiology/orders` | RisAny | RadiologyModule.Id | RadiologyService.ListAsync |
| POST `/api/radiology/orders` | AnyOf(RisRequest, RisBook, RisManage) | RadiologyModule.Id | RadiologyService.OrderAsync |
| GET `/api/radiology/orders/{id:guid}` | RisAny | RadiologyModule.Id | RadiologyService.RowAsync |
| POST `/api/radiology/orders/{id:guid}/addendum` | RisReport | RadiologyModule.Id | RadiologyService.AddendumAsync |
| POST `/api/radiology/orders/{id:guid}/arrive` | AnyOf(RisBook, RisPerform, RisManage) | RadiologyModule.Id | RadiologyService.ArriveAsync |
| POST `/api/radiology/orders/{id:guid}/book` | book | RadiologyModule.Id | RadiologyService.BookAsync, RisPacsLink.AfterBookedAsync |
| POST `/api/radiology/orders/{id:guid}/cancel` | cancel | RadiologyModule.Id | RadiologyService.CancelAsync |
| POST `/api/radiology/orders/{id:guid}/perform` | RisPerform | RadiologyModule.Id | RadiologyService.PerformAsync |
| POST `/api/radiology/orders/{id:guid}/report` | RisReport | RadiologyModule.Id | RadiologyService.ReportAsync |
| POST `/api/radiology/orders/{id:guid}/vet` | RisReport | RadiologyModule.Id | RadiologyService.VetAsync |
| GET `/api/radiology/patient/{patientId:guid}` | RisAny | RadiologyModule.Id | RadiologyService.ForPatientAsync |
| GET `/api/radiology/rooms` | RisManage | RadiologyModule.Id | RadiologyService.RoomsAsync |
| POST `/api/radiology/rooms` | RisManage | RadiologyModule.Id | RadiologyService.SaveRoomAsync |
| GET `/api/radiology/settings` | RisManage | RadiologyModule.Id | RadiologyService.SettingsAsync |
| PUT `/api/radiology/settings` | RisManage | RadiologyModule.Id | RadiologyService.SaveSettingsAsync |
| GET `/api/radiology/stats` | RisAny | RadiologyModule.Id | RadiologyService.StatsAsync |
