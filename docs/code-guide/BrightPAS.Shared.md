# BrightPAS.Shared

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Small code shared by Setup, the web app and the gateway, such as which tables belong to which module.

## [AuditHash.cs](../../src/Platform/BrightPAS.Shared/AuditHash.cs)

| Name | Kind | Note |
|---|---|---|
| AuditHash | class | The audit hash-chain formula, shared by the application and the installer's security self-test so both verify the audit log identically. |

## [BootstrapCode.cs](../../src/Platform/BrightPAS.Shared/BootstrapCode.cs)

| Name | Kind | Note |
|---|---|---|
| BootstrapCode | class | One-time setup code shown by the installer and typed in by the person creating the first administrator account. Only a salted PBKDF2 hash is stored in the database. |

## [KeyEscrow.cs](../../src/Platform/BrightPAS.Shared/KeyEscrow.cs)

| Name | Kind | Note |
|---|---|---|
| KeyEscrow | class | 0.41.0 (ADR 0058): sealed copy of BrightPAS's encryption keys (the ASP.NET Data Protection key ring that protects patient documents, stored passwords and sign-in cookies). On Windows those keys are locked to the server (DPAPI), so a database backup alone cannot open documents on a replacement server. The web application seals the key ring with the organisation's recovery PUBLIC key and keeps the sealed copy in the database (so every database backup carries it). Only the recovery PRIVATE key – a file the administrator downloaded once, encrypted with their passphrase, kept offline – can open it. BrightPAS never stores the private key or the passphrase. Format: AES-256-GCM over the key ring XML; the AES key wrapped with RSA-OAEP-SHA256 (3072-bit). JSON envelope, version 1. |
| KeyEscrow.Envelope | record | Returned by KeyEscrow.Read and KeyEscrow.InvalidDataException. |

## [ModuleTables.cs](../../src/Platform/BrightPAS.Shared/ModuleTables.cs)

| Name | Kind | Note |
|---|---|---|
| ModuleTableSet | record | One licensable module's database tables: the Setup scripts that create them, their schemas, and the modules it needs. |
| ModuleTables | class | 0.42 (ADR 0059): which database tables belong to which licensed module, so Setup creates tables only for the modules a site has licensed (the core platform always), and BrightPAS treats a licensed module as unavailable until Setup has created its tables. Setup cannot remove tables, and never does: an upgrade keeps every table that exists. |

## [PatientRoutes.cs](../../src/Platform/BrightPAS.Shared/PatientRoutes.cs)

| Name | Kind | Note |
|---|---|---|
| PatientRoutes | class | 0.42 (ADR 0059): the only addresses that may reach BrightPAS from the internet through the patient gateway (DMZ server). Used twice – by the gateway, which forwards nothing else, and by the main server's gateway port (8443), which answers nothing else – so a mistake on one side is caught by the other. Everything here is made for patients: secret links checked with the date of birth (questionnaires, follow-up check-ins, e-consent, payments, the patient portal, 0.81.0 e-signature links) plus the SMS and card-payment providers' callbacks, and (0.43.0) the screen words for the patient's language. Staff pages, sign-in and administration are never listed. |
| PatientGateway | class | 0.42: fixed values shared by the gateway, the main server and Setup. |
