# ADR 0109 – Policies and accreditation (0.92.0)

## Status
Accepted (26 Dec 2026). Lance asked whether BrightPAS has a policies and procedures section "to upload documents for accreditation, standards
and all ISO levels", and chose to have it built after aged care.

## Context
- Since 0.19.0 (ADR 0031) Quality held only a register: code, title, version, owner, review date and a link to a document kept elsewhere.
- Hospitals are audited against Ngā Paerewa (NZS 8134:2021), and some also hold ISO certificates (9001, 27001, 15189, 13485, 14001, 45001, 22301).
  Auditors ask for the current document, its approval and history, and proof for each clause.
- The text of these standards is copyright of Standards New Zealand, ISO and IEC. Showing it in software needs their licence.
- ISO 9001 and ISO 14001 got new editions in 2026, so hospitals will work to the old and new edition side by side for some years.

## Decision
- **Policy files stay in the Quality module** (schema `quality`, same licence): every hospital with Quality gets them, and links to documents
  kept elsewhere still work. New tables PolicyVersions and PolicyReviews.
- **A version is never changed or deleted.** Waiting → Current → Superseded, or Waiting → Returned / Withdrawn. Only one is Current.
  The approver (`quality.policyapprove`) can't be the person who uploaded it. A file approved before BrightPAS can be loaded as current
  with the approver's name and date; the record says so.
- **Staff see only current versions** of active documents. Managers-only documents are "not found" for other staff, also by address.
- **Files:** PDF, Word, Excel, PowerPoint, JPEG and PNG up to 20 MB. The type comes from the contents, files with macros are refused, and
  Office files are only ever downloaded, never opened inside BrightPAS. Files are encrypted in the database and their SHA-256 is checked on opening.
- **Search** looks inside the current files. The words are stored encrypted, so each search decrypts them in memory; that is quick for some
  hundreds of documents, the size of a hospital's policy set. PDFs and pictures are read by a background job (with text recognition).
- **Reviews** are recorded with a result. "Still right" moves the date; "needs a new version" keeps the document on the due list. One email a
  week lists what is due, if an address is set.
- **Accreditation is its own licence** (`accreditation`, schema `accr`, needs Quality): standards, clauses, evidence, gap list, evidence pack.
- **No wording of any standard in BrightPAS.** The ten starter lists have clause numbers and short descriptions we wrote ourselves. The hospital
  records where its own bought copy is. Clause lists can also be brought in from a file; descriptions over 300 characters are refused.
- **Evidence** is a policy (always its current version), a file with an optional end date, a link or a note. Evidence can prove several clauses.
- **Gap rules** (GapRules, pure and tested): Gap = no usable evidence, or assessed as not met. Needs attention = partly met, not assessed, assessed
  over 12 months ago, or some evidence out of date. "Met" can't be saved without evidence, and "does not apply" needs a reason.
- **Gaps become corrective actions** in Quality, so there is one list to follow up.
- **Evidence pack:** a password-protected ZIP with an index (PDF and CSV) and every file once.

## Not done (honest limits)
- The starter lists are our reading of the clause structure. Check each list against your own copy of the standard before an audit.
- BrightPAS doesn't certify anything and doesn't decide whether a clause is met; the assessments are the hospital's own.
- Auditors get the pack; there is no sign-in for outside auditors.
- The pack is made in memory, so it stops at 300 MB of files.
- Old .doc, .xls and .ppt files have to be saved in the new format first. There is no editing of documents inside BrightPAS.
- Documents still in SharePoint are links only: BrightPAS can't search them or put them in the pack.
- One approver per version; there is no approval chain with several steps.
