# BrightPAS.Modules.Specialties

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Maternity module. Pregnancies, due dates, antenatal visits with warning signs, births and babies, postnatal checks. The Intensive care module. ICU stays, daily SOFA scores, ventilation and fluid balance. The Oncology module. Chemotherapy regimens, treatment plans with body-surface-area doses, cycles with toxicity grades, MDT meetings. The Mental health module. Episodes with legal status and review dates, risk assessments, HoNOS scores, observation levels and leave.

## [ClinicalMaths.cs](../../src/Modules/BrightPAS.Modules.Specialties/ClinicalMaths.cs)

| Name | Kind | Note |
|---|---|---|
| ClinicalMaths | class | The sums behind the specialty screens (0.70.0, ADR 0087), kept in one place and unit tested. They prompt; clinicians decide. |
| ClinicalMaths.SofaParts | record | The six organ scores that add up to the SOFA score. |

## [SpecialtiesModel.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtiesModel.cs)

| Name | Kind | Note |
|---|---|---|
| MaternityModule | class | The Maternity module. Pregnancies, due dates, antenatal visits with warning signs, births and babies, postnatal checks. |
| IcuModule | class | The Intensive care module. ICU stays, daily SOFA scores, ventilation and fluid balance. |
| OncologyModule | class | The Oncology module. Chemotherapy regimens, treatment plans with body-surface-area doses, cycles with toxicity grades, MDT meetings. |
| MentalHealthModule | class | The Mental health module. Episodes with legal status and review dates, risk assessments, HoNOS scores, observation levels and leave. |
| PregnancyStatus | enum | Choices for MatPregnancy.Status. |
| BirthMode | enum | Choices for MatBirth.Mode and BirthInput.Mode. |
| MatPregnancy | class | A pregnancy, from booking to birth. |
| MatVisit | class | An antenatal visit. |
| MatBirth | class | A birth and the baby's details. |
| MatDbContext | class | Database tables of the Maternity module and how they are stored (keys, lengths, indexes). |
| IcuStatus | enum | Choices for IcuStay.Status. |
| IcuStay | class | A patient's stay in intensive care. |
| IcuScore | class | A SOFA score from the worst values of the day. |
| IcuFluid | class | Fluid given to or lost by an intensive care patient. |
| IcuDbContext | class | Database tables of the Intensive care module and how they are stored (keys, lengths, indexes). |
| PlanStatus | enum | Choices for OncPlan.Status. |
| CycleStatus | enum | Choices for OncCycle.Status and CycleInput.Status. |
| OncRegimen | class | A standard chemotherapy regimen. |
| OncRegimenDrug | class | One medicine in a chemotherapy regimen. |
| OncPlan | class | A patient's chemotherapy plan. |
| OncCycle | class | One cycle of chemotherapy. |
| OncMdt | class | A cancer team meeting about a patient. |
| OncDbContext | class | Database tables of the Oncology module and how they are stored (keys, lengths, indexes). |
| MhStatus | enum | Choices for MhEpisode.Status. |
| ObservationLevel | enum | Choices for MhEpisode.Observation, EpisodeInput.Observation, EpisodeUpdate.Observation. |
| MhEpisode | class | An episode of mental health care. |
| MhRisk | class | A mental health risk assessment. |
| MhHonos | class | A HoNOS outcome score at one point in a mental health episode. |
| MhLeave | class | Leave from a mental health ward. |
| MhDbContext | class | Database tables of the Mental health module and how they are stored (keys, lengths, indexes). |
| SpecDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| MatDbContextFactory | class | Lets the dotnet ef tool create MatDbContext when a migration is made. Not used when BrightPAS runs. |
| IcuDbContextFactory | class | Lets the dotnet ef tool create IcuDbContext when a migration is made. Not used when BrightPAS runs. |
| OncDbContextFactory | class | Lets the dotnet ef tool create OncDbContext when a migration is made. Not used when BrightPAS runs. |
| MhDbContextFactory | class | Lets the dotnet ef tool create MhDbContext when a migration is made. Not used when BrightPAS runs. |

## [SpecialtyServices.cs](../../src/Modules/BrightPAS.Modules.Specialties/SpecialtyServices.cs)

| Name | Kind | Note |
|---|---|---|
| PregnancyInput | record | Request body for POST /api/maternity/pregnancies. |
| VisitInput | record | Request body for POST /api/maternity/pregnancies/{id:guid}/visits. |
| BirthInput | record | Request body for POST /api/maternity/pregnancies/{id:guid}/births. |
| IcuAdmitInput | record | Request body for POST /api/icu/stays. |
| SofaInput | record | Request body for POST /api/icu/stays/{id:guid}/scores. |
| FluidInput | record | Request body for POST /api/icu/stays/{id:guid}/fluids. |
| RegimenDrugInput | record | Part of RegimenInput.Drugs. |
| RegimenInput | record | Request body for POST /api/oncology/regimens. |
| PlanInput | record | Request body for POST /api/oncology/plans. |
| CycleInput | record | Request body for POST /api/oncology/plans/{id:guid}/cycles. |
| MdtInput | record | Request body for POST /api/oncology/mdts. |
| EpisodeInput | record | Request body for POST /api/mentalhealth/episodes. |
| EpisodeUpdate | record | Request body for PUT /api/mentalhealth/episodes/{id:guid}. |
| RiskInput | record | Request body for POST /api/mentalhealth/episodes/{id:guid}/risk. |
| HonosInput | record | Request body for POST /api/mentalhealth/episodes/{id:guid}/honos. |
| LeaveInput | record | Request body for POST /api/mentalhealth/episodes/{id:guid}/leave. |
| Txt | class | Small text helpers for this project: trims what users type to the length a column allows. |
| MaternityService | class | Maternity (0.70.0): pregnancies, antenatal visits with warning signs, births. |
| IcuService | class | Intensive care (0.70.0): stays, daily SOFA, fluid balance. |
| OncologyService | class | Oncology (0.70.0): regimens, plans with BSA doses (approved by a second clinician), cycles with toxicity, MDT. |
| MentalHealthService | class | Mental health (0.70.0): episodes, legal status reviews, risk, HoNOS, observation and leave. |

## Tables

- [icu.Fluids](../data-dictionary/icu.md#icufluids)
- [icu.Scores](../data-dictionary/icu.md#icuscores)
- [icu.Stays](../data-dictionary/icu.md#icustays)
- [mat.Births](../data-dictionary/mat.md#matbirths)
- [mat.Pregnancies](../data-dictionary/mat.md#matpregnancies)
- [mat.Visits](../data-dictionary/mat.md#matvisits)
- [mh.Episodes](../data-dictionary/mh.md#mhepisodes)
- [mh.Honos](../data-dictionary/mh.md#mhhonos)
- [mh.Leave](../data-dictionary/mh.md#mhleave)
- [mh.Risks](../data-dictionary/mh.md#mhrisks)
- [onc.Cycles](../data-dictionary/onc.md#onccycles)
- [onc.Mdts](../data-dictionary/onc.md#oncmdts)
- [onc.Plans](../data-dictionary/onc.md#oncplans)
- [onc.RegimenDrugs](../data-dictionary/onc.md#oncregimendrugs)
- [onc.Regimens](../data-dictionary/onc.md#oncregimens)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/icu/board` | any | IcuModule.Id | IcuService.BoardAsync |
| GET `/api/icu/patients/{id:guid}` | any | IcuModule.Id | IcuService.ForPatientAsync |
| POST `/api/icu/stays` | IcuWrite | IcuModule.Id | IcuService.AdmitAsync |
| POST `/api/icu/stays/{id:guid}/discharge` | IcuWrite | IcuModule.Id | IcuService.DischargeAsync |
| POST `/api/icu/stays/{id:guid}/fluids` | IcuWrite | IcuModule.Id | IcuService.FluidAsync |
| POST `/api/icu/stays/{id:guid}/scores` | IcuWrite | IcuModule.Id | IcuService.ScoreAsync |
| GET `/api/maternity/births` | any | MaternityModule.Id | MaternityService.BirthsAsync |
| GET `/api/maternity/caseload` | any | MaternityModule.Id | MaternityService.CaseloadAsync |
| GET `/api/maternity/patients/{id:guid}` | any | MaternityModule.Id | MaternityService.ForPatientAsync |
| POST `/api/maternity/pregnancies` | MatWrite | MaternityModule.Id | MaternityService.StartAsync |
| POST `/api/maternity/pregnancies/{id:guid}/births` | MatWrite | MaternityModule.Id | MaternityService.BirthAsync |
| POST `/api/maternity/pregnancies/{id:guid}/end` | MatWrite | MaternityModule.Id | MaternityService.EndAsync |
| POST `/api/maternity/pregnancies/{id:guid}/visits` | MatWrite | MaternityModule.Id | MaternityService.VisitAsync |
| GET `/api/mentalhealth/caseload` | any | MentalHealthModule.Id | MentalHealthService.CaseloadAsync |
| POST `/api/mentalhealth/episodes` | MhWrite | MentalHealthModule.Id | MentalHealthService.OpenAsync |
| PUT `/api/mentalhealth/episodes/{id:guid}` | MhWrite | MentalHealthModule.Id | MentalHealthService.UpdateAsync |
| POST `/api/mentalhealth/episodes/{id:guid}/close` | MhWrite | MentalHealthModule.Id | MentalHealthService.CloseAsync |
| POST `/api/mentalhealth/episodes/{id:guid}/honos` | MhWrite | MentalHealthModule.Id | MentalHealthService.HonosAsync |
| POST `/api/mentalhealth/episodes/{id:guid}/leave` | MhWrite | MentalHealthModule.Id | MentalHealthService.LeaveAsync |
| POST `/api/mentalhealth/episodes/{id:guid}/risk` | MhWrite | MentalHealthModule.Id | MentalHealthService.RiskAsync |
| POST `/api/mentalhealth/leave/{id:guid}/return` | MhWrite | MentalHealthModule.Id | MentalHealthService.ReturnAsync |
| GET `/api/mentalhealth/patients/{id:guid}` | any | MentalHealthModule.Id | MentalHealthService.ForPatientAsync |
| GET `/api/oncology/due` | any | OncologyModule.Id | OncologyService.DueAsync |
| GET `/api/oncology/mdts` | any | OncologyModule.Id | OncologyService.MdtsAsync |
| POST `/api/oncology/mdts` | OncPrescribe | OncologyModule.Id | OncologyService.MdtAsync |
| GET `/api/oncology/patients/{id:guid}` | any | OncologyModule.Id | OncologyService.ForPatientAsync, OncologyService.RegimensAsync, OncologyService.MdtsAsync |
| POST `/api/oncology/plans` | OncPrescribe | OncologyModule.Id | OncologyService.PlanAsync |
| POST `/api/oncology/plans/{id:guid}/approve` | OncPrescribe | OncologyModule.Id | OncologyService.ApproveAsync |
| POST `/api/oncology/plans/{id:guid}/cycles` | OncGive | OncologyModule.Id | OncologyService.CycleAsync |
| POST `/api/oncology/plans/{id:guid}/stop` | OncPrescribe | OncologyModule.Id | OncologyService.StopAsync |
| GET `/api/oncology/regimens` | any | OncologyModule.Id | OncologyService.RegimensAsync |
| POST `/api/oncology/regimens` | OncManage | OncologyModule.Id | OncologyService.SaveRegimenAsync |
