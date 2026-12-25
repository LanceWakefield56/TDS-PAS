# ADR 0097 – Blood tests, booking and the training suite (0.80.0)

## Status
Accepted (18 Dec 2026). Lance (16 Dec): add all the blood test and booking gaps first in 0.80; (14 Dec) "a full training suite that offers interactive and demonstration tutorials and training, along with perhaps some testing of ability at the end". Lance (18 Dec): "ok, let carry on". The old 0.80 was too big for one release, so it was split: e-signature, contact centre, ONC readiness and the G gaps move to 0.81 and everything after moves on by one.

## Context
0.59 LIS handles the hospital's own laboratory, and results from outside labs come in through the labs inbox. Nothing sent requests out: no NZ-style request form, no tube labels, no electronic order, no copies to the GP, no standing orders. Patients and specialists' rooms could not book free clinic times themselves, and cancelled times were lost. 0.79 training had courses with quizzes but nothing that taught people the real screens.

## Decision
**Lab requests (licence `labrequests`, schema `lreq`, project Modules/LabRequests):**
- Laboratories (Awanui, Medlab, own lab…) with how they receive requests: print, HL7 file to a folder, or the hospital's own LIS. Request sheets: a standard NZ sheet (26 tests with tube types) and custom sheets imported from CSV.
- Request: patient, requester with HPI CPN, who pays (public, private, ACC claim number, insurer approval, overseas visitor), tests, urgent/fasting, clinical notes, up to 5 copies of results. Number RQ000001 printed as a Code 128 barcode on the form (PDF, protected like every export) and on the tube labels (Zebra printer or browser print).
- Sending: HL7 v2.4 ORM^O01 file written safely (temp file then rename) to the laboratory's folder, or straight into the LIS for the own lab.
- Results: ORU results arriving in the labs inbox are matched by the request number (never to a different patient). Copies are listed for printing or sending; a clinician releases results to the patient portal (and can take them back).
- Standing orders (for example monthly INR) with due and overdue on a recall list; "make due requests" creates the next request.
- LIS (0.59) gains reference ranges by age and sex, delta checks (percentage change from the last result) and test panels.

**Booking (licence `selfbook`, schema `sbk`, needs outpatients):** clinics opened for online booking with days ahead, minimum notice and new/follow-up rules; patients book from the portal (at most 3 future online bookings), specialists' rooms book by NHI + date of birth + family name (all three must match; rooms can't search patients). Both off by default. Short-notice list: patients who can come at short notice (clinic or theatre, weekdays, notice hours); cancelled clinic times in the next 7 days are matched to the list; offers are recorded and an accepted clinic offer books the time.

**Training suite (extends licence `training`, schema `lms`):**
- In-screen tutorials (`components/Tour.tsx`, catalogue in `TrainingSuite.cs`): steps point at real controls (CSS selector + visible text). Four modes: **Show me** (a demo that moves through the steps itself, opening screens and windows), **Guide me** (the control is highlighted and each step is checked as the person does it), **Practice** (the same, with the practice patient – the first test patient, NHI starting Z), **Test** (no hints, no highlight). Tutorials never press Save, Send or Book. 10 tutorials: getting around, find a patient, lab request, clinic day, short-notice list, bed board, ED board, report something suspicious, your training, staff accounts. Tutorials for unlicensed modules are hidden.
- Learning paths by role: everyone's items (demo, getting around, report suspicious, starter courses, basics test) then the role's tutorials and tests.
- Ability tests (Basics, Front desk, Ward and ED nursing, System administration basics): hands-on tasks done in test mode plus a quiz (choices shuffled per person, answers never sent to the browser). Pass = at least 80% with every task done. Retakes allowed (optional wait in hours). A pass gives a certificate number (CERT-000001) and a PDF certificate, valid for a set number of months (default 24).
- Manager view (training.manage): per person, learning path done of total, certificates, tests not passed, last activity; recent tests with certificate downloads.

## Not done, and why
- **HealthLink eOrder:** needs HealthLink's own connection agreement; orders go as HL7 files the lab or HealthLink agent picks up.
- **Recall reminders by text:** the recall list shows due and overdue standing orders; sending reminders uses the existing reminders module by hand.
- **Theatre short-notice offers** are recorded; the theatre booking is still made by the booker. Online self-booking covers outpatient clinics only.
- **Own-lab results** are filed by the LIS link; copies to the GP are only listed for outside-lab results.
- **Tutorial marking** relies on the browser reporting each step. It shows the person can use the screens; it is not proof against someone who deliberately fakes it, and it does not replace supervision or clinical competency sign-off.
- **Watch-me videos** are live demos on the screens rather than recorded videos (they stay right when screens change).
- Tutorials are written for the standard screens and roles; a hospital can't edit them yet.
