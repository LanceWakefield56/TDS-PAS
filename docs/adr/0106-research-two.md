# ADR 0106 – Research 2: trial safety, trial medicines, biobank, research finance, research data (0.89.0)

## Status
Accepted (20 Dec 2026). Build-list E7 (adverse events), E8 (trial medicines), E9 (biobank), E10 (research finance), E11 (sponsor exports
and monitor access), E12 (trusted research environment) and D10 (OMOP exports). The last release on the build list. Lance 18 Dec:
"great just keep going through all of that"; 19 Dec: "yes please".

## Context
0.88 gave the study register, consent and study visits. A hospital running drug or device trials also has to report adverse events on
time, keep trial medicines apart and blinded, track research samples against consent, bill the sponsor for the work done, and give
sponsors, monitors and researchers data without giving away more than they need.

## Decision
Five new licensed modules in the Studies project (`BrightPAS.Modules.Studies`), each needing "studies":

- **"trialsafety" (schema `tsaf`):** adverse events (AE00001) for enrolled participants: onset, when the site first knew, severity, serious
  (and why), causality (not related → definite), expected or not, outcome, action, regulator (Medsafe, TGA, MHRA, FDA, EMA). A SUSAR is
  serious, causality possible or more, and unexpected. Clocks from when the site knew: sponsor 24 hours for any serious event; regulator 7
  days (death or life-threatening) or 15 days for a SUSAR; ethics committee 15 days. Reports sent (sponsor / regulator / ethics, follow-ups)
  are recorded; overdue ones are flagged. A plain report text (study number only) is made for the sponsor's or regulator's form –
  BrightPAS keeps the clocks and the record, the sponsor's own system still sends.
- **"trialmeds" (schema `tmed`):** trial kits received by kit number (never mixed with hospital pharmacy stock), a blinded label that is the
  same for every arm and the real treatment hidden; dispense a kit to an enrolled participant, returns with units back, destroy with a
  reason; a temperature excursion quarantines the in-stock kits at that place until the sponsor decides (back in stock or destroyed);
  emergency unblinding needs a clinical reason, shows the treatment and is logged and audited; accountability counts.
- **"biobank" (schema `bio`):** samples (barcode made if blank) by freezer / rack / box / position, one sample per position; every move
  (stored, out, used, shipped, destroyed) logged. A sample kept for future research needs the participant's "samples for future use"
  consent. When a participant withdraws with "remove everything" (or withdraws without future-use consent) their samples are flagged
  "to destroy" at once (the withdrawal endpoint runs the consent check) and can then only be destroyed.
- **"researchfinance" (schema `rfin`, also needs studyvisits):** budget lines (per participant, per visit, fixed, overhead) each charged to
  the sponsor or a named grant; budget against sponsor- and hospital-paid work done; sponsor invoices (RI00001) made from the sponsor-paid
  study visit items done in a period – each item once (cancelled invoices free their items); draft → sent → paid / cancelled.
- **"researchdata" (schema `rdat`):** sponsor exports – REDCap import CSV and CDISC ODM 1.3.2 XML, by study number only, through
  SecureExportService (encrypted). Outside monitors: a user with the new role "Research monitor" (only permission researchdata.monitor) is
  granted one study until a date (at most two years); they see participants by study number, initials and year of birth, every look
  audited; grants can be revoked. Trusted research environment: a researcher asks for a project (title, purpose, ethics reference), someone
  else approves it with an end date; the researcher then runs counts only – by one to three of age band, sex, region, procedure, year, arm,
  participant status – for study participants or theatre cases; groups under 5 show as "<5" and are left out of the total. OMOP CDM 5.4
  export (person, observation_period, visit_occurrence, procedure_occurrence + README) for theatre cases in a period, with made-up person
  numbers and test patients left out.
- **Permissions:** trialsafety.view/record/report; trialmeds.view/dispense/manage/unblind; biobank.view/collect/manage;
  researchfinance.view/manage; researchdata.export/monitor/analyse/manage. Research coordinator gets everything except unblind, monitor and
  research data manage; nurses view and record AEs and collect samples; surgeons view and record AEs, view kits and unblind; pharmacists
  run trial kits and unblind; laboratory scientists run the biobank; finance runs research finance; the privacy officer manages research
  data (monitor grants, project approval, OMOP); System Administrator views and manages research data; Quality manager views AEs. Demo user
  `monitor` (Sam Patel, Research monitor).
- Patient merge moves adverse events, kits and samples. Demo data: a mild expected AE, a SUSAR sent to the sponsor (Medsafe clock running),
  six kits (two dispensed), three samples, a budget with a grant line, sponsor invoice RI00001, a monitor grant and an approved project.

## Consequences
- Not done (honest limits): no electronic submission to Medsafe/TGA/MHRA/FDA or the sponsor's safety system (clocks and records only); no
  MedDRA coding of event terms; no interactive web response system (IWRS) – kits are picked by hand and randomisation is the sponsor's;
  no temperature logger feed (excursions typed in); no freezer temperature monitoring or label printing for samples; sponsor invoices are
  not sent to Xero/ERP automatically; REDCap/ODM exports are files, not live API pushes; the trusted research environment gives counts only
  (no record-level analysis or code); OMOP covers persons, visits and procedures only (no conditions, drugs or measurements yet).
- This completes the build list (0.58 → 0.89).
