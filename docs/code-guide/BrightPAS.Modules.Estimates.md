# BrightPAS.Modules.Estimates

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Procedure estimates (0.21.0, ADR 0034): TDS's patient cost-estimate builder, moved in from the standalone "TDS Estimates" app (v1.5). Procedure price list per specialty (facility, anaesthetist, consumables, special package prices), surgeon fees per procedure and surgeon, add-ons ("surgeon" add-ons add to the surgeon fee, "all-in" add-ons print as their own line; add-ons already included in a procedure can't be charged twice), extended theatre time, "if required" lines, templates, warnings, the printed estimate (PDF), email with a hold period and right-patient checks, the Incisive scans export and the pricing/stock spreadsheet imports with scheduled price changes.

## [EstimateCalculator.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimateCalculator.cs)

| Name | Kind | Note |
|---|---|---|
| AddOnChoice | class | An add-on chosen on an estimate: required (charged) or "if required" (listed under Additional costs, not totalled). |
| ChargeLine | class | Part of EstimateInputs.OtherCharges, EstimateInputs.Adjustment and others. |
| EstimateInputs | class | Estimate inputs stored as JSON on the estimate (and on templates). |
| CalcLine | record | Part of CalcResult.Lines and CalcResult.Additional. |
| CalcResult | class | Returned by EstimateCalculator.Calculate and EstimateService.PreviewAsync, and passed to EstimateCalculator.Warn. |
| CalcContext | class | Everything the calculator needs about the chosen procedure, loaded once by the caller. |
| EstimateCalculator | class | The estimate calculation, unchanged from TDS Estimates v1.5 (business rules in ADR 0034). Pure: no database or clock, so the same numbers come out in the screens, the PDF, the tests and the self-test scenarios. |

## [EstimateCatalogue.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimateCatalogue.cs)

| Name | Kind | Note |
|---|---|---|
| SpecialtyEdit | record | Request body for POST /api/estimates/admin/specialties and PUT /api/estimates/admin/specialties/{id:guid}. |
| ProcedureEdit | record | Request body for POST /api/estimates/admin/procedures and PUT /api/estimates/admin/procedures/{id:guid}. |
| FeeEdit | record | Input to EstimateCatalogue.SaveFeesAsync. |
| ConsumableEdit | record | Input to EstimateCatalogue.SaveConsumablesAsync. |
| SurgeonEdit | record | Request body for POST /api/estimates/admin/surgeons and PUT /api/estimates/admin/surgeons/{id:guid}. |
| AddOnEdit | record | Request body for POST /api/estimates/admin/addons and PUT /api/estimates/admin/addons/{id:guid}. |
| Usage | record | Usage of a price-list item: anything used by an estimate or template can only be hidden, so old estimates and the audit trail stay intact. |
| EstimateCatalogue | class | Estimates › Admin: specialties, procedures (fees, surgeon fees, costing), surgeons, add-ons, stock and settings, with safe delete. |
| EstimateCatalogue.PriceImpact | record | Returned by EstimateCatalogue.PriceImpactAsync. |

## [EstimateFollowUpService.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimateFollowUpService.cs)

| Name | Kind | Note |
|---|---|---|
| FollowUpInput | record | Request body for POST /api/estimates/{id:guid}/followup. |
| FollowUpRow | record | Returned by EstimateFollowUpService.ListAsync and EstimateFollowUpService.Row. |
| EventRow | record | Returned by EstimateFollowUpService.HistoryAsync. |
| ReportGroup | record | Returned by EstimateFollowUpService.Group and EstimateFollowUpService.By. |
| FollowUpReport | record | Returned by EstimateFollowUpService.ReportAsync. |
| EstimateFollowUpService | class | Estimate follow-up (0.33.0, ADR 0046). An issued estimate is Waiting until the patient (or their insurer) answers: Accepted or Declined; for insured patients Approval requested → Approved (with the insurer's number) or Approval declined; then Deposit paid, Booked and Invoiced. Lists: to chase (nothing heard after the follow-up days, or the next-action date reached), running out (valid-until within the warning days) and expired. A daily round marks estimates past their valid-until date as Expired unless they were declined, booked or invoiced. A report shows how many estimates were accepted and booked, the value won and how long patients took, by surgeon, procedure, funding and month. |

## [EstimateImport.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimateImport.cs)

| Name | Kind | Note |
|---|---|---|
| ChangeStatus | enum | Choices for ProcChange.Status. |
| ProcRow | class | Part of ProcChange.Row. |
| FieldDiff | record | Part of ProcChange.Diffs. |
| ProcChange | class | Part of PricingPreview.Procedures. |
| FeeRow | record | Part of PricingPreview.Fees. |
| AddOnRow | record | Part of PricingPreview.AddOns. |
| PricingPreview | class | Returned by EstimateImport.PreviewPricingAsync, and passed to EstimateImport.ApplyPricingAsync. |
| StockRow | class | Part of StockPreview.Items. |
| StockPreview | class | Returned by EstimateImport.PreviewStockAsync, and passed to EstimateImport.ApplyStockAsync. |
| EstimateImport | class | Pricing and stock spreadsheets (unchanged layouts from TDS Estimates): the "Export" tab of Estimates - Facility & Anaesthetist.xlsx (headings row 3, data from row 4) with optional "Surgeon Fees" and "Add-ons" tabs, and the "Export" tab of the supplier stock list (or its supplier blocks). Imports show the differences first and need approval; future-dated prices are scheduled. The same layouts are exported, so a download can be edited and imported back. |

## [EstimateMail.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimateMail.cs)

| Name | Kind | Note |
|---|---|---|
| OutgoingEmail | record | Returned by EstimateMail.BuildAsync, and passed to IEstimateMailer.SendAsync. |
| MailSendResult | record | Returned by IEstimateMailer.SendAsync. |
| IEstimateMailer | interface | Sends estimate emails with the PDF attached, and builds Outlook drafts (.eml marked unsent). Implemented in the web project on the same mail server as Reminders (Reminders › Settings), so there is one SMTP set-up; in test mode nothing leaves the server. |
| CheckLevel | enum | Choices for RecipientCheck.Level. |
| RecipientCheck | record | Returned by EstimateMail.ChecksAsync. |
| SendRequest | record | Request body for POST /api/estimates/{id:guid}/email/draft and POST /api/estimates/{id:guid}/email/send. |
| EstimateMail | class | Email safety: right-recipient checks, the PDF password rule, Outlook drafts and the Outbox with its hold period. |

## [EstimateService.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimateService.cs)

| Name | Kind | Note |
|---|---|---|
| IEstimatePdf | interface | Renders the printed estimate (implemented in the web project with the embedded fonts; the tests use a stand-in). |
| EstimateForm | class | What staff fill in on the estimate builder. |
| EstimateListItem | record | Returned by EstimateService.ListAsync. |
| SaveResult | record | Returned by EstimateService.SaveAsync and EstimateService.DuplicateAsync. |
| EstimateService | class | Builds, saves, issues, duplicates and cancels estimates; templates; archive copies; the Incisive export. |
| EstimateService.TemplateItem | record | Returned by EstimateService.TemplatesAsync. |
| EstimateService.TemplateProps | record | Input to EstimateService.UpdateTemplateAsync. |

## [EstimatesModel.cs](../../src/Modules/BrightPAS.Modules.Estimates/EstimatesModel.cs)

| Name | Kind | Note |
|---|---|---|
| EstimatesModule | class | Procedure estimates (0.21.0, ADR 0034): TDS's patient cost-estimate builder, moved in from the standalone "TDS Estimates" app (v1.5). Procedure price list per specialty (facility, anaesthetist, consumables, special package prices), surgeon fees per procedure and surgeon, add-ons ("surgeon" add-ons add to the surgeon fee, "all-in" add-ons print as their own line; add-ons already included in a procedure can't be charged twice), extended theatre time, "if required" lines, templates, warnings, the printed estimate (PDF), email with a hold period and right-patient checks, the Incisive scans export and the pricing/stock spreadsheet imports with scheduled price changes. |
| Anaesthetic | enum | Anaesthetic choice. Only a general anaesthetic or sedation by an anaesthetist charges an anaesthetist. |
| Funding | enum | Choices for EstimateForm.Funding, EstimateListItem.Funding, Estimate.Funding. |
| AddOnType | enum | Surgeon add-ons add to the surgeon fee (printed as "Add-on – name" under it); all-in add-ons print as their own line. |
| EstimateStatus | enum | Choices for EstimateListItem.Status and Estimate.Status. |
| EstFollowUp | enum | Where an issued estimate is up to with the patient (0.33.0, ADR 0046). |
| LineKind | enum | Choices for EstimateLine.Kind. |
| Recipient | enum | Choices for SendRequest.Recipient and EstOutbox.Recipient. |
| PdfPassword | enum | Password on an emailed PDF. The email states the rule, never the password. |
| SendMode | enum | Choices for EstSettings.SendMode. |
| OutboxStatus | enum | Choices for EstOutbox.Status. |
| Anaesthetics | class | The words printed for each kind of anaesthetic. |
| EstSpecialty | class | A specialty in the estimate price list. |
| EstProcedure | class | A procedure in the estimate price list. |
| EstSurgeon | class | Surgeon on the price list (the people who appear on estimates). Optionally linked to a BrightPAS clinician. |
| EstSurgeonSpecialty | class | Which specialties a surgeon works in. |
| EstSurgeonFee | class | Surgeon fee for a procedure. No surgeon = "All surgeons" (the default). |
| EstAddOn | class | An extra item added to an estimate, with its fee. |
| EstStockItem | class | Supplier price list item (internal costing only – never printed). |
| EstProcedureConsumable | class | Internal costing line for a procedure (not printed). |
| EstPendingPrice | class | A price change imported with a future "effective from" date; applied on that date. |
| Estimate | class | A price estimate for a procedure. Prices are copied when it is saved. |
| EstimateEvent | class | Each follow-up step on an estimate (who, when, what, note) – the estimate's history. |
| EstimateLine | class | Snapshot of each printed line so an old estimate always reprints exactly as issued. |
| EstimateArchive | class | PDF kept when an estimate is issued, and again ("_updated") whenever an issued estimate changes. Never overwritten. Encrypted at rest. |
| EstOutbox | class | An email held for the hold period before sending, so it can be stopped. The message (with its PDF) is encrypted at rest. |
| EstTemplate | class | A ready-made estimate set-up staff can start from in one click. |
| EstTemplateSurgeon | class | Surgeons who see a template (none listed = everyone). |
| EstSettings | class | Module settings (one row): rates, terms and wording, email safety, exports and costing. Changed in Estimates › Admin › Settings & wording. |
| EstDbContext | class | Database tables of the Procedure estimates module and how they are stored (keys, lengths, indexes). |
| EstDbContextFactory | class | Lets the dotnet ef tool create EstDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [est.AddOns](../data-dictionary/est.md#estaddons)
- [est.ArchivedPdfs](../data-dictionary/est.md#estarchivedpdfs)
- [est.EstimateEvents](../data-dictionary/est.md#estestimateevents)
- [est.EstimateLines](../data-dictionary/est.md#estestimatelines)
- [est.Estimates](../data-dictionary/est.md#estestimates)
- [est.Outbox](../data-dictionary/est.md#estoutbox)
- [est.PendingPrices](../data-dictionary/est.md#estpendingprices)
- [est.ProcedureConsumables](../data-dictionary/est.md#estprocedureconsumables)
- [est.Procedures](../data-dictionary/est.md#estprocedures)
- [est.Settings](../data-dictionary/est.md#estsettings)
- [est.Specialties](../data-dictionary/est.md#estspecialties)
- [est.StockItems](../data-dictionary/est.md#eststockitems)
- [est.SurgeonFees](../data-dictionary/est.md#estsurgeonfees)
- [est.SurgeonSpecialties](../data-dictionary/est.md#estsurgeonspecialties)
- [est.Surgeons](../data-dictionary/est.md#estsurgeons)
- [est.TemplateSurgeons](../data-dictionary/est.md#esttemplatesurgeons)
- [est.Templates](../data-dictionary/est.md#esttemplates)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/estimates/` | EstimatesAny | EstimatesModule.Id | EstimateService.ListAsync |
| POST `/api/estimates/` | EstimatesBuild | EstimatesModule.Id | EstimateService.SaveAsync |
| POST `/api/estimates/admin/addons` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveAddOnAsync |
| DELETE `/api/estimates/admin/addons/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.DeleteAddOnAsync |
| PUT `/api/estimates/admin/addons/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveAddOnAsync |
| GET `/api/estimates/admin/catalogue` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SurgeonSpecialtiesAsync, EstimateCatalogue.FeesAsync, EstimateCatalogue.SpecialtiesAsync |
| POST `/api/estimates/admin/procedures` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveProcedureAsync |
| DELETE `/api/estimates/admin/procedures/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.DeleteProcedureAsync |
| GET `/api/estimates/admin/procedures/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.ProceduresAsync, EstimateCatalogue.FeesAsync, EstimateCatalogue.ConsumablesAsync |
| PUT `/api/estimates/admin/procedures/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveProcedureAsync |
| PUT `/api/estimates/admin/procedures/{id:guid}/consumables` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveConsumablesAsync |
| PUT `/api/estimates/admin/procedures/{id:guid}/fees` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveFeesAsync |
| GET `/api/estimates/admin/settings` | EstimatesManage | EstimatesModule.Id | EstimateService.SettingsAsync |
| PUT `/api/estimates/admin/settings` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveSettingsAsync |
| POST `/api/estimates/admin/specialties` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveSpecialtyAsync |
| DELETE `/api/estimates/admin/specialties/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.DeleteSpecialtyAsync |
| PUT `/api/estimates/admin/specialties/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveSpecialtyAsync |
| GET `/api/estimates/admin/stock` | EstimatesManage | EstimatesModule.Id | EstimateService.SettingsAsync, EstimateCatalogue.StockAsync |
| POST `/api/estimates/admin/surgeons` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveSurgeonAsync |
| DELETE `/api/estimates/admin/surgeons/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.DeleteSurgeonAsync |
| PUT `/api/estimates/admin/surgeons/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveSurgeonAsync |
| POST `/api/estimates/archive/{archiveId:guid}` | EstimatesBuild | EstimatesModule.Id | EstimateService.ArchivedPdfAsync, SecureExportService.ExportAsync |
| GET `/api/estimates/followup` | EstimatesAny | EstimatesModule.Id | EstimateFollowUpService.ListAsync |
| GET `/api/estimates/followup/report` | EstimatesAny | EstimatesModule.Id | EstimateFollowUpService.ReportAsync |
| GET `/api/estimates/meta` | EstimatesAny | EstimatesModule.Id | EstimateService.SettingsAsync, EstimateCatalogue.SurgeonSpecialtiesAsync, EstimateCatalogue.SpecialtiesAsync |
| GET `/api/estimates/new` | EstimatesBuild | EstimatesModule.Id | EstimateService.FromPatientAsync |
| POST `/api/estimates/preview` | EstimatesBuild | EstimatesModule.Id | EstimateService.PreviewAsync |
| GET `/api/estimates/templates` | EstimatesAny | EstimatesModule.Id | EstimateService.TemplatesAsync |
| POST `/api/estimates/templates` | EstimatesManage | EstimatesModule.Id | EstimateService.SaveAsTemplateAsync |
| DELETE `/api/estimates/templates/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateService.DeleteTemplateAsync |
| PUT `/api/estimates/templates/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateService.UpdateTemplateAsync |
| POST `/api/estimates/templates/{id:guid}/apply` | EstimatesBuild | EstimatesModule.Id | EstimateService.ApplyTemplateAsync |
| PUT `/api/estimates/templates/{id:guid}/from-estimate` | EstimatesManage | EstimatesModule.Id | EstimateService.SaveAsTemplateAsync |
| GET `/api/estimates/{id:guid}` | EstimatesAny | EstimatesModule.Id | EstimateService.GetAsync, EstimateService.ArchiveListAsync |
| PUT `/api/estimates/{id:guid}` | EstimatesBuild | EstimatesModule.Id | EstimateService.SaveAsync |
| POST `/api/estimates/{id:guid}/cancel` | EstimatesBuild | EstimatesModule.Id | EstimateService.CancelAsync |
| POST `/api/estimates/{id:guid}/duplicate` | EstimatesBuild | EstimatesModule.Id | EstimateService.DuplicateAsync |
| GET `/api/estimates/{id:guid}/email-check` | EstimatesBuild | EstimatesModule.Id | EstimateService.SettingsAsync, EstimateService.FindAsync |
| POST `/api/estimates/{id:guid}/followup` | EstimatesBuild | EstimatesModule.Id | EstimateFollowUpService.SetAsync |
| GET `/api/estimates/{id:guid}/history` | EstimatesAny | EstimatesModule.Id | EstimateFollowUpService.HistoryAsync |
| POST `/api/estimates/{id:guid}/incisive` | EstimatesBuild | EstimatesModule.Id | EstimateService.SendToIncisiveAsync |
| POST `/api/estimates/{id:guid}/link-patient` | EstimatesBuild | EstimatesModule.Id | EstimateService.LinkPatientAsync |
| POST `/api/estimates/{id:guid}/pdf` | EstimatesBuild | EstimatesModule.Id | EstimateService.FindAsync, EstimateService.SettingsAsync, SecureExportService.ExportPdfAsync |
