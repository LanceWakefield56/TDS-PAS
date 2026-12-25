# BrightPAS.Modules.Pharmacy

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Pharmacy (0.57.0, ADR 0074). The pharmacy's own stock list (items with form, strength, unit, controlled flag and reorder level), stock locations (pharmacy store, ward and theatre cupboards), batches with expiry dates and stock on hand per location and batch. Every stock change is a movement (received, moved, dispensed, wasted, count adjusted); controlled drugs need a second person and keep a running register. Dispensing requests from wards, discharge, clinics and ED go through a pharmacist check, are dispensed first-expiry-first-out and collected. Stock alerts: below reorder level, expiring soon, expired.

## [PharmacyModel.cs](../../src/Modules/BrightPAS.Modules.Pharmacy/PharmacyModel.cs)

| Name | Kind | Note |
|---|---|---|
| PharmacyModule | class | Pharmacy (0.57.0, ADR 0074). The pharmacy's own stock list (items with form, strength, unit, controlled flag and reorder level), stock locations (pharmacy store, ward and theatre cupboards), batches with expiry dates and stock on hand per location and batch. Every stock change is a movement (received, moved, dispensed, wasted, count adjusted); controlled drugs need a second person and keep a running register. Dispensing requests from wards, discharge, clinics and ED go through a pharmacist check, are dispensed first-expiry-first-out and collected. Stock alerts: below reorder level, expiring soon, expired. |
| LocationKind | enum | Choices for PharmLocation.Kind and LocationInput.Kind. |
| MovementKind | enum | Stock in (Receive, AdjustUp), out (Dispense, Waste, AdjustDown) or between locations (Transfer). |
| RequestSource | enum | Choices for DispenseRequest.Source and RequestInput.Source. |
| RequestStatus | enum | Requested → Checked (pharmacist) → Dispensed → Collected; or Rejected (at the check) / Cancelled. |
| PharmItem | class | A medicine or product stocked by the pharmacy. |
| PharmLocation | class | A place that holds pharmacy stock. |
| PharmBatch | class | A batch of a pharmacy item with its expiry date. |
| PharmStock | class | The quantity of a batch held in one place. |
| PharmMovement | class | One movement of pharmacy stock. Lines are never changed. |
| DispenseRequest | class | A request to the pharmacy to dispense an item. |
| PharmSettings | class | Settings and next number for the pharmacy (one row). |
| PharmDbContext | class | Database tables of the Pharmacy module and how they are stored (keys, lengths, indexes). |
| PharmDbContextFactory | class | Lets the dotnet ef tool create PharmDbContext when a migration is made. Not used when BrightPAS runs. |

## [PharmacyService.cs](../../src/Modules/BrightPAS.Modules.Pharmacy/PharmacyService.cs)

| Name | Kind | Note |
|---|---|---|
| ItemInput | record | Request body for POST /api/pharmacy/items. |
| LocationInput | record | Request body for POST /api/pharmacy/locations. |
| ReceiveInput | record | Request body for POST /api/pharmacy/stock/receive. |
| TransferInput | record | Request body for POST /api/pharmacy/stock/transfer. |
| WasteInput | record | Request body for POST /api/pharmacy/stock/waste. |
| CountInput | record | Request body for POST /api/pharmacy/stock/count. |
| RequestInput | record | Request body for POST /api/pharmacy/requests. |
| PharmSettingsInput | record | Request body for PUT /api/pharmacy/settings. |
| BatchRow | record | Part of StockRow.Batches. |
| StockRow | record | Returned by PharmacyService.StockAsync, and passed to PharmacyService.LabelOf. |
| RequestRow | record | Returned by PharmacyService.QueueAsync, PharmacyService.ForPatientAsync and others. |
| RegisterLine | record | Returned by PharmacyService.RegisterAsync. |
| PharmAlert | record | Returned by PharmacyService.AlertsAsync. |
| PharmStats | record | Returned by PharmacyService.StatsAsync. |
| PharmacyService | class | Pharmacy stock, movements, controlled drug register and dispensing (0.57.0, ADR 0074). |

## Tables

- [pharm.Batches](../data-dictionary/pharm.md#pharmbatches)
- [pharm.Items](../data-dictionary/pharm.md#pharmitems)
- [pharm.Locations](../data-dictionary/pharm.md#pharmlocations)
- [pharm.Movements](../data-dictionary/pharm.md#pharmmovements)
- [pharm.Requests](../data-dictionary/pharm.md#pharmrequests)
- [pharm.Settings](../data-dictionary/pharm.md#pharmsettings)
- [pharm.Stock](../data-dictionary/pharm.md#pharmstock)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/pharmacy/alerts` | PharmAny | PharmacyModule.Id | PharmacyService.AlertsAsync |
| GET `/api/pharmacy/items` | PharmManage | PharmacyModule.Id | PharmacyService.ItemsAsync |
| POST `/api/pharmacy/items` | PharmManage | PharmacyModule.Id | PharmacyService.SaveItemAsync |
| GET `/api/pharmacy/locations` | PharmManage | PharmacyModule.Id | PharmacyService.LocationsAsync |
| POST `/api/pharmacy/locations` | PharmManage | PharmacyModule.Id | PharmacyService.SaveLocationAsync |
| GET `/api/pharmacy/meta` | PharmAny | PharmacyModule.Id | PharmacyService.SettingsAsync, PharmacyService.ItemsAsync, PharmacyService.LocationsAsync |
| GET `/api/pharmacy/patient/{patientId:guid}` | PharmAny | PharmacyModule.Id | PharmacyService.ForPatientAsync |
| GET `/api/pharmacy/queue` | PharmAny | PharmacyModule.Id | PharmacyService.QueueAsync |
| GET `/api/pharmacy/register` | pharmacy | PharmacyModule.Id | PharmacyService.RegisterAsync |
| POST `/api/pharmacy/requests` | anyAct | PharmacyModule.Id | PharmacyService.RequestAsync |
| POST `/api/pharmacy/requests/{id:guid}/cancel` | anyAct | PharmacyModule.Id | PharmacyService.CancelAsync |
| POST `/api/pharmacy/requests/{id:guid}/check` | PharmCheck | PharmacyModule.Id | PharmacyService.CheckAsync |
| POST `/api/pharmacy/requests/{id:guid}/collect` | anyAct | PharmacyModule.Id | PharmacyService.CollectAsync |
| POST `/api/pharmacy/requests/{id:guid}/dispense` | staff | PharmacyModule.Id | PharmacyService.DispenseAsync |
| GET `/api/pharmacy/settings` | PharmManage | PharmacyModule.Id | PharmacyService.SettingsAsync |
| PUT `/api/pharmacy/settings` | PharmManage | PharmacyModule.Id | PharmacyService.SaveSettingsAsync |
| GET `/api/pharmacy/stats` | PharmAny | PharmacyModule.Id | PharmacyService.StatsAsync |
| GET `/api/pharmacy/stock` | PharmAny | PharmacyModule.Id | PharmacyService.StockAsync |
| POST `/api/pharmacy/stock/count` | staff | PharmacyModule.Id | PharmacyService.CountAsync |
| POST `/api/pharmacy/stock/receive` | staff | PharmacyModule.Id | PharmacyService.ReceiveAsync |
| POST `/api/pharmacy/stock/transfer` | staff | PharmacyModule.Id | PharmacyService.TransferAsync |
| POST `/api/pharmacy/stock/waste` | staff | PharmacyModule.Id | PharmacyService.WasteAsync |
