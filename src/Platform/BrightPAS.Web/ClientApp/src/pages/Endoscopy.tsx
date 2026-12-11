import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { addDays, api, errText, formatDate, nzDateTime, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import FileImport from '../components/FileImport';
import { tx } from '../i18n';

export const KIND: Record<string, string> = { Gastroscopy: 'Gastroscopy', Colonoscopy: 'Colonoscopy', FlexibleSigmoidoscopy: 'Flexible sigmoidoscopy', Bidirectional: 'Gastroscopy + colonoscopy' };
export const STATUS: Record<string, string> = { NotStarted: 'Not started', Planned: 'Planned', InProgress: 'In progress', Completed: 'Completed – to sign', Signed: 'Signed' };
const statusPill = (s: string) => s === 'Signed' ? 'pill green' : s === 'Completed' ? 'pill amber' : 'pill';

/** Endoscopy: today's list, pictures from the tower that need a patient, quality indicators and settings. */
export default function Endoscopy() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tab = params.get('tab') ?? 'today';
  const tabs: [string, string][] = [['today', "Today's list"], ...(can(Perm.EndoWrite) ? [['unmatched', 'Pictures to match'] as [string, string]] : []), ['nbsp', 'Bowel screening (NBSP)'], ['quality', 'Quality indicators'],
    ...(can(Perm.EndoManage) ? [['settings', 'Settings'] as [string, string]] : [])];
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Endoscopy')}</h1><p className="muted">{tx('Gastroscopy and colonoscopy reporting, pictures and video from the tower, patient reports and quality indicators.')}</p></div>
      <section className="card stack">
        <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={tab === k} className={tab === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{t}</button>)}</div>
        {tab === 'today' && <Today />}
        {tab === 'unmatched' && <Unmatched />}
        {tab === 'nbsp' && <Nbsp />}
        {tab === 'quality' && <Quality />}
        {tab === 'settings' && <Settings />}
      </section>
    </div>
  );
}

function Today() {
  const [date, setDate] = useState(todayIso());
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setRows(null); api<any[]>(`/api/endoscopy/today?date=${date}`).then(setRows).catch((e) => setError(errText(e))); }, [date]);
  return (
    <div className="stack">
      <div className="row"><label>{tx('Day')}<input type="date" value={date} onChange={(e) => setDate(e.target.value)} /></label>
        <button className="btn btn-light btn-small" onClick={() => setDate(addDays(date, -1))}>{tx('← Previous')}</button><button className="btn btn-light btn-small" onClick={() => setDate(addDays(date, 1))}>{tx('Next →')}</button></div>
      {error && <p className="error" role="alert">{error}</p>}
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No endoscopy booked on')}{' '}{formatDate(date)}.</p> : (
        <table className="results"><thead><tr><th>{tx('Time')}</th><th>{tx('Patient')}</th><th>{tx('Procedure')}</th><th>{tx('Report')}</th><th>{tx('Media')}</th></tr></thead>
          <tbody>{rows.map((r) => <tr key={r.bookingId}>
            <td>{r.start?.slice(0, 5)}<div className="small muted">{r.locationName}</div></td>
            <td><Link to={`/endoscopy/${r.bookingId}`}>{r.patientName}</Link><div className="small muted">{tx('NHI')}{' '}{r.nhi ?? '—'} · {r.mrn}</div></td>
            <td>{r.kind ? KIND[r.kind] : r.procedure}<div className="small muted">{r.endoscopist}{r.accession ? ` · ${r.accession}` : ''}</div></td>
            <td><span className={statusPill(r.status)}>{STATUS[r.status] ?? r.status}</span></td>
            <td className="small">{r.pictures}{' '}{tx('picture')}{r.pictures === 1 ? '' : 's'}{r.videos > 0 ? tx(' · {0} video{1}', r.videos, r.videos === 1 ? '' : 's') : ''}</td></tr>)}</tbody></table>)}
    </div>
  );
}

function Unmatched() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [today, setToday] = useState<any[]>([]);
  const [pick, setPick] = useState<Record<string, string>>({});
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = () => api<any[]>('/api/endoscopy/unmatched').then(setRows).catch((e) => setError(errText(e)));
  useEffect(() => { load(); api<any[]>(`/api/endoscopy/today?date=${todayIso()}`).then((t) => setToday(t.filter((x) => x.procedureId))).catch(() => undefined); }, []);
  const assign = async (id: string) => {
    setError(null); setMsg(null);
    try { await api(`/api/endoscopy/media/${id}/assign`, { body: { procedureId: pick[id] } }); setMsg(tx('Picture added to the procedure.')); load(); } catch (x) { setError(errText(x)); }
  };
  return (
    <div className="stack">
      <p className="hint">{tx('Pictures that arrived from a tower without a worklist entry (e.g. the patient was typed in on the tower). Check the picture and the tower\'s patient details, then choose the procedure.')}</p>
      {error && <p className="error" role="alert">{error}</p>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <FileImport url="/api/endoscopy/import" title={tx('Import DICOM files from the tower')} accept=".dcm,.dicom,.zip,application/dicom" onDone={load}
        hint={tx('When the tower could not reach BrightPAS: export the study from the tower or capture box to a USB stick (DICOM files, or a ZIP of them) and choose the files. Pictures and videos are filed to their procedure by accession number exactly as if the tower had sent them; anything unmatched appears below. A folder the tower saves to can also be watched automatically (Settings › Import folder).')} />
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('Nothing to match.')}</p> : (
        <div className="endo-gallery">{rows.map((m) => <figure key={m.id} className="endo-thumb">
          <img src={`/api/endoscopy/media/${m.id}`} alt={tx('From {0}', m.capturedBy)} />
          <figcaption className="small"><strong>{m.dicomPatientName || tx('(no name)')}</strong>{' '}{tx('· ID')}{' '}{m.dicomPatientId || '—'}<br />{nzDateTime(m.capturedAt)} · {m.capturedBy}
            <div className="row"><select aria-label={tx('Procedure')} value={pick[m.id] ?? ''} onChange={(e) => setPick({ ...pick, [m.id]: e.target.value })}><option value="">{tx('Choose today\'s procedure…')}</option>
              {today.map((t) => <option key={t.procedureId} value={t.procedureId}>{t.start?.slice(0, 5)} {t.patientName} – {KIND[t.kind] ?? t.procedure}</option>)}</select>
              <button className="btn btn-light btn-small" disabled={!pick[m.id]} onClick={() => assign(m.id)}>{tx('Add')}</button></div></figcaption></figure>)}</div>)}
    </div>
  );
}

function Nbsp() {
  const { can } = useSession();
  const [to, setTo] = useState(todayIso());
  const [from, setFrom] = useState(addDays(todayIso(), -90));
  const [only, setOnly] = useState(true);
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setRows(null); api<any[]>(`/api/endoscopy/nbsp?from=${from}&to=${to}`).then(setRows).catch((e) => setError(errText(e))); }, [from, to]);
  const ok = rows?.filter((r) => r.problems.length === 0).length ?? 0;
  return (
    <div className="stack">
      <p className="hint">{tx('Screening colonoscopies (procedures marked National Bowel Screening Programme) with the endoscopy dataset for the programme. Fix the problems shown, then download the extract (encrypted CSV) for upload to the screening system. Field layout to be confirmed with the NBSP/National Screening Unit.')}</p>
      <div className="row"><label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label><label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
        <label className="check"><input type="checkbox" checked={only} onChange={(e) => setOnly(e.target.checked)} />{' '}{tx('Only complete procedures')}</label>
        {can(Perm.EndoSign) && <ExportButton label={tx('Download NBSP extract')} path="/api/endoscopy/nbsp/extract" body={{ from, to, onlyComplete: only }} disabled={!rows || (only ? ok : rows.length) === 0} />}</div>
      {error && <p className="error" role="alert">{error}</p>}
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No NBSP procedures in this range.')}</p> : <>
        <p>{rows.length}{' '}{tx('procedure(s);')}{' '}{ok}{' '}{tx('complete.')}</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('NBSP procedures (scrolls sideways)')}><table className="results compact">
          <thead><tr><th>{tx('Date')}</th><th>{tx('Accession')}</th><th>{tx('NBSP no.')}</th><th>{tx('Endoscopist')}</th><th>{tx('Caecum')}</th><th>{tx('BBPS')}</th><th>{tx('Withdrawal')}</th><th>{tx('Polyps (removed/retrieved)')}</th><th>{tx('Adenomas (advanced)')}</th><th>{tx('Cancer')}</th><th>{tx('Exported')}</th><th>{tx('Problems')}</th></tr></thead>
          <tbody>{rows.map((r) => <tr key={r.procedureId}><td>{formatDate(r.date)}</td><td>{r.accession}</td><td>{r.nbspNumber ?? '—'}</td><td>{r.endoscopist}</td><td>{r.caecumReached ? tx('Yes') : tx('No')}</td>
            <td>{r.bbps ?? '—'}{r.bbps != null && !r.adequatePrep ? tx(' (inadequate)') : ''}</td><td>{r.withdrawalMinutes != null ? tx('{0} min', r.withdrawalMinutes) : '—'}</td>
            <td>{r.polypsSeen} ({r.polypsRemoved}/{r.polypsRetrieved}){r.largestPolypMm ? tx(', max {0} mm', r.largestPolypMm) : ''}</td><td>{r.adenomas} ({r.advancedAdenomas})</td>
            <td>{r.cancerConfirmed ? tx('Confirmed') : r.cancerSuspected ? 'Suspected' : 'No'}</td><td className="small">{r.exportedAt ? nzDateTime(r.exportedAt) : '—'}</td>
            <td className="small">{r.problems.length === 0 ? <span className="ok-text">{tx('Complete')}</span> : <span className="error-text">{r.problems.join('; ')}</span>}</td></tr>)}</tbody></table></div></>}
    </div>
  );
}

const pct = (v: number | null | undefined) => v == null ? '—' : `${v}%`;
const min = (v: number | null | undefined) => v == null ? '—' : `${v} min`;

function Quality() {
  const { can } = useSession();
  const [to, setTo] = useState(todayIso());
  const [from, setFrom] = useState(addDays(todayIso(), -365));
  const [d, setD] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [edit, setEdit] = useState<any>(null);
  const load = () => api(`/api/endoscopy/kpis?from=${from}&to=${to}`).then(setD).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, [from, to]); // eslint-disable-line react-hooks/exhaustive-deps
  const t = d?.targets;
  const cell = (v: number | null, target: number, higherBetter = true) => <td className={v == null ? '' : (higherBetter ? v >= target : v <= target) ? 'ok-text' : 'error-text'}>{pct(v)}</td>;
  return (
    <div className="stack">
      <div className="row"><label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label><label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label></div>
      {error && <p className="error" role="alert">{error}</p>}
      {!d ? <p>{tx('Loading…')}</p> : <>
        <h2>{tx('Colonoscopy')}</h2>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Colonoscopy indicators (scrolls sideways)')}><table className="results compact">
          <thead><tr><th>{tx('Endoscopist')}</th><th>{tx('Number')}</th><th>{tx('Caecal intubation (≥')}{t.caecalIntubation}%)</th><th>{tx('Adenoma detection (≥')}{t.adr}%)</th><th>{tx('Serrated detection')}</th><th>{tx('Polyp detection')}</th>
            <th>{tx('Median withdrawal, no polypectomy (≥')}{t.withdrawalMinutes}{' '}{tx('min)')}</th><th>{tx('Withdrawal ≥ 6 min')}</th><th>{tx('Polyp retrieval (≥')}{t.retrieval}%)</th><th>{tx('Adequate prep (≥')}{t.adequatePrep}%)</th>
            <th>{tx('Moderate/severe discomfort (≤')}{t.comfortPoor}%)</th><th>{tx('Rectal retroflexion')}</th><th>{tx('Complications')}</th></tr></thead>
          <tbody>{d.rows.map((r: any) => <tr key={r.endoscopist} className={r.endoscopist === 'All endoscopists' ? 'strong' : ''}><td>{r.endoscopist}</td><td>{r.colonoscopies}</td>
            {cell(r.caecalIntubation, t.caecalIntubation)}{cell(r.adr, t.adr)}<td>{pct(r.ssldr)}</td><td>{pct(r.pdr)}</td>
            <td className={r.medianWithdrawal == null ? '' : r.medianWithdrawal >= t.withdrawalMinutes ? 'ok-text' : 'error-text'}>{min(r.medianWithdrawal)}</td><td>{pct(r.withdrawalOver6)}</td>
            {cell(r.retrieval, t.retrieval)}{cell(r.adequatePrep, t.adequatePrep)}{cell(r.comfortPoor, t.comfortPoor, false)}<td>{pct(r.rectalRetroflexion)}</td><td>{r.lowerComplications}</td></tr>)}</tbody></table></div>
        <h2>{tx('Gastroscopy')}</h2>
        <table className="results compact"><thead><tr><th>{tx('Endoscopist')}</th><th>{tx('Number')}</th><th>{tx('D2 reached')}</th><th>{tx('Retroflexion')}</th><th>{tx('Median time (≥')}{t.upperMinutes}{' '}{tx('min)')}</th><th>{tx('Time ≥ 7 min')}</th><th>{tx('Photo-documentation')}</th><th>{tx('Complications')}</th></tr></thead>
          <tbody>{d.rows.map((r: any) => <tr key={r.endoscopist}><td>{r.endoscopist}</td><td>{r.gastroscopies}</td><td>{pct(r.d2)}</td><td>{pct(r.upperRetroflexion)}</td>
            <td className={r.medianUpperMinutes == null ? '' : r.medianUpperMinutes >= t.upperMinutes ? 'ok-text' : 'error-text'}>{min(r.medianUpperMinutes)}</td><td>{pct(r.upperOver7)}</td><td>{pct(r.photoDocumentation)}</td><td>{r.upperComplications}</td></tr>)}</tbody></table>
        <p className="hint">{tx('Adenoma detection counts colonoscopies with at least one adenoma on histology – enter histology on each procedure when results arrive. Targets are set by TDS (NZ bowel screening endoscopists may have higher targets).')}</p>
        {can(Perm.EndoManage) && (!edit ? <div><button className="btn btn-light btn-small" onClick={() => setEdit({ ...t })}>{tx('Change targets')}</button></div> :
          <div className="card subtle form-grid">{[['caecalIntubation', 'Caecal intubation %'], ['adr', 'Adenoma detection %'], ['withdrawalMinutes', 'Withdrawal minutes'], ['retrieval', 'Polyp retrieval %'],
            ['adequatePrep', 'Adequate prep %'], ['comfortPoor', 'Discomfort % (max)'], ['upperMinutes', 'Gastroscopy minutes']].map(([k, l]) =>
            <label key={k}>{l}<input type="number" value={edit[k]} onChange={(e) => setEdit({ ...edit, [k]: Number(e.target.value) })} /></label>)}
            <div className="row"><button className="btn btn-primary" onClick={async () => { try { await api('/api/endoscopy/targets', { method: 'PUT', body: edit }); setEdit(null); load(); } catch (x) { setError(errText(x)); } }}>{tx('Save targets')}</button>
              <button className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div></div>)}
      </>}
    </div>
  );
}

/** Video retention (0.20.0): 30 days by default, an AES-256 encrypted copy to the archive folder (share or USB drive) before deleting. */
function VideoRetention() {
  const [r, setR] = useState<any>(null);
  const [f, setF] = useState({ days: '', archiveFirst: true, folder: '', newPassword: '', confirm: '' });
  const [error, setError] = useState<string | null>(null); const [msg, setMsg] = useState<string | null>(null);
  const load = async () => { const x = await api('/api/endoscopy/retention'); setR(x); setF({ days: x.days == null ? 'never' : String(x.days), archiveFirst: x.archiveFirst, folder: x.folder ?? '', newPassword: '', confirm: '' }); };
  useEffect(() => { load().catch((e) => setError(errText(e))); }, []);
  const save = async () => {
    setError(null); setMsg(null);
    if (f.newPassword !== f.confirm) { setError(tx('The archive passwords do not match.')); return; }
    try { await api('/api/endoscopy/retention', { method: 'PUT', body: { days: f.days, archiveFirst: f.archiveFirst, folder: f.folder || null, newPassword: f.newPassword || null } }); setMsg(tx('Video retention saved.')); await load(); }
    catch (x) { setError(errText(x)); }
  };
  if (!r) return error ? <p className="error">{error}</p> : null;
  return (
    <div className="stack">
      <h2>{tx('Video retention and archive')}</h2>
      <p className="hint">{tx('Videos are kept on the server for the number of days below (30 by default), then deleted. With "archive first", each video is copied before deletion to the archive folder – a network share or a USB drive plugged into the server – as an AES-256 encrypted ZIP that needs the archive password to open (7-Zip, WinZip). If the folder or password is missing, or the copy fails, the video is kept. Keep the password in TDS\'s password safe: without it the archive cannot be opened.')}</p>
      {r.overdue > 0 && <p className="warn-box">{r.overdue}{' '}{tx('video(s) are past the retention period and waiting')}{f.archiveFirst && (!r.folder || !r.hasPassword) ? tx(' – set the archive folder and password') : ''}.</p>}
      <p className="small">{r.archived}{' '}{tx('video(s) archived so far. Archive password:')}{' '}{r.hasPassword ? tx('set') : <span className="error-text">{tx('not set')}</span>}.</p>
      <div className="form-grid">
        <label>{tx('Keep videos on the server (days, or "never")')}<input value={f.days} onChange={(e) => setF({ ...f, days: e.target.value })} placeholder="30" /></label>
        <label>{tx('Archive folder (share or USB drive)')}<input value={f.folder} onChange={(e) => setF({ ...f, folder: e.target.value })} placeholder={tx('e.g. \\\\\\\\server\\\\endoscopy-archive or E:\\\\Archive')} /></label>
        <label className="check"><input type="checkbox" checked={f.archiveFirst} onChange={(e) => setF({ ...f, archiveFirst: e.target.checked })} />{' '}{tx('Archive each video (encrypted) before deleting it')}</label>
        <label>{tx('New archive password (blank = keep the current one)')}<input type="password" autoComplete="new-password" value={f.newPassword} onChange={(e) => setF({ ...f, newPassword: e.target.value })} /></label>
        <label>{tx('Repeat the new password')}<input type="password" autoComplete="new-password" value={f.confirm} onChange={(e) => setF({ ...f, confirm: e.target.value })} /></label>
      </div>
      {error && <p className="error" role="alert">{error}</p>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <div><button className="btn btn-light" onClick={save}>{tx('Save video retention')}</button></div>
    </div>
  );
}

function Settings() {
  const [d, setD] = useState<any>(null);
  const [s, setS] = useState<any>(null);
  const [advice, setAdvice] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = async () => { const x = await api('/api/endoscopy/settings'); setD(x); setS({ ...x.settings, mediaPath: x.settings.mediaPath ?? '', dicomCallingAes: x.settings.dicomCallingAes ?? '', importFolder: x.settings.importFolder ?? '' }); setAdvice(await api('/api/endoscopy/advice')); };
  useEffect(() => { load().catch((e) => setError(errText(e))); }, []);
  if (!s) return error ? <p className="error">{error}</p> : <p>{tx('Loading…')}</p>;
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/endoscopy/settings', { method: 'PUT', body: { ...s, mediaPath: s.mediaPath || null, dicomPort: Number(s.dicomPort), videoRetentionDays: null, importFolder: s.importFolder || null, dicomCertificate: s.dicomCertificate || null } }); setMsg(tx('Settings saved.')); setTimeout(() => load(), 1500); }
    catch (x) { setError(errText(x)); }
  };
  return (
    <div className="stack">
      {error && <p className="error" role="alert">{error}</p>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <h2>{tx('Pictures and video')}</h2>
      <p className={d.media.ok ? 'ok-text' : 'error-text'}>{d.media.ok ? tx('Folder OK: ') : tx('Problem: ')}{d.media.detail}</p>
      <div className="form-grid">
        <label>{tx('Media folder (blank =')}{' '}{d.defaultMediaPath})<input value={s.mediaPath} onChange={(e) => setS({ ...s, mediaPath: e.target.value })} placeholder={d.defaultMediaPath} /></label>
        <label>{tx('Import folder – USB / network share fallback (blank = off)')}<input value={s.importFolder} onChange={(e) => setS({ ...s, importFolder: e.target.value })} placeholder={tx('e.g. \\\\\\\\server\\\\endoscopy-export')} /></label>
      </div>
      <p className="hint">{tx('If the tower cannot reach BrightPAS over DICOM, set it (or the capture box) to save DICOM files to this folder; BrightPAS files them every minute and moves each to processed\\\\ or failed\\\\. The BrightPAS service account needs change access to the folder.')}{d.dicom.importProblem ? <span className="error-text"> {d.dicom.importProblem}</span> : null}</p>
      <VideoRetention />
      <h2>{tx('Olympus tower (DICOM)')}</h2>
      <p className="small">{d.dicom.enabled ? (d.dicom.listening ? <span className="ok-text">{tx('Listening on port')}{' '}{d.dicom.port}{' '}{tx('as')}{' '}{d.dicom.aeTitle}. {d.dicom.images}{' '}{tx('picture(s),')}{' '}{d.dicom.videos}{' '}{tx('video(s),')}{' '}{d.dicom.worklist}{' '}{tx('worklist request(s) since start')}{d.dicom.lastActivity ? tx('; last {0}', nzDateTime(d.dicom.lastActivity)) : ''}.</span>
        : <span className="error-text">{d.dicom.error ?? tx('Not listening.')}</span>) : tx('Off.')}</p>
      <div className="form-grid">
        <label className="check"><input type="checkbox" checked={s.dicomEnabled} onChange={(e) => setS({ ...s, dicomEnabled: e.target.checked })} />{' '}{tx('Turn on the DICOM node (worklist, pictures/video, procedure start/end)')}</label>
        <label>{tx('Port')}<input type="number" value={s.dicomPort} onChange={(e) => setS({ ...s, dicomPort: e.target.value })} /></label>
        <label>{tx('BrightPAS AE title')}<input value={s.dicomAeTitle} maxLength={16} onChange={(e) => setS({ ...s, dicomAeTitle: e.target.value })} /></label>
        <label>{tx('Tower AE titles allowed (comma-separated)')}<input value={s.dicomCallingAes} onChange={(e) => setS({ ...s, dicomCallingAes: e.target.value })} placeholder={tx('e.g. CV1500_PR1')} /></label>
        <label className="check"><input type="checkbox" checked={!!s.dicomTls} onChange={(e) => setS({ ...s, dicomTls: e.target.checked })} />{' '}{tx('Encrypt DICOM with TLS (only if the tower supports DICOM TLS)')}</label>
        {s.dicomTls && <label>{tx('BrightPAS certificate thumbprint')}<input value={s.dicomCertificate ?? ''} onChange={(e) => setS({ ...s, dicomCertificate: e.target.value })} placeholder={tx('From the Windows certificate store')} /></label>}
        <label className="check"><input type="checkbox" checked={s.dicomAnyTower} onChange={(e) => setS({ ...s, dicomAnyTower: e.target.checked })} />{' '}{tx('Accept any device on the network (testing only)')}</label>
      </div>
      <p className="hint">{tx('Towers are also accepted by the network address recorded on their asset (Assets › endoscopy tower). On the tower or capture box set: worklist and storage SCP = this server\'s address, port')}{' '}{s.dicomPort}{tx(', AE title')}{' '}{s.dicomAeTitle}{tx('; modality ES. Open the port in Windows Firewall for the endoscopy network only.')}</p>
      <div><button className="btn btn-primary" onClick={save}>{tx('Save settings')}</button></div>
      <h2>{tx('Patient report wording')}</h2>
      {advice.map((a) => <AdviceRow key={a.key} a={a} onSaved={() => setMsg(tx('"{0}" saved.', a.title))} onError={setError} />)}
    </div>
  );
}

function AdviceRow({ a, onSaved, onError }: { a: any; onSaved: () => void; onError: (e: string) => void }) {
  const [t, setT] = useState(a.title);
  const [b, setB] = useState(a.body);
  return (
    <div className="card subtle stack">
      <label>{tx('Heading (')}{a.key})<input value={t} onChange={(e) => setT(e.target.value)} /></label>
      <label>{tx('Text')}<textarea rows={3} value={b} onChange={(e) => setB(e.target.value)} /></label>
      <div><button className="btn btn-light btn-small" onClick={async () => { try { await api('/api/endoscopy/advice', { method: 'PUT', body: { key: a.key, title: t, body: b } }); onSaved(); } catch (x) { onError(errText(x)); } }}>{tx('Save')}</button></div>
    </div>
  );
}
