# Schema `endo`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## endo.AdviceTexts

Patient-friendly wording used in the patient report (editable by administrators).

Patient information: **No link**. Class `AdviceText` in [EndoModel.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/EndoModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Key | nvarchar(40) | No link | Unique. |
| Title | nvarchar(100) | No link | Title shown on screen. |
| Body | nvarchar(4000) | No link | The text given to the patient. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |

- Unique: Key

**Rules and history.** **endo.AdviceTexts**: Key (unique), Title, Body, UpdatedBy/At – patient report wording. P

## endo.Findings

A structured finding (oesophagitis, Barrett's, ulcer, diverticulosis …) at a site.

Patient information: **Yes**. Class `Finding` in [EndoModel.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/EndoModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ProcedureId | uniqueidentifier | No link | Link to endo.Procedures. |
| Number | int | No link | Reference number shown to users. |
| Site | nvarchar(40) | No link | Where in the bowel or stomach. |
| Kind | nvarchar(40) | No link | Which kind it is; see the values. |
| Grade | nvarchar(60) | Yes | Grade on the scale for this finding. |
| SizeMm | int | Yes | Size in mm. |
| Description | nvarchar(1000) | Yes | Longer description shown to users. |

- Unique: ProcedureId, Number

**Rules and history.** **endo.Findings**: ProcedureId, Number, Site, Kind, Grade, SizeMm, Description.

## endo.Interventions

Biopsies and therapy: biopsy, clip, banding, dilatation, APC, injection, haemostasis, foreign body …

Patient information: **Yes**. Class `Intervention` in [EndoModel.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/EndoModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ProcedureId | uniqueidentifier | No link | Link to endo.Procedures. |
| Kind | nvarchar(30) | No link | Biopsy, Clo, Clip, Banding, Dilatation, Apc, Injection, Haemostasis, ForeignBody, Other. |
| Site | nvarchar(40) | No link | Where it was done. |
| Count | int | Yes | How many. |
| Pot | nvarchar(20) | Yes | Specimen pot number. |
| Purpose | nvarchar(100) | Yes | Why it was done. |
| Details | nvarchar(500) | Yes | More detail. |
| Result | nvarchar(100) | Yes | How it went. |

- Index: ProcedureId

**Rules and history.** **endo.Interventions**: ProcedureId, Kind (Biopsy, Clo, Clip, Banding, Dilatation, Apc, Injection, Haemostasis, ForeignBody, Other), Site, Count, Pot, Purpose, Details, Result.

## endo.Media

A picture or video. Files are kept in the endoscopy media folder; the row holds where, a checksum and how it is used.

Patient information: **Yes**. Class `Media` in [EndoModel.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/EndoModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ProcedureId | uniqueidentifier | Yes | Null = unmatched. → endo.Procedures. |
| PatientId | uniqueidentifier | Yes | The patient this row is about (patients.Patients). |
| Kind | nvarchar(10) | No link | Image, Video. Values: Image, Video. |
| Source | nvarchar(20) | No link | CaptureStation, Dicom, Upload. Values: CaptureStation, Dicom, Upload. |
| Status | nvarchar(10) | No link | Recording, Ready, Deleted. Values: Recording, Ready, Deleted. |
| FileName | nvarchar(260) | No link | Relative to the media folder. |
| ContentType | nvarchar(60) | No link | File type, for example application/pdf. |
| Bytes | bigint | No link | Size in bytes. |
| Sha256 | nvarchar(64) | Yes | SHA-256 of the content, to prove that it has not changed. |
| Chunks | int | No link | Number of stored pieces of the file. |
| CapturedAt | datetimeoffset | No link | When it was captured. |
| CapturedBy | nvarchar(100) | No link | User who captured it. |
| DurationSeconds | decimal(9,1) | Yes | Length of the video in seconds. |
| Site | nvarchar(40) | Yes | Where in the body it was taken. |
| Caption | nvarchar(200) | Yes | Caption shown in the report. |
| InReport | bit | No link | True when printed in the clinical report. |
| InPatientReport | bit | No link | True when printed in the patient's copy. |
| Sort | int | No link | Position in lists, lowest first. |
| FindingId | uniqueidentifier | Yes | Link to endo.Findings. |
| PolypId | uniqueidentifier | Yes | Link to endo.Polyps. |
| SopInstanceUid | nvarchar(64) | Yes | Unique when set. |
| AnnotatedFromId | uniqueidentifier | Yes | For an annotated copy: the original picture (kept unchanged). → endo.Media. |
| OriginalFileName | nvarchar(260) | Yes | Original file when it was converted for display (e.g. TIFF kept beside the PNG shown). |
| OriginalContentType | nvarchar(60) | Yes | File type before conversion. |
| DicomPatientId | nvarchar(64) | Yes | Patient id in the DICOM file. |
| DicomPatientName | nvarchar(100) | Yes | Patient name in the DICOM file. |
| DicomAccession | nvarchar(16) | Yes | Accession number in the DICOM file. |
| DeletedBy | nvarchar(100) | Yes | User who deleted it. |
| DeletedAt | datetimeoffset | Yes | When it was deleted. |
| DeleteReason | nvarchar(300) | Yes | Why it was deleted. |
| ArchivedAt | datetimeoffset | Yes | When a copy was written as an AES-256 encrypted ZIP to the archive folder (network share or USB drive) – 0.20.0. |
| ArchivedTo | nvarchar(400) | Yes | Encrypted archive copy. |

- Index: AnnotatedFromId
- Index: FindingId
- Index: PatientId
- Index: PolypId
- Index: ProcedureId, Sort
- Index: Status
- Unique: SopInstanceUid (only rows where [SopInstanceUid] IS NOT NULL)

**Rules and history.** **endo.Media**: ProcedureId (null = unmatched), PatientId, Kind (Image, Video), Source (CaptureStation, Dicom, Upload), Status (Recording, Ready, Deleted), FileName (relative to the media folder), ContentType, Bytes, Sha256, Chunks, CapturedAt/By, DurationSeconds, Site, Caption, InReport, InPatientReport, Sort, FindingId, PolypId, SopInstanceUid (unique when set), DicomPatientId, DicomPatientName, DicomAccession, DeletedBy/At, DeleteReason.

**endo.Media** additions: ArchivedAt, ArchivedTo (encrypted archive copy). Settings keys endo.videoRetentionDays (blank = 30, "never"), endo.videoArchiveFolder, endo.videoArchiveFirst, endo.videoArchiveSecret (Data Protection encrypted).

## endo.Polyps

A polyp found at endoscopy, how it was removed and its histology.

Patient information: **Yes**. Class `Polyp` in [EndoModel.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/EndoModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ProcedureId | uniqueidentifier | No link | Link to endo.Procedures. |
| Number | int | No link | Reference number shown to users. |
| Site | nvarchar(40) | No link | Bowel segment. |
| DistanceCm | int | Yes | Distance from the anus in cm. |
| SizeMm | int | No link | Size in mm. |
| Paris | nvarchar(10) | No link | Paris shape class. |
| Nice | nvarchar(10) | Yes | NICE surface class. |
| Jnet | nvarchar(10) | Yes | JNET surface class. |
| Technique | nvarchar(30) | No link | How it was removed. |
| Lifted | bit | Yes | True when it lifted after injection. |
| Resection | nvarchar(20) | No link | EnBloc, Piecemeal, NotRemoved. |
| Retrieved | nvarchar(10) | No link | Yes, No, Partial, NotApplicable. |
| Pot | nvarchar(20) | Yes | Specimen pot number. |
| Complete | nvarchar(10) | No link | Yes, No, Uncertain. |
| Clips | int | No link | Number of clips placed. |
| Tattooed | bit | No link | True when the site was tattooed. |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| Histology | nvarchar(40) | Yes | Histology result; see the values. |
| Dysplasia | nvarchar(20) | Yes | None, Low, High. |
| HistologyNotes | nvarchar(500) | Yes | Notes from the histology report. |
| HistologyBy | nvarchar(100) | Yes | User who entered the histology. |
| HistologyAt | datetimeoffset | Yes | When the histology was entered. |

- Unique: ProcedureId, Number

**Rules and history.** **endo.Polyps**: ProcedureId, Number, Site, DistanceCm, SizeMm, Paris, Nice, Jnet, Technique, Lifted, Resection (EnBloc, Piecemeal, NotRemoved), Retrieved (Yes, No, Partial, NotApplicable), Pot, Complete (Yes, No, Uncertain), Clips, Tattooed, Notes, Histology, Dysplasia (None, Low, High), HistologyNotes, HistologyBy/At.

## endo.ProcedureIndications

A reason for an endoscopy procedure.

Patient information: **Yes**. Class `ProcedureIndication` in [EndoModel.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/EndoModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **ProcedureId** (key) | uniqueidentifier | No link | Link to endo.Procedures. |
| **Code** (key) | nvarchar(40) | No link | Short code that identifies the row to users. |

**Rules and history.** **endo.ProcedureIndications** (ProcedureId, Code) PK both.

## endo.Procedures

One endoscopy procedure (one theatre/procedure-room booking).

Patient information: **Yes**. Class `Procedure` in [EndoModel.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/EndoModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| BookingId | uniqueidentifier | No link | Unique. → theatre.Bookings. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Kind | nvarchar(30) | No link | Gastroscopy, Colonoscopy, FlexibleSigmoidoscopy, Bidirectional. Values: Gastroscopy, Colonoscopy, FlexibleSigmoidoscopy, Bidirectional. |
| Status | nvarchar(20) | No link | Planned, InProgress, Completed, Signed. Values: Planned, InProgress, Completed, Signed. |
| EndoscopistId | uniqueidentifier | Yes | Link to core.Clinicians. |
| EndoscopistName | nvarchar(100) | Yes | Endoscopist. |
| Assistants | nvarchar(200) | Yes | Nurses and assistants. |
| UpperScopeId | uniqueidentifier | Yes | Link to assets.Equipment. |
| LowerScopeId | uniqueidentifier | Yes | Link to assets.Equipment. |
| TowerId | uniqueidentifier | Yes | Link to assets.Equipment. |
| AccessionNumber | nvarchar(16) | No link | DICOM accession number given to the tower on the worklist (E + yyMMdd + 4 digits). |
| StudyInstanceUid | nvarchar(64) | No link | DICOM id of the study. |
| NbspScreening | bit | No link | True for the National Bowel Screening Programme. |
| NbspNumber | nvarchar(30) | Yes | Bowel screening number. |
| OtherIndication | nvarchar(300) | Yes | Reason not in the list. |
| ConsentConfirmed | bit | No link | True when consent was confirmed. |
| Sedation | nvarchar(30) | No link | Kind of sedation. Values: None, ThroatSpray, Conscious, Propofol, GeneralAnaesthetic. |
| SedationNotes | nvarchar(200) | Yes | Medicines used for sedation. |
| Co2 | bit | No link | True when CO2 was used instead of air. |
| WaterAssisted | bit | No link | True when water was used to help insertion. |
| ScopeGuide | bit | No link | True when a magnetic imager was used. |
| PositionChange | bit | No link | True when the patient was turned. |
| AbdominalPressure | bit | No link | True when abdominal pressure was used. |
| UpperStartAt | datetimeoffset | Yes | Start of the gastroscopy. |
| UpperEndAt | datetimeoffset | Yes | End of the gastroscopy. |
| UpperExtent | nvarchar(20) | Yes | Oesophagus, Stomach, D1, D2, Failed. Values: Oesophagus, Stomach, D1, D2, Failed. |
| Retroflexion | bit | Yes | True when the stomach was viewed in retroflexion. |
| UpperPhotoDocumentation | bit | Yes | True when all landmarks were photographed. |
| InsertedAt | datetimeoffset | Yes | When it was inserted. |
| CaecumAt | datetimeoffset | Yes | When the caecum was reached. |
| WithdrawalStartAt | datetimeoffset | Yes | When withdrawal began. |
| EndedAt | datetimeoffset | Yes | When it ended. |
| LowerExtent | nvarchar(20) | Yes | Rectum … Caecum, TerminalIleum, Anastomosis. Values: Rectum, Sigmoid, Descending, SplenicFlexure, Transverse, HepaticFlexure, Ascending, Caecum, TerminalIleum, Anastomosis. |
| AppendicealOrifice | bit | Yes | True when the appendix opening was seen. |
| IleocaecalValve | bit | Yes | True when the ileocaecal valve was seen. |
| TerminalIleum | bit | Yes | True when the terminal ileum was entered. |
| CaecumPhotographed | bit | Yes | True when the caecum was photographed. |
| BbpsRight | int | Yes | Boston bowel preparation score, right colon (0 to 3). |
| BbpsTransverse | int | Yes | Boston bowel preparation score, transverse colon (0 to 3). |
| BbpsLeft | int | Yes | Boston bowel preparation score, left colon (0 to 3). |
| RectalRetroflexion | bit | Yes | True when the rectum was viewed in retroflexion. |
| IncompleteReason | nvarchar(300) | Yes | Why the caecum was not reached. |
| Comfort | int | Yes | Modified Gloucester comfort score 1 (comfortable) – 5 (severe discomfort). |
| Complication | nvarchar(30) | No link | Complication; see the values. |
| ComplicationDetails | nvarchar(1000) | Yes | What happened. |
| Diagnosis | nvarchar(2000) | Yes | Diagnosis. |
| Recommendations | nvarchar(2000) | Yes | Recommendations. |
| FollowUp | nvarchar(500) | Yes | Follow-up plan. |
| SurveillanceMonths | int | Yes | Months until the next examination. |
| PatientAdvice | nvarchar(2000) | Yes | Advice for the patient. |
| MppsUid | nvarchar(64) | Yes | DICOM id of the performed procedure step. |
| GpLetterId | uniqueidentifier | Yes | Letter (Letters module) that sent the signed report to the GP. → letters.Letters. |
| NbspExportedAt | datetimeoffset | Yes | When it was put in a bowel screening export. |
| SignedBy | nvarchar(100) | Yes | User who signed it. |
| SignedAt | datetimeoffset | Yes | When it was signed. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |

- Index: EndoscopistId
- Index: GpLetterId
- Index: LowerScopeId
- Index: PatientId
- Index: Status, Kind
- Index: TowerId
- Index: UpperScopeId
- Unique: AccessionNumber
- Unique: BookingId

**Rules and history.** **endo.Procedures**: BookingId (unique), PatientId, Kind (Gastroscopy, Colonoscopy, FlexibleSigmoidoscopy, Bidirectional), Status (Planned, InProgress, Completed, Signed), EndoscopistId/Name, Assistants, UpperScopeId, LowerScopeId, TowerId, AccessionNumber (unique, E+yyMMdd+nnnn), StudyInstanceUid, NbspScreening, NbspNumber, OtherIndication, ConsentConfirmed, Sedation, SedationNotes, Co2, WaterAssisted, ScopeGuide, PositionChange, AbdominalPressure; UpperStartAt, UpperEndAt, UpperExtent (Oesophagus, Stomach, D1, D2, Failed), Retroflexion, UpperPhotoDocumentation; InsertedAt, CaecumAt, WithdrawalStartAt, EndedAt, LowerExtent (Rectum … Caecum, TerminalIleum, Anastomosis), AppendicealOrifice, IleocaecalValve, TerminalIleum, CaecumPhotographed, BbpsRight/Transverse/Left (0–3), RectalRetroflexion, IncompleteReason, Comfort (Gloucester 1–5), Complication, ComplicationDetails, Diagnosis, Recommendations, FollowUp, SurveillanceMonths, PatientAdvice, MppsUid, SignedBy/At, Created/Updated By/At.

## endo.Tattoos

An ink mark placed to find a site again.

Patient information: **Yes**. Class `Tattoo` in [EndoModel.cs](../../src/Modules/BrightPAS.Modules.Endoscopy/EndoModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| ProcedureId | uniqueidentifier | No link | Link to endo.Procedures. |
| Site | nvarchar(40) | No link | Bowel segment. |
| DistanceCm | int | Yes | Distance from the anus in cm. |
| Position | nvarchar(20) | No link | Distal, Proximal, Both, Opposite wall. |
| Ink | nvarchar(60) | No link | Ink used. |
| VolumeMl | decimal(5,1) | Yes | Volume in mL. |
| Injections | int | Yes | Number of injections. |
| PolypId | uniqueidentifier | Yes | The polyp it marks. |
| Reason | nvarchar(300) | Yes | Reason given by the user. |

- Index: PolypId
- Index: ProcedureId

**Rules and history.** **endo.Tattoos**: ProcedureId, Site, DistanceCm, Position (Distal, Proximal, Both, Opposite wall), Ink, VolumeMl, Injections, PolypId, Reason.
