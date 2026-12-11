# ADR 0061 – Regional settings: country, currency, tax name and time zone

Status: accepted (release 0.44.0, 6 December 2026)

## Context
Second step of the global plan (ADR 0060). Until 0.43 money was always NZ dollars, the tax was always "GST", and every time was New
Zealand time (`NzTime`, Pacific/Auckland). Hospitals in Australia, the UK and the US need their own. New Zealand must keep working exactly
as before.

## Decision
1. **Organisation-wide settings** in core.Settings (`regional.country`, `regional.currency`, `regional.timeZone`, `regional.taxName`),
   edited on Administration › Regional settings (OrganisationManage). Ready-made countries: NZ, AU, GB, US (order agreed with Lance);
   picking one fills in its currency, time zone and tax name. Defaults are New Zealand's, so nothing changes until someone saves.
2. **`BrightPAS.Core.Regional`** (static) holds the applied values and `Culture` – the country's English culture with the currency's
   symbol and decimals (the home symbol, e.g. "$", for the country's own currency; the international one, e.g. "NZ$", otherwise). PDFs,
   letters and messages format with it. Machine formats (HL7, CSV, JSON, Xero) stay invariant/as they were.
3. **Time zone:** `NzTime.Zone` is now set from `regional.timeZone` (IANA or Windows name). All existing NZ-time helpers keep their names
   and daylight-saving handling, so code and stored data do not change. One zone per organisation until multi-hospital (0.49), which adds a
   zone per hospital.
4. **Every server agrees:** `RegionalWorker` re-applies the stored settings every minute; saving applies them at once on that server.
5. **Browser:** `/api/me` and the public `GET /api/regional` (formats only, rate-limited, allowed through the patient gateway) give
   country, currency, decimals, time zone and tax name. The UI formats money and times with them, and English text says the tax by its
   own name (`localWords`).

## Consequences
- Tax rates themselves stay where they were (billing and estimate settings); country packs (0.45) add per-country rules.
- Amounts are stored as numbers without a currency; changing the currency of a live system changes only how they are shown – the guide
  says to set it before go-live.
