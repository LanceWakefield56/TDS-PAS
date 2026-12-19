# ADR 0089 – Surgical and clinic packs (0.72.0)

## Status
Accepted (13 Dec 2026). Build list 0.72 (A: surgical packs; F5: dental and physiotherapy notes).

## Context
Lance wants every specialty covered. The surgical and clinic specialties mostly need a few structured forms and validated scores on top of what theatre, endoscopy, outpatients and the eMR already do – not whole new modules each.

## Decision
- **One licence, one schema:** module `packs` (schema `pack`, script 72-packs.sql, project `BrightPAS.Modules.Packs`). Menu "Specialty packs" (`/packs`, API `/api/packs`).
- **Packs are defined in code** (`PackCatalogue`): each pack has forms; each form has fields (number, choice, tick or text, with ranges) and its own scoring. The page builds the pop-up forms from the catalogue, so a new pack needs no new screen.
- **Twelve packs:** gynaecology (pre-op pregnancy check, POP-Q stage); general surgery (Clavien-Dindo complication grade); endoscopy (Boston Bowel Preparation Scale, caecum reached, withdrawal time under 6 minutes); urology (IPSS with quality of life); orthopaedics (Oxford knee and hip scores, 0–48 bands); ENT (SNOT-22); eye (Snellen vision, eye pressure over 21 and 30 or more, below 6/12 in both eyes); plastics (flap check: colour, capillary refill 1–2 s, temperature, turgor, Doppler); vascular (ABPI per leg using the higher arm pressure, bands at 0.5/0.8/0.9/1.3); paediatrics (paracetamol 15 mg/kg up to 1 g, ibuprofen 10 mg/kg up to 400 mg, warnings under 3 months, under 5 kg and 16 or over); dental (FDI tooth chart, DMFT); physiotherapy (pain, Timed Up and Go over 13.5 s, knee bend).
- **One table for records** (`pack.Records`: answers as JSON, score, result, warnings, note) and `pack.Settings` to turn packs off. Packs are on unless turned off.
- Permissions: packs.view, packs.record (nurses, doctors, anaesthetists, allied health), packs.manage (turn packs on or off).
- BrightPAS suggests; clinicians decide. Warnings never block saving.

## Consequences
- Questionnaire wording for Oxford knee/hip, SNOT-22 and IPSS belongs to the authors; each hospital checks its licence to use them. BrightPAS records item scores with short labels.
- Later: more forms per pack, a form designer link (Forms module) for local packs, pack results on the patient summary, outcome reports (e.g. Oxford score before and after joint replacement).
