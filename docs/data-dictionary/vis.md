# Schema `vis`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## vis.Rules

Visiting hours and limits for a ward.

Patient information: **No link**. Class `VisitRule` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Ward | nvarchar(100) | No link | Ward name. |
| OpenFrom | time | No link | Visiting starts. |
| OpenTo | time | No link | Visiting ends. |
| MaxPerPatient | int | No link | Most visitors for one patient at a time. |
| MaxOnWard | int | No link | Most visitors on the ward at a time. |
| OutbreakMaxPerPatient | int | No link | Most visitors for one patient during an outbreak. |
| OutbreakOn | bit | No link | True when the outbreak limits apply. |
| Screening | bit | No link | True when visitors answer health questions. |
| Note | nvarchar(500) | Yes | Free-text note. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No link | User who last changed the row. |

- Unique: Ward

**Rules and history.** Ward, OpenFrom, OpenTo, MaxPerPatient, MaxOnWard, OutbreakMaxPerPatient, OutbreakOn, Screening, Note, UpdatedAt

## vis.Visits

A visitor signed in to see a patient.

Patient information: **Yes**. Class `Visit` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Ward | nvarchar(100) | No link | Ward name. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| VisitorName | nvarchar(200) | No link | Name of the visitor. |
| Phone | nvarchar(200) | Yes | Phone number. |
| Relationship | nvarchar(200) | Yes | Relationship to the patient. |
| In | datetimeoffset | No link | When they came in. |
| Out | datetimeoffset | Yes | When they left. |
| Screened | bit | No link | True when the health questions were answered. |
| Allowed | bit | No link | True when they were let in. |
| RefusedReason | nvarchar(200) | Yes | Why they were not let in. |
| OutsideHours | bit | No link | True when outside visiting hours. |
| By | nvarchar(200) | No link | User who did it. |

- Index: PatientId
- Index: Ward, In

**Rules and history.** Ward, PatientId, VisitorName, Phone, Relationship, In, Out, Screened, Allowed, RefusedReason, OutsideHours, By
