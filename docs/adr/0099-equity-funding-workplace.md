# ADR 0099 – Equity, funding and workplace (0.82.0)

## Status
Accepted (18 Dec 2026). Lance (16 Dec) approved the sweep gaps G1, G2, G3, G8, G13 and G15; the old 0.81 was split on 18 Dec and these became 0.82. Lance (18 Dec): "great just keep going through all of that".

## Context
Funding eligibility (residency, visas, reciprocal agreements) was checked on paper, and tourists' bills were chased by hand. Whānau, iwi and full ethnicity detail had nowhere to go, and nothing showed whether Māori and Pacific patients were missing appointments more often. Australian sites had no Prescribed List, no health fund terminal claims and no PBS co-payments. Ward audits, visitor sign-in and staff health (vaccinations, needlesticks, mask fit tests) were done on paper or in spreadsheets.

## Decision
Six licences in one project (Modules/Equity), each with its own schema, all off until licensed:
- **Funding eligibility (`eligibility`, schema `elig`):** a check per patient following the NZ Eligibility Direction 2011 (citizen, resident, work visa of 2+ years, reciprocal Australia/UK, refugee, child of eligible parent, under-18 in care, other). Visa-based answers need the visa expiry, and the check runs out with the visa; a list shows checks running out in 30 days. Non-resident accounts (NR000001) track insurer, policy, guarantee, estimate, deposit, invoice and payment, and say when a patient is cleared to book (guaranteed, deposit paid, or ACC covered). BrightPAS suggests; staff decide.
- **Equity (`equity`, schema `eq`):** whānau contacts (one primary contact), up to five iwi with hapū and marae, ethnicity review dates, prioritised ethnicity in the HISO 10001 order (Māori, Pacific, Asian, MELAA, Other, European), data quality checks (residual codes 94444/95555/97777/99999, missing reviews), and an equity report of outpatient did-not-attend rates by prioritised group with a ratio against European.
- **Australian billing (`aubilling`, schema `aub`):** Prescribed List items (CSV import) and uses per patient; health fund terminal claims (HICAPS, Tyro, Medicare Easyclaim) with fee, benefit and gap, answered by hand or from a terminal results file; PBS dispensing with the patient charge (the lower of the price and the general or concessional co-payment) and a safety-net tally. Co-payment and safety-net amounts are settings.
- **Ward audits (`wardaudits`, schema `wa`):** hand hygiene (5 moments), chart and environment audits on a tablet, scored when finished, with actions and due dates; a summary by month, ward and audit for the quality team, and a hand hygiene CSV export.
- **Visitors (`visitors`, schema `vis`):** visiting rules per ward (hours, visitors per patient and on the ward, outbreak limit, screening questions); sign-in and sign-out at the desk; refused when unwell, outside hours or over the limit unless staff give a reason; outbreaks come from an open infection control outbreak on that ward or a switch on the rule; contact tracing export (CSV).
- **Staff health (`staffhealth`, schema `sh`):** staff vaccinations (immune, declined with reason, next due), needlestick and blood/body fluid exposures (EX000001) with follow-ups at baseline, 6 weeks and 3 months (and 6 months when the source is unknown; can't close until all are done), mask fit tests (due yearly, a fail is due now), a due list. Every staff member can report their own exposure and see their own record; only the new "Occupational health" role sees everyone's.

## Not done, and why
- **HICAPS/Tyro/Easyclaim:** no live terminal link; claims are answered by hand or from the terminal's results file (import fallback). Real links need vendor agreements.
- **PBS:** no online claiming to Services Australia; co-payment and safety-net amounts are settings to check every 1 January; family safety-net totals are not tracked.
- **Prescribed List:** demo items are marked "demo"; load the real list from the published file.
- **Hand Hygiene NZ:** no national upload; CSV export only.
- **Equity report:** covers outpatient did-not-attend rates only for now.
- **Eligibility** is a guide; staff confirm with Health NZ when unsure.
