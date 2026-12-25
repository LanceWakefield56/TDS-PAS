# Schema `pastoral`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## pastoral.Feedback

Feedback from a patient or visitor.

Patient information: **Yes**. Class `Feedback` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(12) | No link | Compliment/Survey. Values: Compliment, Survey. |
| Area | nvarchar(60) | No link | Ward or area. |
| Rating | int | Yes | 1 (very poor) to 5 (very good). |
| WouldRecommend | bit | Yes | True when they would recommend the hospital. |
| Comment | nvarchar(2000) | Yes | Free-text comment. |
| StaffNamed | nvarchar(200) | Yes | Staff they mentioned. |
| PatientId | uniqueidentifier | Yes | Optional. → patients.Patients. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: At
- Index: PatientId

**Rules and history.** **pastoral.Requests:** PatientId, Faith, Request, Urgent, Status (Open/Visited/Closed), RequestedAt/By, VisitedAt/By, Note. **R** · **pastoral.Volunteers:** Name, Phone, Roles, CheckedOn, CheckExpires, IsActive. **P** · **pastoral.Shifts:** VolunteerId, Date, Hours, Area. **I** · **pastoral.Feedback:** Kind (Compliment/Survey), Area, Rating (1–5), WouldRecommend, Comment, StaffNamed, PatientId (optional), At, By. **R**

## pastoral.Requests

A request to see a chaplain or cultural support.

Patient information: **Yes**. Class `ChaplainRequest` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | Optional. → patients.Patients. |
| Faith | nvarchar(60) | Yes | Faith or culture. |
| Request | nvarchar(500) | No link | What they asked for. |
| Urgent | bit | No link | True when urgent. |
| Status | nvarchar(8) | No link | Open/Visited/Closed. Values: Open, Visited, Closed. |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| VisitedBy | nvarchar(100) | Yes | User who visited it. |
| VisitedAt | datetimeoffset | Yes | When it was visited. |
| Note | nvarchar(1000) | Yes | Free-text note. |

- Index: PatientId
- Index: Status, RequestedAt

**Rules and history.** **pastoral.Requests:** PatientId, Faith, Request, Urgent, Status (Open/Visited/Closed), RequestedAt/By, VisitedAt/By, Note. **R** · **pastoral.Volunteers:** Name, Phone, Roles, CheckedOn, CheckExpires, IsActive. **P** · **pastoral.Shifts:** VolunteerId, Date, Hours, Area. **I** · **pastoral.Feedback:** Kind (Compliment/Survey), Area, Rating (1–5), WouldRecommend, Comment, StaffNamed, PatientId (optional), At, By. **R**

## pastoral.Shifts

Time worked by a volunteer.

Patient information: **No link**. Class `VolunteerShift` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| VolunteerId | uniqueidentifier | No link | Link to pastoral.Volunteers. |
| Date | date | No link | The date. |
| Hours | decimal(4,1) | No link | Hours worked. |
| Area | nvarchar(60) | No link | Where they helped. |
| By | nvarchar(100) | No link | User who did it. |

- Index: Date
- Index: VolunteerId, Date

**Rules and history.** **pastoral.Requests:** PatientId, Faith, Request, Urgent, Status (Open/Visited/Closed), RequestedAt/By, VisitedAt/By, Note. **R** · **pastoral.Volunteers:** Name, Phone, Roles, CheckedOn, CheckExpires, IsActive. **P** · **pastoral.Shifts:** VolunteerId, Date, Hours, Area. **I** · **pastoral.Feedback:** Kind (Compliment/Survey), Area, Rating (1–5), WouldRecommend, Comment, StaffNamed, PatientId (optional), At, By. **R**

## pastoral.Volunteers

A volunteer.

Patient information: **No link**. Class `Volunteer` in [CareModel.cs](../../src/Modules/BrightPAS.Modules.Care/CareModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Name shown on screen. |
| Phone | nvarchar(30) | Yes | Phone number. |
| Roles | nvarchar(200) | No link | What they can help with. |
| CheckedOn | date | Yes | Date it was checked. |
| CheckExpires | date | Yes | Date the police check runs out. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Index: Name

**Rules and history.** **pastoral.Requests:** PatientId, Faith, Request, Urgent, Status (Open/Visited/Closed), RequestedAt/By, VisitedAt/By, Note. **R** · **pastoral.Volunteers:** Name, Phone, Roles, CheckedOn, CheckExpires, IsActive. **P** · **pastoral.Shifts:** VolunteerId, Date, Hours, Area. **I** · **pastoral.Feedback:** Kind (Compliment/Survey), Area, Rating (1–5), WouldRecommend, Comment, StaffNamed, PatientId (optional), At, By. **R**
