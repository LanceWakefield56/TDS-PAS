# BrightPAS.Modules.Studies

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Trial adverse events module. Adverse events in research participants: seriousness, causality and expectedness, sponsor (24 hours) and regulator (7 or 15 days – Medsafe, TGA, MHRA, FDA) clocks, reports and follow-ups. The Trial medicines module. Trial medicines kept apart from hospital stock: kits received by number, blinded labels, dispensing a kit to a participant, returns and accountability, temperature excursions and emergency unblinding. The Samples and biobank module. Research samples from collection to storage to use: freezer, rack, box and position, consent rules for future use, movements, shipping and destruction when consent is withdrawn. The Research finance module. Study budgets and grant costing, budget against actual, and sponsor invoices made from the sponsor-paid study visit items done. The Research data module. Sponsor exports (REDCap and CDISC ODM for Medidata), time-limited monitor access to one study, a trusted research environment for counts without patient-level data, and OMOP exports. The Research studies module. A register of research studies (ANZCTR, ClinicalTrials.gov, EU), ethics and locality approvals with expiry reminders, research consent, re-consent and withdrawal, The Study visits module. Study visits made from the protocol schedule with their windows, each test or procedure marked paid by the sponsor or by the hospital, and a billing split so trial work is not charged to the patient.

## [Research2Model.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Model.cs)

| Name | Kind | Note |
|---|---|---|
| TrialSafetyModule | class | The Trial adverse events module. Adverse events in research participants: seriousness, causality and expectedness, sponsor (24 hours) and regulator (7 or 15 days – Medsafe, TGA, MHRA, FDA) clocks, reports and follow-ups. |
| TrialMedsModule | class | The Trial medicines module. Trial medicines kept apart from hospital stock: kits received by number, blinded labels, dispensing a kit to a participant, returns and accountability, temperature excursions and emergency unblinding. |
| BiobankModule | class | The Samples and biobank module. Research samples from collection to storage to use: freezer, rack, box and position, consent rules for future use, movements, shipping and destruction when consent is withdrawn. |
| ResearchFinanceModule | class | The Research finance module. Study budgets and grant costing, budget against actual, and sponsor invoices made from the sponsor-paid study visit items done. |
| ResearchDataModule | class | The Research data module. Sponsor exports (REDCap and CDISC ODM for Medidata), time-limited monitor access to one study, a trusted research environment for counts without patient-level data, and OMOP exports. |
| AeSeverity | enum | Choices for AdverseEvent.Severity and AeEdit.Severity. |
| Causality | enum | Choices for AdverseEvent.Causality and AeEdit.Causality. |
| AeOutcome | enum | Choices for AdverseEvent.Outcome and AeOutcomeEdit.Outcome. |
| Regulator | enum | Choices for AdverseEvent.Regulator and AeEdit.Regulator. |
| ReportTo | enum | Choices for AeReport.To and AeReportEdit.To. |
| YesNoNa | enum | CIOMS I questions 20–21: did the reaction stop when the medicine stopped / come back when it restarted. |
| AdverseEvent | class | An adverse event in a clinical trial, with its reporting deadlines. |
| AeReport | class | A report of an adverse event to the sponsor or a regulator. |
| TsafCounter | class | The next reference number of the Trial adverse events module (one row). |
| TsafDbContext | class | Database tables of the Trial adverse events module and how they are stored (keys, lengths, indexes). |
| KitStatus | enum | Choices for TrialKit.Status. |
| TrialKit | class | A numbered kit of trial medicine. |
| Excursion | class | A time when trial medicines were stored outside their temperature range. |
| Unblinding | class | An emergency unblinding: who learned the treatment and why. |
| TmedDbContext | class | Database tables of the Trial medicines module and how they are stored (keys, lengths, indexes). |
| SampleKind | enum | Choices for Sample.Kind and SampleEdit.Kind. |
| SampleStatus | enum | Choices for Sample.Status, SampleMove.To, SampleMoveEdit.To. |
| Sample | class | A biobank sample from a study participant and where it is stored. |
| SampleMove | class | A move of a biobank sample from one place to another. |
| BioDbContext | class | Database tables of the Samples and biobank module and how they are stored (keys, lengths, indexes). |
| BudgetKind | enum | Choices for BudgetLine.Kind and BudgetEdit.Kind. |
| InvoiceStatus | enum | Choices for SponsorInvoice.Status. |
| BudgetLine | class | One line of a study's budget. |
| SponsorInvoice | class | An invoice to a study sponsor. |
| SponsorInvoiceLine | class | One line on an invoice to a study sponsor. |
| RfinCounter | class | The next reference number of the Research finance module (one row). |
| RfinDbContext | class | Database tables of the Research finance module and how they are stored (keys, lengths, indexes). |
| TreStatus | enum | Choices for TreProject.Status. |
| MonitorGrant | class | A sponsor's monitor (a BrightPAS user) allowed to see one study's participants, visits and adverse events until a date. |
| TreProject | class | An analysis project in the trusted research environment: counts only, small numbers hidden, nothing patient-level leaves. |
| RdatDbContext | class | Database tables of the Research data module and how they are stored (keys, lengths, indexes). |
| TsafDbContextFactory | class | Lets the dotnet ef tool create TsafDbContext when a migration is made. Not used when BrightPAS runs. |
| TmedDbContextFactory | class | Lets the dotnet ef tool create TmedDbContext when a migration is made. Not used when BrightPAS runs. |
| BioDbContextFactory | class | Lets the dotnet ef tool create BioDbContext when a migration is made. Not used when BrightPAS runs. |
| RfinDbContextFactory | class | Lets the dotnet ef tool create RfinDbContext when a migration is made. Not used when BrightPAS runs. |
| RdatDbContextFactory | class | Lets the dotnet ef tool create RdatDbContext when a migration is made. Not used when BrightPAS runs. |

## [Research2Services.cs](../../src/Modules/BrightPAS.Modules.Studies/Research2Services.cs)

| Name | Kind | Note |
|---|---|---|
| R2 | class | Small helpers for the research files: reference numbers, CSV quoting, dates and file-safe names. |
| AeEdit | record | Request body for POST /api/trialsafety/. |
| AeOutcomeEdit | record | Request body for POST /api/trialsafety/{id:guid}/outcome. |
| AeReportEdit | record | Request body for POST /api/trialsafety/{id:guid}/reports. |
| AeDrugEdit | record | CIOMS I suspect-medicine details for an adverse event (0.90). |
| AeRow | record | Returned by AdverseEventService.ListAsync and AdverseEventService.Row. |
| AdverseEventService | class | Adverse events in research participants (0.89.0, ADR 0106). Serious events go to the sponsor within 24 hours of the site knowing. A SUSAR (serious, possibly related and unexpected) also goes to the regulator – within 7 days if fatal or life-threatening, else 15 – and to the ethics committee. BrightPAS keeps the clocks and the record of what was sent; the sponsor's own system is still used to send. |
| KitReceive | record | Request body for POST /api/trialmeds/receive. |
| KitRow | record | Returned by TrialMedService.KitsAsync. |
| ExcursionEdit | record | Request body for POST /api/trialmeds/excursions. |
| Accountability | record | Returned by TrialMedService.AccountabilityAsync. |
| TrialMedService | class | Trial medicines (0.89.0, ADR 0106): kept apart from hospital stock. Every kit has a blinded label that is the same for every arm; the real treatment is hidden and only shown through an emergency unblinding, which is audited. Kits are dispensed to enrolled participants of the same study, returns are counted for accountability, and a temperature excursion quarantines the kits in that place until the sponsor decides. |
| SampleEdit | record | Request body for POST /api/biobank/. |
| SampleMoveEdit | record | Request body for POST /api/biobank/{id:guid}/move. |
| SampleRow | record | Returned by BiobankService.ListAsync. |
| BiobankService | class | Samples and biobank (0.89.0, ADR 0106). A sample kept for future research needs the participant's consent for that; a storage position holds one sample; a withdrawal with "remove everything" (or a missing future-use consent) marks samples to destroy. Every move is kept. |
| BudgetEdit | record | Request body for POST /api/researchfinance/lines. |
| FunderLine | record | Input to ResearchFinanceService.FinanceSummary. |
| FinanceSummary | record | Returned by ResearchFinanceService.SummaryAsync. |
| ResearchFinanceService | class | Research finance (0.89.0, ADR 0106): a budget per study (per participant, per visit, fixed and overhead lines, each charged to the sponsor or a named grant), budget against actual from study visits, and sponsor invoices made from the sponsor-paid items done – each item once. |
| GrantEdit | record | Request body for POST /api/researchdata/monitors. |
| MonitorParticipant | record | Input to ResearchDataService.MonitorView. |
| MonitorView | record | Returned by ResearchDataService.MonitorAsync. |
| TreRequest | record | Request body for POST /api/researchdata/projects. |
| TreQuery | record | Request body for POST /api/researchdata/projects/{id:guid}/query. |
| TreResult | record | Returned by ResearchDataService.QueryAsync. |
| ExportFile | record | Returned by ResearchDataService.RedcapAsync, ResearchDataService.OdmAsync and others. |
| ResearchDataService | class | Research data (0.89.0, ADR 0106). Sponsor exports use the study number, never the name or NHI (REDCap CSV, CDISC ODM 1.3 for Medidata). A monitor sees one study's participants (study number, initials, year of birth, consent and visits) until the grant ends; every look is audited. The trusted research environment answers counts only, hides groups under 5, and is only for approved projects. OMOP exports use made-up person numbers, leave test patients out and go through the secure export (password and audit). |

## [StudiesModel.cs](../../src/Modules/BrightPAS.Modules.Studies/StudiesModel.cs)

| Name | Kind | Note |
|---|---|---|
| StudiesModule | class | The Research studies module. A register of research studies (ANZCTR, ClinicalTrials.gov, EU), ethics and locality approvals with expiry reminders, research consent, re-consent and withdrawal, |
| StudyVisitsModule | class | The Study visits module. Study visits made from the protocol schedule with their windows, each test or procedure marked paid by the sponsor or by the hospital, and a billing split so trial work is not charged to the patient. |
| TrialRegistry | enum | Choices for Study.Registry and StudyEdit.Registry. |
| StudyKind | enum | Choices for Study.Kind and StudyEdit.Kind. |
| StudyStatus | enum | Choices for Study.Status and StudyEdit.Status. |
| StudySex | enum | Choices for Study.Sex and StudyEdit.Sex. |
| ApprovalKind | enum | Choices for Approval.Kind and ApprovalEdit.Kind. |
| ApprovalStatus | enum | Choices for Approval.Status and ApprovalEdit.Status. |
| ParticipantStatus | enum | Choices for Participant.Status and EndSubmit.Status. |
| ConsentMethod | enum | Choices for Participant.Method, EnrolSubmit.Method, ReconsentSubmit.Method. |
| WithdrawScope | enum | Choices for Participant.Scope and EndSubmit.Scope. |
| Study | class | A research study in the register. |
| Approval | class | An ethics or other approval of a study. |
| Participant | class | A patient taking part in a study. |
| ContactPreference | class | A patient's answer to "Are you happy to be contacted about research?" – a "No" keeps them out of every eligible-patient search. |
| Publication | class | A publication from a study. |
| StdSetting | class | One setting of the Research studies module: a name and its value. |
| StdCounter | class | The next reference number of the Research studies module (one row). |
| StdDbContext | class | Database tables of the Research studies module and how they are stored (keys, lengths, indexes). |
| PaidBy | enum | Choices for ScheduleItem.PaidBy, StudyVisitItem.PaidBy, ScheduleItemEdit.PaidBy. |
| VisitStatus | enum | Choices for StudyVisit.Status and VisitRecord.Status. |
| ScheduleVisit | class | One visit in a study's protocol schedule: day N after enrolment, with a window either side. |
| ScheduleItem | class | One thing done at a study visit and who pays. |
| StudyVisit | class | A participant's visit under the study schedule. |
| StudyVisitItem | class | The tests and procedures of a visit, copied from the schedule so later protocol changes don't rewrite history. |
| StvDbContext | class | Database tables of the Study visits module and how they are stored (keys, lengths, indexes). |
| StdDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| StdDbContextFactory | class | Lets the dotnet ef tool create StdDbContext when a migration is made. Not used when BrightPAS runs. |
| StvDbContextFactory | class | Lets the dotnet ef tool create StvDbContext when a migration is made. Not used when BrightPAS runs. |

## [StudyService.cs](../../src/Modules/BrightPAS.Modules.Studies/StudyService.cs)

| Name | Kind | Note |
|---|---|---|
| St | class | Small helpers for the study register: trimmed text, patient names and the shape of trial registry numbers. |
| StudyEdit | record | Request body for POST /api/studies/. |
| ApprovalEdit | record | Request body for POST /api/studies/approvals. |
| EnrolSubmit | record | Request body for POST /api/studies/enrol. |
| ReconsentSubmit | record | Request body for POST /api/studies/participants/{id:guid}/reconsent. |
| EndSubmit | record | Request body for POST /api/studies/participants/{id:guid}/end. |
| ContactEdit | record | Request body for POST /api/studies/contact. |
| PublicationEdit | record | Request body for POST /api/studies/publications. |
| StudyRow | record | Returned by StudyService.ListAsync. |
| ApprovalRow | record | Returned by StudyService.Row. |
| ParticipantRow | record | Input to StudyService.StudyDetail. |
| StudyDetail | record | Returned by StudyService.GetAsync. |
| Reminder | record | Returned by StudyService.RemindersAsync. |
| Candidate | record | Part of CandidateResult.Candidates. |
| CandidateResult | record | Returned by StudyService.CandidatesAsync. |
| BannerStudy | record | Input to StudyService.Banner. |
| Banner | record | Returned by StudyService.BannerAsync. |
| SovereigntyRow | record | Returned by StudyService.SovereigntyAsync. |
| StudyService | class | Research studies (0.88.0, ADR 0105). A study can only recruit with current ethics and locality approvals (and Māori consultation and a CARE statement when it uses Māori data). Consent is recorded against the study's consent version: when the version changes, every enrolled participant is flagged for re-consent. The eligible-patient search only suggests: it skips current participants and anyone who said no to research contact (test patients are marked), and each search is audited. Clinicians decide who is approached. |

## [StudyVisitService.cs](../../src/Modules/BrightPAS.Modules.Studies/StudyVisitService.cs)

| Name | Kind | Note |
|---|---|---|
| ScheduleItemEdit | record | Part of ScheduleVisitEdit.Items. |
| ScheduleVisitEdit | record | Request body for POST /api/studyvisits/schedule. |
| VisitRecord | record | Request body for POST /api/studyvisits/{id:guid}/record. |
| VisitItemRow | record | Input to StudyVisitService.VisitRow. |
| VisitRow | record | Returned by StudyVisitService.VisitsAsync and StudyVisitService.RowsAsync. |
| SplitItem | record | Input to StudyVisitService.SplitStudy. |
| SplitStudy | record | Part of BillingSplit.Studies. |
| BillingSplit | record | Returned by StudyVisitService.SplitAsync. |
| WhoPaysItem | record | Part of WhoPays.Items. |
| WhoPays | record | Returned by StudyVisitService.WhoPaysAsync. |
| StudyVisitService | class | Study visits (0.88.0, ADR 0105). The protocol's visit schedule (day N after enrolment, with a window) lists each test or procedure and who pays for it. Visits are made for a participant at enrolment; a visit done outside its window needs a note (a protocol deviation). The billing split totals sponsor and hospital costs, and "who pays" tells reception and billing staff which items on a day are the sponsor's. |

## Tables

- [bio.Moves](../data-dictionary/bio.md#biomoves)
- [bio.Samples](../data-dictionary/bio.md#biosamples)
- [rdat.Monitors](../data-dictionary/rdat.md#rdatmonitors)
- [rdat.Projects](../data-dictionary/rdat.md#rdatprojects)
- [rfin.Budget](../data-dictionary/rfin.md#rfinbudget)
- [rfin.Counter](../data-dictionary/rfin.md#rfincounter)
- [rfin.InvoiceLines](../data-dictionary/rfin.md#rfininvoicelines)
- [rfin.Invoices](../data-dictionary/rfin.md#rfininvoices)
- [std.Approvals](../data-dictionary/std.md#stdapprovals)
- [std.ContactPreferences](../data-dictionary/std.md#stdcontactpreferences)
- [std.Counter](../data-dictionary/std.md#stdcounter)
- [std.Participants](../data-dictionary/std.md#stdparticipants)
- [std.Publications](../data-dictionary/std.md#stdpublications)
- [std.Settings](../data-dictionary/std.md#stdsettings)
- [std.Studies](../data-dictionary/std.md#stdstudies)
- [stv.Schedule](../data-dictionary/stv.md#stvschedule)
- [stv.ScheduleItems](../data-dictionary/stv.md#stvscheduleitems)
- [stv.VisitItems](../data-dictionary/stv.md#stvvisititems)
- [stv.Visits](../data-dictionary/stv.md#stvvisits)
- [tmed.Excursions](../data-dictionary/tmed.md#tmedexcursions)
- [tmed.Kits](../data-dictionary/tmed.md#tmedkits)
- [tmed.Unblindings](../data-dictionary/tmed.md#tmedunblindings)
- [tsaf.Counter](../data-dictionary/tsaf.md#tsafcounter)
- [tsaf.Events](../data-dictionary/tsaf.md#tsafevents)
- [tsaf.Reports](../data-dictionary/tsaf.md#tsafreports)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/biobank/` | BioAny | BiobankModule.Id | BiobankService.ListAsync |
| POST `/api/biobank/` | BioWork | BiobankModule.Id | BiobankService.CollectAsync |
| POST `/api/biobank/consent-check` | BioManage | BiobankModule.Id | BiobankService.ConsentCheckAsync |
| GET `/api/biobank/{id:guid}/history` | BioAny | BiobankModule.Id | BiobankService.HistoryAsync |
| POST `/api/biobank/{id:guid}/move` | BioManage | BiobankModule.Id | BiobankService.MoveAsync |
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
| GET `/api/researchfinance/invoices` | RfinAny | ResearchFinanceModule.Id | ResearchFinanceService.InvoicesAsync |
| POST `/api/researchfinance/invoices` | RfinManage | ResearchFinanceModule.Id | ResearchFinanceService.InvoiceAsync |
| GET `/api/researchfinance/invoices/{id:guid}` | RfinAny | ResearchFinanceModule.Id | ResearchFinanceService.InvoiceByIdAsync |
| POST `/api/researchfinance/invoices/{id:guid}/status` | RfinManage | ResearchFinanceModule.Id | ResearchFinanceService.SetStatusAsync |
| POST `/api/researchfinance/lines` | RfinManage | ResearchFinanceModule.Id | ResearchFinanceService.SaveLineAsync |
| DELETE `/api/researchfinance/lines/{id:guid}` | RfinManage | ResearchFinanceModule.Id | ResearchFinanceService.DeleteLineAsync |
| GET `/api/researchfinance/summary` | RfinAny | ResearchFinanceModule.Id | ResearchFinanceService.SummaryAsync |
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
| GET `/api/trialmeds/accountability` | TmedAny | TrialMedsModule.Id | TrialMedService.AccountabilityAsync |
| POST `/api/trialmeds/excursions` | TmedManage | TrialMedsModule.Id | TrialMedService.ExcursionAsync |
| GET `/api/trialmeds/kits` | TmedAny | TrialMedsModule.Id | TrialMedService.KitsAsync |
| POST `/api/trialmeds/kits/{id:guid}/destroy` | TmedManage | TrialMedsModule.Id | TrialMedService.DestroyAsync |
| POST `/api/trialmeds/kits/{id:guid}/dispense` | TmedWork | TrialMedsModule.Id | TrialMedService.DispenseAsync |
| POST `/api/trialmeds/kits/{id:guid}/return` | TmedWork | TrialMedsModule.Id | TrialMedService.ReturnAsync |
| POST `/api/trialmeds/kits/{id:guid}/unblind` | TmedUnblind | TrialMedsModule.Id | TrialMedService.UnblindAsync |
| POST `/api/trialmeds/receive` | TmedManage | TrialMedsModule.Id | TrialMedService.ReceiveAsync |
| POST `/api/trialmeds/release` | TmedManage | TrialMedsModule.Id | TrialMedService.ReleaseAsync |
| GET `/api/trialmeds/unblindings` | TmedAny | TrialMedsModule.Id | TrialMedService.UnblindingsAsync |
| GET `/api/trialsafety/` | TsafAny | TrialSafetyModule.Id | AdverseEventService.ListAsync |
| POST `/api/trialsafety/` | TsafWrite | TrialSafetyModule.Id | AdverseEventService.RecordAsync |
| GET `/api/trialsafety/{id:guid}` | TsafAny | TrialSafetyModule.Id | AdverseEventService.FindAsync |
| POST `/api/trialsafety/{id:guid}/cioms/email` | TsafReport | TrialSafetyModule.Id | BrightPAS.Modules.Reminders.ReminderService.SettingsAsync, AdverseEventService.ReportAsync |
| POST `/api/trialsafety/{id:guid}/drug` | TsafWrite | TrialSafetyModule.Id | AdverseEventService.DrugAsync |
| POST `/api/trialsafety/{id:guid}/outcome` | TsafWrite | TrialSafetyModule.Id | AdverseEventService.OutcomeAsync |
| POST `/api/trialsafety/{id:guid}/reports` | TsafReport | TrialSafetyModule.Id | AdverseEventService.ReportAsync |
| GET `/api/trialsafety/{id:guid}/text` | TsafAny | TrialSafetyModule.Id | AdverseEventService.ReportTextAsync |
