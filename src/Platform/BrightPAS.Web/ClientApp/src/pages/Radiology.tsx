import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { addDays, api, errText, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { orgZone, tx, uiLocale } from '../i18n';

type ExamMeta = { id: string; code: string; name: string; modality: string; bodyPart: string | null; minutes: number; usesContrast: boolean };
type RoomMeta = { id: string; code: string; name: string; modality: string };
type Meta = { exams: ExamMeta[]; rooms: RoomMeta[]; modalities: string[]; priorities: string[]; sources: string[]; requireVetting: boolean };
type Order = { id: string; number: string; patientId: string; patient: string; nhi: string | null; age: number | null; sex: string; examId: string; exam: string; modality: string; usesContrast: boolean; priority: string; source: string; clinicalQuestion: string; referrer: string | null; status: string; requestedAt: string; requestedBy: string; protocol: string | null; rejectReason: string | null; roomId: string | null; room: string | null; bookedFor: string | null; minutes: number | null; performedAt: string | null; performedBy: string | null; dose: number | null; doseUnit: string | null; contrastGiven: boolean; pregnancy: string; needsPregnancyCheck: boolean; findings: string | null; conclusion: string | null; critical: boolean; criticalToldTo: string | null; criticalToldAt: string | null; reportedAt: string | null; reportedBy: string | null; addenda: string | null; imagingAccession: string | null; reportDueInMinutes: number | null; overdue: boolean };
type Stats = { ordered: number; performed: number; reported: number; rejected: number; cancelled: number; critical: number; medianWaitHours: number | null; medianReportMinutes: number | null; reportedLate: number; byModality: { key: string; value: number }[]; byPriority: { key: string; value: number }[] };
type Room = { id: string; code: string; name: string; modality: string; siteId: string | null; isActive: boolean };
type Exam = { id: string; code: string; name: string; modality: string; bodyPart: string | null; minutes: number; usesContrast: boolean; isActive: boolean };

const statusLabel: Record<string, string> = { Requested: 'To vet', Vetted: 'To book', Booked: 'Booked', Arrived: 'Arrived', Performed: 'To report', Reported: 'Reported', Rejected: 'Not accepted', Cancelled: 'Cancelled' };
const priorityLabel: Record<string, string> = { Routine: 'Routine', Urgent: 'Urgent', Stat: 'Immediate' };
const sourceLabel: Record<string, string> = { Inpatient: 'Inpatient', Outpatient: 'Outpatient', Emergency: 'Emergency department', Theatre: 'Theatre', External: 'Outside referrer' };
const modalityLabel: Record<string, string> = { DX: 'X-ray', CR: 'X-ray (CR)', CT: 'CT', MG: 'Mammography', RF: 'Fluoroscopy', XA: 'Angiography', NM: 'Nuclear medicine', PT: 'PET', US: 'Ultrasound', MR: 'MRI', OT: 'Other' };
const when = (iso: string) => new Date(iso).toLocaleString(uiLocale(), { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit', hour12: false, timeZone: orgZone() });
const views: [string, string][] = [['open', 'All open'], ['new', 'To vet'], ['tobook', 'To book'], ['day', 'Day list'], ['toreport', 'To report']];

/** Radiology (RIS) (0.58.0, ADR 0075): orders, vetting, booking, examinations, reports, figures, rooms, examinations and settings. */
export default function Radiology() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['orders', 'Orders'], ['figures', 'Figures']];
  if (can(Perm.RisManage)) tabs.push(['setup', 'Rooms and examinations'], ['settings', 'Settings']);
  const tab = params.get('tab') ?? 'orders';
  const current = tabs.some(([k]) => k === tab) ? tab : 'orders';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/radiology/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Radiology')}</h1><p className="muted">{tx('Imaging orders, vetting, bookings, examinations and reports.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'orders' && <Orders meta={meta} />}
      {current === 'figures' && <Figures />}
      {current === 'setup' && <Setup onSaved={loadMeta} />}
      {current === 'settings' && <Settings onSaved={loadMeta} />}
    </div>
  );
}

type Act = { kind: 'vet' | 'book' | 'perform' | 'report' | 'view' | 'addendum' | 'cancel'; order: Order };

function Orders({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canOrder = can(Perm.RisRequest) || can(Perm.RisBook) || can(Perm.RisManage);
  const canBook = can(Perm.RisBook) || can(Perm.RisManage);
  const canPerform = can(Perm.RisPerform);
  const canReport = can(Perm.RisReport);
  const [view, setView] = useState('open');
  const [date, setDate] = useState(todayIso());
  const [rows, setRows] = useState<Order[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [ordering, setOrdering] = useState(false);
  const [act, setAct] = useState<Act | null>(null);
  const load = useCallback(() => { setError(null); api<Order[]>(`/api/radiology/orders?view=${view}${view === 'day' ? `&date=${date}` : ''}`).then(setRows).catch((e) => setError(errText(e))); }, [view, date]);
  useEffect(load, [load]);
  const arrive = async (o: Order) => {
    setError(null);
    try { await api(`/api/radiology/orders/${o.id}/arrive`, { body: {} }); load(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <div className="row-between">
        <div className="row">{views.map(([k, t]) => <button key={k} className={`btn btn-small ${view === k ? '' : 'btn-light'}`} aria-pressed={view === k} onClick={() => setView(k)}>{tx(t)}</button>)}</div>
        {canOrder && meta.exams.length > 0 && <button className="btn" onClick={() => setOrdering(true)}>{tx('Order imaging')}</button>}
      </div>
      {view === 'day' && <div className="row">
        <label>{tx('Date')}<input type="date" value={date} onChange={(e) => setDate(e.target.value)} /></label>
        <button className="btn btn-light btn-small" onClick={() => setDate(addDays(date, -1))}>{tx('Previous day')}</button>
        <button className="btn btn-light btn-small" onClick={() => setDate(addDays(date, 1))}>{tx('Next day')}</button>
      </div>}
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No orders here.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Radiology orders')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Examination')}</th><th>{tx('Priority')}</th><th>{tx('Status')}</th><th>{tx('Booked')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((o) => (
              <tr key={o.id} className={o.overdue || o.critical ? 'row-warn' : ''}>
                <td><strong>{o.patient}</strong><div className="small muted">{o.number} · {o.nhi ?? tx('no NHI')}{o.age !== null ? ` · ${o.age}` : ''}</div></td>
                <td>{o.exam}<div className="small muted">{tx(modalityLabel[o.modality] ?? o.modality)} · {o.clinicalQuestion}</div>{o.protocol && <div className="small muted">{tx('Protocol')}: {o.protocol}</div>}</td>
                <td>{o.priority !== 'Routine' ? <span className="badge warn">{tx(priorityLabel[o.priority] ?? o.priority)}</span> : tx('Routine')}<div className="small muted">{tx(sourceLabel[o.source] ?? o.source)}</div></td>
                <td>{tx(statusLabel[o.status] ?? o.status)}{o.critical && <div><span className="badge warn">{tx('Critical')}</span></div>}{o.reportDueInMinutes !== null && <div className="small">{o.overdue ? tx('Report overdue') : `${tx('Report due in')} ${Math.round(o.reportDueInMinutes / 60)} ${tx('h')}`}</div>}</td>
                <td>{o.bookedFor ? <>{when(o.bookedFor)}<div className="small muted">{o.room}</div></> : '—'}</td>
                <td className="actions">
                  {canReport && o.status === 'Requested' && <button className="btn btn-link" onClick={() => setAct({ kind: 'vet', order: o })}>{tx('Vet')}</button>}
                  {canBook && (o.status === 'Vetted' || o.status === 'Booked' || (o.status === 'Requested' && !meta.requireVetting)) && <button className="btn btn-link" onClick={() => setAct({ kind: 'book', order: o })}>{o.status === 'Booked' ? tx('Rebook') : tx('Book')}</button>}
                  {(canBook || canPerform) && o.status === 'Booked' && <button className="btn btn-link" onClick={() => arrive(o)}>{tx('Arrived')}</button>}
                  {canPerform && (o.status === 'Booked' || o.status === 'Arrived') && <button className="btn btn-link" onClick={() => setAct({ kind: 'perform', order: o })}>{tx('Examination done')}</button>}
                  {canReport && o.status === 'Performed' && <button className="btn btn-link" onClick={() => setAct({ kind: 'report', order: o })}>{tx('Write report')}</button>}
                  {o.status === 'Reported' && <button className="btn btn-link" onClick={() => setAct({ kind: 'view', order: o })}>{tx('View report')}</button>}
                  {canReport && o.status === 'Reported' && <button className="btn btn-link" onClick={() => setAct({ kind: 'addendum', order: o })}>{tx('Addendum')}</button>}
                  {(canOrder || canBook) && ['Requested', 'Vetted', 'Booked', 'Arrived'].includes(o.status) && <button className="btn btn-link" onClick={() => setAct({ kind: 'cancel', order: o })}>{tx('Cancel order')}</button>}
                </td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      ))}
      {ordering && <NewOrder meta={meta} onClose={() => setOrdering(false)} onDone={() => { setOrdering(false); load(); }} />}
      {act && <Action meta={meta} act={act} onClose={() => setAct(null)} onDone={() => { setAct(null); load(); }} />}
    </section>
  );
}

function NewOrder({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [exam, setExam] = useState(meta.exams[0]?.id ?? '');
  const [priority, setPriority] = useState('Routine');
  const [source, setSource] = useState('Inpatient');
  const [question, setQuestion] = useState('');
  const [referrer, setReferrer] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    try { await api('/api/radiology/orders', { body: { patientId: patient.id, examId: exam, priority, source, clinicalQuestion: question, referrer } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Order imaging')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('Examination')}<select value={exam} onChange={(e) => setExam(e.target.value)}>{meta.exams.map((x) => <option key={x.id} value={x.id}>{x.name} ({x.modality})</option>)}</select></label>
      <label>{tx('Priority')}<select value={priority} onChange={(e) => setPriority(e.target.value)}>{meta.priorities.map((p) => <option key={p} value={p}>{tx(priorityLabel[p] ?? p)}</option>)}</select></label>
      <label>{tx('Comes from')}<select value={source} onChange={(e) => setSource(e.target.value)}>{meta.sources.map((s) => <option key={s} value={s}>{tx(sourceLabel[s] ?? s)}</option>)}</select></label>
      <label>{tx('Clinical question')}<textarea value={question} onChange={(e) => setQuestion(e.target.value)} maxLength={1000} placeholder={tx('What should the imaging answer?')} /></label>
      <label>{tx('Referrer')}<input value={referrer} onChange={(e) => setReferrer(e.target.value)} maxLength={150} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Send order')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Action({ meta, act, onClose, onDone }: { meta: Meta; act: Act; onClose: () => void; onDone: () => void }) {
  const o = act.order;
  const rooms = meta.rooms.filter((r) => r.modality === o.modality);
  const [approve, setApprove] = useState(true);
  const [text, setText] = useState('');
  const [room, setRoom] = useState(o.roomId ?? rooms[0]?.id ?? '');
  const [date, setDate] = useState(todayIso());
  const [time, setTime] = useState('14:00');
  const [dose, setDose] = useState('');
  const [unit, setUnit] = useState(o.modality === 'CT' ? 'mGy·cm' : o.modality === 'NM' || o.modality === 'PT' ? 'MBq' : 'Gy·cm²');
  const [contrast, setContrast] = useState(false);
  const [pregnancy, setPregnancy] = useState('NotNeeded');
  const [findings, setFindings] = useState('');
  const [conclusion, setConclusion] = useState('');
  const [critical, setCritical] = useState(false);
  const [told, setTold] = useState('');
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const ionising = !['US', 'MR', 'OT'].includes(o.modality);
  const save = async () => {
    setError(null);
    try {
      const base = `/api/radiology/orders/${o.id}`;
      if (act.kind === 'vet') await api(`${base}/vet`, { body: { approve, text } });
      if (act.kind === 'book') {
        const r = await api<{ imagingAccession: string | null }>(`${base}/book`, { body: { roomId: room, date, time } });
        if (r.imagingAccession) { setMsg(`${tx('Booked. Imaging worklist accession')}: ${r.imagingAccession}`); return; }
      }
      if (act.kind === 'perform') await api(`${base}/perform`, { body: { dose: dose === '' ? null : Number(dose), doseUnit: dose === '' ? null : unit, contrastGiven: contrast, pregnancy, note: text } });
      if (act.kind === 'report') await api(`${base}/report`, { body: { findings, conclusion, critical, criticalToldTo: told } });
      if (act.kind === 'addendum') await api(`${base}/addendum`, { body: { text } });
      if (act.kind === 'cancel') await api(`${base}/cancel`, { body: { text } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  const titles: Record<string, string> = { vet: 'Vet', book: 'Book', perform: 'Examination done', report: 'Write report', view: 'Report', addendum: 'Addendum', cancel: 'Cancel order' };
  return (
    <Modal title={`${tx(titles[act.kind])} – ${o.patient}`} onClose={onClose}>
      <p><strong>{o.exam}</strong> · {o.number}<br /><span className="small muted">{o.clinicalQuestion}</span></p>
      {act.kind === 'vet' && <>
        <label className="check"><input type="radio" name="vet" checked={approve} onChange={() => setApprove(true)} /> {tx('Accept')}</label>
        <label className="check"><input type="radio" name="vet" checked={!approve} onChange={() => setApprove(false)} /> {tx('Do not accept')}</label>
        <label>{approve ? tx('Protocol (optional)') : tx('Reason')}<input value={text} onChange={(e) => setText(e.target.value)} maxLength={500} /></label>
      </>}
      {act.kind === 'book' && <>
        {rooms.length === 0 ? <p className="muted">{tx('No open room does this type of imaging.')}</p> :
          <label>{tx('Room')}<select value={room} onChange={(e) => setRoom(e.target.value)}>{rooms.map((r) => <option key={r.id} value={r.id}>{r.name}</option>)}</select></label>}
        <div className="row">
          <label>{tx('Date')}<input type="date" value={date} onChange={(e) => setDate(e.target.value)} /></label>
          <label>{tx('Time')}<input type="time" value={time} onChange={(e) => setTime(e.target.value)} /></label>
        </div>
      </>}
      {act.kind === 'perform' && <>
        {o.needsPregnancyCheck && <label>{tx('Pregnancy check')}<select value={pregnancy} onChange={(e) => setPregnancy(e.target.value)}>
          <option value="NotNeeded">{tx('Choose…')}</option><option value="NotPregnant">{tx('Not pregnant (confirmed)')}</option><option value="PregnantAgreed">{tx('Pregnant or possibly – radiologist agreed')}</option>
        </select></label>}
        {ionising && <div className="row">
          <label>{tx('Dose')}<input type="number" min={0} step="0.01" value={dose} onChange={(e) => setDose(e.target.value)} /></label>
          <label>{tx('Unit')}<input value={unit} onChange={(e) => setUnit(e.target.value)} maxLength={20} /></label>
        </div>}
        <label className="check"><input type="checkbox" checked={contrast} onChange={(e) => setContrast(e.target.checked)} /> {tx('Contrast given')}</label>
        <label>{tx('Note')}<input value={text} onChange={(e) => setText(e.target.value)} maxLength={500} /></label>
      </>}
      {act.kind === 'report' && <>
        <label>{tx('Findings')}<textarea value={findings} onChange={(e) => setFindings(e.target.value)} maxLength={8000} /></label>
        <label>{tx('Conclusion')}<textarea value={conclusion} onChange={(e) => setConclusion(e.target.value)} maxLength={2000} /></label>
        <label className="check"><input type="checkbox" checked={critical} onChange={(e) => setCritical(e.target.checked)} /> {tx('Critical result – needs action now')}</label>
        {critical && <label>{tx('Told to (name and role)')}<input value={told} onChange={(e) => setTold(e.target.value)} maxLength={150} /></label>}
      </>}
      {act.kind === 'view' && <div className="stack">
        <p><strong>{tx('Findings')}</strong><br />{o.findings}</p>
        <p><strong>{tx('Conclusion')}</strong><br />{o.conclusion}</p>
        {o.critical && <p className="small"><span className="badge warn">{tx('Critical')}</span> {tx('Told to')} {o.criticalToldTo}{o.criticalToldAt ? ` – ${when(o.criticalToldAt)}` : ''}</p>}
        {o.addenda && <p className="small pre-wrap"><strong>{tx('Addenda')}</strong><br />{o.addenda}</p>}
        <p className="small muted">{tx('Reported by')} {o.reportedBy}{o.reportedAt ? ` – ${when(o.reportedAt)}` : ''}{o.performedBy ? ` · ${tx('Examination by')} ${o.performedBy}` : ''}{o.dose !== null ? ` · ${tx('Dose')} ${o.dose} ${o.doseUnit ?? ''}` : ''}</p>
      </div>}
      {(act.kind === 'addendum' || act.kind === 'cancel') && <label>{act.kind === 'addendum' ? tx('Addendum') : tx('Reason')}<textarea value={text} onChange={(e) => setText(e.target.value)} maxLength={act.kind === 'addendum' ? 2000 : 300} /></label>}
      {error && <div className="error" role="alert">{error}</div>}
      {msg ? <><p className="ok">{msg}</p><div className="row"><button className="btn" onClick={onDone}>{tx('Close')}</button></div></> :
        act.kind === 'view' ? <div className="row"><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div> :
          <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>}
    </Modal>
  );
}

function Figures() {
  const [from, setFrom] = useState(addDays(todayIso(), -29));
  const [to, setTo] = useState(todayIso());
  const [stats, setStats] = useState<Stats | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setError(null); api<Stats>(`/api/radiology/stats?from=${from}&to=${to}`).then(setStats).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <h2>{tx('Figures')}</h2>
      <div className="row">
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {stats && <>
        <p>{stats.ordered}{' '}{tx('ordered')} · {stats.performed}{' '}{tx('done')} · {stats.reported}{' '}{tx('reported')} · {stats.rejected}{' '}{tx('not accepted')} · {stats.cancelled}{' '}{tx('cancelled')} · {stats.critical}{' '}{tx('critical results')}</p>
        <p>{stats.medianWaitHours !== null ? `${tx('Median wait from order to examination')} ${stats.medianWaitHours} ${tx('h')} · ` : ''}{stats.medianReportMinutes !== null ? `${tx('median time to report')} ${stats.medianReportMinutes} ${tx('min')} · ` : ''}{stats.reportedLate}{' '}{tx('reports over the target')}</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Orders by type of imaging')}>
          <table className="results">
            <thead><tr><th>{tx('Type of imaging')}</th><th>{tx('Orders')}</th></tr></thead>
            <tbody>{stats.byModality.map((m) => <tr key={m.key}><td>{tx(modalityLabel[m.key] ?? m.key)}</td><td>{m.value}</td></tr>)}</tbody>
          </table>
        </div>
      </>}
    </section>
  );
}

function Setup({ onSaved }: { onSaved: () => void }) {
  const [rooms, setRooms] = useState<Room[] | null>(null);
  const [exams, setExams] = useState<Exam[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [editRoom, setEditRoom] = useState<Partial<Room> | null>(null);
  const [editExam, setEditExam] = useState<Partial<Exam> | null>(null);
  const load = useCallback(() => {
    api<Room[]>('/api/radiology/rooms').then(setRooms).catch((e) => setError(errText(e)));
    api<Exam[]>('/api/radiology/exams').then(setExams).catch((e) => setError(errText(e)));
  }, []);
  useEffect(load, [load]);
  const done = () => { setEditRoom(null); setEditExam(null); load(); onSaved(); };
  return (
    <div className="stack-lg">
      {error && <div className="error" role="alert">{error}</div>}
      <section className="card stack">
        <div className="row-between"><h2>{tx('Imaging rooms')}</h2><button className="btn" onClick={() => setEditRoom({ modality: 'DX', isActive: true })}>{tx('Add room')}</button></div>
        {rooms && (rooms.length === 0 ? <p className="muted">{tx('No rooms yet.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Imaging rooms')}>
            <table className="results">
              <thead><tr><th>{tx('Room')}</th><th>{tx('Type of imaging')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{rooms.map((r) => <tr key={r.id}><td><strong>{r.code}</strong> {r.name}{!r.isActive && <span className="badge off">{tx('Closed')}</span>}</td><td>{tx(modalityLabel[r.modality] ?? r.modality)}</td><td className="actions"><button className="btn btn-link" onClick={() => setEditRoom(r)}>{tx('Edit room')}</button></td></tr>)}</tbody>
            </table>
          </div>
        ))}
      </section>
      <section className="card stack">
        <div className="row-between"><h2>{tx('Examinations')}</h2><button className="btn" onClick={() => setEditExam({ modality: 'DX', minutes: 15, usesContrast: false, isActive: true })}>{tx('Add examination')}</button></div>
        {exams && (exams.length === 0 ? <p className="muted">{tx('No examinations yet.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Examinations')}>
            <table className="results">
              <thead><tr><th>{tx('Examination')}</th><th>{tx('Type of imaging')}</th><th>{tx('Room time')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{exams.map((x) => <tr key={x.id}><td><strong>{x.code}</strong> {x.name}{x.usesContrast && <span className="badge">{tx('Contrast')}</span>}{!x.isActive && <span className="badge off">{tx('Not in use')}</span>}</td><td>{tx(modalityLabel[x.modality] ?? x.modality)}{x.bodyPart ? ` · ${x.bodyPart}` : ''}</td><td>{x.minutes} {tx('min')}</td><td className="actions"><button className="btn btn-link" onClick={() => setEditExam(x)}>{tx('Edit examination')}</button></td></tr>)}</tbody>
            </table>
          </div>
        ))}
      </section>
      {editRoom && <RoomForm room={editRoom} onClose={() => setEditRoom(null)} onDone={done} />}
      {editExam && <ExamForm exam={editExam} onClose={() => setEditExam(null)} onDone={done} />}
    </div>
  );
}

function RoomForm({ room, onClose, onDone }: { room: Partial<Room>; onClose: () => void; onDone: () => void }) {
  const [r, setR] = useState(room);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/radiology/rooms', { body: { id: r.id ?? null, code: r.code ?? '', name: r.name ?? '', modality: r.modality ?? 'DX', siteId: r.siteId ?? null, isActive: r.isActive ?? true } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={r.id ? tx('Edit room') : tx('Add room')} onClose={onClose}>
      <label>{tx('Code')}<input value={r.code ?? ''} onChange={(e) => setR((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
      <label>{tx('Name')}<input value={r.name ?? ''} onChange={(e) => setR((x) => ({ ...x, name: e.target.value }))} maxLength={100} /></label>
      <label>{tx('Type of imaging')}<select value={r.modality ?? 'DX'} onChange={(e) => setR((x) => ({ ...x, modality: e.target.value }))}>{Object.keys(modalityLabel).map((m) => <option key={m} value={m}>{tx(modalityLabel[m])} ({m})</option>)}</select></label>
      <label className="check"><input type="checkbox" checked={r.isActive ?? true} onChange={(e) => setR((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('Open')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save room')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function ExamForm({ exam, onClose, onDone }: { exam: Partial<Exam>; onClose: () => void; onDone: () => void }) {
  const [x, setX] = useState(exam);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/radiology/exams', { body: { id: x.id ?? null, code: x.code ?? '', name: x.name ?? '', modality: x.modality ?? 'DX', bodyPart: x.bodyPart ?? null, minutes: Number(x.minutes ?? 15), usesContrast: x.usesContrast ?? false, isActive: x.isActive ?? true } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={x.id ? tx('Edit examination') : tx('Add examination')} onClose={onClose}>
      <label>{tx('Code')}<input value={x.code ?? ''} onChange={(e) => setX((v) => ({ ...v, code: e.target.value }))} maxLength={20} /></label>
      <label>{tx('Name')}<input value={x.name ?? ''} onChange={(e) => setX((v) => ({ ...v, name: e.target.value }))} maxLength={150} /></label>
      <div className="row">
        <label>{tx('Type of imaging')}<select value={x.modality ?? 'DX'} onChange={(e) => setX((v) => ({ ...v, modality: e.target.value }))}>{Object.keys(modalityLabel).map((m) => <option key={m} value={m}>{tx(modalityLabel[m])} ({m})</option>)}</select></label>
        <label>{tx('Body part')}<input value={x.bodyPart ?? ''} onChange={(e) => setX((v) => ({ ...v, bodyPart: e.target.value }))} maxLength={64} /></label>
        <label>{tx('Room time (minutes)')}<input type="number" min={5} max={480} value={x.minutes ?? 15} onChange={(e) => setX((v) => ({ ...v, minutes: Number(e.target.value) }))} /></label>
      </div>
      <label className="check"><input type="checkbox" checked={x.usesContrast ?? false} onChange={(e) => setX((v) => ({ ...v, usesContrast: e.target.checked }))} /> {tx('Uses contrast')}</label>
      <label className="check"><input type="checkbox" checked={x.isActive ?? true} onChange={(e) => setX((v) => ({ ...v, isActive: e.target.checked }))} /> {tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save examination')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Settings({ onSaved }: { onSaved: () => void }) {
  const [vetting, setVetting] = useState(true);
  const [pregnancy, setPregnancy] = useState(true);
  const [routine, setRoutine] = useState('48');
  const [urgent, setUrgent] = useState('4');
  const [stat, setStat] = useState('1');
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    api<{ requireVetting: boolean; requirePregnancyCheck: boolean; routineReportHours: number; urgentReportHours: number; statReportHours: number }>('/api/radiology/settings')
      .then((s) => { setVetting(s.requireVetting); setPregnancy(s.requirePregnancyCheck); setRoutine(String(s.routineReportHours)); setUrgent(String(s.urgentReportHours)); setStat(String(s.statReportHours)); })
      .catch((e) => setError(errText(e)));
  }, []);
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/radiology/settings', { method: 'PUT', body: { requireVetting: vetting, requirePregnancyCheck: pregnancy, routineReportHours: Number(routine), urgentReportHours: Number(urgent), statReportHours: Number(stat) } }); setMsg(tx('Saved.')); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Settings')}</h2>
      <label className="check"><input type="checkbox" checked={vetting} onChange={(e) => setVetting(e.target.checked)} /> {tx('A radiologist vets each order before it is booked')}</label>
      <label className="check"><input type="checkbox" checked={pregnancy} onChange={(e) => setPregnancy(e.target.checked)} /> {tx('Ask for a pregnancy check before X-ray, CT and other ionising examinations (birth sex female, aged 12–55)')}</label>
      <div className="row">
        <label>{tx('Report routine within (hours)')}<input type="number" min={1} max={720} value={routine} onChange={(e) => setRoutine(e.target.value)} /></label>
        <label>{tx('Urgent (hours)')}<input type="number" min={1} max={168} value={urgent} onChange={(e) => setUrgent(e.target.value)} /></label>
        <label>{tx('Immediate (hours)')}<input type="number" min={1} max={24} value={stat} onChange={(e) => setStat(e.target.value)} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok">{msg}</p>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save radiology settings')}</button></div>
    </section>
  );
}
