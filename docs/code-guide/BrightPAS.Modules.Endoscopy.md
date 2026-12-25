# BrightPAS.Modules.Endoscopy

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Endoscopy reporting and image/video documentation (spec 7.18, ADR 0027) – EndoBASE-style: one procedure per endoscopy booking (gastroscopy, colonoscopy, flexible sigmoidoscopy, bidirectional) with structured terminology (extent, landmarks, Boston Bowel Preparation Scale, withdrawal time, comfort, findings with LA/Prague/Forrest/Mayo grades, polyps with Paris/NICE, technique, retrieval and histology, tattoos, biopsies and therapy, complications), pictures and video from the Olympus tower (DICOM worklist, storage and MPPS, or a capture card in the browser), clinical and patient reports with pictures, and quality indicators (KPIs).

## [EndoModel.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/EndoModel.cs)

| Name | Kind | Note |
|---|---|---|
| EndoscopyModule | class | Endoscopy reporting and image/video documentation (spec 7.18, ADR 0027) – EndoBASE-style: one procedure per endoscopy booking (gastroscopy, colonoscopy, flexible sigmoidoscopy, bidirectional) with structured terminology (extent, landmarks, Boston Bowel Preparation Scale, withdrawal time, comfort, findings with LA/Prague/Forrest/Mayo grades, polyps with Paris/NICE, technique, retrieval and histology, tattoos, biopsies and therapy, complications), pictures and video from the Olympus tower (DICOM worklist, storage and MPPS, or a capture card in the browser), clinical and patient reports with pictures, and quality indicators (KPIs). |
| ProcedureKind | enum | Choices for Procedure.Kind and DetailsEdit.Kind. |
| ProcedureStatus | enum | Choices for Procedure.Status. |
| SedationKind | enum | Choices for Procedure.Sedation and DetailsEdit.Sedation. |
| UpperExtent | enum | Choices for Procedure.UpperExtent and ProcedureEdit.UpperExtent. |
| LowerExtent | enum | Choices for Procedure.LowerExtent and ProcedureEdit.LowerExtent. |
| MediaKind | enum | Choices for Media.Kind. |
| MediaSource | enum | Choices for Media.Source. |
| MediaStatus | enum | Choices for Media.Status. |
| Procedure | class | One endoscopy procedure (one theatre/procedure-room booking). |
| ProcedureIndication | class | A reason for an endoscopy procedure. |
| Finding | class | A structured finding (oesophagitis, Barrett's, ulcer, diverticulosis …) at a site. |
| Polyp | class | A polyp found at endoscopy, how it was removed and its histology. |
| Tattoo | class | An ink mark placed to find a site again. |
| Intervention | class | Biopsies and therapy: biopsy, clip, banding, dilatation, APC, injection, haemostasis, foreign body … |
| Media | class | A picture or video. Files are kept in the endoscopy media folder; the row holds where, a checksum and how it is used. |
| AdviceText | class | Patient-friendly wording used in the patient report (editable by administrators). |
| EndoDbContext | class | Database tables of the Endoscopy module and how they are stored (keys, lengths, indexes). |
| EndoDbContextFactory | class | Lets the dotnet ef tool create EndoDbContext when a migration is made. Not used when BrightPAS runs. |

## [EndoService.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/EndoService.cs)

| Name | Kind | Note |
|---|---|---|
| DetailsEdit | record | Request body for PUT /api/endoscopy/procedures/{id:guid}/details. |
| ProcedureEdit | record | Request body for PUT /api/endoscopy/procedures/{id:guid}/procedure. |
| ReportEdit | record | Request body for PUT /api/endoscopy/procedures/{id:guid}/report. |
| FindingEdit | record | Request body for POST /api/endoscopy/procedures/{id:guid}/findings and PUT /api/endoscopy/procedures/{id:guid}/findings/{itemId:guid}. |
| PolypEdit | record | Request body for POST /api/endoscopy/procedures/{id:guid}/polyps and PUT /api/endoscopy/procedures/{id:guid}/polyps/{itemId:guid}. |
| HistologyEdit | record | Request body for PUT /api/endoscopy/polyps/{itemId:guid}/histology. |
| TattooEdit | record | Request body for POST /api/endoscopy/procedures/{id:guid}/tattoos and PUT /api/endoscopy/procedures/{id:guid}/tattoos/{itemId:guid}. |
| InterventionEdit | record | Request body for POST /api/endoscopy/procedures/{id:guid}/therapy and PUT /api/endoscopy/procedures/{id:guid}/therapy/{itemId:guid}. |
| MediaEdit | record | Request body for PUT /api/endoscopy/media/{mediaId:guid}. |
| DicomImageInfo | record | Input to EndoService.AddImageAsync and EndoService.AddVideoFileAsync. |
| KpiTargets | record | Request body for PUT /api/endoscopy/targets. |
| KpiRow | record | Returned by EndoService.KpisAsync and EndoService.Row. |
| EndoService | class | Endoscopy procedures, structured findings, media and quality indicators. Every change is audited against the patient. |
| EndoService.ColonoscopyOutcome | record | One row per completed colonoscopy in the period, for the quality indicator library (0.19.0): caecum reached and adenoma found. |
| EndoService.NbspRow | record | Returned by EndoService.NbspAsync. |

## [MediaStore.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/MediaStore.cs)

| Name | Kind | Note |
|---|---|---|
| MediaStore | class | Pictures and video are files in the endoscopy media folder (setting endo.mediaPath; default C:\ProgramData\BrightPAS\Endoscopy on Windows). File names are generated here (yyyy\MM\{media id}.ext) – never taken from the caller – and a SHA-256 is kept so tampering shows. |
| Imaging | class | Small image helpers with no third-party imaging library: file type sniffing, a PNG writer for raw RGB, demo pictures. |

## [Terminology.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/Terminology.cs)

| Name | Kind | Note |
|---|---|---|
| Terminology | class | Structured endoscopy terminology (MST 3.0-style minimal standard terminology, ESGE/BSG quality measures, NZ NBSP practice). Codes are stored; labels are shown. Clinical lists to be reviewed by the TDS endoscopy lead before live use. |
| Terminology.Item | record | Input to Terminology.Label. |
| Terminology.FindingKind | record | Part of Terminology.FindingKinds. |

## [Tiff.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/Tiff.cs)

| Name | Kind | Note |
|---|---|---|
| Tiff | class | Baseline TIFF reader (no third-party imaging library) so TIFF pictures from towers, capture boxes and USB exports can be shown in the browser and printed in reports: first image only, 8-bit greyscale/RGB/RGBA, strips, uncompressed, LZW (with or without horizontal predictor) or PackBits. The original TIFF is kept unchanged beside the PNG made from it. |

## Tables

- [endo.AdviceTexts](../data-dictionary/endo.md#endoadvicetexts)
- [endo.Findings](../data-dictionary/endo.md#endofindings)
- [endo.Interventions](../data-dictionary/endo.md#endointerventions)
- [endo.Media](../data-dictionary/endo.md#endomedia)
- [endo.Polyps](../data-dictionary/endo.md#endopolyps)
- [endo.ProcedureIndications](../data-dictionary/endo.md#endoprocedureindications)
- [endo.Procedures](../data-dictionary/endo.md#endoprocedures)
- [endo.Tattoos](../data-dictionary/endo.md#endotattoos)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/endoscopy/advice` | EndoView | EndoscopyModule.Id | EndoService.AdviceAsync |
| PUT `/api/endoscopy/advice` | EndoManage | EndoscopyModule.Id | EndoService.SaveAdviceAsync |
| DELETE `/api/endoscopy/items/{what}/{itemId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.RemoveAsync |
| GET `/api/endoscopy/kpis` | EndoView | EndoscopyModule.Id | EndoService.TargetsAsync, EndoService.KpisAsync |
| DELETE `/api/endoscopy/media/{mediaId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.MediaRowAsync, EndoService.DeleteMediaAsync |
| GET `/api/endoscopy/media/{mediaId:guid}` | EndoView | EndoscopyModule.Id | EndoService.MediaRowAsync, MediaStore.PathIfExistsAsync |
| PUT `/api/endoscopy/media/{mediaId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.UpdateMediaAsync |
| POST `/api/endoscopy/media/{mediaId:guid}/annotate` | EndoWrite | EndoscopyModule.Id | EndoService.AnnotateAsync |
| POST `/api/endoscopy/media/{mediaId:guid}/assign` | EndoWrite | EndoscopyModule.Id | EndoService.AssignAsync |
| GET `/api/endoscopy/media/{mediaId:guid}/original` | EndoView | EndoscopyModule.Id | EndoService.MediaRowAsync, MediaStore.OriginalPathAsync |
| GET `/api/endoscopy/nbsp` | EndoView | EndoscopyModule.Id | EndoService.NbspAsync |
| PUT `/api/endoscopy/polyps/{itemId:guid}/histology` | EndoWrite | EndoscopyModule.Id | EndoService.HistologyAsync |
| POST `/api/endoscopy/procedures/{id:guid}/amend` | EndoSign | EndoscopyModule.Id | EndoService.AmendAsync |
| POST `/api/endoscopy/procedures/{id:guid}/findings` | EndoWrite | EndoscopyModule.Id | EndoService.SaveFindingAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/findings/{itemId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.SaveFindingAsync |
| POST `/api/endoscopy/procedures/{id:guid}/pictures` | EndoWrite | EndoscopyModule.Id | EndoService.AddVideoFileAsync, EndoService.AddImageAsync |
| POST `/api/endoscopy/procedures/{id:guid}/polyps` | EndoWrite | EndoscopyModule.Id | EndoService.SavePolypAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/polyps/{itemId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.SavePolypAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/procedure` | EndoWrite | EndoscopyModule.Id | EndoService.UpdateProcedureAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/report` | EndoWrite | EndoscopyModule.Id | EndoService.UpdateReportAsync |
| POST `/api/endoscopy/procedures/{id:guid}/sign` | EndoSign | EndoscopyModule.Id | EndoService.SignAsync |
| POST `/api/endoscopy/procedures/{id:guid}/tattoos` | EndoWrite | EndoscopyModule.Id | EndoService.SaveTattooAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/tattoos/{itemId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.SaveTattooAsync |
| POST `/api/endoscopy/procedures/{id:guid}/therapy` | EndoWrite | EndoscopyModule.Id | EndoService.SaveInterventionAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/therapy/{itemId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.SaveInterventionAsync |
| POST `/api/endoscopy/procedures/{id:guid}/videos` | EndoWrite | EndoscopyModule.Id | EndoService.StartVideoAsync |
| GET `/api/endoscopy/settings` | EndoManage | EndoscopyModule.Id | MediaStore.CheckAsync |
| PUT `/api/endoscopy/targets` | EndoManage | EndoscopyModule.Id | EndoService.SaveTargetsAsync |
| GET `/api/endoscopy/unmatched` | EndoWrite | EndoscopyModule.Id | EndoService.UnmatchedAsync |
| POST `/api/endoscopy/videos/{mediaId:guid}/chunks/{seq:int}` | EndoWrite | EndoscopyModule.Id | EndoService.AppendVideoAsync |
| POST `/api/endoscopy/videos/{mediaId:guid}/finish` | EndoWrite | EndoscopyModule.Id | EndoService.FinishVideoAsync |
