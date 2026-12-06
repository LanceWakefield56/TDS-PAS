# ADR 0059 – Patient gateway (DMZ), guided Setup by site size, and licensed-only tables

Status: accepted (release 0.42.0, 3 December 2026)

## Context
Patient-facing pages (pre-admission questionnaires, follow-up check-ins, e-consent, card payments, the patient portal) and the SMS and
card-provider callbacks must be reachable from the internet. Until now that meant publishing the main BrightPAS server – which holds the
database connection and every staff screen – through Cloudflare Tunnel. BrightPAS must also suit sites from a single VM (TDS, no Active
Directory) to multi-server enterprises, and a site should only carry the database tables for the modules it pays for.

## Decision
1. **Patient gateway.** A second VM in a DMZ (Windows Server 2025, workgroup) runs a small ASP.NET Core reverse proxy
   (`src/Gateway/BrightPAS.Gateway`) in IIS, bound to 127.0.0.1:443 with a Cloudflare Origin CA certificate. cloudflared on the same VM is the
   only way in (no inbound ports). It forwards only the addresses in `BrightPAS.Shared.PatientRoutes` (patient pages and their APIs, the
   built scripts and icons) with GET/HEAD/POST, written plainly (no `..`, encoded characters, double slashes); everything else is answered 404
   on the gateway. It strips cookies, authorisation and forwarding headers, and passes the patient's address (from CF-Connecting-IP, trusted
   only from the local connector) in `X-BrightPAS-Client-IP`. It holds no data and no database connection. Its log never contains patient
   tokens (`PatientRoutes.LogLabel`).
2. **Main server gateway port.** A second HTTPS binding on TCP 8443 of the same IIS site, with HTTP.sys negotiating client certificates
   (`clientcertnegotiation=enable`), and a Windows Firewall rule allowing 8443 from the gateway's address only. `PatientGatewayService`
   (first middleware after error handling) checks, for every request on that port: the remote address is the gateway's, the client
   certificate's SHA-256 thumbprint matches the stored one and is in date, and the address is a patient address – the same list, so a
   mistake on one side is caught by the other. Refusals are a plain 404. Accepted requests take the patient's address from the gateway
   header, count as outside (RemoteAccessService) and lose any cookies. Both sides pin each other's exact certificate; no certificate
   authority is involved. Single-server mode is unchanged.
3. **Setup.** On the main server, *gateway-package* makes both certificates (RSA 3072, two years), installs the link certificate, opens the
   port, stores `gateway.*` settings and writes a password-protected package (`.bhgw`, client PFX encrypted with AES-256). On the DMZ server,
   *gateway-install* checks the server, installs IIS, TLS hardening and the Hosting Bundle, imports the certificates (keys not exportable,
   read right for the app pool only), deploys the gateway, reports TLS 1.0/1.1, inbound web ports and domain membership, and tests the link
   end to end (main server ping on 8443, a patient file forwarded, staff addresses refused). *gateway-off* returns to a single server.
   System health and the gateway's own log warn 60 days before a certificate expires.
4. **Guided Setup.** `install` first asks: size (small/medium/large), this server's role (all-in-one, app, SQL, gateway, extra app),
   Active Directory, where SQL Server is, patient pages, off-site staff access, backups (with NAS user when there is no domain), sites and
   certificate. It shows the plan, saves the answers (never passwords – files containing password fields are refused) and runs only the
   matching steps; `--answers` repeats an install silently or on another server; `check --answers` checks the server suits the role.
   Without a domain the NAS sign-in is stored with DPAPI (machine scope) in a file only SYSTEM and Administrators can read, and used through
   WNetAddConnection2. With a domain, the app pool uses a gMSA (`--app-windows-login`) and the NAS the computer account.
5. **Licensed-only tables.** `BrightPAS.Shared.ModuleTables` maps each licensable module to its Setup scripts, schemas and dependencies.
   Setup creates the core platform's tables and those of the modules in the licence (`--licence` file, else the licence loaded in the
   database, else – no licence yet, demo data or `--all-modules` – every module), always upgrades modules that already have tables, and
   leaves out reporting views whose schemas are absent. BrightPAS treats a licensed module whose schemas are missing as unavailable (no
   screen, endpoint or background job touches it) and says to run Setup.

## Consequences
- The main server is never internet-facing; a compromise of the gateway exposes only the patient endpoints, which already require the
  secret link plus date of birth and are rate limited.
- Two VMs to patch and monitor; certificates to renew every two years (warnings 60 days ahead).
- Extra app servers, Always On, several gateways and SIEM forwarding are release 0.43.
- Medow scribe returns (`/api/scribe/inbound`) and the inbound integration REST interface are not patient addresses and do not pass the
  gateway; they stay on the internal network or Cloudflare Access.
- Both sides must be pen-tested before go-live with outside patient links.
