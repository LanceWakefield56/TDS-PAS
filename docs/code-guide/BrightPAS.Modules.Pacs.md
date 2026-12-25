# BrightPAS.Modules.Pacs

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Imaging (PACS) (0.37.0, ADR 0050). Stores X-rays and scans (DICOM) linked to patients and episodes (theatre bookings) and shows them in the browser. Images come in by manual upload (files, a ZIP or a whole CD folder) or from a watched network folder; each is matched to a patient by accession number (an imaging request made in BrightPAS) or by NHI/MRN plus date of birth, otherwise it waits in "To match" for a person. Designed so a vendor modality/PACS link (likely GE: DICOM C-STORE and Modality Worklist) can be added later: every route ends in ImagingService.StoreAsync and requests already carry accession numbers and study UIDs for a worklist.

## [ImagingDicom.cs](../../src/Modules/BrightPAS.Modules.Pacs/ImagingDicom.cs)

| Name | Kind | Note |
|---|---|---|
| DicomFacts | record | What BrightPAS reads from one DICOM object's header. |
| RenderedImage | record | A rendered picture for the browser. |
| ImagingDicom | class | Reading and drawing DICOM with fo-dicom and no imaging library: header facts, and greyscale (8–16 bit, signed or unsigned, rescale slope/intercept, window centre/width, MONOCHROME1/2) or 8-bit colour pictures drawn as PNG, scaled down to fit. JPEG baseline pictures are passed through as they are. Other compressions are decoded only if a fo-dicom codec for them is installed; otherwise the image is kept and offered for download. |
| Png | class | Minimal PNG writer (8-bit greyscale or RGB). |
| DemoDicom | class | Invented X-ray-like pictures as real DICOM files (16-bit greyscale, MONOCHROME2) for demonstration data, the test robot and tests. Not a real patient's image. |
| DemoDicom.Patient | record | Input to DemoDicom.Xray. |

## [ImagingModel.cs](../../src/Modules/BrightPAS.Modules.Pacs/ImagingModel.cs)

| Name | Kind | Note |
|---|---|---|
| ImagingModule | class | Imaging (PACS) (0.37.0, ADR 0050). Stores X-rays and scans (DICOM) linked to patients and episodes (theatre bookings) and shows them in the browser. Images come in by manual upload (files, a ZIP or a whole CD folder) or from a watched network folder; each is matched to a patient by accession number (an imaging request made in BrightPAS) or by NHI/MRN plus date of birth, otherwise it waits in "To match" for a person. Designed so a vendor modality/PACS link (likely GE: DICOM C-STORE and Modality Worklist) can be added later: every route ends in ImagingService.StoreAsync and requests already carry accession numbers and study UIDs for a worklist. |
| StudyStatus | enum | Choices for Study.Status. |
| MatchMethod | enum | How the study was put with its patient. |
| ImageSource | enum | Where the pictures came from. Network is for the later vendor link (DICOM C-STORE). |
| RequestStatus | enum | Choices for ImagingRequest.Status. |
| ImagingRequest | class | An imaging request (order) made in BrightPAS. It gives an accession number (X + yyMMdd + 4 digits) and a study UID: written on the request form or entered at the modality, they file the pictures to the right patient and episode automatically. A later Modality Worklist serves these. |
| Study | class | One imaging study (DICOM Study Instance UID): a set of series and images taken together. |
| Series | class | One series of images in a study. |
| Image | class | One DICOM object (SOP instance). The original file is kept exactly as received; the viewer renders it on request. |
| ImagingDbContext | class | Database tables of the Imaging (PACS) module and how they are stored (keys, lengths, indexes). |
| ImagingDbContextFactory | class | Lets the dotnet ef tool create ImagingDbContext when a migration is made. Not used when BrightPAS runs. |

## [ImagingService.cs](../../src/Modules/BrightPAS.Modules.Pacs/ImagingService.cs)

| Name | Kind | Note |
|---|---|---|
| ImagingSettings | record | Returned by ImagingService.SettingsAsync. |
| ImagingSettingsInput | record | Request body for PUT /api/imaging/settings. |
| StoreResult | record | Returned by ImagingService.StoreAsync and ImagingService.StoreOnceAsync. |
| RequestInput | record | Request body for POST /api/imaging/requests. |
| StudyRow | record | Returned by ImagingService.StudiesAsync and ImagingService.RowsAsync. |
| EpisodeOption | record | Returned by ImagingService.EpisodesAsync and ImagingService.PatientEpisodesAsync. |
| WorklistItem | record | Returned by ImagingService.WorklistAsync. |
| ImagingService | class | Imaging (PACS) (0.37.0, ADR 0050): storing, matching and filing DICOM studies; imaging requests; the viewer's data. |

## [ImagingStore.cs](../../src/Modules/BrightPAS.Modules.Pacs/ImagingStore.cs)

| Name | Kind | Note |
|---|---|---|
| ImagingStore | class | Image files live in the imaging folder (setting imaging.storagePath; Setup's Imaging:StoragePath or C:\ProgramData\BrightPAS\Imaging on Windows). Each DICOM object is kept exactly as received under yyyy\MM\{image id}.dcm – names are made here, never taken from the file – with a SHA-256 in the row. |

## Tables

- [imaging.Images](../data-dictionary/imaging.md#imagingimages)
- [imaging.Requests](../data-dictionary/imaging.md#imagingrequests)
- [imaging.Series](../data-dictionary/imaging.md#imagingseries)
- [imaging.Studies](../data-dictionary/imaging.md#imagingstudies)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/dicom/images/{id:guid}/sr` | AnyOf(ImagingView, ImagingImport, ImagingManage) | DicomModule.Id | ImagingService.ImageAsync, ImagingStore.ReadAsync |
| GET `/api/dicom/studies` | DcmAny | DicomModule.Id | ImagingService.StudiesAsync |
| POST `/api/dicom/studies/{id:guid}/deidentify` | use | DicomModule.Id | ImagingService.ExportFilesAsync, SecureExportService.ExportAsync |
| POST `/api/dicom/studies/{id:guid}/send` | use | DicomModule.Id | DicomNodeService.NodeAsync, ImagingService.ExportFilesAsync, DicomNodeService.SettingsAsync |
| POST `/api/dicom/studies/{id:guid}/sr` | use | DicomModule.Id | ImagingService.StoreAsync |
| GET `/api/imaging/images/{id:guid}/render` | ImagingSee | ImagingModule.Id | ImagingService.RenderAsync |
| GET `/api/imaging/images/{id:guid}/window` | ImagingSee | ImagingModule.Id | ImagingService.RenderAsync |
| GET `/api/imaging/meta` | ImagingAny | ImagingModule.Id | ImagingService.UnmatchedCountAsync |
| GET `/api/imaging/patients/{patientId:guid}/episodes` | ImagingSee | ImagingModule.Id | ImagingService.PatientEpisodesAsync |
| GET `/api/imaging/requests` | ImagingSee | ImagingModule.Id | ImagingService.RequestsAsync |
| POST `/api/imaging/requests` | ImagingImport | ImagingModule.Id | ImagingService.CreateRequestAsync |
| POST `/api/imaging/requests/{id:guid}/cancel` | ImagingImport | ImagingModule.Id | ImagingService.CancelRequestAsync |
| GET `/api/imaging/settings` | ImagingManage | ImagingModule.Id | ImagingService.SettingsAsync |
| PUT `/api/imaging/settings` | ImagingManage | ImagingModule.Id | ImagingService.SaveSettingsAsync |
| GET `/api/imaging/studies` | ImagingSee | ImagingModule.Id | ImagingService.StudiesAsync |
| DELETE `/api/imaging/studies/{id:guid}` | ImagingManage | ImagingModule.Id | ImagingService.DeleteAsync |
| GET `/api/imaging/studies/{id:guid}` | ImagingSee | ImagingModule.Id | ImagingService.StudyAsync |
| PUT `/api/imaging/studies/{id:guid}/episode` | ImagingImport | ImagingModule.Id | ImagingService.LinkEpisodeAsync |
| POST `/api/imaging/studies/{id:guid}/export` | ImagingSee | ImagingModule.Id | ImagingService.ExportFilesAsync, SecureExportService.ExportAsync |
| POST `/api/imaging/studies/{id:guid}/file` | ImagingImport | ImagingModule.Id | ImagingService.FileAsync |
| PUT `/api/imaging/studies/{id:guid}/report` | ImagingView | ImagingModule.Id | ImagingService.SaveReportAsync |
| GET `/api/imaging/worklist` | ImagingSee | ImagingModule.Id | ImagingService.WorklistAsync |
| POST `/dicomweb/studies` | use | DicomModule.Id | ImagingService.StoreAsync, DicomNodeService.LogAsync |
| GET `/dicomweb/studies/{study}/series/{series}/instances/{sop}/rendered` | DcmAny | DicomModule.Id | ImagingService.RenderAsync |
