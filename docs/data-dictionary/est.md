# Schema `est`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## est.AddOns

An extra item added to an estimate, with its fee.

Patient information: **No link**. Class `EstAddOn` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| SpecialtyId | uniqueidentifier | No link | Link to est.Specialties. |
| Group | nvarchar(100) | Yes | Procedure group it applies to; blank = the whole specialty. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| Fee | decimal(12,2) | No link | Fee excluding GST. |
| Type | nvarchar(10) | No link | Surgeon – adds to the surgeon fee; AllIn – own line. Values: Surgeon, AllIn. |
| SurgeonId | uniqueidentifier | Yes | Only for this surgeon (blank = any). → est.Surgeons. |
| Source | nvarchar(500) | Yes | Where it came from. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: SpecialtyId
- Index: SurgeonId
- Unique: Code

**Rules and history.** **est.AddOns**: Code (unique), SpecialtyId, Group (blank = whole specialty), Name, Fee, Type (Surgeon – adds to the surgeon fee; AllIn – own line), SurgeonId (only for this surgeon), Source, IsActive.

## est.ArchivedPdfs

PDF kept when an estimate is issued, and again ("_updated") whenever an issued estimate changes. Never overwritten. Encrypted at rest.

Patient information: **Yes**. Class `EstimateArchive` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EstimateId | uniqueidentifier | No link | Link to est.Estimates. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| Reason | nvarchar(100) | No link | Issued, Changed after issue. |
| FileName | nvarchar(200) | No link | Name of the file as it was given. |
| PdfCipher | varbinary(max) | No link | Encrypted PDF. |

- Index: EstimateId

**Rules and history.** **est.ArchivedPdfs**: EstimateId, CreatedAt/By, Reason (Issued, Changed after issue), FileName, PdfCipher (encrypted PDF).

## est.EstimateEvents

Each follow-up step on an estimate (who, when, what, note) – the estimate's history.

Patient information: **Yes**. Class `EstimateEvent` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EstimateId | uniqueidentifier | No link | Link to est.Estimates. |
| Status | nvarchar(20) | No link | Where the record is in its life; see the values. Values: Waiting, Accepted, Declined, ApprovalRequested, Approved, ApprovalDeclined, DepositPaid, Booked, Invoiced, Expired. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |
| Note | nvarchar(500) | Yes | Free-text note. |

- Index: EstimateId, At

## est.EstimateLines

Snapshot of each printed line so an old estimate always reprints exactly as issued.

Patient information: **Yes**. Class `EstimateLine` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EstimateId | uniqueidentifier | No link | Link to est.Estimates. |
| Kind | nvarchar(10) | No link | Fee, IfRequired. Values: Fee, IfRequired. |
| Sequence | int | No link | Unique. |
| Label | nvarchar(300) | No link | Label shown on screen. |
| Amount | decimal(12,2) | Yes | Amount of money or quantity, in the unit the table uses. |
| DisplayText | nvarchar(200) | Yes | Text printed instead of the amount (e.g. "To be advised"). |
| Note | nvarchar(300) | Yes | Free-text note. |

- Unique: EstimateId, Sequence

**Rules and history.** **est.EstimateLines** (printed snapshot): EstimateId + Sequence (unique), Kind (Fee, IfRequired), Label, Amount, DisplayText ("To be advised"), Note.

## est.Estimates

A price estimate for a procedure. Prices are copied when it is saved.

Patient information: **Yes**. Class `Estimate` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Ref | nvarchar(40) | No link | EST-yymmdd-NHI, or the last name in capitals when there is no NHI; -2, -3 … when needed. |
| EstimateDate | date | No link | Date of the estimate. |
| Status | nvarchar(10) | No link | Draft, Issued, Cancelled. Values: Draft, Issued, Cancelled. |
| PatientId | uniqueidentifier | Yes | BrightPAS patient when the estimate was started from (or linked to) a patient record. Patient details below are a snapshot. |
| FirstName | nvarchar(100) | No link | Patient's first name. |
| LastName | nvarchar(100) | No link | Patient's last name. |
| DateOfBirth | date | Yes | Date of birth. |
| Nhi | nvarchar(10) | Yes | Patient's NHI number. |
| Phone | nvarchar(50) | Yes | Phone number. |
| Email | nvarchar(200) | Yes | Email address. |
| Address | nvarchar(200) | Yes | Postal address. |
| Town | nvarchar(100) | Yes | Town for the address. |
| Postcode | nvarchar(10) | Yes | Postcode. |
| Funding | nvarchar(12) | No link | SelfFunding, Insurance, NotYetKnown. Values: SelfFunding, Insurance, NotYetKnown. |
| Insurer | nvarchar(100) | Yes | Insurer name. |
| PolicyNumber | nvarchar(100) | Yes | Insurance policy number. |
| PriorApproval | nvarchar(100) | Yes | Prior approval number. |
| ProcedureId | uniqueidentifier | Yes | Link to est.Procedures. |
| ProcedureCode | nvarchar(20) | Yes | Code of the procedure. |
| SpecialtyName | nvarchar(100) | Yes | Specialty. |
| ProcedureName | nvarchar(200) | Yes | Procedure as printed. |
| Title | nvarchar(400) | Yes | Title shown on screen. |
| SurgeonId | uniqueidentifier | Yes | Link to est.Surgeons. |
| SurgeonName | nvarchar(150) | Yes | Surgeon. |
| ProcedureDate | date | Yes | Planned date. |
| Anaesthetic | nvarchar(24) | No link | Kind of anaesthetic. Values: General, SedationAnaesthetist, SedationConsultant, Local, None. |
| PlannedMinutes | int | Yes | Planned theatre minutes. |
| UseSpecial | bit | No link | True when the special (agreed) prices are used. |
| Multiplier | decimal(5,2) | No link | Whole-estimate multiplier (100% or 200%). |
| FacilityOverride | decimal(12,2) | Yes | Facility fee typed instead of the listed one. |
| SurgeonOverride | decimal(12,2) | Yes | Surgeon fee typed instead of the listed one. |
| AnaesthetistOverride | decimal(12,2) | Yes | Anaesthetist fee typed instead of the listed one. |
| InputsJson | nvarchar(max) | Yes | JSON of EstimateInputs: add-ons, other charges, adjustment and "if required" lines. |
| Notes | nvarchar(4000) | Yes | Free-text notes. |
| PreparedBy | nvarchar(100) | Yes | User who prepared it. |
| Subtotal | decimal(12,2) | No link | Total excluding GST. |
| Deposit | decimal(12,2) | No link | Deposit to pay before the day. |
| Balance | decimal(12,2) | No link | Left to pay after the deposit. |
| ValidUntil | date | Yes | Last date it is valid. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| IssuedAt | datetimeoffset | Yes | When it was issued. |
| EmailedAt | datetimeoffset | Yes | When it was emailed. |
| SentToIncisiveAt | datetimeoffset | Yes | When it was exported to Incisive. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |
| FollowUp | nvarchar(20) | Yes | Where the follow-up is; see the values. Values: Waiting, Accepted, Declined, ApprovalRequested, Approved, ApprovalDeclined, DepositPaid, Booked, Invoiced, Expired. |
| FollowUpAt | datetimeoffset | Yes | When the follow-up was last changed. |
| FollowUpBy | nvarchar(100) | Yes | User who last followed up. |
| NextActionOn | date | Yes | When staff should next chase the patient or insurer (blank = the default reminder days after issue). |
| DeclineReason | nvarchar(300) | Yes | Why it was declined. |
| DepositPaid | decimal(12,2) | Yes | Deposit received. |
| DepositPaidOn | date | Yes | Date the deposit was paid. |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| InvoiceId | uniqueidentifier | Yes | The Billing invoice made from this estimate. → billing.Documents. |
| InvoiceNumber | nvarchar(30) | Yes | Invoice number. |

- Index: BookingId
- Index: Email
- Index: EstimateDate
- Index: FollowUp, ValidUntil
- Index: InvoiceId
- Index: LastName, FirstName
- Index: Nhi
- Index: PatientId
- Index: ProcedureId
- Index: SurgeonId
- Unique: Ref

**Rules and history.** **est.Estimates**: Ref (unique, EST-yymmdd-NHI or LASTNAME, -2…), EstimateDate, Status (Draft, Issued, Cancelled), PatientId, patient snapshot (FirstName, LastName, DateOfBirth, Nhi, Phone, Email lower-case, Address, Town, Postcode), Funding (SelfFunding, Insurance, NotYetKnown), Insurer, PolicyNumber, PriorApproval, ProcedureId + ProcedureCode/SpecialtyName/ProcedureName/Title snapshot, SurgeonId/SurgeonName, ProcedureDate, Anaesthetic, PlannedMinutes, UseSpecial, Multiplier (1 or 2), Facility/Surgeon/AnaesthetistOverride, InputsJson (add-ons, other charges, adjustment, "if required" lines), Notes, PreparedBy, Subtotal, Deposit, Balance, ValidUntil, CreatedBy/At, UpdatedBy/At, IssuedAt, EmailedAt, SentToIncisiveAt, CancelReason.

## est.Outbox

An email held for the hold period before sending, so it can be stopped. The message (with its PDF) is encrypted at rest.

Patient information: **Yes**. Class `EstOutbox` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EstimateId | uniqueidentifier | No link | Link to est.Estimates. |
| EstimateRef | nvarchar(40) | No link | Reference of the estimate. |
| PatientName | nvarchar(200) | No link | Patient name as sent or typed. |
| Recipient | nvarchar(10) | No link | Patient, Insurer, Other. Values: Patient, Insurer, Other. |
| ToAddress | nvarchar(200) | No link | Email address. |
| Subject | nvarchar(300) | No link | Subject line. |
| Body | nvarchar(4000) | No link | Email text. |
| AttachmentName | nvarchar(200) | No link | Name of the attached file. |
| AttachmentCipher | varbinary(max) | No link | Encrypted; emptied when sent. |
| PasswordProtected | bit | No link | True when the PDF has a password. |
| Status | nvarchar(10) | No link | Held, Sent, Stopped, Failed. Values: Held, Sent, Stopped, Failed. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| SendAfter | datetimeoffset | No link | Held until this time so it can be recalled. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| StoppedAt | datetimeoffset | Yes | When it was stopped. |
| StoppedBy | nvarchar(150) | Yes | User who stopped it. |
| Error | nvarchar(1000) | Yes | Error message, if it failed. |
| Attempts | int | No link | How many times it has been tried. |

- Index: EstimateId
- Index: Status, SendAfter

**Rules and history.** **est.Outbox**: EstimateId, EstimateRef, PatientName, Recipient (Patient, Insurer, Other), ToAddress, Subject, Body, AttachmentName, AttachmentCipher (encrypted; emptied when sent), PasswordProtected, Status (Held, Sent, Stopped, Failed), CreatedAt/By, SendAfter, SentAt, StoppedAt/By, Error, Attempts.

## est.PendingPrices

A price change imported with a future "effective from" date; applied on that date.

Patient information: **No link**. Class `EstPendingPrice` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ProcedureId | uniqueidentifier | No link | Link to est.Procedures. |
| Field | nvarchar(30) | No link | Facility, FacilitySpecial, Anaesthetist, AnaesthetistSpecial, ConsumablesLine. |
| NewValue | decimal(12,2) | Yes | New price. |
| EffectiveFrom | date | No link | Date the new price starts. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| AppliedAt | datetimeoffset | Yes | When it was applied. |

- Index: AppliedAt, EffectiveFrom
- Index: ProcedureId

**Rules and history.** **est.PendingPrices**: ProcedureId, Field (Facility, FacilitySpecial, Anaesthetist, AnaesthetistSpecial, ConsumablesLine), NewValue, EffectiveFrom, CreatedBy/At, AppliedAt.

## est.ProcedureConsumables

Internal costing line for a procedure (not printed).

Patient information: **No link**. Class `EstProcedureConsumable` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ProcedureId | uniqueidentifier | No link | Link to est.Procedures. |
| StockItemId | uniqueidentifier | Yes | Or UnitCost. → est.StockItems. |
| Description | nvarchar(300) | No link | Longer description shown to users. |
| Quantity | decimal(12,2) | No link | How many. |
| UnitCost | decimal(12,4) | Yes | Manual unit cost (ex GST) when no stock item is linked. |

- Index: ProcedureId
- Index: StockItemId

**Rules and history.** **est.StockItems** (supplier prices, ex GST, internal only): Supplier, Reference, Name, PackPrice, UnitsPerPack, UnitPrice (12,4), InStockQty, NeededInHouse, WhereUsed, Issues, UpdatedAt. **est.ProcedureConsumables**: ProcedureId, StockItemId (or UnitCost), Description, Quantity.

## est.Procedures

A procedure in the estimate price list.

Patient information: **No link**. Class `EstProcedure` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique and permanent, e.g. GYN-001, END-001. |
| SpecialtyId | uniqueidentifier | No link | Link to est.Specialties. |
| Group | nvarchar(100) | No link | Group it is listed under. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| PrintTitle | nvarchar(300) | No link | Title printed on the estimate. |
| Minutes | int | No link | How many minutes. |
| DefaultAnaesthetic | nvarchar(24) | No link | General, SedationAnaesthetist, SedationConsultant, Local, None. Values: General, SedationAnaesthetist, SedationConsultant, Local, None. |
| Facility | decimal(12,2) | Yes | Facility fee. |
| FacilitySpecial | decimal(12,2) | Yes | Facility fee at the special price. |
| Anaesthetist | decimal(12,2) | Yes | Anaesthetist fee. |
| AnaesthetistSpecial | decimal(12,2) | Yes | Anaesthetist fee at the special price. |
| ConsumablesLine | decimal(12,2) | Yes | Printed "Consumables & Equipment" line. |
| IncludedAddOnCodes | nvarchar(500) | Yes | Comma-separated add-on codes already included in this procedure's fees (they are hidden so they can't be charged twice). |
| EffectiveFrom | date | Yes | Date the prices started. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| Source | nvarchar(500) | Yes | Where it came from. |

- Index: SpecialtyId, Group
- Unique: Code

**Rules and history.** **est.Procedures**: Code (unique, permanent once used), SpecialtyId, Group, Name, PrintTitle, Minutes, DefaultAnaesthetic (General, SedationAnaesthetist, SedationConsultant, Local, None), Facility, FacilitySpecial, Anaesthetist, AnaesthetistSpecial, ConsumablesLine, IncludedAddOnCodes (comma-separated add-on codes already in the fees), EffectiveFrom, IsActive, Source.

## est.Settings

Module settings (one row): rates, terms and wording, email safety, exports and costing. Changed in Estimates › Admin › Settings & wording.

Patient information: **No link**. Class `EstSettings` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| GstRate | decimal(6,4) | No link | GST rate. |
| Loading | decimal(6,4) | No link | Supplied-price charge-out: price × (1 + loading) × (1 + markup) × (1 + GST). |
| Markup | decimal(6,4) | No link | Markup on stock items. |
| ExtendedTimePer15 | decimal(12,2) | No link | Extended theatre time per started 15 minutes over the scheduled time (GST incl). |
| ValidityMonths | int | No link | Months an estimate stays valid. |
| DepositPercent | decimal(5,2) | No link | Deposit, in percent. |
| DepositDaysBefore | int | No link | Days before surgery the deposit is due. |
| BalanceDaysAfter | int | No link | Days after surgery the balance is due. |
| SurgeonFeeLabel | nvarchar(60) | No link | Label printed for the surgeon's fee. |
| BankAccount | nvarchar(30) | No link | Bank account printed. |
| Phone | nvarchar(30) | No link | Phone number. |
| Email | nvarchar(200) | No link | Email address. |
| Address | nvarchar(200) | No link | Postal address. |
| Terms | nvarchar(4000) | No link | Terms printed. |
| SelfFundingText | nvarchar(1000) | No link | Text for self-funded patients. |
| InsuranceText | nvarchar(1000) | No link | Text for insured patients. |
| AcceptanceText | nvarchar(500) | No link | Text above the acceptance signature. |
| SendMode | nvarchar(12) | No link | OutlookDraft, SendFromApp. Values: OutlookDraft, SendFromApp. |
| HoldMinutes | int | No link | Minutes an email is held so it can be recalled. |
| RequireIssued | bit | No link | True when only issued estimates can be emailed. |
| PatientPassword | nvarchar(10) | No link | DobShort, DobLong, Nhi, Typed, None. Values: DobShort, DobLong, Nhi, Typed, None. |
| InsurerSameAsPatient | bit | No link | False (default) = insurers get no password; true = same rule as patients. |
| EmailSubject | nvarchar(200) | No link | Email subject for patients. |
| EmailBody | nvarchar(2000) | No link | Email text for patients. |
| EmailSubjectInsurer | nvarchar(200) | No link | Email subject for insurers. |
| EmailBodyInsurer | nvarchar(2000) | No link | Email text for insurers. |
| HintDobShort | nvarchar(300) | No link | Hint when the password is the short date of birth. |
| HintDobLong | nvarchar(300) | No link | Hint when the password is the long date of birth. |
| HintNhi | nvarchar(300) | No link | Hint when the password is the NHI number. |
| HintTyped | nvarchar(300) | No link | Hint when the password was typed by staff. |
| FromName | nvarchar(100) | Yes | Sender name. |
| BccAddress | nvarchar(200) | Yes | Address that gets a blind copy. |
| InsurerAddresses | nvarchar(2000) | No link | One per line: Insurer name = address. Filled in automatically when the estimate's insurer matches. |
| IncisiveFolder | nvarchar(260) | Yes | Incisive scans folder (a \\server\share path on the server). |
| IncisiveFileName | nvarchar(100) | No link | Name of the Incisive export file. |
| ArchiveIssued | bit | No link | True when issued estimates are archived. |
| StaffCostPerMinute | decimal(8,2) | No link | Staff cost of a theatre minute. |
| OverheadPerCase | decimal(10,2) | No link | Overhead cost of a case. |
| TemplatesSeeded | bit | No link | True once the starting templates were added. |
| FollowUpDays | int | No link | Chase an issued estimate this many days after it was issued if nothing has been heard. |
| ExpiryWarningDays | int | No link | The expiry list shows estimates running out within this many days. |

**Rules and history.** **est.Settings** (single row): GstRate, Loading, Markup, ExtendedTimePer15, ValidityMonths, DepositPercent, DepositDaysBefore, BalanceDaysAfter, SurgeonFeeLabel, BankAccount, Phone, Email, Address, Terms, SelfFundingText, InsuranceText, AcceptanceText, SendMode (OutlookDraft, SendFromApp), HoldMinutes, RequireIssued, PatientPassword (DobShort, DobLong, Nhi, Typed, None), InsurerSameAsPatient, email subjects/bodies and password hint lines, FromName, BccAddress, InsurerAddresses, IncisiveFolder, IncisiveFileName, ArchiveIssued, StaffCostPerMinute, OverheadPerCase, TemplatesSeeded.

## est.Specialties

A specialty in the estimate price list.

Patient information: **No link**. Class `EstSpecialty` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(100) | No link | Unique. |
| DefaultNotes | nvarchar(4000) | Yes | Printed notes put on every new estimate in this specialty (e.g. infusion medication is extra). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Name

**Rules and history.** **est.Specialties**: Name (unique), DefaultNotes (printed on new estimates), IsActive.

## est.StockItems

Supplier price list item (internal costing only – never printed).

Patient information: **No link**. Class `EstStockItem` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Supplier | nvarchar(150) | No link | Supplier name. |
| Reference | nvarchar(100) | Yes | Reference given by the other party. |
| Name | nvarchar(300) | No link | Name shown on screen. |
| PackPrice | decimal(12,4) | Yes | Price of a pack. |
| UnitsPerPack | decimal(12,2) | Yes | Units in a pack. |
| UnitPrice | decimal(12,4) | Yes | 12,4. |
| InStockQty | decimal(12,2) | Yes | Quantity in stock. |
| NeededInHouse | decimal(12,2) | Yes | Quantity to keep. |
| WhereUsed | nvarchar(300) | Yes | Procedures that use it. |
| Issues | nvarchar(500) | Yes | Problems found when it was imported. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |

- Index: Supplier, Name

**Rules and history.** **est.StockItems** (supplier prices, ex GST, internal only): Supplier, Reference, Name, PackPrice, UnitsPerPack, UnitPrice (12,4), InStockQty, NeededInHouse, WhereUsed, Issues, UpdatedAt. **est.ProcedureConsumables**: ProcedureId, StockItemId (or UnitCost), Description, Quantity.

## est.SurgeonFees

Surgeon fee for a procedure. No surgeon = "All surgeons" (the default).

Patient information: **No link**. Class `EstSurgeonFee` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ProcedureId | uniqueidentifier | No link | Link to est.Procedures. |
| SurgeonId | uniqueidentifier | Yes | Null = All surgeons; one row per procedure and surgeon, one "All surgeons" row. → est.Surgeons. |
| Fee | decimal(12,2) | Yes | Usual fee. |
| SpecialFee | decimal(12,2) | Yes | Fee at the special price. |
| Notes | nvarchar(500) | Yes | Free-text notes. |

- Index: SurgeonId
- Unique: ProcedureId (only rows where [SurgeonId] IS NULL)
- Unique: ProcedureId, SurgeonId (only rows where [SurgeonId] IS NOT NULL)

**Rules and history.** **est.SurgeonFees**: ProcedureId, SurgeonId (null = All surgeons; one row per procedure and surgeon, one "All surgeons" row), Fee, SpecialFee, Notes.

## est.SurgeonSpecialties

Which specialties a surgeon works in.

Patient information: **No link**. Class `EstSurgeonSpecialty` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **SurgeonId** (key) | uniqueidentifier | No link | Link to est.Surgeons. |
| **SpecialtyId** (key) | uniqueidentifier | No link | Link to est.Specialties. |

- Index: SpecialtyId

**Rules and history.** **est.Surgeons**: Name (unique), ClinicianId, IsActive. **est.SurgeonSpecialties**: SurgeonId + SpecialtyId.

## est.Surgeons

Surgeon on the price list (the people who appear on estimates). Optionally linked to a BrightPAS clinician.

Patient information: **No link**. Class `EstSurgeon` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Unique. |
| ClinicianId | uniqueidentifier | Yes | The clinician (core.Clinicians). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Index: ClinicianId
- Unique: Name

**Rules and history.** **est.Surgeons**: Name (unique), ClinicianId, IsActive. **est.SurgeonSpecialties**: SurgeonId + SpecialtyId.

## est.TemplateSurgeons

Surgeons who see a template (none listed = everyone).

Patient information: **No link**. Class `EstTemplateSurgeon` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **TemplateId** (key) | uniqueidentifier | No link | Link to est.Templates. |
| **SurgeonId** (key) | uniqueidentifier | No link | None = everyone. → est.Surgeons. |

- Index: SurgeonId

**Rules and history.** **est.Templates**: Name, Description, ProcedureId, SurgeonId, Anaesthetic, PlannedMinutes, UseSpecial, overrides, InputsJson, Notes, Visible, Favourite, SortOrder, UsedCount, LastUsedAt, CreatedBy/At, UpdatedBy/At. **est.TemplateSurgeons**: TemplateId + SurgeonId (none = everyone).

## est.Templates

A ready-made estimate set-up staff can start from in one click.

Patient information: **No link**. Class `EstTemplate` in [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Description | nvarchar(500) | Yes | Longer description shown to users. |
| ProcedureId | uniqueidentifier | No link | Link to est.Procedures. |
| SurgeonId | uniqueidentifier | Yes | None = everyone. → est.Surgeons. |
| Anaesthetic | nvarchar(24) | Yes | Kind of anaesthetic. Values: General, SedationAnaesthetist, SedationConsultant, Local, None. |
| PlannedMinutes | int | Yes | Planned theatre minutes. |
| UseSpecial | bit | No link | True when the special prices are used. |
| FacilityOverride | decimal(12,2) | Yes | Facility fee typed instead of the listed one. |
| SurgeonOverride | decimal(12,2) | Yes | Surgeon fee typed instead of the listed one. |
| AnaesthetistOverride | decimal(12,2) | Yes | Anaesthetist fee typed instead of the listed one. |
| InputsJson | nvarchar(max) | Yes | The saved choices (JSON). |
| Notes | nvarchar(4000) | Yes | Free-text notes. |
| Visible | bit | No link | True when other users can see it. |
| Favourite | bit | No link | True when shown first. |
| SortOrder | int | No link | Position in lists, lowest first. |
| UsedCount | int | No link | How many times it was used. |
| LastUsedAt | datetimeoffset | Yes | When it was last used. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |

- Index: ProcedureId
- Index: SurgeonId

**Rules and history.** **est.Templates**: Name, Description, ProcedureId, SurgeonId, Anaesthetic, PlannedMinutes, UseSpecial, overrides, InputsJson, Notes, Visible, Favourite, SortOrder, UsedCount, LastUsedAt, CreatedBy/At, UpdatedBy/At. **est.TemplateSurgeons**: TemplateId + SurgeonId (none = everyone).
