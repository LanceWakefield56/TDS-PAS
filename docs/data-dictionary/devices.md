# Schema `devices`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## devices.AdtSends

An ADT message sent to SaferSleep for an episode (A01 admit, A08 update, A03 discharge).

Patient information: **Yes**. Class `AdtSend` in [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| Event | nvarchar(3) | No link | A01, A08, A03. |
| At | datetimeoffset | No link | When it happened. |
| By | nvarchar(100) | No link | User who did it. |
| MessageId | uniqueidentifier | Yes | The message in the messaging engine. |
| Error | nvarchar(300) | Yes | Error message, if it failed. |

- Index: EpisodeId, Event
- Index: MessageId

**Rules and history.** **devices.AdtSends**: EpisodeId, Event (A01, A08, A03), At, By, MessageId, Error.

## devices.AnaestheticDrugs

A drug on an anaesthetic record received from SaferSleep.

Patient information: **Yes**. Class `AnaestheticDrug` in [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RecordId | uniqueidentifier | No link | Link to devices.AnaestheticRecords. |
| At | datetimeoffset | No link | When it happened. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Dose | decimal(10,3) | Yes | Dose as written, with its unit. |
| Unit | nvarchar(20) | Yes | Unit of measure. |
| Route | nvarchar(30) | Yes | How the medicine is given, for example oral or IV. |
| Rate | nvarchar(60) | Yes | Infusion rate text (e.g. "6 mg/kg/h") when it is an infusion. |
| Code | nvarchar(60) | Yes | Drug barcode / code SaferSleep scanned (e.g. NZMT or its own label code). |

- Index: RecordId, At

**Rules and history.** **devices.AnaestheticDrugs** (RecordId): At, Name, Dose, Unit, Route, Rate (infusions), Code. **devices.AnaestheticEvents** (RecordId): At, Text. **devices.AnaestheticVitals** (RecordId): At, Code, Value, Unit.

## devices.AnaestheticEvents

A timed event on an anaesthetic record.

Patient information: **Yes**. Class `AnaestheticEvent` in [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RecordId | uniqueidentifier | No link | Link to devices.AnaestheticRecords. |
| At | datetimeoffset | No link | When it happened. |
| Text | nvarchar(300) | No link | The wording. |

- Index: RecordId, At

**Rules and history.** **devices.AnaestheticDrugs** (RecordId): At, Name, Dose, Unit, Route, Rate (infusions), Code. **devices.AnaestheticEvents** (RecordId): At, Text. **devices.AnaestheticVitals** (RecordId): At, Code, Value, Unit.

## devices.AnaestheticRecords

An anaesthetic record received from SaferSleep. A correction supersedes the earlier version.

Patient information: **Yes**. Class `AnaestheticRecord` in [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EpisodeId | uniqueidentifier | Yes | The episode of care this belongs to. → emr.Episodes. |
| PatientId | uniqueidentifier | Yes | Null = unmatched. → patients.Patients. |
| CaseNumber | nvarchar(64) | No link | SaferSleep's case number (OBR-3) – the same across corrections. |
| ControlId | nvarchar(64) | No link | Unique – duplicate detection. |
| IsCorrection | bit | No link | True when it replaces an earlier version. |
| SupersededById | uniqueidentifier | Yes | Self. → devices.AnaestheticRecords. |
| Nhi | nvarchar(10) | Yes | As sent. |
| Anaesthetist | nvarchar(100) | Yes | Anaesthetist name as sent. |
| StartAt | datetimeoffset | Yes | Start of the anaesthetic. |
| EndAt | datetimeoffset | Yes | End of the anaesthetic. |
| Asa | nvarchar(10) | Yes | ASA physical status class. |
| Technique | nvarchar(100) | Yes | Anaesthetic technique. |
| Airway | nvarchar(100) | Yes | How the airway was managed. |
| Comments | nvarchar(2000) | Yes | Comments from the anaesthetist. |
| DocumentId | uniqueidentifier | Yes | Link to patients.Documents. |
| NoteId | uniqueidentifier | Yes | Link to emr.Notes. |
| MessageId | uniqueidentifier | Yes | Messaging store. |
| ReceivedAt | datetimeoffset | No link | When BrightPAS received it. |

- Index: CaseNumber
- Index: DocumentId
- Index: EpisodeId
- Index: MessageId
- Index: NoteId
- Index: PatientId
- Index: SupersededById
- Unique: ControlId

**Rules and history.** **devices.AnaestheticRecords**: EpisodeId and PatientId (null = unmatched), CaseNumber (SaferSleep's, same across corrections), ControlId (unique – duplicate detection), IsCorrection, SupersededById (self), Nhi (as sent), Anaesthetist, StartAt, EndAt, Asa, Technique, Airway, Comments, DocumentId, NoteId, MessageId (messaging store), ReceivedAt.

## devices.AnaestheticVitals

A set of vital signs on an anaesthetic record.

Patient information: **Yes**. Class `AnaestheticVital` in [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RecordId | uniqueidentifier | No link | Link to devices.AnaestheticRecords. |
| At | datetimeoffset | No link | When it happened. |
| Code | nvarchar(12) | No link | Short code that identifies the row to users. |
| Value | decimal(9,2) | No link | The value. |
| Unit | nvarchar(20) | Yes | Unit of measure. |

- Index: RecordId, At

**Rules and history.** **devices.AnaestheticDrugs** (RecordId): At, Name, Dose, Unit, Route, Rate (infusions), Code. **devices.AnaestheticEvents** (RecordId): At, Text. **devices.AnaestheticVitals** (RecordId): At, Code, Value, Unit.

## devices.Associations

A patient connected to a monitor for an episode. Only one open connection per monitor.

Patient information: **Yes**. Class `Association` in [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| MonitorId | uniqueidentifier | No link | Link to devices.Monitors. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| StartedAt | datetimeoffset | No link | When it started. |
| StartedBy | nvarchar(100) | No link | User who started it. |
| Method | nvarchar(20) | No link | "Manual" (nurse confirmed the monitor and patient) or "Monitor NHI". |
| EndedAt | datetimeoffset | Yes | When it ended. |
| EndedBy | nvarchar(100) | Yes | User who ended it. |

- Index: EpisodeId, StartedAt
- Index: MonitorId, StartedAt
- Index: PatientId
- Unique: EpisodeId (only rows where [EndedAt] IS NULL)
- Unique: MonitorId (only rows where [EndedAt] IS NULL)

**Rules and history.** **devices.Associations** (a patient connected to a monitor): MonitorId, EpisodeId, PatientId, StartedAt/By, Method (Manual, Monitor NHI), EndedAt/By. Unique filtered indexes UX_Associations_OpenMonitor and UX_Associations_OpenEpisode (WHERE EndedAt IS NULL): one open connection per monitor and per episode.

## devices.Captures

A set of monitor values offered to the observation chart. A nurse validates (it becomes an eMR observation) or rejects it (artefact).

Patient information: **Yes**. Class `Capture` in [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| AssociationId | uniqueidentifier | No link | Link to devices.Associations. |
| EpisodeId | uniqueidentifier | No link | The episode of care this belongs to. → emr.Episodes. |
| MonitorId | uniqueidentifier | No link | Link to devices.Monitors. |
| At | datetimeoffset | No link | When it happened. |
| HeartRate | int | Yes | Heart rate per minute. |
| SpO2 | int | Yes | Oxygen saturation in %. |
| SystolicBp | int | Yes | Systolic blood pressure in mmHg. |
| DiastolicBp | int | Yes | Diastolic blood pressure in mmHg. |
| MeanBp | int | Yes | Mean blood pressure in mmHg. |
| RespiratoryRate | int | Yes | Breaths per minute. |
| TemperatureC | decimal(4,1) | Yes | Temperature in °C. |
| EtCo2 | decimal(5,1) | Yes | End-tidal CO2 in mmHg (kPa converted). |
| Status | nvarchar(12) | No link | Pending, Validated, Rejected. Values: Pending, Validated, Rejected. |
| ObservationId | uniqueidentifier | Yes | The eMR observation created on validation. → emr.Observations. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |
| DecidedAt | datetimeoffset | Yes | When it was decided. |
| RejectReason | nvarchar(200) | Yes | Why the reading was not charted. |

- Index: AssociationId, At
- Index: EpisodeId, At
- Index: MonitorId
- Index: ObservationId

**Rules and history.** **devices.Captures** (a reading offered to the chart): AssociationId, EpisodeId, MonitorId, At, HeartRate, SpO2, SystolicBp, DiastolicBp, MeanBp, RespiratoryRate, TemperatureC, EtCo2 (mmHg), Status (Pending, Validated, Rejected), ObservationId (the eMR observation created on validation), DecidedBy/At, RejectReason.

## devices.Monitors

A bedside monitor connected through the gateway. The equipment register (assets) holds make, model, location and maintenance.

Patient information: **No link**. Class `Monitor` in [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| EquipmentId | uniqueidentifier | No link | Unique. → assets.Equipment. |
| Code | nvarchar(60) | No link | What the gateway calls this monitor: the bed label (PV1-3, e.g. "PACU/BAY1") or the equipment id it sends (OBX-18, e.g. "MON-02"). |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| LastSeenAt | datetimeoffset | Yes | When the monitor last sent anything. |
| LastNhi | nvarchar(10) | Yes | The NHI the monitor last sent (if the patient was admitted on the monitor). |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Unique: Code
- Unique: EquipmentId

**Rules and history.** **devices.Monitors**: EquipmentId (unique), Code (unique – the gateway's bed label or equipment id, upper case, "/" separated), IsActive, LastSeenAt, LastNhi (the NHI the monitor last sent), CreatedAt/By.

## devices.Readings

One measurement from a monitor (downsampled). Code is BrightPAS's short name: HR, PR, SpO2, NIBP-S/D/M, ART-S/D/M, RR, Temp, EtCO2.

Patient information: **Yes**. Class `Reading` in [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | bigint | No link | Primary key. |
| MonitorId | uniqueidentifier | No link | Link to devices.Monitors. |
| AssociationId | uniqueidentifier | Yes | Null = no patient connected; deleted after UnassociatedKeepHours. → devices.Associations. |
| At | datetimeoffset | No link | When it happened. |
| Code | nvarchar(12) | No link | HR, PR, SpO2, NIBP-S/D/M, ART-S/D/M, RR, Temp, EtCO2. |
| Value | decimal(9,2) | No link | The value. |
| Unit | nvarchar(20) | Yes | Unit of measure. |

- Index: AssociationId, At
- Index: MonitorId, At

**Rules and history.** **devices.Readings** (bigint identity; downsampled monitor values): MonitorId, AssociationId (null = no patient connected; deleted after UnassociatedKeepHours), At, Code (HR, PR, SpO2, NIBP-S/D/M, ART-S/D/M, RR, Temp, EtCO2), Value, Unit.

## devices.Settings

Settings for bedside monitors and SaferSleep (one row).

Patient information: **No link**. Class `DeviceSettings` in [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| TheatreChartMinutes | int | No link | How often a monitor reading is offered to the chart, by where the patient is. |
| RecoveryChartMinutes | int | No link | Minutes between charted readings in recovery. |
| WardChartMinutes | int | No link | Minutes between charted readings on the ward. |
| StoreEverySeconds | int | No link | Raw readings are kept at most this often per measurement (the gateway may send every few seconds). |
| OfflineAfterSeconds | int | No link | A monitor that has sent nothing for this long shows as offline. |
| UnassociatedKeepHours | int | No link | Readings from a monitor with no patient connected are deleted after this many hours. |
| KeepMonitorMessagesHours | int | No link | Monitor HL7 messages in the messaging store are deleted after this many hours (the readings are kept; failed messages are kept 7 days). |
| AutoConnectByNhi | bit | No link | Connect the patient automatically when the monitor sends their NHI (admitted on the monitor / gateway). |
| SaferSleepEnabled | bit | No link | True when the SaferSleep link is on. |
| SaferSleepOutCode | nvarchar(40) | No link | Messaging engine outbound interface code for ADT to SaferSleep. |
| SaferSleepApplication | nvarchar(40) | No link | Application name used in messages to SaferSleep. |
| SaferSleepFacility | nvarchar(40) | No link | Facility name used in messages to SaferSleep. |
| SendOn | nvarchar(20) | No link | Admission, InTheatre. Values: Admission, InTheatre. |
| FileDrugsToEmr | bit | No link | Medicines in the anaesthetic record are filed into the eMR medicines list (Source = SaferSleep). |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** **devices.Settings** (single row): TheatreChartMinutes, RecoveryChartMinutes, WardChartMinutes, StoreEverySeconds, OfflineAfterSeconds, UnassociatedKeepHours, KeepMonitorMessagesHours, AutoConnectByNhi, SaferSleepEnabled, SaferSleepOutCode (messaging interface), SaferSleepApplication, SaferSleepFacility, SendOn (Admission, InTheatre), FileDrugsToEmr, UpdatedAt/By. P
