# ADR 0055 – Nursing workforce and ward care

Status: Accepted (0.39.0)

## Context
Lance asked (29 Nov 2026) what BrightPAS could take from TrendCare (a hospital nursing workforce product) as inspiration only – no copying of its names, wording or screens. After reviewing its 12 module pages, the agreed set for a day-surgery unit was: nurse staffing per list (needed against rostered, with skills on shift), a shift handover sheet, staff training/competency records and confidential staff health/HR, a day-capacity and late-discharge report, nursing pathways per procedure with variances, patient food orders and a kitchen sheet, and equipment lent to patients. Allied health and specialist nurse registers were left out (TDS has neither service).

## Decision
- New licensed module **nursing** ("Nursing workforce and ward care"), project `BrightPAS.Modules.Nursing`, schema `nursing`. Screen **Ward & nursing** under Day of surgery, tabs by permission.
- **Staffing is worked out, not entered.** Patients' timelines come from the theatre lists (session start + list order, or real theatre in/out times): admitted a set time before, stage-1 recovery and ward stay by anaesthetic type, extra care for age ≥ 80 (setting) or a ticked flag. Each half hour gets theatre, stage-1 and ward nurse needs (ratios in Settings, minimum on the floor) and is compared with nurses and managers rostered (approved leave taken off), plus anaesthetic technicians. Warnings say which half hours are short, when ward places run out, and when no one on shift holds a current record showing a needed skill (Recovery, Sedation, Endoscopy – checked only if TDS has a record type showing that skill). BrightPAS suggests; the nurse in charge decides.
- **Handover sheet** for a day: every patient on the lists with alerts, food order, outstanding pathway steps and loans, and notes in ISBAR parts (situation, background, assessment, recommendation) by area and priority. Notes can be ongoing (carry to later days until ended). Urgent notes need acknowledging by a nurse other than the writer. Every view is audited.
- **Food and drink** per booking (diet, texture, extras, notes, nil by mouth). Kitchen sheet with allergies from the patient's alerts; "served" refused while nil by mouth. Requiring an order for everyone is a gate, off by default.
- **Discharge plans**: expected home time (worked out or set), a delay reason when late; capacity report by day, late reasons, late by surgeon, stay by anaesthetic, average patients in the unit per hour.
- **Pathways** are versioned templates; only drafts change, a second person approves, approving retires the previous version. A patient's pathway keeps the version it started on. Steps are marked done / not done (with a cause) / not applicable; extra actions can be added; completing needs every required step marked. Variance report by cause and step, and pathways left unmarked after discharge. A plain-words patient copy prints.
- **Staff records** against roster staff: record types (registration, training, competency, review…) with renew months, roles that must hold them and an optional skill. Due list: current, due soon (setting, 60 days), overdue, missing. Expiry from achieved date + months (29 Feb + 12 months → 28 Feb). Sick-leave and hours/training-cost summaries from the roster.
- **Staff health** is separate (own permission "Staff health (confidential)", roster manager only by default); every read is audited.
- **Loans**: items with a unique asset tag, lend to a patient (optionally an episode) with a due-back date, take back with condition, withdraw/restore. Overdue first.
- Patient merge moves handover notes, food orders, discharge plans, pathways and loans. Reporting FKs to patients, bookings and roster staff.

## Consequences
- Staffing numbers are only as good as the lists and roster; they are guidance, not a safe-staffing tool, and the ratios need clinical sign-off before use.
- No new outside connection; nothing needs an import fallback.
- Permissions: Nurse view/write, Manage (settings, pathways approve, restore), Staff records, Staff health. Nurse role gets view/write; Roster manager (nurse manager) gets manage, staff records and staff health; Quality manager view; System administrator manage.
