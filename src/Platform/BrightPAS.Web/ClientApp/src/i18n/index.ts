// Languages (0.43.0). Every word on screen goes through t(). The English text is the key, so a missing translation
// simply shows English. Catalogues are JSON files in ./locales, loaded only when a language is chosen.
// {0}, {1}… (or {name}) in a key are filled from the extra arguments.
import { useSyncExternalStore } from 'react';

export interface Language { code: string; name: string; english: string; rtl?: boolean; draft?: boolean }

/** Offered languages. English (NZ) is the source text; the rest are machine drafts until a translator signs them off. */
export const LANGUAGES: Language[] = [
  { code: 'en-NZ', name: 'English (New Zealand)', english: 'English (New Zealand)' },
  { code: 'en-AU', name: 'English (Australia)', english: 'English (Australia)' },
  { code: 'en-GB', name: 'English (United Kingdom)', english: 'English (United Kingdom)' },
  { code: 'en-US', name: 'English (United States)', english: 'English (United States)' },
  { code: 'mi-NZ', name: 'Te Reo Māori', english: 'Māori', draft: true },
  { code: 'es-ES', name: 'Español (España)', english: 'Spanish (Spain)', draft: true },
  { code: 'es-MX', name: 'Español (México)', english: 'Spanish (Mexico)', draft: true },
  { code: 'fr-FR', name: 'Français', english: 'French', draft: true },
  { code: 'de-DE', name: 'Deutsch', english: 'German', draft: true },
  { code: 'pt-BR', name: 'Português (Brasil)', english: 'Portuguese (Brazil)', draft: true },
  { code: 'zh-CN', name: '中文（简体）', english: 'Chinese (Simplified)', draft: true },
  { code: 'zh-TW', name: '中文（繁體）', english: 'Chinese (Traditional)', draft: true },
  { code: 'ja-JP', name: '日本語', english: 'Japanese', draft: true },
  { code: 'ko-KR', name: '한국어', english: 'Korean', draft: true },
  { code: 'hi-IN', name: 'हिन्दी', english: 'Hindi', draft: true },
  { code: 'ar', name: 'العربية', english: 'Arabic', rtl: true, draft: true },
];
export const DEFAULT_LANGUAGE = 'en-NZ';
const KEY = 'pas.lang';

export const isLanguage = (code: unknown): code is string => typeof code === 'string' && LANGUAGES.some((l) => l.code === code);

type Catalogue = Record<string, string>;
const files = import.meta.glob<Catalogue>('./locales/*.json', { import: 'default' });

let current = DEFAULT_LANGUAGE;
let strings: Catalogue = {};
let version = 0;
const listeners = new Set<() => void>();

/** The locale used for dates and numbers. */
export const uiLocale = () => current;
export const uiLanguage = () => LANGUAGES.find((l) => l.code === current) ?? LANGUAGES[0];

function fill(text: string, args: unknown[]): string {
  if (args.length === 0) return text;
  const named = args.length === 1 && args[0] !== null && typeof args[0] === 'object' && !Array.isArray(args[0]) ? args[0] as Record<string, unknown> : null;
  return text.replace(/\{(\w+)\}/g, (m, k: string) => {
    const v = named ? named[k] : args[Number(k)];
    return v === undefined || v === null ? (named || /^\d+$/.test(k) ? '' : m) : String(v);
  });
}

/** Translate English text into the person's language. */
export function tx(text: string, ...args: unknown[]): string {
  const hit = strings[text];
  return localWords(fill(hit && hit.length > 0 ? hit : text, args));
}

// ---- Regional settings (0.44.0): the organisation's country, currency, time zone and tax name ----
export interface CountryPack { idName: string; idShort: string; idExample: string; idMaxLength: number; postcodeName: string; postcodeExample: string; emergency: string; dialCode: string; regionName: string }
export interface RegionalInfo { country: string; currency: string; timeZone: string; taxName: string; decimals: number; pack?: CountryPack }
let regional: RegionalInfo = { country: 'NZ', currency: 'NZD', timeZone: 'Pacific/Auckland', taxName: 'GST', decimals: 2 };
export const regionalInfo = () => regional;
export const orgZone = () => regional.timeZone;
export const orgCurrency = () => regional.currency;
/** Use the organisation's settings (from /api/me or /api/regional) and redraw. */
export function setRegional(r: Partial<RegionalInfo> | null | undefined) {
  if (!r || !r.currency || !r.timeZone) return;
  const next = { ...regional, ...r } as RegionalInfo;
  if (JSON.stringify(next) === JSON.stringify(regional)) return;
  regional = next; countryWords = packWords(next); version++; listeners.forEach((l) => l());
}

/** 0.45.0 country packs: English words that change by country (NHI → Medicare number, Postcode → ZIP code, call 111 → call 000). */
export function packWords(r: RegionalInfo): [RegExp, string][] {
  const p = r.pack;
  if (!p || r.country === 'NZ') return [];
  const w: [RegExp, string][] = [[/\bNHI numbers?\b/g, p.idName], [/\bNHIs\b/g, `${p.idShort}s`], [/\bNHI\b/g, p.idShort],
    [/\b(call|ring|phone|dial|Call|Ring|Phone|Dial) 111\b/g, `$1 ${p.emergency}`]];
  if (p.postcodeName !== 'Postcode') w.push([/\bPostcode\b/g, p.postcodeName], [/\bpostcode\b/g, p.postcodeName.toLowerCase()]);
  return w;
}
export async function loadRegional(): Promise<void> {
  try { const r = await fetch('/api/regional', { credentials: 'same-origin' }); if (r.ok) setRegional(await r.json()); } catch { /* New Zealand defaults */ }
}
/** English words that differ by country (tax name now; 0.45 country packs add more). Other languages carry their own words. */
function localWords(s: string): string {
  if (!current.startsWith('en')) return s;
  if (regional.taxName !== 'GST') s = s.replace(/\bGST\b/g, regional.taxName);
  for (const [from, to] of countryWords) s = s.replace(from, to);
  return s;
}
let countryWords: [RegExp, string][] = [];
/** 0.45.0: words a country pack changes in English text (e.g. NHI → Medicare number). */
export function setCountryWords(words: [RegExp, string][]) { countryWords = words; version++; listeners.forEach((l) => l()); }

/** Files named for a language, falling back from es-MX to es and from en-AU to en. */
async function loadCatalogue(code: string): Promise<Catalogue> {
  const merged: Catalogue = {};
  for (const name of [code.split('-')[0], code]) {
    const f = files[`./locales/${name}.json`];
    if (f) Object.assign(merged, await f());
  }
  return merged;
}

/** The organisation's own translations (Administration › Languages) – they win over the built-in drafts. */
async function organisationWords(code: string): Promise<Catalogue> {
  try {
    const r = await fetch(`/api/i18n/${code}`, { credentials: 'same-origin' });
    return r.ok ? await r.json() as Catalogue : {};
  } catch { return {}; }
}

/** Every built-in draft for a language (Administration › Languages shows them next to the organisation's own). */
export const builtInWords = (code: string) => loadCatalogue(code);

/** The language this browser last used, or the browser's own language if we offer it. */
export function storedLanguage(): string {
  try { const s = localStorage.getItem(KEY); if (isLanguage(s)) return s; } catch { /* private browsing */ }
  for (const want of navigator.languages ?? []) {
    const exact = LANGUAGES.find((l) => l.code.toLowerCase() === want.toLowerCase());
    if (exact) return exact.code;
    const base = LANGUAGES.find((l) => l.code.split('-')[0] === want.split('-')[0].toLowerCase());
    if (base) return base.code;
  }
  return DEFAULT_LANGUAGE;
}

/** Switch language: load its words, mark <html lang/dir>, and redraw every screen. */
export async function setLanguage(code: string): Promise<void> {
  const next = isLanguage(code) ? code : DEFAULT_LANGUAGE;
  const words = next === DEFAULT_LANGUAGE ? {} : { ...await loadCatalogue(next), ...await organisationWords(next) };
  current = next; strings = words; version++;
  const root = document.documentElement;
  root.setAttribute('lang', next);
  root.setAttribute('dir', uiLanguage().rtl ? 'rtl' : 'ltr');
  try { localStorage.setItem(KEY, next); } catch { /* ignore */ }
  listeners.forEach((l) => l());
}

const subscribe = (l: () => void) => { listeners.add(l); return () => { listeners.delete(l); }; };
/** Call at the top of the app so a language change redraws everything. */
export const useLanguageVersion = () => useSyncExternalStore(subscribe, () => version);
export const t = tx;
