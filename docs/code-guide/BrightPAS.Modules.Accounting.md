# BrightPAS.Modules.Accounting

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Accounting module: the hospital's own books – invoices, bills, bank matching, GST, reports and a cash forecast. The app itself is the shared library BrightPas.Accounting, which also runs without BrightPAS. This class only connects the two, so fix accounting rules in the library, never here. Its screens are the library's own pages under /accounting/, not React screens.

## [AccountingModule.cs](../../src/Modules/BrightPAS.Modules.Accounting/AccountingModule.cs)

| Name | Kind | Note |
|---|---|---|
| AccountingModule | class | The Accounting module: the hospital's own books – invoices, bills, bank matching, GST, reports and a cash forecast. The app itself is the shared library BrightPas.Accounting, which also runs without BrightPAS. This class only connects the two, so fix accounting rules in the library, never here. Its screens are the library's own pages under /accounting/, not React screens. |
| AccountingModule.Policies | record | The three permissions (policy names), which live in BrightPAS.Identity and are passed in by the website. |
