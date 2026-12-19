# ADR 0088 – Medical specialties 2: renal dialysis, blood bank, cardiology, general medicine (0.71.0)

## Status
Accepted (13 Dec 2026). Build list 0.71 (A: specialty modules, second group).

## Context
The second group of medical specialties: dialysis units, hospital blood banks, cardiology and the smaller medical specialties. CSSD is already covered by the Assets module (trays, washer and steriliser loads, release, issue to a patient for traceability), so no new CSSD module is needed.

## Decision
- **One project, four modules** (`BrightPAS.Modules.Medicine`), each with its own licence and schema: `renal` (ren), `bloodbank` (bb), `cardiology` (card), `medicine` (med). Scripts 71-bloodbank.sql, 71-cardiology.sql, 71-medicine.sql, 71-renal.sql. Menus: Renal dialysis, Blood bank, Cardiology, Medicine scores (`/medscores`, API `/api/medscores` – `/api/medicine` would clash with the medicines module prefix).
- **Maths** in `MedicineMaths` (pure code, unit tested): URR; single-pool Kt/V (Daugirdas II); dialysis warnings (gain >4%, ±1 kg from dry weight, URR <65%, Kt/V <1.2, BP); ABO/RhD compatibility per product (red cells, plasma/cryo reverse, platelets RhD only); reaction signs (temperature ≥39 or +1.5, pulse +30, systolic −30 or <90, breathing ≥30); CHA₂DS₂-VASc, HAS-BLED, HEART; LVEF warnings; CURB-65, ABCD², Child-Pugh, eGFR CKD-EPI 2021 (no race term), Wells PE.
- **Renal:** one dialysis record per patient (type, access, dry weight, days, shift, chair, status); one session a day; today's list from the weekday plus anyone already dialysed today.
- **Blood bank:** group and screen valid 72 hours; a later sample with a different group blocks issue (wrong blood in tube); stock with expiry; issue offers compatible units only; **bedside check by two different people**, reading the patient's NHI or MRN and the unit number, must match before the transfusion starts; observations with reaction signs; complete, stop (reason) or return unused; discard with reason.
- **Cardiology:** tests and procedures (ECG, echo, exercise, Holter, angiogram, PCI, pacemaker, ICD, cardioversion, ablation) with LVEF and AF warnings; implanted devices with MRI-conditional flag and next check; scores saved with advice.
- **General medicine:** scores worked out from the patient's age and sex, kept in the record.
- Permissions: renal.view/write; bloodbank.view/lab/transfuse (laboratory scientists receive, group, issue; nurses and doctors give); cardiology.view/write (doctors write); medicine.view/score.
- BrightPAS suggests; clinicians decide. Warnings never block saving, except the blood safety checks (compatibility, expired sample, bedside identity), which are hard stops by design.

## Consequences
- Blood bank rules (sample validity, products, special requirements) need sign-off by the transfusion service; interfaces to blood service stock systems and analysers are later work (stock can be entered by hand or barcode scanner meanwhile).
- Later: dialysis machine feeds, home dialysis, ECG file import, cardiac rehab, more medicine scores.
