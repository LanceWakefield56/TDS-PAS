# Schema `labs`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## labs.Messages

Every HL7 message received, kept as received (for troubleshooting and medico-legal record).

Patient information: **No link**. Class `LabMessage` in [LabsModel.cs](../../src/Modules/BrightPAS.Modules.Labs/LabsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ReceivedAt | datetimeoffset | No link | When BrightPAS received it. |
| Source | nvarchar(20) | No link | MLLP/Upload. |
| ControlId | nvarchar(50) | Yes | MSH-10. |
| SendingFacility | nvarchar(100) | Yes | MSH-4. |
| MessageType | nvarchar(20) | Yes | MSH-9. |
| Raw | nvarchar(max) | No link | The message exactly as received. |
| Outcome | nvarchar(20) | No link | Accepted/Duplicate/Rejected. Values: Accepted, Duplicate, Rejected. |
| Error | nvarchar(1000) | Yes | Error message, if it failed. |
| ReceivedBy | nvarchar(100) | No link | User who received it. |

- Index: ControlId
- Index: ReceivedAt
- Index: SendingFacility, ControlId

**Rules and history.** Every inbound HL7 message as received. Id, ReceivedAt, Source (MLLP/Upload), ControlId (MSH-10), SendingFacility (MSH-4), MessageType (MSH-9), Raw (nvarchar(max)), Outcome (Accepted/Duplicate/Rejected), Error, ReceivedBy.

## labs.Observations

One result line on a laboratory report.

Patient information: **Yes**. Class `LabObservation` in [LabsModel.cs](../../src/Modules/BrightPAS.Modules.Labs/LabsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ReportId | uniqueidentifier | No link | Link to labs.Reports. |
| Sequence | int | No link | Position in the list, lowest first. |
| Code | nvarchar(50) | No link | Short code that identifies the row to users. |
| Name | nvarchar(200) | No link | OBX-3. |
| ValueType | nvarchar(5) | Yes | OBX-2. |
| Value | nvarchar(4000) | No link | OBX-5, repetitions joined by new lines. |
| Units | nvarchar(50) | Yes | OBX-6. |
| ReferenceRange | nvarchar(60) | Yes | OBX-7. |
| Flag | nvarchar(5) | Yes | HL7 abnormal flag: H, L, HH, LL, A, AA, N or empty. |
| Comment | nvarchar(2000) | Yes | NTE after the OBX. |

- Index: ReportId

**Rules and history.** One OBX. Sequence, Code/Name (OBX-3), ValueType (OBX-2), Value (OBX-5, repetitions joined by new lines), Units (OBX-6), ReferenceRange (OBX-7), Flag (OBX-8: H, L, HH, LL, A, AA, N), Comment (NTE after the OBX).

## labs.Reports

One report (OBR) – a test or panel – with its observations.

Patient information: **Yes**. Class `LabReport` in [LabsModel.cs](../../src/Modules/BrightPAS.Modules.Labs/LabsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| MessageId | uniqueidentifier | No link | Link to labs.Messages. |
| PatientId | uniqueidentifier | Yes | Null = unmatched. → patients.Patients. |
| MatchStatus | nvarchar(20) | No link | Matched/Unmatched/ManuallyMatched. Values: Matched, Unmatched, ManuallyMatched. |
| MatchNote | nvarchar(300) | Yes | How the patient was matched, or why not. |
| MatchedBy | nvarchar(100) | Yes | User who matched it. |
| PatientNhi | nvarchar(7) | Yes | NHI number as sent. |
| PatientMrn | nvarchar(20) | Yes | Hospital number as sent. |
| PatientFamilyName | nvarchar(100) | No link | Family name as sent. |
| PatientGivenNames | nvarchar(150) | No link | Given names as sent. |
| PatientDateOfBirth | date | Yes | Date of birth as sent. |
| Laboratory | nvarchar(100) | No link | Laboratory that sent it. |
| PlacerOrderNumber | nvarchar(50) | Yes | OBR-2. |
| AccessionNumber | nvarchar(50) | Yes | OBR-3. |
| TestCode | nvarchar(50) | No link | Laboratory's test code. |
| TestName | nvarchar(200) | No link | OBR-4. |
| RequestedBy | nvarchar(150) | Yes | User who requested it. |
| RequestedByCode | nvarchar(30) | Yes | OBR-16. |
| CollectedAt | datetimeoffset | Yes | OBR-7. |
| ReportedAt | datetimeoffset | Yes | OBR-22. |
| ResultStatus | nvarchar(20) | No link | OBR-25: Preliminary/Final/Corrected/Cancelled/Partial. Values: Preliminary, Final, Corrected, Cancelled, Partial. |
| IsAbnormal | bit | No link | True when a result is outside its range. |
| Comment | nvarchar(4000) | Yes | NTE. |
| ReceivedAt | datetimeoffset | No link | When BrightPAS received it. |
| SupersededById | uniqueidentifier | Yes | Link to labs.Reports. |
| AcknowledgedAt | datetimeoffset | Yes | When it was acknowledged. |
| AcknowledgedBy | nvarchar(100) | Yes | User who acknowledged it. |
| AcknowledgementComment | nvarchar(1000) | Yes | Comment from the clinician who read it. |

- Index: AcknowledgedAt, ReceivedAt
- Index: Laboratory, AccessionNumber, TestCode
- Index: MessageId
- Index: PatientId
- Index: SupersededById

**Rules and history.** One OBR. PatientId (null = unmatched), MatchStatus (Matched/Unmatched/ManuallyMatched), MatchNote, MatchedBy; patient as sent (PatientNhi, PatientMrn, PatientFamilyName, PatientGivenNames, PatientDateOfBirth); Laboratory, PlacerOrderNumber (OBR-2), AccessionNumber (OBR-3), TestCode/TestName (OBR-4), RequestedBy/RequestedByCode (OBR-16), CollectedAt (OBR-7), ReportedAt (OBR-22), ResultStatus (OBR-25: Preliminary/Final/Corrected/Cancelled/Partial), IsAbnormal, Comment (NTE), ReceivedAt, SupersededById, AcknowledgedAt/By/Comment. Code systems: NZPOCS/LOINC for tests (spec 7.15).
