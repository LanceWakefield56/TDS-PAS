# BrightPAS.Modules.Drg

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

DRG groupers and casemix (0.61.0, ADR 0078). Grouper versions per country (AR-DRG for Australia, MS-DRG for the United States, HRG for England, WIESNZ for New Zealand) with their groups (cost weight, average stay, trim points) and grouping rules loaded from the hospital's licensed tables (CSV). Episodes come from Coding (when licensed), are added by hand or are read from a file; each is grouped to a DRG, its weight adjusted for same-day, short-stay and long-stay outliers and priced at the version's base price. Hospitals that use an official grouper program export the episodes to it and read its results back. Off unless licensed.

## [DrgModel.cs](../../src/Modules/BrightPAS.Modules.Drg/DrgModel.cs)

| Name | Kind | Note |
|---|---|---|
| DrgModule | class | DRG groupers and casemix (0.61.0, ADR 0078). Grouper versions per country (AR-DRG for Australia, MS-DRG for the United States, HRG for England, WIESNZ for New Zealand) with their groups (cost weight, average stay, trim points) and grouping rules loaded from the hospital's licensed tables (CSV). Episodes come from Coding (when licensed), are added by hand or are read from a file; each is grouped to a DRG, its weight adjusted for same-day, short-stay and long-stay outliers and priced at the version's base price. Hospitals that use an official grouper program export the episodes to it and read its results back. Off unless licensed. |
| StayBand | enum | Where the weight of an episode sits against the DRG's trim points. |
| EpisodeState | enum | Choices for DrgEpisode.State. |
| DrgVersion | class | One grouper version, e.g. AR-DRG 11.0 (AU), MS-DRG v43 (US), HRG4+ (GB), WIESNZ25 (NZ). |
| DrgGroup | class | One DRG in a grouper version. |
| DrgRule | class | Grouping rule: the first rule (by sequence) that matches an episode gives its DRG. |
| DrgEpisode | class | An episode grouped into a DRG for funding. |
| DrgSettings | class | Settings for DRG grouping (one row). |
| DrgDbContext | class | Database tables of the DRG groupers and casemix module and how they are stored (keys, lengths, indexes). |
| DrgDbContextFactory | class | Lets the dotnet ef tool create DrgDbContext when a migration is made. Not used when BrightPAS runs. |

## [DrgService.cs](../../src/Modules/BrightPAS.Modules.Drg/DrgService.cs)

| Name | Kind | Note |
|---|---|---|
| VersionInput | record | Request body for POST /api/drg/versions. |
| EpisodeInput | record | Request body for POST /api/drg/episodes. |
| SourceEpisode | record | An episode handed over by another module (Coding). |
| VersionRow | record | Returned by DrgService.VersionsAsync. |
| EpisodeRow | record | Returned by DrgService.EpisodesAsync. |
| ImportResult | record | Returned by DrgService.ImportGroupsAsync, DrgService.ImportRulesAsync and others. |
| DrgCount | record | Part of DrgStats.TopDrgs. |
| DrgStats | record | Returned by DrgService.StatsAsync. |
| DrgService | class | DRG groupers and casemix (0.61.0, ADR 0078). |

## [Grouper.cs](../../src/Modules/BrightPAS.Modules.Drg/Grouper.cs)

| Name | Kind | Note |
|---|---|---|
| GroupInput | record | Request body for POST /api/drg/try. |
| GroupResult | record | Returned by DrgService.TryAsync and Grouper.Group. |
| Grouper | class | Table-driven DRG grouping (0.61.0, ADR 0078): first matching rule, then the stay is compared with the DRG's trim points. The tables are the hospital's licensed ones; official grouper programs can be used instead through the export/import files. |

## Tables

- [drg.Episodes](../data-dictionary/drg.md#drgepisodes)
- [drg.Groups](../data-dictionary/drg.md#drggroups)
- [drg.Rules](../data-dictionary/drg.md#drgrules)
- [drg.Settings](../data-dictionary/drg.md#drgsettings)
- [drg.Versions](../data-dictionary/drg.md#drgversions)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/drg/episodes` | DrgAny | DrgModule.Id | DrgService.EpisodesAsync |
| POST `/api/drg/episodes` | groupers | DrgModule.Id | DrgService.AddEpisodeAsync |
| POST `/api/drg/episodes/{id:guid}/group` | groupers | DrgModule.Id | DrgService.GroupOneAsync |
| POST `/api/drg/episodes/{id:guid}/remove` | groupers | DrgModule.Id | DrgService.RemoveEpisodeAsync |
| POST `/api/drg/export` | groupers | DrgModule.Id | DrgService.ExportAsync, SecureExportService.ExportAsync |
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
