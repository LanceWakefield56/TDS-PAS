# ADR 0096 – People-proofing and adoption: private SQL port, harder attacks, security awareness, training, helpdesk, data migration, finance/HR/payroll links (0.79.0)

## Status
Accepted (14 Dec 2026). Lance asked (14 Dec): SQL Server on an uncommon, secure port; brute-force and decryption attacks; "full training and education … it takes only one idiot to bring it all down". Build list 0.79 (Service and adoption) with those first.

## Context
0.78 hardened the software. Most hospital breaches still start with a person: a fake email, a dodgy link, a phone call, a USB stick. SQL Server on its well-known port (1433) is the first thing an attacker inside the network scans. Hospitals moving to BrightPAS also need help bringing patients across, a place to ask IT for help, staff training, and files for their finance and payroll systems.

## Decision
- **SQL Server on a private port** (`Install/SqlPrivatePort.cs`, Setup step after SQL install, Setup menu 16, `--sql-port auto|keep|<n>`): a random port in 20000–49151 avoiding well-known ones; forced encryption; SQL Browser stopped and disabled; firewall blocks 1433/1434 and allows the new port only from the BrightPAS server(s); website connection string updated (Encrypt=Mandatory). Default: on when Setup installs SQL Express; asked (default yes) for a local SQL Server on 1433; never touches a remote SQL Server. System health warns on 1433 and fails on unencrypted connections.
- **Harder attacks:** tests guess six-digit codes until the account locks, try 200 forged/altered session cookies, and try to open protected exports and vault capsules with wrong and dictionary passwords (weak passwords refused; guessing is slowed). The attack robot adds forged sessions and checks SQL ports 1433/1434 are closed from outside.
- **Security awareness** (licence `awareness`, schema `aw`): 7 short lessons (fake emails, links, phone/text scams, USB, passwords/codes, tailgating, reporting) with quizzes (80% to pass, answers never sent to the browser, choices shuffled per person), repeated every 12 months; practice phishing emails (4 templates; each person gets their own link and code; whoever clicks sees how to spot it – nobody is named publicly); "Report something suspicious" in the top bar for everyone (a real report becomes a high-priority helpdesk ticket; a practice code is marked "well spotted"); unusual-activity alerts every 15 minutes (many records opened, many exports, many failed sign-ins per person per hour; thresholds set by the privacy officer); a warning before any link leaves BrightPAS; overdue-lesson banner.
- **Training** (licence `training`, schema `lms`): courses with text and questions, required by role, repeated on a schedule; who-has-done-what matrix; 3 starter courses.
- **IT helpdesk** (licence `helpdesk`, schema `hd`): tickets with targets (urgent 2 h, high 8 h, normal 24 h, low 72 h), security tickets never below high, notes (IT-only notes hidden from staff), browser/page details attached, summary.
- **Data migration** (licence `migration`, schema `mig`): patient CSV template; check first (columns found by common names, every row checked, duplicates by NHI or name + date of birth), import only when asked, undo within 30 days (patients changed or used since are kept).
- **Finance, HR and payroll links** (licence `erp`, schema `erp`): journal files (invoices Dr receivables / Cr sales and tax; payments Dr bank / Cr receivables; always balanced) and worked-hours files from the roster, in Oracle Fusion, SAP S/4HANA, Workday or plain CSV layouts; protected exports; every file recorded. Xero stays as it is.
- **Everyone** (all roles except kiosk devices, including custom roles once on upgrade) gets awareness.learn, training.learn and helpdesk.raise.

## Not done, and why
- **Translated manuals (F4):** lessons, courses and screens use the language files like the rest of BrightPAS; the Word guides are still English only.
- **Remote support tools (C12):** the helpdesk records the browser and page; screen sharing is left to the hospital's own tools.
- **Sending files straight into Oracle/SAP/Workday:** files only (each needs the customer's own API account); upload by their finance team.
- **Practice emails** are sent through BrightPAS's own email gateway or downloaded as a protected list for the hospital's mail system; no outside phishing service is used.
