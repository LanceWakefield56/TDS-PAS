# ADR 0086 – Orders and decision support (0.69.0)

## Status
Accepted (13 Dec 2026). Build list 0.69 (B1 unified order entry, order sets and care pathways; B2 sepsis, VTE, falls and readmission alerts).

## Context
Lab, imaging and medicine requests lived in each module (LIS, radiology, pharmacy). Clinicians need one place to order, standard sets, pathways for common procedures, and prompts for the commonest preventable harms.

## Decision
- **New module "orders"** (schema `ord`), menu "Orders and alerts".
- **Orders:** one order per line (kind, catalogue code, text, detail, priority). `OrdersLink` (web layer) sends Lab/Imaging/Medicine orders on to LIS (`LisService.OrderAsync`), radiology (`RadiologyService.OrderAsync`) and pharmacy (`PharmacyService.RequestAsync`) when that module is licensed with full access and the code is in its catalogue; the order records the module and its number. Otherwise the order stays "Requested" on the waiting list, with a note when the code was unknown (paper/phone fallback).
- **Order sets** pre-tick items; staff can untick or add before placing.
- **Pathways:** steps by day; a patient's steps show due dates, overdue, done and variances (variance needs a reason). Steps cannot change once a patient is on the pathway (save under a new name).
- **Decision rules** (`DecisionRules`, pure code, unit tested), simplified and labelled for local sign-off:
  - VTE (after NICE NG89): count of risk factors, Low 0, Medium 1–2, High 3+; bleeding risks switch advice to mechanical prophylaxis and senior review.
  - Falls (after NICE CG161): count of factors, High 3+.
  - Sepsis (after NICE NG51/qSOFA): only when infection is suspected; red flags or qSOFA ≥ 2 = High (Sepsis Six within 1 hour); amber signs or qSOFA 1 = Medium.
  - Readmission: LACE index, High ≥ 10, Medium 5–9.
- **Alerts** are raised for High results (and Medium sepsis) when switched on (default on – it is a prompt, not a gate). A clinician acknowledges with what was done. BrightPAS suggests; clinicians decide.
- **Due list:** today's theatre patients with their latest VTE and falls assessment; due when none within the set hours (24).
- Permissions: orders.view, orders.order (nurses, surgeons, anaesthetists), orders.assess (+ allied health), orders.manage (system administrator).

## Consequences
- Rules need clinical sign-off per organisation (go-live checklist).
- Automatic sepsis screening from observations, CDS Hooks and drug-interaction alerting are later work; results flow back through the existing LIS/RIS/pharmacy screens.
