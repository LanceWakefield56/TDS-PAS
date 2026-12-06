import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { api, errText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import FileImport from '../components/FileImport';
import Modal from '../components/Modal';
import { tx } from '../i18n';

const fmt = (v: number, code: string) => Number(v).toFixed(code === 'Temp' ? 1 : 0);

/** Devices & SaferSleep: monitors with live status and who is connected, SaferSleep records, settings. */
export default function Devices() {
  const { can } = useSession();
  const manage = can(Perm.DevicesManage);
  const [params, setParams] = useSearchParams();
  const tab = params.get('tab') ?? 'monitors';
  const tabs: [string, string][] = [['monitors', 'Monitors'], ['safersleep', 'SaferSleep'], ...(can(Perm.DevicesUse) ? [['import', 'Import from file'] as [string, string]] : []), ...(manage ? [['settings', 'Settings'] as [string, string]] : [])];
  return (
    <div className="stack-lg">
      <h1>{tx('Monitors & SaferSleep')}</h1>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={tab === k} className={tab === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{t}</button>)}</div>
      {tab === 'monitors' && <Monitors manage={manage} />}
      {tab === 'safersleep' && <SaferSleep manage={manage} />}
      {tab === 'import' && can(Perm.DevicesUse) && <div className="stack">
        <FileImport url="/api/imports/monitors" title={tx('Monitor readings from a file')} accept=".hl7,.txt,.zip,.dat"
          hint={tx('When the monitor network or the CARESCAPE Gateway was down: export the readings from the gateway or central station as HL7 (USB or network share) and choose the file. Readings are filed to whichever patient was connected to that monitor at the time of each reading; readings already held are skipped. They appear in the trend – chart any you need with the nurse\'s validation as usual.')} />
        <FileImport url="/api/imports/safersleep" title={tx('SaferSleep anaesthetic records from a file')} accept=".hl7,.txt,.zip"
          hint={tx('When the SaferSleep link was down: export the completed record from SaferSleep as HL7 (with its PDF) and choose the file. It is matched and filed like a live record; a record already received is not filed twice.')} />
      </div>}
      {tab === 'settings' && manage && <Settings />}
    </div>
  );
}

function Monitors({ manage }: { manage: boolean }) {
  const [o, setO] = useState<any>(null);
  const [eq, setEq] = useState<any[]>([]);
  const [edit, setEdit] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = async () => setO(await api('/api/devices/overview'));
  useEffect(() => {
    load().catch((e) => setError(errText(e)));
    if (manage) api('/api/devices/equipment').then(setEq).catch(() => undefined);
    const t = setInterval(() => { load().catch(() => undefined); }, 10000);
    return () => clearInterval(t);
  }, [manage]); // eslint-disable-line react-hooks/exhaustive-deps
  const save = async () => {
    setError(null); setMsg(null);
    try {
      await api(edit.id ? `/api/devices/monitors/${edit.id}` : '/api/devices/monitors', { method: edit.id ? 'PUT' : 'POST', body: { equipmentId: edit.equipmentId, code: edit.code, isActive: edit.isActive } });
      setMsg(tx('Monitor saved.')); setEdit(null); await load(); setEq(await api('/api/devices/equipment'));
    } catch (x: any) { setError(x?.body?.errors?.join(' ') ?? errText(x)); }
  };
  if (!o) return error ? <p className="error">{error}</p> : <p>{tx('Loading…')}</p>;
  return (
    <div className="stack">
      {error && <p className="error" role="alert">{error}</p>}{msg && <p className="ok-text" role="status">{msg}</p>}
      {o.monitors.length === 0 && <p className="muted">{tx('No monitors set up yet.')}</p>}
      <div className="device-grid">
        {o.monitors.map((m: any) => (
          <section key={m.id} className="card stack-sm" aria-label={tx('Monitor {0}', m.assetNumber ?? m.code)}>
            <div className="row-between"><h2>{m.assetNumber ?? m.code} – {m.name}</h2>
              <span className={!m.isActive ? 'pill' : m.online ? 'pill green' : 'pill bad'}>{!m.isActive ? tx('Switched off') : m.online ? 'Online' : 'Offline'}</span></div>
            <p className="small muted">{m.make} {m.model}{m.location ? ` · ${m.location}` : ''}{' '}{tx('· gateway name')}{' '}{m.code}{m.address ? ` · ${m.address}` : ''}<br />{tx('Last message')}{' '}{m.lastSeenAt ? nzDateTime(m.lastSeenAt) : tx('never')}</p>
            {m.live.length > 0 ? <div className="live-values">{m.live.map((v: any) => <div key={v.code} className="live-value"><span className="small muted">{v.label}</span><strong>{fmt(v.value, v.code)}</strong><span className="small">{v.unit}</span></div>)}</div>
              : <p className="muted small">{tx('No recent values.')}</p>}
            {m.connected ? <p>{tx('Connected:')}{' '}<strong>{m.connected.patient}</strong>{' '}{tx('(NHI')}{' '}{m.connected.nhi ?? '—'}{tx(') since')}{' '}{nzDateTime(m.connected.startedAt)}{m.connected.method !== 'Manual' && ` · ${m.connected.method}`}
              {m.connected.nhiMismatch && <span className="error-text">{' '}{tx('– the monitor is sending a different NHI (')}{m.lastNhi}{tx('). Check the patient on the monitor.')}</span>}</p>
              : <p className="muted small">{tx('No patient connected')}{m.lastNhi ? tx(' (monitor has NHI {0})', m.lastNhi) : ''}.</p>}
            {manage && <div><button className="btn btn-light btn-small" onClick={() => setEdit({ id: m.id, equipmentId: m.equipmentId, code: m.code, isActive: m.isActive })}>{tx('Edit')}</button></div>}
          </section>))}
      </div>
      {manage && (edit ? (
        <Modal title={edit.id ? tx('Edit monitor') : tx('Add a monitor')} onClose={() => setEdit(null)}>
          <div className="form-grid">
            <label>{tx('Equipment')}<select value={edit.equipmentId} onChange={(e) => setEdit({ ...edit, equipmentId: e.target.value })}><option value="">{tx('Choose from the equipment register…')}</option>
              {eq.filter((x) => !x.used || x.id === edit.equipmentId).map((x) => <option key={x.id} value={x.id}>{x.assetNumber} – {x.name} ({x.make} {x.model})</option>)}</select></label>
            <label>{tx('Name the gateway sends')}<input value={edit.code} onChange={(e) => setEdit({ ...edit, code: e.target.value })} placeholder={tx('e.g. PACU/BAY1 or MON-02')} /></label>
            <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} />{' '}{tx('Switched on')}</label>
          </div>
          <p className="hint">{tx('The GE gateway identifies each monitor by its care unit and bed label (PV1-3) or device id (OBX-18). Enter the same text here.')}</p>
          <div className="row"><button className="btn btn-primary" disabled={!edit.equipmentId || !edit.code} onClick={save}>{tx('Save monitor')}</button><button className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div>
        </Modal>) : <div><button className="btn btn-light" onClick={() => setEdit({ id: null, equipmentId: '', code: '', isActive: true })}>{tx('Add a monitor')}</button></div>)}
      <section className="card stack-sm">
        <h2>{tx('Interfaces')}</h2>
        {o.interfaces.length === 0 ? <p className="muted">{tx('No device interfaces in the messaging engine yet.')}</p> :
          <table className="results compact"><thead><tr><th>{tx('Interface')}</th><th>{tx('Direction')}</th><th>{tx('Connection')}</th><th>{tx('Status')}</th></tr></thead>
            <tbody>{o.interfaces.map((i: any) => <tr key={i.code}><td>{i.name} <span className="small muted">({i.code})</span></td><td>{i.direction}</td><td className="small">{i.transport} {i.host ?? ''}{i.port ? `:${i.port}` : ''}</td><td>{i.isActive ? <span className="pill green">{tx('On')}</span> : <span className="pill">{tx('Off')}</span>}</td></tr>)}</tbody></table>}
        <p className="small"><Link to="/messaging/interfaces">{tx('Messaging engine interfaces')}</Link>{' '}{tx('· monitors show offline after')}{' '}{o.offlineAfterSeconds}{' '}{tx('seconds without a message.')}</p>
      </section>
    </div>
  );
}

function SaferSleep({ manage }: { manage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [only, setOnly] = useState(false);
  const [filing, setFiling] = useState<any>(null);
  const [cands, setCands] = useState<any[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = async () => setRows(await api(`/api/devices/records${only ? '?unmatched=true' : ''}`));
  useEffect(() => { load().catch((e) => setError(errText(e))); }, [only]); // eslint-disable-line react-hooks/exhaustive-deps
  const open = async (r: any) => { setFiling(r); setCands(await api(`/api/devices/records/${r.id}/candidates`)); };
  const file = async (episodeId: string) => {
    setError(null); setMsg(null);
    try { await api(`/api/devices/records/${filing.id}/file`, { body: { episodeId } }); setMsg(tx('Case {0} filed to the episode.', filing.caseNumber)); setFiling(null); await load(); }
    catch (x: any) { setError(x?.body?.errors?.join(' ') ?? errText(x)); }
  };
  if (!rows) return error ? <p className="error">{error}</p> : <p>{tx('Loading…')}</p>;
  return (
    <div className="stack">
      {error && <p className="error" role="alert">{error}</p>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <label className="check"><input type="checkbox" checked={only} onChange={(e) => setOnly(e.target.checked)} />{' '}{tx('Only records not matched to an episode')}</label>
      {rows.length === 0 ? <p className="muted">{tx('No anaesthetic records')}{only ? tx(' waiting to be filed') : tx(' received yet')}.</p> : (
        <table className="results"><thead><tr><th>{tx('Received')}</th><th>{tx('Case')}</th><th>{tx('Patient')}</th><th>{tx('Anaesthetist')}</th><th>{tx('Drugs')}</th><th>{tx('Filed')}</th></tr></thead>
          <tbody>{rows.map((r) => <tr key={r.id}><td>{nzDateTime(r.receivedAt)}</td><td>{r.caseNumber}{r.isCorrection && <span className="pill">{tx('Corrected')}</span>}</td><td>{r.patient ?? '—'} <span className="small muted">{r.nhi}</span></td>
            <td>{r.anaesthetist ?? ''}</td><td>{r.drugs}</td>
            <td>{r.episodeId ? <span className="pill green">{tx('Filed')}</span> : manage ? <button className="btn btn-light btn-small" onClick={() => open(r)}>{tx('File to an episode')}</button> : <span className="pill bad">{tx('Not matched')}</span>}</td></tr>)}</tbody></table>)}
      {filing && <section className="card stack" aria-label={tx('File the anaesthetic record')}>
        <h2>{tx('File case')}{' '}{filing.caseNumber}</h2>
        <p className="small">{tx('Choose the episode this record belongs to')}{filing.nhi ? tx(' (patients with NHI {0})', filing.nhi) : ''}.</p>
        {cands.length === 0 ? <p className="muted">{tx('No admitted episodes found for this patient.')}</p> :
          <ul className="plain">{cands.map((c) => <li key={c.episodeId} className="row-between"><span>{c.patient}{' '}{tx('· NHI')}{' '}{c.nhi ?? '—'}{' '}{tx('· admitted')}{' '}{nzDateTime(c.admittedAt)} · {c.stage}</span>
            <button className="btn btn-primary btn-small" onClick={() => file(c.episodeId)}>{tx('File here')}</button></li>)}</ul>}
        <div><button className="btn btn-light" onClick={() => setFiling(null)}>{tx('Cancel')}</button></div>
      </section>}
    </div>
  );
}

function Settings() {
  const [s, setS] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  useEffect(() => { api('/api/devices/settings').then(setS).catch((e) => setError(errText(e))); }, []);
  if (!s) return error ? <p className="error">{error}</p> : <p>{tx('Loading…')}</p>;
  const num = (k: string, label: string) => <label>{label}<input type="number" value={s[k]} onChange={(e) => setS({ ...s, [k]: Number(e.target.value) })} /></label>;
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/devices/settings', { method: 'PUT', body: s }); setMsg(tx('Settings saved.')); } catch (x: any) { setError(x?.body?.errors?.join(' ') ?? errText(x)); }
  };
  return (
    <section className="card stack">
      {error && <p className="error" role="alert">{error}</p>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <h2>{tx('Bedside monitors')}</h2>
      <div className="form-grid">
        {num('theatreChartMinutes', 'Offer a reading in theatre every (minutes)')}{num('recoveryChartMinutes', 'In recovery every (minutes)')}{num('wardChartMinutes', 'On the ward / stage 2 every (minutes)')}
        {num('storeEverySeconds', 'Keep monitor values every (seconds)')}{num('offlineAfterSeconds', 'Show offline after (seconds)')}{num('unassociatedKeepHours', 'Delete values with no patient after (hours)')}
        {num('keepMonitorMessagesHours', 'Delete monitor messages from the message store after (hours)')}
        <label className="check"><input type="checkbox" checked={s.autoConnectByNhi} onChange={(e) => setS({ ...s, autoConnectByNhi: e.target.checked })} />{' '}{tx('Connect automatically when the monitor sends the patient\'s NHI')}</label>
      </div>
      <h2>{tx('SaferSleep')}</h2>
      <div className="form-grid">
        <label className="check"><input type="checkbox" checked={s.saferSleepEnabled} onChange={(e) => setS({ ...s, saferSleepEnabled: e.target.checked })} />{' '}{tx('SaferSleep interface on')}</label>
        <label>{tx('Outbound interface code')}<input value={s.saferSleepOutCode ?? ''} onChange={(e) => setS({ ...s, saferSleepOutCode: e.target.value })} /></label>
        <label>{tx('Receiving application (MSH-5)')}<input value={s.saferSleepApplication ?? ''} onChange={(e) => setS({ ...s, saferSleepApplication: e.target.value })} /></label>
        <label>{tx('Receiving facility (MSH-6)')}<input value={s.saferSleepFacility ?? ''} onChange={(e) => setS({ ...s, saferSleepFacility: e.target.value })} /></label>
        <label>{tx('Send the patient to SaferSleep')}<select value={s.sendOn} onChange={(e) => setS({ ...s, sendOn: e.target.value })}><option value="Admission">{tx('On admission')}</option><option value="InTheatre">{tx('When they go into theatre')}</option></select></label>
        <label className="check"><input type="checkbox" checked={s.fileDrugsToEmr} onChange={(e) => setS({ ...s, fileDrugsToEmr: e.target.checked })} />{' '}{tx('Add anaesthetic drugs to the eMR medicines list')}</label>
      </div>
      <p className="hint">{tx('The SaferSleep message profile (ADT out, anaesthetic record ORU with PDF back) must be confirmed with SaferSleep before go-live. Controlled drugs given in theatre stay on the anaesthetist\'s register; they are not taken off the BrightPAS register automatically.')}</p>
      <div><button className="btn btn-primary" onClick={save}>{tx('Save settings')}</button></div>
    </section>
  );
}
