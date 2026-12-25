# ADR 0107 – Loose ends: HealthLink lab orders, Medsafe safety reports, automatic failover, smart cards (0.90.0)

## Status
Accepted (25 Dec 2026). Lance said "yes please" to the 0.90 proposal: HealthLink eOrder, electronic safety reports to Medsafe, automatic
failover, smart card testing and re-checking the robot sign-in that hit the rate limit in 0.89. Where a piece needs outside access or a real
card reader, build and test what can be built and say plainly what is left.

## Context
Honest limits left by earlier releases: lab orders were HL7 files with no checks and nothing read back (0.80); adverse events had clocks and a
plain report text but nothing a regulator takes (0.89); database failover was by hand and the patient gateway forwarded to one server only
(0.85); smart card sign-in (0.86) had never been tried with a card and IIS had to be set by hand. The 0.89 robot run lost one flows step to the
sign-in rate limit (10 calls a minute from one address).

## Decision
- **Robot sign-in pacing:** the robot keeps to 4 sign-ins a minute (each takes 2–3 of the 10 allowed calls) and, when a sign-in fails while
  others were made in the last minute, waits a minute before trying again. The server limit is unchanged.
- **HealthLink lab orders (labrequests):** the ORM^O01 follows HISO 10008.2:2024 (HL7 v2.4) more closely – message control id
  `RQ000001-1` (≤ 20 characters, counted up on each resend), practitioners as XCN with the Medical Council (NZMC) as assigning authority. A
  check runs before every send and on "Check the order message": type, version, control id, our facility code, the laboratory's receiving
  application and HealthLink EDI account (HealthLink destinations must have both), valid NHI, family name, date of birth, sex, NW order
  control, placer number and a coded test per OBR. Problems stop the send; warnings (no NHI, no requester CPN) are shown. Each laboratory can
  have an acknowledgements folder (the HealthLink inbox): ACK or ORR^O02 files are read every 10 minutes (or "Read laboratory replies now"),
  matched on MSA-2, and mark the order accepted, rejected or in error with the reason (MSA-3 and ERR); read files move to `done` or
  `unmatched`. A rejected order can be sent again.
- **Medsafe safety reports (trialsafety):** the CIOMS I form (the international suspect adverse reaction report Medsafe/CARM and sponsors take)
  as a PDF, boxes 1–25, participant by study number, age and sex only. New CIOMS details on the event: suspect medicine, dose, route,
  indication, therapy dates, dechallenge, rechallenge, other medicines, history. The form can be downloaded (protected by the export policy),
  emailed through the BrightPAS mail server, or made as an Outlook draft – to carmreport@health.govt.nz by default, or the sponsor or
  ethics – and is then recorded as sent with how and to whom. Reports sent another way record the method (CARM web form, Ethics RM, EFT,
  sponsor portal). The email PDF is not password-protected because the regulator must open it; it holds no name, NHI or date of birth.
  Clocks are unchanged (ICH E2A: 7/15 days, stricter than Medsafe's draft guideline, where the sponsor reports fatal or life-threatening NZ
  SUSARs within 15 days).
- **Automatic failover:**
  - *Patient gateway:* gateway.json may list up to 5 standby main servers (farm nodes or the disaster-recovery server). When the server in use
    can't be reached (connection refused, name or TLS failure – the request never arrived) the gateway marks it down for 30 seconds and goes
    to the next; requests without a body are retried at once, a request with a body gets "try again" and the next goes to the standby. The main
    server is tried first again after 30 seconds. Every server must show a pinned gateway-link certificate. Setup: `gateway-package
    --standby-address …` writes a `.bhsb` file (the link certificate, protected by the package password); `gateway-standby --package-file
    x.bhsb` on each standby installs it and opens the gateway port for the gateway only.
  - *Database:* `Setup --sql-listener` writes MultiSubnetFailover=True (and connect retries) for an Always On listener; availability group
    errors during a failover (976, 978, 983, 3948) are retried like other short outages. Resilience shows "Automatic failover is ready" only
    with a healthy synchronous secondary set to automatic failover and the listener connection; otherwise it says what is missing.
  - *Background jobs:* unchanged – the farm lease (0.49) already moves them to another server within about 90 seconds.
- **Smart cards:** a card authority (the CA certificates that issue staff cards, PEM, up to 10) can be set under Cards and badges; cards must
  then chain to it (custom root trust) instead of the server's own roots. Cards must also be marked for client authentication or smart card
  logon. "Check my card" (sign-in page when smart cards are on, and Cards and badges) shows what the server reads – holder, issuer, dates,
  trusted, revocation, meant for sign-in, registered, thumbprint – and why it would not sign in, without any account name. Setup now sets IIS
  to accept (never require) client certificates on `/api/auth/card` only.

New gates are off: no acknowledgements folder means nothing is read; no standby servers means the gateway works as before; no card authority
means the server's own trust as before; no listener flag means the same connection string.

## Not done (honest limits)
- HealthLink: not tried with a real HealthLink account or laboratory – that needs their EDI accounts, a test mailbox and the lab's
  conformance sign-off. NZPOCS codes are not mapped (orders carry each laboratory's own codes); no ORU for radiology orders.
- Medsafe: there is no electronic gateway (no E2B) – reports go by email, the CARM web form, Ethics RM or EFT. MedDRA coding is not done.
  The sponsor still owns regulator reporting.
- Failover: no automatic failover without an availability group or failover cluster; the DR site is not switched for staff (DNS or the load
  balancer does that); failover not yet tried on a real availability group.
- Smart cards: tested only with generated certificates – a real reader, card middleware and the hospital's CA still need testing on site
  (TLS 1.3 post-handshake client certificates need HTTP/1.1 in some browsers).
