# Schema `gov`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## gov.Catalogue

What the organisation records about one dataset. Without an entry a dataset is Confidential if it shows patient details, Internal otherwise.

Patient information: **No link**. Class `CatalogueEntry` in [InsightModel.cs](../../src/Modules/BrightPAS.Modules.Insight/InsightModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Dataset** (key) | nvarchar(40) | No link | Key. |
| Classification | nvarchar(15) | No link | Public/Internal/Confidential/Restricted. Values: Public, Internal, Confidential, Restricted. |
| Owner | nvarchar(100) | No link | Person accountable for the data. |
| Steward | nvarchar(100) | Yes | Person who looks after the data day to day. |
| RetentionYears | int | No link | Years it must be kept. |
| LawfulBasis | nvarchar(300) | Yes | Legal reason for holding it. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** **gov.Catalogue:** Dataset (key), Classification (Public/Internal/Confidential/Restricted), Owner, Steward, RetentionYears, LawfulBasis, Notes, UpdatedAt/By. **C** · **gov.Requests:** Dataset, RequestedBy, Purpose, Status (Pending/Approved/Declined/Withdrawn), RequestedAt, DecidedBy/At, ExpiresOn, Note. **C**

## gov.Requests

A request to use a data set, and the decision.

Patient information: **No link**. Class `AccessRequest` in [InsightModel.cs](../../src/Modules/BrightPAS.Modules.Insight/InsightModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Dataset | nvarchar(40) | No link | Key. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| Purpose | nvarchar(500) | No link | What the data is for. |
| Status | nvarchar(10) | No link | Pending/Approved/Declined/Withdrawn. Values: Pending, Approved, Declined, Withdrawn. |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| ExpiresOn | date | Yes | Date it stops being valid. |
| Note | nvarchar(500) | Yes | Free-text note. |

- Index: Dataset, RequestedBy, Status
- Index: Status, RequestedAt

**Rules and history.** **gov.Catalogue:** Dataset (key), Classification (Public/Internal/Confidential/Restricted), Owner, Steward, RetentionYears, LawfulBasis, Notes, UpdatedAt/By. **C** · **gov.Requests:** Dataset, RequestedBy, Purpose, Status (Pending/Approved/Declined/Withdrawn), RequestedAt, DecidedBy/At, ExpiresOn, Note. **C**
