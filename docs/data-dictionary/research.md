# Schema `research`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## research.ExtractColumns

One column of a de-identified extract and how it was changed.

Patient information: **No link**. Class `ExtractColumn` in [ResearchModel.cs](../../src/Modules/BrightPAS.Modules.Research/ResearchModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **ExtractId** (key) | uniqueidentifier | No link | Link to research.Extracts. |
| **Column** (key) | nvarchar(40) | No link | Column name. |
| Position | int | No link | Position in the file. |

**Rules and history.** **research.Extracts**: Number (unique DX-yyyy-nnn), Title, Dataset, Level (Pseudonymised, DeIdentified, Aggregate), FromDate, ToDate, Purpose, Recipient, EthicsReference, MaoriDataGovernance, SmallCell, RemoveSmallGroups, Status (Draft, Submitted, Approved, Declined, Released), Rows, MinGroupSize, AtRiskRows, SuppressedCells, RequestedBy/At, DecidedBy/At, DecisionNote, ReleasedBy/At, Downloads. **research.ExtractColumns** (ExtractId + Column, Position). **research.StudyCodes** (ExtractId + PatientId, Code unique per extract) – the pseudonym linking key. **research.Settings** (NextNumber).

## research.Extracts

An extract request: what, why, for whom, at which level; approved by the Privacy Officer when patient-level.

Patient information: **No link**. Class `Extract` in [ResearchModel.cs](../../src/Modules/BrightPAS.Modules.Research/ResearchModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique DX-yyyy-nnn. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| Dataset | nvarchar(30) | No link | Data set used. |
| Level | nvarchar(16) | No link | Pseudonymised, DeIdentified, Aggregate. Values: Pseudonymised, DeIdentified, Aggregate. |
| FromDate | date | No link | First day covered. |
| ToDate | date | No link | Last day covered. |
| Purpose | nvarchar(20) | No link | What it is for. Values: QualityImprovement, Board, Benchmarking, Teaching, Research, Audit. |
| Recipient | nvarchar(200) | No link | Who receives it. |
| EthicsReference | nvarchar(100) | Yes | Ethics approval number. |
| MaoriDataGovernance | nvarchar(1000) | Yes | Māori data governance approval. |
| SmallCell | int | No link | Smallest group that may be shown. |
| RemoveSmallGroups | bit | No link | True when small groups are left out. |
| Status | nvarchar(12) | No link | Draft, Submitted, Approved, Declined, Released. Values: Draft, Submitted, Approved, Declined, Released. |
| Rows | int | Yes | Number of rows. |
| MinGroupSize | int | Yes | Smallest group found. |
| AtRiskRows | int | Yes | Rows in groups that are too small. |
| SuppressedCells | int | Yes | Values removed. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| DecisionNote | nvarchar(2000) | Yes | Note written with the decision. |
| ReleasedBy | nvarchar(100) | Yes | User who released it. |
| ReleasedAt | datetimeoffset | Yes | When it was released. |
| Downloads | int | No link | How many times it was downloaded. |

- Index: Status, RequestedAt
- Unique: Number

**Rules and history.** **research.Extracts**: Number (unique DX-yyyy-nnn), Title, Dataset, Level (Pseudonymised, DeIdentified, Aggregate), FromDate, ToDate, Purpose, Recipient, EthicsReference, MaoriDataGovernance, SmallCell, RemoveSmallGroups, Status (Draft, Submitted, Approved, Declined, Released), Rows, MinGroupSize, AtRiskRows, SuppressedCells, RequestedBy/At, DecidedBy/At, DecisionNote, ReleasedBy/At, Downloads. **research.ExtractColumns** (ExtractId + Column, Position). **research.StudyCodes** (ExtractId + PatientId, Code unique per extract) – the pseudonym linking key. **research.Settings** (NextNumber).

## research.Settings

Settings for de-identified extracts (one row).

Patient information: **No link**. Class `ResearchSettings` in [ResearchModel.cs](../../src/Modules/BrightPAS.Modules.Research/ResearchModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| NextNumber | int | No link | The next reference number to hand out. |

**Rules and history.** **research.Extracts**: Number (unique DX-yyyy-nnn), Title, Dataset, Level (Pseudonymised, DeIdentified, Aggregate), FromDate, ToDate, Purpose, Recipient, EthicsReference, MaoriDataGovernance, SmallCell, RemoveSmallGroups, Status (Draft, Submitted, Approved, Declined, Released), Rows, MinGroupSize, AtRiskRows, SuppressedCells, RequestedBy/At, DecidedBy/At, DecisionNote, ReleasedBy/At, Downloads. **research.ExtractColumns** (ExtractId + Column, Position). **research.StudyCodes** (ExtractId + PatientId, Code unique per extract) – the pseudonym linking key. **research.Settings** (NextNumber).

## research.StudyCodes

Pseudonym linking key (spec 7.21.1): study code ↔ patient, readable only by the Privacy Officer.

Patient information: **Yes**. Class `StudyCode` in [ResearchModel.cs](../../src/Modules/BrightPAS.Modules.Research/ResearchModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **ExtractId** (key) | uniqueidentifier | No link | Link to research.Extracts. |
| **PatientId** (key) | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Code | nvarchar(12) | No link | Short code that identifies the row to users. |

- Index: PatientId
- Unique: ExtractId, Code

**Rules and history.** **research.Extracts**: Number (unique DX-yyyy-nnn), Title, Dataset, Level (Pseudonymised, DeIdentified, Aggregate), FromDate, ToDate, Purpose, Recipient, EthicsReference, MaoriDataGovernance, SmallCell, RemoveSmallGroups, Status (Draft, Submitted, Approved, Declined, Released), Rows, MinGroupSize, AtRiskRows, SuppressedCells, RequestedBy/At, DecidedBy/At, DecisionNote, ReleasedBy/At, Downloads. **research.ExtractColumns** (ExtractId + Column, Position). **research.StudyCodes** (ExtractId + PatientId, Code unique per extract) – the pseudonym linking key. **research.Settings** (NextNumber).
