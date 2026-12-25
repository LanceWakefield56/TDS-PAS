# BrightPAS.Modules.Empi

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Enterprise master patient index (0.62.0, ADR 0079). Patient identities held by other systems (another hospital's PAS, a community lab, a GP system, a regional repository) are kept with the system's own number and linked to one BrightPAS patient. Incoming identities are scored against the register (identifier, date of birth, names, sex, postcode, phone); high scores can be linked automatically (off by default), middle scores go to a review list, the rest stay unlinked. A scan finds likely duplicates inside the register and sends them to the merge request with second-person check. Cross-reference look-up answers "who is patient X in system Y". Off unless licensed.

## [EmpiModel.cs](../../src/Modules/BrightPAS.Modules.Empi/EmpiModel.cs)

| Name | Kind | Note |
|---|---|---|
| EmpiModule | class | Enterprise master patient index (0.62.0, ADR 0079). Patient identities held by other systems (another hospital's PAS, a community lab, a GP system, a regional repository) are kept with the system's own number and linked to one BrightPAS patient. Incoming identities are scored against the register (identifier, date of birth, names, sex, postcode, phone); high scores can be linked automatically (off by default), middle scores go to a review list, the rest stay unlinked. A scan finds likely duplicates inside the register and sends them to the merge request with second-person check. Cross-reference look-up answers "who is patient X in system Y". Off unless licensed. |
| LinkState | enum | Choices for EmpiIdentity.State. |
| CandidateStatus | enum | Choices for EmpiCandidate.Status. |
| EmpiSource | class | A system that holds patient identities (assigning authority). |
| EmpiIdentity | class | A patient as another system knows them. |
| EmpiCandidate | class | A possible match waiting for a person: an outside identity against a patient, or two patients in the register. |
| EmpiSettings | class | Settings for the master patient index (one row). |
| EmpiDbContext | class | Database tables of the Master patient index (EMPI) module and how they are stored (keys, lengths, indexes). |
| EmpiDbContextFactory | class | Lets the dotnet ef tool create EmpiDbContext when a migration is made. Not used when BrightPAS runs. |

## [EmpiService.cs](../../src/Modules/BrightPAS.Modules.Empi/EmpiService.cs)

| Name | Kind | Note |
|---|---|---|
| SourceInput | record | Request body for POST /api/empi/sources. |
| IdentityInput | record | Request body for POST /api/empi/identities. |
| EmpiSettingsInput | record | Request body for PUT /api/empi/settings. |
| PersonView | record | Returned by EmpiService.View. |
| IdentityRow | record | Returned by EmpiService.IdentitiesAsync. |
| CandidateRow | record | Returned by EmpiService.CandidatesAsync. |
| ReceiveResult | record | Returned by EmpiService.ReceiveAsync. |
| EmpiImportResult | record | Returned by EmpiService.ImportAsync. |
| XrefRow | record | Input to EmpiService.Xref. |
| Xref | record | Returned by EmpiService.XrefAsync. |
| SourceStats | record | Input to EmpiService.EmpiStats. |
| EmpiStats | record | Returned by EmpiService.StatsAsync. |
| EmpiService | class | Enterprise master patient index (0.62.0, ADR 0079). |

## [Matcher.cs](../../src/Modules/BrightPAS.Modules.Empi/Matcher.cs)

| Name | Kind | Note |
|---|---|---|
| Person | record | Demographics compared by the matcher. |
| MatchScore | record | Returned by Matcher.Score. |
| Matcher | class | Weighted (Fellegi–Sunter style) comparison of two people (0.62.0, ADR 0079). Agreement adds, disagreement subtracts; a field missing on either side counts nothing. Maximum 26. Without a health identifier the most is 16, so automatic linking (18 by default) always needs the same NHI or national number. |

## Tables

- [empi.Candidates](../data-dictionary/empi.md#empicandidates)
- [empi.Identities](../data-dictionary/empi.md#empiidentities)
- [empi.Settings](../data-dictionary/empi.md#empisettings)
- [empi.Sources](../data-dictionary/empi.md#empisources)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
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
