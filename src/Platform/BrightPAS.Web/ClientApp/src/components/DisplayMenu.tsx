import { useEffect, useRef, useState } from 'react';
import { useSession } from '../App';
import { api, errText } from '../api';
import { applyPrefs, cleanPrefs, resetTips, TEXT_SIZES, THEMES, UiPrefs } from '../prefs';
import { tx, uiLocale } from '../i18n';
import LanguagePicker from './LanguagePicker';

/** "Display & help" in the top bar: theme, text size and tips, saved for this person and applied straight away. */
export default function DisplayMenu() {
  const { me, refresh } = useSession();
  const [open, setOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const wrap = useRef<HTMLDivElement>(null);
  const [local, setLocal] = useState<UiPrefs | null>(null); // shows a choice at once, before the server answers
  const prefs = local ?? cleanPrefs(me?.ui);

  useEffect(() => {
    if (!open) return;
    const away = (e: MouseEvent) => { if (!wrap.current?.contains(e.target as Node)) setOpen(false); };
    const esc = (e: KeyboardEvent) => { if (e.key === 'Escape') { setOpen(false); wrap.current?.querySelector<HTMLButtonElement>('.top-btn')?.focus(); } };
    document.addEventListener('mousedown', away); document.addEventListener('keydown', esc);
    return () => { document.removeEventListener('mousedown', away); document.removeEventListener('keydown', esc); };
  }, [open]);

  const save = async (change: Partial<UiPrefs>) => {
    const next = { ...prefs, language: prefs.language ?? uiLocale(), ...change };
    applyPrefs(next); // instant
    setLocal(next);
    setError(null); setSaved(false);
    try { await api('/api/me/preferences', { method: 'PUT', body: next }); await refresh(); setSaved(true); } catch (e) { setError(errText(e)); }
  };

  return (
    <div className="prefs-wrap" ref={wrap}>
      <button type="button" className="top-btn" aria-expanded={open} aria-controls="prefs-panel" onClick={() => setOpen(!open)}>
        <span aria-hidden="true">◐</span><span className="lbl">{tx('Display & help')}</span>
      </button>
      {open && (
        <div className="prefs-panel" id="prefs-panel" role="group" aria-label={tx('Display and help')}>
          <h2>{tx('Display & help')}</h2>
          <LanguagePicker onChange={(code) => save({ language: code })} />
          <fieldset>
            <legend>{tx('Look')}</legend>
            <div className="theme-choices">
              {THEMES.map((t) => (
                <label key={t.id} className="theme-choice" title={tx(t.about)}>
                  <input type="radio" name="theme" value={t.id} checked={prefs.theme === t.id} onChange={() => save({ theme: t.id })} />
                  <span className={`theme-swatch sw-${t.id}`} aria-hidden="true"><span className="a" /><span className="b" /><span className="c" /></span>
                  {tx(t.name)}
                </label>
              ))}
            </div>
            <p className="hint">{tx(THEMES.find((t) => t.id === prefs.theme)?.about ?? '')}</p>
          </fieldset>
          <fieldset>
            <legend>{tx('Text size')}</legend>
            <div className="seg">
              {TEXT_SIZES.map((s, i) => (
                <label key={s.id} className={`t${i + 1}`}>
                  <input type="radio" name="textSize" value={s.id} checked={prefs.textSize === s.id} onChange={() => save({ textSize: s.id })} />{tx(s.name)}
                </label>
              ))}
            </div>
          </fieldset>
          <label className="switch-row">
            <span>{tx('Show tips')}{' '}<span className="hint">{tx('– the')}{' '}<strong>?</strong>{' '}{tx('bubbles and page tips')}</span></span>
            <input type="checkbox" role="switch" className="switch" checked={prefs.tips} onChange={(e) => save({ tips: e.target.checked })} />
          </label>
          {prefs.tips && <button type="button" className="btn btn-link" onClick={() => { resetTips(me?.userName ?? ''); window.dispatchEvent(new Event('pas:tips-reset')); }}>{tx('Show page tips I closed again')}</button>}
          <p className="hint">{tx('Press')}{' '}<strong>{tx('Ctrl + K')}</strong>{' '}{tx('on any page to jump to a screen by typing its name.')}</p>
          {error && <div className="error" role="alert">{error}</div>}
          {saved && <p className="hint" role="status">{tx('Saved for your account – it follows you to any computer.')}</p>}
        </div>
      )}
    </div>
  );
}
