import { LANGUAGES, setLanguage, tx, uiLanguage, uiLocale } from '../i18n';

/** 0.43.0: choose the language. Names are shown in their own language so anyone can find theirs. */
export default function LanguagePicker({ onChange, compact }: { onChange?: (code: string) => void; compact?: boolean }) {
  return (
    <label className={compact ? 'lang-pick compact' : 'lang-pick'}>
      <span className={compact ? 'sr-only' : undefined}>{tx('Language')}</span>
      <select value={uiLocale()} onChange={async (e) => { await setLanguage(e.target.value); onChange?.(e.target.value); }}>
        {LANGUAGES.map((l) => <option key={l.code} value={l.code} lang={l.code}>{l.name}{l.name === l.english ? '' : ` – ${l.english}`}</option>)}
      </select>
    </label>
  );
}

/** Shown while a machine-drafted language is in use. */
export function DraftLanguageNote() {
  if (!uiLanguage().draft) return null;
  return <p className="lang-draft" role="note">{tx('Machine translation – not yet checked by a translator. Check anything important in English.')}</p>;
}
