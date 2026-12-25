# BrightPAS.Modules.Dicom

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Full DICOM services (0.67.0, ADR 0084) on top of the Imaging (PACS) archive: BrightPAS as a DICOM node that other systems can echo, send to (C-STORE), query (C-FIND, patient and study root, and Modality Worklist), retrieve from (C-MOVE, C-GET) and report performed steps to (MPPS); BrightPAS calling other nodes (echo, send, query, retrieve); DICOMweb (QIDO-RS, WADO-RS, STOW-RS); reports as DICOM structured reports; de-identified copies; TLS. Only registered nodes are served. Off unless licensed and switched on.

## [DicomModel.cs](../../src/Modules/BrightPAS.Modules.Dicom/DicomModel.cs)

| Name | Kind | Note |
|---|---|---|
| DicomModule | class | Full DICOM services (0.67.0, ADR 0084) on top of the Imaging (PACS) archive: BrightPAS as a DICOM node that other systems can echo, send to (C-STORE), query (C-FIND, patient and study root, and Modality Worklist), retrieve from (C-MOVE, C-GET) and report performed steps to (MPPS); BrightPAS calling other nodes (echo, send, query, retrieve); DICOMweb (QIDO-RS, WADO-RS, STOW-RS); reports as DICOM structured reports; de-identified copies; TLS. Only registered nodes are served. Off unless licensed and switched on. |
| MppsStatus | enum | Choices for DcmMpps.Status. |
| DcmDirection | enum | Choices for DcmActivity.Direction. |
| DcmNode | class | Another DICOM system BrightPAS talks to: a modality, a PACS, a viewing station or a reporting system. |
| DcmMpps | class | A performed procedure step a modality reported (N-CREATE in progress; N-SET completed or discontinued). |
| DcmActivity | class | One DICOM conversation (in or out), kept 90 days for support and audit. |
| DcmSettings | class | Node settings (one row). Off until switched on. |
| DcmDbContext | class | Database tables of the DICOM services module and how they are stored (keys, lengths, indexes). |
| DcmDbContextFactory | class | Lets the dotnet ef tool create DcmDbContext when a migration is made. Not used when BrightPAS runs. |

## [DicomNodeService.cs](../../src/Modules/BrightPAS.Modules.Dicom/DicomNodeService.cs)

| Name | Kind | Note |
|---|---|---|
| DcmSettingsInput | record | Request body for PUT /api/dicom/settings. |
| NodeInput | record | Request body for POST /api/dicom/nodes. |
| MppsInput | record | Input to DicomNodeService.MppsCreateAsync. |
| DicomNodeService | class | Node settings, the registered nodes, the activity log and performed procedure steps (0.67.0, ADR 0084). |

## [DicomQuery.cs](../../src/Modules/BrightPAS.Modules.Dicom/DicomQuery.cs)

| Name | Kind | Note |
|---|---|---|
| DicomCriteria | record | What a query asks for (from a C-FIND identifier or DICOMweb query parameters). |
| DicomInstance | record | Returned by DicomQuery.InstancesAsync. |
| DicomQuery | class | Queries over the imaging archive for C-FIND, DICOMweb and retrieval (0.67.0). Only studies filed to a patient are served to other systems – pictures still waiting to be matched stay inside BrightPAS. Patient ID is the NHI (or MRN when there is none). |

## [DicomReports.cs](../../src/Modules/BrightPAS.Modules.Dicom/DicomReports.cs)

| Name | Kind | Note |
|---|---|---|
| DicomSr | class | Reports as DICOM structured reports (Basic Text SR) so other PACS and viewers show the report with the pictures, and reading the text of SRs received from elsewhere (0.67.0). |
| DicomDeidentifier | class | De-identified copies for teaching, research or sending outside (DICOM PS3.15 basic profile; 0.67.0): names, numbers, dates of birth, addresses and free text are removed and UIDs replaced consistently across the study, so it still opens as one study. |

## [DicomScu.cs](../../src/Modules/BrightPAS.Modules.Dicom/DicomScu.cs)

| Name | Kind | Note |
|---|---|---|
| DicomScu | class | BrightPAS calling another DICOM node (0.67.0): echo, send (C-STORE), query (C-FIND, study root) and retrieve (C-MOVE to BrightPAS). |
| DicomScu.RemoteStudy | record | Returned by DicomScu.QueryAsync. |

## Tables

- [dcm.Activity](../data-dictionary/dcm.md#dcmactivity)
- [dcm.Mpps](../data-dictionary/dcm.md#dcmmpps)
- [dcm.Nodes](../data-dictionary/dcm.md#dcmnodes)
- [dcm.Settings](../data-dictionary/dcm.md#dcmsettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/dicom/activity` | DcmAny | DicomModule.Id | DicomNodeService.ActivityAsync |
| GET `/api/dicom/meta` | DcmAny | DicomModule.Id | DicomNodeService.SettingsAsync |
| GET `/api/dicom/mpps` | DcmAny | DicomModule.Id | DicomNodeService.MppsListAsync |
| GET `/api/dicom/nodes` | DcmAny | DicomModule.Id | DicomNodeService.NodesAsync |
| POST `/api/dicom/nodes` | DcmManage | DicomModule.Id | DicomNodeService.SaveNodeAsync |
| POST `/api/dicom/nodes/{id:guid}/echo` | use | DicomModule.Id | DicomNodeService.NodeAsync, DicomNodeService.SettingsAsync, DicomNodeService.EchoResultAsync |
| POST `/api/dicom/nodes/{id:guid}/query` | use | DicomModule.Id | DicomNodeService.NodeAsync, DicomNodeService.SettingsAsync, DicomNodeService.LogAsync |
| POST `/api/dicom/nodes/{id:guid}/retrieve` | use | DicomModule.Id | DicomNodeService.NodeAsync, DicomNodeService.SettingsAsync, DicomNodeService.LogAsync |
| PUT `/api/dicom/settings` | DcmManage | DicomModule.Id | DicomNodeService.SaveSettingsAsync |
| POST `/api/dicom/studies/{id:guid}/send` | use | DicomModule.Id | DicomNodeService.NodeAsync, ImagingService.ExportFilesAsync, DicomNodeService.SettingsAsync |
| GET `/dicomweb/studies` | DcmAny | DicomModule.Id | DicomNodeService.SettingsAsync |
| POST `/dicomweb/studies` | use | DicomModule.Id | ImagingService.StoreAsync, DicomNodeService.LogAsync |
| GET `/dicomweb/studies/{study}/series` | DcmAny | DicomModule.Id | DicomNodeService.SettingsAsync |
| GET `/dicomweb/studies/{study}/series/{series}/instances` | DcmAny | DicomModule.Id | DicomNodeService.SettingsAsync |
