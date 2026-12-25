# Schema `erp`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## erp.Exports

A file of journals or time made for the finance or payroll system.

Patient information: **No link**. Class `ErpExport` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Kind | nvarchar(20) | No | Which kind it is; see the values. |
| System | nvarchar(10) | No | System the file is for. Values: Oracle, Sap, Workday, Generic. |
| FromDay | date | No | First day covered. |
| ToDay | date | No | Last day covered. |
| Lines | int | No | Number of lines. |
| Total | decimal(14,2) | No | Total amount. |
| FileName | nvarchar(200) | No | Name of the file as it was given. |
| CreatedAt | datetimeoffset | No | When the row was created. |
| CreatedBy | nvarchar(100) | No | User who created the row. |

- Index: CreatedAt

**Rules and history.** Kind Journal/Time, System, FromDay, ToDay, Lines, Total, FileName, CreatedBy/At

## erp.Settings

Link to the finance, HR or payroll system (one row).

Patient information: **No link**. Class `ErpSettings` in [AdoptionModel.cs](../../src/Modules/BrightPAS.Modules.Adoption/AdoptionModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | int | No | Primary key. |
| System | nvarchar(10) | No | Which system; see the values. Values: Oracle, Sap, Workday, Generic. |
| Company | nvarchar(60) | No | Oracle ledger name, SAP company code or Workday company reference. |
| Currency | nvarchar(3) | No | Currency code, for example NZD. |
| ReceivablesAccount | nvarchar(60) | No | Account for money owed to us. |
| SalesAccount | nvarchar(60) | No | Account for sales. |
| TaxAccount | nvarchar(60) | No | Account for GST. |
| BankAccount | nvarchar(60) | No | Bank account code. |
| CostCentre | nvarchar(60) | No | Default cost centre. |
| JournalSource | nvarchar(60) | No | Source name put on journals. |
| TimeCode | nvarchar(60) | No | Pay code for worked time. |
| UpdatedAt | datetimeoffset | Yes | When the row was last changed. |
| UpdatedBy | nvarchar(100) | Yes | User who last changed the row. |

**Rules and history.** one row: System Oracle/Sap/Workday/Generic, Company, Currency, Receivables/Sales/Tax/Bank accounts, CostCentre, JournalSource, TimeCode
