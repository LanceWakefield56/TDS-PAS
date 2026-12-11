# ADR 0073 – Outpatients and telehealth

Status: accepted (release 0.56.0, 8 December 2026)

## Context
Third item of the build list (section A). Full hospitals run outpatient clinics – new and follow-up visits, in person, by video or by
phone – and need to see the clinic day, who did not attend, who is due back, and turn a clinic outcome into the next step.

## Decision
1. New licensed module **outpatients** (schema `opd`, script `56-outpatients.sql`, project `BrightPAS.Modules.Outpatients`). Off unless licensed.
2. **Clinics** (code, name, specialty, clinician, location, optional site, default mode, minutes for new and follow-up visits) and
   **sessions** (date, start/end, clinician). Sessions in one clinic may not overlap; cancelling a session cancels its booked
   appointments and is refused once any patient has been seen.
3. **Appointments** (`opd.Appointments`, OP000001…): new / follow-up / procedure, in person / video / phone. Free times are worked out
   from the session and visit length; a time already taken is refused. Status Booked → Arrived (in person, on the day) → In consult →
   Completed, or Did not attend / Cancelled (with reason). Every step audited.
4. **Telehealth:** video visits get a private room id; the link is built from an admin template (`https://…{room}`, must be https).
   No video service is bundled – the hospital uses its own (Teams, Zoom, Healthdirect, etc.). Opening a link is audited.
5. **Outcome** on completion: discharged, follow-up in N weeks (shows under Follow-ups due), added to waiting list, admission requested,
   referred on. **Beds link** (`Web/Integration/ClinicBedsLink.cs`, only when both modules are licensed): "admission requested" raises
   a bed request with source Clinic.
6. **Figures:** appointments, attended, did-not-attend rate, video and phone share, new-to-follow-up ratio, outcomes.
7. Permissions `outpatients.view`, `outpatients.book` (reception), `outpatients.clinical` (nurses, doctors), `outpatients.manage`.

## Not yet
Referral triage and waiting-list priority (comes with the national returns), SMS/email reminders for clinic visits through messaging,
patient check-in kiosk, built-in video, clinic letters from templates, per-hospital clinic templates (weekly patterns).
