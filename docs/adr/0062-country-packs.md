# ADR 0062 – Country packs (New Zealand, Australia, United Kingdom, United States)

Status: accepted (release 0.45.0, 6 December 2026)

## Context
Third step of the global plan (ADRs 0060, 0061). The country chosen in Regional settings (0.44) changes money, tax and time, but patient
identity, postcodes and phone numbers were still New Zealand's (NHI, 4-digit postcode, +64, "call 111"). Order agreed with Lance:
New Zealand, Australia, then UK and US.

## Decision
1. **`BrightPAS.Core.CountryPacks`** holds one pack per country: the national health number (name, short name, a published test number,
   check), postcode name and check, international dialling code, what mobiles start with, and the emergency number. The pack follows
   `Regional.CountryCode`; New Zealand's pack is how BrightPAS already worked, and NZ code paths are unchanged.
2. **Health numbers:** NZ NHI (existing `NhiValidator`, column `Nhi`). Outside NZ a new column `patients.Patients.NationalId` (20, unique
   when present) holds the country's number without spaces: AU Medicare number (weights 1,3,7,9, check digit, issue number not 0) or
   IHI (16 digits, 800360 prefix, Luhn); UK NHS number (modulus 11); US Medicare Beneficiary Identifier (format only – the US has no
   national patient number). Registration checks it, warns of an existing patient with the same number, and search finds it. A valid
   number is only well-formed; it does not prove it belongs to the patient.
3. **Postcodes** are checked outside NZ only (NZ never checked them): 4 digits AU, UK pattern, US ZIP or ZIP+4.
4. **Phone numbers:** `Addresses.ToE164` / `IsNzMobile` now use the pack (same results in NZ), so text messages work with local numbers
   in every country.
5. **Words:** in English, the UI swaps "NHI" for the country's number, "Postcode" for "ZIP code" (US) and "call 111" for the
   emergency number (`packWords` in `src/i18n`). Other languages take the words from their translation.

## Not yet (later releases)
NZ-only modules keep NZ rules (NBRS, NMDS, ACC, Health NZ claims, HISO 10001 ethnicity codes); country equivalents come with revenue
cycle per country and coding. The record number prefix (TDS…) becomes configurable with multi-hospital. Address lookup per country.
