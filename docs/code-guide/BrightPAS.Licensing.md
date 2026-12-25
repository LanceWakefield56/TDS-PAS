# BrightPAS.Licensing

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Signs and reads licences, and decides which modules may be used.

## [IntegrityManifest.cs](../../src/Platform/BrightPAS.Licensing/IntegrityManifest.cs)

| Name | Kind | Note |
|---|---|---|
| IntegrityManifest | record | 0.78.0 (ADR 0095): the list of every program file in a BrightPAS release with its SHA-256, signed with the vendor key at build time (file integrity.sig next to the program). BrightPAS checks its own files against it at start-up and on System health, so a planted, patched or swapped file (a back door, a "cracked" licence check, ransomware dropping code) shows up straight away. Files that each server changes on purpose (settings, web.config, logs, keys) are not in the list. |

## [LicenceCodec.cs](../../src/Platform/BrightPAS.Licensing/LicenceCodec.cs)

| Name | Kind | Note |
|---|---|---|
| LicenceJson | class | The JSON settings used to sign and read licences. Changing them would break licences already issued. |
| LicenceCodec | class | Reads and writes signed licence and activation files: -----BEGIN BRIGHTPAS LICENCE----- base64url(JSON) . base64url(ECDSA P-256 / SHA-256 signature) -----END BRIGHTPAS LICENCE----- The JSON is signed exactly as stored, so formatting can never break or bypass the check. |
| VerifyResult | record | Returned by LicenceCodec.VerifyIntegrity, LicenceCodec.VerifyLicence and others. |
| TrustedKey | record | A public key that licences may be signed with. |
| VendorKeys | class | The vendor public keys built into this copy of BrightPAS. |

## [LicenceEvaluator.cs](../../src/Platform/BrightPAS.Licensing/LicenceEvaluator.cs)

| Name | Kind | Note |
|---|---|---|
| LicenceEvaluator | class | Works out what a licence allows right now. Clinical-safety rule (ADR 0009): a licence problem never hides existing clinical data. Modules that were licensed become read-only (view, print, export) instead of disappearing; only new work is blocked. |
| LicenceEvaluator.Input | record | Input to LicenceEvaluator.Evaluate. |
| InstallationIdentity | class | The installation code identifies one BrightPAS installation on one server: a hash of the installation's random id (stored in its database) and the server's machine id, shown as XXXXX-XXXXX-XXXXX-XXXXX. Copying the database to another server, or the program to another database, gives a different code. |

## [LicenceModel.cs](../../src/Platform/BrightPAS.Licensing/LicenceModel.cs)

| Name | Kind | Note |
|---|---|---|
| LicenceDocument | record | The signed content of a BrightPAS licence. Issued by the vendor's Licence Manager, verified by every installation. Any change to this content breaks the signature. |
| LicenceEditions | class | The licence editions that can be sold. |
| ActivationSettings | record | Optional online activation: the installation checks in with the vendor's licence server. |
| ActivationToken | record | Signed reply from the licence server confirming a licence is active on an installation. |
| ModuleAccess | enum | Choices for LicenceStatus.Modules. |
| LicenceHealth | enum | Choices for LicenceStatus.Health. |
| ProductModule | record | A product module that can be licensed. Modules not yet built are listed so licences can include them in advance. |
| ProductModules | class | Every module BrightPAS can license: its id, name and whether it is available. Add new modules here. |
| LicenceStatus | record | The result of checking a licence: overall health, per-module access, and plain-English messages. |
