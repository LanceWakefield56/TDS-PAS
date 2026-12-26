# ADR 0111 – Accounting: posting from BrightPAS, approvals, payments, planning

## Status
Accepted (26 Dec 2026). Lance asked what was missing and chose "Both lists": the six needed features first, then the hospital extras. Builds on ADR 0110.

## Decision
- **BrightPAS invoices post by themselves.** `Web/Integration/AccountingFeed.cs` reads Estimates & invoices; the library's `HostFeed.cs` posts. It is **off** until
  someone sets it up in Accounting › Settings with a start date. `AccountingWorker` runs it every five minutes.
  - *Never twice:* each record keeps a link (`accounting.SourceLinks`), saved in the same step as its entry. An invoice already there by number (for example from the
    Claims › Xero file) is joined, not added. A different amount is listed as a problem and not posted.
  - *Patient details stay out:* self-paying patients share one contact, "BrightPAS patients", and other private payers share "BrightPAS other payers". Lines show the fee code
    only. Names, NHI, procedures, references and credit reasons are not passed on. Insurers, ACC and Health NZ are named.
  - *Money:* card and cash payments go to "Takings not yet banked", because the bank pays them in as one amount. Transfers and insurers go to the bank account. Credit notes keep their number.
  - *Department:* the theatre the booking was in.
  - Something in a locked period is dated the first open day. Payments on invoices from before the start date are not posted.
- **Repeating invoices and bills, statements, overdue reminders.** Repeating ones save a draft, approve, or approve and email. Reminders are off by default; at most
  three an invoice, one email a customer, weekdays 8 am to 6 pm. Contacts made by the feed are never reminded, as BrightPAS does that itself.
- **Second-person approval** of bills and purchase orders, for all or over an amount. New permission `accounting.approve` (Finance has it). Nobody approves what they sent.
- **Bank files for paying bills:** ANZ, ASB, BNZ and Westpac layouts from the banks' own published guides, and a plain list for the rest. Making the file records the payment; the money moves
  only when someone loads and approves it at the bank. Account numbers are checked with the published check-digit rules, and one changed in the last 30 days is flagged.
- **Budgets, departments, asset register, purchase orders.** Depreciation is for the books (diminishing value or straight line, by the month).
- **Files:** every file is made by a POST and can have a password: PDFs are encrypted, the rest go in an AES-256 zip. The rule (required or not, length) is BrightPAS's own export
  policy, and the audit trail says whether the file had a password.
- **Xero sales CSV:** a line set with a minus total now becomes a credit note against the invoice it names.

## Overlap with Assets & stock
That module keeps equipment servicing and orders for **stock**. Accounting's asset register is about value and depreciation, and its orders are for other spending. They are not linked. Stock
bills still come across with the "Xero bills CSV" import.

## Not done (honest limits)
- Bank files were checked against the published layouts, not loaded at a bank. Do a small test payment first at each bank. The ASB guide found is from 2012.
- Approval covers bills and orders. Money coded straight from the bank, and journals, are not covered.
- Emails sent from Accounting (invoices, statements, orders) attach ordinary PDFs without a password.
- Tax depreciation, Investment Boost and gains on sale for tax are for the accountant.
- A read-only licence stops the regular work and files, as it does for other modules' files.
- Still no live bank feeds, payroll, stock, foreign currency or filing with Inland Revenue. One set of books per database.
- Checked on Linux with SQL Server 2022. Not yet installed with Setup.exe or run under IIS, and no real email was sent.
