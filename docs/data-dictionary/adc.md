# Schema `adc`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## adc.Cabinets

An automated dispensing cabinet on a ward or in theatre.

Patient information: **No link**. Class `Cabinet` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| Ward | nvarchar(200) | No link | Ward name. |
| Vendor | nvarchar(30) | No link | Maker of the cabinet; decides how its file is read. Values: Omnicell, Pyxis, Swisslog, Other. |
| IsRobot | bit | No link | True for a pharmacy robot rather than a ward cabinet. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| LastFileAt | datetimeoffset | Yes | When the last file from the cabinet was read. |

- Unique: Name

**Rules and history.** Name, Ward, Vendor Omnicell/Pyxis/Swisslog/Other, IsRobot, IsActive, LastFileAt

## adc.Pockets

One pocket or drawer of a cabinet: the medicine it holds and how much.

Patient information: **No link**. Class `CabinetPocket` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| CabinetId | uniqueidentifier | No link | The cabinet. |
| Pocket | nvarchar(200) | No link | Pocket or drawer name on the cabinet. |
| Medicine | nvarchar(200) | No link | Medicine name. |
| Controlled | bit | No link | True for a controlled drug, which needs a witness and a count. |
| Par | int | No link | Level to refill to. |
| Stock | int | No link | Quantity BrightPAS believes is in the pocket. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

- Unique: CabinetId, Pocket

**Rules and history.** CabinetId, Pocket, Medicine, Controlled, Par, Stock, UpdatedAt

## adc.Transactions

One movement at a cabinet: taken, returned, refilled, wasted or counted.

Patient information: **Yes**. Class `CabinetTransaction` in [SmartModel.cs](../../src/Modules/BrightPAS.Modules.Smart/SmartModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| CabinetId | uniqueidentifier | No link | The cabinet. |
| PocketId | uniqueidentifier | No link | The pocket. |
| Action | nvarchar(30) | No link | What was done; see the values. Values: Remove, Return, Waste, Refill, Count. |
| Quantity | int | No link | How many. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| Override | bit | No link | True when it was taken without a matching order. |
| OverrideReason | nvarchar(500) | Yes | Why a warning was overridden. |
| Witness | nvarchar(200) | Yes | Second person who witnessed it. |
| Counted | int | Yes | Quantity the person counted. |
| Expected | int | Yes | Quantity BrightPAS expected at that moment; a difference is a discrepancy. |
| ExternalRef | nvarchar(200) | Yes | The cabinet's own transaction number, so a file read twice is stored once. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(200) | No link | User who did it. |
| Reviewed | bit | No link | True once someone has reviewed the override or discrepancy. |
| ReviewedBy | nvarchar(200) | Yes | User who reviewed it. |
| ReviewNote | nvarchar(500) | Yes | What the review found. |

- Index: CabinetId, At
- Index: ExternalRef

**Rules and history.** CabinetId, PocketId, Action Remove/Return/Waste/Refill/Count, Quantity, PatientId, Override, OverrideReason, Witness, Counted, Expected, ExternalRef, At, By, Reviewed, ReviewedBy, ReviewNote
