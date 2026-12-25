# Schema `tu`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## tu.Delays

A delay in theatre and its reason.

Patient information: **No link**. Class `TheatreDelay` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| SessionId | uniqueidentifier | No | The theatre list. |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| Minutes | int | No | How many minutes. |
| Reason | nvarchar(30) | No | Reason given by the user. Values: PatientNotReady, SurgeonLate, AnaesthetistLate, EquipmentOrTrays, BedOrWard, Staffing, PreviousCaseOverran, Other. |
| Note | nvarchar(500) | Yes | Free-text note. |
| At | datetimeoffset | No | When it happened. |
| By | nvarchar(200) | No | User who did it. |

- Index: SessionId

**Rules and history.** SessionId, BookingId, Minutes, Reason PatientNotReady/SurgeonLate/AnaesthetistLate/EquipmentOrTrays/BedOrWard/Staffing/PreviousCaseOverran/Other, Note, At, By

## tu.Settings

One setting of the Theatre utilisation module: a name and its value.

Patient information: **No link**. Class `TuSetting` in [SafetyModel.cs](../../src/Modules/BrightPAS.Modules.Safety/SafetyModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Key** (key) | nvarchar(60) | No | Name of the setting. |
| Value | nvarchar(500) | No | The value. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(200) | Yes | User who last changed the row. |

**Rules and history.** targetPercent, turnaroundMinutes, lateGraceMinutes
