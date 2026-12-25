# ADR 0068 – Integration engine: CSV, Excel, Word and PDF

Status: accepted (release 0.51.0, 7 December 2026)

## Context
Lance (6 Dec 2026): a Rhapsody-style engine that can talk to any system and translate any format – HL7, FHIR, CSV, TXT, PDF, DOCX, XLSX.
The messaging engine (ADR 0021) already maps HL7 v2, FHIR/JSON, CDA/XML, X12 and DICOM with one rule designer.

## Decision
1. New message formats Csv (8), Xlsx (9), Docx (10), Pdf (11). Interfaces, mappings, flows and filters accept them like the others.
2. **TableDoc** for rows and columns: CSV and delimited text (comma, tab, pipe, semicolon – detected from the header line; RFC 4180
   quotes), and Excel sheets once read. Paths `row[*].Column name` (header, any case) or `row[n].#k`; `[*]` repeats with the mapping
   engine's occurrences, so one row can become one OBX, one FHIR entry or one JSON array item, and back.
3. **Office files without Office** (`OfficeDocs`, System.IO.Compression + XML): Excel – first sheet read to CSV (shared and inline
   strings, booleans, dates by cell style) and CSV written as a one-sheet workbook; Word – paragraphs and table rows (tab between cells)
   read as text, text written as one paragraph per line; PDF – text layer read with PDFsharp, text written with MigraDoc (hooks set by
   the web app). Unpacked parts over 100 MB are refused (zip bombs).
4. Folder interfaces read `.csv/.tsv/.psv/.txt`, `.xlsx`, `.docx`, `.pdf` and write the matching file type.

## Not yet
Several sheets per workbook, fixed-width text layouts, scanned PDFs through OCR in the engine (the document reader already does OCR),
binary bodies over REST.
