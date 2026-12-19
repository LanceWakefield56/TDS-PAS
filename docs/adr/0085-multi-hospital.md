# ADR 0085 – Multi-hospital (0.68.0)

## Status
Accepted (13 Dec 2026). Build list 0.68 (A: per-hospital time zone and currency, staff and list separation by hospital; C15: usage and licence reports per site).

## Context
BrightPAS already had sites (core.Sites) and some modules (ED, radiology, pharmacy, rostering, nursing) store a SiteId. Time and money used one organisation-wide setting (NzTime, Regional). Groups with hospitals in more than one time zone or country, and groups that keep each hospital's lists apart, could not be served.

## Decision
- **Hospital = site.** core.Sites gains Code, TimeZone and Currency. Empty means "the organisation's", so a one-hospital install behaves exactly as before.
- **SiteClock** (Core/Organisation) holds each hospital's zone and currency in memory (loaded with the regional settings at start-up, refreshed on save). It offers ToSite, SiteDate, Today, FromLocal (same missing/repeated-hour rules as NzTime via `NzTime.FromLocalIn`) and Money. Existing code keeps NzTime; hospital-aware screens move to SiteClock as they are touched.
- **Staff by hospital:** core.StaffSites (UserName, SiteId, IsHome). No rows = every hospital.
- **Separation** (`hospitals.separate`, off by default): HospitalService.AllowedSitesAsync returns null (all) when off, when the user holds `hospitals.allsites` (System Administrator), or when no hospital is set for them – so switching it on never locks anyone out. Applied to the theatre lists (by location → facility → site) and the ED board (visits with no hospital stay visible to all).
- **Use and licence report:** per hospital staff assigned, signed in within 30 days, theatres and rooms, theatre lists, bookings and ED visits for a period (default 30 days, up to 400), with licence customer, active users against MaxUsers, modules and expiry. ED visits without a hospital count at the first open hospital.
- Base system (no licence module): Administration › Hospitals, OrganisationManage permission. `/api/hospitals` gives any signed-in user the hospitals they may see and their home hospital.

## Consequences
- NZ single-hospital behaviour unchanged; gate off.
- Other lists (wards, outpatients, pharmacy, radiology) still show every hospital; they can call AllowedSitesAsync later.
- The organisation's Regional settings still set language/number formats; a hospital's currency changes only the symbol and decimals.
