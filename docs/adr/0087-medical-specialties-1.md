# ADR 0087 – Medical specialties 1: maternity, intensive care, oncology, mental health (0.70.0)

## Status
Accepted (13 Dec 2026). Build list 0.70 (A: specialty modules, first group).

## Context
Hospitals beyond day surgery need specialty records: maternity, intensive care, cancer care and mental health. Each is bought separately, so each needs its own licence, but they share helpers (scores, dose maths).

## Decision
- **One project, four modules** (`BrightPAS.Modules.Specialties`), each with its own licence id and schema: `maternity` (mat), `icu` (icu), `oncology` (onc), `mentalhealth` (mh). Scripts 70-icu.sql, 70-maternity.sql, 70-mentalhealth.sql, 70-oncology.sql. Menus: Maternity, Intensive care, Oncology, Mental health.
- **Clinical maths** in `ClinicalMaths` (pure code, unit tested): due date = last period + 280 days; gestation weeks+days; antenatal warnings (BP ≥140/90, severe ≥160/110, pre-eclampsia with protein from 20 weeks, fetal heart outside 110–160, fundal height ±2 cm from 24 weeks, reduced movements); birth warnings (PPH ≥500/≥1000 mL, preterm, birth weight <2500/>4500 g, Apgar <7 at 5 min); SOFA (Vincent 1996) from the day's worst values; Mosteller body surface area with doses capped at 2.2 m²; HoNOS total (12 items, 9 = not known).
- **Maternity:** pregnancies (one current per woman), antenatal visits, births (pregnancy moves to Delivered), close record with reason; caseload with last warnings; births in the last 30 days.
- **ICU:** admit to a bed (one stay per patient, one patient per bed), daily SOFA (one per day), fluids in/out with today's balance (NZ day), discharge or death. Board shows rising SOFA.
- **Oncology:** regimen library (fixed once any plan uses it; save under a new name); plans copy the regimen and work out BSA; a **second clinician must check** a plan before the first cycle (the prescriber can't check their own); cycles with dose %, delays and toxicity grade (reasons required); MDT discussions; cycles due list.
- **Mental health:** episodes per team with legal status (compulsory status needs a review date), observation level, key worker; risk assessments (High needs a safety plan; review within 90 days); HoNOS at admission, review, discharge; leave (up to 28 days) and return; caseload shows legal review due, risk review overdue, no risk assessment and late returns.
- Permissions: maternity.view/write, icu.view/write, oncology.view/prescribe/give/manage, mentalhealth.view/write. Nurses record in all four and give chemotherapy; surgeons/doctors also prescribe; anaesthetists record ICU; system administrators keep the regimen library.
- BrightPAS suggests; clinicians decide. Warnings never block saving.

## Consequences
- Warning limits and regimens need local clinical sign-off. Legal statuses start with NZ Mental Health Act wording; other countries type their own.
- Later work: CTG and partogram, baby registration as a patient, ventilator and pump feeds into ICU, chemotherapy pharmacy worklist and dose banding, Mental Health Act forms per country.
