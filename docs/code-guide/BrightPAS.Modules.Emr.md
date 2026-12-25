# BrightPAS.Modules.Emr

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Perioperative and clinical record (spec 7.6, ADR 0026): one clinical episode per theatre booking with nursing admission and risk screens, the WHO/HQSC Surgical Safety Checklist as hard-stop steps, the intraoperative record (positioning, prep, diathermy, tourniquet, counts with a discrepancy workflow, specimens with chain of custody, wound class, drains/dressings), observations with the NZ Early Warning Score, medicines given and the controlled drug register, fluid balance, blood product traceability, clinical notes and operation notes, and discharge criteria with the escort hard stop. Observations can come from bedside monitors (Source = Device) – foundation for 0.17.0.

## [EmrModel.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrModel.cs)

| Name | Kind | Note |
|---|---|---|
| EmrModule | class | Perioperative and clinical record (spec 7.6, ADR 0026): one clinical episode per theatre booking with nursing admission and risk screens, the WHO/HQSC Surgical Safety Checklist as hard-stop steps, the intraoperative record (positioning, prep, diathermy, tourniquet, counts with a discrepancy workflow, specimens with chain of custody, wound class, drains/dressings), observations with the NZ Early Warning Score, medicines given and the controlled drug register, fluid balance, blood product traceability, clinical notes and operation notes, and discharge criteria with the escort hard stop. Observations can come from bedside monitors (Source = Device) – foundation for 0.17.0. |
| EpisodeStage | enum | Choices for Episode.Stage. |
| Episode | class | The clinical record of one theatre/procedure booking. |
| AssessmentKind | enum | Choices for Assessment.Kind and AssessmentRequest.Kind. |
| Assessment | class | A nursing risk assessment, such as falls or pressure injury. |
| AssessmentAnswer | class | One answer in a nursing risk assessment. |
| CheckPhase | enum | Choices for SafetyCheck.Phase, EmrService.CheckRoles, CheckRequest.Phase. |
| SafetyCheck | class | One phase of the Surgical Safety Checklist, confirmed item by item with the team named. |
| SafetyCheckItem | class | One item of a surgical safety check. |
| SafetyCheckMember | class | A team member present at a surgical safety check. |
| IntraopRecord | class | The intraoperative nursing record (ACORN-aligned). |
| CountStage | enum | Choices for SurgicalCount.Stage and CountRequest.Stage. |
| SurgicalCount | class | A count of swabs, needles or instruments during surgery. |
| SpecimenStatus | enum | Choices for Specimen.Status. |
| Specimen | class | A specimen taken in theatre and followed to the laboratory. |
| Observation | class | A set of vital signs with the early warning score. |
| MedicationGiven | class | A medicine given to the patient. |
| ControlledDrug | class | A controlled drug held at TDS (Misuse of Drugs Regulations 1977): one register per drug, strength and form. |
| CdMovement | enum | Choices for ControlledDrugEntry.Movement and CdRequest.Movement. |
| ControlledDrugEntry | class | One line in the controlled drug register. Lines are never changed. |
| FluidEntry | class | Fluid given to or lost by the patient. |
| BloodUnit | class | A blood product unit given (e.g. under the emergency blood collection procedure TDS-5.9). |
| NoteKind | enum | Choices for ClinicalNote.Kind, NoteTemplate.Kind, NoteRequest.Kind. |
| ClinicalNote | class | A clinical note. Signed notes are not edited; a correction is a new note. |
| NoteTemplate | class | Starting text for a clinical note. |
| EmrDbContext | class | Database tables of the Clinical record (eMR) module and how they are stored (keys, lengths, indexes). |
| EmrDbContextFactory | class | Lets the dotnet ef tool create EmrDbContext when a migration is made. Not used when BrightPAS runs. |

## [EmrService.cs](../../src/Modules/BrightPAS.Modules.Emr/EmrService.cs)

| Name | Kind | Note |
|---|---|---|
| AssessmentRequest | record | Request body for POST /api/emr/episodes/{id:guid}/assessments and POST /api/emr/assessments/score. |
| CheckRequest | record | Request body for POST /api/emr/episodes/{id:guid}/checks and POST /api/medicines/check. |
| IntraopEdit | record | Request body for PUT /api/emr/episodes/{id:guid}/intraop. |
| CountRequest | record | Request body for POST /api/emr/episodes/{id:guid}/counts. |
| SpecimenRequest | record | Request body for POST /api/emr/episodes/{id:guid}/specimens. |
| ObservationRequest | record | Request body for POST /api/emr/episodes/{id:guid}/observations. |
| MedicationRequest | record | Request body for POST /api/emr/episodes/{id:guid}/medications. |
| CdRequest | record | Request body for POST /api/emr/controlled-drugs/register. |
| FluidRequest | record | Request body for POST /api/emr/episodes/{id:guid}/fluids. |
| BloodRequest | record | Request body for POST /api/emr/episodes/{id:guid}/blood. |
| BloodUpdate | record | Request body for PUT /api/emr/blood/{id:guid}. |
| NoteRequest | record | Request body for POST /api/emr/episodes/{id:guid}/notes. |
| DischargeRequest | record | Request body for POST /api/emr/episodes/{id:guid}/discharge. |
| ScoreResult | record | Returned by EmrService.Score. |
| EmrService | class | The perioperative and clinical record for an episode (one theatre booking). Every write is audited against the patient. |

## Tables

- [emr.AssessmentAnswers](../data-dictionary/emr.md#emrassessmentanswers)
- [emr.Assessments](../data-dictionary/emr.md#emrassessments)
- [emr.BloodUnits](../data-dictionary/emr.md#emrbloodunits)
- [emr.ControlledDrugRegister](../data-dictionary/emr.md#emrcontrolleddrugregister)
- [emr.ControlledDrugs](../data-dictionary/emr.md#emrcontrolleddrugs)
- [emr.Counts](../data-dictionary/emr.md#emrcounts)
- [emr.Episodes](../data-dictionary/emr.md#emrepisodes)
- [emr.FluidBalance](../data-dictionary/emr.md#emrfluidbalance)
- [emr.IntraopRecords](../data-dictionary/emr.md#emrintraoprecords)
- [emr.MedicationsGiven](../data-dictionary/emr.md#emrmedicationsgiven)
- [emr.Notes](../data-dictionary/emr.md#emrnotes)
- [emr.Observations](../data-dictionary/emr.md#emrobservations)
- [emr.SafetyCheckItems](../data-dictionary/emr.md#emrsafetycheckitems)
- [emr.SafetyCheckTeam](../data-dictionary/emr.md#emrsafetycheckteam)
- [emr.SafetyChecks](../data-dictionary/emr.md#emrsafetychecks)
- [emr.Specimens](../data-dictionary/emr.md#emrspecimens)
- [emr.Templates](../data-dictionary/emr.md#emrtemplates)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| PUT `/api/emr/blood/{id:guid}` | EmrWrite | EmrModule.Id | EmrService.UpdateBloodAsync |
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
