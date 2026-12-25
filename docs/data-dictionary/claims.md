# Schema `claims`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## claims.ClaimBatches

A group of claims sent to a funder together.

Patient information: **No link**. Class `ClaimBatch` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| FunderId | uniqueidentifier | No link | Link to claims.Funders. |
| FileName | nvarchar(200) | No link | Name of the file as it was given. |
| Claims | int | No link | Number of claims in the batch. |
| Total | decimal(12,2) | No link | Total amount. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: FunderId

**Rules and history.** **claims.ClaimBatches**: FunderId, FileName, Claims, Total, CreatedAt/By (the file is rebuilt from its claims when downloaded again).

## claims.ClaimLines

One item on a claim.

Patient information: **Yes**. Class `ClaimLine` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **ClaimId** (key) | uniqueidentifier | No link | Link to claims.Claims. |
| **Sequence** (key) | int | No link | Position in the list, lowest first. |
| Code | nvarchar(30) | No link | Short code that identifies the row to users. |
| Description | nvarchar(300) | No link | Longer description shown to users. |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |

**Rules and history.** **claims.Claims**: Number (unique CL-yyyy-nnnnn), InvoiceId (unique while not WrittenOff), PatientId, FunderId, PriorApprovalId, MemberNumber, AccClaimNumber, Status (Draft, Ready, Submitted, Accepted, Rejected, PartPaid, Paid, WrittenOff), Amount, Paid, BatchId (→ ClaimBatches), SubmittedAt/By, ResponseAt, ResponseText, CreatedAt/By, ExternalReference and LastCheckedAt (direct claiming, 0.34.0). **claims.ClaimLines** (ClaimId + Sequence; Code, Description, Amount incl GST – snapshot of the invoice).

## claims.Claims

A claim to an insurer, ACC or other funder for one invoice.

Patient information: **Yes**. Class `Claim` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique CL-yyyy-nnnnn. |
| InvoiceId | uniqueidentifier | No link | Unique while not WrittenOff. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| FunderId | uniqueidentifier | No link | Link to claims.Funders. |
| PriorApprovalId | uniqueidentifier | Yes | Link to claims.PriorApprovals. |
| MemberNumber | nvarchar(50) | Yes | The patient's member or policy number. |
| AccClaimNumber | nvarchar(20) | Yes | ACC45 claim number. |
| Status | nvarchar(12) | No link | Draft, Ready, Submitted, Accepted, Rejected, PartPaid, Paid, WrittenOff. Values: Draft, Ready, Submitted, Accepted, Rejected, PartPaid, Paid, WrittenOff. |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |
| Paid | decimal(12,2) | No link | Amount the funder has paid. |
| BatchId | uniqueidentifier | Yes | → ClaimBatches. → claims.ClaimBatches. |
| SubmittedAt | datetimeoffset | Yes | When it was submitted. |
| SubmittedBy | nvarchar(100) | Yes | User who submitted it. |
| ResponseAt | datetimeoffset | Yes | When the funder answered. |
| ResponseText | nvarchar(1000) | Yes | The funder's answer. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| ExternalReference | nvarchar(100) | Yes | The funder's claim reference when sent by API (0.34.0). |
| LastCheckedAt | datetimeoffset | Yes | Direct claiming, 0.34.0. |

- Index: BatchId
- Index: ExternalReference
- Index: FunderId
- Index: PatientId
- Index: PriorApprovalId
- Index: Status, SubmittedAt
- Unique: InvoiceId (only rows where [Status] <> 'WrittenOff')
- Unique: Number

**Rules and history.** **claims.Claims**: Number (unique CL-yyyy-nnnnn), InvoiceId (unique while not WrittenOff), PatientId, FunderId, PriorApprovalId, MemberNumber, AccClaimNumber, Status (Draft, Ready, Submitted, Accepted, Rejected, PartPaid, Paid, WrittenOff), Amount, Paid, BatchId (→ ClaimBatches), SubmittedAt/By, ResponseAt, ResponseText, CreatedAt/By, ExternalReference and LastCheckedAt (direct claiming, 0.34.0). **claims.ClaimLines** (ClaimId + Sequence; Code, Description, Amount incl GST – snapshot of the invoice).

## claims.Funders

An insurer, ACC or other organisation that pays claims, and how to send to it.

Patient information: **No link**. Class `Funder` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Kind | nvarchar(10) | No link | Acc, Insurer, HealthNz. Values: Acc, Insurer, HealthNz. |
| SubmitBy | nvarchar(10) | No link | File, Portal, Api. Values: File, Portal, Api. |
| PriorApprovalRequired | bit | No link | True when approval is needed before treatment. |
| ClaimsEmail | nvarchar(200) | Yes | Address claims are emailed to. |
| ProviderNumber | nvarchar(50) | Yes | Our provider number with this funder. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| Api | nvarchar(10) | No link | Off, Simulator, Fhir. Values: Off, Simulator, Fhir. |
| ApiUrl | nvarchar(300) | Yes | Web address for direct claiming. |
| ApiKeyProtected | nvarchar(1000) | Yes | Protected. |
| LastApiAt | datetimeoffset | Yes | When the funder's service was last used. |
| LastApiError | nvarchar(500) | Yes | Last error from the funder's service. |

- Unique: Code

**Rules and history.** **claims.Funders**: Code (unique), Name, Kind (Acc, Insurer, HealthNz), SubmitBy (File, Portal, Api), PriorApprovalRequired, ClaimsEmail, ProviderNumber, IsActive, Notes. 0.34.0: Api (Off, Simulator, Fhir), ApiUrl, ApiKeyProtected (protected), LastApiAt, LastApiError.

## claims.IdentitySettings

Health NZ NHI and HPI FHIR APIs (client-credentials). Off: file import only; Simulator: training data.

Patient information: **No link**. Class `IdentitySettings` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Mode | nvarchar(10) | No link | Off, Simulator, Live. Values: Off, Simulator, Live. |
| NhiBaseUrl | nvarchar(300) | Yes | Web address of the Health NZ NHI service. |
| HpiBaseUrl | nvarchar(300) | Yes | Web address of the Health NZ HPI service. |
| TokenUrl | nvarchar(300) | Yes | Https. |
| ClientId | nvarchar(100) | Yes | Client id issued by Health NZ. |
| ClientSecretProtected | nvarchar(1000) | Yes | Client secret, encrypted. |
| LastOkAt | datetimeoffset | Yes | When the service last answered correctly. |
| LastError | nvarchar(1000) | Yes | Error message from the last failure. |

**Rules and history.** **claims.IdentitySettings** (single row): Mode (Off, Simulator, Live), NhiBaseUrl, HpiBaseUrl, TokenUrl (https), ClientId, ClientSecretProtected, LastOkAt, LastError. **claims.Settings** (single row): NextClaim, NextApproval, TerminalProvider, TerminalId, WindcaveUrl, WindcaveUser, WindcaveKeyProtected (0.34.0).

## claims.PriorApprovals

Prior approval (insurer pre-approval / ACC approval) for a planned procedure.

Patient information: **Yes**. Class `PriorApproval` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique PA-yyyy-nnnn. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| BookingId | uniqueidentifier | Yes | The theatre booking this belongs to (theatre.Bookings). |
| FunderId | uniqueidentifier | No link | → Funders. → claims.Funders. |
| MemberNumber | nvarchar(50) | Yes | The patient's member or policy number. |
| AccClaimNumber | nvarchar(20) | Yes | ACC45 claim number. |
| Procedure | nvarchar(200) | No link | Procedure name. |
| AmountRequested | decimal(12,2) | No link | Amount asked for. |
| Status | nvarchar(14) | No link | Draft, Requested, Approved, PartApproved, Declined, Expired. Values: Draft, Requested, Approved, PartApproved, Declined, Expired. |
| ApprovalReference | nvarchar(50) | Yes | The funder's approval number. |
| ApprovedAmount | decimal(12,2) | Yes | Amount the funder approved. |
| ValidUntil | date | Yes | Last date it is valid. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |
| ExternalReference | nvarchar(100) | Yes | The funder's reference when the request went by API (0.34.0). |

- Index: BookingId
- Index: FunderId
- Index: PatientId
- Unique: Number

**Rules and history.** **claims.PriorApprovals**: Number (unique PA-yyyy-nnnn), PatientId, BookingId, FunderId (→ Funders), MemberNumber, AccClaimNumber, Procedure, AmountRequested, Status (Draft, Requested, Approved, PartApproved, Declined, Expired), ApprovalReference, ApprovedAmount, ValidUntil, Notes, CreatedAt/By, DecidedAt/By, ExternalReference (the funder's reference when sent directly, 0.34.0).

## claims.RemittanceLines

One payment line in a funder's remittance and the claim it was matched to.

Patient information: **Yes**. Class `RemittanceLine` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **RemittanceId** (key) | uniqueidentifier | No link | Link to claims.Remittances. |
| **Sequence** (key) | int | No link | Position in the list, lowest first. |
| ClaimReference | nvarchar(50) | No link | Claim reference as the funder gave it. |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |
| Outcome | nvarchar(20) | No link | What the result was. |
| Reason | nvarchar(300) | Yes | Reason given by the user. |
| ClaimId | uniqueidentifier | Yes | Link to claims.Claims. |
| Result | nvarchar(200) | No link | What was done with the line; see the values. |

- Index: ClaimId

**Rules and history.** **claims.Remittances**: FunderId, FileName, FileHash (SHA-256, unique – no double import), LineCount, Matched, Total, ImportedAt/By. **claims.RemittanceLines** (RemittanceId + Sequence; ClaimReference, Amount, Outcome, Reason, ClaimId, Result).

## claims.Remittances

A payment advice file from a funder.

Patient information: **No link**. Class `Remittance` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| FunderId | uniqueidentifier | No link | Link to claims.Funders. |
| FileName | nvarchar(200) | No link | Name of the file as it was given. |
| FileHash | nvarchar(64) | No link | SHA-256, unique – no double import. |
| LineCount | int | No link | Number of lines. |
| Matched | int | No link | Number of lines matched to a claim. |
| Total | decimal(12,2) | No link | Total amount. |
| ImportedAt | datetimeoffset | No link | When it was imported. |
| ImportedBy | nvarchar(100) | No link | User who imported it. |

- Index: FunderId
- Unique: FileHash

**Rules and history.** **claims.Remittances**: FunderId, FileName, FileHash (SHA-256, unique – no double import), LineCount, Matched, Total, ImportedAt/By. **claims.RemittanceLines** (RemittanceId + Sequence; ClaimReference, Amount, Outcome, Reason, ClaimId, Result).

## claims.Settings

Claims, EFTPOS terminal and next numbers (one row).

Patient information: **No link**. Class `ClaimsSettings` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| NextClaim | int | No link | Next claim number. |
| NextApproval | int | No link | Next prior approval number. |
| TerminalProvider | nvarchar(10) | No link | EFTPOS provider; see the values. Values: Manual, Simulator, Windcave. |
| TerminalId | nvarchar(30) | Yes | Id of the EFTPOS terminal. |
| WindcaveUrl | nvarchar(200) | Yes | Web address of the Windcave terminal service. |
| WindcaveUser | nvarchar(100) | Yes | Windcave user name. |
| WindcaveKeyProtected | nvarchar(1000) | Yes | 0.34.0. |

**Rules and history.** **claims.IdentitySettings** (single row): Mode (Off, Simulator, Live), NhiBaseUrl, HpiBaseUrl, TokenUrl (https), ClientId, ClientSecretProtected, LastOkAt, LastError. **claims.Settings** (single row): NextClaim, NextApproval, TerminalProvider, TerminalId, WindcaveUrl, WindcaveUser, WindcaveKeyProtected (0.34.0).

## claims.TerminalTransactions

An EFTPOS terminal transaction. No card numbers are ever stored – only the card type and the last four digits the terminal prints.

Patient information: **No link**. Class `TerminalTransaction` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| InvoiceId | uniqueidentifier | No link | The invoice being paid. |
| Amount | decimal(12,2) | No link | Amount of money or quantity, in the unit the table uses. |
| Provider | nvarchar(10) | No link | Manual, Simulator. Values: Manual, Simulator, Windcave. |
| TerminalId | nvarchar(30) | Yes | Id of the EFTPOS terminal. |
| MerchantReference | nvarchar(40) | No link | Unique. |
| Status | nvarchar(10) | No link | Pending, Approved, Declined, Cancelled, Failed. Values: Pending, Approved, Declined, Cancelled, Failed. |
| AuthCode | nvarchar(20) | Yes | Bank authorisation code. |
| CardType | nvarchar(20) | Yes | Card brand, for example Visa. |
| Last4 | nchar(4) | Yes | 4 digits only – never a card number. |
| ResponseText | nvarchar(300) | Yes | Answer from the terminal. |
| StartedAt | datetimeoffset | No link | When it started. |
| StartedBy | nvarchar(100) | No link | User who started it. |
| CompletedAt | datetimeoffset | Yes | When it was finished. |
| PaymentRecorded | bit | No link | True once the payment has been put on the invoice. |
| IsRefund | bit | No link | A refund back to the card (0.34.0); RefundOfId is the original purchase. |
| RefundOfId | uniqueidentifier | Yes | → TerminalTransactions. → claims.TerminalTransactions. |
| Reason | nvarchar(300) | Yes | Reason given by the user. |
| Refunded | decimal(12,2) | No link | Amount refunded so far on this purchase. |

- Index: InvoiceId
- Index: RefundOfId
- Index: StartedAt
- Unique: MerchantReference

**Rules and history.** **claims.TerminalTransactions**: InvoiceId, Amount, Provider (Manual, Simulator), TerminalId, MerchantReference (unique), Status (Pending, Approved, Declined, Cancelled, Failed), AuthCode, CardType, Last4 (4 digits only – never a card number), ResponseText, StartedAt/By, CompletedAt, PaymentRecorded. 0.34.0: Provider Windcave; IsRefund, RefundOfId (→ TerminalTransactions), Reason, Refunded (total refunded on a purchase).

## claims.XeroContacts

A Xero contact matched to a patient or payer (0.34.0), so invoices go to the same contact instead of making duplicates.

Patient information: **No link**. Class `XeroContact` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Key | nvarchar(200) | No link | "NAME IN CAPITALS\|EMAIL" – how BrightPAS knows it has already matched this contact. |
| Name | nvarchar(200) | No link | Name shown on screen. |
| XeroContactId | nvarchar(50) | No link | Contact id in Xero. |
| How | nvarchar(10) | No link | Matched (an existing Xero contact with the same email or name) or Created by BrightPAS. |
| At | datetimeoffset | No link | When it happened. |

- Unique: Key

## claims.XeroExports

One run that sent invoices and payments to Xero.

Patient information: **No link**. Class `XeroExport` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Mode | nvarchar(6) | No link | Off, File, Api. Values: Off, File, Api. |
| Invoices | int | No link | Number of invoices. |
| Payments | int | No link | Number of payments. |
| FileName | nvarchar(200) | Yes | Name of the file as it was given. |
| Errors | nvarchar(4000) | Yes | Number that failed. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

**Rules and history.** **claims.XeroSettings** (single row): Mode (Off, File, Api), SalesAccountCode, GstTaxType, NoGstTaxType, PaymentAccountCode, TenantId, ClientId, ClientSecretProtected, RefreshTokenProtected (protected; rotated each use), LastSyncAt, LastError. **claims.XeroExports** (Mode, Invoices, Payments, FileName, Errors, CreatedAt/By). **claims.XeroLinks** (SourceType Invoice/Payment + SourceId key; ExportId, XeroId, ExportedAt).

## claims.XeroLinks

Which BrightPAS invoice or payment went to Xero, when, and its Xero ID (API mode).

Patient information: **No link**. Class `XeroLink` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **SourceId** (key) | uniqueidentifier | No link | Id of the BrightPAS record. |
| **SourceType** (key) | nvarchar(10) | No link | Kind of BrightPAS record, for example invoice. |
| ExportId | uniqueidentifier | No link | Link to claims.XeroExports. |
| XeroId | nvarchar(50) | Yes | Id of the matching record in Xero. |
| ExportedAt | datetimeoffset | No link | When it was exported. |

- Index: ExportId

**Rules and history.** **claims.XeroSettings** (single row): Mode (Off, File, Api), SalesAccountCode, GstTaxType, NoGstTaxType, PaymentAccountCode, TenantId, ClientId, ClientSecretProtected, RefreshTokenProtected (protected; rotated each use), LastSyncAt, LastError. **claims.XeroExports** (Mode, Invoices, Payments, FileName, Errors, CreatedAt/By). **claims.XeroLinks** (SourceType Invoice/Payment + SourceId key; ExportId, XeroId, ExportedAt).

## claims.XeroSettings

Link to the Xero accounting system (one row).

Patient information: **No link**. Class `XeroSettings` in [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Mode | nvarchar(6) | No link | Off, File, Api. Values: Off, File, Api. |
| SalesAccountCode | nvarchar(10) | No link | Xero account for sales. |
| GstTaxType | nvarchar(20) | No link | Xero tax type when GST applies. |
| NoGstTaxType | nvarchar(20) | No link | Xero tax type when GST does not apply. |
| PaymentAccountCode | nvarchar(10) | Yes | Xero bank or clearing account for payments. |
| TenantId | nvarchar(50) | Yes | Xero organisation id. |
| ClientId | nvarchar(100) | Yes | Xero app client id. |
| ClientSecretProtected | nvarchar(1000) | Yes | Xero app secret, encrypted. |
| RefreshTokenProtected | nvarchar(2000) | Yes | Protected; rotated each use. |
| LastSyncAt | datetimeoffset | Yes | When BrightPAS last exchanged data with Xero. |
| LastError | nvarchar(1000) | Yes | Error message from the last failure. |

**Rules and history.** **claims.XeroSettings** (single row): Mode (Off, File, Api), SalesAccountCode, GstTaxType, NoGstTaxType, PaymentAccountCode, TenantId, ClientId, ClientSecretProtected, RefreshTokenProtected (protected; rotated each use), LastSyncAt, LastError. **claims.XeroExports** (Mode, Invoices, Payments, FileName, Errors, CreatedAt/By). **claims.XeroLinks** (SourceType Invoice/Payment + SourceId key; ExportId, XeroId, ExportedAt).
