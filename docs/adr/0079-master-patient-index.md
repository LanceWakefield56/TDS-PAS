# ADR 0079 – Enterprise master patient index (EMPI)

Status: accepted (release 0.62.0, 11 December 2026)

## Context
Ninth item of the build list (section A). A hospital group exchanges patients with other systems – other campuses' PAS, community
laboratories, GP and regional systems – each with its own patient number. BrightPAS already blocks duplicate registrations by NHI and
has identity corrections and merges with a second-person check (0.21), but it cannot hold other systems' numbers or find duplicates
that slipped through with a different spelling.

## Decision
1. New licensed module **empi** (schema `empi`, script `62-empi.sql`, project `BrightPAS.Modules.Empi`). Off unless licensed.
2. **Systems** (`empi.Sources`) with a code and assigning authority (OID or URI, as in HL7 PID-3 and FHIR identifiers).
3. **Identities** (`empi.Identities`): a patient as another system knows them (its number, names, birth date, sex, health number,
   postcode, phone), received through the API (for interfaces) or a CSV file, unique per system and number.
4. **Matching**: weighted comparison (Fellegi–Sunter style): health number same +10 / different −10; birth date same +5, day and
   month swapped +2, nearly the same +1, different −5; family name same +4, partly or sounds alike (Soundex) +2, different −3; first
   name same +3, similar +1, different −2; names swapped +5; sex +1/−2; postcode +1; phone +2. Maximum 26; without a health number at
   most 16. Candidates come from the same health number, birth date or family name.
5. **Outcomes**: at or above the automatic score (18) and clearly ahead of any other match → linked automatically, only when switched
   on (off by default; it cannot be set below 17, so the health number must match); at or above the review score (8) → **review list**
   (`empi.Candidates`, top three with the reasons); otherwise not linked. "Not the same person" is remembered and not offered again.
   Staff can link by hand (refused when health numbers differ) and unlink with a reason.
6. **Duplicate scan** of the register (records sharing a birth date or health number); pairs at or above the review score go to the
   review list once. "Same person" needs a reason and creates the existing merge request, approved by a second person in Identity checks.
7. **Cross-reference** look-up (PIX-style): from a system's number, or from a patient, to all numbers the patient has; follows merges.
8. Permissions `empi.view/link/manage`: privacy officers review and link; system administrators manage systems and settings.

## Consequences
- Matching weights are fixed in code for now; per-site tuning and frequency-based weights are later work.
- HL7 ADT A01/A04/A08/A40 and FHIR Patient feeds can call the identities API through the integration engine; a direct PIX/PDQ
  listener is later work.
