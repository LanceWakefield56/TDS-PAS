# Schema `drg`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## drg.Episodes

An episode grouped into a DRG for funding.

Patient information: **Yes**. Class `DrgEpisode` in [DrgModel.cs](../../src/Modules/BrightPAS.Modules.Drg/DrgModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Source | nvarchar(10) | No link | coding, manual or file. |
| SourceId | uniqueidentifier | Yes | Coded episode id when it came from Coding. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Reference | nvarchar(40) | No link | Reference given by the other party. |
| AdmissionDate | date | No link | Date of admission. |
| DischargeDate | date | No link | Date of discharge. |
| Sex | nvarchar(1) | No link | M, F or U. |
| AgeYears | int | No link | Age in years on admission. |
| Separation | nvarchar(10) | No link | Home, Transfer, Died, Other. |
| PrincipalDiagnosis | nvarchar(10) | No link | Main diagnosis code. |
| OtherDiagnoses | nvarchar(400) | Yes | Other diagnosis codes. |
| Procedures | nvarchar(400) | Yes | Codes without dots, ; separated. |
| State | nvarchar(12) | No link | ToGroup/Grouped/Ungroupable. Values: ToGroup, Grouped, Ungroupable. |
| VersionId | uniqueidentifier | Yes | Grouper version used. |
| DrgCode | nvarchar(10) | Yes | The DRG given. |
| DrgTitle | nvarchar(200) | Yes | Name of the DRG. |
| Mdc | nvarchar(10) | Yes | Major diagnostic category. |
| Los | int | No link | Length of stay in days. |
| Band | nvarchar(10) | Yes | SameDay/ShortStay/Inlier/LongStay. Values: SameDay, ShortStay, Inlier, LongStay. |
| Weight | decimal(8,4) | Yes | Cost weight. |
| Funding | decimal(12,2) | Yes | Funding worked out from the weight. |
| Trace | nvarchar(1000) | Yes | How the DRG was reached (rule, complications, outlier sums). |
| GroupedBy | nvarchar(100) | Yes | "external" when the result came from an official grouper's file. |
| GroupedAt | datetimeoffset | Yes | When it was grouped. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: PatientId
- Index: State, DischargeDate
- Unique: SourceId (only rows where [SourceId] IS NOT NULL)

**Rules and history.** **drg.Episodes:** Source (coding/manual), SourceId (coded episode, unique), PatientId, Reference, AdmissionDate, DischargeDate, Sex, AgeYears, Separation (Home/Transfer/Died/Other), PrincipalDiagnosis, OtherDiagnoses, Procedures (codes without dots, ; separated), State (ToGroup/Grouped/Ungroupable), VersionId, DrgCode, DrgTitle, Mdc, Los, Band (SameDay/ShortStay/Inlier/LongStay), Weight, Funding, Trace, GroupedBy ("external" for official grouper results), GroupedAt, CreatedAt/By.

## drg.Groups

One DRG in a grouper version.

Patient information: **No link**. Class `DrgGroup` in [DrgModel.cs](../../src/Modules/BrightPAS.Modules.Drg/DrgModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| VersionId | uniqueidentifier | No link | Link to drg.Versions. |
| Code | nvarchar(10) | No link | Unique per version. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| Mdc | nvarchar(10) | Yes | Major diagnostic category. |
| Weight | decimal(8,4) | No link | Cost weight. |
| SameDayWeight | decimal(8,4) | Yes | Weight for a same-day episode, when the version has one. |
| Alos | decimal(6,2) | No link | Average length of stay in days. |
| LowTrim | int | No link | Stays shorter than this (days) are short-stay outliers. |
| HighTrim | int | No link | Stays longer than this (days) are long-stay outliers. |
| PerDiem | decimal(8,4) | No link | Weight added for each day past the high trim point. |

- Unique: VersionId, Code

**Rules and history.** **drg.Groups:** VersionId, Code (unique per version), Title, Mdc, Weight, SameDayWeight, Alos, LowTrim, HighTrim (days), PerDiem (weight per day over the high trim point).

## drg.Rules

Grouping rule: the first rule (by sequence) that matches an episode gives its DRG.

Patient information: **No link**. Class `DrgRule` in [DrgModel.cs](../../src/Modules/BrightPAS.Modules.Drg/DrgModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| VersionId | uniqueidentifier | No link | Link to drg.Versions. |
| Sequence | int | No link | First match wins. |
| DrgCode | nvarchar(10) | No link | DRG given when the rule matches. |
| Diagnoses | nvarchar(1000) | Yes | Principal diagnosis code starts (comma separated); blank = any. |
| Procedures | nvarchar(1000) | Yes | Any procedure starting with one of these (comma separated); blank = none needed. |
| Complications | nvarchar(1000) | Yes | Additional diagnoses that count as complications (comma separated code starts). |
| MinComplications | int | No link | At least this many complication codes among the other diagnoses. |
| AgeFrom | int | Yes | Youngest age the rule matches. |
| AgeTo | int | Yes | Oldest age the rule matches. |

- Index: VersionId, Sequence

**Rules and history.** **drg.Rules:** VersionId, Sequence (first match wins), DrgCode, Diagnoses (principal diagnosis code starts, ; separated), Procedures (code starts), Complications (code starts), MinComplications, AgeFrom, AgeTo.

## drg.Settings

Settings for DRG grouping (one row).

Patient information: **No link**. Class `DrgSettings` in [DrgModel.cs](../../src/Modules/BrightPAS.Modules.Drg/DrgModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| ActiveVersionId | uniqueidentifier | Yes | Grouper version used for new episodes. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **drg.Settings** (one row): ActiveVersionId, UpdatedAt/By.

## drg.Versions

One grouper version, e.g. AR-DRG 11.0 (AU), MS-DRG v43 (US), HRG4+ (GB), WIESNZ25 (NZ).

Patient information: **No link**. Class `DrgVersion` in [DrgModel.cs](../../src/Modules/BrightPAS.Modules.Drg/DrgModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(30) | No link | Unique, e.g. AR-DRG 11.0. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Country | nvarchar(2) | No link | Country. |
| Currency | nvarchar(3) | No link | Currency code, for example NZD. |
| BasePrice | decimal(12,2) | No link | Price for one cost weight (national efficient price, base rate or case-weighted price). |
| IsDemo | bit | No link | Illustrative demo table – not an official grouper. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |

- Unique: Code

**Rules and history.** **drg.Versions:** Code (unique, e.g. AR-DRG 11.0), Name, Country, Currency, BasePrice (price for one cost weight), IsDemo, IsActive, Notes.
