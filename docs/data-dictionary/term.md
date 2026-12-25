# Schema `term`

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All tables](../data-dictionary.md)

## term.Concepts

A code in a code system.

Patient information: **No link**. Class `Concept` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| SystemId | uniqueidentifier | No | Link to term.Systems. |
| Code | nvarchar(40) | No | Unique, e.g. SNOMED. |
| Display | nvarchar(300) | No | Name of the code. |
| Parent | nvarchar(40) | Yes | Code. |
| Active | bit | No | False when no longer used; kept for history and hidden from new work. |

- Index: SystemId, Display
- Index: SystemId, Parent
- Unique: SystemId, Code

**Rules and history.** **term.Systems:** Code (unique, e.g. SNOMED), Name, Uri, Version, IsDemo. **P** · **term.Concepts:** SystemId, Code (unique per system), Display, Parent (code), Active. **P** · **term.ValueSets:** Name (unique), Purpose. **P** · **term.Members:** ValueSetId, SystemId, Code. **P** · **term.Maps:** FromSystemId, FromCode, ToSystemId, ToCode, Relationship (Equivalent/Broader/Narrower/Related). **P**

## term.Maps

A map from a code in one system to a code in another.

Patient information: **No link**. Class `ConceptMap` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| FromSystemId | uniqueidentifier | No | Link to term.Systems. |
| FromCode | nvarchar(40) | No | Code in the first system. |
| ToSystemId | uniqueidentifier | No | Link to term.Systems. |
| ToCode | nvarchar(40) | No | Code in the second system. |
| Relationship | nvarchar(12) | No | Equivalent/Broader/Narrower/Related. Values: Equivalent, Broader, Narrower, Related. |

- Index: ToSystemId
- Unique: FromSystemId, FromCode, ToSystemId, ToCode

**Rules and history.** **term.Systems:** Code (unique, e.g. SNOMED), Name, Uri, Version, IsDemo. **P** · **term.Concepts:** SystemId, Code (unique per system), Display, Parent (code), Active. **P** · **term.ValueSets:** Name (unique), Purpose. **P** · **term.Members:** ValueSetId, SystemId, Code. **P** · **term.Maps:** FromSystemId, FromCode, ToSystemId, ToCode, Relationship (Equivalent/Broader/Narrower/Related). **P**

## term.Members

A code that belongs to a value set.

Patient information: **No link**. Class `ValueSetMember` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| ValueSetId | uniqueidentifier | No | Link to term.ValueSets. |
| SystemId | uniqueidentifier | No | Link to term.Systems. |
| Code | nvarchar(40) | No | Unique, e.g. SNOMED. |

- Index: SystemId
- Unique: ValueSetId, SystemId, Code

**Rules and history.** **term.Systems:** Code (unique, e.g. SNOMED), Name, Uri, Version, IsDemo. **P** · **term.Concepts:** SystemId, Code (unique per system), Display, Parent (code), Active. **P** · **term.ValueSets:** Name (unique), Purpose. **P** · **term.Members:** ValueSetId, SystemId, Code. **P** · **term.Maps:** FromSystemId, FromCode, ToSystemId, ToCode, Relationship (Equivalent/Broader/Narrower/Related). **P**

## term.Systems

A code system such as SNOMED CT or LOINC.

Patient information: **No link**. Class `CodeSystem` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Code | nvarchar(20) | No | Short code used in the API, e.g. SNOMED, ICD10AM, LOINC, LOCAL. |
| Name | nvarchar(100) | No | Unique. |
| Uri | nvarchar(200) | Yes | Official web identifier. |
| Version | nvarchar(60) | Yes | Version number, starting at 1. |
| IsDemo | bit | No | Demonstration content – not an official release. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Unique: Code

**Rules and history.** **term.Systems:** Code (unique, e.g. SNOMED), Name, Uri, Version, IsDemo. **P** · **term.Concepts:** SystemId, Code (unique per system), Display, Parent (code), Active. **P** · **term.ValueSets:** Name (unique), Purpose. **P** · **term.Members:** ValueSetId, SystemId, Code. **P** · **term.Maps:** FromSystemId, FromCode, ToSystemId, ToCode, Relationship (Equivalent/Broader/Narrower/Related). **P**

## term.ValueSets

A named list of codes for one purpose.

Patient information: **No link**. Class `ValueSet` in [InteropModel.cs](../../src/Modules/BrightPAS.Modules.Interop/InteropModel.cs).

| Column | Type | Empty? | Description |
|---|---|---|---|
| **Id** (key) | uniqueidentifier | No | Primary key. |
| Name | nvarchar(100) | No | Unique. |
| Purpose | nvarchar(500) | Yes | What it is for. |
| UpdatedAt | datetimeoffset | No | When the row was last changed. |
| UpdatedBy | nvarchar(100) | No | User who last changed the row. |

- Unique: Name

**Rules and history.** **term.Systems:** Code (unique, e.g. SNOMED), Name, Uri, Version, IsDemo. **P** · **term.Concepts:** SystemId, Code (unique per system), Display, Parent (code), Active. **P** · **term.ValueSets:** Name (unique), Purpose. **P** · **term.Members:** ValueSetId, SystemId, Code. **P** · **term.Maps:** FromSystemId, FromCode, ToSystemId, ToCode, Relationship (Equivalent/Broader/Narrower/Related). **P**
