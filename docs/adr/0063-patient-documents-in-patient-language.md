# ADR 0063 – Patient documents in the patient's language; right-to-left screens

Status: accepted (release 0.46.0, 6 December 2026)

## Context
Fourth step of the global plan (ADRs 0060–0062). Screens are translated (0.43) but documents patients take home were English only, and
the Arabic layout only flipped text alignment.

## Decision
1. **Preferred language per patient:** `patients.Patients.Language` (16), recorded at registration and in Edit contact.
2. **Server catalogues = screen catalogues.** The ClientApp locale JSON files are embedded in the web app (`i18n.<name>.json`).
   `Web/Localisation/DocText` translates English document texts (`{0}` values) with the organisation's own translations on top
   (core.Translations, loaded by RegionalWorker). Document texts are listed in `Localisation/document-texts.json`; `npm run build` adds
   them to `keys.json`, so the translator download on Administration › Languages includes them.
3. **Consent and statement PDFs** print in the patient's language when `regional.patientDocuments` is on (default off) and the
   language is printable with the embedded Liberation Sans font (Latin alphabet: es, fr, de, pt-BR, mi + English). Dates use the
   language's culture; money keeps the organisation's currency. Clinical text written by staff prints as written – BrightPAS does not
   machine-translate clinical content.
4. **Not yet:** Chinese, Japanese, Korean, Hindi need extra fonts (Noto/system fonts, licence check) and Arabic needs text shaping that
   PDFsharp/MigraDoc 6.2 does not do (MigraDoc stays pinned) – those print in English. Letters, estimates, reminder messages and Setup.exe
   messages stay English for now (backlog).
5. **Right-to-left screens:** styles.css uses logical sides (margin/padding/border/inset-inline-start/end, text-align start/end), so the
   layout mirrors under `<html dir="rtl">` with no separate RTL stylesheet.
6. PDF money uses the organisation's currency format ("C"), and PDF footers name the country's privacy law.
