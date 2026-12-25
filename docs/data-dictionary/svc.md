# Schema `svc`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## svc.Diets

A patient's diet order (current until ended).

Patient information: **Yes**. Class `SvcDiet` in [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Diet | nvarchar(40) | No link | Kind of diet. |
| FoodLevel | int | Yes | IDDSI food level 3–7 (null = regular). |
| DrinkLevel | int | Yes | IDDSI drink level 0–4 (null = thin). |
| Allergies | nvarchar(300) | Yes | Food allergies. |
| Notes | nvarchar(300) | Yes | Free-text notes. |
| Ward | nvarchar(100) | No link | Ward name. |
| Bed | nvarchar(20) | Yes | Bed name. |
| OrderedAt | datetimeoffset | No link | When it was ordered. |
| OrderedBy | nvarchar(100) | No link | User who ordered it. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |

- Index: PatientId
- Index: Ward

**Rules and history.** **svc.Diets:** PatientId, Diet, FoodLevel (IDDSI 3–7), DrinkLevel (IDDSI 0–4), Allergies, Notes, Ward, Bed, OrderedAt/By, EndedAt/By (one current per patient).

## svc.Handovers

An ambulance crew handing a patient over (ISBAR), with the time from arrival to handover.

Patient information: **Yes**. Class `SvcHandover` in [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | Yes | Or PatientName. → patients.Patients. |
| PatientName | nvarchar(150) | Yes | Name as the crew gave it when the patient is not yet registered. |
| Service | nvarchar(100) | No link | Ambulance service. |
| Incident | nvarchar(40) | Yes | Ambulance job number. |
| ArrivedAt | datetimeoffset | No link | When it was arrived. |
| HandedOverAt | datetimeoffset | Yes | When the hospital took over care. |
| Summary | nvarchar(2000) | No link | ISBAR. |
| ReceivedBy | nvarchar(100) | Yes | User who received it. |
| RecordedBy | nvarchar(100) | No link | User who recorded this. |

- Index: ArrivedAt
- Index: PatientId

**Rules and history.** **svc.Handovers:** PatientId (or PatientName), Service, Incident, ArrivedAt, HandedOverAt, Summary (ISBAR), ReceivedBy, RecordedBy.

## svc.Items

An item supplied to wards.

Patient information: **No link**. Class `SvcItem` in [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(30) | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Unit | nvarchar(20) | No link | Unit of measure. |
| Gtin | nvarchar(14) | Yes | GS1 GTIN (8–14 digits) for barcode scanning. |
| UnitCost | decimal(18,2) | No link | Price of one. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: Gtin
- Unique: Code

**Rules and history.** **svc.Items:** Code (unique), Name, Unit, Gtin (GS1, check digit checked), UnitCost, IsActive.

## svc.Jobs

A porter or cleaning job.

Patient information: **Yes**. Class `SvcJob` in [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | PT-/CL-nnnnnn. |
| Kind | nvarchar(10) | No link | Porter/Cleaning. Values: Porter, Cleaning. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| BedId | uniqueidentifier | Yes | Bed management bed (cleaning jobs made from a bed left for cleaning). |
| From | nvarchar(100) | No link | Start of the period, or the value before the change. |
| To | nvarchar(100) | Yes | End of the period, or the value after the change. |
| Task | nvarchar(40) | No link | Porter: Bed, Wheelchair, Walking, Specimen, Equipment. Cleaning: Discharge clean, Isolation (terminal) clean, Spill, Routine. |
| Detail | nvarchar(300) | Yes | More detail. |
| Priority | nvarchar(10) | No link | How urgent it is. Values: Routine, Urgent, Emergency. |
| Status | nvarchar(10) | No link | Requested/Assigned/Started/Done/Cancelled. Values: Requested, Assigned, Started, Done, Cancelled. |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| AssignedTo | nvarchar(100) | Yes | Staff member it is assigned to. |
| AssignedAt | datetimeoffset | Yes | When it was assigned. |
| StartedAt | datetimeoffset | Yes | When it started. |
| DoneAt | datetimeoffset | Yes | When it was done. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |

- Index: BedId
- Index: Kind, Status
- Index: PatientId
- Unique: Number

**Rules and history.** **svc.Jobs:** Number (PT-/CL-nnnnnn), Kind (Porter/Cleaning), PatientId, BedId (beds.Beds, no FK), From, To, Task, Detail, Priority, Status (Requested/Assigned/Started/Done/Cancelled), RequestedAt/By, AssignedTo/At, StartedAt, DoneAt, CancelReason.

## svc.Pars

How many of an item a store should hold (par) and how many it held at the last count.

Patient information: **No link**. Class `SvcPar` in [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StoreId | uniqueidentifier | No link | Link to svc.Stores. |
| ItemId | uniqueidentifier | No link | Unique pair. → svc.Items. |
| Par | int | No link | Quantity the store should hold. |
| OnHand | int | No link | Quantity at the last count. |
| CountedAt | datetimeoffset | Yes | When it was counted. |
| CountedBy | nvarchar(100) | Yes | User who counted it. |

- Index: ItemId
- Unique: StoreId, ItemId

**Rules and history.** **svc.Pars:** StoreId, ItemId (unique pair), Par, OnHand, CountedAt/By.

## svc.RequisitionLines

One item on a supply requisition.

Patient information: **No link**. Class `SvcRequisitionLine` in [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RequisitionId | uniqueidentifier | No link | Link to svc.Requisitions. |
| ItemId | uniqueidentifier | No link | Link to svc.Items. |
| Quantity | int | No link | How many. |
| Supplied | int | Yes | Quantity supplied. |

- Index: ItemId
- Index: RequisitionId

**Rules and history.** **svc.RequisitionLines:** RequisitionId, ItemId, Quantity, Supplied.

## svc.Requisitions

A ward's request for supplies.

Patient information: **No link**. Class `SvcRequisition` in [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | RQ-nnnnnn. |
| StoreId | uniqueidentifier | No link | Link to svc.Stores. |
| Status | nvarchar(12) | No link | Requested/Picked/Delivered/Cancelled. Values: Requested, Picked, Delivered, Cancelled. |
| TopUp | bit | No link | True when made from a count (top-up to par). |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| PickedAt | datetimeoffset | Yes | When it was picked. |
| PickedBy | nvarchar(100) | Yes | User who picked it. |
| DeliveredAt | datetimeoffset | Yes | When it was delivered. |
| DeliveredBy | nvarchar(100) | Yes | User who delivered it. |
| Note | nvarchar(300) | Yes | Free-text note. |

- Index: Status
- Index: StoreId
- Unique: Number

**Rules and history.** **svc.Requisitions:** Number (RQ-nnnnnn), StoreId, Status (Requested/Picked/Delivered/Cancelled), TopUp, RequestedAt/By, PickedAt/By, DeliveredAt/By, Note.

## svc.Settings

Settings and last numbers for support services (one row).

Patient information: **No link**. Class `SvcSettings` in [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| PorterTargetMinutes | int | No link | Target minutes for a porter job. |
| CleaningTargetMinutes | int | No link | Target minutes for a bed clean. |
| HandoverTargetMinutes | int | No link | Target minutes for an ambulance handover. |
| LastRequisition | int | No link | Last requisition number given out. |
| LastJob | int | No link | Last job number given out. |
| LastTransport | int | No link | Last transport number given out. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **svc.Settings** (one row): PorterTargetMinutes 30, CleaningTargetMinutes 60, HandoverTargetMinutes 30, number counters, UpdatedAt/By.

## svc.Stores

A store: the central store or a ward's imprest cupboard.

Patient information: **No link**. Class `SvcStore` in [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| IsCentral | bit | No link | One. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

**Rules and history.** **svc.Stores:** Code (unique), Name, IsCentral (one), IsActive.

## svc.Transports

A patient transport booking.

Patient information: **Yes**. Class `SvcTransport` in [ServicesModel.cs](../../src/Modules/BrightPAS.Modules.Services/ServicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | TR-nnnnnn. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| From | nvarchar(150) | No link | Start of the period, or the value before the change. |
| To | nvarchar(150) | No link | End of the period, or the value after the change. |
| Mode | nvarchar(20) | No link | Ambulance, wheelchair van and so on. Values: Ambulance, PatientTransport, Taxi, Air, Wheelchair. |
| Needs | nvarchar(200) | Yes | Stretcher, Oxygen, Escort, Wheelchair, Bariatric, Infection precautions (comma separated). |
| PickupAt | datetimeoffset | No link | When the patient is picked up. |
| Status | nvarchar(12) | No link | Requested/Booked/Collected/Arrived/Cancelled. Values: Requested, Booked, Collected, Arrived, Cancelled. |
| Provider | nvarchar(100) | Yes | Company that provides it. |
| ProviderReference | nvarchar(60) | Yes | The company's booking number. |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| BookedAt | datetimeoffset | Yes | When it was booked. |
| CollectedAt | datetimeoffset | Yes | When it was collected. |
| ArrivedAt | datetimeoffset | Yes | When it was arrived. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |

- Index: PatientId
- Index: Status
- Unique: Number

**Rules and history.** **svc.Transports:** Number (TR-nnnnnn), PatientId, From, To, Mode, Needs, PickupAt, Status (Requested/Booked/Collected/Arrived/Cancelled), Provider, ProviderReference, Notes, timestamps, CancelReason.
