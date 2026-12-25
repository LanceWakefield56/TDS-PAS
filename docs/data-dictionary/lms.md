# Schema `lms`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## lms.AbilityAttempts

One try at an ability test on the training copy.

Patient information: **No link**. Class `AbilityAttempt` in [TrainingSuite.cs](../../src/Modules/BrightPAS.Modules.Adoption/TrainingSuite.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| UserName | nvarchar(100) | No link | Sign-in name of the staff member. |
| DisplayName | nvarchar(200) | No link | Name of the staff member. |
| TestKey | nvarchar(40) | No link | Which test. |
| TestTitle | nvarchar(200) | No link | Title of the test. |
| StartedAt | datetimeoffset | No link | When it started. |
| FinishedAt | datetimeoffset | Yes | When it finished. |
| QuizScore | int | No link | Quiz questions right. |
| QuizTotal | int | No link | Quiz questions asked. |
| TasksDone | int | No link | Tasks finished on the screens. |
| TasksTotal | int | No link | Tasks set. |
| Percent | int | No link | Overall mark, in percent. |
| Passed | bit | No link | True when the check was passed. |
| CertificateNo | nvarchar(20) | Yes | CERT-000001 when passed. |
| ValidUntil | datetimeoffset | Yes | Last date it is valid. |

- Index: UserName, TestKey
- Unique: CertificateNo (only rows where [CertificateNo] IS NOT NULL)

**Rules and history.** UserName, DisplayName, TestKey, TestTitle, StartedAt, FinishedAt, QuizScore/Total, TasksDone/Total, Percent, Passed, CertificateNo CERT-000001 unique, ValidUntil

## lms.Completions

A course finished by a staff member.

Patient information: **No link**. Class `CourseCompletion` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| CourseId | uniqueidentifier | No link | The course. |
| UserName | nvarchar(100) | No link | Sign-in name of the staff member. |
| Score | int | No link | Quiz score. |
| Total | int | No link | Total amount. |
| Passed | bit | No link | True when the check was passed. |
| At | datetimeoffset | No link | When it happened. |

- Index: UserName, CourseId, At

**Rules and history.** CourseId, UserName, Score, Total, Passed, At

## lms.Courses

A training course with its quiz.

Patient information: **No link**. Class `Course` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Code | nvarchar(20) | No link | Short code that identifies the row to users. |
| Title | nvarchar(200) | No link | Title shown on screen. |
| Summary | nvarchar(500) | No link | What the course covers. |
| Body | nvarchar(max) | No link | Plain text; a blank line starts a new paragraph. |
| QuestionsJson | nvarchar(max) | No link | The quiz questions (JSON). |
| Roles | nvarchar(1000) | No link | Roles that must do it (comma-separated); empty = everyone. |
| RefreshMonths | int | No link | 0 = once; otherwise due again after this many months. |
| Active | bit | No link | False when no longer used; kept for history and hidden from new work. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

- Unique: Code

**Rules and history.** Code unique, Title, Summary, Body, QuestionsJson, Roles comma list – blank = everyone, RefreshMonths – 0 = once, Active, UpdatedBy/At

## lms.Settings

Settings for training (one row).

Patient information: **No link**. Class `LmsSettings` in [TrainingSuite.cs](../../src/Modules/BrightPAS.Modules.Adoption/TrainingSuite.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| RetakeWaitHours | int | No link | Hours to wait before a failed ability test can be taken again (0 = straight away). |
| CertificateMonths | int | No link | How long a certificate lasts; 0 = no expiry. |
| UpdatedAt | datetimeoffset | No link | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No link | User who last changed the row. |

**Rules and history.** one row: RetakeWaitHours, CertificateMonths, UpdatedBy/At

## lms.TutorialRuns

One run of a guided tutorial by a staff member.

Patient information: **No link**. Class `TutorialRun` in [TrainingSuite.cs](../../src/Modules/BrightPAS.Modules.Adoption/TrainingSuite.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| UserName | nvarchar(100) | No link | Sign-in name of the staff member. |
| TutorialKey | nvarchar(40) | No link | Which tutorial. |
| Mode | nvarchar(20) | No link | Guided, practice or test; see the values. Values: Watch, Guided, Practice, Test. |
| StepsDone | int | No link | Steps finished. |
| StepsTotal | int | No link | Steps in the tutorial. |
| Completed | bit | No link | True when all steps were finished. |
| AttemptId | uniqueidentifier | Yes | The ability test it was part of. |
| At | datetimeoffset | No link | When it happened. |

- Index: AttemptId
- Index: UserName, TutorialKey
