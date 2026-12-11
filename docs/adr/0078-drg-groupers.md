# ADR 0078 – DRG groupers and casemix

Status: accepted (release 0.61.0, 9 December 2026)

## Context
Eighth item of the build list (section A). Hospitals are funded and compared by casemix: each inpatient episode is grouped to a
diagnosis-related group (AR-DRG in Australia, MS-DRG in the United States, HRG in England, WIESNZ in New Zealand) with a cost weight.
The official groupers and their tables are licensed products (IHACPA, CMS, NHS England, Health NZ) and cannot be shipped with BrightPAS.

## Decision
1. New licensed module **drg** (schema `drg`, script `61-drg.sql`, project `BrightPAS.Modules.Drg`). Off unless licensed.
2. **Grouper versions** (`drg.Versions`) per country with currency and the price for one cost weight. The hospital loads its licensed
   **DRG table** (`drg.Groups`: weight, same-day weight, average stay, low/high trim points, weight per day over) and **grouping rules**
   (`drg.Rules`: order, principal diagnosis starts, procedure starts, complication codes with a minimum count, age range) from CSV files.
   A version is used only once both are loaded; one version is in use at a time.
3. **Episodes** (`drg.Episodes`) come from Coding (when licensed: coded or submitted episodes, principal diagnosis A, other diagnoses B/E,
   procedures O; later coding changes refresh them), are added by hand, or are grouped elsewhere. Sex and age at admission come from the patient.
4. **Grouping**: the first matching rule gives the DRG. Weight: same-day weight for a same-day stay (when the DRG has one); short stay
   below the low trim point = weight × days ÷ low trim; long stay above the high trim point = weight + days over × per-day weight;
   otherwise the full weight. Funding = weight × price. Each episode keeps how its DRG was worked out. No match → "cannot group" with the reason.
5. **Official grouper programs**: episodes export as CSV (secure export) and the program's results (episode, DRG, optional weight) are
   read back; these are kept on regrouping.
6. **Figures**: episodes, grouped, cannot group, total cost weight, casemix index, funding, outliers, top DRGs with average vs expected
   stay, cost weight by MDC.
7. Permissions `drg.view/group/manage`: clinical coders group, finance views, system administrators manage tables.
8. Demo data uses a small illustrative table marked "Demo table – not official"; the set-up wizard warns while it is in use.

## Consequences
- Real funding figures need the official licensed tables or the official grouper program; the built-in rules are a simplified
  table-driven grouper (no full edit checks, no complexity scores such as the AR-DRG ECCS).
- Funding rules beyond trim-point adjustment (e.g. ICU hours, private patient adjustments) are later work.
