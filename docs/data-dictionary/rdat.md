# Schema `rdat`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## rdat.Monitors

A sponsor's monitor (a BrightPAS user) allowed to see one study's participants, visits and adverse events until a date.

Patient information: **No link**. Class `MonitorGrant` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StudyId | uniqueidentifier | No link | The study. |
| UserName | nvarchar(100) | No link | A Research monitor user. |
| Organisation | nvarchar(200) | No link | Name of the organisation. |
| Until | date | No link | When access ends. |
| Revoked | bit | No link | True when access was ended early. |
| GrantedAt | datetimeoffset | No link | When it was granted. |
| GrantedBy | nvarchar(200) | No link | User who granted it. |

- Index: UserName, StudyId

**Rules and history.** StudyId, UserName – a Research monitor user, Organisation, Until, Revoked, GrantedAt/By

## rdat.Projects

An analysis project in the trusted research environment: counts only, small numbers hidden, nothing patient-level leaves.

Patient information: **No link**. Class `TreProject` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| Purpose | nvarchar(2000) | No link | What the research is for. |
| EthicsReference | nvarchar(100) | Yes | Ethics approval number. |
| StudyId | uniqueidentifier | Yes | The study. |
| Researcher | nvarchar(100) | No link | Researcher with access. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Requested, Approved, Declined, Closed. |
| Until | date | Yes | When access ends. |
| DecidedBy | nvarchar(200) | Yes | User who decided it. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| Queries | int | No link | Number of queries run. |
| RequestedAt | datetimeoffset | No link | When it was requested. |

- Index: Researcher

**Rules and history.** Title, Purpose, EthicsReference, StudyId, Researcher, Status Requested/Approved/Declined/Closed, Until, DecidedBy/At, Queries, RequestedAt
