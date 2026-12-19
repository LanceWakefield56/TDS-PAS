# ADR 0098 – Patient engagement (0.81.0)

## Status
Accepted (18 Dec 2026). Lance (14 Dec) picked Oracle Health gaps: e-signature, patient contact centre and US ONC readiness; (16 Dec) approved the sweep gaps G5 proxy access, G11 third-party record requests and G12 medical certificates. Lance (18 Dec): "great just keep going through all of that". The old 0.81 was too big for one release, so it was split: 0.81 patient engagement; 0.82 equity, funding and workplace (G1, G2, G3, G8, G13, G15); everything after moves on by one.

## Context
Consent (0.29) signs its own forms only; other documents were printed and signed on paper. Phone calls, web chat and reminder campaigns had no screens. Family members used the patient's own portal link. Lawyers', police and ACC requests for records, and medical certificates, were done outside the system.

## Decision
Five licences in one project (Modules/Engagement), each with its own schema, all off until licensed:
- **E-signature (`esign`, schema `esg`):** any document in the patient's record can be sent for signing by one or more signers in order (patient, guardian, staff, witness, interpreter). In person on a signature pad, or by a portal link (14 days, date of birth check, locked 30 minutes after 5 wrong dates; only patients and guardians may sign by link). When everyone has signed, a signed copy (original pages + a signing certificate page with names, times, typed names and the request number) is added to the record as a new document; the original is kept.
- **Contact centre (`contact`, schema `cc`):** call log (in/out, reason, notes, call-back by, assigned to, close with outcome), web chat from the patient portal answered by staff, and SMS/email campaigns to a chosen list of patients sent through the Reminders queue (respects preferences, STOP opt-outs and holds).
- **Proxy access (`proxy`, schema `prx`, needs the portal):** a family member, carer, parent or attorney gets their own portal link with chosen parts (appointments, results, messages, forms, billing, documents), evidence of authority, an end date (at most 12 months, and a parent's access ends at the child's 16th birthday), date-of-birth lock-out, use count and revoke. Every use is audited. Proxies can read and chat but can't make requests or upload.
- **Medical certificates (`medcerts`, schema `mc`):** unfit for work, light duties, fit to return, unfit for study, carer's leave, fit to fly; dates (backdating at most 14 days), reason shown only if the patient agrees, restrictions, clinician and registration; PDF with number; optional release to the portal; void with a reason.
- **Record requests (`recordreq`, schema `rr`):** requests from lawyers, police, insurers, ACC, coroners, other providers and employers with the authority (consent, warrant, statutory, court order), due date from the country's privacy deadline, fee, chosen documents with pages withheld and reasons, a check by someone other than the person who logged it, and a release pack (cover letter + included pages) that must be password-protected.
- **US certification readiness** (`/admin/onc`): a self-check of ONC (g)(10)-style criteria marked Built, Partly or Not built, with live values. It is not certification.

## Not done, and why
- **C-CDA documents, Bulk FHIR export, Direct messaging and eCQM reporting** are not built; the ONC page says so. Real certification needs an accredited testing lab.
- **Proxy requests and uploads:** proxies can read and chat only; requests and uploads stay with the patient so nothing is changed in their name.
- **Campaigns** need the Reminders module to send; without it they stay drafts.
- **Redaction** withholds whole pages; it does not black out words within a page.
- **E-signatures** are simple electronic signatures with an audit trail, not certificate-based digital signatures.
