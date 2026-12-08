# ADR 0074 – Pharmacy

Status: accepted (release 0.57.0, 8 December 2026)

## Context
Fourth item of the build list (section A). Hospitals run a pharmacy: stock in the store and in ward, theatre and clinic cupboards, batches
and expiry dates, controlled drugs with a second-person check and a register, and medicines asked for by wards, discharge, clinics and ED
that a pharmacist checks before they are dispensed. BrightPAS already has the medicines catalogue and safety checks (0.31 medicines),
prescribing and barcode checks (prescribing) and the theatre controlled drug book (EMR); none of them keep pharmacy stock.

## Decision
1. New licensed module **pharmacy** (schema `pharm`, script `57-pharmacy.sql`, project `BrightPAS.Modules.Pharmacy`). Off unless licensed.
   It stands alone; an item can name a medicines-catalogue entry (no database link) for later safety-check links.
2. **Stock items** (code, name, form, strength, unit, pack size, controlled flag, reorder level) and **locations** (pharmacy store, ward,
   theatre, clinic, other; optional site). **Batches** (batch number + expiry, one expiry per batch) and **stock on hand** per location and batch.
3. Every change is a **movement** (`pharm.Movements`): received (expiry must be in the future), moved between locations, dispensed,
   wasted (reason), count adjusted (count differs → reason). Stock leaves first-expiry-first-out and expired batches are never used (only
   wasted). Controlled drugs need a named second person (not the user) for every movement; each movement keeps the location balance
   after it, so the **controlled drug register** per item and location shows in, out and running balance with who and witness.
4. **Requests** (`pharm.Requests`, PH000001…): patient, item, quantity, directions, from (ward, discharge, outpatient, ED, theatre, other),
   urgent. Requested → pharmacist **check** (approve, or not approved with a reason) → **dispensed** (from the pharmacy store, FEFO) →
   **collected**; or cancelled with a reason. One open request per patient and item. The check can be switched off in Settings (on by default).
   Requests not dispensed within the target (default 120 minutes, urgent a quarter of it) are flagged.
5. **Alerts:** store stock at or below the reorder level, batches expiring within a set number of days (default 90), expired stock still held.
   **Figures:** requests, dispensed, not approved, cancelled, urgent, median time to dispense, late, units received and wasted, most dispensed.
6. Permissions `pharmacy.view`, `pharmacy.request` (nurses, doctors), `pharmacy.dispense` (stock and dispensing), `pharmacy.check`
   (pharmacist), `pharmacy.manage`. New default role **Pharmacist**; demo account `pharmacist`.

## Not yet
Links from prescribing (inpatient orders and discharge prescriptions raising requests automatically) and to the medicines safety checks;
purchase orders and supplier price lists (comes with supply chain); barcode scanning of packs (GS1) at receive and dispense; dispensing
labels; ward imprest top-up lists; patient's own medicines; per-hospital pharmacy separation beyond the site field.
