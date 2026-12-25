# ADR 0092 – Interoperability: national record exchange, terminology service, openEHR (0.75.0)

## Status
Accepted (13 Dec 2026). Build list 0.75 (B3 national record exchange, D1 terminology service, D11 openEHR).

## Context
Hospitals share summaries through national exchanges (NZ health information exchange, Australia's My Health Record, UK GP Connect and shared care records, US TEFCA/Carequality), need one place for codes (SNOMED CT, ICD, LOINC, local codes) with value sets and maps, and some keep a vendor-neutral openEHR clinical data repository. BrightPAS already has a read-only FHIR R4 API with SMART backend sign-in (0.47) and an integration engine (0.51–0.52).

## Decision
- **One project, three modules** (`BrightPAS.Modules.Interop`), each its own licence and schema: `exchange` (xchg), `terminology` (term), `openehr` (ehr). Scripts 75-exchange.sql, 75-openehr.sql, 75-terminology.sql.
- **Record exchange:** a share is a FHIR R4 **document Bundle** (Composition with LOINC 60591-5 patient summary or 18842-5 discharge summary, the Patient from the FHIR server's mapping, AllergyIntolerance for allergy alerts, and narrative sections for other alerts, home care and advance care planning when those modules are licensed – `Web/Integration/InteropLinks.cs`). It is kept and can be **downloaded** (encrypted export) – the file fallback – or **sent** to the configured https endpoint when sending is switched on (off by default). Patients can **opt out**; BrightPAS then refuses to share. Received bundles (pasted or imported files) are **matched** by NHI or national number (only an exact single match), read into plain lines (allergies, medicines, problems, immunisations, procedures) and listed for a clinician to review or reject – nothing is merged automatically. Each country's conformance (CDA/IPS profiles, certificates, sign-up) is done with the national programme at go-live.
- **Terminology:** code systems (short code, URI, version, demo flag), concepts with one parent code and active flag, value sets (members are codes; a code under a member counts), and maps (equivalent, broader, narrower, related). Search, lookup (ancestors, children, value sets), validate, translate and expand. Codes are loaded from `code,display,parent,active` files (whole file refused if any line is bad, up to 200,000 lines). **BrightPAS ships no licensed content**; the demo set is marked "Demo – not official".
- **openEHR:** an EHR id per patient; compositions in **FLAT JSON** for two built-in templates – *BrightPAS Adverse Reaction List.v1* (from allergy alerts, or "No known allergies") and *BrightPAS Vital Signs.v1* (home care readings: pulse, SpO₂, temperature, breathing, systolic, weight). Downloaded as files, or sent to the repository (PUT EHR, POST composition with templateId and format=FLAT, EHRbase-style REST) when switched on.
- Permissions: exchange.view/share/receive/manage; terminology.view/manage; openehr.view/compose/manage. Integration Administrators manage connections and codes.

## Consequences
- The templates must be uploaded to the customer's repository before sending; more templates follow demand.
- Coding fields elsewhere (problems, procedures) can later use the terminology service for pick lists and checks.
- Sending is synchronous on request; failures are shown and can be sent again.
