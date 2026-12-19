# ADR 0081 – Public health, infection prevention and control, and immunisation

Status: accepted (release 0.64.0, 12 December 2026)

## Context
First release of the grouped build list (Lance, 12 December 2026): public health reporting (section A), infection control (B5) and
immunisation registers (B10). Hospitals must tell the health authority about notifiable diseases within set times, track alert organisms,
isolation and outbreaks, and send the vaccines they give to the national immunisation register. These share patients, wards and the
health authority, so they are one licensed module.

## Decision
1. New licensed module **publichealth** (schema `ph`, script `64-publichealth.sql`, project `BrightPAS.Modules.PublicHealth`). Off unless licensed.
2. **Notifiable conditions** (`ph.Conditions`) with how fast to notify (immediately – 1 hour, within 24 hours, within 7 days) and the
   isolation precautions. Starter lists for New Zealand, Australia and the United Kingdom (to be checked against the current schedule).
3. **Notifications** (`ph.Notifications`, numbered PH-000001…): patient, condition, suspected / probable / confirmed, onset, due time.
   Recorded as notified by file, phone (the person spoken to is required), email or online form; then acknowledged, or withdrawn with a
   reason. Overdue drafts are listed. The notification file (CSV, secure export) holds drafts for real patients only – test patients are never sent.
4. **Infection control** (`ph.Infections`): organism, colonised or infected, hospital-acquired, site, ward. Isolation with contact, droplet
   or airborne precautions raises an infection alert on the patient (switchable), removed when isolation ends or the organism is cleared
   (a reason is required). **Outbreaks** (`ph.Outbreaks`) group cases; closed outbreaks take no new cases.
5. **Contact tracing** (`ph.Contacts`): with bed management licensed, patients who were on the same ward between N days (0–30, default 7)
   before the organism was found and the start of isolation are listed from the admission and bed-move history; each gets a screening
   result. Without bed management, contacts can be added through the API.
6. **Immunisations** (`ph.Vaccines`, `ph.Immunisations`): dose checked against the vaccine's number of doses, no future dates, batch
   required and not expired for doses given here, no duplicates. Doses given elsewhere are history only. Doses given here to real patients
   are sent to the national register (NIR, AIR, NIMS…) as a CSV file; the register's answer file (accepted with reference, or rejected
   with the reason) is read back; a rejected dose is corrected and sent again.
7. Permissions `publichealth.view/notify/infection/immunise/manage`. Nurses notify and immunise; surgeons and anaesthetists notify; quality
   managers do infection control; system administrators manage. Patient merge moves all records.

## Consequences
- Direct electronic links (EpiSurv, NIR API, AIR web services) come later through the integration engine; files are the fallback that always works.
- Condition lists and vaccine codes need checking per country and keeping up to date by the hospital.
