# BrightPAS.Modules.Labs

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Lab results module. HL7 lab and histology results, clinician inbox and acknowledgement.

## [LabService.cs](../../src/Modules/BrightPAS.Modules.Labs/LabService.cs)

| Name | Kind | Note |
|---|---|---|
| IngestResult | record | Returned by LabService.IngestAsync and LabService.Reject. |
| LabReportRow | record | Returned by LabService.InboxAsync, LabService.Rows and others. |
| LabService | class | Receives HL7 laboratory results, matches them to patients, files them and tracks who has read them. The message is kept exactly as received. |
| LocalObservation | record | Part of LocalLabReport.Observations. |
| LocalLabReport | record | Input to LabService.FileLocalAsync. |

## [LabsModel.cs](../../src/Modules/BrightPAS.Modules.Labs/LabsModel.cs)

| Name | Kind | Note |
|---|---|---|
| LabsModule | class | The Lab results module. HL7 lab and histology results, clinician inbox and acknowledgement. |
| LabMessage | class | Every HL7 message received, kept as received (for troubleshooting and medico-legal record). |
| LabMessageOutcome | enum | Choices for IngestResult.Outcome and LabMessage.Outcome. |
| LabReport | class | One report (OBR) – a test or panel – with its observations. |
| LabMatchStatus | enum | Choices for LabReport.MatchStatus. |
| LabResultStatus | enum | Choices for LabReport.ResultStatus. |
| LabObservation | class | One result line on a laboratory report. |
| LabsDbContext | class | Database tables of the Lab results module and how they are stored (keys, lengths, indexes). |
| LabsDbContextFactory | class | Lets the dotnet ef tool create LabsDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [labs.Messages](../data-dictionary/labs.md#labsmessages)
- [labs.Observations](../data-dictionary/labs.md#labsobservations)
- [labs.Reports](../data-dictionary/labs.md#labsreports)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/labs/` | LabsView | LabsModule.Id | LabService.InboxAsync |
| GET `/api/labs/count` | LabsView | LabsModule.Id | LabService.UnacknowledgedCountAsync |
| POST `/api/labs/import` | IntegrationManage | LabsModule.Id | LabService.IngestAsync |
| GET `/api/labs/unmatched` | LabsMatch | LabsModule.Id | LabService.InboxAsync |
| GET `/api/labs/{id:guid}` | LabsView | LabsModule.Id | LabService.GetAsync |
| POST `/api/labs/{id:guid}/acknowledge` | LabsAcknowledge | LabsModule.Id | LabService.AcknowledgeAsync |
| POST `/api/labs/{id:guid}/match` | LabsMatch | LabsModule.Id | LabService.MatchToPatientAsync |
