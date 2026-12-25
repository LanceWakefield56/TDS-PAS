import { useCallback, useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { api, errText, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { orgZone, tx, uiLocale } from '../i18n';

type Condition = { id: string; code: string; name: string; urgency: string; precaution: string; isActive: boolean };
type Vaccine = { id: string; code: string; name: string; protects: string; doses: number; isActive: boolean };
type Settings = { authority: string | null; authorityPhone: string | null; authorityEmail: string | null; register: string; isolationAlerts: boolean; autoFromLabs: boolean; electronicFormat: string; labsScannedAt?: string | null };
type Meta = { settings: Settings; formats: string[]; conditions: Condition[]; vaccines: Vaccine[]; certainties: string[]; sentWays: string[]; organisms: string[]; sites: string[]; contactTracing: boolean };
type Brief = { id: string; mrn: string; name: string; nhi: string | null; dateOfBirth: string; isTest: boolean };
type Notification = { id: string; number: string; patient: Brief | null; conditionCode: string; condition: string; urgency: string; certainty: string; onsetDate: string | null; diagnosedAt: string; dueBy: string; overdue: boolean; status: string; notes: string | null; sentAt: string | null; sentHow: string | null; authorityReference: string | null; withdrawnReason: string | null; source: string };
type Infection = { id: string; patient: Brief | null; organism: string; kind: string; hospitalAcquired: boolean; site: string | null; ward: string | null; detectedAt: string; precaution: string; isolated: boolean; isolationFrom: string | null; clearedAt: string | null; clearedReason: string | null; outbreakId: string | null; outbreak: string | null; contacts: number };
type Outbreak = { id: string; name: string; organism: string; wards: string | null; actions: string | null; declaredAt: string; declaredBy: string; closedAt: string | null; cases: number; isolated: number };
type Contact = { id: string; infectionId: string; patient: Brief | null; where: string; from: string; to: string; status: string };
type Stats = { isolated: number; activeCases: number; hospitalAcquired30Days: number; openOutbreaks: number; contactsToScreen: number; byOrganism: { organism: string; cases: number; hospitalAcquired: number }[] };
type Imm = { id: string; patient: Brief | null; vaccineCode: string; vaccine: string; dose: number; doses: number; givenOn: string; batch: string | null; site: string | null; givenHere: boolean; givenBy: string | null; register: string; registerReference: string | null; registerMessage: string | null };

const when = (iso: string | null) => (iso ? new Date(iso).toLocaleString(uiLocale(), { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', timeZone: orgZone() }) : '–');
const day = (d: string | null) => (d ? d.split('-').reverse().join('/') : '–');
const urgencyLabel: Record<string, string> = { Immediate: 'Immediately (phone)', Within24Hours: 'Within 24 hours', Within7Days: 'Within 7 days' };
const registerLabel: Record<string, string> = { NotSent: 'To send', Sent: 'Sent', Accepted: 'Accepted', Rejected: 'Rejected', NotForRegister: 'Not for the register' };
const contactLabel: Record<string, string> = { ToScreen: 'To screen', Screened: 'Screened – waiting', Negative: 'Negative', Positive: 'Positive', NotNeeded: 'Not needed' };
const Who = ({ p }: { p: Brief | null }) => (p ? <><Link to={`/patients/${p.id}`}>{p.name}</Link> <span className="small muted">{p.mrn}</span>{p.isTest && <span className="badge test">{tx('test')}</span>}</> : <>–</>);

/** Public health, infection control and immunisation (0.64.0, ADR 0081). */
export default function PublicHealth() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['notifications', 'Notifiable diseases'], ['infections', 'Infection control'], ['outbreaks', 'Outbreaks'], ['immunisations', 'Immunisations']];
  if (can(Perm.PhManage)) tabs.push(['setup', 'Set-up']);
  const tab = params.get('tab') ?? 'notifications';
  const current = tabs.some(([k]) => k === tab) ? tab : 'notifications';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/publichealth/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Public health and infection control')}</h1><p className="muted">{tx('Notifiable diseases, infections and isolation, outbreaks and immunisations.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'notifications' && <Notifications meta={meta} />}
      {meta && current === 'infections' && <Infections meta={meta} />}
      {meta && current === 'outbreaks' && <Outbreaks />}
      {meta && current === 'immunisations' && <Immunisations meta={meta} />}
      {meta && current === 'setup' && <Setup meta={meta} onSaved={loadMeta} />}
    </div>
  );
}

function Notifications({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canNotify = can(Perm.PhNotify) || can(Perm.PhManage);
  const [view, setView] = useState('open');
  const [rows, setRows] = useState<Notification[] | null>(null);
  const [adding, setAdding] = useState(false);
  const [acting, setActing] = useState<{ n: Notification; what: 'sent' | 'acknowledge' | 'withdraw' } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [info, setInfo] = useState<string | null>(null);
  const load = useCallback(() => { api<Notification[]>(`/api/publichealth/notifications?view=${view}`).then(setRows).catch((e) => setError(errText(e))); }, [view]);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Notifiable diseases')}</h2>
        <div className="row">
          <label>{tx('Show')}<select aria-label={tx('Show')} value={view} onChange={(e) => setView(e.target.value)}><option value="open">{tx('Not yet acknowledged')}</option><option value="overdue">{tx('Overdue')}</option><option value="all">{tx('All')}</option></select></label>
          {canNotify && <button className="btn" onClick={() => setAdding(true)}>{tx('Notify a disease')}</button>}
          {canNotify && <ExportButton label={tx('Make notification file')} path="/api/publichealth/notifications/file" body={{}} />}
          {canNotify && <button className="btn btn-light" onClick={async () => { setError(null); setInfo(null); try { const r = await api<{ added: number }>('/api/publichealth/notifications/from-labs', { method: 'POST', body: { days: 7 } }); setInfo(tx('{0} drafted from lab results.', String(r.added))); load(); } catch (e) { setError(errText(e)); } }}>{tx('Check lab results')}</button>}
          {canNotify && <ExportButton label={tx('Send electronically')} path="/api/publichealth/notifications/electronic" body={{ format: meta.settings.electronicFormat }} />}
        </div>
      </div>
      {meta.settings.authority && <p className="small muted">{tx('Notify to')}: {meta.settings.authority}{meta.settings.authorityPhone ? ` · ${meta.settings.authorityPhone}` : ''}{meta.settings.authorityEmail ? ` · ${meta.settings.authorityEmail}` : ''}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      {info && <p className="ok">{info}</p>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No notifications.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Notifications')}>
          <table className="results">
            <thead><tr><th>{tx('Number')}</th><th>{tx('Patient')}</th><th>{tx('Condition')}</th><th>{tx('Due')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((n) => <tr key={n.id}>
              <td>{n.number}</td><td><Who p={n.patient} /></td>
              <td>{n.condition} <span className="small muted">({tx(n.certainty)})</span>{n.source === 'Lab' && <span className="badge">{tx('from lab')}</span>}</td>
              <td>{when(n.dueBy)} <span className="small muted">{tx(urgencyLabel[n.urgency] ?? n.urgency)}</span>{n.overdue && <span className="badge warn">{tx('overdue')}</span>}</td>
              <td>{tx(n.status)}{n.sentHow ? ` (${tx(n.sentHow)})` : ''}{n.authorityReference ? <span className="small muted"> {n.authorityReference}</span> : null}{n.withdrawnReason ? <span className="small muted"> {n.withdrawnReason}</span> : null}</td>
              <td className="actions">{canNotify && <>
                {n.status === 'Draft' && <button className="btn btn-link" onClick={() => setActing({ n, what: 'sent' })}>{tx('Record as notified')}</button>}
                {n.status === 'Sent' && <button className="btn btn-link" onClick={() => setActing({ n, what: 'acknowledge' })}>{tx('Acknowledged')}</button>}
                {n.status !== 'Withdrawn' && <button className="btn btn-link" onClick={() => setActing({ n, what: 'withdraw' })}>{tx('Withdraw notification')}</button>}
              </>}</td>
            </tr>)}</tbody>
          </table>
        </div>))}
      {adding && <NotifyForm meta={meta} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {acting && <NotificationAction meta={meta} n={acting.n} what={acting.what} onClose={() => setActing(null)} onDone={() => { setActing(null); load(); }} />}
    </section>
  );
}

function NotifyForm({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [conditionId, setConditionId] = useState('');
  const [certainty, setCertainty] = useState('');
  const [onset, setOnset] = useState('');
  const [notes, setNotes] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/publichealth/notifications', { body: { patientId: patient?.id ?? '00000000-0000-0000-0000-000000000000', conditionId: conditionId || '00000000-0000-0000-0000-000000000000', certainty, onsetDate: onset || null, notes } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  const c = meta.conditions.find((x) => x.id === conditionId);
  return (
    <Modal title={tx('Notify a disease')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('Condition')}<select aria-label={tx('Condition')} value={conditionId} onChange={(e) => setConditionId(e.target.value)}><option value="">{tx('Choose…')}</option>{meta.conditions.filter((x) => x.isActive).map((x) => <option key={x.id} value={x.id}>{x.name}</option>)}</select></label>
      {c && <p className="small muted">{tx('Notify')} {tx(urgencyLabel[c.urgency] ?? c.urgency).toLowerCase()}. {c.precaution !== 'Standard' ? `${tx('Isolation')}: ${tx(c.precaution)} ${tx('precautions')}.` : ''}</p>}
      <div className="row">
        <label>{tx('Certainty')}<select aria-label={tx('Certainty')} value={certainty} onChange={(e) => setCertainty(e.target.value)}><option value="">{tx('Choose…')}</option>{meta.certainties.map((x) => <option key={x} value={x}>{tx(x)}</option>)}</select></label>
        <label>{tx('Onset date')}<input type="date" value={onset} max={todayIso()} onChange={(e) => setOnset(e.target.value)} /></label>
      </div>
      <label>{tx('Notes')}<textarea value={notes} onChange={(e) => setNotes(e.target.value)} rows={3} maxLength={1000} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save notification')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function NotificationAction({ meta, n, what, onClose, onDone }: { meta: Meta; n: Notification; what: 'sent' | 'acknowledge' | 'withdraw'; onClose: () => void; onDone: () => void }) {
  const [how, setHow] = useState('');
  const [text, setText] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      if (what === 'sent') await api(`/api/publichealth/notifications/${n.id}/sent`, { body: { how, reference: text } });
      if (what === 'acknowledge') await api(`/api/publichealth/notifications/${n.id}/acknowledge`, { body: { reference: text } });
      if (what === 'withdraw') await api(`/api/publichealth/notifications/${n.id}/withdraw`, { body: { reason: text } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  const title = what === 'sent' ? 'Record as notified' : what === 'acknowledge' ? 'Acknowledged' : 'Withdraw notification';
  return (
    <Modal title={`${tx(title)} – ${n.number}`} onClose={onClose}>
      {what === 'sent' && <label>{tx('How')}<select aria-label={tx('How')} value={how} onChange={(e) => setHow(e.target.value)}><option value="">{tx('Choose…')}</option>{meta.sentWays.map((x) => <option key={x} value={x}>{tx(x)}</option>)}</select></label>}
      <label>{what === 'withdraw' ? tx('Reason') : tx('Person spoken to or reference')}<input value={text} onChange={(e) => setText(e.target.value)} maxLength={300} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Infections({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canIpc = can(Perm.PhInfection) || can(Perm.PhManage);
  const [view, setView] = useState('active');
  const [rows, setRows] = useState<Infection[] | null>(null);
  const [stats, setStats] = useState<Stats | null>(null);
  const [outbreaks, setOutbreaks] = useState<Outbreak[]>([]);
  const [adding, setAdding] = useState(false);
  const [open, setOpen] = useState<Infection | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => {
    setError(null);
    api<Infection[]>(`/api/publichealth/infections?view=${view}`).then(setRows).catch((e) => setError(errText(e)));
    api<Stats>('/api/publichealth/infections/stats').then(setStats).catch(() => undefined);
    api<Outbreak[]>('/api/publichealth/outbreaks').then(setOutbreaks).catch(() => undefined);
  }, [view]);
  useEffect(load, [load]);
  return (
    <div className="stack-lg">
      {stats && <div className="tiles">
        <div className="tile"><span className="big">{stats.isolated}</span>{tx('in isolation')}</div>
        <div className="tile"><span className="big">{stats.activeCases}</span>{tx('organisms not cleared')}</div>
        <div className={`tile ${stats.hospitalAcquired30Days > 0 ? 'warn' : ''}`}><span className="big">{stats.hospitalAcquired30Days}</span>{tx('hospital-acquired in 30 days')}</div>
        <div className={`tile ${stats.openOutbreaks > 0 ? 'bad' : ''}`}><span className="big">{stats.openOutbreaks}</span>{tx('open outbreaks')}</div>
        <div className="tile"><span className="big">{stats.contactsToScreen}</span>{tx('contacts to screen')}</div>
      </div>}
      <section className="card stack">
        <div className="row-between"><h2>{tx('Organisms and isolation')}</h2>
          <div className="row">
            <label>{tx('Show')}<select aria-label={tx('Show')} value={view} onChange={(e) => setView(e.target.value)}><option value="active">{tx('Not cleared')}</option><option value="isolated">{tx('In isolation')}</option><option value="all">{tx('All')}</option></select></label>
            {canIpc && <button className="btn" onClick={() => setAdding(true)}>{tx('Record an organism')}</button>}
          </div>
        </div>
        {error && <div className="error" role="alert">{error}</div>}
        {rows && (rows.length === 0 ? <p className="muted">{tx('Nothing to show.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Organisms')}>
            <table className="results">
              <thead><tr><th>{tx('Patient')}</th><th>{tx('Organism')}</th><th>{tx('Found')}</th><th>{tx('Isolation')}</th><th>{tx('Outbreak')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{rows.map((i) => <tr key={i.id}>
                <td><Who p={i.patient} /></td>
                <td>{i.organism} <span className="small muted">{tx(i.kind === 'Colonised' ? 'colonised' : 'infection')}{i.site ? `, ${i.site}` : ''}</span>{i.hospitalAcquired && <span className="badge warn">{tx('hospital-acquired')}</span>}</td>
                <td>{when(i.detectedAt)}{i.ward ? <span className="small muted"> {i.ward}</span> : null}</td>
                <td>{i.clearedAt ? `${tx('Cleared')} ${when(i.clearedAt)}` : i.isolated ? <span className="badge warn">{tx(i.precaution)} {tx('precautions')}</span> : tx('Not isolated')}</td>
                <td>{i.outbreak ?? '–'}</td>
                <td className="actions"><button className="btn btn-link" onClick={() => setOpen(i)}>{tx('Open record')}</button></td>
              </tr>)}</tbody>
            </table>
          </div>))}
      </section>
      {adding && <InfectionForm meta={meta} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {open && <InfectionDetail meta={meta} i={open} outbreaks={outbreaks.filter((o) => !o.closedAt)} canIpc={canIpc} onClose={() => { setOpen(null); load(); }} />}
    </div>
  );
}

function InfectionForm({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ organism: '', kind: 'Colonised', hospitalAcquired: false, site: '', ward: '', precaution: 'Contact', isolate: true });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/publichealth/infections', { body: { ...f, patientId: patient?.id ?? '00000000-0000-0000-0000-000000000000' } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Record an organism')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('Organism')}<input list="ph-organisms" value={f.organism} onChange={(e) => setF((x) => ({ ...x, organism: e.target.value }))} maxLength={100} /></label>
      <datalist id="ph-organisms">{meta.organisms.map((o) => <option key={o} value={o} />)}</datalist>
      <div className="row">
        <label>{tx('Colonised or infected')}<select aria-label={tx('Colonised or infected')} value={f.kind} onChange={(e) => setF((x) => ({ ...x, kind: e.target.value }))}><option value="Colonised">{tx('Colonised')}</option><option value="Infection">{tx('Infection')}</option></select></label>
        <label>{tx('Site')}<input value={f.site} onChange={(e) => setF((x) => ({ ...x, site: e.target.value }))} maxLength={100} /></label>
        <label>{tx('Ward')}<input value={f.ward} onChange={(e) => setF((x) => ({ ...x, ward: e.target.value }))} maxLength={100} /></label>
      </div>
      <label className="check"><input type="checkbox" checked={f.hospitalAcquired} onChange={(e) => setF((x) => ({ ...x, hospitalAcquired: e.target.checked }))} /> {tx('Hospital-acquired')}</label>
      <div className="row">
        <label>{tx('Precautions')}<select aria-label={tx('Precautions')} value={f.precaution} onChange={(e) => setF((x) => ({ ...x, precaution: e.target.value }))}>{['Standard', 'Contact', 'Droplet', 'Airborne'].map((p) => <option key={p} value={p}>{tx(p)}</option>)}</select></label>
        <label className="check"><input type="checkbox" checked={f.isolate} onChange={(e) => setF((x) => ({ ...x, isolate: e.target.checked }))} /> {tx('Start isolation now')}</label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save organism')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function InfectionDetail({ meta, i, outbreaks, canIpc, onClose }: { meta: Meta; i: Infection; outbreaks: Outbreak[]; canIpc: boolean; onClose: () => void }) {
  const [contacts, setContacts] = useState<Contact[] | null>(null);
  const [days, setDays] = useState(7);
  const [reason, setReason] = useState('');
  const [precaution, setPrecaution] = useState(i.precaution === 'Standard' ? 'Contact' : i.precaution);
  const [outbreakId, setOutbreakId] = useState(i.outbreakId ?? '');
  const [note, setNote] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadContacts = useCallback(() => { api<Contact[]>(`/api/publichealth/infections/${i.id}/contacts`).then(setContacts).catch((e) => setError(errText(e))); }, [i.id]);
  useEffect(loadContacts, [loadContacts]);
  const act = async (path: string, body: unknown, done: string) => {
    setError(null); setNote(null);
    try { const r = await api<{ added?: number }>(path, { body }); setNote(r?.added !== undefined ? `${r.added} ${tx('new contact(s) found')}` : tx(done)); loadContacts(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${i.organism} – ${i.patient?.name ?? ''}`} onClose={onClose} wide>
      {note && <p className="ok">{note}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      {canIpc && !i.clearedAt && <div className="stack">
        <div className="row">
          <label>{tx('Precautions')}<select aria-label={tx('Precautions')} value={precaution} onChange={(e) => setPrecaution(e.target.value)}>{['Contact', 'Droplet', 'Airborne'].map((p) => <option key={p} value={p}>{tx(p)}</option>)}</select></label>
          <button className="btn btn-light" onClick={() => act(`/api/publichealth/infections/${i.id}/isolate`, { precaution }, 'Isolation started.')}>{tx('Start isolation')}</button>
          <button className="btn btn-light" onClick={() => act(`/api/publichealth/infections/${i.id}/end-isolation`, {}, 'Isolation ended.')}>{tx('End isolation')}</button>
        </div>
        <div className="row">
          <label>{tx('Outbreak')}<select aria-label={tx('Outbreak')} value={outbreakId} onChange={(e) => setOutbreakId(e.target.value)}><option value="">{tx('Not part of an outbreak')}</option>{outbreaks.map((o) => <option key={o.id} value={o.id}>{o.name}</option>)}</select></label>
          <button className="btn btn-light" onClick={() => act(`/api/publichealth/infections/${i.id}/outbreak`, { outbreakId: outbreakId || null }, 'Saved.')}>{tx('Save outbreak link')}</button>
        </div>
        <div className="row">
          <label>{tx('Reason cleared')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>
          <button className="btn btn-light" onClick={() => act(`/api/publichealth/infections/${i.id}/clear`, { reason }, 'Cleared.')}>{tx('Clear organism')}</button>
        </div>
      </div>}
      <h3>{tx('Contacts')}</h3>
      {canIpc && meta.contactTracing && <div className="row">
        <label>{tx('Days before it was found')}<input type="number" min={0} max={30} value={days} onChange={(e) => setDays(Number(e.target.value))} /></label>
        <button className="btn" onClick={() => act(`/api/publichealth/infections/${i.id}/trace`, { daysBefore: days }, '')}>{tx('Find contacts from the bed history')}</button>
      </div>}
      {contacts && (contacts.length === 0 ? <p className="muted">{tx('No contacts listed.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Contacts')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Where')}</th><th>{tx('When')}</th><th>{tx('Screening')}</th></tr></thead>
            <tbody>{contacts.map((c) => <tr key={c.id}>
              <td><Who p={c.patient} /></td><td>{c.where}</td><td className="small">{when(c.from)} – {when(c.to)}</td>
              <td>{canIpc ? <select aria-label={tx('Screening')} value={c.status} onChange={(e) => act(`/api/publichealth/contacts/${c.id}`, { status: e.target.value }, 'Saved.')}>{Object.keys(contactLabel).map((k) => <option key={k} value={k}>{tx(contactLabel[k])}</option>)}</select> : tx(contactLabel[c.status] ?? c.status)}</td>
            </tr>)}</tbody>
          </table>
        </div>))}
    </Modal>
  );
}

function Outbreaks() {
  const { can } = useSession();
  const canIpc = can(Perm.PhInfection) || can(Perm.PhManage);
  const [rows, setRows] = useState<Outbreak[] | null>(null);
  const [editing, setEditing] = useState<Partial<Outbreak> | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Outbreak[]>('/api/publichealth/outbreaks').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const close = async (o: Outbreak) => { setError(null); try { await api(`/api/publichealth/outbreaks/${o.id}/close`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Outbreaks')}</h2>{canIpc && <button className="btn" onClick={() => setEditing({})}>{tx('Declare an outbreak')}</button>}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No outbreaks.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Outbreaks')}>
          <table className="results">
            <thead><tr><th>{tx('Outbreak')}</th><th>{tx('Wards')}</th><th>{tx('Declared')}</th><th>{tx('Cases')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((o) => <tr key={o.id}>
              <td>{o.name} <span className="small muted">{o.organism}</span>{o.closedAt ? <span className="badge off">{tx('closed')}</span> : <span className="badge warn">{tx('open')}</span>}{o.actions && <div className="small muted">{o.actions}</div>}</td>
              <td>{o.wards ?? '–'}</td><td>{when(o.declaredAt)} <span className="small muted">{o.declaredBy}</span></td>
              <td>{o.cases} <span className="small muted">({o.isolated} {tx('in isolation')})</span></td>
              <td className="actions">{canIpc && !o.closedAt && <><button className="btn btn-link" onClick={() => setEditing(o)}>{tx('Edit outbreak')}</button><button className="btn btn-link" onClick={() => close(o)}>{tx('Close outbreak')}</button></>}</td>
            </tr>)}</tbody>
          </table>
        </div>))}
      {editing && <OutbreakForm o={editing} onClose={() => setEditing(null)} onDone={() => { setEditing(null); load(); }} />}
    </section>
  );
}

function OutbreakForm({ o: start, onClose, onDone }: { o: Partial<Outbreak>; onClose: () => void; onDone: () => void }) {
  const [o, setO] = useState(start);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/publichealth/outbreaks', { body: { id: o.id ?? null, name: o.name ?? '', organism: o.organism ?? '', wards: o.wards ?? null, actions: o.actions ?? null } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={o.id ? tx('Edit outbreak') : tx('Declare an outbreak')} onClose={onClose}>
      <div className="row">
        <label>{tx('Name')}<input value={o.name ?? ''} onChange={(e) => setO((x) => ({ ...x, name: e.target.value }))} maxLength={150} /></label>
        <label>{tx('Organism')}<input value={o.organism ?? ''} onChange={(e) => setO((x) => ({ ...x, organism: e.target.value }))} maxLength={100} /></label>
      </div>
      <label>{tx('Wards affected')}<input value={o.wards ?? ''} onChange={(e) => setO((x) => ({ ...x, wards: e.target.value }))} maxLength={300} /></label>
      <label>{tx('Actions taken')}<textarea value={o.actions ?? ''} onChange={(e) => setO((x) => ({ ...x, actions: e.target.value }))} rows={4} maxLength={2000} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save outbreak')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Immunisations({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canGive = can(Perm.PhImmunise) || can(Perm.PhManage);
  const canManage = can(Perm.PhManage);
  const [view, setView] = useState('all');
  const [rows, setRows] = useState<Imm[] | null>(null);
  const [adding, setAdding] = useState(false);
  const [answer, setAnswer] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Imm[]>(`/api/publichealth/immunisations?view=${view}`).then(setRows).catch((e) => setError(errText(e))); }, [view]);
  useEffect(load, [load]);
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Immunisations')}</h2>
        <div className="row">
          <label>{tx('Show')}<select aria-label={tx('Show')} value={view} onChange={(e) => setView(e.target.value)}><option value="all">{tx('All')}</option><option value="tosend">{tx('To send to the register')}</option><option value="rejected">{tx('Rejected by the register')}</option></select></label>
          {canGive && <button className="btn" onClick={() => setAdding(true)}>{tx('Record an immunisation')}</button>}
          {canManage && <ExportButton label={tx('Make register file')} path="/api/publichealth/register/file" body={{ includeRejected: false }} />}
          {canManage && <button className="btn btn-light" onClick={() => setAnswer(true)}>{tx('Read register answer')}</button>}
        </div>
      </div>
      <p className="small muted">{tx('Register')}: {meta.settings.register}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No immunisations.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Immunisations')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Vaccine')}</th><th>{tx('Given')}</th><th>{tx('Batch')}</th><th>{tx('Register')}</th></tr></thead>
            <tbody>{rows.map((x) => <tr key={x.id}>
              <td><Who p={x.patient} /></td>
              <td>{x.vaccine} <span className="small muted">{tx('dose')} {x.dose}/{x.doses}</span></td>
              <td>{day(x.givenOn)}{x.givenHere ? <span className="small muted"> {x.site ?? ''} {x.givenBy ?? ''}</span> : <span className="small muted"> {tx('elsewhere')}</span>}</td>
              <td>{x.batch ?? '–'}</td>
              <td>{tx(registerLabel[x.register] ?? x.register)}{x.registerReference ? <span className="small muted"> {x.registerReference}</span> : null}{x.registerMessage ? <div className="small error-text">{x.registerMessage}</div> : null}</td>
            </tr>)}</tbody>
          </table>
        </div>))}
      {adding && <ImmunisationForm meta={meta} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {answer && <RegisterAnswer onClose={() => setAnswer(false)} onDone={() => { setAnswer(false); load(); }} />}
    </section>
  );
}

function ImmunisationForm({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ vaccineId: '', dose: 1, givenOn: todayIso(), batch: '', expiry: '', site: '', givenHere: true, notes: '' });
  const [error, setError] = useState<string | null>(null);
  const v = meta.vaccines.find((x) => x.id === f.vaccineId);
  const save = async () => {
    setError(null);
    try {
      await api('/api/publichealth/immunisations', { body: { patientId: patient?.id ?? '00000000-0000-0000-0000-000000000000', vaccineId: f.vaccineId || '00000000-0000-0000-0000-000000000000', dose: f.dose, givenOn: f.givenOn, batch: f.batch || null, expiry: f.expiry || null, site: f.site || null, givenHere: f.givenHere, givenBy: null, notes: f.notes || null } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Record an immunisation')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <div className="row">
        <label>{tx('Vaccine')}<select aria-label={tx('Vaccine')} value={f.vaccineId} onChange={(e) => setF((x) => ({ ...x, vaccineId: e.target.value, dose: 1 }))}><option value="">{tx('Choose…')}</option>{meta.vaccines.filter((x) => x.isActive).map((x) => <option key={x.id} value={x.id}>{x.name}</option>)}</select></label>
        <label>{tx('Dose')}<input type="number" min={1} max={v?.doses ?? 1} value={f.dose} onChange={(e) => setF((x) => ({ ...x, dose: Number(e.target.value) }))} /></label>
        <label>{tx('Date given')}<input type="date" value={f.givenOn} max={todayIso()} onChange={(e) => setF((x) => ({ ...x, givenOn: e.target.value }))} /></label>
      </div>
      <label className="check"><input type="checkbox" checked={f.givenHere} onChange={(e) => setF((x) => ({ ...x, givenHere: e.target.checked }))} /> {tx('Given here (sent to the register)')}</label>
      {f.givenHere && <div className="row">
        <label>{tx('Batch')}<input value={f.batch} onChange={(e) => setF((x) => ({ ...x, batch: e.target.value }))} maxLength={40} /></label>
        <label>{tx('Expiry')}<input type="date" value={f.expiry} onChange={(e) => setF((x) => ({ ...x, expiry: e.target.value }))} /></label>
        <label>{tx('Where given')}<select aria-label={tx('Where given')} value={f.site} onChange={(e) => setF((x) => ({ ...x, site: e.target.value }))}><option value="">{tx('Choose…')}</option>{meta.sites.map((s) => <option key={s} value={s}>{tx(s)}</option>)}</select></label>
      </div>}
      <label>{tx('Notes')}<input value={f.notes} onChange={(e) => setF((x) => ({ ...x, notes: e.target.value }))} maxLength={500} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save immunisation')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function RegisterAnswer({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [text, setText] = useState('');
  const [result, setResult] = useState<{ accepted: number; rejected: number; problems: string[] } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const pick = async (f: File | undefined) => { if (f) setText(await f.text()); };
  const read = async () => { setError(null); try { setResult(await api('/api/publichealth/register/response', { body: { text } })); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx('Read register answer')} onClose={result ? onDone : onClose}>
      <p className="small muted">{tx('CSV: record id, status (accepted or rejected), reference, message.')}</p>
      <label>{tx('File')}<input type="file" accept=".csv,.txt" onChange={(e) => pick(e.target.files?.[0])} /></label>
      <label>{tx('Or paste it')}<textarea value={text} onChange={(e) => setText(e.target.value)} rows={5} /></label>
      {result && <div className="stack"><p className="ok">{result.accepted} {tx('accepted')} · {result.rejected} {tx('rejected')}</p>{result.problems.length > 0 && <ul className="small">{result.problems.map((p) => <li key={p}>{p}</li>)}</ul>}</div>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={read}>{tx('Read answer')}</button><button className="btn btn-light" onClick={result ? onDone : onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

function Setup({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const [s, setS] = useState<Settings>(meta.settings);
  const [country, setCountry] = useState('NZ');
  const [editing, setEditing] = useState<Partial<Condition> | null>(null);
  const [vaccine, setVaccine] = useState<Partial<Vaccine> | null>(null);
  const [note, setNote] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const run = async (fn: () => Promise<string>) => { setError(null); setNote(null); try { setNote(await fn()); onSaved(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      {note && <p className="ok">{note}</p>}
      {error && <div className="error" role="alert">{error}</div>}
      <section className="card stack">
        <h2>{tx('Health authority and register')}</h2>
        <div className="row">
          <label>{tx('Notify to')}<input value={s.authority ?? ''} onChange={(e) => setS((x) => ({ ...x, authority: e.target.value }))} maxLength={200} /></label>
          <label>{tx('Phone')}<input value={s.authorityPhone ?? ''} onChange={(e) => setS((x) => ({ ...x, authorityPhone: e.target.value }))} maxLength={40} /></label>
          <label>{tx('Email')}<input value={s.authorityEmail ?? ''} onChange={(e) => setS((x) => ({ ...x, authorityEmail: e.target.value }))} maxLength={200} /></label>
          <label>{tx('Immunisation register')}<input value={s.register} onChange={(e) => setS((x) => ({ ...x, register: e.target.value }))} maxLength={20} /></label>
        </div>
        <label className="check"><input type="checkbox" checked={s.isolationAlerts} onChange={(e) => setS((x) => ({ ...x, isolationAlerts: e.target.checked }))} /> {tx('Show an alert on the patient while in isolation')}</label>
        <label className="check"><input type="checkbox" checked={s.autoFromLabs} onChange={(e) => setS((x) => ({ ...x, autoFromLabs: e.target.checked }))} /> {tx('Look through new lab results every hour and draft a notification for any notifiable organism')}</label>
        <label>{tx('Electronic report format')}<select aria-label={tx('Electronic report format')} value={s.electronicFormat} onChange={(e) => setS((x) => ({ ...x, electronicFormat: e.target.value }))}>{meta.formats.map((f) => <option key={f} value={f}>{f === 'HL7v2' ? tx('HL7 v2 lab report (ORU^R01)') : tx('FHIR R4 bundle')}</option>)}</select></label>
        <div className="row"><button className="btn" onClick={() => run(async () => { await api('/api/publichealth/settings', { method: 'PUT', body: s }); return tx('Saved.'); })}>{tx('Save public health settings')}</button></div>
      </section>
      <section className="card stack">
        <div className="row-between"><h2>{tx('Notifiable conditions')}</h2>
          <div className="row">
            <label>{tx('Country')}<select aria-label={tx('Country')} value={country} onChange={(e) => setCountry(e.target.value)}><option value="NZ">{tx('New Zealand')}</option><option value="AU">{tx('Australia')}</option><option value="GB">{tx('United Kingdom')}</option></select></label>
            <button className="btn btn-light" onClick={() => run(async () => { const r = await api<{ added: number }>('/api/publichealth/conditions/starter', { body: { country } }); return `${r.added} ${tx('condition(s) added.')}`; })}>{tx('Add the starter list')}</button>
            <button className="btn" onClick={() => setEditing({ urgency: 'Within7Days', precaution: 'Standard', isActive: true })}>{tx('Add condition')}</button>
          </div>
        </div>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Notifiable conditions')}>
          <table className="results">
            <thead><tr><th>{tx('Code')}</th><th>{tx('Condition')}</th><th>{tx('Notify')}</th><th>{tx('Precautions')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{meta.conditions.map((c) => <tr key={c.id}><td>{c.code}</td><td>{c.name}{!c.isActive && <span className="badge off">{tx('not in use')}</span>}</td><td>{tx(urgencyLabel[c.urgency] ?? c.urgency)}</td><td>{tx(c.precaution)}</td>
              <td className="actions"><button className="btn btn-link" onClick={() => setEditing(c)}>{tx('Edit condition')}</button></td></tr>)}</tbody>
          </table>
        </div>
      </section>
      <section className="card stack">
        <div className="row-between"><h2>{tx('Vaccines')}</h2>
          <div className="row">
            <button className="btn btn-light" onClick={() => run(async () => { const r = await api<{ added: number }>('/api/publichealth/vaccines/starter', { body: {} }); return `${r.added} ${tx('vaccine(s) added.')}`; })}>{tx('Add common vaccines')}</button>
            <button className="btn" onClick={() => setVaccine({ doses: 1, isActive: true })}>{tx('Add vaccine')}</button>
          </div>
        </div>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Vaccines')}>
          <table className="results">
            <thead><tr><th>{tx('Code')}</th><th>{tx('Vaccine')}</th><th>{tx('Protects against')}</th><th>{tx('Doses')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{meta.vaccines.map((v) => <tr key={v.id}><td>{v.code}</td><td>{v.name}{!v.isActive && <span className="badge off">{tx('not in use')}</span>}</td><td>{v.protects}</td><td>{v.doses}</td>
              <td className="actions"><button className="btn btn-link" onClick={() => setVaccine(v)}>{tx('Edit vaccine')}</button></td></tr>)}</tbody>
          </table>
        </div>
      </section>
      {editing && <ConditionForm c={editing} onClose={() => setEditing(null)} onDone={() => { setEditing(null); onSaved(); }} />}
      {vaccine && <VaccineForm v={vaccine} onClose={() => setVaccine(null)} onDone={() => { setVaccine(null); onSaved(); }} />}
    </div>
  );
}

function ConditionForm({ c: start, onClose, onDone }: { c: Partial<Condition>; onClose: () => void; onDone: () => void }) {
  const [c, setC] = useState(start);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/publichealth/conditions', { body: { id: c.id ?? null, code: c.code ?? '', name: c.name ?? '', urgency: c.urgency ?? 'Within7Days', precaution: c.precaution ?? 'Standard', isActive: c.isActive ?? true } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={c.id ? tx('Edit condition') : tx('Add condition')} onClose={onClose}>
      <div className="row">
        <label>{tx('Code')}<input value={c.code ?? ''} onChange={(e) => setC((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
        <label>{tx('Name')}<input value={c.name ?? ''} onChange={(e) => setC((x) => ({ ...x, name: e.target.value }))} maxLength={150} /></label>
      </div>
      <div className="row">
        <label>{tx('Notify')}<select aria-label={tx('Notify')} value={c.urgency} onChange={(e) => setC((x) => ({ ...x, urgency: e.target.value }))}>{Object.keys(urgencyLabel).map((k) => <option key={k} value={k}>{tx(urgencyLabel[k])}</option>)}</select></label>
        <label>{tx('Precautions')}<select aria-label={tx('Precautions')} value={c.precaution} onChange={(e) => setC((x) => ({ ...x, precaution: e.target.value }))}>{['Standard', 'Contact', 'Droplet', 'Airborne'].map((p) => <option key={p} value={p}>{tx(p)}</option>)}</select></label>
      </div>
      <label className="check"><input type="checkbox" checked={c.isActive ?? true} onChange={(e) => setC((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save condition')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function VaccineForm({ v: start, onClose, onDone }: { v: Partial<Vaccine>; onClose: () => void; onDone: () => void }) {
  const [v, setV] = useState(start);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/publichealth/vaccines', { body: { id: v.id ?? null, code: v.code ?? '', name: v.name ?? '', protects: v.protects ?? '', doses: v.doses ?? 1, isActive: v.isActive ?? true } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={v.id ? tx('Edit vaccine') : tx('Add vaccine')} onClose={onClose}>
      <div className="row">
        <label>{tx('Code')}<input value={v.code ?? ''} onChange={(e) => setV((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
        <label>{tx('Name')}<input value={v.name ?? ''} onChange={(e) => setV((x) => ({ ...x, name: e.target.value }))} maxLength={150} /></label>
        <label>{tx('Doses')}<input type="number" min={1} max={10} value={v.doses ?? 1} onChange={(e) => setV((x) => ({ ...x, doses: Number(e.target.value) }))} /></label>
      </div>
      <label>{tx('Protects against')}<input value={v.protects ?? ''} onChange={(e) => setV((x) => ({ ...x, protects: e.target.value }))} maxLength={200} /></label>
      <label className="check"><input type="checkbox" checked={v.isActive ?? true} onChange={(e) => setV((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save vaccine')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}
