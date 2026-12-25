# Schema `bio`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## bio.Moves

A move of a biobank sample from one place to another.

Patient information: **Yes**. Class `SampleMove` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| SampleId | uniqueidentifier | No | Link to bio.Samples. |
| To | nvarchar(30) | No | End of the period, or the value after the change. Values: Stored, Out, Used, Shipped, Destroyed, ToDestroy. |
| Where | nvarchar(200) | Yes | Where it was put. |
| Note | nvarchar(500) | Yes | Free-text note. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(200) | No | User who did it. |

- Index: SampleId

**Rules and history.** SampleId, To, Where, Note, At, By

## bio.Samples

A biobank sample from a study participant and where it is stored.

Patient information: **Yes**. Class `Sample` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Barcode | nvarchar(40) | No | Barcode printed on the item. |
| StudyId | uniqueidentifier | No | The study. |
| ParticipantId | uniqueidentifier | No | The participant it came from. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Kind | nvarchar(30) | No | Which kind it is; see the values. Values: Blood, Serum, Plasma, Tissue, Stool, Urine, Dna, Other. |
| Volume | decimal(9,2) | Yes | Volume or amount, with its unit. |
| Unit | nvarchar(10) | Yes | Unit of measure. |
| CollectedAt | datetimeoffset | No | When it was collected. |
| CollectedBy | nvarchar(200) | No | User who collected it. |
| FutureUse | bit | No | Kept for future research (beyond this study) – needs the participant's consent for samples for future use. |
| Freezer | nvarchar(40) | Yes | Freezer name. |
| Rack | nvarchar(20) | Yes | Rack in the freezer. |
| Box | nvarchar(20) | Yes | Box in the rack. |
| Position | nvarchar(10) | Yes | One sample per position. |
| Status | nvarchar(30) | No | Where the record is in its life; see the values. Values: Stored, Out, Used, Shipped, Destroyed, ToDestroy. |

- Index: Freezer, Rack, Box, Position
- Index: ParticipantId
- Index: PatientId
- Unique: Barcode

**Rules and history.** Barcode unique, StudyId, ParticipantId, PatientId, Kind Blood/Serum/Plasma/Tissue/Stool/Urine/Dna/Other, Volume, Unit, CollectedAt/By, FutureUse, Freezer, Rack, Box, Position – one sample per position, Status Stored/Out/Used/Shipped/Destroyed/ToDestroy
