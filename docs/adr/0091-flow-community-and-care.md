# ADR 0091 – Flow, community and care: command centre, home care, end of life, pastoral care (0.74.0)

## Status
Accepted (13 Dec 2026). Build list 0.74 (B8 command centre, B11 home care and virtual wards, B6 end of life, F7 organ donation, F8 chaplaincy and volunteers, F9 feedback surveys).

## Context
Larger hospitals run a patient flow command centre (live capacity and an escalation level), care for some patients at home on virtual wards, and need end-of-life records (advance care plans, resuscitation decisions, deaths, the mortuary, donation referrals) and pastoral care (chaplaincy, volunteers, compliments and feedback). BrightPAS already has bed management (0.55), ED (0.54), outpatients (0.56) and the complaints register in quality.

## Decision
- **One project, four modules** (`BrightPAS.Modules.Care`), each its own licence and schema: `flow` (flow), `community` (comm), `endoflife` (eol), `pastoral` (pastoral). Scripts 74-community.sql, 74-endoflife.sql, 74-flow.sql, 74-pastoral.sql.
- **Command centre** (`Web/Integration/CommandCentre.cs`): one view of beds (occupancy, free, due home today, past expected discharge, waiting for a bed), ED (in department, waits and stays over target), today's clinics and home care, each shown only when that module is licensed and limited to the user's hospitals (0.68). BrightPAS **suggests** a level – Critical at 95%+ occupancy or 5+ ED patients over target, Pressure at 90% or 3+, Busy at 85%, any bed wait or any ED patient over target – and the duty manager **sets** it with a reason and actions (history kept).
- **Home care and virtual wards:** one active programme per patient (virtual ward or home care) with a plan and escalation plan; planned visits and phone or video calls; home readings with fixed warning limits (heart rate under 40 or over 120, SpO₂ under 92%, temperature under 35 or 38+, breathing under 8 or over 24, systolic under 90 or over 180). Escalate to hospital, back to home care, or discharge.
- **End of life:** one advance care plan per patient (wishes, preferred place, spokesperson, where the signed copy is); resuscitation decisions (for or not for CPR, limits, reason, who it was discussed with, review date) – a new one replaces the active one and a death ends it; one death record per patient (time, place, expected, verified, coroner); mortuary register (in, place, certified by, released to; a coroner's case needs the coroner's release); organ, tissue and eye donation referrals with outcome. Porters (Support services role) get `endoflife.mortuary` only – the register, not the clinical record.
- **Pastoral:** chaplaincy requests (urgent first, visits recorded by chaplains), volunteer register with safety check expiry (no hours logged once expired) and hours this year, compliments and survey responses (rating 1–5, would recommend) with totals by area. Complaints stay in quality.
- Permissions: flow.view/manage; community.view/write; endoflife.view/write/mortuary; pastoral.view/request/manage. Route for feedback is `/api/pastoral/responses` (no "/feed" routes – calendar feed rule).

## Consequences
- The suggested level is a prompt, not a rule; hospitals agree their own escalation plan.
- Home device feeds (Bluetooth oximeters etc.) can later post readings the same way as nurse call wearables; today readings are entered by staff or the patient over the phone.
- Death registration with the national registry, and a patient-facing feedback form, are later work.
