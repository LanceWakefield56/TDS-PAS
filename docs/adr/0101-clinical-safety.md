# ADR 0101 – Clinical safety (0.84.0)

## Status
Accepted (19 Dec 2026). Lance (16 Dec) approved the sweep gaps G4, G6, G7 and G10; (18 Dec) "great just keep going through all of that". They form 0.84, split from the old 0.83.

## Context
Home medicines were noted on paper and not checked again at discharge. Family violence screening and restraint were recorded in free-text notes with no register, timed checks or debriefs. Wound photos were taken on personal phones. Theatre use was judged by feel; the in/out times recorded on each case were not used.

## Decision
New project `Modules/Safety` with four licences, each off until licensed (NZ behaviour unchanged):
- **medrec** (schema mrec): home medicines with their source; admission and discharge reconciliation where every active home medicine needs continue/change/withhold/stop and a change, hold or stop needs a reason; at least one source ticked (report counts single-source checks). Gaps against prescribing orders (when licensed) are shown, never fixed. A discharge reconciliation updates the home list and gives a discharge medicines list. File import (pharmacy history or GP list).
- **safeguarding** (schema sg): family violence and child protection screens (asked or why not, disclosure, risk, actions; high risk needs a referral). Notes are encrypted; only `safeguarding.view` (Quality manager by default) reads them; every view is audited. A medium/high-risk disclosure adds a plain Safety alert that says nothing about what was said. Screens due = patients on a theatre list in the next 7 days, aged 16+ by default, not screened in 12 months. Restraint and seclusion register (NZS 8134): reason, less restrictive options tried and who authorised are required; timed checks flagged overdue; debrief after every event; counts-only reports and an encrypted register download.
- **clinicalphotos** (schema cph, route /api/photos – "ical" in a route trips the calendar-feed test): photos from a phone/tablet browser, shrunk on the device, JPEG/PNG only, EXIF/XMP/text chunks removed on the server, encrypted, SHA-256 kept; consent recorded; wounds tracked by size with a trend; photos are withdrawn with a reason, never deleted; every view audited.
- **theatreutil** (schema tu): utilisation from the theatre list's own in/out times – scheduled vs used, late start (after a grace), overrun, unused, turnaround, on-the-day cancellations, by list/surgeon/theatre; delay reasons; suggested list order (latex allergy first, children and diabetes early, infection last, general/regional before local, longest first) with predicted finish from the procedure's median real time (3+ cases in a year). Staff choose whether to apply it, and only before the list starts.

## Consequences
- No electronic link to NZePS or GP systems for home medicines yet (file import instead).
- Safeguarding referrals are recorded, not sent; Oranga Tamariki and police contact stays by phone/form.
- Photo trends rely on staff measurements; no automatic wound measurement from the picture.
- List-order rules are general; clinicians decide.
