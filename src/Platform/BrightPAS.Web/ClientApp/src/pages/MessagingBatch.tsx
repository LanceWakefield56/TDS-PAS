import { useEffect, useState } from 'react';
import { api, errText, nzDateTime } from '../api';
import Modal from '../components/Modal';
import { FORMAT_LABEL, MsgNav } from '../components/MsgShared';
import { PageTip, Tip } from '../components/Tip';
import { tx } from '../i18n';

type Job = { id: string; name: string; sourceKind: string; connectionInterfaceId: string | null; sqlText: string | null; folderPath: string | null; fileFormat: string; mappingId: string | null; destinationInterfaceId: string; oneFile: boolean; everyMinutes: number | null; dailyAt: string | null; isActive: boolean; nextRunAt: string | null; lastRunAt: string | null; lastStatus: string | null };
type Iface = { id: string; code: string; name: string; direction: string; transport: string; format: string };
type Map = { id: string; name: string; source: string; target: string };
type Run = { id: string; startedAt: string; rowsRead: number; rowsSent: number; rowsRejected: number; status: string; detail: string | null; startedBy: string };
type State = { jobs: Job[]; interfaces: Iface[]; mappings: Map[] };
const blank = { id: null as string | null, name: '', sourceKind: 'sql', connectionInterfaceId: '', sqlText: '', folderPath: '', fileFormat: 'Csv', mappingId: '', destinationInterfaceId: '', oneFile: false, everyMinutes: '', dailyAt: '02:00', isActive: true };

/** Messaging › Batch jobs (0.52.0, ADR 0069): scheduled extract–transform–load from a database or a folder of spreadsheets to any interface. */
export default function MessagingBatch() {
  const [s, setS] = useState<State | null>(null);
  const [edit, setEdit] = useState<typeof blank | null>(null);
  const [runs, setRuns] = useState<{ job: Job; list: Run[] } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [note, setNote] = useState<string | null>(null);
  const load = () => api<State>('/api/messaging/batch').then(setS).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);

  const save = async () => {
    if (!edit) return;
    setError(null);
    try {
      await api('/api/messaging/batch', { body: { ...edit, connectionInterfaceId: edit.connectionInterfaceId || null, mappingId: edit.mappingId || null, everyMinutes: edit.everyMinutes ? Number(edit.everyMinutes) : null, dailyAt: edit.dailyAt || null } });
      setEdit(null); await load();
    } catch (e) { setError(errText(e)); }
  };
  const run = async (j: Job) => {
    setError(null); setNote(null);
    try { const r = await api<Run>(`/api/messaging/batch/${j.id}/run`, { body: {} }); setNote(tx('{0}: {1} read, {2} sent, {3} rejected.', j.name, r.rowsRead, r.rowsSent, r.rowsRejected)); await load(); } catch (e) { setError(errText(e)); }
  };
  const history = async (j: Job) => { try { setRuns({ job: j, list: await api<Run[]>(`/api/messaging/batch/${j.id}/runs`) }); } catch (e) { setError(errText(e)); } };
  const open = (j?: Job) => { setError(null); setEdit(j ? { id: j.id, name: j.name, sourceKind: j.sourceKind, connectionInterfaceId: j.connectionInterfaceId ?? '', sqlText: j.sqlText ?? '', folderPath: j.folderPath ?? '', fileFormat: j.fileFormat, mappingId: j.mappingId ?? '', destinationInterfaceId: j.destinationInterfaceId, oneFile: j.oneFile, everyMinutes: j.everyMinutes?.toString() ?? '', dailyAt: j.dailyAt ?? '', isActive: j.isActive } : { ...blank }); };
  const name = (id: string | null) => s?.interfaces.find((i) => i.id === id)?.name ?? '—';

  return (
    <div className="stack-lg">
      <MsgNav />
      <div className="page-head"><h1>{tx('Batch jobs')}</h1><p className="muted">{tx('Copy rows on a schedule: from another database or a folder of spreadsheets, through a mapping, to any interface.')}</p></div>
      <PageTip id="msg-batch">{tx('Like an SSIS package: extract, transform, load. Each row becomes a JSON object for the mapping. Rows that fail the mapping are listed in the run history; the rest carry on.')}</PageTip>
      {error && !edit && <div className="error" role="alert">{error}</div>}
      {note && <div className="ok-text" role="status">{note}</div>}
      {s && (
        <section className="card stack">
          <div className="row-between"><h2>{tx('Jobs')}</h2><button type="button" className="btn btn-primary" onClick={() => open()}>{tx('New batch job')}</button></div>
          <div tabIndex={0} role="region" aria-label={tx('Batch jobs')} className="table-wrap">
            <table>
              <thead><tr><th>{tx('Job')}</th><th>{tx('From')}</th><th>{tx('To')}</th><th>{tx('When')}</th><th>{tx('Last run')}</th><th></th></tr></thead>
              <tbody>{s.jobs.length === 0 ? <tr><td colSpan={6} className="muted">{tx('No batch jobs yet.')}</td></tr> : s.jobs.map((j) => (
                <tr key={j.id} className={j.isActive ? '' : 'muted'}>
                  <td>{j.name}</td>
                  <td>{j.sourceKind === 'sql' ? tx('Database: {0}', name(j.connectionInterfaceId)) : tx('Folder: {0}', j.folderPath ?? '')}</td>
                  <td>{name(j.destinationInterfaceId)}{j.oneFile && <> · {tx('one file')}</>}</td>
                  <td>{j.everyMinutes ? tx('Every {0} min', j.everyMinutes) : j.dailyAt ? tx('Daily at {0}', j.dailyAt) : tx('Only when run')}{j.nextRunAt && <div className="muted">{tx('Next {0}', nzDateTime(j.nextRunAt))}</div>}</td>
                  <td>{j.lastRunAt ? nzDateTime(j.lastRunAt) : '—'}<div className="muted">{j.lastStatus}</div></td>
                  <td className="row">
                    <button type="button" className="btn btn-light btn-small" onClick={() => open(j)}>{tx('Change')}</button>
                    <button type="button" className="btn btn-light btn-small" onClick={() => run(j)}>{tx('Run job now')}</button>
                    <button type="button" className="btn btn-light btn-small" onClick={() => history(j)}>{tx('History')}</button>
                  </td>
                </tr>
              ))}</tbody>
            </table>
          </div>
        </section>
      )}
      {edit && s && (
        <Modal title={edit.id ? tx('Change batch job') : tx('New batch job')} onClose={() => setEdit(null)} wide>
          <div className="stack">
            {error && <div className="error" role="alert">{error}</div>}
            <label htmlFor="bj-name">{tx('Name')}<input id="bj-name" value={edit.name} maxLength={100} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></label>
            <label htmlFor="bj-src">{tx('Rows come from')}
              <select id="bj-src" value={edit.sourceKind} onChange={(e) => setEdit({ ...edit, sourceKind: e.target.value })}>
                <option value="sql">{tx('Another database (SQL SELECT)')}</option><option value="folder">{tx('CSV or Excel files in a folder')}</option>
              </select>
            </label>
            {edit.sourceKind === 'sql' ? <>
              <label htmlFor="bj-conn">{tx('Database connection')}<Tip>{tx('Uses the connection of a SQL interface (set one up under Interfaces; it can be switched off).')}</Tip>
                <select id="bj-conn" value={edit.connectionInterfaceId} onChange={(e) => setEdit({ ...edit, connectionInterfaceId: e.target.value })}>
                  <option value="">{tx('Choose…')}</option>{s.interfaces.filter((i) => i.transport === 'SqlQuery' || i.transport === 'SqlWrite').map((i) => <option key={i.id} value={i.id}>{i.name}</option>)}
                </select>
              </label>
              <label htmlFor="bj-sql">{tx('SELECT query')}<textarea id="bj-sql" className="code" value={edit.sqlText} maxLength={4000} onChange={(e) => setEdit({ ...edit, sqlText: e.target.value })} /></label>
            </> : <>
              <label htmlFor="bj-folder">{tx('Folder')}<input id="bj-folder" value={edit.folderPath} maxLength={400} onChange={(e) => setEdit({ ...edit, folderPath: e.target.value })} /></label>
              <label htmlFor="bj-ff">{tx('File type')}<select id="bj-ff" value={edit.fileFormat} onChange={(e) => setEdit({ ...edit, fileFormat: e.target.value })}><option value="Csv">{tx(FORMAT_LABEL.Csv)}</option><option value="Xlsx">{tx(FORMAT_LABEL.Xlsx)}</option></select></label>
            </>}
            <label htmlFor="bj-map">{tx('Mapping (optional)')}<Tip>{tx('A live mapping from JSON. Without one, each row is sent as JSON.')}</Tip>
              <select id="bj-map" value={edit.mappingId} onChange={(e) => setEdit({ ...edit, mappingId: e.target.value })}>
                <option value="">{tx('None')}</option>{s.mappings.filter((m) => m.source === 'Json').map((m) => <option key={m.id} value={m.id}>{m.name} ({FORMAT_LABEL[m.target] ?? m.target})</option>)}
              </select>
            </label>
            <label htmlFor="bj-dest">{tx('Rows go to')}
              <select id="bj-dest" value={edit.destinationInterfaceId} onChange={(e) => setEdit({ ...edit, destinationInterfaceId: e.target.value })}>
                <option value="">{tx('Choose…')}</option>{s.interfaces.filter((i) => i.direction === 'Outbound' && i.transport !== 'Monitored').map((i) => <option key={i.id} value={i.id}>{i.name} ({FORMAT_LABEL[i.format] ?? i.format})</option>)}
              </select>
            </label>
            <label htmlFor="bj-one" className="check"><input id="bj-one" type="checkbox" checked={edit.oneFile} onChange={(e) => setEdit({ ...edit, oneFile: e.target.checked })} /> {tx('All rows in one file (CSV or Excel destination)')}</label>
            <div className="row">
              <label htmlFor="bj-every">{tx('Every (minutes)')}<input id="bj-every" type="number" min={5} value={edit.everyMinutes} onChange={(e) => setEdit({ ...edit, everyMinutes: e.target.value })} /></label>
              <label htmlFor="bj-daily">{tx('or daily at')}<input id="bj-daily" type="time" value={edit.dailyAt} onChange={(e) => setEdit({ ...edit, dailyAt: e.target.value })} /></label>
            </div>
            <label htmlFor="bj-on" className="check"><input id="bj-on" type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} /> {tx('Runs on its schedule')}</label>
            <div><button type="button" className="btn btn-primary" onClick={save}>{tx('Save batch job')}</button></div>
          </div>
        </Modal>
      )}
      {runs && (
        <Modal title={tx('History: {0}', runs.job.name)} onClose={() => setRuns(null)} wide>
          <div tabIndex={0} role="region" aria-label={tx('Run history')} className="table-wrap">
            <table>
              <thead><tr><th>{tx('Started')}</th><th>{tx('By')}</th><th>{tx('Read')}</th><th>{tx('Sent')}</th><th>{tx('Rejected')}</th><th>{tx('Result')}</th></tr></thead>
              <tbody>{runs.list.map((r) => <tr key={r.id}><td>{nzDateTime(r.startedAt)}</td><td>{r.startedBy}</td><td>{r.rowsRead}</td><td>{r.rowsSent}</td><td>{r.rowsRejected}</td><td>{tx(r.status)}{r.detail && <pre className="small">{r.detail}</pre>}</td></tr>)}</tbody>
            </table>
          </div>
        </Modal>
      )}
    </div>
  );
}
