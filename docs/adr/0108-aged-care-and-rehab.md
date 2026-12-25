# ADR 0108 – Aged care and rehabilitation (0.91.0)

## Status
Accepted (25 Dec 2026). Lance said "yes please" to starting aged care and rehab, the last item on the build list (interRAI assessments, rehab
goals, own module).

## Context
- New Zealand aged care homes must assess long-stay residents with interRAI. The age-related residential care agreement (D16) asks for an
  interRAI assessment in the six months before admission, an assessment and a nurse-written care plan within 21 days of admission, and an
  evaluation at least every six months or when the resident's condition changes.
- interRAI instruments are copyright. Any use needs a written licence from interRAI; software vendors normally pay royalties, sublicense
  each user and must build in interRAI's export routines (https://catalog.interrai.org/licensing). New Zealand homes already do the
  assessments in the approved interRAI software with trained assessors.
- The FIM is a trademark of Uniform Data System for Medical Rehabilitation and its assessors must be accredited (in Australia and
  New Zealand through AROC, the rehabilitation outcomes centre). Vendor terms are not published.
- Goal attainment scaling (Kiresuk and Sherman 1968) is a published method anyone can use.

## Decision
- **No licensed content in BrightPAS.** No interRAI or FIM questions, item wording, item codes or scoring. BrightPAS keeps the date, the
  assessor, the licensed system's own reference, and the results as that system reported them (name, score, flagged or not). For the FIM it
  keeps only the motor (13–91) and cognitive (5–35) totals from an accredited assessor's score sheet.
- **Aged care** (licence `agedcare`, schema `age`, page Aged care): residents with room, level of care, funding, NASC reference, admission
  agreement, doctor and attorney; every change of level kept with date and reason. Due list: first interRAI assessment 21 days, then 6 months;
  long-term care plan 21 days, review 6 months. A change in condition brings the next assessment forward to 10 days – that figure is our
  suggestion, not in the agreement. All periods are settings. Care plans have versions: a draft is signed by a nurse and then can't be changed.
  The plan screen lists areas the last assessment flagged that no line of the plan answers; the nurse decides.
- **Results by file:** a CSV with one line per result, matched on NHI, checked and shown before anything is saved; bad assessments are
  skipped with the reason. Typing results in is always possible.
- **Rehabilitation** (licence `rehab`, schema `reh`, page Rehabilitation): episodes (inpatient, day programme, community), the patient's
  goals in their own words, each scored −2 to +2 with a weight, and one goal attainment T-score
  (T = 50 + 10Σwx ÷ √(0.7Σw² + 0.3(Σw)²)); therapy sessions against a weekly minutes target; single-number outcome measures; team and family
  meetings; ending an episode needs every open goal scored. Outcomes report by condition, with a CSV.
- The two licences are separate and need nothing but the base system. Merging patients moves both records. Viewing a record is logged.
- Permissions: agedcare.view/write/sign/manage, rehab.view/write/manage, given to nurses, allied health, surgeons (view) and quality managers.

## Not done (honest limits)
- No interRAI assessment inside BrightPAS and no live link to the national interRAI system: that needs a vendor licence from interRAI
  (contracts@interRAI.org) and an agreement with whoever runs the national system. The CSV layout is BrightPAS's own, not an official interRAI
  export format.
- No AROC data submission file (it needs the 18 FIM items); the outcomes CSV is our own layout.
- No residential care subsidy claims, weekly fees or resident trust accounts.
- The rules follow the published agreement text; an aged care provider should confirm them before use.
