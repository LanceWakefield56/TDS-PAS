# ADR 0083 – Records and continuity

Status: accepted (release 0.66.0, 13 December 2026)

## Context
Third grouped release of the build list (Lance, 12 December 2026): document scanning (section A), downtime procedures and read-only
copies (A), and retention review, archive and purge by country (A, C11). All three are about keeping the health record complete and
available: paper coming in, the system being unavailable, and records reaching the end of their legal keeping time.

## Decision
1. New licensed module **records** (schema `rec`, script `66-records.sql`, project `BrightPAS.Modules.Records`). Off unless licensed.
   Permissions `records.view`, `.scan` (reception, system administrator), `.downtime` (system administrator), `.retention` (privacy
   officer), `.manage`. Nurses get view.
2. **Scanning:** a cover sheet (PDF) carries the patient and a code `BP-` + 8 letters/digits (no 0/O/1/I). Scans arrive by upload or from
   a watched scan folder (done/ and rejected/ subfolders). Each file is limited to 50 MB, checked by content (PDF, PNG, JPEG, TIFF),
   stored encrypted, and duplicates (same SHA-256) are refused. If the text (or file name) holds an unused cover code the scan is filed to
   that patient's documents automatically; otherwise it waits in the scan inbox to be filed or rejected with a reason.
3. **Downtime:** declare planned or unplanned downtime (one at a time). **Read-only** downtime makes every change request answer 503 with
   a clear message (sign-in, `/api/me`, set-up and the downtime controls still work); a red banner shows on every page. Paper records made
   during downtime are listed for entering afterwards and ticked off.
4. **Downtime packs:** every N minutes (0 = off) BrightPAS writes a password-protected ZIP (SecureExportService) to a pack folder with
   CSVs of inpatients, today's theatre lists, the ED board, diets and alerts, so wards can work from paper if BrightPAS stops. The newest
   24 are kept. Packs can also be written or downloaded on demand. The pack password (12+ characters) is stored encrypted.
5. **Retention:** rules per country (starter NZ 10 years after last contact; AU 7 years and until age 25; UK 8 years and until 25; US 10
   years and until 21 – checked against the country's law before use). Last contact is the latest of registration, documents, theatre, bed
   stays and ED visits. A daily review lists records due. A record can be kept longer (reason, new date), archived (password ZIP with the
   patient summary and documents), and only then asked to be destroyed. **Destruction is off by default**, needs the archive, the due
   date passed and a second person's approval; it removes documents and personal details (the patient row stays as "DESTROYED RECORD" so
   links do not break) and writes a destruction register line (MRN, initials, birth year).
6. Reporting FKs to `patients.Patients` in `90-reporting.sql`. Patient merge moves cover sheets, scans, recovery items and reviews.

## Consequences
- Paper is filed against the right patient without retyping; outages have a written plan and a paper copy of what matters.
- Destruction is irreversible and stays off until a hospital switches it on deliberately.
- No OCR in the cloud build; cover codes are read from PDF text or the file name. Scanner (TWAIN) drivers are out of scope.
