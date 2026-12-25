# Schema `ph`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## ph.Conditions

A notifiable condition (country list, editable).

Patient information: **No link**. Class `PhCondition` in [PublicHealthModel.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/PublicHealthModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Urgency | nvarchar(16) | No link | Immediate/Within24Hours/Within7Days. Values: Immediate, Within24Hours, Within7Days. |
| Precaution | nvarchar(12) | No link | Standard/Contact/Droplet/Airborne. Values: Standard, Contact, Droplet, Airborne. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

**Rules and history.** **ph.Conditions:** Code (unique), Name, Urgency (Immediate/Within24Hours/Within7Days), Precaution (Standard/Contact/Droplet/Airborne), IsActive.

## ph.Contacts

A patient who shared a ward with an infected patient.

Patient information: **Yes**. Class `IcContact` in [PublicHealthModel.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/PublicHealthModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| InfectionId | uniqueidentifier | No link | Link to ph.Infections. |
| PatientId | uniqueidentifier | No link | Unique per infection. → patients.Patients. |
| Where | nvarchar(150) | No link | Where the contact happened. |
| From | datetimeoffset | No link | Start of the period, or the value before the change. |
| To | datetimeoffset | No link | End of the period, or the value after the change. |
| Status | nvarchar(12) | No link | ToScreen/Screened/Negative/Positive/NotNeeded. Values: ToScreen, Screened, Negative, Positive, NotNeeded. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

- Index: PatientId
- Unique: InfectionId, PatientId

**Rules and history.** **ph.Contacts:** InfectionId, PatientId (unique per infection), Where, From, To, Status (ToScreen/Screened/Negative/Positive/NotNeeded), UpdatedAt/By.

## ph.Immunisations

A vaccine given to a patient.

Patient information: **Yes**. Class `ImmRecord` in [PublicHealthModel.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/PublicHealthModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| VaccineId | uniqueidentifier | No link | Link to ph.Vaccines. |
| Dose | int | No link | Dose as written, with its unit. |
| GivenOn | date | No link | Date it was given. |
| Batch | nvarchar(40) | Yes | Batch number. |
| Expiry | date | Yes | Expiry date. |
| Site | nvarchar(20) | Yes | Left arm, Right arm, Left thigh, Right thigh, Oral, Nasal. |
| GivenHere | bit | No link | True when given here; false when recorded from elsewhere (for history only, not sent to the register). |
| GivenBy | nvarchar(100) | Yes | User who given it. |
| Notes | nvarchar(500) | Yes | Free-text notes. |
| Register | nvarchar(14) | No link | NotSent/Sent/Accepted/Rejected/NotForRegister. Values: NotSent, Sent, Accepted, Rejected, NotForRegister. |
| RegisterReference | nvarchar(60) | Yes | Reference from the national register. |
| RegisterMessage | nvarchar(300) | Yes | Answer from the national register. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: PatientId
- Index: Register
- Index: VaccineId

**Rules and history.** **ph.Immunisations:** PatientId, VaccineId, Dose, GivenOn, Batch, Expiry, Site, GivenHere, GivenBy, Notes, Register (NotSent/Sent/Accepted/Rejected/NotForRegister), RegisterReference, RegisterMessage, SentAt, CreatedAt/By.

## ph.Infections

An organism found in a patient (alert organism or infection).

Patient information: **Yes**. Class `IcInfection` in [PublicHealthModel.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/PublicHealthModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Organism | nvarchar(100) | No link | Organism. |
| Kind | nvarchar(12) | No link | Colonised/Infection. Values: Colonised, Infection. |
| HospitalAcquired | bit | No link | True when it began in hospital. |
| Site | nvarchar(100) | Yes | Where in the body. |
| Ward | nvarchar(100) | Yes | Ward name. |
| DetectedAt | datetimeoffset | No link | When it was detected. |
| Precaution | nvarchar(12) | No link | Kind of isolation; see the values. Values: Standard, Contact, Droplet, Airborne. |
| IsolationFrom | datetimeoffset | Yes | When isolation started. |
| IsolationTo | datetimeoffset | Yes | When isolation ended. |
| AlertId | uniqueidentifier | Yes | The patient alert raised while in isolation (patients.Alerts). |
| ClearedAt | datetimeoffset | Yes | When it was cleared. |
| ClearedReason | nvarchar(300) | Yes | Why the patient was cleared. |
| OutbreakId | uniqueidentifier | Yes | Link to ph.Outbreaks. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: OutbreakId
- Index: PatientId

**Rules and history.** **ph.Infections:** PatientId, Organism, Kind (Colonised/Infection), HospitalAcquired, Site, Ward, DetectedAt, Precaution, IsolationFrom/To, AlertId (patients.Alerts), ClearedAt/Reason, OutbreakId, CreatedAt/By.

## ph.Notifications

A notification of a notifiable disease to the health authority (in NZ the Medical Officer of Health).

Patient information: **Yes**. Class `PhNotification` in [PublicHealthModel.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/PublicHealthModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Number | nvarchar(20) | No link | PH-nnnnnn. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| ConditionId | uniqueidentifier | No link | Link to ph.Conditions. |
| Certainty | nvarchar(12) | No link | Suspected, Probable or Confirmed. |
| OnsetDate | date | Yes | Date the illness began. |
| DiagnosedAt | datetimeoffset | No link | When it was diagnosed. |
| DueBy | datetimeoffset | No link | When it must be reported by. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| Status | nvarchar(14) | No link | Draft/Sent/Acknowledged/Withdrawn. Values: Draft, Sent, Acknowledged, Withdrawn. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |
| SentAt | datetimeoffset | Yes | When it was sent. |
| SentBy | nvarchar(100) | Yes | User who sent it. |
| SentHow | nvarchar(20) | Yes | How it was sent: File, Phone, Email, Online form. |
| AuthorityReference | nvarchar(60) | Yes | Reference from the public health service. |
| AcknowledgedAt | datetimeoffset | Yes | When it was acknowledged. |
| WithdrawnReason | nvarchar(300) | Yes | Why it was withdrawn. |
| Source | nvarchar(12) | No link | 0.77.0: where the notification came from: Clinician (typed in) or Lab (found in a lab result). |
| SourceRef | nvarchar(120) | Yes | 0.77.0: the lab result it came from (lab number / accession and test), so the same result is never notified twice. |

- Index: ConditionId
- Index: PatientId
- Index: SourceRef
- Index: Status
- Unique: Number

**Rules and history.** **ph.Notifications:** Number (PH-nnnnnn), PatientId, ConditionId, Certainty, OnsetDate, DiagnosedAt, DueBy, Notes, Status (Draft/Sent/Acknowledged/Withdrawn), CreatedAt/By, SentAt/By, SentHow, AuthorityReference, AcknowledgedAt, WithdrawnReason.

## ph.Outbreaks

An outbreak of infection.

Patient information: **No link**. Class `IcOutbreak` in [PublicHealthModel.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/PublicHealthModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Organism | nvarchar(100) | No link | Organism. |
| Wards | nvarchar(300) | Yes | Wards involved. |
| DeclaredAt | datetimeoffset | No link | When it was declared. |
| DeclaredBy | nvarchar(100) | No link | User who declared it. |
| Actions | nvarchar(2000) | Yes | Actions taken. |
| ClosedAt | datetimeoffset | Yes | When it was closed. |
| ClosedBy | nvarchar(100) | Yes | User who closed it. |

**Rules and history.** **ph.Outbreaks:** Name, Organism, Wards, Actions, DeclaredAt/By, ClosedAt/By.

## ph.Settings

Settings and next number for public health reporting (one row).

Patient information: **No link**. Class `PhSettings` in [PublicHealthModel.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/PublicHealthModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| Authority | nvarchar(200) | Yes | Who receives notifications (e.g. "Medical Officer of Health, Nelson Marlborough"). |
| AuthorityPhone | nvarchar(40) | Yes | Phone number of the public health service. |
| AuthorityEmail | nvarchar(200) | Yes | Email address of the public health service. |
| Register | nvarchar(20) | No link | National immunisation register name (NIR, AIR, NIMS…). |
| IsolationAlerts | bit | No link | Raise a patient alert when isolation starts (on by default). |
| AutoFromLabs | bit | No link | 0.77.0: look through new lab results every hour and draft a notification for any notifiable organism found (off by default). |
| ElectronicFormat | nvarchar(10) | No link | 0.77.0: electronic report format: HL7v2 (ORU^R01 lab report) or FHIR (R4 bundle). |
| LabsScannedAt | datetimeoffset | Yes | 0.77.0: last time lab results were looked through. |
| LastNumber | int | No link | Last number given out. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** **ph.Settings** (one row): Authority, AuthorityPhone, AuthorityEmail, Register (NIR), IsolationAlerts (on), LastNumber, UpdatedAt/By.

## ph.Vaccines

A vaccine in the catalogue.

Patient information: **No link**. Class `ImmVaccine` in [PublicHealthModel.cs](../../src/Modules/BrightPAS.Modules.PublicHealth/PublicHealthModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Unique. |
| Name | nvarchar(150) | No link | Name shown on screen. |
| Protects | nvarchar(200) | No link | Diseases it protects against. |
| Doses | int | No link | Number of doses in the course. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |

- Unique: Code

**Rules and history.** **ph.Vaccines:** Code (unique), Name, Protects, Doses, IsActive.
