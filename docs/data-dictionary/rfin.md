# Schema `rfin`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## rfin.Budget

One line of a study's budget.

Patient information: **No link**. Class `BudgetLine` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| StudyId | uniqueidentifier | No | The study. |
| Item | nvarchar(200) | No | What it is for. |
| Kind | nvarchar(30) | No | Which kind it is; see the values. Values: PerParticipant, PerVisit, Fixed, Overhead. |
| Amount | decimal(12,2) | No | Amount of money or quantity, in the unit the table uses. |
| Quantity | int | No | How many. |
| Funder | nvarchar(200) | Yes | Grant or funder this line is charged to (blank = the sponsor). |

- Index: StudyId

**Rules and history.** StudyId, Item, Kind PerParticipant/PerVisit/Fixed/Overhead, Amount, Quantity, Funder – blank = sponsor

## rfin.Counter

The next reference number of the Research finance module (one row).

Patient information: **No link**. Class `RfinCounter` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| Next | int | No | The next reference number to hand out. |

## rfin.InvoiceLines

One line on an invoice to a study sponsor.

Patient information: **No link**. Class `SponsorInvoiceLine` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| InvoiceId | uniqueidentifier | No | Link to rfin.Invoices. |
| VisitItemId | uniqueidentifier | No | The study visit item billed (stv.VisitItems) – each is billed once. |
| StudyNumber | nvarchar(30) | No | Participant's study number. |
| Visit | nvarchar(100) | No | Study visit. |
| Item | nvarchar(200) | No | What was done. |
| DoneOn | date | No | Date it was done. |
| Amount | decimal(12,2) | No | Amount of money or quantity, in the unit the table uses. |

- Index: InvoiceId
- Index: VisitItemId

**Rules and history.** InvoiceId, VisitItemId – stv.VisitItems, billed once, StudyNumber, Visit, Item, DoneOn, Amount

## rfin.Invoices

An invoice to a study sponsor.

Patient information: **No link**. Class `SponsorInvoice` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Number | nvarchar(20) | No | Reference number shown to users. |
| StudyId | uniqueidentifier | No | The study. |
| From | date | No | Start of the period, or the value before the change. |
| To | date | No | End of the period, or the value after the change. |
| Total | decimal(12,2) | No | Total amount. |
| Status | nvarchar(30) | No | Where the record is in its life; see the values. Values: Draft, Sent, Paid, Cancelled. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(200) | No | User who created the row. |
| PaidOn | date | Yes | Date it was paid. |

- Index: StudyId
- Unique: Number

**Rules and history.** Number RI00001, StudyId, From, To, Total, Status Draft/Sent/Paid/Cancelled, CreatedAt/By, PaidOn
