# BrightPAS.Modules.Referrals

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Referrals & waitlist module. Referral intake and triage, the surgical waitlist, and booking theatre from the waitlist.

## [ReferralService.cs](../../src/Modules/BrightPAS.Modules.Referrals/ReferralService.cs)

| Name | Kind | Note |
|---|---|---|
| NewReferral | record | Request body for POST /api/referrals/. |
| TriageDecision | record | Accept (add to the waitlist) or decline a referral. |
| NewWaitlistEntry | record | Request body for POST /api/waitlist/. |
| WaitlistUpdate | record | Request body for PUT /api/waitlist/{id:guid}. |
| ReferralRow | record | Returned by ReferralService.ReferralsAsync. |
| WaitlistRow | record | Returned by ReferralService.WaitlistAsync. |
| ReferralService | class | Referrals, their triage and the waitlist, up to the theatre booking. |
| ReferralService.NbrsCodes | record | Input to ReferralService.UpdateNbrsCodesAsync. |

## [ReferralsModel.cs](../../src/Modules/BrightPAS.Modules.Referrals/ReferralsModel.cs)

| Name | Kind | Note |
|---|---|---|
| ReferralsModule | class | The Referrals & waitlist module. Referral intake and triage, the surgical waitlist, and booking theatre from the waitlist. |
| ReferralSource | enum | Where a referral came from. |
| Funder | enum | Who is expected to pay. Publicly funded (Health NZ outsourced) work is reportable to NBRS. |
| ServiceType | enum | Choices for NewReferral.Service, NewWaitlistEntry.Service, Referral.Service and others. |
| ReferralStatus | enum | Choices for Referral.Status. |
| Priority | enum | Clinical urgency. Target days come from ReferralSettings. |
| WaitlistStatus | enum | Choices for WaitlistEntry.Status. |
| Referral | class | A referral letter received from a GP, specialist, funder or the patient. |
| WaitlistEntry | class | A patient waiting for a procedure: created when a referral is accepted, or added directly by the specialist's team. |
| ReferralSettings | class | Target times for each priority (days from the decision to treat). Health NZ's elective target is 4 months for routine work. |
| ReferralsDbContext | class | Database tables of the Referrals & waitlist module and how they are stored (keys, lengths, indexes). |
| ReferralsDbContextFactory | class | Lets the dotnet ef tool create ReferralsDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [referrals.Referrals](../data-dictionary/referrals.md#referralsreferrals)
- [referrals.Settings](../data-dictionary/referrals.md#referralssettings)
- [referrals.Waitlist](../data-dictionary/referrals.md#referralswaitlist)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/referrals/` | ReferralsView | ReferralsModule.Id | ReferralService.ReferralsAsync |
| POST `/api/referrals/` | ReferralsManage | ReferralsModule.Id | ReferralService.CreateReferralAsync |
| GET `/api/referrals/settings` | ModulesManage | ReferralsModule.Id | ReferralService.SettingsAsync |
| PUT `/api/referrals/settings` | ModulesManage | ReferralsModule.Id | ReferralService.UpdateSettingsAsync |
| GET `/api/referrals/summary` | ReferralsView | ReferralsModule.Id | ReferralService.SyncWithTheatreAsync, ReferralService.SummaryAsync |
| POST `/api/referrals/{id:guid}/triage` | ReferralsTriage | ReferralsModule.Id | ReferralService.TriageAsync |
| POST `/api/referrals/{id:guid}/withdraw` | ReferralsManage | ReferralsModule.Id | ReferralService.WithdrawReferralAsync |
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
