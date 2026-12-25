# Schema `pharm`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## pharm.Batches

A batch of a pharmacy item with its expiry date.

Patient information: **No link**. Class `PharmBatch` in [PharmacyModel.cs](../../src/Modules/BrightPAS.Modules.Pharmacy/PharmacyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ItemId | uniqueidentifier | No | Link to pharm.Items. |
| BatchNumber | nvarchar(50) | No | Unique per item, upper case. |
| Expiry | date | No | Expiry date. |

- Index: Expiry
- Unique: ItemId, BatchNumber

**Rules and history.** **pharm.Batches:** ItemId, BatchNumber (unique per item, upper case), Expiry.

## pharm.Items

A medicine or product stocked by the pharmacy.

Patient information: **No link**. Class `PharmItem` in [PharmacyModel.cs](../../src/Modules/BrightPAS.Modules.Pharmacy/PharmacyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Code | nvarchar(30) | No | Unique, upper case. |
| Name | nvarchar(150) | No | Name shown on screen. |
| Form | nvarchar(50) | Yes | Tablet, injection and so on. |
| Strength | nvarchar(50) | Yes | Strength, with its unit. |
| Unit | nvarchar(30) | No | What one unit is, e.g. tablet, ampoule, mL, patch. |
| PackSize | int | No | Units in a pack. |
| IsControlled | bit | No | True for a controlled drug, which needs a witness. |
| ReorderLevel | int | No | Flag when the pharmacy store total falls to or below this many units (0 = no flag). |
| MedicineId | uniqueidentifier | Yes | Optional link to the medicines catalogue (meds.Medicines) for safety checks; no database link so the module stands alone. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |

- Index: MedicineId
- Unique: Code

**Rules and history.** **pharm.Items:** Code (unique, upper case), Name, Form, Strength, Unit, PackSize, IsControlled, ReorderLevel (units in a pharmacy store), MedicineId (optional, medicines catalogue), IsActive.

## pharm.Locations

A place that holds pharmacy stock.

Patient information: **No link**. Class `PharmLocation` in [PharmacyModel.cs](../../src/Modules/BrightPAS.Modules.Pharmacy/PharmacyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Code | nvarchar(20) | No | Unique. |
| Name | nvarchar(100) | No | Name shown on screen. |
| Kind | nvarchar(20) | No | Pharmacy/Ward/Theatre/Clinic/Other. Values: Pharmacy, Ward, Theatre, Clinic, Other. |
| SiteId | uniqueidentifier | Yes | Optional. → core.Sites. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |

- Index: SiteId
- Unique: Code

**Rules and history.** **pharm.Locations:** Code (unique), Name, Kind (Pharmacy/Ward/Theatre/Clinic/Other), SiteId (optional), IsActive.

## pharm.Movements

One movement of pharmacy stock. Lines are never changed.

Patient information: **Yes**. Class `PharmMovement` in [PharmacyModel.cs](../../src/Modules/BrightPAS.Modules.Pharmacy/PharmacyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(100) | No | User who did it. |
| Witness | nvarchar(100) | Yes | Second person (controlled drugs). |
| Kind | nvarchar(20) | No | Receive/Transfer/Dispense/Waste/AdjustUp/AdjustDown. Values: Receive, Transfer, Dispense, Waste, AdjustUp, AdjustDown. |
| ItemId | uniqueidentifier | No | Link to pharm.Items. |
| BatchId | uniqueidentifier | No | Link to pharm.Batches. |
| FromLocationId | uniqueidentifier | Yes | Link to pharm.Locations. |
| ToLocationId | uniqueidentifier | Yes | Link to pharm.Locations. |
| Quantity | int | No | Always positive; direction comes from From/To. |
| FromBalance | int | Yes | Item total at the From location after this movement (controlled drug register). |
| ToBalance | int | Yes | Item total at the To location after this movement. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| RequestId | uniqueidentifier | Yes | The dispensing request. |
| Reference | nvarchar(100) | Yes | Supplier/order or request number. |
| Note | nvarchar(300) | Yes | Reason. |

- Index: At
- Index: BatchId
- Index: FromLocationId
- Index: ItemId, At
- Index: PatientId
- Index: RequestId
- Index: ToLocationId

**Rules and history.** **pharm.Movements:** At, By, Witness (controlled drugs), Kind (Receive/Transfer/Dispense/Waste/AdjustUp/AdjustDown), ItemId, BatchId, FromLocationId, ToLocationId, Quantity (positive), FromBalance/ToBalance (item total at that location after the movement – the controlled drug register), PatientId, RequestId, Reference (supplier/order or request number), Note (reason).

## pharm.Requests

A request to the pharmacy to dispense an item.

Patient information: **Yes**. Class `DispenseRequest` in [PharmacyModel.cs](../../src/Modules/BrightPAS.Modules.Pharmacy/PharmacyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | PH000001…, unique. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| ItemId | uniqueidentifier | No | Link to pharm.Items. |
| Quantity | int | No | How many. |
| Directions | nvarchar(300) | Yes | How the patient takes it. |
| Source | nvarchar(20) | No | Ward/Discharge/Outpatient/Emergency/Theatre/Other. Values: Ward, Discharge, Outpatient, Emergency, Theatre, Other. |
| Urgent | bit | No | True when urgent. |
| LocationId | uniqueidentifier | No | Location the stock comes from (usually the pharmacy store). → pharm.Locations. |
| Status | nvarchar(20) | No | Requested/Checked/Dispensed/Collected/Rejected/Cancelled. Values: Requested, Checked, Dispensed, Collected, Rejected, Cancelled. |
| RequestedAt | datetimeoffset | No | When it was requested. |
| RequestedBy | nvarchar(100) | No | User who requested it. |
| CheckedAt | datetimeoffset | Yes | When it was checked. |
| CheckedBy | nvarchar(100) | Yes | User who checked it. |
| CheckNote | nvarchar(300) | Yes | Note from the pharmacist's check. |
| DispensedAt | datetimeoffset | Yes | When it was dispensed. |
| DispensedBy | nvarchar(100) | Yes | User who dispensed it. |
| Witness | nvarchar(100) | Yes | Second person who witnessed it. |
| CollectedAt | datetimeoffset | Yes | When it was collected. |
| CollectedBy | nvarchar(100) | Yes | User who collected it. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |

- Index: ItemId
- Index: LocationId
- Index: PatientId
- Index: Status, RequestedAt
- Unique: Number

**Rules and history.** **pharm.Requests:** Number (PH000001…, unique), PatientId, ItemId, Quantity, Directions, Source (Ward/Discharge/Outpatient/Emergency/Theatre/Other), Urgent, LocationId (stock taken from), Status (Requested/Checked/Dispensed/Collected/Rejected/Cancelled), RequestedAt/By, CheckedAt/By, CheckNote, DispensedAt/By, Witness, CollectedAt/By, CancelReason.

## pharm.Settings

Settings and next number for the pharmacy (one row).

Patient information: **No link**. Class `PharmSettings` in [PharmacyModel.cs](../../src/Modules/BrightPAS.Modules.Pharmacy/PharmacyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| NextNumber | int | No | The next reference number to hand out. |
| ExpiryWarnDays | int | No | Batches expiring within this many days are flagged. |
| RequireCheck | bit | No | A pharmacist must check a request before it is dispensed. |
| TurnaroundMinutes | int | No | Requests not dispensed within this many minutes are flagged (urgent ones after a quarter of it). |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **pharm.Settings** (one row): NextNumber, ExpiryWarnDays (default 90), RequireCheck (default on), TurnaroundMinutes (default 120), UpdatedAt/By.

## pharm.Stock

The quantity of a batch held in one place.

Patient information: **No link**. Class `PharmStock` in [PharmacyModel.cs](../../src/Modules/BrightPAS.Modules.Pharmacy/PharmacyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| LocationId | uniqueidentifier | No | The room or location (core.Locations). → pharm.Locations. |
| ItemId | uniqueidentifier | No | Link to pharm.Items. |
| BatchId | uniqueidentifier | No | Unique per location. → pharm.Batches. |
| Quantity | int | No | How many. |

- Index: BatchId
- Index: ItemId
- Unique: LocationId, BatchId

**Rules and history.** **pharm.Stock:** LocationId, ItemId, BatchId (unique per location), Quantity.
