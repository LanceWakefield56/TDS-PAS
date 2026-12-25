# BrightPAS.Modules.Payments

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Online payments and statements (0.30.0, ADR 0043). Staff send a patient a secret payment link for an invoice (or a statement covering all their self-funded invoices). The patient opens it on any device, confirms their date of birth, sees what is owing and pays by card on the payment provider's own hosted page (Windcave), so card numbers never touch BrightPAS. The result is checked with the provider server-to-server and the payment is recorded on the invoice(s) through Billing, oldest first. Statements: Finance prepares a run of statements for every patient with a self-funded balance; each goes by email/SMS (with a payment link) or is printed for posting. Simulator provider for training and the robot.

## [AutomationService.cs](../../src/Modules/BrightPAS.Modules.Payments/AutomationService.cs)

| Name | Kind | Note |
|---|---|---|
| AutomationResult | record | Returned by AutomationService.RunAsync. |
| OverdueRow | record | Returned by AutomationService.OverdueAsync. |
| AutomationService | class | The daily accounts round (0.32.0, ADR 0045), run once a day after 9 am NZ time by the payments worker (or by Finance with "Run now"): completes paid-off plans, sends payment plan instalment reminders, prepares (and if set, sends) the month's statements on the chosen day, and sends first and second overdue reminders. Everything is off until Finance sets it up, and each reminder is sent once only. |

## [PaymentLinkService.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentLinkService.cs)

| Name | Kind | Note |
|---|---|---|
| GatewayStart | record | Returned by IWindcaveApi.CreateSessionAsync. |
| GatewayResult | record | What the provider says about a payment session. Complete = the patient has finished (approved, declined or cancelled). |
| GatewayRefund | record | What the provider said about a refund. |
| IWindcaveApi | interface | Windcave REST API (hosted payment page). Faked in tests; the real one lives in the web project. |
| InvoiceDue | record | Returned by PaymentLinkService.DueAsync and PlanService.OptionsAsync. |
| PublicPayView | record | Returned by PaymentLinkService.ViewAsync and PaymentLinkService.BuildViewAsync. |
| PublicPaymentRow | record | Input to PaymentLinkService.PublicPayView. |
| LinkRow | record | Returned by PaymentLinkService.LinksAsync. |
| PaymentRow | record | Returned by PaymentLinkService.PaymentsAsync. |
| SettingsInput | record | Request body for PUT /api/payments/settings. |
| PaymentLinkService | class | Payment links and online card payments (0.30.0, ADR 0043). The patient pays on the provider's hosted page; BrightPAS never sees the card number. A result is believed only when BrightPAS asks the provider itself (never from the browser's return address). Each approved payment is applied to the invoice(s) through BillingService, oldest first, exactly once even if the return page and the provider's notification arrive together. |

## [PaymentsModel.cs](../../src/Modules/BrightPAS.Modules.Payments/PaymentsModel.cs)

| Name | Kind | Note |
|---|---|---|
| PaymentsModule | class | Online payments and statements (0.30.0, ADR 0043). Staff send a patient a secret payment link for an invoice (or a statement covering all their self-funded invoices). The patient opens it on any device, confirms their date of birth, sees what is owing and pays by card on the payment provider's own hosted page (Windcave), so card numbers never touch BrightPAS. The result is checked with the provider server-to-server and the payment is recorded on the invoice(s) through Billing, oldest first. Statements: Finance prepares a run of statements for every patient with a self-funded balance; each goes by email/SMS (with a payment link) or is printed for posting. Simulator provider for training and the robot. |
| GatewayProvider | enum | Off: no online payments. Simulator: training and the test robot (no money moves). Windcave: Windcave hosted payment page (REST API). |
| PayLinkStatus | enum | Choices for PayLink.Status. |
| OnlinePaymentStatus | enum | Choices for OnlinePayment.Status. |
| StatementDelivery | enum | Choices for Statement.Delivery. |
| StatementStatus | enum | Choices for Statement.Status. |
| RefundStatus | enum | Choices for Refund.Status. |
| PlanFrequency | enum | Choices for PaymentPlan.Frequency and PlanInput.Frequency. |
| PlanStatus | enum | Choices for PaymentPlan.Status. |
| PaymentSettings | class | Settings for online payments and statements (one row). |
| PayLink | class | A secret link a patient uses to pay one invoice, or everything on a statement. Only a hash of the token is stored. |
| OnlinePayment | class | One attempt to pay online. The card number never reaches BrightPAS – only card type and last four digits from the provider. |
| PaymentAllocation | class | How much of an online payment went on which invoice (one Billing payment each). |
| Refund | class | Money given back to the patient's card for an online payment (0.32.0). Taken first from money that was never applied, then off the invoices it paid (newest first) as a negative payment in Billing. |
| PaymentPlan | class | An agreed payment plan (0.32.0): the patient pays a balance off in regular instalments. Progress is measured from payments made on the plan's invoices since the plan started, by any method. Patients on a plan that is up to date get instalment reminders instead of statements and overdue reminders. |
| PlanInvoice | class | An invoice covered by a payment plan. |
| OverdueNotice | class | An overdue reminder sent for an invoice (stage 1 or 2), so each is sent only once. |
| StatementRun | class | One run that made statements for everyone who owes money. |
| Statement | class | A patient's statement: a snapshot of their self-funded invoices with a balance on the statement date. |
| PaymentsDbContext | class | Database tables of the Online payments and statements module and how they are stored (keys, lengths, indexes). |
| PaymentsDbContextFactory | class | Lets the dotnet ef tool create PaymentsDbContext when a migration is made. Not used when BrightPAS runs. |

## [PlanService.cs](../../src/Modules/BrightPAS.Modules.Payments/PlanService.cs)

| Name | Kind | Note |
|---|---|---|
| PlanInput | record | Request body for POST /api/payments/plans. |
| PlanInstalment | record | Returned by PlanService.Schedule. |
| PlanProgress | record | A plan's progress today. Behind = less paid than the instalments already due. |
| PlanRow | record | Returned by PlanService.ListAsync and PlanService.RowsAsync. |
| PlanDetail | record | Returned by PlanService.GetAsync. |
| PlanService | class | Payment plans (0.32.0, ADR 0045). Finance agrees with a patient to pay a self-funded balance (or insurer shortfall) in weekly, fortnightly or monthly instalments. Progress counts every payment made on the plan's invoices since the plan began (desk, online or bank), so nothing has to be matched by hand. Reminders with a payment link go before each instalment; a plan completes itself when the balance is paid. |

## [RefundService.cs](../../src/Modules/BrightPAS.Modules.Payments/RefundService.cs)

| Name | Kind | Note |
|---|---|---|
| RefundRow | record | Returned by RefundService.ListAsync. |
| RefundService | class | Refunds from BrightPAS (0.32.0, ADR 0045). Finance refunds part or all of an approved online payment back to the patient's card through the provider (Windcave refund transaction, or the simulator). Money that was never applied to an invoice is refunded first (and clears the needs-attention flag); the rest comes off the invoices it paid, newest first, as a negative payment in Billing so balances and statements stay right. |

## [StatementService.cs](../../src/Modules/BrightPAS.Modules.Payments/StatementService.cs)

| Name | Kind | Note |
|---|---|---|
| StatementLine | record | Returned by StatementService.ReadSnapshot. |
| RunRow | record | Returned by StatementService.RunsAsync. |
| StatementRow | record | Returned by StatementService.StatementsAsync, StatementService.ForPatientAsync and others. |
| StatementPdfModel | record | Returned by StatementService.ModelAsync, and passed to IStatementPdf.Render. |
| IStatementPdf | interface | Makes the PDF of a statement; implemented by the web project. |
| StatementService | class | Patient statements (0.30.0, ADR 0043). A run takes every patient with self-funded invoices still owing (issued or part paid, total at least the statement minimum) and snapshots them. Sending: email or SMS with a payment link where the patient has them and has not opted out; everyone else is in the posting batch (one PDF, each statement with its own payment link). Insurer, ACC and Health NZ invoices go through Claims, not statements. |

## Tables

- [payments.Allocations](../data-dictionary/payments.md#paymentsallocations)
- [payments.Links](../data-dictionary/payments.md#paymentslinks)
- [payments.Overdue](../data-dictionary/payments.md#paymentsoverdue)
- [payments.Payments](../data-dictionary/payments.md#paymentspayments)
- [payments.PlanInvoices](../data-dictionary/payments.md#paymentsplaninvoices)
- [payments.Plans](../data-dictionary/payments.md#paymentsplans)
- [payments.Refunds](../data-dictionary/payments.md#paymentsrefunds)
- [payments.Runs](../data-dictionary/payments.md#paymentsruns)
- [payments.Settings](../data-dictionary/payments.md#paymentssettings)
- [payments.Statements](../data-dictionary/payments.md#paymentsstatements)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/pay-notify/` | public | PaymentsModule.Id | PaymentLinkService.CheckAsync |
| POST `/api/pay-notify/` | public | PaymentsModule.Id | PaymentLinkService.CheckAsync |
| GET `/api/pay/{token}/` | public | PaymentsModule.Id | PaymentLinkService.PublicStatusAsync |
| POST `/api/pay/{token}/check` | public | PaymentsModule.Id | PaymentLinkService.CheckAsync |
| POST `/api/pay/{token}/open` | public | PaymentsModule.Id | PaymentLinkService.ViewAsync |
| POST `/api/pay/{token}/simulator` | public | PaymentsModule.Id | PaymentLinkService.SimulateAsync |
| POST `/api/pay/{token}/start` | public | PaymentsModule.Id | PaymentLinkService.StartAsync |
| POST `/api/pay/{token}/statement` | public | PaymentsModule.Id | StatementService.PublicPdfAsync |
| POST `/api/payments/automation/run` | OnlinePaySettings | PaymentsModule.Id | AutomationService.RunAsync |
| GET `/api/payments/count` | OnlinePayAny | PaymentsModule.Id | PaymentLinkService.AttentionCountAsync |
| GET `/api/payments/links` | OnlinePayAny | PaymentsModule.Id | PaymentLinkService.LinksAsync |
| POST `/api/payments/links` | OnlinePayManage | PaymentsModule.Id | PaymentLinkService.CreateForInvoiceAsync |
| POST `/api/payments/links/{id:guid}/cancel` | OnlinePayManage | PaymentsModule.Id | PaymentLinkService.CancelLinkAsync |
| GET `/api/payments/online` | OnlinePayAny | PaymentsModule.Id | PaymentLinkService.PaymentsAsync |
| POST `/api/payments/online/{id:guid}/check` | OnlinePayManage | PaymentsModule.Id | PaymentLinkService.QueryAsync |
| POST `/api/payments/online/{id:guid}/refund` | OnlinePayRefund | PaymentsModule.Id | RefundService.RefundAsync |
| POST `/api/payments/online/{id:guid}/resolve` | OnlinePayManage | PaymentsModule.Id | PaymentLinkService.ResolveAsync |
| GET `/api/payments/overdue` | OnlinePayAny | PaymentsModule.Id | AutomationService.OverdueAsync |
| GET `/api/payments/plans` | OnlinePayAny | PaymentsModule.Id | PlanService.ListAsync |
| POST `/api/payments/plans` | OnlinePayPlans | PaymentsModule.Id | PlanService.CreateAsync |
| GET `/api/payments/plans/options/{patientId:guid}` | OnlinePayPlans | PaymentsModule.Id | PlanService.OptionsAsync |
| GET `/api/payments/plans/{id:guid}` | OnlinePayAny | PaymentsModule.Id | PlanService.GetAsync |
| POST `/api/payments/plans/{id:guid}/cancel` | OnlinePayPlans | PaymentsModule.Id | PlanService.CancelAsync |
| GET `/api/payments/refunds` | OnlinePayAny | PaymentsModule.Id | RefundService.ListAsync |
| GET `/api/payments/settings` | OnlinePayAny | PaymentsModule.Id | PaymentLinkService.SettingsAsync |
| PUT `/api/payments/settings` | OnlinePaySettings | PaymentsModule.Id | PaymentLinkService.SaveSettingsAsync |
| GET `/api/payments/statements/patient/{id:guid}` | OnlinePayAny | PaymentsModule.Id | StatementService.ForPatientAsync |
| GET `/api/payments/statements/runs` | OnlinePayAny | PaymentsModule.Id | StatementService.RunsAsync |
| POST `/api/payments/statements/runs` | OnlinePayManage | PaymentsModule.Id | StatementService.PrepareAsync |
| DELETE `/api/payments/statements/runs/{id:guid}` | OnlinePayManage | PaymentsModule.Id | StatementService.DeleteRunAsync |
| GET `/api/payments/statements/runs/{id:guid}` | OnlinePayAny | PaymentsModule.Id | StatementService.StatementsAsync |
| POST `/api/payments/statements/runs/{id:guid}/print` | OnlinePayManage | PaymentsModule.Id | StatementService.PrintBatchAsync |
| POST `/api/payments/statements/runs/{id:guid}/send` | OnlinePayManage | PaymentsModule.Id | StatementService.SendAsync |
| GET `/api/payments/statements/{id:guid}/pdf` | OnlinePayAny | PaymentsModule.Id | StatementService.PdfAsync |
