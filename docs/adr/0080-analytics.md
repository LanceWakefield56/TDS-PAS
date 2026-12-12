# ADR 0080 – Hospital analytics and dashboards

Status: accepted (release 0.63.0, 12 December 2026)

## Context
Tenth item of the build list (section A). Each module has its own figures page, but managers want one place to see how the hospital
is doing day by day – theatre, ED, beds, clinics, imaging, laboratory, pharmacy, revenue and casemix – with trends against targets.
Working the figures out live from every module on each page load is slow on a big site and changes when old records are corrected.

## Decision
1. New licensed module **analytics** (schema `analytics`, script `63-analytics.sql`, project `BrightPAS.Modules.Analytics`). Off unless licensed.
2. **Measures** are supplied by the host (`IMeasureSource`, `Web/Integration/AnalyticsMeasures.cs`): 21 measures, each worked out for one
   NZ calendar day from the module's own tables. A measure is only offered while its module is licensed. Test patients are left out of
   patient counts. Units: count, percent, minutes, hours, money. Each measure says whether higher or lower is better.
3. **Daily figures** (`analytics.Snapshots`, one value per measure per day) are worked out each night after a set hour (default 02:00;
   the worker also fills any missing day of the last week) and kept for a set number of days (default 3 years). A manager can work out a
   period again (up to 92 days at a time), for example after correcting records. Re-running replaces values; nothing is added twice.
4. **Targets** (`analytics.Targets`): a goal and an optional warning level per measure. Tiles are green when the period's daily average
   meets the goal, amber when it only meets the warning level, red otherwise. The warning level must be on the right side of the goal.
5. **Dashboards** (`analytics.Dashboards`): a named list of measures. Anyone with analytics access keeps their own; only an analytics
   manager shares one with everyone.
6. **Board:** totals (counts, money) or daily averages (rates, times) for the period, the previous period of the same length, the target
   mark and a small bar trend (CSS classes – the content security policy forbids inline styles). A tile opens the day-by-day values.
7. **Export:** CSV (day, measure key, name, unit, value) through the secure export.
8. Permissions `analytics.view` and `analytics.manage`. System administrators get both; quality managers can view.

## Consequences
- Figures for a day are fixed once worked out; corrections show after "Work out figures" or for days the nightly run fills.
- Patient-level drill-down stays in each module (and in Quality indicators); analytics holds numbers only, no patient details.
- New modules can add measures to `AnalyticsMeasures` without database changes.
