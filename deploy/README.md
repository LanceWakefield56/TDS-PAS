# Deploying BrightPAS (0.87.0, ADR 0104)

BrightPAS can run four ways. The Windows way (Setup.exe on Windows Server with IIS and SQL Server) stays the main, fully supported one.

| Way | For | Files |
|---|---|---|
| Windows Server + IIS (Setup.exe) | Most hospitals | `BrightPAS-Setup-<v>.exe` |
| Silent push (Intune / Configuration Manager) | Hospitals that deploy everything centrally | `Setup.exe silent-package` |
| Linux containers (Docker) | Test, training, small sites | `deploy/docker` |
| Kubernetes | Large hospitals, cloud, hosted service | `deploy/kubernetes`, `deploy/hosting` |

SQL Server always stays a proper SQL Server (on its own server, Azure SQL Managed Instance, or similar) with backups and encryption.

## 1. Silent install with Intune or Configuration Manager

1. On a test server, answer the questions once and save them: `BrightPAS-Setup-<v>.exe install --save-answers answers.json --what-if`.
2. Make the package: `BrightPAS-Setup-<v>.exe silent-package --answers answers.json --out D:\BrightPAS-Intune`.
3. The folder holds `install.cmd`, `uninstall.cmd`, `detect.ps1` and a README. Intune: wrap it with the Win32 Content Prep Tool,
   install `install.cmd`, uninstall `uninstall.cmd`, run as System, detection rule = `detect.ps1`.
4. Exit codes: 0 done, 2 a step failed (see `C:\ProgramData\BrightPAS\logs`), 3 unexpected error.
5. A SQL login password goes in `BRIGHTPAS_SQL_PASSWORD` in the deployment tool – never in the answer file.

`uninstall.cmd` removes the website only. The database, keys and backups stay.

## 2. Support from the command line (`Setup admin`)

Works on Windows and Linux, straight on the database, also while the website is down. Every change is in the audit log as `setup-admin`.

```
Setup.exe admin status
Setup.exe admin users
Setup.exe admin unlock jsmith
Setup.exe admin reset-mfa jsmith        (lost phone: sets up two-step sign-in again at next sign-in)
Setup.exe admin deactivate jsmith       (the last System Administrator cannot be deactivated)
Setup.exe admin activate jsmith
Setup.exe admin setting-get security.passkeys
Setup.exe admin setting-set security.passkeys on
```

Add `--sql-server NAME --database BrightPAS` (and `--sql-user` with `BRIGHTPAS_SQL_PASSWORD`) when not run on the database server.
Settings that hold secrets cannot be read or changed here.

## 3. Citrix, Remote Desktop and shared computers – printing

On Citrix every session comes from the Citrix server's address, so BrightPAS cannot tell which desk a person is at.

1. Administration → Security & printers → **Print locations**: add each area (code, name, its wristband and label printer, the name of
   its document printer). Add network address ranges for ordinary PCs (e.g. `10.1.20.0/24`) – they are then found automatically.
2. On Citrix / shared desktops, staff pick the location in the top bar (🖨). It is remembered on that browser.
3. Or publish the BrightPAS link with the location in it: `https://brightpas.hospital.org/?location=ADM-DESK`.
4. Wristbands and labels then go to that area's printer. Documents print through the browser to the session's printer – map the
   area's printer in Citrix (session printers policy) and its name shows to staff as a reminder.

No print locations set up = every computer uses the default printers, exactly as before.

## 4. Linux containers (Docker)

Build the image from source (`docker build -f deploy/docker/Dockerfile -t brightpas:<v> .`) or from the release files
(`deploy/docker/Dockerfile.release` with `BrightPAS-Web-<v>.zip` and `BrightPAS-Setup-<v>-linux-x64`).

The image runs as a non-root user on port 8080 with NZ time. TLS ends in front of it (proxy, load balancer or ingress).
`deploy/docker/docker-compose.yml` runs SQL Server, the database job, BrightPAS and a small HTTPS proxy on one machine – for test and
training. It uses the SQL `sa` login for simplicity; live systems use a least-privilege login.

Settings the image reads (environment variables):

| Setting | Meaning |
|---|---|
| `ConnectionStrings__Pas` | Database connection |
| `DataProtection__KeysPath` | Folder for the sign-in/encryption keys (a shared volume when there is more than one copy) |
| `DataProtection__CertificatePath` + `BRIGHTPAS_DP_CERT_PASSWORD` | Certificate that protects those keys on Linux (System health warns without it) |
| `DataProtection__KeyVaultKeyUri` | Or protect the keys with Azure Key Vault |
| `Hosting__ProxyNetworks` | Networks of the proxy/ingress allowed to say a request came in over HTTPS |
| `Hosting__PlainHealthProbes` | `true` lets `/health` and `/health/ready` answer over plain HTTP for container probes |
| `Hosting__Customer` | Hosted customer code (System health, metrics label) |
| `Https__Port` | The public HTTPS port (for redirects) |

## 5. Kubernetes

`deploy/kubernetes/brightpas.yaml` has: settings, a `db-init` job (creates or upgrades the tables – run it before each upgrade), the web
deployment (2+ copies, rolling updates with no downtime, readiness `/health/ready`, liveness `/health`, non-root, no privileges), a shared
key volume (ReadWriteMany), service, ingress with TLS, autoscaler (2–6), disruption budget and a network policy (only the ingress gets in;
the pods reach only SQL Server, DNS and HTTPS).

1. Push the image to your registry and set it in `kustomization.yaml`.
2. Copy `secret.example.yaml` to `secret.yaml`, fill it in and apply it (never commit it), plus the `brightpas-dp-cert` and `brightpas-tls` secrets.
3. `kubectl apply -k deploy/kubernetes`.
4. First administrator: the db-init job's log shows the one-time set-up code (`kubectl logs job/brightpas-db-init`).

## 6. Hosted service (one company runs BrightPAS for several customers)

Each customer gets its **own namespace, own database, own copy of the app, own keys and own web address** – customers never share a
database or a running copy. `deploy/hosting/new-customer.sh <code> <web-address> <sql-server>` makes the overlay; fill in its secret and
`kubectl apply -k deploy/hosting/customers/<code>`. The customer code shows in System health and as `customer="…"` on `/metrics`.

## Honest limits (0.87.0)

- No MSI installer: silent installs use Setup.exe with an answer file (Intune and Configuration Manager both support this).
- Hosting is one database and one app copy per customer, not one shared multi-customer database.
- The Linux image has no document text recognition (OCR) – it needs the Windows OCR engine. Everything else works.
- Setup's Windows-only steps (IIS, SQL Server install, scheduled backups, TDE) are not used on Linux; use your platform's tools.
- The Kubernetes files are a starting point checked for correct structure; each hospital's cluster (storage class, ingress, registry) differs.
