# ADR 0066 – Several web servers (web farm), hospital number prefix, load test

Status: accepted (release 0.49.0, 7 December 2026)

## Context
Global plan (Lance, 6 Dec 2026): BrightPAS must grow from one day-stay unit to large hospitals and groups. One server is a single point
of failure and a ceiling on users. Background jobs (SMS, messages, folder watchers, MLLP, DICOM) must never run twice. Hospital numbers
were hard-coded "TDS…".

## Decision
1. **Cluster mode** from configuration (`Cluster:Mode` single|farm, `Cluster:Role` all|web, `Cluster:NodeName`). Single is the default
   and behaves exactly as before.
2. **Background-jobs lease** (core.ClusterLeases, 90 s, renewed every 30 s by `ClusterWorker`). Every background job is registered with
   `AddBackgroundJob`, which wraps it in `LeaderGated`: it runs only on the server holding the lease and is stopped there if the lease is
   lost; another server takes over within about 90 s. A server that cannot reach the database steps down before its lease could pass on.
   Node-local workers stay on every server: regional settings refresh, licence heartbeat, key recovery.
3. **Shared sign-in hand-offs** (core.SharedCache via `DbDistributedCache`, single-use `TakeAsync`): Microsoft 365 and single sign-on
   state/nonce/PKCE now work whichever server the provider returns to. No sticky sessions are needed (cookies use shared keys).
4. **Shared encryption keys:** `DataProtection:KeysPath` on a shared folder and `DataProtection:CertificateThumbprint` (same certificate
   on every server, LocalMachine\My) instead of per-machine DPAPI.
5. **Server list** (core.ServerNodes heartbeat) on System health: role, version, last seen; fails if no server runs background jobs, or
   if several servers use one database in single mode; warns on mixed versions and on farm mode without a shared-key certificate.
6. **Hospital number prefix** per organisation (`patients.mrnPrefix`, Regional settings, default TDS): new numbers only; search accepts any
   prefix + 7 digits; HL7 PID-3 assigning authority follows it.
7. **Load test tool** `tools/BrightPAS.LoadTest`: signs in demo accounts, N simulated users with think time repeat everyday read screens,
   reports requests/s and median/95th/99th percentile per screen; pass = 95% ≤ 800 ms and errors < 0.1%.

## Not yet
Per-hospital time zone and currency (needs every date calculation to carry a site – separate installs per time zone until then),
separation of staff and patient lists by hospital within one database, rate limits shared across servers (each server limits on its
own), read-only database replicas for reports.
