# Schema `bench`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## bench.Benchmarks

A peer or national figure for one indicator over a period (loaded from a file).

Patient information: **No link**. Class `Benchmark` in [PerformanceModel.cs](../../src/Modules/BrightPAS.Modules.Performance/PerformanceModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Indicator | nvarchar(40) | No | The measure compared. |
| PeerGroup | nvarchar(100) | No | Hospitals it is compared with. |
| FromDay | date | No | Unique together. |
| ToDay | date | No | Last day covered. |
| Value | decimal(12,3) | No | Per 100 (a percentage) unless the indicator says otherwise. |
| Better | nvarchar(10) | No | Lower/Higher. Values: Lower, Higher. |
| Source | nvarchar(200) | No | Where it came from. |
| IsDemo | bit | No | True for example figures, not real peers. |
| ImportedAt | datetimeoffset | No | When it was imported. |
| ImportedBy | nvarchar(100) | No | User who imported it. |

- Unique: Indicator, PeerGroup, FromDay

**Rules and history.** **bench.Benchmarks:** Indicator, PeerGroup, FromDay (unique together), ToDay, Value (per 100), Better (Lower/Higher), Source, IsDemo, ImportedAt/By. **P**
