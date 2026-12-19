# ADR 0104 – Deployment (0.87.0)

## Status
Accepted (19 Dec 2026). Build-list C8 (hosted service), C9 (silent install and admin tool), C13 (Citrix and printers), C14 (Linux and
Kubernetes), plus code signing. Lance 19 Dec: "yes please" (go ahead with 0.87) and "ok lets assume we do the azure one, but can we also do self sign as well".

## Context
BrightPAS installed only with Setup.exe on Windows Server + IIS, answered by a person. Larger hospitals push software with Intune or
Configuration Manager, run Citrix (where every session has the server's address, so printers could not follow the desk), and some want
Linux, Kubernetes or a hosted service. Releases were not code-signed.

## Decision
- **Code signing:** `build-release.sh` signs Setup.exe, the licence manager and the BrightPAS DLLs. Azure Trusted Signing (Artifact Signing)
  when `AZURE_SIGNING_ENDPOINT`, `AZURE_SIGNING_ACCOUNT` and `AZURE_SIGNING_PROFILE` are set (signtool with the Azure dlib on Windows, or
  jsign elsewhere); otherwise a certificate file (`SIGN_PFX` + `SIGN_PASSWORD`) – for now the BrightPAS self-signed certificate (RSA 3072,
  5 years). With `SIGN_CER` the public certificate and a Group Policy / Intune guide for hospital IT ship in "Code signing". The private
  key is never in the repository. Signing that fails stops the release; a missing timestamp server only warns.
- **Setup `database`:** just the database steps (create, tables for licensed modules, first-administrator code, demo request) – Windows
  or Linux. Setup is also published for linux-x64 (`BrightPAS-Setup-<v>-linux-x64`) for containers and separate database servers.
- **Setup `admin`:** status, users, unlock, deactivate (not the last System Administrator), activate, reset-mfa, setting-get/set, straight
  on the database (works when the website is down). Each change is one transaction with an audit record on the application's own hash
  chain and lock (`setup-admin`, machine name as workstation). Settings holding secrets (hash, token, password, key, credential) are
  refused; demo.* and backup.* are managed by BrightPAS.
- **Setup `silent-package`:** from a saved answer file, a folder with install.cmd (silent install/upgrade), uninstall.cmd (website only –
  database, keys and backups stay), detect.ps1 (Intune / SCCM detection) and a README; Setup.exe and the web zip copied in. The SQL
  password stays in `BRIGHTPAS_SQL_PASSWORD`. Exit codes 0 / 2 / 3 documented.
- **Print locations (base system, in the patients schema – migration PrintLocations087):** code, name, address ranges (CIDR or single
  addresses), wristband and label printer, document printer name. A request's location is the `X-BrightPAS-Location` header (top-bar
  picker or `?location=CODE` in a published Citrix link, kept in the browser) or else the first active location whose ranges hold the real
  client address (trusted-proxy aware). Label/wristband printing (`IPrinterRouting`, optional in LabelService) uses the location's printer,
  else the default – no locations = exactly as before. Managed under Security & printers (`organisation.manage`), audited.
- **Linux and containers:** the web app already runs on Linux (framework-dependent publish). New: `DataProtection:CertificatePath` (PFX,
  password in `BRIGHTPAS_DP_CERT_PASSWORD`) to protect the key ring off Windows, a System health warning when keys are unprotected,
  `Hosting:ProxyNetworks` (believe X-Forwarded-Proto only from the ingress networks), `Hosting:PlainHealthProbes` (only GET /health and
  /health/ready over plain HTTP for container probes; off by default). EF SQL text no longer logged at Information. Images: `deploy/docker/Dockerfile` (from
  source) and `Dockerfile.release` (from release files) – non-root, port 8080, NZ time, nothing extra installed; docker-compose for test/training.
- **Kubernetes:** `deploy/kubernetes` – db-init job, web deployment (2+ replicas, rolling, readiness/liveness/startup probes, non-root, no
  privileges, no service-account token), shared key volume, service, TLS ingress, autoscaler, disruption budget, network policy.
- **Hosted service (C8):** one namespace, database, app copy, keys and address per customer (`deploy/hosting/new-customer.sh` makes the
  overlay). `Hosting:Customer` shows on System health and as `customer="…"` on `/metrics`. Chosen over a shared multi-customer database
  for separation of health data.

## Consequences
Windows installs and upgrades behave as before; every new option is off or empty by default. Honest limits: no MSI (Setup.exe + answer
file covers Intune/SCCM); hosting is not a shared-database multi-tenant; the Linux image has no OCR (Windows engine); Setup's Windows
steps (IIS, SQL install, scheduled backups, TDE) are not used on Linux; the Kubernetes files were checked for structure but not run on a
real cluster here (the container image itself was built and run against SQL Server in the cloud); the source-build Dockerfile was not run
here (no package download inside the sandbox's container builds); the self-signed certificate is trusted only where hospital IT installs it,
and cloud-built signatures have no timestamp (the timestamp server is not reachable from the cloud – a Windows build machine adds one).
