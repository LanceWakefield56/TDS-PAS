# BrightPAS.Modules.Devices

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Devices & SaferSleep (0.17.0, ADR 0029). Bedside monitors (GE CARESCAPE B450 / B1x5 through the CARESCAPE Gateway / Unity network) send HL7 ORU vital signs through the messaging engine; a nurse connects the patient to the monitor and validates readings into the observation chart (nothing reaches the chart unvalidated). SaferSleep (anaesthesia) is sent the patient and booking (HL7 ADT) and returns the anaesthetic record (HL7 ORU with PDF), which is filed to the episode: drugs, events, vital signs, a note and the PDF.

## [AnaesthesiaService.cs](../../src/Modules/BrightPAS.Modules.Devices/AnaesthesiaService.cs)

| Name | Kind | Note |
|---|---|---|
| RecordResult | record | Returned by AnaesthesiaService.IngestAsync. |
| AnaesthesiaService | class | SaferSleep interface: receives the anaesthetic record (HL7 ORU), matches it to the episode (visit number BrightPAS sent, else NHI and date), keeps drugs / events / vital signs, files the PDF to the patient's documents, a signed anaesthetic note and (optionally) the medicines into the eMR medicines list. Corrections replace the earlier filing. Records that cannot be matched wait under Devices › SaferSleep to be filed by hand. |

## [DeviceHl7.cs](../../src/Modules/BrightPAS.Modules.Devices/DeviceHl7.cs)

| Name | Kind | Note |
|---|---|---|
| Measurement | record | One parsed measurement: BrightPAS code (HR, SpO2 …), value, unit, time. |
| MonitorMessage | record | A parsed monitor message: which monitor (keys to try), the NHI it carries (if any) and the measurements. |
| SaferSleepDrug | record | Part of SaferSleepRecord.Drugs. |
| SaferSleepRecord | record | Returned by DeviceHl7.ParseSaferSleep. |
| AdtData | record | Data for an ADT message to SaferSleep. |
| DeviceHl7 | class | HL7 v2 for devices. Monitor results: the GE CARESCAPE Gateway (Technical Manual 2052437-015, software 2.2) sends ORU^R01 trends either in IHE PCD-01 form (OBX-3 IEEE 11073 MDC codes) or in GE's own form (OBX-3 the parameter mnemonic from the manual's Appendix E – HR, SPO2-%, NBP-S, AR1-S, CO2-EX, TP1-1 … – with units such as "mm (hg)", "cel", "/min"). Both are accepted. PV1-3 carries the gateway's HIS mapping (UNIT^BED; a caret in the mapping arrives doubled, which is tolerated); OBX-18 the equipment id. The gateway is the TCP client: it connects to BrightPAS. The site's exact Cloverleaf mapping is still to be captured from TDS's gateway before go-live. |

## [DeviceService.cs](../../src/Modules/BrightPAS.Modules.Devices/DeviceService.cs)

| Name | Kind | Note |
|---|---|---|
| DeviceSettingsEdit | record | Request body for PUT /api/devices/settings. |
| IngestResult | record | Returned by DeviceService.ImportAsync and DeviceService.IngestAsync. |
| ValidateRequest | record | Which captured values the nurse accepts, plus what only a person can assess (consciousness, pain, oxygen, sedation). |
| LiveValue | record | Returned by DeviceService.LiveAsync. |
| DeviceService | class | Bedside monitor feeds: monitor register, HL7 ingest, connecting patients, chart captures and nurse validation. |

## [DevicesModel.cs](../../src/Modules/BrightPAS.Modules.Devices/DevicesModel.cs)

| Name | Kind | Note |
|---|---|---|
| DevicesModule | class | Devices & SaferSleep (0.17.0, ADR 0029). Bedside monitors (GE CARESCAPE B450 / B1x5 through the CARESCAPE Gateway / Unity network) send HL7 ORU vital signs through the messaging engine; a nurse connects the patient to the monitor and validates readings into the observation chart (nothing reaches the chart unvalidated). SaferSleep (anaesthesia) is sent the patient and booking (HL7 ADT) and returns the anaesthetic record (HL7 ORU with PDF), which is filed to the episode: drugs, events, vital signs, a note and the PDF. |
| CaptureStatus | enum | Choices for Capture.Status. |
| SendAdtOn | enum | Choices for DeviceSettingsEdit.SendOn and DeviceSettings.SendOn. |
| DeviceSettings | class | Settings for bedside monitors and SaferSleep (one row). |
| Monitor | class | A bedside monitor connected through the gateway. The equipment register (assets) holds make, model, location and maintenance. |
| Association | class | A patient connected to a monitor for an episode. Only one open connection per monitor. |
| Reading | class | One measurement from a monitor (downsampled). Code is BrightPAS's short name: HR, PR, SpO2, NIBP-S/D/M, ART-S/D/M, RR, Temp, EtCO2. |
| Capture | class | A set of monitor values offered to the observation chart. A nurse validates (it becomes an eMR observation) or rejects it (artefact). |
| AnaestheticRecord | class | An anaesthetic record received from SaferSleep. A correction supersedes the earlier version. |
| AnaestheticDrug | class | A drug on an anaesthetic record received from SaferSleep. |
| AnaestheticEvent | class | A timed event on an anaesthetic record. |
| AnaestheticVital | class | A set of vital signs on an anaesthetic record. |
| AdtSend | class | An ADT message sent to SaferSleep for an episode (A01 admit, A08 update, A03 discharge). |
| DevicesDbContext | class | Database tables of the Devices & SaferSleep module and how they are stored (keys, lengths, indexes). |
| DevicesDbContextFactory | class | Lets the dotnet ef tool create DevicesDbContext when a migration is made. Not used when BrightPAS runs. |

## [SimplePdf.cs](../../src/Modules/BrightPAS.Modules.Devices/SimplePdf.cs)

| Name | Kind | Note |
|---|---|---|
| SimplePdf | class | A one-page text PDF (demonstration data and tests stand in for SaferSleep's own PDF). |

## Tables

- [devices.AdtSends](../data-dictionary/devices.md#devicesadtsends)
- [devices.AnaestheticDrugs](../data-dictionary/devices.md#devicesanaestheticdrugs)
- [devices.AnaestheticEvents](../data-dictionary/devices.md#devicesanaestheticevents)
- [devices.AnaestheticRecords](../data-dictionary/devices.md#devicesanaestheticrecords)
- [devices.AnaestheticVitals](../data-dictionary/devices.md#devicesanaestheticvitals)
- [devices.Associations](../data-dictionary/devices.md#devicesassociations)
- [devices.Captures](../data-dictionary/devices.md#devicescaptures)
- [devices.Monitors](../data-dictionary/devices.md#devicesmonitors)
- [devices.Readings](../data-dictionary/devices.md#devicesreadings)
- [devices.Settings](../data-dictionary/devices.md#devicessettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/devices/associations/{id:guid}/disconnect` | DevicesUse | DevicesModule.Id | DeviceService.DisconnectAsync |
| POST `/api/devices/captures/{id:guid}/reject` | DevicesUse | DevicesModule.Id | DeviceService.RejectAsync |
| POST `/api/devices/captures/{id:guid}/validate` | DevicesUse | DevicesModule.Id | DeviceService.ValidateAsync |
| GET `/api/devices/episodes/{id:guid}` | DevicesAny | DevicesModule.Id | DeviceService.SettingsAsync, DeviceService.MonitorsAsync, DeviceService.OpenAssociationsAsync |
| POST `/api/devices/episodes/{id:guid}/connect` | DevicesUse | DevicesModule.Id | DeviceService.ConnectAsync |
| POST `/api/devices/monitors` | DevicesManage | DevicesModule.Id | DeviceService.SaveMonitorAsync |
| PUT `/api/devices/monitors/{id:guid}` | DevicesManage | DevicesModule.Id | DeviceService.SaveMonitorAsync |
| GET `/api/devices/overview` | DevicesAny | DevicesModule.Id | DeviceService.SettingsAsync, DeviceService.MonitorsAsync, DeviceService.OpenAssociationsAsync |
| POST `/api/devices/records/{id:guid}/file` | DevicesManage | DevicesModule.Id | MessagingService.ContentOf, AnaesthesiaService.FileToEpisodeAsync |
| GET `/api/devices/settings` | DevicesManage | DevicesModule.Id | DeviceService.SettingsAsync |
| PUT `/api/devices/settings` | DevicesManage | DevicesModule.Id | DeviceService.SaveSettingsAsync |
