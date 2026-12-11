# ADR 0077 – Revenue cycle by country

Status: accepted (release 0.60.0, 9 December 2026)

## Context
Seventh item of the build list (section A). Billing (0.x) and Claims cover New Zealand (ACC, Southern Cross, nib, patient invoices).
Hospitals in Australia, the United States and the United Kingdom bill government and insurers with other code sets and file formats,
and need to follow claims through denial, appeal and write-off.

## Decision
1. New licensed module **revenue** (schema `rcm`, script `60-revenue.sql`, project `BrightPAS.Modules.Revenue`). Off unless licensed;
   NZ billing and claims are unchanged.
2. **Payers** (`rcm.Payers`) per country with kind, claim file format (generic CSV, Australian Medicare CSV, US X12 837P), payer number,
   timely filing limit and whether the member number is the national id (checked with the country pack).
3. **Fee schedules** (`rcm.Fees`) per country and code set: CPT/HCPCS (US), MBS (AU), local codes (UK and others), amount and currency.
4. **Charges** (`rcm.Charges`) per patient, payer and fee with service date, units, diagnoses (ICD-10), clinician, provider number and
   member number. Days left to file are shown; charges near the limit are flagged.
5. **Claims** (`rcm.Claims`, CL000001…) group open charges by patient and payer. **Submit** checks each claim (US: NPI with Luhn check,
   ICD-10 and CPT/HCPCS format, billing NPI and tax id; AU: MBS item and provider number; member number) and holds back claims with
   problems; the rest go into a **claim file** (`rcm.Batches`, B000001…) downloaded through the secure export.
6. **Remittance**: an X12 835 or CSV file marks claims paid, part paid or denied, with the CARC reason in plain words. Denied claims
   can be **appealed** (reason required), **corrected and resent**, **written off** or passed to the **patient**.
7. **Figures**: charges, claims by state, paid, denied, denial reasons and ageing (0–30, 31–60, 61–90, 90+ days).
8. New permissions `revenue.view/charge/claim/manage`; finance staff claim, reception and coders charge, system administrators manage.

## Consequences
- Files are made for the payer to import or for a clearing house to send; no direct connection to payers yet (import-from-file
  fallback first, as for every connection). Real payer enrolment and test files are needed before use.
- DRG groupers (next item) will add inpatient episode grouping on top of these claims.
