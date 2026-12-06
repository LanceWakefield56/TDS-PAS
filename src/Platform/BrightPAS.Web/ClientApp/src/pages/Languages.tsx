import { useEffect, useMemo, useState } from 'react';
import { api, errText } from '../api';
import { PageTip, Tip } from '../components/Tip';
import { builtInWords, LANGUAGES, tx } from '../i18n';

type Words = Record<string, string>;
const HEAD = ['English', 'Machine draft', 'Translation'];

/** RFC 4180 CSV (quotes, commas and new lines inside quotes). */
export function parseCsv(text: string): string[][] {
  const rows: string[][] = []; let row: string[] = []; let cell = ''; let quoted = false;
  const s = text.replace(/^﻿/, '');
  for (let i = 0; i < s.length; i++) {
    const c = s[i];
    if (quoted) {
      if (c === '"' && s[i + 1] === '"') { cell += '"'; i++; } else if (c === '"') quoted = false; else cell += c;
    } else if (c === '"') quoted = true;
    else if (c === ',') { row.push(cell); cell = ''; }
    else if (c === '\n' || c === '\r') { if (c === '\r' && s[i + 1] === '\n') i++; row.push(cell); rows.push(row); row = []; cell = ''; }
    else cell += c;
  }
  if (cell !== '' || row.length > 0) { row.push(cell); rows.push(row); }
  return rows.filter((r) => r.some((x) => x !== ''));
}
const csvCell = (v: string) => /[",\r\n]/.test(v) || /^[=+\-@]/.test(v) ? `"${(/^[=+\-@]/.test(v) ? "'" : '') + v.replace(/"/g, '""')}"` : v;

/**
 * Administration › Languages (0.43.0): how much of each language is translated, and the organisation's own translations –
 * download every screen text for a translator (opens in Excel), then upload the finished file. Their words win over the
 * machine drafts built into BrightPAS.
 */
export default function Languages() {
  const [counts, setCounts] = useState<Record<string, number>>({});
  const [keys, setKeys] = useState<string[]>([]);
  const [lang, setLang] = useState('fr-FR');
  const [draft, setDraft] = useState<Words>({});
  const [own, setOwn] = useState<Words>({});
  const [drafted, setDrafted] = useState<Record<string, number>>({});
  const [q, setQ] = useState('');
  const [edits, setEdits] = useState<Words>({});
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const loadCounts = () => api<any>('/api/admin/languages').then((r) => setCounts(r.counts ?? {})).catch((e) => setError(errText(e)));
  useEffect(() => {
    loadCounts();
    import('../i18n/keys.json').then((m) => setKeys(m.default as string[]));
    (async () => {
      const n: Record<string, number> = {};
      for (const l of LANGUAGES) n[l.code] = Object.keys(await builtInWords(l.code)).length;
      setDrafted(n);
    })();
  }, []);
  useEffect(() => {
    setEdits({}); setMsg(null);
    builtInWords(lang).then(setDraft);
    api<Words>(`/api/admin/languages/${lang}`).then(setOwn).catch((e) => setError(errText(e)));
  }, [lang]);

  const shown = useMemo(() => {
    const needle = q.trim().toLowerCase();
    if (!needle) return [];
    return keys.filter((k) => k.toLowerCase().includes(needle) || (draft[k] ?? '').toLowerCase().includes(needle) || (own[k] ?? '').toLowerCase().includes(needle)).slice(0, 50);
  }, [q, keys, draft, own]);

  const save = async (texts: Words) => {
    setError(null); setMsg(null);
    try {
      const r = await api<{ saved: number; removed: number }>(`/api/admin/languages/${lang}`, { method: 'PUT', body: { texts } });
      setMsg(tx('{0} translation(s) saved, {1} removed. People see them the next time they choose the language or reload the page.', r.saved, r.removed));
      setOwn(await api<Words>(`/api/admin/languages/${lang}`)); setEdits({}); loadCounts();
    } catch (e) { setError(errText(e)); }
  };

  const download = () => {
    const lines = [HEAD.join(','), ...keys.map((k) => [k, draft[k] ?? '', own[k] ?? ''].map(csvCell).join(','))];
    const blob = new Blob(['﻿' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a'); a.href = url; a.download = `BrightPAS-texts-${lang}.csv`; document.body.appendChild(a); a.click(); a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 10000);
  };

  const upload = async (file: File | undefined) => {
    if (!file) return;
    setError(null); setMsg(null);
    const rows = parseCsv(await file.text());
    if (rows.length === 0 || rows[0][0] !== HEAD[0] || rows[0][2] !== HEAD[2]) { setError(tx('This is not a BrightPAS texts file. Download one first, fill in the Translation column, then upload it.')); return; }
    const known = new Set(keys); const texts: Words = {};
    for (const r of rows.slice(1)) {
      const [en, , value = ''] = r;
      const clean = value.replace(/^'(?=[=+\-@])/, '');
      if (known.has(en) && clean.trim() !== (own[en] ?? '')) texts[en] = clean;
    }
    if (Object.keys(texts).length === 0) { setMsg(tx('Nothing has changed in that file.')); return; }
    await save(texts);
  };

  const pct = (n: number) => keys.length ? Math.min(100, Math.round(100 * n / keys.length)) : 0;
  const draftLang = LANGUAGES.find((l) => l.code === lang);

  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Languages')}</h1><p className="muted">{tx('Each person picks their language under Display & help; patients pick theirs at the top of their page.')}</p></div>
      <PageTip id="admin-languages">{tx('BrightPAS comes with machine drafts of the menus, sign-in and patient pages. Before using a language with patients, have a professional translator check it: download the texts, send the file to the translator, and upload the finished file here.')}</PageTip>
      <section className="card stack">
        <h2>{tx('How much is translated')}<Tip>{tx('Out of every text on every screen. Anything not translated shows in English.')}</Tip></h2>
        <div tabIndex={0} role="region" aria-label={tx('Languages and how much is translated')} className="table-wrap">
          <table>
            <thead><tr><th>{tx('Language')}</th><th>{tx('Machine draft')}</th><th>{tx('Your translations')}</th></tr></thead>
            <tbody>{LANGUAGES.filter((l) => l.code !== 'en-NZ').map((l) => (
              <tr key={l.code}><td lang={l.code}>{l.name}{l.name === l.english ? '' : ` – ${l.english}`}</td><td>{pct(drafted[l.code] ?? 0)}%</td><td>{counts[l.code] ?? 0} ({pct(counts[l.code] ?? 0)}%)</td></tr>
            ))}</tbody>
          </table>
        </div>
      </section>
      <section className="card stack">
        <h2>{tx('Translate')}</h2>
        <label className="narrow-row">{tx('Language')}
          <select value={lang} onChange={(e) => setLang(e.target.value)}>
            {LANGUAGES.filter((l) => l.code !== 'en-NZ').map((l) => <option key={l.code} value={l.code}>{l.name}{l.name === l.english ? '' : ` – ${l.english}`}</option>)}
          </select>
        </label>
        <div className="row">
          <button type="button" className="btn btn-light" onClick={download} disabled={keys.length === 0}>{tx('Download texts for a translator (CSV)')}</button>
          <label className="btn btn-light">{tx('Upload the translated file')}<input type="file" accept=".csv,text/csv" className="sr-only" onChange={(e) => { upload(e.target.files?.[0]); e.target.value = ''; }} /></label>
        </div>
        <label>{tx('Find a text')}<input value={q} onChange={(e) => setQ(e.target.value)} placeholder={tx('Type a few words, in English or in the translation')} /></label>
        {shown.length > 0 && (
          <div tabIndex={0} role="region" aria-label={tx('Matching texts')} className="table-wrap">
            <table>
              <thead><tr><th>{tx('English')}</th><th>{tx('Machine draft')}</th><th>{tx('Your translation')}</th></tr></thead>
              <tbody>{shown.map((k) => (
                <tr key={k}><td>{k}</td><td lang={lang}>{draft[k] ?? ''}</td>
                  <td><input lang={lang} dir={draftLang?.rtl ? 'rtl' : 'ltr'} aria-label={tx('Translation of: {0}', k)} value={edits[k] ?? own[k] ?? ''} onChange={(e) => setEdits({ ...edits, [k]: e.target.value })} /></td></tr>
              ))}</tbody>
            </table>
          </div>
        )}
        {error && <div className="error" role="alert">{error}</div>}
        {msg && <p className="ok-text" role="status">{msg}</p>}
        {Object.keys(edits).length > 0 && <div className="row"><button type="button" className="btn btn-primary" onClick={() => save(edits)}>{tx('Save translations')}</button></div>}
      </section>
    </div>
  );
}
