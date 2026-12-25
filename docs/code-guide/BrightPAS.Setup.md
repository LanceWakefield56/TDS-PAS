# BrightPAS.Setup

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Setup.exe: checks the server, installs or upgrades BrightPAS, runs database scripts, and has the support and recovery tools.

## [Checks/CheckModel.cs](../../src/Installer/BrightPAS.Setup/Checks/CheckModel.cs)

| Name | Kind | Note |
|---|---|---|
| CheckStatus | enum | Choices for CheckResult.Status. |
| CheckResult | record | Returned by IPrerequisiteCheck.Run and Check.Run. |
| SetupContext | record | Settings the checks need, gathered from command-line options or the guided prompts. |
| IPrerequisiteCheck | interface | One prerequisite check shown to the installer user in plain English. |

## [Checks/CheckRunner.cs](../../src/Installer/BrightPAS.Setup/Checks/CheckRunner.cs)

| Name | Kind | Note |
|---|---|---|
| CheckOutcome | record | Input to CheckRunner.new. |
| CheckReport | record | Returned by CheckRunner.Run, and passed to Ui.PrintReport. |
| CheckRunner | class | Runs all the checks before an installation and collects the results. |

## [Checks/ISystemProbe.cs](../../src/Installer/BrightPAS.Setup/Checks/ISystemProbe.cs)

| Name | Kind | Note |
|---|---|---|
| ISystemProbe | interface | Reads facts about the server. Separated from the checks so the checks can be tested on any machine with a fake probe; the real Windows implementation reads the registry and file system. |

## [Checks/PrerequisiteChecks.cs](../../src/Installer/BrightPAS.Setup/Checks/PrerequisiteChecks.cs)

| Name | Kind | Note |
|---|---|---|
| PrerequisiteChecks | class | The standard set of platform prerequisite checks, in display order. |
| PrerequisiteChecks.Check | class | One check: its name, group and the test to run. |

## [Checks/SystemProbe.cs](../../src/Installer/BrightPAS.Setup/Checks/SystemProbe.cs)

| Name | Kind | Note |
|---|---|---|
| SystemProbeBase | class | Cross-platform facts shared by both probes. |
| NonWindowsSystemProbe | class | Answers the checks on Linux, where Windows features do not exist. |
| WindowsSystemProbe | class | Reads the real state of a Windows server for the checks. |
| AncmImage | class | Reads the ASP.NET Core Module V2 global-module registration from applicationHost.config. |

## [Install/AdminTools.cs](../../src/Installer/BrightPAS.Setup/Install/AdminTools.cs)

| Name | Kind | Note |
|---|---|---|
| AdminTools | class | 0.87.0 (ADR 0104): command-line administration for scripts and remote support (Setup.exe admin …). Works on Windows and Linux and talks to the database directly, so it also works when the website is down. Every change is written to the audit log (same hash chain as the application) as user "setup-admin" with the machine name as workstation. |

## [Install/AppRollback.cs](../../src/Installer/BrightPAS.Setup/Install/AppRollback.cs)

| Name | Kind | Note |
|---|---|---|
| AppRollback | class | 0.85.0 (ADR 0102): every upgrade keeps the program files it replaces in "&lt;install folder>.previous", so a bad upgrade can be rolled back in a minute with "Setup.exe rollback". Only the program goes back: the database keeps the newer tables (upgrades only add tables and columns, which older versions ignore). If the upgrade must be undone in the database too, restore the backup taken before it. |

## [Install/DatabaseCare.cs](../../src/Installer/BrightPAS.Setup/Install/DatabaseCare.cs)

| Name | Kind | Note |
|---|---|---|
| BackupKind | enum | Choices for BackupOptions.Kind. |
| BackupOptions | record | Backup settings (spec 4.6). Folders are as SQL Server sees them; the copy folder should be on another machine or share. |
| DatabaseCare | class | 0.41.0 (ADR 0058): looking after the database – backups with checksums and verification, a second copy, retention, a restore test that really restores the latest backup into a scratch database and checks it, and encryption at rest (TDE). Results are written to core.Settings (backup.* / security.tde.*), so BrightPAS's System health page can show them without the web application needing any rights on msdb or the backup folders. |

## [Install/DatabaseLockdown.cs](../../src/Installer/BrightPAS.Setup/Install/DatabaseLockdown.cs)

| Name | Kind | Note |
|---|---|---|
| DatabaseLockdown | class | 0.78.0 (ADR 0095): locks SQL Server down for BrightPAS, on every install and upgrade and on demand (Setup → 13). Every step is safe to run again. Nothing here stops BrightPAS working; anything that could lock an administrator out (disabling 'sa') is only done when another administrator login exists and Setup itself is not signed in as 'sa'. The security test (Setup → 4) and the attack robot check every item afterwards (Checks). |

## [Install/DemoSteps.cs](../../src/Installer/BrightPAS.Setup/Install/DemoSteps.cs)

| Name | Kind | Note |
|---|---|---|
| RequestDemoDataStep | class | Demonstration / training systems (0.12.3, --demo-data): asks the website to fill a NEW, empty database with an invented, fully set-up practice (staff accounts, patients, lists, bookings, invoices, referrals, results, roster, interfaces). Refused when the database already has user accounts, so it can never touch a real installation. |
| WaitForDemoDataStep | class | Waits (up to 10 minutes) for the website to finish loading the demonstration data and reports the result. |
| DemoSignIn | class | What Setup prints for a demonstration system (the same details the website's sign-in page shows). |

## [Install/DeploySteps.cs](../../src/Installer/BrightPAS.Setup/Install/DeploySteps.cs)

| Name | Kind | Note |
|---|---|---|
| WebDeployOptions | record | Where the web application is installed and how it is published in IIS. |
| MessagingVendors | class | Vendor choices for the reminders module. Modica is the TDS default; credentials are entered later in BrightPAS (Reminders → Settings). |
| WebPackage | class | Finds and unpacks the web site files that Setup carries. |
| HostingBundleStep | class | Installs the .NET 10 Hosting Bundle if it is missing, or REPAIRS it when the runtime is present but the ASP.NET Core Module is not in IIS (happens when the bundle was installed before IIS). The installer must be next to Setup.exe. |
| VcRedistStep | class | 0.38: installs the Microsoft Visual C++ Redistributable (x64) used by scanned-document text recognition (OCR). Taken from next to Setup.exe (vc_redist.x64.exe) or downloaded from Microsoft. Not essential: a problem is a warning only. |
| AppDatabaseLoginStep | class | Creates a least-privilege database login for the web application (read/write data only; no schema changes). |
| WebFiles | class | Extracts the web package file by file, retrying files that are briefly locked or read-only. |
| DeployWebFilesStep | class | Copies the web application into place, writes its settings and locks down the folders. |
| MessagingVendorUpdate | class | Applies a vendor change chosen in Setup to an existing installation (new installations take it from appsettings). |
| ConfigureIisSiteStep | class | Creates the IIS application pool and HTTPS-only site. |
| WebHealthCheckStep | class | Checks the website answers over HTTPS. |

## [Install/Downloads.cs](../../src/Installer/BrightPAS.Setup/Install/Downloads.cs)

| Name | Kind | Note |
|---|---|---|
| IDownloader | interface | Fetches files from the internet. Replaceable so the steps can be tested without a network. |
| HttpDownloader | class | Real downloader (uses the server's proxy settings; TLS 1.2+ only, as the TLS step allows). |
| Dependencies | class | Where Setup gets missing software from, and how each download is checked before it runs (0.38). |
| Dependencies.HostingBundleInfo | record | Returned by Dependencies.ParseHostingBundle. |

## [Install/GalacticaVault.cs](../../src/Installer/BrightPAS.Setup/Install/GalacticaVault.cs)

| Name | Kind | Note |
|---|---|---|
| GalacticaVault | class | 0.78.0 (ADR 0095): the Galactica Vault – a last-resort copy of BrightPAS's data that survives a hack or ransomware attack on the live system. - Not a database and not a SQL backup: each "capsule" is one sealed file of compressed JSON lines, one section per table. - Sealed with a key the live system does not have: every capsule has its own random AES-256 key, locked with the vault's PUBLIC key. The matching PRIVATE key is made once at set-up, protected by a passphrase and kept OFF the server (USB in the safe). So the live system can add capsules but can never open them – an attacker who takes over the servers cannot read or quietly alter the vault. - Write-once: capsules are never changed or deleted by BrightPAS; each one is read-only and linked into a hash chain, so removing, replacing or editing any capsule is detected (vault-verify, which needs no key). - Out of sight: written by a scheduled task (not the website), to a folder or share only administrators know; the website has no address, setting or code that points at it – it only sees "last capsule: time, OK". - Recoverable on any Windows PC with Setup, the capsule and the private key: vault-restore writes plain CSV and JSON files plus a readable index, so patients can be looked up with no database or BrightPAS at all. |
| GalacticaVault.SectionInfo | record | Input to GalacticaVault.Header. |
| GalacticaVault.Header | record | Returned by GalacticaVault.ReadHeader and GalacticaVault.InvalidDataException. |

## [Install/GatewayLink.cs](../../src/Installer/BrightPAS.Setup/Install/GatewayLink.cs)

| Name | Kind | Note |
|---|---|---|
| GatewayJsonOptions | class | JSON settings shared by the gateway link files. |
| GatewayOptions | record | Options for the patient gateway (0.42, ADR 0059). |
| StandbyFile | record | 0.90: the gateway-link certificate (PFX protected by the package password) for standby main servers. |
| GatewayPackage | record | The password-protected file Setup makes on the main server and imports on the gateway server. |
| GatewayCertificates | class | Certificates for the gateway link. Both sides pin each other's exact certificate, so no certificate authority is involved. |
| GatewayScripts | class | PowerShell for both servers. Values are quoted with Q (single quotes doubled), never pasted raw. |
| GatewayMainServer | class | The main server's side: make the package and open the gateway port, or go back to a single server. |

## [Install/GatewaySteps.cs](../../src/Installer/BrightPAS.Setup/Install/GatewaySteps.cs)

| Name | Kind | Note |
|---|---|---|
| GatewayInstaller | class | 0.42 (ADR 0059): the steps that turn a fresh Windows Server 2025 VM in the DMZ into the BrightPAS patient gateway. |
| GatewayServerCheckStep | class | Setup step: checks that the gateway server is ready. |
| ImportGatewayCertificatesStep | class | Imports the client certificate (from the package) and the Cloudflare origin certificate into the computer's store, writes gateway.json. |
| GatewayState | class | Values one gateway step hands to the next during a single Setup run. |
| DeployGatewayFilesStep | class | Setup step: copies the gateway program files. |
| ConfigureGatewaySiteStep | class | Setup step: creates the gateway's IIS site and certificate binding. |
| GatewaySecurityReportStep | class | Reports TLS 1.0/1.1 state, inbound firewall openings and domain membership – things the gateway design depends on. |
| GatewayLinkTestStep | class | Proves the whole path: this server → main server (mutual TLS, pinned), and the local gateway site forwards patient pages but refuses staff pages. |

## [Install/InstallLog.cs](../../src/Installer/BrightPAS.Setup/Install/InstallLog.cs)

| Name | Kind | Note |
|---|---|---|
| InstallLog | class | Verbose installation log. Everything is written to the log file with a timestamp and level: each step, every PowerShell script and its full output, every SQL batch, timings and full error details (including stack traces). The console shows a readable summary (and everything with --verbose). Secrets (passwords, one-time codes, connection-string passwords) are always masked. |

## [Install/InstallModel.cs](../../src/Installer/BrightPAS.Setup/Install/InstallModel.cs)

| Name | Kind | Note |
|---|---|---|
| InstallOptions | record | Input to DatabaseCare.ScheduledTasks, GatewayMainServer.MakePackageAsync and others. |
| StepOutcome | enum | Choices for StepResult.Outcome. |
| StepResult | record | Returned by AdminTools.RunAsync, AdminTools.StatusAsync and others. |
| InstallContext | class | Everything a step needs; external effects go through replaceable interfaces so steps are testable. |
| IInstallStep | interface | One step of an installation. Steps must be safe to run again after a failure. |
| IInstallLog | interface | Where installation steps write what they do. |
| ProcessResult | record | Returned by IProcessRunner.RunPowerShellAsync, IProcessRunner.RunAsync and others. |
| IProcessRunner | interface | Runs another program; replaced in tests. |
| ProcessRunner | class | Runs another program and collects its output. |

## [Install/Installer.cs](../../src/Installer/BrightPAS.Setup/Install/Installer.cs)

| Name | Kind | Note |
|---|---|---|
| StepRecord | record | Returned by Installer.RunAsync. |
| Installer | class | Runs the platform installation steps in order and stops at the first failure. |

## [Install/NasCredential.cs](../../src/Installer/BrightPAS.Setup/Install/NasCredential.cs)

| Name | Kind | Note |
|---|---|---|
| NasCredential | class | 0.42 (ADR 0059): sites without Active Directory sign in to the NAS with a NAS user. The backup task runs as SYSTEM, so the user name and password are kept encrypted for this computer only (Windows DPAPI, machine scope) in a file only SYSTEM and Administrators can read. Before copying a backup the task connects to the share with them (WNetAddConnection2 – the password never appears on a command line). With a domain, the NAS share instead grants the server's computer account, and nothing is stored. |
| NasCredential.Stored | record | The network share user name and encrypted password as kept in the file. |
| NasCredential.NetResource | struct | The structure Windows needs to connect to a network share. |

## [Install/PowerShellScripts.cs](../../src/Installer/BrightPAS.Setup/Install/PowerShellScripts.cs)

| Name | Kind | Note |
|---|---|---|
| PowerShellScripts | class | PowerShell used by the installer. Each script is safe to run more than once and throws on error ($ErrorActionPreference = 'Stop'), which makes PowerShell exit with a non-zero code. |

## [Install/SetupAnswers.cs](../../src/Installer/BrightPAS.Setup/Install/SetupAnswers.cs)

| Name | Kind | Note |
|---|---|---|
| SetupAnswers | record | 0.42 (ADR 0059): the short set of questions Setup asks first. The answers decide which steps run on this server, and are saved to an answer file so the same install can be repeated, run silently, or done on the other servers of the site (--answers file.json). Passwords are never written to the file: they come from the prompt or from environment variables. |
| SetupAnswers.Sizes | class | The hospital sizes offered by Setup. |
| SetupAnswers.Roles | class | The server roles offered by Setup. |
| SetupAnswers.SqlLocations | class | Where SQL Server can be: this server or another. |
| SizingChecks | class | `check --answers file.json`: does this server suit the chosen size and role? |
| SizingChecks.Minimum | record | Returned by SizingChecks.For. |
| SqlFirewallStep | class | SQL server role (medium sites): SQL Server's port open to the app server(s) only. |
| SaveSiteAnswersStep | class | Records site-wide answers BrightPAS can show and use later (sites for 0.44, off-site access choice). |

## [Install/SilentPackage.cs](../../src/Installer/BrightPAS.Setup/Install/SilentPackage.cs)

| Name | Kind | Note |
|---|---|---|
| SilentPackage | class | 0.87.0 (ADR 0104): writes a folder that Microsoft Intune, Configuration Manager (SCCM) or any deployment tool can push: install.cmd (silent install from a saved answer file), uninstall.cmd (removes the website, keeps the database, keys and backups), detect.ps1 (says whether this version is installed) and README.txt. Setup.exe and the web package are copied in when found. Exit codes: 0 done, 2 failed (details in the log), 3 unexpected error; 3010 is never used (no reboot needed by the web install). |

## [Install/SqlPrivatePort.cs](../../src/Installer/BrightPAS.Setup/Install/SqlPrivatePort.cs)

| Name | Kind | Note |
|---|---|---|
| SqlPrivatePort | class | 0.79.0 (ADR 0096): SQL Server on an uncommon, private port. Moves the local SQL Server instance off 1433 to a fixed port picked at random (or chosen), forces encrypted connections, switches SQL Browser off (so the port is not advertised), blocks the well-known SQL ports in Windows Firewall and allows the new port only from the BrightPAS app server(s). SQL Server is restarted. Never used on a SQL Server on another machine. |
| SqlPrivatePortStep | class | Install step: after SQL Server is ready, move it to a private port when asked (or when Setup installed SQL Server Express itself). |

## [Install/SqlScripts.cs](../../src/Installer/BrightPAS.Setup/Install/SqlScripts.cs)

| Name | Kind | Note |
|---|---|---|
| SqlScripts | class | Embedded, idempotent schema scripts generated from the EF Core migrations (scripts/generate-db-scripts.sh). |

## [Install/Steps.cs](../../src/Installer/BrightPAS.Setup/Install/Steps.cs)

| Name | Kind | Note |
|---|---|---|
| CheckPrerequisitesStep | class | Re-runs the prerequisite checks before anything is changed; problems that later steps fix (IIS, hosting bundle) are allowed. |
| PowerShellStep | class | Runs one embedded PowerShell script (from a temporary .ps1 file) and logs its ERROR/WHERE lines when it fails. |
| InstallIisStep | class | Installs only the IIS features BrightPAS needs and removes risky ones. |
| InstallSqlServerStep | class | 0.38: on a single server with no SQL Server, downloads (or takes from next to Setup.exe) Microsoft SQL Server Express and installs it with TCP/IP on, so the following database steps work. Never touches an existing SQL Server. |
| HardenTlsStep | class | Turns off old TLS versions and weak ciphers (TLS 1.2+ only). |
| HardenIisStep | class | Removes the default site, hides server details, blocks unsafe requests and turns off detailed errors. |
| CreateDatabaseStep | class | Creates the BrightPAS database if it does not exist. |
| SqlHelp | class | Turns SQL Server connection errors into plain advice for the installer. |
| ApplySchemaStep | class | Runs the idempotent schema scripts in order (safe to run again on upgrade). 0.42 (ADR 0059): only the core platform and the licensed modules get tables; modules whose tables already exist are always upgraded; reporting views for absent modules are left out. |
| BootstrapCodeStep | class | Creates the one-time first-administrator set-up code. |

## [Install/TrainingCopy.cs](../../src/Installer/BrightPAS.Setup/Install/TrainingCopy.cs)

| Name | Kind | Note |
|---|---|---|
| TrainingCopy | class | 0.85.0 (ADR 0102): makes a training or test copy from the latest backup. Patient names, NHI and national ids, phone numbers, email addresses, street addresses and dates of birth (moved by up to 60 days, same year) are replaced with made-up ones; outgoing interfaces are switched off; screens show a "TRAINING COPY" banner. Clinical notes, letters and documents are NOT rewritten – treat the copy as patient information and give it only to staff who may see the live system. |

## [Program.cs](../../src/Installer/BrightPAS.Setup/Program.cs)

| Name | Kind | Note |
|---|---|---|
| Cli | record | Returned by CliParser.Parse and GuidedQuestions.Apply, and passed to GuidedQuestions.Ask. |
| CliParser | class | Reads the command line of Setup. Add every new command here. |
| Ui | class | Asks questions and prints messages in the Setup window. |
| GuidedQuestions | class | 0.42 (ADR 0059): the short set of questions asked before installing. Each answer has a sensible default from what Setup finds. |

## [Security/DatabaseProbes.cs](../../src/Installer/BrightPAS.Setup/Security/DatabaseProbes.cs)

| Name | Kind | Note |
|---|---|---|
| DatabaseProbes | class | SQL Server configuration, least privilege, audit-log integrity and application security state. |

## [Security/SecurityModel.cs](../../src/Installer/BrightPAS.Setup/Security/SecurityModel.cs)

| Name | Kind | Note |
|---|---|---|
| FindingStatus | enum | Choices for Finding.Status. |
| Finding | record | Part of SecurityReport.Findings. |
| SecurityTestOptions | record | Input to SecurityTester.RunAsync. |
| SecurityReport | class | Collects findings and writes the text and HTML reports. |

## [Security/SecurityTester.cs](../../src/Installer/BrightPAS.Setup/Security/SecurityTester.cs)

| Name | Kind | Note |
|---|---|---|
| SecurityTester | class | Runs every security self-test and returns the combined report. |

## [Security/ServerProbes.cs](../../src/Installer/BrightPAS.Setup/Security/ServerProbes.cs)

| Name | Kind | Note |
|---|---|---|
| ServerProbes | class | Windows, IIS and file-permission checks gathered with one read-only PowerShell script. |

## [Security/Standards.cs](../../src/Installer/BrightPAS.Setup/Security/Standards.cs)

| Name | Kind | Note |
|---|---|---|
| Standards | class | Maps every self-test finding to the module it protects and to the standards it gives evidence for, so the report can be filed as audit evidence (DAA certification, HISF self-assessment, privacy impact assessment). References are to chapters/domains, not to individual requirement numbers: the self-test is evidence towards a control, not proof of full compliance (the independent penetration test is still required – spec 11.1). |
| ModuleSuite | record | Black-box security checks for one licensed module. EVERY available module must have an entry (enforced by a build test), so adding a module without security tests fails the build. |
| ModuleSuites | class | The self-tests of each module, run from System health and after an installation. |

## [Security/WebProbes.cs](../../src/Installer/BrightPAS.Setup/Security/WebProbes.cs)

| Name | Kind | Note |
|---|---|---|
| WebProbes | class | Black-box penetration probes against the running website: TLS, headers, authentication, CSRF, brute-force limits, injection, file disclosure, unsafe methods and error leakage. These are safe, non-destructive tests (they only send requests an attacker could send). |

## [Support/Diagnostics.cs](../../src/Installer/BrightPAS.Setup/Support/Diagnostics.cs)

| Name | Kind | Note |
|---|---|---|
| Diagnostics | class | Collects everything needed to diagnose an installation problem into one zip file: Setup logs and security reports, Hosting Bundle installer logs, Windows event log entries for IIS / ASP.NET Core / SQL Server, IIS site and app pool configuration, recent IIS request logs and the deployed configuration files. Read-only. Passwords in connection strings are masked. |
