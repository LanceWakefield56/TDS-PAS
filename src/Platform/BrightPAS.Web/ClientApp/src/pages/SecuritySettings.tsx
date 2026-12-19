import { useEffect, useState } from 'react';
import { api, errText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import { tx } from '../i18n';

export const SEVEN_ZIP = 'https://www.7-zip.org/download.html';

/** Administrator control: how exports and uploads protect patient data, Zebra printers, and PA ↔ specialist portal links. */
export default function SecuritySettings() {
  const { can, mod } = useSession();
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Security, exports & printers')}</h1><p className="muted">{tx('These settings change straight away and every change is recorded in the audit log.')}</p></div>
      {can(Perm.UsersManage) && <MicrosoftSignIn />}
      {can(Perm.UsersManage) && <SingleSignOn />}
      {can(Perm.UsersManage) && <AuditForwarding />}
      {can(Perm.UsersManage) && <RemoteAccess />}
      {can(Perm.UsersManage) && <Exports />}
      {can(Perm.OrganisationManage) && <Printers />}
      {can(Perm.OrganisationManage) && <PrintLocations />}
      {can(Perm.UsersManage) && mod('portal') && <PortalSettings />}
      {can(Perm.UsersManage) && <DocumentText />}
      {can(Perm.UsersManage) && <WebsiteLog />}
      {can(Perm.UsersManage) && mod('portal') && <Delegates />}
    </div>
  );
}

function Exports() {
  const [s, setS] = useState<any>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api('/api/admin/security-settings').then(setS).catch((e) => setError(errText(e))); }, []);
  const save = async () => { setError(null); setMsg(null); try { await api('/api/admin/security-settings', { method: 'PUT', body: s }); setMsg(tx('Saved.')); } catch (x: any) { setError(x?.body?.errors?.join(' ') ?? errText(x)); } };
  if (!s) return <section className="card">{error ? <p className="error">{error}</p> : <p>{tx('Loading…')}</p>}</section>;
  return (
    <section className="card stack">
      <h2>{tx('Exports and uploads')}</h2>
      <label className="check"><input type="radio" checked={s.exportProtection === 'Required'} onChange={() => setS({ ...s, exportProtection: 'Required' })} />{' '}{tx('Every export must be encrypted and password-protected (recommended)')}</label>
      <label className="check"><input type="radio" checked={s.exportProtection === 'Optional'} onChange={() => setS({ ...s, exportProtection: 'Optional' })} />{' '}{tx('Staff may choose (unprotected exports are flagged in the audit log)')}</label>
      <div className="row">
        <label>{tx('Minimum export password length')}<input type="number" className="narrow" min={8} max={64} value={s.minExportPasswordLength} onChange={(e) => setS({ ...s, minExportPasswordLength: Number(e.target.value) })} /></label>
        <label>{tx('Largest upload (MB)')}<input type="number" className="narrow" min={1} max={25} value={s.maxUploadMegabytes} onChange={(e) => setS({ ...s, maxUploadMegabytes: Number(e.target.value) })} /></label>
        <label>{tx('Patient portal links last (days)')}<input type="number" className="narrow" min={1} max={90} value={s.portalLinkDays} onChange={(e) => setS({ ...s, portalLinkDays: Number(e.target.value) })} /></label>
      </div>
      <p className="hint">{tx('Protected exports are AES-256 encrypted ZIP files. Applies to waitlist, NBRS, payroll and transfer-pack exports.')}</p>
      <div className="notice">
        <strong>{tx('Install 7-Zip on every workstation that opens exports.')}</strong>{' '}{tx('Windows\' built-in ZIP cannot open AES-256 files.')}
        <div className="row"><a className="btn btn-light" href={SEVEN_ZIP} target="_blank" rel="noopener noreferrer">{tx('Download 7-Zip (free, official site)')}</a></div>
        <span className="small">{tx('Choose "64-bit Windows x64". IT can deploy the .msi silently:')}{' '}<code>{tx('msiexec /i 7z-x64.msi /qn')}</code>{tx('. Recipients outside TDS (e.g. a hospital) also need 7-Zip, WinZip or WinRAR.')}</span>
      </div>
      {error && <p className="error">{error}</p>}{msg && <p className="ok-text">{msg}</p>}
      <button className="btn btn-primary" onClick={save}>{tx('Save')}</button>
    </section>
  );
}

function Printers() {
  const [list, setList] = useState<any[] | null>(null);
  const [e, setE] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [media, setMedia] = useState<any[]>([]);
  const load = () => api<any>('/api/admin/printers').then((r) => { setList(r.printers); setMedia(r.dymoMedia); }).catch((x) => setError(errText(x)));
  useEffect(() => { load(); }, []);
  const save = async () => { setError(null); try { await api('/api/admin/printers', { body: e }); setE(null); load(); } catch (x: any) { setError(x?.body?.errors?.join(' ') ?? errText(x)); } };
  const blank = (kind: string, language = 'Zpl') => ({ name: '', kind, language, mediaCode: language === 'Dymo' ? '99012' : null, host: '', port: 9100, dpi: 300, widthMm: kind === 'Wristband' ? 25 : 50, lengthMm: kind === 'Wristband' ? 280 : 25, isDefault: true, isActive: true });
  return (
    <section className="card stack">
      <h2>{tx('Label and wristband printers')}</h2>
      {!list ? <p>{tx('Loading…')}</p> : list.length === 0 ? <p className="muted">{tx('No printers yet.')}</p> : (
        <table className="results compact"><thead><tr><th>{tx('Printer')}</th><th>{tx('Connection')}</th><th>{tx('Stock')}</th><th><span className="sr-only">{tx('Actions')}</span></th></tr></thead><tbody>{list.map((p) => <tr key={p.id}><td>{p.name}<div className="small muted">{p.kind}{p.isDefault ? tx(' · default') : ''}{p.isActive ? '' : tx(' · off')}</div></td><td>{p.language === 'Dymo' ? tx('DYMO (this computer)') : tx('Zebra {0}:{1}', p.host, p.port)}</td><td>{p.language === 'Dymo' ? tx('DYMO {0}', p.mediaCode) : tx('{0} dpi', p.dpi)} · {p.widthMm}×{p.lengthMm}{' '}{tx('mm')}</td>
          <td><button className="btn btn-link" onClick={() => setE(p)}>{tx('Edit')}</button></td></tr>)}</tbody></table>)}
      {!e && <div className="row"><button className="btn btn-light" onClick={() => setE(blank('Wristband'))}>{tx('Add wristband printer')}</button><button className="btn btn-light" onClick={() => setE(blank('Label'))}>{tx('Add Zebra label printer')}</button><button className="btn btn-light" onClick={() => setE(blank('Label', 'Dymo'))}>{tx('Add DYMO label printer')}</button></div>}
      {e && <Modal title={e.id ? `Edit ${e.name}` : tx('New printer')} onClose={() => setE(null)}><div className="form-grid">
        <label>{tx('Name')}<input value={e.name} onChange={(x) => setE({ ...e, name: x.target.value })} placeholder={tx('e.g. Admissions wristbands')} /></label>
        <label>{tx('Type')}<select value={e.kind} onChange={(x) => setE({ ...e, kind: x.target.value })}><option>{tx('Wristband')}</option><option>{tx('Label')}</option></select></label>
        <label>{tx('Printer type')}<select value={e.language} onChange={(x) => setE({ ...e, language: x.target.value, kind: x.target.value === 'Dymo' ? 'Label' : e.kind, mediaCode: x.target.value === 'Dymo' ? (e.mediaCode ?? '99012') : null })}><option value="Zpl">{tx('Zebra (network, ZPL)')}</option><option value="Dymo">{tx('DYMO LabelWriter (USB on this computer)')}</option></select></label>
        {e.language === 'Dymo' ? <label>{tx('Label stock')}<select value={e.mediaCode ?? ''} onChange={(x) => setE({ ...e, mediaCode: x.target.value })}>{media.map((m) => <option key={m.code} value={m.code}>{m.name}</option>)}</select></label> : <>
        <label>{tx('IP address or name')}<input value={e.host} onChange={(x) => setE({ ...e, host: x.target.value })} placeholder="e.g. 192.168.1.60" /></label>
        <label>{tx('Port')}<input type="number" value={e.port} onChange={(x) => setE({ ...e, port: Number(x.target.value) })} /></label>
        <label>{tx('Resolution')}<select value={e.dpi} onChange={(x) => setE({ ...e, dpi: Number(x.target.value) })}>{[203, 300, 600].map((d) => <option key={d} value={d}>{d}{' '}{tx('dpi')}</option>)}</select></label>
        <label>{tx('Width (mm)')}<input type="number" value={e.widthMm} onChange={(x) => setE({ ...e, widthMm: Number(x.target.value) })} /></label>
        <label>{tx('Length (mm)')}<input type="number" value={e.lengthMm} onChange={(x) => setE({ ...e, lengthMm: Number(x.target.value) })} /></label>
        </>}
        <label className="check"><input type="checkbox" checked={e.isDefault} onChange={(x) => setE({ ...e, isDefault: x.target.checked })} />{' '}{tx('Default for this type')}</label>
        <label className="check"><input type="checkbox" checked={e.isActive} onChange={(x) => setE({ ...e, isActive: x.target.checked })} />{' '}{tx('In use')}</label></div>
        <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={() => setE(null)}>{tx('Cancel')}</button></div></Modal>}
      <p className="hint">{tx('Zebra: BrightPAS prints straight to the printer over the network (port 9100); wristbands e.g. Zebra HC100 / ZD510-HC. DYMO: install the DYMO driver on each workstation; labels open in the browser sized to the stock – choose the DYMO printer, margins None, scale 100 %. DYMO LabelWriters cannot print wristbands.')}</p>
      {error && <p className="error">{error}</p>}
    </section>
  );
}

// 0.87.0 (ADR 0104): print locations – each area's own wristband and label printer (needed on Citrix / shared desktops).
function PrintLocations() {
  const [list, setList] = useState<any[] | null>(null);
  const [printers, setPrinters] = useState<any[]>([]);
  const [e, setE] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = () => Promise.all([api<any>('/api/admin/print-locations'), api<any>('/api/admin/printers')])
    .then(([l, p]) => { setList(l.locations); setPrinters(p.printers.filter((x: any) => x.isActive)); }).catch((x) => setError(errText(x)));
  useEffect(() => { load(); }, []);
  const save = async () => { setError(null); try { await api('/api/admin/print-locations', { body: e }); setE(null); load(); } catch (x: any) { setError(x?.body?.errors?.join(' ') ?? errText(x)); } };
  const name = (id: string | null) => printers.find((p) => p.id === id)?.name ?? tx('default');
  return (
    <section className="card stack">
      <h2>{tx('Print locations')}</h2>
      <p className="hint">{tx('Give each area (admissions desk, ward, theatre reception) its own wristband and label printer. A computer is placed by its network address, or staff pick the location in the top bar – needed on Citrix or Remote Desktop, where every session has the server address. Shortcut for a Citrix published app: add ?location=CODE to the BrightPAS address.')}</p>
      {!list ? <p>{tx('Loading…')}</p> : list.length === 0 ? <p className="muted">{tx('No print locations – every computer uses the default printers.')}</p> : (
        <table className="results compact"><thead><tr><th>{tx('Location')}</th><th>{tx('Addresses')}</th><th>{tx('Wristbands')}</th><th>{tx('Labels')}</th><th>{tx('Documents')}</th><th><span className="sr-only">{tx('Actions')}</span></th></tr></thead>
          <tbody>{list.map((l) => <tr key={l.id}><td>{l.name}<div className="small muted">{l.code}{l.isActive ? '' : tx(' · off')}</div></td><td>{l.ipRanges || tx('picked by hand')}</td><td>{name(l.wristbandPrinterId)}</td><td>{name(l.labelPrinterId)}</td><td>{l.documentPrinter ?? '—'}</td>
            <td><button className="btn btn-link" onClick={() => setE(l)}>{tx('Edit')}</button></td></tr>)}</tbody></table>)}
      {!e && <div className="row"><button className="btn btn-light" onClick={() => setE({ code: '', name: '', ipRanges: '', wristbandPrinterId: null, labelPrinterId: null, documentPrinter: '', isActive: true })}>{tx('Add print location')}</button></div>}
      {e && <Modal title={e.id ? `Edit ${e.name}` : tx('New print location')} onClose={() => setE(null)}><div className="form-grid">
        <label>{tx('Code')}<input value={e.code} onChange={(x) => setE({ ...e, code: x.target.value })} placeholder={tx('e.g. ADM-DESK')} /></label>
        <label>{tx('Name')}<input value={e.name} onChange={(x) => setE({ ...e, name: x.target.value })} placeholder={tx('e.g. Admissions desk')} /></label>
        <label>{tx('Network addresses (optional)')}<input value={e.ipRanges} onChange={(x) => setE({ ...e, ipRanges: x.target.value })} placeholder="e.g. 10.1.20.0/24, 10.1.21.15" /></label>
        <label>{tx('Wristband printer')}<select value={e.wristbandPrinterId ?? ''} onChange={(x) => setE({ ...e, wristbandPrinterId: x.target.value || null })}><option value="">{tx('Default')}</option>{printers.filter((p) => p.kind === 'Wristband').map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}</select></label>
        <label>{tx('Label printer')}<select value={e.labelPrinterId ?? ''} onChange={(x) => setE({ ...e, labelPrinterId: x.target.value || null })}><option value="">{tx('Default')}</option>{printers.filter((p) => p.kind === 'Label').map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}</select></label>
        <label>{tx('Document printer name (shown to staff)')}<input value={e.documentPrinter ?? ''} onChange={(x) => setE({ ...e, documentPrinter: x.target.value })} placeholder={tx('e.g. ADM-LASER01')} /></label>
        <label className="check"><input type="checkbox" checked={e.isActive} onChange={(x) => setE({ ...e, isActive: x.target.checked })} />{' '}{tx('In use')}</label></div>
        {error && <div className="error" role="alert">{error}</div>}
        <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={() => setE(null)}>{tx('Cancel')}</button></div></Modal>}
      {error && !e && <p className="error">{error}</p>}
    </section>
  );
}

function PortalSettings() {
  const [s, setS] = useState<any>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api('/api/portal/settings').then(setS).catch((e) => setError(errText(e))); }, []);
  const toggle = async (on: boolean) => {
    setError(null); setMsg(null); setS({ ...s, autoSendOnBooking: on });
    try { await api('/api/portal/settings', { method: 'PUT', body: { autoSendOnBooking: on } }); setMsg(tx('Saved.')); } catch (x: any) { setS({ ...s, autoSendOnBooking: !on }); setError(x?.body?.errors?.join(' ') ?? errText(x)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Patient portal links')}</h2>
      {!s ? (error ? <p className="error">{error}</p> : <p>{tx('Loading…')}</p>) : <>
        <label className="check"><input type="checkbox" checked={s.autoSendOnBooking} disabled={!s.remindersLicensed} onChange={(e) => toggle(e.target.checked)} />{' '}{tx('Send a portal link by SMS automatically when a procedure is booked')}</label>
        <p className="hint">{s.remindersLicensed ? tx('Sent only if the patient has a mobile number and no active link. The portal shows their procedure, the pre-admission questionnaire and any issued estimate to accept. Quiet hours apply.') : tx('Needs the Reminders module (SMS gateway).')}</p>
      </>}
      {msg && <p className="ok-text">{msg}</p>}
      {error && s && <p className="error" role="alert">{error}</p>}
    </section>
  );
}

const textNames: Record<string, string> = { Pending: 'Waiting to be read', Done: 'Searchable', NoText: 'No text found', Failed: 'Could not be read' };
function DocumentText() {
  const [s, setS] = useState<any>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = () => api('/api/admin/document-text').then(setS).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);
  const retry = async () => { setError(null); setMsg(null); try { const r = await api('/api/admin/document-text/retry', { body: {} }); setMsg(tx('{0} document(s) queued again.', r?.queued ?? 0)); load(); } catch (x) { setError(errText(x)); } };
  const counts: Record<string, number> = s?.summary?.counts ?? {};
  return (
    <section className="card stack">
      <h2>{tx('Text recognition (OCR) on documents')}</h2>
      <p className="hint">{tx('Scanned and uploaded documents are read in the background so staff can search inside them on the patient record. The text is stored encrypted and searched one patient at a time.')}</p>
      {!s ? (error ? <p className="error">{error}</p> : <p>{tx('Loading…')}</p>) : <>
        {s.engineProblem && <p className="error" role="alert">{s.engineProblem}</p>}
        <p>{Object.keys(textNames).map((k) => `${textNames[k]}: ${counts[k] ?? 0}`).join(' · ')}</p>
        {s.summary?.lastProblem && <p className="small muted">{tx('Last problem:')}{' '}{s.summary.lastProblem}</p>}
        {((counts.Failed ?? 0) > 0 || s.engineProblem) && <div><button className="btn btn-light" onClick={retry}>{tx('Try failed documents again')}</button></div>}
      </>}
      {msg && <p className="ok-text">{msg}</p>}
    </section>
  );
}

function WebsiteLog() {
  const [level, setLevel] = useState('WRN');
  const [lines, setLines] = useState<any[] | null>(null);
  const [open, setOpen] = useState<number | null>(null);
  const load = (l = level) => api<any[]>(`/api/admin/logs?level=${l}&take=200`).then(setLines).catch(() => setLines([]));
  useEffect(() => { load(); }, []); // eslint-disable-line react-hooks/exhaustive-deps
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Website log')}</h2>
        <div className="row"><label>{tx('Show')}<select value={level} onChange={(e) => { setLevel(e.target.value); load(e.target.value); }}>
          <option value="ERR">{tx('Errors only')}</option><option value="WRN">{tx('Warnings and errors')}</option><option value="INF">{tx('Everything')}</option></select></label>
          <button className="btn btn-light btn-small" onClick={() => load()}>{tx('Refresh')}</button></div></div>
      <p className="hint">{tx('The website writes a log file every day on the server (C:\\ProgramData\\BrightPAS\\logs, kept 30 days; Setup option 5 collects it). No patient details are written to it. When a user sees "Something went wrong … reference ABC12345", search for that reference here.')}</p>
      {!lines ? <p>{tx('Loading…')}</p> : lines.length === 0 ? <p className="ok-text">{tx('Nothing to show.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Website log (scrolls sideways)')}><table className="results compact"><thead><tr><th>{tx('When')}</th><th>{tx('Level')}</th><th>{tx('Where')}</th><th>{tx('What happened')}</th></tr></thead>
          <tbody>{lines.map((l, i) => (
            <tr key={i}><td className="small">{l.time.slice(0, 19)}</td><td><span className={`badge ${l.level === 'ERR' || l.level === 'FTL' ? 'warn' : l.level === 'WRN' ? '' : 'off'}`}>{({ ERR: 'Error', FTL: 'Fatal', WRN: 'Warning', INF: 'Info', DBG: 'Debug' } as any)[l.level] ?? l.level}</span></td>
              <td className="small">{l.source.replace(/^BrightPAS\./, '')}</td>
              <td className="small">{l.text.split('\n')[0]}{l.text.includes('\n') && <> <button className="btn btn-link btn-small" onClick={() => setOpen(open === i ? null : i)}>{open === i ? tx('Hide detail') : tx('Detail')}</button>{open === i && <pre className="mono-box raw">{l.text}</pre>}</>}</td></tr>))}</tbody></table></div>)}
    </section>
  );
}

function Delegates() {
  const [list, setList] = useState<any[] | null>(null);
  const [users, setUsers] = useState<any[]>([]);
  const [clinicians, setClinicians] = useState<any[]>([]);
  const [f, setF] = useState({ userName: '', clinicianId: '' });
  const [error, setError] = useState<string | null>(null);
  const load = () => api<any[]>('/api/portal/delegates').then(setList).catch((x) => setError(errText(x)));
  useEffect(() => { load(); api<any[]>('/api/admin/users').then(setUsers).catch(() => undefined); api<any[]>('/api/organisation/clinicians').then(setClinicians).catch(() => undefined); }, []);
  const add = async () => { setError(null); try { await api('/api/portal/delegates', { body: f }); setF({ userName: '', clinicianId: '' }); load(); } catch (x: any) { setError(x?.body?.errors?.join(' ') ?? errText(x)); } };
  const remove = async (d: any) => { setError(null); try { await api('/api/portal/delegates/remove', { body: { userName: d.userName, clinicianId: d.clinicianId } }); load(); } catch (x) { setError(errText(x)); } };
  return (
    <section className="card stack">
      <h2>{tx('Practice assistants (portal)')}</h2>
      <p className="hint">{tx('A PA sees the portal for each specialist they are linked to. Specialists themselves are linked by user name in Organisation set-up › Clinicians.')}</p>
      {list && list.length > 0 && <ul className="plain">{list.map((d) => <li key={d.id}>{d.userName} → {d.clinician} <button className="btn btn-link" onClick={() => remove(d)}>{tx('Remove')}</button></li>)}</ul>}
      <div className="row">
        <label>{tx('PA user')}<select value={f.userName} onChange={(e) => setF({ ...f, userName: e.target.value })}><option value="">{tx('Choose…')}</option>{users.filter((u) => u.isActive).map((u) => <option key={u.id} value={u.userName}>{u.displayName} ({u.userName})</option>)}</select></label>
        <label>{tx('Works for')}<select value={f.clinicianId} onChange={(e) => setF({ ...f, clinicianId: e.target.value })}><option value="">{tx('Choose…')}</option>{clinicians.map((c: any) => <option key={c.id} value={c.id}>{c.name}</option>)}</select></label>
        <button className="btn btn-light" disabled={!f.userName || !f.clinicianId} onClick={add}>{tx('Link')}</button>
      </div>
      {error && <p className="error">{error}</p>}
    </section>
  );
}

/** 0.40.0 (ADR 0057): Microsoft 365 (Entra ID) sign-in. Accounts are linked by email address; nobody gets an account this way. */
function MicrosoftSignIn() {
  const [s, setS] = useState<any>(null);
  const [secret, setSecret] = useState('');
  const [msg, setMsg] = useState<string | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const load = () => api('/api/admin/microsoft-signin').then(setS).catch((e) => setErrors([errText(e)]));
  useEffect(() => { load(); }, []);
  const save = async () => {
    setErrors([]); setMsg(null);
    try { await api('/api/admin/microsoft-signin', { method: 'PUT', body: { ...s, clientSecret: secret || null } }); setSecret(''); setMsg(tx('Saved.')); load(); }
    catch (x: any) { setErrors(x?.body?.errors ?? [errText(x)]); }
  };
  if (!s) return <section className="card">{errors.length ? <div className="error" role="alert">{errors.join(' ')}</div> : <p>{tx('Loading…')}</p>}</section>;
  return (
    <section className="card stack">
      <h2>{tx('Sign in with Microsoft 365')}</h2>
      <p className="small">{tx('Staff and contractors sign in with their Microsoft 365 account. Contractors are invited as')}{' '}<strong>{tx('guests')}</strong>{' '}{tx('in your Microsoft 365 (Entra ID). The first time, BrightPAS links the Microsoft account to the BrightPAS account with the same email address – it never creates accounts, and what each person can see still comes from their BrightPAS roles. Username and password sign-in stays available.')}</p>
      <label className="check"><input type="checkbox" checked={s.enabled} onChange={(e) => setS({ ...s, enabled: e.target.checked })} />{' '}{tx('Show "Sign in with Microsoft 365" on the sign-in page')}</label>
      <div className="form-grid">
        <label>{tx('Directory (tenant) ID')}<input value={s.tenantId ?? ''} onChange={(e) => setS({ ...s, tenantId: e.target.value })} placeholder={tx('from the Entra app registration')} /></label>
        <label>{tx('Application (client) ID')}<input value={s.clientId ?? ''} onChange={(e) => setS({ ...s, clientId: e.target.value })} /></label>
        <label>{tx('Client secret value')}<input type="password" autoComplete="new-password" value={secret} onChange={(e) => setSecret(e.target.value)} placeholder={s.hasSecret ? tx('saved – type to replace') : ''} /></label>
        <label>{tx('BrightPAS address')}<input value={s.publicUrl ?? ''} onChange={(e) => setS({ ...s, publicUrl: e.target.value })} placeholder={tx('https://pas.example.co.nz')} /></label>
      </div>
      <p className="hint">{tx('In the Entra app registration add the redirect address')}{' '}<code>{(s.publicUrl || 'https://your-address').replace(/\/$/, '')}{tx('/api/auth/microsoft/callback')}</code>{' '}{tx('(platform "Web").')}</p>
      <label className="check"><input type="checkbox" checked={s.trustMicrosoftMfa} onChange={(e) => setS({ ...s, trustMicrosoftMfa: e.target.checked })} />{' '}{tx('Accept Microsoft\'s two-step sign-in instead of the BrightPAS code (only when Microsoft confirms it was done)')}</label>
      {errors.length > 0 && <div className="error" role="alert">{errors.map((e) => <div key={e}>{e}</div>)}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <div><button className="btn btn-primary" onClick={save}>{tx('Save')}</button></div>
    </section>
  );
}

/** 0.48.0 (ADR 0065): single sign-on with any OpenID Connect provider (Okta, Google Workspace, Keycloak, AD FS, NHS CIS2…). */
function SingleSignOn() {
  const [s, setS] = useState<any>(null);
  const [secret, setSecret] = useState('');
  const [msg, setMsg] = useState<string | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const load = () => api('/api/admin/sso').then(setS).catch((e) => setErrors([errText(e)]));
  useEffect(() => { load(); }, []);
  const save = async () => {
    setErrors([]); setMsg(null);
    try { await api('/api/admin/sso', { method: 'PUT', body: { ...s, clientSecret: secret || null } }); setSecret(''); setMsg(tx('Saved.')); load(); }
    catch (x: any) { setErrors(x?.body?.errors ?? [errText(x)]); }
  };
  if (!s) return <section className="card">{errors.length ? <div className="error" role="alert">{errors.join(' ')}</div> : <p>{tx('Loading…')}</p>}</section>;
  return (
    <section className="card stack">
      <h2>{tx('Single sign-on (any OpenID Connect provider)')}</h2>
      <p className="small">{tx('For Okta, Google Workspace, Ping, Keycloak, AD FS or a government identity service. Same rules as Microsoft 365: accounts are linked by email address the first time, nobody gets an account this way, and roles still come from BrightPAS.')}</p>
      <label className="check"><input type="checkbox" checked={s.enabled} onChange={(e) => setS({ ...s, enabled: e.target.checked })} />{' '}{tx('Show the single sign-on button on the sign-in page')}</label>
      <div className="form-grid">
        <label>{tx('Words on the button')}<input value={s.buttonText ?? ''} maxLength={40} onChange={(e) => setS({ ...s, buttonText: e.target.value })} placeholder={tx('e.g. Sign in with Okta')} /></label>
        <label>{tx('Issuer address')}<input value={s.issuer ?? ''} onChange={(e) => setS({ ...s, issuer: e.target.value })} placeholder="https://login.example.com" /></label>
        <label>{tx('Client ID')}<input value={s.clientId ?? ''} onChange={(e) => setS({ ...s, clientId: e.target.value })} /></label>
        <label>{tx('Client secret')}<input type="password" autoComplete="new-password" value={secret} onChange={(e) => setSecret(e.target.value)} placeholder={s.hasSecret ? tx('saved – type to replace') : ''} /></label>
        <label>{tx('BrightPAS address')}<input value={s.publicUrl ?? ''} onChange={(e) => setS({ ...s, publicUrl: e.target.value })} placeholder={tx('https://pas.example.co.nz')} /></label>
        <label>{tx('Extra scopes (optional)')}<input value={s.scopes ?? ''} onChange={(e) => setS({ ...s, scopes: e.target.value })} placeholder="groups" /></label>
      </div>
      <p className="hint">{tx('Register this redirect address with the provider:')}{' '}<code>{(s.publicUrl || 'https://your-address').replace(/\/$/, '')}/api/auth/oidc/callback</code></p>
      <label className="check"><input type="checkbox" checked={s.trustProviderMfa} onChange={(e) => setS({ ...s, trustProviderMfa: e.target.checked })} />{' '}{tx("Accept the provider's two-step sign-in instead of the BrightPAS code (only when the provider confirms it was done)")}</label>
      {errors.length > 0 && <div className="error" role="alert">{errors.map((e) => <div key={e}>{e}</div>)}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <div><button className="btn btn-primary" onClick={save}>{tx('Save single sign-on')}</button></div>
    </section>
  );
}

/** 0.48.0 (ADR 0065): copy of the audit trail to the organisation's security monitoring (SIEM). */
function AuditForwarding() {
  const [s, setS] = useState<any>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const load = () => api('/api/admin/audit-forwarding').then(setS).catch((e) => setErrors([errText(e)]));
  useEffect(() => { load(); }, []);
  const save = async () => {
    setErrors([]); setMsg(null);
    try { await api('/api/admin/audit-forwarding', { method: 'PUT', body: { mode: s.mode, folder: s.folder, host: s.host, port: Number(s.port) || 0, tls: s.tls } }); setMsg(tx('Saved.')); load(); }
    catch (x: any) { setErrors(x?.body?.errors ?? [errText(x)]); }
  };
  if (!s) return <section className="card">{errors.length ? <div className="error" role="alert">{errors.join(' ')}</div> : <p>{tx('Loading…')}</p>}</section>;
  return (
    <section className="card stack">
      <h2>{tx('Copy the audit trail to security monitoring (SIEM)')}</h2>
      <p className="small">{tx('Every audit entry is copied once, in order: who, what, which record, when, from where and why – never names or clinical text. Each entry carries its hash so the copy can be checked.')}</p>
      <label className="narrow-row">{tx('Send to')}
        <select value={s.mode} onChange={(e) => setS({ ...s, mode: e.target.value })}>
          <option value="off">{tx('Off')}</option><option value="syslog">{tx('Syslog server (RFC 5424)')}</option><option value="file">{tx('Files in a folder the SIEM collects')}</option>
        </select>
      </label>
      {s.mode === 'syslog' && <div className="form-grid">
        <label>{tx('Server')}<input value={s.host ?? ''} onChange={(e) => setS({ ...s, host: e.target.value })} placeholder="siem.hospital.local" /></label>
        <label>{tx('Port')}<input inputMode="numeric" value={s.port} onChange={(e) => setS({ ...s, port: e.target.value })} /></label>
        <label className="check"><input type="checkbox" checked={s.tls} onChange={(e) => setS({ ...s, tls: e.target.checked })} />{' '}{tx('Encrypt (TLS)')}</label>
      </div>}
      {s.mode === 'file' && <label>{tx('Folder')}<input value={s.folder ?? ''} onChange={(e) => setS({ ...s, folder: e.target.value })} placeholder="D:\\SIEM\\BrightPAS" /></label>}
      {s.mode !== 'off' && <p className="hint">{s.lastSentAt ? tx('Last sent {0}, up to entry {1}.', nzDateTime(s.lastSentAt), s.lastSequence) : tx('Nothing sent yet.')}{s.lastError && <> {tx('Last problem:')} {s.lastError}</>}</p>}
      {errors.length > 0 && <div className="error" role="alert">{errors.map((e) => <div key={e}>{e}</div>)}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <div><button className="btn btn-primary" onClick={save}>{tx('Save audit copy')}</button></div>
    </section>
  );
}

/** 0.40.0 (ADR 0057): what people connecting from outside (phones at home, contractors through Cloudflare Access) can reach. */
function RemoteAccess() {
  const [d, setD] = useState<any>(null);
  const [f, setF] = useState<{ internalNetworks: string; trustedProxies: string; clientIpHeader: string; blockedAreas: string[] } | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const load = () => api<any>('/api/admin/remote-access').then((r) => {
    setD(r);
    setF({ internalNetworks: r.settings.internalNetworks.join(', '), trustedProxies: r.settings.trustedProxies.join(', '), clientIpHeader: r.settings.clientIpHeader, blockedAreas: r.settings.blockedAreas });
  }).catch((e) => setErrors([errText(e)]));
  useEffect(() => { load(); }, []);
  const list = (v: string) => v.split(/[,\n;]/).map((x) => x.trim()).filter(Boolean);
  const save = async () => {
    if (!f) return;
    setErrors([]); setMsg(null);
    try { await api('/api/admin/remote-access', { method: 'PUT', body: { internalNetworks: list(f.internalNetworks), trustedProxies: list(f.trustedProxies), clientIpHeader: f.clientIpHeader, blockedAreas: f.blockedAreas } }); setMsg(tx('Saved.')); load(); }
    catch (x: any) { setErrors(x?.body?.errors ?? [errText(x)]); }
  };
  if (!d || !f) return <section className="card">{errors.length ? <div className="error" role="alert">{errors.join(' ')}</div> : <p>{tx('Loading…')}</p>}</section>;
  const toggle = (k: string) => setF({ ...f, blockedAreas: f.blockedAreas.includes(k) ? f.blockedAreas.filter((x) => x !== k) : [...f.blockedAreas, k] });
  return (
    <section className="card stack">
      <h2>{tx('Access from outside')}</h2>
      <p className="small">{tx('Put BrightPAS behind')}{' '}<strong>{tx('Cloudflare Access')}</strong>{' '}{tx('(or the hospital VPN) – never open it straight to the internet. BrightPAS then keeps the areas ticked below on site or VPN only. Patient links (questionnaires, consent, payments, portal) always work from outside.')}</p>
      <p className="small">{tx('You are connected from')}{' '}<code>{d.you.address ?? tx('this server')}</code> – {d.you.external ? <strong>{tx('outside')}</strong> : tx('inside')}{' '}{tx('the hospital network.')}</p>
      <label>{tx('Inside networks (addresses that count as on site)')}<textarea rows={2} value={f.internalNetworks} onChange={(e) => setF({ ...f, internalNetworks: e.target.value })} /></label>
      <div className="form-grid">
        <label>{tx('Trusted tunnel or proxy addresses')}<input value={f.trustedProxies} onChange={(e) => setF({ ...f, trustedProxies: e.target.value })} /></label>
        <label>{tx('Header with the real address')}<input value={f.clientIpHeader} onChange={(e) => setF({ ...f, clientIpHeader: e.target.value })} /></label>
      </div>
      <p className="hint">{tx('Cloudflare Tunnel runs on this server, so the tunnel address is 127.0.0.1 and the header is CF-Connecting-IP. The header is only believed when it comes from a trusted address.')}</p>
      <fieldset className="stack"><legend>{tx('Only on site or over the VPN')}</legend>
        {d.areas.map((a: any) => <label key={a.key} className="check"><input type="checkbox" checked={f.blockedAreas.includes(a.key)} onChange={() => toggle(a.key)} /> {a.label}</label>)}
      </fieldset>
      {errors.length > 0 && <div className="error" role="alert">{errors.map((e) => <div key={e}>{e}</div>)}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}
      <div><button className="btn btn-primary" onClick={save}>{tx('Save')}</button></div>
    </section>
  );
}
