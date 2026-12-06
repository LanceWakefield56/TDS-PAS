# ADR 0060 – Languages (first step of making BrightPAS global)

Status: accepted (release 0.43.0, 6 December 2026)

## Context
BrightPAS is sold beyond TDS and must work in other countries and languages (Lance, 6 December 2026: "fully scalable, government ready
and global – language, currency and culture ready"). Until 0.42 every word on screen was typed into the React code in New Zealand English,
and dates and money were always formatted en-NZ. The agreed plan (0.43–0.52) starts with languages because currency, country packs and
translated documents all build on it. Country order: New Zealand, Australia, then UK and US.

## Decision
1. **English text is the key.** Every visible text in the web app goes through `tx('English text', …args)` (`src/i18n`). A missing
   translation shows the English, so nothing can go blank. Values are filled with `{0}`, `{1}` (or `{name}`). 4,853 texts were wrapped by a
   one-off codemod (JSX text, labels/placeholders/titles, messages set with `setError`/`setMsg`…, template strings).
2. **Languages offered:** English (NZ – the source), English (Australia, UK, US), Te Reo Māori, Spanish (Spain, Mexico), French, German,
   Portuguese (Brazil), Chinese (Simplified, Traditional), Japanese, Korean, Hindi and Arabic (right-to-left). Catalogues are JSON files in
   `src/i18n/locales`, loaded only when chosen (`es.json` is shared by Spain and Mexico; `es-MX.json` holds Mexican wording on top).
3. **Machine drafts, clearly marked.** The menus, sign-in, common buttons and every patient page (questionnaire, check-in, e-consent,
   payment, portal) ship translated as drafts for review; US English changes spelling and "theatre" to "OR". While a draft language is in
   use a note says it is a machine translation and to check anything important in English. BrightPAS suggests; clinicians decide –
   nothing clinical is translated automatically at run time.
4. **The organisation's own translations win.** `core.Translations` (language + SHA-256 of the English text) holds translations entered on
   Administration › Languages or uploaded from a translator's CSV (English, Machine draft, Translation; opens in Excel). They are served by
   `GET /api/i18n/{language}` (public, rate-limited, screen words only, also allowed through the patient gateway) and merged over the
   built-in drafts. Placeholders must match or the save is refused.
5. **Who chooses.** Each person picks a language under Display & help (saved with their look); an administrator sets the starting
   language (Look & tips); people who never chose one get it. The sign-in and patient pages have their own picker and start in the
   browser's language. `<html lang dir>` follow the choice.
6. **Dates and numbers** use the chosen language's formats (`uiLocale()`), still in New Zealand time; money stays NZ dollars until 0.44.
7. **Server messages:** shown translated when the catalogue holds the same English sentence (`errText`). Moving every server message,
   letter, PDF, email/SMS and the installer to translations is 0.46.

## Consequences
- New screens must use `tx()`; `npm run build` regenerates `src/i18n/keys.json` (the English list) and `npm run i18n:check` reports how
  much of each language is translated and fails on placeholders that do not match.
- Translations of staff screens beyond the core are left to the organisation's translator (download/upload) – a professional translation
  and clinical review is needed before any language is used with patients.
- Small fragments around bold words are translated separately for now; sentences with links or bold parts will move to whole-sentence
  keys as screens are touched.
