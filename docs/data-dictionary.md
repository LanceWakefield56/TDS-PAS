# Data dictionary

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

Every table BrightPAS creates: **663 tables, 7092 columns**, read from the same model the database scripts are made from.

- **Patient information** is marked Yes when rows are about a patient, directly or through a linked table. Treat those tables as restricted. "No link" means no column or key leads to a patient; notes and message text there may still name one, so treat free text with care.
- Times (`datetimeoffset`) are stored with their offset and shown in New Zealand time through `NzTime`.
- Business rules and history by release are hand-written in [data-dictionary-notes.md](data-dictionary-notes.md) and repeated under each table.
- Reporting views and the links between modules are in `src/Installer/BrightPAS.Setup/Database/90-reporting.sql`.

## [accounting](data-dictionary/accounting.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Accounts](data-dictionary/accounting.md#accountingaccounts) | One account in the chart of accounts, including the bank accounts. | No link |
| [Assets](data-dictionary/accounting.md#accountingassets) | Something the business owns for years, such as an endoscope or a theatre table, and how it loses value. | No link |
| [Audit](data-dictionary/accounting.md#accountingaudit) | The books' own log of who changed what. Inside BrightPAS each change also gets a line in the BrightPAS audit trail. | No link |
| [BankLines](data-dictionary/accounting.md#accountingbanklines) | A line from a bank statement. It becomes part of the books only when matched. | No link |
| [BankRules](data-dictionary/accounting.md#accountingbankrules) | Codes bank lines that contain certain words to an account. Rules only suggest; a person accepts. | No link |
| [Budgets](data-dictionary/accounting.md#accountingbudgets) | What is planned for one account in one month. | No link |
| [Companies](data-dictionary/accounting.md#accountingcompanies) | The business the books are for, and its settings. One row; none means the books are not set up yet. | No link |
| [Contacts](data-dictionary/accounting.md#accountingcontacts) | A customer or supplier, or both. | No link |
| [Departments](data-dictionary/accounting.md#accountingdepartments) | A department, theatre or ward that income and spending can be reported by. | No link |
| [Depreciation](data-dictionary/accounting.md#accountingdepreciation) | One month of depreciation on one asset. All the assets in a month share an entry. | No link |
| [DocumentLines](data-dictionary/accounting.md#accountingdocumentlines) | One line of an invoice, bill or credit. | No link |
| [Documents](data-dictionary/accounting.md#accountingdocuments) | An invoice, bill, credit note or supplier credit. Its journal entry is made when it is approved. | No link |
| [Entries](data-dictionary/accounting.md#accountingentries) | One balanced entry in the books. Entries are never changed or deleted, only voided. Its lines always add up to nothing. | No link |
| [FeedSettings](data-dictionary/accounting.md#accountingfeedsettings) | How invoices and payments from the host application (BrightPAS) are posted. One row at most; none means it has never been turned on. | No link |
| [ForecastItems](data-dictionary/accounting.md#accountingforecastitems) | Something expected but not yet in the books. With no ScenarioId it is in every forecast; otherwise only in that what-if. | No link |
| [Lines](data-dictionary/accounting.md#accountinglines) | One side of an entry: an amount in one account. | No link |
| [Mail](data-dictionary/accounting.md#accountingmail) | The mail server invoices are sent through. One row at most. | No link |
| [OrderLines](data-dictionary/accounting.md#accountingorderlines) | One line of a purchase order. How much has been billed is counted from the bills, not kept here. | No link |
| [Orders](data-dictionary/accounting.md#accountingorders) | An order sent to a supplier. It is not in the books until it is billed. | No link |
| [PaymentRunItems](data-dictionary/accounting.md#accountingpaymentrunitems) | One bill in a payment run, with the bank details used, so the same file can be made again. | No link |
| [PaymentRuns](data-dictionary/accounting.md#accountingpaymentruns) | Several bills paid together with one file for the bank. It makes one entry in the books; voiding that entry undoes the run. | No link |
| [Payments](data-dictionary/accounting.md#accountingpayments) | Money paid or refunded on a document. A credit set against an invoice is two of these sharing one entry, with the control account in place of the bank. | No link |
| [ReceiptFiles](data-dictionary/accounting.md#accountingreceiptfiles) | The picture or PDF of one receipt. | No link |
| [Receipts](data-dictionary/accounting.md#accountingreceipts) | A photo or PDF of a receipt or bill. The picture itself is in ReceiptFiles so lists stay quick. | No link |
| [ReminderSettings](data-dictionary/accounting.md#accountingremindersettings) | When overdue reminders go out. One row at most. | No link |
| [RemindersSent](data-dictionary/accounting.md#accountingreminderssent) | A reminder sent about one invoice, so each one is only sent once. | No link |
| [Repeating](data-dictionary/accounting.md#accountingrepeating) | An invoice or bill that is made again and again by itself. | No link |
| [RepeatingLines](data-dictionary/accounting.md#accountingrepeatinglines) | One line of a repeating invoice or bill. | No link |
| [Scenarios](data-dictionary/accounting.md#accountingscenarios) | A what-if: a named set of forecast items that can be switched on beside the usual forecast. | No link |
| [SourceLinks](data-dictionary/accounting.md#accountingsourcelinks) | Remembers which host invoice or payment became which one here, so nothing is ever posted twice. It holds no names. | No link |
| [Users](data-dictionary/accounting.md#accountingusers) | A user of the standalone app. Always empty inside BrightPAS, which looks after its own users. | No link |

## [adc](data-dictionary/adc.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Cabinets](data-dictionary/adc.md#adccabinets) | An automated dispensing cabinet on a ward or in theatre. | No link |
| [Pockets](data-dictionary/adc.md#adcpockets) | One pocket or drawer of a cabinet: the medicine it holds and how much. | No link |
| [Transactions](data-dictionary/adc.md#adctransactions) | One movement at a cabinet: taken, returned, refilled, wasted or counted. | Yes |

## [age](data-dictionary/age.md)

| Table | What it holds | Patient information |
|---|---|---|
| [AssessmentResults](data-dictionary/age.md#ageassessmentresults) | One result as the licensed system reported it: a scale and its score, or an area flagged for the care plan. | Yes |
| [Assessments](data-dictionary/age.md#ageassessments) | One interRAI assessment, done in the licensed system. Never add questions or answers here: see ADR 0108. | Yes |
| [CarePlanItems](data-dictionary/age.md#agecareplanitems) | One line of a care plan: the need, the goal and the support to give. | Yes |
| [CarePlans](data-dictionary/age.md#agecareplans) | One version of a care plan. Version counts up for each resident. | Yes |
| [Counter](data-dictionary/age.md#agecounter) | Single row with the next resident number (AC00001). It is changed in the same save as the new resident. | No link |
| [LevelChanges](data-dictionary/age.md#agelevelchanges) | History of the level of care. The current level is on the resident. | Yes |
| [PlanReviews](data-dictionary/age.md#ageplanreviews) | A review of the plan in use. NextDue is copied to CarePlan.ReviewDue when it is later. | Yes |
| [Residents](data-dictionary/age.md#ageresidents) | One stay in the aged care home. The person is the patient in the Patients module (PatientId, checked by the service; there is no database foreign key). | Yes |
| [Settings](data-dictionary/age.md#agesettings) | Periods as key and value. Keys and defaults are in AgedCareService.SettingsAsync; a missing key means the default. | No link |

## [aia](data-dictionary/aia.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Counter](data-dictionary/aia.md#aiacounter) | The next reference number of the AI assistant module (one row). | No link |
| [Requests](data-dictionary/aia.md#aiarequests) | One request to the AI assistant with its draft answer and what the clinician decided. Nothing is used until a clinician accepts it. | Yes |
| [Settings](data-dictionary/aia.md#aiasettings) | One setting of the AI assistant module: a name and its value. | No link |

## [alm](data-dictionary/alm.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Alarms](data-dictionary/alm.md#almalarms) | An alarm from a monitor, pump, nurse call or other device, and who has been told. | Yes |
| [Counter](data-dictionary/alm.md#almcounter) | The next reference number of the Alarm routing module (one row). | No link |
| [Deliveries](data-dictionary/alm.md#almdeliveries) | One message sent for an alarm, for the escalation history. | Yes |
| [Rules](data-dictionary/alm.md#almrules) | Who is told about which alarms, and how quickly it escalates. | No link |

## [analytics](data-dictionary/analytics.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Dashboards](data-dictionary/analytics.md#analyticsdashboards) | A dashboard built by a user. | No link |
| [Settings](data-dictionary/analytics.md#analyticssettings) | Settings for analytics (one row). | No link |
| [Snapshots](data-dictionary/analytics.md#analyticssnapshots) | One measure's value for one day. | No link |
| [Targets](data-dictionary/analytics.md#analyticstargets) | Goal for a measure. With a warning level, values between the two are amber. | No link |

## [assets](data-dictionary/assets.md)

| Table | What it holds | Patient information |
|---|---|---|
| [CycleItems](data-dictionary/assets.md#assetscycleitems) | What was in the load: a tray (by barcode) or a described item (steri packs, misc devices). | No link |
| [Cycles](data-dictionary/assets.md#assetscycles) | One washer, steriliser or AER cycle (a load), entered by hand or imported from the machine's log. | No link |
| [Equipment](data-dictionary/assets.md#assetsequipment) | An item of equipment: electromedical devices, washers, sterilisers, endoscopes, monitors, towers, furniture. | No link |
| [Implants](data-dictionary/assets.md#assetsimplants) | Patient-level implant record (for manufacturer recalls and the implant registry). | Yes |
| [LoanSets](data-dictionary/assets.md#assetsloansets) | An instrument set borrowed from a supplier for a case, from expected to returned. | Yes |
| [MaintenancePlans](data-dictionary/assets.md#assetsmaintenanceplans) | A recurring check: PPM, calibration, test-and-tag (AS/NZS 3760), biomedical safety, validation. | No link |
| [MaintenanceRecords](data-dictionary/assets.md#assetsmaintenancerecords) | One service, test or repair of a piece of equipment. A failed safety test locks the equipment out. | No link |
| [Nonconformances](data-dictionary/assets.md#assetsnonconformances) | Nonconformance with corrective and preventive action (CAPA). | No link |
| [PurchaseOrderLines](data-dictionary/assets.md#assetspurchaseorderlines) | One item on a purchase order. | No link |
| [PurchaseOrders](data-dictionary/assets.md#assetspurchaseorders) | An order to a supplier for stock. | No link |
| [ScopeEvents](data-dictionary/assets.md#assetsscopeevents) | Endoscope history: use on a patient, leak test, manual clean, AER cycle, drying cabinet, microbiology, repair. | Yes |
| [Settings](data-dictionary/assets.md#assetssettings) | Settings and next reference numbers for equipment, CSSD and stock (one row). | No link |
| [StockItems](data-dictionary/assets.md#assetsstockitems) | A product kept in stock or implanted. | No link |
| [StockLots](data-dictionary/assets.md#assetsstocklots) | The quantity on hand of one lot of a stock item. | No link |
| [StockMovements](data-dictionary/assets.md#assetsstockmovements) | One movement of stock in or out. Stock on hand always equals the sum of the movements. | Yes |
| [SupplierInvoices](data-dictionary/assets.md#assetssupplierinvoices) | The supplier's invoice, matched to the order and exported to Xero as a bill. | No link |
| [Suppliers](data-dictionary/assets.md#assetssuppliers) | A company that supplies stock, equipment or loan sets. | No link |
| [TrayIssues](data-dictionary/assets.md#assetstrayissues) | A sterile tray issued to a theatre case: the set-to-patient link used for recalls. | Yes |
| [TrayItems](data-dictionary/assets.md#assetstrayitems) | One line of a tray's count sheet. | No link |
| [TraySets](data-dictionary/assets.md#assetstraysets) | A tray or set in the catalogue, with its contents list (count sheet). | No link |
| [Trays](data-dictionary/assets.md#assetstrays) | A physical tray/pack with its own barcode (several trays may share a catalogue entry). | No link |

## [aub](data-dictionary/aub.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Counter](data-dictionary/aub.md#aubcounter) | The next reference number of the Australian private billing module (one row). | No link |
| [PbsDispenses](data-dictionary/aub.md#aubpbsdispenses) | An item dispensed under the Australian Pharmaceutical Benefits Scheme, with the price split. | Yes |
| [PlItems](data-dictionary/aub.md#aubplitems) | An item on the Prescribed List of Medical Devices and Human Tissue Products (the old Prostheses List). | No link |
| [PlUses](data-dictionary/aub.md#aubpluses) | A Prescribed List item (prosthesis) used for a patient, to be claimed from the health fund. | Yes |
| [Settings](data-dictionary/aub.md#aubsettings) | One setting of the Australian private billing module: a name and its value. | No link |
| [TerminalClaims](data-dictionary/aub.md#aubterminalclaims) | A claim sent through a health fund terminal at the desk, and its answer. | Yes |

## [aw](data-dictionary/aw.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Alerts](data-dictionary/aw.md#awalerts) | Unusual use of BrightPAS by one user in an hour, for a manager to check. | No link |
| [Campaigns](data-dictionary/aw.md#awcampaigns) | A practice phishing campaign sent to staff for training. | No link |
| [Completions](data-dictionary/aw.md#awcompletions) | A security lesson finished by a staff member. | No link |
| [Reports](data-dictionary/aw.md#awreports) | A suspicious email reported by a staff member. | No link |
| [Settings](data-dictionary/aw.md#awsettings) | Limits that trigger an unusual-use alert (one row). | No link |
| [Targets](data-dictionary/aw.md#awtargets) | One staff member in a practice phishing campaign and what they did. | No link |

## [bb](data-dictionary/bb.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Groups](data-dictionary/bb.md#bbgroups) | A group and screen sample result (valid 72 hours by default). | Yes |
| [Observations](data-dictionary/bb.md#bbobservations) | Observations taken during a transfusion. | Yes |
| [Transfusions](data-dictionary/bb.md#bbtransfusions) | One unit of blood given to a patient, with the two-person check. | Yes |
| [Units](data-dictionary/bb.md#bbunits) | A unit of blood held in the blood fridge. | Yes |

## [beds](data-dictionary/beds.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Admissions](data-dictionary/beds.md#bedsadmissions) | A patient's stay on a ward, from planned to discharged. | Yes |
| [Beds](data-dictionary/beds.md#bedsbeds) | A bed and its state now. | No link |
| [Moves](data-dictionary/beds.md#bedsmoves) | Each time a patient goes into a bed (admission or move) – the ADT history. | Yes |
| [Settings](data-dictionary/beds.md#bedssettings) | Settings and next admission number for bed management (one row). | No link |
| [Wards](data-dictionary/beds.md#bedswards) | A ward with its beds. | No link |

## [bench](data-dictionary/bench.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Benchmarks](data-dictionary/bench.md#benchbenchmarks) | A peer or national figure for one indicator over a period (loaded from a file). | No link |

## [billing](data-dictionary/billing.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Documents](data-dictionary/billing.md#billingdocuments) | An estimate or an invoice. | Yes |
| [Fees](data-dictionary/billing.md#billingfees) | An item in the price list. | No link |
| [Lines](data-dictionary/billing.md#billinglines) | One line on an estimate or invoice. Prices are copied when the line is made, so later price changes do not alter it. | Yes |
| [Payments](data-dictionary/billing.md#billingpayments) | A payment, or credit note, against an invoice. | Yes |
| [Settings](data-dictionary/billing.md#billingsettings) | Billing defaults and next document numbers (one row). | No link |

## [bio](data-dictionary/bio.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Moves](data-dictionary/bio.md#biomoves) | A move of a biobank sample from one place to another. | Yes |
| [Samples](data-dictionary/bio.md#biosamples) | A biobank sample from a study participant and where it is stored. | Yes |

## [card](data-dictionary/card.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Devices](data-dictionary/card.md#carddevices) | A pacemaker or other cardiac device implanted in a patient. | Yes |
| [Procedures](data-dictionary/card.md#cardprocedures) | A cardiology test or procedure, such as an ECG, echo or angiogram. | Yes |
| [Scores](data-dictionary/card.md#cardscores) | A cardiology risk score worked out for a patient. | Yes |

## [cc](data-dictionary/cc.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Calls](data-dictionary/cc.md#cccalls) | A phone call taken or made by the contact centre. | Yes |
| [CampaignTargets](data-dictionary/cc.md#cccampaigntargets) | One person in a message campaign and whether it was sent. | Yes |
| [Campaigns](data-dictionary/cc.md#cccampaigns) | A message sent to a group of patients. | No link |
| [ChatMessages](data-dictionary/cc.md#ccchatmessages) | One message in a web chat with a patient. | Yes |
| [Chats](data-dictionary/cc.md#ccchats) | A web chat between a patient and the contact centre. | Yes |
| [Counter](data-dictionary/cc.md#cccounter) | The next reference number of the Patient contact centre module (one row). | No link |

## [claims](data-dictionary/claims.md)

| Table | What it holds | Patient information |
|---|---|---|
| [ClaimBatches](data-dictionary/claims.md#claimsclaimbatches) | A group of claims sent to a funder together. | No link |
| [ClaimLines](data-dictionary/claims.md#claimsclaimlines) | One item on a claim. | Yes |
| [Claims](data-dictionary/claims.md#claimsclaims) | A claim to an insurer, ACC or other funder for one invoice. | Yes |
| [Funders](data-dictionary/claims.md#claimsfunders) | An insurer, ACC or other organisation that pays claims, and how to send to it. | No link |
| [IdentitySettings](data-dictionary/claims.md#claimsidentitysettings) | Health NZ NHI and HPI FHIR APIs (client-credentials). Off: file import only; Simulator: training data. | No link |
| [PriorApprovals](data-dictionary/claims.md#claimspriorapprovals) | Prior approval (insurer pre-approval / ACC approval) for a planned procedure. | Yes |
| [RemittanceLines](data-dictionary/claims.md#claimsremittancelines) | One payment line in a funder's remittance and the claim it was matched to. | Yes |
| [Remittances](data-dictionary/claims.md#claimsremittances) | A payment advice file from a funder. | No link |
| [Settings](data-dictionary/claims.md#claimssettings) | Claims, EFTPOS terminal and next numbers (one row). | No link |
| [TerminalTransactions](data-dictionary/claims.md#claimsterminaltransactions) | An EFTPOS terminal transaction. No card numbers are ever stored – only the card type and the last four digits the terminal prints. | No link |
| [XeroContacts](data-dictionary/claims.md#claimsxerocontacts) | A Xero contact matched to a patient or payer (0.34.0), so invoices go to the same contact instead of making duplicates. | No link |
| [XeroExports](data-dictionary/claims.md#claimsxeroexports) | One run that sent invoices and payments to Xero. | No link |
| [XeroLinks](data-dictionary/claims.md#claimsxerolinks) | Which BrightPAS invoice or payment went to Xero, when, and its Xero ID (API mode). | No link |
| [XeroSettings](data-dictionary/claims.md#claimsxerosettings) | Link to the Xero accounting system (one row). | No link |

## [coding](data-dictionary/coding.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Advice](data-dictionary/coding.md#codingadvice) | Coding advice library. IHACPA advice published for Thirteenth Edition (July 2025 on) does not apply in NZ until Health NZ reviews it; AppliesToNz records that review. Advice is linked to code prefixes and shown to the coder when one of them is used. | No link |
| [Codes](data-dictionary/coding.md#codingcodes) | One clinical code from the Health NZ clinical code table (ICD-10-AM diagnoses, external causes and morphology; ACHI procedures). Imported by an administrator from the file Health NZ supplies (the classification is licensed – BrightPAS does not ship it). | No link |
| [Episodes](data-dictionary/coding.md#codingepisodes) | One hospital event (an eMR episode) to be coded and reported. | Yes |
| [Items](data-dictionary/coding.md#codingitems) | A = principal diagnosis, B = other diagnosis, O = procedure, E = external cause (NMDS diagnosis type). | Yes |
| [NbrsBatches](data-dictionary/coding.md#codingnbrsbatches) | A file sent to the National Booking Reporting System (NBRS). | No link |
| [NbrsEntries](data-dictionary/coding.md#codingnbrsentries) | A booking system entry reported to NBRS (publicly funded elective outsourced to TDS). | Yes |
| [NbrsEvents](data-dictionary/coding.md#codingnbrsevents) | One BE record: a status change (01 booked, 20 exited …) or a data change / delete / erase. | Yes |
| [ProcedureMaps](data-dictionary/coding.md#codingproceduremaps) | Surgeon-friendly term → codes (the theatre procedure list maps through its code). | No link |
| [Registrations](data-dictionary/coding.md#codingregistrations) | Medical Council (or other board) registration for NBRS clinical responsibility and assessor codes. | No link |
| [Settings](data-dictionary/coding.md#codingsettings) | Clinical coding and national collection settings (one row). | No link |
| [SubmissionEvents](data-dictionary/coding.md#codingsubmissionevents) | One coded episode included in an NMDS file. | Yes |
| [Submissions](data-dictionary/coding.md#codingsubmissions) | An NMDS load file (AAA0YYMM.CSV) and its history. | No link |

## [comm](data-dictionary/comm.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Contacts](data-dictionary/comm.md#commcontacts) | A phone call, visit or message with a patient in a community programme. | Yes |
| [Enrolments](data-dictionary/comm.md#commenrolments) | A patient enrolled in a community or hospital-at-home programme. | Yes |
| [Readings](data-dictionary/comm.md#commreadings) | A measurement taken at home. | Yes |

## [consent](data-dictionary/consent.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Consents](data-dictionary/consent.md#consentconsents) | Consent for one booking. | Yes |
| [Links](data-dictionary/consent.md#consentlinks) | A video or web page the patient can watch or read (opens outside BrightPAS). | No link |
| [Questions](data-dictionary/consent.md#consentquestions) | A question from the patient and the answer from the surgeon's team (shown to the patient when they open the link again). | Yes |
| [Risks](data-dictionary/consent.md#consentrisks) | One risk listed on an information sheet. | No link |
| [Settings](data-dictionary/consent.md#consentsettings) | Settings for e-consent (one row). | No link |
| [Sheets](data-dictionary/consent.md#consentsheets) | A procedure information sheet (one version). The text the patient reads before they sign. | No link |

## [core](data-dictionary/core.md)

| Table | What it holds | Patient information |
|---|---|---|
| [AccessReviewItems](data-dictionary/core.md#coreaccessreviewitems) | One account in a review, with the reviewer's decision. | No link |
| [AccessReviews](data-dictionary/core.md#coreaccessreviews) | An access review campaign: managers confirm each person still needs their roles. | No link |
| [AlertRules](data-dictionary/core.md#corealertrules) | An alert rule on one of the /metrics numbers, checked every few minutes; also exported as Prometheus alert rules. | No link |
| [AuditEvents](data-dictionary/core.md#coreauditevents) | One audit record: who did what to which record, when, from where and why. Records are append-only and hash-chained; on SQL Server 2022 the table is also a ledger table. | Yes |
| [Clinicians](data-dictionary/core.md#coreclinicians) | A credentialed clinician who works at TDS (surgeon, anaesthetist, endoscopist). Used on theatre lists, referrals, the waitlist and letters instead of free text. HPI CPN = the practitioner's Common Person Number. | No link |
| [ClusterLeases](data-dictionary/core.md#coreclusterleases) | Who holds a lease (the background-jobs lease in a web farm) and until when. | No link |
| [Facilities](data-dictionary/core.md#corefacilities) | A functional area within a site (e.g. surgical suite, CSSD, administration). | No link |
| [FhirClients](data-dictionary/core.md#corefhirclients) | A system allowed to read BrightPAS through the FHIR R4 API (0.47.0, ADR 0064) using SMART Backend Services: it asks /fhir/r4/auth/token for a one-hour access token, proving itself with a signed JWT (private_key_jwt, preferred) or a client secret. | No link |
| [FhirJtis](data-dictionary/core.md#corefhirjtis) | A JWT assertion id already used (stops replay of a client's signed assertion). | No link |
| [FhirTokens](data-dictionary/core.md#corefhirtokens) | An issued access token (hash only) – valid for one hour. | No link |
| [KeyEscrow](data-dictionary/core.md#corekeyescrow) | 0.41.0 (ADR 0058): the sealed copy of the encryption key ring (one row). Sealed with the organisation's recovery public key; only the offline recovery key file and its passphrase can open it. Kept in the database so every database backup carries it. | No link |
| [LicenceState](data-dictionary/core.md#corelicencestate) | Single-row licence state: the installation's random id (part of its installation code), the installed signed licence, the latest online activation token, and the last time the system ran (to detect the clock being wound back). | No link |
| [Locations](data-dictionary/core.md#corelocations) | A bookable or trackable place: theatre, procedure room, PACU bay, etc. | No link |
| [ModuleSetup](data-dictionary/core.md#coremodulesetup) | Records that a licensed module has been through its guided set-up (see ADR 0014). A licensed module without a row here shows as "Needs set-up" and is hidden from non-administrators' menus. | No link |
| [Organisations](data-dictionary/core.md#coreorganisations) | Top of the hierarchy: the legal organisation (e.g. Tasman Day Surgery). | No link |
| [PrivacyRequests](data-dictionary/core.md#coreprivacyrequests) | 0.50.0 (ADR 0067): a request from a patient (or their representative) under privacy law – a copy of their information, a correction, deletion, restriction or a complaint. Kept so the Privacy Officer can answer on time and show it later. | Yes |
| [Procedures](data-dictionary/core.md#coreprocedures) | An entry in the procedure catalogue: picked when booking or waitlisting instead of typing. | No link |
| [RecoveryEvents](data-dictionary/core.md#corerecoveryevents) | One line in a recovery's log: a system went down, is being restored, is back, or a note. | No link |
| [RecoveryIncidents](data-dictionary/core.md#corerecoveryincidents) | A recovery (or rehearsal): when it started, whether recovery mode is on, when it ended. | No link |
| [RecoverySystems](data-dictionary/core.md#corerecoverysystems) | 0.85.0 (ADR 0102): one system in the business's chosen recovery order – a BrightPAS area (its screens) or an outside system (lab, PACS, Health NZ, email…). After a hack or outage systems come back in this order: tier 1 first. | No link |
| [RestoreDrills](data-dictionary/core.md#corerestoredrills) | A disaster recovery drill: a backup restore, failover, Galactica Vault restore or training copy, timed against the targets. | No link |
| [ServerNodes](data-dictionary/core.md#coreservernodes) | A web server seen recently (heartbeat every 30 seconds) – shown on System health. | No link |
| [Settings](data-dictionary/core.md#coresettings) | Administrator-controlled setting (key/value), changed in the app – not at install – and audited. | No link |
| [SetupState](data-dictionary/core.md#coresetupstate) | Single-row table tracking installation state, including the one-time first-admin code. | No link |
| [SharedCache](data-dictionary/core.md#coresharedcache) | Short-lived shared state (sign-in hand-offs) so any server in a farm can finish what another started. | No link |
| [Sites](data-dictionary/core.md#coresites) | A physical site. Supports multi-site growth from day one. | No link |
| [StaffCredentials](data-dictionary/core.md#corestaffcredentials) | 0.86.0 (ADR 0103): a staff sign-in credential other than a password – a smart card (client certificate) or an ID badge (tap-and-go with a PIN, only on site and only after a full MFA sign-in that shift). Passkeys live in the identity schema. | No link |
| [StaffSites](data-dictionary/core.md#corestaffsites) | 0.68.0 (ADR 0085): which hospitals a staff member works at. Staff with no rows work at every hospital. | No link |
| [Translations](data-dictionary/core.md#coretranslations) | Languages (0.43.0): a translation of one English screen text, entered or imported by the organisation (for example from a professional translator). These win over the machine drafts shipped with BrightPAS. The English text is the key. | No link |

## [cost](data-dictionary/cost.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Rates](data-dictionary/cost.md#costrates) | The cost of one unit of an activity, for example a theatre minute. | No link |
| [Results](data-dictionary/cost.md#costresults) | One costed patient event: what it cost (line by line) and, for theatre cases, what was invoiced. | Yes |
| [Runs](data-dictionary/cost.md#costruns) | One costing calculation over a period. | No link |

## [cph](data-dictionary/cph.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Photos](data-dictionary/cph.md#cphphotos) | A clinical photo, stored encrypted with its location data removed. | Yes |
| [Wounds](data-dictionary/cph.md#cphwounds) | A wound or skin problem followed over time. | Yes |

## [cred](data-dictionary/cred.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Credentials](data-dictionary/cred.md#credcredentials) | A credential held by a clinician: annual practising certificate, vocational scope, indemnity cover, TDS credentialing approval… | No link |
| [Privileges](data-dictionary/cred.md#credprivileges) | Scope of practice granted at TDS: a whole service (Surgical/Endoscopy) or individual procedures from the catalogue. | No link |
| [RequiredTypes](data-dictionary/cred.md#credrequiredtypes) | A credential type every active clinician must hold (one row per type). | No link |
| [Settings](data-dictionary/cred.md#credsettings) | Settings for credentialing (one row). | No link |

## [dcm](data-dictionary/dcm.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Activity](data-dictionary/dcm.md#dcmactivity) | One DICOM conversation (in or out), kept 90 days for support and audit. | No link |
| [Mpps](data-dictionary/dcm.md#dcmmpps) | A performed procedure step a modality reported (N-CREATE in progress; N-SET completed or discontinued). | Yes |
| [Nodes](data-dictionary/dcm.md#dcmnodes) | Another DICOM system BrightPAS talks to: a modality, a PACS, a viewing station or a reporting system. | No link |
| [Settings](data-dictionary/dcm.md#dcmsettings) | Node settings (one row). Off until switched on. | No link |

## [devices](data-dictionary/devices.md)

| Table | What it holds | Patient information |
|---|---|---|
| [AdtSends](data-dictionary/devices.md#devicesadtsends) | An ADT message sent to SaferSleep for an episode (A01 admit, A08 update, A03 discharge). | Yes |
| [AnaestheticDrugs](data-dictionary/devices.md#devicesanaestheticdrugs) | A drug on an anaesthetic record received from SaferSleep. | Yes |
| [AnaestheticEvents](data-dictionary/devices.md#devicesanaestheticevents) | A timed event on an anaesthetic record. | Yes |
| [AnaestheticRecords](data-dictionary/devices.md#devicesanaestheticrecords) | An anaesthetic record received from SaferSleep. A correction supersedes the earlier version. | Yes |
| [AnaestheticVitals](data-dictionary/devices.md#devicesanaestheticvitals) | A set of vital signs on an anaesthetic record. | Yes |
| [Associations](data-dictionary/devices.md#devicesassociations) | A patient connected to a monitor for an episode. Only one open connection per monitor. | Yes |
| [Captures](data-dictionary/devices.md#devicescaptures) | A set of monitor values offered to the observation chart. A nurse validates (it becomes an eMR observation) or rejects it (artefact). | Yes |
| [Monitors](data-dictionary/devices.md#devicesmonitors) | A bedside monitor connected through the gateway. The equipment register (assets) holds make, model, location and maintenance. | No link |
| [Readings](data-dictionary/devices.md#devicesreadings) | One measurement from a monitor (downsampled). Code is BrightPAS's short name: HR, PR, SpO2, NIBP-S/D/M, ART-S/D/M, RR, Temp, EtCO2. | Yes |
| [Settings](data-dictionary/devices.md#devicessettings) | Settings for bedside monitors and SaferSleep (one row). | No link |

## [dq](data-dictionary/dq.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Results](data-dictionary/dq.md#dqresults) | The result of one data quality rule in one run. | No link |
| [Runs](data-dictionary/dq.md#dqruns) | One run of all the data quality rules. | No link |

## [drg](data-dictionary/drg.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Episodes](data-dictionary/drg.md#drgepisodes) | An episode grouped into a DRG for funding. | Yes |
| [Groups](data-dictionary/drg.md#drggroups) | One DRG in a grouper version. | No link |
| [Rules](data-dictionary/drg.md#drgrules) | Grouping rule: the first rule (by sequence) that matches an episode gives its DRG. | No link |
| [Settings](data-dictionary/drg.md#drgsettings) | Settings for DRG grouping (one row). | No link |
| [Versions](data-dictionary/drg.md#drgversions) | One grouper version, e.g. AR-DRG 11.0 (AU), MS-DRG v43 (US), HRG4+ (GB), WIESNZ25 (NZ). | No link |

## [dw](data-dictionary/dw.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Facts](data-dictionary/dw.md#dwfacts) | A daily fact: how many rows of a dataset fell on a day for one member of a dimension (e.g. ED arrivals, triage category 3). | No link |
| [Loads](data-dictionary/dw.md#dwloads) | One load of the reporting warehouse. | No link |
| [Settings](data-dictionary/dw.md#dwsettings) | One row (Id 1). The nightly load is off by default; "Load now" works either way. | No link |

## [ebookings](data-dictionary/ebookings.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Files](data-dictionary/ebookings.md#ebookingsfiles) | A file sent with the request (referral letter, signed consent, results). Encrypted at rest like patient documents; filed in the patient record on acceptance. | Yes |
| [Messages](data-dictionary/ebookings.md#ebookingsmessages) | A question or answer between the booking office and the rooms. | Yes |
| [Requests](data-dictionary/ebookings.md#ebookingsrequests) | A booking request from a specialist's rooms. Patient details are kept as sent until the booking office matches or registers the patient. | Yes |
| [Settings](data-dictionary/ebookings.md#ebookingssettings) | Settings for bookings from specialists' rooms (one row). | No link |

## [ed](data-dictionary/ed.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Attendances](data-dictionary/ed.md#edattendances) | One visit to the emergency department. | Yes |
| [Settings](data-dictionary/ed.md#edsettings) | ED settings (one row). Defaults: Australasian Triage Scale target times and NZ's 6-hour shorter stays target. | No link |

## [ehr](data-dictionary/ehr.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Compositions](data-dictionary/ehr.md#ehrcompositions) | An openEHR composition: one clinical document in the openEHR record. | Yes |
| [Ehrs](data-dictionary/ehr.md#ehrehrs) | The openEHR record of one patient. | Yes |
| [Settings](data-dictionary/ehr.md#ehrsettings) | One row (Id 1). Off by default: compositions are kept as files until a repository address is set and switched on. | No link |

## [elig](data-dictionary/elig.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Accounts](data-dictionary/elig.md#eligaccounts) | The account of a patient who must pay because they are not eligible for public funding. | Yes |
| [Checks](data-dictionary/elig.md#eligchecks) | A check of whether a patient can have publicly funded care. | Yes |
| [Counter](data-dictionary/elig.md#eligcounter) | The next reference number of the Funding eligibility and non-resident billing module (one row). | No link |

## [empi](data-dictionary/empi.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Candidates](data-dictionary/empi.md#empicandidates) | A possible match waiting for a person: an outside identity against a patient, or two patients in the register. | Yes |
| [Identities](data-dictionary/empi.md#empiidentities) | A patient as another system knows them. | Yes |
| [Settings](data-dictionary/empi.md#empisettings) | Settings for the master patient index (one row). | No link |
| [Sources](data-dictionary/empi.md#empisources) | A system that holds patient identities (assigning authority). | No link |

## [emr](data-dictionary/emr.md)

| Table | What it holds | Patient information |
|---|---|---|
| [AssessmentAnswers](data-dictionary/emr.md#emrassessmentanswers) | One answer in a nursing risk assessment. | Yes |
| [Assessments](data-dictionary/emr.md#emrassessments) | A nursing risk assessment, such as falls or pressure injury. | Yes |
| [BloodUnits](data-dictionary/emr.md#emrbloodunits) | A blood product unit given (e.g. under the emergency blood collection procedure TDS-5.9). | Yes |
| [ControlledDrugRegister](data-dictionary/emr.md#emrcontrolleddrugregister) | One line in the controlled drug register. Lines are never changed. | Yes |
| [ControlledDrugs](data-dictionary/emr.md#emrcontrolleddrugs) | A controlled drug held at TDS (Misuse of Drugs Regulations 1977): one register per drug, strength and form. | No link |
| [Counts](data-dictionary/emr.md#emrcounts) | A count of swabs, needles or instruments during surgery. | Yes |
| [Episodes](data-dictionary/emr.md#emrepisodes) | The clinical record of one theatre/procedure booking. | Yes |
| [FluidBalance](data-dictionary/emr.md#emrfluidbalance) | Fluid given to or lost by the patient. | Yes |
| [IntraopRecords](data-dictionary/emr.md#emrintraoprecords) | The intraoperative nursing record (ACORN-aligned). | Yes |
| [MedicationsGiven](data-dictionary/emr.md#emrmedicationsgiven) | A medicine given to the patient. | Yes |
| [Notes](data-dictionary/emr.md#emrnotes) | A clinical note. Signed notes are not edited; a correction is a new note. | Yes |
| [Observations](data-dictionary/emr.md#emrobservations) | A set of vital signs with the early warning score. | Yes |
| [SafetyCheckItems](data-dictionary/emr.md#emrsafetycheckitems) | One item of a surgical safety check. | Yes |
| [SafetyCheckTeam](data-dictionary/emr.md#emrsafetycheckteam) | A team member present at a surgical safety check. | Yes |
| [SafetyChecks](data-dictionary/emr.md#emrsafetychecks) | One phase of the Surgical Safety Checklist, confirmed item by item with the team named. | Yes |
| [Specimens](data-dictionary/emr.md#emrspecimens) | A specimen taken in theatre and followed to the laboratory. | Yes |
| [Templates](data-dictionary/emr.md#emrtemplates) | Starting text for a clinical note. | No link |

## [endo](data-dictionary/endo.md)

| Table | What it holds | Patient information |
|---|---|---|
| [AdviceTexts](data-dictionary/endo.md#endoadvicetexts) | Patient-friendly wording used in the patient report (editable by administrators). | No link |
| [Findings](data-dictionary/endo.md#endofindings) | A structured finding (oesophagitis, Barrett's, ulcer, diverticulosis …) at a site. | Yes |
| [Interventions](data-dictionary/endo.md#endointerventions) | Biopsies and therapy: biopsy, clip, banding, dilatation, APC, injection, haemostasis, foreign body … | Yes |
| [Media](data-dictionary/endo.md#endomedia) | A picture or video. Files are kept in the endoscopy media folder; the row holds where, a checksum and how it is used. | Yes |
| [Polyps](data-dictionary/endo.md#endopolyps) | A polyp found at endoscopy, how it was removed and its histology. | Yes |
| [ProcedureIndications](data-dictionary/endo.md#endoprocedureindications) | A reason for an endoscopy procedure. | Yes |
| [Procedures](data-dictionary/endo.md#endoprocedures) | One endoscopy procedure (one theatre/procedure-room booking). | Yes |
| [Tattoos](data-dictionary/endo.md#endotattoos) | An ink mark placed to find a site again. | Yes |

## [eol](data-dictionary/eol.md)

| Table | What it holds | Patient information |
|---|---|---|
| [CarePlans](data-dictionary/eol.md#eolcareplans) | A patient's end-of-life care plan. | Yes |
| [Deaths](data-dictionary/eol.md#eoldeaths) | The record of a death and what happened afterwards. | Yes |
| [Donations](data-dictionary/eol.md#eoldonations) | A referral to the organ and tissue donation service. | Yes |
| [ResusOrders](data-dictionary/eol.md#eolresusorders) | A resuscitation decision and any limits of treatment. | Yes |

## [eq](data-dictionary/eq.md)

| Table | What it holds | Patient information |
|---|---|---|
| [EthnicityReviews](data-dictionary/eq.md#eqethnicityreviews) | When and how a patient's ethnicity was last confirmed with them (HISO 10001: the person identifies their own ethnicity). | Yes |
| [Iwi](data-dictionary/eq.md#eqiwi) | An iwi, hapū or marae the patient belongs to, given by the patient. | Yes |
| [Whanau](data-dictionary/eq.md#eqwhanau) | A whānau contact who supports the patient. | Yes |

## [erp](data-dictionary/erp.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Exports](data-dictionary/erp.md#erpexports) | A file of journals or time made for the finance or payroll system. | No link |
| [Settings](data-dictionary/erp.md#erpsettings) | Link to the finance, HR or payroll system (one row). | No link |

## [esg](data-dictionary/esg.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Counter](data-dictionary/esg.md#esgcounter) | The next reference number of the E-signature module (one row). | No link |
| [Requests](data-dictionary/esg.md#esgrequests) | A document waiting for one or more signatures. | Yes |
| [Signers](data-dictionary/esg.md#esgsigners) | A person asked to sign, and their signature. | Yes |

## [est](data-dictionary/est.md)

| Table | What it holds | Patient information |
|---|---|---|
| [AddOns](data-dictionary/est.md#estaddons) | An extra item added to an estimate, with its fee. | No link |
| [ArchivedPdfs](data-dictionary/est.md#estarchivedpdfs) | PDF kept when an estimate is issued, and again ("_updated") whenever an issued estimate changes. Never overwritten. Encrypted at rest. | Yes |
| [EstimateEvents](data-dictionary/est.md#estestimateevents) | Each follow-up step on an estimate (who, when, what, note) – the estimate's history. | Yes |
| [EstimateLines](data-dictionary/est.md#estestimatelines) | Snapshot of each printed line so an old estimate always reprints exactly as issued. | Yes |
| [Estimates](data-dictionary/est.md#estestimates) | A price estimate for a procedure. Prices are copied when it is saved. | Yes |
| [Outbox](data-dictionary/est.md#estoutbox) | An email held for the hold period before sending, so it can be stopped. The message (with its PDF) is encrypted at rest. | Yes |
| [PendingPrices](data-dictionary/est.md#estpendingprices) | A price change imported with a future "effective from" date; applied on that date. | No link |
| [ProcedureConsumables](data-dictionary/est.md#estprocedureconsumables) | Internal costing line for a procedure (not printed). | No link |
| [Procedures](data-dictionary/est.md#estprocedures) | A procedure in the estimate price list. | No link |
| [Settings](data-dictionary/est.md#estsettings) | Module settings (one row): rates, terms and wording, email safety, exports and costing. Changed in Estimates › Admin › Settings & wording. | No link |
| [Specialties](data-dictionary/est.md#estspecialties) | A specialty in the estimate price list. | No link |
| [StockItems](data-dictionary/est.md#eststockitems) | Supplier price list item (internal costing only – never printed). | No link |
| [SurgeonFees](data-dictionary/est.md#estsurgeonfees) | Surgeon fee for a procedure. No surgeon = "All surgeons" (the default). | No link |
| [SurgeonSpecialties](data-dictionary/est.md#estsurgeonspecialties) | Which specialties a surgeon works in. | No link |
| [Surgeons](data-dictionary/est.md#estsurgeons) | Surgeon on the price list (the people who appear on estimates). Optionally linked to a BrightPAS clinician. | No link |
| [TemplateSurgeons](data-dictionary/est.md#esttemplatesurgeons) | Surgeons who see a template (none listed = everyone). | No link |
| [Templates](data-dictionary/est.md#esttemplates) | A ready-made estimate set-up staff can start from in one click. | No link |

## [flow](data-dictionary/flow.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Escalations](data-dictionary/flow.md#flowescalations) | A capacity escalation: the level the hospital is at, why, and what was done. | No link |

## [followup](data-dictionary/followup.md)

| Table | What it holds | Patient information |
|---|---|---|
| [ContactAnswers](data-dictionary/followup.md#followupcontactanswers) | One answer to the follow-up script (one row per question – no lists in a column). | Yes |
| [Contacts](data-dictionary/followup.md#followupcontacts) | One planned contact with a patient after discharge. | Yes |
| [PlanSteps](data-dictionary/followup.md#followupplansteps) | One contact in a follow-up plan: how many days after surgery, and how. | No link |
| [Plans](data-dictionary/followup.md#followupplans) | A follow-up plan for procedures matching any of the words (blank = default plan). Versioned by editing in place with an audit trail. | No link |
| [Settings](data-dictionary/followup.md#followupsettings) | Settings for post-op follow-up (one row). | No link |
| [SsiCases](data-dictionary/followup.md#followupssicases) | An SSI surveillance record, linked to the operation, with the risk factors at the time. | Yes |
| [SsiRiskFactors](data-dictionary/followup.md#followupssiriskfactors) | A risk factor of the operation kept with the SSI record at the time it was opened. | Yes |

## [forms](data-dictionary/forms.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Answers](data-dictionary/forms.md#formsanswers) | One answer to a pre-admission question. | Yes |
| [DesignVersions](data-dictionary/forms.md#formsdesignversions) | One version: draft → testing → published (clinical forms need Clinical Governance approval) → retired. Entries keep the version they started on. | No link |
| [Designs](data-dictionary/forms.md#formsdesigns) | A form (spec 7.23) – the code stays the same across versions. | No link |
| [Entries](data-dictionary/forms.md#formsentries) | A filled-in form for a patient (or not, e.g. a CSSD checklist), on the version it started on. | Yes |
| [EntryValues](data-dictionary/forms.md#formsentryvalues) | One answer on a filled-in form. | Yes |
| [FieldOptions](data-dictionary/forms.md#formsfieldoptions) | One choice of a field on a designed form. | No link |
| [Fields](data-dictionary/forms.md#formsfields) | One field on a designed form. | No link |
| [Flags](data-dictionary/forms.md#formsflags) | A warning raised by the answers of a questionnaire. | Yes |
| [Requests](data-dictionary/forms.md#formsrequests) | A pre-admission questionnaire sent to a patient. | Yes |

## [gov](data-dictionary/gov.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Catalogue](data-dictionary/gov.md#govcatalogue) | What the organisation records about one dataset. Without an entry a dataset is Confidential if it shows patient details, Internal otherwise. | No link |
| [Requests](data-dictionary/gov.md#govrequests) | A request to use a data set, and the decision. | No link |

## [hd](data-dictionary/hd.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Notes](data-dictionary/hd.md#hdnotes) | A note on a helpdesk ticket. | No link |
| [Tickets](data-dictionary/hd.md#hdtickets) | A request to the IT helpdesk. | No link |

## [icu](data-dictionary/icu.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Fluids](data-dictionary/icu.md#icufluids) | Fluid given to or lost by an intensive care patient. | Yes |
| [Scores](data-dictionary/icu.md#icuscores) | A SOFA score from the worst values of the day. | Yes |
| [Stays](data-dictionary/icu.md#icustays) | A patient's stay in intensive care. | Yes |

## [identity](data-dictionary/identity.md)

| Table | What it holds | Patient information |
|---|---|---|
| [AspNetRoleClaims](data-dictionary/identity.md#identityaspnetroleclaims) | Permissions given to a role, one row each. ASP.NET Core Identity table. | No link |
| [AspNetRoles](data-dictionary/identity.md#identityaspnetroles) | A role: a named set of permissions given to staff. | No link |
| [AspNetUserClaims](data-dictionary/identity.md#identityaspnetuserclaims) | Extra facts held about one account. ASP.NET Core Identity table. | No link |
| [AspNetUserLogins](data-dictionary/identity.md#identityaspnetuserlogins) | Links an account to an outside sign-in, such as Microsoft or single sign-on. ASP.NET Core Identity table. | No link |
| [AspNetUserPasskeys](data-dictionary/identity.md#identityaspnetuserpasskeys) | Passkeys registered by staff. ASP.NET Core Identity table. | No link |
| [AspNetUserRoles](data-dictionary/identity.md#identityaspnetuserroles) | Which accounts have which roles. ASP.NET Core Identity table. | No link |
| [AspNetUserTokens](data-dictionary/identity.md#identityaspnetusertokens) | Tokens kept for an account, such as the two-step sign-in key and recovery codes. ASP.NET Core Identity table. | No link |
| [AspNetUsers](data-dictionary/identity.md#identityaspnetusers) | A PAS user account. MFA is mandatory for every account. | No link |
| [BreakGlassGrants](data-dictionary/identity.md#identitybreakglassgrants) | Time-limited emergency access to a patient record outside the user's normal permissions. | Yes |

## [imaging](data-dictionary/imaging.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Images](data-dictionary/imaging.md#imagingimages) | One DICOM object (SOP instance). The original file is kept exactly as received; the viewer renders it on request. | Yes |
| [Requests](data-dictionary/imaging.md#imagingrequests) | An imaging request (order) made in BrightPAS. It gives an accession number (X + yyMMdd + 4 digits) and a study UID: written on the request form or entered at the modality, they file the pictures to the right patient and episode automatically. A later Modality Worklist serves these. | Yes |
| [Series](data-dictionary/imaging.md#imagingseries) | One series of images in a study. | Yes |
| [Studies](data-dictionary/imaging.md#imagingstudies) | One imaging study (DICOM Study Instance UID): a set of series and images taken together. | Yes |

## [kiosk](data-dictionary/kiosk.md)

| Table | What it holds | Patient information |
|---|---|---|
| [CheckIns](data-dictionary/kiosk.md#kioskcheckins) | A patient's check-in at a kiosk. | Yes |
| [Interpreters](data-dictionary/kiosk.md#kioskinterpreters) | An interpreter booked for a patient. | Yes |
| [Places](data-dictionary/kiosk.md#kioskplaces) | A place patients can be sent to, with plain directions; Match is part of a clinic name that sends people here. | No link |

## [labs](data-dictionary/labs.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Messages](data-dictionary/labs.md#labsmessages) | Every HL7 message received, kept as received (for troubleshooting and medico-legal record). | No link |
| [Observations](data-dictionary/labs.md#labsobservations) | One result line on a laboratory report. | Yes |
| [Reports](data-dictionary/labs.md#labsreports) | One report (OBR) – a test or panel – with its observations. | Yes |

## [letters](data-dictionary/letters.md)

| Table | What it holds | Patient information |
|---|---|---|
| [LetterAttachments](data-dictionary/letters.md#lettersletterattachments) | A PDF sent with a letter (0.15.1: endoscopy report to the GP by HealthLink, embedded as OBX ED). | Yes |
| [Letters](data-dictionary/letters.md#lettersletters) | A letter. The text is filled in from the template when the draft is made, can be edited while Draft, and is locked once Final. | Yes |
| [Practices](data-dictionary/letters.md#letterspractices) | A GP practice (or other provider) that receives letters. Matched to patients by HPI facility id. | No link |
| [Settings](data-dictionary/letters.md#letterssettings) | HealthLink connection (single row). FolderDrop writes HL7 files for the HealthLink messaging client to send and reads acknowledgements back. | No link |
| [Templates](data-dictionary/letters.md#letterstemplates) | A template for letters. | No link |

## [lis](data-dictionary/lis.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Orders](data-dictionary/lis.md#lisorders) | A laboratory order from request to result. | Yes |
| [Panels](data-dictionary/lis.md#lispanels) | 0.80: a test panel (e.g. LFT, FBC + CRP) ordered with one tick. | No link |
| [Qc](data-dictionary/lis.md#lisqc) | A quality control measurement on a laboratory test. | No link |
| [Ranges](data-dictionary/lis.md#lisranges) | 0.80: reference range for a sex and age band; the most specific match wins, otherwise the test's own range. | No link |
| [Results](data-dictionary/lis.md#lisresults) | One result of a laboratory order. | Yes |
| [Settings](data-dictionary/lis.md#lissettings) | Settings and next numbers for the laboratory (one row). | No link |
| [Tests](data-dictionary/lis.md#listests) | A test the laboratory does. | No link |

## [lms](data-dictionary/lms.md)

| Table | What it holds | Patient information |
|---|---|---|
| [AbilityAttempts](data-dictionary/lms.md#lmsabilityattempts) | One try at an ability test on the training copy. | No link |
| [Completions](data-dictionary/lms.md#lmscompletions) | A course finished by a staff member. | No link |
| [Courses](data-dictionary/lms.md#lmscourses) | A training course with its quiz. | No link |
| [Settings](data-dictionary/lms.md#lmssettings) | Settings for training (one row). | No link |
| [TutorialRuns](data-dictionary/lms.md#lmstutorialruns) | One run of a guided tutorial by a staff member. | No link |

## [lreq](data-dictionary/lreq.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Copies](data-dictionary/lreq.md#lreqcopies) | A copy of a result to be sent to another clinician. | Yes |
| [Destinations](data-dictionary/lreq.md#lreqdestinations) | A laboratory that requests are sent to, and how. | No link |
| [Releases](data-dictionary/lreq.md#lreqreleases) | A result a clinician has released for the patient to see in the portal. | Yes |
| [Requests](data-dictionary/lreq.md#lreqrequests) | A request for blood or other tests. | Yes |
| [Settings](data-dictionary/lreq.md#lreqsettings) | Settings and next number for laboratory requests (one row). | No link |
| [Sheets](data-dictionary/lreq.md#lreqsheets) | A laboratory's own request sheet, imported from a list of tick boxes (section, code, name, tube). | No link |
| [StandingOrders](data-dictionary/lreq.md#lreqstandingorders) | Standing (repeat) order: a request made again every so many days, with a recall when it is due. | Yes |

## [mat](data-dictionary/mat.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Births](data-dictionary/mat.md#matbirths) | A birth and the baby's details. | Yes |
| [Pregnancies](data-dictionary/mat.md#matpregnancies) | A pregnancy, from booking to birth. | Yes |
| [Visits](data-dictionary/mat.md#matvisits) | An antenatal visit. | Yes |

## [mc](data-dictionary/mc.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Certificates](data-dictionary/mc.md#mccertificates) | A medical certificate given to a patient. | Yes |
| [Counter](data-dictionary/mc.md#mccounter) | The next reference number of the Medical certificates module (one row). | No link |

## [med](data-dictionary/med.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Scores](data-dictionary/med.md#medscores) | A score kept in the patient's record (CURB-65, ABCD², Child-Pugh, eGFR, Wells PE). | Yes |

## [meds](data-dictionary/meds.md)

| Table | What it holds | Patient information |
|---|---|---|
| [AllergyLinks](data-dictionary/meds.md#medsallergylinks) | Links a patient allergy alert to what it is an allergy to – an ingredient or "group:CODE" – so checks do not rely on reading free text. | Yes |
| [CheckFindings](data-dictionary/meds.md#medscheckfindings) | One warning from a medicine check. | Yes |
| [Checks](data-dictionary/meds.md#medschecks) | A check of one medicine for one patient: what was found and what the clinician did. | Yes |
| [CrossReactions](data-dictionary/meds.md#medscrossreactions) | An allergy to one group that may also apply to another (penicillins → cephalosporins). | No link |
| [DoseRules](data-dictionary/meds.md#medsdoserules) | A dose limit for an ingredient, optionally by route and age band. Limits are in Unit (mg, microgram, unit or mmol); any can be blank. Age band: MinAgeYears ≤ age &lt; MaxAgeYears. | No link |
| [GroupMembers](data-dictionary/meds.md#medsgroupmembers) | An ingredient or word that belongs to a medicine group. | No link |
| [Groups](data-dictionary/meds.md#medsgroups) | A group of medicines – an allergy class (penicillins, cephalosporins, NSAIDs) and/or a class used in interaction rules (QT-prolonging, anticoagulants). Members are ingredient names; keywords are extra words that identify the group in allergy text ("penicillin", "sulpha"). | No link |
| [ImportProfiles](data-dictionary/meds.md#medsimportprofiles) | A saved column layout for importing a medicines file (e.g. the NZULM monthly file), so each month is one click. | No link |
| [ImportRuns](data-dictionary/meds.md#medsimportruns) | One import of a medicines file – what it did, kept for the audit trail. | No link |
| [IngredientAliases](data-dictionary/meds.md#medsingredientaliases) | Another name for an ingredient – brand names, older or overseas names (lignocaine, Panadol, acetaminophen). Lower case, unique. | No link |
| [Ingredients](data-dictionary/meds.md#medsingredients) | An active ingredient (substance), named as in the NZMT, lower case (e.g. "paracetamol"). Rules refer to ingredients by name. | No link |
| [Interactions](data-dictionary/meds.md#medsinteractions) | Two medicines that should not be given together, or only with care. Each side is an ingredient name or "group:CODE". The same group on both sides means any two different members (two QT-prolonging medicines). | No link |
| [MedicineGtins](data-dictionary/meds.md#medsmedicinegtins) | A pack barcode (GTIN-8/12/13/14) for a medicine – scanned when giving it. | No link |
| [MedicineIngredients](data-dictionary/meds.md#medsmedicineingredients) | An ingredient of a medicine with its strength per dose unit (tablet, capsule, vial) or per PerMl mL for liquids. | No link |
| [Medicines](data-dictionary/meds.md#medsmedicines) | A medicine as it is given: product, strength and form (e.g. "Paracetamol 1 g/100 mL injection"). | No link |
| [NzfDoses](data-dictionary/meds.md#medsnzfdoses) | One dosing line: indication, route, population and dose as published, with the limits BrightPAS read from it. | No link |
| [NzfMonographs](data-dictionary/meds.md#medsnzfmonographs) | A drug monograph from the NZF or NZFC: the sections a clinician checks, as published. | No link |
| [NzfPreparations](data-dictionary/meds.md#medsnzfpreparations) | A product listed under a formulary entry. | No link |
| [NzfReleases](data-dictionary/meds.md#medsnzfreleases) | One imported NZ Formulary PDF (monthly, first working day). Only the current release of each edition keeps its monographs. | No link |
| [NzfSettings](data-dictionary/meds.md#medsnzfsettings) | Where to download the NZF PDFs from each month (optional – files can always be uploaded). | No link |
| [RuleSets](data-dictionary/meds.md#medsrulesets) | A version of TDS's medicine rules. One approved set is used for patients; an approved set never changes – edits start a new draft. | No link |
| [Settings](data-dictionary/meds.md#medssettings) | Settings for medicine checks (one row). | No link |

## [mh](data-dictionary/mh.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Episodes](data-dictionary/mh.md#mhepisodes) | An episode of mental health care. | Yes |
| [Honos](data-dictionary/mh.md#mhhonos) | A HoNOS outcome score at one point in a mental health episode. | Yes |
| [Leave](data-dictionary/mh.md#mhleave) | Leave from a mental health ward. | Yes |
| [Risks](data-dictionary/mh.md#mhrisks) | A mental health risk assessment. | Yes |

## [mig](data-dictionary/mig.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Batches](data-dictionary/mig.md#migbatches) | One file of old records checked and brought in. | No link |
| [Rows](data-dictionary/mig.md#migrows) | A patient created by an import, so it can be undone. | Yes |

## [mrec](data-dictionary/mrec.md)

| Table | What it holds | Patient information |
|---|---|---|
| [HomeMeds](data-dictionary/mrec.md#mrechomemeds) | A medicine the patient takes at home. | Yes |
| [Items](data-dictionary/mrec.md#mrecitems) | The decision about one medicine on admission or discharge. | Yes |
| [Reconciliations](data-dictionary/mrec.md#mrecreconciliations) | A check of home medicines on admission or discharge. | Yes |

## [msg](data-dictionary/msg.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Alerts](data-dictionary/msg.md#msgalerts) | A warning about an interface that needs attention. | No link |
| [AllowedClients](data-dictionary/msg.md#msgallowedclients) | A system or device allowed to connect to a listener: IP address, and for DICOM its AE title (both must match). | No link |
| [BatchJobs](data-dictionary/msg.md#msgbatchjobs) | 0.52.0 (ADR 0069): a scheduled batch job (extract–transform–load, like an SSIS package): read rows from another database (SQL SELECT) or from spreadsheet/CSV files dropped in a folder, transform each row with a live mapping, and send them to any outbound interface – one message per row, or all rows as one CSV/Excel file. | No link |
| [BatchRuns](data-dictionary/msg.md#msgbatchruns) | One run of a batch job: rows read, sent and rejected (with the first reasons). | No link |
| [Conditions](data-dictionary/msg.md#msgconditions) | One condition on a workflow step. | No link |
| [Edges](data-dictionary/msg.md#msgedges) | A line from one workflow step to the next. | No link |
| [Entries](data-dictionary/msg.md#msgentries) | One code and what it becomes. | No link |
| [Events](data-dictionary/msg.md#msgevents) | Each step a message went through (received, matched, routed, sent, retried…). | Yes |
| [Filters](data-dictionary/msg.md#msgfilters) | The message is only passed on when every filter matches (e.g. MSH-9.1 Equals ORU). | No link |
| [FlowWaits](data-dictionary/msg.md#msgflowwaits) | A message held by a flow's Wait step (0.35.0); the engine carries on from the step after it when the time is up. | Yes |
| [Flows](data-dictionary/msg.md#msgflows) | A message flow drawn on the designer canvas (like a Rhapsody route): an input communication point, then filters, decisions and mappers, ending at one or more output communication points. Messages arriving on the input interface run through every active flow that starts there. | No link |
| [Interfaces](data-dictionary/msg.md#msginterfaces) | A connection to or from another system. | No link |
| [Mappings](data-dictionary/msg.md#msgmappings) | A named mapping (e.g. "Awanui ORU → PAS FHIR"). Its versions hold the rules; only the Live version is used. | No link |
| [McpClients](data-dictionary/msg.md#msgmcpclients) | An AI tool or agent allowed to query the engine over MCP (read-only; never message content). Only the token's SHA-256 is stored. | No link |
| [Messages](data-dictionary/msg.md#msgmessages) | One message in or out. Content is encrypted; the SHA-256 is of the plain text. | Yes |
| [Nodes](data-dictionary/msg.md#msgnodes) | One step in a workflow drawing. | No link |
| [Rules](data-dictionary/msg.md#msgrules) | Sets one target field. Source paths: HL7 "PID-5.1", "OBX[*]-5"; JSON "patient.name[0].family". Join takes several sources separated by " + ". | No link |
| [Settings](data-dictionary/msg.md#msgsettings) | Settings for the messaging engine (one row). | No link |
| [States](data-dictionary/msg.md#msgstates) | Where a polling interface is up to (SQL watermark). | No link |
| [Tables](data-dictionary/msg.md#msgtables) | Translates codes between systems (sex codes, ethnicity, procedure names, funder codes…). | No link |
| [Tasks](data-dictionary/msg.md#msgtasks) | A job for a person (0.35.0): made by a flow's Task step or by staff. Shown to everyone with the role; escalates to another role when overdue. | Yes |
| [Versions](data-dictionary/msg.md#msgversions) | A saved version of a message mapping. | No link |

## [ncall](data-dictionary/ncall.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Calls](data-dictionary/ncall.md#ncallcalls) | A nurse call from a bed, and when it was answered. | No link |
| [Readings](data-dictionary/ncall.md#ncallreadings) | A measurement sent by a connected device. | Yes |
| [Sightings](data-dictionary/ncall.md#ncallsightings) | Where a tracked tag was last seen. | Yes |
| [Tags](data-dictionary/ncall.md#ncalltags) | A tracking tag on equipment or a person. | Yes |

## [nursing](data-dictionary/nursing.md)

| Table | What it holds | Patient information |
|---|---|---|
| [CareInterventions](data-dictionary/nursing.md#nursingcareinterventions) | One contact (intervention): who, what, how long, consumables used, or why it could not be done. A group session has no single patient. | Yes |
| [CareReferrals](data-dictionary/nursing.md#nursingcarereferrals) | A patient referred to a service (optionally for one episode). Waiting → being seen → closed (or declined with a reason). | Yes |
| [CareServices](data-dictionary/nursing.md#nursingcareservices) | A service patients are referred to: physiotherapy, occupational therapy, dietitian, social work (allied health); stoma, wound care, pain, diabetes, infection prevention (specialist nurses). SiteId blank = every campus. | No link |
| [Diets](data-dictionary/nursing.md#nursingdiets) | Food and drink after the procedure, for the kitchen sheet. Allergies come from the patient's alerts, never typed here. | Yes |
| [Discharges](data-dictionary/nursing.md#nursingdischarges) | Expected discharge time set by the nurse (otherwise worked out from the list) and, if late, why. | Yes |
| [Entries](data-dictionary/nursing.md#nursingentries) | One mark against a step (or an added action when StepId is empty). Append-only: the latest mark for a step counts. | Yes |
| [Handover](data-dictionary/nursing.md#nursinghandover) | One handover entry in ISBAR form. Patient entries belong to a patient (and usually the day's booking); shift entries (no patient) are for the whole unit. "Ongoing" entries show on every later sheet until ended. Entries are never edited or deleted – a correction is a new entry. | Yes |
| [ItemTypes](data-dictionary/nursing.md#nursingitemtypes) | A kind of staff record kept: APC, BLS, ALS, sedation competency, annual review… RequiredFor lists the roster roles that must hold it. | No link |
| [LoanItems](data-dictionary/nursing.md#nursingloanitems) | Equipment TDS lends to patients to take home (crutches, cold therapy unit, sling, shower chair…). | No link |
| [Loans](data-dictionary/nursing.md#nursingloans) | An item lent to a patient to take home. | Yes |
| [Pathways](data-dictionary/nursing.md#nursingpathways) | A pathway in use for one patient's episode (booking). Keeps the template version it started on. | Yes |
| [Settings](data-dictionary/nursing.md#nursingsettings) | Staffing rules and ward settings (one row). Defaults suit a small NZ day-surgery unit; TDS sets its own. | No link |
| [StaffHealth](data-dictionary/nursing.md#nursingstaffhealth) | Confidential staff health record (separate permission; every read is audited). | No link |
| [StaffItems](data-dictionary/nursing.md#nursingstaffitems) | A record that a staff member achieved or holds an item (certificate number, course, review…). | No link |
| [Steps](data-dictionary/nursing.md#nursingsteps) | One step of a care pathway template. | No link |
| [Templates](data-dictionary/nursing.md#nursingtemplates) | A nursing pathway (care plan) for a procedure or group of procedures. Only drafts can be changed; approving retires the previous version. | No link |

## [onc](data-dictionary/onc.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Cycles](data-dictionary/onc.md#onccycles) | One cycle of chemotherapy. | Yes |
| [Mdts](data-dictionary/onc.md#oncmdts) | A cancer team meeting about a patient. | Yes |
| [Plans](data-dictionary/onc.md#oncplans) | A patient's chemotherapy plan. | Yes |
| [RegimenDrugs](data-dictionary/onc.md#oncregimendrugs) | One medicine in a chemotherapy regimen. | No link |
| [Regimens](data-dictionary/onc.md#oncregimens) | A standard chemotherapy regimen. | No link |

## [opd](data-dictionary/opd.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Appointments](data-dictionary/opd.md#opdappointments) | An outpatient appointment. | Yes |
| [Clinics](data-dictionary/opd.md#opdclinics) | An outpatient clinic. | No link |
| [Sessions](data-dictionary/opd.md#opdsessions) | One clinic on one day. | No link |
| [Settings](data-dictionary/opd.md#opdsettings) | Settings and next number for outpatients (one row). | No link |

## [ord](data-dictionary/ord.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Alerts](data-dictionary/ord.md#ordalerts) | A decision-support alert for a patient, until a clinician acknowledges it. | Yes |
| [Assessments](data-dictionary/ord.md#ordassessments) | A scored risk assessment (VTE, falls, sepsis screen, readmission). | Yes |
| [Orders](data-dictionary/ord.md#ordorders) | One order for a patient. | Yes |
| [PathwaySteps](data-dictionary/ord.md#ordpathwaysteps) | One step of a care pathway. | Yes |
| [Pathways](data-dictionary/ord.md#ordpathways) | A care pathway: steps by day, e.g. "Day surgery hip arthroscopy" day 0 mobilise, day 1 phone call. | No link |
| [PatientPathways](data-dictionary/ord.md#ordpatientpathways) | A patient on a pathway. | Yes |
| [SetItems](data-dictionary/ord.md#ordsetitems) | One order in an order set. | No link |
| [Sets](data-dictionary/ord.md#ordsets) | A named group of orders chosen together, e.g. "Colonoscopy pre-assessment". | No link |
| [Settings](data-dictionary/ord.md#ordsettings) | Settings and next numbers for orders (one row). | No link |
| [StepRecords](data-dictionary/ord.md#ordsteprecords) | A step done, or not done as planned (a variance, with the reason). | Yes |

## [pack](data-dictionary/pack.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Records](data-dictionary/pack.md#packrecords) | One filled-in pack form for a patient, with the worked-out score, band and warnings. | Yes |
| [Settings](data-dictionary/pack.md#packsettings) | A pack switched off by the hospital (packs are on unless listed here as off). | No link |

## [pastoral](data-dictionary/pastoral.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Feedback](data-dictionary/pastoral.md#pastoralfeedback) | Feedback from a patient or visitor. | Yes |
| [Requests](data-dictionary/pastoral.md#pastoralrequests) | A request to see a chaplain or cultural support. | Yes |
| [Shifts](data-dictionary/pastoral.md#pastoralshifts) | Time worked by a volunteer. | No link |
| [Volunteers](data-dictionary/pastoral.md#pastoralvolunteers) | A volunteer. | No link |

## [patients](data-dictionary/patients.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Alerts](data-dictionary/patients.md#patientsalerts) | An alert or allergy shown on the patient's banner. | Yes |
| [Corrections](data-dictionary/patients.md#patientscorrections) | A requested change to a patient's identity (name, date of birth, sex, NHI). Applied only after a second person approves. | Yes |
| [DocumentTexts](data-dictionary/patients.md#patientsdocumenttexts) | Searchable text of a document (text layer or OCR), encrypted like the document itself. | Yes |
| [Documents](data-dictionary/patients.md#patientsdocuments) | A document filed on a patient's record, stored encrypted. | Yes |
| [Merges](data-dictionary/patients.md#patientsmerges) | Merging a duplicate record into the surviving record. Everything recorded against the duplicate moves to the survivor. | Yes |
| [MrnCounter](data-dictionary/patients.md#patientsmrncounter) | Single-row counter for MRN allocation. | No link |
| [PatientEthnicities](data-dictionary/patients.md#patientspatientethnicities) | Up to six ethnicities per patient, HISO 10001 level-4 (5-digit) codes, in the order given. | Yes |
| [Patients](data-dictionary/patients.md#patientspatients) | A registered patient. Identity fields follow HISO 10046; ethnicity follows HISO 10001. | Yes |
| [PrintLocations](data-dictionary/patients.md#patientsprintlocations) | Builds ZPL for Zebra wristband and label printers and sends it to the printer (raw TCP 9100). | No link |
| [Printers](data-dictionary/patients.md#patientsprinters) | A label or wristband printer. | No link |
| [Transfers](data-dictionary/patients.md#patientstransfers) | A patient transferred to another hospital. | Yes |

## [payments](data-dictionary/payments.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Allocations](data-dictionary/payments.md#paymentsallocations) | How much of an online payment went on which invoice (one Billing payment each). | Yes |
| [Links](data-dictionary/payments.md#paymentslinks) | A secret link a patient uses to pay one invoice, or everything on a statement. Only a hash of the token is stored. | Yes |
| [Overdue](data-dictionary/payments.md#paymentsoverdue) | An overdue reminder sent for an invoice (stage 1 or 2), so each is sent only once. | Yes |
| [Payments](data-dictionary/payments.md#paymentspayments) | One attempt to pay online. The card number never reaches BrightPAS – only card type and last four digits from the provider. | Yes |
| [PlanInvoices](data-dictionary/payments.md#paymentsplaninvoices) | An invoice covered by a payment plan. | Yes |
| [Plans](data-dictionary/payments.md#paymentsplans) | An agreed payment plan (0.32.0): the patient pays a balance off in regular instalments. Progress is measured from payments made on the plan's invoices since the plan started, by any method. Patients on a plan that is up to date get instalment reminders instead of statements and overdue reminders. | Yes |
| [Refunds](data-dictionary/payments.md#paymentsrefunds) | Money given back to the patient's card for an online payment (0.32.0). Taken first from money that was never applied, then off the invoices it paid (newest first) as a negative payment in Billing. | Yes |
| [Runs](data-dictionary/payments.md#paymentsruns) | One run that made statements for everyone who owes money. | No link |
| [Settings](data-dictionary/payments.md#paymentssettings) | Settings for online payments and statements (one row). | No link |
| [Statements](data-dictionary/payments.md#paymentsstatements) | A patient's statement: a snapshot of their self-funded invoices with a balance on the statement date. | Yes |

## [ph](data-dictionary/ph.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Conditions](data-dictionary/ph.md#phconditions) | A notifiable condition (country list, editable). | No link |
| [Contacts](data-dictionary/ph.md#phcontacts) | A patient who shared a ward with an infected patient. | Yes |
| [Immunisations](data-dictionary/ph.md#phimmunisations) | A vaccine given to a patient. | Yes |
| [Infections](data-dictionary/ph.md#phinfections) | An organism found in a patient (alert organism or infection). | Yes |
| [Notifications](data-dictionary/ph.md#phnotifications) | A notification of a notifiable disease to the health authority (in NZ the Medical Officer of Health). | Yes |
| [Outbreaks](data-dictionary/ph.md#phoutbreaks) | An outbreak of infection. | No link |
| [Settings](data-dictionary/ph.md#phsettings) | Settings and next number for public health reporting (one row). | No link |
| [Vaccines](data-dictionary/ph.md#phvaccines) | A vaccine in the catalogue. | No link |

## [pharm](data-dictionary/pharm.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Batches](data-dictionary/pharm.md#pharmbatches) | A batch of a pharmacy item with its expiry date. | No link |
| [Items](data-dictionary/pharm.md#pharmitems) | A medicine or product stocked by the pharmacy. | No link |
| [Locations](data-dictionary/pharm.md#pharmlocations) | A place that holds pharmacy stock. | No link |
| [Movements](data-dictionary/pharm.md#pharmmovements) | One movement of pharmacy stock. Lines are never changed. | Yes |
| [Requests](data-dictionary/pharm.md#pharmrequests) | A request to the pharmacy to dispense an item. | Yes |
| [Settings](data-dictionary/pharm.md#pharmsettings) | Settings and next number for the pharmacy (one row). | No link |
| [Stock](data-dictionary/pharm.md#pharmstock) | The quantity of a batch held in one place. | No link |

## [pop](data-dictionary/pop.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Done](data-dictionary/pop.md#popdone) | A programme done elsewhere (e.g. a GP smear), recorded so the patient is not called again. | Yes |
| [Items](data-dictionary/pop.md#popitems) | One patient on an outreach list and what happened. | Yes |
| [Lists](data-dictionary/pop.md#poplists) | A list of patients to contact for a programme. | No link |
| [Needs](data-dictionary/pop.md#popneeds) | A social need (housing, food, transport…) and what was done about it. | Yes |
| [Programmes](data-dictionary/pop.md#popprogrammes) | A screening, follow-up or vaccine programme: who it is for and how often. | No link |

## [portal](data-dictionary/portal.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Access](data-dictionary/portal.md#portalaccess) | A patient's secure portal link (the token is only ever stored as a SHA-256 hash). The patient also confirms their date of birth. | Yes |
| [Delegates](data-dictionary/portal.md#portaldelegates) | A practice assistant (user account) working for a specialist (clinician register) – sees that specialist's patients in the portal. | No link |
| [Requests](data-dictionary/portal.md#portalrequests) | A request a patient made through the portal. | Yes |

## [prx](data-dictionary/prx.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Grants](data-dictionary/prx.md#prxgrants) | Permission for another person to use a patient's portal. | Yes |

## [pump](data-dictionary/pump.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Counter](data-dictionary/pump.md#pumpcounter) | The next reference number of the Smart infusion pumps module (one row). | No link |
| [Events](data-dictionary/pump.md#pumpevents) | A message from an infusion pump. | Yes |
| [Library](data-dictionary/pump.md#pumplibrary) | A medicine in the pump drug library with its rate limits. | No link |
| [Orders](data-dictionary/pump.md#pumporders) | An infusion order sent to a pump. | Yes |
| [Pumps](data-dictionary/pump.md#pumppumps) | An infusion pump. | No link |

## [quality](data-dictionary/quality.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Complaints](data-dictionary/quality.md#qualitycomplaints) | A complaint and how it was answered. | Yes |
| [Compliments](data-dictionary/quality.md#qualitycompliments) | A compliment from a patient or family. | No link |
| [CorrectiveActions](data-dictionary/quality.md#qualitycorrectiveactions) | An action to put a problem right. | No link |
| [Disclosures](data-dictionary/quality.md#qualitydisclosures) | Open disclosure: who was told, when, by whom, how, and the follow-up. | Yes |
| [Incidents](data-dictionary/quality.md#qualityincidents) | An incident or near miss, its investigation and result. | Yes |
| [IndicatorValues](data-dictionary/quality.md#qualityindicatorvalues) | Monthly figures for a manually entered indicator (e.g. patient satisfaction from an external survey). | No link |
| [Indicators](data-dictionary/quality.md#qualityindicators) | A quality indicator: definition, target and where its numbers come from (a built-in calculation or monthly manual entry). | No link |
| [Notifications](data-dictionary/quality.md#qualitynotifications) | An external notification the incident needs (or has had). | Yes |
| [Policies](data-dictionary/quality.md#qualitypolicies) | A policy or procedure document in the register. | No link |
| [PolicyAcknowledgements](data-dictionary/quality.md#qualitypolicyacknowledgements) | A staff member's confirmation that they read a version of a policy. | No link |
| [Risks](data-dictionary/quality.md#qualityrisks) | A risk on the risk register. | No link |
| [Sequences](data-dictionary/quality.md#qualitysequences) | Running numbers per register and year (INC-2026-0001 …). | No link |
| [Settings](data-dictionary/quality.md#qualitysettings) | Settings and next numbers for quality (one row). | No link |

## [rcm](data-dictionary/rcm.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Batches](data-dictionary/rcm.md#rcmbatches) | A file of claims sent to a payer. | No link |
| [Charges](data-dictionary/rcm.md#rcmcharges) | A charge captured for a patient, ready to claim. | Yes |
| [Claims](data-dictionary/rcm.md#rcmclaims) | A claim to a payer in the revenue cycle. | Yes |
| [Fees](data-dictionary/rcm.md#rcmfees) | The price of a service for a payer. | No link |
| [Payers](data-dictionary/rcm.md#rcmpayers) | An organisation that pays claims, with its rules. | No link |
| [Settings](data-dictionary/rcm.md#rcmsettings) | Settings and next numbers for the revenue cycle (one row). | No link |

## [rdat](data-dictionary/rdat.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Monitors](data-dictionary/rdat.md#rdatmonitors) | A sponsor's monitor (a BrightPAS user) allowed to see one study's participants, visits and adverse events until a date. | No link |
| [Projects](data-dictionary/rdat.md#rdatprojects) | An analysis project in the trusted research environment: counts only, small numbers hidden, nothing patient-level leaves. | No link |

## [rec](data-dictionary/rec.md)

| Table | What it holds | Patient information |
|---|---|---|
| [CoverSheets](data-dictionary/rec.md#reccoversheets) | A printed cover sheet: put on top of the paper before scanning; its code files the scan. | Yes |
| [Downtimes](data-dictionary/rec.md#recdowntimes) | A period when BrightPAS was not available and paper was used. | No link |
| [RecoveryItems](data-dictionary/rec.md#recrecoveryitems) | Something done on paper during downtime that must be entered into BrightPAS afterwards. | Yes |
| [Reviews](data-dictionary/rec.md#recreviews) | One patient's retention review: when the record may go, and what was decided. | Yes |
| [Rules](data-dictionary/rec.md#recrules) | How long a kind of record must be kept. | No link |
| [ScanItems](data-dictionary/rec.md#recscanitems) | A scanned file waiting in the inbox (from upload or the scan folder), until filed to a patient or rejected. | Yes |
| [Settings](data-dictionary/rec.md#recsettings) | Settings and next numbers for records (one row). | No link |

## [referrals](data-dictionary/referrals.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Referrals](data-dictionary/referrals.md#referralsreferrals) | A referral letter received from a GP, specialist, funder or the patient. | Yes |
| [Settings](data-dictionary/referrals.md#referralssettings) | Target times for each priority (days from the decision to treat). Health NZ's elective target is 4 months for routine work. | No link |
| [Waitlist](data-dictionary/referrals.md#referralswaitlist) | A patient waiting for a procedure: created when a referral is accepted, or added directly by the specialist's team. | Yes |

## [reg](data-dictionary/reg.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Submissions](data-dictionary/reg.md#regsubmissions) | A case reported to a clinical registry. | Yes |

## [reh](data-dictionary/reh.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Counter](data-dictionary/reh.md#rehcounter) | Single row with the next episode number (RH00001). | No link |
| [Episodes](data-dictionary/reh.md#rehepisodes) | One period of rehabilitation. A patient has at most one active episode. | Yes |
| [GoalScores](data-dictionary/reh.md#rehgoalscores) | Every score given to a goal, kept as history. | Yes |
| [Goals](data-dictionary/reh.md#rehgoals) | A goal in an episode. Current and ScoredOn repeat the newest GoalScore, so lists need no extra query. | Yes |
| [Measures](data-dictionary/reh.md#rehmeasures) | One outcome measure value. Allowed ranges and units are in RehabService.Range. | Yes |
| [Meetings](data-dictionary/reh.md#rehmeetings) | A team or family meeting and what was decided. | Yes |
| [Sessions](data-dictionary/reh.md#rehsessions) | One therapy session, or the reason it did not happen (Minutes is then 0). | Yes |
| [Settings](data-dictionary/reh.md#rehsettings) | Settings as key and value. Not used yet; kept so a first setting needs no migration. | No link |

## [reminders](data-dictionary/reminders.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Messages](data-dictionary/reminders.md#remindersmessages) | An SMS or email to a patient or staff member. | Yes |
| [OptOuts](data-dictionary/reminders.md#remindersoptouts) | An address (mobile number or email) that must not be messaged (UEMA 2007 unsubscribe). | No link |
| [Preferences](data-dictionary/reminders.md#reminderspreferences) | Per-patient communication preferences. No row means: SMS and email allowed, English. | Yes |
| [Replies](data-dictionary/reminders.md#remindersreplies) | A reply received from a patient. | Yes |
| [Settings](data-dictionary/reminders.md#reminderssettings) | Single settings row (Id 1). Secrets are stored encrypted with ISecretProtector and never returned to the browser. | No link |
| [Templates](data-dictionary/reminders.md#reminderstemplates) | The wording of a kind of message. | No link |

## [ren](data-dictionary/ren.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Patients](data-dictionary/ren.md#renpatients) | A patient on dialysis. | Yes |
| [Sessions](data-dictionary/ren.md#rensessions) | One dialysis session. | Yes |

## [research](data-dictionary/research.md)

| Table | What it holds | Patient information |
|---|---|---|
| [ExtractColumns](data-dictionary/research.md#researchextractcolumns) | One column of a de-identified extract and how it was changed. | No link |
| [Extracts](data-dictionary/research.md#researchextracts) | An extract request: what, why, for whom, at which level; approved by the Privacy Officer when patient-level. | No link |
| [Settings](data-dictionary/research.md#researchsettings) | Settings for de-identified extracts (one row). | No link |
| [StudyCodes](data-dictionary/research.md#researchstudycodes) | Pseudonym linking key (spec 7.21.1): study code ↔ patient, readable only by the Privacy Officer. | Yes |

## [ret](data-dictionary/ret.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Returns](data-dictionary/ret.md#retreturns) | A return prepared for a government agency. | No link |

## [rfin](data-dictionary/rfin.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Budget](data-dictionary/rfin.md#rfinbudget) | One line of a study's budget. | No link |
| [Counter](data-dictionary/rfin.md#rfincounter) | The next reference number of the Research finance module (one row). | No link |
| [InvoiceLines](data-dictionary/rfin.md#rfininvoicelines) | One line on an invoice to a study sponsor. | No link |
| [Invoices](data-dictionary/rfin.md#rfininvoices) | An invoice to a study sponsor. | No link |

## [ris](data-dictionary/ris.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Exams](data-dictionary/ris.md#risexams) | An examination radiology offers. | No link |
| [Orders](data-dictionary/ris.md#risorders) | A radiology order from request to report. | Yes |
| [Rooms](data-dictionary/ris.md#risrooms) | A radiology room. | No link |
| [Settings](data-dictionary/ris.md#rissettings) | Settings and next number for radiology (one row). | No link |

## [roster](data-dictionary/roster.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Leave](data-dictionary/roster.md#rosterleave) | Leave taken by a staff member. | No link |
| [Roles](data-dictionary/roster.md#rosterroles) | 0.40.0: the job someone does on a shift (Scrub Nurse, Circulating Nurse, Recovery Nurse…). Admin-editable; seeded with common roles. A roster role never grants access – what a person can see comes only from their account's permissions. | No link |
| [Shifts](data-dictionary/roster.md#rostershifts) | A shift, or an all-day entry (e.g. office day, study day). Tentative shifts are shown striped. | No link |
| [Staff](data-dictionary/roster.md#rosterstaff) | A staff member who can be put on the roster. | No link |
| [Swaps](data-dictionary/roster.md#rosterswaps) | A shift swap or give-away: requested by the rostered person, accepted by a colleague, approved by the roster manager. | No link |
| [Templates](data-dictionary/roster.md#rostertemplates) | A shift that repeats. | No link |

## [rpt](data-dictionary/rpt.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Reports](data-dictionary/rpt.md#rptreports) | A report built by a user. | No link |
| [Runs](data-dictionary/rpt.md#rptruns) | One run of a report, kept for audit. | No link |

## [rr](data-dictionary/rr.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Counter](data-dictionary/rr.md#rrcounter) | The next reference number of the Third-party record requests module (one row). | No link |
| [Items](data-dictionary/rr.md#rritems) | A document chosen for release, with pages withheld and why. | Yes |
| [Requests](data-dictionary/rr.md#rrrequests) | A request from a third party for a patient's records. | Yes |

## [rx](data-dictionary/rx.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Items](data-dictionary/rx.md#rxitems) | One medicine on a prescription. | Yes |
| [Orders](data-dictionary/rx.md#rxorders) | A medicine order on the episode's medicine chart. | Yes |
| [Prescribers](data-dictionary/rx.md#rxprescribers) | Someone who may prescribe: linked to a BrightPAS user, with their HPI person id (CPN) and council registration. | No link |
| [Prescriptions](data-dictionary/rx.md#rxprescriptions) | A prescription to take away (discharge medicines), printed with its NZePS barcode and optionally sent to NZePS. | Yes |
| [Scans](data-dictionary/rx.md#rxscans) | One barcode check when a medicine was about to be charted, kept with what was scanned and what was found. | Yes |
| [Settings](data-dictionary/rx.md#rxsettings) | Settings for prescribing and barcode checks (one row). | No link |

## [sapp](data-dictionary/sapp.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Conversations](data-dictionary/sapp.md#sappconversations) | A message thread between staff. | Yes |
| [Members](data-dictionary/sapp.md#sappmembers) | A person in a staff conversation. | Yes |
| [Messages](data-dictionary/sapp.md#sappmessages) | One message in a staff conversation. | Yes |
| [OnCall](data-dictionary/sapp.md#sapponcall) | Who is on call for a team on a date (with a backup for escalation). | No link |
| [Pages](data-dictionary/sapp.md#sapppages) | A page sent to a person or on-call team. | Yes |

## [sbk](data-dictionary/sbk.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Bookings](data-dictionary/sbk.md#sbkbookings) | An appointment a patient or rooms booked online. | Yes |
| [Offers](data-dictionary/sbk.md#sbkoffers) | An offer of a free time to a patient on the short-notice list. | Yes |
| [OnlineClinics](data-dictionary/sbk.md#sbkonlineclinics) | A clinic opened for online booking. | No link |
| [Settings](data-dictionary/sbk.md#sbksettings) | Settings for online booking (one row). | No link |
| [ShortNotice](data-dictionary/sbk.md#sbkshortnotice) | A patient who can come at short notice. | Yes |

## [scribe](data-dictionary/scribe.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Consents](data-dictionary/scribe.md#scribeconsents) | Patient consent to AI recording: per session or a standing preference (withdrawable). Names the product. | Yes |
| [DictionaryTerms](data-dictionary/scribe.md#scribedictionaryterms) | TDS custom dictionary: names, medicines, procedures, places and te reo Māori kupu, with what the speech engine tends to hear instead. | No link |
| [DraftSentences](data-dictionary/scribe.md#scribedraftsentences) | A drafted sentence and the transcript segments it came from (review screen links each sentence to its source). | Yes |
| [Sessions](data-dictionary/scribe.md#scribesessions) | A recorded consultation, its transcript and the drafted note. | Yes |
| [Settings](data-dictionary/scribe.md#scribesettings) | Settings for the scribe (one row). | No link |
| [Templates](data-dictionary/scribe.md#scribetemplates) | The sections of a drafted note. | No link |
| [TranscriptSegments](data-dictionary/scribe.md#scribetranscriptsegments) | One piece of speech in a transcript. | Yes |

## [sg](data-dictionary/sg.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Checks](data-dictionary/sg.md#sgchecks) | A check on a patient in restraint or seclusion. | Yes |
| [Counter](data-dictionary/sg.md#sgcounter) | The next reference number of the Safeguarding module (one row). | No link |
| [Restraints](data-dictionary/sg.md#sgrestraints) | A use of restraint or seclusion. | Yes |
| [Screenings](data-dictionary/sg.md#sgscreenings) | A family violence or child protection screen. Notes are encrypted. | Yes |
| [Settings](data-dictionary/sg.md#sgsettings) | One setting of the Safeguarding module: a name and its value. | No link |

## [sh](data-dictionary/sh.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Counter](data-dictionary/sh.md#shcounter) | The next reference number of the Staff health module (one row). | No link |
| [ExposureFollowUps](data-dictionary/sh.md#shexposurefollowups) | A blood test or other step after an exposure. | Yes |
| [Exposures](data-dictionary/sh.md#shexposures) | A needlestick or other exposure of a staff member. | Yes |
| [FitTests](data-dictionary/sh.md#shfittests) | A mask fit test of a staff member. | No link |
| [Vaccinations](data-dictionary/sh.md#shvaccinations) | A vaccination, immunity or refusal of a staff member. | No link |

## [std](data-dictionary/std.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Approvals](data-dictionary/std.md#stdapprovals) | An ethics or other approval of a study. | No link |
| [ContactPreferences](data-dictionary/std.md#stdcontactpreferences) | A patient's answer to "Are you happy to be contacted about research?" – a "No" keeps them out of every eligible-patient search. | Yes |
| [Counter](data-dictionary/std.md#stdcounter) | The next reference number of the Research studies module (one row). | No link |
| [Participants](data-dictionary/std.md#stdparticipants) | A patient taking part in a study. | Yes |
| [Publications](data-dictionary/std.md#stdpublications) | A publication from a study. | No link |
| [Settings](data-dictionary/std.md#stdsettings) | One setting of the Research studies module: a name and its value. | No link |
| [Studies](data-dictionary/std.md#stdstudies) | A research study in the register. | No link |

## [stv](data-dictionary/stv.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Schedule](data-dictionary/stv.md#stvschedule) | One visit in a study's protocol schedule: day N after enrolment, with a window either side. | No link |
| [ScheduleItems](data-dictionary/stv.md#stvscheduleitems) | One thing done at a study visit and who pays. | No link |
| [VisitItems](data-dictionary/stv.md#stvvisititems) | The tests and procedures of a visit, copied from the schedule so later protocol changes don't rewrite history. | Yes |
| [Visits](data-dictionary/stv.md#stvvisits) | A participant's visit under the study schedule. | Yes |

## [svc](data-dictionary/svc.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Diets](data-dictionary/svc.md#svcdiets) | A patient's diet order (current until ended). | Yes |
| [Handovers](data-dictionary/svc.md#svchandovers) | An ambulance crew handing a patient over (ISBAR), with the time from arrival to handover. | Yes |
| [Items](data-dictionary/svc.md#svcitems) | An item supplied to wards. | No link |
| [Jobs](data-dictionary/svc.md#svcjobs) | A porter or cleaning job. | Yes |
| [Pars](data-dictionary/svc.md#svcpars) | How many of an item a store should hold (par) and how many it held at the last count. | No link |
| [RequisitionLines](data-dictionary/svc.md#svcrequisitionlines) | One item on a supply requisition. | No link |
| [Requisitions](data-dictionary/svc.md#svcrequisitions) | A ward's request for supplies. | No link |
| [Settings](data-dictionary/svc.md#svcsettings) | Settings and last numbers for support services (one row). | No link |
| [Stores](data-dictionary/svc.md#svcstores) | A store: the central store or a ward's imprest cupboard. | No link |
| [Transports](data-dictionary/svc.md#svctransports) | A patient transport booking. | Yes |

## [term](data-dictionary/term.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Concepts](data-dictionary/term.md#termconcepts) | A code in a code system. | No link |
| [Maps](data-dictionary/term.md#termmaps) | A map from a code in one system to a code in another. | No link |
| [Members](data-dictionary/term.md#termmembers) | A code that belongs to a value set. | No link |
| [Systems](data-dictionary/term.md#termsystems) | A code system such as SNOMED CT or LOINC. | No link |
| [ValueSets](data-dictionary/term.md#termvaluesets) | A named list of codes for one purpose. | No link |

## [theatre](data-dictionary/theatre.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Appointments](data-dictionary/theatre.md#theatreappointments) | A clinic appointment that is not a theatre case: consultation, follow-up, phone call or pre-admission visit. | Yes |
| [BookingChecks](data-dictionary/theatre.md#theatrebookingchecks) | A completed pre-booking check for a booking (normalised from the old comma-separated list, 0.10.1). | Yes |
| [Bookings](data-dictionary/theatre.md#theatrebookings) | A patient's place on a theatre list. | Yes |
| [Sessions](data-dictionary/theatre.md#theatresessions) | A theatre list: one theatre or procedure room, one date, a time window and the lead clinician. | No link |
| [Templates](data-dictionary/theatre.md#theatretemplates) | A recurring theatre list, e.g. "Dr Hall, Theatre 1, Tuesday 08:00–12:30, every week". Lists are generated from templates for a date range. | No link |

## [tmed](data-dictionary/tmed.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Excursions](data-dictionary/tmed.md#tmedexcursions) | A time when trial medicines were stored outside their temperature range. | No link |
| [Kits](data-dictionary/tmed.md#tmedkits) | A numbered kit of trial medicine. | Yes |
| [Unblindings](data-dictionary/tmed.md#tmedunblindings) | An emergency unblinding: who learned the treatment and why. | Yes |

## [triage](data-dictionary/triage.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Assessments](data-dictionary/triage.md#triageassessments) | One triage of a patient for a planned procedure. Each re-triage is a new row; the earlier one is superseded. | Yes |
| [Findings](data-dictionary/triage.md#triagefindings) | One rule that matched in a triage assessment. | Yes |
| [MedicineRules](data-dictionary/triage.md#triagemedicinerules) | A medicine prompt: when the patient's medicines mention one of the words, show the hold/stop instruction. | No link |
| [Reviews](data-dictionary/triage.md#triagereviews) | An anaesthetist review (video, phone or in person) booked from a triage assessment (0.36.0). | Yes |
| [RuleSets](data-dictionary/triage.md#triagerulesets) | A versioned set of suitability rules and medicine prompts. Only an approved set is used for real patients. | No link |
| [Settings](data-dictionary/triage.md#triagesettings) | Module settings (single row). | No link |
| [SuitabilityRules](data-dictionary/triage.md#triagesuitabilityrules) | A rule that decides whether a patient suits day surgery. | No link |

## [tsaf](data-dictionary/tsaf.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Counter](data-dictionary/tsaf.md#tsafcounter) | The next reference number of the Trial adverse events module (one row). | No link |
| [Events](data-dictionary/tsaf.md#tsafevents) | An adverse event in a clinical trial, with its reporting deadlines. | Yes |
| [Reports](data-dictionary/tsaf.md#tsafreports) | A report of an adverse event to the sponsor or a regulator. | Yes |

## [tu](data-dictionary/tu.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Delays](data-dictionary/tu.md#tudelays) | A delay in theatre and its reason. | No link |
| [Settings](data-dictionary/tu.md#tusettings) | One setting of the Theatre utilisation module: a name and its value. | No link |

## [vis](data-dictionary/vis.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Rules](data-dictionary/vis.md#visrules) | Visiting hours and limits for a ward. | No link |
| [Visits](data-dictionary/vis.md#visvisits) | A visitor signed in to see a patient. | Yes |

## [wa](data-dictionary/wa.md)

| Table | What it holds | Patient information |
|---|---|---|
| [Actions](data-dictionary/wa.md#waactions) | Something to fix after a ward audit. | No link |
| [Counter](data-dictionary/wa.md#wacounter) | The next reference number of the Ward audits module (one row). | No link |
| [HandHygiene](data-dictionary/wa.md#wahandhygiene) | One hand hygiene moment seen in an audit. | No link |
| [Responses](data-dictionary/wa.md#waresponses) | One answer in a ward audit. | No link |
| [Runs](data-dictionary/wa.md#waruns) | One ward audit done with a template. | No link |

## [xchg](data-dictionary/xchg.md)

| Table | What it holds | Patient information |
|---|---|---|
| [OptOuts](data-dictionary/xchg.md#xchgoptouts) | A patient who does not want their record shared with other providers. | Yes |
| [Received](data-dictionary/xchg.md#xchgreceived) | A record received from another provider. | Yes |
| [Settings](data-dictionary/xchg.md#xchgsettings) | One row (Id 1). Off by default: shares are made as files to download until an endpoint is set and switched on. | No link |
| [Shares](data-dictionary/xchg.md#xchgshares) | A record shared with another provider. | Yes |

