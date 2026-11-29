import { useEffect, useState } from 'react';
import { api, errText } from '../api';
import { PageTip, Tip } from '../components/Tip';
import { cleanPrefs, TEXT_SIZES, THEMES, UiPrefs } from '../prefs';

/** Administrator: the look and tips everyone starts with. Each person can still change their own under "Display & help". */
export default function Appearance() {
  const [d, setD] = useState<UiPrefs | null>(null);
  const [people, setPeople] = useState(0);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = () => api<any>('/api/admin/appearance').then((r) => { setD(cleanPrefs(r.defaults)); setPeople(r.personalChoices); }).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);

  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/admin/appearance', { method: 'PUT', body: d }); setMsg('Saved. People who have not chosen their own look get it the next time a page loads.'); } catch (e) { setError(errText(e)); }
  };
  const resetAll = async () => {
    setError(null); setMsg(null);
    try { const r = await api<any>('/api/admin/appearance/reset-everyone', { body: {} }); setMsg(`${r.cleared} personal choice(s) cleared – everyone now has these settings.`); load(); } catch (e) { setError(errText(e)); }
  };

  if (!d) return <div className="card">{error ? <div className="error" role="alert">{error}</div> : <p>Loading…</p>}</div>;
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>Look &amp; tips</h1><p className="muted">The look and help everyone starts with. Each person can change their own any time with <strong>Display &amp; help</strong> in the top bar.</p></div>
      <PageTip id="admin-appearance">Choose <strong>Automatic</strong> if you are not sure – BrightHMS then follows each computer's own light or dark setting.</PageTip>
      <section className="card stack">
        <h2>Starting look<Tip>Used by anyone who has not picked their own look. Changing it never overrides someone's own choice.</Tip></h2>
        <div className="theme-choices wide-choices" role="radiogroup" aria-label="Starting look">
          {THEMES.map((t) => (
            <label key={t.id} className="theme-choice">
              <input type="radio" name="dtheme" checked={d.theme === t.id} onChange={() => setD({ ...d, theme: t.id })} />
              <span className={`theme-swatch sw-${t.id}`} aria-hidden="true"><span className="a" /><span className="b" /><span className="c" /></span>
              {t.name}<span className="hint">{t.about}</span>
            </label>
          ))}
        </div>
        <fieldset className="plain-fieldset">
          <legend>Starting text size</legend>
          <div className="seg narrow-seg">
            {TEXT_SIZES.map((s, i) => (
              <label key={s.id} className={`t${i + 1}`}><input type="radio" name="dsize" checked={d.textSize === s.id} onChange={() => setD({ ...d, textSize: s.id })} />{s.name}</label>
            ))}
          </div>
        </fieldset>
        <label className="switch-row narrow-row">
          <span>Tips on for new users<Tip>The small <strong>?</strong> bubbles and the tips at the top of pages. Helpful while people learn BrightHMS; experienced staff can switch them off for themselves.</Tip></span>
          <input type="checkbox" role="switch" className="switch" checked={d.tips} onChange={(e) => setD({ ...d, tips: e.target.checked })} />
        </label>
        {error && <div className="error" role="alert">{error}</div>}
        {msg && <p className="ok-text" role="status">{msg}</p>}
        <div className="row"><button className="btn btn-primary" onClick={save}>Save</button></div>
      </section>
      <section className="card stack">
        <h2>Personal choices</h2>
        <p>{people === 0 ? 'Nobody has chosen their own look yet.' : `${people} person(s) have chosen their own look or tips.`}</p>
        {people > 0 && <div className="row"><button className="btn btn-light" onClick={resetAll}>Give everyone the starting look</button></div>}
        <p className="hint">This clears personal choices once; people can choose again afterwards.</p>
      </section>
    </div>
  );
}
