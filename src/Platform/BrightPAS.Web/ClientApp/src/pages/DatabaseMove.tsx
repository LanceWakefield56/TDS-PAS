import { useEffect, useState } from 'react';
import { api, ApiError, errText, nzDateTime } from '../api';
import { PageTip, Tip } from '../components/Tip';

interface Job { state: 'Idle' | 'Running' | 'Copied' | 'Failed' | 'Switched'; step: string | null; startedAt: string | null; finishedAt: string | null; startedBy: string | null;
  targetProvider: string | null; targetDescription: string | null; tablesDone: number; tablesTotal: number; rowsCopied: number; error: string | null; tables: { table: string; source: number; target: number; match: boolean }[] }
interface Status { current: string; provider: string; job: Job }
interface Check { ok: boolean; errors: string[]; serverVersion: string | null; databaseExists: boolean; empty: boolean; summary: string | null }

const blank = { provider: 'SqlServer', server: '', port: '', database: 'BrightPAS', windowsSignIn: true, userName: '', password: '', trustServerCertificate: false, connectionString: '' };

/**
 * Move the database to another SQL Server, or to PostgreSQL. Four steps: where to, copy, check, switch.
 * The old database is never changed, so going back is always possible.
 */
export default function DatabaseMove() {
  const [s, setS] = useState<Status | null>(null);
  const [t, setT] = useState(blank);
  const [advanced, setAdvanced] = useState(false);
  const [check, setCheck] = useState<Check | null>(null);
  const [busy, setBusy] = useState(false);
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [done, setDone] = useState<string | null>(null);

  const load = () => api<Status>('/api/admin/database').then(setS).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);
  useEffect(() => {
    if (s?.job.state !== 'Running') return;
    const id = setInterval(load, 2000);
    return () => clearInterval(id);
  }, [s?.job.state]);

  const body = () => ({ ...t, port: t.port ? Number(t.port) : null, connectionString: advanced ? t.connectionString : null, windowsSignIn: t.provider === 'SqlServer' && t.windowsSignIn });
  const run = async (f: () => Promise<void>) => { setBusy(true); setError(null); try { await f(); } catch (e) { setError(errText(e)); } finally { setBusy(false); } };
  const test = () => run(async () => { setCheck(null); try { setCheck(await api<Check>('/api/admin/database/test', { body: body() })); } catch (e) { if (e instanceof ApiError && e.body?.errors) setCheck(e.body as Check); else throw e; } });
  const copy = () => run(async () => { await api('/api/admin/database/copy', { body: body() }); setCheck(null); await load(); });
  const cancel = () => run(async () => { await api('/api/admin/database/cancel', { body: {} }); await load(); });
  const doSwitch = () => run(async () => { await api('/api/admin/database/switch', { body: { confirm } }); setDone('Switched. BrightPAS is restarting on the new database – this page will reload in a few seconds.'); setTimeout(() => window.location.reload(), 8000); await load(); });

  if (!s) return <div className="card">{error ? <div className="error" role="alert">{error}</div> : <p>Loading…</p>}</div>;
  const job = s.job;
  const pct = job.tablesTotal > 0 ? Math.round((job.tablesDone / job.tablesTotal) * 10) * 10 : 0;
  const set = (k: keyof typeof blank, v: string | boolean) => { setT({ ...t, [k]: v }); setCheck(null); };
  const pg = t.provider === 'PostgreSql';

  return (
    <div className="stack-lg">
      <div className="page-head">
        <h1>Move the database</h1>
        <p className="muted">Copy everything to another database server – a new SQL Server, or PostgreSQL – check it, then switch BrightPAS over. Your current database is never changed.</p>
      </div>
      <PageTip id="admin-database">Do this out of hours. While the copy runs, and until you switch or cancel, people can still look things up but cannot make changes – so nothing is left behind.</PageTip>
      <section className="card">
        <dl className="facts"><dt>Using now</dt><dd><strong>{s.current}</strong></dd></dl>
      </section>

      <ol className="db-steps">
        <li>
          <section className="card stack">
            <h2>Where to<Tip>Ask your IT support for the server name and an account that may create a database. The new database must be empty – BrightPAS never overwrites one.</Tip></h2>
            <div className="theme-choices wide-choices" role="radiogroup" aria-label="Database server type">
              <label className="theme-choice"><input type="radio" name="prov" checked={!pg} onChange={() => set('provider', 'SqlServer')} disabled={job.state === 'Running'} />Microsoft SQL Server<span className="hint">Another server, or a newer version. Built exactly as Setup builds it.</span></label>
              <label className="theme-choice"><input type="radio" name="prov" checked={pg} onChange={() => set('provider', 'PostgreSql')} disabled={job.state === 'Running'} />PostgreSQL <span className="badge">preview</span><span className="hint">Version 14 or later. Run the test robot on it before real patients.</span></label>
            </div>
            {!advanced ? (
              <div className="grid">
                <label>Server<input value={t.server} onChange={(e) => set('server', e.target.value)} placeholder={pg ? 'e.g. pg01.tds.local' : 'e.g. SQL02\\BRIGHTPAS'} autoComplete="off" /></label>
                <label><span className="label-text">Port<Tip>Leave empty for the usual port ({pg ? '5432' : '1433'}).</Tip></span><input aria-label="Port" value={t.port} inputMode="numeric" onChange={(e) => set('port', e.target.value.replace(/\D/g, ''))} /></label>
                <label>Database name<input value={t.database} onChange={(e) => set('database', e.target.value)} autoComplete="off" /></label>
                {!pg && <label className="check"><input type="checkbox" checked={t.windowsSignIn} onChange={(e) => set('windowsSignIn', e.target.checked)} /> Sign in as the BrightPAS website's Windows account</label>}
                {(pg || !t.windowsSignIn) && <>
                  <label>User name<input value={t.userName} onChange={(e) => set('userName', e.target.value)} autoComplete="off" /></label>
                  <label>Password<input type="password" value={t.password} onChange={(e) => set('password', e.target.value)} autoComplete="new-password" /></label>
                </>}
                {!pg && <label className="check"><input type="checkbox" checked={t.trustServerCertificate} onChange={(e) => set('trustServerCertificate', e.target.checked)} /> Trust the server's own certificate (test servers only)</label>}
              </div>
            ) : (
              <label>Connection string<textarea className="mono short" value={t.connectionString} onChange={(e) => set('connectionString', e.target.value)} spellCheck={false} /></label>
            )}
            <button type="button" className="btn btn-link" onClick={() => { setAdvanced(!advanced); setCheck(null); }}>{advanced ? 'Fill in the fields instead' : 'I have a connection string (IT experts)'}</button>
            <div className="row"><button className="btn btn-light" disabled={busy || job.state === 'Running'} onClick={test}>Test the connection</button></div>
            {check && (check.ok
              ? <p className="ok-text" role="status">✓ {check.summary} <span className="muted small">({check.serverVersion})</span></p>
              : <div className="error" role="alert">{check.errors.join(' ')}</div>)}
          </section>
        </li>
        <li>
          <section className="card stack">
            <h2>Copy</h2>
            {job.state === 'Running' ? (
              <div className="stack" aria-live="polite">
                <p><strong>{job.step}</strong> – {job.tablesDone} of {job.tablesTotal || '…'} tables, {job.rowsCopied.toLocaleString('en-NZ')} rows so far.</p>
                <div className="progress" role="progressbar" aria-valuemin={0} aria-valuemax={100} aria-valuenow={pct} aria-label="Copy progress"><span className={`w${pct}`} /></div>
                <p className="hint">You can leave this page; the copy carries on. Changes are paused until you switch or cancel.</p>
              </div>
            ) : (
              <>
                <p>Copies every table to the new database. A typical clinic database takes a few minutes.</p>
                <div className="row"><button className="btn btn-primary" disabled={busy || !check?.ok || job.state === 'Copied' || job.state === 'Switched'} onClick={copy}>Copy now</button></div>
                {!check?.ok && job.state !== 'Copied' && <p className="hint">Test the connection first.</p>}
              </>
            )}
            {job.state === 'Failed' && <div className="error" role="alert">The copy stopped: {job.error} Your current database is unchanged and BrightPAS carries on with it.</div>}
          </section>
        </li>
        <li>
          <section className="card stack">
            <h2>Check</h2>
            {job.tables.length === 0 ? <p className="muted">After the copy, BrightPAS counts the rows in every table in both databases.</p> : (
              <>
                <p className={job.tables.every((x) => x.match) ? 'ok-text' : 'error'}>
                  {job.tables.every((x) => x.match) ? `✓ All ${job.tables.length} tables match – ${job.rowsCopied.toLocaleString('en-NZ')} rows copied to ${job.targetDescription}.` : 'Some tables do not match. Do not switch.'}
                </p>
                <details><summary>Show every table</summary>
                  <div className="table-scroll" tabIndex={0} role="region" aria-label="Row counts per table">
                    <table className="results"><thead><tr><th>Table</th><th className="money">Now</th><th className="money">New database</th><th>Same</th></tr></thead>
                      <tbody>{job.tables.map((x) => <tr key={x.table}><td>{x.table}</td><td className="money">{x.source}</td><td className="money">{x.target}</td><td>{x.match ? '✓' : '✗'}</td></tr>)}</tbody></table>
                  </div>
                </details>
                {job.finishedAt && <p className="hint">Copied {nzDateTime(job.finishedAt)} by {job.startedBy}.</p>}
              </>
            )}
          </section>
        </li>
        <li>
          <section className="card stack">
            <h2>Switch<Tip>BrightPAS writes the new connection to appsettings.Database.json in the website folder and restarts (about 10 seconds). To go back, delete that file and recycle the BrightPAS site in IIS.</Tip></h2>
            {job.state === 'Copied' ? (
              <>
                <p>Everyone keeps working on the new database after the restart. The old database is left as it is, as a fallback.</p>
                <label className="narrow-row">Type SWITCH to confirm<input value={confirm} onChange={(e) => setConfirm(e.target.value)} autoComplete="off" /></label>
                <div className="row">
                  <button className="btn btn-primary" disabled={busy || confirm.trim() !== 'SWITCH'} onClick={doSwitch}>Switch BrightPAS to the new database</button>
                  <button className="btn btn-light" disabled={busy} onClick={cancel}>Cancel – keep using the current database</button>
                </div>
              </>
            ) : job.state === 'Switched' ? <p className="ok-text" role="status">{done ?? job.step}</p>
              : job.state === 'Failed' ? <div className="row"><button className="btn btn-light" disabled={busy} onClick={cancel}>Clear and start again</button></div>
              : <p className="muted">Available once the copy has finished and every table matches.</p>}
          </section>
        </li>
      </ol>
      {error && <div className="error" role="alert">{error}</div>}
    </div>
  );
}
