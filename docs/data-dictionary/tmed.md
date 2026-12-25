# Schema `tmed`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## tmed.Excursions

A time when trial medicines were stored outside their temperature range.

Patient information: **No link**. Class `Excursion` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StudyId | uniqueidentifier | No link | The study. |
| Location | nvarchar(200) | No link | Place, as text. |
| From | datetimeoffset | No link | Start of the period, or the value before the change. |
| To | datetimeoffset | No link | End of the period, or the value after the change. |
| MaxTemp | decimal(5,1) | No link | Highest temperature in °C. |
| KitsQuarantined | int | No link | Kits set aside. |
| SponsorDecision | nvarchar(500) | Yes | What the sponsor decided. |
| RecordedBy | nvarchar(200) | No link | User who recorded this. |

- Index: StudyId

**Rules and history.** StudyId, Location, From, To, MaxTemp, KitsQuarantined, SponsorDecision, RecordedBy

## tmed.Kits

A numbered kit of trial medicine.

Patient information: **Yes**. Class `TrialKit` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StudyId | uniqueidentifier | No link | The study. |
| KitNumber | nvarchar(40) | No link | Number on the kit. |
| BlindedLabel | nvarchar(200) | No link | What the label says – the same for every arm (for example "BOWEL-PREP study medicine, kit 1042"). |
| Treatment | nvarchar(200) | No link | The real treatment, hidden: shown only through an audited emergency unblinding. |
| Lot | nvarchar(40) | Yes | Lot number. |
| Expiry | date | Yes | Expiry date. |
| Units | int | No link | Units in the kit. |
| Location | nvarchar(100) | No link | Place, as text. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: InStock, Quarantined, Dispensed, Returned, Destroyed, Expired. |
| ParticipantId | uniqueidentifier | Yes | The participant it was given to. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| DispensedAt | datetimeoffset | Yes | When it was dispensed. |
| DispensedBy | nvarchar(200) | Yes | User who dispensed it. |
| UnitsReturned | int | Yes | Units brought back. |
| ReturnedAt | datetimeoffset | Yes | When it was returned. |
| Note | nvarchar(500) | Yes | Free-text note. |
| ReceivedAt | datetimeoffset | No link | When BrightPAS received it. |
| ReceivedBy | nvarchar(200) | No link | User who received it. |

- Index: ParticipantId
- Unique: StudyId, KitNumber

**Rules and history.** StudyId, KitNumber unique per study, BlindedLabel, Treatment – hidden, shown only by unblinding, Lot, Expiry, Units, Location, Status InStock/Quarantined/Dispensed/Returned/Destroyed/Expired, ParticipantId, PatientId, DispensedAt/By, UnitsReturned, ReturnedAt, Note, ReceivedAt/By

## tmed.Unblindings

An emergency unblinding: who learned the treatment and why.

Patient information: **Yes**. Class `Unblinding` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| KitId | uniqueidentifier | No link | The kit. |
| ParticipantId | uniqueidentifier | Yes | The participant. |
| Reason | nvarchar(500) | No link | Reason given by the user. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(200) | No link | User who did it. |

- Index: KitId

**Rules and history.** KitId, ParticipantId, Reason, At, By
