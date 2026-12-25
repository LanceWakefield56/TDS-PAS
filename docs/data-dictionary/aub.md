# Schema `aub`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## aub.Counter

The next reference number of the Australian private billing module (one row).

Patient information: **No link**. Class `AubCounter` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Next | int | No | The next reference number to hand out. |

## aub.PbsDispenses

An item dispensed under the Australian Pharmaceutical Benefits Scheme, with the price split.

Patient information: **Yes**. Class `PbsDispense` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| PbsCode | nvarchar(200) | No | PBS item code. |
| Medicine | nvarchar(200) | No | Medicine name. |
| Quantity | int | No | How many. |
| Repeats | int | No | Number of repeats allowed. |
| Concessional | bit | No | True when the patient holds a concession card. |
| SafetyNet | bit | No | True when the patient has reached the PBS safety net. |
| Dpmq | decimal(12,2) | No | Dispensed price for the maximum quantity (DPMQ). |
| PatientCharge | decimal(12,2) | No | What the patient pays. |
| Government | decimal(12,2) | No | What the government pays. |
| DispensedOn | date | No | Date it was dispensed. |
| By | nvarchar(200) | No | User who did it. |

- Index: PatientId, DispensedOn

**Rules and history.** PatientId, Medicine, Quantity, Repeats, Concessional, SafetyNet, Dpmq, PatientCharge, Government, DispensedOn

## aub.PlItems

An item on the Prescribed List of Medical Devices and Human Tissue Products (the old Prostheses List).

Patient information: **No link**. Class `PlItem` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| BillingCode | nvarchar(20) | No | Prescribed List billing code. |
| Name | nvarchar(200) | No | Name shown on screen. |
| Sponsor | nvarchar(200) | No | Company that sponsors the item. |
| Group | nvarchar(200) | No | Prescribed List group. |
| Benefit | decimal(12,2) | No | Amount the health fund must pay. |
| IsDemo | bit | No | True for example data, never the real list. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |

- Unique: BillingCode

**Rules and history.** BillingCode, Name, Sponsor, Benefit, IsDemo, IsActive

## aub.PlUses

A Prescribed List item (prosthesis) used for a patient, to be claimed from the health fund.

Patient information: **Yes**. Class `PlUse` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| ItemId | uniqueidentifier | No | Link to aub.PlItems. |
| BillingCode | nvarchar(200) | No | Prescribed List billing code. |
| UsedOn | date | No | Date it was used. |
| Quantity | int | No | How many. |
| Serial | nvarchar(200) | Yes | Serial number. |
| Surgeon | nvarchar(200) | Yes | Surgeon name. |
| Benefit | decimal(12,2) | No | Amount the health fund must pay. |
| ClaimRef | nvarchar(200) | Yes | Reference of the claim it went on. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(200) | No | User who did it. |

- Index: ItemId
- Index: PatientId

**Rules and history.** PatientId, ItemId, UsedOn, Quantity, Serial, Surgeon, Benefit, ClaimRef

## aub.Settings

One setting of the Australian private billing module: a name and its value.

Patient information: **No link**. Class `AubSetting` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(60) | No | Name of the setting. |
| Value | nvarchar(200) | No | The value. |

**Rules and history.** pbs.general, pbs.concessional, pbs.safetynet.*

## aub.TerminalClaims

A claim sent through a health fund terminal at the desk, and its answer.

Patient information: **Yes**. Class `TerminalClaim` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(200) | No | Reference number shown to users. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Terminal | nvarchar(30) | No | Which terminal network; see the values. Values: Hicaps, Tyro, MedicareEasyclaim. |
| Fund | nvarchar(200) | No | Health fund name. |
| MemberNumber | nvarchar(200) | No | The patient's fund member number. |
| MemberRef | nvarchar(200) | Yes | The patient's position on the family card. |
| Items | nvarchar(1000) | No | Item codes claimed. |
| Fee | decimal(12,2) | No | Total fee. |
| Benefit | decimal(12,2) | No | What the fund paid. |
| Gap | decimal(12,2) | No | What the patient pays. |
| Status | nvarchar(30) | No | Where the record is in its life; see the values. Values: Pending, Approved, Declined, Cancelled. |
| ResponseCode | nvarchar(200) | Yes | Answer code from the terminal. |
| ResponseText | nvarchar(200) | Yes | Answer text from the terminal. |
| TerminalRef | nvarchar(200) | Yes | The terminal's own reference. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(200) | No | User who did it. |
| AnsweredAt | datetimeoffset | Yes | When it was answered. |

- Index: PatientId
- Unique: Number

**Rules and history.** Number HC000001, PatientId, Terminal Hicaps/Tyro/Easyclaim, Fund, MemberNumber, MemberRef, Items, Fee, Benefit, Gap, Status Pending/Approved/Declined/Cancelled, ResponseCode/Text, TerminalRef, At, AnsweredAt
