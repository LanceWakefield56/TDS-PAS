# BrightPAS.Modules.Portal

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Specialist, PA & patient portals module. Read-only portal for specialists and their practice assistants; secure patient portal links (appointments, requests, document upload).

## [Portal.cs](../../src/Modules/BrightPAS.Modules.Portal/Portal.cs)

| Name | Kind | Note |
|---|---|---|
| PortalModule | class | The Specialist, PA & patient portals module. Read-only portal for specialists and their practice assistants; secure patient portal links (appointments, requests, document upload). |
| PortalAccess | class | A patient's secure portal link (the token is only ever stored as a SHA-256 hash). The patient also confirms their date of birth. |
| PortalRequestKind | enum | Choices for PortalRequest.Kind and PortalRequestCreate.Kind. |
| PortalRequestStatus | enum | Choices for PortalRequest.Status. |
| PortalRequest | class | A request a patient made through the portal. |
| Delegate | class | A practice assistant (user account) working for a specialist (clinician register) – sees that specialist's patients in the portal. |
| PortalDbContext | class | Database tables of the Specialist, PA & patient portals module and how they are stored (keys, lengths, indexes). |
| PortalDbContextFactory | class | Lets the dotnet ef tool create PortalDbContext when a migration is made. Not used when BrightPAS runs. |
| PortalOpenError | enum | Choices for PortalViewer.Error. |
| PortalRequestCreate | record | Input to PortalService.AddRequestAsync. |
| PortalRequestRow | record | Returned by PortalService.RequestsAsync. |
| PortalService | class | Patient portal links and requests, and specialist/PA delegation. |

## Tables

- [portal.Access](../data-dictionary/portal.md#portalaccess)
- [portal.Delegates](../data-dictionary/portal.md#portaldelegates)
- [portal.Requests](../data-dictionary/portal.md#portalrequests)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/my/{token}/documents` | public | PortalModule.Id | PortalService.TryCountUploadAsync, DocumentService.AddAsync |
| POST `/api/my/{token}/estimates/{id:guid}/accept` | public | PortalModule.Id | PortalService.AddRequestAsync |
| POST `/api/my/{token}/open` | public | PortalModule.Id | BrightPAS.Core.Organisation.OrganisationService.ClinicianNamesAsync, BrightPAS.Core.Organisation.OrganisationService.LocationNamesAsync, PortalService.PatientRequestsAsync |
| POST `/api/my/{token}/requests` | public | PortalModule.Id | PortalService.AddRequestAsync |
| GET `/api/portal/delegates` | UsersManage | PortalModule.Id | PortalService.DelegatesAsync |
| POST `/api/portal/delegates` | UsersManage | PortalModule.Id | PortalService.AddDelegateAsync |
| POST `/api/portal/delegates/remove` | UsersManage | PortalModule.Id | PortalService.RemoveDelegatesAsync |
| GET `/api/portal/patients/{id:guid}/link` | PortalManage | PortalModule.Id | PortalService.LinkStatusAsync |
| POST `/api/portal/patients/{id:guid}/revoke` | PortalManage | PortalModule.Id | PortalService.RevokeAsync |
| GET `/api/portal/requests` | PortalManage | PortalModule.Id | PortalService.RequestsAsync |
| POST `/api/portal/requests/{id:guid}/handle` | PortalManage | PortalModule.Id | PortalService.HandleRequestAsync |
