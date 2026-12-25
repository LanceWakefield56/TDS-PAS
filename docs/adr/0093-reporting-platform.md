# ADR 0093 – Reporting platform: report builder, data warehouse and BI, data governance, government returns (0.76.0)

## Status
Accepted (13 Dec 2026). Build list 0.76 (D2 government returns for other countries, D3 report builder, D4 data warehouse, D7 Power BI/Tableau, D12 data governance).

## Context
Staff want their own reports without IT; boards want BI dashboards; privacy officers need to know what data exists, how sensitive it is and who uses it; hospitals outside New Zealand must send admitted patient returns in their country's layout. BrightPAS already has reporting views (90-reporting.sql), statutory NZ returns in Coding (NMDS/NBRS) and hospital analytics (0.63).

## Decision
- **One project, four modules** (`BrightPAS.Modules.Insight`), each its own licence and schema: `reports` (rpt), `warehouse` (dw), `governance` (gov), `returns` (ret). Scripts 76-*.sql. No patient foreign keys (no PatientId columns).
- **Datasets** are defined in the web host (`Web/Integration/ReportDatasets.cs`, `IReportData`): patients, theatre cases, admissions, emergency attendances, invoices – each read from its module's own tables and offered only while that module is licensed. Columns that identify a patient (name, patient number, NHI, national id, date of birth) are marked.
- **Report builder:** a definition (dataset, days back, columns, filters eq/ne/contains/gt/lt/empty/notempty, or group by a column – dates by day, month or year – with count, sum or average) runs in memory (`ReportEngine`, max 5,000 rows shown). Identifying columns need `reports.identifiable`. Reports are saved per owner and can be shared; every run and export is logged (rpt.Runs). Exports are CSV (formula-safe) or Excel through SecureExportService.
- **Warehouse:** one fact table `dw.Facts` (day, dataset, dimension, member, count, money amount; "(all)" for totals). A load replaces the days it covers, so reloading is safe. Nightly load is **off by default** (WarehouseWorker, from a set hour, the last N days). Power BI (.pbids) and Tableau (.tds) connection files name the server and database only – no password; customers give BI tools a read-only login.
- **Governance:** a catalogue entry per dataset (classification Public/Internal/Confidential/Restricted, owner, steward, retention years, lawful basis). Without an entry a dataset is Confidential if it holds patient details, otherwise Internal. **Restricted** datasets need an approved, unexpired access request – decided by someone other than the requester – before the report builder runs them (`governance.manage` holders are exempt).
- **Government returns:** table-driven layouts in code – AU admitted patient care (pipe-delimited), UK admitted patient care CDS-style CSV, US inpatient discharge abstract CSV – built from discharged admissions, test patients left out. Each field is mapped (dates, code maps, constants) and checked (required, pattern, length); a return with problems stays Draft, a clean one is Ready, and is recorded as sent with the portal's reference. These are **demonstration layouts** based on public specifications; each customer checks them against the current official specification (state, commissioner or data program extras) before go-live. NZ returns stay in Coding and statutory reporting.
- Permissions: reports.use/identifiable/manage; warehouse.view/manage; governance.view/request/manage; returns.view/prepare/submit.

## Consequences
- New datasets are added in ReportDatasets.cs and appear in the builder, warehouse and catalogue together.
- Reports run on live tables; very large date ranges are limited (up to 10 years) and shown rows are capped.
- Return layouts need a customer-specific review; they are data, so changes don't touch the engine.
