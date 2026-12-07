# ADR 0071 – Emergency department (ED) module

Status: accepted (release 0.54.0, 7 December 2026)

## Context
First item of the build list (section A), approved by Lance 6–7 Dec 2026. BrightPAS is sold to full hospitals, which need an emergency
department board: who is in the department, how urgent they are, where they are, how long they have waited and against which target.

## Decision
1. New licensed module **ed** (schema `ed`, script `54-ed.sql`, project `BrightPAS.Modules.Ed`). Off unless licensed.
2. **Attendance** (`ed.Attendances`): number ED000001…, patient, optional site, arrival time and mode (walk-in, ambulance, helicopter, police,
   referral, other), presenting complaint, triage category 1–5 (re-triage audited), bay, clinician, seen at/by, decision to admit (team/ward),
   outcome (discharged, admitted, transferred, left without being seen, left against advice – note required, died – note required), departed.
   One open visit per patient. A patient must be triaged before seen, and seen before admitted, discharged, transferred or died.
3. **Targets** (`ed.Settings`): triage scale name and longest wait per category (default Australasian Triage Scale 0/10/30/60/120 min),
   time-in-department target (default 6 h), bays list (bay can hold one patient). Other countries change the numbers (e.g. UK MTS, US ESI).
4. **Board** `/ed`: category 1 first, then not yet triaged (flagged after 10 min), then categories 2–5; flags wait over target and stay over
   target. **Figures:** attendances, % within stay target, median stay, left without being seen, admitted, seen in time per category.
5. Permissions `ed.view`, `ed.arrive` (reception), `ed.write` (nurses, doctors), `ed.manage`. Patient merge moves visits. Every action audited.

## Not yet
Link to bed management/ADT (0.55) so "Admitted" creates the admission; ED notes and orders (order entry, build list B1); ambulance
pre-alerts; national ED returns (NNPAC/ECDS/NNAP); per-hospital boards beyond the site filter.
