# BrightPAS.Modules.Forms

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

The Pre-admission forms module. Online patient health questionnaire and nurse triage.

## [FormDesignerModel.cs](../../src/Modules/BrightPAS.Modules.Forms/FormDesignerModel.cs)

| Name | Kind | Note |
|---|---|---|
| FormCategory | enum | Choices for FormDesign.Category. |
| DesignStatus | enum | Choices for FormDesignVersion.Status. |
| DesignSource | enum | Choices for FormDesignVersion.Source. |
| FieldType | enum | Choices for FormField.Type and FieldEdit.Type. |
| EntryStatus | enum | Choices for FormEntry.Status. |
| FormDesign | class | A form (spec 7.23) – the code stays the same across versions. |
| FormDesignVersion | class | One version: draft → testing → published (clinical forms need Clinical Governance approval) → retired. Entries keep the version they started on. |
| FormField | class | One field on a designed form. |
| FieldOption | class | One choice of a field on a designed form. |
| FormEntry | class | A filled-in form for a patient (or not, e.g. a CSSD checklist), on the version it started on. |
| EntryValue | class | One answer on a filled-in form. |
| FormDesignerModel | class | How the form designer's tables are stored (keys, lengths, indexes); called from the Forms database context. |
| FormLogic | class | Show/hide, validation and calculations (pure – change here only, with a test). |

## [FormDesignerService.cs](../../src/Modules/BrightPAS.Modules.Forms/FormDesignerService.cs)

| Name | Kind | Note |
|---|---|---|
| OptionEdit | record | Returned by PdfFormImport.Options. |
| FieldEdit | record | Returned by FormDesignerService.ParseCsv and FormDesignerService.ParseFhir, and passed to FormDesignerService.CreateAsync. |
| VersionEdit | record | Request body for PUT /api/forms/designer/versions/{id:guid}. |
| IFormDataSink | interface | Where mapped answers go when an entry is completed (implemented in the web app: allergies → patient alerts, measurements → triage). |
| FormDesignerService | class | Form designer and form import (spec 7.23, ADR 0038). |

## [Forms.cs](../../src/Modules/BrightPAS.Modules.Forms/Forms.cs)

| Name | Kind | Note |
|---|---|---|
| FormsModule | class | The Pre-admission forms module. Online patient health questionnaire and nurse triage. |
| FormRequest | class | A pre-admission questionnaire sent to a patient. |
| FormStatus | enum | Choices for FormRequest.Status. |
| TriageCategory | enum | Green: no call needed. Amber: nurse phone call. Red: anaesthetist review before the day. |
| FormFlag | record | Returned by Questionnaire.Assess and FormService.FlagsOf. |
| FormAnswer | class | One answer to a pre-admission question. |
| FormFlagRow | class | A warning raised by the answers of a questionnaire. |
| FormsDbContext | class | Database tables of the Pre-admission forms module and how they are stored (keys, lengths, indexes). |
| FormsDbContextFactory | class | Lets the dotnet ef tool create FormsDbContext when a migration is made. Not used when BrightPAS runs. |
| Question | record | Part of Questionnaire.AllQuestions and Section.Questions. |
| Section | record | Input to ConsentEndpoints.ReadRequest, EndoPdf.Letterhead and others. |
| Questionnaire | class | The pre-admission health questionnaire (version PAQ-1). Types: number, text, multiline, yesno, choice, confirm. |
| PublicForm | record | Returned by FormService.PublicInfoAsync. |
| FormRow | record | Returned by FormService.ListAsync and FormService.GetAsync. |
| FormService | class | Pre-admission questionnaires: secret links, answers, flags and nurse triage. |

## Tables

- [forms.Answers](../data-dictionary/forms.md#formsanswers)
- [forms.DesignVersions](../data-dictionary/forms.md#formsdesignversions)
- [forms.Designs](../data-dictionary/forms.md#formsdesigns)
- [forms.Entries](../data-dictionary/forms.md#formsentries)
- [forms.EntryValues](../data-dictionary/forms.md#formsentryvalues)
- [forms.FieldOptions](../data-dictionary/forms.md#formsfieldoptions)
- [forms.Fields](../data-dictionary/forms.md#formsfields)
- [forms.Flags](../data-dictionary/forms.md#formsflags)
- [forms.Requests](../data-dictionary/forms.md#formsrequests)

## Web addresses that use this code

| Address | Permission | Module | Code |
|---|---|---|---|
| GET `/api/forms/` | sendOrTriage | FormsModule.Id | FormService.ListAsync |
| POST `/api/forms/` | FormsSend | FormsModule.Id | FormService.CreateAsync |
| GET `/api/forms/designer/entries` | any | FormsModule.Id | FormDesignerService.EntriesForAsync |
| POST `/api/forms/designer/entries` | FormsFill | FormsModule.Id | FormDesignerService.StartAsync |
| GET `/api/forms/designer/entries/{id:guid}` | any | FormsModule.Id | FormDesignerService.EntryAsync |
| PUT `/api/forms/designer/entries/{id:guid}` | FormsFill | FormsModule.Id | FormDesignerService.SaveEntryAsync |
| POST `/api/forms/designer/entries/{id:guid}/void` | FormsFill | FormsModule.Id | FormDesignerService.VoidEntryAsync |
| GET `/api/forms/designer/forms` | any | FormsModule.Id | FormDesignerService.DesignsAsync |
| POST `/api/forms/designer/forms` | FormsDesign | FormsModule.Id | FormDesignerService.CreateAsync |
| POST `/api/forms/designer/forms/{id:guid}/new-version` | FormsDesign | FormsModule.Id | FormDesignerService.NewVersionAsync |
| POST `/api/forms/designer/import` | FormsDesign | FormsModule.Id | FormDesignerService.CreateAsync |
| DELETE `/api/forms/designer/versions/{id:guid}` | FormsDesign | FormsModule.Id | FormDesignerService.DeleteDraftAsync |
| GET `/api/forms/designer/versions/{id:guid}` | any | FormsModule.Id | FormDesignerService.VersionAsync, FormDesignerService.DesignsAsync |
| PUT `/api/forms/designer/versions/{id:guid}` | FormsDesign | FormsModule.Id | FormDesignerService.SaveAsync |
| GET `/api/forms/designer/versions/{id:guid}/fhir` | any | FormsModule.Id | FormDesignerService.VersionAsync, FormDesignerService.DesignsAsync |
| POST `/api/forms/designer/versions/{id:guid}/publish` | AnyOf(FormsDesign, FormsApprove) | FormsModule.Id | FormDesignerService.PublishAsync |
| POST `/api/forms/designer/versions/{id:guid}/retire` | FormsDesign | FormsModule.Id | FormDesignerService.RetireAsync |
| POST `/api/forms/designer/versions/{id:guid}/test` | FormsDesign | FormsModule.Id | FormDesignerService.TestAsync |
| GET `/api/forms/{id:guid}` | FormsTriage | FormsModule.Id | FormService.GetAsync |
| POST `/api/forms/{id:guid}/triage` | FormsTriage | FormsModule.Id | FormService.TriageAsync |
| GET `/api/q/{token}/` | public | FormsModule.Id | FormService.PublicInfoAsync |
| POST `/api/q/{token}/open` | public | FormsModule.Id | FormService.VerifyAsync |
| POST `/api/q/{token}/save` | public | FormsModule.Id | FormService.SubmitAsync |
| POST `/api/q/{token}/submit` | public | FormsModule.Id | FormService.SubmitAsync |
