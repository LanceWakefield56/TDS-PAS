# ADR 0082 – Supply and support services

Status: accepted (release 0.65.0, 13 December 2026)

## Context
Second grouped release of the build list (Lance, 12 December 2026): supply chain (section A), porters, cleaning, meals and diet orders (B9),
and patient transport and ambulance handover (F6). These are the hospital's support services: they serve wards and patients, are run by
non-clinical staff, and are measured by how quickly they respond. One licensed module keeps them together.

## Decision
1. New licensed module **services** (schema `svc`, script `65-services.sql`, project `BrightPAS.Modules.Services`). Off unless licensed.
   New permissions `services.view`, `.request` (ward staff), `.work` (porters, cleaners, store, kitchen), `.manage`; new default role
   **Support services** (view + work, no clinical record); nurses get view + request; the system administrator gets manage.
2. **Ward supplies** (imprest/top-up model): stores (one central), items with optional GS1 GTIN (check digit verified) and CSV import,
   par levels per store. A count sets on-hand and, if asked, makes one top-up requisition for everything below par (RQ-nnnnnn).
   The central store picks (what it can supply, 0 for out of stock, at most twice the request), delivers (adds to the ward's on-hand)
   or cancels with a reason. Pick list export goes through SecureExportService. Purchasing from suppliers stays in the Assets/stock module.
3. **Porter and cleaning jobs** (PT-/CL-nnnnnn): task lists, priority, assign, start, done, cancel with a reason. Response time is
   request → start; targets (porter 30, cleaning 60 min) are settings. Statistics: medians and share started on time.
4. **Bed cleaning link** (`Web/Integration/BedCleaningLink.cs`, only when bed management is licensed too): each bed in state Cleaning gets
   one cleaning job (made when jobs are listed); finishing it sets the bed Available; marking the bed clean on the bed board cancels the job.
5. **Diet orders:** one current order per patient (a new order ends the last), standard diet list, IDDSI food levels 3–7 and drink levels
   0–4, food allergies and notes for the kitchen. Allergies here do not replace the patient's clinical alerts. Kitchen meal list CSV by ward.
6. **Patient transport** (TR-nnnnnn): mode, needs from a fixed list, pick-up time, provider and reference; Requested → Booked → Collected →
   Arrived, or cancelled with a reason. **Ambulance handover:** arrival time, service, incident number, ISBAR summary, patient (or the name
   the crew gave, matched later), handover time and minutes against a 30-minute target.
7. Patient merge moves jobs, diets, transport and handovers. Reporting FKs to `patients.Patients` in `90-reporting.sql`.

## Consequences
- Wards can see and chase support requests; managers get response times without a separate system.
- No live link to ambulance or transport providers yet: bookings are made by phone or their portal and the reference recorded here.
- No supplier ordering, lot/expiry or consignment stock in this module (pharmacy and Assets cover those).
