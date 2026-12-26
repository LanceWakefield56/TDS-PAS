# BrightPAS.Web

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The web app: API endpoints, background workers, PDFs, security, links between modules, demonstration data and the React screens (ClientApp).

## [Api/AccessEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/AccessEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| AccessEndpoints | class | Security and access (0.86.0, ADR 0103), part of the base system: passkey, smart card and badge sign-in (/api/auth/…), your own passkeys (/api/access/me), administration (/api/access) and SCIM 2.0 user sync (/scim/v2). |
| AccessEndpoints.PasskeyFinish | record | Request body for POST /api/auth/passkey/complete and POST /api/access/me/passkeys/complete. |
| AccessEndpoints.BadgeBody | record | Request body for POST /api/auth/badge. |
| AccessEndpoints.ScimBody | record | Request body for PUT /api/access/sync. |
| AccessEndpoints.CardRootsBody | record | Request body for PUT /api/access/card-roots. |

## [Api/AccreditationEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/AccreditationEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| AccreditationEndpoints | class | Accreditation (0.92.0, ADR 0109): standards, clauses, evidence, gap list and evidence pack under /api/accreditation. The rules are in AccreditationService. |
| AccreditationEndpoints.StarterRequest | record | Request body for POST /api/accreditation/starter. |
| AccreditationEndpoints.ClauseListRequest | record | Request body for POST /api/accreditation/{id:guid}/clauses. |
| AccreditationEndpoints.GapActionRequest | record | Request body for POST /api/accreditation/clauses/{id:guid}/action. |
| AccreditationEndpoints.AccreditationDownload | record | Request body for the gap list and evidence pack downloads. |

## [Api/AdminEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/AdminEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| AdminEndpoints | class | System administration API: users, roles and permissions, organisation settings and the audit log (administrator permissions only). |
| AdminEndpoints.CreateUserRequest | record | Request body for POST /api/admin/users/. |
| AdminEndpoints.RolesRequest | record | Request body for PUT /api/admin/users/{id:guid}/roles. |
| AdminEndpoints.PasswordRequest | record | Request body for POST /api/admin/users/{id:guid}/reset-password. |
| AdminEndpoints.LicenceUpload | record | Request body for POST /api/admin/licence/. |

## [Api/AdoptionEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/AdoptionEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| AdoptionEndpoints | class | Security people-proofing, service and adoption (0.79.0, ADR 0096): /api/awareness, /api/training, /api/helpdesk, /api/migration and /api/erp. Each is its own licence. |
| AdoptionEndpoints.AnswersBody | record | Request body for POST /api/awareness/lessons/{key}, POST /api/training/courses/{id:guid} and others. |
| AdoptionEndpoints.CampaignBody | record | Request body for POST /api/awareness/campaigns. |
| AdoptionEndpoints.ReportCheckBody | record | Request body for PUT /api/awareness/reports/{id:guid}. |
| AdoptionEndpoints.NoteBody | record | Request body for PUT /api/awareness/alerts/{id:guid}. |
| AdoptionEndpoints.DownloadBody | record | Request body for POST /api/awareness/campaigns/{id:guid}/download and POST /api/training/certificates/{id:guid}/pdf. |
| AdoptionEndpoints.TicketNoteBody | record | Request body for POST /api/helpdesk/tickets/{id:guid}/notes. |
| AdoptionEndpoints.CheckBody | record | Request body for POST /api/migration/check. |
| AdoptionEndpoints.PeriodBody | record | Request body for POST /api/erp/journal and POST /api/erp/time. |

## [Api/AgedCareEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/AgedCareEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| AgedCareEndpoints | class | Aged care and rehabilitation (0.91.0, ADR 0108): /api/agedcare and /api/rehab. |
| AgedCareEndpoints.ImportBody | record | Apply = false checks the file and saves nothing. |
| AgedCareEndpoints.OutcomesDownload | record | Request body for POST /api/rehab/outcomes/download. |

## [Api/AnalyticsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/AnalyticsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| AnalyticsEndpoints | class | Hospital analytics (0.63.0, ADR 0080): measures, boards, dashboards, targets, refresh and export. |
| AnalyticsEndpoints.RefreshBody | record | Request body for POST /api/analytics/refresh. |
| AnalyticsEndpoints.ExportBody | record | Request body for POST /api/analytics/export. |

## [Api/AppsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/AppsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| AppsEndpoints | class | Apps and devices (0.73.0, ADR 0090): /api/staffapp, /api/kiosk and /api/nursecall. Each is its own licence. |
| AppsEndpoints.TextBody | record | Request body for POST /api/staffapp/conversations/{id:guid}/messages and POST /api/nursecall/import. |
| AppsEndpoints.KioskBody | record | Request body for POST /api/kiosk/checkin. |

## [Api/AssetsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/AssetsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| AssetsEndpoints | class | Assets & CSSD (0.13.0): equipment and maintenance, CSSD traceability, endoscopes, loan sets, nonconformance, stock, implants, purchasing. |
| AssetsEndpoints.ReasonRequest | record | Request body for POST /api/assets/equipment/{id:guid}/lockout, POST /api/assets/equipment/{id:guid}/return and others. |
| AssetsEndpoints.SettingsRequest | record | Request body for PUT /api/assets/settings. |
| AssetsEndpoints.AddTraysRequest | record | Request body for POST /api/assets/tray-sets/{id:guid}/trays. |
| AssetsEndpoints.BarcodeRequest | record | Request body for POST /api/assets/trays/return and POST /api/assets/trays/pack. |
| AssetsEndpoints.IssueRequest | record | Request body for POST /api/assets/trays/issue. |
| AssetsEndpoints.ReleaseRequest | record | Request body for POST /api/assets/cycles/{id:guid}/release. |
| AssetsEndpoints.ContentsRequest | record | Request body for POST /api/assets/cycles/{id:guid}/contents. |
| AssetsEndpoints.IndicatorRequest | record | Request body for POST /api/assets/cycles/{id:guid}/indicators. |
| AssetsEndpoints.CssdSettingsRequest | record | Request body for PUT /api/assets/cssd-settings. |
| AssetsEndpoints.ImportRequest | record | Request body for POST /api/assets/cycles/import. |
| AssetsEndpoints.ParseRequest | record | Request body for POST /api/assets/cycles/parse. |
| AssetsEndpoints.LoanAdvance | record | Request body for POST /api/assets/loans/{id:guid}/advance. |
| AssetsEndpoints.OrderRequest | record | Request body for POST /api/assets/orders. |
| AssetsEndpoints.StatusRequest | record | Request body for POST /api/assets/orders/{id:guid}/status. |
| AssetsEndpoints.ReceiveRequest | record | Request body for POST /api/assets/orders/{id:guid}/receive. |
| AssetsEndpoints.AdjustRequest | record | Request body for POST /api/assets/stock/lots/{id:guid}/adjust. |
| AssetsEndpoints.XeroRequest | record | Request body for POST /api/assets/xero/bills. |

## [Api/AuthEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/AuthEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| AuthEndpoints | class | Sign-in, two-step codes, sign-out and password change. |
| AuthEndpoints.LoginRequest | record | Request body for POST /api/auth/login. |
| AuthEndpoints.CodeRequest | record | Request body for POST /api/auth/mfa and POST /api/auth/enrol/complete. |

## [Api/BatchJobEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/BatchJobEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| BatchJobEndpoints | class | 0.52.0 (ADR 0069): Messaging › Batch jobs – scheduled extract, transform and load. |
| BatchJobWorker | class | Runs batch jobs when they are due (one server in a farm). |

## [Api/BedsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/BedsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| BedsEndpoints | class | Bed management and admissions (0.55.0, ADR 0072): bed board, bed requests, admit / move / discharge, bed states, wards and beds, figures, settings. |
| BedsEndpoints.RequestBody | record | Request body for POST /api/beds/requests. |
| BedsEndpoints.BedBody | record | Request body for POST /api/beds/admissions/{id:guid}/admit and POST /api/beds/admissions/{id:guid}/move. |
| BedsEndpoints.ExpectedBody | record | Request body for POST /api/beds/admissions/{id:guid}/expected. |
| BedsEndpoints.CancelBody | record | Request body for POST /api/beds/admissions/{id:guid}/cancel. |
| BedsEndpoints.StateBody | record | Request body for POST /api/beds/beds/{id:guid}/state. |

## [Api/CareEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/CareEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| CareEndpoints | class | Flow, community and care (0.74.0, ADR 0091): /api/flow, /api/community, /api/endoflife and /api/pastoral. Each is its own licence. |
| CareEndpoints.StatusBody | record | Request body for POST /api/community/enrolments/{id:guid}/status. |
| CareEndpoints.NoteBody | record | Request body for POST /api/community/contacts/{id:guid}/done and POST /api/pastoral/requests/{id:guid}/visited. |
| CareEndpoints.ReasonBody | record | Request body for POST /api/endoflife/resus/{id:guid}/end. |

## [Api/ClaimsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ClaimsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ClaimsEndpoints | class | Claims & payments (spec 7.12, ADR 0039): funders, prior approvals, claims, remittances, Xero, EFTPOS and NHI/HPI lookups. |
| ClaimsEndpoints.NewClaim | record | Request body for POST /api/claims/. |
| ClaimsEndpoints.ReadyRequest | record | Request body for POST /api/claims/{id:guid}/ready. |
| ClaimsEndpoints.ResponseRequest | record | Request body for POST /api/claims/{id:guid}/response. |
| ClaimsEndpoints.ReasonRequest | record | Request body for POST /api/claims/{id:guid}/write-off. |
| ClaimsEndpoints.BatchRequest | record | Request body for POST /api/claims/batches. |
| ClaimsEndpoints.RemittanceRequest | record | Request body for POST /api/claims/remittances. |
| ClaimsEndpoints.XeroExportRequest | record | Request body for POST /api/claims/xero/export. |
| ClaimsEndpoints.TerminalStart | record | Request body for POST /api/claims/terminal. |
| ClaimsEndpoints.TerminalSettingsRequest | record | Request body for PUT /api/claims/terminal/settings. |
| ClaimsEndpoints.TerminalRefundRequest | record | Request body for POST /api/claims/terminal/{id:guid}/refund. |
| ClaimsEndpoints.AcceptRequest | record | Request body for POST /api/identity/nhi/{patientId:guid}/accept. |
| ClaimsEndpoints.ImportRequest | record | Request body for POST /api/identity/practices/import. |

## [Api/CodingEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/CodingEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| CodingEndpoints | class | Coding & statutory reporting (0.20.0, ADR 0033): coding queue and workbench, code tables, advice, NMDS files, NBRS entries and batches. |
| CodingEndpoints.ReportableRequest | record | Request body for POST /api/coding/events/{id:guid}/reportable. |
| CodingEndpoints.MessageRequest | record | Request body for POST /api/coding/events/{id:guid}/health-nz-error. |
| CodingEndpoints.TextRequest | record | Request body for POST /api/coding/codes/import and POST /api/coding/nbrs/acknowledgement. |
| CodingEndpoints.PeriodRequest | record | Request body for POST /api/coding/nmds/files. |
| CodingEndpoints.MarkRequest | record | Request body for POST /api/coding/nmds/files/{id:guid}/mark. |
| CodingEndpoints.DownloadRequest | record | Request body for POST /api/coding/nmds/files/{id:guid}/download and POST /api/coding/nbrs/batches/{id:guid}/download. |
| CodingEndpoints.RegistrationRequest | record | Request body for PUT /api/coding/clinicians/{id:guid}. |

## [Api/ConsentEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ConsentEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ConsentEndpoints | class | E-consent and patient education (0.29.0, ADR 0042): information sheets, consents per booking, and the patient's own secure link. |
| ConsentEndpoints.SheetRequest | record | Request body for POST /api/consent/sheets and PUT /api/consent/sheets/{id:guid}. |
| ConsentEndpoints.ApproveRequest | record | Request body for POST /api/consent/sheets/{id:guid}/approve. |
| ConsentEndpoints.PrepareRequest | record | Request body for POST /api/consent/. |
| ConsentEndpoints.DraftRequest | record | Request body for PUT /api/consent/{id:guid}. |
| ConsentEndpoints.TextRequest | record | Request body for POST /api/consent/questions/{questionId:guid}/answer. |
| ConsentEndpoints.ReasonRequest | record | Request body for POST /api/consent/{id:guid}/withdraw. |
| ConsentEndpoints.SettingsRequest | record | Request body for PUT /api/consent/settings. |
| ConsentEndpoints.ConfirmRequest | record | Request body for POST /api/consent/{id:guid}/confirm. |
| ConsentEndpoints.AnaestheticRequest | record | Request body for POST /api/consent/{id:guid}/anaesthetic. |
| ConsentEndpoints.DobRequest | record | Request body for POST /api/e/{token}/open. |
| ConsentEndpoints.ReadRequest | record | Request body for POST /api/e/{token}/read. |
| ConsentEndpoints.AskRequest | record | Request body for POST /api/e/{token}/ask. |
| ConsentEndpoints.SignRequest | record | Request body for POST /api/e/{token}/sign. |
| ConsentEndpoints.WithdrawRequest | record | Request body for POST /api/e/{token}/withdraw. |

## [Api/DatabaseEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/DatabaseEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| DatabaseEndpoints | class | Move the database (0.38.0, ADR 0051): system administrators only. |
| DatabaseEndpoints.SwitchRequest | record | Request body for POST /api/admin/database/switch. |

## [Api/DevicesEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/DevicesEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| DevicesEndpoints | class | Devices & SaferSleep (0.17.0, ADR 0029): monitor register and live status, connecting patients, validating readings, SaferSleep records. |
| DevicesEndpoints.MonitorEdit | record | Request body for POST /api/devices/monitors and PUT /api/devices/monitors/{id:guid}. |
| DevicesEndpoints.ConnectRequest | record | Request body for POST /api/devices/episodes/{id:guid}/connect. |
| DevicesEndpoints.RejectRequest | record | Request body for POST /api/devices/captures/{id:guid}/reject. |
| DevicesEndpoints.FileRequest | record | Request body for POST /api/devices/records/{id:guid}/file. |

## [Api/DicomEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/DicomEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| DicomEndpoints | class | DICOM services (0.67.0, ADR 0084): node settings, registered nodes, echo, send, query and retrieve, SR, de-identified copies. |
| DicomEndpoints.QueryBody | record | Request body for POST /api/dicom/nodes/{id:guid}/query. |
| DicomEndpoints.RetrieveBody | record | Request body for POST /api/dicom/nodes/{id:guid}/retrieve. |
| DicomEndpoints.SendBody | record | Request body for POST /api/dicom/studies/{id:guid}/send. |
| DicomEndpoints.DeidentifyBody | record | Request body for POST /api/dicom/studies/{id:guid}/deidentify. |
| DicomWebEndpoints | class | DICOMweb (0.67.0): QIDO-RS search, WADO-RS retrieve (whole study, series, instance, metadata, rendered) and STOW-RS store, over HTTPS for signed-in users with DICOM permissions. Off unless switched on in DICOM set-up. Filed studies only; every retrieve is audited. |

## [Api/DisplayEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/DisplayEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| UiPreferences | record | Look and help (0.38.0): theme, text size and tips. A starting look set by an administrator, and each person's own choice. 0.43.0: language too (null = the organisation's starting language). |
| UiPreferencesService | class | Reads and saves each user's theme and tips. |
| DisplayEndpoints | class | Theme and tips for the signed-in user. |

## [Api/DrgEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/DrgEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| DrgEndpoints | class | DRG groupers and casemix (0.61.0, ADR 0078): episodes, grouping, official grouper files, figures, versions and tables. |
| DrgEndpoints.TextBody | record | Request body for POST /api/drg/results, POST /api/drg/versions/{id:guid}/groups and others. |
| DrgEndpoints.GroupBody | record | Request body for POST /api/drg/group. |
| DrgEndpoints.ExportBody | record | Request body for POST /api/drg/export. |

## [Api/EBookingsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/EBookingsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| EBookingsEndpoints | class | Bookings from specialists' rooms (0.28.0, ADR 0041): the rooms send requests through the portal; the booking office reviews them onto the waitlist. |
| EBookingsEndpoints.TextRequest | record | Request body for POST /api/ebookings/rooms/{id:guid}/messages and POST /api/ebookings/{id:guid}/messages. |
| EBookingsEndpoints.ReasonRequest | record | Request body for POST /api/ebookings/rooms/{id:guid}/withdraw and POST /api/ebookings/{id:guid}/decline. |
| EBookingsEndpoints.MatchRequest | record | Request body for POST /api/ebookings/{id:guid}/match. |
| EBookingsEndpoints.RegisterRequest | record | Request body for POST /api/ebookings/{id:guid}/register. |
| EBookingsEndpoints.SettingsEdit | record | Request body for PUT /api/ebookings/settings. |

## [Api/EdEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/EdEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| EdEndpoints | class | Emergency department (0.54.0, ADR 0071): the ED board, arrivals, triage, bays, seen by, decisions, departure, figures, settings. |
| EdEndpoints.TriageRequest | record | Request body for POST /api/ed/{id:guid}/triage. |
| EdEndpoints.AssignRequest | record | Request body for POST /api/ed/{id:guid}/assign. |
| EdEndpoints.SeenRequest | record | Request body for POST /api/ed/{id:guid}/seen. |
| EdEndpoints.AdmitRequest | record | Request body for POST /api/ed/{id:guid}/admit. |

## [Api/EmpiEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/EmpiEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| EmpiEndpoints | class | Master patient index (0.62.0, ADR 0079): identities, review list, duplicate scan, cross-reference, systems and settings. |
| EmpiEndpoints.TextBody | record | Request body for POST /api/empi/import and POST /api/empi/identities/{id:guid}/unlink. |
| EmpiEndpoints.DecideBody | record | Request body for POST /api/empi/candidates/{id:guid}/decide. |
| EmpiEndpoints.LinkBody | record | Request body for POST /api/empi/identities/{id:guid}/link. |

## [Api/EmrEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/EmrEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| EmrEndpoints | class | Clinical record (eMR, 0.14.0): episode per theatre booking, checklist, intra-op, counts, observations, medicines, controlled drugs, notes, discharge. |
| EmrEndpoints.AdmitRequest | record | Request body for POST /api/emr/episodes/{id:guid}/admit. |
| EmrEndpoints.StageRequest | record | Request body for POST /api/emr/episodes/{id:guid}/stage. |
| EmrEndpoints.ResolveRequest | record | Request body for POST /api/emr/counts/{id:guid}/resolve. |
| EmrEndpoints.SpecimenStep | record | Request body for POST /api/emr/specimens/{id:guid}/step. |
| EmrEndpoints.DraftNote | record | Request body for PUT /api/emr/notes/{id:guid}. |
| EmrEndpoints.NewDrug | record | Request body for POST /api/emr/controlled-drugs. |

## [Api/EndoRecord.cs](../../src/Platform/BrightPAS.Web/Api/EndoRecord.cs)

| Name | Kind | Note |
|---|---|---|
| EndoRecord | class | Builds the endoscopy record for the screen and the data for the PDF reports, joining theatre, patients, assets (scopes) and eMR (sedation). |

## [Api/EndoscopyEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/EndoscopyEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| EndoscopyEndpoints | class | Endoscopy (0.15.0, ADR 0027): procedures, structured findings, pictures and video, reports, quality indicators, tower settings. |
| EndoscopyEndpoints.AmendRequest | record | Request body for POST /api/endoscopy/procedures/{id:guid}/amend. |
| EndoscopyEndpoints.VideoStart | record | Request body for POST /api/endoscopy/procedures/{id:guid}/videos. |
| EndoscopyEndpoints.VideoFinish | record | Request body for POST /api/endoscopy/videos/{mediaId:guid}/finish. |
| EndoscopyEndpoints.AssignRequest | record | Request body for POST /api/endoscopy/media/{mediaId:guid}/assign. |
| EndoscopyEndpoints.AdviceEdit | record | Request body for PUT /api/endoscopy/advice. |
| EndoscopyEndpoints.ReportRequest | record | Request body for POST /api/endoscopy/procedures/{id:guid}/report-pdf. |
| EndoscopyEndpoints.SaveRequest | record | Request body for POST /api/endoscopy/procedures/{id:guid}/save-to-record. |
| EndoscopyEndpoints.NbspExtract | record | Request body for POST /api/endoscopy/nbsp/extract. |
| EndoscopyEndpoints.RetentionRequest | record | Request body for PUT /api/endoscopy/retention. |
| EndoscopyEndpoints.ArchiveRequest | record | Request body for POST /api/endoscopy/media/{mediaId:guid}/archive. |
| EndoscopyEndpoints.EndoSettings | record | Request body for PUT /api/endoscopy/settings. |

## [Api/EngagementEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/EngagementEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| PortalViewer | record | Who opened the portal: the patient's own link, or (0.81.0) a family member / carer with a proxy link limited to some areas. |
| EngagementEndpoints | class | Patient engagement (0.81.0, ADR 0098): /api/esign, /api/contact, /api/proxy, /api/medcerts, /api/recordreq, the signing link /api/s/{token} and the portal additions under /api/my/{token} (chat, signing, certificates). |
| EngagementEndpoints.ReasonBody | record | Request body for POST /api/esign/requests/{id:guid}/cancel, POST /api/proxy/grants/{id:guid}/revoke and others. |
| EngagementEndpoints.DownloadBody | record | Request body for POST /api/medcerts/certificates/{id:guid}/pdf and POST /api/recordreq/requests/{id:guid}/pack. |
| EngagementEndpoints.ChatText | record | Request body for POST /api/contact/chats/{id:guid}/reply. |
| EngagementEndpoints.CampaignBody | record | Request body for POST /api/contact/campaigns. |
| EngagementEndpoints.ItemsBody | record | Request body for POST /api/recordreq/requests/{id:guid}/items. |
| EngagementEndpoints.DobBody | record | Request body for POST /api/s/{token}/open, POST /api/s/{token}/document and others. |
| EngagementEndpoints.SignBody | record | Request body for POST /api/s/{token}/sign and POST /api/my/{token}/sign/{signerId:guid}. |
| EngagementEndpoints.PortalChatBody | record | Request body for POST /api/my/{token}/chat. |

## [Api/EquityEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/EquityEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| EquityEndpoints | class | Equity, funding and workplace (0.82.0, ADR 0099): /api/eligibility, /api/equity, /api/aubilling, /api/wardaudits, /api/visitors, /api/staffhealth. |
| EquityEndpoints.DownloadBody | record | Password for an encrypted download. |
| EquityEndpoints.CsvBody | record | Request body for POST /api/aubilling/items/import and POST /api/aubilling/claims/import. |
| EquityEndpoints.IwiBody | record | Request body for PUT /api/equity/patients/{id:guid}/iwi. |
| EquityEndpoints.ReviewBody | record | Request body for POST /api/equity/patients/{id:guid}/review. |
| EquityEndpoints.FinishBody | record | Request body for POST /api/wardaudits/runs/{id:guid}/finish. |
| EquityEndpoints.StartBody | record | Request body for POST /api/wardaudits/runs. |
| EquityEndpoints.TraceBody | record | Request body for POST /api/visitors/trace. |
| EquityEndpoints.HhBody | record | Request body for POST /api/wardaudits/export/handhygiene. |
| EquityEndpoints.ResultBody | record | Request body for POST /api/staffhealth/followups/{id:guid}/done. |
| EquityEndpoints.SelfExposure | record | Request body for POST /api/staffhealth/me/exposure. |

## [Api/EstimatesEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/EstimatesEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| EstimatesEndpoints | class | Procedure estimates (0.21.0, ADR 0034): builder, estimates list, PDF/email/Incisive, outbox, templates, price list admin and imports. |
| EstimatesEndpoints.SaveRequest | record | Request body for POST /api/estimates/ and PUT /api/estimates/{id:guid}. |
| EstimatesEndpoints.ReasonRequest | record | Request body for POST /api/estimates/{id:guid}/cancel. |
| EstimatesEndpoints.LinkRequest | record | Request body for POST /api/estimates/{id:guid}/link-patient. |
| EstimatesEndpoints.ExportRequest | record | Request body for POST /api/estimates/{id:guid}/pdf, POST /api/estimates/archive/{archiveId:guid} and others. |
| EstimatesEndpoints.TemplateSaveRequest | record | Request body for POST /api/estimates/templates and PUT /api/estimates/templates/{id:guid}/from-estimate. |
| EstimatesEndpoints.FeesRequest | record | Request body for PUT /api/estimates/admin/procedures/{id:guid}/fees. |
| EstimatesEndpoints.ConsumablesRequest | record | Request body for PUT /api/estimates/admin/procedures/{id:guid}/consumables. |

## [Api/FollowUpEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/FollowUpEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| FollowUpEndpoints | class | Post-operative follow-up and SSI surveillance (spec 7.26, ADR 0037). |
| FollowUpEndpoints.SettingsRequest | record | Request body for PUT /api/followup/settings. |
| FollowUpEndpoints.RescheduleRequest | record | Request body for POST /api/followup/contacts/{id:guid}/reschedule. |
| FollowUpEndpoints.AssignRequest | record | Request body for POST /api/followup/contacts/{id:guid}/assign. |
| FollowUpEndpoints.ReasonRequest | record | Request body for POST /api/followup/contacts/{id:guid}/cancel and POST /api/followup/contacts/{id:guid}/close-escalation. |
| FollowUpEndpoints.IncidentRequest | record | Request body for POST /api/followup/contacts/{id:guid}/incident. |
| FollowUpEndpoints.ConfirmRequest | record | Request body for POST /api/followup/ssi/{id:guid}/confirm. |
| FollowUpEndpoints.DobRequest | record | Request body for POST /api/c/{token}/open. |
| FollowUpEndpoints.CheckInRequest | record | Request body for POST /api/c/{token}/submit. |

## [Api/FormDesignerEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/FormDesignerEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| FormDesignerEndpoints | class | Form designer, form import and filling in forms (spec 7.23, ADR 0038). |
| FormDesignerEndpoints.CreateRequest | record | Request body for POST /api/forms/designer/forms. |
| FormDesignerEndpoints.ImportRequest | record | Request body for POST /api/forms/designer/import. |
| FormDesignerEndpoints.PublishRequest | record | Request body for POST /api/forms/designer/versions/{id:guid}/publish. |
| FormDesignerEndpoints.StartRequest | record | Request body for POST /api/forms/designer/entries. |
| FormDesignerEndpoints.SaveRequest | record | Request body for PUT /api/forms/designer/entries/{id:guid}. |
| FormDesignerEndpoints.VoidRequest | record | Request body for POST /api/forms/designer/entries/{id:guid}/void. |

## [Api/HospitalEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/HospitalEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| HospitalEdit | record | Request body for POST /api/admin/hospitals/. |
| StaffHospitals | record | Request body for PUT /api/admin/hospitals/staff. |
| HospitalUsage | record | How much one hospital uses BrightPAS, for licence reports. |
| HospitalService | class | 0.68.0 (ADR 0085): hospitals (sites) with their own time zone and currency, which staff work where, separation of lists by hospital (off by default) and usage per hospital for licence reporting. |
| HospitalEndpoints | class | The hospitals (sites) of the organisation and which one the user works in. |
| HospitalEndpoints.SeparateRequest | record | Request body for PUT /api/admin/hospitals/separate. |

## [Api/ImagingEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ImagingEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ImagingEndpoints | class | Imaging (PACS) (0.37.0, ADR 0050): studies, upload, filing, the viewer's pictures, imaging requests and settings. |
| ImagingEndpoints.FileRequest | record | Request body for POST /api/imaging/studies/{id:guid}/file. |
| ImagingEndpoints.EpisodeRequest | record | Request body for PUT /api/imaging/studies/{id:guid}/episode. |
| ImagingEndpoints.ReportRequest | record | Request body for PUT /api/imaging/studies/{id:guid}/report. |
| ImagingEndpoints.ExportRequest | record | Request body for POST /api/imaging/studies/{id:guid}/export. |

## [Api/ImportEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ImportEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ImportEndpoints | class | Offline import (0.18.0, ADR 0030): when a device or interface connection is down, its messages can be imported from a file – USB stick, network share or a file the sending system saved. One file per request (the browser sends each chosen file in turn), as the raw body with its name in X-File-Name. HL7 files may hold many messages; ZIPs are opened (with limits). |

## [Api/InsightEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/InsightEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| InsightEndpoints | class | Reporting platform (0.76.0, ADR 0093): /api/reports, /api/warehouse, /api/governance and /api/returns. Each is its own licence. |
| InsightEndpoints.RunBody | record | Request body for POST /api/reports/run and POST /api/reports/export. |
| InsightEndpoints.LoadBody | record | Request body for POST /api/warehouse/load. |
| InsightEndpoints.ReturnBody | record | Request body for POST /api/returns/. |
| InsightEndpoints.SubmitBody | record | Request body for POST /api/returns/{id:guid}/submitted. |
| InsightEndpoints.DownloadBody | record | Request body for POST /api/returns/{id:guid}/download. |

## [Api/InteropEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/InteropEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| InteropEndpoints | class | Interoperability (0.75.0, ADR 0092): /api/exchange, /api/terminology and /api/openehr. Each is its own licence. |
| InteropEndpoints.ShareBody | record | Request body for POST /api/exchange/shares. |
| InteropEndpoints.OptOutBody | record | Request body for POST /api/exchange/patients/{id:guid}/optout. |
| InteropEndpoints.ReceiveBody | record | Request body for POST /api/exchange/inbox. |
| InteropEndpoints.ReviewBody | record | Request body for POST /api/exchange/inbox/{id:guid}/review. |
| InteropEndpoints.DownloadBody | record | Request body for POST /api/exchange/shares/{id:guid}/download and POST /api/openehr/compositions/{id:guid}/download. |
| InteropEndpoints.ImportBody | record | Request body for POST /api/terminology/systems/{code}/import. |
| InteropEndpoints.ComposeBody | record | Request body for POST /api/openehr/compositions. |

## [Api/JourneyEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/JourneyEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| JourneyEndpoints | class | Patient journey, Today list and day board (ADR 0036). Read only; every action opens the screen that does the job. |

## [Api/LabRequestEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/LabRequestEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| LabRequestEndpoints | class | Blood tests and booking (0.80.0, ADR 0097): /api/labrequests (requests to outside laboratories, forms, tube labels, electronic orders, result copies, results released to the portal, standing orders) and /api/selfbook (online clinics, rooms booking, short-notice list). |
| LabRequestEndpoints.ImportSheetBody | record | Request body for POST /api/labrequests/sheets/import. |
| LabRequestEndpoints.ReasonBody | record | Request body for POST /api/labrequests/requests/{id:guid}/cancel. |
| LabRequestEndpoints.FormBody | record | Request body for POST /api/labrequests/requests/{id:guid}/form. |
| LabRequestEndpoints.LabelsBody | record | Request body for POST /api/labrequests/requests/{id:guid}/labels. |
| LabRequestEndpoints.ReleaseBody | record | Request body for POST /api/labrequests/results/{reportId:guid}/release. |
| LabRequestEndpoints.RoomsBookBody | record | Request body for POST /api/selfbook/rooms/book. |
| LabRequestEndpoints.OfferBody | record | Request body for POST /api/selfbook/shortnotice/{id:guid}/offer. |
| LabRequestEndpoints.AnswerBody | record | Request body for POST /api/selfbook/offers/{id:guid}/answer. |

## [Api/LanguageEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/LanguageEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| LanguageEndpoints | class | Languages (0.43.0): the organisation's own translations (from a translator) on top of the drafts built into the web app. |
| LanguageEndpoints.SaveTranslations | record | Request body for PUT /api/admin/languages/{language}. |

## [Api/LettersEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/LettersEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| LettersEndpoints | class | Letters & documents: letters, templates, GP practices and HealthLink. |
| LettersEndpoints.ReasonRequest | record | Request body for POST /api/letters/{id:guid}/void. |
| LettersEndpoints.PdfRequest | record | Request body for POST /api/letters/{id:guid}/pdf. |

## [Api/LisEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/LisEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| LisEndpoints | class | Laboratory (LIS) (0.59.0, ADR 0076): orders, collection, receipt, results, analyser import, authorisation, amendments, QC, figures, tests, settings. |
| LisEndpoints.TextBody | record | Request body for POST /api/lis/orders/{id:guid}/reject, POST /api/lis/orders/{id:guid}/cancel and others. |
| LisEndpoints.RangesBody | record | Request body for PUT /api/lis/tests/{id:guid}/ranges. |
| LisEndpoints.DeltaBody | record | Request body for PUT /api/lis/tests/{id:guid}/delta. |
| LisEndpoints.ResultsBody | record | Request body for POST /api/lis/orders/{id:guid}/results. |

## [Api/ListPrivacy.cs](../../src/Platform/BrightPAS.Web/Api/ListPrivacy.cs)

| Name | Kind | Note |
|---|---|---|
| ListPrivacy | class | 0.40.0 (ADR 0057): what a person may see about patients on theatre lists, the calendar and the day board. With Permissions.TheatreDetails: everything (name, NHI, MRN, date of birth, notes).Without it: initials and the last three NHI characters, procedure, times and status. The list's own surgeon or anaesthetist (the clinician linked to their account) still sees their own lists in full.Phone, payment, deposit and office fields need Permissions.TheatreBook. Applied on the server, so nothing hidden ever reaches the phone. |

## [Api/McpAndAiEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/McpAndAiEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| McpAndAiEndpoints | class | ADR 0021: an MCP server so AI tools can read the engine's health (never message content or patient identifiers), built-in failure explanations, and the opt-in AI troubleshooting assistant that only ever receives a de-identified summary. |
| McpAndAiEndpoints.McpCreate | record | Request body for POST /api/messaging/mcp-clients. |

## [Api/MedicineEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/MedicineEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| MedicineEndpoints | class | Medical specialties 2 (0.71.0, ADR 0088): /api/renal, /api/bloodbank, /api/cardiology and /api/medscores. Each is its own licence. |
| MedicineEndpoints.ReasonBody | record | Request body for POST /api/bloodbank/units/{id:guid}/discard. |
| MedicineEndpoints.CheckedBody | record | Request body for POST /api/cardiology/devices/{id:guid}/checked. |

## [Api/MedicinesEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/MedicinesEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| MedicinesEndpoints | class | Medicines and medicine safety (0.27.0, ADR 0040): medicines list, rules, checks, allergy links, report. |
| MedicinesEndpoints.CheckRequest | record | Request body for POST /api/medicines/check. |
| MedicinesEndpoints.LinkRequest | record | Request body for PUT /api/medicines/patients/{pid:guid}/allergies/{alertId:guid}. |
| MedicinesEndpoints.AliasRequest | record | Request body for POST /api/medicines/aliases. |
| MedicinesEndpoints.PeekRequest | record | Request body for POST /api/medicines/import/peek. |
| MedicinesEndpoints.ImportRequest | record | Request body for POST /api/medicines/import. |
| MedicinesEndpoints.ApproveRequest | record | Request body for POST /api/medicines/rules/{id:guid}/approve. |
| MedicinesEndpoints.SuggestRequest | record | Request body for POST /api/medicines/rules/{id:guid}/suggest-nzf. |

## [Api/MessagingEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/MessagingEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| MessagingEndpoints | class | Messaging engine (ADR 0021): dashboard, interfaces, messages, flows, mappings, translation tables and the test harness. |
| MessagingEndpoints.ReasonRequest | record | Request body for POST /api/messaging/messages/{id:guid}/replay and POST /api/messaging/versions/{id:guid}/rollback. |
| MessagingEndpoints.NoteRequest | record | Request body for POST /api/messaging/tasks/{id:guid}/done, POST /api/messaging/tasks/{id:guid}/cancel and others. |
| MessagingEndpoints.ContentRequest | record | Request body for POST /api/messaging/interfaces/{id:guid}/inject. |
| MessagingEndpoints.ParseRequest | record | Request body for POST /api/messaging/parse. |
| MessagingEndpoints.Base64Request | record | Request body for POST /api/messaging/dicom/convert. |
| MessagingEndpoints.CsvRequest | record | Request body for POST /api/messaging/tables/parse-csv. |
| MessagingEndpoints.PreviewRequest | record | Request body for POST /api/messaging/preview. |
| MessagingEndpoints.NewDraftRequest | record | Request body for POST /api/messaging/mappings/{id:guid}/new-draft. |
| MessagingEndpoints.FlowTestRequest | record | Request body for POST /api/messaging/flows/test. |

## [Api/ModuleEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ModuleEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ModuleEndpoints | class | API endpoints for the licensed modules: lab results, theatre bookings, pre-admission forms, estimates and invoices. |
| ModuleEndpoints.AckRequest | record | Request body for POST /api/labs/{id:guid}/acknowledge. |
| ModuleEndpoints.MatchRequest | record | Request body for POST /api/labs/{id:guid}/match. |
| ModuleEndpoints.ImportRequest | record | Request body for POST /api/labs/import. |
| ModuleEndpoints.CreditNoteRequest | record | Request body for POST /api/billing/invoices/{id:guid}/credit-note. |
| ModuleEndpoints.StatusRequest | record | Request body for POST /api/theatre/bookings/{id:guid}/status. |
| ModuleEndpoints.ReorderRequest | record | Request body for POST /api/theatre/sessions/{id:guid}/order. |
| ModuleEndpoints.GenerateRequest | record | Request body for POST /api/theatre/templates/generate. |
| ModuleEndpoints.AppointmentUpdate | record | Request body for POST /api/theatre/appointments/{id:guid}/status. |
| ModuleEndpoints.CreateFormRequest | record | Request body for POST /api/forms/. |
| ModuleEndpoints.TriageRequest | record | Request body for POST /api/forms/{id:guid}/triage. |
| ModuleEndpoints.DobRequest | record | Request body for POST /api/q/{token}/open. |
| ModuleEndpoints.DayListPdfRequest | record | Request body for POST /api/theatre/lists/pdf. |
| ModuleEndpoints.AnswersRequest | record | Request body for POST /api/q/{token}/save and POST /api/q/{token}/submit. |
| ModuleEndpoints.DocStatusRequest | record | Request body for POST /api/billing/documents/{id:guid}/status. |
| ModuleEndpoints.SettingsRequest | record | Request body for PUT /api/billing/settings. |

## [Api/NursingEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/NursingEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| NursingEndpoints | class | Nursing workforce and ward care (0.39.0, ADR 0055): staffing day, handover, kitchen sheet, discharge, capacity, pathways, staff records and health, loans. |
| NursingEndpoints.EndRequest | record | Request body for POST /api/nursing/pathways/{id:guid}/end. |
| NursingEndpoints.ReasonRequest | record | Request body for POST /api/nursing/loan-items/{id:guid}/withdraw. |
| NursingEndpoints.CloseReferralRequest | record | Request body for POST /api/nursing/care/referrals/{id:guid}/close. |

## [Api/OrdersEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/OrdersEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| OrdersEndpoints | class | Orders and decision support (0.69.0, ADR 0086) under /api/orders. |
| OrdersEndpoints.EndBody | record | Request body for POST /api/orders/{id:guid}/done, POST /api/orders/{id:guid}/cancel and others. |
| OrdersEndpoints.AckBody | record | Request body for POST /api/orders/alerts/{id:guid}/ack. |

## [Api/OrganisationEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/OrganisationEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| OrganisationEndpoints | class | Organisation reference data (read by every signed-in user) and its administration (clinic details, rooms, clinicians, procedures, roles). |
| OrganisationEndpoints.RolePermissions | record | Request body for PUT /api/admin/roles/. |
| OrganisationEndpoints.NewRole | record | Request body for POST /api/admin/roles/. |

## [Api/OutboxEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/OutboxEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| OutboxEndpoints | class | Outbox and send safety (spec 7.19, 7.20, ADR 0038): messages held before release (undo), second-person release, send now, and "sent to the wrong person" – recall or correction notice, a privacy incident in Quality for the Privacy Officer's notifiable-breach assessment. |
| OutboxEndpoints.ReasonRequest | record | Request body for POST /api/outbox/messages/{id:guid}/recall, POST /api/outbox/messages/{id:guid}/send-now and others. |
| OutboxEndpoints.SafetyRequest | record | Request body for PUT /api/outbox/settings. |

## [Api/OutpatientsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/OutpatientsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| OutpatientsEndpoints | class | Outpatients and telehealth (0.56.0, ADR 0073): clinic day, booking, arrival, video/phone visits, outcomes, follow-ups due, clinics and sessions, figures, settings. |
| OutpatientsEndpoints.CancelBody | record | Request body for POST /api/outpatients/appointments/{id:guid}/cancel and POST /api/outpatients/sessions/{id:guid}/cancel. |

## [Api/PackEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/PackEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| PackEndpoints | class | Surgical and clinic packs (0.72.0, ADR 0089): /api/packs. One licence; each pack can be turned off. |
| PackEndpoints.SettingBody | record | Request body for POST /api/packs/settings/{pack}. |

## [Api/PatientEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/PatientEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| PatientEndpoints | class | Patient API: search, register, view and update demographics, alerts and merge – every read and change is audit-logged. |
| PatientEndpoints.AlertRequest | record | Request body for POST /api/patients/{id:guid}/alerts. |

## [Api/PatientRecordsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/PatientRecordsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| PatientRecordsEndpoints | class | Base-system patient features (0.10.0): documents & scanning, identity corrections and merges (second-person check), wristbands and labels (Zebra), emergency transfer pack; plus administrator security settings and staff offboarding. |
| PatientRecordsEndpoints.DeleteRequest | record | Request body for POST /api/patients/documents/{docId:guid}/delete. |
| PatientRecordsEndpoints.PrintRequest | record | Request body for POST /api/patients/{id:guid}/print, POST /api/patients/{id:guid}/print/zpl and others. |
| PatientRecordsEndpoints.TransferExport | record | Request body for POST /api/patients/{id:guid}/transfer-pack/export. |
| PatientRecordsEndpoints.OffboardRequest | record | Request body for POST /api/admin/users/{id:guid}/offboard. |

## [Api/PaymentsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/PaymentsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| PaymentsEndpoints | class | Online payments and statements (0.30.0, ADR 0043): payment links, online card payments, statement runs, and the patient's own payment link. |
| PaymentsEndpoints.LinkRequest | record | Request body for POST /api/payments/links. |
| PaymentsEndpoints.NoteRequest | record | Request body for POST /api/payments/online/{id:guid}/resolve and POST /api/payments/plans/{id:guid}/cancel. |
| PaymentsEndpoints.RunRequest | record | Request body for POST /api/payments/statements/runs. |
| PaymentsEndpoints.DobRequest | record | Request body for POST /api/pay/{token}/open and POST /api/pay/{token}/statement. |
| PaymentsEndpoints.StartRequest | record | Request body for POST /api/pay/{token}/start. |
| PaymentsEndpoints.SimRequest | record | Request body for POST /api/pay/{token}/simulator. |
| PaymentsEndpoints.CheckRequest | record | Request body for POST /api/pay/{token}/check. |
| PaymentsEndpoints.RefundRequest | record | Request body for POST /api/payments/online/{id:guid}/refund. |

## [Api/PerformanceEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/PerformanceEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| PerformanceEndpoints | class | Quality and costing (0.77.0, ADR 0094): /api/dataquality, /api/benchmarking, /api/costing, /api/registries and /api/pophealth. Each is its own licence. |
| PerformanceEndpoints.RangeBody | record | Request body for POST /api/dataquality/run, POST /api/costing/runs and others. |
| PerformanceEndpoints.TextBody | record | Request body for POST /api/benchmarking/import. |
| PerformanceEndpoints.AnswersBody | record | Request body for PUT /api/registries/{id:guid}. |
| PerformanceEndpoints.ReasonBody | record | Request body for POST /api/registries/{id:guid}/exclude. |
| PerformanceEndpoints.DownloadBody | record | Request body for POST /api/registries/batches/{batch}/download and POST /api/pophealth/outreach/{id:guid}/download. |
| PerformanceEndpoints.DoneBody | record | Request body for POST /api/pophealth/done. |
| PerformanceEndpoints.NeedBody | record | Request body for POST /api/pophealth/needs. |
| PerformanceEndpoints.NeedUpdateBody | record | Request body for PUT /api/pophealth/needs/{id:guid}. |
| PerformanceEndpoints.OutreachBody | record | Request body for POST /api/pophealth/outreach. |
| PerformanceEndpoints.ItemBody | record | Request body for PUT /api/pophealth/outreach/items/{id:guid}. |

## [Api/PharmacyEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/PharmacyEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| PharmacyEndpoints | class | Pharmacy (0.57.0, ADR 0074): dispensing queue, stock by location and batch, stock movements, controlled drug register, alerts, figures, items, locations, settings. |
| PharmacyEndpoints.ReasonBody | record | Request body for POST /api/pharmacy/requests/{id:guid}/cancel. |
| PharmacyEndpoints.CheckBody | record | Request body for POST /api/pharmacy/requests/{id:guid}/check. |
| PharmacyEndpoints.WitnessBody | record | Request body for POST /api/pharmacy/requests/{id:guid}/dispense. |

## [Api/PortalEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/PortalEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| PortalEndpoints | class | Credentialing module, and the specialist/PA and patient portals (0.10.0). |
| PortalEndpoints.DelegateRequest | record | Request body for POST /api/portal/delegates and POST /api/portal/delegates/remove. |
| PortalEndpoints.HandleRequest | record | Request body for POST /api/portal/requests/{id:guid}/handle. |
| PortalEndpoints.PortalDob | record | Request body for POST /api/my/{token}/open, POST /api/my/{token}/questionnaire and others. |
| PortalEndpoints.PortalSlotsBody | record | Request body for POST /api/my/{token}/slots. |
| PortalEndpoints.PortalBookBody | record | Request body for POST /api/my/{token}/book. |
| PortalEndpoints.PortalRequestBody | record | Request body for POST /api/my/{token}/requests. |
| PortalEndpoints.PortalUpload | record | Request body for POST /api/my/{token}/documents. |
| PortalEndpoints.LinkRequest | record | Request body for POST /api/portal/patients/{id:guid}/link. |
| PortalEndpoints.PortalSettings | record | Request body for PUT /api/portal/settings. |

## [Api/PrescribingEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/PrescribingEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| PrescribingEndpoints | class | Prescribing and barcode medicine checks (0.31.0, ADR 0044): medicine orders, the scan lookup, prescriptions, prescribers, settings and the barcode report. |
| PrescribingEndpoints.StopRequest | record | Request body for POST /api/prescribing/orders/{id:guid}/stop and POST /api/prescribing/prescriptions/{id:guid}/cancel. |
| PrescribingEndpoints.ScanRequest | record | Request body for POST /api/prescribing/scan. |

## [Api/PublicHealthEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/PublicHealthEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| PublicHealthEndpoints | class | Public health, infection control and immunisation (0.64.0, ADR 0081). |
| PublicHealthEndpoints.ReasonBody | record | Request body for POST /api/publichealth/notifications/{id:guid}/withdraw and POST /api/publichealth/infections/{id:guid}/clear. |
| PublicHealthEndpoints.ReferenceBody | record | Request body for POST /api/publichealth/notifications/{id:guid}/acknowledge. |
| PublicHealthEndpoints.PrecautionBody | record | Request body for POST /api/publichealth/infections/{id:guid}/isolate. |
| PublicHealthEndpoints.OutbreakLinkBody | record | Request body for POST /api/publichealth/infections/{id:guid}/outbreak. |
| PublicHealthEndpoints.TraceBody | record | Request body for POST /api/publichealth/infections/{id:guid}/trace. |
| PublicHealthEndpoints.ContactBody | record | Request body for POST /api/publichealth/contacts/{id:guid}. |
| PublicHealthEndpoints.CountryBody | record | Request body for POST /api/publichealth/conditions/starter. |
| PublicHealthEndpoints.TextBody | record | Request body for POST /api/publichealth/register/response. |
| PublicHealthEndpoints.CorrectBody | record | Request body for POST /api/publichealth/immunisations/{id:guid}/correct. |
| PublicHealthEndpoints.FileBody | record | Request body for POST /api/publichealth/register/file. |
| PublicHealthEndpoints.ExportBody | record | Request body for POST /api/publichealth/notifications/file. |
| PublicHealthEndpoints.ScanBody | record | Request body for POST /api/publichealth/notifications/from-labs. |
| PublicHealthEndpoints.ElectronicBody | record | Request body for POST /api/publichealth/notifications/electronic. |

## [Api/QualityEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/QualityEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| QualityEndpoints | class | Quality management (0.19.0, ADR 0031): incidents, complaints, compliments, risks and hazards, corrective actions, policies, indicators and the governance pack. |
| QualityEndpoints.TriageRequest | record | Request body for POST /api/quality/incidents/{id:guid}/triage. |
| QualityEndpoints.NotifyRequest | record | Request body for POST /api/quality/incidents/{id:guid}/notifications/{agency}. |
| QualityEndpoints.EvidenceRequest | record | Request body for POST /api/quality/actions/{id:guid}/done. |
| QualityEndpoints.ValueRequest | record | Request body for POST /api/quality/indicators/{id:guid}/values. |
| QualityEndpoints.SettingsRequest | record | Request body for PUT /api/quality/settings. |
| QualityEndpoints.DecisionRequest | record | Request body for approving or returning a policy file. |
| QualityEndpoints.ReminderRequest | record | Request body for PUT /api/quality/policies/reminders. |
| QualityEndpoints.PackRequest | record | Request body for POST /api/quality/pack. |

## [Api/RadiologyEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/RadiologyEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| RadiologyEndpoints | class | Radiology (RIS) (0.58.0, ADR 0075): orders, vetting, booking, arrival, examination, report, addendum, figures, rooms, examinations, settings. |
| RadiologyEndpoints.VetBody | record | Request body for POST /api/radiology/orders/{id:guid}/vet. |
| RadiologyEndpoints.TextBody | record | Request body for POST /api/radiology/orders/{id:guid}/addendum and POST /api/radiology/orders/{id:guid}/cancel. |

## [Api/ReactionEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ReactionEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ReactionEndpoints | class | Reaction reports to Medsafe (0.93.0, ADR 0110): /api/medicines/reactions. Part of the medicines licence. Everything needs the permission medicines.reactions, because a report holds health information; the email address is set by those who approve the medicine rules. |
| ReactionEndpoints.PdfBody | record | Request body for POST /api/medicines/reactions/{id}/pdf. |
| ReactionEndpoints.MailBody | record | Request body for POST /api/medicines/reactions/{id}/email. Draft = an Outlook draft to send yourself; it isn't recorded as sent. |
| ReactionEndpoints.SentBody | record | Request body for POST /api/medicines/reactions/{id}/sent: a report that went another way. |
| ReactionEndpoints.CloseBody | record | Request body for POST /api/medicines/reactions/{id}/close. |
| ReactionEndpoints.ReferenceBody | record | Request body for POST /api/medicines/reactions/{id}/reference. |
| ReactionEndpoints.AlertBody | record | Request body for POST /api/medicines/reactions/{id}/alert. |
| ReactionEndpoints.SettingsBody | record | Request body for PUT /api/medicines/reactions/settings. |
| ReactionEndpoints.KnownMedicine | record | A medicine already on the patient's record, offered for the report so it needn't be typed. |

## [Api/RecordsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/RecordsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| RecordsEndpoints | class | Records and continuity: scanning, downtime and retention (0.66.0, ADR 0083). |
| RecordsEndpoints.UploadBody | record | Request body for POST /api/records/scans. |
| RecordsEndpoints.ReasonBody | record | Request body for POST /api/records/scans/{id:guid}/reject. |
| RecordsEndpoints.NotesBody | record | Request body for POST /api/records/downtime/{id:guid}/end. |
| RecordsEndpoints.CountryBody | record | Request body for POST /api/records/rules/starter. |
| RecordsEndpoints.AllowBody | record | Request body for PUT /api/records/settings/destruction. |
| RecordsEndpoints.ExportBody | record | Request body for POST /api/records/downtime/pack and POST /api/records/retention/register. |
| RecordsEndpoints.PasswordBody | record | Request body for POST /api/records/retention/{id:guid}/archive. |

## [Api/ReferralsEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ReferralsEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ReferralsEndpoints | class | Referrals & waitlist: referral intake and triage, the waitlist, and booking theatre from it. |
| ReferralsEndpoints.ReasonRequest | record | Request body for POST /api/referrals/{id:guid}/withdraw and POST /api/waitlist/{id:guid}/remove. |
| ReferralsEndpoints.HoldRequest | record | Request body for POST /api/waitlist/{id:guid}/hold. |
| ReferralsEndpoints.BookRequest | record | Request body for POST /api/waitlist/{id:guid}/book. |
| ReferralsEndpoints.TargetsRequest | record | Request body for PUT /api/referrals/settings. |
| ReferralsEndpoints.ExportRequest | record | Request body for POST /api/waitlist/export. |
| ReferralsEndpoints.NbrsRequest | record | Request body for POST /api/waitlist/nbrs/check and POST /api/waitlist/nbrs/export. |

## [Api/RegionalEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/RegionalEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| RegionalSettings | record | Regional settings (0.44.0): country, currency, time zone and tax name – see Regional. |
| RegionalService | class | Reads and saves country, time zone, currency and language. |
| RegionalWorker | class | Applies the stored regional settings at start-up and re-reads them every minute (several web servers stay in step). |
| RegionalEndpoints | class | Country, time zone, currency and language settings. |

## [Api/RemindersEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/RemindersEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| RemindersEndpoints | class | SMS & email reminders: outbox, replies, templates, settings, patient preferences, and SMS vendor callbacks. |
| RemindersEndpoints.TemplateRequest | record | Request body for PUT /api/reminders/templates. |
| RemindersEndpoints.PreferenceRequest | record | Request body for PUT /api/reminders/patients/{id:guid}. |
| RemindersEndpoints.OptOutRequest | record | Request body for POST /api/reminders/opt-outs. |
| RemindersEndpoints.HandledRequest | record | Request body for POST /api/reminders/replies/{id:guid}/handled. |
| RemindersEndpoints.TestRequest | record | Request body for POST /api/reminders/test. |
| RemindersEndpoints.SimulateReplyRequest | record | Request body for POST /api/reminders/simulate-reply. |

## [Api/Research2Endpoints.cs](../../src/Platform/BrightPAS.Web/Api/Research2Endpoints.cs)

| Name | Kind | Note |
|---|---|---|
| Research2Endpoints | class | Research 2 (0.89.0, ADR 0106): /api/trialsafety, /api/trialmeds, /api/biobank, /api/researchfinance, /api/researchdata. |
| Research2Endpoints.StudyPick | record | A study in a drop-down list. |
| Research2Endpoints.ParticipantPick | record | A participant in a drop-down list. |
| Research2Endpoints.DispenseBody | record | Request body for POST /api/trialmeds/kits/{id:guid}/dispense. |
| Research2Endpoints.ReturnBody | record | Request body for POST /api/trialmeds/kits/{id:guid}/return. |
| Research2Endpoints.ReasonBody | record | Request body for POST /api/trialmeds/kits/{id:guid}/destroy and POST /api/trialmeds/kits/{id:guid}/unblind. |
| Research2Endpoints.ReleaseBody | record | Request body for POST /api/trialmeds/release. |
| Research2Endpoints.InvoiceBody | record | Request body for POST /api/researchfinance/invoices. |
| Research2Endpoints.InvoiceStatusBody | record | Request body for POST /api/researchfinance/invoices/{id:guid}/status. |
| Research2Endpoints.ExportBody | record | Request body for POST /api/researchdata/redcap and POST /api/researchdata/odm. |
| Research2Endpoints.OmopBody | record | Request body for POST /api/researchdata/omop. |
| Research2Endpoints.DecideBody | record | Request body for POST /api/researchdata/projects/{id:guid}/decide. |
| Research2Endpoints.CiomsBody | record | Request body for POST /api/trialsafety/{id:guid}/cioms. |
| Research2Endpoints.CiomsMailBody | record | Email the CIOMS form (0.90): to Medsafe CARM, the sponsor or ethics; Draft = an Outlook draft to check and send yourself. |

## [Api/ResearchEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ResearchEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ResearchEndpoints | class | De-identified and anonymised reporting (spec 7.21, ADR 0038). |
| ResearchEndpoints.DecideRequest | record | Request body for POST /api/research/extracts/{id:guid}/decide. |

## [Api/ResilienceEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ResilienceEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ResilienceEndpoints | class | Resilience (0.85.0, ADR 0102), part of the base system: /api/resilience (recovery order, recoveries, runbook, drills, servers, alert rules), /health/ready for load balancers and /metrics for monitoring tools. |
| ResilienceEndpoints.StartBody | record | Request body for POST /api/resilience/recoveries. |
| ResilienceEndpoints.StatusBody | record | Request body for PUT /api/resilience/systems/{id:guid}/status. |
| ResilienceEndpoints.TextBody | record | Request body for POST /api/resilience/recoveries/note and POST /api/resilience/recoveries/end. |
| ResilienceEndpoints.ModeBody | record | Request body for PUT /api/resilience/recoveries/mode. |
| ResilienceEndpoints.OrderBody | record | Request body for PUT /api/resilience/systems/order. |
| ResilienceEndpoints.DrainBody | record | Request body for PUT /api/resilience/servers/{name}/drain. |
| ResilienceEndpoints.EveryBody | record | Request body for PUT /api/resilience/drills/every. |
| ResilienceEndpoints.DownloadBody | record | Request body for POST /api/resilience/runbook and POST /api/resilience/monitoring/rules-file. |

## [Api/RevenueEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/RevenueEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| RevenueEndpoints | class | Revenue cycle (0.60.0, ADR 0077): charges, claims, claim files, remittances, denials, figures, payers, fees, settings. |
| RevenueEndpoints.TextBody | record | Request body for POST /api/revenue/remittance and POST /api/revenue/claims/{id:guid}/appeal. |
| RevenueEndpoints.MakeBody | record | Request body for POST /api/revenue/claims/make. |
| RevenueEndpoints.CloseBody | record | Request body for POST /api/revenue/claims/{id:guid}/close. |

## [Api/RosterEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/RosterEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| RosterEndpoints | class | Rostering: staff, shifts, regular shifts, leave and hours. |
| RosterEndpoints.RangeRequest | record | Request body for POST /api/roster/templates/generate. |
| RosterEndpoints.DecisionRequest | record | Request body for POST /api/roster/leave/{id:guid}/decide. |
| RosterEndpoints.SwapDecision | record | Request body for POST /api/roster/swaps/{id:guid}/decide. |
| RosterEndpoints.PayrollRequest | record | Request body for POST /api/roster/payroll-export. |

## [Api/SafetyEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/SafetyEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| SafetyEndpoints | class | Clinical safety (0.84.0, ADR 0101): /api/medrec, /api/safeguarding, /api/photos, /api/theatreutil. |
| SafetyEndpoints.CsvBody | record | Request body for POST /api/medrec/import. |
| SafetyEndpoints.TextBody | record | Request body for POST /api/safeguarding/restraints/{id:guid}/debrief and POST /api/photos/photos/{id:guid}/withdraw. |
| SafetyEndpoints.PhotoBody | record | Request body for POST /api/photos/photos. |
| SafetyEndpoints.OrderBody | record | Request body for POST /api/theatreutil/sessions/{id:guid}/order. |
| SafetyEndpoints.DownloadBody | record | Request body for POST /api/safeguarding/restraints/download and POST /api/theatreutil/download. |

## [Api/ScribeEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ScribeEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ScribeEndpoints | class | BrightPAS Scribe (0.16.0, ADR 0028): dictation, ambient sessions with consent, transcription, drafting, review and sign-off, templates, dictionary, Medow option. |
| ScribeEndpoints.ConsentRequest | record | Request body for POST /api/scribe/consent. |
| ScribeEndpoints.StopRequest | record | Request body for POST /api/scribe/sessions/{id:guid}/stop. |
| ScribeEndpoints.SpeakerRequest | record | Request body for PUT /api/scribe/sessions/{id:guid}/speaker. |
| ScribeEndpoints.TextRequest | record | Request body for POST /api/scribe/sessions/{id:guid}/check, POST /api/scribe/sessions/{id:guid}/paste and others. |
| ScribeEndpoints.ReasonRequest | record | Request body for POST /api/scribe/sessions/{id:guid}/discard. |
| ScribeEndpoints.ApproveRequest | record | Request body for POST /api/scribe/templates/{id:guid}/approve. |
| ScribeEndpoints.InboundDraft | record | Request body for POST /api/scribe/inbound. |

## [Api/ServicesEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/ServicesEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| ServicesEndpoints | class | Supply and support services (0.65.0, ADR 0082). |
| ServicesEndpoints.ReasonBody | record | Request body for POST /api/services/requisitions/{id:guid}/cancel, POST /api/services/jobs/{id:guid}/cancel and others. |
| ServicesEndpoints.AssignBody | record | Request body for POST /api/services/jobs/{id:guid}/assign. |
| ServicesEndpoints.CountBody | record | Request body for POST /api/services/stores/{id:guid}/count. |
| ServicesEndpoints.PickBody | record | Request body for POST /api/services/requisitions/{id:guid}/pick. |
| ServicesEndpoints.TextBody | record | Request body for POST /api/services/items/import. |
| ServicesEndpoints.PatientBody | record | Request body for POST /api/services/handovers/{id:guid}/done. |
| ServicesEndpoints.ExportBody | record | Request body for POST /api/services/requisitions/picklist. |
| ServicesEndpoints.MealListBody | record | Request body for POST /api/services/diets/meallist. |

## [Api/SmartEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/SmartEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| SmartEndpoints | class | AI and devices (0.83.0, ADR 0100): /api/aiassist, /api/pumps, /api/alarms, /api/cabinets. |
| SmartEndpoints.AskBody | record | Request body for POST /api/aiassist/ask. |
| SmartEndpoints.CsvBody | record | Request body for POST /api/pumps/library/import, POST /api/pumps/events/import and others. |
| SmartEndpoints.CheckBody | record | Request body for POST /api/pumps/orders/check. |
| SmartEndpoints.SendBody | record | Request body for POST /api/pumps/orders/{id:guid}/send. |
| SmartEndpoints.EndBody | record | Request body for POST /api/pumps/orders/{id:guid}/end. |
| SmartEndpoints.NoteBody | record | Request body for POST /api/cabinets/transactions/{id:guid}/review. |
| SmartEndpoints.DownloadBody | record | Request body for POST /api/cabinets/profile. |

## [Api/SpecialtiesEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/SpecialtiesEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| SpecialtiesEndpoints | class | Medical specialties 1 (0.70.0, ADR 0087): /api/maternity, /api/icu, /api/oncology and /api/mentalhealth. Each is its own licence. |
| SpecialtiesEndpoints.ReasonBody | record | Request body for POST /api/maternity/pregnancies/{id:guid}/end, POST /api/oncology/plans/{id:guid}/stop and others. |
| SpecialtiesEndpoints.DischargeBody | record | Request body for POST /api/icu/stays/{id:guid}/discharge. |

## [Api/StudiesEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/StudiesEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| StudiesEndpoints | class | Research 1 (0.88.0, ADR 0105): /api/studies and /api/studyvisits. |
| StudiesEndpoints.ScreenBody | record | Request body for POST /api/studies/screen. |
| StudiesEndpoints.SplitDownload | record | Request body for POST /api/studyvisits/split/download. |

## [Api/TriageEndpoints.cs](../../src/Platform/BrightPAS.Web/Api/TriageEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| TriageEndpoints | class | Patient triage and suitability (0.22.0, spec 7.25, ADR 0035). |
| TriageEndpoints.RunRequest | record | Request body for POST /api/triage/run. |
| TriageEndpoints.InputsRequest | record | Request body for POST /api/triage/assessments/{id:guid}/inputs. |
| TriageEndpoints.ApproveRequest | record | Request body for POST /api/triage/rulesets/{id:guid}/approve. |

## [Cluster/ClusterServices.cs](../../src/Platform/BrightPAS.Web/Cluster/ClusterServices.cs)

| Name | Kind | Note |
|---|---|---|
| DbDistributedCache | class | 0.49.0 (ADR 0066): shared short-lived state kept in the database (core.SharedCache), so a sign-in started on one web server can finish on another. Used for single sign-on and Microsoft 365 hand-offs (state, nonce, PKCE verifier – minutes only). |
| ClusterWorker | class | 0.49.0: every 30 seconds records this server on core.ServerNodes and, in a farm, takes or renews the background-jobs lease (90 seconds). If the server holding it stops, another takes over when the lease runs out. |
| LeaderGated | class | Runs a background job only on the server that holds the background lease (always, in single mode). Starts it when this server becomes the leader and stops it when it is not – so in a farm the job runs on exactly one server. |
| ClusterRegistration | class | Registers what a web farm needs: shared keys, one background server at a time and server heartbeats. |

## [Database/DatabaseMoveService.cs](../../src/Platform/BrightPAS.Web/Database/DatabaseMoveService.cs)

| Name | Kind | Note |
|---|---|---|
| PasContextCatalogue | record | Every BrightPAS database context type, the provider in use now and where a switch is written. |
| DatabaseTarget | record | Where to move the database: chosen field by field (or, for experts, a full connection string). |
| TargetCheck | record | Returned by DatabaseMoveService.CheckAsync. |
| TableCount | record | Part of MoveState.Tables. |
| MoveState | class | What the copy is doing (or did). One copy at a time. |
| DatabaseMoveService | class | "Move the database" (0.38.0, ADR 0051): copies every BrightPAS table to an empty database on another SQL Server, or on PostgreSQL, checks every row count, and – when the administrator says so – points BrightPAS at the new database. The old database is never changed. While the copy runs, and until the administrator switches or cancels, BrightPAS refuses changes (reading still works), so the new database is a complete copy. |
| DatabaseMoveService.TablePlan | record | Input to DatabaseMoveService.ToSqlServer and DatabaseMoveService.ToPostgres. |
| DatabaseMoveGuard | class | Stops changes while the database is being moved to another server. |

## [Demo/DemoClock.cs](../../src/Platform/BrightPAS.Web/Demo/DemoClock.cs)

| Name | Kind | Note |
|---|---|---|
| DemoClock | class | The application clock. Normally the real time; the demonstration-data loader can wind it back for its own work only (an async-local override), so history it creates – past bookings, issued invoices, audit entries – carries realistic dates. Nothing else in the website is affected while it runs. |
| DemoClock.Restore | class | Puts the demo clock back to the real time when disposed. |

## [Demo/DemoData.cs](../../src/Platform/BrightPAS.Web/Demo/DemoData.cs)

| Name | Kind | Note |
|---|---|---|
| DemoAccounts | class | Sign-in details for the demonstration accounts (shown by Setup and on the sign-in page of a demo system). |
| DemoAccounts.Account | record | One demonstration account: user name, name and roles. |
| DemoDataSeeder | class | Fills an EMPTY BrightPAS database with a realistic, fully set-up demonstration practice (all names, numbers and people are invented; NHIs are test-range Z numbers). Everything is created through the same services the screens use, so the data passes the same checks as data typed in by staff. Never runs on a database that already has users. |
| DemoDataSeeder.Summary | record | What the demonstration data contains, written to the log. |

## [Demo/DemoDataWorker.cs](../../src/Platform/BrightPAS.Web/Demo/DemoDataWorker.cs)

| Name | Kind | Note |
|---|---|---|
| DemoDataWorker | class | Loads the demonstration data once, when Setup has asked for it (setting demo.state = requested on a new database). Runs in the background so the website starts normally; Setup waits for demo.state to become done or failed. |

## [Fhir/FhirEndpoints.cs](../../src/Platform/BrightPAS.Web/Fhir/FhirEndpoints.cs)

| Name | Kind | Note |
|---|---|---|
| FhirEndpoints | class | FHIR R4 + SMART Backend Services endpoints (0.47.0). /fhir/r4 is for other systems on the staff network only – never on the patient gateway. |
| FhirEndpoints.EnabledEdit | record | Request body for PUT /api/admin/fhir/enabled. |

## [Fhir/FhirServer.cs](../../src/Platform/BrightPAS.Web/Fhir/FhirServer.cs)

| Name | Kind | Note |
|---|---|---|
| FhirServer | class | FHIR R4 read API with SMART on FHIR Backend Services (0.47.0, ADR 0064). Off until an administrator switches it on (Administration › FHIR access). Read-only: Patient, Practitioner, Organization, Location, AllergyIntolerance and – when Theatre is licensed – Appointment. Every patient read is audited under the client's name. JSON only (application/fhir+json), FHIR 4.0.1. |
| FhirServer.TokenResult | record | Returned by FhirServer.OAuthError and FhirServer.TokenAsync. |
| FhirServer.Caller | record | The connected system making a FHIR request and what it may do. |
| FhirServer.ClientEdit | record | Input to Caller.AddClientAsync. |

## [Integration/AdoptionLinks.cs](../../src/Platform/BrightPAS.Web/Integration/AdoptionLinks.cs)

| Name | Kind | Note |
|---|---|---|
| AdoptionLinks | class | Security awareness, training, helpdesk and finance/HR links (0.79.0, ADR 0096): the staff list (from sign-in accounts), invoice/payment totals and hours worked for the finance system, from whichever modules are licensed. |
| UnusualActivityWorker | class | Unusual-activity alerts (0.79.0): every 15 minutes, counts in the last hour per person – patient records opened, exports and downloads, failed sign-ins – from the audit trail; over the alert levels raises an alert for the security officer. Awareness licence, on by default there. |

## [Integration/AnalyticsMeasures.cs](../../src/Platform/BrightPAS.Web/Integration/AnalyticsMeasures.cs)

| Name | Kind | Note |
|---|---|---|
| AnalyticsMeasures | class | The measures behind hospital analytics (0.63.0, ADR 0080). Each figure is worked out for one NZ calendar day from the module's own tables; a measure is offered only while its module is licensed. Test patients are left out of patient counts. |
| AnalyticsMeasures.Def | record | One measure: its key, name, unit and how it is counted. |
| AnalyticsWorker | class | Takes last night's figures once the set hour has passed (checked every 15 minutes) while analytics is licensed. |

## [Integration/BedCleaningLink.cs](../../src/Platform/BrightPAS.Web/Integration/BedCleaningLink.cs)

| Name | Kind | Note |
|---|---|---|
| BedCleaningLink | class | Bed management ↔ cleaning jobs (0.65.0, ADR 0082), only when both modules are licensed: every bed left "Cleaning" on the bed board gets one cleaning job; finishing the job marks the bed available. A bed marked clean on the board by hand closes its open job. |

## [Integration/ClaimsApis.cs](../../src/Platform/BrightPAS.Web/Integration/ClaimsApis.cs)

| Name | Kind | Note |
|---|---|---|
| HttpTerminalApi | class | Windcave HIT (Host Initiated Transactions) for an integrated EFTPOS terminal (0.34.0). BrightPAS posts a Purchase or Refund to {url}/pxmi3/pos.aspx and then asks for its Status until the terminal finishes. Card numbers come back masked; only the last four are kept. Needs a Windcave merchant agreement and HIT user/key; test against uat.windcave.com first. |
| FhirFunderApi | class | Funder claiming over FHIR R4 (0.34.0): Claim (use "claim" or "preauthorization") posted to {url}/Claim, answers read from {url}/ClaimResponse?request=Claim/{id}. ACC, Southern Cross and nib each need a provider agreement and give the address and key. |

## [Integration/ClaimsIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/ClaimsIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| HttpXeroApi | class | Xero Accounting API over HTTPS (identity.xero.com token endpoint, api.xero.com/api.xro/2.0). |
| ClaimsWorker | class | Hourly: expires prior approvals past their valid-until date. Every 15 minutes: asks funders for answers on claims sent directly (0.34.0). |

## [Integration/ClinicBedsLink.cs](../../src/Platform/BrightPAS.Web/Integration/ClinicBedsLink.cs)

| Name | Kind | Note |
|---|---|---|
| ClinicBedsLink | class | Outpatients → bed management (0.56.0, ADR 0073), only when both are licensed: a visit ending "admission requested" asks for a bed (source Clinic). |

## [Integration/CodingDrgLink.cs](../../src/Platform/BrightPAS.Web/Integration/CodingDrgLink.cs)

| Name | Kind | Note |
|---|---|---|
| CodingDrgLink | class | Coding → DRG groupers (0.61.0, ADR 0078), only when both are licensed: coded (or submitted) episodes are brought in for grouping, with the principal diagnosis (type A), other diagnoses (B, E) and procedures (O). Changes made later in Coding refresh the episode and it is grouped again. |

## [Integration/CommandCentre.cs](../../src/Platform/BrightPAS.Web/Integration/CommandCentre.cs)

| Name | Kind | Note |
|---|---|---|
| WardCapacity | record | Part of CommandView.Wards. |
| CommandView | record | Returned by CommandCentre.ViewAsync. |
| CommandCentre | class | Patient flow command centre (0.74.0, ADR 0091): one view of beds, ED, clinics and home care, each part shown only when that module is licensed, and a suggested escalation level from occupancy, ED waits over target and patients waiting for a bed. The level itself is set by a person. |

## [Integration/ConsentIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/ConsentIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| ConsentBookingGate | class | Optional (both off by default, Consent › Settings): a theatre booking cannot be confirmed until the pre-admission consent is signed, and (0.53.0) the patient cannot go into theatre until the consent is confirmed on admission. |

## [Integration/CssdLogImport.cs](../../src/Platform/BrightPAS.Web/Integration/CssdLogImport.cs)

| Name | Kind | Note |
|---|---|---|
| CssdLogImport | class | Steriliser and washer cycle records from files (0.18.0): the machine's USB export or the network folder it writes to. Each record becomes a load waiting for release (trays are added at the release screen as before). The machine is found from the record (TDS's steriliser writes its name, e.g. "Sterilizer 1", which must match the equipment name, asset number or serial number) or the machine chosen on screen. A record already imported (same machine and cycle number) is not imported again. |
| CssdLogWatcher | class | Watches the folder the steriliser and washer write their cycle records to (CSSD settings) and imports them every minute. |

## [Integration/DevicesWorker.cs](../../src/Platform/BrightPAS.Web/Integration/DevicesWorker.cs)

| Name | Kind | Note |
|---|---|---|
| DevicesWorker | class | Devices & SaferSleep background work (0.17.0): every 15 seconds offers monitor readings to the chart and sends ADT to SaferSleep for patients admitted (or in theatre) and discharged today; hourly deletes readings with no patient and old monitor messages from the store. |

## [Integration/DicomRuntime.cs](../../src/Platform/BrightPAS.Web/Integration/DicomRuntime.cs)

| Name | Kind | Note |
|---|---|---|
| DicomRuntime | class | fo-dicom keeps one process-wide service provider. In tests many web hosts start and stop in one process, so a host's provider can be disposed while another test is still making DICOM files (0.46.0 fix for the intermittent demo-data test). Tests therefore share this provider, which is never disposed; the real website uses its own services as before. |

## [Integration/DocumentText.cs](../../src/Platform/BrightPAS.Web/Integration/DocumentText.cs)

| Name | Kind | Note |
|---|---|---|
| IOcrEngine | interface | Optical character recognition. Tesseract 5 (Apache 2.0) with the English model in &lt;app>/tessdata. |
| OutOfProcessOcrEngine | class | The engine the website uses: each image is recognised in a short-lived child process ("dotnet BrightPAS.Web.dll --ocr-worker"), so a native crash in Tesseract/Leptonica (e.g. the Visual C++ Redistributable missing) can never stop the website. After a failure it pauses for 30 minutes, then tries again (or straight away when an administrator presses Retry). |
| TesseractOcrEngine | class | Tesseract in this process (used by the child worker and tests). |
| DocumentTextExtractor | class | Text for searching: a PDF's own text layer when it has one; otherwise the scanned page images (JPEG, 8-bit grey/RGB, CCITT G4) are OCR'd. Photos and image scans (JPEG/PNG/TIFF) are OCR'd directly. |
| DocumentTextWorker | class | Reads text from newly uploaded documents in the background (one at a time, a few every 20 seconds). |

## [Integration/EBookingsIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/EBookingsIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| EBookingEmailNotifier | class | Emails the rooms contact when the booking office asks a question, accepts or declines (0.28.0, ADR 0041). The email carries only the request number and asks them to open the portal – no patient details leave BrightPAS by email. Needs "Email the rooms" switched on and Reminders email set up. |
| EBookingFolderWorker | class | Imports booking files (BrightPAS JSON, HL7 REF^I12) that practice systems drop into the watched folder (share or USB), every two minutes. A file is moved to "imported" when every booking in it was received, otherwise to "problems" with a .txt note beside it – never imported twice. |

## [Integration/EdBedsLink.cs](../../src/Platform/BrightPAS.Web/Integration/EdBedsLink.cs)

| Name | Kind | Note |
|---|---|---|
| EdBedsLink | class | ED ↔ bed management (0.55.0, ADR 0072), only when both modules are licensed: a decision to admit in ED raises a bed request; when the bed manager admits that patient into a bed, the ED visit is closed as "Admitted" to that ward. |

## [Integration/EndoscopyDicom.cs](../../src/Platform/BrightPAS.Web/Integration/EndoscopyDicom.cs)

| Name | Kind | Note |
|---|---|---|
| EndoDicomStatus | record | Input to EndoscopyDicomHost.Update. |
| EndoscopyDicomHost | class | The endoscopy DICOM node for the Olympus towers (and any video processor or capture box that speaks DICOM): Verification (C-ECHO), Modality Worklist (C-FIND – the tower shows today's patients, so pictures carry the right accession number), Storage (C-STORE – JPEG, uncompressed RGB/greyscale and MPEG-4 video become pictures/videos on the procedure) and Modality Performed Procedure Step (N-CREATE/N-SET – start and end times). Devices are accepted by tower IP address (Assets › endoscopy tower › network address) or by AE title; "accept any device" is for testing only. It also deletes videos older than the retention setting, when one is set. |
| EndoScpContext | record | What the DICOM receiver needs for each connection. |
| EndoDicomScp | class | Receives endoscopy images over DICOM from allowed towers. |
| EndoDicomImport | class | Stores one DICOM object (picture or video) from the tower – received over the network (C-STORE) or imported from a file when the connection is down (USB export, network share; 0.18.0). Matching is the same either way: accession number, then study UID; pictures with no match wait in Pictures to match; a video needs its procedure. Re-importing the same object (same SOP instance UID) stores nothing new. |
| EndoDicomImport.Result | record | Returned by EndoDicomImport.StoreAsync. |

## [Integration/EquityReport.cs](../../src/Platform/BrightPAS.Web/Integration/EquityReport.cs)

| Name | Kind | Note |
|---|---|---|
| EquityReport | class | Equity report (0.82.0, ADR 0099): measures by prioritised ethnicity (HISO 10001) for the last months, with the gap against European / non-Māori non-Pacific. Uses outpatient appointments when that module is licensed. Test patients are left out. |
| EquityReport.Row | record | Returned by EquityReport.BuildAsync. |

## [Integration/EstimatesIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/EstimatesIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| EstimateMailer | class | Estimate emails go through the mail server set up in Reminders › Settings (one SMTP set-up for BrightPAS). Test outbox mode sends nothing. Outlook drafts are written as .eml files marked "X-Unsent: 1", which Outlook opens as a new message ready to check and send. |
| EstimatesWorker | class | Sends held estimate emails when their hold period ends (every 20 seconds) and applies scheduled price changes (hourly). |
| EstimateInvoicer | class | Estimate → Billing invoice (0.33.0, ADR 0046). Makes a draft invoice from an issued estimate for a registered patient: one line per priced line (estimate prices include GST, so each line is entered without GST and Billing adds it back – a cent may differ through rounding), the payer from the funding (insurer, policy and approval number as the reference), the surgeon, and a note of any deposit paid. Staff check and issue it in Billing. |

## [Integration/FileImportService.cs](../../src/Platform/BrightPAS.Web/Integration/FileImportService.cs)

| Name | Kind | Note |
|---|---|---|
| ImportKind | enum | What an imported file is for: the module that would normally receive it over the network. |
| ImportItemResult | record | Returned by FileImportService.ViaEngineAsync, FileImportService.DirectAsync and others, and passed to ImportSummary.From. |
| ImportSummary | record | Returned by CssdLogImport.ImportAsync, FileImportService.ImportAsync and others, and passed to ImportEndpoints.Run. |
| FileImportService | class | Offline import (0.18.0, ADR 0030): when a device or interface connection is down, staff import the messages from a file instead (a USB stick, a network share or a file the sending system saved). Every message goes the same way a live one would: through the messaging engine's inbound interface for that module when there is one (so it is stored, viewable, acknowledged and runs the flows), otherwise straight to the module. Duplicates already received live are recognised and not filed twice. |

## [Integration/FollowUpIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/FollowUpIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| OperationFactsProvider | class | The operation's facts for follow-up and SSI surveillance: implant (stock), wound class, skin prep, duration, prophylactic antibiotics and timing, recovery temperature (clinical record), ASA/BMI/diabetes and precautions (triage), and the surgeon. Each source is used only when licensed. |
| FollowUpWorker | class | Every 5 minutes: follow-up contacts for discharged patients, check-in links, unanswered links to phone calls, GP surveillance letters. |

## [Integration/FormDesignerIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/FormDesignerIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| FormDataSink | class | Mapped form answers flow into the record (spec 7.23.1): allergies become patient alerts; measurements become triage findings (and re-run triage). |
| PdfFormImport | class | Fillable PDF import (spec 7.23.2): reads the AcroForm fields (name, type, options) into a draft form. |

## [Integration/HealthIdentity.cs](../../src/Platform/BrightPAS.Web/Integration/HealthIdentity.cs)

| Name | Kind | Note |
|---|---|---|
| NhiPerson | record | Returned by IHealthIdentityClient.NhiAsync, HealthNzIdentityClient.NhiAsync and others. |
| HpiPractitioner | record | Returned by IHealthIdentityClient.PractitionersAsync, HealthNzIdentityClient.PractitionersAsync and others. |
| HpiFacility | record | Request body for POST /api/identity/hpi/facilities/add. |
| IHealthIdentityClient | interface | NHI and HPI lookups. Live: Health NZ FHIR R4 APIs; Simulator: training data. Every lookup is audited by HealthIdentityService. |
| HealthNzIdentityClient | class | Health NZ Te Whatu Ora FHIR APIs with OAuth 2.0 client credentials. URLs come from the integration agreement (test then production). |
| Fhir | class | FHIR R4 parsing for the NZ Base / NHI / HPI profiles (tolerant of missing elements). |
| SimulatorIdentityClient | class | Training simulator: test NHIs (Z…) and the demo patients' NHIs answer with a matching person whose address differs slightly; HPI returns a small fixed register. |
| IdentitySettingsEdit | record | Request body for PUT /api/identity/settings. |
| NhiField | record | Part of NhiCompare.Fields. |
| NhiCompare | record | Returned by HealthIdentityService.CompareAsync. |
| HealthIdentityService | class | NHI check on the patient page (compare, then accept contact details – identity changes go through an identity correction, ADR 0010), HPI practitioner/facility lookup, and the GP practice file import that works without any connection. |

## [Integration/HealthLinkWorker.cs](../../src/Platform/BrightPAS.Web/Integration/HealthLinkWorker.cs)

| Name | Kind | Note |
|---|---|---|
| HealthLinkWorker | class | Reads HealthLink acknowledgements from the inbox folder every minute (FolderDrop mode) while the Letters module is licensed. |

## [Integration/ImagingIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/ImagingIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| ImagingFolderStatus | record | Input to ImagingFolderWorker.Update. |
| ImagingFolderWorker | class | Imaging (PACS) watched folder (0.37.0, ADR 0050): every minute, DICOM files the X-ray/scanning machine or a radiology provider saved to the share (loose files, files in sub-folders such as a copied CD, or ZIPs) are stored exactly as an upload would be, then moved to processed\ or failed\. Files changed in the last 30 seconds are left for the next run (they may still be copying). This is the fallback that stays when a vendor link (DICOM C-STORE) is added later. |

## [Integration/InfectionContacts.cs](../../src/Platform/BrightPAS.Web/Integration/InfectionContacts.cs)

| Name | Kind | Note |
|---|---|---|
| InfectionContacts | class | Contact tracing for infection control (0.64.0, ADR 0081): finds patients who were on the same ward as an infected patient, from the bed history (Bed management module), between a number of days before the organism was found and the start of isolation (or now). Without bed management the contacts are entered by hand. |
| InfectionContacts.Stay | record | Returned by InfectionContacts.StaysAsync. |

## [Integration/InteropLinks.cs](../../src/Platform/BrightPAS.Web/Integration/InteropLinks.cs)

| Name | Kind | Note |
|---|---|---|
| InteropLinks | class | Interoperability links (0.75.0, ADR 0092): builds the patient summary from what is licensed (allergies always; other alerts; home care; end-of-life decisions), sends shares to the national exchange and compositions to the openEHR repository when those connections are switched on. Otherwise everything stays as a file to download. |

## [Integration/KioskArrivals.cs](../../src/Platform/BrightPAS.Web/Integration/KioskArrivals.cs)

| Name | Kind | Note |
|---|---|---|
| KioskArrivals | class | Patient kiosk check-in (0.73.0, ADR 0090): finds the patient by family name and date of birth, marks today's outpatient appointments as arrived (when outpatients is licensed) and says where to go. The kiosk only ever shows the patient's first name, times and directions. |
| KioskArrivals.Result | record | Returned by KioskArrivals.CheckInAsync. |

## [Integration/LabRequestLinks.cs](../../src/Platform/BrightPAS.Web/Integration/LabRequestLinks.cs)

| Name | Kind | Note |
|---|---|---|
| PatientResult | record | Returned by LabRequestLinks.ResultsAsync. |
| PatientResultLine | record | Input to LabRequestLinks.PatientResult. |
| LabRequestLinks | class | Lab requests (0.80.0, ADR 0097) joined to the other modules: results arriving in the labs inbox with one of our request numbers, result copies as HL7 ORU messages, requests to the hospital's own laboratory (LIS), and released results for the patient portal. |
| LabRequestWorker | class | Every 10 minutes: reads the laboratories' order acknowledgements; every hour: links new results to our requests, sends result copies, and makes standing-order requests that are coming due (lab requests licence). |

## [Integration/LisLabsLink.cs](../../src/Platform/BrightPAS.Web/Integration/LisLabsLink.cs)

| Name | Kind | Note |
|---|---|---|
| LisLabsLink | class | Laboratory (LIS) → Laboratory results (0.59.0, ADR 0076), only when both are licensed: an authorised (or amended) order files into the results inbox as one report, so the requesting clinician sees and acknowledges it with results from outside laboratories. |

## [Integration/MedicinesIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/MedicinesIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| MedicineFactsProvider | class | Gathers what BrightPAS knows about a patient for the medicine checks (0.27.0, ADR 0040): age from the date of birth, active allergy alerts, medicines given in the last 24 hours (all episodes, including those filed from SaferSleep), weight (latest triage, else the questionnaire) and the medicines the patient listed in the questionnaire. |
| MedicineSafetyGate | class | The clinical record's medicine check (only when the Medicines module is licensed). |
| NzfWorker | class | Downloads the NZ Formulary PDFs on the first working day of each month (when set up with the PDF addresses and switched on) and imports them; tries again every 6 hours until this month's release is in. Problems are shown on Medicines › NZ Formulary. |

## [Integration/MergeParticipants.cs](../../src/Platform/BrightPAS.Web/Integration/MergeParticipants.cs)

| Name | Kind | Note |
|---|---|---|
| TheatreMerge | class | When two patient records are merged, moves this data to the patient that is kept: Theatre & appointments. |
| FormsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Pre-admission forms. |
| BillingMerge | class | When two patient records are merged, moves this data to the patient that is kept: Estimates & invoices. |
| LabsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Lab results. |
| MessagingMerge | class | When two patient records are merged, moves this data to the patient that is kept: Interface messages. |
| ReferralsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Referrals & waitlist. |
| LettersMerge | class | When two patient records are merged, moves this data to the patient that is kept: Letters. |
| RemindersMerge | class | When two patient records are merged, moves this data to the patient that is kept: SMS & email. |
| PortalMerge | class | When two patient records are merged, moves this data to the patient that is kept: Portal. |
| AssetsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Sterile items, scopes, stock used and implants. |
| EmrMerge | class | When two patient records are merged, moves this data to the patient that is kept: Clinical record (episodes, controlled drug register). |
| EndoscopyMerge | class | When two patient records are merged, moves this data to the patient that is kept: Endoscopy (procedures, pictures and videos). |
| ScribeMerge | class | When two patient records are merged, moves this data to the patient that is kept: Scribe (sessions and AI-recording consent). |
| QualityMerge | class | When two patient records are merged, moves this data to the patient that is kept: Quality (incidents, complaints). |
| DevicesMerge | class | When two patient records are merged, moves this data to the patient that is kept: Devices & SaferSleep (monitor connections, anaesthetic records). |
| CodingMerge | class | When two patient records are merged, moves this data to the patient that is kept: Coding & statutory reporting (coded events, NBRS entries). |
| EstimatesMerge | class | When two patient records are merged, moves this data to the patient that is kept: Procedure estimates. |
| TriageMerge | class | When two patient records are merged, moves this data to the patient that is kept: Triage. |
| EBookingsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Booking requests from rooms. |
| MedicinesMerge | class | When two patient records are merged, moves this data to the patient that is kept: Medicine checks. |
| FollowUpMerge | class | When two patient records are merged, moves this data to the patient that is kept: Follow-up. |
| ClaimsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Claims. |
| ConsentMerge | class | When two patient records are merged, moves this data to the patient that is kept: Consents. |
| PrescribingMerge | class | When two patient records are merged, moves this data to the patient that is kept: Medicine orders and prescriptions. |
| PaymentsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Online payments and statements. |
| ImagingMerge | class | When two patient records are merged, moves this data to the patient that is kept: Imaging (PACS). |
| NursingMerge | class | 0.39.0: handover entries, food orders, discharge plans, pathways, equipment loans and allied health / specialist nurse referrals and contacts move to the kept record. |
| EdMerge | class | When two patient records are merged, moves this data to the patient that is kept: Emergency department. |
| BedsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Bed management and admissions. |
| EmpiMerge | class | When two patient records are merged, moves this data to the patient that is kept: Master patient index. |
| DrgMerge | class | When two patient records are merged, moves this data to the patient that is kept: DRG groupers and casemix. |
| RevenueMerge | class | When two patient records are merged, moves this data to the patient that is kept: Revenue cycle. |
| LisMerge | class | When two patient records are merged, moves this data to the patient that is kept: Laboratory (LIS). |
| RadiologyMerge | class | When two patient records are merged, moves this data to the patient that is kept: Radiology (RIS). |
| PharmacyMerge | class | When two patient records are merged, moves this data to the patient that is kept: Pharmacy. |
| OutpatientsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Outpatients and telehealth. |
| PublicHealthMerge | class | When two patient records are merged, moves this data to the patient that is kept: Public health, infection control and immunisation. |
| ServicesMerge | class | When two patient records are merged, moves this data to the patient that is kept: Supply and support services. |
| RecordsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Records and continuity. |
| PopulationMerge | class | When two patient records are merged, moves this data to the patient that is kept: Population health. |
| MigrationMerge | class | 0.79.0: data migration rows follow the surviving patient (a merged patient can then never be removed by undoing an import). |
| LabRequestsMerge | class | 0.80.0: lab requests, standing orders, released results, the short-notice list and online bookings follow the surviving patient. |
| SelfBookMerge | class | When two patient records are merged, moves this data to the patient that is kept: Online booking and short-notice list. |
| ESignMerge | class | 0.81.0: signing requests, calls and chats, campaign targets, proxy access, medical certificates and record requests follow the surviving patient. |
| ContactMerge | class | When two patient records are merged, moves this data to the patient that is kept: Patient contact centre. |
| ProxyMerge | class | When two patient records are merged, moves this data to the patient that is kept: Family and carer portal access. |
| MedCertsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Medical certificates. |
| RecordRequestsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Third-party record requests. |
| EligibilityMerge | class | When two patient records are merged, moves this data to the patient that is kept: Funding eligibility. |
| EquityMerge | class | When two patient records are merged, moves this data to the patient that is kept: Whānau, iwi and ethnicity reviews. |
| AuBillingMerge | class | When two patient records are merged, moves this data to the patient that is kept: Australian billing. |
| VisitorsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Visitors. |
| StaffHealthMerge | class | When two patient records are merged, moves this data to the patient that is kept: Staff exposures (source patient). |
| InfectionControlOutbreaks | class | Wards named in open infection control outbreaks (0.82.0): visitor limits tighten there automatically. |

## [Integration/MessagingHost.cs](../../src/Platform/BrightPAS.Web/Integration/MessagingHost.cs)

| Name | Kind | Note |
|---|---|---|
| MessagingRuntime | class | Live state of each listener, shown on the messaging dashboard. |
| MessagingRuntime.ListenerState | record | Input to MessagingRuntime.Set. |
| MessagingPipeline | class | Inbound processing: store → hand to a BrightPAS module (e.g. lab results) → acknowledge → run the flows. |
| MessagingPipeline.InboundResult | record | Returned by MessagingPipeline.ReceiveAsync and MessagingPipeline.ProcessAsync. |
| MessagingHost | class | Runs the engine: MLLP and DICOM listeners, folder watching, the outbound sender and alerts. Only while the Messaging module is licensed. |
| SqlConnector | class | The SQL connector: read rows as JSON (with a watermark) and write a JSON message with parameters only. |
| DicomScpContext | record | What a DICOM listener needs: its interface, registered devices and a way into the pipeline. |
| PasDicomScp | class | BrightPAS as a DICOM node: Verification (C-ECHO) and Storage (C-STORE) SCP. Devices must be registered by IP address AND AE title. Headers go to the message store (no pixel data); the original files are kept in the interface's archive folder when one is set. |

## [Integration/MllpListener.cs](../../src/Platform/BrightPAS.Web/Integration/MllpListener.cs)

| Name | Kind | Note |
|---|---|---|
| MllpListener | class | Receives HL7 lab results over MLLP (TCP). Off unless Labs:Mllp:Port is set. Labs:Mllp:AllowedClients lists the IP addresses that may connect (comma-separated). Required: with none, every connection is refused. Run it on the internal network/VPN only; MLLP over TLS is on the backlog. |

## [Integration/Offboarding.cs](../../src/Platform/BrightPAS.Web/Integration/Offboarding.cs)

| Name | Kind | Note |
|---|---|---|
| OffboardingService | class | Staff leaving TDS: one place to switch off everything – sign-in (all sessions ended), roster (future shifts removed and listed for cover, staff record inactive, open swaps and leave closed), clinician register entry, and PA/specialist portal links. Fully audited. |

## [Integration/OrdersLink.cs](../../src/Platform/BrightPAS.Web/Integration/OrdersLink.cs)

| Name | Kind | Note |
|---|---|---|
| OrdersLink | class | 0.69.0 (ADR 0086): sends lab, imaging and medicine orders on to the LIS, radiology and pharmacy modules when they are licensed and the order's code is in that module's catalogue. Anything else stays as a requested order on the orders worklist (paper or phone). |

## [Integration/PacsDicomNode.cs](../../src/Platform/BrightPAS.Web/Integration/PacsDicomNode.cs)

| Name | Kind | Note |
|---|---|---|
| PacsNodeStatus | record | Input to PacsDicomHost.Update. |
| PacsDicomHost | class | The imaging archive's DICOM node (0.67.0, ADR 0084): Verification, Storage, Query/Retrieve (patient and study root C-FIND, C-MOVE, C-GET), Modality Worklist and MPPS, optionally over TLS. Only registered, active nodes calling from their own address are served, and each may only do what its row allows. Runs when the "dicom" module is licensed (with Imaging) and switched on in its settings. |
| PacsScpContext | record | Returned by PacsDicomHost.ContextAsync. |
| PacsDicomScp | class | Receives images and answers worklist and query requests over DICOM. |

## [Integration/PageEscalationWorker.cs](../../src/Platform/BrightPAS.Web/Integration/PageEscalationWorker.cs)

| Name | Kind | Note |
|---|---|---|
| PageEscalationWorker | class | Staff app (0.73.0): every 30 seconds sends unacknowledged pages to the on-call backup once their time is up. |

## [Integration/PaymentsIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/PaymentsIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| HttpWindcaveApi | class | Windcave REST API, hosted payment page (https://{uat\|sec}.windcave.com/api/v1/sessions). BrightPAS creates a purchase session and sends the patient to Windcave's page; afterwards it reads the session back from Windcave to learn the result (never trusting the browser's return address). |
| PaymentsWorker | class | Every 10 minutes: asks the provider about payments the patient started but BrightPAS has not heard back about (browser closed before returning). |

## [Integration/PerformanceLinks.cs](../../src/Platform/BrightPAS.Web/Integration/PerformanceLinks.cs)

| Name | Kind | Note |
|---|---|---|
| PerformanceLinks | class | Quality and costing (0.77.0, ADR 0094): gathers the patient events to cost, the theatre cases for registries and our own indicator figures for benchmarking, from whichever modules are licensed. |

## [Integration/PolicyWorker.cs](../../src/Platform/BrightPAS.Web/Integration/PolicyWorker.cs)

| Name | Kind | Note |
|---|---|---|
| PolicyWorker | class | Background work for policies (0.92.0, ADR 0109): reads the words from uploaded PDFs and pictures so they can be searched (every 30 seconds), and once a week emails the list of policies due for review or waiting for approval. Safe on several servers: PolicyFileService.ClaimReminderAsync lets only one of them send, and reading a file twice does no harm. |

## [Integration/PopulationLinks.cs](../../src/Platform/BrightPAS.Web/Integration/PopulationLinks.cs)

| Name | Kind | Note |
|---|---|---|
| PopulationLinks | class | Population health and electronic public health reporting (0.77.0, ADR 0094): gathers the population, what has been done to each person (theatre and endoscopy procedures, lab tests, vaccines), hospital use, and lab results to look through for notifiable organisms – from whichever modules are licensed. |
| PublicHealthLabWorker | class | Every hour, when "look through lab results" is on, drafts notifications from new lab results (0.77.0). |

## [Integration/PrescribingIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/PrescribingIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| BcmaGate | class | The barcode medicine check (0.31.0, ADR 0044) as one of the clinical record's medicine checks: runs only when Prescribing is licensed. |
| HttpNzepsApi | class | NZ ePrescription Service client: posts the prescription as a FHIR bundle and cancels by prescription id, with the client id and key Health NZ issues. The exact endpoints and authentication are confirmed when TDS signs the NZePS agreement; until then use Print only or the Simulator. |

## [Integration/QualityIndicators.cs](../../src/Platform/BrightPAS.Web/Integration/QualityIndicators.cs)

| Name | Kind | Note |
|---|---|---|
| QualityIndicatorCalculators | class | Built-in quality indicator calculations (0.19.0, spec 7.14.1 / 7.14.4): every number comes from live PAS data, case by case, so a rate can be drilled down to the patients behind it and split by ethnicity (prioritised: Māori, Pacific, Other). A calculation whose source module is not licensed returns nothing. |

## [Integration/RecordsLink.cs](../../src/Platform/BrightPAS.Web/Integration/RecordsLink.cs)

| Name | Kind | Note |
|---|---|---|
| DowntimeGate | class | Read-only mode during a declared downtime (0.66.0, ADR 0083): the flag is read from the database at most every 15 seconds (so every web server in a farm follows it) and changes are refused with 503 while it is on, except signing in and the downtime screens themselves. |
| DowntimePack | class | Downtime packs (0.66.0, ADR 0083): an encrypted zip of the lists wards need when BrightPAS is down – inpatients by bed, today's theatre lists, the ED board, current diets and the alerts of those patients – written to a folder every few minutes; the oldest are removed. |
| DowntimePack.Brief | record | Returned by DowntimePack.PatientsAsync. |
| RecordsData | class | Last contact per patient across the licensed modules (for the retention review) and the archive copy of one record. |
| RecordsWorker | class | Every minute: reads new files from the scan folder, writes a downtime pack when due, and once a day works out the retention review. |

## [Integration/ReminderWorker.cs](../../src/Platform/BrightPAS.Web/Integration/ReminderWorker.cs)

| Name | Kind | Note |
|---|---|---|
| DataProtectionSecretProtector | class | Encrypts vendor passwords with ASP.NET Core Data Protection (keys outside the web folder, DPAPI-protected on Windows). |
| ReminderWorker | class | Runs the reminders cycle every minute (queue confirmations and reminders, send due messages) while the module is licensed. |

## [Integration/ReportDatasets.cs](../../src/Platform/BrightPAS.Web/Integration/ReportDatasets.cs)

| Name | Kind | Note |
|---|---|---|
| ReportDatasets | class | The datasets behind the report builder, warehouse and returns (0.76.0, ADR 0093). Each comes from its module's own tables and is offered only while that module is licensed. Columns that identify a patient are marked so the report builder can hide them. |
| WarehouseWorker | class | Runs the warehouse nightly load (0.76.0) while the warehouse is licensed and the load is switched on. |

## [Integration/RisPacsLink.cs](../../src/Platform/BrightPAS.Web/Integration/RisPacsLink.cs)

| Name | Kind | Note |
|---|---|---|
| RisPacsLink | class | Radiology (RIS) → Imaging (PACS) (0.58.0, ADR 0075), only when both are licensed: booking an order makes the matching imaging request (on the modality worklist) so the images file to the patient by accession number. Done once per order. |

## [Integration/SafetyLinks.cs](../../src/Platform/BrightPAS.Web/Integration/SafetyLinks.cs)

| Name | Kind | Note |
|---|---|---|
| ChartedMedicines | class | Medicines reconciliation (0.84.0): the medicines charted now, from prescribing orders when that module is licensed. |
| MedRecMerge | class | When two patient records are merged, moves this data to the patient that is kept: Home medicines and reconciliations. |
| SafeguardingMerge | class | When two patient records are merged, moves this data to the patient that is kept: Safeguarding screens and restraint events. |
| ClinicalPhotosMerge | class | When two patient records are merged, moves this data to the patient that is kept: Clinical photos and wounds. |
| AgedCareMerge | class | When two patient records are merged, moves this data to the patient that is kept: Aged care residents. |
| RehabMerge | class | When two patient records are merged, moves this data to the patient that is kept: Rehab episodes. |
| StudiesMerge | class | When two patient records are merged, moves this data to the patient that is kept: Research participants and contact preference. |
| StudyVisitsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Study visits. |
| TrialSafetyMerge | class | When two patient records are merged, moves this data to the patient that is kept: Trial adverse events. |
| TrialMedsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Trial medicine kits. |
| BiobankMerge | class | When two patient records are merged, moves this data to the patient that is kept: Research samples. |

## [Integration/ScribeEngines.cs](../../src/Platform/BrightPAS.Web/Integration/ScribeEngines.cs)

| Name | Kind | Note |
|---|---|---|
| ScribeEngines | class | Speech and drafting engines for BrightPAS Scribe, over plain HTTP so TDS can choose: speech = any OpenAI-compatible transcription server (on site: Whisper/faster-whisper/whisper.cpp server; or a cloud service); drafting = an on-site language model with an OpenAI-compatible chat API (e.g. vLLM, Ollama) or the Claude API (de-identified transcript only). |

## [Integration/SmartLinks.cs](../../src/Platform/BrightPAS.Web/Integration/SmartLinks.cs)

| Name | Kind | Note |
|---|---|---|
| RecordDigest | class | AI assistant (0.83.0): gathers the numbered record items an answer may point to – alerts and allergies, current medicines, results, operations – from whichever modules are licensed, and the order list for drafting orders. |
| AssistEngine | class | On-site (OpenAI-compatible) or cloud (Claude) engine for the AI assistant. The cloud only ever gets de-identified text. |
| AlarmSink | class | Sends pump and nurse call alarms into alarm routing when it is licensed; otherwise does nothing. |
| AlarmEscalationWorker | class | Alarm routing (0.83.0): every 15 seconds moves unanswered alarms to the next person. |
| AiAssistMerge | class | When two patient records are merged, moves this data to the patient that is kept: AI assistant requests. |
| PumpsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Pump infusion orders. |
| AlarmsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Alarms. |
| CabinetsMerge | class | When two patient records are merged, moves this data to the patient that is kept: Dispensing cabinet transactions. |

## [Integration/TriageIntegration.cs](../../src/Platform/BrightPAS.Web/Integration/TriageIntegration.cs)

| Name | Kind | Note |
|---|---|---|
| TriageBookingGate | class | Holds a theatre booking at "Booked" until triage is signed off as suitable (when the triage module is licensed and the setting is on). |
| TriageWorker | class | Starts triage for new bookings and re-triage when new answers or results arrive or a booking changes (every 5 minutes). |

## [Integration/VideoArchive.cs](../../src/Platform/BrightPAS.Web/Integration/VideoArchive.cs)

| Name | Kind | Note |
|---|---|---|
| VideoRetention | record | Video retention settings as the screen shows them. |
| VideoArchive | class | Endoscopy video retention and archive (0.20.0): videos are kept 30 days by default (TDS decision, Nov 2026), then deleted from the server. Before deleting, each video is written to the archive folder (a network share or a USB drive on the server) as an AES-256 encrypted, password-protected ZIP named by date, MRN and media id. If the archive folder or password is not set, or the copy fails, the video is kept and the settings page says how many are waiting. Staff can also archive one video at any time. |
| EndoscopyEndpointsRetention | class | The retention setting key (shared with the endoscopy settings screen). |

## [Journey/JourneyService.cs](../../src/Platform/BrightPAS.Web/Journey/JourneyService.cs)

| Name | Kind | Note |
|---|---|---|
| StageState | enum | Where a stage is: done, the one to do now, waiting for someone outside TDS, stopped, still to come, or not part of this journey. |
| JourneyAction | record | One thing to do. To is a screen path in the app; Permission is what the person needs to do it. |
| JourneyStage | record | Returned by JourneyService.Skip, JourneyService.LaterStages and others, and passed to JourneyService.Build. |
| JourneyCase | record | One episode of care: from referral (or estimate, or booking) to coding. |
| JourneyView | record | Returned by JourneyService.ForPatientAsync. |
| TodayItem | record | An item on someone's Today list: a patient, what to do and why. |
| DayCard | record | A theatre booking on the day board. |
| JourneyService | class | The patient journey (ADR 0036): reads every module (read only) and puts the patient's care in one order with one next step. It never changes data – every action opens the screen that already does the job, so the rules stay in one place. |

## [Licensing/Licensing.cs](../../src/Platform/BrightPAS.Web/Licensing/Licensing.cs)

| Name | Kind | Note |
|---|---|---|
| LicenceCache | class | The current licence status, shared by every request (refreshed at start-up, every 15 minutes and on change). |
| LicensingService | class | Reads the installed licence and activation and says which modules may be used. |
| LicenceHeartbeat | class | Re-checks the licence every 15 minutes, records "last seen", and checks in online when due. |
| LicensingEndpointExtensions | class | RequireModule: refuses an endpoint when its module is not licensed. Every module endpoint must use it. |
| RequiresModuleAttribute | class | Marks an endpoint as belonging to a licensed module (checked by the endpoint security inventory test). |

## [Licensing/ModuleSetup.cs](../../src/Platform/BrightPAS.Web/Licensing/ModuleSetup.cs)

| Name | Kind | Note |
|---|---|---|
| SetupCheck | record | One step of a module's guided set-up. Ok is worked out live from the system's settings and data, so the wizard always shows the truth. Optional steps can be skipped; required ones must pass before the module is marked set up. |
| ModuleState | enum | Whether a module is licensed, set up and ready. |
| ModuleRow | record | Returned by ModuleSetupService.ListAsync. |
| ModuleSetupService | class | Module set-up wizards (ADR 0014): one installer, licence unlocks, each module guided through its own set-up inside BrightPAS. |

## [Localisation/DocText.cs](../../src/Platform/BrightPAS.Web/Localisation/DocText.cs)

| Name | Kind | Note |
|---|---|---|
| DocText | class | Patient documents in the patient's language (0.46.0, ADR 0063). Uses the same catalogues as the screens (ClientApp src/i18n/locales, embedded) with the organisation's own translations on top (core.Translations, refreshed every minute by RegionalWorker). English texts are the keys; a missing translation prints the English. Off until an administrator ticks "Patient documents in the patient's language" in Regional settings. |

## [Pdf/AccreditationPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/AccreditationPdf.cs)

| Name | Kind | Note |
|---|---|---|
| AccreditationPdf | class | The index of an evidence pack (0.92.0, ADR 0109): each clause, how it was assessed, and which file in the pack proves it. |

## [Pdf/BarcodePng.cs](../../src/Platform/BrightPAS.Web/Pdf/BarcodePng.cs)

| Name | Kind | Note |
|---|---|---|
| BarcodePng | class | A Code 128 barcode as a small black-and-white PNG (one pixel per module), for MigraDoc documents (prescriptions, 0.31.0). |

## [Pdf/CertificatePdf.cs](../../src/Platform/BrightPAS.Web/Pdf/CertificatePdf.cs)

| Name | Kind | Note |
|---|---|---|
| CertificatePdf | class | Training certificate for a passed ability test (0.80.0, ADR 0097): one landscape page with the certificate number to check against the training record. |

## [Pdf/CiomsPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/CiomsPdf.cs)

| Name | Kind | Note |
|---|---|---|
| CiomsModel | record | What goes on a CIOMS I form: the event, the study, and the participant by study number, age and sex only (no name or NHI). |
| CiomsPdf | class | The CIOMS I suspect adverse reaction report (0.90.0, ADR 0107): the international form Medsafe (CARM), sponsors and most regulators accept. The participant is shown by study number, age and sex only. Boxes follow the CIOMS I numbering (1–25). |

## [Pdf/ConsentPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/ConsentPdf.cs)

| Name | Kind | Note |
|---|---|---|
| ConsentPdf | class | The signed consent (0.29.0, ADR 0042): patient and procedure, the information sheet as the patient read it, their questions and answers, the signature (drawn image when given, typed name always), who signed and any interpreter, and the clinician's confirmation on the day. |

## [Pdf/CoverSheetPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/CoverSheetPdf.cs)

| Name | Kind | Note |
|---|---|---|
| CoverSheetPdf | class | Scanning cover sheet (0.66.0): the cover code in large type (read from the scan to file it), with the patient and document type. |

## [Pdf/EndoPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/EndoPdf.cs)

| Name | Kind | Note |
|---|---|---|
| EndoPicture | record | Input to EndoPdf.Pictures. |
| EndoReportData | record | Returned by EndoRecord.ReportDataAsync, and passed to EndoPdf.Letterhead. |
| EndoPdf | class | Endoscopy reports with pictures: the clinical report (for the record, GP and referrer) and a plain-language patient report. |

## [Pdf/EngagementPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/EngagementPdf.cs)

| Name | Kind | Note |
|---|---|---|
| EngagementPdf | class | 0.81.0 (ADR 0098) patient engagement PDFs: the signed copy of a document (original pages + a signing certificate page), the medical certificate, and the third-party record release pack (chosen pages only, withheld pages left out, cover letter). |
| EngagementPdf.PackItem | record | Input to EngagementPdf.ReleasePack. |

## [Pdf/EstimatePdf.cs](../../src/Platform/BrightPAS.Web/Pdf/EstimatePdf.cs)

| Name | Kind | Note |
|---|---|---|
| EstimatePdf | class | The printed estimate – the same layout as TDS Estimates v1.5 and the specialty workbooks: logo, date / reference / valid until, patient details, title with the anaesthetic, fee lines (surgeon base fee, then each required add-on, then the anaesthetist), subtotal, "Additional costs IF required", notes, terms, the payment box (deposit for self-funding) and sign-off, with the TDS footer. Liberation Sans is metric-compatible with Arial, so line breaks match. With a password the PDF is AES-256 encrypted. |

## [Pdf/LabRequestPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/LabRequestPdf.cs)

| Name | Kind | Note |
|---|---|---|
| LabRequestPdfModel | record | Input to LabRequestPdf.Render. |
| LabRequestPdf | class | The laboratory request form (0.80.0, ADR 0097), laid out like NZ community lab forms: requester and HPI number, patient with NHI and address, who pays (public, private, ACC claim, insurer, overseas visitor), the tests ticked by section, the request number as a Code 128 barcode (the same number is on the tube labels and in the electronic order), copies of results, and the collection box for the collector. |

## [Pdf/PdfReports.cs](../../src/Platform/BrightPAS.Web/Pdf/PdfReports.cs)

| Name | Kind | Note |
|---|---|---|
| EmbeddedFontResolver | class | Liberation Sans (SIL OFL 1.1, embedded) for every PDF, so output is identical on Windows Server and in tests. |
| LetterheadData | record | Input to PdfReports.Letter. |
| LetterData | record | Input to PdfReports.Letter. |
| PdfReports | class | PDF letters and reports. With a password the PDF is AES-256 encrypted (PDF 2.0 "V5" standard security): it opens in Edge, Adobe Reader or any modern PDF reader after typing the password – no extra software. Editing is not permitted; printing is. |

## [Pdf/PrescriptionPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/PrescriptionPdf.cs)

| Name | Kind | Note |
|---|---|---|
| PrescriptionPdf | class | Prescription (0.31.0, ADR 0044): prescriber and facility, patient (name, address, date of birth, NHI), date, each medicine with directions, quantity and repeats, the NZePS barcode with the prescription id, and the signature line. Controlled drugs, and any prescription not sent to NZePS, need the prescriber's own signature. Reprints are marked. |

## [Pdf/QualityPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/QualityPdf.cs)

| Name | Kind | Note |
|---|---|---|
| QualityPackData | record | Input to QualityPdf.Pack. |
| QualityPdf | class | Clinical Governance quality pack (spec 7.14.9): indicators with RAG and SPC signals, incidents by SAC with escalations, complaints against Right 10 timeframes, compliments, high and extreme risks, overdue corrective actions and policies due for review. Aggregate only – no patient names (incidents and complaints are listed by number and category). |

## [Pdf/ReactionPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/ReactionPdf.cs)

| Name | Kind | Note |
|---|---|---|
| ReactionPdfModel | record | What goes on a reaction report. Patient holds the record it came from; the PDF decides how much of it is shown. |
| ReactionPdf | class | The suspected adverse reaction report for Medsafe (0.93.0, ADR 0110). Our own layout, with the questions of Medsafe's form for health professionals in the same order. The patient shows as initials, age and sex; the NHI and date of birth only when the reporter ticked it. |

## [Pdf/StatementPdf.cs](../../src/Platform/BrightPAS.Web/Pdf/StatementPdf.cs)

| Name | Kind | Note |
|---|---|---|
| StatementPdf | class | Patient statement (0.30.0, ADR 0043): clinic details, the patient's postal address (fits a DL window envelope), the invoices still owing, the total and overdue amounts, and how to pay (online link when printed for posting, bank account, phone). Each statement is its own section with its own page numbers, so a posting batch can be split by page. |

## [Privacy/Compliance.cs](../../src/Platform/BrightPAS.Web/Privacy/Compliance.cs)

| Name | Kind | Note |
|---|---|---|
| ControlRow | record | One row of the controls map: what an assessor asks for, how BrightPAS meets it, and where it sits in each framework. |
| ComplianceService | class | 0.50.0 (ADR 0067): the compliance controls map – BrightPAS's security and privacy controls mapped to ISO/IEC 27001:2022 Annex A, the NZ Information Security Manual, the Australian ISM, the NHS Data Security and Protection Toolkit (the ten data security standards) and the HIPAA Security Rule, with the live state of each control read from this installation. It is a starting point for the organisation's assessor, not a certificate: references are to the framework areas, to be checked against the current versions. |
| ComplianceService.Control | record | Input to ComplianceService.State. |
| PrivacyRequestNew | record | Request body for POST /api/privacy/requests/. |
| PrivacyRequestEdit | record | Request body for PUT /api/privacy/requests/{id:guid}. |
| PrivacyRequestService | class | 0.50.0: the privacy requests register (Privacy Officer) and the patient's own copy. |
| ComplianceEndpoints | class | The compliance control map and privacy requests. |
| ComplianceEndpoints.ExportRequest | record | Request body for POST /api/admin/compliance/export and POST /api/privacy/requests/{id:guid}/copy. |

## [Privacy/OncReadiness.cs](../../src/Platform/BrightPAS.Web/Privacy/OncReadiness.cs)

| Name | Kind | Note |
|---|---|---|
| OncCriterion | record | One certification criterion: what ONC asks for, what BrightPAS has today, and what is still missing. |
| OncReadiness | class | 0.81.0 (ADR 0098): US ONC Health IT Certification readiness (45 CFR 170.315, as updated by HTI-1). A self-check for a US buyer or a testing lab: each criterion is marked Built, Partly or Not built, with live values from this installation where they exist. It is not certification – that needs an ONC-Authorized Testing Lab and Certification Body – and the gaps are stated plainly. |

## [Program.cs](../../src/Platform/BrightPAS.Web/Program.cs)

| Name | Kind | Note |
|---|---|---|
| StartFirstAdmin | record | Request body for POST /api/setup/first-admin/start. |
| CompleteFirstAdmin | record | Request body for POST /api/setup/first-admin/complete. |
| Program | class | Starts the web site: registers modules, security, workers and endpoints. The order of the middleware matters. |

## [Reporting/DeidDatasets.cs](../../src/Platform/BrightPAS.Web/Reporting/DeidDatasets.cs)

| Name | Kind | Note |
|---|---|---|
| PatientColumns | class | Patient columns shared by every dataset (classified for de-identification, spec 7.21.2). |
| EpisodesDataset | class | De-identified data set of day-surgery episodes. Every column is classified before it can be exported. |
| SsiDataset | class | De-identified data set of surgical site infections. Every column is classified before it can be exported. |
| FollowUpDataset | class | De-identified data set of post-op follow-up. Every column is classified before it can be exported. |

## [Security/AccessSecurity.cs](../../src/Platform/BrightPAS.Web/Security/AccessSecurity.cs)

| Name | Kind | Note |
|---|---|---|
| AccessSettingsDto | record | Request body for PUT /api/access/settings. |
| CredentialRow | record | Returned by AccessService.CredentialsAsync and AccessService.AddCredentialAsync. |
| CredentialAdd | record | Request body for POST /api/access/credentials. |
| PrivilegedRow | record | Returned by AccessService.PrivilegedAsync. |
| ReviewStart | record | Request body for POST /api/access/reviews. |
| ReviewDecision | record | Request body for POST /api/access/reviews/{id:guid}/decide. |
| ReviewRow | record | Returned by AccessService.ReviewsAsync. |
| KeyRow | record | Returned by AccessService.Keys and AccessService.RotateAsync. |
| UnusedRow | record | Returned by AccessService.UnusedAsync. |
| AccessService | class | 0.86.0 (ADR 0103): security and access – sign-in options (passkeys, smart cards, badge tap), privileged accounts, access reviews, auto-lock of unused accounts and encryption key rotation. Every option is off by default so upgrades sign in exactly as before. |
| AccessService.CardCheck | record | What the server reads from a card and whether it would sign in – for the "check my card" page and for sign-in itself. |
| AccessWorker | class | Daily: lock unused accounts (when turned on) and change the encryption key when it is due. |
| PasskeyStateSealer | class | Passkey ceremony state: sealed with the server's keys for 5 minutes and usable once (per server), so it cannot be altered or replayed. |

## [Security/AuditForwarding.cs](../../src/Platform/BrightPAS.Web/Security/AuditForwarding.cs)

| Name | Kind | Note |
|---|---|---|
| AuditForwardSettings | record | Where the audit trail is copied for the organisation's security monitoring (SIEM). |
| AuditForwardEdit | record | Request body for PUT /api/admin/audit-forwarding/. |
| AuditForwarder | class | 0.48.0 (ADR 0065): copies every audit event, in order and exactly once, to the organisation's SIEM (Splunk, Sentinel, QRadar, Elastic…) – as syslog (RFC 5424, TCP with octet counting, TLS by default) or as JSON-lines files in a folder the SIEM collects (the import-from-file fallback every connection needs). Events carry the record's hash so the SIEM copy can be checked against the hash chain. Names and clinical text are never sent: only who, what, which record id, when, where and the reason. |
| AuditForwardWorker | class | Runs the forwarder every 30 seconds (and straight away again while there is a backlog). |
| AuditForwardEndpoints | class | Settings for copying the audit trail to another system. |

## [Security/DataResidencyService.cs](../../src/Platform/BrightPAS.Web/Security/DataResidencyService.cs)

| Name | Kind | Note |
|---|---|---|
| OutsideConnection | record | One place BrightPAS sends information to, for the data residency register. |
| DataResidencyService | class | 0.48.0 (ADR 0065): Administration › Data residency – every outside connection that is switched on, what it sends and where it goes, and the "keep patient information in this country" switch (DataResidency.Strict) that turns cloud services off. |
| DataResidencyEndpoints | class | Where data is held and which outside services may be used. |
| DataResidencyEndpoints.StrictEdit | record | Request body for PUT /api/admin/residency/. |

## [Security/HttpsOnly.cs](../../src/Platform/BrightPAS.Web/Security/HttpsOnly.cs)

| Name | Kind | Note |
|---|---|---|
| HttpsOnly | class | BrightPAS never serves anything over plain HTTP. A GET or HEAD to http:// is answered with a permanent redirect to the same address on https:// (so typing "BRIGHTPAS-SRV" in the browser lands on the secure page); every other request is refused. HSTS (set on HTTPS responses) then makes the browser use https:// directly from the next visit. Replaces UseHttpsRedirection, which silently does nothing under IIS when it cannot work out the HTTPS port. |

## [Security/MicrosoftSignIn.cs](../../src/Platform/BrightPAS.Web/Security/MicrosoftSignIn.cs)

| Name | Kind | Note |
|---|---|---|
| MicrosoftSettings | record | Microsoft 365 (Entra ID) sign-in settings. The client secret is never returned to the browser. |
| MicrosoftSettingsEdit | record | Request body for PUT /api/admin/microsoft-signin. |
| MicrosoftSignInService | class | 0.40.0 (ADR 0057): "Sign in with Microsoft 365". OpenID Connect authorisation-code flow with PKCE against the organisation's own Entra ID tenant (so contractors invited as Entra B2B guests can sign in too). It never creates accounts: the Microsoft account is linked to an existing, active BrightPAS account with the same email address the first time, and to that account only afterwards. What the person can do still comes only from their BrightPAS roles. Local sign-in stays available (for break-glass and set-up). MFA: by default BrightPAS still asks for its own authenticator code. An administrator can choose to accept Microsoft's MFA instead – only when Microsoft says MFA was done for this sign-in (the "amr" claim contains "mfa"). |
| MicrosoftSignInService.Pending | record | A Microsoft sign-in that has started but not come back yet. |
| MicrosoftSignInService.MicrosoftIdentity | record | Returned by MicrosoftSignInService.CompleteAsync. |
| MicrosoftSignInEndpoints | class | Sign-in with Microsoft Entra ID. |

## [Security/OidcSignIn.cs](../../src/Platform/BrightPAS.Web/Security/OidcSignIn.cs)

| Name | Kind | Note |
|---|---|---|
| OidcSettings | record | Single sign-on settings for any OpenID Connect provider. The client secret is never returned to the browser. |
| OidcSettingsEdit | record | Request body for PUT /api/admin/sso/. |
| OidcSignInService | class | 0.48.0 (ADR 0065): single sign-on with any OpenID Connect provider – Okta, Google Workspace, Ping, Keycloak, AD FS, government identity services (e.g. NHS CIS2, which is OIDC) – next to the Microsoft 365 button. Same rules as Microsoft sign-in (ADR 0057): authorisation-code flow with PKCE, ID token checked against the provider's published keys (issuer, audience, nonce, lifetime), never creates accounts (links once by email to one active BrightPAS account), roles only from BrightPAS, BrightPAS's own code still asked unless the administrator accepts the provider's MFA and the token says MFA was done ("amr" contains mfa/otp/hwk/swk or "acr" is set as required). Local sign-in stays for break-glass. |
| OidcSignInService.Pending | record | A single sign-on that has started but not come back yet. |
| OidcSignInService.OidcIdentity | record | Returned by OidcSignInService.CompleteAsync. |
| OidcSignInEndpoints | class | Single sign-on with any OpenID Connect provider. |

## [Security/PasAuthentication.cs](../../src/Platform/BrightPAS.Web/Security/PasAuthentication.cs)

| Name | Kind | Note |
|---|---|---|
| PasAuthentication | class | Sets up the sign-in cookie, time-outs and permission policies. |
| SessionRevocations | class | Sessions ended by signing out (checked on every request). Kept in memory for the longest a cookie can live; after a server restart a copied cookie could only be replayed within its 15-minute idle window – deactivation and password changes are enforced by the security stamp. |

## [Security/PasLogging.cs](../../src/Platform/BrightPAS.Web/Security/PasLogging.cs)

| Name | Kind | Note |
|---|---|---|
| PasLogging | class | Website logging and error trapping (0.12.2): - daily log files in &lt;data>\logs\BrightPAS-Web-YYYYMMDD.log (30 days, 20 MB per file), plus Windows Event Log for warnings and errors; - every unexpected error gets a short reference shown to the user and written to the log with the full detail; - start-up crashes, unobserved task errors and background-worker failures are always logged; - no patient data: SQL parameter values are never logged, secret link tokens in URLs are masked and request bodies are not logged. |
| PasLogging.LogLine | record | Returned by PasLogging.Recent. |

## [Security/PatientGateway.cs](../../src/Platform/BrightPAS.Web/Security/PatientGateway.cs)

| Name | Kind | Note |
|---|---|---|
| PatientGatewaySettings | record | What Setup stored about the patient gateway (core.Settings gateway.*). |
| PatientGatewayService | class | 0.42 (ADR 0059): the main server's side of the patient gateway. When a gateway (second server in a DMZ) is set up, patient pages reach this server only on a second HTTPS port (8443 by default) and only from the gateway. On that port every request must come from the gateway's address AND present the gateway's client certificate (mutual TLS, pinned by its SHA-256 thumbprint); only patient addresses (PatientRoutes) are answered; anything else gets a plain 404 so nothing is given away. The real patient address comes from the gateway's header, and the request counts as coming from outside. Single-server mode (no gateway) changes nothing: the port check never matches. |
| PatientGatewayExtensions | class | Lets only the patient pages through when a request comes from the patient gateway. |
| PatientLinks | class | 0.42: the address patients' links start with. With a patient gateway it is the public patients hostname (core.Settings patients.publicUrl, set by Setup → 10); otherwise the address staff are using, as before. |

## [Security/PrintLocations.cs](../../src/Platform/BrightPAS.Web/Security/PrintLocations.cs)

| Name | Kind | Note |
|---|---|---|
| PrintLocationEdit | record | Request body for POST /api/admin/print-locations. |
| PrintLocationService | class | 0.87.0 (ADR 0104): print locations. A request's location is the X-BrightPAS-Location header (picked on the workstation – needed on Citrix / Remote Desktop, where every session comes from the server's address), or else the active location whose address ranges hold the real client address (behind a trusted proxy, the forwarded address). No locations = default printers, exactly as before. |
| PrinterRouting | class | Gives the label service the current workstation's printer (0.87.0). |

## [Security/RemoteAccess.cs](../../src/Platform/BrightPAS.Web/Security/RemoteAccess.cs)

| Name | Kind | Note |
|---|---|---|
| RemoteArea | record | A part of BrightPAS that can be closed to people connecting from outside the hospital network (ADR 0057). |
| RemoteAccessSettings | record | Administrator settings for access from outside (phones at home, contractors through Cloudflare Access). |
| RemoteAccessService | class | 0.40.0 (ADR 0057): works out whether a request comes from inside the hospital network or from outside, and keeps chosen areas (administration, integration, audit, billing…) on site or VPN only. Behind Cloudflare Tunnel every request reaches BrightPAS from the tunnel connector, so the real address is taken from the connector's header (CF-Connecting-IP) – but only when the request comes from an address listed as a trusted proxy. Anything else claiming a header is ignored, so the header cannot be forged from outside. The real address then also drives rate limits and the audit log's workstation column.Patient-facing links (questionnaires, e-consent, payments, portal) are never blocked: they are made for outside use. |
| RemoteAccessService.Compiled | record | Returned by RemoteAccessService.Compile. |
| RemoteAccessExtensions | class | Rules for use from outside the hospital network. |

## [Security/Resilience.cs](../../src/Platform/BrightPAS.Web/Security/Resilience.cs)

| Name | Kind | Note |
|---|---|---|
| RecoverySystemEdit | record | Request body for POST /api/resilience/systems. |
| RecoveryStepRow | record | Returned by ResilienceService.Measure and ResilienceService.ReportAsync. |
| DrillEdit | record | Request body for POST /api/resilience/drills. |
| AlertRuleEdit | record | Request body for POST /api/resilience/monitoring/rules. |
| MetricValue | record | Returned by MetricsService.CollectAsync, and passed to MetricsService.Render. |
| RecoveryCatalogue | class | 0.85.0 (ADR 0102): the suggested starting list for the recovery order. The business changes it: tiers, order, targets, owners and manual fallbacks are theirs to choose. Routes are the API addresses each BrightPAS area uses, so recovery mode can hold an area back. |
| ResilienceService | class | 0.85.0 (ADR 0102): the critical systems recovery order, recoveries and their log, recovery mode, the printable runbook, and disaster recovery drills. BrightPAS suggests; the business decides the order. |
| ResilienceService.ReplicaRow | record | Input to ResilienceService.FailoverReady. |
| RecoveryGate | class | 0.85.0: recovery mode. The flag and the systems' states are read from the database at most every 10 seconds (every web server in a farm follows them). While it is on, the addresses of BrightPAS areas marked Down or Restoring answer 503 "coming back soon" with the manual fallback; signing in, settings and the recovery screens always work. |
| MetricsService | class | 0.85.0: the numbers behind /metrics (Prometheus text format) and the alert rules. Read from BrightPAS's own database only. BrightPAS does not push to OpenTelemetry collectors; monitoring tools scrape /metrics. |
| AlertRuleWorker | class | Checks the alert rules every 5 minutes (background-jobs server only) and writes an audit line when one starts firing. |

## [Security/Scim.cs](../../src/Platform/BrightPAS.Web/Security/Scim.cs)

| Name | Kind | Note |
|---|---|---|
| ScimService | class | 0.86.0 (ADR 0103): SCIM 2.0 user sync (RFC 7643/7644) so Microsoft Entra ID, Okta and similar can create, update and switch off BrightPAS accounts and role membership. Roles are SCIM "groups". Accounts are never deleted – DELETE deactivates. Roles that can change who can do what (System Administrator and any role with admin-type permissions) cannot be given through user sync. |

## [Security/SecureExport.cs](../../src/Platform/BrightPAS.Web/Security/SecureExport.cs)

| Name | Kind | Note |
|---|---|---|
| ExportOptions | record | How a staff member asked for an export to be protected. Password is sent in the POST body (never in a URL) and is never stored or logged. |
| SecureExportService | class | Every file that leaves BrightPAS (CSV, transfer pack, reports, letters as files) goes through here: by default it is wrapped in an AES-256 encrypted, password-protected ZIP. Administrators decide whether protection is required (default) or optional, and the minimum password length. Every export is audited with whether it was protected. |
| SecureExportService.ExportFile | record | Input to SecureExportService.ExportAsync and SecureExportService.Zip. |
| DataProtectionDocumentCipher | class | Document encryption at rest with ASP.NET Data Protection (keys DPAPI-protected on the server). |

## [Security/SystemHealth.cs](../../src/Platform/BrightPAS.Web/Security/SystemHealth.cs)

| Name | Kind | Note |
|---|---|---|
| KeyRecoveryService | class | 0.41.0 (ADR 0058): keeps a sealed copy of the Data Protection key ring in the database (see KeyEscrow), so documents and stored passwords can be recovered on a replacement server from a database backup plus the offline recovery key file. |
| KeyRecoveryWorker | class | Seals the key ring at start-up and every six hours (keys roll over every 90 days; a new one is sealed within hours). |
| HealthItem | record | One line on the System health page. |
| SystemHealthService | class | 0.41.0: System health for administrators – backups and the restore test (recorded by Setup's scheduled tasks), encryption at rest, key recovery, licence, outgoing messages, disk space. Everything is read from BrightPAS's own database, so the web application needs no rights on msdb or the backup folders. |
| SystemHealthEndpoints | class | The System health page: servers, database, backups, disk and workers. |
| SystemHealthEndpoints.KeyRecoveryRequest | record | Request body for POST /api/admin/health/key-recovery. |
| ProgramIntegrity | class | 0.78.0: checks the program folder against the vendor-signed list of files (integrity.sig), at most once an hour. |

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/access/card-roots` | AccessAny |  | AccessService.CardRootsAsync |
| PUT `/api/access/card-roots` | AccessManage |  | AccessService.SaveCardRootsAsync |
| GET `/api/access/credentials` | AccessAny |  | AccessService.CredentialsAsync |
| POST `/api/access/credentials` | AccessManage |  | AccessService.AddCredentialAsync |
| DELETE `/api/access/credentials/{id:guid}` | AccessManage |  | AccessService.RemoveCredentialAsync |
| GET `/api/access/keys` | AccessAny |  | AccessService.Keys |
| POST `/api/access/keys/rotate` | AccessManage |  | AccessService.RotateAsync |
| GET `/api/access/me` | signed in |  | AccessService.OnAsync |
| POST `/api/access/me/passkeys/begin` | signed in |  | AccessService.OnAsync |
| POST `/api/access/me/passkeys/complete` | signed in |  | AccessService.OnAsync |
| GET `/api/access/privileged` | AccessAny |  | AccessService.PrivilegedAsync |
| GET `/api/access/reviews` | AccessAny |  | AccessService.ReviewsAsync |
| POST `/api/access/reviews` | AccessManage |  | AccessService.StartReviewAsync |
| GET `/api/access/reviews/{id:guid}` | AccessAny |  | AccessService.ItemsAsync |
| POST `/api/access/reviews/{id:guid}/close` | AccessManage |  | AccessService.CloseReviewAsync |
| POST `/api/access/reviews/{id:guid}/decide` | AccessReviewAny |  | AccessService.DecideAsync |
| GET `/api/access/settings` | AccessAny |  | AccessService.SettingsAsync |
| PUT `/api/access/settings` | AccessManage |  | AccessService.SaveSettingsAsync |
| GET `/api/access/sync` | AccessAny |  | ScimService.StatusAsync |
| PUT `/api/access/sync` | AccessManage |  | ScimService.SaveAsync |
| POST `/api/access/sync/token` | AccessManage |  | ScimService.NewTokenAsync |
| GET `/api/access/unused` | AccessAny |  | AccessService.UnusedAsync |
| POST `/api/access/unused/lock` | AccessManage |  | AccessService.AutoLockAsync |
| POST `/api/accreditation/gaps/download` | AccrManage | AccreditationModule.Id | AccreditationService.GapsAsync, SecureExportService.ExportAsync |
| POST `/api/accreditation/{id:guid}/pack` | AccrManage | AccreditationModule.Id | SecureExportService.ProblemAsync, AccreditationService.PackAsync, SecureExportService.ExportAsync |
| GET `/api/admin/appearance/` | OrganisationManage |  | UiPreferencesService.DefaultsAsync, UiPreferencesService.PersonalCountAsync |
| PUT `/api/admin/appearance/` | OrganisationManage |  | UiPreferencesService.SaveDefaultsAsync |
| POST `/api/admin/appearance/reset-everyone` | OrganisationManage |  | UiPreferencesService.ClearPersonalAsync |
| GET `/api/admin/compliance/` | AuditView |  | ComplianceService.MapAsync |
| POST `/api/admin/compliance/export` | AuditView |  | SecureExportService.ExportAsync, ComplianceService.MapAsync |
| GET `/api/admin/database/` | DatabaseMove |  | DatabaseMoveService.CurrentDescription, DatabaseMoveService.Status |
| POST `/api/admin/database/cancel` | DatabaseMove |  | DatabaseMoveService.ReleaseAsync |
| POST `/api/admin/database/copy` | DatabaseMove |  | DatabaseMoveService.StartAsync |
| POST `/api/admin/database/switch` | DatabaseMove |  | DatabaseMoveService.SwitchAsync |
| POST `/api/admin/database/test` | DatabaseMove |  | DatabaseMoveService.CheckAsync |
| POST `/api/admin/document-text/retry` | UsersManage |  | OutOfProcessOcrEngine.Resume, DocumentService.RetryFailedTextAsync |
| GET `/api/admin/fhir/` | OrganisationManage |  | FhirServer.EnabledAsync, FhirServer.ClientsAsync |
| POST `/api/admin/fhir/clients` | OrganisationManage |  | FhirServer.AddClientAsync |
| POST `/api/admin/fhir/clients/{id:guid}/off` | OrganisationManage |  | FhirServer.SwitchOffAsync |
| GET `/api/admin/health` | UsersManage |  | SystemHealthService.CheckAsync |
| POST `/api/admin/health/key-recovery` | UsersManage |  | KeyRecoveryService.SetUpAsync |
| GET `/api/admin/hospitals/` | OrganisationManage |  | HospitalService.ListAsync, HospitalService.SeparatedAsync |
| POST `/api/admin/hospitals/` | OrganisationManage |  | HospitalService.SaveAsync |
| PUT `/api/admin/hospitals/separate` | OrganisationManage |  | HospitalService.SetSeparatedAsync |
| GET `/api/admin/hospitals/staff` | OrganisationManage |  | HospitalService.StaffAsync |
| PUT `/api/admin/hospitals/staff` | OrganisationManage |  | HospitalService.SetStaffAsync |
| GET `/api/admin/hospitals/usage` | OrganisationManage |  | HospitalService.UsageAsync |
| GET `/api/admin/print-locations` | OrganisationManage |  | PrintLocationService.ListAsync |
| POST `/api/admin/print-locations` | OrganisationManage |  | PrintLocationService.SaveAsync |
| GET `/api/admin/regional/` | OrganisationManage |  | RegionalService.LoadAsync |
| PUT `/api/admin/regional/` | OrganisationManage |  | RegionalService.SaveAsync |
| GET `/api/admin/residency/` | OrganisationManage |  | DataResidencyService.StrictAsync, DataResidencyService.ConnectionsAsync |
| PUT `/api/admin/residency/` | OrganisationManage |  | DataResidencyService.SetStrictAsync |
| GET `/api/admin/sso/` | UsersManage |  | OidcSignInService.GetAsync |
| PUT `/api/admin/sso/` | UsersManage |  | OidcSignInService.SaveAsync |
| GET `/api/admin/users/{id:guid}/offboard` | UsersManage |  | OffboardingService.PreviewAsync |
| POST `/api/admin/users/{id:guid}/offboard` | UsersManage |  | OffboardingService.OffboardAsync |
| POST `/api/analytics/export` | AnalyticsAny | AnalyticsModule.Id | AnalyticsService.ExportCsvAsync, SecureExportService.ExportAsync |
| POST `/api/auth/badge` | public |  | AccessService.BadgeUserAsync |
| POST `/api/auth/card` | public |  | AccessService.CardUserAsync |
| POST `/api/auth/card/check` | public |  | AccessService.CheckCardAsync |
| GET `/api/auth/microsoft/callback` | public |  | MicrosoftSignInService.CompleteAsync, MicrosoftSignInService.GetAsync |
| GET `/api/auth/microsoft/info` | public |  | MicrosoftSignInService.GetAsync |
| GET `/api/auth/microsoft/start` | public |  | MicrosoftSignInService.StartAsync |
| GET `/api/auth/oidc/callback` | public |  | OidcSignInService.CompleteAsync, OidcSignInService.GetAsync |
| GET `/api/auth/oidc/info` | public |  | OidcSignInService.GetAsync |
| GET `/api/auth/oidc/start` | public |  | OidcSignInService.StartAsync |
| GET `/api/auth/options` | public |  | AccessService.OnAsync |
| POST `/api/auth/passkey/complete` | public |  | AccessService.OnAsync |
| POST `/api/auth/passkey/options` | public |  | AccessService.OnAsync |
| POST `/api/awareness/campaigns/{id:guid}/download` | AwManage | AwarenessModule.Id | AwarenessService.CampaignAsync, AwarenessService.MarkSentAsync, SecureExportService.ExportAsync |
| POST `/api/beds/admissions/{id:guid}/admit` | BedsWrite | BedsModule.Id | BedService.AdmitAsync, EdBedsLink.AfterAdmitAsync |
| POST `/api/cabinets/profile` | AdcManage | CabinetsModule.Id | SecureExportService.ExportAsync |
| POST `/api/claims/batches` | ClaimsManage | ClaimsModule.Id | ClaimsService.BuildBatchAsync, SecureExportService.ExportAsync |
| POST `/api/claims/batches/{id:guid}/download` | ClaimsManage | ClaimsModule.Id | ClaimsService.BatchFileAsync, SecureExportService.ExportAsync |
| POST `/api/claims/xero/export` | ClaimsManage | ClaimsModule.Id | XeroService.ExportAsync, SecureExportService.ExportAsync |
| POST `/api/claims/xero/exports/{id:guid}/download` | ClaimsManage | ClaimsModule.Id | XeroService.ExportFileAsync, SecureExportService.ExportAsync |
| POST `/api/coding/nbrs/batches/{id:guid}/download` | CodingSubmit | CodingModule.Id | NbrsService.BatchAsync, SecureExportService.ExportAsync |
| POST `/api/coding/nmds/files/{id:guid}/download` | CodingSubmit | CodingModule.Id | NmdsService.FileAsync, SecureExportService.ExportAsync |
| POST `/api/dicom/studies/{id:guid}/deidentify` | use | DicomModule.Id | ImagingService.ExportFilesAsync, SecureExportService.ExportAsync |
| POST `/api/drg/export` | groupers | DrgModule.Id | DrgService.ExportAsync, SecureExportService.ExportAsync |
| POST `/api/drg/from-coding` | groupers | DrgModule.Id | CodingDrgLink.PullAsync |
| GET `/api/ed/board` | EdAny | EdModule.Id | EdService.BoardAsync, HospitalService.AllowedSitesAsync |
| GET `/api/ed/{id:guid}` | EdAny | EdModule.Id | EdService.GetAsync, HospitalService.AllowedSitesAsync |
| POST `/api/erp/journal` | ErpExport | ErpModule.Id | ErpService.SettingsAsync, ErpService.RecordAsync, SecureExportService.ExportAsync |
| POST `/api/erp/time` | ErpExport | ErpModule.Id | ErpService.SettingsAsync, ErpService.RecordAsync, SecureExportService.ExportAsync |
| POST `/api/estimates/admin/files/pricing` | EstimatesManage | EstimatesModule.Id | SecureExportService.ExportAsync |
| POST `/api/estimates/admin/files/stock` | EstimatesManage | EstimatesModule.Id | SecureExportService.ExportAsync |
| POST `/api/estimates/archive/{archiveId:guid}` | EstimatesBuild | EstimatesModule.Id | EstimateService.ArchivedPdfAsync, SecureExportService.ExportAsync |
| POST `/api/estimates/{id:guid}/pdf` | EstimatesBuild | EstimatesModule.Id | EstimateService.FindAsync, EstimateService.SettingsAsync, SecureExportService.ExportPdfAsync |
| POST `/api/exchange/shares/{id:guid}/download` | XchgShare | ExchangeModule.Id | ExchangeService.ShareAsync, SecureExportService.ExportAsync |
| GET `/api/flow/centre` | FlowAny | FlowModule.Id | HospitalService.AllowedSitesAsync |
| POST `/api/followup/ssi/export` | FollowUpReport | FollowUpModule.Id | SsiService.ExportCsvAsync, SecureExportService.ExportAsync |
| GET `/api/hospitals` | signed in |  | HospitalService.AllowedSitesAsync, HospitalService.SeparatedAsync, HospitalService.HomeSiteAsync |
| GET `/api/identity/hpi/facilities` | AnyOf(IdentityLookup, LettersTemplates) | ClaimsModule.Id | HealthIdentityService.FacilitiesAsync |
| POST `/api/identity/hpi/facilities/add` | LettersTemplates | ClaimsModule.Id | HealthIdentityService.AddPracticeAsync |
| GET `/api/identity/hpi/practitioners` | IdentityLookup | ClaimsModule.Id | HealthIdentityService.PractitionersAsync |
| GET `/api/identity/nhi/{patientId:guid}` | IdentityLookup | ClaimsModule.Id | HealthIdentityService.CompareAsync |
| POST `/api/identity/nhi/{patientId:guid}/accept` | PatientEdit | ClaimsModule.Id | HealthIdentityService.AcceptAsync |
| POST `/api/identity/practices/import` | LettersTemplates | ClaimsModule.Id | HealthIdentityService.ImportPracticesAsync |
| GET `/api/identity/settings` | ClaimsAdmin | ClaimsModule.Id | HealthIdentityService.SettingsAsync |
| PUT `/api/identity/settings` | ClaimsAdmin | ClaimsModule.Id | HealthIdentityService.SaveSettingsAsync |
| POST `/api/imaging/studies/{id:guid}/export` | ImagingSee | ImagingModule.Id | ImagingService.ExportFilesAsync, SecureExportService.ExportAsync |
| POST `/api/imports/labs` | LabsMatch | LabsModule.Id | FileImportService.ImportAsync |
| POST `/api/imports/monitors` | DevicesUse | DevicesModule.Id | FileImportService.ImportAsync |
| POST `/api/imports/safersleep` | DevicesUse | DevicesModule.Id | FileImportService.ImportAsync |
| GET `/api/journey/day` | TheatreView |  | JourneyService.DayAsync |
| GET `/api/journey/patients/{id:guid}` | PatientView |  | JourneyService.ForPatientAsync |
| GET `/api/journey/today` | PatientView |  | JourneyService.TodayAsync |
| POST `/api/lis/orders/{id:guid}/amend` | LisAuthorise | LisModule.Id | LisService.AmendAsync, LisLabsLink.AfterAuthorisedAsync |
| POST `/api/lis/orders/{id:guid}/authorise` | LisAuthorise | LisModule.Id | LisService.AuthoriseAsync, LisLabsLink.AfterAuthorisedAsync |
| GET `/api/me` | signed in |  | BrightPAS.Core.Setup.SettingsService.GetAsync, UiPreferencesService.ForAsync, BrightPAS.Web.Licensing.ModuleSetupService.SetUpModulesAsync |
| PUT `/api/me/preferences` | signed in |  | UiPreferencesService.SaveOwnAsync |
| POST `/api/medcerts/certificates/{id:guid}/pdf` | McAny | MedCertsModule.Id | MedCertService.GetAsync, BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync, SecureExportService.ExportPdfAsync |
| POST `/api/medicines/reactions/{id:guid}/pdf` | MedicinesReactions | MedicinesModule.Id | SecureExportService.ExportPdfAsync |
| POST `/api/messaging/interfaces/{id:guid}/import` | IntegrationManage | MessagingModule.Id | MessagingService.InterfaceAsync, FileImportService.ImportToInterfaceAsync |
| POST `/api/openehr/compositions/{id:guid}/download` | EhrCompose | OpenEhrModule.Id | OpenEhrService.CompositionAsync, SecureExportService.ExportAsync |
| POST `/api/orders/place` | OrdOrder | OrdersModule.Id | OrderService.PlaceAsync, OrdersLink.SendAsync, OrderService.ForPatientAsync |
| POST `/api/outpatients/appointments/{id:guid}/complete` | OpdClinical | OutpatientsModule.Id | OutpatientService.CompleteAsync, ClinicBedsLink.AfterOutcomeAsync |
| GET `/api/patients/print-location` | PatientView |  | PrintLocationService.CurrentAsync, PrintLocationService.ListAsync |
| GET `/api/patients/printers` | PatientView |  | PrintLocationService.CurrentAsync, LabelService.PrintersAsync |
| POST `/api/patients/{id:guid}/transfer-pack/export` | PatientView |  | SecureExportService.ExportPdfAsync, SecureExportService.ExportAsync |
| POST `/api/pophealth/outreach/{id:guid}/download` | PopOutreach | PopulationHealthModule.Id | PopulationHealthService.ListAsync, SecureExportService.ExportAsync |
| POST `/api/privacy/requests/` | AuditView |  | PrivacyRequestService.AddAsync |
| PUT `/api/privacy/requests/{id:guid}` | AuditView |  | PrivacyRequestService.UpdateAsync |
| POST `/api/privacy/requests/{id:guid}/copy` | AuditView |  | PrivacyRequestService.AccessLogAsync, SecureExportService.ExportAsync |
| POST `/api/publichealth/notifications/electronic` | notify | PublicHealthModule.Id | ElectronicReportingService.SendAsync, SecureExportService.ExportAsync |
| POST `/api/publichealth/notifications/file` | notify | PublicHealthModule.Id | PublicHealthService.NotificationFileAsync, SecureExportService.ExportAsync |
| POST `/api/publichealth/register/file` | PhManage | PublicHealthModule.Id | ImmunisationService.RegisterFileAsync, SecureExportService.ExportAsync |
| POST `/api/quality/pack` | QualityAny | QualityModule.Id | IndicatorService.ListAsync, IndicatorService.SeriesAsync, SecureExportService.ExportPdfAsync |
| POST `/api/radiology/orders/{id:guid}/book` | book | RadiologyModule.Id | RadiologyService.BookAsync, RisPacsLink.AfterBookedAsync |
| POST `/api/records/downtime/pack` | down | RecordsModule.Id | SecureExportService.ExportAsync |
| POST `/api/records/retention/register` | keep | RecordsModule.Id | SecureExportService.ExportAsync, RetentionService.RegisterCsvAsync |
| POST `/api/registries/batches/{batch}/download` | RegSend | RegistriesModule.Id | RegistryService.ListAsync, RegistryService.BatchFileAsync, SecureExportService.ExportAsync |
| POST `/api/rehab/outcomes/download` | RehManage | RehabModule.Id | RehabService.OutcomesAsync, SecureExportService.ExportAsync |
| POST `/api/reports/export` | any | ReportsModule.Id | ReportService.LogAsync, SecureExportService.ExportAsync |
| POST `/api/research/extracts/{id:guid}/download` | ResearchBuild | ResearchModule.LicenceId | ExtractService.ReleaseAsync, SecureExportService.ExportAsync |
| POST `/api/research/extracts/{id:guid}/key` | ResearchApprove | ResearchModule.LicenceId | ExtractService.StudyKeyAsync, SecureExportService.ExportAsync |
| POST `/api/researchdata/odm` | RdatExport | ResearchDataModule.Id | ResearchDataService.OdmAsync, SecureExportService.ExportAsync |
| POST `/api/researchdata/omop` | RdatManage | ResearchDataModule.Id | ResearchDataService.OmopAsync, SecureExportService.ExportAsync |
| POST `/api/researchdata/redcap` | RdatExport | ResearchDataModule.Id | ResearchDataService.RedcapAsync, SecureExportService.ExportAsync |
| GET `/api/resilience/drills` | ResilienceAny |  | ResilienceService.TargetsAsync, ResilienceService.DrillsAsync, ResilienceService.ReplicasAsync |
| POST `/api/resilience/drills` | ResilienceRecoverAny |  | ResilienceService.RecordDrillAsync |
| PUT `/api/resilience/drills/every` | ResilienceManage |  | ResilienceService.SetDrillEveryAsync |
| GET `/api/resilience/monitoring` | ResilienceAny |  | MetricsService.TokenSetAsync, MetricsService.CollectAsync, MetricsService.RulesAsync |
| POST `/api/resilience/monitoring/check` | ResilienceManage |  | MetricsService.EvaluateAsync, MetricsService.RulesAsync |
| POST `/api/resilience/monitoring/rules` | ResilienceManage |  | MetricsService.SaveRuleAsync |
| POST `/api/resilience/monitoring/rules-file` | ResilienceAny |  | SecureExportService.ExportAsync, MetricsService.RulesAsync |
| POST `/api/resilience/monitoring/rules/suggested` | ResilienceManage |  | MetricsService.LoadSuggestedRulesAsync |
| POST `/api/resilience/monitoring/token` | ResilienceManage |  | MetricsService.NewTokenAsync |
| GET `/api/resilience/recoveries` | ResilienceAny |  | ResilienceService.IncidentsAsync |
| POST `/api/resilience/recoveries` | ResilienceRecoverAny |  | ResilienceService.StartAsync |
| POST `/api/resilience/recoveries/end` | ResilienceRecoverAny |  | ResilienceService.EndAsync |
| PUT `/api/resilience/recoveries/mode` | ResilienceRecoverAny |  | ResilienceService.SetRecoveryModeAsync |
| POST `/api/resilience/recoveries/note` | ResilienceRecoverAny |  | ResilienceService.NoteAsync |
| GET `/api/resilience/recoveries/{id:guid}` | ResilienceAny |  | ResilienceService.EventsAsync, ResilienceService.ReportAsync |
| POST `/api/resilience/runbook` | ResilienceAny |  | SecureExportService.ExportAsync, ResilienceService.RunbookPdfAsync |
| GET `/api/resilience/state` | signed in |  | ResilienceService.CurrentAsync, ResilienceService.RecoveryModeAsync, BrightPAS.Core.Setup.SettingsService.GetAsync |
| GET `/api/resilience/systems` | ResilienceAny |  | ResilienceService.SystemsAsync, ResilienceService.RecoveryModeAsync, ResilienceService.CurrentAsync |
| POST `/api/resilience/systems` | ResilienceManage |  | ResilienceService.SaveSystemAsync |
| PUT `/api/resilience/systems/order` | ResilienceManage |  | ResilienceService.SetOrderAsync |
| POST `/api/resilience/systems/suggested` | ResilienceManage |  | ResilienceService.LoadSuggestedAsync |
| PUT `/api/resilience/systems/{id:guid}/status` | ResilienceRecoverAny |  | ResilienceService.SetStatusAsync |
| POST `/api/returns/{id:guid}/download` | RetPrepare | ReturnsModule.Id | ReturnsService.GetAsync, SecureExportService.ExportAsync |
| POST `/api/revenue/batches/{id:guid}/download` | RcmClaim | RevenueModule.Id | RevenueService.BatchFileAsync, SecureExportService.ExportAsync |
| POST `/api/safeguarding/restraints/download` | SgManage | SafeguardingModule.Id | RestraintService.ListAsync, SecureExportService.ExportAsync |
| POST `/api/services/diets/meallist` | SvcAny | ServicesModule.Id | SecureExportService.ExportAsync, DietService.MealListCsvAsync |
| GET `/api/services/jobs` | SvcAny | ServicesModule.Id | BedCleaningLink.SyncAsync, JobService.ListAsync |
| POST `/api/services/jobs/{id:guid}/done` | work | ServicesModule.Id | JobService.DoneAsync, BedCleaningLink.AfterDoneAsync |
| POST `/api/services/requisitions/picklist` | work | ServicesModule.Id | SecureExportService.ExportAsync, SupplyService.PickListCsvAsync |
| POST `/api/studyvisits/split/download` | StvManage | StudyVisitsModule.Id | StudyVisitService.SplitAsync, SecureExportService.ExportAsync |
| GET `/api/theatre/bookings/{id:guid}` | TheatreView | TheatreModule.Id | TheatreService.BookingWithSessionAsync, HospitalService.AllowedLocationsAsync |
| GET `/api/theatre/sessions` | TheatreView | TheatreModule.Id | TheatreService.SessionsAsync, HospitalService.AllowedLocationsAsync |
| POST `/api/theatreutil/download` | TuAny | TheatreUtilModule.Id | TheatreUtilService.SummaryAsync, SecureExportService.ExportAsync |
| POST `/api/training/certificates/{id:guid}/pdf` | LmsLearn | TrainingModule.Id | TrainingSuiteService.AttemptAsync, BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync, SecureExportService.ExportPdfAsync |
| POST `/api/trialsafety/{id:guid}/cioms` | TsafReport | TrialSafetyModule.Id | SecureExportService.ExportPdfAsync |
| POST `/api/visitors/trace` | VisManage | VisitorsModule.Id | VisitorService.TraceAsync, SecureExportService.ExportAsync |
| POST `/api/wardaudits/export/handhygiene` | WaManage | WardAuditsModule.Id | WardAuditService.HandHygieneCsvAsync, SecureExportService.ExportAsync |
| GET `/fhir/r4/.well-known/smart-configuration` | public |  | FhirServer.EnabledAsync |
| POST `/fhir/r4/auth/token` | public |  | FhirServer.EnabledAsync, FhirServer.TokenAsync |
| GET `/fhir/r4/metadata` | public |  | FhirServer.EnabledAsync, FhirServer.Capability |
| GET `/fhir/r4/{type}` | public |  | FhirServer.SearchAsync |
| GET `/fhir/r4/{type}/{id}` | public |  | FhirServer.ReadAsync |
| GET `/metrics` | public |  | MetricsService.CheckTokenAsync, MetricsService.CollectAsync |
| GET `/scim/v2/Groups` | public |  | ScimService.ListGroupsAsync |
| GET `/scim/v2/Groups/{id:guid}` | public |  | ScimService.GetGroupAsync |
| PATCH `/scim/v2/Groups/{id:guid}` | public |  | ScimService.PatchGroupAsync |
| GET `/scim/v2/Users` | public |  | ScimService.ListUsersAsync |
| POST `/scim/v2/Users` | public |  | ScimService.CreateUserAsync |
| DELETE `/scim/v2/Users/{id:guid}` | public |  | ScimService.DeleteUserAsync |
| GET `/scim/v2/Users/{id:guid}` | public |  | ScimService.GetUserAsync |
| PATCH `/scim/v2/Users/{id:guid}` | public |  | ScimService.PatchUserAsync |
| PUT `/scim/v2/Users/{id:guid}` | public |  | ScimService.ReplaceUserAsync |
