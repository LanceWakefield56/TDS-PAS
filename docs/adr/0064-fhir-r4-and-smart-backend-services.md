# ADR 0064 – FHIR R4 read API with SMART on FHIR Backend Services

Status: accepted (release 0.47.0, 6 December 2026)

## Context
Government-ready interoperability (global plan, Lance 6 Dec 2026). Health NZ, Australian, UK and US programmes all expect FHIR R4 and
SMART authorisation. BrightPAS already sends and receives FHIR messages through the messaging engine; it had no FHIR server.

## Decision
1. **Read-only FHIR R4 (4.0.1) server** at `/fhir/r4` in the web app, JSON only, hand-built with System.Text.Json (no new packages):
   Patient, Practitioner, Organization, Location (sites and rooms), AllergyIntolerance (allergy alerts) and Appointment (theatre
   bookings, only when Theatre is licensed). read + search-type with a small set of search parameters; Bundle searchset; OperationOutcome
   errors. Patient search needs at least one of identifier/name/birthdate – no browsing the register.
2. **Identifiers:** MRN (v2-0203 MR), NHI (`https://standards.digital.health.nz/ns/nhi-id`), and the country pack's national number
   (AU Medicare/IHI, NHS number, US MBI systems).
3. **SMART Backend Services (client_credentials):** systems registered on Administration › FHIR access. Preferred: private_key_jwt with
   the system's public key (RS384/ES384, also RS256/ES256), `aud` = token URL, `exp` ≤ 5 minutes, `jti` single-use (core.FhirJtis).
   Fallback: client secret (SHA-256 stored, constant-time compare). Opaque one-hour bearer tokens stored as hashes (core.FhirTokens).
   Scopes v1 and v2 (`system/Patient.read`, `system/Patient.rs`, `system/*.read`); granted = requested ∩ registered; read-only.
4. **Off by default** (`fhir.enabled`); every address answers 404 while off. Staff port only – not in PatientRoutes, so the patient
   gateway never forwards it. Own rate limit ("fhir", 600/min per IP).
5. **Audit:** every patient-level read writes a View event as `fhir:<system name>`.

## Not yet
Writes, more resources (Encounter, Observation, Condition, DocumentReference), SMART App Launch for user-facing apps, Bulk Data
`$export`, validation against national profiles (NZ Base, AU Core, UK Core, US Core).
