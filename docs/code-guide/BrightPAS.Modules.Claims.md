# BrightPAS.Modules.Claims

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Claims & payments module. ACC and insurer prior approvals and claims, claim files and remittances, Xero, EFTPOS terminals.

## [ClaimsCsv.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsCsv.cs)

| Name | Kind | Note |
|---|---|---|
| ClaimsCsv | class | RFC 4180 CSV read/write. Written fields are guarded against spreadsheet formula injection. |

## [ClaimsModel.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsModel.cs)

| Name | Kind | Note |
|---|---|---|
| ClaimsModule | class | The Claims & payments module. ACC and insurer prior approvals and claims, claim files and remittances, Xero, EFTPOS terminals. |
| NoXeroApi | class | Placeholder until the web app registers the real Xero client. |
| NoTerminalApi | class | Placeholder until the web app registers the Windcave HIT client. |
| FunderKind | enum | Choices for Funder.Kind and FunderEdit.Kind. |
| SubmitBy | enum | How claims reach the funder. File: BrightPAS makes the claim file to upload/email; Portal: staff enter it on the funder's site; Api: direct (needs a provider agreement). |
| ApprovalStatus | enum | Choices for PriorApproval.Status and ApprovalDecision.Status. |
| ClaimStatus | enum | Choices for Claim.Status. |
| XeroMode | enum | Choices for XeroSettings.Mode, XeroExport.Mode, XeroSettingsEdit.Mode. |
| TerminalProvider | enum | Choices for TerminalTransaction.Provider, ClaimsSettings.TerminalProvider, TerminalSettingsEdit.Provider. |
| FunderApi | enum | How BrightPAS talks to a funder's claiming system (0.34.0): off (file/portal), the simulator, or a FHIR R4 Claim API. |
| TerminalStatus | enum | Choices for TerminalTransaction.Status. |
| IdentityMode | enum | Choices for IdentitySettings.Mode. |
| IdentitySettings | class | Health NZ NHI and HPI FHIR APIs (client-credentials). Off: file import only; Simulator: training data. |
| Funder | class | An insurer, ACC or other organisation that pays claims, and how to send to it. |
| PriorApproval | class | Prior approval (insurer pre-approval / ACC approval) for a planned procedure. |
| Claim | class | A claim to an insurer, ACC or other funder for one invoice. |
| ClaimLine | class | One item on a claim. |
| ClaimBatch | class | A group of claims sent to a funder together. |
| Remittance | class | A payment advice file from a funder. |
| RemittanceLine | class | One payment line in a funder's remittance and the claim it was matched to. |
| XeroSettings | class | Link to the Xero accounting system (one row). |
| XeroExport | class | One run that sent invoices and payments to Xero. |
| XeroLink | class | Which BrightPAS invoice or payment went to Xero, when, and its Xero ID (API mode). |
| TerminalTransaction | class | An EFTPOS terminal transaction. No card numbers are ever stored – only the card type and the last four digits the terminal prints. |
| XeroContact | class | A Xero contact matched to a patient or payer (0.34.0), so invoices go to the same contact instead of making duplicates. |
| ClaimsSettings | class | Claims, EFTPOS terminal and next numbers (one row). |
| ClaimsDbContext | class | Database tables of the Claims & payments module and how they are stored (keys, lengths, indexes). |
| ClaimsDbContextFactory | class | Lets the dotnet ef tool create ClaimsDbContext when a migration is made. Not used when BrightPAS runs. |

## [ClaimsService.cs](../../src/Modules/BrightPAS.Modules.Claims/ClaimsService.cs)

| Name | Kind | Note |
|---|---|---|
| FunderEdit | record | Request body for POST /api/claims/funders. |
| ApprovalEdit | record | Request body for POST /api/claims/approvals. |
| ApprovalDecision | record | Request body for POST /api/claims/approvals/{id:guid}/decide. |
| ClaimCheck | record | Returned by ClaimsService.ChecksAsync and ClaimsService.MarkReadyAsync. |
| RemittanceResult | record | Returned by ClaimsService.ImportRemittanceAsync. |
| ClaimRow | record | Returned by ClaimsService.ClaimsAsync and ClaimsService.RowsAsync, and passed to ClaimsEndpoints.ClaimView. |
| ClaimsService | class | ACC and insurer claiming (spec 7.12): prior approvals, claims made from invoices, claim files, responses and remittances. Remittance payments are recorded in Billing, so the invoice balance is always the truth. Direct funder APIs need provider agreements; until then claims go by file or portal, which is always the fallback. |

## [DirectClaimService.cs](../../src/Modules/BrightPAS.Modules.Claims/DirectClaimService.cs)

| Name | Kind | Note |
|---|---|---|
| FunderLine | record | Part of FunderClaim.Lines. |
| FunderClaim | record | Input to IFunderApi.SubmitClaimAsync and NoFunderApi.SubmitClaimAsync. |
| FunderApproval | record | Input to IFunderApi.RequestApprovalAsync and NoFunderApi.RequestApprovalAsync. |
| FunderSent | record | Returned by IFunderApi.SubmitClaimAsync, IFunderApi.RequestApprovalAsync and others. |
| FunderReply | record | What the funder says now. Status: Pending, Accepted, Rejected, Paid, PartPaid (claims); Pending, Approved, PartApproved, Declined (approvals). |
| FunderApiEdit | record | Request body for PUT /api/claims/funders/{id:guid}/api. |
| DirectRun | record | Returned by DirectClaimService.CheckAsync. |
| IFunderApi | interface | A funder's claiming API (0.34.0). The web project has a FHIR R4 Claim/ClaimResponse client; tests fake it. |
| NoFunderApi | class | Placeholder until the web app registers the FHIR client. |
| DirectClaimService | class | Direct claiming with ACC, Southern Cross and nib (0.34.0, ADR 0047). Ready claims and draft prior approvals go straight to the funder; the claims worker asks for answers every 15 minutes and records payments in Billing. Simulator: for training and the robot – a claim is accepted on the first check and paid on the next; amounts ending .13 are rejected (claims) or declined (approvals). File and portal stay as the fallback when a funder has no API or it is down. |

## [TerminalService.cs](../../src/Modules/BrightPAS.Modules.Claims/TerminalService.cs)

| Name | Kind | Note |
|---|---|---|
| TerminalResult | record | Request body for POST /api/claims/terminal/{id:guid}/complete. |
| SettlementRow | record | Part of Settlement.ByCard. |
| Settlement | record | Returned by TerminalService.SettlementAsync. |
| TerminalStart | record | Request body for POST /api/claims/terminal. |
| TerminalPoll | record | What the terminal says about a transaction: not finished yet (Complete false), or the result. |
| ITerminalApi | interface | An integrated EFTPOS terminal (0.34.0, Windcave HIT – the web project has the HTTP client; faked in tests). |
| TerminalSettingsEdit | record | Input to TerminalService.SaveSettingsAsync. |
| TerminalService | class | EFTPOS at the front desk. Manual: staff key the amount into the terminal and record the result here (the fallback when no integration). Simulator: for training and the test robot (amounts ending .51 decline, .52 fail). A real terminal integration (Windcave/Verifone) needs a merchant agreement. Card numbers are never stored – only the card type and last four digits. Approved transactions record an EFTPOS payment on the invoice. |

## [XeroService.cs](../../src/Modules/BrightPAS.Modules.Claims/XeroService.cs)

| Name | Kind | Note |
|---|---|---|
| XeroLineItem | record | Input to XeroService.XeroInvoice. |
| XeroInvoice | record | Returned by XeroService.CreditNotesAsCsvAsync and XeroService.ToXeroAsync, and passed to NoXeroApi.CreateInvoiceAsync. |
| XeroCreditNote | record | A Xero ACCRECCREDIT credit note allocated to an invoice already in Xero (0.34.0). Amount includes GST. |
| XeroPayment | record | Input to NoXeroApi.CreatePaymentAsync and IXeroApi.CreatePaymentAsync. |
| XeroTokens | record | Returned by NoXeroApi.RefreshAsync and IXeroApi.RefreshAsync. |
| IXeroApi | interface | Xero Accounting API (OAuth 2.0). Implemented in the web app over HttpClient; faked in tests. |
| XeroSettingsEdit | record | Request body for PUT /api/claims/xero/settings. |
| XeroRun | record | Returned by XeroService.ExportAsync. |
| XeroService | class | Sends issued invoices (and, in API mode, payments) to Xero. File mode makes Xero's sales-invoice import CSV – always available as the fallback. Each invoice and payment goes once; XeroLinks records what went and when. Secrets are stored protected (DPAPI/Data Protection). |

## Tables

- [claims.ClaimBatches](../data-dictionary/claims.md#claimsclaimbatches)
- [claims.ClaimLines](../data-dictionary/claims.md#claimsclaimlines)
- [claims.Claims](../data-dictionary/claims.md#claimsclaims)
- [claims.Funders](../data-dictionary/claims.md#claimsfunders)
- [claims.IdentitySettings](../data-dictionary/claims.md#claimsidentitysettings)
- [claims.PriorApprovals](../data-dictionary/claims.md#claimspriorapprovals)
- [claims.RemittanceLines](../data-dictionary/claims.md#claimsremittancelines)
- [claims.Remittances](../data-dictionary/claims.md#claimsremittances)
- [claims.Settings](../data-dictionary/claims.md#claimssettings)
- [claims.TerminalTransactions](../data-dictionary/claims.md#claimsterminaltransactions)
- [claims.XeroContacts](../data-dictionary/claims.md#claimsxerocontacts)
- [claims.XeroExports](../data-dictionary/claims.md#claimsxeroexports)
- [claims.XeroLinks](../data-dictionary/claims.md#claimsxerolinks)
- [claims.XeroSettings](../data-dictionary/claims.md#claimsxerosettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/claims/` | any | ClaimsModule.Id | ClaimsService.ClaimsAsync |
| POST `/api/claims/` | ClaimsManage | ClaimsModule.Id | ClaimsService.CreateFromInvoiceAsync |
| GET `/api/claims/aged` | any | ClaimsModule.Id | ClaimsService.AgedAsync |
| GET `/api/claims/approvals` | any | ClaimsModule.Id | ClaimsService.ApprovalsAsync |
| POST `/api/claims/approvals` | ClaimsManage | ClaimsModule.Id | ClaimsService.CreateApprovalAsync |
| POST `/api/claims/approvals/{id:guid}/decide` | ClaimsManage | ClaimsModule.Id | ClaimsService.DecideApprovalAsync |
| POST `/api/claims/approvals/{id:guid}/requested` | ClaimsManage | ClaimsModule.Id | ClaimsService.MarkRequestedAsync |
| POST `/api/claims/approvals/{id:guid}/send` | ClaimsManage | ClaimsModule.Id | DirectClaimService.RequestApprovalAsync |
| GET `/api/claims/batches` | any | ClaimsModule.Id | ClaimsService.BatchesAsync |
| POST `/api/claims/batches` | ClaimsManage | ClaimsModule.Id | ClaimsService.BuildBatchAsync, SecureExportService.ExportAsync |
| POST `/api/claims/batches/{id:guid}/download` | ClaimsManage | ClaimsModule.Id | ClaimsService.BatchFileAsync, SecureExportService.ExportAsync |
| POST `/api/claims/direct/check` | ClaimsManage | ClaimsModule.Id | DirectClaimService.CheckAsync |
| POST `/api/claims/funders` | ClaimsAdmin | ClaimsModule.Id | ClaimsService.SaveFunderAsync |
| PUT `/api/claims/funders/{id:guid}/api` | ClaimsAdmin | ClaimsModule.Id | DirectClaimService.SaveApiAsync |
| GET `/api/claims/meta` | AnyOf(ClaimsView, ClaimsManage, ClaimsAdmin) | ClaimsModule.Id | ClaimsService.FundersAsync, TerminalService.SettingsAsync |
| GET `/api/claims/remittances` | any | ClaimsModule.Id | ClaimsService.RemittancesAsync |
| POST `/api/claims/remittances` | ClaimsManage | ClaimsModule.Id | ClaimsService.ImportRemittanceAsync |
| GET `/api/claims/remittances/{id:guid}` | any | ClaimsModule.Id | ClaimsService.RemittanceAsync |
| POST `/api/claims/terminal` | PaymentsTake | ClaimsModule.Id | TerminalService.StartAsync |
| GET `/api/claims/terminal/invoice/{invoiceId:guid}` | pay | ClaimsModule.Id | TerminalService.ForInvoiceAsync |
| GET `/api/claims/terminal/meta` | AnyOf(ClaimsManage, PaymentsTake, ClaimsAdmin) | ClaimsModule.Id | TerminalService.SettingsAsync |
| PUT `/api/claims/terminal/settings` | ClaimsAdmin | ClaimsModule.Id | TerminalService.SaveSettingsAsync |
| GET `/api/claims/terminal/settlement` | pay | ClaimsModule.Id | TerminalService.SettlementAsync |
| POST `/api/claims/terminal/{id:guid}/cancel` | PaymentsTake | ClaimsModule.Id | TerminalService.CancelAsync |
| POST `/api/claims/terminal/{id:guid}/check` | PaymentsTake | ClaimsModule.Id | TerminalService.CheckAsync |
| POST `/api/claims/terminal/{id:guid}/complete` | PaymentsTake | ClaimsModule.Id | TerminalService.CompleteAsync |
| POST `/api/claims/terminal/{id:guid}/refund` | OnlinePayRefund | ClaimsModule.Id | TerminalService.RefundAsync |
| POST `/api/claims/xero/export` | ClaimsManage | ClaimsModule.Id | XeroService.ExportAsync, SecureExportService.ExportAsync |
| GET `/api/claims/xero/exports` | ClaimsManage | ClaimsModule.Id | XeroService.ExportsAsync |
| POST `/api/claims/xero/exports/{id:guid}/download` | ClaimsManage | ClaimsModule.Id | XeroService.ExportFileAsync, SecureExportService.ExportAsync |
| GET `/api/claims/xero/pending` | ClaimsManage | ClaimsModule.Id | XeroService.PendingInvoicesAsync |
| GET `/api/claims/xero/settings` | AnyOf(ClaimsManage, ClaimsAdmin) | ClaimsModule.Id | XeroService.SettingsAsync |
| PUT `/api/claims/xero/settings` | ClaimsAdmin | ClaimsModule.Id | XeroService.SaveSettingsAsync |
| GET `/api/claims/{id:guid}` | any | ClaimsModule.Id | ClaimsService.GetAsync, ClaimsService.ClaimsAsync, ClaimsService.ChecksAsync |
| POST `/api/claims/{id:guid}/ready` | ClaimsManage | ClaimsModule.Id | ClaimsService.MarkReadyAsync |
| POST `/api/claims/{id:guid}/response` | ClaimsManage | ClaimsModule.Id | ClaimsService.RecordResponseAsync |
| POST `/api/claims/{id:guid}/send` | ClaimsManage | ClaimsModule.Id | DirectClaimService.SubmitAsync |
| POST `/api/claims/{id:guid}/submitted` | ClaimsManage | ClaimsModule.Id | ClaimsService.MarkSubmittedAsync |
| POST `/api/claims/{id:guid}/write-off` | ClaimsManage | ClaimsModule.Id | ClaimsService.WriteOffAsync |
