# BrightPAS.Modules.Assets

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Assets & CSSD (spec 7.9, ADR 0025): equipment register with planned maintenance, test-and-tag and lockout; CSSD traceability to AS/NZS 5369:2023 (tray catalogue, washer/steriliser cycles with Belimed log import, parametric release, issue to case, recall by load, nonconformance/CAPA); endoscope traceability; loan sets; stock, implants and purchasing (draft orders, goods receipt, invoice matching, Xero bills).

## [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs)

| Name | Kind | Note |
|---|---|---|
| AssetsModule | class | Assets & CSSD (spec 7.9, ADR 0025): equipment register with planned maintenance, test-and-tag and lockout; CSSD traceability to AS/NZS 5369:2023 (tray catalogue, washer/steriliser cycles with Belimed log import, parametric release, issue to case, recall by load, nonconformance/CAPA); endoscope traceability; loan sets; stock, implants and purchasing (draft orders, goods receipt, invoice matching, Xero bills). |
| EquipmentCategory | enum | Choices for Equipment.Category and EquipmentEdit.Category. |
| RiskClass | enum | Choices for Equipment.Risk and EquipmentEdit.Risk. |
| EquipmentStatus | enum | Choices for Equipment.Status. |
| MaintenanceKind | enum | Choices for MaintenancePlan.Kind, MaintenanceRecord.Kind, PlanEdit.Kind and others. |
| Supplier | class | A company that supplies stock, equipment or loan sets. |
| Equipment | class | An item of equipment: electromedical devices, washers, sterilisers, endoscopes, monitors, towers, furniture. |
| MaintenancePlan | class | A recurring check: PPM, calibration, test-and-tag (AS/NZS 3760), biomedical safety, validation. |
| MaintenanceRecord | class | One service, test or repair of a piece of equipment. A failed safety test locks the equipment out. |
| TrayStatus | enum | Choices for TrayInstance.Status. |
| CycleKind | enum | Choices for Cycle.Kind and CycleEdit.Kind. |
| CycleRelease | enum | Choices for Cycle.Release. |
| IndicatorResult | enum | Choices for Cycle.ChemicalIndicator, Cycle.BiologicalIndicator, CycleEdit.ChemicalIndicator and others. |
| TraySet | class | A tray or set in the catalogue, with its contents list (count sheet). |
| TrayItem | class | One line of a tray's count sheet. |
| TrayInstance | class | A physical tray/pack with its own barcode (several trays may share a catalogue entry). |
| Cycle | class | One washer, steriliser or AER cycle (a load), entered by hand or imported from the machine's log. |
| CycleItem | class | What was in the load: a tray (by barcode) or a described item (steri packs, misc devices). |
| TrayIssue | class | A sterile tray issued to a theatre case: the set-to-patient link used for recalls. |
| ScopeEventKind | enum | Choices for ScopeEvent.Kind and ScopeEventEdit.Kind. |
| ScopeEvent | class | Endoscope history: use on a patient, leak test, manual clean, AER cycle, drying cabinet, microbiology, repair. |
| LoanStatus | enum | Choices for LoanSet.Status. |
| LoanSet | class | An instrument set borrowed from a supplier for a case, from expected to returned. |
| NcStatus | enum | Choices for Nonconformance.Status. |
| Nonconformance | class | Nonconformance with corrective and preventive action (CAPA). |
| StockItem | class | A product kept in stock or implanted. |
| StockLot | class | The quantity on hand of one lot of a stock item. |
| MovementKind | enum | Choices for StockMovement.Kind. |
| StockMovement | class | One movement of stock in or out. Stock on hand always equals the sum of the movements. |
| ImplantRecord | class | Patient-level implant record (for manufacturer recalls and the implant registry). |
| PoStatus | enum | Choices for PurchaseOrder.Status. |
| PurchaseOrder | class | An order to a supplier for stock. |
| PurchaseOrderLine | class | One item on a purchase order. |
| SupplierInvoice | class | The supplier's invoice, matched to the order and exported to Xero as a bill. |
| AssetsSettings | class | Settings and next reference numbers for equipment, CSSD and stock (one row). |
| AssetsDbContext | class | Database tables of the Assets & CSSD module and how they are stored (keys, lengths, indexes). |
| AssetsDbContextFactory | class | Lets the dotnet ef tool create AssetsDbContext when a migration is made. Not used when BrightPAS runs. |

## [CssdService.cs](../../src/Modules/BrightPAS.Modules.Assets/CssdService.cs)

| Name | Kind | Note |
|---|---|---|
| TraySetEdit | record | Request body for POST /api/assets/tray-sets. |
| TrayItemEdit | record | Part of TraySetEdit.Items. |
| CycleEdit | record | Request body for POST /api/assets/cycles. |
| CycleItemEdit | record | Input to CssdService.AddContentsAsync. |
| ParsedLog | record | Returned by CssdService.ParseMachineLog. |
| CycleRow | record | Returned by CssdService.CyclesAsync and CssdService.ToRow. |
| TrayRow | record | Returned by CssdService.TraysAsync. |
| IssueRow | record | Returned by CssdService.IssueAsync, CssdService.IssuesAsync and others, and passed to AssetsEndpoints.DescribeAsync. |
| ScopeRow | record | Returned by CssdService.ScopesAsync. |
| ScopeEventEdit | record | Request body for POST /api/assets/scopes/events. |
| LoanEdit | record | Request body for POST /api/assets/loans. |
| NcEdit | record | Request body for POST /api/assets/nonconformances. |
| CssdDashboard | record | Returned by CssdService.DashboardAsync. |
| CssdService | class | Sterile services traceability (AS/NZS 5369:2023): tray catalogue and barcoded trays, washer/steriliser/AER cycles (entered or imported from the machine log), parametric release, packing, issue to a theatre case, return, recall by load; endoscope reprocessing; loan sets; nonconformance/CAPA. |

## [EquipmentService.cs](../../src/Modules/BrightPAS.Modules.Assets/EquipmentService.cs)

| Name | Kind | Note |
|---|---|---|
| SupplierEdit | record | Request body for POST /api/assets/suppliers. |
| EquipmentEdit | record | Request body for POST /api/assets/equipment. |
| PlanEdit | record | Request body for POST /api/assets/equipment/plans. |
| MaintenanceEdit | record | Request body for POST /api/assets/equipment/maintenance. |
| EquipmentRow | record | Returned by EquipmentService.ListAsync and EquipmentService.Row. |
| DueRow | record | Returned by EquipmentService.DueAsync. |
| EquipmentService | class | Equipment register, planned maintenance (PPM, calibration, test-and-tag, biomedical checks) and out-of-service lockout. |

## [SteriliserLog.cs](../../src/Modules/BrightPAS.Modules.Assets/SteriliserLog.cs)

| Name | Kind | Note |
|---|---|---|
| CurvePoint | record | One sample of a steriliser cycle record: elapsed seconds, chamber temperature (°C) and chamber pressure (kPa absolute). |
| SteriliserRecord | record | What was read from a steriliser cycle record, including the plateau checks used for parametric release. |
| SteriliserLog | class | The steriliser cycle record TDS's steam steriliser writes to USB / its network folder (CSV, one value per line, then the curve as "temperature;aux;pressure" rows). Layout read from real TDS files (Sterilizer 1, 250 L, cycles 00000217–00000218, June 2026): 1 program, 2 ?, 3 site, 4 steriliser name, 5 model, 6 chamber litres, 7 operator, 8 cycle number, 9 start time, 10 end time, 11 date (dd/MM/yyyy), 12 set temperature (0.1 °C), 13 set hold (mmss), 14 maximum and 15 minimum temperature in the hold (0.1 °C), 16 result text ("[VAL] Cycle Passed"), 17 error code, 18 "IO"; curve rows: temperature (0.1 °C); a second value BrightPAS does not use; chamber pressure (mbar absolute). The steriliser's own result is kept; BrightPAS adds its own plateau checks (AS/NZS 4187 / EN 285 style): time at or above the set temperature, the plateau inside the band (set to set + 3 °C), and that measured temperature agrees with the saturated-steam temperature for the measured pressure within 2 °C (air or superheat would show as a difference). The column meanings should be confirmed with the steriliser supplier. |

## [StockService.cs](../../src/Modules/BrightPAS.Modules.Assets/StockService.cs)

| Name | Kind | Note |
|---|---|---|
| StockItemEdit | record | Request body for POST /api/assets/stock. |
| StockRow | record | Returned by StockService.ItemsAsync. |
| UseRequest | record | Request body for POST /api/assets/stock/use. |
| ImplantRequest | record | Request body for POST /api/assets/implants. |
| ReceiptLine | record | Input to StockService.ReceiveAsync. |
| InvoiceRequest | record | Request body for POST /api/assets/orders/{id:guid}/invoices. |
| OrderLineEdit | record | Input to StockService.CreateOrderAsync. |
| OrderRow | record | Returned by StockService.OrdersAsync. |
| OrderLineRow | record | Part of OrderRow.Items. |
| StockService | class | Consumables and implants (stock levels, reorder points, lot/batch and expiry, use on a case, patient implant records for recalls) and purchasing: reorder alerts create draft orders per supplier for approval; goods receipting records lot and expiry; supplier invoices are matched to the order and exported to Xero as bills. |

## Tables

- [assets.CycleItems](../data-dictionary/assets.md#assetscycleitems)
- [assets.Cycles](../data-dictionary/assets.md#assetscycles)
- [assets.Equipment](../data-dictionary/assets.md#assetsequipment)
- [assets.Implants](../data-dictionary/assets.md#assetsimplants)
- [assets.LoanSets](../data-dictionary/assets.md#assetsloansets)
- [assets.MaintenancePlans](../data-dictionary/assets.md#assetsmaintenanceplans)
- [assets.MaintenanceRecords](../data-dictionary/assets.md#assetsmaintenancerecords)
- [assets.Nonconformances](../data-dictionary/assets.md#assetsnonconformances)
- [assets.PurchaseOrderLines](../data-dictionary/assets.md#assetspurchaseorderlines)
- [assets.PurchaseOrders](../data-dictionary/assets.md#assetspurchaseorders)
- [assets.ScopeEvents](../data-dictionary/assets.md#assetsscopeevents)
- [assets.Settings](../data-dictionary/assets.md#assetssettings)
- [assets.StockItems](../data-dictionary/assets.md#assetsstockitems)
- [assets.StockLots](../data-dictionary/assets.md#assetsstocklots)
- [assets.StockMovements](../data-dictionary/assets.md#assetsstockmovements)
- [assets.SupplierInvoices](../data-dictionary/assets.md#assetssupplierinvoices)
- [assets.Suppliers](../data-dictionary/assets.md#assetssuppliers)
- [assets.TrayIssues](../data-dictionary/assets.md#assetstrayissues)
- [assets.TrayItems](../data-dictionary/assets.md#assetstrayitems)
- [assets.TraySets](../data-dictionary/assets.md#assetstraysets)
- [assets.Trays](../data-dictionary/assets.md#assetstrays)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/assets/cycles` | AssetsView | AssetsModule.Id | CssdService.CyclesAsync |
| POST `/api/assets/cycles` | CssdProcess | AssetsModule.Id | CssdService.CreateCycleAsync |
| POST `/api/assets/cycles/import` | CssdProcess | AssetsModule.Id | CssdService.CreateCycleAsync |
| GET `/api/assets/cycles/{id:guid}` | AssetsView | AssetsModule.Id | CssdService.CycleAsync, CssdService.TraysAsync, CssdService.CyclesAsync |
| POST `/api/assets/cycles/{id:guid}/contents` | CssdProcess | AssetsModule.Id | CssdService.AddContentsAsync |
| POST `/api/assets/cycles/{id:guid}/indicators` | CssdProcess | AssetsModule.Id | CssdService.UpdateIndicatorsAsync |
| POST `/api/assets/cycles/{id:guid}/recall` | CssdRelease | AssetsModule.Id | CssdService.RecallAsync |
| POST `/api/assets/cycles/{id:guid}/release` | CssdRelease | AssetsModule.Id | CssdService.ReleaseAsync |
| GET `/api/assets/dashboard` | AssetsView | AssetsModule.Id | EquipmentService.DueAsync, StockService.ItemsAsync, EquipmentService.ListAsync |
| GET `/api/assets/equipment` | AssetsView | AssetsModule.Id | EquipmentService.ListAsync |
| POST `/api/assets/equipment` | AssetsManage | AssetsModule.Id | EquipmentService.SaveAsync |
| POST `/api/assets/equipment/maintenance` | AssetsManage | AssetsModule.Id | EquipmentService.RecordAsync |
| POST `/api/assets/equipment/plans` | AssetsManage | AssetsModule.Id | EquipmentService.SavePlanAsync |
| GET `/api/assets/equipment/{id:guid}` | AssetsView | AssetsModule.Id | EquipmentService.GetAsync, EquipmentService.PlansAsync, EquipmentService.HistoryAsync |
| POST `/api/assets/equipment/{id:guid}/lockout` | AssetsView | AssetsModule.Id | EquipmentService.LockOutAsync |
| POST `/api/assets/equipment/{id:guid}/retire` | AssetsManage | AssetsModule.Id | EquipmentService.RetireAsync |
| POST `/api/assets/equipment/{id:guid}/return` | AssetsManage | AssetsModule.Id | EquipmentService.ReturnToServiceAsync |
| GET `/api/assets/implants` | AssetsView | AssetsModule.Id | StockService.ImplantsAsync |
| POST `/api/assets/implants` | StockManage | AssetsModule.Id | StockService.RecordImplantAsync |
| POST `/api/assets/invoices/{id:guid}/accept` | PurchasingApprove | AssetsModule.Id | StockService.ApproveMismatchAsync |
| GET `/api/assets/loans` | AssetsView | AssetsModule.Id | CssdService.LoansAsync |
| POST `/api/assets/loans` | CssdProcess | AssetsModule.Id | CssdService.SaveLoanAsync |
| POST `/api/assets/loans/{id:guid}/advance` | CssdProcess | AssetsModule.Id | CssdService.AdvanceLoanAsync |
| GET `/api/assets/maintenance/due` | AssetsView | AssetsModule.Id | EquipmentService.DueAsync |
| GET `/api/assets/nonconformances` | AssetsView | AssetsModule.Id | CssdService.NonconformancesAsync |
| POST `/api/assets/nonconformances` | CssdProcess | AssetsModule.Id | CssdService.RaiseAsync |
| POST `/api/assets/nonconformances/{id:guid}/close` | CssdRelease | AssetsModule.Id | CssdService.CloseNcAsync |
| GET `/api/assets/orders` | AssetsView | AssetsModule.Id | StockService.OrdersAsync |
| POST `/api/assets/orders` | StockManage | AssetsModule.Id | StockService.CreateOrderAsync |
| POST `/api/assets/orders/reorder` | StockManage | AssetsModule.Id | StockService.DraftReordersAsync |
| POST `/api/assets/orders/{id:guid}/approve` | PurchasingApprove | AssetsModule.Id | StockService.SetOrderStatusAsync |
| POST `/api/assets/orders/{id:guid}/invoices` | PurchasingApprove | AssetsModule.Id | StockService.AddInvoiceAsync |
| POST `/api/assets/orders/{id:guid}/receive` | StockManage | AssetsModule.Id | StockService.ReceiveAsync |
| POST `/api/assets/orders/{id:guid}/status` | StockManage | AssetsModule.Id | StockService.SetOrderStatusAsync |
| GET `/api/assets/scopes` | AssetsView | AssetsModule.Id | CssdService.ScopesAsync |
| POST `/api/assets/scopes/events` | CssdProcess | AssetsModule.Id | CssdService.RecordScopeEventAsync |
| GET `/api/assets/scopes/{id:guid}/history` | AssetsView | AssetsModule.Id | CssdService.ScopeHistoryAsync |
| GET `/api/assets/settings` | AssetsView | AssetsModule.Id | EquipmentService.SettingsAsync |
| PUT `/api/assets/settings` | AssetsManage | AssetsModule.Id | EquipmentService.UpdateSettingsAsync |
| GET `/api/assets/stock` | AssetsView | AssetsModule.Id | StockService.ItemsAsync |
| POST `/api/assets/stock` | AssetsManage | AssetsModule.Id | StockService.SaveItemAsync |
| POST `/api/assets/stock/lots/{id:guid}/adjust` | StockManage | AssetsModule.Id | StockService.AdjustAsync |
| POST `/api/assets/stock/use` | StockManage | AssetsModule.Id | StockService.UseAsync |
| GET `/api/assets/stock/{id:guid}/lots` | AssetsView | AssetsModule.Id | StockService.LotsAsync |
| GET `/api/assets/suppliers` | AssetsView | AssetsModule.Id | EquipmentService.SuppliersAsync |
| POST `/api/assets/suppliers` | AssetsManage | AssetsModule.Id | EquipmentService.SaveSupplierAsync |
| GET `/api/assets/trace` | AssetsView | AssetsModule.Id | CssdService.FindTrayAsync, CssdService.IssuesAsync |
| GET `/api/assets/tray-sets` | AssetsView | AssetsModule.Id | CssdService.TraySetsAsync |
| POST `/api/assets/tray-sets` | AssetsManage | AssetsModule.Id | CssdService.SaveTraySetAsync |
| POST `/api/assets/tray-sets/{id:guid}/trays` | AssetsManage | AssetsModule.Id | CssdService.AddTraysAsync |
| GET `/api/assets/trays` | AssetsView | AssetsModule.Id | CssdService.TraysAsync |
| POST `/api/assets/trays/issue` | CssdProcess | AssetsModule.Id | CssdService.IssueAsync |
| POST `/api/assets/trays/pack` | CssdProcess | AssetsModule.Id | CssdService.PackAsync |
| POST `/api/assets/trays/return` | CssdProcess | AssetsModule.Id | CssdService.ReturnDirtyAsync |
| GET `/api/assets/trays/{id:guid}/label` | CssdProcess | AssetsModule.Id | CssdService.TrayLabelZplAsync |
| POST `/api/assets/trays/{id:guid}/print` | CssdProcess | AssetsModule.Id | CssdService.TrayLabelZplAsync |
| POST `/api/assets/xero/bills` | PurchasingApprove | AssetsModule.Id | StockService.XeroBillsCsvAsync |
