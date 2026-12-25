# Schema `aw`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## aw.Alerts

Unusual use of BrightPAS by one user in an hour, for a manager to check.

Patient information: **No link**. Class `AwAlert` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| UserName | nvarchar(100) | No link | Sign-in name of the staff member. |
| Kind | nvarchar(40) | No link | Which kind it is; see the values. |
| Detail | nvarchar(500) | No link | More detail. |
| Count | int | No link | How many times it happened in the hour. |
| At | datetimeoffset | No link | When it happened. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Open, Closed. |
| ClosedBy | nvarchar(100) | Yes | User who closed it. |
| Note | nvarchar(1000) | Yes | Free-text note. |

- Index: Status, At

**Rules and history.** UserName, Kind, Detail, Count, At, Status, ClosedBy, Note

## aw.Campaigns

A practice phishing campaign sent to staff for training.

Patient information: **No link**. Class `AwCampaign` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| Template | nvarchar(40) | No link | Which practice email was used. |
| Audience | nvarchar(100) | No link | Which staff receive it. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: Draft, Sent, Closed. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| SentAt | datetimeoffset | Yes | When it was sent. |

**Rules and history.** Name, Template, Audience, Status Draft/Sent/Closed, CreatedBy/At, SentAt

## aw.Completions

A security lesson finished by a staff member.

Patient information: **No link**. Class `AwCompletion` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| UserName | nvarchar(100) | No link | Sign-in name of the staff member. |
| LessonKey | nvarchar(40) | No link | Which lesson. |
| Score | int | No link | Quiz score. |
| Total | int | No link | Total amount. |
| Passed | bit | No link | True when the check was passed. |
| At | datetimeoffset | No link | When it happened. |

- Index: UserName, LessonKey, At

**Rules and history.** UserName, LessonKey, Score, Total, Passed, At

## aw.Reports

A suspicious email reported by a staff member.

Patient information: **No link**. Class `AwReport` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(10) | No link | Which kind it is; see the values. Values: Email, Link, Phone, Text, Usb, Person, Other. |
| Details | nvarchar(4000) | No link | More detail. |
| PracticeCode | nvarchar(12) | Yes | Code of the practice email, when it was one of ours. |
| IsPractice | bit | No link | True when the email was a practice one. |
| ReportedBy | nvarchar(100) | No link | User who reported it. |
| At | datetimeoffset | No link | When it happened. |
| Status | nvarchar(10) | No link | Where the record is in its life; see the values. Values: New, Checked, Closed. |
| Outcome | nvarchar(1000) | Yes | What the result was. |
| CheckedBy | nvarchar(100) | Yes | User who checked it. |
| TicketNumber | nvarchar(20) | Yes | Helpdesk ticket made from the report. |

- Index: At

**Rules and history.** Kind, Details, PracticeCode, IsPractice, ReportedBy, At, Status, Outcome, CheckedBy, TicketNumber

## aw.Settings

Limits that trigger an unusual-use alert (one row).

Patient information: **No link**. Class `AwSettings` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| RefreshMonths | int | No link | Lessons are due again after this many months. |
| AlertsOn | bit | No link | True when unusual use is watched. |
| ViewsPerHour | int | No link | Patient records opened in an hour before an alert. |
| ExportsPerHour | int | No link | Exports in an hour before an alert. |
| FailedSignInsPerHour | int | No link | Failed sign-ins in an hour before an alert. |
| LastScan | datetimeoffset | Yes | When activity was last checked. |

**Rules and history.** one row: RefreshMonths, AlertsOn, ViewsPerHour, ExportsPerHour, FailedSignInsPerHour, LastScan

## aw.Targets

One staff member in a practice phishing campaign and what they did.

Patient information: **No link**. Class `AwTarget` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| CampaignId | uniqueidentifier | No link | Link to aw.Campaigns. |
| UserName | nvarchar(100) | No link | Sign-in name of the staff member. |
| Email | nvarchar(256) | Yes | Email address. |
| Token | nvarchar(40) | No link | Random, unguessable: the practice link's key. |
| Code | nvarchar(12) | No link | Short code printed in the practice email, so a report can be matched to it. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| OpenedAt | datetimeoffset | Yes | When it was opened. |
| ReportedAt | datetimeoffset | Yes | When it was reported. |

- Unique: CampaignId, UserName
- Unique: Code
- Unique: Token
