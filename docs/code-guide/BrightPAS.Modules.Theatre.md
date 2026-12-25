# BrightPAS.Modules.Theatre

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Theatre bookings module. Theatre lists, procedure bookings and the day's list.

## [Theatre.cs](../../src/Modules/BrightPAS.Modules.Theatre/Theatre.cs)

| Name | Kind | Note |
|---|---|---|
| TheatreModule | class | The Theatre bookings module. Theatre lists, procedure bookings and the day's list. |
| TheatreSession | class | A theatre list: one theatre or procedure room, one date, a time window and the lead clinician. |
| SessionType | enum | Choices for TheatreSession.Type, SessionTemplate.Type, NewSession.Type and others. |
| SessionTemplate | class | A recurring theatre list, e.g. "Dr Hall, Theatre 1, Tuesday 08:00–12:30, every week". Lists are generated from templates for a date range. |
| TheatreBooking | class | A patient's place on a theatre list. |
| BookingCheck | class | A completed pre-booking check for a booking (normalised from the old comma-separated list, 0.10.1). |
| PaymentType | enum | Choices for TheatreBooking.Payment, NewBooking.Payment, BookingDetails.Payment. |
| AppointmentKind | enum | Choices for Appointment.Kind and NewAppointment.Kind. |
| AppointmentStatus | enum | Choices for Appointment.Status. |
| Appointment | class | A clinic appointment that is not a theatre case: consultation, follow-up, phone call or pre-admission visit. |
| Laterality | enum | Choices for TheatreBooking.Laterality and NewBooking.Laterality. |
| AnaestheticType | enum | Choices for TheatreBooking.Anaesthetic and NewBooking.Anaesthetic. |
| BookingStatus | enum | Choices for TheatreBooking.Status. |
| TheatreDbContext | class | Database tables of the Theatre bookings module and how they are stored (keys, lengths, indexes). |
| TheatreDbContextFactory | class | Lets the dotnet ef tool create TheatreDbContext when a migration is made. Not used when BrightPAS runs. |
| NewSession | record | Request body for POST /api/theatre/sessions. |
| TemplateEdit | record | Request body for POST /api/theatre/templates. |
| GenerateResult | record | Returned by TheatreService.GenerateFromTemplatesAsync. |
| NewBooking | record | Request body for POST /api/theatre/bookings. |
| BookingDetails | record | Request body for PUT /api/theatre/bookings/{id:guid}/details. |
| NewAppointment | record | Request body for POST /api/theatre/appointments. |
| AppointmentView | record | Returned by TheatreService.AppointmentsAsync, and passed to ListPrivacy.Apply. |
| BookingResult | record | Returned by TheatreService.BookAsync. |
| BookingView | record | Returned by TheatreService.BookingWithSessionAsync, and passed to ListPrivacy.Apply. |
| SessionView | record | Returned by TheatreService.SessionsAsync, TheatreService.BookingWithSessionAsync and others, and passed to ListPrivacy.FullFor. |
| TheatreService | class | Theatre lists, bookings and appointments: overlaps, order and planned times, status changes and the booking gates of other modules. |

## Tables

- [theatre.Appointments](../data-dictionary/theatre.md#theatreappointments)
- [theatre.BookingChecks](../data-dictionary/theatre.md#theatrebookingchecks)
- [theatre.Bookings](../data-dictionary/theatre.md#theatrebookings)
- [theatre.Sessions](../data-dictionary/theatre.md#theatresessions)
- [theatre.Templates](../data-dictionary/theatre.md#theatretemplates)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/assets/cases` | CssdProcess | AssetsModule.Id | TheatreService.SessionsAsync |
| GET `/api/emr/today` | EmrView | EmrModule.Id | TheatreService.SessionsAsync |
| GET `/api/endoscopy/today` | EndoView | EndoscopyModule.Id | TheatreService.SessionsAsync |
| GET `/api/theatre/appointments` | TheatreView | TheatreModule.Id | TheatreService.AppointmentsAsync |
| POST `/api/theatre/appointments` | TheatreBook | TheatreModule.Id | TheatreService.BookAppointmentAsync |
| POST `/api/theatre/appointments/{id:guid}/status` | TheatreBook | TheatreModule.Id | TheatreService.UpdateAppointmentAsync |
| POST `/api/theatre/bookings` | TheatreBook | TheatreModule.Id | TheatreService.BookAsync |
| GET `/api/theatre/bookings/{id:guid}` | TheatreView | TheatreModule.Id | TheatreService.BookingWithSessionAsync, HospitalService.AllowedLocationsAsync |
| PUT `/api/theatre/bookings/{id:guid}/details` | TheatreBook | TheatreModule.Id | TheatreService.UpdateDetailsAsync |
| POST `/api/theatre/bookings/{id:guid}/status` | TheatreBook | TheatreModule.Id | TheatreService.SetStatusAsync |
| GET `/api/theatre/calendar` | TheatreView | TheatreModule.Id | BrightPAS.Core.Organisation.OrganisationService.CliniciansAsync, TheatreService.SessionsAsync, TheatreService.AppointmentsAsync |
| POST `/api/theatre/lists/pdf` | TheatreView | TheatreModule.Id | TheatreService.SessionsAsync, BrightPAS.Web.Security.SecureExportService.ExportPdfAsync |
| GET `/api/theatre/locations` | TheatreView | TheatreModule.Id | TheatreService.BookableLocationsAsync |
| GET `/api/theatre/myday` | TheatreView | TheatreModule.Id | TheatreService.SessionsAsync, TheatreService.AppointmentsAsync |
| GET `/api/theatre/patients/{patientId:guid}` | TheatreView | TheatreModule.Id | TheatreService.PatientBookingsAsync |
| GET `/api/theatre/sessions` | TheatreView | TheatreModule.Id | TheatreService.SessionsAsync, HospitalService.AllowedLocationsAsync |
| POST `/api/theatre/sessions` | TheatreManage | TheatreModule.Id | TheatreService.CreateSessionAsync |
| POST `/api/theatre/sessions/{id:guid}/cancel` | TheatreManage | TheatreModule.Id | TheatreService.CancelSessionAsync |
| POST `/api/theatre/sessions/{id:guid}/order` | TheatreBook | TheatreModule.Id | TheatreService.ReorderAsync |
| GET `/api/theatre/templates` | TheatreManage | TheatreModule.Id | TheatreService.TemplatesAsync |
| POST `/api/theatre/templates` | TheatreManage | TheatreModule.Id | TheatreService.SaveTemplateAsync |
| POST `/api/theatre/templates/generate` | TheatreManage | TheatreModule.Id | TheatreService.GenerateFromTemplatesAsync |
