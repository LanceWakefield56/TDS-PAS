# Schema `lis`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## lis.Orders

A laboratory order from request to result.

Patient information: **Yes**. Class `LisOrder` in [LisModel.cs](../../src/Modules/BrightPAS.Modules.Lis/LisModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Lab number (LB000001…), printed on the specimen label. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Priority | nvarchar(20) | No link | Routine/Urgent/Stat. Values: Routine, Urgent, Stat. |
| Source | nvarchar(20) | No link | Where it came from. Values: Inpatient, Outpatient, Emergency, Theatre, External. |
| ClinicalNotes | nvarchar(1000) | Yes | Clinical information for the person doing the work. |
| Requester | nvarchar(150) | Yes | Clinician who asked. |
| Status | nvarchar(20) | No link | Requested/Collected/Received/Resulted/Authorised/Rejected/Cancelled. Values: Requested, Collected, Received, Resulted, Authorised, Rejected, Cancelled. |
| RequestedAt | datetimeoffset | No link | When it was requested. |
| RequestedBy | nvarchar(100) | No link | User who requested it. |
| CollectedAt | datetimeoffset | Yes | When it was collected. |
| CollectedBy | nvarchar(100) | Yes | User who collected it. |
| ReceivedAt | datetimeoffset | Yes | When BrightPAS received it. |
| ReceivedBy | nvarchar(100) | Yes | User who received it. |
| RejectReason | nvarchar(300) | Yes | Why the specimen was rejected. |
| AuthorisedAt | datetimeoffset | Yes | When it was authorised. |
| AuthorisedBy | nvarchar(100) | Yes | User who authorised it. |
| Comment | nvarchar(2000) | Yes | Free-text comment. |
| Critical | bit | No link | True when a result is dangerous and must be phoned. |
| CriticalToldTo | nvarchar(150) | Yes | Who was told about the critical result. |
| CriticalToldAt | datetimeoffset | Yes | When they were told. |
| Amendments | nvarchar(max) | Yes | Time-stamped lines. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |
| FiledReportId | uniqueidentifier | Yes | Filed into the laboratory results inbox (when that module is licensed). |

- Index: PatientId
- Index: Status, RequestedAt
- Unique: Number

**Rules and history.** **lis.Orders:** Number (lab number LB000001…, unique), PatientId, Priority (Routine/Urgent/Stat), Source, ClinicalNotes, Requester, Status (Requested/Collected/Received/Resulted/Authorised/Rejected/Cancelled), RequestedAt/By, CollectedAt/By, ReceivedAt/By, RejectReason, AuthorisedAt/By, Comment, Critical, CriticalToldTo, CriticalToldAt, Amendments (time-stamped lines), CancelReason, FiledReportId (labs.Reports when filed).

## lis.Panels

0.80: a test panel (e.g. LFT, FBC + CRP) ordered with one tick.

Patient information: **No link**. Class `LisPanel` in [LisModel.cs](../../src/Modules/BrightPAS.Modules.Lis/LisModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Short code that identifies the row to users. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| TestCodes | nvarchar(1000) | No link | Test codes, comma separated. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

## lis.Qc

A quality control measurement on a laboratory test.

Patient information: **No link**. Class `LisQc` in [LisModel.cs](../../src/Modules/BrightPAS.Modules.Lis/LisModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| TestId | uniqueidentifier | No link | Link to lis.Tests. |
| Level | nvarchar(20) | No link | Control level. |
| Target | decimal(14,4) | No link | Expected value. |
| Sd | decimal(14,4) | No link | Standard deviation. |
| Value | decimal(14,4) | No link | The value. |
| Outcome | nvarchar(10) | No link | Pass/Warn/Fail. Values: Pass, Warn, Fail. |
| Note | nvarchar(300) | Yes | Free-text note. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |

- Index: TestId, At

**Rules and history.** **lis.Qc:** TestId, Level, Target, Sd, Value, Outcome (Pass/Warn/Fail), Note, At, By.

## lis.Ranges

0.80: reference range for a sex and age band; the most specific match wins, otherwise the test's own range.

Patient information: **No link**. Class `LisRange` in [LisModel.cs](../../src/Modules/BrightPAS.Modules.Lis/LisModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| TestId | uniqueidentifier | No link | Link to lis.Tests. |
| Sex | nvarchar(1) | Yes | "F", "M" or null for both. |
| AgeFromYears | int | No link | Youngest age. |
| AgeToYears | int | No link | Up to but not including this age; 0 = no upper age. |
| Low | decimal(14,4) | Yes | Lower limit of normal. |
| High | decimal(14,4) | Yes | Upper limit of normal. |
| CriticalLow | decimal(14,4) | Yes | Phone at or below this value. |
| CriticalHigh | decimal(14,4) | Yes | Phone at or above this value. |

- Index: TestId

## lis.Results

One result of a laboratory order.

Patient information: **Yes**. Class `LisResult` in [LisModel.cs](../../src/Modules/BrightPAS.Modules.Lis/LisModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| OrderId | uniqueidentifier | No link | Link to lis.Orders. |
| TestId | uniqueidentifier | No link | Unique per order. → lis.Tests. |
| Value | decimal(14,4) | Yes | The value. |
| Text | nvarchar(2000) | Yes | The wording. |
| Flag | nvarchar(4) | Yes | N, L, H, LL (critical low), HH (critical high); empty for text results. |
| EnteredAt | datetimeoffset | Yes | When it was entered. |
| EnteredBy | nvarchar(100) | Yes | User who entered it. |
| Source | nvarchar(20) | Yes | "bench" or "analyser". |
| Delta | nvarchar(80) | Yes | 0.80: delta check, e.g. "+62% since 3 Mar" when the change is larger than the test allows. |

- Index: TestId
- Unique: OrderId, TestId

**Rules and history.** **lis.Results:** OrderId, TestId (unique per order), Value, Text, Flag (N/L/H/LL/HH), EnteredAt/By, Source (bench/analyser/amended).

## lis.Settings

Settings and next numbers for the laboratory (one row).

Patient information: **No link**. Class `LisSettings` in [LisModel.cs](../../src/Modules/BrightPAS.Modules.Lis/LisModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| NextNumber | int | No link | The next reference number to hand out. |
| RequireQc | bit | No link | Results for a test can only be authorised after a passing QC run for that test today (off by default). |
| UrgentHours | int | No link | Target hours for urgent orders. |
| StatHours | int | No link | Target hours for stat orders. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **lis.Settings** (one row): NextNumber, RequireQc (default off), UrgentHours (2), StatHours (1), UpdatedAt/By.

## lis.Tests

A test the laboratory does.

Patient information: **No link**. Class `LisTest` in [LisModel.cs](../../src/Modules/BrightPAS.Modules.Lis/LisModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Department | nvarchar(40) | No link | Laboratory department. |
| Specimen | nvarchar(40) | No link | Specimen needed. |
| Container | nvarchar(60) | Yes | Tube or container. |
| IsText | bit | No link | A text result (e.g. a culture) instead of a number. |
| Unit | nvarchar(30) | Yes | Unit of measure. |
| Decimals | int | No link | Decimal places shown. |
| RefLow | decimal(14,4) | Yes | Lower limit of normal. |
| RefHigh | decimal(14,4) | Yes | Upper limit of normal. |
| CriticalLow | decimal(14,4) | Yes | Phone at or below this value. |
| CriticalHigh | decimal(14,4) | Yes | Phone at or above this value. |
| TurnaroundHours | int | No link | Usual hours to a result. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| DeltaPercent | decimal(7,2) | Yes | 0.80: flag a result that changed by more than this percentage since the patient's last authorised result (delta check); null = no check. |

- Unique: Code

**Rules and history.** **lis.Tests:** Code (unique), Name, Department, Specimen, Container, IsText, Unit, Decimals, RefLow, RefHigh, CriticalLow, CriticalHigh, TurnaroundHours, IsActive.
