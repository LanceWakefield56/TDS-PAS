# BrightHMS – go-live checklist for Tasman Day Surgery (0.42.0)

Tick each item, with who and when. Nothing with real patients until every **Must** is done.

## Server and security (Must)
- [ ] Live server built (Windows Server 2022/2025, SQL Server 2022 **Standard**, IIS) – not the test VM
- [ ] BrightHMS installed with Setup → 2; Setup → 4 security test passes (no failures)
- [ ] Trusted HTTPS certificate (not self-signed); renewal date in the calendar
- [ ] `sa` disabled; BrightHMS uses its own least-privilege database account (Setup does this)
- [ ] Backups set up (Setup → 6) with a second copy off the server; first restore test passed
- [ ] Database encryption on (Setup → 8); certificate files + password in the safe
- [ ] Key recovery set up (System health); recovery file + passphrase in the safe
- [ ] Production licence installed (not the sandbox licence); production vendor key pair
- [ ] Setup.exe code-signed
- [ ] Independent penetration test done; findings fixed or accepted by the GM
- [ ] Cloudflare Access (or VPN) in front for outside access; "Access from outside" settings checked; admin areas on site only
- [ ] Microsoft 365 sign-in tested with a staff member and a contractor guest (if used)
- [ ] Patient links from home go through the **patient gateway** (Setup → 10 on the main server, → 11 on the DMZ server): link test passed; `/signin` on the patients address answers "not found"; the main server itself is not published to the internet
- [ ] Gateway server: Windows Server 2025, workgroup, updates on, no inbound ports open, TLS 1.0/1.1 off; gateway package file deleted after import
- [ ] Penetration test covered both servers (main and gateway)

## Privacy and governance (Must)
- [ ] Privacy impact assessment (PIA) signed off by the Privacy Officer and GM
- [ ] Roles and permissions reviewed: who sees patient details on lists (theatre.details), who is lists-only
- [ ] Clinical sign-off of rule sets in use: triage and early warning, medicines, follow-up scripts, consent sheets
- [ ] Break-glass procedure and audit review agreed (who reviews, how often)
- [ ] Data retention settings agreed (endoscopy video, scribe audio, documents)

## Data and cutover (Must)
- [ ] Organisation set up: rooms (theatres, Clinic), clinicians with HPI/credentials, procedures and fees, funders
- [ ] Staff accounts created with the right roles; roster staff linked to accounts; roster roles set
- [ ] Future bookings moved from TeamUp (import or re-keyed) and checked list by list
- [ ] Cutover date agreed; TeamUp read-only from that day, kept for reference for an agreed period
- [ ] Paper fallback ready (printed day lists, downtime forms) – see the support runbook

## People (Must)
- [ ] Short training per role: reception/admin, nurses, surgeons/anaesthetists, CSSD, roster manager
- [ ] My day installed on staff phones (Add to Home screen) and tested from outside
- [ ] A named person to call for problems in the first two weeks

## Integrations (when used)
- [ ] SMS (Modica) and email live test
- [ ] HealthLink letters live test; lab results interface
- [ ] Windcave payments UAT and merchant agreement; Xero connected
- [ ] Health NZ NHI/HPI, NZePS, NBRS agreements and conformance
- [ ] Devices (monitors, endoscopy tower, washer-disinfector) tested with real files

## First weeks
- [ ] Day 1: System health green; morning check by the named person
- [ ] Week 1: daily check-in with staff; issues logged
- [ ] Week 2: first Sunday restore test passed; review audit log (break-glass, patient record views)
- [ ] Month 1: review with GM; decide next modules
