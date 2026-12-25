# BrightPAS.DocGen

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Makes the data dictionary and this code guide, and stops a build when notes are missing.

## [Checker.cs](../../tools/BrightPAS.DocGen/Checker.cs)

| Name | Kind | Note |
|---|---|---|
| Checker | class | The rule Lance set on 26 December 2026: every build has full code notes and an up-to-date data dictionary. The release script and the tests both call this, so a build with missing notes stops. |

## [CodeFacts.cs](../../tools/BrightPAS.DocGen/CodeFacts.cs)

| Name | Kind | Note |
|---|---|---|
| Endpoint | record | One web address of the API. |
| LongMethod | record | A function that is long enough to need a note but has none. |
| CodeFacts | class | Reads facts from the syntax of the source: the API endpoints, and long functions without a note. |

## [CommonColumns.cs](../../tools/BrightPAS.DocGen/CommonColumns.cs)

| Name | Kind | Note |
|---|---|---|
| CommonColumns | class | Descriptions of columns that mean the same in every table, so the same sentence is not repeated on hundreds of properties. A note on the property itself always wins over the text here. |

## [DatabaseModel.cs](../../tools/BrightPAS.DocGen/DatabaseModel.cs)

| Name | Kind | Note |
|---|---|---|
| Column | record | One column as BrightPAS creates it in SQL Server. |
| Table | record | One database table with everything the dictionary prints about it. |
| DatabaseModel | class | Reads the tables from the Entity Framework models of every module: the same models the migrations and Setup scripts are made from. No database is needed. Links between modules are read from 90-reporting.sql, because EF only knows links inside one module. |

## [HandNotes.cs](../../tools/BrightPAS.DocGen/HandNotes.cs)

| Name | Kind | Note |
|---|---|---|
| HandNote | record | The hand-written text about one table: business rules, retention, history by release. |
| HandNotes | class | Reads docs/data-dictionary-notes.md. Notes for a table are found in four places, because the file grew over many releases: a "## schema.Table" heading, a "- **schema.Table**" line, a "\| Table \| Purpose \|" row under a heading that names the schema, and "Table (columns…)" inside a "## schema – Title" paragraph. |

## [Pages.cs](../../tools/BrightPAS.DocGen/Pages.cs)

| Name | Kind | Note |
|---|---|---|
| Pages | class | Writes the generated pages: the data dictionary (docs/data-dictionary) and the code guide (docs/code-guide). The text depends only on the source, never on the date or the computer, so the build can compare it with the files in git. |
| About | class | One line about each project that is not a module. |

## [Program.cs](../../tools/BrightPAS.DocGen/Program.cs)

| Name | Kind | Note |
|---|---|---|
| Program | class | Command line: "write" makes the generated pages, "check" lists missing notes and stops the build (exit code 1), "excel FILE" writes the Excel copy of the data dictionary. |

## [SourceNotes.cs](../../tools/BrightPAS.DocGen/SourceNotes.cs)

| Name | Kind | Note |
|---|---|---|
| TypeNote | record | One type (class, record, interface, struct or enum) found in the source, with its note. |
| SourceNotes | class | Reads the notes (/// summaries) straight from the C# source files. The source is read rather than compiled XML files so that the build needs no extra switches and the notes stay in one place: next to the code. |
