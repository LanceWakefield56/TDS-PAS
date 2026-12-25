# BrightPAS.Modules.Prescribing

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Prescribing and barcode medicine checks (0.31.0, ADR 0044). Prescribers write medicine orders on the episode's medicine chart (once, regular or as needed); nurses give against an order. Barcode medicine administration (BCMA): before a medicine is charted the nurse scans the patient's wristband and the medicine pack (GS1 barcode: GTIN, expiry, batch); BrightPAS checks right patient, right medicine, in date, and that there is a current order – the check runs inside the clinical record's medicine checks (IMedicineSafetyCheck). Discharge prescriptions: printed with the NZePS barcode and, when connected, sent to the NZ electronic prescription service; a FHIR copy can be written to a folder as the fallback.

## [Barcodes.cs](../../src/Modules/BrightPAS.Modules.Prescribing/Barcodes.cs)

| Name | Kind | Note |
|---|---|---|
| Gs1Pack | record | What a GS1 medicine pack barcode holds: GTIN (01), expiry (17), batch (10) and serial (21). |
| Gs1 | class | Reads GS1 barcodes from medicine packs as a scanner types them: the GS1 DataMatrix with its "]d2" prefix and group separators (FNC1, ASCII 29), the bracketed text printed under it ("(01)09421234567890(17)270630(10)AB12"), or a plain GTIN-8/12/13/14 (linear barcodes). |
| NzepsId | class | NZePS prescription id: 18 characters – 17 random characters from 0-9 and A-Z and an ISO 7064 Mod 37,2 check character (0-9, A-Z or *). The exact layout is to be confirmed with Health NZ when TDS connects; the check character lets a pharmacy scanner catch a misread. |

## [OrderService.cs](../../src/Modules/BrightPAS.Modules.Prescribing/OrderService.cs)

| Name | Kind | Note |
|---|---|---|
| OrderInput | record | Request body for POST /api/prescribing/episodes/{id:guid}/orders. |
| OrderRow | record | Returned by OrderService.Row and OrderService.ForEpisodeAsync. |
| OrderService | class | Medicine orders on the episode's chart (0.31.0, ADR 0044): written by a prescriber, given by a nurse, stopped with a reason. |
| BcmaNote | record | Part of BcmaOutcome.Findings. |
| BcmaOutcome | record | Returned by BcmaService.CheckAsync. |
| ScanLookup | record | Returned by BcmaService.LookupAsync. |
| BcmaReport | record | Returned by BcmaService.ReportAsync. |
| BcmaReportRow | record | Part of BcmaReport.Exceptions. |
| RxSettingsInput | record | Request body for PUT /api/prescribing/settings. |
| BcmaService | class | Barcode medicine administration (0.31.0, ADR 0044). Runs inside the clinical record's medicine checks before a medicine is charted: right patient (wristband = NHI or MRN), right medicine (pack GTIN → the medicine chosen, or one with the same ingredients), in date (GS1 expiry), and a current order when one is expected. Every check is kept with what was scanned. Advise: shown only. Enforce: a Stop needs a reason, and a wristband for another patient cannot be overridden. |

## [PrescriptionService.cs](../../src/Modules/BrightPAS.Modules.Prescribing/PrescriptionService.cs)

| Name | Kind | Note |
|---|---|---|
| PrescriberInput | record | Request body for POST /api/prescribing/prescribers and PUT /api/prescribing/prescribers/{id:guid}. |
| ItemInput | record | Part of PrescriptionInput.Items. |
| PrescriptionInput | record | Request body for POST /api/prescribing/prescriptions. |
| ItemRow | record | Returned by PrescriptionService.ItemView. |
| PrescriptionRow | record | Returned by PrescriptionService.ListAsync, PrescriptionService.GetAsync and others. |
| PrescriptionPdfModel | record | Input to IPrescriptionPdf.Render. |
| IPrescriptionPdf | interface | Makes the PDF of a prescription; implemented by the web project. |
| INzepsApi | interface | The NZ ePrescription Service. Faked in tests; the HTTP client lives in the web project. Layout to be confirmed with Health NZ. |
| PrescriptionService | class | Discharge prescriptions (0.31.0, ADR 0044). The prescriber writes the items (medicine, directions, quantity, repeats), signs, and BrightPAS prints the prescription with its NZePS barcode; when NZePS is connected it is sent there too (so any pharmacy can dispense from the barcode), and a FHIR copy can be written to a folder. Controlled drugs are always printed for the prescriber's own signature. |

## [RxModel.cs](../../src/Modules/BrightPAS.Modules.Prescribing/RxModel.cs)

| Name | Kind | Note |
|---|---|---|
| PrescribingModule | class | Prescribing and barcode medicine checks (0.31.0, ADR 0044). Prescribers write medicine orders on the episode's medicine chart (once, regular or as needed); nurses give against an order. Barcode medicine administration (BCMA): before a medicine is charted the nurse scans the patient's wristband and the medicine pack (GS1 barcode: GTIN, expiry, batch); BrightPAS checks right patient, right medicine, in date, and that there is a current order – the check runs inside the clinical record's medicine checks (IMedicineSafetyCheck). Discharge prescriptions: printed with the NZePS barcode and, when connected, sent to the NZ electronic prescription service; a FHIR copy can be written to a folder as the fallback. |
| BcmaMode | enum | Off: no barcode check. Advise: findings shown, never blocked. Enforce: a Stop needs a reason (wrong patient and expired always stop). |
| NzepsProvider | enum | Off: print only. Simulator: training (nothing leaves BrightPAS). Nzeps: the NZ electronic prescription service (Health NZ), once connected. |
| OrderKind | enum | Choices for OrderInput.Kind and MedOrder.Kind. |
| OrderStatus | enum | Choices for MedOrder.Status. |
| BcmaResult | enum | Choices for BcmaScan.Result. |
| RxStatus | enum | Choices for Prescription.Status. |
| RxSettings | class | Settings for prescribing and barcode checks (one row). |
| Prescriber | class | Someone who may prescribe: linked to a BrightPAS user, with their HPI person id (CPN) and council registration. |
| MedOrder | class | A medicine order on the episode's medicine chart. |
| BcmaScan | class | One barcode check when a medicine was about to be charted, kept with what was scanned and what was found. |
| Prescription | class | A prescription to take away (discharge medicines), printed with its NZePS barcode and optionally sent to NZePS. |
| PrescriptionItem | class | One medicine on a prescription. |
| RxDbContext | class | Database tables of the Prescribing and barcode medicine checks module and how they are stored (keys, lengths, indexes). |
| RxDbContextFactory | class | Lets the dotnet ef tool create RxDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [rx.Items](../data-dictionary/rx.md#rxitems)
- [rx.Orders](../data-dictionary/rx.md#rxorders)
- [rx.Prescribers](../data-dictionary/rx.md#rxprescribers)
- [rx.Prescriptions](../data-dictionary/rx.md#rxprescriptions)
- [rx.Scans](../data-dictionary/rx.md#rxscans)
- [rx.Settings](../data-dictionary/rx.md#rxsettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/orders/due` | any | OrdersModule.Id | OrderService.SettingsAsync, DecisionService.LatestAsync |
| GET `/api/orders/meta` | any | OrdersModule.Id | OrderService.SettingsAsync |
| GET `/api/orders/open` | any | OrdersModule.Id | OrderService.OpenAsync |
| GET `/api/orders/pathways` | any | OrdersModule.Id | OrderService.PathwaysAsync |
| POST `/api/orders/pathways` | OrdManage | OrdersModule.Id | OrderService.SavePathwayAsync |
| POST `/api/orders/pathways/start` | OrdOrder | OrdersModule.Id | OrderService.StartPathwayAsync |
| POST `/api/orders/patient-pathways/{id:guid}/complete` | OrdOrder | OrdersModule.Id | OrderService.EndPathwayAsync |
| POST `/api/orders/patient-pathways/{id:guid}/steps` | OrdOrder | OrdersModule.Id | OrderService.RecordStepAsync |
| POST `/api/orders/patient-pathways/{id:guid}/stop` | OrdOrder | OrdersModule.Id | OrderService.EndPathwayAsync |
| GET `/api/orders/patients/{id:guid}` | any | OrdersModule.Id | OrderService.ForPatientAsync, OrderService.PatientPathwaysAsync, DecisionService.AssessmentsAsync |
| POST `/api/orders/place` | OrdOrder | OrdersModule.Id | OrderService.PlaceAsync, OrdersLink.SendAsync, OrderService.ForPatientAsync |
| GET `/api/orders/sets` | any | OrdersModule.Id | OrderService.SetsAsync |
| POST `/api/orders/sets` | OrdManage | OrdersModule.Id | OrderService.SaveSetAsync |
| PUT `/api/orders/settings` | OrdManage | OrdersModule.Id | OrderService.SaveSettingsAsync |
| POST `/api/orders/{id:guid}/cancel` | OrdOrder | OrdersModule.Id | OrderService.EndAsync |
| POST `/api/orders/{id:guid}/done` | OrdOrder | OrdersModule.Id | OrderService.EndAsync |
| GET `/api/prescribing/episodes/{id:guid}/orders` | RxAny | PrescribingModule.Id | OrderService.ForEpisodeAsync |
| POST `/api/prescribing/episodes/{id:guid}/orders` | RxPrescribe | PrescribingModule.Id | OrderService.PrescribeAsync |
| POST `/api/prescribing/orders/{id:guid}/stop` | RxPrescribe | PrescribingModule.Id | OrderService.StopAsync |
| GET `/api/prescribing/prescribers` | RxAny | PrescribingModule.Id | PrescriptionService.PrescribersAsync |
| POST `/api/prescribing/prescribers` | RxManage | PrescribingModule.Id | PrescriptionService.SavePrescriberAsync |
| GET `/api/prescribing/prescribers/me` | RxAny | PrescribingModule.Id | PrescriptionService.PrescriberForAsync |
| PUT `/api/prescribing/prescribers/{id:guid}` | RxManage | PrescribingModule.Id | PrescriptionService.SavePrescriberAsync |
| GET `/api/prescribing/prescriptions` | RxAny | PrescribingModule.Id | PrescriptionService.ListAsync |
| POST `/api/prescribing/prescriptions` | RxPrescribe | PrescribingModule.Id | PrescriptionService.CreateAsync |
| GET `/api/prescribing/prescriptions/{id:guid}` | RxAny | PrescribingModule.Id | PrescriptionService.GetAsync |
| POST `/api/prescribing/prescriptions/{id:guid}/cancel` | RxPrescribe | PrescribingModule.Id | PrescriptionService.CancelAsync |
| GET `/api/prescribing/prescriptions/{id:guid}/pdf` | RxAny | PrescribingModule.Id | PrescriptionService.PdfAsync |
| POST `/api/prescribing/prescriptions/{id:guid}/resend` | RxPrescribe | PrescribingModule.Id | PrescriptionService.ResendAsync |
| POST `/api/prescribing/prescriptions/{id:guid}/sign` | RxPrescribe | PrescribingModule.Id | PrescriptionService.SignAsync |
| GET `/api/prescribing/report` | RxManage | PrescribingModule.Id | BcmaService.ReportAsync |
| POST `/api/prescribing/scan` | RxAny | PrescribingModule.Id | BcmaService.LookupAsync |
| GET `/api/prescribing/settings` | RxAny | PrescribingModule.Id | BcmaService.SettingsAsync |
| PUT `/api/prescribing/settings` | RxManage | PrescribingModule.Id | PrescriptionService.SaveSettingsAsync |
