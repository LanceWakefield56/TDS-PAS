# BrightPAS.Gateway

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The patient gateway: a small public server that passes only patient pages on to BrightPAS.

## [FileLog.cs](../../src/Gateway/BrightPAS.Gateway/FileLog.cs)

| Name | Kind | Note |
|---|---|---|
| FileLogProvider | class | A plain daily log file (gateway-yyyyMMdd.log) so the IT person can see every request and every refusal without extra tools. Patient links carry a secret in the address, so only a token-free label of the address is ever written (PatientRoutes.LogLabel). Files older than the keep period are removed. |
| FileLogProvider.FileLogger | class | Writes one category of log lines to the gateway's log file. |

## [Forwarder.cs](../../src/Gateway/BrightPAS.Gateway/Forwarder.cs)

| Name | Kind | Note |
|---|---|---|
| Forwarder | class | Forwards one patient request to the main server's gateway port and copies the answer back. Anything that is not a patient address (PatientRoutes) is answered 404 here and never reaches the main server. |

## [GatewayConfig.cs](../../src/Gateway/BrightPAS.Gateway/GatewayConfig.cs)

| Name | Kind | Note |
|---|---|---|
| GatewayServer | record | The gateway's settings, written by BrightPAS Setup when it imports the gateway package (gateway.json, readable by the gateway's app pool only). No secrets are stored here: the client certificate's private key stays in the Windows certificate store. |
| GatewayConfig | record | Input to Forwarder.Handler. |

## [Program.cs](../../src/Gateway/BrightPAS.Gateway/Program.cs)

| Name | Kind | Note |
|---|---|---|
| GatewayProgram | class | BrightPAS patient gateway (0.42, ADR 0059). Runs in IIS on the DMZ server, bound to 127.0.0.1:443 only; Cloudflare Tunnel (cloudflared) on the same server is the only way in from the internet. It forwards patient addresses – and nothing else – to the main server's gateway port over mutual TLS. It holds no patient data and no database connection. |
| CertificateWatch | class | Warns in the log and the Windows event log, every day, once the client certificate is within 60 days of expiry. |
