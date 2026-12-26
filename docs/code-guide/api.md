# Web addresses (API)

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

Permission names are constants in `BrightPAS.Identity/Permissions.cs`. "see code" means the rule is not written on the endpoint itself; `EndpointSecurityTests` checks the real rules.

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/access/card-roots` | AccessAny |  | AccessService.CardRootsAsync |
| PUT `/api/access/card-roots` | AccessManage |  | AccessService.SaveCardRootsAsync |
| GET `/api/access/credentials` | AccessAny |  | AccessService.CredentialsAsync |
| POST `/api/access/credentials` | AccessManage |  | AccessService.AddCredentialAsync |
| DELETE `/api/access/credentials/{id:guid}` | AccessManage |  | AccessService.RemoveCredentialAsync |
| GET `/api/access/keys` | AccessAny |  | AccessService.Keys |
| POST `/api/access/keys/rotate` | AccessManage |  | AccessService.RotateAsync |
| GET `/api/access/me` | signed in |  | AccessService.OnAsync |
| POST `/api/access/me/passkeys/begin` | signed in |  | AccessService.OnAsync |
| POST `/api/access/me/passkeys/complete` | signed in |  | AccessService.OnAsync |
| DELETE `/api/access/me/passkeys/{id}` | signed in |  | AccessEndpoints.cs |
| POST `/api/access/passkeys/{userName}/clear` | AccessManage |  | AccessEndpoints.cs |
| GET `/api/access/privileged` | AccessAny |  | AccessService.PrivilegedAsync |
| GET `/api/access/reviews` | AccessAny |  | AccessService.ReviewsAsync |
| POST `/api/access/reviews` | AccessManage |  | AccessService.StartReviewAsync |
| GET `/api/access/reviews/{id:guid}` | AccessAny |  | AccessService.ItemsAsync |
| POST `/api/access/reviews/{id:guid}/close` | AccessManage |  | AccessService.CloseReviewAsync |
| POST `/api/access/reviews/{id:guid}/decide` | AccessReviewAny |  | AccessService.DecideAsync |
| GET `/api/access/settings` | AccessAny |  | AccessService.SettingsAsync |
| PUT `/api/access/settings` | AccessManage |  | AccessService.SaveSettingsAsync |
| GET `/api/access/sync` | AccessAny |  | ScimService.StatusAsync |
| PUT `/api/access/sync` | AccessManage |  | ScimService.SaveAsync |
| POST `/api/access/sync/token` | AccessManage |  | ScimService.NewTokenAsync |
| GET `/api/access/unused` | AccessAny |  | AccessService.UnusedAsync |
| POST `/api/access/unused/lock` | AccessManage |  | AccessService.AutoLockAsync |
| GET `/api/accounting/accounts` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/accounts` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| PUT `/api/accounting/accounts/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/accounts/{id:int}/opening` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/approvals` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/assets` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/assets` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/assets/depreciate` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/assets/undo-month` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| DELETE `/api/accounting/assets/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| PUT `/api/accounting/assets/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/assets/{id:int}/depreciation` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/assets/{id:int}/dispose` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/assets/{id:int}/undo-disposal` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/audit` | Permissions.AccManage | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/backup` | Permissions.AccManage | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/bank/lines/{id:int}/code` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/bank/lines/{id:int}/ignore` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/bank/lines/{id:int}/match` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/bank/lines/{id:int}/undo` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/bank/{id:int}/accept` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/bank/{id:int}/import` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/bank/{id:int}/lines` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/budgets` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| PUT `/api/accounting/budgets` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/budgets/last-year` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| PUT `/api/accounting/company` | Permissions.AccManage | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/contacts` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/contacts` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| PUT `/api/accounting/contacts/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/contacts/{id:int}/statement` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/contacts/{id:int}/statement/email` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/contacts/{id:int}/statement/email` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/contacts/{id:int}/statement/pdf` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| DELETE `/api/accounting/demo` | Permissions.AccManage | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/departments` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/departments` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| PUT `/api/accounting/departments/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/documents` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/documents` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/documents/{id:int}` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| PUT `/api/accounting/documents/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/documents/{id:int}/apply` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/documents/{id:int}/approve` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/documents/{id:int}/email` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/documents/{id:int}/email` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/documents/{id:int}/email-file` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/documents/{id:int}/opposite` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/documents/{id:int}/pay` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/documents/{id:int}/pdf` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/documents/{id:int}/return` | Permissions.AccApprove | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/documents/{id:int}/sign-off` | Permissions.AccApprove | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/documents/{id:int}/void` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/entries/{id:int}` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/entries/{id:int}/void` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/export` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/forecast` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/forecast/items` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/forecast/items` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| DELETE `/api/accounting/forecast/items/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| PUT `/api/accounting/forecast/items/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/forecast/recurring` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/home` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/import/assets` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/import/{what}` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/journals` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| DELETE `/api/accounting/mail` | Permissions.AccManage | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/mail` | Permissions.AccManage | AccountingModule.Id | Endpoints.cs |
| PUT `/api/accounting/mail` | Permissions.AccManage | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/mail/test` | Permissions.AccManage | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/money` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/orders` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/orders` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/orders/{id:int}` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| PUT `/api/accounting/orders/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/orders/{id:int}/approve` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/orders/{id:int}/bill` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/orders/{id:int}/cancel` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/orders/{id:int}/close` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/orders/{id:int}/email` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/orders/{id:int}/email` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/orders/{id:int}/pdf` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/orders/{id:int}/reopen` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/orders/{id:int}/return` | Permissions.AccApprove | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/orders/{id:int}/sign-off` | Permissions.AccApprove | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/overdue` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/overdue/send` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| PUT `/api/accounting/overdue/settings` | Permissions.AccManage | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/payment-runs` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/payment-runs` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/payment-runs/due` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/payment-runs/{id:int}/file` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/posting` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| PUT `/api/accounting/posting` | Permissions.AccManage | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/posting/run` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/posting/{id:int}/again` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/receipts` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/receipts` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| DELETE `/api/accounting/receipts/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/receipts/{id:int}/file` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/receipts/{id:int}/text` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/repeating` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/repeating` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| DELETE `/api/accounting/repeating/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/repeating/{id:int}` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| PUT `/api/accounting/repeating/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/reports/account/{id:int}` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/reports/aged` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/reports/balance` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/reports/budget` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/reports/departments` | Permissions.AccAny | AccountingModule.Id | PlanningEndpoints.cs |
| GET `/api/accounting/reports/gst` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/reports/journal.csv` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/reports/profit` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/reports/trial` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/rules` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| DELETE `/api/accounting/rules/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/scenarios` | Permissions.AccAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/scenarios` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| DELETE `/api/accounting/scenarios/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| PUT `/api/accounting/scenarios/{id:int}` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| POST `/api/accounting/setup` | Permissions.AccManage | AccountingModule.Id | Endpoints.cs |
| GET `/api/accounting/state` | Permissions.AccAny | AccountingModule.Id | IAuthorizationService.AuthorizeAsync |
| POST `/api/accounting/statements/send` | Permissions.AccWriteAny | AccountingModule.Id | PlanningEndpoints.cs |
| POST `/api/accounting/transfers` | Permissions.AccWriteAny | AccountingModule.Id | Endpoints.cs |
| GET `/api/admin/appearance/` | OrganisationManage |  | UiPreferencesService.DefaultsAsync, UiPreferencesService.PersonalCountAsync |
| PUT `/api/admin/appearance/` | OrganisationManage |  | UiPreferencesService.SaveDefaultsAsync |
| POST `/api/admin/appearance/reset-everyone` | OrganisationManage |  | UiPreferencesService.ClearPersonalAsync |
| GET `/api/admin/audit-forwarding/` | UsersManage |  | AuditForwarding.cs |
| PUT `/api/admin/audit-forwarding/` | UsersManage |  | AuditForwarding.cs |
| POST `/api/admin/audit-forwarding/send-now` | UsersManage |  | AuditForwarding.cs |
| GET `/api/admin/compliance/` | AuditView |  | ComplianceService.MapAsync |
| POST `/api/admin/compliance/export` | AuditView |  | SecureExportService.ExportAsync, ComplianceService.MapAsync |
| GET `/api/admin/database/` | DatabaseMove |  | DatabaseMoveService.CurrentDescription, DatabaseMoveService.Status |
| POST `/api/admin/database/cancel` | DatabaseMove |  | DatabaseMoveService.ReleaseAsync |
| POST `/api/admin/database/copy` | DatabaseMove |  | DatabaseMoveService.StartAsync |
| POST `/api/admin/database/switch` | DatabaseMove |  | DatabaseMoveService.SwitchAsync |
| POST `/api/admin/database/test` | DatabaseMove |  | DatabaseMoveService.CheckAsync |
| GET `/api/admin/document-text` | UsersManage |  | DocumentService.TextSummaryAsync |
| POST `/api/admin/document-text/retry` | UsersManage |  | OutOfProcessOcrEngine.Resume, DocumentService.RetryFailedTextAsync |
| GET `/api/admin/fhir/` | OrganisationManage |  | FhirServer.EnabledAsync, FhirServer.ClientsAsync |
| POST `/api/admin/fhir/clients` | OrganisationManage |  | FhirServer.AddClientAsync |
| POST `/api/admin/fhir/clients/{id:guid}/off` | OrganisationManage |  | FhirServer.SwitchOffAsync |
| PUT `/api/admin/fhir/enabled` | OrganisationManage |  | SettingsService.SetAsync |
| GET `/api/admin/health` | UsersManage |  | SystemHealthService.CheckAsync |
| POST `/api/admin/health/key-recovery` | UsersManage |  | KeyRecoveryService.SetUpAsync |
| GET `/api/admin/hospitals/` | OrganisationManage |  | HospitalService.ListAsync, HospitalService.SeparatedAsync |
| POST `/api/admin/hospitals/` | OrganisationManage |  | HospitalService.SaveAsync |
| PUT `/api/admin/hospitals/separate` | OrganisationManage |  | HospitalService.SetSeparatedAsync |
| GET `/api/admin/hospitals/staff` | OrganisationManage |  | HospitalService.StaffAsync |
| PUT `/api/admin/hospitals/staff` | OrganisationManage |  | HospitalService.SetStaffAsync |
| GET `/api/admin/hospitals/usage` | OrganisationManage |  | HospitalService.UsageAsync |
| GET `/api/admin/languages/` | OrganisationManage |  | TranslationService.CountsAsync |
| GET `/api/admin/languages/{language}` | OrganisationManage |  | TranslationService.ForLanguageAsync |
| PUT `/api/admin/languages/{language}` | OrganisationManage |  | TranslationService.SaveAsync |
| GET `/api/admin/licence/` | ModulesManage |  | BrightPAS.Web.Licensing.LicensingService.StateAsync, BrightPAS.Web.Licensing.LicensingService.RefreshAsync |
| POST `/api/admin/licence/` | ModulesManage |  | BrightPAS.Web.Licensing.LicensingService.InstallAsync |
| POST `/api/admin/licence/activate` | ModulesManage |  | BrightPAS.Web.Licensing.LicensingService.ActivateAsync |
| GET `/api/admin/logs` | UsersManage |  | Program.cs |
| GET `/api/admin/microsoft-signin` | UsersManage |  | BrightPAS.Web.Security.MicrosoftSignInService.GetAsync |
| PUT `/api/admin/microsoft-signin` | UsersManage |  | BrightPAS.Web.Security.MicrosoftSignInService.SaveAsync |
| GET `/api/admin/modules/` | ModulesManage |  | BrightPAS.Web.Licensing.ModuleSetupService.ListAsync |
| GET `/api/admin/modules/{id}/setup` | ModulesManage |  | BrightPAS.Web.Licensing.ModuleSetupService.ListAsync, BrightPAS.Web.Licensing.ModuleSetupService.ChecksAsync |
| POST `/api/admin/modules/{id}/setup/complete` | ModulesManage |  | BrightPAS.Web.Licensing.ModuleSetupService.CompleteAsync |
| POST `/api/admin/modules/{id}/setup/reopen` | ModulesManage |  | BrightPAS.Web.Licensing.ModuleSetupService.ReopenAsync |
| GET `/api/admin/onc` | OrganisationManage |  | OncReadiness.cs |
| GET `/api/admin/organisation/` | OrganisationManage |  | OrganisationService.GetAsync |
| PUT `/api/admin/organisation/` | OrganisationManage |  | OrganisationService.UpdateDetailsAsync |
| GET `/api/admin/organisation/clinicians` | OrganisationManage |  | OrganisationService.CliniciansAsync |
| POST `/api/admin/organisation/clinicians` | OrganisationManage |  | OrganisationService.SaveClinicianAsync |
| POST `/api/admin/organisation/locations` | OrganisationManage |  | OrganisationService.SaveLocationAsync |
| GET `/api/admin/organisation/procedures` | OrganisationManage |  | OrganisationService.ProceduresAsync |
| POST `/api/admin/organisation/procedures` | OrganisationManage |  | OrganisationService.SaveProcedureAsync |
| POST `/api/admin/organisation/procedures/examples` | OrganisationManage |  | OrganisationService.AddExampleProceduresAsync |
| GET `/api/admin/print-locations` | OrganisationManage |  | PrintLocationService.ListAsync |
| POST `/api/admin/print-locations` | OrganisationManage |  | PrintLocationService.SaveAsync |
| GET `/api/admin/printers` | OrganisationManage |  | LabelService.PrintersAsync |
| POST `/api/admin/printers` | OrganisationManage |  | LabelService.SavePrinterAsync |
| GET `/api/admin/regional/` | OrganisationManage |  | RegionalService.LoadAsync |
| PUT `/api/admin/regional/` | OrganisationManage |  | RegionalService.SaveAsync |
| GET `/api/admin/remote-access` | UsersManage |  | BrightPAS.Web.Security.RemoteAccessService.LoadAsync |
| PUT `/api/admin/remote-access` | UsersManage |  | BrightPAS.Web.Security.RemoteAccessService.SaveAsync |
| GET `/api/admin/residency/` | OrganisationManage |  | DataResidencyService.StrictAsync, DataResidencyService.ConnectionsAsync |
| PUT `/api/admin/residency/` | OrganisationManage |  | DataResidencyService.SetStrictAsync |
| GET `/api/admin/roles/` | UsersManage |  | RoleAdminService.ListAsync |
| POST `/api/admin/roles/` | UsersManage |  | RoleAdminService.CreateAsync |
| PUT `/api/admin/roles/` | UsersManage |  | RoleAdminService.SetPermissionsAsync |
| GET `/api/admin/security-settings` | UsersManage |  | SettingsService.SecurityAsync |
| PUT `/api/admin/security-settings` | UsersManage |  | SettingsService.UpdateSecurityAsync |
| GET `/api/admin/sso/` | UsersManage |  | OidcSignInService.GetAsync |
| PUT `/api/admin/sso/` | UsersManage |  | OidcSignInService.SaveAsync |
| GET `/api/admin/users/` | UsersManage |  | UserAdminService.ListAsync |
| POST `/api/admin/users/` | UsersManage |  | UserAdminService.ListAsync, UserAdminService.CreateAsync |
| GET `/api/admin/users/roles` | UsersManage |  | UserAdminService.RolesAsync |
| POST `/api/admin/users/{id:guid}/deactivate` | UsersManage |  | UserAdminService.SetActiveAsync |
| GET `/api/admin/users/{id:guid}/offboard` | UsersManage |  | OffboardingService.PreviewAsync |
| POST `/api/admin/users/{id:guid}/offboard` | UsersManage |  | OffboardingService.OffboardAsync |
| POST `/api/admin/users/{id:guid}/reactivate` | UsersManage |  | UserAdminService.SetActiveAsync |
| POST `/api/admin/users/{id:guid}/reset-mfa` | UsersManage |  | UserAdminService.ResetMfaAsync |
| POST `/api/admin/users/{id:guid}/reset-password` | UsersManage |  | UserAdminService.ResetPasswordAsync |
| PUT `/api/admin/users/{id:guid}/roles` | UsersManage |  | UserAdminService.SetRolesAsync |
| POST `/api/admin/users/{id:guid}/unlock` | UsersManage |  | UserAdminService.UnlockAsync |
| GET `/api/agedcare/` | AgeAny | AgedCareModule.Id | AgedCareService.ListAsync |
| POST `/api/agedcare/` | AgeWriteAny | AgedCareModule.Id | AgedCareService.SaveAsync |
| POST `/api/agedcare/assessments` | AgeWriteAny | AgedCareModule.Id | AgedCareService.RecordAssessmentAsync |
| POST `/api/agedcare/import` | AgeManage | AgedCareModule.Id | AgedCareService.ImportAsync |
| GET `/api/agedcare/patient/{patientId:guid}` | AgeAny | AgedCareModule.Id | AgedCareService.ForPatientAsync |
| POST `/api/agedcare/plans` | AgeWriteAny | AgedCareModule.Id | AgedCareService.SavePlanAsync |
| POST `/api/agedcare/plans/{id:guid}/review` | AgeSign | AgedCareModule.Id | AgedCareService.ReviewPlanAsync |
| POST `/api/agedcare/plans/{id:guid}/sign` | AgeSign | AgedCareModule.Id | AgedCareService.SignPlanAsync |
| GET `/api/agedcare/settings` | AgeAny | AgedCareModule.Id | AgedCareService.SettingsAsync |
| POST `/api/agedcare/settings` | AgeManage | AgedCareModule.Id | AgedCareService.SaveSettingsAsync |
| GET `/api/agedcare/summary` | AgeAny | AgedCareModule.Id | AgedCareService.SummaryAsync |
| GET `/api/agedcare/{id:guid}` | AgeAny | AgedCareModule.Id | AgedCareService.GetAsync |
| POST `/api/agedcare/{id:guid}/change` | AgeWriteAny | AgedCareModule.Id | AgedCareService.RecordChangeAsync |
| POST `/api/agedcare/{id:guid}/leave` | AgeWriteAny | AgedCareModule.Id | AgedCareService.LeaveAsync |
| POST `/api/agedcare/{id:guid}/level` | AgeWriteAny | AgedCareModule.Id | AgedCareService.ChangeLevelAsync |
| POST `/api/aiassist/ask` | AiaUse | AiAssistModule.Id | AiAssistantService.AskAsync |
| GET `/api/aiassist/patients/{id:guid}` | AiaUse | AiAssistModule.Id | AiAssistantService.ForPatientAsync |
| POST `/api/aiassist/requests/{id:guid}/decide` | AiaUse | AiAssistModule.Id | AiAssistantService.DecideAsync |
| GET `/api/aiassist/settings` | AiaManage | AiAssistModule.Id | AiAssistantService.SettingsAsync |
| PUT `/api/aiassist/settings` | AiaManage | AiAssistModule.Id | AiAssistantService.SaveSettingsAsync |
| GET `/api/aiassist/status` | AiaAny | AiAssistModule.Id | AiAssistantService.SettingsAsync |
| GET `/api/aiassist/usage` | AiaManage | AiAssistModule.Id | AiAssistantService.UsageAsync |
| GET `/api/alarms/board` | AlmBoard | AlarmsModule.Id | AlarmService.BoardAsync |
| POST `/api/alarms/escalate` | AlmManage | AlarmsModule.Id | AlarmService.EscalateDueAsync |
| POST `/api/alarms/import` | AlmManage | AlarmsModule.Id | AlarmService.ImportAsync |
| GET `/api/alarms/mine` | AlmAny | AlarmsModule.Id | AlarmService.MineAsync |
| POST `/api/alarms/raise` | AlmManage | AlarmsModule.Id | AlarmService.RaiseAsync |
| GET `/api/alarms/rules` | AlmAny | AlarmsModule.Id | AlarmService.RulesAsync |
| POST `/api/alarms/rules` | AlmManage | AlarmsModule.Id | AlarmService.SaveRuleAsync |
| GET `/api/alarms/stats` | AlmBoard | AlarmsModule.Id | AlarmService.StatsAsync |
| POST `/api/alarms/{id:guid}/ack` | AlmAny | AlarmsModule.Id | AlarmService.AckAsync |
| POST `/api/alarms/{id:guid}/clear` | AlmAny | AlarmsModule.Id | AlarmService.ClearAsync |
| GET `/api/alarms/{id:guid}/deliveries` | AlmBoard | AlarmsModule.Id | AlarmService.DeliveriesAsync |
| GET `/api/analytics/board` | AnalyticsAny | AnalyticsModule.Id | AnalyticsService.BoardAsync |
| GET `/api/analytics/dashboards` | AnalyticsAny | AnalyticsModule.Id | AnalyticsService.DashboardsAsync |
| POST `/api/analytics/dashboards` | AnalyticsAny | AnalyticsModule.Id | AnalyticsService.SaveDashboardAsync |
| POST `/api/analytics/dashboards/{id:guid}/remove` | AnalyticsAny | AnalyticsModule.Id | AnalyticsService.DeleteDashboardAsync |
| POST `/api/analytics/export` | AnalyticsAny | AnalyticsModule.Id | AnalyticsService.ExportCsvAsync, SecureExportService.ExportAsync |
| GET `/api/analytics/meta` | AnalyticsAny | AnalyticsModule.Id | AnalyticsService.SettingsAsync |
| POST `/api/analytics/refresh` | AnalyticsManage | AnalyticsModule.Id | AnalyticsService.TakeAsync |
| PUT `/api/analytics/settings` | AnalyticsManage | AnalyticsModule.Id | AnalyticsService.SaveSettingsAsync |
| GET `/api/analytics/targets` | AnalyticsAny | AnalyticsModule.Id | AnalyticsService.TargetsAsync |
| PUT `/api/analytics/targets` | AnalyticsManage | AnalyticsModule.Id | AnalyticsService.SaveTargetAsync |
| GET `/api/assets/cases` | CssdProcess | AssetsModule.Id | TheatreService.SessionsAsync |
| GET `/api/assets/cssd-settings` | AssetsManage | AssetsModule.Id | BrightPAS.Core.Setup.SettingsService.GetAsync |
| PUT `/api/assets/cssd-settings` | AssetsManage | AssetsModule.Id | BrightPAS.Core.Setup.SettingsService.SetAsync |
| GET `/api/assets/cycles` | AssetsView | AssetsModule.Id | CssdService.CyclesAsync |
| POST `/api/assets/cycles` | CssdProcess | AssetsModule.Id | CssdService.CreateCycleAsync |
| POST `/api/assets/cycles/import` | CssdProcess | AssetsModule.Id | CssdService.CreateCycleAsync |
| POST `/api/assets/cycles/import-files` | CssdProcess | AssetsModule.Id | AssetsEndpoints.cs |
| POST `/api/assets/cycles/parse` | CssdProcess | AssetsModule.Id | AssetsEndpoints.cs |
| GET `/api/assets/cycles/{id:guid}` | AssetsView | AssetsModule.Id | CssdService.CycleAsync, CssdService.TraysAsync, CssdService.CyclesAsync |
| POST `/api/assets/cycles/{id:guid}/contents` | CssdProcess | AssetsModule.Id | CssdService.AddContentsAsync |
| POST `/api/assets/cycles/{id:guid}/indicators` | CssdProcess | AssetsModule.Id | CssdService.UpdateIndicatorsAsync |
| POST `/api/assets/cycles/{id:guid}/recall` | CssdRelease | AssetsModule.Id | CssdService.RecallAsync |
| POST `/api/assets/cycles/{id:guid}/release` | CssdRelease | AssetsModule.Id | CssdService.ReleaseAsync |
| GET `/api/assets/dashboard` | AssetsView | AssetsModule.Id | EquipmentService.DueAsync, StockService.ItemsAsync, EquipmentService.ListAsync |
| GET `/api/assets/equipment` | AssetsView | AssetsModule.Id | EquipmentService.ListAsync |
| POST `/api/assets/equipment` | AssetsManage | AssetsModule.Id | EquipmentService.SaveAsync |
| POST `/api/assets/equipment/maintenance` | AssetsManage | AssetsModule.Id | EquipmentService.RecordAsync |
| POST `/api/assets/equipment/plans` | AssetsManage | AssetsModule.Id | EquipmentService.SavePlanAsync |
| GET `/api/assets/equipment/{id:guid}` | AssetsView | AssetsModule.Id | EquipmentService.GetAsync, EquipmentService.PlansAsync, EquipmentService.HistoryAsync |
| POST `/api/assets/equipment/{id:guid}/lockout` | AssetsView | AssetsModule.Id | EquipmentService.LockOutAsync |
| POST `/api/assets/equipment/{id:guid}/retire` | AssetsManage | AssetsModule.Id | EquipmentService.RetireAsync |
| POST `/api/assets/equipment/{id:guid}/return` | AssetsManage | AssetsModule.Id | EquipmentService.ReturnToServiceAsync |
| GET `/api/assets/implants` | AssetsView | AssetsModule.Id | StockService.ImplantsAsync |
| POST `/api/assets/implants` | StockManage | AssetsModule.Id | StockService.RecordImplantAsync |
| POST `/api/assets/invoices/{id:guid}/accept` | PurchasingApprove | AssetsModule.Id | StockService.ApproveMismatchAsync |
| GET `/api/assets/loans` | AssetsView | AssetsModule.Id | CssdService.LoansAsync |
| POST `/api/assets/loans` | CssdProcess | AssetsModule.Id | CssdService.SaveLoanAsync |
| POST `/api/assets/loans/{id:guid}/advance` | CssdProcess | AssetsModule.Id | CssdService.AdvanceLoanAsync |
| GET `/api/assets/maintenance/due` | AssetsView | AssetsModule.Id | EquipmentService.DueAsync |
| GET `/api/assets/nonconformances` | AssetsView | AssetsModule.Id | CssdService.NonconformancesAsync |
| POST `/api/assets/nonconformances` | CssdProcess | AssetsModule.Id | CssdService.RaiseAsync |
| POST `/api/assets/nonconformances/{id:guid}/close` | CssdRelease | AssetsModule.Id | CssdService.CloseNcAsync |
| GET `/api/assets/orders` | AssetsView | AssetsModule.Id | StockService.OrdersAsync |
| POST `/api/assets/orders` | StockManage | AssetsModule.Id | StockService.CreateOrderAsync |
| POST `/api/assets/orders/reorder` | StockManage | AssetsModule.Id | StockService.DraftReordersAsync |
| POST `/api/assets/orders/{id:guid}/approve` | PurchasingApprove | AssetsModule.Id | StockService.SetOrderStatusAsync |
| POST `/api/assets/orders/{id:guid}/invoices` | PurchasingApprove | AssetsModule.Id | StockService.AddInvoiceAsync |
| POST `/api/assets/orders/{id:guid}/receive` | StockManage | AssetsModule.Id | StockService.ReceiveAsync |
| POST `/api/assets/orders/{id:guid}/status` | StockManage | AssetsModule.Id | StockService.SetOrderStatusAsync |
| GET `/api/assets/scopes` | AssetsView | AssetsModule.Id | CssdService.ScopesAsync |
| POST `/api/assets/scopes/events` | CssdProcess | AssetsModule.Id | CssdService.RecordScopeEventAsync |
| GET `/api/assets/scopes/{id:guid}/history` | AssetsView | AssetsModule.Id | CssdService.ScopeHistoryAsync |
| GET `/api/assets/settings` | AssetsView | AssetsModule.Id | EquipmentService.SettingsAsync |
| PUT `/api/assets/settings` | AssetsManage | AssetsModule.Id | EquipmentService.UpdateSettingsAsync |
| GET `/api/assets/stock` | AssetsView | AssetsModule.Id | StockService.ItemsAsync |
| POST `/api/assets/stock` | AssetsManage | AssetsModule.Id | StockService.SaveItemAsync |
| POST `/api/assets/stock/lots/{id:guid}/adjust` | StockManage | AssetsModule.Id | StockService.AdjustAsync |
| POST `/api/assets/stock/use` | StockManage | AssetsModule.Id | StockService.UseAsync |
| GET `/api/assets/stock/{id:guid}/lots` | AssetsView | AssetsModule.Id | StockService.LotsAsync |
| GET `/api/assets/suppliers` | AssetsView | AssetsModule.Id | EquipmentService.SuppliersAsync |
| POST `/api/assets/suppliers` | AssetsManage | AssetsModule.Id | EquipmentService.SaveSupplierAsync |
| GET `/api/assets/trace` | AssetsView | AssetsModule.Id | CssdService.FindTrayAsync, CssdService.IssuesAsync |
| GET `/api/assets/tray-sets` | AssetsView | AssetsModule.Id | CssdService.TraySetsAsync |
| POST `/api/assets/tray-sets` | AssetsManage | AssetsModule.Id | CssdService.SaveTraySetAsync |
| POST `/api/assets/tray-sets/{id:guid}/trays` | AssetsManage | AssetsModule.Id | CssdService.AddTraysAsync |
| GET `/api/assets/trays` | AssetsView | AssetsModule.Id | CssdService.TraysAsync |
| POST `/api/assets/trays/issue` | CssdProcess | AssetsModule.Id | CssdService.IssueAsync |
| POST `/api/assets/trays/pack` | CssdProcess | AssetsModule.Id | CssdService.PackAsync |
| POST `/api/assets/trays/return` | CssdProcess | AssetsModule.Id | CssdService.ReturnDirtyAsync |
| GET `/api/assets/trays/{id:guid}/label` | CssdProcess | AssetsModule.Id | CssdService.TrayLabelZplAsync |
| POST `/api/assets/trays/{id:guid}/print` | CssdProcess | AssetsModule.Id | CssdService.TrayLabelZplAsync |
| POST `/api/assets/xero/bills` | PurchasingApprove | AssetsModule.Id | StockService.XeroBillsCsvAsync |
| GET `/api/aubilling/claims` | AubAny | AuBillingModule.Id | AuBillingService.ClaimsAsync |
| POST `/api/aubilling/claims` | AubClaim | AuBillingModule.Id | AuBillingService.NewClaimAsync |
| POST `/api/aubilling/claims/import` | AubManage | AuBillingModule.Id | AuBillingService.ImportAnswersAsync |
| POST `/api/aubilling/claims/{id:guid}/answer` | AubClaim | AuBillingModule.Id | AuBillingService.AnswerAsync |
| POST `/api/aubilling/claims/{id:guid}/cancel` | AubClaim | AuBillingModule.Id | AuBillingService.CancelClaimAsync |
| GET `/api/aubilling/items` | AubAny | AuBillingModule.Id | AuBillingService.ItemsAsync |
| POST `/api/aubilling/items` | AubManage | AuBillingModule.Id | AuBillingService.AddItemAsync |
| POST `/api/aubilling/items/import` | AubManage | AuBillingModule.Id | AuBillingService.ImportItemsAsync |
| GET `/api/aubilling/pbs` | AubAny | AuBillingModule.Id | AuBillingService.DispensesAsync |
| POST `/api/aubilling/pbs` | AubPbs | AuBillingModule.Id | AuBillingService.DispenseAsync |
| GET `/api/aubilling/pbs/tally` | AubAny | AuBillingModule.Id | AuBillingService.TallyAsync |
| GET `/api/aubilling/settings` | AubAny | AuBillingModule.Id | AuBillingService.SettingsAsync |
| PUT `/api/aubilling/settings` | AubManage | AuBillingModule.Id | AuBillingService.SaveSettingsAsync |
| GET `/api/aubilling/uses` | AubAny | AuBillingModule.Id | AuBillingService.UsesAsync |
| POST `/api/aubilling/uses` | AubRecord | AuBillingModule.Id | AuBillingService.RecordUseAsync |
| GET `/api/audit/` | AuditView |  | AuditQueryService.SearchAsync |
| GET `/api/audit/verify` | AuditView |  | AuditQueryService.VerifyAsync |
| POST `/api/auth/badge` | public |  | AccessService.BadgeUserAsync |
| POST `/api/auth/card` | public |  | AccessService.CardUserAsync |
| POST `/api/auth/card/check` | public |  | AccessService.CheckCardAsync |
| POST `/api/auth/enrol/begin` | public |  | MfaService.BeginTotpEnrolmentAsync |
| POST `/api/auth/enrol/complete` | public |  | MfaService.CompleteTotpEnrolmentAsync |
| POST `/api/auth/login` | public |  | SignInService.CheckPasswordAsync |
| POST `/api/auth/logout` | public |  | AuthEndpoints.cs |
| POST `/api/auth/mfa` | public |  | SignInService.CheckMfaAsync |
| GET `/api/auth/microsoft/callback` | public |  | MicrosoftSignInService.CompleteAsync, MicrosoftSignInService.GetAsync |
| GET `/api/auth/microsoft/info` | public |  | MicrosoftSignInService.GetAsync |
| GET `/api/auth/microsoft/start` | public |  | MicrosoftSignInService.StartAsync |
| GET `/api/auth/oidc/callback` | public |  | OidcSignInService.CompleteAsync, OidcSignInService.GetAsync |
| GET `/api/auth/oidc/info` | public |  | OidcSignInService.GetAsync |
| GET `/api/auth/oidc/start` | public |  | OidcSignInService.StartAsync |
| GET `/api/auth/options` | public |  | AccessService.OnAsync |
| POST `/api/auth/passkey/complete` | public |  | AccessService.OnAsync |
| POST `/api/auth/passkey/options` | public |  | AccessService.OnAsync |
| GET `/api/awareness/alerts` | AwManage | AwarenessModule.Id | AwarenessService.AlertsAsync |
| POST `/api/awareness/alerts/scan` | AwManage | AwarenessModule.Id | AdoptionEndpoints.cs |
| PUT `/api/awareness/alerts/{id:guid}` | AwManage | AwarenessModule.Id | AwarenessService.CloseAlertAsync |
| GET `/api/awareness/campaigns` | AwManage | AwarenessModule.Id | AwarenessService.CampaignsAsync |
| POST `/api/awareness/campaigns` | AwManage | AwarenessModule.Id | AwarenessService.CreateCampaignAsync |
| POST `/api/awareness/campaigns/{id:guid}/close` | AwManage | AwarenessModule.Id | AwarenessService.CloseCampaignAsync |
| POST `/api/awareness/campaigns/{id:guid}/download` | AwManage | AwarenessModule.Id | AwarenessService.CampaignAsync, AwarenessService.MarkSentAsync, SecureExportService.ExportAsync |
| POST `/api/awareness/campaigns/{id:guid}/send` | AwManage | AwarenessModule.Id | AwarenessService.CampaignAsync, AwarenessService.MarkSentAsync |
| GET `/api/awareness/lessons` | AwLearn | AwarenessModule.Id | AwarenessService.MyLessonsAsync |
| GET `/api/awareness/lessons/{key}` | AwLearn | AwarenessModule.Id | AdoptionEndpoints.cs |
| POST `/api/awareness/lessons/{key}` | AwLearn | AwarenessModule.Id | AwarenessService.SubmitAsync |
| POST `/api/awareness/practice/{token}` | AwLearn | AwarenessModule.Id | AwarenessService.OpenedAsync |
| GET `/api/awareness/progress` | AwManage | AwarenessModule.Id | AwarenessService.ProgressAsync |
| GET `/api/awareness/reports` | AwManage | AwarenessModule.Id | AwarenessService.ReportsAsync |
| POST `/api/awareness/reports` | AwLearn | AwarenessModule.Id | AwarenessService.ReportAsync, AwarenessService.LinkTicketAsync |
| PUT `/api/awareness/reports/{id:guid}` | AwManage | AwarenessModule.Id | AwarenessService.CheckReportAsync |
| GET `/api/awareness/settings` | AwManage | AwarenessModule.Id | AwarenessService.SettingsAsync |
| PUT `/api/awareness/settings` | AwManage | AwarenessModule.Id | AwarenessService.SaveSettingsAsync |
| GET `/api/awareness/templates` | AwManage | AwarenessModule.Id | AdoptionEndpoints.cs |
| GET `/api/beds/admissions/{id:guid}` | BedsAny | BedsModule.Id | BedService.GetAsync, BedService.MovesAsync |
| POST `/api/beds/admissions/{id:guid}/admit` | BedsWrite | BedsModule.Id | BedService.AdmitAsync, EdBedsLink.AfterAdmitAsync |
| POST `/api/beds/admissions/{id:guid}/cancel` | BedsWrite | BedsModule.Id | BedService.CancelRequestAsync |
| POST `/api/beds/admissions/{id:guid}/discharge` | BedsWrite | BedsModule.Id | BedService.DischargeAsync |
| POST `/api/beds/admissions/{id:guid}/expected` | BedsWrite | BedsModule.Id | BedService.ExpectedDischargeAsync |
| POST `/api/beds/admissions/{id:guid}/move` | BedsWrite | BedsModule.Id | BedService.TransferAsync |
| POST `/api/beds/beds` | BedsManage | BedsModule.Id | BedService.SaveBedAsync |
| POST `/api/beds/beds/{id:guid}/state` | BedsWrite | BedsModule.Id | BedService.SetBedStateAsync |
| GET `/api/beds/board` | BedsAny | BedsModule.Id | BedService.BoardAsync |
| GET `/api/beds/meta` | BedsAny | BedsModule.Id | BedService.SettingsAsync |
| GET `/api/beds/patient/{patientId:guid}` | BedsAny | BedsModule.Id | BedService.ForPatientAsync |
| POST `/api/beds/requests` | AnyOf(BedsRequest, BedsWrite) | BedsModule.Id | BedService.RequestAsync |
| GET `/api/beds/settings` | BedsManage | BedsModule.Id | BedService.SettingsAsync |
| PUT `/api/beds/settings` | BedsManage | BedsModule.Id | BedService.SaveSettingsAsync |
| GET `/api/beds/stats` | BedsAny | BedsModule.Id | BedService.StatsAsync |
| GET `/api/beds/wards` | BedsManage | BedsModule.Id | BedService.WardsAsync, BedService.BedsAsync |
| POST `/api/beds/wards` | BedsManage | BedsModule.Id | BedService.SaveWardAsync |
| GET `/api/benchmarking/` | BenchAny | BenchmarkingModule.Id | BenchmarkService.ListAsync |
| POST `/api/benchmarking/import` | BenchManage | BenchmarkingModule.Id | BenchmarkService.ImportAsync |
| DELETE `/api/benchmarking/{id:guid}` | BenchManage | BenchmarkingModule.Id | BenchmarkService.DeleteAsync |
| GET `/api/billing/documents` | BillingView | BillingModule.Id | BillingService.ListAsync |
| GET `/api/billing/documents/{id:guid}` | BillingView | BillingModule.Id | BillingService.GetAsync |
| POST `/api/billing/documents/{id:guid}/status` | BillingManage | BillingModule.Id | BillingService.SetStatusAsync |
| POST `/api/billing/estimates` | BillingManage | BillingModule.Id | BillingService.CreateAsync |
| POST `/api/billing/estimates/{id:guid}/invoice` | BillingManage | BillingModule.Id | BillingService.InvoiceFromEstimateAsync |
| GET `/api/billing/fees` | BillingView | BillingModule.Id | BillingService.FeesAsync |
| POST `/api/billing/fees` | BillingFees | BillingModule.Id | BillingService.SaveFeeAsync |
| POST `/api/billing/fees/example` | BillingFees | BillingModule.Id | BillingService.SeedExampleFeesAsync |
| POST `/api/billing/invoices` | BillingManage | BillingModule.Id | BillingService.CreateAsync |
| POST `/api/billing/invoices/{id:guid}/credit-note` | BillingManage | BillingModule.Id | BillingService.CreditNoteAsync |
| POST `/api/billing/invoices/{id:guid}/payments` | BillingManage | BillingModule.Id | BillingService.RecordPaymentAsync |
| GET `/api/billing/settings` | BillingView | BillingModule.Id | BillingService.SettingsAsync |
| PUT `/api/billing/settings` | BillingFees | BillingModule.Id | BillingService.UpdateSettingsAsync |
| GET `/api/biobank/` | BioAny | BiobankModule.Id | BiobankService.ListAsync |
| POST `/api/biobank/` | BioWork | BiobankModule.Id | BiobankService.CollectAsync |
| POST `/api/biobank/consent-check` | BioManage | BiobankModule.Id | BiobankService.ConsentCheckAsync |
| GET `/api/biobank/participants` | BioWork | BiobankModule.Id | Research2Endpoints.cs |
| GET `/api/biobank/studies` | BioAny | BiobankModule.Id | Research2Endpoints.cs |
| GET `/api/biobank/{id:guid}/history` | BioAny | BiobankModule.Id | BiobankService.HistoryAsync |
| POST `/api/biobank/{id:guid}/move` | BioManage | BiobankModule.Id | BiobankService.MoveAsync |
| GET `/api/bloodbank/active` | any | BloodBankModule.Id | BloodBankService.ActiveAsync |
| POST `/api/bloodbank/groups` | BbLab | BloodBankModule.Id | BloodBankService.GroupAsync |
| POST `/api/bloodbank/issue` | BbLab | BloodBankModule.Id | BloodBankService.IssueAsync |
| GET `/api/bloodbank/meta` | any | BloodBankModule.Id | MedicineEndpoints.cs |
| GET `/api/bloodbank/patients/{id:guid}` | any | BloodBankModule.Id | BloodBankService.CurrentGroupAsync, BloodBankService.ForPatientAsync |
| GET `/api/bloodbank/patients/{id:guid}/compatible` | BbLab | BloodBankModule.Id | BloodBankService.CompatibleAsync |
| GET `/api/bloodbank/stock` | any | BloodBankModule.Id | BloodBankService.StockAsync |
| POST `/api/bloodbank/transfusions/{id:guid}/finish` | BbTransfuse | BloodBankModule.Id | BloodBankService.FinishAsync |
| POST `/api/bloodbank/transfusions/{id:guid}/observations` | BbTransfuse | BloodBankModule.Id | BloodBankService.ObserveAsync |
| POST `/api/bloodbank/transfusions/{id:guid}/start` | BbTransfuse | BloodBankModule.Id | BloodBankService.StartAsync |
| POST `/api/bloodbank/units` | BbLab | BloodBankModule.Id | BloodBankService.ReceiveAsync |
| POST `/api/bloodbank/units/{id:guid}/discard` | BbLab | BloodBankModule.Id | BloodBankService.DiscardAsync |
| GET `/api/c/{token}/` | public | FollowUpModule.Id | FollowUpService.PublicInfoAsync |
| POST `/api/c/{token}/open` | public | FollowUpModule.Id | FollowUpService.VerifyAsync, FollowUpService.PublicInfoAsync |
| POST `/api/c/{token}/submit` | public | FollowUpModule.Id | FollowUpService.SubmitAsync |
| GET `/api/cabinets` | AdcAny | CabinetsModule.Id | CabinetService.CabinetsAsync |
| POST `/api/cabinets` | AdcManage | CabinetsModule.Id | CabinetService.SaveCabinetAsync |
| GET `/api/cabinets/exceptions` | AdcManage | CabinetsModule.Id | CabinetService.ExceptionsAsync |
| POST `/api/cabinets/import` | AdcManage | CabinetsModule.Id | CabinetService.ImportAsync |
| POST `/api/cabinets/pockets` | AdcManage | CabinetsModule.Id | CabinetService.SavePocketAsync |
| POST `/api/cabinets/profile` | AdcManage | CabinetsModule.Id | SecureExportService.ExportAsync |
| GET `/api/cabinets/refill` | AdcAny | CabinetsModule.Id | CabinetService.RefillAsync |
| POST `/api/cabinets/transactions/{id:guid}/review` | AdcManage | CabinetsModule.Id | CabinetService.ReviewAsync |
| POST `/api/cabinets/use` | AdcUse | CabinetsModule.Id | CabinetService.RecordAsync |
| GET `/api/cabinets/{id:guid}/history` | AdcAny | CabinetsModule.Id | CabinetService.HistoryAsync |
| GET `/api/cabinets/{id:guid}/pockets` | AdcAny | CabinetsModule.Id | CabinetService.PocketsAsync |
| POST `/api/cardiology/devices` | CardWrite | CardiologyModule.Id | CardiologyService.DeviceAsync |
| GET `/api/cardiology/devices/due` | any | CardiologyModule.Id | CardiologyService.DevicesDueAsync |
| POST `/api/cardiology/devices/{id:guid}/checked` | CardWrite | CardiologyModule.Id | CardiologyService.CheckedAsync |
| GET `/api/cardiology/meta` | any | CardiologyModule.Id | MedicineEndpoints.cs |
| GET `/api/cardiology/patients/{id:guid}` | any | CardiologyModule.Id | CardiologyService.ForPatientAsync |
| POST `/api/cardiology/procedures` | CardWrite | CardiologyModule.Id | CardiologyService.ProcedureAsync |
| GET `/api/cardiology/recent` | any | CardiologyModule.Id | CardiologyService.RecentAsync |
| POST `/api/cardiology/scores` | CardWrite | CardiologyModule.Id | CardiologyService.ScoreAsync |
| GET `/api/claims/` | any | ClaimsModule.Id | ClaimsService.ClaimsAsync |
| POST `/api/claims/` | ClaimsManage | ClaimsModule.Id | ClaimsService.CreateFromInvoiceAsync |
| GET `/api/claims/aged` | any | ClaimsModule.Id | ClaimsService.AgedAsync |
| GET `/api/claims/approvals` | any | ClaimsModule.Id | ClaimsService.ApprovalsAsync |
| POST `/api/claims/approvals` | ClaimsManage | ClaimsModule.Id | ClaimsService.CreateApprovalAsync |
| POST `/api/claims/approvals/{id:guid}/decide` | ClaimsManage | ClaimsModule.Id | ClaimsService.DecideApprovalAsync |
| POST `/api/claims/approvals/{id:guid}/requested` | ClaimsManage | ClaimsModule.Id | ClaimsService.MarkRequestedAsync |
| POST `/api/claims/approvals/{id:guid}/send` | ClaimsManage | ClaimsModule.Id | DirectClaimService.RequestApprovalAsync |
| GET `/api/claims/batches` | any | ClaimsModule.Id | ClaimsService.BatchesAsync |
| POST `/api/claims/batches` | ClaimsManage | ClaimsModule.Id | ClaimsService.BuildBatchAsync, SecureExportService.ExportAsync |
| POST `/api/claims/batches/{id:guid}/download` | ClaimsManage | ClaimsModule.Id | ClaimsService.BatchFileAsync, SecureExportService.ExportAsync |
| POST `/api/claims/direct/check` | ClaimsManage | ClaimsModule.Id | DirectClaimService.CheckAsync |
| POST `/api/claims/funders` | ClaimsAdmin | ClaimsModule.Id | ClaimsService.SaveFunderAsync |
| PUT `/api/claims/funders/{id:guid}/api` | ClaimsAdmin | ClaimsModule.Id | DirectClaimService.SaveApiAsync |
| GET `/api/claims/invoice/{invoiceId:guid}` | AnyOf(ClaimsView, ClaimsManage, ClaimsAdmin) | ClaimsModule.Id | ClaimsEndpoints.cs |
| GET `/api/claims/meta` | AnyOf(ClaimsView, ClaimsManage, ClaimsAdmin) | ClaimsModule.Id | ClaimsService.FundersAsync, TerminalService.SettingsAsync |
| GET `/api/claims/remittances` | any | ClaimsModule.Id | ClaimsService.RemittancesAsync |
| POST `/api/claims/remittances` | ClaimsManage | ClaimsModule.Id | ClaimsService.ImportRemittanceAsync |
| GET `/api/claims/remittances/{id:guid}` | any | ClaimsModule.Id | ClaimsService.RemittanceAsync |
| POST `/api/claims/terminal` | PaymentsTake | ClaimsModule.Id | TerminalService.StartAsync |
| GET `/api/claims/terminal/invoice/{invoiceId:guid}` | pay | ClaimsModule.Id | TerminalService.ForInvoiceAsync |
| GET `/api/claims/terminal/meta` | AnyOf(ClaimsManage, PaymentsTake, ClaimsAdmin) | ClaimsModule.Id | TerminalService.SettingsAsync |
| PUT `/api/claims/terminal/settings` | ClaimsAdmin | ClaimsModule.Id | TerminalService.SaveSettingsAsync |
| GET `/api/claims/terminal/settlement` | pay | ClaimsModule.Id | TerminalService.SettlementAsync |
| POST `/api/claims/terminal/{id:guid}/cancel` | PaymentsTake | ClaimsModule.Id | TerminalService.CancelAsync |
| POST `/api/claims/terminal/{id:guid}/check` | PaymentsTake | ClaimsModule.Id | TerminalService.CheckAsync |
| POST `/api/claims/terminal/{id:guid}/complete` | PaymentsTake | ClaimsModule.Id | TerminalService.CompleteAsync |
| POST `/api/claims/terminal/{id:guid}/refund` | OnlinePayRefund | ClaimsModule.Id | TerminalService.RefundAsync |
| POST `/api/claims/xero/export` | ClaimsManage | ClaimsModule.Id | XeroService.ExportAsync, SecureExportService.ExportAsync |
| GET `/api/claims/xero/exports` | ClaimsManage | ClaimsModule.Id | XeroService.ExportsAsync |
| POST `/api/claims/xero/exports/{id:guid}/download` | ClaimsManage | ClaimsModule.Id | XeroService.ExportFileAsync, SecureExportService.ExportAsync |
| GET `/api/claims/xero/pending` | ClaimsManage | ClaimsModule.Id | XeroService.PendingInvoicesAsync |
| GET `/api/claims/xero/settings` | AnyOf(ClaimsManage, ClaimsAdmin) | ClaimsModule.Id | XeroService.SettingsAsync |
| PUT `/api/claims/xero/settings` | ClaimsAdmin | ClaimsModule.Id | XeroService.SaveSettingsAsync |
| GET `/api/claims/{id:guid}` | any | ClaimsModule.Id | ClaimsService.GetAsync, ClaimsService.ClaimsAsync, ClaimsService.ChecksAsync |
| POST `/api/claims/{id:guid}/ready` | ClaimsManage | ClaimsModule.Id | ClaimsService.MarkReadyAsync |
| POST `/api/claims/{id:guid}/response` | ClaimsManage | ClaimsModule.Id | ClaimsService.RecordResponseAsync |
| POST `/api/claims/{id:guid}/send` | ClaimsManage | ClaimsModule.Id | DirectClaimService.SubmitAsync |
| POST `/api/claims/{id:guid}/submitted` | ClaimsManage | ClaimsModule.Id | ClaimsService.MarkSubmittedAsync |
| POST `/api/claims/{id:guid}/write-off` | ClaimsManage | ClaimsModule.Id | ClaimsService.WriteOffAsync |
| GET `/api/coding/advice` | CodingAny | CodingModule.Id | CodingService.AdviceAsync |
| POST `/api/coding/advice` | CodingManage | CodingModule.Id | CodingService.SaveAdviceAsync |
| GET `/api/coding/clinicians` | CodingAny | CodingModule.Id | CodingEndpoints.cs |
| PUT `/api/coding/clinicians/{id:guid}` | CodingManage | CodingModule.Id | CodingService.SaveRegistrationAsync |
| GET `/api/coding/codes` | CodingAny | CodingModule.Id | CodingService.SearchCodesAsync |
| POST `/api/coding/codes/import` | CodingManage | CodingModule.Id | CodingService.ImportCodesAsync |
| GET `/api/coding/events/{id:guid}` | CodingAny | CodingModule.Id | CodingService.WorkbenchAsync |
| PUT `/api/coding/events/{id:guid}` | CodingCode | CodingModule.Id | CodingService.SaveAsync |
| POST `/api/coding/events/{id:guid}/health-nz-error` | CodingCode | CodingModule.Id | CodingService.RecordHealthNzErrorAsync |
| POST `/api/coding/events/{id:guid}/reportable` | CodingCode | CodingModule.Id | CodingService.SetReportableAsync |
| POST `/api/coding/nbrs/acknowledgement` | CodingSubmit | CodingModule.Id | NbrsService.ImportAckAsync |
| GET `/api/coding/nbrs/batches` | CodingAny | CodingModule.Id | NbrsService.BatchesAsync |
| POST `/api/coding/nbrs/batches` | CodingSubmit | CodingModule.Id | NbrsService.CreateBatchAsync |
| POST `/api/coding/nbrs/batches/{id:guid}/download` | CodingSubmit | CodingModule.Id | NbrsService.BatchAsync, SecureExportService.ExportAsync |
| GET `/api/coding/nbrs/draft/{waitlistId:guid}` | CodingCode | CodingModule.Id | NbrsService.DraftFromWaitlistAsync |
| GET `/api/coding/nbrs/entries` | CodingAny | CodingModule.Id | NbrsService.EntriesAsync |
| POST `/api/coding/nbrs/entries` | CodingCode | CodingModule.Id | NbrsService.SaveEntryAsync |
| GET `/api/coding/nbrs/entries/{id:guid}/defaults` | CodingCode | CodingModule.Id | NbrsService.BookingDatesAsync, NbrsService.ClientSystemIdAsync |
| POST `/api/coding/nbrs/entries/{id:guid}/events` | CodingCode | CodingModule.Id | NbrsService.AddEventAsync |
| DELETE `/api/coding/nbrs/events/{id:guid}` | CodingCode | CodingModule.Id | NbrsService.RemovePendingAsync |
| GET `/api/coding/nbrs/waitlist` | CodingAny | CodingModule.Id | NbrsService.UnreportedWaitlistAsync |
| GET `/api/coding/nmds/files` | CodingAny | CodingModule.Id | NmdsService.FilesAsync |
| POST `/api/coding/nmds/files` | CodingSubmit | CodingModule.Id | NmdsService.CreateAsync |
| POST `/api/coding/nmds/files/{id:guid}/download` | CodingSubmit | CodingModule.Id | NmdsService.FileAsync, SecureExportService.ExportAsync |
| POST `/api/coding/nmds/files/{id:guid}/mark` | CodingSubmit | CodingModule.Id | NmdsService.MarkAsync |
| GET `/api/coding/nmds/preview` | CodingSubmit | CodingModule.Id | NmdsService.PreviewAsync |
| GET `/api/coding/picklist` | CodingAny | CodingModule.Id | CodingService.ProcedureMapsAsync |
| POST `/api/coding/picklist` | CodingManage | CodingModule.Id | CodingService.SaveProcedureMapAsync |
| GET `/api/coding/queue` | CodingAny | CodingModule.Id | CodingService.QueueAsync |
| GET `/api/coding/settings` | CodingAny | CodingModule.Id | CodingService.SettingsAsync |
| PUT `/api/coding/settings` | CodingManage | CodingModule.Id | CodingService.SaveSettingsAsync |
| GET `/api/coding/summary` | CodingAny | CodingModule.Id | CodingService.SummaryAsync |
| GET `/api/community/active` | any | CommunityModule.Id | CommunityService.ActiveAsync |
| POST `/api/community/contacts/{id:guid}/done` | CommWrite | CommunityModule.Id | CommunityService.ContactDoneAsync |
| GET `/api/community/due` | any | CommunityModule.Id | CommunityService.DueAsync |
| POST `/api/community/enrolments` | CommWrite | CommunityModule.Id | CommunityService.EnrolAsync |
| GET `/api/community/enrolments/{id:guid}` | any | CommunityModule.Id | CommunityService.DetailAsync |
| POST `/api/community/enrolments/{id:guid}/contacts` | CommWrite | CommunityModule.Id | CommunityService.PlanContactAsync |
| POST `/api/community/enrolments/{id:guid}/readings` | CommWrite | CommunityModule.Id | CommunityService.ReadingAsync |
| POST `/api/community/enrolments/{id:guid}/status` | CommWrite | CommunityModule.Id | CommunityService.StatusAsync |
| GET `/api/community/warnings` | any | CommunityModule.Id | CommunityService.WarningsAsync |
| GET `/api/consent/` | ConsentAny | ConsentModule.Id | ConsentService.ListAsync |
| POST `/api/consent/` | ConsentManage | ConsentModule.Id | ConsentService.PrepareAsync |
| GET `/api/consent/booking/{bookingId:guid}` | ConsentAny | ConsentModule.Id | ConsentService.ForBookingAsync |
| GET `/api/consent/count` | ConsentAny | ConsentModule.Id | ConsentService.OpenQuestionsAsync |
| POST `/api/consent/paper` | ConsentManage | ConsentModule.Id | ConsentService.RecordPaperAsync |
| GET `/api/consent/prepare` | ConsentAny | ConsentModule.Id | ConsentService.ToPrepareAsync |
| POST `/api/consent/questions/{questionId:guid}/answer` | ConsentManage | ConsentModule.Id | ConsentService.AnswerAsync |
| GET `/api/consent/settings` | ConsentAny | ConsentModule.Id | ConsentService.SettingsAsync |
| PUT `/api/consent/settings` | ConsentSheetsAny | ConsentModule.Id | ConsentService.SaveSettingsAsync |
| GET `/api/consent/sheets` | ConsentAny | ConsentModule.Id | ConsentSheetService.ListAsync |
| POST `/api/consent/sheets` | ConsentSheets | ConsentModule.Id | ConsentSheetService.SaveDraftAsync |
| POST `/api/consent/sheets/examples` | ConsentSheets | ConsentModule.Id | ConsentSheetService.SeedExamplesAsync |
| GET `/api/consent/sheets/suggest` | ConsentAny | ConsentModule.Id | ConsentSheetService.SuggestAsync |
| GET `/api/consent/sheets/{id:guid}` | ConsentAny | ConsentModule.Id | ConsentSheetService.GetAsync |
| PUT `/api/consent/sheets/{id:guid}` | ConsentSheets | ConsentModule.Id | ConsentSheetService.GetAsync, ConsentSheetService.SaveDraftAsync |
| POST `/api/consent/sheets/{id:guid}/approve` | ConsentApprove | ConsentModule.Id | ConsentSheetService.ApproveAsync |
| POST `/api/consent/sheets/{id:guid}/new-version` | ConsentSheets | ConsentModule.Id | ConsentSheetService.NewVersionAsync |
| POST `/api/consent/sheets/{id:guid}/retire` | ConsentSheetsAny | ConsentModule.Id | ConsentSheetService.RetireAsync |
| GET `/api/consent/{id:guid}` | ConsentAny | ConsentModule.Id | ConsentService.GetAsync, ConsentService.FlagsForAsync |
| PUT `/api/consent/{id:guid}` | ConsentManage | ConsentModule.Id | ConsentService.EditDraftAsync |
| POST `/api/consent/{id:guid}/anaesthetic` | ConsentConfirm | ConsentModule.Id | ConsentService.ConfirmAnaestheticAsync |
| POST `/api/consent/{id:guid}/confirm` | ConsentConfirm | ConsentModule.Id | ConsentService.ConfirmAsync |
| GET `/api/consent/{id:guid}/pdf` | ConsentAny | ConsentModule.Id | ConsentService.GetAsync, ConsentService.PdfAsync |
| POST `/api/consent/{id:guid}/send` | ConsentManage | ConsentModule.Id | ConsentService.SendAsync |
| POST `/api/consent/{id:guid}/withdraw` | ConsentManage | ConsentModule.Id | ConsentService.WithdrawAsync |
| GET `/api/contact/calls` | CcAny | ContactCentreModule.Id | ContactCentreService.CallsAsync |
| POST `/api/contact/calls` | CcWork | ContactCentreModule.Id | ContactCentreService.LogCallAsync |
| POST `/api/contact/calls/{id:guid}/close` | CcWork | ContactCentreModule.Id | ContactCentreService.CloseCallAsync |
| GET `/api/contact/campaigns` | CcManage | ContactCentreModule.Id | ContactCentreService.CampaignsAsync |
| POST `/api/contact/campaigns` | CcManage | ContactCentreModule.Id | ContactCentreService.CreateCampaignAsync |
| POST `/api/contact/campaigns/{id:guid}/send` | CcManage | ContactCentreModule.Id | ContactCentreService.CampaignsAsync, ContactCentreService.SendCampaignAsync |
| GET `/api/contact/campaigns/{id:guid}/targets` | CcManage | ContactCentreModule.Id | ContactCentreService.TargetsAsync |
| GET `/api/contact/chats` | CcAny | ContactCentreModule.Id | ContactCentreService.ChatsAsync |
| GET `/api/contact/chats/{id:guid}` | CcAny | ContactCentreModule.Id | ContactCentreService.ChatAsync, ContactCentreService.MessagesAsync |
| POST `/api/contact/chats/{id:guid}/close` | CcWork | ContactCentreModule.Id | ContactCentreService.CloseChatAsync |
| POST `/api/contact/chats/{id:guid}/reply` | CcWork | ContactCentreModule.Id | ContactCentreService.StaffWriteAsync |
| GET `/api/contact/summary` | CcAny | ContactCentreModule.Id | ContactCentreService.SummaryAsync |
| GET `/api/costing/rates` | CostAny | CostingModule.Id | CostingService.RatesAsync |
| POST `/api/costing/rates` | CostManage | CostingModule.Id | CostingService.SaveRateAsync |
| GET `/api/costing/runs` | CostAny | CostingModule.Id | CostingService.RunsAsync |
| POST `/api/costing/runs` | CostManage | CostingModule.Id | CostingService.RunAsync |
| GET `/api/costing/runs/{id:guid}` | CostAny | CostingModule.Id | CostingService.SummaryAsync, CostingService.ResultsAsync |
| GET `/api/credentialing/check` | TheatreBook | CredentialingModule.Id | CredentialingService.CheckCaseAsync |
| GET `/api/credentialing/clinicians/{id:guid}` | CredentialingView | CredentialingModule.Id | CredentialingService.CredentialsAsync, CredentialingService.PrivilegesAsync |
| POST `/api/credentialing/credentials` | CredentialingManage | CredentialingModule.Id | CredentialingService.SaveCredentialAsync |
| POST `/api/credentialing/privileges` | CredentialingManage | CredentialingModule.Id | CredentialingService.SavePrivilegeAsync |
| GET `/api/credentialing/settings` | CredentialingView | CredentialingModule.Id | CredentialingService.SettingsAsync, CredentialingService.RequiredAsync |
| PUT `/api/credentialing/settings` | CredentialingManage | CredentialingModule.Id | CredentialingService.UpdateSettingsAsync |
| GET `/api/credentialing/status` | CredentialingView | CredentialingModule.Id | CredentialingService.StatusAsync |
| GET `/api/dataquality/` | DqAny | DataQualityModule.Id | DataQualityService.RunsAsync, DataQualityService.ResultsAsync |
| POST `/api/dataquality/run` | DqManage | DataQualityModule.Id | DataQualityService.RunAsync |
| POST `/api/devices/associations/{id:guid}/disconnect` | DevicesUse | DevicesModule.Id | DeviceService.DisconnectAsync |
| POST `/api/devices/captures/{id:guid}/reject` | DevicesUse | DevicesModule.Id | DeviceService.RejectAsync |
| POST `/api/devices/captures/{id:guid}/validate` | DevicesUse | DevicesModule.Id | DeviceService.ValidateAsync |
| GET `/api/devices/episodes/{id:guid}` | DevicesAny | DevicesModule.Id | DeviceService.SettingsAsync, DeviceService.MonitorsAsync, DeviceService.OpenAssociationsAsync |
| POST `/api/devices/episodes/{id:guid}/connect` | DevicesUse | DevicesModule.Id | DeviceService.ConnectAsync |
| POST `/api/devices/episodes/{id:guid}/safersleep` | DevicesUse | DevicesModule.Id | DevicesEndpoints.cs |
| GET `/api/devices/equipment` | DevicesManage | DevicesModule.Id | DevicesEndpoints.cs |
| POST `/api/devices/monitors` | DevicesManage | DevicesModule.Id | DeviceService.SaveMonitorAsync |
| PUT `/api/devices/monitors/{id:guid}` | DevicesManage | DevicesModule.Id | DeviceService.SaveMonitorAsync |
| GET `/api/devices/overview` | DevicesAny | DevicesModule.Id | DeviceService.SettingsAsync, DeviceService.MonitorsAsync, DeviceService.OpenAssociationsAsync |
| GET `/api/devices/records` | DevicesAny | DevicesModule.Id | DevicesEndpoints.cs |
| GET `/api/devices/records/{id:guid}/candidates` | DevicesManage | DevicesModule.Id | DevicesEndpoints.cs |
| POST `/api/devices/records/{id:guid}/file` | DevicesManage | DevicesModule.Id | MessagingService.ContentOf, AnaesthesiaService.FileToEpisodeAsync |
| GET `/api/devices/settings` | DevicesManage | DevicesModule.Id | DeviceService.SettingsAsync |
| PUT `/api/devices/settings` | DevicesManage | DevicesModule.Id | DeviceService.SaveSettingsAsync |
| GET `/api/dicom/activity` | DcmAny | DicomModule.Id | DicomNodeService.ActivityAsync |
| GET `/api/dicom/images/{id:guid}/sr` | AnyOf(ImagingView, ImagingImport, ImagingManage) | DicomModule.Id | ImagingService.ImageAsync, ImagingStore.ReadAsync |
| GET `/api/dicom/meta` | DcmAny | DicomModule.Id | DicomNodeService.SettingsAsync |
| GET `/api/dicom/mpps` | DcmAny | DicomModule.Id | DicomNodeService.MppsListAsync |
| GET `/api/dicom/nodes` | DcmAny | DicomModule.Id | DicomNodeService.NodesAsync |
| POST `/api/dicom/nodes` | DcmManage | DicomModule.Id | DicomNodeService.SaveNodeAsync |
| POST `/api/dicom/nodes/{id:guid}/echo` | use | DicomModule.Id | DicomNodeService.NodeAsync, DicomNodeService.SettingsAsync, DicomNodeService.EchoResultAsync |
| POST `/api/dicom/nodes/{id:guid}/query` | use | DicomModule.Id | DicomNodeService.NodeAsync, DicomNodeService.SettingsAsync, DicomNodeService.LogAsync |
| POST `/api/dicom/nodes/{id:guid}/retrieve` | use | DicomModule.Id | DicomNodeService.NodeAsync, DicomNodeService.SettingsAsync, DicomNodeService.LogAsync |
| PUT `/api/dicom/settings` | DcmManage | DicomModule.Id | DicomNodeService.SaveSettingsAsync |
| GET `/api/dicom/studies` | DcmAny | DicomModule.Id | ImagingService.StudiesAsync |
| POST `/api/dicom/studies/{id:guid}/deidentify` | use | DicomModule.Id | ImagingService.ExportFilesAsync, SecureExportService.ExportAsync |
| POST `/api/dicom/studies/{id:guid}/send` | use | DicomModule.Id | DicomNodeService.NodeAsync, ImagingService.ExportFilesAsync, DicomNodeService.SettingsAsync |
| POST `/api/dicom/studies/{id:guid}/sr` | use | DicomModule.Id | ImagingService.StoreAsync |
| GET `/api/drg/episodes` | DrgAny | DrgModule.Id | DrgService.EpisodesAsync |
| POST `/api/drg/episodes` | groupers | DrgModule.Id | DrgService.AddEpisodeAsync |
| POST `/api/drg/episodes/{id:guid}/group` | groupers | DrgModule.Id | DrgService.GroupOneAsync |
| POST `/api/drg/episodes/{id:guid}/remove` | groupers | DrgModule.Id | DrgService.RemoveEpisodeAsync |
| POST `/api/drg/export` | groupers | DrgModule.Id | DrgService.ExportAsync, SecureExportService.ExportAsync |
| POST `/api/drg/from-coding` | groupers | DrgModule.Id | CodingDrgLink.PullAsync |
| POST `/api/drg/group` | groupers | DrgModule.Id | DrgService.GroupAllAsync |
| GET `/api/drg/meta` | DrgAny | DrgModule.Id | DrgService.VersionsAsync |
| POST `/api/drg/results` | groupers | DrgModule.Id | DrgService.ImportResultsAsync |
| GET `/api/drg/stats` | DrgAny | DrgModule.Id | DrgService.StatsAsync |
| POST `/api/drg/try` | DrgAny | DrgModule.Id | DrgService.TryAsync |
| GET `/api/drg/versions` | DrgAny | DrgModule.Id | DrgService.VersionsAsync |
| POST `/api/drg/versions` | DrgManage | DrgModule.Id | DrgService.SaveVersionAsync |
| GET `/api/drg/versions/{id:guid}/groups` | DrgAny | DrgModule.Id | DrgService.GroupsAsync |
| POST `/api/drg/versions/{id:guid}/groups` | DrgManage | DrgModule.Id | DrgService.ImportGroupsAsync |
| GET `/api/drg/versions/{id:guid}/rules` | DrgAny | DrgModule.Id | DrgService.RulesAsync |
| POST `/api/drg/versions/{id:guid}/rules` | DrgManage | DrgModule.Id | DrgService.ImportRulesAsync |
| POST `/api/drg/versions/{id:guid}/use` | DrgManage | DrgModule.Id | DrgService.UseVersionAsync |
| GET `/api/e/{token}/` | public | ConsentModule.Id | ConsentService.PublicStatusAsync |
| POST `/api/e/{token}/ask` | public | ConsentModule.Id | ConsentService.AskAsync |
| POST `/api/e/{token}/open` | public | ConsentModule.Id | ConsentService.VerifyAsync, ConsentService.ViewAsync |
| POST `/api/e/{token}/read` | public | ConsentModule.Id | ConsentService.MarkReadAsync |
| POST `/api/e/{token}/sign` | public | ConsentModule.Id | ConsentService.SignAsync |
| POST `/api/e/{token}/withdraw` | public | ConsentModule.Id | ConsentService.PatientWithdrawAsync |
| GET `/api/ebookings` | EBookingsManage | EBookingsModule.Id | EBookingService.ListAsync |
| POST `/api/ebookings` | EBookingsManage | EBookingsModule.Id | EBookingService.SubmitAsync |
| GET `/api/ebookings/count` | EBookingsManage | EBookingsModule.Id | EBookingService.WaitingCountAsync |
| GET `/api/ebookings/example.json` | EBookingsManage | EBookingsModule.Id | EBookingsEndpoints.cs |
| POST `/api/ebookings/import` | EBookingsManage | EBookingsModule.Id | EBookingImporter.ImportAsync |
| GET `/api/ebookings/options` | EBookingsManage | EBookingsModule.Id | EBookingService.SettingsAsync |
| GET `/api/ebookings/rooms` | EBookingsSend | EBookingsModule.Id | EBookingService.ListAsync |
| POST `/api/ebookings/rooms` | EBookingsSend | EBookingsModule.Id | EBookingService.SubmitAsync |
| GET `/api/ebookings/rooms/options` | EBookingsSend | EBookingsModule.Id | EBookingService.SettingsAsync |
| GET `/api/ebookings/rooms/{id:guid}` | EBookingsSend | EBookingsModule.Id | EBookingsEndpoints.cs |
| POST `/api/ebookings/rooms/{id:guid}/files` | EBookingsSend | EBookingsModule.Id | EBookingService.AddFileAsync |
| GET `/api/ebookings/rooms/{id:guid}/files/{fileId:guid}` | EBookingsSend | EBookingsModule.Id | EBookingService.OpenFileAsync |
| POST `/api/ebookings/rooms/{id:guid}/messages` | EBookingsSend | EBookingsModule.Id | EBookingService.AddMessageAsync |
| POST `/api/ebookings/rooms/{id:guid}/withdraw` | EBookingsSend | EBookingsModule.Id | EBookingService.WithdrawAsync |
| GET `/api/ebookings/settings` | EBookingsManage | EBookingsModule.Id | EBookingService.SettingsAsync |
| PUT `/api/ebookings/settings` | EBookingsManage | EBookingsModule.Id | EBookingService.UpdateSettingsAsync |
| GET `/api/ebookings/{id:guid}` | EBookingsManage | EBookingsModule.Id | EBookingsEndpoints.cs |
| POST `/api/ebookings/{id:guid}/accept` | EBookingsManage | EBookingsModule.Id | EBookingService.AcceptAsync |
| POST `/api/ebookings/{id:guid}/decline` | EBookingsManage | EBookingsModule.Id | EBookingService.DeclineAsync |
| POST `/api/ebookings/{id:guid}/files` | EBookingsManage | EBookingsModule.Id | EBookingService.AddFileAsync |
| GET `/api/ebookings/{id:guid}/files/{fileId:guid}` | EBookingsManage | EBookingsModule.Id | EBookingService.OpenFileAsync |
| POST `/api/ebookings/{id:guid}/match` | EBookingsManage | EBookingsModule.Id | EBookingService.MatchPatientAsync |
| POST `/api/ebookings/{id:guid}/messages` | EBookingsManage | EBookingsModule.Id | EBookingService.AddMessageAsync |
| POST `/api/ebookings/{id:guid}/register` | EBookingsManage | EBookingsModule.Id | EBookingService.RegisterPatientAsync |
| POST `/api/ed/arrive` | AnyOf(EdArrive, EdWrite) | EdModule.Id | EdService.ArriveAsync |
| GET `/api/ed/board` | EdAny | EdModule.Id | EdService.BoardAsync, HospitalService.AllowedSitesAsync |
| GET `/api/ed/meta` | EdAny | EdModule.Id | EdService.SettingsAsync |
| GET `/api/ed/patient/{patientId:guid}` | EdAny | EdModule.Id | EdService.ForPatientAsync |
| GET `/api/ed/settings` | EdManage | EdModule.Id | EdService.SettingsAsync |
| PUT `/api/ed/settings` | EdManage | EdModule.Id | EdService.SaveSettingsAsync |
| GET `/api/ed/stats` | EdAny | EdModule.Id | EdService.StatsAsync |
| GET `/api/ed/{id:guid}` | EdAny | EdModule.Id | EdService.GetAsync, HospitalService.AllowedSitesAsync |
| POST `/api/ed/{id:guid}/admit` | EdWrite | EdModule.Id | EdService.DecideAdmitAsync, BrightPAS.Web.Integration.EdBedsLink.AfterEdDecisionAsync |
| POST `/api/ed/{id:guid}/assign` | EdWrite | EdModule.Id | EdService.AssignAsync |
| POST `/api/ed/{id:guid}/depart` | EdWrite | EdModule.Id | EdService.DepartAsync |
| POST `/api/ed/{id:guid}/seen` | EdWrite | EdModule.Id | EdService.SeenAsync |
| POST `/api/ed/{id:guid}/triage` | EdWrite | EdModule.Id | EdService.TriageAsync |
| GET `/api/eligibility/accounts` | EligAny | EligibilityModule.Id | EligibilityService.AccountsAsync |
| POST `/api/eligibility/accounts` | EligManage | EligibilityModule.Id | EligibilityService.OpenAccountAsync |
| POST `/api/eligibility/accounts/{id:guid}/step` | EligManage | EligibilityModule.Id | EligibilityService.StepAsync |
| POST `/api/eligibility/checks` | EligCheck | EligibilityModule.Id | EligibilityService.CheckAsync |
| GET `/api/eligibility/decide` | EligAny | EligibilityModule.Id | EquityEndpoints.cs |
| GET `/api/eligibility/expiring` | EligAny | EligibilityModule.Id | EligibilityService.ExpiringAsync |
| GET `/api/eligibility/patients/{id:guid}` | EligAny | EligibilityModule.Id | EligibilityService.CurrentAsync, EligibilityService.HistoryAsync, EligibilityService.AccountsAsync |
| GET `/api/empi/candidates` | EmpiAny | EmpiModule.Id | EmpiService.CandidatesAsync |
| POST `/api/empi/candidates/{id:guid}/decide` | linkers | EmpiModule.Id | EmpiService.DecideAsync |
| GET `/api/empi/identities` | EmpiAny | EmpiModule.Id | EmpiService.IdentitiesAsync |
| POST `/api/empi/identities` | linkers | EmpiModule.Id | EmpiService.ReceiveAsync |
| POST `/api/empi/identities/{id:guid}/link` | linkers | EmpiModule.Id | EmpiService.LinkAsync |
| POST `/api/empi/identities/{id:guid}/unlink` | linkers | EmpiModule.Id | EmpiService.UnlinkAsync |
| POST `/api/empi/import` | linkers | EmpiModule.Id | EmpiService.ImportAsync |
| GET `/api/empi/meta` | EmpiAny | EmpiModule.Id | EmpiService.SettingsAsync, EmpiService.SourcesAsync |
| POST `/api/empi/scan` | linkers | EmpiModule.Id | EmpiService.ScanAsync |
| PUT `/api/empi/settings` | EmpiManage | EmpiModule.Id | EmpiService.SaveSettingsAsync |
| GET `/api/empi/sources` | EmpiAny | EmpiModule.Id | EmpiService.SourcesAsync |
| POST `/api/empi/sources` | EmpiManage | EmpiModule.Id | EmpiService.SaveSourceAsync |
| GET `/api/empi/stats` | EmpiAny | EmpiModule.Id | EmpiService.StatsAsync |
| GET `/api/empi/xref` | EmpiAny | EmpiModule.Id | EmpiService.XrefAsync |
| POST `/api/emr/assessments/score` | EmrView | EmrModule.Id | EmrEndpoints.cs |
| PUT `/api/emr/blood/{id:guid}` | EmrWrite | EmrModule.Id | EmrService.UpdateBloodAsync |
| GET `/api/emr/bookings/{bookingId:guid}` | EmrView | EmrModule.Id | EmrEndpoints.cs |
| GET `/api/emr/controlled-drugs` | EmrWrite | EmrModule.Id | EmrService.ControlledDrugsAsync |
| POST `/api/emr/controlled-drugs` | EmrControlledDrugs | EmrModule.Id | EmrService.AddControlledDrugAsync |
| POST `/api/emr/controlled-drugs/register` | EmrControlledDrugs | EmrModule.Id | EmrService.RegisterAsync |
| GET `/api/emr/controlled-drugs/{id:guid}/register` | EmrControlledDrugs | EmrModule.Id | EmrService.RegisterEntriesAsync |
| POST `/api/emr/counts/{id:guid}/resolve` | EmrWrite | EmrModule.Id | EmrService.ResolveCountAsync |
| POST `/api/emr/episodes/{id:guid}/admit` | EmrWrite | EmrModule.Id | EmrService.AdmitAsync |
| POST `/api/emr/episodes/{id:guid}/assessments` | EmrWrite | EmrModule.Id | EmrService.AssessAsync |
| POST `/api/emr/episodes/{id:guid}/blood` | EmrWrite | EmrModule.Id | EmrService.AddBloodAsync |
| POST `/api/emr/episodes/{id:guid}/checks` | EmrWrite | EmrModule.Id | EmrService.CompleteCheckAsync |
| POST `/api/emr/episodes/{id:guid}/counts` | EmrWrite | EmrModule.Id | EmrService.CountAsync |
| POST `/api/emr/episodes/{id:guid}/discharge` | EmrWrite | EmrModule.Id | EmrService.DischargeAsync |
| POST `/api/emr/episodes/{id:guid}/fluids` | EmrWrite | EmrModule.Id | EmrService.FluidAsync |
| PUT `/api/emr/episodes/{id:guid}/intraop` | EmrWrite | EmrModule.Id | EmrService.SaveIntraopAsync |
| POST `/api/emr/episodes/{id:guid}/medications` | EmrWrite | EmrModule.Id | EmrService.GiveCheckedAsync |
| POST `/api/emr/episodes/{id:guid}/notes` | EmrWrite | EmrModule.Id | EmrService.NoteAsync |
| POST `/api/emr/episodes/{id:guid}/observations` | EmrWrite | EmrModule.Id | EmrService.ObserveAsync |
| POST `/api/emr/episodes/{id:guid}/specimens` | EmrWrite | EmrModule.Id | EmrService.AddSpecimenAsync |
| POST `/api/emr/episodes/{id:guid}/stage` | EmrWrite | EmrModule.Id | EmrService.SetStageAsync |
| PUT `/api/emr/notes/{id:guid}` | EmrWrite | EmrModule.Id | EmrService.UpdateDraftNoteAsync |
| POST `/api/emr/specimens/{id:guid}/step` | EmrWrite | EmrModule.Id | EmrService.SpecimenStepAsync |
| GET `/api/emr/today` | EmrView | EmrModule.Id | TheatreService.SessionsAsync |
| POST `/api/endoflife/deaths` | EolWrite | EndOfLifeModule.Id | EndOfLifeService.DeathAsync |
| GET `/api/endoflife/donations` | clinical | EndOfLifeModule.Id | EndOfLifeService.DonationsAsync |
| POST `/api/endoflife/donations` | EolWrite | EndOfLifeModule.Id | EndOfLifeService.DonationAsync |
| GET `/api/endoflife/mortuary` | EolAny | EndOfLifeModule.Id | EndOfLifeService.RegisterAsync |
| POST `/api/endoflife/mortuary/{id:guid}` | AnyOf(EolWrite, EolMortuary) | EndOfLifeModule.Id | EndOfLifeService.MortuaryAsync |
| GET `/api/endoflife/patients/{id:guid}` | clinical | EndOfLifeModule.Id | EndOfLifeService.SummaryAsync |
| POST `/api/endoflife/plans` | EolWrite | EndOfLifeModule.Id | EndOfLifeService.PlanAsync |
| POST `/api/endoflife/resus` | EolWrite | EndOfLifeModule.Id | EndOfLifeService.ResusAsync |
| POST `/api/endoflife/resus/{id:guid}/end` | EolWrite | EndOfLifeModule.Id | EndOfLifeService.EndResusAsync |
| GET `/api/endoflife/reviews` | clinical | EndOfLifeModule.Id | EndOfLifeService.ReviewsDueAsync |
| GET `/api/endoscopy/advice` | EndoView | EndoscopyModule.Id | EndoService.AdviceAsync |
| PUT `/api/endoscopy/advice` | EndoManage | EndoscopyModule.Id | EndoService.SaveAdviceAsync |
| GET `/api/endoscopy/bookings/{bookingId:guid}` | EndoView | EndoscopyModule.Id | EndoscopyEndpoints.cs |
| POST `/api/endoscopy/import` | EndoWrite | EndoscopyModule.Id | EndoscopyEndpoints.cs |
| DELETE `/api/endoscopy/items/{what}/{itemId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.RemoveAsync |
| GET `/api/endoscopy/kpis` | EndoView | EndoscopyModule.Id | EndoService.TargetsAsync, EndoService.KpisAsync |
| DELETE `/api/endoscopy/media/{mediaId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.MediaRowAsync, EndoService.DeleteMediaAsync |
| GET `/api/endoscopy/media/{mediaId:guid}` | EndoView | EndoscopyModule.Id | EndoService.MediaRowAsync, MediaStore.PathIfExistsAsync |
| PUT `/api/endoscopy/media/{mediaId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.UpdateMediaAsync |
| POST `/api/endoscopy/media/{mediaId:guid}/annotate` | EndoWrite | EndoscopyModule.Id | EndoService.AnnotateAsync |
| POST `/api/endoscopy/media/{mediaId:guid}/archive` | EndoWrite | EndoscopyModule.Id | EndoscopyEndpoints.cs |
| POST `/api/endoscopy/media/{mediaId:guid}/assign` | EndoWrite | EndoscopyModule.Id | EndoService.AssignAsync |
| GET `/api/endoscopy/media/{mediaId:guid}/original` | EndoView | EndoscopyModule.Id | EndoService.MediaRowAsync, MediaStore.OriginalPathAsync |
| GET `/api/endoscopy/nbsp` | EndoView | EndoscopyModule.Id | EndoService.NbspAsync |
| POST `/api/endoscopy/nbsp/extract` | EndoSign | EndoscopyModule.Id | BrightPAS.Web.Security.SecureExportService.ExportAsync |
| PUT `/api/endoscopy/polyps/{itemId:guid}/histology` | EndoWrite | EndoscopyModule.Id | EndoService.HistologyAsync |
| POST `/api/endoscopy/procedures/{id:guid}/amend` | EndoSign | EndoscopyModule.Id | EndoService.AmendAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/details` | EndoWrite | EndoscopyModule.Id | EndoscopyEndpoints.cs |
| POST `/api/endoscopy/procedures/{id:guid}/findings` | EndoWrite | EndoscopyModule.Id | EndoService.SaveFindingAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/findings/{itemId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.SaveFindingAsync |
| POST `/api/endoscopy/procedures/{id:guid}/pictures` | EndoWrite | EndoscopyModule.Id | EndoService.AddVideoFileAsync, EndoService.AddImageAsync |
| POST `/api/endoscopy/procedures/{id:guid}/polyps` | EndoWrite | EndoscopyModule.Id | EndoService.SavePolypAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/polyps/{itemId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.SavePolypAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/procedure` | EndoWrite | EndoscopyModule.Id | EndoService.UpdateProcedureAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/report` | EndoWrite | EndoscopyModule.Id | EndoService.UpdateReportAsync |
| POST `/api/endoscopy/procedures/{id:guid}/report-pdf` | EndoView | EndoscopyModule.Id | BrightPAS.Web.Security.SecureExportService.ExportPdfAsync |
| POST `/api/endoscopy/procedures/{id:guid}/save-to-record` | EndoSign | EndoscopyModule.Id | EndoscopyEndpoints.cs |
| POST `/api/endoscopy/procedures/{id:guid}/send-to-gp` | EndoSign | EndoscopyModule.Id | EndoscopyEndpoints.cs |
| POST `/api/endoscopy/procedures/{id:guid}/sign` | EndoSign | EndoscopyModule.Id | EndoService.SignAsync |
| POST `/api/endoscopy/procedures/{id:guid}/tattoos` | EndoWrite | EndoscopyModule.Id | EndoService.SaveTattooAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/tattoos/{itemId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.SaveTattooAsync |
| POST `/api/endoscopy/procedures/{id:guid}/therapy` | EndoWrite | EndoscopyModule.Id | EndoService.SaveInterventionAsync |
| PUT `/api/endoscopy/procedures/{id:guid}/therapy/{itemId:guid}` | EndoWrite | EndoscopyModule.Id | EndoService.SaveInterventionAsync |
| POST `/api/endoscopy/procedures/{id:guid}/videos` | EndoWrite | EndoscopyModule.Id | EndoService.StartVideoAsync |
| GET `/api/endoscopy/retention` | EndoManage | EndoscopyModule.Id | EndoscopyEndpoints.cs |
| PUT `/api/endoscopy/retention` | EndoManage | EndoscopyModule.Id | EndoscopyEndpoints.cs |
| GET `/api/endoscopy/settings` | EndoManage | EndoscopyModule.Id | MediaStore.CheckAsync |
| PUT `/api/endoscopy/settings` | EndoManage | EndoscopyModule.Id | SettingsService.SetAsync |
| PUT `/api/endoscopy/targets` | EndoManage | EndoscopyModule.Id | EndoService.SaveTargetsAsync |
| GET `/api/endoscopy/terminology` | EndoView | EndoscopyModule.Id | EndoscopyEndpoints.cs |
| GET `/api/endoscopy/today` | EndoView | EndoscopyModule.Id | TheatreService.SessionsAsync |
| GET `/api/endoscopy/unmatched` | EndoWrite | EndoscopyModule.Id | EndoService.UnmatchedAsync |
| POST `/api/endoscopy/videos/{mediaId:guid}/chunks/{seq:int}` | EndoWrite | EndoscopyModule.Id | EndoService.AppendVideoAsync |
| POST `/api/endoscopy/videos/{mediaId:guid}/finish` | EndoWrite | EndoscopyModule.Id | EndoService.FinishVideoAsync |
| GET `/api/equity/patients/{id:guid}` | EqAny | EquityModule.Id | EquityService.ForPatientAsync |
| PUT `/api/equity/patients/{id:guid}/iwi` | EqEdit | EquityModule.Id | EquityService.SetIwiAsync |
| POST `/api/equity/patients/{id:guid}/review` | EqEdit | EquityModule.Id | EquityService.ReviewEthnicityAsync |
| GET `/api/equity/quality` | EqReport | EquityModule.Id | EquityService.QualityAsync |
| GET `/api/equity/report` | EqReport | EquityModule.Id | EquityEndpoints.cs |
| POST `/api/equity/whanau` | EqEdit | EquityModule.Id | EquityService.AddWhanauAsync |
| POST `/api/equity/whanau/{id:guid}/remove` | EqEdit | EquityModule.Id | EquityService.RemoveWhanauAsync |
| GET `/api/erp/exports` | erpAny | ErpModule.Id | ErpService.ExportsAsync |
| POST `/api/erp/journal` | ErpExport | ErpModule.Id | ErpService.SettingsAsync, ErpService.RecordAsync, SecureExportService.ExportAsync |
| GET `/api/erp/settings` | erpAny | ErpModule.Id | ErpService.SettingsAsync |
| PUT `/api/erp/settings` | ErpManage | ErpModule.Id | ErpService.SaveSettingsAsync |
| POST `/api/erp/time` | ErpExport | ErpModule.Id | ErpService.SettingsAsync, ErpService.RecordAsync, SecureExportService.ExportAsync |
| GET `/api/esign/requests` | EsgAny | ESignModule.Id | ESignService.ListAsync |
| POST `/api/esign/requests` | EsgSend | ESignModule.Id | ESignService.CreateAsync |
| GET `/api/esign/requests/{id:guid}` | EsgAny | ESignModule.Id | ESignService.GetAsync, ESignService.SignersAsync |
| POST `/api/esign/requests/{id:guid}/cancel` | EsgAny | ESignModule.Id | ESignService.GetAsync, ESignService.CancelAsync |
| GET `/api/esign/requests/{id:guid}/document` | EsgAny | ESignModule.Id | ESignService.GetAsync, DocumentService.OpenAsync |
| POST `/api/esign/signers/{id:guid}/link` | EsgSend | ESignModule.Id | ESignService.NewLinkAsync |
| POST `/api/esign/signers/{id:guid}/sign` | EsgSend | ESignModule.Id | ESignService.SignAsync |
| GET `/api/estimates/` | EstimatesAny | EstimatesModule.Id | EstimateService.ListAsync |
| POST `/api/estimates/` | EstimatesBuild | EstimatesModule.Id | EstimateService.SaveAsync |
| POST `/api/estimates/admin/addons` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveAddOnAsync |
| DELETE `/api/estimates/admin/addons/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.DeleteAddOnAsync |
| PUT `/api/estimates/admin/addons/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveAddOnAsync |
| GET `/api/estimates/admin/catalogue` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SurgeonSpecialtiesAsync, EstimateCatalogue.FeesAsync, EstimateCatalogue.SpecialtiesAsync |
| POST `/api/estimates/admin/files/pricing` | EstimatesManage | EstimatesModule.Id | SecureExportService.ExportAsync |
| POST `/api/estimates/admin/files/stock` | EstimatesManage | EstimatesModule.Id | SecureExportService.ExportAsync |
| POST `/api/estimates/admin/import/pricing` | EstimatesManage | EstimatesModule.Id | EstimatesEndpoints.cs |
| POST `/api/estimates/admin/import/stock` | EstimatesManage | EstimatesModule.Id | EstimatesEndpoints.cs |
| POST `/api/estimates/admin/procedures` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveProcedureAsync |
| DELETE `/api/estimates/admin/procedures/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.DeleteProcedureAsync |
| GET `/api/estimates/admin/procedures/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.ProceduresAsync, EstimateCatalogue.FeesAsync, EstimateCatalogue.ConsumablesAsync |
| PUT `/api/estimates/admin/procedures/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveProcedureAsync |
| PUT `/api/estimates/admin/procedures/{id:guid}/consumables` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveConsumablesAsync |
| PUT `/api/estimates/admin/procedures/{id:guid}/fees` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveFeesAsync |
| GET `/api/estimates/admin/settings` | EstimatesManage | EstimatesModule.Id | EstimateService.SettingsAsync |
| PUT `/api/estimates/admin/settings` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveSettingsAsync |
| POST `/api/estimates/admin/specialties` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveSpecialtyAsync |
| DELETE `/api/estimates/admin/specialties/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.DeleteSpecialtyAsync |
| PUT `/api/estimates/admin/specialties/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveSpecialtyAsync |
| GET `/api/estimates/admin/stock` | EstimatesManage | EstimatesModule.Id | EstimateService.SettingsAsync, EstimateCatalogue.StockAsync |
| POST `/api/estimates/admin/surgeons` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveSurgeonAsync |
| DELETE `/api/estimates/admin/surgeons/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.DeleteSurgeonAsync |
| PUT `/api/estimates/admin/surgeons/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateCatalogue.SaveSurgeonAsync |
| POST `/api/estimates/archive/{archiveId:guid}` | EstimatesBuild | EstimatesModule.Id | EstimateService.ArchivedPdfAsync, SecureExportService.ExportAsync |
| GET `/api/estimates/followup` | EstimatesAny | EstimatesModule.Id | EstimateFollowUpService.ListAsync |
| GET `/api/estimates/followup/report` | EstimatesAny | EstimatesModule.Id | EstimateFollowUpService.ReportAsync |
| GET `/api/estimates/meta` | EstimatesAny | EstimatesModule.Id | EstimateService.SettingsAsync, EstimateCatalogue.SurgeonSpecialtiesAsync, EstimateCatalogue.SpecialtiesAsync |
| GET `/api/estimates/new` | EstimatesBuild | EstimatesModule.Id | EstimateService.FromPatientAsync |
| GET `/api/estimates/outbox` | EstimatesBuild | EstimatesModule.Id | EstimatesEndpoints.cs |
| POST `/api/estimates/outbox/{id:guid}/send-now` | EstimatesBuild | EstimatesModule.Id | EstimatesEndpoints.cs |
| POST `/api/estimates/outbox/{id:guid}/stop` | EstimatesBuild | EstimatesModule.Id | EstimatesEndpoints.cs |
| POST `/api/estimates/preview` | EstimatesBuild | EstimatesModule.Id | EstimateService.PreviewAsync |
| GET `/api/estimates/templates` | EstimatesAny | EstimatesModule.Id | EstimateService.TemplatesAsync |
| POST `/api/estimates/templates` | EstimatesManage | EstimatesModule.Id | EstimateService.SaveAsTemplateAsync |
| DELETE `/api/estimates/templates/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateService.DeleteTemplateAsync |
| PUT `/api/estimates/templates/{id:guid}` | EstimatesManage | EstimatesModule.Id | EstimateService.UpdateTemplateAsync |
| POST `/api/estimates/templates/{id:guid}/apply` | EstimatesBuild | EstimatesModule.Id | EstimateService.ApplyTemplateAsync |
| PUT `/api/estimates/templates/{id:guid}/from-estimate` | EstimatesManage | EstimatesModule.Id | EstimateService.SaveAsTemplateAsync |
| GET `/api/estimates/{id:guid}` | EstimatesAny | EstimatesModule.Id | EstimateService.GetAsync, EstimateService.ArchiveListAsync |
| PUT `/api/estimates/{id:guid}` | EstimatesBuild | EstimatesModule.Id | EstimateService.SaveAsync |
| POST `/api/estimates/{id:guid}/cancel` | EstimatesBuild | EstimatesModule.Id | EstimateService.CancelAsync |
| POST `/api/estimates/{id:guid}/duplicate` | EstimatesBuild | EstimatesModule.Id | EstimateService.DuplicateAsync |
| GET `/api/estimates/{id:guid}/email-check` | EstimatesBuild | EstimatesModule.Id | EstimateService.SettingsAsync, EstimateService.FindAsync |
| POST `/api/estimates/{id:guid}/email/draft` | EstimatesBuild | EstimatesModule.Id | EstimatesEndpoints.cs |
| POST `/api/estimates/{id:guid}/email/send` | EstimatesBuild | EstimatesModule.Id | EstimatesEndpoints.cs |
| POST `/api/estimates/{id:guid}/followup` | EstimatesBuild | EstimatesModule.Id | EstimateFollowUpService.SetAsync |
| GET `/api/estimates/{id:guid}/history` | EstimatesAny | EstimatesModule.Id | EstimateFollowUpService.HistoryAsync |
| POST `/api/estimates/{id:guid}/incisive` | EstimatesBuild | EstimatesModule.Id | EstimateService.SendToIncisiveAsync |
| POST `/api/estimates/{id:guid}/invoice` | EstimatesBuild | EstimatesModule.Id | EstimatesEndpoints.cs |
| POST `/api/estimates/{id:guid}/link-patient` | EstimatesBuild | EstimatesModule.Id | EstimateService.LinkPatientAsync |
| POST `/api/estimates/{id:guid}/pdf` | EstimatesBuild | EstimatesModule.Id | EstimateService.FindAsync, EstimateService.SettingsAsync, SecureExportService.ExportPdfAsync |
| GET `/api/exchange/inbox` | any | ExchangeModule.Id | ExchangeService.InboxAsync |
| POST `/api/exchange/inbox` | XchgReceive | ExchangeModule.Id | ExchangeService.ReceiveAsync |
| POST `/api/exchange/inbox/{id:guid}/review` | XchgReceive | ExchangeModule.Id | ExchangeService.ReviewAsync |
| GET `/api/exchange/patients/{id:guid}` | any | ExchangeModule.Id | ExchangeService.OptOutAsync, ExchangeService.SharesAsync |
| POST `/api/exchange/patients/{id:guid}/optout` | XchgShare | ExchangeModule.Id | ExchangeService.SetOptOutAsync |
| GET `/api/exchange/settings` | any | ExchangeModule.Id | ExchangeService.SettingsAsync |
| PUT `/api/exchange/settings` | XchgManage | ExchangeModule.Id | ExchangeService.SaveSettingsAsync |
| GET `/api/exchange/shares` | any | ExchangeModule.Id | ExchangeService.SharesAsync |
| POST `/api/exchange/shares` | XchgShare | ExchangeModule.Id | InteropEndpoints.cs |
| POST `/api/exchange/shares/{id:guid}/download` | XchgShare | ExchangeModule.Id | ExchangeService.ShareAsync, SecureExportService.ExportAsync |
| POST `/api/exchange/shares/{id:guid}/send` | XchgShare | ExchangeModule.Id | InteropEndpoints.cs |
| POST `/api/exchange/shares/{id:guid}/withdraw` | XchgShare | ExchangeModule.Id | ExchangeService.WithdrawAsync |
| GET `/api/export-policy` | signed in |  | SettingsService.SecurityAsync |
| GET `/api/flow/centre` | FlowAny | FlowModule.Id | HospitalService.AllowedSitesAsync |
| GET `/api/flow/history` | FlowAny | FlowModule.Id | FlowService.HistoryAsync |
| POST `/api/flow/level` | FlowManage | FlowModule.Id | FlowService.SetAsync |
| GET `/api/followup/contacts/{id:guid}` | FollowUpAny | FollowUpModule.Id | FollowUpService.GetAsync, FollowUpService.WorklistAsync, SsiService.ListAsync |
| POST `/api/followup/contacts/{id:guid}/assign` | FollowUpRecord | FollowUpModule.Id | FollowUpService.AssignAsync |
| POST `/api/followup/contacts/{id:guid}/cancel` | FollowUpRecord | FollowUpModule.Id | FollowUpService.CancelAsync |
| POST `/api/followup/contacts/{id:guid}/close-escalation` | FollowUpRecord | FollowUpModule.Id | FollowUpService.CloseEscalationAsync |
| POST `/api/followup/contacts/{id:guid}/incident` | FollowUpRecord | FollowUpModule.Id | FollowUpService.RaiseIncidentAsync |
| POST `/api/followup/contacts/{id:guid}/record` | FollowUpRecord | FollowUpModule.Id | FollowUpService.RecordAsync |
| POST `/api/followup/contacts/{id:guid}/reschedule` | FollowUpRecord | FollowUpModule.Id | FollowUpService.RescheduleAsync |
| POST `/api/followup/contacts/{id:guid}/send-link` | FollowUpRecord | FollowUpModule.Id | FollowUpService.SendLinkNowAsync |
| GET `/api/followup/meta` | FollowUpAny | FollowUpModule.Id | FollowUpEndpoints.cs |
| GET `/api/followup/plans` | FollowUpAny | FollowUpModule.Id | FollowUpService.PlansAsync |
| POST `/api/followup/plans` | FollowUpPlans | FollowUpModule.Id | FollowUpService.SavePlanAsync |
| POST `/api/followup/plans/examples` | FollowUpPlans | FollowUpModule.Id | FollowUpService.SeedExamplesAsync |
| PUT `/api/followup/plans/{id:guid}` | FollowUpPlans | FollowUpModule.Id | FollowUpService.SavePlanAsync |
| GET `/api/followup/report` | FollowUpReport | FollowUpModule.Id | FollowUpService.ReportAsync |
| GET `/api/followup/settings` | FollowUpAny | FollowUpModule.Id | FollowUpService.SettingsAsync |
| PUT `/api/followup/settings` | FollowUpPlans | FollowUpModule.Id | FollowUpService.SaveSettingsAsync |
| GET `/api/followup/ssi` | FollowUpAny | FollowUpModule.Id | SsiService.ListAsync |
| POST `/api/followup/ssi` | FollowUpRecord | FollowUpModule.Id | SsiService.OpenAsync |
| POST `/api/followup/ssi/export` | FollowUpReport | FollowUpModule.Id | SsiService.ExportCsvAsync, SecureExportService.ExportAsync |
| GET `/api/followup/ssi/{id:guid}` | FollowUpAny | FollowUpModule.Id | SsiService.GetAsync |
| POST `/api/followup/ssi/{id:guid}/confirm` | FollowUpSsi | FollowUpModule.Id | SsiService.ConfirmAsync |
| POST `/api/followup/ssi/{id:guid}/incident` | FollowUpSsi | FollowUpModule.Id | SsiService.RaiseIncidentAsync |
| GET `/api/followup/worklist` | FollowUpAny | FollowUpModule.Id | FollowUpService.WorklistAsync |
| GET `/api/forms/` | sendOrTriage | FormsModule.Id | FormService.ListAsync |
| POST `/api/forms/` | FormsSend | FormsModule.Id | FormService.CreateAsync |
| GET `/api/forms/definition` | sendOrTriage | FormsModule.Id | ModuleEndpoints.cs |
| GET `/api/forms/designer/entries` | any | FormsModule.Id | FormDesignerService.EntriesForAsync |
| POST `/api/forms/designer/entries` | FormsFill | FormsModule.Id | FormDesignerService.StartAsync |
| GET `/api/forms/designer/entries/{id:guid}` | any | FormsModule.Id | FormDesignerService.EntryAsync |
| PUT `/api/forms/designer/entries/{id:guid}` | FormsFill | FormsModule.Id | FormDesignerService.SaveEntryAsync |
| POST `/api/forms/designer/entries/{id:guid}/void` | FormsFill | FormsModule.Id | FormDesignerService.VoidEntryAsync |
| GET `/api/forms/designer/forms` | any | FormsModule.Id | FormDesignerService.DesignsAsync |
| POST `/api/forms/designer/forms` | FormsDesign | FormsModule.Id | FormDesignerService.CreateAsync |
| POST `/api/forms/designer/forms/{id:guid}/new-version` | FormsDesign | FormsModule.Id | FormDesignerService.NewVersionAsync |
| POST `/api/forms/designer/import` | FormsDesign | FormsModule.Id | FormDesignerService.CreateAsync |
| GET `/api/forms/designer/meta` | any | FormsModule.Id | FormDesignerEndpoints.cs |
| DELETE `/api/forms/designer/versions/{id:guid}` | FormsDesign | FormsModule.Id | FormDesignerService.DeleteDraftAsync |
| GET `/api/forms/designer/versions/{id:guid}` | any | FormsModule.Id | FormDesignerService.VersionAsync, FormDesignerService.DesignsAsync |
| PUT `/api/forms/designer/versions/{id:guid}` | FormsDesign | FormsModule.Id | FormDesignerService.SaveAsync |
| GET `/api/forms/designer/versions/{id:guid}/fhir` | any | FormsModule.Id | FormDesignerService.VersionAsync, FormDesignerService.DesignsAsync |
| POST `/api/forms/designer/versions/{id:guid}/publish` | AnyOf(FormsDesign, FormsApprove) | FormsModule.Id | FormDesignerService.PublishAsync |
| POST `/api/forms/designer/versions/{id:guid}/retire` | FormsDesign | FormsModule.Id | FormDesignerService.RetireAsync |
| POST `/api/forms/designer/versions/{id:guid}/test` | FormsDesign | FormsModule.Id | FormDesignerService.TestAsync |
| GET `/api/forms/{id:guid}` | FormsTriage | FormsModule.Id | FormService.GetAsync |
| POST `/api/forms/{id:guid}/triage` | FormsTriage | FormsModule.Id | FormService.TriageAsync |
| GET `/api/governance/catalogue` | any | GovernanceModule.Id | GovernanceService.CatalogueAsync |
| PUT `/api/governance/catalogue` | GovManage | GovernanceModule.Id | GovernanceService.SaveAsync |
| GET `/api/governance/requests` | any | GovernanceModule.Id | GovernanceService.RequestsAsync |
| POST `/api/governance/requests` | GovRequestAny | GovernanceModule.Id | GovernanceService.RequestAsync |
| POST `/api/governance/requests/{id:guid}/decide` | GovManage | GovernanceModule.Id | GovernanceService.DecideAsync |
| POST `/api/governance/requests/{id:guid}/withdraw` | GovRequestAny | GovernanceModule.Id | GovernanceService.WithdrawAsync |
| GET `/api/helpdesk/staff` | HdWork | HelpdeskModule.Id | AdoptionEndpoints.cs |
| GET `/api/helpdesk/summary` | HdWork | HelpdeskModule.Id | HelpdeskService.SummaryAsync |
| GET `/api/helpdesk/tickets` | hdAny | HelpdeskModule.Id | HelpdeskService.ListAsync |
| POST `/api/helpdesk/tickets` | hdAny | HelpdeskModule.Id | HelpdeskService.RaiseAsync |
| GET `/api/helpdesk/tickets/{id:guid}` | hdAny | HelpdeskModule.Id | HelpdeskService.GetAsync |
| PUT `/api/helpdesk/tickets/{id:guid}` | HdWork | HelpdeskModule.Id | HelpdeskService.UpdateAsync |
| POST `/api/helpdesk/tickets/{id:guid}/notes` | hdAny | HelpdeskModule.Id | HelpdeskService.GetAsync, HelpdeskService.NoteAsync |
| POST `/api/hooks/sms/{key}/inbound` | public | RemindersModule.Id | ReminderService.WebhookKeyMatchesAsync, ReminderService.SettingsAsync, ReminderService.HandleReplyAsync |
| POST `/api/hooks/sms/{key}/status` | public | RemindersModule.Id | ReminderService.WebhookKeyMatchesAsync, ReminderService.HandleDeliveryReceiptAsync |
| GET `/api/hospitals` | signed in |  | HospitalService.AllowedSitesAsync, HospitalService.SeparatedAsync, HospitalService.HomeSiteAsync |
| GET `/api/i18n/{language}` | public |  | TranslationService.ForLanguageAsync |
| GET `/api/icu/board` | any | IcuModule.Id | IcuService.BoardAsync |
| GET `/api/icu/meta` | any | IcuModule.Id | SpecialtiesEndpoints.cs |
| GET `/api/icu/patients/{id:guid}` | any | IcuModule.Id | IcuService.ForPatientAsync |
| POST `/api/icu/stays` | IcuWrite | IcuModule.Id | IcuService.AdmitAsync |
| POST `/api/icu/stays/{id:guid}/discharge` | IcuWrite | IcuModule.Id | IcuService.DischargeAsync |
| POST `/api/icu/stays/{id:guid}/fluids` | IcuWrite | IcuModule.Id | IcuService.FluidAsync |
| POST `/api/icu/stays/{id:guid}/scores` | IcuWrite | IcuModule.Id | IcuService.ScoreAsync |
| GET `/api/identity/hpi/facilities` | AnyOf(IdentityLookup, LettersTemplates) | ClaimsModule.Id | HealthIdentityService.FacilitiesAsync |
| POST `/api/identity/hpi/facilities/add` | LettersTemplates | ClaimsModule.Id | HealthIdentityService.AddPracticeAsync |
| GET `/api/identity/hpi/practitioners` | IdentityLookup | ClaimsModule.Id | HealthIdentityService.PractitionersAsync |
| GET `/api/identity/nhi/{patientId:guid}` | IdentityLookup | ClaimsModule.Id | HealthIdentityService.CompareAsync |
| POST `/api/identity/nhi/{patientId:guid}/accept` | PatientEdit | ClaimsModule.Id | HealthIdentityService.AcceptAsync |
| POST `/api/identity/practices/import` | LettersTemplates | ClaimsModule.Id | HealthIdentityService.ImportPracticesAsync |
| GET `/api/identity/settings` | ClaimsAdmin | ClaimsModule.Id | HealthIdentityService.SettingsAsync |
| PUT `/api/identity/settings` | ClaimsAdmin | ClaimsModule.Id | HealthIdentityService.SaveSettingsAsync |
| GET `/api/imaging/images/{id:guid}/render` | ImagingSee | ImagingModule.Id | ImagingService.RenderAsync |
| GET `/api/imaging/images/{id:guid}/window` | ImagingSee | ImagingModule.Id | ImagingService.RenderAsync |
| POST `/api/imaging/import` | ImagingImport | ImagingModule.Id | ImagingEndpoints.cs |
| GET `/api/imaging/meta` | ImagingAny | ImagingModule.Id | ImagingService.UnmatchedCountAsync |
| GET `/api/imaging/patients/{patientId:guid}/episodes` | ImagingSee | ImagingModule.Id | ImagingService.PatientEpisodesAsync |
| GET `/api/imaging/requests` | ImagingSee | ImagingModule.Id | ImagingService.RequestsAsync |
| POST `/api/imaging/requests` | ImagingImport | ImagingModule.Id | ImagingService.CreateRequestAsync |
| POST `/api/imaging/requests/{id:guid}/cancel` | ImagingImport | ImagingModule.Id | ImagingService.CancelRequestAsync |
| GET `/api/imaging/settings` | ImagingManage | ImagingModule.Id | ImagingService.SettingsAsync |
| PUT `/api/imaging/settings` | ImagingManage | ImagingModule.Id | ImagingService.SaveSettingsAsync |
| GET `/api/imaging/studies` | ImagingSee | ImagingModule.Id | ImagingService.StudiesAsync |
| DELETE `/api/imaging/studies/{id:guid}` | ImagingManage | ImagingModule.Id | ImagingService.DeleteAsync |
| GET `/api/imaging/studies/{id:guid}` | ImagingSee | ImagingModule.Id | ImagingService.StudyAsync |
| PUT `/api/imaging/studies/{id:guid}/episode` | ImagingImport | ImagingModule.Id | ImagingService.LinkEpisodeAsync |
| POST `/api/imaging/studies/{id:guid}/export` | ImagingSee | ImagingModule.Id | ImagingService.ExportFilesAsync, SecureExportService.ExportAsync |
| POST `/api/imaging/studies/{id:guid}/file` | ImagingImport | ImagingModule.Id | ImagingService.FileAsync |
| PUT `/api/imaging/studies/{id:guid}/report` | ImagingView | ImagingModule.Id | ImagingService.SaveReportAsync |
| GET `/api/imaging/worklist` | ImagingSee | ImagingModule.Id | ImagingService.WorklistAsync |
| POST `/api/imports/labs` | LabsMatch | LabsModule.Id | FileImportService.ImportAsync |
| POST `/api/imports/monitors` | DevicesUse | DevicesModule.Id | FileImportService.ImportAsync |
| POST `/api/imports/safersleep` | DevicesUse | DevicesModule.Id | FileImportService.ImportAsync |
| POST `/api/integration/in/{code}` | public | MessagingModule.Id | MessagingService.InterfaceByCodeAsync, MessagingService.SecretOf |
| GET `/api/journey/day` | TheatreView |  | JourneyService.DayAsync |
| GET `/api/journey/patients/{id:guid}` | PatientView |  | JourneyService.ForPatientAsync |
| GET `/api/journey/today` | PatientView |  | JourneyService.TodayAsync |
| POST `/api/kiosk/checkin` | KioskUse | KioskModule.Id | AppsEndpoints.cs |
| GET `/api/kiosk/interpreters` | KioskManage | KioskModule.Id | KioskService.InterpretersAsync |
| POST `/api/kiosk/interpreters` | KioskManage | KioskModule.Id | KioskService.InterpreterAsync |
| GET `/api/kiosk/places` | KioskManage | KioskModule.Id | KioskService.PlacesAsync |
| POST `/api/kiosk/places` | KioskManage | KioskModule.Id | KioskService.SavePlaceAsync |
| GET `/api/kiosk/today` | KioskManage | KioskModule.Id | KioskService.TodayAsync |
| POST `/api/labrequests/acks/run` | LreqRequest | LabRequestsModule.Id | LabRequestService.ReadAcksAsync |
| GET `/api/labrequests/copies` | LreqRelease | LabRequestsModule.Id | LabRequestService.CopiesAsync |
| POST `/api/labrequests/copies/run` | LreqRelease | LabRequestsModule.Id | LabRequestService.SendCopiesAsync |
| POST `/api/labrequests/copies/{id:guid}/printed` | LreqRelease | LabRequestsModule.Id | LabRequestService.MarkCopyPrintedAsync |
| GET `/api/labrequests/destinations` | LreqAny | LabRequestsModule.Id | LabRequestService.DestinationsAsync |
| POST `/api/labrequests/destinations` | LreqManage | LabRequestsModule.Id | LabRequestService.SaveDestinationAsync |
| GET `/api/labrequests/meta` | LreqAny | LabRequestsModule.Id | LabRequestService.SettingsAsync, LabRequestService.DestinationsAsync, LabRequestService.SheetsAsync |
| GET `/api/labrequests/patients/{patientId:guid}/results` | LreqRelease | LabRequestsModule.Id | LabRequestEndpoints.cs |
| GET `/api/labrequests/requests` | LreqAny | LabRequestsModule.Id | LabRequestService.ListAsync |
| POST `/api/labrequests/requests` | LreqRequest | LabRequestsModule.Id | LabRequestService.CreateAsync |
| GET `/api/labrequests/requests/{id:guid}` | LreqAny | LabRequestsModule.Id | LabRequestService.GetAsync |
| POST `/api/labrequests/requests/{id:guid}/cancel` | LreqRequest | LabRequestsModule.Id | LabRequestService.CancelAsync |
| POST `/api/labrequests/requests/{id:guid}/form` | LreqRequest | LabRequestsModule.Id | LabRequestService.GetAsync, LabRequestService.FindAsync, BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync |
| GET `/api/labrequests/requests/{id:guid}/hl7` | LreqRequest | LabRequestsModule.Id | LabRequestService.PreviewOrderAsync |
| POST `/api/labrequests/requests/{id:guid}/labels` | LreqRequest | LabRequestsModule.Id | LabRequestService.FindAsync, LabelService.PrinterAsync |
| POST `/api/labrequests/requests/{id:guid}/send` | LreqRequest | LabRequestsModule.Id | LabRequestService.SendAsync |
| POST `/api/labrequests/results/{reportId:guid}/release` | LreqRelease | LabRequestsModule.Id | LabRequestService.ReleaseAsync |
| POST `/api/labrequests/results/{reportId:guid}/unrelease` | LreqRelease | LabRequestsModule.Id | LabRequestService.UnreleaseAsync |
| GET `/api/labrequests/settings` | LreqAny | LabRequestsModule.Id | LabRequestService.SettingsAsync |
| PUT `/api/labrequests/settings` | LreqManage | LabRequestsModule.Id | LabRequestService.SaveSettingsAsync |
| GET `/api/labrequests/sheets` | LreqAny | LabRequestsModule.Id | LabRequestService.SheetsAsync |
| POST `/api/labrequests/sheets` | LreqManage | LabRequestsModule.Id | LabRequestService.SaveSheetAsync |
| POST `/api/labrequests/sheets/import` | LreqManage | LabRequestsModule.Id | LabRequestService.SaveSheetAsync |
| GET `/api/labrequests/standing` | LreqAny | LabRequestsModule.Id | LabRequestService.StandingAsync |
| POST `/api/labrequests/standing` | LreqRequest | LabRequestsModule.Id | LabRequestService.CreateStandingAsync |
| POST `/api/labrequests/standing/make` | LreqManage | LabRequestsModule.Id | LabRequestService.MakeDueAsync |
| POST `/api/labrequests/standing/{id:guid}/stop` | LreqRequest | LabRequestsModule.Id | LabRequestService.StopStandingAsync |
| GET `/api/labs/` | LabsView | LabsModule.Id | LabService.InboxAsync |
| GET `/api/labs/count` | LabsView | LabsModule.Id | LabService.UnacknowledgedCountAsync |
| POST `/api/labs/import` | IntegrationManage | LabsModule.Id | LabService.IngestAsync |
| GET `/api/labs/sample` | IntegrationManage | LabsModule.Id | ModuleEndpoints.cs |
| GET `/api/labs/unmatched` | LabsMatch | LabsModule.Id | LabService.InboxAsync |
| GET `/api/labs/{id:guid}` | LabsView | LabsModule.Id | LabService.GetAsync |
| POST `/api/labs/{id:guid}/acknowledge` | LabsAcknowledge | LabsModule.Id | LabService.AcknowledgeAsync |
| POST `/api/labs/{id:guid}/match` | LabsMatch | LabsModule.Id | LabService.MatchToPatientAsync |
| GET `/api/letters/` | LettersView | LettersModule.Id | LetterService.ListAsync |
| POST `/api/letters/` | LettersWrite | LettersModule.Id | LetterService.CreateDraftAsync |
| GET `/api/letters/admin/practices` | LettersTemplates | LettersModule.Id | LetterService.PracticesAsync |
| GET `/api/letters/admin/templates` | LettersTemplates | LettersModule.Id | LetterService.TemplatesAsync |
| GET `/api/letters/healthlink` | LettersTemplates | LettersModule.Id | LetterService.SettingsAsync |
| PUT `/api/letters/healthlink` | LettersTemplates | LettersModule.Id | HealthLinkService.UpdateSettingsAsync |
| GET `/api/letters/letterhead` | LettersView | LettersModule.Id | BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync |
| GET `/api/letters/practices` | LettersView | LettersModule.Id | LetterService.PracticesAsync |
| POST `/api/letters/practices` | LettersTemplates | LettersModule.Id | LetterService.SavePracticeAsync |
| GET `/api/letters/templates` | LettersView | LettersModule.Id | LetterService.TemplatesAsync |
| PUT `/api/letters/templates` | LettersTemplates | LettersModule.Id | LetterService.SaveTemplateAsync |
| GET `/api/letters/{id:guid}` | LettersView | LettersModule.Id | LetterService.GetAsync, LetterService.PracticesAsync |
| PUT `/api/letters/{id:guid}` | LettersWrite | LettersModule.Id | LetterService.UpdateDraftAsync |
| POST `/api/letters/{id:guid}/finalise` | LettersWrite | LettersModule.Id | LetterService.FinaliseAsync |
| POST `/api/letters/{id:guid}/pdf` | LettersView | LettersModule.Id | LetterService.GetAsync, BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync, BrightPAS.Web.Security.SecureExportService.ExportPdfAsync |
| POST `/api/letters/{id:guid}/printed` | LettersWrite | LettersModule.Id | LetterService.RecordPrintAsync |
| POST `/api/letters/{id:guid}/send` | LettersWrite | LettersModule.Id | HealthLinkService.SendAsync |
| POST `/api/letters/{id:guid}/void` | LettersWrite | LettersModule.Id | LetterService.VoidAsync |
| POST `/api/lis/import` | LisTest | LisModule.Id | LisService.ImportAsync |
| GET `/api/lis/meta` | LisAny | LisModule.Id | LisService.SettingsAsync, LisService.TestsAsync, LisService.PanelsAsync |
| GET `/api/lis/orders` | LisAny | LisModule.Id | LisService.ListAsync |
| POST `/api/lis/orders` | LisRequest | LisModule.Id | LisService.OrderAsync |
| GET `/api/lis/orders/{id:guid}` | LisAny | LisModule.Id | LisService.RowAsync |
| POST `/api/lis/orders/{id:guid}/amend` | LisAuthorise | LisModule.Id | LisService.AmendAsync, LisLabsLink.AfterAuthorisedAsync |
| POST `/api/lis/orders/{id:guid}/authorise` | LisAuthorise | LisModule.Id | LisService.AuthoriseAsync, LisLabsLink.AfterAuthorisedAsync |
| POST `/api/lis/orders/{id:guid}/cancel` | AnyOf(LisRequest, LisCollect, LisTest) | LisModule.Id | LisService.CancelAsync |
| POST `/api/lis/orders/{id:guid}/collect` | LisCollect | LisModule.Id | LisService.CollectAsync |
| POST `/api/lis/orders/{id:guid}/receive` | LisTest | LisModule.Id | LisService.ReceiveAsync |
| POST `/api/lis/orders/{id:guid}/reject` | LisTest | LisModule.Id | LisService.RejectAsync |
| POST `/api/lis/orders/{id:guid}/results` | AnyOf(LisTest, LisAuthorise) | LisModule.Id | LisService.EnterAsync |
| GET `/api/lis/panels` | LisAny | LisModule.Id | LisService.PanelsAsync |
| POST `/api/lis/panels` | LisManage | LisModule.Id | LisService.SavePanelAsync |
| GET `/api/lis/patient/{patientId:guid}` | LisAny | LisModule.Id | LisService.ForPatientAsync |
| GET `/api/lis/qc` | AnyOf(LisTest, LisAuthorise, LisManage) | LisModule.Id | LisService.QcAsync |
| POST `/api/lis/qc` | LisTest | LisModule.Id | LisService.RecordQcAsync |
| GET `/api/lis/settings` | LisManage | LisModule.Id | LisService.SettingsAsync |
| PUT `/api/lis/settings` | LisManage | LisModule.Id | LisService.SaveSettingsAsync |
| GET `/api/lis/stats` | LisAny | LisModule.Id | LisService.StatsAsync |
| GET `/api/lis/tests` | LisManage | LisModule.Id | LisService.TestsAsync |
| POST `/api/lis/tests` | LisManage | LisModule.Id | LisService.SaveTestAsync |
| PUT `/api/lis/tests/{id:guid}/delta` | LisManage | LisModule.Id | LisService.SetDeltaAsync |
| GET `/api/lis/tests/{id:guid}/ranges` | LisAny | LisModule.Id | LisService.RangesAsync |
| PUT `/api/lis/tests/{id:guid}/ranges` | LisManage | LisModule.Id | LisService.SaveRangesAsync |
| GET `/api/maternity/births` | any | MaternityModule.Id | MaternityService.BirthsAsync |
| GET `/api/maternity/caseload` | any | MaternityModule.Id | MaternityService.CaseloadAsync |
| GET `/api/maternity/meta` | any | MaternityModule.Id | SpecialtiesEndpoints.cs |
| GET `/api/maternity/patients/{id:guid}` | any | MaternityModule.Id | MaternityService.ForPatientAsync |
| POST `/api/maternity/pregnancies` | MatWrite | MaternityModule.Id | MaternityService.StartAsync |
| POST `/api/maternity/pregnancies/{id:guid}/births` | MatWrite | MaternityModule.Id | MaternityService.BirthAsync |
| POST `/api/maternity/pregnancies/{id:guid}/end` | MatWrite | MaternityModule.Id | MaternityService.EndAsync |
| POST `/api/maternity/pregnancies/{id:guid}/visits` | MatWrite | MaternityModule.Id | MaternityService.VisitAsync |
| POST `/api/mcp` | public | MessagingModule.Id | McpService.AuthenticateAsync, FlowService.FlowsAsync |
| GET `/api/me` | signed in |  | BrightPAS.Core.Setup.SettingsService.GetAsync, UiPreferencesService.ForAsync, BrightPAS.Web.Licensing.ModuleSetupService.SetUpModulesAsync |
| PUT `/api/me/preferences` | signed in |  | UiPreferencesService.SaveOwnAsync |
| GET `/api/medcerts/certificates` | McAny | MedCertsModule.Id | MedCertService.ListAsync |
| POST `/api/medcerts/certificates` | McIssue | MedCertsModule.Id | MedCertService.IssueAsync |
| POST `/api/medcerts/certificates/{id:guid}/pdf` | McAny | MedCertsModule.Id | MedCertService.GetAsync, BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync, SecureExportService.ExportPdfAsync |
| POST `/api/medcerts/certificates/{id:guid}/void` | McIssue | MedCertsModule.Id | MedCertService.VoidAsync |
| GET `/api/medicines/aliases` | MedicinesAny | MedicinesModule.Id | MedicineCatalogue.AliasesAsync |
| POST `/api/medicines/aliases` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.AddAliasAsync |
| DELETE `/api/medicines/aliases/{alias}` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.RemoveAliasAsync |
| GET `/api/medicines/allergens` | MedicinesAny | MedicinesModule.Id | MedicineSafetyService.AllergenOptionsAsync |
| GET `/api/medicines/barcode/{code}` | MedicinesAny | MedicinesModule.Id | MedicineCatalogue.ByBarcodeAsync |
| POST `/api/medicines/catalogue` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.SaveAsync |
| POST `/api/medicines/catalogue/starter` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.LoadStarterAsync |
| GET `/api/medicines/catalogue/{id:guid}` | MedicinesAny | MedicinesModule.Id | MedicineCatalogue.GetAsync, MedicineCatalogue.IngredientNamesAsync |
| PUT `/api/medicines/catalogue/{id:guid}` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.SaveAsync |
| POST `/api/medicines/check` | EmrWrite | MedicinesModule.Id | MedicineSafetyService.CheckAsync |
| GET `/api/medicines/episodes/{id:guid}/checks` | MedicinesAny | MedicinesModule.Id | MedicineSafetyService.ChecksAsync |
| POST `/api/medicines/import` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.ImportAsync |
| POST `/api/medicines/import/peek` | MedicinesCatalogue | MedicinesModule.Id | MedicinesEndpoints.cs |
| GET `/api/medicines/import/profiles` | MedicinesCatalogue | MedicinesModule.Id | MedicineCatalogue.ProfilesAsync |
| GET `/api/medicines/import/runs` | MedicinesAny | MedicinesModule.Id | MedicineCatalogue.RunsAsync |
| GET `/api/medicines/nzf` | MedicinesAny | MedicinesModule.Id | NzfService.SettingsAsync, NzfService.ReleasesAsync |
| POST `/api/medicines/nzf/import` | MedicinesCatalogue | MedicinesModule.Id | NzfService.ImportAsync |
| GET `/api/medicines/nzf/lookup` | MedicinesAny | MedicinesModule.Id | NzfService.ForIngredientAsync |
| GET `/api/medicines/nzf/monographs` | MedicinesAny | MedicinesModule.Id | NzfService.SearchAsync |
| GET `/api/medicines/nzf/monographs/{id:guid}` | MedicinesAny | MedicinesModule.Id | NzfService.MonographAsync |
| PUT `/api/medicines/nzf/settings` | MedicinesCatalogue | MedicinesModule.Id | NzfService.SaveSettingsAsync |
| GET `/api/medicines/patients/{id:guid}/allergies` | MedicinesAny | MedicinesModule.Id | MedicineSafetyService.LinksAsync |
| GET `/api/medicines/patients/{id:guid}/checks` | MedicinesAny | MedicinesModule.Id | MedicineSafetyService.ChecksAsync |
| DELETE `/api/medicines/patients/{pid:guid}/allergies/{alertId:guid}` | PatientAlertsManage | MedicinesModule.Id | MedicineSafetyService.UnlinkAsync |
| PUT `/api/medicines/patients/{pid:guid}/allergies/{alertId:guid}` | PatientAlertsManage | MedicinesModule.Id | MedicineSafetyService.LinkAsync |
| GET `/api/medicines/report` | MedicinesGovern | MedicinesModule.Id | MedicineSafetyService.SummaryAsync, MedicineSafetyService.ChecksAsync |
| GET `/api/medicines/rules` | MedicinesAny | MedicinesModule.Id | MedicineRulesService.ListAsync |
| POST `/api/medicines/rules/example` | MedicinesRules | MedicinesModule.Id | MedicineRulesService.SeedExampleAsync |
| DELETE `/api/medicines/rules/{id:guid}` | MedicinesRules | MedicinesModule.Id | MedicineRulesService.DeleteDraftAsync |
| GET `/api/medicines/rules/{id:guid}` | MedicinesAny | MedicinesModule.Id | MedicineRulesService.GetAsync |
| PUT `/api/medicines/rules/{id:guid}` | MedicinesRules | MedicinesModule.Id | MedicineRulesService.SaveDraftAsync |
| POST `/api/medicines/rules/{id:guid}/approve` | MedicinesApprove | MedicinesModule.Id | MedicineRulesService.ApproveAsync |
| POST `/api/medicines/rules/{id:guid}/copy` | MedicinesRules | MedicinesModule.Id | MedicineRulesService.CopyAsync |
| POST `/api/medicines/rules/{id:guid}/suggest-nzf` | MedicinesRules | MedicinesModule.Id | MedicineRulesService.GetAsync, NzfService.SuggestAsync |
| GET `/api/medicines/search` | MedicinesAny | MedicinesModule.Id | MedicineCatalogue.SearchAsync |
| GET `/api/medicines/settings` | MedicinesAny | MedicinesModule.Id | MedicineSafetyService.SettingsAsync, MedicineRulesService.ApprovedAsync |
| PUT `/api/medicines/settings` | MedicinesApprove | MedicinesModule.Id | MedicineSafetyService.SaveSettingsAsync |
| POST `/api/medrec/homemeds` | MrecWrite | MedRecModule.Id | MedRecService.SaveHomeMedAsync |
| POST `/api/medrec/import` | MrecManage | MedRecModule.Id | MedRecService.ImportAsync |
| GET `/api/medrec/patients/{id:guid}` | MrecAny | MedRecModule.Id | MedRecService.ViewAsync |
| GET `/api/medrec/patients/{id:guid}/discharge-list` | MrecAny | MedRecModule.Id | MedRecService.DischargeListAsync |
| POST `/api/medrec/reconcile` | MrecWrite | MedRecModule.Id | MedRecService.CompleteAsync |
| GET `/api/medrec/report` | MrecManage | MedRecModule.Id | MedRecService.ReportAsync |
| GET `/api/medrec/sources` | MrecAny | MedRecModule.Id | SafetyEndpoints.cs |
| GET `/api/medscores/meta` | MedAny | GeneralMedicineModule.Id | MedicineEndpoints.cs |
| GET `/api/medscores/patients/{id:guid}` | MedAny | GeneralMedicineModule.Id | MedicineScoreService.ForPatientAsync |
| POST `/api/medscores/scores` | MedScore | GeneralMedicineModule.Id | MedicineScoreService.ScoreAsync |
| GET `/api/mentalhealth/caseload` | any | MentalHealthModule.Id | MentalHealthService.CaseloadAsync |
| POST `/api/mentalhealth/episodes` | MhWrite | MentalHealthModule.Id | MentalHealthService.OpenAsync |
| PUT `/api/mentalhealth/episodes/{id:guid}` | MhWrite | MentalHealthModule.Id | MentalHealthService.UpdateAsync |
| POST `/api/mentalhealth/episodes/{id:guid}/close` | MhWrite | MentalHealthModule.Id | MentalHealthService.CloseAsync |
| POST `/api/mentalhealth/episodes/{id:guid}/honos` | MhWrite | MentalHealthModule.Id | MentalHealthService.HonosAsync |
| POST `/api/mentalhealth/episodes/{id:guid}/leave` | MhWrite | MentalHealthModule.Id | MentalHealthService.LeaveAsync |
| POST `/api/mentalhealth/episodes/{id:guid}/risk` | MhWrite | MentalHealthModule.Id | MentalHealthService.RiskAsync |
| POST `/api/mentalhealth/leave/{id:guid}/return` | MhWrite | MentalHealthModule.Id | MentalHealthService.ReturnAsync |
| GET `/api/mentalhealth/meta` | any | MentalHealthModule.Id | SpecialtiesEndpoints.cs |
| GET `/api/mentalhealth/patients/{id:guid}` | any | MentalHealthModule.Id | MentalHealthService.ForPatientAsync |
| GET `/api/messaging/ai` | IntegrationManage | MessagingModule.Id | AiAssistService.SettingsAsync |
| PUT `/api/messaging/ai` | IntegrationManage | MessagingModule.Id | AiAssistService.SaveAsync |
| GET `/api/messaging/alerts` | View | MessagingModule.Id | MessagingService.AlertsAsync |
| POST `/api/messaging/alerts/{id:guid}/clear` | Manage | MessagingModule.Id | MessagingService.ClearAlertAsync |
| GET `/api/messaging/batch/` | IntegrationManage | MessagingModule.Id | BatchJobEndpoints.cs |
| POST `/api/messaging/batch/` | IntegrationManage | MessagingModule.Id | BatchJobService.SaveAsync |
| POST `/api/messaging/batch/{id:guid}/run` | IntegrationManage | MessagingModule.Id | BatchJobService.RunAsync |
| GET `/api/messaging/batch/{id:guid}/runs` | IntegrationManage | MessagingModule.Id | BatchJobEndpoints.cs |
| GET `/api/messaging/catalogue` | View | MessagingModule.Id | MessagingEndpoints.cs |
| GET `/api/messaging/dashboard` | View | MessagingModule.Id | MessagingService.InterfacesAsync, MessagingService.AlertsAsync, MessagingService.SearchAsync |
| POST `/api/messaging/dicom/convert` | View | MessagingModule.Id | MessagingEndpoints.cs |
| GET `/api/messaging/flows` | View | MessagingModule.Id | FlowService.FlowsAsync |
| POST `/api/messaging/flows` | Manage | MessagingModule.Id | FlowService.SaveAsync |
| POST `/api/messaging/flows/check` | View | MessagingModule.Id | FlowService.CheckAsync |
| POST `/api/messaging/flows/test` | View | MessagingModule.Id | FlowService.TestAsync |
| GET `/api/messaging/flows/{id:guid}` | View | MessagingModule.Id | FlowService.FlowAsync |
| POST `/api/messaging/flows/{id:guid}/delete` | Manage | MessagingModule.Id | FlowService.DeleteAsync |
| GET `/api/messaging/interfaces` | View | MessagingModule.Id | MessagingService.InterfacesAsync |
| POST `/api/messaging/interfaces` | Manage | MessagingModule.Id | MessagingService.SaveInterfaceAsync |
| POST `/api/messaging/interfaces/generate-key` | Manage | MessagingModule.Id | MessagingEndpoints.cs |
| POST `/api/messaging/interfaces/{id:guid}/import` | IntegrationManage | MessagingModule.Id | MessagingService.InterfaceAsync, FileImportService.ImportToInterfaceAsync |
| POST `/api/messaging/interfaces/{id:guid}/inject` | Manage | MessagingModule.Id | MessagingService.InterfaceAsync |
| POST `/api/messaging/interfaces/{id:guid}/test` | Manage | MessagingModule.Id | MessagingService.InterfaceAsync |
| GET `/api/messaging/mappings` | View | MessagingModule.Id | MappingService.MappingsAsync |
| POST `/api/messaging/mappings` | Manage | MessagingModule.Id | MappingService.CreateMappingAsync |
| GET `/api/messaging/mappings/{id:guid}` | View | MessagingModule.Id | MappingService.MappingAsync |
| POST `/api/messaging/mappings/{id:guid}/new-draft` | Manage | MessagingModule.Id | MappingService.NewDraftAsync |
| GET `/api/messaging/mcp-clients` | IntegrationManage | MessagingModule.Id | McpService.ClientsAsync |
| POST `/api/messaging/mcp-clients` | IntegrationManage | MessagingModule.Id | McpService.CreateAsync |
| POST `/api/messaging/mcp-clients/{id:guid}/revoke` | IntegrationManage | MessagingModule.Id | McpService.RevokeAsync |
| GET `/api/messaging/messages` | View | MessagingModule.Id | MessagingService.SearchAsync |
| GET `/api/messaging/messages/{id:guid}` | View | MessagingModule.Id | MessagingService.GetAsync |
| POST `/api/messaging/messages/{id:guid}/ai` | IntegrationManage | MessagingModule.Id | AiAssistService.ConnectionAsync, AiAssistService.PayloadAsync, AiAssistService.LogAsync |
| GET `/api/messaging/messages/{id:guid}/ai-preview` | IntegrationManage | MessagingModule.Id | AiAssistService.PayloadAsync, AiAssistService.SettingsAsync |
| GET `/api/messaging/messages/{id:guid}/explain` | MessagingView | MessagingModule.Id | MessagingService.RowAsync, MessagingService.InterfaceAsync |
| POST `/api/messaging/messages/{id:guid}/replay` | Manage | MessagingModule.Id | MessagingService.ReplayAsync, MessagingService.InterfaceAsync, MessagingService.ContentOf |
| POST `/api/messaging/parse` | View | MessagingModule.Id | MessagingEndpoints.cs |
| POST `/api/messaging/preview` | View | MessagingModule.Id | MappingService.PreviewAsync |
| GET `/api/messaging/samples/{format}` | View | MessagingModule.Id | MessagingEndpoints.cs |
| GET `/api/messaging/settings` | Manage | MessagingModule.Id | MessagingService.SettingsAsync |
| PUT `/api/messaging/settings` | Manage | MessagingModule.Id | MessagingService.SaveSettingsAsync |
| GET `/api/messaging/tables` | View | MessagingModule.Id | MappingService.TablesAsync |
| POST `/api/messaging/tables` | Manage | MessagingModule.Id | MappingService.SaveTableAsync |
| POST `/api/messaging/tables/parse-csv` | Manage | MessagingModule.Id | MessagingEndpoints.cs |
| GET `/api/messaging/tables/{id:guid}` | View | MessagingModule.Id | MappingService.TableAsync |
| GET `/api/messaging/tables/{id:guid}/csv` | View | MessagingModule.Id | MappingService.TableAsync |
| POST `/api/messaging/tables/{id:guid}/delete` | Manage | MessagingModule.Id | MappingService.DeleteTableAsync |
| GET `/api/messaging/tasks` | TasksWork | MessagingModule.Id | WorkflowService.ListAsync |
| POST `/api/messaging/tasks` | TasksWork | MessagingModule.Id | UserAdminService.RolesAsync, WorkflowService.CreateAsync |
| GET `/api/messaging/tasks/counts` | TasksWork | MessagingModule.Id | WorkflowService.CountsAsync |
| GET `/api/messaging/tasks/roles` | TasksWork | MessagingModule.Id | UserAdminService.RolesAsync |
| POST `/api/messaging/tasks/{id:guid}/cancel` | TasksWork | MessagingModule.Id | WorkflowService.FinishAsync |
| POST `/api/messaging/tasks/{id:guid}/done` | TasksWork | MessagingModule.Id | WorkflowService.FinishAsync |
| POST `/api/messaging/tasks/{id:guid}/release` | TasksWork | MessagingModule.Id | WorkflowService.TakeAsync |
| POST `/api/messaging/tasks/{id:guid}/take` | TasksWork | MessagingModule.Id | WorkflowService.TakeAsync |
| POST `/api/messaging/versions/{id:guid}/approve` | Manage | MessagingModule.Id | MappingService.ApproveAsync, MessagingService.SettingsAsync |
| POST `/api/messaging/versions/{id:guid}/draft` | Manage | MessagingModule.Id | MappingService.SaveDraftAsync |
| POST `/api/messaging/versions/{id:guid}/reject` | Manage | MessagingModule.Id | MappingService.RejectAsync |
| POST `/api/messaging/versions/{id:guid}/rollback` | Manage | MessagingModule.Id | MappingService.RollbackAsync |
| POST `/api/messaging/versions/{id:guid}/submit` | Manage | MessagingModule.Id | MappingService.SubmitAsync |
| GET `/api/migration/batches` | MigRun | MigrationModule.Id | MigrationService.BatchesAsync |
| POST `/api/migration/batches/{id:guid}/import` | MigRun | MigrationModule.Id | MigrationService.ImportAsync |
| POST `/api/migration/batches/{id:guid}/undo` | MigRun | MigrationModule.Id | MigrationService.UndoAsync |
| POST `/api/migration/check` | MigRun | MigrationModule.Id | MigrationService.CheckAsync |
| GET `/api/migration/template` | MigRun | MigrationModule.Id | AdoptionEndpoints.cs |
| POST `/api/my/{token}/book` | public | PortalModule.Id | PortalEndpoints.cs |
| POST `/api/my/{token}/certificates/{id:guid}` | public | PortalModule.Id | EngagementEndpoints.cs |
| POST `/api/my/{token}/chat` | public | PortalModule.Id | EngagementEndpoints.cs |
| POST `/api/my/{token}/documents` | public | PortalModule.Id | PortalService.TryCountUploadAsync, DocumentService.AddAsync |
| POST `/api/my/{token}/estimates/{id:guid}/accept` | public | PortalModule.Id | PortalService.AddRequestAsync |
| POST `/api/my/{token}/open` | public | PortalModule.Id | BrightPAS.Core.Organisation.OrganisationService.ClinicianNamesAsync, BrightPAS.Core.Organisation.OrganisationService.LocationNamesAsync, PortalService.PatientRequestsAsync |
| POST `/api/my/{token}/questionnaire` | public | PortalModule.Id | PortalEndpoints.cs |
| POST `/api/my/{token}/requests` | public | PortalModule.Id | PortalService.AddRequestAsync |
| POST `/api/my/{token}/sign/{signerId:guid}` | public | PortalModule.Id | EngagementEndpoints.cs |
| POST `/api/my/{token}/sign/{signerId:guid}/document` | public | PortalModule.Id | EngagementEndpoints.cs |
| POST `/api/my/{token}/slots` | public | PortalModule.Id | PortalEndpoints.cs |
| GET `/api/nursecall/alerts` | any | NurseCallModule.Id | NurseCallService.AlertsAsync |
| POST `/api/nursecall/calls` | NcAnswer | NurseCallModule.Id | NurseCallService.RaiseAsync |
| POST `/api/nursecall/calls/{id:guid}/answer` | NcAnswer | NurseCallModule.Id | NurseCallService.AnswerAsync |
| POST `/api/nursecall/import` | AnyOf(NcFeed, NcManage) | NurseCallModule.Id | NurseCallService.ImportAsync |
| GET `/api/nursecall/open` | any | NurseCallModule.Id | NurseCallService.OpenAsync |
| GET `/api/nursecall/patients/{id:guid}/readings` | any | NurseCallModule.Id | NurseCallService.ReadingsAsync |
| POST `/api/nursecall/readings` | NcAnswer | NurseCallModule.Id | NurseCallService.ReadingAsync |
| GET `/api/nursecall/stats` | any | NurseCallModule.Id | NurseCallService.StatsAsync |
| GET `/api/nursecall/tags` | any | NurseCallModule.Id | NurseCallService.TagsAsync |
| POST `/api/nursecall/tags` | NcManage | NurseCallModule.Id | NurseCallService.SaveTagAsync |
| GET `/api/nursing/bookings/{bookingId:guid}/pathways` | NursingAny | NursingModule.Id | PathwayService.ForBookingAsync |
| GET `/api/nursing/capacity` | NursingAny | NursingModule.Id | WardService.CapacityAsync |
| GET `/api/nursing/care/contacts` | NursingCareAny | NursingModule.Id | CareTeamService.ContactsAsync |
| POST `/api/nursing/care/contacts` | NursingCareTeam | NursingModule.Id | CareTeamService.RecordAsync |
| POST `/api/nursing/care/referrals` | NursingCareTeam | NursingModule.Id | CareTeamService.ReferAsync |
| POST `/api/nursing/care/referrals/{id:guid}/close` | NursingCareTeam | NursingModule.Id | CareTeamService.CloseAsync |
| POST `/api/nursing/care/referrals/{id:guid}/take` | NursingCareTeam | NursingModule.Id | CareTeamService.TakeAsync |
| GET `/api/nursing/care/services` | NursingCareAny | NursingModule.Id | CareTeamService.ServicesAsync |
| POST `/api/nursing/care/services` | NursingManage | NursingModule.Id | CareTeamService.SaveServiceAsync |
| GET `/api/nursing/care/worklist` | NursingCareAny | NursingModule.Id | CareTeamService.WorklistAsync |
| GET `/api/nursing/care/workload` | NursingCareAny | NursingModule.Id | CareTeamService.WorkloadAsync |
| GET `/api/nursing/day` | NursingWorkforce | NursingModule.Id | StaffingService.DayAsync |
| PUT `/api/nursing/diet` | NursingWrite | NursingModule.Id | WardService.SaveDietAsync |
| POST `/api/nursing/diet/{bookingId:guid}/served` | NursingWrite | NursingModule.Id | WardService.ServedAsync |
| PUT `/api/nursing/discharge` | NursingWrite | NursingModule.Id | WardService.SaveDischargeAsync |
| GET `/api/nursing/handover` | NursingAny | NursingModule.Id | WardService.SheetAsync |
| POST `/api/nursing/handover` | NursingWrite | NursingModule.Id | WardService.AddHandoverAsync |
| POST `/api/nursing/handover/{id:guid}/acknowledge` | NursingWrite | NursingModule.Id | WardService.AcknowledgeAsync |
| POST `/api/nursing/handover/{id:guid}/end` | NursingWrite | NursingModule.Id | WardService.EndOngoingAsync |
| GET `/api/nursing/hr/hours` | NursingStaffAny | NursingModule.Id | StaffRecordsService.HoursAsync |
| GET `/api/nursing/hr/sick` | NursingStaffAny | NursingModule.Id | StaffRecordsService.SickLeaveAsync |
| GET `/api/nursing/kitchen` | NursingAny | NursingModule.Id | WardService.KitchenAsync |
| GET `/api/nursing/loan-items` | NursingAny | NursingModule.Id | LoanService.ItemsAsync |
| POST `/api/nursing/loan-items` | NursingWrite | NursingModule.Id | LoanService.SaveItemAsync |
| POST `/api/nursing/loan-items/{id:guid}/restore` | NursingManage | NursingModule.Id | LoanService.RestoreAsync |
| POST `/api/nursing/loan-items/{id:guid}/withdraw` | NursingWrite | NursingModule.Id | LoanService.WithdrawAsync |
| GET `/api/nursing/loans` | NursingAny | NursingModule.Id | LoanService.LoansAsync |
| POST `/api/nursing/loans` | NursingWrite | NursingModule.Id | LoanService.LendAsync |
| POST `/api/nursing/loans/{id:guid}/return` | NursingWrite | NursingModule.Id | LoanService.ReturnAsync |
| GET `/api/nursing/meta` | NursingAnyUse | NursingModule.Id | StaffingService.SettingsAsync, StaffingService.SitesAsync |
| GET `/api/nursing/pathway-suggest` | NursingAny | NursingModule.Id | PathwayService.SuggestAsync |
| GET `/api/nursing/pathway-templates` | NursingAny | NursingModule.Id | PathwayService.TemplatesAsync |
| POST `/api/nursing/pathway-templates` | NursingManage | NursingModule.Id | PathwayService.CreateTemplateAsync |
| GET `/api/nursing/pathway-templates/{id:guid}` | NursingAny | NursingModule.Id | PathwayService.TemplateAsync |
| PUT `/api/nursing/pathway-templates/{id:guid}` | NursingManage | NursingModule.Id | PathwayService.UpdateDraftAsync |
| POST `/api/nursing/pathway-templates/{id:guid}/approve` | NursingManage | NursingModule.Id | PathwayService.ApproveAsync |
| POST `/api/nursing/pathway-templates/{id:guid}/new-version` | NursingManage | NursingModule.Id | PathwayService.NewVersionAsync |
| POST `/api/nursing/pathway-templates/{id:guid}/retire` | NursingManage | NursingModule.Id | PathwayService.RetireAsync |
| GET `/api/nursing/pathway-variance` | NursingAny | NursingModule.Id | PathwayService.VarianceAsync |
| POST `/api/nursing/pathways` | NursingWrite | NursingModule.Id | PathwayService.StartAsync |
| GET `/api/nursing/pathways/{id:guid}` | NursingAny | NursingModule.Id | PathwayService.PathwayAsync |
| POST `/api/nursing/pathways/{id:guid}/end` | NursingWrite | NursingModule.Id | PathwayService.EndAsync |
| POST `/api/nursing/pathways/{id:guid}/mark` | NursingWrite | NursingModule.Id | PathwayService.MarkAsync |
| GET `/api/nursing/pathways/{id:guid}/patient-copy` | NursingAny | NursingModule.Id | PathwayService.PatientCopyAsync |
| GET `/api/nursing/patients/{patientId:guid}/care` | NursingCareAny | NursingModule.Id | CareTeamService.PatientAsync |
| GET `/api/nursing/patients/{patientId:guid}/handover` | NursingAny | NursingModule.Id | WardService.PatientHandoverAsync |
| GET `/api/nursing/settings` | NursingManage | NursingModule.Id | StaffingService.SettingsAsync |
| PUT `/api/nursing/settings` | NursingManage | NursingModule.Id | StaffingService.SaveSettingsAsync |
| GET `/api/nursing/skills` | NursingWorkforce | NursingModule.Id | StaffRecordsService.SkillOnShiftAsync |
| GET `/api/nursing/staff` | NursingStaffAny | NursingModule.Id | StaffRecordsService.StaffAsync |
| GET `/api/nursing/staff-due` | NursingStaffAny | NursingModule.Id | StaffRecordsService.DueAsync |
| GET `/api/nursing/staff-health` | NursingStaffHealth | NursingModule.Id | StaffRecordsService.HealthAsync |
| POST `/api/nursing/staff-health` | NursingStaffHealth | NursingModule.Id | StaffRecordsService.AddHealthAsync |
| POST `/api/nursing/staff-health/{id:guid}/close` | NursingStaffHealth | NursingModule.Id | StaffRecordsService.CloseHealthAsync |
| GET `/api/nursing/staff-items` | NursingStaffAny | NursingModule.Id | StaffRecordsService.ItemsAsync |
| POST `/api/nursing/staff-items` | NursingStaffAny | NursingModule.Id | StaffRecordsService.AddItemAsync |
| DELETE `/api/nursing/staff-items/{id:guid}` | NursingStaffAny | NursingModule.Id | StaffRecordsService.RemoveItemAsync |
| GET `/api/nursing/staff-types` | NursingStaffAny | NursingModule.Id | StaffRecordsService.TypesAsync |
| POST `/api/nursing/staff-types` | NursingStaffAny | NursingModule.Id | StaffRecordsService.SaveTypeAsync |
| GET `/api/oncology/due` | any | OncologyModule.Id | OncologyService.DueAsync |
| GET `/api/oncology/mdts` | any | OncologyModule.Id | OncologyService.MdtsAsync |
| POST `/api/oncology/mdts` | OncPrescribe | OncologyModule.Id | OncologyService.MdtAsync |
| GET `/api/oncology/meta` | any | OncologyModule.Id | SpecialtiesEndpoints.cs |
| GET `/api/oncology/patients/{id:guid}` | any | OncologyModule.Id | OncologyService.ForPatientAsync, OncologyService.RegimensAsync, OncologyService.MdtsAsync |
| POST `/api/oncology/plans` | OncPrescribe | OncologyModule.Id | OncologyService.PlanAsync |
| POST `/api/oncology/plans/{id:guid}/approve` | OncPrescribe | OncologyModule.Id | OncologyService.ApproveAsync |
| POST `/api/oncology/plans/{id:guid}/cycles` | OncGive | OncologyModule.Id | OncologyService.CycleAsync |
| POST `/api/oncology/plans/{id:guid}/stop` | OncPrescribe | OncologyModule.Id | OncologyService.StopAsync |
| GET `/api/oncology/regimens` | any | OncologyModule.Id | OncologyService.RegimensAsync |
| POST `/api/oncology/regimens` | OncManage | OncologyModule.Id | OncologyService.SaveRegimenAsync |
| GET `/api/openehr/compositions` | any | OpenEhrModule.Id | OpenEhrService.EhrAsync, OpenEhrService.CompositionsAsync |
| POST `/api/openehr/compositions` | EhrCompose | OpenEhrModule.Id | OpenEhrService.AllergyListAsync |
| POST `/api/openehr/compositions/{id:guid}/download` | EhrCompose | OpenEhrModule.Id | OpenEhrService.CompositionAsync, SecureExportService.ExportAsync |
| POST `/api/openehr/compositions/{id:guid}/send` | EhrCompose | OpenEhrModule.Id | InteropEndpoints.cs |
| GET `/api/openehr/settings` | any | OpenEhrModule.Id | OpenEhrService.SettingsAsync |
| PUT `/api/openehr/settings` | EhrManage | OpenEhrModule.Id | OpenEhrService.SaveSettingsAsync |
| GET `/api/openehr/templates` | any | OpenEhrModule.Id | InteropEndpoints.cs |
| GET `/api/orders/alerts` | any | OrdersModule.Id | DecisionService.OpenAlertsAsync |
| POST `/api/orders/alerts/{id:guid}/ack` | OrdAssess | OrdersModule.Id | DecisionService.AcknowledgeAsync |
| POST `/api/orders/assess` | OrdAssess | OrdersModule.Id | DecisionService.AssessAsync |
| GET `/api/orders/assess/prefill` | OrdAssess | OrdersModule.Id | DecisionService.PrefillAsync |
| GET `/api/orders/due` | any | OrdersModule.Id | OrderService.SettingsAsync, DecisionService.LatestAsync |
| GET `/api/orders/meta` | any | OrdersModule.Id | OrderService.SettingsAsync |
| GET `/api/orders/open` | any | OrdersModule.Id | OrderService.OpenAsync |
| GET `/api/orders/pathways` | any | OrdersModule.Id | OrderService.PathwaysAsync |
| POST `/api/orders/pathways` | OrdManage | OrdersModule.Id | OrderService.SavePathwayAsync |
| POST `/api/orders/pathways/start` | OrdOrder | OrdersModule.Id | OrderService.StartPathwayAsync |
| POST `/api/orders/patient-pathways/{id:guid}/complete` | OrdOrder | OrdersModule.Id | OrderService.EndPathwayAsync |
| POST `/api/orders/patient-pathways/{id:guid}/steps` | OrdOrder | OrdersModule.Id | OrderService.RecordStepAsync |
| POST `/api/orders/patient-pathways/{id:guid}/stop` | OrdOrder | OrdersModule.Id | OrderService.EndPathwayAsync |
| GET `/api/orders/patients/{id:guid}` | any | OrdersModule.Id | OrderService.ForPatientAsync, OrderService.PatientPathwaysAsync, DecisionService.AssessmentsAsync |
| POST `/api/orders/place` | OrdOrder | OrdersModule.Id | OrderService.PlaceAsync, OrdersLink.SendAsync, OrderService.ForPatientAsync |
| GET `/api/orders/sets` | any | OrdersModule.Id | OrderService.SetsAsync |
| POST `/api/orders/sets` | OrdManage | OrdersModule.Id | OrderService.SaveSetAsync |
| PUT `/api/orders/settings` | OrdManage | OrdersModule.Id | OrderService.SaveSettingsAsync |
| POST `/api/orders/{id:guid}/cancel` | OrdOrder | OrdersModule.Id | OrderService.EndAsync |
| POST `/api/orders/{id:guid}/done` | OrdOrder | OrdersModule.Id | OrderService.EndAsync |
| GET `/api/organisation/clinicians` | signed in |  | OrganisationService.CliniciansAsync |
| GET `/api/organisation/locations` | signed in |  | OrganisationEndpoints.cs |
| GET `/api/organisation/procedures` | signed in |  | OrganisationService.ProceduresAsync |
| GET `/api/outbox/` | AnyOf(RemindersView, LettersView) |  | OutboxEndpoints.cs |
| POST `/api/outbox/letters/{id:guid}/wrong-recipient` | LettersWrite |  | LetterService.WrongRecipientAsync |
| POST `/api/outbox/messages/{id:guid}/recall` | RemindersView |  | ReminderService.RecallAsync |
| POST `/api/outbox/messages/{id:guid}/release` | RemindersView |  | ReminderService.ReleaseAsync |
| POST `/api/outbox/messages/{id:guid}/send-now` | RemindersManage |  | ReminderService.SendNowAsync |
| POST `/api/outbox/messages/{id:guid}/wrong-recipient` | RemindersView |  | ReminderService.WrongRecipientAsync |
| GET `/api/outbox/settings` | RemindersView |  | ReminderService.SettingsAsync |
| PUT `/api/outbox/settings` | RemindersManage |  | ReminderService.SaveSafetyAsync |
| POST `/api/outpatients/appointments` | AnyOf(OpdBook, OpdManage) | OutpatientsModule.Id | OutpatientService.BookAsync |
| POST `/api/outpatients/appointments/{id:guid}/arrive` | AnyOf(OpdBook, OpdManage) | OutpatientsModule.Id | OutpatientService.ArriveAsync |
| POST `/api/outpatients/appointments/{id:guid}/cancel` | AnyOf(OpdBook, OpdManage) | OutpatientsModule.Id | OutpatientService.CancelAsync |
| POST `/api/outpatients/appointments/{id:guid}/complete` | OpdClinical | OutpatientsModule.Id | OutpatientService.CompleteAsync, ClinicBedsLink.AfterOutcomeAsync |
| POST `/api/outpatients/appointments/{id:guid}/dna` | AnyOf(OpdBook, OpdManage) | OutpatientsModule.Id | OutpatientService.DidNotAttendAsync |
| POST `/api/outpatients/appointments/{id:guid}/start` | OpdClinical | OutpatientsModule.Id | OutpatientService.StartAsync |
| GET `/api/outpatients/appointments/{id:guid}/video` | AnyOf(OpdBook, OpdClinical, OpdManage) | OutpatientsModule.Id | OutpatientService.VideoLinkAsync |
| GET `/api/outpatients/clinics` | OpdManage | OutpatientsModule.Id | OutpatientService.ClinicsAsync |
| POST `/api/outpatients/clinics` | OpdManage | OutpatientsModule.Id | OutpatientService.SaveClinicAsync |
| GET `/api/outpatients/day` | OpdAny | OutpatientsModule.Id | OutpatientService.DayAsync |
| GET `/api/outpatients/followups` | OpdAny | OutpatientsModule.Id | OutpatientService.FollowUpsDueAsync |
| GET `/api/outpatients/meta` | OpdAny | OutpatientsModule.Id | OutpatientService.SettingsAsync, OutpatientService.ClinicsAsync |
| GET `/api/outpatients/patient/{patientId:guid}` | OpdAny | OutpatientsModule.Id | OutpatientService.ForPatientAsync |
| POST `/api/outpatients/sessions` | OpdManage | OutpatientsModule.Id | OutpatientService.AddSessionAsync |
| POST `/api/outpatients/sessions/{id:guid}/cancel` | OpdManage | OutpatientsModule.Id | OutpatientService.CancelSessionAsync |
| GET `/api/outpatients/sessions/{id:guid}/free` | OpdAny | OutpatientsModule.Id | OutpatientService.FreeTimesAsync |
| GET `/api/outpatients/settings` | OpdManage | OutpatientsModule.Id | OutpatientService.SettingsAsync |
| PUT `/api/outpatients/settings` | OpdManage | OutpatientsModule.Id | OutpatientService.SaveSettingsAsync |
| GET `/api/outpatients/stats` | OpdAny | OutpatientsModule.Id | OutpatientService.StatsAsync |
| GET `/api/packs/catalogue` | any | PacksModule.Id | PackService.CatalogueAsync |
| GET `/api/packs/patients/{id:guid}` | any | PacksModule.Id | PackService.ForPatientAsync |
| GET `/api/packs/recent/{pack}` | any | PacksModule.Id | PackService.RecentAsync |
| POST `/api/packs/records` | PacksRecord | PacksModule.Id | PackService.SaveAsync |
| POST `/api/packs/settings/{pack}` | PacksManage | PacksModule.Id | PackService.SetAsync |
| GET `/api/pastoral/requests` | any | PastoralModule.Id | PastoralService.OpenRequestsAsync |
| POST `/api/pastoral/requests` | ask | PastoralModule.Id | PastoralService.RequestAsync |
| POST `/api/pastoral/requests/{id:guid}/visited` | PastManage | PastoralModule.Id | PastoralService.VisitedAsync |
| GET `/api/pastoral/responses` | any | PastoralModule.Id | PastoralService.StatsAsync, PastoralService.RecentFeedbackAsync |
| POST `/api/pastoral/responses` | ask | PastoralModule.Id | PastoralService.FeedbackAsync |
| GET `/api/pastoral/volunteers` | any | PastoralModule.Id | PastoralService.VolunteersAsync |
| POST `/api/pastoral/volunteers` | PastManage | PastoralModule.Id | PastoralService.VolunteerAsync |
| POST `/api/pastoral/volunteers/{id:guid}/shifts` | PastManage | PastoralModule.Id | PastoralService.ShiftAsync |
| GET `/api/patients/` | PatientView |  | PatientService.SearchAsync |
| POST `/api/patients/` | PatientRegister |  | PatientService.RegisterAsync |
| GET `/api/patients/documents/{docId:guid}` | PatientView |  | DocumentService.OpenAsync |
| POST `/api/patients/documents/{docId:guid}/delete` | PatientEdit |  | DocumentService.DeleteAsync |
| GET `/api/patients/identity-corrections` | PatientMerge |  | IdentityService.CorrectionsAsync |
| POST `/api/patients/identity-corrections/{cid:guid}/decide` | PatientMerge |  | IdentityService.DecideCorrectionAsync |
| GET `/api/patients/merges` | PatientMerge |  | IdentityService.MergesAsync |
| POST `/api/patients/merges` | PatientEdit |  | IdentityService.RequestMergeAsync |
| POST `/api/patients/merges/{mid:guid}/decide` | PatientMerge |  | IdentityService.DecideMergeAsync |
| GET `/api/patients/print-location` | PatientView |  | PrintLocationService.CurrentAsync, PrintLocationService.ListAsync |
| GET `/api/patients/printers` | PatientView |  | PrintLocationService.CurrentAsync, LabelService.PrintersAsync |
| GET `/api/patients/{id:guid}` | PatientView |  | PatientService.GetAsync |
| POST `/api/patients/{id:guid}/alerts` | PatientAlertsManage |  | PatientService.AddAlertAsync |
| PUT `/api/patients/{id:guid}/contact` | PatientEdit |  | PatientService.UpdateContactAsync |
| GET `/api/patients/{id:guid}/documents` | PatientView |  | DocumentService.ListAsync |
| POST `/api/patients/{id:guid}/documents` | PatientEdit |  | DocumentService.AddAsync, SettingsService.SecurityAsync |
| GET `/api/patients/{id:guid}/documents/search` | PatientView |  | DocumentService.SearchAsync |
| GET `/api/patients/{id:guid}/identity-corrections` | PatientView |  | IdentityService.CorrectionsAsync |
| POST `/api/patients/{id:guid}/identity-corrections` | PatientEdit |  | IdentityService.RequestCorrectionAsync |
| POST `/api/patients/{id:guid}/print` | PatientView |  | LabelService.PrintAsync |
| POST `/api/patients/{id:guid}/print/dymo` | PatientView |  | LabelService.DymoSheetAsync |
| POST `/api/patients/{id:guid}/print/zpl` | PatientView |  | LabelService.BuildAsync |
| GET `/api/patients/{id:guid}/transfer-pack` | PatientView |  | PatientRecordsEndpoints.cs |
| POST `/api/patients/{id:guid}/transfer-pack/export` | PatientView |  | SecureExportService.ExportPdfAsync, SecureExportService.ExportAsync |
| POST `/api/patients/{id:guid}/transfers` | PatientEdit |  | PatientRecordsEndpoints.cs |
| GET `/api/pay-notify/` | public | PaymentsModule.Id | PaymentLinkService.CheckAsync |
| POST `/api/pay-notify/` | public | PaymentsModule.Id | PaymentLinkService.CheckAsync |
| GET `/api/pay/{token}/` | public | PaymentsModule.Id | PaymentLinkService.PublicStatusAsync |
| POST `/api/pay/{token}/check` | public | PaymentsModule.Id | PaymentLinkService.CheckAsync |
| POST `/api/pay/{token}/open` | public | PaymentsModule.Id | PaymentLinkService.ViewAsync |
| POST `/api/pay/{token}/simulator` | public | PaymentsModule.Id | PaymentLinkService.SimulateAsync |
| POST `/api/pay/{token}/start` | public | PaymentsModule.Id | PaymentLinkService.StartAsync |
| POST `/api/pay/{token}/statement` | public | PaymentsModule.Id | StatementService.PublicPdfAsync |
| POST `/api/payments/automation/run` | OnlinePaySettings | PaymentsModule.Id | AutomationService.RunAsync |
| GET `/api/payments/count` | OnlinePayAny | PaymentsModule.Id | PaymentLinkService.AttentionCountAsync |
| GET `/api/payments/links` | OnlinePayAny | PaymentsModule.Id | PaymentLinkService.LinksAsync |
| POST `/api/payments/links` | OnlinePayManage | PaymentsModule.Id | PaymentLinkService.CreateForInvoiceAsync |
| POST `/api/payments/links/{id:guid}/cancel` | OnlinePayManage | PaymentsModule.Id | PaymentLinkService.CancelLinkAsync |
| GET `/api/payments/online` | OnlinePayAny | PaymentsModule.Id | PaymentLinkService.PaymentsAsync |
| POST `/api/payments/online/{id:guid}/check` | OnlinePayManage | PaymentsModule.Id | PaymentLinkService.QueryAsync |
| POST `/api/payments/online/{id:guid}/refund` | OnlinePayRefund | PaymentsModule.Id | RefundService.RefundAsync |
| POST `/api/payments/online/{id:guid}/resolve` | OnlinePayManage | PaymentsModule.Id | PaymentLinkService.ResolveAsync |
| GET `/api/payments/overdue` | OnlinePayAny | PaymentsModule.Id | AutomationService.OverdueAsync |
| GET `/api/payments/plans` | OnlinePayAny | PaymentsModule.Id | PlanService.ListAsync |
| POST `/api/payments/plans` | OnlinePayPlans | PaymentsModule.Id | PlanService.CreateAsync |
| GET `/api/payments/plans/options/{patientId:guid}` | OnlinePayPlans | PaymentsModule.Id | PlanService.OptionsAsync |
| GET `/api/payments/plans/{id:guid}` | OnlinePayAny | PaymentsModule.Id | PlanService.GetAsync |
| POST `/api/payments/plans/{id:guid}/cancel` | OnlinePayPlans | PaymentsModule.Id | PlanService.CancelAsync |
| GET `/api/payments/refunds` | OnlinePayAny | PaymentsModule.Id | RefundService.ListAsync |
| GET `/api/payments/settings` | OnlinePayAny | PaymentsModule.Id | PaymentLinkService.SettingsAsync |
| PUT `/api/payments/settings` | OnlinePaySettings | PaymentsModule.Id | PaymentLinkService.SaveSettingsAsync |
| GET `/api/payments/statements/patient/{id:guid}` | OnlinePayAny | PaymentsModule.Id | StatementService.ForPatientAsync |
| GET `/api/payments/statements/runs` | OnlinePayAny | PaymentsModule.Id | StatementService.RunsAsync |
| POST `/api/payments/statements/runs` | OnlinePayManage | PaymentsModule.Id | StatementService.PrepareAsync |
| DELETE `/api/payments/statements/runs/{id:guid}` | OnlinePayManage | PaymentsModule.Id | StatementService.DeleteRunAsync |
| GET `/api/payments/statements/runs/{id:guid}` | OnlinePayAny | PaymentsModule.Id | StatementService.StatementsAsync |
| POST `/api/payments/statements/runs/{id:guid}/print` | OnlinePayManage | PaymentsModule.Id | StatementService.PrintBatchAsync |
| POST `/api/payments/statements/runs/{id:guid}/send` | OnlinePayManage | PaymentsModule.Id | StatementService.SendAsync |
| GET `/api/payments/statements/{id:guid}/pdf` | OnlinePayAny | PaymentsModule.Id | StatementService.PdfAsync |
| GET `/api/pharmacy/alerts` | PharmAny | PharmacyModule.Id | PharmacyService.AlertsAsync |
| GET `/api/pharmacy/items` | PharmManage | PharmacyModule.Id | PharmacyService.ItemsAsync |
| POST `/api/pharmacy/items` | PharmManage | PharmacyModule.Id | PharmacyService.SaveItemAsync |
| GET `/api/pharmacy/locations` | PharmManage | PharmacyModule.Id | PharmacyService.LocationsAsync |
| POST `/api/pharmacy/locations` | PharmManage | PharmacyModule.Id | PharmacyService.SaveLocationAsync |
| GET `/api/pharmacy/meta` | PharmAny | PharmacyModule.Id | PharmacyService.SettingsAsync, PharmacyService.ItemsAsync, PharmacyService.LocationsAsync |
| GET `/api/pharmacy/patient/{patientId:guid}` | PharmAny | PharmacyModule.Id | PharmacyService.ForPatientAsync |
| GET `/api/pharmacy/queue` | PharmAny | PharmacyModule.Id | PharmacyService.QueueAsync |
| GET `/api/pharmacy/register` | pharmacy | PharmacyModule.Id | PharmacyService.RegisterAsync |
| POST `/api/pharmacy/requests` | anyAct | PharmacyModule.Id | PharmacyService.RequestAsync |
| POST `/api/pharmacy/requests/{id:guid}/cancel` | anyAct | PharmacyModule.Id | PharmacyService.CancelAsync |
| POST `/api/pharmacy/requests/{id:guid}/check` | PharmCheck | PharmacyModule.Id | PharmacyService.CheckAsync |
| POST `/api/pharmacy/requests/{id:guid}/collect` | anyAct | PharmacyModule.Id | PharmacyService.CollectAsync |
| POST `/api/pharmacy/requests/{id:guid}/dispense` | staff | PharmacyModule.Id | PharmacyService.DispenseAsync |
| GET `/api/pharmacy/settings` | PharmManage | PharmacyModule.Id | PharmacyService.SettingsAsync |
| PUT `/api/pharmacy/settings` | PharmManage | PharmacyModule.Id | PharmacyService.SaveSettingsAsync |
| GET `/api/pharmacy/stats` | PharmAny | PharmacyModule.Id | PharmacyService.StatsAsync |
| GET `/api/pharmacy/stock` | PharmAny | PharmacyModule.Id | PharmacyService.StockAsync |
| POST `/api/pharmacy/stock/count` | staff | PharmacyModule.Id | PharmacyService.CountAsync |
| POST `/api/pharmacy/stock/receive` | staff | PharmacyModule.Id | PharmacyService.ReceiveAsync |
| POST `/api/pharmacy/stock/transfer` | staff | PharmacyModule.Id | PharmacyService.TransferAsync |
| POST `/api/pharmacy/stock/waste` | staff | PharmacyModule.Id | PharmacyService.WasteAsync |
| GET `/api/photos/patients/{id:guid}` | CphAny | ClinicalPhotosModule.Id | ClinicalPhotoService.ForPatientAsync |
| POST `/api/photos/photos` | CphTake | ClinicalPhotosModule.Id | ClinicalPhotoService.UploadAsync |
| GET `/api/photos/photos/{id:guid}/image` | CphAny | ClinicalPhotosModule.Id | ClinicalPhotoService.OpenAsync |
| POST `/api/photos/photos/{id:guid}/withdraw` | CphManage | ClinicalPhotosModule.Id | ClinicalPhotoService.WithdrawAsync |
| POST `/api/photos/wounds` | CphTake | ClinicalPhotosModule.Id | ClinicalPhotoService.SaveWoundAsync |
| POST `/api/pophealth/done` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.RecordDoneAsync |
| GET `/api/pophealth/needs` | PopAny | PopulationHealthModule.Id | PopulationHealthService.NeedsAsync |
| POST `/api/pophealth/needs` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.AddNeedAsync |
| PUT `/api/pophealth/needs/{id:guid}` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.UpdateNeedAsync |
| GET `/api/pophealth/outreach` | PopAny | PopulationHealthModule.Id | PopulationHealthService.ListsAsync |
| POST `/api/pophealth/outreach` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.RiskAsync, PopulationHealthService.OverdueAsync, PopulationHealthService.CreateListAsync |
| PUT `/api/pophealth/outreach/items/{id:guid}` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.UpdateItemAsync |
| GET `/api/pophealth/outreach/{id:guid}` | PopAny | PopulationHealthModule.Id | PopulationHealthService.ListAsync |
| POST `/api/pophealth/outreach/{id:guid}/download` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.ListAsync, SecureExportService.ExportAsync |
| GET `/api/pophealth/overdue` | PopAny | PopulationHealthModule.Id | PopulationHealthService.OverdueAsync |
| GET `/api/pophealth/programmes` | PopAny | PopulationHealthModule.Id | PopulationHealthService.ProgrammesAsync |
| POST `/api/pophealth/programmes` | PopManage | PopulationHealthModule.Id | PopulationHealthService.SaveProgrammeAsync |
| POST `/api/pophealth/programmes/starter` | PopManage | PopulationHealthModule.Id | PopulationHealthService.LoadStarterAsync |
| GET `/api/pophealth/risk` | PopAny | PopulationHealthModule.Id | PopulationHealthService.RiskAsync |
| GET `/api/portal/delegates` | UsersManage | PortalModule.Id | PortalService.DelegatesAsync |
| POST `/api/portal/delegates` | UsersManage | PortalModule.Id | PortalService.AddDelegateAsync |
| POST `/api/portal/delegates/remove` | UsersManage | PortalModule.Id | PortalService.RemoveDelegatesAsync |
| GET `/api/portal/patients/{id:guid}/link` | PortalManage | PortalModule.Id | PortalService.LinkStatusAsync |
| POST `/api/portal/patients/{id:guid}/link` | PortalManage | PortalModule.Id | PortalEndpoints.cs |
| POST `/api/portal/patients/{id:guid}/revoke` | PortalManage | PortalModule.Id | PortalService.RevokeAsync |
| GET `/api/portal/requests` | PortalManage | PortalModule.Id | PortalService.RequestsAsync |
| POST `/api/portal/requests/{id:guid}/handle` | PortalManage | PortalModule.Id | PortalService.HandleRequestAsync |
| GET `/api/portal/settings` | UsersManage | PortalModule.Id | SettingsService.GetAsync |
| PUT `/api/portal/settings` | UsersManage | PortalModule.Id | SettingsService.SetAsync |
| GET `/api/portal/specialist` | PortalSpecialist | PortalModule.Id | PortalEndpoints.cs |
| GET `/api/portal/specialist/documents/{docId:guid}` | PortalSpecialist | PortalModule.Id | DocumentService.OpenAsync |
| GET `/api/portal/specialist/patients/{id:guid}` | PortalSpecialist | PortalModule.Id | PatientService.GetAsync, DocumentService.ListAsync |
| GET `/api/prescribing/episodes/{id:guid}/checks` | RxAny | PrescribingModule.Id | PrescribingEndpoints.cs |
| GET `/api/prescribing/episodes/{id:guid}/orders` | RxAny | PrescribingModule.Id | OrderService.ForEpisodeAsync |
| POST `/api/prescribing/episodes/{id:guid}/orders` | RxPrescribe | PrescribingModule.Id | OrderService.PrescribeAsync |
| POST `/api/prescribing/orders/{id:guid}/stop` | RxPrescribe | PrescribingModule.Id | OrderService.StopAsync |
| GET `/api/prescribing/prescribers` | RxAny | PrescribingModule.Id | PrescriptionService.PrescribersAsync |
| POST `/api/prescribing/prescribers` | RxManage | PrescribingModule.Id | PrescriptionService.SavePrescriberAsync |
| GET `/api/prescribing/prescribers/me` | RxAny | PrescribingModule.Id | PrescriptionService.PrescriberForAsync |
| PUT `/api/prescribing/prescribers/{id:guid}` | RxManage | PrescribingModule.Id | PrescriptionService.SavePrescriberAsync |
| GET `/api/prescribing/prescriptions` | RxAny | PrescribingModule.Id | PrescriptionService.ListAsync |
| POST `/api/prescribing/prescriptions` | RxPrescribe | PrescribingModule.Id | PrescriptionService.CreateAsync |
| GET `/api/prescribing/prescriptions/{id:guid}` | RxAny | PrescribingModule.Id | PrescriptionService.GetAsync |
| POST `/api/prescribing/prescriptions/{id:guid}/cancel` | RxPrescribe | PrescribingModule.Id | PrescriptionService.CancelAsync |
| GET `/api/prescribing/prescriptions/{id:guid}/pdf` | RxAny | PrescribingModule.Id | PrescriptionService.PdfAsync |
| POST `/api/prescribing/prescriptions/{id:guid}/resend` | RxPrescribe | PrescribingModule.Id | PrescriptionService.ResendAsync |
| POST `/api/prescribing/prescriptions/{id:guid}/sign` | RxPrescribe | PrescribingModule.Id | PrescriptionService.SignAsync |
| GET `/api/prescribing/report` | RxManage | PrescribingModule.Id | BcmaService.ReportAsync |
| POST `/api/prescribing/scan` | RxAny | PrescribingModule.Id | BcmaService.LookupAsync |
| GET `/api/prescribing/settings` | RxAny | PrescribingModule.Id | BcmaService.SettingsAsync |
| PUT `/api/prescribing/settings` | RxManage | PrescribingModule.Id | PrescriptionService.SaveSettingsAsync |
| GET `/api/privacy/requests/` | AuditView |  | Compliance.cs |
| POST `/api/privacy/requests/` | AuditView |  | PrivacyRequestService.AddAsync |
| PUT `/api/privacy/requests/{id:guid}` | AuditView |  | PrivacyRequestService.UpdateAsync |
| POST `/api/privacy/requests/{id:guid}/copy` | AuditView |  | PrivacyRequestService.AccessLogAsync, SecureExportService.ExportAsync |
| GET `/api/proxy/grants` | PrxAny | ProxyModule.Id | ProxyService.ListAsync |
| POST `/api/proxy/grants` | PrxManage | ProxyModule.Id | ProxyService.GrantAsync |
| POST `/api/proxy/grants/{id:guid}/link` | PrxManage | ProxyModule.Id | ProxyService.NewLinkAsync |
| POST `/api/proxy/grants/{id:guid}/revoke` | PrxManage | ProxyModule.Id | ProxyService.RevokeAsync |
| GET `/api/proxy/scopes` | PrxAny | ProxyModule.Id | EngagementEndpoints.cs |
| POST `/api/publichealth/conditions` | PhManage | PublicHealthModule.Id | PublicHealthService.SaveConditionAsync |
| POST `/api/publichealth/conditions/starter` | PhManage | PublicHealthModule.Id | PublicHealthService.LoadStarterAsync |
| GET `/api/publichealth/contacts` | PhAny | PublicHealthModule.Id | InfectionService.ContactsAsync |
| POST `/api/publichealth/contacts/{id:guid}` | infection | PublicHealthModule.Id | InfectionService.SetContactAsync |
| GET `/api/publichealth/immunisations` | PhAny | PublicHealthModule.Id | ImmunisationService.RecordsAsync |
| POST `/api/publichealth/immunisations` | immunise | PublicHealthModule.Id | ImmunisationService.RecordAsync |
| POST `/api/publichealth/immunisations/{id:guid}/correct` | immunise | PublicHealthModule.Id | ImmunisationService.CorrectAsync |
| GET `/api/publichealth/infections` | PhAny | PublicHealthModule.Id | InfectionService.InfectionsAsync |
| POST `/api/publichealth/infections` | infection | PublicHealthModule.Id | InfectionService.RecordAsync |
| GET `/api/publichealth/infections/stats` | PhAny | PublicHealthModule.Id | InfectionService.StatsAsync |
| POST `/api/publichealth/infections/{id:guid}/clear` | infection | PublicHealthModule.Id | InfectionService.ClearAsync |
| GET `/api/publichealth/infections/{id:guid}/contacts` | PhAny | PublicHealthModule.Id | InfectionService.ContactsAsync |
| POST `/api/publichealth/infections/{id:guid}/end-isolation` | infection | PublicHealthModule.Id | InfectionService.EndIsolationAsync |
| POST `/api/publichealth/infections/{id:guid}/isolate` | infection | PublicHealthModule.Id | InfectionService.IsolateAsync |
| POST `/api/publichealth/infections/{id:guid}/outbreak` | infection | PublicHealthModule.Id | InfectionService.LinkToOutbreakAsync |
| POST `/api/publichealth/infections/{id:guid}/trace` | infection | PublicHealthModule.Id | PublicHealthEndpoints.cs |
| GET `/api/publichealth/meta` | PhAny | PublicHealthModule.Id | PublicHealthService.SettingsAsync, PublicHealthService.ConditionsAsync, ImmunisationService.VaccinesAsync |
| GET `/api/publichealth/notifications` | PhAny | PublicHealthModule.Id | PublicHealthService.NotificationsAsync |
| POST `/api/publichealth/notifications` | notify | PublicHealthModule.Id | PublicHealthService.NotifyAsync |
| POST `/api/publichealth/notifications/electronic` | notify | PublicHealthModule.Id | ElectronicReportingService.SendAsync, SecureExportService.ExportAsync |
| POST `/api/publichealth/notifications/file` | notify | PublicHealthModule.Id | PublicHealthService.NotificationFileAsync, SecureExportService.ExportAsync |
| POST `/api/publichealth/notifications/from-labs` | notify | PublicHealthModule.Id | ElectronicReportingService.FromLabsAsync |
| POST `/api/publichealth/notifications/{id:guid}/acknowledge` | notify | PublicHealthModule.Id | PublicHealthService.AcknowledgeAsync |
| POST `/api/publichealth/notifications/{id:guid}/sent` | notify | PublicHealthModule.Id | PublicHealthService.MarkSentAsync |
| POST `/api/publichealth/notifications/{id:guid}/withdraw` | notify | PublicHealthModule.Id | PublicHealthService.WithdrawAsync |
| GET `/api/publichealth/outbreaks` | PhAny | PublicHealthModule.Id | InfectionService.OutbreaksAsync |
| POST `/api/publichealth/outbreaks` | infection | PublicHealthModule.Id | InfectionService.SaveOutbreakAsync |
| POST `/api/publichealth/outbreaks/{id:guid}/close` | infection | PublicHealthModule.Id | InfectionService.CloseOutbreakAsync |
| POST `/api/publichealth/register/file` | PhManage | PublicHealthModule.Id | ImmunisationService.RegisterFileAsync, SecureExportService.ExportAsync |
| POST `/api/publichealth/register/response` | PhManage | PublicHealthModule.Id | ImmunisationService.ReadResponseAsync |
| PUT `/api/publichealth/settings` | PhManage | PublicHealthModule.Id | PublicHealthService.SaveSettingsAsync |
| POST `/api/publichealth/vaccines` | PhManage | PublicHealthModule.Id | ImmunisationService.SaveVaccineAsync |
| POST `/api/publichealth/vaccines/starter` | PhManage | PublicHealthModule.Id | ImmunisationService.LoadStarterAsync |
| GET `/api/pumps/devices` | PumpAny | PumpsModule.Id | PumpService.PumpsAsync |
| POST `/api/pumps/devices` | PumpManage | PumpsModule.Id | PumpService.SavePumpAsync |
| POST `/api/pumps/events/import` | PumpManage | PumpsModule.Id | PumpService.ImportEventsAsync |
| GET `/api/pumps/library` | PumpAny | PumpsModule.Id | PumpService.LibraryAsync |
| POST `/api/pumps/library` | PumpManage | PumpsModule.Id | PumpService.SaveDrugAsync |
| POST `/api/pumps/library/import` | PumpManage | PumpsModule.Id | PumpService.ImportLibraryAsync |
| GET `/api/pumps/orders` | PumpAny | PumpsModule.Id | PumpService.OrdersAsync |
| POST `/api/pumps/orders` | PumpOrder | PumpsModule.Id | PumpService.OrderAsync |
| POST `/api/pumps/orders/check` | PumpOrder | PumpsModule.Id | PumpService.LibraryAsync |
| POST `/api/pumps/orders/{id:guid}/end` | PumpRun | PumpsModule.Id | PumpService.EndAsync |
| GET `/api/pumps/orders/{id:guid}/events` | PumpAny | PumpsModule.Id | PumpService.EventsAsync |
| POST `/api/pumps/orders/{id:guid}/send` | PumpRun | PumpsModule.Id | PumpService.SendAsync |
| GET `/api/q/{token}/` | public | FormsModule.Id | FormService.PublicInfoAsync |
| POST `/api/q/{token}/open` | public | FormsModule.Id | FormService.VerifyAsync |
| POST `/api/q/{token}/save` | public | FormsModule.Id | FormService.SubmitAsync |
| POST `/api/q/{token}/submit` | public | FormsModule.Id | FormService.SubmitAsync |
| GET `/api/quality/actions` | QualityAny | QualityModule.Id | QualityService.ActionsAsync |
| POST `/api/quality/actions` | QualityManage | QualityModule.Id | QualityService.NewActionAsync |
| POST `/api/quality/actions/{id:guid}/done` | QualityManage | QualityModule.Id | QualityService.ActionDoneAsync |
| POST `/api/quality/actions/{id:guid}/verify` | QualityManage | QualityModule.Id | QualityService.ActionVerifyAsync |
| GET `/api/quality/complaints` | QualityAny | QualityModule.Id | QualityService.ComplaintsAsync, QualityService.Overdue |
| POST `/api/quality/complaints` | QualityManage | QualityModule.Id | QualityService.NewComplaintAsync |
| GET `/api/quality/complaints/{id:guid}` | QualityAny | QualityModule.Id | QualityService.Overdue, QualityService.ActionsAsync |
| POST `/api/quality/complaints/{id:guid}/step` | QualityManage | QualityModule.Id | QualityService.ComplaintStepAsync |
| GET `/api/quality/compliments` | QualityAny | QualityModule.Id | QualityService.ComplimentsAsync |
| POST `/api/quality/compliments` | QualityManage | QualityModule.Id | QualityService.ComplimentAsync |
| POST `/api/quality/compliments/{id:guid}/share` | QualityManage | QualityModule.Id | QualityService.ShareComplimentAsync |
| GET `/api/quality/incidents` | QualityAny | QualityModule.Id | QualityService.IncidentsAsync |
| POST `/api/quality/incidents` | QualityReport | QualityModule.Id | QualityService.ReportAsync |
| GET `/api/quality/incidents/{id:guid}` | QualityAny | QualityModule.Id | QualityService.IncidentAsync, QualityService.ActionsAsync, QualityService.SettingsAsync |
| POST `/api/quality/incidents/{id:guid}/close` | QualityManage | QualityModule.Id | QualityService.CloseIncidentAsync |
| POST `/api/quality/incidents/{id:guid}/disclosures` | QualityManage | QualityModule.Id | QualityService.DiscloseAsync |
| POST `/api/quality/incidents/{id:guid}/findings` | QualityManage | QualityModule.Id | QualityService.FindingsAsync |
| POST `/api/quality/incidents/{id:guid}/notifications/{agency}` | QualityManage | QualityModule.Id | QualityService.NotifiedAsync |
| POST `/api/quality/incidents/{id:guid}/triage` | QualityManage | QualityModule.Id | QualityService.TriageAsync |
| GET `/api/quality/indicators` | QualityAny | QualityModule.Id | IndicatorService.ListAsync |
| POST `/api/quality/indicators` | QualityManage | QualityModule.Id | IndicatorService.SaveAsync |
| PUT `/api/quality/indicators/{id:guid}` | QualityManage | QualityModule.Id | IndicatorService.SaveAsync |
| GET `/api/quality/indicators/{id:guid}/cases` | QualityManage | QualityModule.Id | IndicatorService.CasesAsync |
| GET `/api/quality/indicators/{id:guid}/series` | QualityAny | QualityModule.Id | IndicatorService.SeriesAsync |
| POST `/api/quality/indicators/{id:guid}/values` | QualityManage | QualityModule.Id | IndicatorService.EnterValueAsync |
| GET `/api/quality/lookups` | QualityReport | QualityModule.Id | QualityEndpoints.cs |
| GET `/api/quality/my` | QualityReport | QualityModule.Id | QualityService.AcknowledgementsAsync, QualityService.PoliciesAsync |
| POST `/api/quality/pack` | QualityAny | QualityModule.Id | IndicatorService.ListAsync, IndicatorService.SeriesAsync, SecureExportService.ExportPdfAsync |
| GET `/api/quality/policies` | QualityReport | QualityModule.Id | QualityService.AcknowledgementsAsync, QualityService.PoliciesAsync |
| POST `/api/quality/policies` | QualityManage | QualityModule.Id | QualityService.SavePolicyAsync |
| PUT `/api/quality/policies/{id:guid}` | QualityManage | QualityModule.Id | QualityService.SavePolicyAsync |
| POST `/api/quality/policies/{id:guid}/acknowledge` | QualityReport | QualityModule.Id | QualityService.AcknowledgeAsync |
| GET `/api/quality/policies/{id:guid}/acknowledgements` | QualityManage | QualityModule.Id | QualityService.AcknowledgementsAsync |
| GET `/api/quality/risks` | QualityAny | QualityModule.Id | QualityService.RisksAsync |
| POST `/api/quality/risks` | QualityManage | QualityModule.Id | QualityService.SaveRiskAsync |
| PUT `/api/quality/risks/{id:guid}` | QualityManage | QualityModule.Id | QualityService.SaveRiskAsync |
| GET `/api/quality/settings` | QualityManage | QualityModule.Id | QualityService.SettingsAsync |
| PUT `/api/quality/settings` | QualityManage | QualityModule.Id | QualityService.SaveSettingsAsync |
| GET `/api/quality/summary` | QualityAny | QualityModule.Id | QualityService.ComplaintsAsync, IndicatorService.ListAsync, IndicatorService.SeriesAsync |
| GET `/api/radiology/exams` | RisManage | RadiologyModule.Id | RadiologyService.ExamsAsync |
| POST `/api/radiology/exams` | RisManage | RadiologyModule.Id | RadiologyService.SaveExamAsync |
| GET `/api/radiology/meta` | RisAny | RadiologyModule.Id | RadiologyService.SettingsAsync, RadiologyService.ExamsAsync, RadiologyService.RoomsAsync |
| GET `/api/radiology/orders` | RisAny | RadiologyModule.Id | RadiologyService.ListAsync |
| POST `/api/radiology/orders` | AnyOf(RisRequest, RisBook, RisManage) | RadiologyModule.Id | RadiologyService.OrderAsync |
| GET `/api/radiology/orders/{id:guid}` | RisAny | RadiologyModule.Id | RadiologyService.RowAsync |
| POST `/api/radiology/orders/{id:guid}/addendum` | RisReport | RadiologyModule.Id | RadiologyService.AddendumAsync |
| POST `/api/radiology/orders/{id:guid}/arrive` | AnyOf(RisBook, RisPerform, RisManage) | RadiologyModule.Id | RadiologyService.ArriveAsync |
| POST `/api/radiology/orders/{id:guid}/book` | book | RadiologyModule.Id | RadiologyService.BookAsync, RisPacsLink.AfterBookedAsync |
| POST `/api/radiology/orders/{id:guid}/cancel` | cancel | RadiologyModule.Id | RadiologyService.CancelAsync |
| POST `/api/radiology/orders/{id:guid}/perform` | RisPerform | RadiologyModule.Id | RadiologyService.PerformAsync |
| POST `/api/radiology/orders/{id:guid}/report` | RisReport | RadiologyModule.Id | RadiologyService.ReportAsync |
| POST `/api/radiology/orders/{id:guid}/vet` | RisReport | RadiologyModule.Id | RadiologyService.VetAsync |
| GET `/api/radiology/patient/{patientId:guid}` | RisAny | RadiologyModule.Id | RadiologyService.ForPatientAsync |
| GET `/api/radiology/rooms` | RisManage | RadiologyModule.Id | RadiologyService.RoomsAsync |
| POST `/api/radiology/rooms` | RisManage | RadiologyModule.Id | RadiologyService.SaveRoomAsync |
| GET `/api/radiology/settings` | RisManage | RadiologyModule.Id | RadiologyService.SettingsAsync |
| PUT `/api/radiology/settings` | RisManage | RadiologyModule.Id | RadiologyService.SaveSettingsAsync |
| GET `/api/radiology/stats` | RisAny | RadiologyModule.Id | RadiologyService.StatsAsync |
| GET `/api/recordreq/requests` | RrAny | RecordRequestsModule.Id | RecordRequestService.ListAsync |
| POST `/api/recordreq/requests` | RrWork | RecordRequestsModule.Id | RecordRequestService.CreateAsync |
| GET `/api/recordreq/requests/{id:guid}` | RrAny | RecordRequestsModule.Id | RecordRequestService.GetAsync, RecordRequestService.ItemsAsync, DocumentService.ListAsync |
| POST `/api/recordreq/requests/{id:guid}/decide` | RrAny | RecordRequestsModule.Id | RecordRequestService.DecideAsync |
| POST `/api/recordreq/requests/{id:guid}/items` | RrWork | RecordRequestsModule.Id | RecordRequestService.SetItemsAsync |
| POST `/api/recordreq/requests/{id:guid}/pack` | RrRelease | RecordRequestsModule.Id | RecordRequestService.GetAsync, RecordRequestService.ItemsAsync, DocumentService.OpenAsync |
| POST `/api/records/coversheets` | scan | RecordsModule.Id | ScanService.CoverSheetAsync |
| GET `/api/records/coversheets/{id:guid}/pdf` | scan | RecordsModule.Id | ScanService.SheetAsync |
| POST `/api/records/downtime` | down | RecordsModule.Id | DowntimeService.DeclareAsync |
| GET `/api/records/downtime/history` | RecAny | RecordsModule.Id | DowntimeService.HistoryAsync |
| POST `/api/records/downtime/pack` | down | RecordsModule.Id | SecureExportService.ExportAsync |
| POST `/api/records/downtime/pack/write` | RecManage | RecordsModule.Id | DowntimeService.SettingsAsync |
| POST `/api/records/downtime/password` | RecManage | RecordsModule.Id | DowntimeService.PackPasswordAsync |
| GET `/api/records/downtime/recovery` | RecAny | RecordsModule.Id | DowntimeService.RecoveryAsync |
| POST `/api/records/downtime/recovery/{id:guid}/done` | RecAny | RecordsModule.Id | DowntimeService.RecoveryDoneAsync |
| POST `/api/records/downtime/{id:guid}/end` | down | RecordsModule.Id | DowntimeService.EndAsync |
| POST `/api/records/downtime/{id:guid}/recovery` | RecAny | RecordsModule.Id | DowntimeService.AddRecoveryAsync |
| GET `/api/records/meta` | RecAny | RecordsModule.Id | DowntimeService.SettingsAsync, RetentionService.RulesAsync, DowntimeService.CurrentAsync |
| GET `/api/records/retention` | keep | RecordsModule.Id | RetentionService.ReviewsAsync |
| POST `/api/records/retention/register` | keep | RecordsModule.Id | SecureExportService.ExportAsync, RetentionService.RegisterCsvAsync |
| POST `/api/records/retention/review` | keep | RecordsModule.Id | RetentionService.ReviewAsync |
| POST `/api/records/retention/{id:guid}/approve` | RecManage | RecordsModule.Id | RetentionService.ApproveDestroyAsync |
| POST `/api/records/retention/{id:guid}/archive` | keep | RecordsModule.Id | RetentionService.GetAsync, RetentionService.ArchivedAsync |
| POST `/api/records/retention/{id:guid}/cancel` | keep | RecordsModule.Id | RetentionService.CancelDestroyAsync |
| POST `/api/records/retention/{id:guid}/destroy` | keep | RecordsModule.Id | RetentionService.RequestDestroyAsync |
| POST `/api/records/retention/{id:guid}/keep` | keep | RecordsModule.Id | RetentionService.KeepAsync |
| PUT `/api/records/rules` | RecManage | RecordsModule.Id | RetentionService.SaveRuleAsync |
| POST `/api/records/rules/starter` | RecManage | RecordsModule.Id | RetentionService.LoadStarterAsync |
| GET `/api/records/scans` | scan | RecordsModule.Id | ScanService.InboxAsync |
| POST `/api/records/scans` | scan | RecordsModule.Id | ScanService.ReceiveAsync |
| GET `/api/records/scans/{id:guid}/file` | scan | RecordsModule.Id | ScanService.ContentAsync |
| POST `/api/records/scans/{id:guid}/file` | scan | RecordsModule.Id | ScanService.FileAsync |
| POST `/api/records/scans/{id:guid}/reject` | scan | RecordsModule.Id | ScanService.RejectAsync |
| PUT `/api/records/settings` | RecManage | RecordsModule.Id | DowntimeService.SavePackSettingsAsync |
| PUT `/api/records/settings/destruction` | RecManage | RecordsModule.Id | RetentionService.SetDestructionAsync |
| GET `/api/referrals/` | ReferralsView | ReferralsModule.Id | ReferralService.ReferralsAsync |
| POST `/api/referrals/` | ReferralsManage | ReferralsModule.Id | ReferralService.CreateReferralAsync |
| GET `/api/referrals/settings` | ModulesManage | ReferralsModule.Id | ReferralService.SettingsAsync |
| PUT `/api/referrals/settings` | ModulesManage | ReferralsModule.Id | ReferralService.UpdateSettingsAsync |
| GET `/api/referrals/summary` | ReferralsView | ReferralsModule.Id | ReferralService.SyncWithTheatreAsync, ReferralService.SummaryAsync |
| POST `/api/referrals/{id:guid}/triage` | ReferralsTriage | ReferralsModule.Id | ReferralService.TriageAsync |
| POST `/api/referrals/{id:guid}/withdraw` | ReferralsManage | ReferralsModule.Id | ReferralService.WithdrawReferralAsync |
| GET `/api/regional` | public |  | RegionalEndpoints.cs |
| GET `/api/registries/` | RegAny | RegistriesModule.Id | RegistryService.ListAsync, RegistryService.BatchesAsync |
| POST `/api/registries/batches/{batch}/download` | RegSend | RegistriesModule.Id | RegistryService.ListAsync, RegistryService.BatchFileAsync, SecureExportService.ExportAsync |
| POST `/api/registries/find` | RegRecord | RegistriesModule.Id | RegistryService.FindAsync |
| POST `/api/registries/send/{registry}` | RegSend | RegistriesModule.Id | RegistryService.BatchAsync |
| PUT `/api/registries/{id:guid}` | RegRecord | RegistriesModule.Id | RegistryService.SaveAsync |
| POST `/api/registries/{id:guid}/exclude` | RegRecord | RegistriesModule.Id | RegistryService.ExcludeAsync |
| GET `/api/rehab/` | RehAny | RehabModule.Id | RehabService.ListAsync |
| POST `/api/rehab/` | RehWriteAny | RehabModule.Id | RehabService.SaveAsync |
| POST `/api/rehab/goals` | RehWriteAny | RehabModule.Id | RehabService.SaveGoalAsync |
| POST `/api/rehab/goals/{id:guid}/score` | RehWriteAny | RehabModule.Id | RehabService.ScoreGoalAsync |
| POST `/api/rehab/goals/{id:guid}/stop` | RehWriteAny | RehabModule.Id | RehabService.StopGoalAsync |
| POST `/api/rehab/measures` | RehWriteAny | RehabModule.Id | RehabService.RecordMeasureAsync |
| POST `/api/rehab/meetings` | RehWriteAny | RehabModule.Id | RehabService.RecordMeetingAsync |
| GET `/api/rehab/outcomes` | RehManage | RehabModule.Id | RehabService.OutcomesAsync |
| POST `/api/rehab/outcomes/download` | RehManage | RehabModule.Id | RehabService.OutcomesAsync, SecureExportService.ExportAsync |
| GET `/api/rehab/patient/{patientId:guid}` | RehAny | RehabModule.Id | RehabService.ForPatientAsync |
| POST `/api/rehab/sessions` | RehWriteAny | RehabModule.Id | RehabService.RecordSessionAsync |
| GET `/api/rehab/{id:guid}` | RehAny | RehabModule.Id | RehabService.GetAsync |
| POST `/api/rehab/{id:guid}/end` | RehWriteAny | RehabModule.Id | RehabService.EndAsync |
| GET `/api/reminders/messages` | RemindersView | RemindersModule.Id | ReminderService.MessagesAsync |
| POST `/api/reminders/messages/{id:guid}/cancel` | RemindersView | RemindersModule.Id | ReminderService.CancelAsync |
| POST `/api/reminders/messages/{id:guid}/retry` | RemindersView | RemindersModule.Id | ReminderService.RetryAsync |
| POST `/api/reminders/opt-outs` | RemindersView | RemindersModule.Id | ReminderService.SetOptOutAsync |
| GET `/api/reminders/patients/{id:guid}` | RemindersView | RemindersModule.Id | ReminderService.PreferenceAsync, ReminderService.MessagesAsync |
| PUT `/api/reminders/patients/{id:guid}` | RemindersView | RemindersModule.Id | ReminderService.SetPreferenceAsync |
| GET `/api/reminders/replies` | RemindersView | RemindersModule.Id | ReminderService.RepliesAsync |
| POST `/api/reminders/replies/{id:guid}/handled` | RemindersView | RemindersModule.Id | ReminderService.MarkReplyHandledAsync |
| POST `/api/reminders/run-now` | RemindersManage | RemindersModule.Id | ReminderService.RunCycleAsync |
| GET `/api/reminders/settings` | RemindersManage | RemindersModule.Id | ReminderService.SettingsAsync, ReminderService.WebhookKeyAsync |
| PUT `/api/reminders/settings` | RemindersManage | RemindersModule.Id | ReminderService.UpdateSettingsAsync |
| POST `/api/reminders/settings/rotate-callback-key` | RemindersManage | RemindersModule.Id | ReminderService.RotateWebhookKeyAsync |
| POST `/api/reminders/simulate-reply` | RemindersManage | RemindersModule.Id | ReminderService.SettingsAsync, ReminderService.HandleReplyAsync |
| GET `/api/reminders/status` | RemindersView | RemindersModule.Id | ReminderService.ProblemsAsync, ReminderService.CountsAsync |
| GET `/api/reminders/templates` | RemindersManage | RemindersModule.Id | ReminderService.TemplatesAsync |
| PUT `/api/reminders/templates` | RemindersManage | RemindersModule.Id | ReminderService.SaveTemplateAsync |
| POST `/api/reminders/test` | RemindersManage | RemindersModule.Id | ReminderService.QueueTestAsync, ReminderService.SendDueAsync, ReminderService.MessagesAsync |
| GET `/api/renal/day` | any | RenalModule.Id | RenalService.DayAsync |
| GET `/api/renal/meta` | any | RenalModule.Id | MedicineEndpoints.cs |
| GET `/api/renal/patients` | any | RenalModule.Id | RenalService.AllAsync |
| POST `/api/renal/patients` | RenWrite | RenalModule.Id | RenalService.SaveAsync |
| GET `/api/renal/patients/{id:guid}` | any | RenalModule.Id | RenalService.ForPatientAsync |
| POST `/api/renal/patients/{id:guid}/sessions` | RenWrite | RenalModule.Id | RenalService.SessionAsync |
| GET `/api/reports/datasets` | any | ReportsModule.Id | InsightEndpoints.cs |
| POST `/api/reports/export` | any | ReportsModule.Id | ReportService.LogAsync, SecureExportService.ExportAsync |
| POST `/api/reports/run` | any | ReportsModule.Id | ReportService.LogAsync |
| GET `/api/reports/runs` | RptManage | ReportsModule.Id | ReportService.RunsAsync |
| GET `/api/reports/saved` | any | ReportsModule.Id | ReportService.ListAsync |
| POST `/api/reports/saved` | any | ReportsModule.Id | ReportService.SaveAsync |
| DELETE `/api/reports/saved/{id:guid}` | any | ReportsModule.Id | ReportService.DeleteAsync |
| GET `/api/research/datasets` | any | ResearchModule.LicenceId | ResearchEndpoints.cs |
| GET `/api/research/extracts` | any | ResearchModule.LicenceId | ExtractService.ListAsync |
| POST `/api/research/extracts` | ResearchBuild | ResearchModule.LicenceId | ExtractService.CreateAsync |
| GET `/api/research/extracts/{id:guid}` | any | ResearchModule.LicenceId | ExtractService.GetAsync |
| POST `/api/research/extracts/{id:guid}/decide` | ResearchApprove | ResearchModule.LicenceId | ExtractService.DecideAsync |
| POST `/api/research/extracts/{id:guid}/download` | ResearchBuild | ResearchModule.LicenceId | ExtractService.ReleaseAsync, SecureExportService.ExportAsync |
| POST `/api/research/extracts/{id:guid}/key` | ResearchApprove | ResearchModule.LicenceId | ExtractService.StudyKeyAsync, SecureExportService.ExportAsync |
| POST `/api/research/extracts/{id:guid}/preview` | any | ResearchModule.LicenceId | ExtractService.PreviewAsync |
| GET `/api/researchdata/monitor` | RdatMonitor | ResearchDataModule.Id | ResearchDataService.MyGrantsAsync, ResearchDataService.MonitorAsync |
| GET `/api/researchdata/monitors` | RdatManage | ResearchDataModule.Id | ResearchDataService.GrantsAsync |
| POST `/api/researchdata/monitors` | RdatManage | ResearchDataModule.Id | ResearchDataService.GrantAsync |
| POST `/api/researchdata/monitors/{id:guid}/revoke` | RdatManage | ResearchDataModule.Id | ResearchDataService.RevokeAsync |
| POST `/api/researchdata/odm` | RdatExport | ResearchDataModule.Id | ResearchDataService.OdmAsync, SecureExportService.ExportAsync |
| POST `/api/researchdata/omop` | RdatManage | ResearchDataModule.Id | ResearchDataService.OmopAsync, SecureExportService.ExportAsync |
| GET `/api/researchdata/projects` | RdatAny | ResearchDataModule.Id | ResearchDataService.ProjectsAsync |
| POST `/api/researchdata/projects` | RdatAnalyse | ResearchDataModule.Id | ResearchDataService.RequestAsync |
| POST `/api/researchdata/projects/{id:guid}/decide` | RdatManage | ResearchDataModule.Id | ResearchDataService.DecideAsync |
| POST `/api/researchdata/projects/{id:guid}/query` | RdatAnalyse | ResearchDataModule.Id | ResearchDataService.QueryAsync |
| POST `/api/researchdata/redcap` | RdatExport | ResearchDataModule.Id | ResearchDataService.RedcapAsync, SecureExportService.ExportAsync |
| GET `/api/researchdata/studies` | RdatAny | ResearchDataModule.Id | Research2Endpoints.cs |
| GET `/api/researchfinance/invoices` | RfinAny | ResearchFinanceModule.Id | ResearchFinanceService.InvoicesAsync |
| POST `/api/researchfinance/invoices` | RfinManage | ResearchFinanceModule.Id | ResearchFinanceService.InvoiceAsync |
| GET `/api/researchfinance/invoices/{id:guid}` | RfinAny | ResearchFinanceModule.Id | ResearchFinanceService.InvoiceByIdAsync |
| POST `/api/researchfinance/invoices/{id:guid}/status` | RfinManage | ResearchFinanceModule.Id | ResearchFinanceService.SetStatusAsync |
| POST `/api/researchfinance/lines` | RfinManage | ResearchFinanceModule.Id | ResearchFinanceService.SaveLineAsync |
| DELETE `/api/researchfinance/lines/{id:guid}` | RfinManage | ResearchFinanceModule.Id | ResearchFinanceService.DeleteLineAsync |
| GET `/api/researchfinance/studies` | RfinAny | ResearchFinanceModule.Id | Research2Endpoints.cs |
| GET `/api/researchfinance/summary` | RfinAny | ResearchFinanceModule.Id | ResearchFinanceService.SummaryAsync |
| GET `/api/resilience/drills` | ResilienceAny |  | ResilienceService.TargetsAsync, ResilienceService.DrillsAsync, ResilienceService.ReplicasAsync |
| POST `/api/resilience/drills` | ResilienceRecoverAny |  | ResilienceService.RecordDrillAsync |
| PUT `/api/resilience/drills/every` | ResilienceManage |  | ResilienceService.SetDrillEveryAsync |
| GET `/api/resilience/monitoring` | ResilienceAny |  | MetricsService.TokenSetAsync, MetricsService.CollectAsync, MetricsService.RulesAsync |
| POST `/api/resilience/monitoring/check` | ResilienceManage |  | MetricsService.EvaluateAsync, MetricsService.RulesAsync |
| POST `/api/resilience/monitoring/rules` | ResilienceManage |  | MetricsService.SaveRuleAsync |
| POST `/api/resilience/monitoring/rules-file` | ResilienceAny |  | SecureExportService.ExportAsync, MetricsService.RulesAsync |
| POST `/api/resilience/monitoring/rules/suggested` | ResilienceManage |  | MetricsService.LoadSuggestedRulesAsync |
| POST `/api/resilience/monitoring/token` | ResilienceManage |  | MetricsService.NewTokenAsync |
| GET `/api/resilience/recoveries` | ResilienceAny |  | ResilienceService.IncidentsAsync |
| POST `/api/resilience/recoveries` | ResilienceRecoverAny |  | ResilienceService.StartAsync |
| POST `/api/resilience/recoveries/end` | ResilienceRecoverAny |  | ResilienceService.EndAsync |
| PUT `/api/resilience/recoveries/mode` | ResilienceRecoverAny |  | ResilienceService.SetRecoveryModeAsync |
| POST `/api/resilience/recoveries/note` | ResilienceRecoverAny |  | ResilienceService.NoteAsync |
| GET `/api/resilience/recoveries/{id:guid}` | ResilienceAny |  | ResilienceService.EventsAsync, ResilienceService.ReportAsync |
| POST `/api/resilience/runbook` | ResilienceAny |  | SecureExportService.ExportAsync, ResilienceService.RunbookPdfAsync |
| GET `/api/resilience/servers` | ResilienceAny |  | ResilienceEndpoints.cs |
| PUT `/api/resilience/servers/{name}/drain` | ResilienceManage |  | ResilienceEndpoints.cs |
| GET `/api/resilience/state` | signed in |  | ResilienceService.CurrentAsync, ResilienceService.RecoveryModeAsync, BrightPAS.Core.Setup.SettingsService.GetAsync |
| GET `/api/resilience/systems` | ResilienceAny |  | ResilienceService.SystemsAsync, ResilienceService.RecoveryModeAsync, ResilienceService.CurrentAsync |
| POST `/api/resilience/systems` | ResilienceManage |  | ResilienceService.SaveSystemAsync |
| PUT `/api/resilience/systems/order` | ResilienceManage |  | ResilienceService.SetOrderAsync |
| POST `/api/resilience/systems/suggested` | ResilienceManage |  | ResilienceService.LoadSuggestedAsync |
| PUT `/api/resilience/systems/{id:guid}/status` | ResilienceRecoverAny |  | ResilienceService.SetStatusAsync |
| GET `/api/returns/` | any | ReturnsModule.Id | ReturnsService.ListAsync |
| POST `/api/returns/` | RetPrepare | ReturnsModule.Id | ReturnsService.CreateAsync |
| GET `/api/returns/formats` | any | ReturnsModule.Id | InsightEndpoints.cs |
| POST `/api/returns/{id:guid}/download` | RetPrepare | ReturnsModule.Id | ReturnsService.GetAsync, SecureExportService.ExportAsync |
| POST `/api/returns/{id:guid}/submitted` | RetSubmit | ReturnsModule.Id | ReturnsService.MarkSubmittedAsync |
| POST `/api/returns/{id:guid}/withdraw` | RetPrepare | ReturnsModule.Id | ReturnsService.WithdrawAsync |
| GET `/api/revenue/batches` | RcmClaim | RevenueModule.Id | RevenueService.BatchesAsync |
| POST `/api/revenue/batches/{id:guid}/download` | RcmClaim | RevenueModule.Id | RevenueService.BatchFileAsync, SecureExportService.ExportAsync |
| GET `/api/revenue/charges` | RcmAny | RevenueModule.Id | RevenueService.ChargesAsync |
| POST `/api/revenue/charges` | AnyOf(RcmCharge, RcmClaim) | RevenueModule.Id | RevenueService.AddChargeAsync |
| POST `/api/revenue/charges/{id:guid}/remove` | AnyOf(RcmCharge, RcmClaim) | RevenueModule.Id | RevenueService.RemoveChargeAsync |
| GET `/api/revenue/claims` | RcmAny | RevenueModule.Id | RevenueService.ClaimsAsync |
| POST `/api/revenue/claims/make` | RcmClaim | RevenueModule.Id | RevenueService.MakeClaimsAsync |
| POST `/api/revenue/claims/{id:guid}/appeal` | RcmClaim | RevenueModule.Id | RevenueService.AppealAsync |
| POST `/api/revenue/claims/{id:guid}/close` | RcmClaim | RevenueModule.Id | RevenueService.CloseAsync |
| POST `/api/revenue/claims/{id:guid}/resubmit` | RcmClaim | RevenueModule.Id | RevenueService.ResubmitAsync |
| GET `/api/revenue/fees` | RcmManage | RevenueModule.Id | RevenueService.FeesAsync |
| POST `/api/revenue/fees` | RcmManage | RevenueModule.Id | RevenueService.SaveFeeAsync |
| GET `/api/revenue/meta` | RcmAny | RevenueModule.Id | RevenueService.PayersAsync, RevenueService.FeesAsync |
| GET `/api/revenue/payers` | RcmManage | RevenueModule.Id | RevenueService.PayersAsync |
| POST `/api/revenue/payers` | RcmManage | RevenueModule.Id | RevenueService.SavePayerAsync |
| POST `/api/revenue/payers/{id:guid}/submit` | RcmClaim | RevenueModule.Id | RevenueService.SubmitAsync |
| POST `/api/revenue/remittance` | RcmClaim | RevenueModule.Id | RevenueService.RemittanceAsync |
| GET `/api/revenue/settings` | RcmManage | RevenueModule.Id | RevenueService.SettingsAsync |
| PUT `/api/revenue/settings` | RcmManage | RevenueModule.Id | RevenueService.SaveSettingsAsync |
| GET `/api/revenue/stats` | RcmAny | RevenueModule.Id | RevenueService.StatsAsync |
| GET `/api/roster/areas` | RosterView | RosteringModule.Id | RosterEndpoints.cs |
| GET `/api/roster/hours` | RosterManage | RosteringModule.Id | RosterService.HoursAsync |
| GET `/api/roster/leave` | RosterView | RosteringModule.Id | RosterService.LeaveAsync, RosterService.StaffForUserAsync |
| POST `/api/roster/leave` | RosterView | RosteringModule.Id | RosterService.StaffForUserAsync, RosterService.RequestLeaveAsync |
| POST `/api/roster/leave/{id:guid}/decide` | RosterManage | RosteringModule.Id | RosterService.DecideLeaveAsync |
| GET `/api/roster/me` | RosterView | RosteringModule.Id | RosterService.StaffForUserAsync |
| POST `/api/roster/payroll-export` | RosterManage | RosteringModule.Id | RosterService.PayrollAsync, BrightPAS.Web.Security.SecureExportService.ExportAsync |
| GET `/api/roster/roles` | RosterView | RosteringModule.Id | RosterService.RolesAsync |
| POST `/api/roster/roles` | RosterManage | RosteringModule.Id | RosterService.SaveRoleAsync |
| GET `/api/roster/shifts` | RosterView | RosteringModule.Id | RosterService.ShiftsAsync |
| POST `/api/roster/shifts` | RosterManage | RosteringModule.Id | RosterService.SaveShiftAsync |
| POST `/api/roster/shifts/{id:guid}/delete` | RosterManage | RosteringModule.Id | RosterService.DeleteShiftAsync |
| GET `/api/roster/sites` | RosterView | RosteringModule.Id | RosterEndpoints.cs |
| GET `/api/roster/staff` | RosterView | RosteringModule.Id | RosterService.StaffAsync |
| POST `/api/roster/staff` | RosterManage | RosteringModule.Id | RosterService.SaveStaffAsync |
| GET `/api/roster/swaps` | RosterView | RosteringModule.Id | RosterService.SwapsAsync, RosterService.StaffForUserAsync |
| POST `/api/roster/swaps` | RosterView | RosteringModule.Id | RosterService.StaffForUserAsync, RosterService.RequestSwapAsync |
| POST `/api/roster/swaps/{id:guid}/accept` | RosterView | RosteringModule.Id | RosterService.StaffForUserAsync, RosterService.AcceptSwapAsync |
| POST `/api/roster/swaps/{id:guid}/decide` | RosterView | RosteringModule.Id | RosterService.StaffForUserAsync, RosterService.DecideSwapAsync |
| GET `/api/roster/templates` | RosterManage | RosteringModule.Id | RosterService.TemplatesAsync |
| POST `/api/roster/templates` | RosterManage | RosteringModule.Id | RosterService.SaveTemplateAsync |
| POST `/api/roster/templates/generate` | RosterManage | RosteringModule.Id | RosterService.GenerateAsync |
| POST `/api/s/{token}/document` | public | ESignModule.Id | ESignService.OpenByTokenAsync, DocumentService.OpenAsync |
| POST `/api/s/{token}/open` | public | ESignModule.Id | ESignService.OpenByTokenAsync |
| POST `/api/s/{token}/sign` | public | ESignModule.Id | ESignService.OpenByTokenAsync, ESignService.SignAsync |
| GET `/api/safeguarding/actions` | SgAny | SafeguardingModule.Id | SafetyEndpoints.cs |
| GET `/api/safeguarding/due` | SgAny | SafeguardingModule.Id | SafeguardingService.DueAsync |
| GET `/api/safeguarding/patients/{id:guid}` | SgAny | SafeguardingModule.Id | SafeguardingService.ForPatientAsync |
| GET `/api/safeguarding/report` | SgManage | SafeguardingModule.Id | SafeguardingService.ReportAsync |
| GET `/api/safeguarding/restraints` | RestraintAny | SafeguardingModule.Id | RestraintService.ListAsync |
| POST `/api/safeguarding/restraints` | SgRestraint | SafeguardingModule.Id | RestraintService.StartAsync |
| POST `/api/safeguarding/restraints/download` | SgManage | SafeguardingModule.Id | RestraintService.ListAsync, SecureExportService.ExportAsync |
| GET `/api/safeguarding/restraints/report` | SgManage | SafeguardingModule.Id | RestraintService.ReportAsync |
| POST `/api/safeguarding/restraints/{id:guid}/checks` | SgRestraint | SafeguardingModule.Id | RestraintService.CheckAsync |
| POST `/api/safeguarding/restraints/{id:guid}/debrief` | RestraintAny | SafeguardingModule.Id | RestraintService.DebriefAsync |
| POST `/api/safeguarding/restraints/{id:guid}/end` | SgRestraint | SafeguardingModule.Id | RestraintService.EndAsync |
| POST `/api/safeguarding/screens` | SgScreen | SafeguardingModule.Id | SafeguardingService.RecordAsync |
| GET `/api/safeguarding/settings` | SgAny | SafeguardingModule.Id | SafeguardingService.SettingsAsync |
| PUT `/api/safeguarding/settings` | SgManage | SafeguardingModule.Id | SafeguardingService.SaveSettingsAsync |
| GET `/api/scribe/accuracy` | ScribeAny | ScribeModule.Id | ScribeService.AccuracyAsync |
| POST `/api/scribe/consent` | ScribeUse | ScribeModule.Id | ScribeService.RecordConsentAsync |
| GET `/api/scribe/consent/{patientId:guid}` | ScribeUse | ScribeModule.Id | ScribeService.StandingConsentAsync |
| POST `/api/scribe/consent/{patientId:guid}/withdraw` | ScribeUse | ScribeModule.Id | ScribeService.WithdrawAsync |
| POST `/api/scribe/dictate` | ScribeUse | ScribeModule.Id | ScribeService.EnginesAsync, ScribeService.DictionaryAsync, ScribeService.DictationAsync |
| GET `/api/scribe/dictionary` | ScribeAny | ScribeModule.Id | ScribeService.DictionaryAsync |
| POST `/api/scribe/dictionary` | ScribeManage | ScribeModule.Id | ScribeService.SaveTermAsync |
| DELETE `/api/scribe/dictionary/{id:guid}` | ScribeManage | ScribeModule.Id | ScribeService.DeleteTermAsync |
| PUT `/api/scribe/dictionary/{id:guid}` | ScribeManage | ScribeModule.Id | ScribeService.SaveTermAsync |
| POST `/api/scribe/inbound` | public | ScribeModule.Id | ScribeService.InboundTokenOkAsync, ScribeService.ExternalDraftAsync |
| GET `/api/scribe/sessions` | ScribeUse | ScribeModule.Id | ScribeService.SessionsAsync |
| POST `/api/scribe/sessions` | ScribeUse | ScribeModule.Id | ScribeService.StartAsync |
| GET `/api/scribe/sessions/{id:guid}` | ScribeUse | ScribeModule.Id | ScribeEndpoints.cs |
| POST `/api/scribe/sessions/{id:guid}/audio/{seq:int}` | ScribeUse | ScribeModule.Id | ScribeService.AppendAudioAsync |
| POST `/api/scribe/sessions/{id:guid}/check` | ScribeUse | ScribeModule.Id | ScribeService.HighlightsAsync |
| POST `/api/scribe/sessions/{id:guid}/discard` | ScribeUse | ScribeModule.Id | ScribeService.DiscardAsync |
| POST `/api/scribe/sessions/{id:guid}/draft` | ScribeUse | ScribeModule.Id | ScribeService.FindAsync, ScribeService.SegmentsAsync, ScribeService.TemplatesAsync |
| POST `/api/scribe/sessions/{id:guid}/paste` | ScribeUse | ScribeModule.Id | ScribeService.FindAsync, ScribeService.ExternalDraftAsync |
| POST `/api/scribe/sessions/{id:guid}/recording` | ScribeUse | ScribeModule.Id | ScribeService.UploadRecordingAsync |
| POST `/api/scribe/sessions/{id:guid}/sign` | ScribeUse | ScribeModule.Id | ScribeEndpoints.cs |
| PUT `/api/scribe/sessions/{id:guid}/speaker` | ScribeUse | ScribeModule.Id | ScribeService.SetSpeakerAsync |
| POST `/api/scribe/sessions/{id:guid}/stop` | ScribeUse | ScribeModule.Id | ScribeService.StopAsync |
| POST `/api/scribe/sessions/{id:guid}/transcribe` | ScribeUse | ScribeModule.Id | ScribeService.FindAsync, ScribeService.EnginesAsync, ScribeService.AudioAsync |
| GET `/api/scribe/settings` | ScribeManage | ScribeModule.Id | AudioStore.Check, ScribeService.SettingsAsync |
| PUT `/api/scribe/settings` | ScribeManage | ScribeModule.Id | ScribeService.SaveSettingsAsync |
| POST `/api/scribe/settings/token` | ScribeManage | ScribeModule.Id | ScribeService.NewInboundTokenAsync |
| GET `/api/scribe/status` | ScribeUse | ScribeModule.Id | ScribeService.SettingsAsync |
| GET `/api/scribe/templates` | ScribeAny | ScribeModule.Id | ScribeService.TemplatesAsync |
| POST `/api/scribe/templates` | ScribeManage | ScribeModule.Id | ScribeService.SaveTemplateAsync |
| PUT `/api/scribe/templates/{id:guid}` | ScribeManage | ScribeModule.Id | ScribeService.SaveTemplateAsync |
| POST `/api/scribe/templates/{id:guid}/approve` | ScribeApprove | ScribeModule.Id | ScribeService.ApproveTemplateAsync |
| GET `/api/selfbook/bookings` | SbkAny | SelfBookModule.Id | SelfBookService.RecentBookingsAsync |
| GET `/api/selfbook/candidates` | SbkAny | SelfBookModule.Id | SelfBookService.CandidatesAsync |
| GET `/api/selfbook/clinics` | SbkAny | SelfBookModule.Id | SelfBookService.OnlineClinicsAsync, OutpatientService.ClinicsAsync |
| PUT `/api/selfbook/clinics` | SbkManage | SelfBookModule.Id | SelfBookService.SaveOnlineClinicAsync |
| DELETE `/api/selfbook/clinics/{clinicId:guid}` | SbkManage | SelfBookModule.Id | SelfBookService.RemoveOnlineClinicAsync |
| GET `/api/selfbook/freed` | SbkAny | SelfBookModule.Id | SelfBookService.FreedSlotsAsync |
| POST `/api/selfbook/offers/{id:guid}/answer` | SbkBook | SelfBookModule.Id | SelfBookService.AnswerAsync |
| POST `/api/selfbook/rooms/book` | SbkRooms | SelfBookModule.Id | SelfBookService.BookAsync |
| GET `/api/selfbook/rooms/slots` | SbkRooms | SelfBookModule.Id | SelfBookService.SlotsAsync |
| GET `/api/selfbook/settings` | SbkAll | SelfBookModule.Id | SelfBookService.SettingsAsync |
| PUT `/api/selfbook/settings` | SbkManage | SelfBookModule.Id | SelfBookService.SaveSettingsAsync |
| GET `/api/selfbook/shortnotice` | SbkAny | SelfBookModule.Id | SelfBookService.ShortNoticeAsync |
| POST `/api/selfbook/shortnotice` | SbkBook | SelfBookModule.Id | SelfBookService.AddShortNoticeAsync |
| POST `/api/selfbook/shortnotice/{id:guid}/offer` | SbkBook | SelfBookModule.Id | SelfBookService.OfferAsync |
| GET `/api/selfbook/shortnotice/{id:guid}/offers` | SbkAny | SelfBookModule.Id | SelfBookService.OffersAsync |
| POST `/api/selfbook/shortnotice/{id:guid}/remove` | SbkBook | SelfBookModule.Id | SelfBookService.RemoveShortNoticeAsync |
| GET `/api/services/diets` | SvcAny | ServicesModule.Id | DietService.ForPatientAsync, DietService.CurrentAsync |
| POST `/api/services/diets` | ask | ServicesModule.Id | DietService.OrderAsync |
| POST `/api/services/diets/meallist` | SvcAny | ServicesModule.Id | SecureExportService.ExportAsync, DietService.MealListCsvAsync |
| POST `/api/services/diets/{id:guid}/end` | ask | ServicesModule.Id | DietService.EndAsync |
| GET `/api/services/handovers` | SvcAny | ServicesModule.Id | TransportService.HandoversAsync |
| POST `/api/services/handovers` | ask | ServicesModule.Id | TransportService.ArriveAsync |
| POST `/api/services/handovers/{id:guid}/done` | ask | ServicesModule.Id | TransportService.HandedOverAsync |
| GET `/api/services/items` | SvcAny | ServicesModule.Id | SupplyService.ItemsAsync |
| PUT `/api/services/items` | SvcManage | ServicesModule.Id | SupplyService.SaveItemAsync |
| POST `/api/services/items/import` | SvcManage | ServicesModule.Id | SupplyService.ImportItemsAsync |
| GET `/api/services/jobs` | SvcAny | ServicesModule.Id | BedCleaningLink.SyncAsync, JobService.ListAsync |
| POST `/api/services/jobs` | either | ServicesModule.Id | JobService.RequestAsync |
| GET `/api/services/jobs/stats` | SvcAny | ServicesModule.Id | JobService.StatsAsync |
| POST `/api/services/jobs/{id:guid}/assign` | work | ServicesModule.Id | JobService.AssignAsync |
| POST `/api/services/jobs/{id:guid}/cancel` | either | ServicesModule.Id | JobService.CancelAsync |
| POST `/api/services/jobs/{id:guid}/done` | work | ServicesModule.Id | JobService.DoneAsync, BedCleaningLink.AfterDoneAsync |
| POST `/api/services/jobs/{id:guid}/start` | work | ServicesModule.Id | JobService.StartAsync |
| GET `/api/services/meta` | SvcAny | ServicesModule.Id | JobService.SettingsAsync, SupplyService.StoresAsync |
| PUT `/api/services/pars` | SvcManage | ServicesModule.Id | SupplyService.SetParAsync |
| GET `/api/services/requisitions` | SvcAny | ServicesModule.Id | SupplyService.RequisitionsAsync |
| POST `/api/services/requisitions` | either | ServicesModule.Id | SupplyService.RequestAsync |
| POST `/api/services/requisitions/picklist` | work | ServicesModule.Id | SecureExportService.ExportAsync, SupplyService.PickListCsvAsync |
| POST `/api/services/requisitions/{id:guid}/cancel` | either | ServicesModule.Id | SupplyService.CancelAsync |
| POST `/api/services/requisitions/{id:guid}/deliver` | work | ServicesModule.Id | SupplyService.DeliverAsync |
| POST `/api/services/requisitions/{id:guid}/pick` | work | ServicesModule.Id | SupplyService.PickAsync |
| PUT `/api/services/settings` | SvcManage | ServicesModule.Id | JobService.SaveSettingsAsync |
| PUT `/api/services/stores` | SvcManage | ServicesModule.Id | SupplyService.SaveStoreAsync |
| POST `/api/services/stores/{id:guid}/count` | either | ServicesModule.Id | SupplyService.CountAsync |
| GET `/api/services/stores/{id:guid}/pars` | SvcAny | ServicesModule.Id | SupplyService.ParsAsync |
| GET `/api/services/transport` | SvcAny | ServicesModule.Id | TransportService.ListAsync |
| POST `/api/services/transport` | ask | ServicesModule.Id | TransportService.RequestAsync |
| POST `/api/services/transport/{id:guid}/arrived` | either | ServicesModule.Id | TransportService.MoveAsync |
| POST `/api/services/transport/{id:guid}/book` | either | ServicesModule.Id | TransportService.BookAsync |
| POST `/api/services/transport/{id:guid}/cancel` | either | ServicesModule.Id | TransportService.CancelAsync |
| POST `/api/services/transport/{id:guid}/collected` | either | ServicesModule.Id | TransportService.MoveAsync |
| GET `/api/setup/status` | public |  | Program.cs |
| GET `/api/staffapp/conversations` | any | StaffAppModule.Id | StaffAppService.MineAsync |
| POST `/api/staffapp/conversations` | StaffAppUse | StaffAppModule.Id | StaffAppService.StartAsync |
| GET `/api/staffapp/conversations/{id:guid}` | any | StaffAppModule.Id | StaffAppService.ReadAsync |
| POST `/api/staffapp/conversations/{id:guid}/messages` | StaffAppUse | StaffAppModule.Id | StaffAppService.PostAsync |
| GET `/api/staffapp/oncall` | any | StaffAppModule.Id | StaffAppService.RotaAsync |
| POST `/api/staffapp/oncall` | StaffAppRota | StaffAppModule.Id | StaffAppService.SetOnCallAsync |
| POST `/api/staffapp/pages` | StaffAppUse | StaffAppModule.Id | StaffAppService.PageAsync |
| GET `/api/staffapp/pages/mine` | any | StaffAppModule.Id | StaffAppService.MyPagesAsync |
| GET `/api/staffapp/pages/recent` | StaffAppRota | StaffAppModule.Id | StaffAppService.RecentPagesAsync |
| POST `/api/staffapp/pages/{id:guid}/ack` | StaffAppUse | StaffAppModule.Id | StaffAppService.AckAsync |
| GET `/api/staffapp/staff` | any | StaffAppModule.Id | AppsEndpoints.cs |
| GET `/api/staffapp/summary` | any | StaffAppModule.Id | StaffAppService.MyPagesAsync, StaffAppService.UnreadAsync |
| GET `/api/staffhealth/due` | ShManage | StaffHealthModule.Id | StaffHealthService.DueAsync |
| POST `/api/staffhealth/exposures` | ShManage | StaffHealthModule.Id | StaffHealthService.ReportExposureAsync |
| POST `/api/staffhealth/exposures/{id:guid}/close` | ShManage | StaffHealthModule.Id | StaffHealthService.CloseExposureAsync |
| POST `/api/staffhealth/fittests` | ShManage | StaffHealthModule.Id | StaffHealthService.AddFitTestAsync |
| POST `/api/staffhealth/followups/{id:guid}/done` | ShManage | StaffHealthModule.Id | StaffHealthService.FollowUpDoneAsync |
| GET `/api/staffhealth/me` | ShAny | StaffHealthModule.Id | StaffHealthService.RecordAsync |
| POST `/api/staffhealth/me/exposure` | ShAny | StaffHealthModule.Id | StaffHealthService.ReportExposureAsync |
| GET `/api/staffhealth/people` | ShManage | StaffHealthModule.Id | EquityEndpoints.cs |
| GET `/api/staffhealth/staff` | ShManage | StaffHealthModule.Id | StaffHealthService.StaffAsync |
| GET `/api/staffhealth/staff/{key}` | ShManage | StaffHealthModule.Id | StaffHealthService.RecordAsync |
| POST `/api/staffhealth/vaccinations` | ShManage | StaffHealthModule.Id | StaffHealthService.AddVaccinationAsync |
| GET `/api/studies/` | StdAny | StudiesModule.Id | StudyService.ListAsync |
| POST `/api/studies/` | StdManage | StudiesModule.Id | StudyService.SaveAsync |
| POST `/api/studies/approvals` | StdManage | StudiesModule.Id | StudyService.SaveApprovalAsync |
| GET `/api/studies/banner/{patientId:guid}` | PatientView | StudiesModule.Id | StudyService.BannerAsync |
| POST `/api/studies/contact` | PatientEdit | StudiesModule.Id | StudyService.SetContactAsync |
| POST `/api/studies/enrol` | StdEnrolAny | StudiesModule.Id | StudyService.EnrolAsync |
| POST `/api/studies/participants/{id:guid}/end` | StdEnrolAny | StudiesModule.Id | StudyService.EndAsync |
| POST `/api/studies/participants/{id:guid}/reconsent` | StdEnrolAny | StudiesModule.Id | StudyService.ReconsentAsync |
| POST `/api/studies/publications` | StdManage | StudiesModule.Id | StudyService.SavePublicationAsync |
| GET `/api/studies/reminders` | StdAny | StudiesModule.Id | StudyService.RemindersAsync |
| POST `/api/studies/screen` | StdEnrolAny | StudiesModule.Id | StudyService.AddToScreeningAsync |
| GET `/api/studies/sovereignty` | StdManage | StudiesModule.Id | StudyService.SovereigntyAsync |
| GET `/api/studies/{id:guid}` | StdAny | StudiesModule.Id | StudyService.GetAsync |
| GET `/api/studies/{id:guid}/candidates` | StdEnrolAny | StudiesModule.Id | StudyService.CandidatesAsync |
| GET `/api/studyvisits/` | StvAny | StudyVisitsModule.Id | StudyVisitService.VisitsAsync |
| POST `/api/studyvisits/schedule` | StvManage | StudyVisitsModule.Id | StudyVisitService.SaveScheduleAsync |
| DELETE `/api/studyvisits/schedule/{id:guid}` | StvManage | StudyVisitsModule.Id | StudyVisitService.DeleteScheduleAsync |
| GET `/api/studyvisits/schedule/{studyId:guid}` | StvAny | StudyVisitsModule.Id | StudyVisitService.ScheduleAsync |
| GET `/api/studyvisits/split` | StvManage | StudyVisitsModule.Id | StudyVisitService.SplitAsync |
| POST `/api/studyvisits/split/download` | StvManage | StudyVisitsModule.Id | StudyVisitService.SplitAsync, SecureExportService.ExportAsync |
| GET `/api/studyvisits/whopays/{patientId:guid}` | StvWhoPays | StudyVisitsModule.Id | StudyVisitService.WhoPaysAsync |
| POST `/api/studyvisits/{id:guid}/record` | StvRecord | StudyVisitsModule.Id | StudyVisitService.RecordAsync |
| GET `/api/terminology/lookup` | any | TerminologyModule.Id | TerminologyService.LookupAsync |
| POST `/api/terminology/maps` | TermManage | TerminologyModule.Id | TerminologyService.AddMapAsync |
| GET `/api/terminology/search` | any | TerminologyModule.Id | TerminologyService.SearchAsync |
| GET `/api/terminology/systems` | any | TerminologyModule.Id | TerminologyService.SystemsAsync |
| POST `/api/terminology/systems` | TermManage | TerminologyModule.Id | TerminologyService.SaveSystemAsync |
| POST `/api/terminology/systems/{code}/import` | TermManage | TerminologyModule.Id | TerminologyService.ImportConceptsAsync |
| GET `/api/terminology/translate` | any | TerminologyModule.Id | TerminologyService.TranslateAsync |
| GET `/api/terminology/validate` | any | TerminologyModule.Id | TerminologyService.ValidateAsync |
| GET `/api/terminology/valuesets` | any | TerminologyModule.Id | TerminologyService.ValueSetsAsync |
| POST `/api/terminology/valuesets` | TermManage | TerminologyModule.Id | TerminologyService.SaveValueSetAsync |
| GET `/api/terminology/valuesets/expand` | any | TerminologyModule.Id | TerminologyService.ExpandAsync |
| GET `/api/theatre/appointments` | TheatreView | TheatreModule.Id | TheatreService.AppointmentsAsync |
| POST `/api/theatre/appointments` | TheatreBook | TheatreModule.Id | TheatreService.BookAppointmentAsync |
| POST `/api/theatre/appointments/{id:guid}/status` | TheatreBook | TheatreModule.Id | TheatreService.UpdateAppointmentAsync |
| POST `/api/theatre/bookings` | TheatreBook | TheatreModule.Id | TheatreService.BookAsync |
| GET `/api/theatre/bookings/{id:guid}` | TheatreView | TheatreModule.Id | TheatreService.BookingWithSessionAsync, HospitalService.AllowedLocationsAsync |
| PUT `/api/theatre/bookings/{id:guid}/details` | TheatreBook | TheatreModule.Id | TheatreService.UpdateDetailsAsync |
| POST `/api/theatre/bookings/{id:guid}/status` | TheatreBook | TheatreModule.Id | TheatreService.SetStatusAsync |
| GET `/api/theatre/calendar` | TheatreView | TheatreModule.Id | BrightPAS.Core.Organisation.OrganisationService.CliniciansAsync, TheatreService.SessionsAsync, TheatreService.AppointmentsAsync |
| GET `/api/theatre/checklist-items` | TheatreView | TheatreModule.Id | ModuleEndpoints.cs |
| POST `/api/theatre/lists/pdf` | TheatreView | TheatreModule.Id | TheatreService.SessionsAsync, BrightPAS.Web.Security.SecureExportService.ExportPdfAsync |
| GET `/api/theatre/locations` | TheatreView | TheatreModule.Id | TheatreService.BookableLocationsAsync |
| GET `/api/theatre/myday` | TheatreView | TheatreModule.Id | TheatreService.SessionsAsync, TheatreService.AppointmentsAsync |
| GET `/api/theatre/patients/{patientId:guid}` | TheatreView | TheatreModule.Id | TheatreService.PatientBookingsAsync |
| GET `/api/theatre/sessions` | TheatreView | TheatreModule.Id | TheatreService.SessionsAsync, HospitalService.AllowedLocationsAsync |
| POST `/api/theatre/sessions` | TheatreManage | TheatreModule.Id | TheatreService.CreateSessionAsync |
| POST `/api/theatre/sessions/{id:guid}/cancel` | TheatreManage | TheatreModule.Id | TheatreService.CancelSessionAsync |
| POST `/api/theatre/sessions/{id:guid}/order` | TheatreBook | TheatreModule.Id | TheatreService.ReorderAsync |
| GET `/api/theatre/templates` | TheatreManage | TheatreModule.Id | TheatreService.TemplatesAsync |
| POST `/api/theatre/templates` | TheatreManage | TheatreModule.Id | TheatreService.SaveTemplateAsync |
| POST `/api/theatre/templates/generate` | TheatreManage | TheatreModule.Id | TheatreService.GenerateFromTemplatesAsync |
| POST `/api/theatreutil/delays` | TuAny | TheatreUtilModule.Id | TheatreUtilService.RecordDelayAsync |
| POST `/api/theatreutil/download` | TuAny | TheatreUtilModule.Id | TheatreUtilService.SummaryAsync, SecureExportService.ExportAsync |
| GET `/api/theatreutil/lists` | TuAny | TheatreUtilModule.Id | TheatreUtilService.ListsAsync |
| GET `/api/theatreutil/sessions/{id:guid}/delays` | TuAny | TheatreUtilModule.Id | TheatreUtilService.DelaysAsync |
| POST `/api/theatreutil/sessions/{id:guid}/order` | TuManage | TheatreUtilModule.Id | TheatreUtilService.ApplyOrderAsync |
| GET `/api/theatreutil/sessions/{id:guid}/suggest` | TuAny | TheatreUtilModule.Id | TheatreUtilService.SuggestAsync |
| GET `/api/theatreutil/settings` | TuAny | TheatreUtilModule.Id | TheatreUtilService.SettingsAsync |
| PUT `/api/theatreutil/settings` | TuManage | TheatreUtilModule.Id | TheatreUtilService.SaveSettingsAsync |
| GET `/api/theatreutil/summary` | TuAny | TheatreUtilModule.Id | TheatreUtilService.SummaryAsync |
| GET `/api/training/admin/courses` | LmsManage | TrainingModule.Id | TrainingService.CoursesAsync |
| POST `/api/training/admin/courses` | LmsManage | TrainingModule.Id | TrainingService.SaveAsync |
| GET `/api/training/admin/matrix` | LmsManage | TrainingModule.Id | TrainingService.MatrixAsync |
| POST `/api/training/admin/starter` | LmsManage | TrainingModule.Id | TrainingService.StarterAsync |
| GET `/api/training/admin/suite-settings` | LmsManage | TrainingModule.Id | TrainingSuiteService.SettingsAsync |
| PUT `/api/training/admin/suite-settings` | LmsManage | TrainingModule.Id | TrainingSuiteService.SaveSettingsAsync |
| GET `/api/training/admin/team` | LmsManage | TrainingModule.Id | TrainingService.MineAsync, TrainingSuiteService.TeamAsync, TrainingSuiteService.AttemptsAsync |
| POST `/api/training/attempts/{id:guid}/finish` | LmsLearn | TrainingModule.Id | TrainingSuiteService.FinishTestAsync |
| GET `/api/training/attempts/{id:guid}/tasks` | LmsLearn | TrainingModule.Id | TrainingSuiteService.AttemptAsync |
| GET `/api/training/certificates` | LmsLearn | TrainingModule.Id | TrainingSuiteService.CertificatesAsync |
| POST `/api/training/certificates/{id:guid}/pdf` | LmsLearn | TrainingModule.Id | TrainingSuiteService.AttemptAsync, BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync, SecureExportService.ExportPdfAsync |
| GET `/api/training/courses` | LmsLearn | TrainingModule.Id | TrainingService.MineAsync |
| GET `/api/training/courses/{id:guid}` | LmsLearn | TrainingModule.Id | TrainingService.CourseAsync |
| POST `/api/training/courses/{id:guid}` | LmsLearn | TrainingModule.Id | TrainingService.SubmitAsync |
| GET `/api/training/path` | LmsLearn | TrainingModule.Id | TrainingSuiteService.PathAsync, TrainingService.MineAsync |
| GET `/api/training/tests` | LmsLearn | TrainingModule.Id | TrainingSuiteService.CertificatesAsync |
| POST `/api/training/tests/{key}/start` | LmsLearn | TrainingModule.Id | TrainingSuiteService.StartTestAsync |
| GET `/api/training/tutorials` | LmsLearn | TrainingModule.Id | AdoptionEndpoints.cs |
| GET `/api/training/tutorials/{key}` | LmsLearn | TrainingModule.Id | AdoptionEndpoints.cs |
| POST `/api/training/tutorials/{key}/runs` | LmsLearn | TrainingModule.Id | TrainingSuiteService.RecordRunAsync |
| GET `/api/triage/anaesthetists` | TriageAny | TriageModule.Id | ReviewService.AnaesthetistsAsync |
| GET `/api/triage/assessments/{id:guid}` | TriageAny | TriageModule.Id | TriageService.GetAsync |
| POST `/api/triage/assessments/{id:guid}/inputs` | TriageAssess | TriageModule.Id | TriageService.GetAsync, TriageService.RunAsync |
| POST `/api/triage/assessments/{id:guid}/sign-off` | TriageAssess | TriageModule.Id | TriageService.SignOffAsync |
| GET `/api/triage/bookings` | TriageAny | TriageModule.Id | TriageService.ForBookingsAsync |
| GET `/api/triage/meta` | TriageAny | TriageModule.Id | TriageEndpoints.cs |
| GET `/api/triage/patients/{patientId:guid}` | TriageAny | TriageModule.Id | TriageService.HistoryAsync |
| GET `/api/triage/report` | TriageAny | TriageModule.Id | TriageService.ReportAsync |
| GET `/api/triage/reviews` | TriageAny | TriageModule.Id | ReviewService.ListAsync |
| POST `/api/triage/reviews` | TriageAssess | TriageModule.Id | ReviewService.BookAsync |
| POST `/api/triage/reviews/{id:guid}/finish` | TriageAssess | TriageModule.Id | ReviewService.FinishAsync |
| GET `/api/triage/rulesets` | TriageAny | TriageModule.Id | TriageRulesService.ListAsync |
| POST `/api/triage/rulesets/example` | TriageRules | TriageModule.Id | TriageRulesService.SeedExampleAsync |
| DELETE `/api/triage/rulesets/{id:guid}` | TriageRules | TriageModule.Id | TriageRulesService.DeleteDraftAsync |
| GET `/api/triage/rulesets/{id:guid}` | TriageAny | TriageModule.Id | TriageRulesService.GetAsync |
| PUT `/api/triage/rulesets/{id:guid}` | TriageRules | TriageModule.Id | TriageRulesService.SaveDraftAsync |
| POST `/api/triage/rulesets/{id:guid}/approve` | TriageApprove | TriageModule.Id | TriageRulesService.ApproveAsync |
| POST `/api/triage/rulesets/{id:guid}/copy` | TriageRules | TriageModule.Id | TriageRulesService.CopyAsync |
| POST `/api/triage/run` | TriageAssess | TriageModule.Id | TriageService.RunAsync |
| GET `/api/triage/settings` | TriageAny | TriageModule.Id | TriageService.SettingsAsync |
| PUT `/api/triage/settings` | TriageRules | TriageModule.Id | TriageService.SaveSettingsAsync |
| GET `/api/triage/worklist` | TriageAny | TriageModule.Id | TriageService.WorklistAsync |
| GET `/api/trialmeds/accountability` | TmedAny | TrialMedsModule.Id | TrialMedService.AccountabilityAsync |
| POST `/api/trialmeds/excursions` | TmedManage | TrialMedsModule.Id | TrialMedService.ExcursionAsync |
| GET `/api/trialmeds/kits` | TmedAny | TrialMedsModule.Id | TrialMedService.KitsAsync |
| POST `/api/trialmeds/kits/{id:guid}/destroy` | TmedManage | TrialMedsModule.Id | TrialMedService.DestroyAsync |
| POST `/api/trialmeds/kits/{id:guid}/dispense` | TmedWork | TrialMedsModule.Id | TrialMedService.DispenseAsync |
| POST `/api/trialmeds/kits/{id:guid}/return` | TmedWork | TrialMedsModule.Id | TrialMedService.ReturnAsync |
| POST `/api/trialmeds/kits/{id:guid}/unblind` | TmedUnblind | TrialMedsModule.Id | TrialMedService.UnblindAsync |
| GET `/api/trialmeds/participants` | TmedWork | TrialMedsModule.Id | Research2Endpoints.cs |
| POST `/api/trialmeds/receive` | TmedManage | TrialMedsModule.Id | TrialMedService.ReceiveAsync |
| POST `/api/trialmeds/release` | TmedManage | TrialMedsModule.Id | TrialMedService.ReleaseAsync |
| GET `/api/trialmeds/studies` | TmedAny | TrialMedsModule.Id | Research2Endpoints.cs |
| GET `/api/trialmeds/unblindings` | TmedAny | TrialMedsModule.Id | TrialMedService.UnblindingsAsync |
| GET `/api/trialsafety/` | TsafAny | TrialSafetyModule.Id | AdverseEventService.ListAsync |
| POST `/api/trialsafety/` | TsafWrite | TrialSafetyModule.Id | AdverseEventService.RecordAsync |
| GET `/api/trialsafety/participants` | TsafWrite | TrialSafetyModule.Id | Research2Endpoints.cs |
| GET `/api/trialsafety/studies` | TsafAny | TrialSafetyModule.Id | Research2Endpoints.cs |
| GET `/api/trialsafety/{id:guid}` | TsafAny | TrialSafetyModule.Id | AdverseEventService.FindAsync |
| POST `/api/trialsafety/{id:guid}/cioms` | TsafReport | TrialSafetyModule.Id | SecureExportService.ExportPdfAsync |
| POST `/api/trialsafety/{id:guid}/cioms/email` | TsafReport | TrialSafetyModule.Id | BrightPAS.Modules.Reminders.ReminderService.SettingsAsync, AdverseEventService.ReportAsync |
| POST `/api/trialsafety/{id:guid}/drug` | TsafWrite | TrialSafetyModule.Id | AdverseEventService.DrugAsync |
| POST `/api/trialsafety/{id:guid}/outcome` | TsafWrite | TrialSafetyModule.Id | AdverseEventService.OutcomeAsync |
| POST `/api/trialsafety/{id:guid}/reports` | TsafReport | TrialSafetyModule.Id | AdverseEventService.ReportAsync |
| GET `/api/trialsafety/{id:guid}/text` | TsafAny | TrialSafetyModule.Id | AdverseEventService.ReportTextAsync |
| GET `/api/visitors/current` | VisAny | VisitorsModule.Id | VisitorService.CurrentAsync |
| PUT `/api/visitors/rules` | VisManage | VisitorsModule.Id | VisitorService.SaveRuleAsync |
| POST `/api/visitors/trace` | VisManage | VisitorsModule.Id | VisitorService.TraceAsync, SecureExportService.ExportAsync |
| POST `/api/visitors/visits` | VisDesk | VisitorsModule.Id | VisitorService.SignInAsync |
| POST `/api/visitors/visits/{id:guid}/out` | VisDesk | VisitorsModule.Id | VisitorService.SignOutAsync |
| GET `/api/visitors/wards` | VisAny | VisitorsModule.Id | VisitorService.WardsAsync |
| GET `/api/waitlist/` | ReferralsView | ReferralsModule.Id | ReferralService.SyncWithTheatreAsync, ReferralService.WaitlistAsync |
| POST `/api/waitlist/` | ReferralsManage | ReferralsModule.Id | ReferralService.AddToWaitlistAsync |
| POST `/api/waitlist/export` | ReferralsManage | ReferralsModule.Id | ReferralService.WaitlistAsync, BrightPAS.Web.Security.SecureExportService.ExportPdfAsync, ReferralService.ExportCsvAsync |
| POST `/api/waitlist/nbrs/check` | ReferralsManage | ReferralsModule.Id | ReferralService.NbrsExtractAsync |
| GET `/api/waitlist/nbrs/codes` | ReferralsManage | ReferralsModule.Id | ReferralService.SettingsAsync |
| PUT `/api/waitlist/nbrs/codes` | ReferralsTriage | ReferralsModule.Id | ReferralService.UpdateNbrsCodesAsync |
| POST `/api/waitlist/nbrs/export` | ReferralsManage | ReferralsModule.Id | ReferralService.NbrsExtractAsync, BrightPAS.Web.Security.SecureExportService.ExportAsync |
| PUT `/api/waitlist/{id:guid}` | ReferralsManage | ReferralsModule.Id | ReferralService.UpdateEntryAsync |
| POST `/api/waitlist/{id:guid}/book` | ReferralsManage | ReferralsModule.Id | ReferralService.BookAsync |
| POST `/api/waitlist/{id:guid}/hold` | ReferralsManage | ReferralsModule.Id | ReferralService.HoldAsync |
| POST `/api/waitlist/{id:guid}/remove` | ReferralsManage | ReferralsModule.Id | ReferralService.RemoveAsync |
| GET `/api/wardaudits/actions` | WaManage | WardAuditsModule.Id | WardAuditService.OpenActionsAsync |
| POST `/api/wardaudits/actions/{id:guid}/done` | WaManage | WardAuditsModule.Id | WardAuditService.DoneActionAsync |
| POST `/api/wardaudits/export/handhygiene` | WaManage | WardAuditsModule.Id | WardAuditService.HandHygieneCsvAsync, SecureExportService.ExportAsync |
| GET `/api/wardaudits/runs` | WaAny | WardAuditsModule.Id | WardAuditService.RunsAsync |
| POST `/api/wardaudits/runs` | WaAudit | WardAuditsModule.Id | WardAuditService.StartAsync |
| GET `/api/wardaudits/runs/{id:guid}` | WaAny | WardAuditsModule.Id | WardAuditService.DetailAsync |
| POST `/api/wardaudits/runs/{id:guid}/finish` | WaAudit | WardAuditsModule.Id | WardAuditService.DetailAsync, WardAuditService.FinishAsync |
| GET `/api/wardaudits/summary` | WaManage | WardAuditsModule.Id | WardAuditService.SummaryAsync |
| GET `/api/wardaudits/templates` | WaAny | WardAuditsModule.Id | EquityEndpoints.cs |
| GET `/api/warehouse/` | any | WarehouseModule.Id | WarehouseService.SettingsAsync, WarehouseService.SummaryAsync, WarehouseService.LoadsAsync |
| GET `/api/warehouse/connection/{tool}` | any | WarehouseModule.Id | InsightEndpoints.cs |
| GET `/api/warehouse/facts` | any | WarehouseModule.Id | WarehouseService.FactsAsync |
| POST `/api/warehouse/load` | DwManage | WarehouseModule.Id | WarehouseService.LoadAsync |
| PUT `/api/warehouse/settings` | DwManage | WarehouseModule.Id | WarehouseService.SaveSettingsAsync |
| POST `/complete` | see code |  | FirstAdminService.CompleteAsync |
| GET `/dicomweb/studies` | DcmAny | DicomModule.Id | DicomNodeService.SettingsAsync |
| POST `/dicomweb/studies` | use | DicomModule.Id | ImagingService.StoreAsync, DicomNodeService.LogAsync |
| GET `/dicomweb/studies/{study}` | DcmAny | DicomModule.Id | DicomEndpoints.cs |
| GET `/dicomweb/studies/{study}/metadata` | DcmAny | DicomModule.Id | DicomEndpoints.cs |
| GET `/dicomweb/studies/{study}/series` | DcmAny | DicomModule.Id | DicomNodeService.SettingsAsync |
| GET `/dicomweb/studies/{study}/series/{series}` | DcmAny | DicomModule.Id | DicomEndpoints.cs |
| GET `/dicomweb/studies/{study}/series/{series}/instances` | DcmAny | DicomModule.Id | DicomNodeService.SettingsAsync |
| GET `/dicomweb/studies/{study}/series/{series}/instances/{sop}` | DcmAny | DicomModule.Id | DicomEndpoints.cs |
| GET `/dicomweb/studies/{study}/series/{series}/instances/{sop}/rendered` | DcmAny | DicomModule.Id | ImagingService.RenderAsync |
| GET `/fhir/r4/.well-known/smart-configuration` | public |  | FhirServer.EnabledAsync |
| POST `/fhir/r4/auth/token` | public |  | FhirServer.EnabledAsync, FhirServer.TokenAsync |
| GET `/fhir/r4/metadata` | public |  | FhirServer.EnabledAsync, FhirServer.Capability |
| GET `/fhir/r4/{type}` | public |  | FhirServer.SearchAsync |
| GET `/fhir/r4/{type}/{id}` | public |  | FhirServer.ReadAsync |
| GET `/health` | public |  | Program.cs |
| GET `/health/ready` | public |  | ResilienceEndpoints.cs |
| GET `/metrics` | public |  | MetricsService.CheckTokenAsync, MetricsService.CollectAsync |
| GET `/scim/v2/Groups` | public |  | ScimService.ListGroupsAsync |
| POST `/scim/v2/Groups` | public |  | AccessEndpoints.cs |
| DELETE `/scim/v2/Groups/{id:guid}` | public |  | AccessEndpoints.cs |
| GET `/scim/v2/Groups/{id:guid}` | public |  | ScimService.GetGroupAsync |
| PATCH `/scim/v2/Groups/{id:guid}` | public |  | ScimService.PatchGroupAsync |
| GET `/scim/v2/ResourceTypes` | public |  | AccessEndpoints.cs |
| GET `/scim/v2/ServiceProviderConfig` | public |  | AccessEndpoints.cs |
| GET `/scim/v2/Users` | public |  | ScimService.ListUsersAsync |
| POST `/scim/v2/Users` | public |  | ScimService.CreateUserAsync |
| DELETE `/scim/v2/Users/{id:guid}` | public |  | ScimService.DeleteUserAsync |
| GET `/scim/v2/Users/{id:guid}` | public |  | ScimService.GetUserAsync |
| PATCH `/scim/v2/Users/{id:guid}` | public |  | ScimService.PatchUserAsync |
| PUT `/scim/v2/Users/{id:guid}` | public |  | ScimService.ReplaceUserAsync |
| POST `/start` | see code |  | FirstAdminService.StartAsync |
