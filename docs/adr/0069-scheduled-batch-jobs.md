# ADR 0069 – Scheduled batch jobs (extract, transform, load)

Status: accepted (release 0.52.0, 7 December 2026)

## Context
Lance (6 Dec 2026) asked for SSIS-style workflows beside message-by-message interfaces: copy rows on a schedule between systems and files.

## Decision
1. **BatchJob / BatchRun** (msg.BatchJobs, msg.BatchRuns). Source: a SQL SELECT on the connection of an existing SQL interface (read-only
   checks as for SQL interfaces), or CSV/Excel files dropped in a folder (moved to processed/failed afterwards, 10 files per run).
2. **Transform:** each row becomes a flat JSON object; an optional live mapping (JSON → any format, with its filters and translation
   tables) turns it into the destination's format. Rows that fail are counted and the first 20 reasons kept on the run.
3. **Load:** queued on any outbound interface (MLLP, REST, folder, SQL write…) – one message per row, or all rows as one CSV/Excel file.
4. **Schedule:** every N minutes (5 min – 7 days) or daily at HH:mm in the organisation's time zone (a time skipped by daylight saving
   runs an hour later), or only when run. `BatchJobWorker` runs due jobs on the background server (web farm safe). Max 50 000 rows a run.
5. Messaging › Batch jobs page (integration managers): add/change, Run job now, history.

## Not yet
Incremental extracts with a watermark per job, lookups/joins between sources, parallel steps, writing several destinations at once.
