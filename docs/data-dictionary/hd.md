# Schema `hd`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## hd.Notes

A note on a helpdesk ticket.

Patient information: **No link**. Class `TicketNote` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| TicketId | uniqueidentifier | No link | Link to hd.Tickets. |
| By | nvarchar(100) | No link | User who did it. |
| At | datetimeoffset | No link | When it happened. |
| Text | nvarchar(4000) | No link | The wording. |
| Internal | bit | No link | Only the support team sees internal notes. |

- Index: TicketId

**Rules and history.** TicketId, By, At, Text, Internal – IT only

## hd.Tickets

A request to the IT helpdesk.

Patient information: **No link**. Class `Ticket` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Reference number shown to users. |
| Subject | nvarchar(200) | No link | Subject line. |
| Details | nvarchar(4000) | No link | More detail. |
| Category | nvarchar(12) | No link | Group it is listed under. Values: Access, Fault, Question, Request, Security. |
| Priority | nvarchar(10) | No link | How urgent it is. Values: Low, Normal, High, Urgent. |
| Status | nvarchar(12) | No link | Where the record is in its life; see the values. Values: New, InProgress, Waiting, Resolved, Closed. |
| RaisedBy | nvarchar(100) | No link | User who raised it. |
| AssignedTo | nvarchar(100) | Yes | Staff member it is assigned to. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| DueAt | datetimeoffset | No link | When it is due. |
| ResolvedAt | datetimeoffset | Yes | When it was resolved. |
| Resolution | nvarchar(2000) | Yes | How it was resolved. |
| SupportInfo | nvarchar(500) | Yes | Version, screen and browser at the time (no patient details). |

- Index: RaisedBy
- Index: Status, DueAt
- Unique: Number

**Rules and history.** Number HD-000001 unique, Subject, Details, Category, Priority, Status, RaisedBy, AssignedTo, CreatedAt, DueAt, ResolvedAt, Resolution, SupportInfo – browser and page
