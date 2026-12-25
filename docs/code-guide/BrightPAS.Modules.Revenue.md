# BrightPAS.Modules.Revenue

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Revenue cycle by country (0.60.0, ADR 0077). Payers and fee schedules per country (New Zealand, Australia, United Kingdom, United States), charge capture with diagnosis codes and the clinician's provider number, claims checked against the country's rules and sent as a file in that country's format (US X12 837P, Australian Medicare/insurer claim file, UK and NZ insurer files), remittances read back (US X12 835 or a CSV), a denials worklist with reason codes (resubmit, appeal, write off, move to the patient), accounts receivable ageing and timely-filing warnings. NZ billing (estimates and invoices) is unchanged; this module is off unless licensed.

## [ClaimFiles.cs](../../src/Modules/BrightPAS.Modules.Revenue/ClaimFiles.cs)

| Name | Kind | Note |
|---|---|---|
| FileLine | record | One claim line as it goes into a file. |
| FileClaim | record | One claim as it goes into a file. |
| Remit | record | One claim's outcome read from a remittance. |
| ClaimFiles | class | Country claim rules and claim/remittance files (0.60.0, ADR 0077). Formats are written to the published layouts; a payer or clearing house must still accept the sender (enrolment, testing) before files are sent for real. |

## [RevenueModel.cs](../../src/Modules/BrightPAS.Modules.Revenue/RevenueModel.cs)

| Name | Kind | Note |
|---|---|---|
| RevenueModule | class | Revenue cycle by country (0.60.0, ADR 0077). Payers and fee schedules per country (New Zealand, Australia, United Kingdom, United States), charge capture with diagnosis codes and the clinician's provider number, claims checked against the country's rules and sent as a file in that country's format (US X12 837P, Australian Medicare/insurer claim file, UK and NZ insurer files), remittances read back (US X12 835 or a CSV), a denials worklist with reason codes (resubmit, appeal, write off, move to the patient), accounts receivable ageing and timely-filing warnings. NZ billing (estimates and invoices) is unchanged; this module is off unless licensed. |
| PayerKind | enum | Choices for RcmPayer.Kind and PayerInput.Kind. |
| ClaimFormat | enum | File format a payer receives claims in. |
| ChargeStatus | enum | Choices for RcmCharge.Status. |
| ClaimStatus | enum | Draft → Submitted (in a batch file) → Paid / PartPaid / Denied; a denied claim can be Resubmitted, Appealed, WrittenOff or moved to the patient. |
| RcmPayer | class | An organisation that pays claims, with its rules. |
| RcmFee | class | The price of a service for a payer. |
| RcmCharge | class | A charge captured for a patient, ready to claim. |
| RcmClaim | class | A claim to a payer in the revenue cycle. |
| RcmBatch | class | A file of claims sent to a payer. |
| RcmSettings | class | Settings and next numbers for the revenue cycle (one row). |
| RcmDbContext | class | Database tables of the Revenue cycle module and how they are stored (keys, lengths, indexes). |
| RcmDbContextFactory | class | Lets the dotnet ef tool create RcmDbContext when a migration is made. Not used when BrightPAS runs. |

## [RevenueService.cs](../../src/Modules/BrightPAS.Modules.Revenue/RevenueService.cs)

| Name | Kind | Note |
|---|---|---|
| PayerInput | record | Request body for POST /api/revenue/payers. |
| FeeInput | record | Request body for POST /api/revenue/fees. |
| ChargeInput | record | Request body for POST /api/revenue/charges. |
| RcmSettingsInput | record | Request body for PUT /api/revenue/settings. |
| ResubmitInput | record | Request body for POST /api/revenue/claims/{id:guid}/resubmit. |
| ChargeRow | record | Returned by RevenueService.ChargesAsync. |
| ClaimRow | record | Returned by RevenueService.ClaimsAsync. |
| BatchRow | record | Returned by RevenueService.BatchesAsync and RevenueService.ToBatch. |
| SubmitResult | record | Returned by RevenueService.SubmitAsync. |
| RemitResult | record | Returned by RevenueService.RemittanceAsync. |
| AgeingRow | record | Part of RcmStats.Ageing. |
| RcmStats | record | Returned by RevenueService.StatsAsync. |
| RevenueService | class | Revenue cycle by country (0.60.0, ADR 0077). |

## Tables

- [rcm.Batches](../data-dictionary/rcm.md#rcmbatches)
- [rcm.Charges](../data-dictionary/rcm.md#rcmcharges)
- [rcm.Claims](../data-dictionary/rcm.md#rcmclaims)
- [rcm.Fees](../data-dictionary/rcm.md#rcmfees)
- [rcm.Payers](../data-dictionary/rcm.md#rcmpayers)
- [rcm.Settings](../data-dictionary/rcm.md#rcmsettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/revenue/batches` | RcmClaim | RevenueModule.Id | RevenueService.BatchesAsync |
| POST `/api/revenue/batches/{id:guid}/download` | RcmClaim | RevenueModule.Id | RevenueService.BatchFileAsync, SecureExportService.ExportAsync |
| GET `/api/revenue/charges` | RcmAny | RevenueModule.Id | RevenueService.ChargesAsync |
| POST `/api/revenue/charges` | AnyOf(RcmCharge, RcmClaim) | RevenueModule.Id | RevenueService.AddChargeAsync |
| POST `/api/revenue/charges/{id:guid}/remove` | AnyOf(RcmCharge, RcmClaim) | RevenueModule.Id | RevenueService.RemoveChargeAsync |
| GET `/api/revenue/claims` | RcmAny | RevenueModule.Id | RevenueService.ClaimsAsync |
| POST `/api/revenue/claims/make` | RcmClaim | RevenueModule.Id | RevenueService.MakeClaimsAsync |
| POST `/api/revenue/claims/{id:guid}/appeal` | RcmClaim | RevenueModule.Id | RevenueService.AppealAsync |
| POST `/api/revenue/claims/{id:guid}/close` | RcmClaim | RevenueModule.Id | RevenueService.CloseAsync |
| POST `/api/revenue/claims/{id:guid}/resubmit` | RcmClaim | RevenueModule.Id | RevenueService.ResubmitAsync |
| GET `/api/revenue/fees` | RcmManage | RevenueModule.Id | RevenueService.FeesAsync |
| POST `/api/revenue/fees` | RcmManage | RevenueModule.Id | RevenueService.SaveFeeAsync |
| GET `/api/revenue/meta` | RcmAny | RevenueModule.Id | RevenueService.PayersAsync, RevenueService.FeesAsync |
| GET `/api/revenue/payers` | RcmManage | RevenueModule.Id | RevenueService.PayersAsync |
| POST `/api/revenue/payers` | RcmManage | RevenueModule.Id | RevenueService.SavePayerAsync |
| POST `/api/revenue/payers/{id:guid}/submit` | RcmClaim | RevenueModule.Id | RevenueService.SubmitAsync |
| POST `/api/revenue/remittance` | RcmClaim | RevenueModule.Id | RevenueService.RemittanceAsync |
| GET `/api/revenue/settings` | RcmManage | RevenueModule.Id | RevenueService.SettingsAsync |
| PUT `/api/revenue/settings` | RcmManage | RevenueModule.Id | RevenueService.SaveSettingsAsync |
| GET `/api/revenue/stats` | RcmAny | RevenueModule.Id | RevenueService.StatsAsync |
