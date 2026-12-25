# ADR 0105 – Research 1: studies and study visits (0.88.0)

## Status
Accepted (20 Dec 2026). Build-list E1 (study register), E2 (ethics and governance), E3 (research consent), E4 (eligible patients),
E5 (participant banner), E6 (study visits and billing split), E13 (Māori data sovereignty), E14 (publications). Lance 18 Dec: "great
just keep going through all of that"; 19 Dec: "yes please".

## Context
BrightPAS had de-identified reporting (0.27, licence "reporting") but nothing for running a study: which studies are open, whether
ethics is still current, who consented to which form, who is a participant when they turn up, which tests the sponsor pays for, and
how Māori data is governed.

## Decision
Two new licensed modules in one project, `BrightPAS.Modules.Studies`:

- **"studies" (schema `std`):** Studies (number ST00001, registry ANZCTR / ClinicalTrials.gov / EU CTR / ISRCTN with format checks and a
  link to the public entry, sponsor, principal investigator, status, consent form version, eligibility: age, sex and booked-procedure words,
  Māori data flag, CARE statement, governance group, banner note); Approvals (ethics, locality, Māori consultation, amendment, progress
  report – decided and end dates); Participants (study number, screening → enrolled → completed / withdrawn / screen failure, consent
  version, date, method, who took it, future contact, samples for future use, withdrawal scope: no more visits / no more data / remove
  everything); ContactPreferences ("happy to be contacted about research", per patient); Publications (DOI checked, Māori acknowledgement,
  results shared with participants and with iwi or the community).
- **Rules:** a study can only be set to Recruiting, and only enrol, with a current ethics and locality approval; a study using Māori data
  also needs a current Māori consultation and a CARE statement. Consent must be on the study's current form version; changing the version
  flags every enrolled participant for re-consent. Approvals ending within 60 days show as reminders (studies page and module set-up).
- **Eligible patients:** patients booked for theatre in the next N days (default 90) matching age, sex and procedure words. Participants
  already on the study and patients who said "no" to research contact are left out; test patients are listed last and marked. Every
  search is audited. It only suggests – the research team and clinicians decide who is approached.
- **Banner:** the patient record shows active participations (study, number, arm, investigator, contact, note, re-consent needed) and the
  research contact preference, which staff with patient edit rights can set.
- **"studyvisits" (schema `stv`, depends on studies):** protocol schedule (day after enrolment, window before/after, items each paid by
  Sponsor or Hospital with a price); visits are made at enrolment (copied from the schedule so later protocol changes don't rewrite
  history) and the due ones cancelled at withdrawal/completion. A visit done outside its window needs a note (protocol deviation). The
  billing split totals sponsor and hospital items done in a date range (download through SecureExportService). "Who pays" lists a
  patient's study items around a date so sponsor-paid work is not charged to the patient or insurer – finance can use it.
- **Māori data sovereignty report:** for each study using Māori data – consultation, CARE statement, governance group, participants and
  how many are Māori (HISO level-4 codes 21xxx), publications acknowledging Māori participation, and gaps.
- **Permissions:** studies.view / studies.enrol / studies.manage, studyvisits.record / studyvisits.manage. New role "Research
  coordinator" (all five + patient view + theatre view); System Administrator manages; Quality manager views; surgeons view and enrol;
  nurses view and record visits; finance can use who-pays (billing.view). Demo user `research` (Aroha Ngata).
- Patient merge moves participants, contact preference (a "no" on either record wins) and visits.

## Consequences
- Not done (honest limits): no live link to ANZCTR / ClinicalTrials.gov (numbers are checked and linked, details typed in); approvals
  reminders show on screen but are not emailed; eligibility uses booked procedures, age and sex only (no diagnoses or lab values); consent
  is recorded, not signed in BrightPAS (use e-consent / e-signature for the form itself); billing split is a report, not invoices to the
  sponsor (research finance is 0.89 E10).
- 0.89 Research 2 adds adverse events, trial medicines, biobank, research finance, sponsor exports, a trusted research environment and
  OMOP exports.
