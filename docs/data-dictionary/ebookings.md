# Schema `ebookings`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## ebookings.Files

A file sent with the request (referral letter, signed consent, results). Encrypted at rest like patient documents; filed in the patient record on acceptance.

Patient information: **Yes**. Class `BookingRequestFile` in [EBookingsModel.cs](../../src/Modules/BrightPAS.Modules.EBookings/EBookingsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RequestId | uniqueidentifier | No link | Link to ebookings.Requests. |
| Category | nvarchar(20) | No link | Group it is listed under. Values: Referral, Consent, Clinical, Correspondence, Identity, Insurance, Results, Imaging, Other. |
| FileName | nvarchar(150) | No link | Name of the file as it was given. |
| ContentType | nvarchar(50) | No link | File type, for example application/pdf. |
| SizeBytes | bigint | No link | Size in bytes. |
| Content | varbinary(max) | No link | The file, encrypted. |
| AddedAt | datetimeoffset | No link | When it was added. |
| AddedBy | nvarchar(100) | No link | User who added it. |
| PatientDocumentId | uniqueidentifier | Yes | Patient document (patients.Documents) once filed. |

- Index: PatientDocumentId
- Index: RequestId

**Rules and history.** Letters, consent and results sent with a request, encrypted at rest; filed in the patient record on acceptance. Id, RequestId → Requests, Category, FileName, ContentType, SizeBytes, Content, PatientDocumentId → patients.Documents

## ebookings.Messages

A question or answer between the booking office and the rooms.

Patient information: **Yes**. Class `BookingRequestMessage` in [EBookingsModel.cs](../../src/Modules/BrightPAS.Modules.EBookings/EBookingsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| RequestId | uniqueidentifier | No link | Link to ebookings.Requests. |
| FromTds | bit | No link | True when the hospital wrote it, false for the rooms. |
| Author | nvarchar(100) | No link | Name of the writer. |
| Text | nvarchar(2000) | No link | The wording. |
| At | datetimeoffset | No link | When it happened. |

- Index: RequestId, At

**Rules and history.** Questions and answers between the booking office and the rooms. Id, RequestId → Requests, FromTds, Author, Text, At

## ebookings.Requests

A booking request from a specialist's rooms. Patient details are kept as sent until the booking office matches or registers the patient.

Patient information: **Yes**. Class `BookingRequest` in [EBookingsModel.cs](../../src/Modules/BrightPAS.Modules.EBookings/EBookingsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | Unique. |
| Status | nvarchar(20) | No link | Where the record is in its life; see the values. Values: Submitted, Query, Accepted, Declined, Withdrawn. |
| Source | nvarchar(20) | No link | Portal/File/Hl7. Values: Portal, File, Hl7. |
| ExternalRef | nvarchar(60) | Yes | The rooms' own reference (file imports use it to skip a request already received). |
| SpecialistId | uniqueidentifier | No link | Specialist (core.Clinicians) the patient is booked with. |
| RoomsName | nvarchar(150) | Yes | Name of the specialist's rooms. |
| ContactName | nvarchar(150) | No link | Person to contact at the rooms. |
| ContactPhone | nvarchar(30) | Yes | Phone number of the rooms. |
| ContactEmail | nvarchar(200) | Yes | Email address of the rooms. |
| Nhi | nvarchar(7) | Yes | Patient's NHI number as sent. |
| FamilyName | nvarchar(100) | No link | Family name. |
| GivenNames | nvarchar(100) | No link | Given names. |
| DateOfBirth | date | No link | Date of birth. |
| Sex | nvarchar(20) | No link | Patient's sex as sent. Values: Unknown, Female, Male, Indeterminate. |
| MobilePhone | nvarchar(30) | Yes | Patient's mobile number. |
| Email | nvarchar(200) | Yes | Email address. |
| AddressLine1 | nvarchar(150) | Yes | First line of the address. |
| Suburb | nvarchar(100) | Yes | Suburb. |
| City | nvarchar(100) | Yes | City or town. |
| Postcode | nvarchar(10) | Yes | Postcode. |
| InterpreterLanguage | nvarchar(60) | Yes | Language, when an interpreter is needed. |
| PatientId | uniqueidentifier | Yes | Patient (patients.Patients) once matched or registered by the booking office. |
| Service | nvarchar(20) | No link | Surgical or endoscopy. Values: Surgical, Endoscopy. |
| ProcedureItemId | uniqueidentifier | Yes | Procedure list item (core.Procedures), when picked. |
| Procedure | nvarchar(300) | No link | Procedure name. |
| Laterality | nvarchar(20) | No link | Side of the body. Values: NotApplicable, Left, Right, Bilateral. |
| Anaesthetic | nvarchar(20) | No link | Kind of anaesthetic planned. Values: General, Sedation, Regional, Local, None. |
| DurationMinutes | int | No link | Expected length in minutes. |
| Priority | nvarchar(20) | No link | How urgent it is. Values: Urgent, SemiUrgent, Routine. |
| Funder | nvarchar(20) | No link | Who pays; see the values. Values: SelfPay, Insurer, Acc, HealthNz, Other. |
| FunderReference | nvarchar(60) | Yes | Insurer approval number, ACC claim number or Health NZ referral id. |
| InsurerName | nvarchar(100) | Yes | Name of the insurer. |
| EarliestDate | date | Yes | Earliest date that suits. |
| LatestDate | date | Yes | Latest date that suits. |
| Availability | nvarchar(500) | Yes | When the patient is free. |
| ClinicalNotes | nvarchar(2000) | Yes | Clinical information for the person doing the work. |
| WeightKg | decimal(5,1) | Yes | Weight in kg. |
| HeightCm | decimal(5,1) | Yes | Height in cm. |
| Asa | int | Yes | ASA physical status class. |
| Diabetic | bit | No link | True when the patient has diabetes. |
| SleepApnoea | bit | No link | True when the patient has sleep apnoea. |
| Anticoagulated | bit | No link | True when the patient takes a blood thinner. |
| AnticoagulantDetails | nvarchar(300) | Yes | Which blood thinner and the plan. |
| Allergies | nvarchar(500) | Yes | Allergies as sent. |
| Comorbidities | nvarchar(1000) | Yes | Other health conditions. |
| ResponsibleAdultArranged | bit | No link | True when an adult will take the patient home. |
| ConsentSigned | bit | No link | True when the rooms hold a signed consent. |
| ConsentSignedOn | date | Yes | Date the consent was signed. |
| SubmittedAt | datetimeoffset | No link | When it was submitted. |
| SubmittedBy | nvarchar(100) | No link | User who submitted it. |
| StatusAt | datetimeoffset | No link | When the status last changed. |
| DecidedBy | nvarchar(100) | Yes | User who decided it. |
| DeclineReason | nvarchar(500) | Yes | Why it was declined. |
| ReferralId | uniqueidentifier | Yes | Referral (referrals.Referrals) and waitlist entry (referrals.Waitlist) created on acceptance. |
| WaitlistEntryId | uniqueidentifier | Yes | Link to referrals.Waitlist. |

- Index: ExternalRef
- Index: Nhi
- Index: PatientId
- Index: ProcedureItemId
- Index: ReferralId
- Index: SpecialistId
- Index: Status, SubmittedAt
- Index: WaitlistEntryId
- Unique: Number

**Rules and history.** Booking requests from the rooms: patient as sent, specialist, procedure, funding, dates, pre-op details, status, decision. Id, Number (unique), Status, Source (Portal/File/Hl7), ExternalRef, SpecialistId → core.Clinicians, PatientId → patients.Patients (once matched), ProcedureItemId → core.Procedures, ReferralId → referrals.Referrals, WaitlistEntryId → referrals.Waitlist

## ebookings.Settings

Settings for bookings from specialists' rooms (one row).

Patient information: **No link**. Class `EBookingSettings` in [EBookingsModel.cs](../../src/Modules/BrightPAS.Modules.EBookings/EBookingsModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| NextNumber | int | No link | The next reference number to hand out. |
| WatchFolder | nvarchar(300) | Yes | Folder (share or USB) where practice systems drop booking files (JSON or HL7); imported files move to an "imported" subfolder. |
| EmailRooms | bit | No link | Email the rooms contact when the booking office asks a question, accepts or declines (no patient details in the email; needs Reminders email set up). |
| MaxFileMegabytes | int | No link | Largest file accepted, in MB. |
| Instructions | nvarchar(1000) | Yes | Text shown to the rooms. |
| LastCheckedAt | datetimeoffset | Yes | When the import folder was last checked. |
| LastProblem | nvarchar(500) | Yes | Last problem with the import folder. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** Next number, watched folder, email the rooms, largest file, instructions for the rooms, last folder check. Id = 1
