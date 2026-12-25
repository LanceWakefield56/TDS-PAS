# BrightPAS.Modules.LabRequests

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Lab requests module. Blood test requests to any laboratory: NZ request forms, barcoded tube labels, the lab's own request sheets, electronic orders, copies of results to GPs, results released to patients, and standing orders with recalls. The Online booking and short-notice list module. Patients and specialists' rooms book free clinic times online; a short-notice list fills cancelled times quickly.

## [LabRequestService.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestService.cs)

| Name | Kind | Note |
|---|---|---|
| LreqSettingsEdit | record | Request body for PUT /api/labrequests/settings. |
| DestinationEdit | record | Request body for POST /api/labrequests/destinations. |
| OrderCheck | record | The HL7 order a request would send, checked against the HISO 10008.2 rules BrightPAS can check (0.90): problems stop the send, warnings do not. |
| SheetEdit | record | Request body for POST /api/labrequests/sheets. |
| SheetRow | record | Returned by LabRequestService.SheetsAsync. |
| RequestInput | record | Request body for POST /api/labrequests/requests. |
| RequestRow | record | Returned by LabRequestService.ListAsync, LabRequestService.GetAsync and others. |
| TubeGroup | record | Returned by LabRequestService.Tubes. |
| StandingInput | record | Request body for POST /api/labrequests/standing. |
| StandingRow | record | Returned by LabRequestService.StandingAsync. |
| CopyRow | record | Returned by LabRequestService.CopiesAsync. |
| ResultFound | record | What the labs inbox knows about a result report that answers one of our requests. |
| LabRequestService | class | Lab requests to outside laboratories (0.80.0, ADR 0097): the NZ request form with a barcode, tube labels grouped by tube, the lab's own request sheets (imported from a list), HL7 v2 ORM^O01 orders written to a drop folder (HealthLink or the lab picks them up), copies of results to GPs, results released to the patient portal, and standing orders that make the next request before it is due. BrightPAS suggests; clinicians decide. |
| LabRequestService.AckFound | record | Returned by LabRequestService.ParseAck. |

## [LabRequestsModel.cs](../../src/Modules/BrightPAS.Modules.LabRequests/LabRequestsModel.cs)

| Name | Kind | Note |
|---|---|---|
| LabRequestsModule | class | The Lab requests module. Blood test requests to any laboratory: NZ request forms, barcoded tube labels, the lab's own request sheets, electronic orders, copies of results to GPs, results released to patients, and standing orders with recalls. |
| SelfBookModule | class | The Online booking and short-notice list module. Patients and specialists' rooms book free clinic times online; a short-notice list fills cancelled times quickly. |
| DestinationKind | enum | Choices for DestinationEdit.Kind and LabDestination.Kind. |
| RequestPriority | enum | Choices for RequestInput.Priority and LabRequest.Priority. |
| RequestFunding | enum | Choices for RequestInput.Funding and LabRequest.Funding. |
| RequestStatus | enum | Choices for LabRequest.Status. |
| CopyStatus | enum | Choices for ResultCopy.Status. |
| LabDestination | class | A laboratory that requests are sent to, and how. |
| AckStatus | enum | What the laboratory said about an electronic order (0.90): accepted (AA/CA), rejected (AR/CR) or an error (AE/CE). |
| RequestSheet | class | A laboratory's own request sheet, imported from a list of tick boxes (section, code, name, tube). |
| SheetItem | record | Returned by LabRequestService.ParseSheet, LabRequestService.Clean and others. |
| CopyTo | record | Returned by LabRequestService.Copies, and passed to LabRequestService.SendCopiesAsync. |
| LabRequest | class | A request for blood or other tests. |
| StandingOrder | class | Standing (repeat) order: a request made again every so many days, with a recall when it is due. |
| ResultCopy | class | A copy of a result to be sent to another clinician. |
| ResultRelease | class | A result a clinician has released for the patient to see in the portal. |
| LreqSettings | class | Settings and next number for laboratory requests (one row). |
| LreqDbContext | class | Database tables of the Lab requests module and how they are stored (keys, lengths, indexes). |
| ShortNoticeKind | enum | Choices for ShortNoticeEntry.Kind and ShortNoticeInput.Kind. |
| ShortNoticeStatus | enum | Choices for ShortNoticeEntry.Status. |
| OfferOutcome | enum | Choices for SlotOffer.Outcome. |
| OnlineClinic | class | A clinic opened for online booking. |
| ShortNoticeEntry | class | A patient who can come at short notice. |
| SlotOffer | class | An offer of a free time to a patient on the short-notice list. |
| OnlineBooking | class | An appointment a patient or rooms booked online. |
| SbkSettings | class | Settings for online booking (one row). |
| SbkDbContext | class | Database tables of the Online booking and short-notice list module and how they are stored (keys, lengths, indexes). |
| LabDb | class | Storage rules shared by this project's tables, so unit tests on SQLite store dates and money like SQL Server. |
| LreqDbContextFactory | class | Lets the dotnet ef tool create LreqDbContext when a migration is made. Not used when BrightPAS runs. |
| SbkDbContextFactory | class | Lets the dotnet ef tool create SbkDbContext when a migration is made. Not used when BrightPAS runs. |

## [SelfBookService.cs](../../src/Modules/BrightPAS.Modules.LabRequests/SelfBookService.cs)

| Name | Kind | Note |
|---|---|---|
| SbkSettingsEdit | record | Request body for PUT /api/selfbook/settings. |
| OnlineClinicEdit | record | Request body for PUT /api/selfbook/clinics. |
| OnlineClinicRow | record | Returned by SelfBookService.OnlineClinicsAsync. |
| FreeSlot | record | Returned by SelfBookService.SlotsAsync. |
| ShortNoticeInput | record | Request body for POST /api/selfbook/shortnotice. |
| ShortNoticeRow | record | Returned by SelfBookService.ShortNoticeAsync, SelfBookService.RowsAsync and others. |
| FreedSlot | record | Returned by SelfBookService.FreedSlotsAsync. |
| SelfBookService | class | Booking (0.80.0, ADR 0097): patients (from the portal) and specialists' rooms book free outpatient clinic times themselves, in clinics the hospital opens for online booking (both off by default); and a short-notice list of patients who can come at short notice, matched to cancelled times. |

## Tables

- [lreq.Copies](../data-dictionary/lreq.md#lreqcopies)
- [lreq.Destinations](../data-dictionary/lreq.md#lreqdestinations)
- [lreq.Releases](../data-dictionary/lreq.md#lreqreleases)
- [lreq.Requests](../data-dictionary/lreq.md#lreqrequests)
- [lreq.Settings](../data-dictionary/lreq.md#lreqsettings)
- [lreq.Sheets](../data-dictionary/lreq.md#lreqsheets)
- [lreq.StandingOrders](../data-dictionary/lreq.md#lreqstandingorders)
- [sbk.Bookings](../data-dictionary/sbk.md#sbkbookings)
- [sbk.Offers](../data-dictionary/sbk.md#sbkoffers)
- [sbk.OnlineClinics](../data-dictionary/sbk.md#sbkonlineclinics)
- [sbk.Settings](../data-dictionary/sbk.md#sbksettings)
- [sbk.ShortNotice](../data-dictionary/sbk.md#sbkshortnotice)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| POST `/api/labrequests/acks/run` | LreqRequest | LabRequestsModule.Id | LabRequestService.ReadAcksAsync |
| GET `/api/labrequests/copies` | LreqRelease | LabRequestsModule.Id | LabRequestService.CopiesAsync |
| POST `/api/labrequests/copies/run` | LreqRelease | LabRequestsModule.Id | LabRequestService.SendCopiesAsync |
| POST `/api/labrequests/copies/{id:guid}/printed` | LreqRelease | LabRequestsModule.Id | LabRequestService.MarkCopyPrintedAsync |
| GET `/api/labrequests/destinations` | LreqAny | LabRequestsModule.Id | LabRequestService.DestinationsAsync |
| POST `/api/labrequests/destinations` | LreqManage | LabRequestsModule.Id | LabRequestService.SaveDestinationAsync |
| GET `/api/labrequests/meta` | LreqAny | LabRequestsModule.Id | LabRequestService.SettingsAsync, LabRequestService.DestinationsAsync, LabRequestService.SheetsAsync |
| GET `/api/labrequests/requests` | LreqAny | LabRequestsModule.Id | LabRequestService.ListAsync |
| POST `/api/labrequests/requests` | LreqRequest | LabRequestsModule.Id | LabRequestService.CreateAsync |
| GET `/api/labrequests/requests/{id:guid}` | LreqAny | LabRequestsModule.Id | LabRequestService.GetAsync |
| POST `/api/labrequests/requests/{id:guid}/cancel` | LreqRequest | LabRequestsModule.Id | LabRequestService.CancelAsync |
| POST `/api/labrequests/requests/{id:guid}/form` | LreqRequest | LabRequestsModule.Id | LabRequestService.GetAsync, LabRequestService.FindAsync, BrightPAS.Core.Organisation.OrganisationService.MainSiteAsync |
| GET `/api/labrequests/requests/{id:guid}/hl7` | LreqRequest | LabRequestsModule.Id | LabRequestService.PreviewOrderAsync |
| POST `/api/labrequests/requests/{id:guid}/labels` | LreqRequest | LabRequestsModule.Id | LabRequestService.FindAsync, LabelService.PrinterAsync |
| POST `/api/labrequests/requests/{id:guid}/send` | LreqRequest | LabRequestsModule.Id | LabRequestService.SendAsync |
| POST `/api/labrequests/results/{reportId:guid}/release` | LreqRelease | LabRequestsModule.Id | LabRequestService.ReleaseAsync |
| POST `/api/labrequests/results/{reportId:guid}/unrelease` | LreqRelease | LabRequestsModule.Id | LabRequestService.UnreleaseAsync |
| GET `/api/labrequests/settings` | LreqAny | LabRequestsModule.Id | LabRequestService.SettingsAsync |
| PUT `/api/labrequests/settings` | LreqManage | LabRequestsModule.Id | LabRequestService.SaveSettingsAsync |
| GET `/api/labrequests/sheets` | LreqAny | LabRequestsModule.Id | LabRequestService.SheetsAsync |
| POST `/api/labrequests/sheets` | LreqManage | LabRequestsModule.Id | LabRequestService.SaveSheetAsync |
| POST `/api/labrequests/sheets/import` | LreqManage | LabRequestsModule.Id | LabRequestService.SaveSheetAsync |
| GET `/api/labrequests/standing` | LreqAny | LabRequestsModule.Id | LabRequestService.StandingAsync |
| POST `/api/labrequests/standing` | LreqRequest | LabRequestsModule.Id | LabRequestService.CreateStandingAsync |
| POST `/api/labrequests/standing/make` | LreqManage | LabRequestsModule.Id | LabRequestService.MakeDueAsync |
| POST `/api/labrequests/standing/{id:guid}/stop` | LreqRequest | LabRequestsModule.Id | LabRequestService.StopStandingAsync |
| GET `/api/selfbook/bookings` | SbkAny | SelfBookModule.Id | SelfBookService.RecentBookingsAsync |
| GET `/api/selfbook/candidates` | SbkAny | SelfBookModule.Id | SelfBookService.CandidatesAsync |
| GET `/api/selfbook/clinics` | SbkAny | SelfBookModule.Id | SelfBookService.OnlineClinicsAsync, OutpatientService.ClinicsAsync |
| PUT `/api/selfbook/clinics` | SbkManage | SelfBookModule.Id | SelfBookService.SaveOnlineClinicAsync |
| DELETE `/api/selfbook/clinics/{clinicId:guid}` | SbkManage | SelfBookModule.Id | SelfBookService.RemoveOnlineClinicAsync |
| GET `/api/selfbook/freed` | SbkAny | SelfBookModule.Id | SelfBookService.FreedSlotsAsync |
| POST `/api/selfbook/offers/{id:guid}/answer` | SbkBook | SelfBookModule.Id | SelfBookService.AnswerAsync |
| POST `/api/selfbook/rooms/book` | SbkRooms | SelfBookModule.Id | SelfBookService.BookAsync |
| GET `/api/selfbook/rooms/slots` | SbkRooms | SelfBookModule.Id | SelfBookService.SlotsAsync |
| GET `/api/selfbook/settings` | SbkAll | SelfBookModule.Id | SelfBookService.SettingsAsync |
| PUT `/api/selfbook/settings` | SbkManage | SelfBookModule.Id | SelfBookService.SaveSettingsAsync |
| GET `/api/selfbook/shortnotice` | SbkAny | SelfBookModule.Id | SelfBookService.ShortNoticeAsync |
| POST `/api/selfbook/shortnotice` | SbkBook | SelfBookModule.Id | SelfBookService.AddShortNoticeAsync |
| POST `/api/selfbook/shortnotice/{id:guid}/offer` | SbkBook | SelfBookModule.Id | SelfBookService.OfferAsync |
| GET `/api/selfbook/shortnotice/{id:guid}/offers` | SbkAny | SelfBookModule.Id | SelfBookService.OffersAsync |
| POST `/api/selfbook/shortnotice/{id:guid}/remove` | SbkBook | SelfBookModule.Id | SelfBookService.RemoveShortNoticeAsync |
