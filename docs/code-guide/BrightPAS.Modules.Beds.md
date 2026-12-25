# BrightPAS.Modules.Beds

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Bed management and admissions (0.55.0, ADR 0072). Wards and beds with their state (free, occupied, being cleaned, closed), bed requests (from ED, theatre, clinics or direct), admission into a bed, moves between beds and wards, expected discharge dates and discharge – the patient administration "ADT" events – with the bed board, waits for a bed and occupancy figures. BrightPAS shows the beds; the bed manager decides who goes where.

## [BedService.cs](../../src/Modules/BrightPAS.Modules.Beds/BedService.cs)

| Name | Kind | Note |
|---|---|---|
| WardInput | record | Request body for POST /api/beds/wards. |
| BedInput | record | Request body for POST /api/beds/beds. |
| RequestInput | record | Input to BedService.RequestAsync. |
| DischargeInput | record | Request body for POST /api/beds/admissions/{id:guid}/discharge. |
| SettingsInput | record | Request body for PUT /api/beds/settings. |
| Occupant | record | Part of BedRow.Patient. |
| BedRow | record | Part of WardRow.BedList. |
| WardRow | record | Part of Board.Wards. |
| RequestRow | record | Part of Board.Requests. |
| Board | record | Returned by BedService.BoardAsync. |
| BedStats | record | Returned by BedService.StatsAsync. |
| BedService | class | Wards, beds and the admit / transfer / discharge (ADT) events (0.55.0, ADR 0072). |

## [BedsModel.cs](../../src/Modules/BrightPAS.Modules.Beds/BedsModel.cs)

| Name | Kind | Note |
|---|---|---|
| BedsModule | class | Bed management and admissions (0.55.0, ADR 0072). Wards and beds with their state (free, occupied, being cleaned, closed), bed requests (from ED, theatre, clinics or direct), admission into a bed, moves between beds and wards, expected discharge dates and discharge – the patient administration "ADT" events – with the bed board, waits for a bed and occupancy figures. BrightPAS shows the beds; the bed manager decides who goes where. |
| BedState | enum | Available: free and clean. Occupied: a patient is in it. Cleaning: patient gone, being cleaned. Closed: not to be used (reason given). |
| AdmissionSource | enum | Choices for RequestInput.Source and Admission.Source. |
| AdmissionStatus | enum | Requested: waiting for a bed. Admitted: in a bed. Discharged: left. Cancelled: request withdrawn. |
| DischargeDestination | enum | Choices for DischargeInput.Destination and Admission.Destination. |
| Ward | class | A ward with its beds. |
| Bed | class | A bed and its state now. |
| Admission | class | A patient's stay on a ward, from planned to discharged. |
| BedMove | class | Each time a patient goes into a bed (admission or move) – the ADT history. |
| BedsSettings | class | Settings and next admission number for bed management (one row). |
| BedsDbContext | class | Database tables of the Bed management and admissions module and how they are stored (keys, lengths, indexes). |
| BedsDbContextFactory | class | Lets the dotnet ef tool create BedsDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [beds.Admissions](../data-dictionary/beds.md#bedsadmissions)
- [beds.Beds](../data-dictionary/beds.md#bedsbeds)
- [beds.Moves](../data-dictionary/beds.md#bedsmoves)
- [beds.Settings](../data-dictionary/beds.md#bedssettings)
- [beds.Wards](../data-dictionary/beds.md#bedswards)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/beds/admissions/{id:guid}` | BedsAny | BedsModule.Id | BedService.GetAsync, BedService.MovesAsync |
| POST `/api/beds/admissions/{id:guid}/admit` | BedsWrite | BedsModule.Id | BedService.AdmitAsync, EdBedsLink.AfterAdmitAsync |
| POST `/api/beds/admissions/{id:guid}/cancel` | BedsWrite | BedsModule.Id | BedService.CancelRequestAsync |
| POST `/api/beds/admissions/{id:guid}/discharge` | BedsWrite | BedsModule.Id | BedService.DischargeAsync |
| POST `/api/beds/admissions/{id:guid}/expected` | BedsWrite | BedsModule.Id | BedService.ExpectedDischargeAsync |
| POST `/api/beds/admissions/{id:guid}/move` | BedsWrite | BedsModule.Id | BedService.TransferAsync |
| POST `/api/beds/beds` | BedsManage | BedsModule.Id | BedService.SaveBedAsync |
| POST `/api/beds/beds/{id:guid}/state` | BedsWrite | BedsModule.Id | BedService.SetBedStateAsync |
| GET `/api/beds/board` | BedsAny | BedsModule.Id | BedService.BoardAsync |
| GET `/api/beds/meta` | BedsAny | BedsModule.Id | BedService.SettingsAsync |
| GET `/api/beds/patient/{patientId:guid}` | BedsAny | BedsModule.Id | BedService.ForPatientAsync |
| POST `/api/beds/requests` | AnyOf(BedsRequest, BedsWrite) | BedsModule.Id | BedService.RequestAsync |
| GET `/api/beds/settings` | BedsManage | BedsModule.Id | BedService.SettingsAsync |
| PUT `/api/beds/settings` | BedsManage | BedsModule.Id | BedService.SaveSettingsAsync |
| GET `/api/beds/stats` | BedsAny | BedsModule.Id | BedService.StatsAsync |
| GET `/api/beds/wards` | BedsManage | BedsModule.Id | BedService.WardsAsync, BedService.BedsAsync |
| POST `/api/beds/wards` | BedsManage | BedsModule.Id | BedService.SaveWardAsync |
