# Schema `ret`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## ret.Returns

A return prepared for a government agency.

Patient information: **No link**. Class `GovReturn` in [InsightModel.cs](../../src/Modules/BrightPAS.Modules.Insight/InsightModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Format | nvarchar(20) | No link | AU-APC/UK-APC/US-IP. |
| FromDay | date | No link | First day covered. |
| ToDay | date | No link | Last day covered. |
| Status | nvarchar(10) | No link | Draft = has problems to fix; Ready = passed every check. Values: Draft, Ready, Submitted, Withdrawn. |
| Records | int | No link | Number of records. |
| ProblemCount | int | No link | Number of problems found. |
| Problems | nvarchar(4000) | No link | One problem per line ("Record 3, SEX: …"). |
| FileText | nvarchar(max) | No link | Patient-level return file. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| SubmittedAt | datetimeoffset | Yes | When it was submitted. |
| SubmittedBy | nvarchar(100) | Yes | User who submitted it. |
| Reference | nvarchar(100) | Yes | Reference given by the other party. |

- Index: Format, CreatedAt

**Rules and history.** **ret.Returns:** Format (AU-APC/UK-APC/US-IP), FromDay, ToDay, Status (Draft/Ready/Submitted/Withdrawn), Records, ProblemCount, Problems, FileText (patient-level return file), CreatedAt/By, SubmittedAt/By, Reference. **R**
