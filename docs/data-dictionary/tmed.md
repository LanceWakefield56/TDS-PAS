# Schema `tmed`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## tmed.Excursions

A time when trial medicines were stored outside their temperature range.

Patient information: **No link**. Class `Excursion` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| StudyId | uniqueidentifier | No | The study. |
| Location | nvarchar(200) | No | Place, as text. |
| From | datetimeoffset | No | Start of the period, or the value before the change. |
| To | datetimeoffset | No | End of the period, or the value after the change. |
| MaxTemp | decimal(5,1) | No | Highest temperature in °C. |
| KitsQuarantined | int | No | Kits set aside. |
| SponsorDecision | nvarchar(500) | Yes | What the sponsor decided. |
| RecordedBy | nvarchar(200) | No | User who recorded this. |

- Index: StudyId

**Rules and history.** StudyId, Location, From, To, MaxTemp, KitsQuarantined, SponsorDecision, RecordedBy

## tmed.Kits

A numbered kit of trial medicine.

Patient information: **Yes**. Class `TrialKit` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| StudyId | uniqueidentifier | No | The study. |
| KitNumber | nvarchar(40) | No | Number on the kit. |
| BlindedLabel | nvarchar(200) | No | What the label says – the same for every arm (for example "BOWEL-PREP study medicine, kit 1042"). |
| Treatment | nvarchar(200) | No | The real treatment, hidden: shown only through an audited emergency unblinding. |
| Lot | nvarchar(40) | Yes | Lot number. |
| Expiry | date | Yes | Expiry date. |
| Units | int | No | Units in the kit. |
| Location | nvarchar(100) | No | Place, as text. |
| Status | nvarchar(30) | No | Where the record is in its life; see the values. Values: InStock, Quarantined, Dispensed, Returned, Destroyed, Expired. |
| ParticipantId | uniqueidentifier | Yes | The participant it was given to. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| DispensedAt | datetimeoffset | Yes | When it was dispensed. |
| DispensedBy | nvarchar(200) | Yes | User who dispensed it. |
| UnitsReturned | int | Yes | Units brought back. |
| ReturnedAt | datetimeoffset | Yes | When it was returned. |
| Note | nvarchar(500) | Yes | Free-text note. |
| ReceivedAt | datetimeoffset | No | When BrightPAS received it. |
| ReceivedBy | nvarchar(200) | No | User who received it. |

- Index: ParticipantId
- Unique: StudyId, KitNumber

**Rules and history.** StudyId, KitNumber unique per study, BlindedLabel, Treatment – hidden, shown only by unblinding, Lot, Expiry, Units, Location, Status InStock/Quarantined/Dispensed/Returned/Destroyed/Expired, ParticipantId, PatientId, DispensedAt/By, UnitsReturned, ReturnedAt, Note, ReceivedAt/By

## tmed.Unblindings

An emergency unblinding: who learned the treatment and why.

Patient information: **Yes**. Class `Unblinding` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| KitId | uniqueidentifier | No | The kit. |
| ParticipantId | uniqueidentifier | Yes | The participant. |
| Reason | nvarchar(500) | No | Reason given by the user. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(200) | No | User who did it. |

- Index: KitId

**Rules and history.** KitId, ParticipantId, Reason, At, By
