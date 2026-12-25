# Schema `assets`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## assets.CycleItems

What was in the load: a tray (by barcode) or a described item (steri packs, misc devices).

Patient information: **No link**. Class `CycleItem` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| CycleId | uniqueidentifier | No link | Link to assets.Cycles. |
| TrayInstanceId | uniqueidentifier | Yes | Or Description + Quantity for packs/devices. → assets.Trays. |
| Description | nvarchar(200) | Yes | Longer description shown to users. |
| Quantity | int | No link | How many. |

- Index: CycleId
- Index: TrayInstanceId

**Rules and history.** **assets.CycleItems**: CycleId, TrayInstanceId (or Description + Quantity for packs/devices). I

## assets.Cycles

One washer, steriliser or AER cycle (a load), entered by hand or imported from the machine's log.

Patient information: **No link**. Class `Cycle` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| LoadNumber | nvarchar(30) | No link | Unique, W/S/L/A + yyMMdd-nnn. |
| MachineId | uniqueidentifier | No link | Link to assets.Equipment. |
| Kind | nvarchar(20) | No link | Wash, Steam, LowTemperature, Aer. Values: Wash, Steam, LowTemperature, Aer. |
| MachineCycleNumber | nvarchar(40) | Yes | Cycle number printed by the machine. |
| Program | nvarchar(80) | Yes | Machine program used. |
| StartedAt | datetimeoffset | No link | When it started. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| MaxTemperatureC | decimal(6,2) | Yes | Highest temperature reached, in °C. |
| HoldSeconds | int | Yes | Seconds held at temperature. |
| PressureKpa | decimal(8,2) | Yes | Pressure in kPa. |
| A0 | int | Yes | Washer-disinfector A0 value (ISO 15883). |
| MachinePassed | bit | No link | The machine reported the cycle completed without fault. |
| ChemicalIndicator | nvarchar(10) | No link | Result of the chemical indicator. Values: NotUsed, Pending, Pass, Fail. |
| BiologicalIndicator | nvarchar(10) | No link | NotUsed, Pending, Pass, Fail. Values: NotUsed, Pending, Pass, Fail. |
| BowieDickTest | bit | No link | True for a Bowie-Dick (air removal) test cycle. |
| Release | nvarchar(10) | No link | Pending, Released, Failed. Values: Pending, Released, Failed. |
| ReleasedBy | nvarchar(100) | Yes | User who released it. |
| ReleasedAt | datetimeoffset | Yes | When it was released. |
| ReleaseNote | nvarchar(500) | Yes | Note written when the load was released or failed. |
| Operator | nvarchar(100) | No link | Person who ran the machine. |
| Source | nvarchar(200) | No link | "Manual" or the file name of the imported machine log. |
| RawLog | nvarchar(max) | Yes | The machine log as received (kept for audit). |

- Index: MachineId, StartedAt
- Index: Release
- Unique: LoadNumber

**Rules and history.** **assets.Cycles**: LoadNumber (unique, W/S/L/A + yyMMdd-nnn), MachineId → Equipment, Kind (Wash, Steam, LowTemperature, Aer), MachineCycleNumber, Program, StartedAt, EndedAt, MaxTemperatureC, HoldSeconds, PressureKpa, A0, MachinePassed, ChemicalIndicator / BiologicalIndicator (NotUsed, Pending, Pass, Fail), BowieDickTest, Release (Pending, Released, Failed), ReleasedBy/At, ReleaseNote, Operator, Source ("Manual" or log file name), RawLog (machine log as received). I

## assets.Equipment

An item of equipment: electromedical devices, washers, sterilisers, endoscopes, monitors, towers, furniture.

Patient information: **No link**. Class `Equipment` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| AssetNumber | nvarchar(40) | No link | Unique, upper case. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Category | nvarchar(20) | No link | Electromedical, Monitor, Washer, Steriliser, Aer, DryingCabinet, Endoscope, EndoscopyTower, Instrument, Furniture, It, Other. Values: Electromedical, Washer, Steriliser, Aer, DryingCabinet, Endoscope, Instrument, Furniture, It, Other, Monitor, EndoscopyTower. |
| Make | nvarchar(80) | Yes | Maker. |
| Model | nvarchar(80) | Yes | Model name. |
| SerialNumber | nvarchar(80) | Yes | Serial number. |
| LocationId | uniqueidentifier | Yes | Room it lives in (core.Locations), when it has a fixed place. |
| Owner | nvarchar(100) | Yes | Department or company that owns it. |
| SupplierId | uniqueidentifier | Yes | Link to assets.Suppliers. |
| PurchasedOn | date | Yes | Date it was purchased. |
| Value | decimal(12,2) | Yes | The value. |
| WarrantyUntil | date | Yes | Last day of the warranty. |
| Risk | nvarchar(10) | No link | Low/Medium/High. Values: Low, Medium, High. |
| Status | nvarchar(20) | No link | InService/OutOfService/Retired. Values: InService, OutOfService, Retired. |
| OutOfServiceReason | nvarchar(300) | Yes | Why it is out of service. |
| LockedOutBy | nvarchar(100) | Yes | User or check that locked it out. |
| LockedOutAt | datetimeoffset | Yes | When it was locked out. |
| NetworkAddress | nvarchar(100) | Yes | Network address of a device that talks to BrightPAS (monitor, endoscopy tower, washer) – used by the device integration. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| CreatedAt | datetimeoffset | No link | When the row was created. |

- Index: Category
- Index: LocationId
- Index: SerialNumber
- Index: SupplierId
- Unique: AssetNumber

**Rules and history.** **assets.Equipment**: AssetNumber (unique, upper case), Name, Category (Electromedical, Monitor, Washer, Steriliser, Aer, DryingCabinet, Endoscope, EndoscopyTower, Instrument, Furniture, It, Other), Make, Model, SerialNumber, LocationId, Owner, SupplierId, PurchasedOn, Value, WarrantyUntil, Risk (Low/Medium/High), Status (InService/OutOfService/Retired), OutOfServiceReason, LockedOutBy/At, NetworkAddress (devices that connect to BrightPAS), Notes, CreatedAt. I

## assets.Implants

Patient-level implant record (for manufacturer recalls and the implant registry).

Patient information: **Yes**. Class `ImplantRecord` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| StockItemId | uniqueidentifier | No link | Link to assets.StockItems. |
| LotId | uniqueidentifier | Yes | Link to assets.StockLots. |
| Lot | nvarchar(60) | No link | Lot number from the pack. |
| SerialNumber | nvarchar(60) | Yes | Serial number from the pack. |
| Manufacturer | nvarchar(100) | Yes | Maker of the implant. |
| Site | nvarchar(100) | Yes | Where in the body it was placed. |
| ImplantedOn | date | No link | Date it was implanted. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |

- Index: BookingId
- Index: LotId
- Index: PatientId
- Index: StockItemId, Lot

**Rules and history.** **assets.Implants**: PatientId, BookingId, StockItemId, LotId, Lot, SerialNumber, Manufacturer, Site, ImplantedOn, RecordedBy/At – implant registry for recalls. R

## assets.LoanSets

An instrument set borrowed from a supplier for a case, from expected to returned.

Patient information: **Yes**. Class `LoanSet` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(30) | No link | Unique. |
| SupplierId | uniqueidentifier | Yes | Link to assets.Suppliers. |
| Description | nvarchar(300) | No link | Longer description shown to users. |
| ItemCount | int | No link | Number of items in the set. |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| Status | nvarchar(20) | No link | Expected, Received, Checked, Reprocessed, Used, Returned. Values: Expected, Received, Checked, Reprocessed, Used, Returned. |
| ReceivedAt | datetimeoffset | Yes | When BrightPAS received it. |
| CheckedBy | nvarchar(100) | Yes | User who checked it. |
| CheckNotes | nvarchar(500) | Yes | What was found when it was checked in. |
| CycleId | uniqueidentifier | Yes | Link to assets.Cycles. |
| ReturnedAt | datetimeoffset | Yes | When it was returned. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

- Index: BookingId
- Index: CycleId
- Index: Status
- Index: SupplierId
- Unique: Number

**Rules and history.** **assets.LoanSets**: Number (unique), SupplierId, Description, ItemCount, BookingId, Status (Expected, Received, Checked, Reprocessed, Used, Returned), ReceivedAt, CheckedBy, CheckNotes, CycleId, ReturnedAt, UpdatedAt. I

## assets.MaintenancePlans

A recurring check: PPM, calibration, test-and-tag (AS/NZS 3760), biomedical safety, validation.

Patient information: **No link**. Class `MaintenancePlan` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EquipmentId | uniqueidentifier | No link | Link to assets.Equipment. |
| Kind | nvarchar(20) | No link | Ppm, Calibration, TestAndTag, BiomedicalSafety, Validation. Values: Ppm, Calibration, TestAndTag, BiomedicalSafety, Validation, Repair. |
| IntervalMonths | int | No link | Months between services. |
| NextDue | date | No link | Next date it is due. |
| DoneBy | nvarchar(100) | Yes | User who done it. |

- Index: NextDue
- Unique: EquipmentId, Kind

**Rules and history.** **assets.MaintenancePlans** (EquipmentId, Kind) unique: Kind (Ppm, Calibration, TestAndTag, BiomedicalSafety, Validation), IntervalMonths, NextDue, DoneBy. I

## assets.MaintenanceRecords

One service, test or repair of a piece of equipment. A failed safety test locks the equipment out.

Patient information: **No link**. Class `MaintenanceRecord` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EquipmentId | uniqueidentifier | No link | Link to assets.Equipment. |
| Kind | nvarchar(20) | No link | + Repair. Values: Ppm, Calibration, TestAndTag, BiomedicalSafety, Validation, Repair. |
| DoneOn | date | No link | Date it was done. |
| DoneBy | nvarchar(100) | No link | User who done it. |
| Passed | bit | No link | True when the check was passed. |
| TagNumber | nvarchar(40) | Yes | Number on the test tag. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |

- Index: EquipmentId, DoneOn

**Rules and history.** **assets.MaintenanceRecords**: EquipmentId, Kind (+ Repair), DoneOn, DoneBy, Passed, TagNumber, Notes, RecordedBy/At. A failed test-and-tag, biomedical check or calibration locks the equipment out. I

## assets.Nonconformances

Nonconformance with corrective and preventive action (CAPA).

Patient information: **No link**. Class `Nonconformance` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique. |
| RaisedOn | date | No link | Date it was raised. |
| RaisedBy | nvarchar(100) | No link | User who raised it. |
| Category | nvarchar(60) | No link | Group it is listed under. |
| Description | nvarchar(2000) | No link | Longer description shown to users. |
| CycleId | uniqueidentifier | Yes | Link to assets.Cycles. |
| TrayInstanceId | uniqueidentifier | Yes | Link to assets.Trays. |
| EquipmentId | uniqueidentifier | Yes | Link to assets.Equipment. |
| ImmediateAction | nvarchar(1000) | Yes | What was done straight away. |
| RootCause | nvarchar(1000) | Yes | Why it happened. |
| CorrectiveAction | nvarchar(1000) | Yes | What fixes this case. |
| PreventiveAction | nvarchar(1000) | Yes | What stops it happening again. |
| Status | nvarchar(20) | No link | Open, ActionsAgreed, Closed. Values: Open, ActionsAgreed, Closed. |
| ClosedBy | nvarchar(100) | Yes | User who closed it. |
| ClosedAt | datetimeoffset | Yes | When it was closed. |

- Index: CycleId
- Index: EquipmentId
- Index: Status
- Index: TrayInstanceId
- Unique: Number

**Rules and history.** **assets.Nonconformances**: Number (unique), RaisedOn/By, Category, Description, CycleId, TrayInstanceId, EquipmentId, ImmediateAction, RootCause, CorrectiveAction, PreventiveAction, Status (Open, ActionsAgreed, Closed), ClosedBy/At. I

## assets.PurchaseOrderLines

One item on a purchase order.

Patient information: **No link**. Class `PurchaseOrderLine` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PurchaseOrderId | uniqueidentifier | No link | Link to assets.PurchaseOrders. |
| StockItemId | uniqueidentifier | No link | Link to assets.StockItems. |
| Quantity | int | No link | How many. |
| UnitCost | decimal(12,2) | No link | Agreed price of one, excluding GST. |
| QuantityReceived | int | No link | How many have arrived so far. |

- Index: PurchaseOrderId
- Index: StockItemId

**Rules and history.** **assets.PurchaseOrders** (Number unique, SupplierId, Status Draft/Approved/Sent/PartReceived/Received/Invoiced/Cancelled, CreatedBy/At, ApprovedBy/At, Notes) / **assets.PurchaseOrderLines** (StockItemId, Quantity, UnitCost, QuantityReceived). I

## assets.PurchaseOrders

An order to a supplier for stock.

Patient information: **No link**. Class `PurchaseOrder` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Reference number shown to users. |
| SupplierId | uniqueidentifier | No link | Link to assets.Suppliers. |
| Status | nvarchar(20) | No link | Where the record is in its life; see the values. Values: Draft, Approved, Sent, PartReceived, Received, Invoiced, Cancelled. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| ApprovedBy | nvarchar(100) | Yes | User who approved it. |
| ApprovedAt | datetimeoffset | Yes | When it was approved. |
| Notes | nvarchar(500) | Yes | Free-text notes. |

- Index: Status
- Index: SupplierId
- Unique: Number

**Rules and history.** **assets.PurchaseOrders** (Number unique, SupplierId, Status Draft/Approved/Sent/PartReceived/Received/Invoiced/Cancelled, CreatedBy/At, ApprovedBy/At, Notes) / **assets.PurchaseOrderLines** (StockItemId, Quantity, UnitCost, QuantityReceived). I

## assets.ScopeEvents

Endoscope history: use on a patient, leak test, manual clean, AER cycle, drying cabinet, microbiology, repair.

Patient information: **Yes**. Class `ScopeEvent` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ScopeId | uniqueidentifier | No link | Link to assets.Equipment. |
| Kind | nvarchar(20) | No link | Use, LeakTest, ManualClean, AerCycle, DryingIn, DryingOut, MicroSample, Repair, Quarantine. Values: Use, LeakTest, ManualClean, AerCycle, DryingIn, DryingOut, MicroSample, Repair, Quarantine. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |
| Passed | bit | Yes | True when the check was passed. |
| CycleId | uniqueidentifier | Yes | Link to assets.Cycles. |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| Notes | nvarchar(500) | Yes | Free-text notes. |

- Index: BookingId
- Index: CycleId
- Index: PatientId
- Index: ScopeId, At

**Rules and history.** **assets.ScopeEvents**: ScopeId → Equipment, Kind (Use, LeakTest, ManualClean, AerCycle, DryingIn, DryingOut, MicroSample, Repair, Quarantine), At, By, Passed, CycleId, BookingId, PatientId, Notes. R

## assets.Settings

Settings and next reference numbers for equipment, CSSD and stock (one row).

Patient information: **No link**. Class `AssetsSettings` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| ScopeStorageHours | int | No link | Endoscopes stored longer than this in the drying cabinet must be reprocessed before use. |
| MaintenanceWarningDays | int | No link | Days before a service is due that it shows as due soon. |
| ReleaseNeedsSecondPerson | bit | No link | Require a second person (not the operator) to release steriliser loads. |
| NextLoad | int | No link | Next steriliser load number. |
| NextNc | int | No link | Next nonconformance number. |
| NextPo | int | No link | Next purchase order number. |
| NextLoan | int | No link | Next loan set number. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **assets.Settings** (Id = 1): ScopeStorageHours (72), MaintenanceWarningDays (30), ReleaseNeedsSecondPerson, NextLoad/NextNc/NextPo/NextLoan counters. P

## assets.StockItems

A product kept in stock or implanted.

Patient information: **No link**. Class `StockItem` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(40) | No link | Unique. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| Unit | nvarchar(20) | No link | Unit of measure. |
| IsImplant | bit | No link | True for an implant, which needs a lot or serial number for each patient. |
| SupplierId | uniqueidentifier | Yes | Link to assets.Suppliers. |
| SupplierCode | nvarchar(60) | Yes | The supplier's own product code. |
| ReorderLevel | int | No link | Reorder when stock falls to this level. |
| ReorderQuantity | int | No link | How many to order. |
| UnitCost | decimal(12,2) | No link | Usual price of one, excluding GST. |
| AccountCode | nvarchar(20) | Yes | Xero account code for bills (e.g. 310 Medical supplies). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: SupplierId
- Unique: Code

**Rules and history.** **assets.StockItems**: Code (unique), Name, Unit, IsImplant, SupplierId, SupplierCode, ReorderLevel, ReorderQuantity, UnitCost, AccountCode (Xero), IsActive. P

## assets.StockLots

The quantity on hand of one lot of a stock item.

Patient information: **No link**. Class `StockLot` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StockItemId | uniqueidentifier | No link | Link to assets.StockItems. |
| Lot | nvarchar(60) | No link | Lot number from the pack. |
| Expiry | date | Yes | Expiry date. |
| OnHand | int | No link | Quantity on the shelf now. |
| ReceivedOn | date | No link | Date it was received. |

- Index: Expiry
- Unique: StockItemId, Lot

**Rules and history.** **assets.StockLots** (StockItemId, Lot) unique: Expiry, OnHand, ReceivedOn. I

## assets.StockMovements

One movement of stock in or out. Stock on hand always equals the sum of the movements.

Patient information: **Yes**. Class `StockMovement` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StockItemId | uniqueidentifier | No link | Link to assets.StockItems. |
| LotId | uniqueidentifier | Yes | Link to assets.StockLots. |
| Quantity | int | No link | +/-. |
| Kind | nvarchar(20) | No link | Receipt, Use, Adjust, Expired, Return. Values: Receipt, Use, Adjust, Expired, Return. |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| PurchaseOrderId | uniqueidentifier | Yes | Link to assets.PurchaseOrders. |
| Reason | nvarchar(300) | Yes | Reason given by the user. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: BookingId
- Index: LotId
- Index: PatientId
- Index: PurchaseOrderId
- Index: StockItemId, At

**Rules and history.** **assets.StockMovements**: StockItemId, LotId, Quantity (+/-), Kind (Receipt, Use, Adjust, Expired, Return), BookingId, PatientId, PurchaseOrderId, Reason, At, By. R

## assets.SupplierInvoices

The supplier's invoice, matched to the order and exported to Xero as a bill.

Patient information: **No link**. Class `SupplierInvoice` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PurchaseOrderId | uniqueidentifier | No link | Link to assets.PurchaseOrders. |
| InvoiceNumber | nvarchar(60) | No link | Invoice number. |
| InvoiceDate | date | No link | Date on the invoice. |
| DueDate | date | No link | Date payment is due. |
| AmountExGst | decimal(12,2) | No link | Total excluding GST as on the invoice. |
| Matched | bit | No link | Within $1 or 1 % of goods received, or difference accepted. |
| MatchNote | nvarchar(500) | Yes | Differences found when it was matched to the order. |
| ExportedToXeroAt | datetimeoffset | Yes | When it was put in a Xero bills file. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |
| RecordedAt | datetimeoffset | No link | When this was recorded in BrightPAS. |

- Index: ExportedToXeroAt
- Index: PurchaseOrderId

**Rules and history.** **assets.SupplierInvoices**: PurchaseOrderId, InvoiceNumber, InvoiceDate, DueDate, AmountExGst, Matched (within $1 or 1 % of goods received, or difference accepted), MatchNote, ExportedToXeroAt, RecordedBy/At. I

## assets.Suppliers

A company that supplies stock, equipment or loan sets.

Patient information: **No link**. Class `Supplier` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Unique. |
| ContactName | nvarchar(100) | Yes | Person to contact. |
| Email | nvarchar(200) | Yes | Email address. |
| Phone | nvarchar(40) | Yes | Phone number. |
| XeroContactName | nvarchar(150) | Yes | The contact name used in Xero (bills are exported against it). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Name

**Rules and history.** **assets.Suppliers**: Name (unique), ContactName, Email, Phone, XeroContactName (name used on Xero bills), IsActive. I

## assets.TrayIssues

A sterile tray issued to a theatre case: the set-to-patient link used for recalls.

Patient information: **Yes**. Class `TrayIssue` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| TrayInstanceId | uniqueidentifier | No link | Link to assets.Trays. |
| CycleId | uniqueidentifier | Yes | Link to assets.Cycles. |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| IssuedAt | datetimeoffset | No link | When it was issued. |
| IssuedBy | nvarchar(100) | No link | User who issued it. |
| ReturnedAt | datetimeoffset | Yes | Set-to-patient traceability and recall by load. R. |

- Index: BookingId
- Index: CycleId
- Index: PatientId
- Index: TrayInstanceId

**Rules and history.** **assets.TrayIssues**: TrayInstanceId, CycleId, BookingId, PatientId, IssuedAt/By, ReturnedAt – set-to-patient traceability and recall by load. R

## assets.TrayItems

One line of a tray's count sheet.

Patient information: **No link**. Class `TrayItem` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| TraySetId | uniqueidentifier | No link | Link to assets.TraySets. |
| Sort | int | No link | Position in lists, lowest first. |
| Description | nvarchar(200) | No link | Longer description shown to users. |
| Quantity | int | No link | How many. |

- Index: TraySetId, Sort

**Rules and history.** **assets.TraySets** (Code unique, Name, Specialty, ShelfLifeDays, IsActive) / **assets.TrayItems** (TraySetId, Sort, Description, Quantity): tray catalogue and count sheet. P

## assets.TraySets

A tray or set in the catalogue, with its contents list (count sheet).

Patient information: **No link**. Class `TraySet` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(30) | No link | Short code that identifies the row to users. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Specialty | nvarchar(60) | Yes | Clinical specialty. |
| ShelfLifeDays | int | No link | Days a sterile tray may be stored before it must be reprocessed (event-related sterility can be set by choosing a long period). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

**Rules and history.** **assets.TraySets** (Code unique, Name, Specialty, ShelfLifeDays, IsActive) / **assets.TrayItems** (TraySetId, Sort, Description, Quantity): tray catalogue and count sheet. P

## assets.Trays

A physical tray/pack with its own barcode (several trays may share a catalogue entry).

Patient information: **No link**. Class `TrayInstance` in [AssetsModel.cs](../../src/Modules/BrightPAS.Modules.Assets/AssetsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Barcode | nvarchar(40) | No link | Unique, CODE-nn. |
| TraySetId | uniqueidentifier | No link | Link to assets.TraySets. |
| Status | nvarchar(20) | No link | Dirty, Washed, Packed, Sterile, Issued, Quarantine, Retired. Values: Dirty, Washed, Packed, Sterile, Issued, Quarantine, Retired. |
| LastCycleId | uniqueidentifier | Yes | The steriliser load it was last sterilised in. → assets.Cycles. |
| SterileUntil | date | Yes | Date the sterile pack expires. |
| PackedBy | nvarchar(100) | Yes | User who packed it. |
| PackedAt | datetimeoffset | Yes | When it was packed. |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

- Index: LastCycleId
- Index: Status
- Index: TraySetId
- Unique: Barcode

**Rules and history.** **assets.Trays**: Barcode (unique, CODE-nn), TraySetId, Status (Dirty, Washed, Packed, Sterile, Issued, Quarantine, Retired), LastCycleId (steriliser load), SterileUntil, PackedBy/At, Notes, UpdatedAt. I
