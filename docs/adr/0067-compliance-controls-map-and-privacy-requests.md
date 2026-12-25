# ADR 0067 – Compliance controls map and privacy requests register

Status: accepted (release 0.50.0, 7 December 2026)

## Context
Government and hospital buyers assess suppliers against ISO/IEC 27001, NZISM (with HISO 10029 in NZ health), the Australian ISM, the
NHS Data Security and Protection Toolkit and the HIPAA Security Rule. Privacy laws give patients rights to a copy and correction of
their information with fixed response times. Lance's global plan (6 Dec 2026) puts both in 0.50.

## Decision
1. **Controls map** (`ComplianceService`, Administration › Compliance, permission privacy.audit.view): 17 controls (access, logging,
   cryptography, continuity, data protection, privacy, incidents, patching), each with how BrightPAS meets it, who is responsible
   (BrightPAS / your organisation / both) and the matching area in each framework. The live state comes from System health (backups,
   restore test, TDE, key recovery, servers), settings (audit copy, residency, SSO, export policy) and registers (unreviewed
   break-glass, overdue privacy requests). Download as CSV through the secure export. Framework references are areas, not a claim of
   certification; the page says so.
2. **Privacy requests register** (core.PrivacyRequests, Privacy › Privacy requests): kind (access, correction, deletion, restriction,
   complaint, other), requester, patient (optional), received date, due date by the organisation's country – NZ 20 working days
   (weekends, 25 Dec–15 Jan, national holidays incl. Easter and Mondayised days; Matariki and anniversary days not counted, so staff
   check those), AU/US 30 days, UK one calendar month – extension with reason, outcome required to close, overdue flag. Audited.
3. **Patient's copy**: for an access request linked to a patient, an encrypted export of the patient record pack plus who viewed or
   changed the record (from the audit log).

## Not yet
Retention review (records past the retention period listed for review – never automatic deletion), Matariki dates, HISO 10029 column,
privacy impact assessment templates, consent-to-share registers.
