import { useState } from 'react';
import { api, errText, fileToText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import PatientPicker from '../components/PatientPicker';
import { day, Form, localNow, post, Table, useFrame, useLoad, usePatient, warn, when } from '../components/SpecKit';
import { tx } from '../i18n';

// Apps and devices (0.73.0, ADR 0090): staff app (messages, paging, on-call), patient kiosk (staff side and the kiosk screen),
// nurse call with locations and wearables.

const PRIORITIES: [string, string][] = [['Routine', 'Routine'], ['Urgent', 'Urgent'], ['Emergency', 'Emergency']];
const isOpen = (p: any) => p.status === 'Sent' || p.status === 'Escalated';

export function StaffApp() {
  const { can, me } = useSession();
  const f = useFrame('messages', [['messages', 'Messages'], ['pages', 'Pages'], ['oncall', 'On call'], ...(can(Perm.StaffAppRota) ? [['switchboard', 'Switchboard'] as [string, string]] : [])]);
  const convs = useLoad<any[]>(f.current === 'messages' ? '/api/staffapp/conversations' : null, f.tick);
  const [openId, setOpenId] = useState<string | null>(null);
  const [tick, setTick] = useState(0);
  const msgs = useLoad<any[]>(openId ? `/api/staffapp/conversations/${openId}` : null, f.tick + tick);
  const [reply, setReply] = useState('');
  const [error, setError] = useState<string | null>(null);
  const pages = useLoad<any[]>(f.current === 'pages' ? '/api/staffapp/pages/mine' : null, f.tick + tick);
  const rota = useLoad<any[]>(f.current === 'oncall' || f.current === 'pages' ? '/api/staffapp/oncall?days=14' : null, f.tick);
  const board = useLoad<any[]>(f.current === 'switchboard' ? '/api/staffapp/pages/recent' : null, f.tick + tick);
  const teams = [...new Set((rota.data ?? []).map((r) => r.team as string))];
  const newConv: Form = { title: tx('New conversation'), button: 'Send', fields: [{ k: 'subject', label: 'Subject' }, { k: 'members', label: 'To (user names, separated by commas)' }, { k: 'text', label: 'Message', type: 'textarea' }],
    send: (v) => post('/api/staffapp/conversations', { subject: v.subject, members: v.members.split(',').map((m) => m.trim()).filter(Boolean), text: v.text }) };
  const newPage: Form = { title: tx('Send a page'), button: 'Send page', fields: [{ k: 'team', label: 'Team', type: 'select', options: teams.map((t) => [t, t] as [string, string]) }, { k: 'priority', label: 'Priority', type: 'select', options: PRIORITIES }, { k: 'message', label: 'Message', type: 'textarea' }, { k: 'callBack', label: 'Call back on (optional)' }],
    send: (v) => post('/api/staffapp/pages', { team: v.team, priority: v.priority, message: v.message, callBack: v.callBack || null }) };
  const rotaForm: Form = { title: tx('Set who is on call'), button: 'Save', fields: [{ k: 'team', label: 'Team' }, { k: 'date', label: 'Date', type: 'date' }, { k: 'userName', label: 'On call (user name)' }, { k: 'backup', label: 'Backup (user name, optional)' }],
    send: (v) => post('/api/staffapp/oncall', { team: v.team, date: v.date, userName: v.userName, backup: v.backup || null }) };
  const act = async (fn: () => Promise<unknown>) => { setError(null); try { await fn(); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  const pageRows = (rows: any[], mine: boolean) => (
    <Table label="Pages" heads={['Sent', 'Team', 'To', 'Priority', 'Message', 'Status', '']}>
      {rows.map((p) => <tr key={p.id}><td>{nzDateTime(p.sentAt)}</td><td>{p.team}</td><td>{p.escalatedTo ? `${p.to} → ${p.escalatedTo}` : p.to}</td><td>{p.priority === 'Routine' ? tx('Routine') : <span className="pill amber">{tx(p.priority)}</span>}</td>
        <td>{p.message}{p.callBack && <div className="small">{tx('Call back on')} {p.callBack}</div>}</td><td>{tx(p.status)}{p.ackBy && <div className="small">{p.ackBy} {nzDateTime(p.ackAt)}</div>}</td>
        <td>{mine && isOpen(p) && (p.to === me?.userName || p.escalatedTo === me?.userName) && <button className="btn btn-small" onClick={() => act(() => post(`/api/staffapp/pages/${p.id}/ack`, {}))}>{tx('Acknowledge')}</button>}</td></tr>)}
    </Table>);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Staff app')}</h1><p className="muted">{tx('Messages between staff, pages to whoever is on call, and the on-call rota. Add BrightPAS to your phone’s home screen to use it as an app.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {f.current === 'messages' && <div className="stack">
        {can(Perm.StaffAppUse) && <div className="row"><button className="btn" onClick={() => f.setForm(newConv)}>{tx('New conversation')}</button></div>}
        {convs.data && (convs.data.length === 0 ? <p>{tx('No messages yet.')}</p> : <Table label="Conversations" heads={['Subject', 'People', 'Last message', 'Unread', '']}>
          {convs.data.map((c) => <tr key={c.id}><td>{c.subject}</td><td>{c.members.join(', ')}</td><td>{nzDateTime(c.lastAt)}</td><td>{c.unread > 0 ? <span className="pill amber">{c.unread}</span> : '–'}</td>
            <td><button className="btn btn-light btn-small" onClick={() => setOpenId(c.id)}>{tx('Open')}</button></td></tr>)}
        </Table>)}
        {openId && msgs.data && <section className="card stack">
          <div tabIndex={0} role="region" aria-label={tx('Messages')} className="table-scroll">{msgs.data.map((m) => <p key={m.id}><strong>{m.by}</strong> <span className="small muted">{nzDateTime(m.at)}</span><br />{m.text}</p>)}</div>
          {can(Perm.StaffAppUse) && <div className="row"><label>{tx('Reply')}<textarea value={reply} maxLength={2000} onChange={(e) => setReply(e.target.value)} /></label>
            <button className="btn" onClick={() => act(async () => { await post(`/api/staffapp/conversations/${openId}/messages`, { text: reply }); setReply(''); })}>{tx('Send reply')}</button></div>}
        </section>}
      </div>}
      {f.current === 'pages' && <div className="stack">
        {can(Perm.StaffAppUse) && <div className="row"><button className="btn" disabled={teams.length === 0} onClick={() => f.setForm(newPage)}>{tx('Send a page')}</button></div>}
        <p className="muted">{tx('A page not acknowledged goes to the backup after 2 minutes (emergency), 5 minutes (urgent) or 15 minutes (routine).')}</p>
        {pages.data && (pages.data.length === 0 ? <p>{tx('No pages.')}</p> : pageRows(pages.data, true))}
      </div>}
      {f.current === 'oncall' && <div className="stack">
        {can(Perm.StaffAppRota) && <div className="row"><button className="btn" onClick={() => f.setForm(rotaForm)}>{tx('Set who is on call')}</button></div>}
        {rota.data && (rota.data.length === 0 ? <p>{tx('Nobody is on the on-call rota for the next two weeks.')}</p> : <Table label="On-call rota" heads={['Date', 'Team', 'On call', 'Backup']}>
          {rota.data.map((r) => <tr key={r.id}><td>{day(r.date)}</td><td>{r.team}</td><td>{r.userName}</td><td>{r.backup ?? '–'}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'switchboard' && board.data && (board.data.length === 0 ? <p>{tx('No pages in the last day.')}</p> : pageRows(board.data, false))}
      {f.modal}
    </div>
  );
}

export function KioskAdmin() {
  const f = useFrame('today', [['today', 'Today’s check-ins'], ['interpreters', 'Interpreters'], ['places', 'Places and directions']]);
  const today = useLoad<any[]>(f.current === 'today' ? '/api/kiosk/today' : null, f.tick);
  const interp = useLoad<any[]>(f.current === 'interpreters' ? '/api/kiosk/interpreters' : null, f.tick);
  const places = useLoad<any[]>(f.current === 'places' ? '/api/kiosk/places' : null, f.tick);
  const [patient, setPatient] = usePatient(f.params.get('patient'));
  const STATUSES: [string, string][] = [['Requested', 'Requested'], ['Booked', 'Booked'], ['Done', 'Done'], ['Cancelled', 'Cancelled']];
  const interpForm = (b?: any): Form => ({ title: tx(b ? 'Change interpreter booking' : 'Book an interpreter'), button: 'Save',
    fields: [{ k: 'language', label: 'Language', initial: b?.language }, { k: 'neededAt', label: 'When', type: 'datetime', initial: b ? localIso(b.neededAt) : localNow() }, { k: 'minutes', label: 'Minutes needed', type: 'number', initial: String(b?.minutes ?? 60) },
      { k: 'for', label: 'For', initial: b?.for }, { k: 'inPerson', label: 'In person (not phone or video)', type: 'check', initial: String(b?.inPerson ?? false) }, { k: 'status', label: 'Status', type: 'select', options: STATUSES, initial: b?.status }, { k: 'interpreter', label: 'Interpreter (when booked)', initial: b?.interpreter ?? '' }],
    send: (v) => post('/api/kiosk/interpreters', { id: b?.id ?? null, patientId: b?.patientId ?? patient!.id, language: v.language, neededAt: when(v.neededAt), minutes: Number(v.minutes), for: v.for, inPerson: v.inPerson === 'true', status: v.status, interpreter: v.interpreter || null }) });
  const placeForm = (p?: any): Form => ({ title: tx(p ? 'Change place' : 'Add a place'), button: 'Save',
    fields: [{ k: 'name', label: 'Name', initial: p?.name }, { k: 'directions', label: 'Directions', type: 'textarea', initial: p?.directions }, { k: 'match', label: 'Clinic names containing (optional)', initial: p?.match ?? '' }, { k: 'isActive', label: 'In use', type: 'check', initial: String(p?.isActive ?? true) }],
    send: (v) => post('/api/kiosk/places', { id: p?.id ?? null, name: v.name, directions: v.directions, match: v.match || null, isActive: v.isActive === 'true' }) });
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Patient kiosk')}</h1><p className="muted">{tx('Patients check themselves in on the kiosk with their family name and date of birth. The kiosk shows only their first name, appointment time and where to go.')}</p></div>
      {f.head}{f.note}
      {f.current === 'today' && today.data && (today.data.length === 0 ? <p>{tx('Nobody has checked in on a kiosk today.')}</p> : <Table label="Kiosk check-ins" heads={['Time', 'Patient', 'Checked in', 'Sent to', 'Kiosk']}>
        {today.data.map((c) => <tr key={c.id}><td>{nzDateTime(c.at)}</td><td>{c.patient}</td><td>{c.arrived ? c.detail : warn(c.detail)}</td><td>{c.placeName ?? '–'}</td><td>{c.kiosk}</td></tr>)}
      </Table>)}
      {f.current === 'interpreters' && <div className="stack">
        <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
        {patient && <div className="row"><button className="btn" onClick={() => f.setForm(interpForm())}>{tx('Book an interpreter')}</button></div>}
        {interp.data && (interp.data.length === 0 ? <p>{tx('No interpreter bookings.')}</p> : <Table label="Interpreter bookings" heads={['When', 'Patient', 'Language', 'For', 'How', 'Status', '']}>
          {interp.data.map(({ booking: b, patient: name }) => <tr key={b.id}><td>{nzDateTime(b.neededAt)} ({b.minutes} {tx('min')})</td><td>{name}</td><td>{b.language}</td><td>{b.for}</td><td>{b.inPerson ? tx('In person') : tx('Phone or video')}</td>
            <td>{b.status === 'Requested' ? warn(tx('Requested')) : tx(b.status)}{b.interpreter && <div className="small">{b.interpreter}</div>}</td><td><button className="btn btn-light btn-small" onClick={() => f.setForm(interpForm(b))}>{tx('Change')}</button></td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'places' && <div className="stack">
        <div className="row"><button className="btn" onClick={() => f.setForm(placeForm())}>{tx('Add a place')}</button></div>
        {places.data && <Table label="Places" heads={['Name', 'Directions', 'Clinics', 'In use', '']}>
          {places.data.map((p) => <tr key={p.id}><td>{p.name}</td><td>{p.directions}</td><td>{p.match ?? '–'}</td><td>{p.isActive ? tx('Yes') : tx('No')}</td><td><button className="btn btn-light btn-small" onClick={() => f.setForm(placeForm(p))}>{tx('Change')}</button></td></tr>)}
        </Table>}
      </div>}
      {f.modal}
    </div>
  );
}

const localIso = (iso: string) => { const d = new Date(iso); d.setMinutes(d.getMinutes() - d.getTimezoneOffset()); return d.toISOString().slice(0, 16); };

/** The kiosk screen itself: big, simple, nothing else on it. Clears itself after showing the result. */
export function KioskScreen() {
  const [family, setFamily] = useState('');
  const [dob, setDob] = useState('');
  const [result, setResult] = useState<any | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const clear = () => { setFamily(''); setDob(''); setResult(null); setError(null); };
  const go = async () => {
    setError(null); setBusy(true);
    try { setResult(await post('/api/kiosk/checkin', { familyName: family, dateOfBirth: dob })); setTimeout(clear, 20000); } catch (e) { setError(errText(e)); } finally { setBusy(false); }
  };
  return (
    <main className="kiosk stack-lg">
      <h1>{tx('Welcome – check in here')}</h1>
      {!result && <div className="card stack">
        <label>{tx('Family name (surname)')}<input value={family} autoComplete="off" onChange={(e) => setFamily(e.target.value)} /></label>
        <label>{tx('Date of birth')}<input type="date" value={dob} onChange={(e) => setDob(e.target.value)} /></label>
        {error && <div className="error" role="alert">{error}</div>}
        <button className="btn" disabled={busy || !family.trim() || !dob} onClick={go}>{tx('Check in')}</button>
      </div>}
      {result && <div className="card stack" role="status">
        <h2>{tx(result.message)}</h2>
        {result.appointments.map((a: string) => <p key={a}>{a}</p>)}
        {result.place && <p><strong>{tx('Please go to:')} {result.place}</strong><br />{result.directions}</p>}
        <button className="btn" onClick={clear}>{tx('Done')}</button>
      </div>}
    </main>
  );
}

export function NurseCall() {
  const { can } = useSession();
  const f = useFrame('calls', [['calls', 'Calls'], ['locations', 'Where is…'], ['wearables', 'Wearables'], ...(can(Perm.NcManage) ? [['import', 'Import'] as [string, string]] : [])]);
  const [tick, setTick] = useState(0);
  const open = useLoad<any[]>(f.current === 'calls' ? '/api/nursecall/open' : null, f.tick + tick);
  const stats = useLoad<any>(f.current === 'calls' ? '/api/nursecall/stats?days=7' : null, f.tick + tick);
  const [find, setFind] = useState('');
  const tags = useLoad<any[]>(f.current === 'locations' ? `/api/nursecall/tags?find=${encodeURIComponent(find)}` : null, f.tick);
  const alerts = useLoad<any[]>(f.current === 'wearables' ? '/api/nursecall/alerts?hours=12' : null, f.tick);
  const [patient, setPatient] = usePatient(f.params.get('patient'));
  const readings = useLoad<any[]>(f.current === 'wearables' && patient ? `/api/nursecall/patients/${patient.id}/readings` : null, f.tick);
  const [error, setError] = useState<string | null>(null);
  const [imported, setImported] = useState<string | null>(null);
  const KINDS: [string, string][] = [['Call', 'Call'], ['Bathroom', 'Bathroom'], ['StaffAssist', 'Staff assist'], ['Emergency', 'Emergency']];
  const callForm: Form = { title: tx('Record a call'), button: 'Save', fields: [{ k: 'location', label: 'Room or bed' }, { k: 'kind', label: 'Type', type: 'select', options: KINDS }], send: (v) => post('/api/nursecall/calls', { location: v.location, kind: v.kind }) };
  const tagForm: Form = { title: tx('Register a tag'), button: 'Save', fields: [{ k: 'code', label: 'Tag code' }, { k: 'kind', label: 'Worn by', type: 'select', options: [['Staff', 'Staff'], ['Equipment', 'Equipment'], ['Patient', 'Patient (choose on the Wearables tab first)']] }, { k: 'label', label: 'Label' }],
    send: (v) => post('/api/nursecall/tags', { code: v.code, kind: v.kind, label: v.label, patientId: v.kind === 'Patient' ? patient?.id ?? null : null, isActive: true }) };
  const readingForm: Form = { title: tx('Add a reading'), button: 'Save', fields: [{ k: 'kind', label: 'Reading', type: 'select', options: [['HeartRate', 'Heart rate'], ['SpO2', 'Oxygen saturation'], ['Temperature', 'Temperature'], ['RespRate', 'Breathing rate']] }, { k: 'value', label: 'Value', type: 'number' }],
    send: (v) => post('/api/nursecall/readings', { patientId: patient!.id, kind: v.kind, value: Number(v.value) }).then((r: any) => (r.warning ? { warnings: r.warning } : r)) };
  const answer = async (id: string) => { setError(null); try { await post(`/api/nursecall/calls/${id}/answer`, {}); setTick((n) => n + 1); } catch (e) { setError(errText(e)); } };
  const upload = async (file: File | undefined) => {
    if (!file) return; setError(null); setImported(null);
    try { const r = await api<{ done: number; errors: string[] }>('/api/nursecall/import', { body: { text: await fileToText(file) } }); setImported(`${r.done} ${tx('event(s) imported.')} ${r.errors.join(' ')}`); } catch (e) { setError(errText(e)); }
  };
  const mins = (from: string) => Math.max(0, Math.round((Date.now() - new Date(from).getTime()) / 60000));
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Nurse call, locations and wearables')}</h1><p className="muted">{tx('Calls waiting and response times, where tagged staff, patients and equipment were last seen, and wearable readings with warning signs.')}</p></div>
      {f.head}{f.note}
      {error && <div className="error" role="alert">{error}</div>}
      {f.current === 'calls' && <div className="stack">
        {stats.data && <p className="muted">{tx('Last 7 days')}: {stats.data.calls} {tx('calls')}, {tx('average answer')} {stats.data.averageMinutes ?? '–'} {tx('min')}, {tx('longest')} {stats.data.longestMinutes ?? '–'} {tx('min')}.</p>}
        {can(Perm.NcAnswer) && <div className="row"><button className="btn btn-light" onClick={() => f.setForm(callForm)}>{tx('Record a call')}</button></div>}
        {open.data && (open.data.length === 0 ? <p>{tx('No calls waiting.')}</p> : <Table label="Calls waiting" heads={['Room or bed', 'Type', 'Waiting', '']}>
          {open.data.map((c) => <tr key={c.id}><td>{c.location}</td><td>{c.kind === 'Emergency' ? <span className="pill red">{tx('Emergency')}</span> : tx(c.kind)}</td><td>{mins(c.raisedAt)} {tx('min')}</td>
            <td>{can(Perm.NcAnswer) && <button className="btn btn-small" onClick={() => answer(c.id)}>{tx('Answered')}</button>}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'locations' && <div className="stack">
        <div className="row"><label>{tx('Find')}<input value={find} onChange={(e) => setFind(e.target.value)} /></label>{can(Perm.NcManage) && <button className="btn btn-light" onClick={() => f.setForm(tagForm)}>{tx('Register a tag')}</button>}</div>
        {tags.data && (tags.data.length === 0 ? <p>{tx('No tags found.')}</p> : <Table label="Tags" heads={['Who or what', 'Kind', 'Tag', 'Last seen', 'When']}>
          {tags.data.map(({ tag: t, patient: name }) => <tr key={t.id}><td>{name ?? t.label}</td><td>{tx(t.kind)}</td><td>{t.code}</td><td>{t.zone ?? '–'}</td><td>{t.seenAt ? nzDateTime(t.seenAt) : '–'}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'wearables' && <div className="stack">
        <h2>{tx('Warning signs in the last 12 hours')}</h2>
        {alerts.data && (alerts.data.length === 0 ? <p>{tx('No warning signs.')}</p> : <Table label="Wearable warnings" heads={['When', 'Patient', 'Reading', 'Warning']}>
          {alerts.data.map(({ reading: r, patient: name }) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{name}</td><td>{tx(r.kind)} {r.value}</td><td>{warn(r.warning)}</td></tr>)}
        </Table>)}
        <div className="card"><PatientPicker value={patient} onChange={setPatient} /></div>
        {patient && can(Perm.NcAnswer) && <div className="row"><button className="btn btn-light" onClick={() => f.setForm(readingForm)}>{tx('Add a reading')}</button></div>}
        {readings.data && (readings.data.length === 0 ? <p>{tx('No readings for this patient.')}</p> : <Table label="Readings" heads={['When', 'Reading', 'Value', 'Device', 'Warning']}>
          {readings.data.map((r) => <tr key={r.id}><td>{nzDateTime(r.at)}</td><td>{tx(r.kind)}</td><td>{r.value}</td><td>{r.device ?? '–'}</td><td>{warn(r.warning)}</td></tr>)}
        </Table>)}
      </div>}
      {f.current === 'import' && <section className="card stack">
        <p>{tx('One event per line: call,Room,Kind · answer,Room · seen,TagCode,Zone · reading,MRN or NHI,Kind,Value. A time can follow (NZ time if no offset).')}</p>
        <label>{tx('Event file')}<input type="file" accept=".csv,.txt" onChange={(e) => upload(e.target.files?.[0])} /></label>
        {imported && <div className="notice" role="status">{imported}</div>}
      </section>}
      {f.modal}
    </div>
  );
}
