# ADR 0110 – Reaction reports to Medsafe (0.93.0)

## Status
Accepted (26 Dec 2026). Lance asked for "the medsafe thing" (Medsafe's own electronic format). Medsafe turned out not to take electronic files yet,
and he chose "Everyday reaction reports" from the options.

## Context
- BrightPAS could only report reactions of research participants (0.89, 0.90). A hospital's ordinary duty of care is the other one: a suspected reaction in any patient.
- What Medsafe takes (checked 26 Dec 2026): its web form (preferred), the health professional form by email to carmreport@health.govt.nz, or post.
  Its guideline for sponsors (part 8, edition 3, section 4.4) says direct E2B transfer "will be available in the future". There is no public interface to the web form.
- Medsafe needs a patient, a reporter it can contact, a suspect medicine and a reaction.

## Decision
- **Part of the medicines licence**, schema `meds`, with one new permission `medicines.reactions` (doctors, nurses, pharmacists, quality managers).
- **The report asks what Medsafe's form for health professionals asks**, in the same order, in our own layout. Medicines have Medsafe's three roles: suspect, also taken, interacting.
- **Medicines on the record are offered, not added.** The clinician picks the suspect; BrightPAS doesn't guess the cause.
- **Drafts are allowed; sending has its own check.** An Outlook draft doesn't count as sent, because BrightPAS can't see whether it went.
- **Follow-ups:** a change after sending marks the report until a follow-up has gone. Reports that were sent are never deleted.
- **Privacy:** initials, age and sex by default; NHI and date of birth only when ticked. The email subject and text name nobody. The PDF has no
  password, so the address is fixed in the settings and can't be typed on a report.
- **Test patients can't be emailed**, and their PDF says it is a test.
- **An allergy alert** can be made from the report by staff who may manage alerts; it is never automatic.

## Not done (honest limits)
- No E2B file and no MedDRA coding; Medsafe has not published how hospitals would send them.
- Medsafe hasn't been asked whether it is happy with our layout. The web form is there if it isn't.
- Not tried with a real mail server or a real report.
- Medsafe's reply is not read in; the reference is typed.
- Medicine defects and medical devices go to other Medsafe addresses and are not covered.
