# BrightPAS.Modules.Rostering

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Rostering module. Staff rosters: shifts, regular shifts, leave and hours (replaces TeamUp).

## [Rostering.cs](../../src/Modules/BrightPAS.Modules.Rostering/Rostering.cs)

| Name | Kind | Note |
|---|---|---|
| RosteringModule | class | The Rostering module. Staff rosters: shifts, regular shifts, leave and hours (replaces TeamUp). |
| StaffRole | enum | Choices for StaffMember.Role and StaffEdit.Role. |
| LeaveType | enum | Choices for Leave.Type and LeaveRequest.Type. |
| LeaveStatus | enum | Choices for Leave.Status. |
| RosterRole | class | 0.40.0: the job someone does on a shift (Scrub Nurse, Circulating Nurse, Recovery Nurse…). Admin-editable; seeded with common roles. A roster role never grants access – what a person can see comes only from their account's permissions. |
| StaffMember | class | A staff member who can be put on the roster. |
| SwapStatus | enum | Choices for SwapRequest.Status. |
| SwapRequest | class | A shift swap or give-away: requested by the rostered person, accepted by a colleague, approved by the roster manager. |
| Shift | class | A shift, or an all-day entry (e.g. office day, study day). Tentative shifts are shown striped. |
| ShiftTemplate | class | A shift that repeats. |
| Leave | class | Leave taken by a staff member. |
| RosterDbContext | class | Database tables of the Rostering module and how they are stored (keys, lengths, indexes). |
| DefaultRosterRoles | class | 0.40.0: roster roles every new installation starts with (from Tasman Day Surgery). Fixed ids so upgrades and demo data can refer to them. |
| RosterDbContextFactory | class | Lets the dotnet ef tool create RosterDbContext when a migration is made. Not used when BrightPAS runs. |
| StaffEdit | record | Request body for POST /api/roster/staff. |
| RosterRoleEdit | record | Request body for POST /api/roster/roles. |
| SwapCreate | record | Request body for POST /api/roster/swaps. |
| SwapView | record | Returned by RosterService.SwapsAsync. |
| ShiftEdit | record | Request body for POST /api/roster/shifts. |
| ShiftTemplateEdit | record | Request body for POST /api/roster/templates. |
| LeaveRequest | record | Request body for POST /api/roster/leave. |
| ShiftResult | record | Returned by RosterService.SaveShiftAsync. |
| ShiftView | record | Returned by RosterService.ShiftsAsync. |
| LeaveView | record | Returned by RosterService.LeaveAsync. |
| HoursRow | record | Returned by RosterService.HoursAsync. |
| RosterService | class | Staff roster: staff list, shifts and all-day entries, regular shifts, leave requests and approval, and rostered hours. |

## Tables

- [roster.Leave](../data-dictionary/roster.md#rosterleave)
- [roster.Roles](../data-dictionary/roster.md#rosterroles)
- [roster.Shifts](../data-dictionary/roster.md#rostershifts)
- [roster.Staff](../data-dictionary/roster.md#rosterstaff)
- [roster.Swaps](../data-dictionary/roster.md#rosterswaps)
- [roster.Templates](../data-dictionary/roster.md#rostertemplates)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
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
| GET `/api/roster/staff` | RosterView | RosteringModule.Id | RosterService.StaffAsync |
| POST `/api/roster/staff` | RosterManage | RosteringModule.Id | RosterService.SaveStaffAsync |
| GET `/api/roster/swaps` | RosterView | RosteringModule.Id | RosterService.SwapsAsync, RosterService.StaffForUserAsync |
| POST `/api/roster/swaps` | RosterView | RosteringModule.Id | RosterService.StaffForUserAsync, RosterService.RequestSwapAsync |
| POST `/api/roster/swaps/{id:guid}/accept` | RosterView | RosteringModule.Id | RosterService.StaffForUserAsync, RosterService.AcceptSwapAsync |
| POST `/api/roster/swaps/{id:guid}/decide` | RosterView | RosteringModule.Id | RosterService.StaffForUserAsync, RosterService.DecideSwapAsync |
| GET `/api/roster/templates` | RosterManage | RosteringModule.Id | RosterService.TemplatesAsync |
| POST `/api/roster/templates` | RosterManage | RosteringModule.Id | RosterService.SaveTemplateAsync |
| POST `/api/roster/templates/generate` | RosterManage | RosteringModule.Id | RosterService.GenerateAsync |
