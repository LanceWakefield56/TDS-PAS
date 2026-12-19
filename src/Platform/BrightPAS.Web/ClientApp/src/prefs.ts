// Display preferences (0.38.0): theme, text size and tips. Saved per person on the server; the last choice is kept in
// this browser too, so the sign-in page already looks the way the person left it. Applied as attributes on <html>
// (never inline styles – the content security policy forbids them).
// 0.43.0: language too (empty = the organisation's starting language).
import { isLanguage } from './i18n';
export type Theme = 'auto' | 'light' | 'dark' | 'bold';
export type TextSize = 'normal' | 'large' | 'larger';
export interface UiPrefs { theme: Theme; textSize: TextSize; tips: boolean; language?: string | null }

export const THEMES: { id: Theme; name: string; about: string }[] = [
  { id: 'auto', name: 'Automatic', about: 'Light or dark, following this computer\'s setting.' },
  { id: 'light', name: 'Light', about: 'Calm blue and white (the usual look).' },
  { id: 'dark', name: 'Dark', about: 'Easier on the eyes in a dim theatre or at night.' },
  { id: 'bold', name: 'Bold', about: 'Strongest contrast and heavier text, for bright rooms or low vision.' },
];
export const TEXT_SIZES: { id: TextSize; name: string }[] = [{ id: 'normal', name: 'Normal' }, { id: 'large', name: 'Large' }, { id: 'larger', name: 'Larger' }];

const KEY = 'pas.ui';
export const DEFAULT_PREFS: UiPrefs = { theme: 'auto', textSize: 'normal', tips: true };

export function isTheme(v: unknown): v is Theme { return v === 'auto' || v === 'light' || v === 'dark' || v === 'bold'; }
export function isTextSize(v: unknown): v is TextSize { return v === 'normal' || v === 'large' || v === 'larger'; }

export function cleanPrefs(p: Partial<UiPrefs> | null | undefined): UiPrefs {
  return { theme: isTheme(p?.theme) ? p!.theme : DEFAULT_PREFS.theme, textSize: isTextSize(p?.textSize) ? p!.textSize : DEFAULT_PREFS.textSize, tips: typeof p?.tips === 'boolean' ? p.tips : DEFAULT_PREFS.tips, language: isLanguage(p?.language) ? p!.language : undefined };
}

export function storedPrefs(): UiPrefs {
  try { return cleanPrefs(JSON.parse(localStorage.getItem(KEY) ?? 'null')); } catch { return DEFAULT_PREFS; }
}

export function applyPrefs(p: UiPrefs) {
  const root = document.documentElement;
  root.setAttribute('data-theme', p.theme);
  root.setAttribute('data-text', p.textSize);
  root.setAttribute('data-tips', p.tips ? 'on' : 'off');
  try { localStorage.setItem(KEY, JSON.stringify(p)); } catch { /* private browsing */ }
}

/** Page tips someone has closed with "Got it" (kept in this browser, per person). */
const dismissedKey = (user: string) => `pas.tips.dismissed.${user}`;
export function dismissedTips(user: string): string[] {
  try { const v = JSON.parse(localStorage.getItem(dismissedKey(user)) ?? '[]'); return Array.isArray(v) ? v.filter((x) => typeof x === 'string') : []; } catch { return []; }
}
export function dismissTip(user: string, id: string) {
  try { localStorage.setItem(dismissedKey(user), JSON.stringify([...new Set([...dismissedTips(user), id])])); } catch { /* ignore */ }
}
export function resetTips(user: string) { try { localStorage.removeItem(dismissedKey(user)); } catch { /* ignore */ } }
