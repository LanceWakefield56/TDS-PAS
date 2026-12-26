# Developer guide

Read this first, then the page of the project you are going to change in the [code guide](code-guide/README.md).

| Looking for | Go to |
|---|---|
| What a project, file or class is for | [Code guide](code-guide/README.md), one page per project |
| A web address, its permission and its module | [API list](code-guide/api.md) |
| What a screen file does | [Screens](code-guide/screens.md) |
| Any table or column | [Data dictionary](data-dictionary.md), one page per schema; Excel copy in every release |
| Why something was built the way it is | `docs/adr/` (one decision per file) |
| What changed when | `CHANGELOG.md`, latest first |
| What is left to do | `docs/backlog.md` |

## 1. How it fits together
- One web app (`BrightPAS.Web`) with a base system and licensed modules. Each module is its own project under `src/Modules`, with its own database schema and DbContext. A few projects hold several small modules.
- Layers: React screen (`ClientApp/src/pages`) → API address (`BrightPAS.Web/Api/*Endpoints.cs`: permission and licence check, no rules) → service in the module (rules and saving) → DbContext (`*Model.cs`: tables).
- Modules do not write to each other's tables. They call the other module's service, or an interface in `BrightPAS.Core/Modules` that `BrightPAS.Web/Integration` fills in. Links between schemas are made in `90-reporting.sql`, not in the EF models.
- Work that runs by itself is a background worker in `BrightPAS.Web/Integration`. With several web servers a worker must be safe to run on each of them.
- `src/Gateway` is a separate small public server that passes only patient pages on. `src/Installer` is Setup.exe. `tools` holds the test robot, licence tools and this documentation tool.

A request, from start to finish: sign-in cookie → on-site and session checks → licence (`RequireModule`) → permission (`RequireAuthorization`) → endpoint → service checks the input and returns a list of plain-language errors, or saves → `AuditWriter` adds a line to the audit trail → JSON back to the screen.

## 2. Set up and build
1. Install the .NET 10 SDK and Node. Windows build machine: `docs/build-vm-setup.md`. Never put the repository inside OneDrive.
2. `dotnet tool restore`, then `dotnet build BrightPAS.slnx`. Warnings are errors.
3. In `src/Platform/BrightPAS.Web/ClientApp`: `npm ci`, `npm run build`. Types only: `npx tsc --noEmit -p .`.
4. To run it with invented patients: `tools/dev-e2e/README.md`.

## 3. Coding rules
- **Time:** always NZ time through `BrightPAS.Core.NzTime` and the `clock` (`TimeProvider`) given to the service. Never `DateTime.Now` or `ToLocalTime()`. Stored times are `DateTimeOffset`.
- **Text:** `StringComparison.Ordinal`, culture en-NZ, `JsonSerializerOptions.Web`. No LINQ variable called `from`.
- **Services** return `(Result?, Errors)`: errors are sentences for the user, not exceptions.
- **Calculations** that matter clinically or financially are pure static classes (`TriageScoring`, `EstimateCalculator`, `MedicineChecks`, `ClinicalMaths`). Change them only with a test.
- **Screens:** forms in a pop-up (`components/Modal.tsx`), errors in `role="alert"`, CSS classes only (no inline styles), text through `tx()` so it can be translated.
- **Packages:** LTS packages only. Never upgrade PDFsharp-MigraDoc (6.2.0).
- BrightPAS suggests; clinicians decide. New checks are off by default.
- Never add interRAI or FIM questions, wording, codes or scoring (ADR 0108).

## 4. Notes and data dictionary (every build)
Every build must have full notes and an up-to-date data dictionary. The build stops when it does not.

| Must have a note | Where the note goes |
|---|---|
| Every class, record, interface and choice list | `/// <summary>` above it |
| Every table | `/// <summary>` on its class in the module's `*Model.cs` |
| Every column | `/// <summary>` on its property. Not needed for names that mean the same everywhere (`Id`, `CreatedAt`…: `CommonColumns.cs`) or a link to another table |
| Every function of 30 lines or more | `/// <summary>` above it |
| Every screen file | A `//` comment at the top |

- Say what it is for, what must stay true, and what would surprise the next person. Do not repeat the name or describe line by line.
- After a change run `scripts/generate-docs.sh`. It rewrites the data dictionary and the code guide from the code. `scripts/generate-docs.sh check` lists what is missing.
- Never edit the generated pages (`docs/data-dictionary.md`, `docs/data-dictionary/`, `docs/code-guide/`). Rules and history of a table that do not fit in a note go in `docs/data-dictionary-notes.md`.
- When two branches change the generated pages, take either side of the conflict and run the script again.
- The check runs in the tests (`BrightPAS.DocGen.Tests`) and in `scripts/build-release.sh`. The release also gets `BrightPAS-Data-Dictionary-<version>.xlsx`. The tool is `tools/BrightPAS.DocGen`.

## 5. Database
- One schema per module. To change a table: change the class, then `dotnet ef migrations add <Name> --project src/Modules/BrightPAS.Modules.<Name>` (add `--context` when the project has several), then `scripts/generate-db-scripts.sh` (with a build), then `scripts/generate-docs.sh`.
- Setup runs the scripts in `src/Installer/BrightPAS.Setup/Database` in number order. They can be run again safely. Data changes inside a migration are wrapped in `EXEC(N'...')`.
- A new script must also be listed in `BrightPAS.Shared/ModuleTables.cs`, so only licensed modules get tables.
- Own transactions go inside `Database.CreateExecutionStrategy().ExecuteAsync(...)`, because SQL Server retries.
- `core.AuditEvents` is a chain: each line holds the hash of the one before. Only `AuditWriter` may write to it.
- Fixed lists are stored as a number or as their name (see the column's values in the dictionary). Never change the meaning of a stored value.

## 6. Security
- Every endpoint has a named permission (`BrightPAS.Identity/Permissions.cs`) and a licence gate. Public endpoints also need a description and a rate limit. `EndpointSecurityTests` checks all of them.
- Patient pages must be listed in `BrightPAS.Shared/PatientRoutes.cs` to pass the gateway.
- Reading or changing patient data is written to the audit trail. Documents, photos and sensitive notes are encrypted (`IDocumentCipher`). Secret links are shown once and stored as a hash.
- Every export goes through `SecureExportService`, so it can be encrypted.
- Never put real patient data, passwords or production keys in the repository.

## 7. Messaging and workflows
- `BrightPAS.Messaging` reads and writes HL7 v2 and has no database. `Modules.Messaging` stores interfaces, mappings and workflows; `Integration/MessagingHost` and `MessagingPipeline` run them.
- To take in a new kind of message: add an `InboundHandler` value, handle it in `MessagingHost`, and keep the parsing in a static class with tests. Customers add interfaces and mappings on the screen, without code.
- Every connection also needs an import from a file.

## 8. Installers
- Setup.exe has one step class per job (`src/Installer/BrightPAS.Setup`), each of which can be run again. `docs/installer.md` lists the commands. New commands must also be added to `CliParser`.
- Each module has a guided set-up with live checks (`Licensing/ModuleSetup.cs`).

## 9. Tests
- `tests/` has one project per part. Always run them against SQL Server: SQLite misses real errors. See below.
- `tools/BrightPAS.TestBot` signs in as every role, opens every page and runs the scenarios. Start it from a fresh demonstration database.

## 10. Release and going back
- Steps are in `CLAUDE.md` ("Each release"); `scripts/build-release.sh` makes the files and stops on style, vulnerable packages, or missing notes.
- `Setup.exe rollback` puts the previous program back. It does not undo database changes, so migrations must work with the version before.

## Running tests (current)
- Unit tests: `dotnet test` (uses SQLite in memory; no setup needed).
- SQL Server integration tests: start SQL Server 2022 (e.g. `docker run -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD=... -e MSSQL_PID=Developer -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest`), then set
  `PAS_TEST_SQLSERVER="Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=true;Encrypt=true"` and run `dotnet test`. Each run creates and drops a throw-away database.
- Apply migrations to a database: `dotnet ef database update --project src/Platform/BrightPAS.Core --connection "<connection string>"`.

## Adding a new module (checklist, 0.7.0)
1. Project `src/Modules/BrightPAS.Modules.<Name>` with its own schema, DbContext, design-time factory and initial migration; register the module in `Program.cs`, the web test factory and `ModulesHost`.
2. Add the module id to `ProductModules` (Available = true), permissions to `Permissions` and the default roles.
3. Endpoints: `RequireModule(id)` on the group and a specific permission on every endpoint; add an `Areas` entry in `EndpointSecurityTests` (ADR 0013); public endpoints need the allow-list and a rate-limit policy of their own.
4. Self-test: a `ModuleSuites` entry and module rule in `Setup/Security/Standards.cs`.
5. Guided set-up (ADR 0014): add live checks in `ModuleSetupService.ChecksAsync` and the id to `WithWizard` (also `SETUP_MODULES` in the UI).
6. `scripts/generate-db-scripts.sh` (new numbered script) + `InstallerTests` expected list; notes on every class, table and column, then `scripts/generate-docs.sh`; guide test section; CHANGELOG.
7. Demonstration data (ADR 0023): add the module's data to `Web/Demo/DemoData.cs` through the module's own services so a demo system shows it already set up; `DemoDataTests` checks every module in `WithWizard` passes its set-up wizard.
8. Test robot (ADR 0024): menu entry for the right roles (the robot follows the menu) and a route guard in `App.tsx` (`allowed(...)`) matching it; add the module's pages to `Crawler.AllPages`, any button the explorer must never press to `Crawler.Dangerous`, and a scenario in `Scenarios.cs` for any new device or outside system. Run the robot against a fresh demo database before release.
9. Specification: update `docs/spec-traceability.md` and spec Appendix C (and the spec section itself if the build adds or changes a requirement, with a line in the spec CHANGELOG).


## Demonstration data (0.12.3, ADR 0023)
- `Setup.exe install --demo-data` (or answer Yes) on a NEW database → `RequestDemoDataStep` writes `core.Settings demo.state = requested` → the website's `DemoDataWorker` runs `DemoDataSeeder` once (inside the app pool, so Data Protection keys and encryption are the real ones) → `WaitForDemoDataStep` waits for `done`/`failed`.
- The seeder only uses the module services (same validation as the screens). `DemoClock` (the registered `TimeProvider`) lets the seeder wind the clock back for its own async flow only, so history (bookings, invoices, audit) has realistic dates; nothing else is affected.
- Refuses when any user account exists. Demo accounts: `DemoAccounts` (password `Demo-Passphrase-2026`, shared TOTP key `BRIGHTPASDEMOKEY`), shown on the sign-in page only when demo data is present.
- Dev loop: `tools/dev-e2e` DevDb → insert `demo.state=requested` → `run-web.sh` → wait; `flow7.js` signs in as each role through the screens.

## Edit forms (pop-ups)
Edit and add forms go in `<Modal title=… onClose=…>` (`components/Modal.tsx`), never further down the page where the user cannot see them. For an add form that is always shown and that Edit fills in, wrap it in `<EditInPopup editing={!!x.id} …>`. Keep form errors in `role="alert"` and a Cancel button inside the pop-up.

## Test robot (0.12.4, ADR 0024)
- `tools/BrightPAS.TestBot` – see its README. Dev container: fresh demo DB (above), `run-web.sh`, then
  `dotnet run --project tools/BrightPAS.TestBot -- --url https://localhost:5001 --browser chromium --out /tmp/tb` (as root, so the simulator certificate can be trusted; restart the website once after the first trust). `--only devices` for the device scenarios only (~3 min); a full run is ~30 min.
- The explorer presses buttons on a demo database: start each full run from a fresh demo database, or results are affected by earlier runs.
- Review `report.html` (problems, warnings, device outputs) and the screen gallery screenshots before each release.

## Assets & CSSD (0.13.0, ADR 0025)
- `src/Modules/BrightPAS.Modules.Assets`: `AssetsModel.cs` (entities, schema `assets`), `EquipmentService` (register, maintenance, lockout, suppliers, settings), `CssdService` (trays, cycles, `ParseMachineLog`, release, issue, recall, scopes, loans, nonconformance, tray ZPL), `StockService` (stock, lots, implants, orders, receipt, invoice matching, Xero bills CSV).
- Web: `Api/AssetsEndpoints.cs` (`/api/assets/*`), merge participant `AssetsMerge`, set-up checks `AssetsChecksAsync`, demo data `AssetsAsync` in DemoData.cs. UI: `pages/Cssd.tsx`, `pages/Assets.tsx`, `pages/Stock.tsx`, patient panel in `components/PatientModules.tsx`.
- Machine-log reader: extend `CssdService.ParseMachineLog` (and its test) when a real Belimed/steriliser export is available; keep it tolerant and always store the raw log.
- Devices that connect (monitors, endoscopy towers) are `Equipment` rows with `NetworkAddress`. Bedside monitors and SaferSleep (0.17.0, ADR 0029) come in through the messaging engine: add an `InboundHandler` value, handle it in `MessagingHost`, and keep HL7 parsing in a static class with unit tests (`DeviceHl7`). Rules that protect patients from a race (one patient per monitor) belong in the database as unique indexes as well as in code.

## Send safety, de-identified reports, form designer (0.25.0, ADR 0038)
- Outbox: `ReminderService.HoldFor/NeedsRelease`, `RecallAsync`, `ReleaseAsync`, `SendNowAsync`, `WrongRecipientAsync`, `SaveSafetyAsync`; letters `HealthLinkService.RecipientCheckAsync` (override reason via `?overrideReason=`), `LetterService.WrongRecipientAsync` (template RETRACT); `Web/Api/OutboxEndpoints.cs` opens the privacy incident. Tests that send messages must advance the clock past the hold.
- Claims & payments: `Modules/BrightPAS.Modules.Claims` (`ClaimsService` approvals/claims/files/remittances – payments always via `BillingService.RecordPaymentAsync`; `XeroService` with `IXeroApi` (HTTP in `Web/Integration/ClaimsIntegration.cs`); `TerminalService` – never store more than the last 4 digits); NHI/HPI in `Web/Integration/HealthIdentity.cs` (`IHealthIdentityClient`: Health NZ FHIR or simulator; identity fields only via identity correction); `/api/claims/*`, `/api/identity/*` (rate limit "lookups"); licence "claims".
- De-identified: `Modules/BrightPAS.Modules.Research` (`DeidEngine` pure – change rules here with a test; `ExtractService`); datasets in `Web/Reporting/DeidDatasets.cs` (`IDatasetSource` – classify every column); `/api/research/*`; licence "reporting".
- Forms designer: `FormDesignerModel.cs` (entities, `FormLogic` pure), `FormDesignerService.cs` (versions, governance, CSV/FHIR import, FHIR export, entries), `IFormDataSink` → `Web/Integration/FormDesignerIntegration.cs` (alerts, triage; `PdfFormImport` reads AcroForm fields); `/api/forms/designer/*`; UI `pages/FormDesigner.tsx`.
- Permission check in tests: "any of" policies are satisfied by one of their permissions (EndpointSecurityTests).

## Post-op follow-up & SSI (0.24.0, ADR 0037)
- `src/Modules/BrightPAS.Modules.FollowUp`: `FollowUpModel.cs` (schema `followup`: Plans, PlanSteps, Contacts, ContactAnswers, SsiCases, SsiRiskFactors, Settings), `FollowUpScript.cs` (pure: questions, warning rules, wound → suspected SSI, clinic days incl. Nelson Anniversary, due dates, example plans – change here only, with a test), `FollowUpService` (plans, contacts at discharge, scan, links, record, escalations, check-in, report), `SsiService` (open, classify, incident, CSV).
- Web: `Integration/FollowUpIntegration.cs` (`OperationFactsProvider` : `IOperationFacts` from Stock/eMR/Triage/Theatre; `FollowUpWorker` every 5 min incl. GP letters), `Api/FollowUpEndpoints.cs` (`/api/followup/*`, public `/api/c/{token}`), indicators `ssi` and `fucomplete` in `QualityIndicators.cs`. Reminders: `MessageKind.FollowUpCheckIn`, `QueueFollowUpLinkAsync`, `QueueStaffAlertAsync`. Letters: template `GPSSI`. UI: `pages/FollowUp.tsx` (worklists, calendar, contact/script, SSI list and record, plans/settings, report, patient panel, public `/c/:token`).
- Tests: `FollowUpTests` (rules, wound, clinic days, plan choice, discharge → contacts → attempts → escalation → SSI → incident → CSV → report, check-in link security and concern call back).

## Patient journey (0.23.0, ADR 0036)
- `Web/Journey/JourneyService.cs` reads every module (read only): `ForPatientAsync` (episodes and stages), `TodayAsync` (My list, filtered by permission), `DayAsync` (day board). `Api/JourneyEndpoints.cs` (`/api/journey/*`). UI: `components/Journey.tsx` (stage bar, next step, `ActionLink`), `components/TodayList.tsx`, `pages/DayBoard.tsx`; menu groups in `components/Shell.tsx`.
- **New module checklist addition:** add the module's stage to the journey (state, detail, action → an existing screen and the permission it needs) and its to-dos to `TodayAsync`; the robot's "Patient journey" steps then check every action opens for the roles that see it. Never change data from the journey.

## Bookings from specialists' rooms (0.28.0, ADR 0041)
- `src/Modules/BrightPAS.Modules.EBookings`: `EBookingsModel.cs` (schema `ebookings`), `EBookingService.cs` (submit, flags, list, query/reply, withdraw/decline, match/register, accept → `ReferralService.CreateReferralAsync` + `TriageAsync`, files → `DocumentService`), `EBookingImporter.cs` (BrightPAS JSON and HL7 REF^I12).
- Rooms users are limited by `PortalEndpoints.MyClinicianIdsAsync` (clinician user name or PA delegation) – pass that list as `allowedSpecialists`; the booking office passes null.
- `Web/Api/EBookingsEndpoints.cs` (`/api/ebookings/rooms/*` for the rooms, `/api/ebookings/*` for the office), `Web/Integration/EBookingsIntegration.cs` (`EBookingEmailNotifier`, `EBookingFolderWorker`). UI: `components/BookingRequests.tsx` (form, list, detail shared by `SpecialistPortal.tsx` and `pages/RoomsBookings.tsx`).
- Tests: `EBookingsTests` (submit and checks, query/match/accept onto the waitlist with files filed, decline/withdraw, JSON import once, HL7 mapping, merge). Robot: `ScenariosEBookings.cs`.

## E-consent and patient education (0.29.0, ADR 0042)
- `src/Modules/BrightPAS.Modules.Consent`: `ConsentModel.cs` (schema `consent`), `ConsentSheetService.cs` (drafts, validation, approval by a second clinician, versions, suggestion by procedure words, examples), `ConsentService.cs` (to prepare, prepare/send, patient link verify/read/ask/sign/withdraw, paper, confirm → theatre check "consent", withdraw, flags, PDF filing, gate, merge), `ConsentExamples.cs` (example wording – not clinically reviewed).
- The consent keeps a JSON `Snapshot` of the sheet; never read the live sheet for an existing consent. `IConsentPdf` → `Web/Pdf/ConsentPdf.cs` (MigraDoc). Reminders `QueueConsentLinkAsync` (kind ConsentLink).
- Web: `Api/ConsentEndpoints.cs` (`/api/consent/*`, public `/api/e/{token}`), `Integration/ConsentIntegration.cs` (`ConsentBookingGate`, only when licensed and the setting is on), `ConsentMerge`, journey `ConsentStage` + My list. UI: `pages/Consent.tsx` (lists, detail, sheet editor, settings, patient page `/e/:token` with `SignaturePad`).
- Tests: `ConsentTests` (sheets, link flow, paper/withdraw/gate/merge, patient withdrawal), `ConsentPdfTests`. Robot: `ScenariosConsent.cs`.

## Imaging (PACS) (0.37.0, ADR 0050)
- `src/Modules/BrightPAS.Modules.Pacs` (licence id and schema `imaging`): `ImagingModel.cs` (Requests, Studies, Series, Images), `ImagingDicom.cs` (pure: `Facts`, `Render` – window/level, MONOCHROME1, signed, rescale; `Png`; `DemoDicom.Xray` invented 16-bit X-rays), `ImagingStore` (files under the imaging folder, SHA-256), `ImagingService` (`StoreAsync` – the single entry point – matching, lists, filing, episodes, report, delete, requests, `WorklistAsync`, merge).
- Web: `Api/ImagingEndpoints.cs` (`/api/imaging/*`), `Integration/ImagingIntegration.cs` (`ImagingFolderWorker` + `ImportAsync` shared with upload), `ImagingMerge`, set-up `ImagingChecksAsync`, demo `ImagingAsync`. UI: `pages/Imaging.tsx` (lists, upload, requests, settings, `ImagingStudy` with the canvas `Viewer`, `PatientImaging` panel). `FileImport` has a `folder` option (choose a CD folder).
- Vendor link later: a DICOM SCP like `EndoscopyDicomHost` calling `StoreAsync(..., ImageSource.Network, ...)` and serving `WorklistAsync` (see ADR 0050).
- Tests: `ImagingTests` (rendering maths, store once, accession / NHI+DOB matching, To match, filing check, episodes, delete, merge). Robot: `ScenariosImaging.cs`.

## Prescribing and barcode medicine checks (0.31.0, ADR 0044)
- `src/Modules/BrightPAS.Modules.Prescribing`: `RxModel.cs` (schema `rx`), `Barcodes.cs` (`Gs1` pack barcode reader, `NzepsId` with ISO 7064 Mod 37,2 check character), `OrderService.cs` (medicine chart; `BcmaService` – the barcode check, lookup, link to the charted medicine, report), `PrescriptionService.cs` (prescribers, prescriptions, sign/send/cancel, FHIR bundle, PDF model).
- The barcode check is an `IMedicineSafetyCheck` (`Web/Integration/PrescribingIntegration.cs` `BcmaGate`, registered after the 0.27 gate); `MedicineGiveCheck`/`MedicationRequest` carry `PatientBarcode` and `OrderId`. `INzepsApi` → `HttpNzepsApi` (endpoints to be confirmed with Health NZ); `IPrescriptionPdf` → `Web/Pdf/PrescriptionPdf.cs` (barcode via `Pdf/BarcodePng.cs`).
- Web: `Api/PrescribingEndpoints.cs` (`/api/prescribing/*`), `PrescribingMerge`. UI: `pages/Prescribing.tsx` (page; `MedicineChart`, `ScanFields` and `DischargeRx` used in `EmrEpisode.tsx`).
- Tests: `PrescribingTests`, `PrescriptionPdfTests`. Robot: `ScenariosPrescribing.cs`.

## Online payments and statements (0.30.0, ADR 0043)
- `src/Modules/BrightPAS.Modules.Payments`: `PaymentsModel.cs` (schema `payments`), `PaymentLinkService.cs` (settings, links, public view/start/check/simulator, `CompleteAsync` – one atomic Started→result update decides who applies the money – allocation oldest first through `BillingService.RecordPaymentAsync`, needs attention, background check, merge), `StatementService.cs` (runs, send, posting batch, PDFs).
- Never trust the browser's return: `CheckAsync`/`QueryAsync` always read the session from the provider. `IWindcaveApi` → `Web/Integration/PaymentsIntegration.cs` (`HttpWindcaveApi`, `PaymentsWorker` every 10 minutes); `IStatementPdf` → `Web/Pdf/StatementPdf.cs`. Reminders `QueuePaymentLinkAsync` (kinds PaymentLink, Statement).
- Web: `Api/PaymentsEndpoints.cs` (`/api/payments/*`, public `/api/pay/{token}`, Windcave notification `/api/pay-notify`), `PaymentsMerge`. UI: `pages/Payments.tsx` (lists, statements, settings, `InvoicePayOnline` on the invoice page, patient page `/pay/:token`, `/pay/:token/simulator`, `/pay/:token/done`).
- Tests: `PaymentsTests` (simulator flow, Windcave fake, statements), `StatementPdfTests`. Robot: `ScenariosPayments.cs`.

## Medicines & medicine safety (0.27.0, ADR 0040)
- `src/Modules/BrightPAS.Modules.Medicines`: `MedicinesModel.cs` (schema `meds`), `MedicineChecks.cs` (pure: `DoseParser`, `Routes`, `TermIndex`, `MedicineChecks.Check/Amounts` – change check behaviour here only, with a test), `MedicineExamples.cs` (starter list, aliases, example rules – not clinically approved), `MedicineCatalogue` (search, edit, starter list, aliases, GTIN, saved-layout CSV import), `MedicineRulesService` (versioned rules: example, copy, draft, approve, delete), `MedicineSafetyService` (settings, allergy links, checks and their log, summary, merge).
- Core `IMedicineSafetyCheck` is called by `EmrService.GiveCheckedAsync`; `Web/Integration/MedicinesIntegration.cs` has `MedicineFactsProvider` (age, allergies, 24 h of medicines, weight, questionnaire medicines) and `MedicineSafetyGate` (only when licensed). `Api/MedicinesEndpoints.cs` (`/api/medicines/*`); the eMR medication POST returns `findings` (400 with `stopped` when enforced). UI: `pages/Medicines.tsx` (list, import, other names, rules, settings, report, `MedicinePicker` used in `EmrEpisode`, `PatientMedicines` panel).
- Tests: `MedicinesTests` (dose reading, text matching, allergies/groups/cross-reactions, dose limits, interactions, rule validation and versioning, eMR flow Advise/Enforce/Off, import with a saved layout, catalogue validation).

## Triage & suitability (0.22.0, ADR 0035)
- `src/Modules/BrightPAS.Modules.Triage`: `TriageModel.cs` (entities, schema `triage`), `TriageScoring.cs` (pure: facts → scores, rules, medicine prompts, suggested outcome, change summary; change scoring here only, with a test), `TriageService` (facts from Patients/Forms/Labs, run, sign-off, worklists, booking gate, re-triage scan, report), `TriageRulesService` (versioned rule sets: example, copy, draft, approve, delete).
- Booking gate: `Core/Modules/IBookingConfirmGate` – Theatre calls every registered gate before Confirmed; `Web/Integration/TriageIntegration.cs` has `TriageBookingGate` (only when the licence is Full) and `TriageWorker` (scan every 5 minutes). Merge participant `TriageMerge`; set-up checks `TriageChecksAsync`; demo `TriageAsync`.
- Web: `Api/TriageEndpoints.cs` (`/api/triage/*`). UI: `pages/Triage.tsx` (worklists, assessment, rules/settings, report, patient panel, theatre badge).
- Tests: `TriageTests` (scores, rules scope and medicines, no approved rules, full flow with the gate, stale/hold settings).

## Procedure estimates (0.21.0, ADR 0034)
- `src/Modules/BrightPAS.Modules.Estimates`: `EstimatesModel.cs` (entities, schema `est`), `EstimateCalculator.cs` (the pricing rules – pure; change rules here only, with a test), `EstimateService` (save/issue, references, archive, templates, Incisive, scheduled prices), `EstimateCatalogue` (price list admin, safe delete, settings, price impact), `EstimateImport` (ClosedXML pricing/stock spreadsheets and downloads), `EstimateMail` (password rules, right-recipient checks, Outlook draft, outbox).
- Web: `Api/EstimatesEndpoints.cs` (`/api/estimates/*`), `Pdf/EstimatePdf.cs` (printed layout; logo/footer embedded from `Pdf/Estimates`), `Integration/EstimatesIntegration.cs` (`EstimateMailer` on the Reminders SMTP settings, `EstimatesWorker` for held emails and scheduled prices), merge participant `EstimatesMerge`, set-up checks `EstimatesChecksAsync`, demo data `EstimatesAsync` (spreadsheets in `Demo/Estimates`). UI: `pages/Estimates.tsx` (list, builder, outbox, patient panel), `pages/EstimatesAdmin.tsx`.
- Tests: `EstimatesTests` imports `Fixtures/estimates-pricing.xlsx` (TDS's real price list) and runs the TDS Estimates v1.5 self-test – every procedure total against the old 2026 estimates and the add-on/special/extended-time/email/archive/template/safe-delete scenarios. Keep it passing when prices or rules change; update the `Known` totals only from a signed-off estimate.

## Aged care and rehab (0.91.0, ADR 0108)
- `src/Modules/BrightPAS.Modules.AgedCare`: `AgedCareModel.cs` (entities and contexts for both licences – `agedcare` schema `age`, `rehab` schema `reh`), `AgedCareService.cs` (residents, `NextAssessment` – the due date rule, change it here only, with a test – results import, care plans, periods as settings), `RehabService.cs` (`GasT` – the goal attainment formula, `Range` – allowed values for each measure, episodes, goals, report).
- **Licensed instruments:** never add interRAI or FIM questions, item wording, codes or scoring. Read ADR 0108 first.
- Web: `Api/AgedCareEndpoints.cs` (`/api/agedcare/*`, `/api/rehab/*`), merges `AgedCareMerge` and `RehabMerge` in `Integration/SafetyLinks.cs`, set-up checks in `Licensing/ModuleSetup.cs`, demo data `AgedCareAsync` in `DemoData.cs`. UI: `pages/AgedCarePages.tsx` (both pages and the banner on the patient record).
- Tests: `AgedCareTests` (due dates, plans, import, scoring, merge), `AgedCareWebTests` (API and permissions); robot `ScenariosAgedCare.cs`, area "Aged care and rehab".
- To add an outcome measure: `MeasureKind`, a line in `RehabService.Range`, a label in `measures` in `AgedCarePages.tsx`. No migration is needed (enums are saved as text, up to 30 characters).

## Accounting (ADR 0110)
- `src/Modules/BrightPas.Accounting` is a shared library: the standalone accounting app runs the same code. **This is the master copy.** Change it here, then run `scripts/copy-accounting-to-standalone.sh <standalone Source folder>` and test there too. Never make it depend on a BrightPAS project; what a host must supply goes in the options in `Hosting.cs`.
- In the library: `Endpoints.cs` and `PlanningEndpoints.cs` (all addresses; the documentation tool reads only these two), `Ledger.cs` (posting rules), `Setup.cs` (new books, chart of accounts, demo), `wwwroot` (screens in plain JavaScript, no build step).
- `src/Modules/BrightPAS.Modules.Accounting` connects it to BrightPAS (schema `accounting`). `Web/Api/AccountingEndpoints.cs` adds the licence gate, permissions and audit trail.
- Posting from BrightPAS (ADR 0111): `Web/Integration/AccountingFeed.cs` says what to post and must never pass on patient details; the library's `HostFeed.cs` posts it once. `DailyWork.cs` is the regular work: `AccountingWorker` runs it here, the library's own timer in the standalone app.
- A new file for people to take out goes through `PlanningEndpoints.FileAsync`, by POST, so the password rule and the audit trail cover it.
- A new table must also be cleared in `Setup.RemoveDemoAsync`, in foreign key order (a test checks).
- Money is whole cents (`long`). Debits are positive and credits negative, and every entry adds up to nothing.
- API calls from the screens go through `api()` or `apiUrl()` in `core.js`, so they work under any address and send the header BrightPAS asks for.
- After a table change: a new migration for both kinds of database, `Migrations/SqlServer` (BrightPAS and standalone) and `Migrations/Sqlite` (standalone only), then `scripts/generate-db-scripts.sh`.
- MigraDoc: the library allows 6.2.x only. 6.5 and later have a different licence.
- Tests: `BrightPas.Accounting.Tests` (rules; set `BPA_TEST_SQLSERVER` to use SQL Server), `AccountingWebTests` (inside BrightPAS); robot `ScenariosAccounting.cs`, area "Accounting".
