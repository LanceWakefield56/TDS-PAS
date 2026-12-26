# ADR 0110 – Accounting module

## Status
Accepted (26 Dec 2026). Lance chose "Plug it into BrightPAS": build the accounting app as a module on a separate copy, ready to merge between
releases. It has no version number yet: it takes the number of the release it is merged into. ADR 0109 was left for the release being built at the time.

## Context
- The accounting app was written first as a program of its own (HTML5 screens, C# server; SQLite or SQL Server). Lance wants it both ways: on its
  own, and as a licensed part of BrightPAS.
- BrightPAS already has patient billing and exports to Xero. It had no ledger, bank matching, GST return or cash forecast.

## Decision
- **One shared library.** `src/Modules/BrightPas.Accounting` holds the screens, the API, the rules and the tables. This repository has the master copy.
  `scripts/copy-accounting-to-standalone.sh` copies it to the standalone app. The library knows nothing about BrightPAS; the host passes in
  the permissions, the database connection and the address prefix.
- **A thin module.** `BrightPAS.Modules.Accounting` connects the library, and `Web/Api/AccountingEndpoints.cs` adds the licence gate, the permission
  policies and the audit trail. Licence `accounting`; needs nothing but the base system.
- **Screens** are the app's own pages at `/accounting/`, opened from the menu, with a "Back to BrightPAS" link. The API is under `/api/accounting`, so
  BrightPAS's rate limit, request header check, recovery mode and downtime rules cover it as they do everything else.
- **Database:** schema `accounting` in the BrightPAS database, script `93-accounting.sql`, created only where the module is licensed.
- **Permissions:** `accounting.view`, `accounting.edit`, `accounting.manage`. Finance has all three. System Administrator has view and manage. Nobody
  else has any, because invoice lines typed into the books may name patients.
- **Audit:** the books keep their own full log. Each change and each server-made file (invoice PDF, journal CSV) also writes one line in the BrightPAS audit trail.
- **Reading receipts** (OCR) runs in the person's browser. The picture goes to the BrightPAS server to be filed and nowhere else.
- **PDF library:** both sides use the same MigraDoc 6.2.0. It takes one font source per program, so BrightPAS sets its fonts first and the library
  uses them.

## Not done (honest limits)
- BrightPAS invoices are **not posted by themselves**. The Xero sales CSV that BrightPAS exports can be imported in Accounting.
- CSV and PDF files from Accounting are not password-protected (they don't go through SecureExportService).
- Invoice email uses Accounting's own mail settings, not the Reminders ones.
- Receipt pictures rely on database encryption (TDE); Accounting doesn't encrypt them itself.
- The screens are in English only.
- No live bank feeds, payroll, stock, foreign currency or filing GST with Inland Revenue. GST figures are for a person to check and enter in myIR.
- One set of books per BrightPAS database.
- "Move the database" copies the accounting tables to SQL Server. PostgreSQL was not tested for them.
- Checked on Linux with SQL Server 2022. Not yet installed with Setup.exe or run under IIS.
