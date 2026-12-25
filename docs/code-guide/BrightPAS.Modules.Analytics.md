# BrightPAS.Modules.Analytics

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Hospital analytics (0.63.0, ADR 0080). Daily figures across the licensed modules (patients, theatre, ED, beds, outpatients, radiology, laboratory, pharmacy, revenue, casemix) are worked out from live data once a night and kept as one number per measure per day, so trends load fast and stay the same after records change. Measures come from the host (IMeasureSource); a measure whose module is not licensed is simply not offered. Targets give each tile a green, amber or red mark; dashboards are saved per person or shared. Off unless licensed.

## [AnalyticsModel.cs](../../src/Modules/BrightPAS.Modules.Analytics/AnalyticsModel.cs)

| Name | Kind | Note |
|---|---|---|
| AnalyticsModule | class | Hospital analytics (0.63.0, ADR 0080). Daily figures across the licensed modules (patients, theatre, ED, beds, outpatients, radiology, laboratory, pharmacy, revenue, casemix) are worked out from live data once a night and kept as one number per measure per day, so trends load fast and stay the same after records change. Measures come from the host (IMeasureSource); a measure whose module is not licensed is simply not offered. Targets give each tile a green, amber or red mark; dashboards are saved per person or shared. Off unless licensed. |
| MeasureInfo | record | One figure the host can work out for a day. |
| IMeasureSource | interface | Supplied by the host: the measures available now (licensed modules only) and how to work one out for a day. |
| AnalyticsSnapshot | class | One measure's value for one day. |
| AnalyticsTarget | class | Goal for a measure. With a warning level, values between the two are amber. |
| AnalyticsDashboard | class | A dashboard built by a user. |
| AnalyticsSettings | class | Settings for analytics (one row). |
| AnalyticsDbContext | class | Database tables of the Analytics and dashboards module and how they are stored (keys, lengths, indexes). |
| AnalyticsDbContextFactory | class | Lets the dotnet ef tool create AnalyticsDbContext when a migration is made. Not used when BrightPAS runs. |

## [AnalyticsService.cs](../../src/Modules/BrightPAS.Modules.Analytics/AnalyticsService.cs)

| Name | Kind | Note |
|---|---|---|
| AnalyticsSettingsInput | record | Request body for PUT /api/analytics/settings. |
| TargetInput | record | Request body for PUT /api/analytics/targets. |
| DashboardInput | record | Request body for POST /api/analytics/dashboards. |
| Point | record | Part of Tile.Points. |
| Tile | record | Part of Board.Tiles. |
| Board | record | Returned by AnalyticsService.BoardAsync. |
| DashboardRow | record | Returned by AnalyticsService.DashboardsAsync. |
| TargetRow | record | Returned by AnalyticsService.TargetsAsync. |
| TakeResult | record | Returned by AnalyticsService.TakeAsync and AnalyticsService.NightlyAsync. |
| AnalyticsService | class | Hospital analytics (0.63.0, ADR 0080): daily figures, targets, dashboards and export. |

## Tables

- [analytics.Dashboards](../data-dictionary/analytics.md#analyticsdashboards)
- [analytics.Settings](../data-dictionary/analytics.md#analyticssettings)
- [analytics.Snapshots](../data-dictionary/analytics.md#analyticssnapshots)
- [analytics.Targets](../data-dictionary/analytics.md#analyticstargets)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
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
