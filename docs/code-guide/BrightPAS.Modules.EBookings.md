# BrightPAS.Modules.EBookings

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Bookings from specialists' rooms (0.28.0, ADR 0041). The specialist or their practice assistant sends a booking request through the specialist portal (patient, procedure, funding, preferred dates, pre-operative details, referral letter and signed consent). Practices whose own system can export a booking send it as a file instead – BrightPAS JSON or HL7 v2 REF^I12 – by upload or into a watched folder. The TDS booking office checks the request, matches or registers the patient, asks questions, and accepts it onto the waitlist (a referral and waitlist entry are created, files are filed in the patient record) or declines it. The rooms see the status and booked date.

## [EBookingImporter.cs](../../src/Modules/BrightPAS.Modules.EBookings/EBookingImporter.cs)

| Name | Kind | Note |
|---|---|---|
| ImportOutcome | record | Returned by EBookingImporter.ImportAsync. |
| EBookingImporter | class | The file fallback for practice systems: BrightPAS booking JSON (one booking, an array, or {"bookings":[…]}) or HL7 v2 REF^I12 referral messages (one or more in a file). The specialist is found by HPI CPN or by name on TDS's clinician register. |
| EBookingImporter.JsonBooking | class | One booking in a BrightPAS booking file. |
| EBookingImporter.JsonPatient | class | The patient part of a booking request file. |
| EBookingImporter.JsonFile | class | One attached file in a booking request file. |
| EBookingImporter.JsonEnvelope | class | The whole booking request file as the rooms send it. |

## [EBookingService.cs](../../src/Modules/BrightPAS.Modules.EBookings/EBookingService.cs)

| Name | Kind | Note |
|---|---|---|
| EBookingFileInput | record | Request body for POST /api/ebookings/rooms/{id:guid}/files and POST /api/ebookings/{id:guid}/files. |
| EBookingInput | record | A booking request as sent by the rooms (portal form, JSON file or HL7 message). |
| EBookingResult | record | Returned by EBookingService.SubmitAsync, and passed to EBookingsEndpoints.SubmitResult. |
| EBookingAccept | record | What the booking office decides when accepting: these may differ from what the rooms asked for. |
| EBookingRow | record | Returned by EBookingService.ListAsync. |
| EBookingMatch | record | Returned by EBookingService.MatchesAsync, and passed to EBookingsEndpoints.View. |
| IEBookingNotifier | interface | Told when the booking office asks, accepts or declines – the web host emails the rooms contact (no patient details). |
| EBookingService | class | Booking requests from specialists' rooms: submit, review, ask, match the patient, accept onto the waitlist or decline. All audited. |

## [EBookingsModel.cs](../../src/Modules/BrightPAS.Modules.EBookings/EBookingsModel.cs)

| Name | Kind | Note |
|---|---|---|
| EBookingsModule | class | Bookings from specialists' rooms (0.28.0, ADR 0041). The specialist or their practice assistant sends a booking request through the specialist portal (patient, procedure, funding, preferred dates, pre-operative details, referral letter and signed consent). Practices whose own system can export a booking send it as a file instead – BrightPAS JSON or HL7 v2 REF^I12 – by upload or into a watched folder. The TDS booking office checks the request, matches or registers the patient, asks questions, and accepts it onto the waitlist (a referral and waitlist entry are created, files are filed in the patient record) or declines it. The rooms see the status and booked date. |
| EBookingStatus | enum | Submitted: waiting for the booking office. Query: TDS asked the rooms a question. Accepted: on the waitlist. Declined / Withdrawn: closed. |
| EBookingSource | enum | Choices for BookingRequest.Source. |
| BookingRequest | class | A booking request from a specialist's rooms. Patient details are kept as sent until the booking office matches or registers the patient. |
| BookingRequestFile | class | A file sent with the request (referral letter, signed consent, results). Encrypted at rest like patient documents; filed in the patient record on acceptance. |
| BookingRequestMessage | class | A question or answer between the booking office and the rooms. |
| EBookingSettings | class | Settings for bookings from specialists' rooms (one row). |
| EBookingsDbContext | class | Database tables of the Bookings from specialists' rooms module and how they are stored (keys, lengths, indexes). |
| EBookingsDbContextFactory | class | Lets the dotnet ef tool create EBookingsDbContext when a migration is made. Not used when BrightPAS runs. |

## Tables

- [ebookings.Files](../data-dictionary/ebookings.md#ebookingsfiles)
- [ebookings.Messages](../data-dictionary/ebookings.md#ebookingsmessages)
- [ebookings.Requests](../data-dictionary/ebookings.md#ebookingsrequests)
- [ebookings.Settings](../data-dictionary/ebookings.md#ebookingssettings)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/ebookings` | EBookingsManage | EBookingsModule.Id | EBookingService.ListAsync |
| POST `/api/ebookings` | EBookingsManage | EBookingsModule.Id | EBookingService.SubmitAsync |
| GET `/api/ebookings/count` | EBookingsManage | EBookingsModule.Id | EBookingService.WaitingCountAsync |
| POST `/api/ebookings/import` | EBookingsManage | EBookingsModule.Id | EBookingImporter.ImportAsync |
| GET `/api/ebookings/options` | EBookingsManage | EBookingsModule.Id | EBookingService.SettingsAsync |
| GET `/api/ebookings/rooms` | EBookingsSend | EBookingsModule.Id | EBookingService.ListAsync |
| POST `/api/ebookings/rooms` | EBookingsSend | EBookingsModule.Id | EBookingService.SubmitAsync |
| GET `/api/ebookings/rooms/options` | EBookingsSend | EBookingsModule.Id | EBookingService.SettingsAsync |
| POST `/api/ebookings/rooms/{id:guid}/files` | EBookingsSend | EBookingsModule.Id | EBookingService.AddFileAsync |
| GET `/api/ebookings/rooms/{id:guid}/files/{fileId:guid}` | EBookingsSend | EBookingsModule.Id | EBookingService.OpenFileAsync |
| POST `/api/ebookings/rooms/{id:guid}/messages` | EBookingsSend | EBookingsModule.Id | EBookingService.AddMessageAsync |
| POST `/api/ebookings/rooms/{id:guid}/withdraw` | EBookingsSend | EBookingsModule.Id | EBookingService.WithdrawAsync |
| GET `/api/ebookings/settings` | EBookingsManage | EBookingsModule.Id | EBookingService.SettingsAsync |
| PUT `/api/ebookings/settings` | EBookingsManage | EBookingsModule.Id | EBookingService.UpdateSettingsAsync |
| POST `/api/ebookings/{id:guid}/accept` | EBookingsManage | EBookingsModule.Id | EBookingService.AcceptAsync |
| POST `/api/ebookings/{id:guid}/decline` | EBookingsManage | EBookingsModule.Id | EBookingService.DeclineAsync |
| POST `/api/ebookings/{id:guid}/files` | EBookingsManage | EBookingsModule.Id | EBookingService.AddFileAsync |
| GET `/api/ebookings/{id:guid}/files/{fileId:guid}` | EBookingsManage | EBookingsModule.Id | EBookingService.OpenFileAsync |
| POST `/api/ebookings/{id:guid}/match` | EBookingsManage | EBookingsModule.Id | EBookingService.MatchPatientAsync |
| POST `/api/ebookings/{id:guid}/messages` | EBookingsManage | EBookingsModule.Id | EBookingService.AddMessageAsync |
| POST `/api/ebookings/{id:guid}/register` | EBookingsManage | EBookingsModule.Id | EBookingService.RegisterPatientAsync |
