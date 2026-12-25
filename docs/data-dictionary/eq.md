# Schema `eq`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## eq.EthnicityReviews

When and how a patient's ethnicity was last confirmed with them (HISO 10001: the person identifies their own ethnicity).

Patient information: **Yes**. Class `EthnicityReview` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| SelfIdentified | bit | No link | True when the patient gave their own ethnicity. |
| Method | nvarchar(200) | No link | How the patient was asked. |
| ReviewedOn | date | No link | Date it was reviewed. |
| By | nvarchar(200) | No link | User who did it. |

- Index: PatientId, ReviewedOn

**Rules and history.** PatientId, SelfIdentified, ReviewedOn, By

## eq.Iwi

An iwi, hapū or marae the patient belongs to, given by the patient.

Patient information: **Yes**. Class `IwiAffiliation` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Iwi | nvarchar(200) | No link | Iwi. |
| Hapu | nvarchar(200) | Yes | Hapū. |
| Marae | nvarchar(200) | Yes | Marae. |
| Order | int | No link | Up to 5. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No link | User who last changed the row. |

- Index: PatientId

**Rules and history.** PatientId, Iwi, Hapu, Marae, Order – up to 5

## eq.Whanau

A whānau contact who supports the patient.

Patient information: **Yes**. Class `WhanauContact` in [EquityModel.cs](../../src/Modules/BrightPAS.Modules.Equity/EquityModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| PatientId | uniqueidentifier | No link | The patient this row is about (patients.Patients). |
| Name | nvarchar(200) | No link | Name shown on screen. |
| Relationship | nvarchar(200) | No link | Relationship to the patient. |
| Role | nvarchar(30) | No link | Role of the person. Values: SupportPerson, DecisionMaker, Kaumatua, Interpreter, Emergency, Other. |
| Phone | nvarchar(200) | Yes | Phone number. |
| Email | nvarchar(200) | Yes | Email address. |
| Iwi | nvarchar(200) | Yes | Iwi of the contact. |
| IsPrimary | bit | No link | One per patient. |
| Notes | nvarchar(1000) | Yes | Free-text notes. |
| IsActive | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(200) | No link | User who last changed the row. |

- Index: PatientId

**Rules and history.** PatientId, Name, Role, Phone, Email, Iwi, IsPrimary – one per patient, Notes, IsActive, UpdatedAt
