# BrightPAS – support runbook (0.41.0)

Plain steps for the person looking after BrightPAS at Tasman Day Surgery. Logs: `C:\ProgramData\BrightPAS\Logs` (Setup) and `C:\ProgramData\BrightPAS\logs` (web). For help, run BrightPAS-Setup.exe → 5 and send the diagnostics zip.

## Every morning (2 minutes)
1. Administration → **System health**. Everything green or "Info"? Done.
2. Red **Nightly backup** or **Restore test**: see "Backups" below before anything else.

## BrightPAS will not open
1. Can you reach the server (Remote Desktop)? If not: power, network, hosting provider.
2. On the server: IIS Manager → Application Pools → **BrightPAS** started? If stopped, start it; if it stops again, open Event Viewer → Windows Logs → Application, and the newest file in `C:\ProgramData\BrightPAS\logs`.
3. SQL Server running? Services → SQL Server (MSSQLSERVER or SQLEXPRESS) → Start.
4. Certificate expired? Browser shows a certificate warning → renew the certificate, then Setup → 2 with `--certificate-thumbprint`.
5. From outside only? Check Cloudflare Zero Trust → Tunnels shows the tunnel healthy; restart the `cloudflared` service on the server.

## Someone cannot sign in
- Locked out (too many tries): Administration → Users → Unlock.
- Lost phone (authenticator): Users → Reset phone app; they set it up again at next sign-in.
- Microsoft 365 sign-in says "no BrightPAS account": their BrightPAS account needs the same email address as their Microsoft account.
- Left the organisation: Users → Offboard (switches off sign-in, removes future shifts, closes leave and swaps).
- Emergency access to a record: break-glass (the reason is recorded and reviewed by the Privacy Officer).

## Backups
- Red **Nightly backup**: on the server, Task Scheduler → BrightPAS → "Backup full" → last run result. Common causes: disk full (free space or change folder with Setup → 6), the share for the second copy unreachable, SQL Server stopped.
- Run one now: BrightPAS-Setup.exe → 6 (sets up again and takes a backup) or `BrightPAS-Setup.exe backup --kind full --sql-server localhost --backup-folder D:\BrightPASBackup`.
- Red **Restore test**: the backups may not be usable – treat as urgent; send the RestoreTest log.

## Patient links do not open from home (patient gateway)
- On the main server: Administration → System health → Patient gateway. Red certificate: run Setup → 10, copy the new package to the gateway, run Setup → 11 there.
- On the gateway server: open `C:\ProgramData\BrightPAS\Gateway\Logs\gateway-<date>.log`. "502: main server not reachable" – check the main server is up and the firewall between the DMZ and the main server allows TCP 8443 from the gateway. "404 (not a patient address)" for a patient page – send the log for help.
- Cloudflare dashboard → Zero Trust → Networks → Tunnels: the tunnel should be Healthy (restart the cloudflared service on the gateway if not).
- Staff are not affected by a gateway problem: BrightPAS keeps working inside the hospital.

## Restore after data loss or corruption (same server)
1. Tell staff to stop using BrightPAS; stop the BrightPAS application pool.
2. SQL Server Management Studio → Databases → BrightPAS → Tasks → Restore → Database → choose the time (full + log backups) → restore with "Overwrite".
3. Start the application pool; check System health and a few recent records.

## Server lost (new server)
1. Install Windows Server, SQL Server and BrightPAS (Setup → 2, same database name).
2. If the database was encrypted (TDE): restore the certificate into master first: `CREATE CERTIFICATE BrightPAS_TDE FROM FILE = '...cer' WITH PRIVATE KEY (FILE = '...pvk', DECRYPTION BY PASSWORD = '...')` (files and password from the safe).
3. Restore the newest backup from the second-copy location (step above).
4. BrightPAS-Setup.exe → 9 **Recover encryption keys** with the recovery file from the safe and its passphrase. Restart the application pool.
5. Open a patient document to check it opens. Set up key recovery again (System health) and backups again (Setup → 6).

## Things to keep in the safe
| What | Made by | Needed for |
|---|---|---|
| TDE certificate files (.cer + .pvk) and password | Setup → 8 | Restoring an encrypted backup on another server |
| Key recovery file (.pem) and passphrase | System health → Set up key recovery | Opening documents and stored passwords on another server |
| Licence file | Vendor | Reinstalling |
| Gateway package password (not the file – make a new package instead) | Setup → 10 | Re-importing on a rebuilt gateway server |
| Break-glass administrator details | First set-up | Getting in when no administrator can |

## Updates
Download the new release into `OneDrive\TDS-PAS\<version>`, read "Upgrading to <version>" in the installation guide, take a backup (Setup → 6), then run the new Setup → 2 out of hours.
