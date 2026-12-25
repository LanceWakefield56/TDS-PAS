# BrightPAS.Modules.Medicine

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Renal dialysis module. Dialysis patients, chairs and schedules, sessions with weights, URR and Kt/V, access and complications. The Blood bank and transfusion module. Group and screen, blood stock, compatible issue, two-person bedside check, transfusion observations and reactions. The Cardiology module. Cardiac tests and procedures (ECG, echo, angiogram, PCI, pacemaker), implanted devices with checks due, stroke and bleeding risk scores. The General medicine and smaller specialties module. Scores for respiratory, stroke, liver, kidney and clotting care (CURB-65, ABCD², Child-Pugh, eGFR, Wells), kept in the patient's record.

## [MedicineMaths.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineMaths.cs)

| Name | Kind | Note |
|---|---|---|
| MedicineMaths | class | Scores and sums for 0.71.0 (ADR 0088). Pure code, unit tested. Simplified from published tools: check against local guidance. |
| MedicineMaths.ScoreResult | record | Returned by MedicineMaths.Cha2ds2Vasc, MedicineMaths.HasBled and others. |
| MedicineMaths.MedResult | record | Returned by MedicineMaths.Curb65, MedicineMaths.Abcd2 and others. |

## [MedicineModel.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineModel.cs)

| Name | Kind | Note |
|---|---|---|
| RenalModule | class | The Renal dialysis module. Dialysis patients, chairs and schedules, sessions with weights, URR and Kt/V, access and complications. |
| BloodBankModule | class | The Blood bank and transfusion module. Group and screen, blood stock, compatible issue, two-person bedside check, transfusion observations and reactions. |
| CardiologyModule | class | The Cardiology module. Cardiac tests and procedures (ECG, echo, angiogram, PCI, pacemaker), implanted devices with checks due, stroke and bleeding risk scores. |
| GeneralMedicineModule | class | The General medicine and smaller specialties module. Scores for respiratory, stroke, liver, kidney and clotting care (CURB-65, ABCD², Child-Pugh, eGFR, Wells), kept in the patient's record. |
| DialysisModality | enum | Choices for RenPatient.Modality and RenalInput.Modality. |
| RenalStatus | enum | Choices for RenPatient.Status and RenalInput.Status. |
| RenPatient | class | A patient on dialysis. |
| RenSession | class | One dialysis session. |
| RenDbContext | class | Database tables of the Renal dialysis module and how they are stored (keys, lengths, indexes). |
| BloodProduct | enum | Choices for BbUnit.Product, BbTransfusion.Product, UnitInput.Product. |
| UnitStatus | enum | Choices for BbUnit.Status. |
| TransfusionStatus | enum | Choices for BbTransfusion.Status. |
| BbGroup | class | A group and screen sample result (valid 72 hours by default). |
| BbUnit | class | A unit of blood held in the blood fridge. |
| BbTransfusion | class | One unit of blood given to a patient, with the two-person check. |
| BbObservation | class | Observations taken during a transfusion. |
| BbDbContext | class | Database tables of the Blood bank and transfusion module and how they are stored (keys, lengths, indexes). |
| CardTestKind | enum | Choices for CardProcedure.Kind and ProcedureInput.Kind. |
| CardProcedure | class | A cardiology test or procedure, such as an ECG, echo or angiogram. |
| CardDevice | class | A pacemaker or other cardiac device implanted in a patient. |
| CardScore | class | A cardiology risk score worked out for a patient. |
| CardDbContext | class | Database tables of the Cardiology module and how they are stored (keys, lengths, indexes). |
| MedScore | class | A score kept in the patient's record (CURB-65, ABCD², Child-Pugh, eGFR, Wells PE). |
| MedDbContext | class | Database tables of the General medicine and smaller specialties module and how they are stored (keys, lengths, indexes). |
| MedDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| RenDbContextFactory | class | Lets the dotnet ef tool create RenDbContext when a migration is made. Not used when BrightPAS runs. |
| BbDbContextFactory | class | Lets the dotnet ef tool create BbDbContext when a migration is made. Not used when BrightPAS runs. |
| CardDbContextFactory | class | Lets the dotnet ef tool create CardDbContext when a migration is made. Not used when BrightPAS runs. |
| MedDbContextFactory | class | Lets the dotnet ef tool create MedDbContext when a migration is made. Not used when BrightPAS runs. |

## [MedicineServices.cs](../../src/Modules/BrightPAS.Modules.Medicine/MedicineServices.cs)

| Name | Kind | Note |
|---|---|---|
| RenalInput | record | Request body for POST /api/renal/patients. |
| SessionInput | record | Request body for POST /api/renal/patients/{id:guid}/sessions. |
| GroupInput | record | Request body for POST /api/bloodbank/groups. |
| UnitInput | record | Request body for POST /api/bloodbank/units. |
| IssueInput | record | Request body for POST /api/bloodbank/issue. |
| CheckInput | record | Request body for POST /api/bloodbank/transfusions/{id:guid}/start. |
| ObsInput | record | Request body for POST /api/bloodbank/transfusions/{id:guid}/observations. |
| FinishInput | record | Request body for POST /api/bloodbank/transfusions/{id:guid}/finish. |
| ProcedureInput | record | Request body for POST /api/cardiology/procedures. |
| DeviceInput | record | Request body for POST /api/cardiology/devices. |
| ScoreInput | record | Request body for POST /api/cardiology/scores and POST /api/medscores/scores. |
| T | class | Helpers that read the answers of a clinical form: text, yes/no and numbers. |
| RenalService | class | Renal dialysis (0.71.0): dialysis patients, schedules and sessions with URR, Kt/V and warnings. |
| BloodBankService | class | Blood bank and transfusion (0.71.0): group and screen, stock, compatible issue, bedside check, observations, reactions. |
| CardiologyService | class | Cardiology (0.71.0): tests and procedures, implanted devices with checks due, and stroke/bleeding/chest pain scores. |
| MedicineScoreService | class | General medicine scores (0.71.0): CURB-65, ABCD², Child-Pugh, eGFR, Wells PE, kept in the patient's record. |

## Tables

- [bb.Groups](../data-dictionary/bb.md#bbgroups)
- [bb.Observations](../data-dictionary/bb.md#bbobservations)
- [bb.Transfusions](../data-dictionary/bb.md#bbtransfusions)
- [bb.Units](../data-dictionary/bb.md#bbunits)
- [card.Devices](../data-dictionary/card.md#carddevices)
- [card.Procedures](../data-dictionary/card.md#cardprocedures)
- [card.Scores](../data-dictionary/card.md#cardscores)
- [med.Scores](../data-dictionary/med.md#medscores)
- [ren.Patients](../data-dictionary/ren.md#renpatients)
- [ren.Sessions](../data-dictionary/ren.md#rensessions)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/bloodbank/active` | any | BloodBankModule.Id | BloodBankService.ActiveAsync |
| POST `/api/bloodbank/groups` | BbLab | BloodBankModule.Id | BloodBankService.GroupAsync |
| POST `/api/bloodbank/issue` | BbLab | BloodBankModule.Id | BloodBankService.IssueAsync |
| GET `/api/bloodbank/patients/{id:guid}` | any | BloodBankModule.Id | BloodBankService.CurrentGroupAsync, BloodBankService.ForPatientAsync |
| GET `/api/bloodbank/patients/{id:guid}/compatible` | BbLab | BloodBankModule.Id | BloodBankService.CompatibleAsync |
| GET `/api/bloodbank/stock` | any | BloodBankModule.Id | BloodBankService.StockAsync |
| POST `/api/bloodbank/transfusions/{id:guid}/finish` | BbTransfuse | BloodBankModule.Id | BloodBankService.FinishAsync |
| POST `/api/bloodbank/transfusions/{id:guid}/observations` | BbTransfuse | BloodBankModule.Id | BloodBankService.ObserveAsync |
| POST `/api/bloodbank/transfusions/{id:guid}/start` | BbTransfuse | BloodBankModule.Id | BloodBankService.StartAsync |
| POST `/api/bloodbank/units` | BbLab | BloodBankModule.Id | BloodBankService.ReceiveAsync |
| POST `/api/bloodbank/units/{id:guid}/discard` | BbLab | BloodBankModule.Id | BloodBankService.DiscardAsync |
| POST `/api/cardiology/devices` | CardWrite | CardiologyModule.Id | CardiologyService.DeviceAsync |
| GET `/api/cardiology/devices/due` | any | CardiologyModule.Id | CardiologyService.DevicesDueAsync |
| POST `/api/cardiology/devices/{id:guid}/checked` | CardWrite | CardiologyModule.Id | CardiologyService.CheckedAsync |
| GET `/api/cardiology/patients/{id:guid}` | any | CardiologyModule.Id | CardiologyService.ForPatientAsync |
| POST `/api/cardiology/procedures` | CardWrite | CardiologyModule.Id | CardiologyService.ProcedureAsync |
| GET `/api/cardiology/recent` | any | CardiologyModule.Id | CardiologyService.RecentAsync |
| POST `/api/cardiology/scores` | CardWrite | CardiologyModule.Id | CardiologyService.ScoreAsync |
| GET `/api/medscores/patients/{id:guid}` | MedAny | GeneralMedicineModule.Id | MedicineScoreService.ForPatientAsync |
| POST `/api/medscores/scores` | MedScore | GeneralMedicineModule.Id | MedicineScoreService.ScoreAsync |
| GET `/api/renal/day` | any | RenalModule.Id | RenalService.DayAsync |
| GET `/api/renal/patients` | any | RenalModule.Id | RenalService.AllAsync |
| POST `/api/renal/patients` | RenWrite | RenalModule.Id | RenalService.SaveAsync |
| GET `/api/renal/patients/{id:guid}` | any | RenalModule.Id | RenalService.ForPatientAsync |
| POST `/api/renal/patients/{id:guid}/sessions` | RenWrite | RenalModule.Id | RenalService.SessionAsync |
