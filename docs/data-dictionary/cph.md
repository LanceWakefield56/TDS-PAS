# Schema `cph`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## cph.Photos

A clinical photo, stored encrypted with its location data removed.

Patient information: **Yes**. Class `ClinicalPhoto` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| WoundId | uniqueidentifier | Yes | The wound it shows, if any. |
| Kind | nvarchar(30) | No | Which kind it is; see the values. Values: Wound, PressureInjury, SurgicalSite, Skin, Burn, Other. |
| BodySite | nvarchar(200) | No | Where on the body. |
| ContentType | nvarchar(200) | No | File type, for example application/pdf. |
| Cipher | varbinary(max) | No | Encrypted. |
| Sha256 | nvarchar(64) | No | SHA-256 of the content, to prove that it has not changed. |
| Bytes | int | No | Size in bytes. |
| Consent | nvarchar(30) | No | How the patient agreed; see the values. Values: Verbal, Written, BestInterests. |
| LengthMm | decimal(7,1) | Yes | Wound length in mm. |
| WidthMm | decimal(7,1) | Yes | Wound width in mm. |
| DepthMm | decimal(7,1) | Yes | Wound depth in mm. |
| Note | nvarchar(1000) | Yes | Free-text note. |
| TakenAt | datetimeoffset | No | When it was taken. |
| TakenBy | nvarchar(200) | No | User who taken it. |
| Withdrawn | bit | No | True when consent was withdrawn and the photo is hidden. |
| WithdrawnReason | nvarchar(200) | Yes | Why it was withdrawn. |
| WithdrawnBy | nvarchar(200) | Yes | User who withdrawn it. |

- Index: PatientId, TakenAt
- Index: WoundId

**Rules and history.** PatientId, WoundId, Kind, BodySite, ContentType, Cipher – encrypted, metadata removed, Sha256, Bytes, Consent Verbal/Written/BestInterests, LengthMm, WidthMm, DepthMm, Note, TakenAt/By, Withdrawn, WithdrawnReason/By

## cph.Wounds

A wound or skin problem followed over time.

Patient information: **Yes**. Class `Wound` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Kind | nvarchar(30) | No | Which kind it is; see the values. Values: Wound, PressureInjury, SurgicalSite, Skin, Burn, Other. |
| Site | nvarchar(200) | No | Where on the body. |
| Stage | nvarchar(200) | Yes | Stage or depth. |
| FoundOn | date | No | Date it was found. |
| HealedOn | date | Yes | Date it was healed. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(200) | No | User who created the row. |

- Index: PatientId

**Rules and history.** PatientId, Kind Wound/PressureInjury/SurgicalSite/Skin/Burn/Other, Site, Stage, FoundOn, HealedOn, CreatedAt/By
