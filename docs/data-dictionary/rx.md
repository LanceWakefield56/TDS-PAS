# Schema `rx`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## rx.Items

One medicine on a prescription.

Patient information: **Yes**. Class `PrescriptionItem` in [RxModel.cs](../../src/Modules/BrightPAS.Modules.Prescribing/RxModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PrescriptionId | uniqueidentifier | No link | Link to rx.Prescriptions. |
| MedicineId | uniqueidentifier | Yes | Link to meds.Medicines. |
| Medicine | nvarchar(150) | No link | Medicine name. |
| NzmtId | nvarchar(20) | Yes | NZMT medicine id. |
| Directions | nvarchar(500) | No link | Directions as the patient reads them ("Take 1 or 2 tablets every 4 to 6 hours when needed for pain. Max 8 in 24 hours."). |
| Quantity | decimal(9,2) | No link | How many. |
| Unit | nvarchar(30) | No link | Unit of measure. |
| Repeats | int | No link | Number of repeats. |
| Controlled | bit | No link | A controlled drug – needs the prescriber's own signature on the printed copy. |

- Index: MedicineId
- Index: PrescriptionId

**Rules and history.** Medicines on a prescription. Id, PrescriptionId → Prescriptions, MedicineId → meds.Medicines, Medicine, NzmtId, Directions, Quantity, Unit, Repeats, Controlled

## rx.Orders

A medicine order on the episode's medicine chart.

Patient information: **Yes**. Class `MedOrder` in [RxModel.cs](../../src/Modules/BrightPAS.Modules.Prescribing/RxModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| MedicineId | uniqueidentifier | Yes | Link to meds.Medicines. |
| Medicine | nvarchar(150) | No link | Medicine name. |
| Dose | nvarchar(60) | No link | Dose as written, with its unit. |
| Route | nvarchar(30) | No link | How the medicine is given, for example oral or IV. |
| Kind | nvarchar(20) | No link | Once/Regular/AsNeeded. Values: Once, Regular, AsNeeded. |
| Frequency | nvarchar(100) | Yes | For regular and as-needed orders, e.g. "6-hourly", "every 4 h, max 4 doses in 24 h". |
| Indication | nvarchar(150) | Yes | Why it was requested or given. |
| Notes | nvarchar(300) | Yes | Free-text notes. |
| Status | nvarchar(20) | No link | Active/Given/Stopped. Values: Active, Given, Stopped. |
| PrescribedAt | datetimeoffset | No link | When it was prescribed. |
| PrescribedBy | nvarchar(100) | No link | User who prescribed it. |
| StoppedAt | datetimeoffset | Yes | When it was stopped. |
| StoppedBy | nvarchar(100) | Yes | User who stopped it. |
| StopReason | nvarchar(300) | Yes | Why it was stopped. |
| TimesGiven | int | No link | How many times it was given. |
| LastGivenAt | datetimeoffset | Yes | When it was last given. |

- Index: EpisodeId
- Index: MedicineId
- Index: PatientId

**Rules and history.** Medicine orders on the episode's chart. Id, PatientId → patients.Patients, EpisodeId → emr.Episodes, MedicineId → meds.Medicines, Medicine, Dose, Route, Kind (Once/Regular/AsNeeded), Frequency, Indication, Notes, Status (Active/Given/Stopped), PrescribedAt/By, StoppedAt/By, StopReason, TimesGiven, LastGivenAt

## rx.Prescribers

Someone who may prescribe: linked to a BrightPAS user, with their HPI person id (CPN) and council registration.

Patient information: **No link**. Class `Prescriber` in [RxModel.cs](../../src/Modules/BrightPAS.Modules.Prescribing/RxModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| UserName | nvarchar(100) | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| HpiCpn | nvarchar(10) | No link | HPI common person number, e.g. 12ABCD. |
| Registration | nvarchar(20) | Yes | Medical Council / Nursing Council registration number. |
| Scope | nvarchar(40) | No link | Medical practitioner, Nurse practitioner, Dentist, Designated prescriber. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: UserName

**Rules and history.** Who may prescribe. Id, UserName (unique), Name, HpiCpn, Registration, Scope, IsActive

## rx.Prescriptions

A prescription to take away (discharge medicines), printed with its NZePS barcode and optionally sent to NZePS.

Patient information: **Yes**. Class `Prescription` in [RxModel.cs](../../src/Modules/BrightPAS.Modules.Prescribing/RxModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | RX000001. |
| NzepsId | nvarchar(18) | No link | The 18-character NZePS prescription id (17 characters and an ISO 7064 Mod 37,2 check character), printed as the barcode. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| EpisodeId | uniqueidentifier | Yes | The episode of care this belongs to. → emr.Episodes. |
| PrescriberId | uniqueidentifier | No link | Link to rx.Prescribers. |
| Status | nvarchar(20) | No link | Draft/Signed/Sent/Failed/Cancelled. Values: Draft, Signed, Sent, Failed, Cancelled. |
| Note | nvarchar(300) | Yes | Free-text note. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| SignedAt | datetimeoffset | Yes | When it was signed. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| SendReference | nvarchar(100) | Yes | Reference from the prescription service. |
| SendError | nvarchar(500) | Yes | Error from the prescription service. |
| CancelledAt | datetimeoffset | Yes | When it was cancelled. |
| CancelledBy | nvarchar(100) | Yes | User who cancelled it. |
| CancelReason | nvarchar(300) | Yes | Why it was cancelled. |
| TimesPrinted | int | No link | How many times it was printed. |

- Index: EpisodeId
- Index: PatientId
- Index: PrescriberId
- Unique: Number
- Unique: NzepsId

**Rules and history.** Take-home prescriptions. Id, Number (unique, RX000001), NzepsId (unique, 18 characters), PatientId → patients.Patients, EpisodeId → emr.Episodes, PrescriberId → Prescribers, Status (Draft/Signed/Sent/Failed/Cancelled), Note, CreatedAt/By, SignedAt, SentAt, SendReference, SendError, CancelledAt/By, CancelReason, TimesPrinted

## rx.Scans

One barcode check when a medicine was about to be charted, kept with what was scanned and what was found.

Patient information: **Yes**. Class `BcmaScan` in [RxModel.cs](../../src/Modules/BrightPAS.Modules.Prescribing/RxModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| OrderId | uniqueidentifier | Yes | The medicine order. |
| MedicationId | uniqueidentifier | Yes | The emr.Medications row, once saved. |
| Medicine | nvarchar(150) | No link | Medicine name. |
| At | datetimeoffset | No link | When it happened. |
| User | nvarchar(100) | No link | User who scanned. |
| Mode | nvarchar(20) | No link | Advise or enforce at the time. Values: Off, Advise, Enforce. |
| PatientScanned | bit | No link | True when the wristband was scanned. |
| PatientMatched | bit | Yes | True when it was the right patient. |
| PackScanned | bit | No link | True when the pack was scanned. |
| Gtin | nvarchar(14) | Yes | Pack barcode number (GTIN). |
| Batch | nvarchar(20) | Yes | Batch number from the pack. |
| Expiry | date | Yes | Expiry date. |
| Serial | nvarchar(20) | Yes | Serial number. |
| PackMatched | bit | Yes | True when it was the right medicine. |
| Result | nvarchar(20) | No link | Clear/Warnings/Overridden/Stopped. Values: Clear, Warnings, Overridden, Stopped. |
| OverrideReason | nvarchar(500) | Yes | Why a warning was overridden. |
| Findings | nvarchar(2000) | No link | The findings, one per line ("Stop: …"). |

- Index: At
- Index: EpisodeId
- Index: MedicationId
- Index: PatientId

**Rules and history.** One barcode check when a medicine was about to be charted. Id, PatientId, EpisodeId, OrderId → Orders, MedicationId → emr.Medications, Medicine, At, User, Mode, PatientScanned, PatientMatched, PackScanned, Gtin, Batch, Expiry, Serial, PackMatched, Result (Clear/Warnings/Overridden/Stopped), OverrideReason, Findings

## rx.Settings

Settings for prescribing and barcode checks (one row).

Patient information: **No link**. Class `RxSettings` in [RxModel.cs](../../src/Modules/BrightPAS.Modules.Prescribing/RxModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| BcmaMode | nvarchar(20) | No link | Barcode checks off, advise or enforce. Values: Off, Advise, Enforce. |
| WarnWithoutOrder | bit | No link | Warn when a medicine is given without a current order on the chart (anaesthetists' theatre drugs are usually not ordered first). |
| Provider | nvarchar(20) | No link | Which prescription service; see the values. Values: Off, Simulator, Nzeps. |
| NzepsUrl | nvarchar(200) | Yes | Web address of the NZ ePrescription Service. |
| NzepsClientId | nvarchar(100) | Yes | Client id issued by Health NZ. |
| NzepsKeyProtected | nvarchar(1000) | Yes | Key, encrypted. |
| FacilityHpi | nvarchar(20) | Yes | HPI facility id of TDS (Fxxxxx-C), printed and sent with every prescription. |
| ExportFolder | nvarchar(260) | Yes | Optional folder for a FHIR copy of each signed prescription (the fallback when NZePS is not connected). |
| NextNumber | int | No link | The next reference number to hand out. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** Barcode check mode (Off/Advise/Enforce), warn without order, prescription sending (Off/Simulator/Nzeps), NZePS address/client id/key (protected), HPI facility id, copy folder, next prescription number. Id = 1
