import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router';
import { addDays, api, formatDate, nzDateTime, Perm, todayIso } from '../api';
import type { PatientSummary } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { Errors, errs, nursingMeta, sq, useSite } from './Nursing';
import { tx } from '../i18n';

/** Allied health and specialist nurse registers (0.39.0, ADR 0055): referrals worklist, contacts with time and consumables, workload report, services. */
const DISC: Record<string, string> = { AlliedHealth: 'Allied health', SpecialistNurse: 'Specialist nurse' };
const PRIORITY_PILL: Record<string, string> = { Urgent: 'red', Soon: 'amber', Routine: '' };
const money = (n: number) => `$${Number(n).toFixed(2)}`;

export default function CareTeam() {
  const { can } = useSession();
  const [sub, setSub] = useState('worklist');
  const [services, setServices] = useState<any[]>([]);
  const [meta, setMeta] = useState<any | null>(null);
  const loadServices = useCallback(() => { api<any[]>('/api/nursing/care/services?all=true').then(setServices).catch(() => undefined); }, []);
  useEffect(() => { loadServices(); nursingMeta().then(setMeta).catch(() => undefined); }, [loadServices]);
  const subs: [string, string][] = [['worklist', 'Referrals'], ['contacts', 'Contacts'], ['workload', 'Workload']];
  if (can(Perm.NursingManage)) subs.push(['services', 'Services']);
  return (
    <div className="stack-lg">
      <p className="muted">{tx('Physiotherapy, occupational therapy, dietitians, social work and other allied health, and specialist nurses (stoma, wound, pain, diabetes, infection prevention…). Refer a patient, record each contact with the time spent, and see the workload for planning staff.')}</p>
      <div className="row" role="group" aria-label={tx('Allied health and specialist nurse views')}>{subs.map(([k, t]) => <button key={k} className={`btn btn-small ${sub === k ? '' : 'btn-light'}`} aria-pressed={sub === k} onClick={() => setSub(k)}>{t}</button>)}</div>
      {sub === 'worklist' && <Worklist services={services.filter((s) => s.isActive)} meta={meta} />}
      {sub === 'contacts' && <Contacts services={services} />}
      {sub === 'workload' && <Workload />}
      {sub === 'services' && <Services services={services} meta={meta} onSaved={loadServices} />}
    </div>
  );
}

function Worklist({ services, meta }: { services: any[]; meta: any }) {
  const { can } = useSession();
  const record = can(Perm.NursingCareTeam);
  const site = useSite();
  const [filter, setFilter] = useState({ serviceId: '', discipline: '', mine: false });
  const [rows, setRows] = useState<any[] | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const [refer, setRefer] = useState(false);
  const [contact, setContact] = useState<any | null>(null);
  const [close, setClose] = useState<any | null>(null);
  const load = useCallback(() => {
    setErrors([]);
    const q = `?mine=${filter.mine}${filter.serviceId ? `&serviceId=${filter.serviceId}` : ''}${filter.discipline ? `&discipline=${filter.discipline}` : ''}${sq(site)}`;
    api<any[]>(`/api/nursing/care/worklist${q}`).then(setRows).catch((e) => setErrors(errs(e)));
  }, [filter, site]);
  useEffect(load, [load]);
  const take = async (id: string) => { setErrors([]); try { await api(`/api/nursing/care/referrals/${id}/take`, { method: 'POST' }); load(); } catch (e) { setErrors(errs(e)); } };
  return (
    <section className="card stack">
      <div className="row-between">
        <h2>{tx('Open referrals')}</h2>
        <div className="row">
          {record && <button className="btn btn-primary" onClick={() => setRefer(true)}>{tx('Refer a patient')}</button>}
          {record && <button className="btn btn-light" onClick={() => setContact({ group: true })}>{tx('Record a group session')}</button>}
        </div>
      </div>
      <div className="row">
        <label className="inline">{tx('Service')}{' '}<select value={filter.serviceId} onChange={(e) => setFilter({ ...filter, serviceId: e.target.value })}><option value="">{tx('All')}</option>{services.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
        <label className="inline">{tx('Kind')}{' '}<select value={filter.discipline} onChange={(e) => setFilter({ ...filter, discipline: e.target.value })}><option value="">{tx('Both')}</option>{Object.entries(DISC).map(([k, v]) => <option key={k} value={k}>{v}</option>)}</select></label>
        <label className="check"><input type="checkbox" checked={filter.mine} onChange={(e) => setFilter({ ...filter, mine: e.target.checked })} />{' '}{tx('Only mine')}</label>
      </div>
      <Errors list={errors} />
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No open referrals.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Open referrals')}>
          <table>
            <thead><tr><th>{tx('Priority')}</th><th>{tx('Service')}</th><th>{tx('Patient')}</th><th>{tx('Reason')}</th><th>{tx('Referred')}</th><th>{tx('Waiting')}</th><th>{tx('Status')}</th><th>{tx('Last seen')}</th><th></th></tr></thead>
            <tbody>{rows.map((r) => (
              <tr key={r.id}>
                <td><span className={`pill ${PRIORITY_PILL[r.priority] ?? ''}`}>{r.priority}</span></td>
                <td>{r.service}</td>
                <td><Link to={`/patients/${r.patientId}`}>{r.patient}</Link> {r.mrn}</td>
                <td>{r.reason}</td>
                <td>{nzDateTime(r.referredAt)} ({r.referredBy})</td>
                <td>{r.waitingDays}{' '}{tx('day')}{r.waitingDays === 1 ? '' : 's'}</td>
                <td>{r.status === 'Seeing' ? tx('Being seen{0}', r.assignedTo ? ` by ${r.assignedTo}` : '') : tx('Waiting')}</td>
                <td>{r.lastSeen ? `${formatDate(r.lastSeen)} (${r.contacts})` : '—'}</td>
                <td className="row">{record && <>
                  {r.status === 'Waiting' && <button className="btn btn-light btn-small" onClick={() => take(r.id)}>{tx('Take referral')}</button>}
                  <button className="btn btn-small" onClick={() => setContact({ referral: r })}>{tx('Record contact')}</button>
                  <button className="btn btn-light btn-small" onClick={() => setClose(r)}>{tx('Close referral')}</button>
                </>}</td>
              </tr>))}
            </tbody>
          </table>
        </div>)}
      {refer && <ReferForm services={services} meta={meta} onClose={() => setRefer(false)} onSaved={() => { setRefer(false); load(); }} />}
      {contact && <ContactForm c={contact} services={services} meta={meta} onClose={() => setContact(null)} onSaved={() => { setContact(null); load(); }} />}
      {close && <CloseForm r={close} onClose={() => setClose(null)} onSaved={() => { setClose(null); load(); }} />}
    </section>
  );
}

function ReferForm({ services, meta, onClose, onSaved }: { services: any[]; meta: any; onClose: () => void; onSaved: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ serviceId: '', priority: 'Routine', reason: '' });
  const [errors, setErrors] = useState<string[]>([]);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    if (!patient || !f.serviceId) { setErrors(['Choose the patient and the service.']); return; }
    try { await api('/api/nursing/care/referrals', { method: 'POST', body: { serviceId: f.serviceId, patientId: patient.id, bookingId: null, priority: f.priority, reason: f.reason } }); onSaved(); }
    catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={tx('Refer a patient')} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <PatientPicker value={patient} onChange={setPatient} />
        <div className="form-grid">
          <label>{tx('Service')}<select value={f.serviceId} onChange={(e) => setF({ ...f, serviceId: e.target.value })}><option value="">{tx('Choose…')}</option>{services.map((s) => <option key={s.id} value={s.id}>{s.name} ({DISC[s.discipline] ?? s.discipline})</option>)}</select></label>
          <label>{tx('Priority')}<select value={f.priority} onChange={(e) => setF({ ...f, priority: e.target.value })}>{(meta?.carePriorities ?? ['Routine', 'Soon', 'Urgent']).map((p: string) => <option key={p}>{p}</option>)}</select></label>
        </div>
        <label>{tx('Reason for referral')}<textarea rows={3} value={f.reason} onChange={(e) => setF({ ...f, reason: e.target.value })} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Send referral')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

function ContactForm({ c, services, meta, onClose, onSaved }: { c: any; services: any[]; meta: any; onClose: () => void; onSaved: () => void }) {
  const site = useSite();
  const r = c.referral;
  const [f, setF] = useState({ serviceId: r?.serviceId ?? '', date: todayIso(), activity: c.group ? 'Group session' : '', minutes: '30', groupSize: c.group ? '4' : '1', completed: true, notDoneReason: '', consumables: '', cost: '', notes: '' });
  const [errors, setErrors] = useState<string[]>([]);
  const service = services.find((s) => s.id === f.serviceId);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    if (!f.serviceId) { setErrors(['Choose the service.']); return; }
    try {
      await api('/api/nursing/care/contacts', { method: 'POST', body: {
        serviceId: f.serviceId, referralId: r?.id ?? null, patientId: r?.patientId ?? null, bookingId: null, siteId: site || null, date: f.date, activity: f.activity,
        minutes: Number(f.minutes) || 0, groupSize: Number(f.groupSize) || 1, completed: f.completed, notDoneReason: f.completed ? null : f.notDoneReason,
        consumables: f.consumables || null, consumablesCost: f.cost ? Number(f.cost) : null, notes: f.notes || null } });
      onSaved();
    } catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={r ? `Record contact – ${r.patient} (${r.service})` : tx('Record a group session')} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <div className="form-grid">
          {!r && <label>{tx('Service')}<select value={f.serviceId} onChange={(e) => setF({ ...f, serviceId: e.target.value })}><option value="">{tx('Choose…')}</option>{services.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>}
          <label>{tx('Date')}<input type="date" value={f.date} max={todayIso()} onChange={(e) => setF({ ...f, date: e.target.value })} /></label>
          <label>{tx('Activity')}<select value={f.activity} onChange={(e) => setF({ ...f, activity: e.target.value })}><option value="">{tx('Choose…')}</option>{(service?.activityList ?? meta?.careActivities ?? []).map((a: string) => <option key={a}>{a}</option>)}</select></label>
          <label>{tx('Minutes')}<input type="number" min="0" max="600" value={f.minutes} onChange={(e) => setF({ ...f, minutes: e.target.value })} /></label>
          {!r && <label>{tx('Patients in the group')}<input type="number" min="2" max="50" value={f.groupSize} onChange={(e) => setF({ ...f, groupSize: e.target.value })} /></label>}
          <label>{tx('Consumables used')}<input value={f.consumables} onChange={(e) => setF({ ...f, consumables: e.target.value })} /></label>
          <label>{tx('Consumables cost ($)')}<input type="number" min="0" step="0.01" value={f.cost} onChange={(e) => setF({ ...f, cost: e.target.value })} /></label>
        </div>
        <label className="check"><input type="checkbox" checked={!f.completed} onChange={(e) => setF({ ...f, completed: !e.target.checked })} />{' '}{tx('Could not be done')}</label>
        {!f.completed && <label>{tx('Why not')}<select value={f.notDoneReason} onChange={(e) => setF({ ...f, notDoneReason: e.target.value })}><option value="">{tx('Choose…')}</option>{(meta?.notDoneReasons ?? []).map((x: string) => <option key={x}>{x}</option>)}</select></label>}
        <label>{tx('Notes')}<textarea rows={2} value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Save contact')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

function CloseForm({ r, onClose, onSaved }: { r: any; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState({ decline: false, outcome: '' });
  const [errors, setErrors] = useState<string[]>([]);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try { await api(`/api/nursing/care/referrals/${r.id}/close`, { method: 'POST', body: f }); onSaved(); } catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={tx('Close referral – {0} ({1})', r.patient, r.service)} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <label className="check"><input type="checkbox" checked={f.decline} onChange={(e) => setF({ ...f, decline: e.target.checked })} />{' '}{tx('Decline (not seen by the service)')}</label>
        <label>{f.decline ? tx('Why declined') : tx('Outcome')}<textarea rows={2} value={f.outcome} onChange={(e) => setF({ ...f, outcome: e.target.value })} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{f.decline ? tx('Decline referral') : tx('Close referral')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

function Contacts({ services }: { services: any[] }) {
  const [range, setRange] = useState({ from: addDays(todayIso(), -6), to: todayIso(), serviceId: '' });
  const [rows, setRows] = useState<any[] | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  useEffect(() => { setErrors([]); api<any[]>(`/api/nursing/care/contacts?from=${range.from}&to=${range.to}${range.serviceId ? `&serviceId=${range.serviceId}` : ''}`).then(setRows).catch((e) => setErrors(errs(e))); }, [range]);
  return (
    <section className="card stack">
      <div className="row-between">
        <h2>{tx('Contacts')}</h2>
        <div className="row">
          <label className="inline">{tx('Service')}{' '}<select value={range.serviceId} onChange={(e) => setRange({ ...range, serviceId: e.target.value })}><option value="">{tx('All')}</option>{services.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
          <label className="inline">{tx('From')}{' '}<input type="date" value={range.from} onChange={(e) => e.target.value && setRange({ ...range, from: e.target.value })} /></label>
          <label className="inline">{tx('To')}{' '}<input type="date" value={range.to} onChange={(e) => e.target.value && setRange({ ...range, to: e.target.value })} /></label>
        </div>
      </div>
      <Errors list={errors} />
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No contacts in this period.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Contacts')}>
          <table><thead><tr><th>{tx('Date')}</th><th>{tx('Service')}</th><th>{tx('Patient')}</th><th>{tx('Activity')}</th><th>{tx('Minutes')}</th><th>{tx('Done')}</th><th>{tx('Consumables')}</th><th>{tx('By')}</th></tr></thead>
            <tbody>{rows.map((c) => <tr key={c.id} className={c.completed ? '' : 'short'}><td>{formatDate(c.date)}</td><td>{c.service}</td><td>{c.patientId ? <Link to={`/patients/${c.patientId}`}>{c.patient}</Link> : c.patient}</td>
              <td>{c.activity}</td><td>{c.minutes}</td><td>{c.completed ? tx('Yes') : tx('No – {0}', c.notDoneReason)}</td><td>{c.consumables ?? ''}{c.consumablesCost != null ? ` (${money(c.consumablesCost)})` : ''}</td><td>{c.clinician}</td></tr>)}</tbody></table>
        </div>)}
    </section>
  );
}

function Workload() {
  const site = useSite();
  const [f, setF] = useState({ from: addDays(todayIso(), -27), to: todayIso(), discipline: '' });
  const [r, setR] = useState<any | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  useEffect(() => { setErrors([]); api<any>(`/api/nursing/care/workload?from=${f.from}&to=${f.to}${f.discipline ? `&discipline=${f.discipline}` : ''}${sq(site)}`).then(setR).catch((e) => setErrors(errs(e))); }, [f, site]);
  const table = (title: string, rows: any[]) => (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Workload by {0}', title.toLowerCase())}>
      <table><thead><tr><th>{title}</th><th>{tx('Patients')}</th><th>{tx('Contacts')}</th><th>{tx('Hours')}</th><th>{tx('Not done')}</th><th>{tx('Consumables')}</th></tr></thead>
        <tbody>{rows.length === 0 ? <tr><td colSpan={6} className="muted">{tx('None.')}</td></tr> : rows.map((x) => <tr key={x.name}><td>{x.name}</td><td>{x.patients}</td><td>{x.contacts}</td><td>{(x.minutes / 60).toFixed(1)}</td><td>{x.notCompleted}</td><td>{money(x.cost)}</td></tr>)}</tbody></table>
    </div>);
  return (
    <section className="card stack">
      <div className="row-between">
        <h2>{tx('Workload')}</h2>
        <div className="row">
          <label className="inline">{tx('Kind')}{' '}<select value={f.discipline} onChange={(e) => setF({ ...f, discipline: e.target.value })}><option value="">{tx('Both')}</option>{Object.entries(DISC).map(([k, v]) => <option key={k} value={k}>{v}</option>)}</select></label>
          <label className="inline">{tx('From')}{' '}<input type="date" value={f.from} onChange={(e) => e.target.value && setF({ ...f, from: e.target.value })} /></label>
          <label className="inline">{tx('To')}{' '}<input type="date" value={f.to} onChange={(e) => e.target.value && setF({ ...f, to: e.target.value })} /></label>
        </div>
      </div>
      <Errors list={errors} />
      {!r ? <p>{tx('Loading…')}</p> : <>
        <div className="tiles">
          <div className="tile"><span className="big">{r.newReferrals}</span>{tx('new referrals')}</div>
          <div className="tile"><span className="big">{r.closed}</span>{tx('closed')}</div>
          <div className={`tile${r.waitingNow > 0 ? ' warn' : ''}`}><span className="big">{r.waitingNow}</span>{tx('open now')}</div>
          <div className="tile"><span className="big">{r.averageDaysToFirstContact ?? '—'}</span>{tx('days to first contact (average)')}</div>
        </div>
        {table('Service', r.byService)}
        <div className="grid-2">{table('Clinician', r.byClinician)}{table('Activity', r.byActivity)}</div>
        {r.notDone.length > 0 && (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Why contacts could not be done')}>
            <table><thead><tr><th>{tx('Why not done')}</th><th>{tx('Times')}</th></tr></thead><tbody>{r.notDone.map((x: any) => <tr key={x.reason}><td>{x.reason}</td><td>{x.count}</td></tr>)}</tbody></table>
          </div>)}
      </>}
    </section>
  );
}

function Services({ services, meta, onSaved }: { services: any[]; meta: any; onSaved: () => void }) {
  const [edit, setEdit] = useState<any | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const sites: any[] = meta?.sites ?? [];
  const siteName = (id: string | null) => (id ? sites.find((x) => x.id === id)?.name ?? '?' : 'All campuses');
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try { await api('/api/nursing/care/services', { method: 'POST', body: { ...edit, activities: edit.activities || null, siteId: edit.siteId || null } }); setEdit(null); onSaved(); }
    catch (x) { setErrors(errs(x)); }
  };
  const open = (s?: any) => { setErrors([]); setEdit(s ? { id: s.id, name: s.name, discipline: s.discipline, activities: s.activities ?? '', siteId: s.siteId ?? '', isActive: s.isActive } : { id: null, name: '', discipline: 'AlliedHealth', activities: '', siteId: '', isActive: true }); };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Services')}</h2><button className="btn btn-primary" onClick={() => open()}>{tx('Add service')}</button></div>
      <p className="muted">{tx('Each allied health or specialist nurse service patients can be referred to. Leave activities blank to use the standard list (')}{(meta?.careActivities ?? []).join(', ')}).</p>
      {services.length === 0 ? <p className="muted">{tx('No services yet.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Services')}>
          <table><thead><tr><th>{tx('Service')}</th><th>{tx('Kind')}</th><th>{tx('Activities')}</th>{sites.length > 1 && <th>{tx('Campus')}</th>}<th>{tx('In use')}</th><th></th></tr></thead>
            <tbody>{services.map((s) => <tr key={s.id}><td>{s.name}</td><td>{DISC[s.discipline] ?? s.discipline}</td><td>{s.activityList.join(', ')}</td>{sites.length > 1 && <td>{siteName(s.siteId)}</td>}<td>{s.isActive ? tx('Yes') : tx('No')}</td>
              <td><button className="btn btn-light btn-small" onClick={() => open(s)}>{tx('Edit')}</button></td></tr>)}</tbody></table>
        </div>)}
      {edit && (
        <Modal title={edit.id ? `Edit – ${edit.name}` : tx('Add service')} onClose={() => setEdit(null)}>
          <form className="stack" onSubmit={save}>
            <div className="form-grid">
              <label>{tx('Name')}<input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></label>
              <label>{tx('Kind')}<select value={edit.discipline} onChange={(e) => setEdit({ ...edit, discipline: e.target.value })}>{Object.entries(DISC).map(([k, v]) => <option key={k} value={k}>{v}</option>)}</select></label>
              {sites.length > 1 && <label>{tx('Campus')}<select value={edit.siteId} onChange={(e) => setEdit({ ...edit, siteId: e.target.value })}><option value="">{tx('All campuses')}</option>{sites.map((x) => <option key={x.id} value={x.id}>{x.name}</option>)}</select></label>}
            </div>
            <label>{tx('Activities (comma separated)')}<input value={edit.activities} onChange={(e) => setEdit({ ...edit, activities: e.target.value })} /></label>
            <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} />{' '}{tx('In use')}</label>
            <Errors list={errors} />
            <div className="row"><button className="btn btn-primary">{tx('Save service')}</button><button type="button" className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div>
          </form>
        </Modal>)}
    </section>
  );
}
