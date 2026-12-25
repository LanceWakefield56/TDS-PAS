# Schema `prx`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## prx.Grants

Permission for another person to use a patient's portal.

Patient information: **Yes**. Class `ProxyGrant` in [EngagementModel.cs](../../src/Modules/BrightPAS.Modules.Engagement/EngagementModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| PatientId | uniqueidentifier | No | The patient this row is about (patients.Patients). |
| Name | nvarchar(150) | No | Name shown on screen. |
| Relationship | nvarchar(60) | No | Relationship to the patient. |
| Mobile | nvarchar(30) | Yes | Mobile phone number. |
| Email | nvarchar(200) | Yes | Email address. |
| Authority | nvarchar(25) | No | Legal reason; see the values. Values: PatientConsent, Parent, EnduringPowerOfAttorney, WelfareGuardian, Other. |
| Evidence | nvarchar(500) | No | What was seen: signed consent form, EPA document, court order… |
| Scopes | nvarchar(200) | No | Appointments. |
| ExpiresOn | date | No | At most 12 months. |
| Status | nvarchar(10) | No | Where the record is in its life; see the values. Values: Active, Revoked. |
| TokenHash | nvarchar(64) | No | SHA-256 of the secret link; the link itself is never stored. |
| FailedAttempts | int | No | Wrong tries since the last success. |
| LockedUntil | datetimeoffset | Yes | Locked until this time after too many wrong tries. |
| LastUsedAt | datetimeoffset | Yes | When it was last used. |
| Uses | int | No | How many times it was used. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |
| RevokedAt | datetimeoffset | Yes | When it was revoked. |
| RevokedBy | nvarchar(100) | Yes | User who revoked it. |
| RevokeReason | nvarchar(300) | Yes | Why it was ended. |

- Index: PatientId
- Unique: TokenHash

**Rules and history.** PatientId, Name, Relationship, Mobile, Email, Authority PatientConsent/Parent/EnduringPowerOfAttorney/WelfareGuardian/Other, Evidence, Scopes – appointments,results,messages,forms,billing,documents, ExpiresOn – at most 12 months, TokenHash, FailedAttempts, LockedUntil, LastUsedAt, Uses, Status Active/Revoked, CreatedAt/By, RevokedAt/By, RevokeReason
