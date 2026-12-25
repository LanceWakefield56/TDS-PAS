# BrightPAS.Identity

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Staff accounts, sign-in, two-step codes, roles and the list of permissions.

## [BreakGlassService.cs](../../src/Platform/BrightPAS.Identity/BreakGlassService.cs)

| Name | Kind | Note |
|---|---|---|
| IBreakGlassNotifier | interface | Notified whenever break-glass access is used (e.g. alert the Privacy Officer). |
| NoOpBreakGlassNotifier | class | Default notifier until the messaging engine is available: relies on the review queue. |
| BreakGlassService | class | Emergency access to a patient record: requires a stated reason, lasts a limited time, is audited, alerts the Privacy Officer and must be reviewed. |

## [FirstAdminService.cs](../../src/Platform/BrightPAS.Identity/FirstAdminService.cs)

| Name | Kind | Note |
|---|---|---|
| FirstAdminError | enum | Choices for FirstAdminResult.Error. |
| FirstAdminResult | record | Returned by FirstAdminService.StartAsync and FirstAdminService.CompleteAsync. |
| FirstAdminService | class | Creates the first System Administrator using the one-time code shown by the installer, then requires MFA enrolment before the code is marked as used. |

## [IdentityServiceCollectionExtensions.cs](../../src/Platform/BrightPAS.Identity/IdentityServiceCollectionExtensions.cs)

| Name | Kind | Note |
|---|---|---|
| IdentityServiceCollectionExtensions | class | Registers sign-in, passwords, two-step codes and permissions. |

## [MfaService.cs](../../src/Platform/BrightPAS.Identity/MfaService.cs)

| Name | Kind | Note |
|---|---|---|
| TotpEnrolment | record | Returned by MfaService.BeginTotpEnrolmentAsync. |
| MfaService | class | Authenticator-app (TOTP) enrolment and verification. Every account must complete enrolment before it can be used. (Passkeys / FIDO2 security keys are added as a further factor.) |
| TotpReplayGuard | class | Remembers authenticator codes already used per account for longer than they stay valid (the provider accepts ±1 window). |

## [PasClaimsFactory.cs](../../src/Platform/BrightPAS.Identity/PasClaimsFactory.cs)

| Name | Kind | Note |
|---|---|---|
| PasClaimsFactory | class | Builds the signed-in user's claims: identity, roles and the permissions granted by those roles. |

## [PasIdentityDbContext.cs](../../src/Platform/BrightPAS.Identity/PasIdentityDbContext.cs)

| Name | Kind | Note |
|---|---|---|
| PasIdentityDbContext | class | Identity database context (schema "identity"). |
| PasIdentityDbContextFactory | class | Design-time factory for migrations only. |

## [PasIdentityModel.cs](../../src/Platform/BrightPAS.Identity/PasIdentityModel.cs)

| Name | Kind | Note |
|---|---|---|
| PasUser | class | A PAS user account. MFA is mandatory for every account. |
| PasRole | class | A role: a named set of permissions given to staff. |
| BreakGlassGrant | class | Time-limited emergency access to a patient record outside the user's normal permissions. |
| BreakGlassReviewStatus | enum | Choices for BreakGlassGrant.ReviewStatus. |

## [PasPasswordValidator.cs](../../src/Platform/BrightPAS.Identity/PasPasswordValidator.cs)

| Name | Kind | Note |
|---|---|---|
| PasPasswordValidator | class | Password rules following NIST SP 800-63B: long passwords (12+ characters, enforced in options), no forced character mixes, but common, organisation-related and username-based passwords are refused. |

## [Permissions.cs](../../src/Platform/BrightPAS.Identity/Permissions.cs)

| Name | Kind | Note |
|---|---|---|
| Permissions | class | Fine-grained permissions, stored as role claims of type ClaimType. Modules add their own permissions as they are built. |
| DefaultRoles | class | Default roles created at installation. TDS can adjust role permissions afterwards. |

## [RoleAdminService.cs](../../src/Platform/BrightPAS.Identity/RoleAdminService.cs)

| Name | Kind | Note |
|---|---|---|
| RoleView | record | Returned by RoleAdminService.ListAsync. |
| RoleAdminService | class | Lets System Administrators change which permissions each role has, and add custom roles. Every change is audited. |

## [RoleSeeder.cs](../../src/Platform/BrightPAS.Identity/RoleSeeder.cs)

| Name | Kind | Note |
|---|---|---|
| RoleSeeder | class | Creates the default roles and their permission claims (safe to run repeatedly). |

## [SignInService.cs](../../src/Platform/BrightPAS.Identity/SignInService.cs)

| Name | Kind | Note |
|---|---|---|
| SignInStep | enum | Choices used by SignInService.CheckPasswordAsync and SignInService.CheckMfaAsync. |
| SignInService | class | Two-step sign-in policy: password, then MFA. Accounts without MFA can only enrol, never use the system. Failed passwords and failed MFA codes both count towards lockout. All outcomes are audited. |

## [UserAdminService.cs](../../src/Platform/BrightPAS.Identity/UserAdminService.cs)

| Name | Kind | Note |
|---|---|---|
| UserSummary | record | Returned by UserAdminService.ListAsync, UserAdminService.CreateAsync and others. |
| AdminResult | record | Returned by RoleAdminService.SetPermissionsAsync, RoleAdminService.CreateAsync and others, and passed to AdminEndpoints.R. |
| UserAdminService | class | User account administration for System Administrators. Every change is audited. |

## Tables

- [identity.AspNetRoles](../data-dictionary/identity.md#identityaspnetroles)
- [identity.AspNetUsers](../data-dictionary/identity.md#identityaspnetusers)
- [identity.BreakGlassGrants](../data-dictionary/identity.md#identitybreakglassgrants)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/admin/roles/` | UsersManage |  | RoleAdminService.ListAsync |
| POST `/api/admin/roles/` | UsersManage |  | RoleAdminService.CreateAsync |
| PUT `/api/admin/roles/` | UsersManage |  | RoleAdminService.SetPermissionsAsync |
| GET `/api/admin/users/` | UsersManage |  | UserAdminService.ListAsync |
| POST `/api/admin/users/` | UsersManage |  | UserAdminService.ListAsync, UserAdminService.CreateAsync |
| GET `/api/admin/users/roles` | UsersManage |  | UserAdminService.RolesAsync |
| POST `/api/admin/users/{id:guid}/deactivate` | UsersManage |  | UserAdminService.SetActiveAsync |
| POST `/api/admin/users/{id:guid}/reactivate` | UsersManage |  | UserAdminService.SetActiveAsync |
| POST `/api/admin/users/{id:guid}/reset-mfa` | UsersManage |  | UserAdminService.ResetMfaAsync |
| POST `/api/admin/users/{id:guid}/reset-password` | UsersManage |  | UserAdminService.ResetPasswordAsync |
| PUT `/api/admin/users/{id:guid}/roles` | UsersManage |  | UserAdminService.SetRolesAsync |
| POST `/api/admin/users/{id:guid}/unlock` | UsersManage |  | UserAdminService.UnlockAsync |
| POST `/api/auth/enrol/begin` | public |  | MfaService.BeginTotpEnrolmentAsync |
| POST `/api/auth/enrol/complete` | public |  | MfaService.CompleteTotpEnrolmentAsync |
| POST `/api/auth/login` | public |  | SignInService.CheckPasswordAsync |
| POST `/api/auth/mfa` | public |  | SignInService.CheckMfaAsync |
| POST `/api/messaging/tasks` | TasksWork | MessagingModule.Id | UserAdminService.RolesAsync, WorkflowService.CreateAsync |
| GET `/api/messaging/tasks/roles` | TasksWork | MessagingModule.Id | UserAdminService.RolesAsync |
| POST `/complete` | see code |  | FirstAdminService.CompleteAsync |
| POST `/start` | see code |  | FirstAdminService.StartAsync |
