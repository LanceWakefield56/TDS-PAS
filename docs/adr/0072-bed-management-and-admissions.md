# ADR 0072 – Bed management and admissions (ADT)

Status: accepted (release 0.55.0, 8 December 2026)

## Context
Second item of the build list (section A). Full hospitals need to know every bed's state, who is in it, who is waiting for one, and to
record admissions, moves and discharges (the ADT events other systems depend on). ED (0.54.0) already records a decision to admit.

## Decision
1. New licensed module **beds** (schema `beds`, script `55-beds.sql`, project `BrightPAS.Modules.Beds`). Off unless licensed.
2. **Wards** (code, name, specialty, optional site, order, open/closed) and **beds** (name/number, features such as single room or
   isolation, in use). Bed state: Free → Occupied (admit or move) → Being cleaned (move out or discharge) → Free (marked clean);
   Closed needs a reason. A ward with patients cannot be closed; an occupied bed cannot be switched off or moved to another ward.
3. **Admissions** (`beds.Admissions`, AD000001…): a bed request (source ED / planned / theatre / clinic / transfer / direct, specialty,
   consultant, reason, needs), then admit into a free bed (or admit straight away), moves (`beds.BedMoves` keeps the history), expected
   discharge date, discharge with destination (home, other hospital, care facility, hospice, self-discharge and died need a note), or
   cancel the request with a reason. One open request or admission per patient. Every step audited.
4. **Bed board** `/beds`: occupancy per ward (busy at a set percent, default 85 %), patients waiting (flagged after a set number of hours,
   default 4), due home today, past expected date. **Figures:** admissions, discharges, average stay, median wait for a bed, discharged
   before 11 am, midnight-census occupancy (bed-days used / available), discharges by destination.
5. **ED link** (`Web/Integration/EdBedsLink.cs`, only when both modules are licensed): an ED decision to admit raises a bed request
   linked to the ED visit; admitting that request into a bed closes the ED visit as "Admitted" to that ward.
6. Permissions `beds.view`, `beds.request` (doctors, ED), `beds.write` (bed manager, ward clerks, nurses), `beds.manage`.

## Not yet
Outbound HL7 ADT A01/A02/A03 messages through the integration engine; links from theatre (day-stay to overnight) and pre-admission;
per-hospital bed boards beyond the site field; leave/day-leave; bed-cleaning team worklist; ward-level nurse staffing from beds.
