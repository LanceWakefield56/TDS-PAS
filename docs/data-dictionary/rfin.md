# Schema `rfin`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## rfin.Budget

One line of a study's budget.

Patient information: **No link**. Class `BudgetLine` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| StudyId | uniqueidentifier | No link | The study. |
| Item | nvarchar(200) | No link | What it is for. |
| Kind | nvarchar(30) | No link | Which kind it is; see the values. Values: PerParticipant, PerVisit, Fixed, Overhead. |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |
| Quantity | int | No link | How many. |
| Funder | nvarchar(200) | Yes | Grant or funder this line is charged to (blank = the sponsor). |

- Index: StudyId

**Rules and history.** StudyId, Item, Kind PerParticipant/PerVisit/Fixed/Overhead, Amount, Quantity, Funder – blank = sponsor

## rfin.Counter

The next reference number of the Research finance module (one row).

Patient information: **No link**. Class `RfinCounter` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Next | int | No link | The next reference number to hand out. |

## rfin.InvoiceLines

One line on an invoice to a study sponsor.

Patient information: **No link**. Class `SponsorInvoiceLine` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| InvoiceId | uniqueidentifier | No link | Link to rfin.Invoices. |
| VisitItemId | uniqueidentifier | No link | The study visit item billed (stv.VisitItems) – each is billed once. |
| StudyNumber | nvarchar(30) | No link | Participant's study number. |
| Visit | nvarchar(100) | No link | Study visit. |
| Item | nvarchar(200) | No link | What was done. |
| DoneOn | date | No link | Date it was done. |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |

- Index: InvoiceId
- Index: VisitItemId

**Rules and history.** InvoiceId, VisitItemId – stv.VisitItems, billed once, StudyNumber, Visit, Item, DoneOn, Amount

## rfin.Invoices

An invoice to a study sponsor.

Patient information: **No link**. Class `SponsorInvoice` in [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Reference number shown to users. |
| StudyId | uniqueidentifier | No link | The study. |
| From | date | No link | Start of the period, or the value before the change. |
| To | date | No link | End of the period, or the value after the change. |
| Total | decimal(12,2) | No link | Total amount. |
| Status | nvarchar(30) | No link | Where the record is in its life; see the values. Values: Draft, Sent, Paid, Cancelled. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(200) | No link | User who created the row. |
| PaidOn | date | Yes | Date it was paid. |

- Index: StudyId
- Unique: Number

**Rules and history.** Number RI00001, StudyId, From, To, Total, Status Draft/Sent/Paid/Cancelled, CreatedAt/By, PaidOn
