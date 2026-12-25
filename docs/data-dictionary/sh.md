# Schema `sh`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## sh.Counter

The next reference number of the Staff health module (one row).

Patient information: **No link**. Class `ShCounter` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |

## sh.ExposureFollowUps

A blood test or other step after an exposure.

Patient information: **Yes**. Class `ExposureFollowUp` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ExposureId | uniqueidentifier | No link | Link to sh.Exposures. |
| Step | nvarchar(200) | No link | What must be done. |
| DueOn | date | No link | Date it is due. |
| DoneOn | date | Yes | Date it was done. |
| Result | nvarchar(200) | Yes | Result of the step. |

- Index: DueOn
- Index: ExposureId

**Rules and history.** ExposureId, Step, DueOn, DoneOn, Result

## sh.Exposures

A needlestick or other exposure of a staff member.

Patient information: **Yes**. Class `Exposure` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(200) | No link | Reference number shown to users. |
| StaffKey | nvarchar(200) | No link | Staff member's roster or sign-in id. |
| StaffName | nvarchar(200) | No link | Name of the staff member. |
| HappenedAt | datetimeoffset | No link | When it was happened. |
| Kind | nvarchar(30) | No link | Which kind it is; see the values. Values: Needlestick, Sharps, Splash, Bite, Scratch, Other. |
| Location | nvarchar(200) | No link | Place, as text. |
| Description | nvarchar(2000) | No link | Longer description shown to users. |
| SourcePatientId | uniqueidentifier | Yes | The patient whose blood or fluid it was. |
| SourceKnown | bit | No link | True when the source patient is known. |
| FirstAidDone | bit | No link | True when first aid was given. |
| AccClaim | nvarchar(200) | Yes | ACC claim number. |
| Closed | bit | No link | True when all follow-up is finished. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(200) | No link | User who did it. |

- Index: StaffKey
- Unique: Number

**Rules and history.** Number EX000001, StaffKey, StaffName, HappenedAt, Kind, Location, Description, SourcePatientId, SourceKnown, FirstAidDone, AccClaim, Closed, At

## sh.FitTests

A mask fit test of a staff member.

Patient information: **No link**. Class `FitTest` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StaffKey | nvarchar(200) | No link | Staff member's roster or sign-in id. |
| StaffName | nvarchar(200) | No link | Name of the staff member. |
| Mask | nvarchar(200) | No link | Make and model of the mask. |
| Size | nvarchar(200) | Yes | Size of the mask. |
| Method | nvarchar(200) | No link | How it was tested. |
| Result | nvarchar(30) | No link | Pass or fail. Values: Pass, Fail. |
| FitFactor | int | Yes | Measured fit factor. |
| TestedOn | date | No link | Date it was tested. |
| DueOn | date | No link | Date it is due. |
| Tester | nvarchar(200) | No link | Person who tested. |

- Index: DueOn
- Index: StaffKey

**Rules and history.** StaffKey, Mask, Size, Result Pass/Fail, FitFactor, TestedOn, DueOn

## sh.Vaccinations

A vaccination, immunity or refusal of a staff member.

Patient information: **No link**. Class `StaffVaccination` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StaffKey | nvarchar(200) | No link | Staff member's roster or sign-in id. |
| StaffName | nvarchar(200) | No link | Name of the staff member. |
| Vaccine | nvarchar(30) | No link | Which vaccine; see the values. Values: Influenza, Mmr, HepatitisB, Pertussis, Varicella, Covid19, Other. |
| Dose | nvarchar(200) | Yes | Dose as written, with its unit. |
| GivenOn | date | Yes | Date it was given. |
| Immune | bit | No link | True when immunity was proven. |
| Declined | bit | No link | True when the staff member refused. |
| DeclineReason | nvarchar(200) | Yes | Why it was declined. |
| Evidence | nvarchar(200) | Yes | Proof seen. |
| NextDueOn | date | Yes | Date the next dose is due. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(200) | No link | User who did it. |

- Index: NextDueOn
- Index: StaffKey, Vaccine

**Rules and history.** StaffKey, Vaccine, Dose, GivenOn, Immune, Declined, DeclineReason, Evidence, NextDueOn, At, By
