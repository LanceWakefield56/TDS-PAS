# ADR 0051 – Look and tips for everyone; moving the database (another SQL Server or PostgreSQL)

Status: Accepted (0.38.0)

## Context
Lance asked (28 Nov 2026) for admin features: GUI themes (light, dark, bold), hint and tip bubbles that can be switched on or off, and the ability to move the database to a different server and possibly a different database such as PostgreSQL. He also asked that the screens be "well made, innovative, easy, and work for a wide range of people". Installer dependency work is a separate thread and is not part of this decision.

## Decision – look and tips
- **Themes:** Automatic (follows Windows light/dark), Light (as before), Dark, Bold (strongest contrast, heavier lines and text). **Text size:** Normal / Large / Larger. Applied as attributes on `<html>` (`data-theme`, `data-text`, `data-tips`) – never inline styles, so the CSP is unchanged.
- Every colour in `styles.css` below the root block now goes through a CSS variable (`--c-<hex>`), generated once; the dark palette turns lightness around and is hand-tuned for the page, cards and top bar. Print always uses the light colours.
- **Saved per person on the server** (core.Settings `ui.user.<hash of user name>`, JSON) so the look follows the person to any computer, and kept in the browser so the sign-in page already matches. The administrator sets the **starting look** for everyone without their own choice (`ui.defaults`) under Administration › Look & tips, and can clear personal choices. Changing your own look needs no permission (`PUT /api/me/preferences`); the starting look needs Organisation set-up.
- **Tips:** `<Tip>` (a "?" bubble beside a heading or field; click/Enter, Esc closes; `role="tooltip"`) and `<PageTip>` (a short tip at the top of a page; "Got it" hides it for that person on that computer; Display & help can bring them back). Both disappear when the person switches tips off. Tips are written in plain language and state only what the screen really does.
- **Easier for everyone:** "Display & help" in the top bar; **Ctrl+K "Go to…"** opens any screen in the person's own menu by typing part of its name (read from the menu, so it never offers a screen they cannot use); a "Skip to the page" link; Windows "reduce motion" respected.

## Decision – moving the database
- **One place chooses the provider:** `Database:Provider` = `SqlServer` (default) or `PostgreSql`; `PasDatabase.Configure` sets up every context (SQL Server as before; Npgsql with retries).
- **PostgreSQL behaves like SQL Server:** text columns are `citext` (searches and unique names ignore case, as SQL Server's collation does); SQL Server index filters and check constraints are rewritten (`[Col]` → `"Col"`, bool `= 1` → `= TRUE`); DateTime is "timestamp without time zone" (Npgsql legacy timestamp switch); DateTimeOffset is stored as UTC (PostgreSQL keeps the instant, not the offset – same moment, offset 0 when read back); the audit chain lock uses `pg_advisory_xact_lock`. PostgreSQL 14 or later.
- **Administration › Move the database** (new permission `admin.database.move`, System Administrator only): 1 Where to (fields or a connection string; Test the connection – refuses the database in use and any database that already has BrightHMS tables; creates the database if missing), 2 Copy, 3 Check, 4 Switch.
  - SQL Server target: built with **Setup's own scripts** (embedded in the web app from `src/Installer/BrightHMS.Setup/Database`), so it is identical to a Setup database including reporting views and cross-schema keys. Constraints are paused, the scripts' starting rows removed, data bulk-copied with identities kept, constraints re-checked (`WITH CHECK`), identities reseeded. The append-only ledger audit table is only inserted into.
  - PostgreSQL target: tables from each context's model (`GenerateCreateScript`), foreign keys taken off for the copy and put back afterwards (so they are checked), binary COPY, identity sequences moved past the copied numbers.
  - Every table's row count is compared; any difference stops the move. The old database is never changed.
  - **Changes are paused** (HTTP 503 for API writes, reading still works) from the start of the copy until the administrator switches or cancels, so nothing is left behind.
  - **Switch** (type SWITCH): writes `appsettings.Database.json` in the website folder (`Database:Provider`, `ConnectionStrings:Pas`; read last so it wins), records the switch in both audit logs, restarts the site. Going back = delete that file and recycle the site. If the file cannot be written, the screen says which two settings to put in appsettings.Production.json.
- Moving between PostgreSQL databases, or from PostgreSQL back to SQL Server, uses the same copy.

## Consequences
- PostgreSQL is a **preview**: the full test robot must be run on it before real patients. Upgrades on PostgreSQL: Setup's upgrade scripts are SQL Server only; to upgrade, move to a new database with the new version (or back to SQL Server) until PostgreSQL upgrade scripts are added. Setup does not install PostgreSQL.
- `appsettings.Database.json` holds the new connection string (with a password if SQL sign-in is used) – prefer Windows sign-in for SQL Server; keep the file's permissions like appsettings.Production.json.
- Background workers are not paused during the copy (they make few changes); do the move out of hours.
- Tested: the full demonstration database copied to a new SQL Server database (audit chain intact, reporting views work) and to PostgreSQL, where every GET list endpoint was opened as six different roles with no errors, case-insensitive patient search, writes and the audit chain verified.
