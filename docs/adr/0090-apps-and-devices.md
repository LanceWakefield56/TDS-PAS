# ADR 0090 – Apps and devices: staff app, patient kiosk, nurse call (0.73.0)

## Status
Accepted (13 Dec 2026). Build list 0.73 (B4 staff mobile app, B7 patient app and kiosk, B13 nurse call, RTLS and wearables).

## Context
Leading hospital systems have a staff phone app (secure messages, on-call paging, handover), patient self check-in, and links to nurse call, real-time location (RTLS) and wearable monitors. BrightPAS already has an installable app (0.40 PWA, My day), nursing handover (0.39), the patient portal and questionnaires, and follow-up outcome surveys (PROMs).

## Decision
- **One project, three modules** (`BrightPAS.Modules.Apps`), each its own licence and schema: `staffapp` (sapp), `kiosk` (kiosk), `nursecall` (ncall). Scripts 73-kiosk.sql, 73-nursecall.sql, 73-staffapp.sql.
- **Staff app:** conversations between named staff (optional patient link, unread counts, read marks), an on-call rota by team and date with a backup, and pages to whoever is on call today. A page must be acknowledged; `PageEscalationWorker` sends it to the backup after 2 (emergency), 5 (urgent) or 15 (routine) minutes. Works on phones through the existing installable app; nothing is stored on the phone. Handover stays in nursing.
- **Patient kiosk:** a user with the new **Kiosk device** role (kiosk.use only, no tasks) signs in once on the kiosk and opens `/kiosk/screen` (outside the menu frame). The patient types family name and date of birth; exactly one match is needed (none or several → "see reception"). Today's booked outpatient appointments are marked arrived (`Web/Integration/KioskArrivals.cs`, only when outpatients is licensed). The screen shows the first name, appointment times and directions to the place whose match text is in the clinic name (else Reception), then clears after 20 seconds. Staff see today's check-ins, places and **interpreter bookings** (language, time, in person or remote, status). Wayfinding is plain directions; PROMs stay in follow-up.
- **Nurse call, locations, wearables:** calls (room/bed, kind, raised, answered) with response times; tags on staff, patients and equipment with the last zone seen; wearable readings with warnings (heart rate under 40 or over 130, SpO₂ under 92%, temperature under 35 or 38.5+, breathing under 8 or over 25). Systems send event **lines** (`call`, `answer`, `seen`, `reading`) to `/api/nursecall/import`; staff can import a file of the same lines (the file fallback every connection needs). Times without an offset are NZ time.
- Permissions: staffapp.use/rota; kiosk.use/manage; nursecall.view/answer/manage/feed (Integration Administrators feed and manage).
- BrightPAS suggests; clinicians decide. Warnings never block.

## Consequences
- Vendor feeds (nurse call, RTLS, wearables) need set-up with each vendor; push notifications to phones and SMS paging gateways are later work (pages show in the app and on the switchboard).
- Kiosk devices must be locked down (full-screen browser, no other apps); the kiosk account can only check in.
