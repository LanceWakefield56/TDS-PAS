# ADR 0095 – Security hardening and test robots: attack robot, GUI flows robot, SQL Server lockdown, Galactica Vault, tamper checks (0.78.0)

## Status
Accepted (14 Dec 2026). Lance asked (14 Dec) for this as the top priority: "do all of this in the next build". Build list 0.78; later releases move down one (0.79–0.86).

## Context
BrightPAS holds patient and money data, which makes a hospital a ransomware and extortion target. Each release already had endpoint-security tests and a page robot, but nothing that behaved like a determined attacker, nothing that checked menus and pop-ups made sense, and Setup left SQL Server close to its defaults.

## Decision
- **Attack tests in the test suite (run every build, `AttackTests`):**
  - Every default role against every endpoint above its permissions: must get 403.
  - Every endpoint fuzzed (route, query and typed bodies built from the endpoint's own types) with SQL injection, script, path, format, huge, negative and Unicode values: no 500, no leaked stack traces/SQL/paths, no reflected script, no cookies set, no answer slower than 20 s. Fixes: bad input now answers 400/404/409 with a reference (`PasLogging.BadInput`), and the null guards it found.
  - Password guessing locks the account; sprays from one address are throttled; the session cookie is `__Host-`, Secure, HttpOnly, SameSite=Strict and dies at sign-out; forged cookies refused; security headers, Host header tricks, TRACE and method override, secret files.
  - Request floods: new per-session/per-address API limit (`Security:ApiRequestsPerMinute`, default 1500, 0 = off).
  - One hospital cannot see another's patients: record-level checks added to ED visits and theatre bookings.
  - The website has no route to, and no reference to, the Galactica Vault.
- **Attack robot for installed servers** (`tools/BrightPAS.TestBot/Attack.cs`, area `attack`): headers, HTTPS redirect, secret and source files, odd HTTP verbs, anonymous access to sensitive paths, CSRF-less sign-out, password sprays until throttled, oversized bodies, hostile sign-in and search values, and low-privilege demo users trying admin actions. Only ever pointed at our own test servers.
- **GUI flows robot** (`Flows.cs`, area `flows`): menus (duplicates, long names, groups too big), each page from the menu, tabs and reload, Back, focus rings, and every pop-up (title, labelled fields, focus, fits, Esc and × close it). Found and fixed: menu groups of 22–32 items split, "Open patient" shown without permission, technical wording.
- **SQL Server lockdown by Setup** (`DatabaseLockdown.cs`, run at install, upgrade and Setup menu 13): risky features off (xp_cmdshell, OLE, CLR, cross-database chaining, ad hoc queries, remote access, external scripts, Database Mail), password policy on SQL logins, a server audit, guest removed, TRUSTWORTHY off, the website account denied backup, schema changes, ownership and changing or deleting the audit trail; sa disabled when safe. TDE offered after install (not Express); backups encrypted with the TDE certificate. Checks shown on System health.
- **Galactica Vault** (`GalacticaVault.cs`, Setup menu 14/15): nightly, a write-once encrypted capsule of patient, finance and key data in its own file format (not a database), sealed with the vault's own RSA-4096 public key; the private key lives only on the admin's USB vault card with a passphrase. Capsules are read-only, chained by hash (any change, gap or removal is detected), the folder can be a NAS share or offline disk, and the scheduled task can add but not delete. The website has no route or code to reach it. Restore writes CSV, JSONL and an index page.
- **Tamper checks:** the release signs a list of every program file (`integrity.sig`, vendor key); System health shows "Program files unchanged" and the website logs a critical alert on start if any file changed, went missing or was added.
- **Front end:** minified, no source maps, comments and debugger statements removed; XML docs removed from the release.

## Not done, and why
- **.NET obfuscation:** free obfuscators break BrightPAS's JSON (anonymous and internal types). Nothing can make software 100% impossible to reverse-engineer; the business logic stays on the server and the licence is signed. Plan: a commercial obfuscator and a code-signing certificate in 0.84 Deployment.
- A human penetration test is still needed before real patient data.

## Consequences
- Every release runs the attack tests; the robot's `attack` and `flows` areas run with the full robot.
- Setup changes SQL Server settings; a DBA should review them on shared servers. Vault keys must be kept safe: lose the USB card and passphrase and the vault can't be opened.
