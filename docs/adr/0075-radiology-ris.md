# ADR 0075 – Radiology information system (RIS)

Status: accepted (release 0.58.0, 8 December 2026)

## Context
Fifth item of the build list (section A). The imaging module (PACS, 0.37) stores and shows images and holds simple imaging requests
and a free-text report. A radiology department also needs the workflow around the images: orders with a clinical question, vetting by a
radiologist, booking into rooms, the examination record (dose, contrast, pregnancy check), structured reports, critical results and
reporting turnaround.

## Decision
1. New licensed module **radiology** (schema `ris`, script `58-radiology.sql`, project `BrightPAS.Modules.Radiology`). Off unless licensed.
2. **Imaging rooms** (code, name, DICOM modality, optional site) and an **examination list** (code, name, modality, body part, room
   minutes, contrast). Modalities DX, CR, CT, MG, RF, XA, NM, PT (ionising) and US, MR, OT.
3. **Orders** (`ris.Orders`, accession RA000001…): patient, examination, priority (routine, urgent, immediate), from (inpatient,
   outpatient, ED, theatre, outside referrer), clinical question (required), referrer. One open order per patient and examination.
   Requested → **vetted** by a radiologist (accept with an optional protocol, or not accepted with a reason; vetting can be switched off)
   → **booked** into a room of the same modality with no overlap (rebooking moves it) → **arrived** → **examination done** by the
   radiographer (dose and unit, contrast – a note is needed when not usual for the examination, pregnancy check) → **reported** by the
   radiologist (findings and conclusion required; a critical result must record who was told, with the time) → **addenda** (time-stamped,
   never changing the report). Cancel with a reason until the examination is done.
4. **Pregnancy check** (setting, on by default): ionising examinations for people of birth sex female aged 12–55 need "not pregnant"
   or "pregnant/possibly pregnant – radiologist agreed" recorded before the examination. BrightPAS asks; staff decide.
5. **Reporting worklist** ordered by overdue first, then time left; targets per priority (default routine 48 h, urgent 4 h, immediate 1 h).
   **Figures:** ordered, done, reported, not accepted, cancelled, critical results, median wait from order to examination, median time to
   report, reports over the target, orders by modality and priority.
6. **PACS link** (`Web/Integration/RisPacsLink.cs`, only when both modules are licensed): booking an order makes the imaging request (it
   appears on the modality worklist) once, and the order keeps that accession so the images file to the patient.
7. Permissions `radiology.view`, `.request` (doctors, nurses), `.book` (reception, radiographers), `.perform` (radiographers),
   `.report` (radiologists: vet and report), `.manage`. New default roles **Radiographer** and **Radiologist**; demo accounts
   `radiographer` and `radiologist`.

## Not yet
Report templates and voice dictation (scribe), structured reporting (RadLex/DICOM SR), HL7 ORM/ORU to outside RIS/PACS through the
integration engine, peer review of reports, dose registry export, rooms' opening hours and slot templates, contrast reactions record,
patient preparation letters, per-hospital separation beyond the site field.
