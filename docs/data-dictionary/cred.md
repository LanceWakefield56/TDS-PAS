# Schema `cred`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## cred.Credentials

A credential held by a clinician: annual practising certificate, vocational scope, indemnity cover, TDS credentialing approval…

Patient information: **No link**. Class `Credential` in [Credentialing.cs](../../src/Modules/BrightPAS.Modules.Credentialing/Credentialing.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ClinicianId | uniqueidentifier | No | The clinician (core.Clinicians). |
| Type | nvarchar(30) | No | Apc, VocationalScope, Indemnity, CredentialingApproval, Resuscitation, Other. Values: Apc, VocationalScope, Indemnity, CredentialingApproval, Resuscitation, Other. |
| Reference | nvarchar(80) | Yes | Certificate / policy number or committee minute reference. |
| Issuer | nvarchar(120) | Yes | Organisation that issued it. |
| IssuedOn | date | Yes | Date it was issued. |
| ExpiresOn | date | Yes | Date it stops being valid. |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| VerifiedBy | nvarchar(100) | No | User who verified it. |
| VerifiedAt | datetimeoffset | No | When it was verified. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |

- Index: ClinicianId, Type

**Rules and history.** / cred.Privileges / cred.Settings. Credentials: ClinicianId, Type (Apc, VocationalScope, Indemnity, CredentialingApproval, Resuscitation, Other), Reference, Issuer, IssuedOn, ExpiresOn, Notes, VerifiedBy/At, IsActive (I). Privileges: ClinicianId, Service, ProcedureCode (null = whole service), ApprovedOn, ReviewDue, Conditions, ApprovedBy, IsActive (I). Settings: RequiredTypes, WarningDays, CheckPrivileges (P).

## cred.Privileges

Scope of practice granted at TDS: a whole service (Surgical/Endoscopy) or individual procedures from the catalogue.

Patient information: **No link**. Class `Privilege` in [Credentialing.cs](../../src/Modules/BrightPAS.Modules.Credentialing/Credentialing.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ClinicianId | uniqueidentifier | No | The clinician (core.Clinicians). |
| Service | nvarchar(20) | No | "Surgical", "Endoscopy" or "Anaesthesia" – applies to every procedure in that service when ProcedureCode is empty. |
| ProcedureCode | nvarchar(30) | Yes | Procedure the clinician may do. |
| ApprovedOn | date | No | Date it was approved. |
| ReviewDue | date | Yes | Date the next review is due. |
| Conditions | nvarchar(300) | Yes | Conditions on the privilege. |
| ApprovedBy | nvarchar(100) | No | User who approved it. |
| IsActive | bit | No | False when no longer used; kept for history and hidden from new work. |

- Index: ClinicianId

## cred.RequiredTypes

A credential type every active clinician must hold (one row per type).

Patient information: **No link**. Class `RequiredCredential` in [Credentialing.cs](../../src/Modules/BrightPAS.Modules.Credentialing/Credentialing.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Type** (key) | nvarchar(30) | No | Kind of credential required. Values: Apc, VocationalScope, Indemnity, CredentialingApproval, Resuscitation, Other. |

**Rules and history.** **cred.RequiredTypes** (Type) PK – replaces Settings.RequiredTypes (comma-separated). P

## cred.Settings

Settings for credentialing (one row).

Patient information: **No link**. Class `CredSettings` in [Credentialing.cs](../../src/Modules/BrightPAS.Modules.Credentialing/Credentialing.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| WarningDays | int | No | Days before expiry that a warning shows. |
| CheckPrivileges | bit | No | When true, bookings for procedures outside the clinician's privileges are warned about. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |
