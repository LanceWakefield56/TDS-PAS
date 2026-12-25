# Schema `erp`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## erp.Exports

A file of journals or time made for the finance or payroll system.

Patient information: **No link**. Class `ErpExport` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No link | Primary key. |
| Kind | nvarchar(20) | No link | Which kind it is; see the values. |
| System | nvarchar(10) | No link | System the file is for. Values: Oracle, Sap, Workday, Generic. |
| FromDay | date | No link | First day covered. |
| ToDay | date | No link | Last day covered. |
| Lines | int | No link | Number of lines. |
| Total | decimal(14,2) | No link | Total amount. |
| FileName | nvarchar(200) | No link | Name of the file as it was given. |
| CreatedAt | datetimeoffset | No link | When the row was created. |
| CreatedBy | nvarchar(100) | No link | User who created the row. |

- Index: CreatedAt

**Rules and history.** Kind Journal/Time, System, FromDay, ToDay, Lines, Total, FileName, CreatedBy/At

## erp.Settings

Link to the finance, HR or payroll system (one row).

Patient information: **No link**. Class `ErpSettings` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No link | Primary key. |
| System | nvarchar(10) | No link | Which system; see the values. Values: Oracle, Sap, Workday, Generic. |
| Company | nvarchar(60) | No link | Oracle ledger name, SAP company code or Workday company reference. |
| Currency | nvarchar(3) | No link | Currency code, for example NZD. |
| ReceivablesAccount | nvarchar(60) | No link | Account for money owed to us. |
| SalesAccount | nvarchar(60) | No link | Account for sales. |
| TaxAccount | nvarchar(60) | No link | Account for GST. |
| BankAccount | nvarchar(60) | No link | Bank account code. |
| CostCentre | nvarchar(60) | No link | Default cost centre. |
| JournalSource | nvarchar(60) | No link | Source name put on journals. |
| TimeCode | nvarchar(60) | No link | Pay code for worked time. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** one row: System Oracle/Sap/Workday/Generic, Company, Currency, Receivables/Sales/Tax/Bank accounts, CostCentre, JournalSource, TimeCode
