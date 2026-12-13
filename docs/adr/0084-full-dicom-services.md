# ADR 0084 – Full DICOM services

Status: accepted (release 0.67.0, 13 December 2026)

## Context
Build list section A (Lance, 6–12 December 2026): the Imaging (PACS) archive must talk DICOM fully – C-STORE, C-FIND, C-MOVE, C-GET,
C-ECHO, Modality Worklist, MPPS, DICOMweb, structured reports, de-identification and TLS – so hospitals can connect modalities, other PACS,
viewers and reporting systems without a separate DICOM gateway. Endoscopy (0.15) and Messaging (0.12) already had small DICOM listeners.

## Decision
1. New licensed module **dicom** (schema `dcm`, script `67-dicom.sql`, project `BrightPAS.Modules.Dicom`, fo-dicom 5.2.6 as before). Works
   with Imaging (PACS); set-up checks that Imaging is licensed. Off unless licensed **and** switched on in its settings. Permissions
   `dicom.view`, `dicom.use` (send, query, retrieve, SR, de-identified copies), `dicom.manage`. Radiographers and radiologists get view + use.
2. **BrightPAS's node** (`Web/Integration/PacsDicomNode.cs`): AE title (BRIGHTPAS) and port (11113 by default, so it does not clash with
   the endoscopy node on 11112), optional TLS with a certificate from the Windows store. Only **registered nodes** are served, by AE title
   AND address (host names are resolved), and each node only for what is ticked: send (C-STORE, MPPS), query (C-FIND, worklist),
   retrieve (C-MOVE to a registered node, C-GET). Everything else is refused and logged.
3. **Query/retrieve** over the archive (`DicomQuery`): patient and study root at patient, study, series and image level with wildcards
   and date ranges. Only studies **filed to a patient** are served; pictures waiting to be matched stay inside BrightPAS. Patient ID is the
   NHI (or MRN). A retrieve with no study or patient key is refused. Retrieves write a patient view to the audit log.
4. **Modality Worklist** from Imaging requests not yet done (today's and undated by default; modality filter in settings).
   **MPPS** N-CREATE/N-SET kept in `dcm.Mpps`; a completed or discontinued step cannot be changed.
5. **BrightPAS calling out** (`DicomScu`): echo, send a study, query (study root) and retrieve (C-MOVE to BrightPAS, which then stores
   through its own node). Timeouts: 30 s echo, 60 s query, 10 min send/retrieve.
6. **DICOMweb** at `/dicomweb` (off by default): QIDO-RS (studies, series, instances), WADO-RS (study, series, instance, metadata,
   rendered PNG), STOW-RS (multipart/related). Signed-in staff with DICOM permissions only; same filed-only rule and audit.
7. **Structured reports:** the study's report becomes a Basic Text SR (LOINC 18748-4) in the study, verified by its author; SRs from
   elsewhere can be read as text. **De-identified copies:** DICOM PS3.15 basic profile with a study code as name and ID, UIDs replaced
   consistently; exported through SecureExportService. Burned-in text is not removed (the screen says so).
8. **Activity log** (`dcm.Activity`) of every association, query, store and retrieve, kept 90 days.

## Consequences
- Modalities and other PACS can be connected directly; the existing endoscopy and messaging listeners are unchanged.
- No storage commitment, no JPEG 2000/JPEG-LS transcoding (files are kept and sent as received), no DICOMweb for systems without a
  BrightPAS sign-in yet (OAuth client credentials can come with the integration engine).
- The import-from-file fallback stays the Imaging watched folder and upload.
