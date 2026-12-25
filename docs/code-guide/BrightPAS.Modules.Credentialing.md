# BrightPAS.Modules.Credentialing

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Credentialing module. Clinician credentials (APC, scope, indemnity, approval), expiry alerts and scope of practice checks at booking.

## [Credentialing.cs](../../src/Modules/BrightPAS.Modules.Credentialing/Credentialing.cs)

| Name | Kind | Note |
|---|---|---|
| CredentialingModule | class | The Credentialing module. Clinician credentials (APC, scope, indemnity, approval), expiry alerts and scope of practice checks at booking. |
| CredentialType | enum | Choices for Credential.Type, RequiredCredential.Type, CredentialEdit.Type and others. |
| Credential | class | A credential held by a clinician: annual practising certificate, vocational scope, indemnity cover, TDS credentialing approval… |
| Privilege | class | Scope of practice granted at TDS: a whole service (Surgical/Endoscopy) or individual procedures from the catalogue. |
| CredSettings | class | Settings for credentialing (one row). |
| RequiredCredential | class | A credential type every active clinician must hold (one row per type). |
| CredDbContext | class | Database tables of the Credentialing module and how they are stored (keys, lengths, indexes). |
| CredDbContextFactory | class | Lets the dotnet ef tool create CredDbContext when a migration is made. Not used when BrightPAS runs. |
| CredentialEdit | record | Request body for POST /api/credentialing/credentials. |
| PrivilegeEdit | record | Request body for POST /api/credentialing/privileges. |
| CredSettingsEdit | record | Request body for PUT /api/credentialing/settings. |
| CredentialView | record | Returned by CredentialingService.CredentialsAsync. |
| ClinicianStatus | record | Returned by CredentialingService.StatusAsync. |
| CredentialingService | class | Credentials register, expiry tracking and scope-of-practice checks. |

## Tables

- [cred.Credentials](../data-dictionary/cred.md#credcredentials)
- [cred.Privileges](../data-dictionary/cred.md#credprivileges)
- [cred.RequiredTypes](../data-dictionary/cred.md#credrequiredtypes)
- [cred.Settings](../data-dictionary/cred.md#credsettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/credentialing/check` | TheatreBook | CredentialingModule.Id | CredentialingService.CheckCaseAsync |
| GET `/api/credentialing/clinicians/{id:guid}` | CredentialingView | CredentialingModule.Id | CredentialingService.CredentialsAsync, CredentialingService.PrivilegesAsync |
| POST `/api/credentialing/credentials` | CredentialingManage | CredentialingModule.Id | CredentialingService.SaveCredentialAsync |
| POST `/api/credentialing/privileges` | CredentialingManage | CredentialingModule.Id | CredentialingService.SavePrivilegeAsync |
| GET `/api/credentialing/settings` | CredentialingView | CredentialingModule.Id | CredentialingService.SettingsAsync, CredentialingService.RequiredAsync |
| PUT `/api/credentialing/settings` | CredentialingManage | CredentialingModule.Id | CredentialingService.UpdateSettingsAsync |
| GET `/api/credentialing/status` | CredentialingView | CredentialingModule.Id | CredentialingService.StatusAsync |
