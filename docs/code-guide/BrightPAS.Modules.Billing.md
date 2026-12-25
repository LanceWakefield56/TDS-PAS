# BrightPAS.Modules.Billing

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Estimates & invoices module. Fee schedule, estimates, invoices, payments and fee splits.

## [Billing.cs](../../src/Modules/BrightPAS.Modules.Billing/Billing.cs)

| Name | Kind | Note |
|---|---|---|
| BillingModule | class | The Estimates & invoices module. Fee schedule, estimates, invoices, payments and fee splits. |
| BillingSettings | class | Billing defaults and next document numbers (one row). |
| FeeItem | class | An item in the price list. |
| DocumentKind | enum | Choices for BillingDocument.Kind. |
| DocumentStatus | enum | Choices for BillingDocument.Status. |
| Payer | enum | Choices for BillingDocument.Payer and NewDocument.Payer. |
| PaymentMethod | enum | Choices for Payment.Method and NewPayment.Method. |
| BillingDocument | class | An estimate or an invoice. |
| BillingLine | class | One line on an estimate or invoice. Prices are copied when the line is made, so later price changes do not alter it. |
| Payment | class | A payment, or credit note, against an invoice. |
| BillingDbContext | class | Database tables of the Estimates & invoices module and how they are stored (keys, lengths, indexes). |
| BillingDbContextFactory | class | Lets the dotnet ef tool create BillingDbContext when a migration is made. Not used when BrightPAS runs. |
| Totals | record | Returned by BillingService.Calculate. |
| LineInput | record | Input to BillingService.BuildLines. |
| NewDocument | record | Request body for POST /api/billing/estimates and POST /api/billing/invoices. |
| NewPayment | record | Request body for POST /api/billing/invoices/{id:guid}/payments. |
| BillingService | class | Price list, estimates, invoices and payments. Totals and shares are always worked out here, never on the screen, and rounded to the cent. |

## Tables

- [billing.Documents](../data-dictionary/billing.md#billingdocuments)
- [billing.Fees](../data-dictionary/billing.md#billingfees)
- [billing.Lines](../data-dictionary/billing.md#billinglines)
- [billing.Payments](../data-dictionary/billing.md#billingpayments)
- [billing.Settings](../data-dictionary/billing.md#billingsettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/billing/documents` | BillingView | BillingModule.Id | BillingService.ListAsync |
| GET `/api/billing/documents/{id:guid}` | BillingView | BillingModule.Id | BillingService.GetAsync |
| POST `/api/billing/documents/{id:guid}/status` | BillingManage | BillingModule.Id | BillingService.SetStatusAsync |
| POST `/api/billing/estimates` | BillingManage | BillingModule.Id | BillingService.CreateAsync |
| POST `/api/billing/estimates/{id:guid}/invoice` | BillingManage | BillingModule.Id | BillingService.InvoiceFromEstimateAsync |
| GET `/api/billing/fees` | BillingView | BillingModule.Id | BillingService.FeesAsync |
| POST `/api/billing/fees` | BillingFees | BillingModule.Id | BillingService.SaveFeeAsync |
| POST `/api/billing/fees/example` | BillingFees | BillingModule.Id | BillingService.SeedExampleFeesAsync |
| POST `/api/billing/invoices` | BillingManage | BillingModule.Id | BillingService.CreateAsync |
| POST `/api/billing/invoices/{id:guid}/credit-note` | BillingManage | BillingModule.Id | BillingService.CreditNoteAsync |
| POST `/api/billing/invoices/{id:guid}/payments` | BillingManage | BillingModule.Id | BillingService.RecordPaymentAsync |
| GET `/api/billing/settings` | BillingView | BillingModule.Id | BillingService.SettingsAsync |
| PUT `/api/billing/settings` | BillingFees | BillingModule.Id | BillingService.UpdateSettingsAsync |
