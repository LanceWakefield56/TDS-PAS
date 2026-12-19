# ADR 0076 – Laboratory information system (LIS)

Status: accepted (release 0.59.0, 8 December 2026)

## Context
Sixth item of the build list (section A). The laboratory results module (`labs`, 0.4) receives HL7 results from outside laboratories,
matches them to patients and keeps an acknowledgement inbox. A hospital with its own laboratory also needs the work inside the lab:
test orders, specimen collection and receipt, bench and analyser results, flags, quality control, authorisation by a scientist and
critical results phoned through.

## Decision
1. New licensed module **lis** (schema `lis`, script `59-lis.sql`, project `BrightPAS.Modules.Lis`). Off unless licensed.
2. **Test list** (`lis.Tests`): code, name, department, specimen, container, number or text result, unit, decimal places, reference low/high,
   critical low/high, routine turnaround hours. Limits are checked (critical outside reference).
3. **Orders** (`lis.Orders`, lab number LB000001…) with one result row per test (`lis.Results`). Requested → **collected** (nurse or
   phlebotomist) → **received** in the lab → results entered (blank leaves a test outstanding) → **resulted** when all are in →
   **authorised** by a scientist. A specimen can be **rejected** with a reason (haemolysed, unlabelled…) before any result; an order not
   yet in the lab can be **cancelled** with a reason.
4. **Flags**: N, L, H, LL (critical low), HH (critical high) worked out from the test's limits; numbers rounded to the test's decimals.
   Authorising an order with a critical result needs who was told (name and role), with the time.
5. **Analyser file import** (the fallback for any analyser link): one line per result, "lab number, test code, value"; a heading line is
   skipped; lines that cannot be filed are listed with the reason. Results keep their source (bench, analyser, amended).
6. **Amendments** after authorisation need a reason; the old and new value, time and user are kept on the order; a new critical value needs
   who was told.
7. **Quality control** (`lis.Qc`): control level, target, SD and result; Westgard 1-2s warning, 1-3s fail; a fail needs a note. Setting
   (off by default): results can only be authorised after a passing run for each number test today and no failed run since.
8. **Worklists**: to collect, to receive, bench, to authorise, authorised in the last 24 h; criticals and overdue first. Turnaround from receipt:
   urgent and immediate targets (settings, 2 h and 1 h), routine from the slowest test. **Figures:** ordered, received, authorised, rejected
   (with reasons), cancelled, critical, median turnaround, late, QC runs and fails, tests by department.
9. **Results inbox link** (`Web/Integration/LisLabsLink.cs`, only when `labs` is licensed too): an authorised order files into the results
   inbox as one report (laboratory "Hospital laboratory", accession = lab number) for the requesting clinician to acknowledge; an amendment
   files a corrected report that replaces the earlier one (`LabService.FileLocalAsync`).
10. Permissions `lis.view`, `.request` (doctors, nurses), `.collect` (nurses), `.test` (receive, reject, results, import, QC),
    `.authorise` (scientists), `.manage`. New default role **Laboratory scientist**; demo account `scientist`.

## Not yet
Specimen label printing with barcodes, analyser links over ASTM/HL7 (the integration engine can route them to the import), delta checks,
age/sex-specific reference ranges, panels and reflex tests, microbiology susceptibilities, blood bank (planned specialty), add-on tests,
auto-verification rules, Levey-Jennings charts, external quality assurance records, per-hospital separation beyond the order.
