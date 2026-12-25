# Schema `identity`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## identity.AspNetRoleClaims

Permissions given to a role, one row each. ASP.NET Core Identity table.

Patient information: **No link**.

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| RoleId | uniqueidentifier | No | The role. → identity.AspNetRoles. |
| ClaimType | nvarchar(max) | Yes | Always the permission claim. |
| ClaimValue | nvarchar(max) | Yes | Name of the permission. |

- Index: RoleId

**Rules and history.** Permissions given to a role, one row each. ASP.NET Core Identity table.

## identity.AspNetRoles

A role: a named set of permissions given to staff.

Patient information: **No link**. Class `PasRole` in [PasIdentityModel.cs](../../src/Platform/BrightPAS.Identity/PasIdentityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Description | nvarchar(500) | Yes | Longer description shown to users. |
| Name | nvarchar(256) | Yes | Name shown on screen. |
| NormalizedName | nvarchar(256) | Yes | Upper-case name used for searching. |
| ConcurrencyStamp | nvarchar(max) | Yes | Changes on every save, so two people cannot overwrite each other. |

- Unique: NormalizedName (only rows where [NormalizedName] IS NOT NULL)

## identity.AspNetUserClaims

Extra facts held about one account. ASP.NET Core Identity table.

Patient information: **No link**.

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| UserId | uniqueidentifier | No | The account. → identity.AspNetUsers. |
| ClaimType | nvarchar(max) | Yes | Name of the fact. |
| ClaimValue | nvarchar(max) | Yes | Its value. |

- Index: UserId

**Rules and history.** Extra facts held about one account. ASP.NET Core Identity table.

## identity.AspNetUserLogins

Links an account to an outside sign-in, such as Microsoft or single sign-on. ASP.NET Core Identity table.

Patient information: **No link**.

| Column | Type | Empty? | Description |
|---|---|---|---|
| **LoginProvider** (key) | nvarchar(450) | No | Which outside sign-in. |
| **ProviderKey** (key) | nvarchar(450) | No | The person's id at that provider. |
| ProviderDisplayName | nvarchar(max) | Yes | Name of the provider shown on screen. |
| UserId | uniqueidentifier | No | The account. → identity.AspNetUsers. |

- Index: UserId

**Rules and history.** Links an account to an outside sign-in, such as Microsoft or single sign-on. ASP.NET Core Identity table.

## identity.AspNetUserPasskeys

Passkeys registered by staff. ASP.NET Core Identity table.

Patient information: **No link**.

| Column | Type | Empty? | Description |
|---|---|---|---|
| **CredentialId** (key) | varbinary(1024) | No | Id of the passkey. |
| UserId | uniqueidentifier | No | The account. → identity.AspNetUsers. |
| Data | nvarchar(max) | No | Public key, name and use count of the passkey (JSON). No secret is stored. |

- Index: UserId

**Rules and history.** Passkeys registered by staff. ASP.NET Core Identity table.

## identity.AspNetUserRoles

Which accounts have which roles. ASP.NET Core Identity table.

Patient information: **No link**.

| Column | Type | Empty? | Description |
|---|---|---|---|
| **UserId** (key) | uniqueidentifier | No | The account. → identity.AspNetUsers. |
| **RoleId** (key) | uniqueidentifier | No | The role. → identity.AspNetRoles. |

- Index: RoleId

**Rules and history.** Which accounts have which roles. ASP.NET Core Identity table.

## identity.AspNetUserTokens

Tokens kept for an account, such as the two-step sign-in key and recovery codes. ASP.NET Core Identity table.

Patient information: **No link**.

| Column | Type | Empty? | Description |
|---|---|---|---|
| **UserId** (key) | uniqueidentifier | No | The account. → identity.AspNetUsers. |
| **LoginProvider** (key) | nvarchar(450) | No | Which part of the sign-in owns the token. |
| **Name** (key) | nvarchar(450) | No | Name of the token. |
| Value | nvarchar(max) | Yes | The token. |

**Rules and history.** Tokens kept for an account, such as the two-step sign-in key and recovery codes. ASP.NET Core Identity table.

## identity.AspNetUsers

A PAS user account. MFA is mandatory for every account.

Patient information: **No link**. Class `PasUser` in [PasIdentityModel.cs](../../src/Platform/BrightPAS.Identity/PasIdentityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| DisplayName | nvarchar(200) | No | Name shown in the application |
| IsActive | bit | No | Inactive accounts cannot sign in (leavers) |
| CreatedAt | datetimeoffset | No | Account creation time |
| LastSignInAt | datetimeoffset | Yes | Last successful sign-in (password + MFA) |
| LastFullSignInAt | datetimeoffset | Yes | 0.86.0: last sign-in with full MFA (password + code, passkey, smart card or Microsoft 365). A badge tap needs one this shift. |
| HpiCpn | nvarchar(20) | Yes | HPI Common Person Number for registered health practitioners, when applicable. |
| UserName | nvarchar(256) | Yes | Sign-in name of the staff member. |
| NormalizedUserName | nvarchar(256) | Yes | Upper-case sign-in name used for searching. |
| Email | nvarchar(256) | Yes | Email address. |
| NormalizedEmail | nvarchar(256) | Yes | Upper-case email used for searching. |
| EmailConfirmed | bit | No | True when the email address was confirmed. |
| PasswordHash | nvarchar(max) | Yes | One-way hash of the password; the password is never stored. |
| SecurityStamp | nvarchar(max) | Yes | Changes when the password or sign-in methods change, which ends other sessions. |
| ConcurrencyStamp | nvarchar(max) | Yes | Changes on every save, so two people cannot overwrite each other. |
| PhoneNumber | nvarchar(max) | Yes | Phone number. |
| PhoneNumberConfirmed | bit | No | True when the phone number was confirmed. |
| TwoFactorEnabled | bit | No | Must be true before the account can be used |
| LockoutEnd | datetimeoffset | Yes | Locked until this time. |
| LockoutEnabled | bit | No | True when the account can be locked after failed sign-ins. |
| AccessFailedCount | int | No | Failed sign-ins since the last success. |

- Index: NormalizedEmail
- Unique: NormalizedUserName (only rows where [NormalizedUserName] IS NOT NULL)

**Rules and history.** PAS additions.

## identity.BreakGlassGrants

Time-limited emergency access to a patient record outside the user's normal permissions.

Patient information: **Yes**. Class `BreakGlassGrant` in [PasIdentityModel.cs](../../src/Platform/BrightPAS.Identity/PasIdentityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key |
| UserId | uniqueidentifier | No | User granted emergency access |
| PatientId | nvarchar(100) | No | Patient record accessed |
| Reason | nvarchar(500) | No | Mandatory reason (≥ 10 characters) |
| GrantedAt | datetimeoffset | No | When it was granted. |
| ExpiresAt | datetimeoffset | No | When it stops being valid. |
| ReviewStatus | nvarchar(20) | No | Pending, Appropriate, Inappropriate Values: Pending, Appropriate, Inappropriate. |
| ReviewedBy | nvarchar(100) | Yes | User who reviewed it. |
| ReviewedAt | datetimeoffset | Yes | When it was reviewed. |
| ReviewNotes | nvarchar(1000) | Yes | What the privacy officer found. |

- Index: PatientId
- Index: ReviewStatus
- Index: UserId, PatientId, ExpiresAt

**Rules and history.** # Schema `patients`
