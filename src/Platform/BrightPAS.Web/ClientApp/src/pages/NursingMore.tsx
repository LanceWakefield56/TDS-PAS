import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router';
import { addDays, api, formatDate, nzDateTime, Perm, todayIso } from '../api';
import type { PatientSummary } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { Errors, errs, nursingMeta, ROLE, sq, useSite } from './Nursing';
import { tx } from '../i18n';

/** Nursing pathways, staff records and equipment loans (0.39.0, ADR 0055). Split from Nursing.tsx to keep files readable. */
const PHASE: Record<string, string> = { PreAdmission: 'Before admission', Admission: 'Admission', Theatre: 'Theatre', Recovery: 'Recovery', Ward: 'Ward', Discharge: 'Discharge', FollowUp: 'Follow-up' };
const OUTCOME: Record<string, string> = { Done: 'Done', NotDone: 'Not done', NotApplicable: 'Not applicable' };
const STATE: Record<string, [string, string]> = { Current: ['green', 'Current'], DueSoon: ['amber', 'Due soon'], Overdue: ['red', 'Overdue'], Missing: ['red', 'Missing'] };

function useMeta() {
  const [meta, setMeta] = useState<any | null>(null);
  useEffect(() => { nursingMeta().then(setMeta).catch(() => undefined); }, []);
  return meta;
}

// ------------------------------------------------------------------ pathway templates and variance
export function Pathways() {
  const { can } = useSession();
  const manage = can(Perm.NursingManage);
  const [list, setList] = useState<any[] | null>(null);
  const [retired, setRetired] = useState(false);
  const [errors, setErrors] = useState<string[]>([]);
  const [edit, setEdit] = useState<any | null>(null);
  const [view, setView] = useState<any | null>(null);
  const load = useCallback(() => { setErrors([]); api<any[]>(`/api/nursing/pathway-templates?retired=${retired}`).then(setList).catch((e) => setErrors(errs(e))); }, [retired]);
  useEffect(load, [load]);
  const act = async (id: string, what: string) => {
    setErrors([]);
    try {
      const r = await api<any>(`/api/nursing/pathway-templates/${id}/${what}`, { method: 'POST' });
      if (what === 'new-version' && r?.id) setEdit(await api<any>(`/api/nursing/pathway-templates/${r.id}`));
      load();
    } catch (e) { setErrors(errs(e)); }
  };
  return (
    <div className="stack-lg">
      <section className="card stack">
        <div className="row-between">
          <h2>{tx('Nursing pathways')}</h2>
          <div className="row">
            <label className="check"><input type="checkbox" checked={retired} onChange={(e) => setRetired(e.target.checked)} />{' '}{tx('Show retired versions')}</label>
            {manage && <button className="btn btn-primary" onClick={() => setEdit({ name: '', match: '', notes: '', steps: [] })}>{tx('New pathway')}</button>}
          </div>
        </div>
        <p className="muted">{tx('A pathway is the plan of care for a procedure. Only drafts can be changed. A second person approves a draft before it is used; approving retires the version before it.')}</p>
        <Errors list={errors} />
        {!list ? <p>{tx('Loading…')}</p> : list.length === 0 ? <p className="muted">{tx('No pathways yet.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Pathways')}>
            <table>
              <thead><tr><th>{tx('Pathway')}</th><th>{tx('Version')}</th><th>{tx('Status')}</th><th>{tx('Steps')}</th><th>{tx('Suggested for')}</th><th>{tx('In use')}</th><th>{tx('Approved')}</th><th></th></tr></thead>
              <tbody>{list.map((t) => (
                <tr key={t.id}>
                  <td>{t.name}</td><td>{t.version}</td>
                  <td><span className={`pill ${t.status === 'Approved' ? 'green' : t.status === 'Draft' ? 'amber' : ''}`}>{t.status}</span></td>
                  <td>{t.steps}</td><td>{t.match ?? '—'}</td><td>{t.inUse}</td>
                  <td>{t.approvedAt ? tx('{0} by {1}', nzDateTime(t.approvedAt), t.approvedBy) : '—'}</td>
                  <td className="row">
                    <button className="btn btn-light btn-small" onClick={async () => setView(await api<any>(`/api/nursing/pathway-templates/${t.id}`))}>{tx('View')}</button>
                    {manage && t.status === 'Draft' && <button className="btn btn-light btn-small" onClick={async () => setEdit(await api<any>(`/api/nursing/pathway-templates/${t.id}`))}>{tx('Edit')}</button>}
                    {manage && t.status === 'Draft' && <button className="btn btn-small" onClick={() => act(t.id, 'approve')}>{tx('Approve')}</button>}
                    {manage && t.status === 'Approved' && <button className="btn btn-light btn-small" onClick={() => act(t.id, 'new-version')}>{tx('New version')}</button>}
                    {manage && t.status !== 'Retired' && <button className="btn btn-light btn-small" onClick={() => act(t.id, 'retire')}>{tx('Retire')}</button>}
                  </td>
                </tr>))}
              </tbody>
            </table>
          </div>)}
      </section>
      <Variance />
      {edit && <TemplateForm t={edit} onClose={() => setEdit(null)} onSaved={() => { setEdit(null); load(); }} />}
      {view && (
        <Modal title={tx('{0} (version {1})', view.name, view.version)} onClose={() => setView(null)} wide>
          <div className="stack">
            {view.notes && <p>{view.notes}</p>}
            <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Pathway steps')}>
              <table>
                <thead><tr><th>{tx('Stage')}</th><th>{tx('Step')}</th><th>{tx('Required')}</th><th>{tx('Patient\'s copy')}</th><th>{tx('Policy')}</th></tr></thead>
                <tbody>{view.steps.map((s: any) => <tr key={s.id}><td>{PHASE[s.phase] ?? s.phase}</td><td>{s.text}</td><td>{s.required ? tx('Yes') : tx('No')}</td><td>{s.patientText ?? '—'}</td><td>{s.policyLink ? <a href={s.policyLink} target="_blank" rel="noreferrer">{tx('Open')}</a> : '—'}</td></tr>)}</tbody>
              </table>
            </div>
          </div>
        </Modal>)}
    </div>
  );
}

function TemplateForm({ t, onClose, onSaved }: { t: any; onClose: () => void; onSaved: () => void }) {
  const meta = useMeta();
  const [f, setF] = useState({ name: t.name ?? '', match: t.match ?? '', notes: t.notes ?? '' });
  const [steps, setSteps] = useState<any[]>((t.steps ?? []).map((s: any) => ({ phase: s.phase, text: s.text, required: s.required, patientText: s.patientText ?? '', policyLink: s.policyLink ?? '' })));
  const [errors, setErrors] = useState<string[]>([]);
  const set = (i: number, k: string, v: any) => setSteps(steps.map((s, j) => (j === i ? { ...s, [k]: v } : s)));
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    const body = { name: f.name, match: f.match || null, notes: f.notes || null, steps: steps.map((s) => ({ ...s, patientText: s.patientText || null, policyLink: s.policyLink || null })) };
    try { await api(t.id ? `/api/nursing/pathway-templates/${t.id}` : '/api/nursing/pathway-templates', { method: t.id ? 'PUT' : 'POST', body }); onSaved(); }
    catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={t.id ? `Edit draft – ${t.name} (version ${t.version})` : tx('New pathway')} onClose={onClose} wide>
      <form className="stack" onSubmit={save}>
        <div className="form-grid">
          <label>{tx('Name')}<input value={f.name} disabled={!!t.id} onChange={(e) => setF({ ...f, name: e.target.value })} /></label>
          <label>{tx('Suggest for procedures containing (comma separated)')}<input value={f.match} onChange={(e) => setF({ ...f, match: e.target.value })} /></label>
        </div>
        <label>{tx('Notes')}<textarea rows={2} value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} /></label>
        <h3>{tx('Steps')}</h3>
        {steps.map((s, i) => (
          <div key={i} className="card inset stack">
            <div className="form-grid">
              <label>{tx('Stage')}<select value={s.phase} onChange={(e) => set(i, 'phase', e.target.value)}>{(meta?.phases ?? Object.keys(PHASE)).map((p: string) => <option key={p} value={p}>{PHASE[p] ?? p}</option>)}</select></label>
              <label>{tx('Step')}<input value={s.text} onChange={(e) => set(i, 'text', e.target.value)} /></label>
              <label>{tx('Patient\'s copy (plain words, blank = not shown)')}<input value={s.patientText} onChange={(e) => set(i, 'patientText', e.target.value)} /></label>
              <label>{tx('Policy link')}<input value={s.policyLink} onChange={(e) => set(i, 'policyLink', e.target.value)} /></label>
            </div>
            <div className="row">
              <label className="check"><input type="checkbox" checked={s.required} onChange={(e) => set(i, 'required', e.target.checked)} />{' '}{tx('Required')}</label>
              <button type="button" className="btn btn-light btn-small" disabled={i === 0} onClick={() => setSteps(steps.map((x, j) => (j === i - 1 ? steps[i] : j === i ? steps[i - 1] : x)))}>{tx('Move up')}</button>
              <button type="button" className="btn btn-light btn-small" onClick={() => setSteps(steps.filter((_, j) => j !== i))}>{tx('Remove step')}</button>
            </div>
          </div>))}
        <div><button type="button" className="btn btn-light" onClick={() => setSteps([...steps, { phase: steps[steps.length - 1]?.phase ?? 'Admission', text: '', required: true, patientText: '', policyLink: '' }])}>{tx('Add step')}</button></div>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Save draft')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

function Variance() {
  const [to, setTo] = useState(todayIso());
  const [dateFrom, setDateFrom] = useState(addDays(todayIso(), -27));
  const [r, setR] = useState<any | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  useEffect(() => { setErrors([]); api<any>(`/api/nursing/pathway-variance?from=${dateFrom}&to=${to}`).then(setR).catch((e) => setErrors(errs(e))); }, [dateFrom, to]);
  return (
    <section className="card stack">
      <div className="row-between">
        <h2>{tx('Pathway variances')}</h2>
        <div className="row"><label className="inline">{tx('From')}{' '}<input type="date" value={dateFrom} onChange={(e) => e.target.value && setDateFrom(e.target.value)} /></label><label className="inline">{tx('To')}{' '}<input type="date" value={to} onChange={(e) => e.target.value && setTo(e.target.value)} /></label></div>
      </div>
      <Errors list={errors} />
      {!r ? <p>{tx('Loading…')}</p> : <>
        <div className="tiles">
          <div className="tile"><span className="big">{r.pathways}</span>{tx('pathways')}</div>
          <div className="tile"><span className="big">{r.marks}</span>{tx('steps marked')}</div>
          <div className={`tile${r.notDone > 0 ? ' warn' : ''}`}><span className="big">{r.notDone}</span>{tx('not done')}</div>
          <div className={`tile${r.unmarked.length > 0 ? ' bad' : ''}`}><span className="big">{r.unmarked.length}</span>{tx('left unmarked')}</div>
        </div>
        <div className="grid-2">
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Variances by cause')}>
            <table><thead><tr><th>{tx('Why not done')}</th><th>{tx('Times')}</th></tr></thead>
              <tbody>{r.byCause.length === 0 ? <tr><td colSpan={2} className="muted">{tx('None.')}</td></tr> : r.byCause.map((c: any) => <tr key={c.cause}><td>{c.cause}</td><td>{c.count}</td></tr>)}</tbody></table>
          </div>
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Variances by step')}>
            <table><thead><tr><th>{tx('Pathway')}</th><th>{tx('Step')}</th><th>{tx('Not done')}</th><th>{tx('Done')}</th></tr></thead>
              <tbody>{r.bySteps.length === 0 ? <tr><td colSpan={4} className="muted">{tx('None.')}</td></tr> : r.bySteps.map((s: any) => <tr key={s.pathway + s.step}><td>{s.pathway}</td><td>{s.step}</td><td>{s.notDone}</td><td>{s.done}</td></tr>)}</tbody></table>
          </div>
        </div>
        {r.unmarked.length > 0 && (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Pathways left unmarked')}>
            <table><thead><tr><th>{tx('Day')}</th><th>{tx('Pathway')}</th><th>{tx('Steps not marked')}</th><th>{tx('Patient')}</th></tr></thead>
              <tbody>{r.unmarked.map((u: any) => <tr key={u.pathwayId}><td>{formatDate(u.date)}</td><td>{u.pathway}</td><td>{u.outstanding}</td><td><Link to={`/patients/${u.patientId}`}>{tx('Open patient')}</Link></td></tr>)}</tbody></table>
          </div>)}
      </>}
    </section>
  );
}

// ------------------------------------------------------------------ one patient's pathway
export function PatientPathway({ bookingId, procedure, title, onClose }: { bookingId: string; procedure: string; title: string; onClose: () => void }) {
  const { can } = useSession();
  const write = can(Perm.NursingWrite);
  const meta = useMeta();
  const [list, setList] = useState<any[] | null>(null);
  const [suggest, setSuggest] = useState<any[]>([]);
  const [templateId, setTemplateId] = useState('');
  const [errors, setErrors] = useState<string[]>([]);
  const [mark, setMark] = useState<any | null>(null);
  const [copy, setCopy] = useState<any | null>(null);
  const [stop, setStop] = useState<string | null>(null);
  const load = useCallback(() => {
    api<any[]>(`/api/nursing/bookings/${bookingId}/pathways`).then(setList).catch((e) => setErrors(errs(e)));
    api<any[]>(`/api/nursing/pathway-suggest?procedure=${encodeURIComponent(procedure ?? '')}`).then((s) => { setSuggest(s); setTemplateId((v) => v || s[0]?.id || ''); }).catch(() => undefined);
  }, [bookingId, procedure]);
  useEffect(load, [load]);
  const active = list?.find((p) => p.status === 'Active');
  const run = async (f: () => Promise<unknown>) => { setErrors([]); try { await f(); load(); } catch (e) { setErrors(errs(e)); } };
  return (
    <Modal title={tx('Pathway – {0}', title)} onClose={onClose} wide>
      <div className="stack">
        <p className="muted">{procedure}</p>
        <Errors list={errors} />
        {!list ? <p>{tx('Loading…')}</p> : !active && write && (
          <div className="row">
            <label className="inline">{tx('Start pathway')}{' '}<select value={templateId} onChange={(e) => setTemplateId(e.target.value)}><option value="">{tx('Choose…')}</option>{suggest.map((t) => <option key={t.id} value={t.id}>{t.name} (v{t.version})</option>)}</select></label>
            <button className="btn btn-primary btn-small" disabled={!templateId} onClick={() => run(() => api('/api/nursing/pathways', { method: 'POST', body: { bookingId, templateId } }))}>{tx('Start')}</button>
          </div>)}
        {list?.length === 0 && suggest.length === 0 && <p className="muted">{tx('No approved pathway matches this procedure.')}</p>}
        {list?.map((p) => (
          <div key={p.id} className="card inset stack">
            <div className="row-between">
              <h3>{p.name}{' '}{tx('(version')}{' '}{p.version}) – {p.status}{p.stopReason ? `: ${p.stopReason}` : ''}</h3>
              <div className="row">
                <button className="btn btn-light btn-small" onClick={async () => setCopy(await api<any>(`/api/nursing/pathways/${p.id}/patient-copy`))}>{tx('Patient\'s copy')}</button>
                {write && p.status === 'Active' && <>
                  <button className="btn btn-light btn-small" onClick={() => setMark({ pathwayId: p.id, added: true, outcome: 'Done', text: '', cause: '', note: '' })}>{tx('Add action')}</button>
                  <button className="btn btn-small" onClick={() => run(() => api(`/api/nursing/pathways/${p.id}/end`, { method: 'POST', body: { stop: false, reason: null } }))}>{tx('Complete pathway')}</button>
                  <button className="btn btn-light btn-small" onClick={() => setStop(p.id)}>{tx('Stop pathway')}</button>
                </>}
              </div>
            </div>
            <p className="muted">{tx('Started')}{' '}{nzDateTime(p.startedAt)}{' '}{tx('by')}{' '}{p.startedBy}. {p.outstanding}{' '}{tx('required step')}{p.outstanding === 1 ? '' : 's'}{' '}{tx('not marked.')}</p>
            <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Pathway steps')}>
              <table>
                <thead><tr><th>{tx('Stage')}</th><th>{tx('Step')}</th><th>{tx('Outcome')}</th><th>{tx('By')}</th><th></th></tr></thead>
                <tbody>{p.steps.map((s: any, i: number) => (
                  <tr key={s.stepId ?? `a${i}`} className={s.outcome === 'NotDone' ? 'short' : ''}>
                    <td>{PHASE[s.phase] ?? s.phase}</td>
                    <td>{s.text}{s.required ? '' : tx(' (optional)')}{s.policyLink && <> · <a href={s.policyLink} target="_blank" rel="noreferrer">{tx('policy')}</a></>}</td>
                    <td>{s.outcome ? `${OUTCOME[s.outcome] ?? s.outcome}${s.varianceCause ? ` – ${s.varianceCause}` : ''}${s.note ? ` (${s.note})` : ''}` : '—'}</td>
                    <td>{s.at ? `${s.by}, ${nzDateTime(s.at)}` : ''}</td>
                    <td>{write && p.status === 'Active' && s.stepId && <button className="btn btn-light btn-small" onClick={() => setMark({ pathwayId: p.id, stepId: s.stepId, text: s.text, outcome: 'Done', cause: '', note: '' })}>{tx('Mark')}</button>}</td>
                  </tr>))}
                </tbody>
              </table>
            </div>
          </div>))}
      </div>
      {mark && <MarkForm m={mark} causes={meta?.varianceCauses ?? []} onClose={() => setMark(null)} onSaved={() => { setMark(null); load(); }} />}
      {stop && <StopForm id={stop} onClose={() => setStop(null)} onSaved={() => { setStop(null); load(); }} />}
      {copy && (
        <Modal title={tx('Your care plan – {0}', copy.name)} onClose={() => setCopy(null)}>
          <div className="stack">
            <ul>{copy.steps.map((s: any, i: number) => <li key={i}><strong>{PHASE[s.phase] ?? s.phase}:</strong> {s.text}</li>)}</ul>
            <div className="row no-print"><button className="btn btn-light" onClick={() => window.print()}>{tx('Print')}</button></div>
          </div>
        </Modal>)}
    </Modal>
  );
}

function MarkForm({ m, causes, onClose, onSaved }: { m: any; causes: string[]; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState(m);
  const [errors, setErrors] = useState<string[]>([]);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try {
      await api(`/api/nursing/pathways/${m.pathwayId}/mark`, { method: 'POST', body: { stepId: m.stepId ?? null, addedText: m.added ? f.text : null, outcome: f.outcome, varianceCause: f.outcome === 'NotDone' ? f.cause || null : null, note: f.note || null } });
      onSaved();
    } catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={m.added ? tx('Add an action not on the pathway') : `Mark – ${m.text}`} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        {m.added && <label>{tx('Action')}<input value={f.text} onChange={(e) => setF({ ...f, text: e.target.value })} /></label>}
        <label>{tx('Outcome')}<select value={f.outcome} onChange={(e) => setF({ ...f, outcome: e.target.value })}>{Object.entries(OUTCOME).map(([k, v]) => <option key={k} value={k}>{v}</option>)}</select></label>
        {f.outcome === 'NotDone' && <label>{tx('Why not done')}<select value={f.cause} onChange={(e) => setF({ ...f, cause: e.target.value })}><option value="">{tx('Choose…')}</option>{causes.map((c) => <option key={c}>{c}</option>)}</select></label>}
        <label>{tx('Note')}<textarea rows={2} value={f.note} onChange={(e) => setF({ ...f, note: e.target.value })} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Save')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

function StopForm({ id, onClose, onSaved }: { id: string; onClose: () => void; onSaved: () => void }) {
  const [reason, setReason] = useState('');
  const [errors, setErrors] = useState<string[]>([]);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try { await api(`/api/nursing/pathways/${id}/end`, { method: 'POST', body: { stop: true, reason } }); onSaved(); } catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={tx('Stop pathway')} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <label>{tx('Why is the pathway being stopped?')}<textarea rows={2} value={reason} onChange={(e) => setReason(e.target.value)} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Stop pathway')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

// ------------------------------------------------------------------ staff records
export function Staff() {
  const { can } = useSession();
  const records = can(Perm.NursingStaff) || can(Perm.NursingManage);
  const health = can(Perm.NursingStaffHealth);
  const [sub, setSub] = useState(records ? 'due' : 'health');
  const subs: [string, string][] = [];
  if (records) subs.push(['due', 'Due and missing'], ['records', 'Records'], ['types', 'Record types'], ['hr', 'Sick leave and hours']);
  if (health) subs.push(['health', 'Staff health (confidential)']);
  return (
    <div className="stack-lg">
      <div className="row" role="group" aria-label={tx('Staff records views')}>{subs.map(([k, t]) => <button key={k} className={`btn btn-small ${sub === k ? '' : 'btn-light'}`} aria-pressed={sub === k} onClick={() => setSub(k)}>{t}</button>)}</div>
      {sub === 'due' && <Due />}
      {sub === 'records' && <Records />}
      {sub === 'types' && <Types />}
      {sub === 'hr' && <Hr />}
      {sub === 'health' && <Health />}
    </div>
  );
}

function useStaff() {
  const [staff, setStaff] = useState<any[]>([]);
  useEffect(() => { api<any[]>('/api/nursing/staff').then(setStaff).catch(() => undefined); }, []);
  return staff;
}

function Due() {
  const [all, setAll] = useState(false);
  const [rows, setRows] = useState<any[] | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  useEffect(() => { setErrors([]); api<any[]>(`/api/nursing/staff-due?all=${all}`).then(setRows).catch((e) => setErrors(errs(e))); }, [all]);
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Registrations, training and reviews')}</h2><label className="check"><input type="checkbox" checked={all} onChange={(e) => setAll(e.target.checked)} />{' '}{tx('Show current ones too')}</label></div>
      <Errors list={errors} />
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('Nothing due or missing.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Staff records due')}>
          <table><thead><tr><th>{tx('Staff')}</th><th>{tx('Role')}</th><th>{tx('Record')}</th><th>{tx('Kind')}</th><th>{tx('State')}</th><th>{tx('Expires')}</th></tr></thead>
            <tbody>{rows.map((r) => <tr key={r.staffId + r.item}><td>{r.staff}</td><td>{ROLE[r.role] ?? r.role}</td><td>{r.item}</td><td>{r.category}</td><td><span className={`pill ${STATE[r.state]?.[0] ?? ''}`}>{STATE[r.state]?.[1] ?? r.state}</span></td><td>{r.expiresOn ? formatDate(r.expiresOn) : '—'}</td></tr>)}</tbody></table>
        </div>)}
    </section>
  );
}

function Records() {
  const staff = useStaff();
  const [staffId, setStaffId] = useState('');
  const [rows, setRows] = useState<any[] | null>(null);
  const [adding, setAdding] = useState(false);
  const [errors, setErrors] = useState<string[]>([]);
  const load = useCallback(() => { setErrors([]); api<any[]>(`/api/nursing/staff-items${staffId ? `?staffId=${staffId}` : ''}`).then(setRows).catch((e) => setErrors(errs(e))); }, [staffId]);
  useEffect(load, [load]);
  const remove = async (id: string) => { setErrors([]); try { await api(`/api/nursing/staff-items/${id}`, { method: 'DELETE' }); load(); } catch (e) { setErrors(errs(e)); } };
  return (
    <section className="card stack">
      <div className="row-between">
        <h2>{tx('Staff records')}</h2>
        <div className="row">
          <label className="inline">{tx('Staff')}{' '}<select value={staffId} onChange={(e) => setStaffId(e.target.value)}><option value="">{tx('Everyone')}</option>{staff.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
          <button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Add record')}</button>
        </div>
      </div>
      <Errors list={errors} />
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No records.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Staff records')}>
          <table><thead><tr><th>{tx('Staff')}</th><th>{tx('Record')}</th><th>{tx('Achieved')}</th><th>{tx('Expires')}</th><th>{tx('Reference')}</th><th>{tx('Hours')}</th><th>{tx('Cost')}</th><th>{tx('Recorded by')}</th><th></th></tr></thead>
            <tbody>{rows.map((r) => <tr key={r.id}><td>{r.staff}</td><td>{r.type}</td><td>{formatDate(r.achievedOn)}</td><td>{r.expiresOn ? formatDate(r.expiresOn) : '—'}</td><td>{r.reference ?? ''}</td><td>{r.hours ?? ''}</td><td>{r.cost != null ? `$${Number(r.cost).toFixed(2)}` : ''}</td><td>{r.recordedBy}</td>
              <td><button className="btn btn-light btn-small" onClick={() => remove(r.id)}>{tx('Remove record')}</button></td></tr>)}</tbody></table>
        </div>)}
      {adding && <RecordForm staff={staff} staffId={staffId} onClose={() => setAdding(false)} onSaved={() => { setAdding(false); load(); }} />}
    </section>
  );
}

function RecordForm({ staff, staffId, onClose, onSaved }: { staff: any[]; staffId: string; onClose: () => void; onSaved: () => void }) {
  const [types, setTypes] = useState<any[]>([]);
  const [f, setF] = useState({ staffId, typeId: '', achievedOn: todayIso(), expiresOn: '', reference: '', hours: '', cost: '', notes: '' });
  const [errors, setErrors] = useState<string[]>([]);
  useEffect(() => { api<any[]>('/api/nursing/staff-types').then((t) => setTypes(t.filter((x) => x.isActive))).catch((e) => setErrors(errs(e))); }, []);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    if (!f.staffId || !f.typeId) { setErrors(['Choose the person and what the record is.']); return; }
    try {
      await api('/api/nursing/staff-items', { method: 'POST', body: { ...f, expiresOn: f.expiresOn || null, reference: f.reference || null, hours: f.hours ? Number(f.hours) : null, cost: f.cost ? Number(f.cost) : null, notes: f.notes || null } });
      onSaved();
    } catch (x) { setErrors(errs(x)); }
  };
  const type = types.find((t) => t.id === f.typeId);
  return (
    <Modal title={tx('Add staff record')} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <div className="form-grid">
          <label>{tx('Staff')}<select value={f.staffId} onChange={(e) => setF({ ...f, staffId: e.target.value })}><option value="">{tx('Choose…')}</option>{staff.filter((s) => s.isActive).map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
          <label>{tx('Record')}<select value={f.typeId} onChange={(e) => setF({ ...f, typeId: e.target.value })}><option value="">{tx('Choose…')}</option>{types.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></label>
          <label>{tx('Achieved on')}<input type="date" value={f.achievedOn} onChange={(e) => setF({ ...f, achievedOn: e.target.value })} /></label>
          <label>{tx('Expires on')}{type?.renewMonths ? tx(' (blank = {0} months)', type.renewMonths) : ''}<input type="date" value={f.expiresOn} onChange={(e) => setF({ ...f, expiresOn: e.target.value })} /></label>
          <label>{tx('Reference or certificate number')}<input value={f.reference} onChange={(e) => setF({ ...f, reference: e.target.value })} /></label>
          <label>{tx('Hours')}<input type="number" min="0" step="0.25" value={f.hours} onChange={(e) => setF({ ...f, hours: e.target.value })} /></label>
          <label>{tx('Cost ($)')}<input type="number" min="0" step="0.01" value={f.cost} onChange={(e) => setF({ ...f, cost: e.target.value })} /></label>
        </div>
        <label>{tx('Notes')}<textarea rows={2} value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Save record')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

function Types() {
  const meta = useMeta();
  const [rows, setRows] = useState<any[] | null>(null);
  const [edit, setEdit] = useState<any | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const load = useCallback(() => { api<any[]>('/api/nursing/staff-types').then(setRows).catch((e) => setErrors(errs(e))); }, []);
  useEffect(load, [load]);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try {
      await api('/api/nursing/staff-types', { method: 'POST', body: { ...edit, renewMonths: edit.renewMonths ? Number(edit.renewMonths) : null, requiredFor: edit.requiredFor.join(',') || null, skill: edit.skill || null } });
      setEdit(null); load();
    } catch (x) { setErrors(errs(x)); }
  };
  const open = (t?: any) => { setErrors([]); setEdit(t ? { ...t, renewMonths: t.renewMonths ?? '', requiredFor: t.requiredFor ? t.requiredFor.split(',') : [], skill: t.skill ?? '' } : { id: null, name: '', category: 'Training', renewMonths: '', requiredFor: [], skill: '', isActive: true }); };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Record types')}</h2><button className="btn btn-primary" onClick={() => open()}>{tx('Add record type')}</button></div>
      <p className="muted">{tx('What you keep for staff (APC, BLS, sedation competency, annual review…), who must hold it and how often it is renewed. A skill links a record to the "who on shift can do it" check.')}</p>
      {!edit && <Errors list={errors} />}
      {!rows ? <p>{tx('Loading…')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Record types')}>
          <table><thead><tr><th>{tx('Record')}</th><th>{tx('Kind')}</th><th>{tx('Renew every')}</th><th>{tx('Required for')}</th><th>{tx('Skill')}</th><th>{tx('In use')}</th><th></th></tr></thead>
            <tbody>{rows.map((t) => <tr key={t.id}><td>{t.name}</td><td>{t.category}</td><td>{t.renewMonths ? tx('{0} months', t.renewMonths) : tx('Does not expire')}</td><td>{t.requiredFor ? t.requiredFor.split(',').map((r: string) => ROLE[r] ?? r).join(', ') : '—'}</td><td>{t.skill ?? '—'}</td><td>{t.isActive ? tx('Yes') : tx('No')}</td>
              <td><button className="btn btn-light btn-small" onClick={() => open(t)}>{tx('Edit')}</button></td></tr>)}</tbody></table>
        </div>)}
      {edit && (
        <Modal title={edit.id ? `Edit – ${edit.name}` : tx('Add record type')} onClose={() => setEdit(null)}>
          <form className="stack" onSubmit={save}>
            <div className="form-grid">
              <label>{tx('Name')}<input value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></label>
              <label>{tx('Kind')}<select value={edit.category} onChange={(e) => setEdit({ ...edit, category: e.target.value })}>{(meta?.categories ?? []).map((c: string) => <option key={c}>{c}</option>)}</select></label>
              <label>{tx('Renew every (months, blank = never)')}<input type="number" min="1" max="120" value={edit.renewMonths} onChange={(e) => setEdit({ ...edit, renewMonths: e.target.value })} /></label>
              <label>{tx('Skill it shows')}<select value={edit.skill} onChange={(e) => setEdit({ ...edit, skill: e.target.value })}><option value="">{tx('None')}</option>{(meta?.skills ?? []).map((s: string) => <option key={s}>{s}</option>)}</select></label>
            </div>
            <fieldset><legend>{tx('Required for')}</legend>
              <div className="row">{(meta?.roles ?? []).map((r: string) => <label key={r} className="check"><input type="checkbox" checked={edit.requiredFor.includes(r)} onChange={(e) => setEdit({ ...edit, requiredFor: e.target.checked ? [...edit.requiredFor, r] : edit.requiredFor.filter((x: string) => x !== r) })} /> {ROLE[r] ?? r}</label>)}</div>
            </fieldset>
            <label className="check"><input type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} />{' '}{tx('In use')}</label>
            <Errors list={errors} />
            <div className="row"><button className="btn btn-primary">{tx('Save record type')}</button><button type="button" className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div>
          </form>
        </Modal>)}
    </section>
  );
}

function Hr() {
  const [to, setTo] = useState(todayIso());
  const [dateFrom, setDateFrom] = useState(addDays(todayIso(), -27));
  const [sick, setSick] = useState<any[] | null>(null);
  const [hours, setHours] = useState<any[] | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  useEffect(() => {
    setErrors([]);
    api<any[]>('/api/nursing/hr/sick').then(setSick).catch((e) => setErrors(errs(e)));
    api<any[]>(`/api/nursing/hr/hours?from=${dateFrom}&to=${to}`).then(setHours).catch((e) => setErrors(errs(e)));
  }, [dateFrom, to]);
  const money = (n: number) => `$${Number(n).toFixed(2)}`;
  return (
    <div className="stack-lg">
      <Errors list={errors} />
      <section className="card stack">
        <h2>{tx('Sick leave – last 12 months')}</h2>
        <p className="muted">{tx('From approved sick leave on the roster. "Next to a weekend" counts episodes that start on a Monday or end on a Friday.')}</p>
        {!sick ? <p>{tx('Loading…')}</p> : sick.length === 0 ? <p className="muted">{tx('No sick leave.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Sick leave')}>
            <table><thead><tr><th>{tx('Staff')}</th><th>{tx('Episodes')}</th><th>{tx('Days')}</th><th>{tx('Next to a weekend')}</th></tr></thead>
              <tbody>{sick.map((r) => <tr key={r.staffId}><td>{r.staff}</td><td>{r.episodes}</td><td>{r.days}</td><td>{r.nextToWeekend}</td></tr>)}</tbody></table>
          </div>)}
      </section>
      <section className="card stack">
        <div className="row-between">
          <h2>{tx('Hours and training')}</h2>
          <div className="row"><label className="inline">{tx('From')}{' '}<input type="date" value={dateFrom} onChange={(e) => e.target.value && setDateFrom(e.target.value)} /></label><label className="inline">{tx('To')}{' '}<input type="date" value={to} onChange={(e) => e.target.value && setTo(e.target.value)} /></label></div>
        </div>
        {!hours ? <p>{tx('Loading…')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Hours and training')}>
            <table><thead><tr><th>{tx('Staff')}</th><th>{tx('Role')}</th><th>{tx('Rostered hours')}</th><th>{tx('Contracted')}</th><th>{tx('Difference')}</th><th>{tx('Training hours')}</th><th>{tx('Training cost')}</th></tr></thead>
              <tbody>{hours.map((r) => <tr key={r.staffId}><td>{r.staff}</td><td>{ROLE[r.role] ?? r.role}</td><td>{r.rostered}</td><td>{r.contracted ?? '—'}</td><td>{r.difference ?? '—'}</td><td>{r.trainingHours}</td><td>{money(r.trainingCost)}</td></tr>)}</tbody></table>
          </div>)}
      </section>
    </div>
  );
}

function Health() {
  const meta = useMeta();
  const staff = useStaff();
  const [staffId, setStaffId] = useState('');
  const [rows, setRows] = useState<any[] | null>(null);
  const [add, setAdd] = useState<any | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const load = useCallback(() => { setErrors([]); api<any[]>(`/api/nursing/staff-health${staffId ? `?staffId=${staffId}` : ''}`).then(setRows).catch((e) => setErrors(errs(e))); }, [staffId]);
  useEffect(load, [load]);
  const close = async (id: string) => { setErrors([]); try { await api(`/api/nursing/staff-health/${id}/close`, { method: 'POST' }); load(); } catch (e) { setErrors(errs(e)); } };
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try { await api('/api/nursing/staff-health', { method: 'POST', body: { ...add, followUpOn: add.followUpOn || null } }); setAdd(null); load(); }
    catch (x) { setErrors(errs(x)); }
  };
  return (
    <section className="card stack">
      <div className="row-between">
        <h2>{tx('Staff health (confidential)')}</h2>
        <div className="row">
          <label className="inline">{tx('Staff')}{' '}<select value={staffId} onChange={(e) => setStaffId(e.target.value)}><option value="">{tx('Everyone')}</option>{staff.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
          <button className="btn btn-primary" onClick={() => { setErrors([]); setAdd({ staffId, kind: 'Immunisation', date: todayIso(), details: '', followUpOn: '' }); }}>{tx('Add entry')}</button>
        </div>
      </div>
      <p className="muted">{tx('Immunisations, injuries, exposures and return-to-work plans. Only people with the staff health permission see this, and every look is recorded.')}</p>
      {!add && <Errors list={errors} />}
      {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No entries.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Staff health entries')}>
          <table><thead><tr><th>{tx('Staff')}</th><th>{tx('Kind')}</th><th>{tx('Date')}</th><th>{tx('Details')}</th><th>{tx('Follow up')}</th><th>{tx('Closed')}</th><th>{tx('Recorded by')}</th><th></th></tr></thead>
            <tbody>{rows.map((r) => <tr key={r.id}><td>{r.staff}</td><td>{r.kind}</td><td>{formatDate(r.date)}</td><td>{r.details}</td><td>{r.followUpOn ? formatDate(r.followUpOn) : '—'}</td><td>{r.closedOn ? formatDate(r.closedOn) : '—'}</td><td>{r.recordedBy}</td>
              <td>{!r.closedOn && <button className="btn btn-light btn-small" onClick={() => close(r.id)}>{tx('Close entry')}</button>}</td></tr>)}</tbody></table>
        </div>)}
      {add && (
        <Modal title={tx('Add staff health entry')} onClose={() => setAdd(null)}>
          <form className="stack" onSubmit={save}>
            <div className="form-grid">
              <label>{tx('Staff')}<select value={add.staffId} onChange={(e) => setAdd({ ...add, staffId: e.target.value })}><option value="">{tx('Choose…')}</option>{staff.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
              <label>{tx('Kind')}<select value={add.kind} onChange={(e) => setAdd({ ...add, kind: e.target.value })}>{(meta?.healthKinds ?? []).map((k: string) => <option key={k}>{k}</option>)}</select></label>
              <label>{tx('Date')}<input type="date" value={add.date} onChange={(e) => setAdd({ ...add, date: e.target.value })} /></label>
              <label>{tx('Follow up on')}<input type="date" value={add.followUpOn} onChange={(e) => setAdd({ ...add, followUpOn: e.target.value })} /></label>
            </div>
            <label>{tx('Details')}<textarea rows={3} value={add.details} onChange={(e) => setAdd({ ...add, details: e.target.value })} /></label>
            <Errors list={errors} />
            <div className="row"><button className="btn btn-primary">{tx('Save entry')}</button><button type="button" className="btn btn-light" onClick={() => setAdd(null)}>{tx('Cancel')}</button></div>
          </form>
        </Modal>)}
    </section>
  );
}

// ------------------------------------------------------------------ equipment loans
export function Loans() {
  const { can } = useSession();
  const write = can(Perm.NursingWrite);
  const manage = can(Perm.NursingManage);
  const meta = useMeta();
  const [view, setView] = useState('onloan');
  const [rows, setRows] = useState<any[] | null>(null);
  const [errors, setErrors] = useState<string[]>([]);
  const [item, setItem] = useState<any | null>(null);
  const [lend, setLend] = useState<any | null>(null);
  const [back, setBack] = useState<any | null>(null);
  const [withdraw, setWithdraw] = useState<any | null>(null);
  const [history, setHistory] = useState<any[] | null>(null);
  const site = useSite();
  const load = useCallback(() => { setErrors([]); api<any[]>(`/api/nursing/loan-items?view=${view}${sq(site)}`).then(setRows).catch((e) => setErrors(errs(e))); }, [view, site]);
  useEffect(load, [load]);
  useEffect(() => { api<any[]>('/api/nursing/loans').then(setHistory).catch(() => undefined); }, [rows]);
  const restore = async (id: string) => { setErrors([]); try { await api(`/api/nursing/loan-items/${id}/restore`, { method: 'POST' }); load(); } catch (e) { setErrors(errs(e)); } };
  const views: [string, string][] = [['onloan', 'On loan'], ['overdue', 'Overdue'], ['available', 'Available'], ['withdrawn', 'Withdrawn'], ['all', 'All items']];
  return (
    <div className="stack-lg">
      <section className="card stack">
        <div className="row-between">
          <h2>{tx('Equipment lent to patients')}</h2>
          {write && <button className="btn btn-primary" onClick={() => setItem({ id: null, name: '', category: '', assetTag: '', notes: '', siteId: site || null })}>{tx('Add item')}</button>}
        </div>
        <div className="row" role="group" aria-label={tx('Which items')}>{views.map(([k, t]) => <button key={k} className={`btn btn-small ${view === k ? '' : 'btn-light'}`} aria-pressed={view === k} onClick={() => setView(k)}>{t}</button>)}</div>
        <Errors list={errors} />
        {!rows ? <p>{tx('Loading…')}</p> : rows.length === 0 ? <p className="muted">{tx('No items.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Loan items')}>
            <table><thead><tr><th>{tx('Item')}</th><th>{tx('Asset tag')}</th><th>{tx('Kind')}</th><th>{tx('Status')}</th><th>{tx('With')}</th><th>{tx('Due back')}</th><th></th></tr></thead>
              <tbody>{rows.map((r) => (
                <tr key={r.id} className={r.overdue ? 'short' : ''}>
                  <td>{r.name}</td><td>{r.assetTag}</td><td>{r.category ?? '—'}</td>
                  <td>{r.status === 'OnLoan' ? tx('On loan') : r.status}{r.withdrawnReason ? ` – ${r.withdrawnReason}` : ''}</td>
                  <td>{r.patientId ? <Link to={`/patients/${r.patientId}`}>{r.patient}</Link> : '—'}</td>
                  <td>{r.dueBack ? <>{formatDate(r.dueBack)}{r.overdue && <span className="pill red">{tx('Overdue')}</span>}</> : '—'}</td>
                  <td className="row">
                    {write && r.status === 'Available' && <button className="btn btn-small" onClick={() => setLend(r)}>{tx('Lend')}</button>}
                    {write && r.status === 'OnLoan' && <button className="btn btn-small" onClick={() => setBack(r)}>{tx('Take back')}</button>}
                    {write && r.status !== 'OnLoan' && <button className="btn btn-light btn-small" onClick={() => setItem({ id: r.id, name: r.name, category: r.category ?? '', assetTag: r.assetTag, notes: r.notes ?? '', siteId: r.siteId ?? null })}>{tx('Edit')}</button>}
                    {write && r.status === 'Available' && <button className="btn btn-light btn-small" onClick={() => setWithdraw(r)}>{tx('Withdraw')}</button>}
                    {manage && r.status === 'Withdrawn' && <button className="btn btn-light btn-small" onClick={() => restore(r.id)}>{tx('Restore')}</button>}
                  </td>
                </tr>))}
              </tbody></table>
          </div>)}
      </section>
      <section className="card stack">
        <h2>{tx('Loan history')}</h2>
        {!history ? <p>{tx('Loading…')}</p> : history.length === 0 ? <p className="muted">{tx('Nothing lent yet.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Loan history')}>
            <table><thead><tr><th>{tx('Lent')}</th><th>{tx('Item')}</th><th>{tx('Patient')}</th><th>{tx('Due back')}</th><th>{tx('Returned')}</th><th>{tx('Condition')}</th></tr></thead>
              <tbody>{history.map((l) => <tr key={l.id}><td>{nzDateTime(l.loanedAt)} ({l.loanedBy})</td><td>{l.item} ({l.assetTag})</td><td><Link to={`/patients/${l.patientId}`}>{l.patient}</Link> {l.mrn}</td>
                <td>{l.dueBack ? formatDate(l.dueBack) : '—'}{l.overdue && <span className="pill red">{tx('Overdue')}</span>}</td><td>{l.returnedAt ? `${nzDateTime(l.returnedAt)} (${l.returnedBy})` : '—'}</td><td>{l.returnCondition ?? ''}</td></tr>)}</tbody></table>
          </div>)}
      </section>
      {item && <ItemForm item={item} categories={meta?.loanCategories ?? []} onClose={() => setItem(null)} onSaved={() => { setItem(null); load(); }} />}
      {lend && <LendForm item={lend} onClose={() => setLend(null)} onSaved={() => { setLend(null); load(); }} />}
      {back && <ReturnForm item={back} onClose={() => setBack(null)} onSaved={() => { setBack(null); load(); }} />}
      {withdraw && <WithdrawForm item={withdraw} onClose={() => setWithdraw(null)} onSaved={() => { setWithdraw(null); load(); }} />}
    </div>
  );
}

function ItemForm({ item, categories, onClose, onSaved }: { item: any; categories: string[]; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState(item);
  const [errors, setErrors] = useState<string[]>([]);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try { await api('/api/nursing/loan-items', { method: 'POST', body: { ...f, category: f.category || null, notes: f.notes || null } }); onSaved(); } catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={item.id ? `Edit – ${item.name}` : tx('Add loan item')} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <div className="form-grid">
          <label>{tx('What it is')}<input value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} /></label>
          <label>{tx('Asset tag or number')}<input value={f.assetTag} onChange={(e) => setF({ ...f, assetTag: e.target.value })} /></label>
          <label>{tx('Kind')}<select value={f.category} onChange={(e) => setF({ ...f, category: e.target.value })}><option value="">{tx('None')}</option>{categories.map((c) => <option key={c}>{c}</option>)}</select></label>
        </div>
        <label>{tx('Notes')}<textarea rows={2} value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Save item')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

function LendForm({ item, onClose, onSaved }: { item: any; onClose: () => void; onSaved: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [dueBack, setDueBack] = useState(addDays(todayIso(), 42));
  const [notes, setNotes] = useState('');
  const [errors, setErrors] = useState<string[]>([]);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    if (!patient) { setErrors(['Choose the patient.']); return; }
    try { await api('/api/nursing/loans', { method: 'POST', body: { itemId: item.id, patientId: patient.id, bookingId: null, dueBack: dueBack || null, notes: notes || null } }); onSaved(); } catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={tx('Lend – {0} ({1})', item.name, item.assetTag)} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <PatientPicker value={patient} onChange={setPatient} />
        <label>{tx('Due back')}<input type="date" value={dueBack} onChange={(e) => setDueBack(e.target.value)} /></label>
        <label>{tx('Notes')}<textarea rows={2} value={notes} onChange={(e) => setNotes(e.target.value)} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Lend item')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

function ReturnForm({ item, onClose, onSaved }: { item: any; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState({ condition: '', withdraw: false, withdrawReason: '' });
  const [errors, setErrors] = useState<string[]>([]);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try { await api(`/api/nursing/loans/${item.loanId}/return`, { method: 'POST', body: { condition: f.condition || null, withdraw: f.withdraw, withdrawReason: f.withdraw ? f.withdrawReason : null } }); onSaved(); } catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={tx('Take back – {0} ({1})', item.name, item.assetTag)} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <p className="muted">{tx('Lent to')}{' '}{item.patient}.</p>
        <label>{tx('Condition')}<input value={f.condition} onChange={(e) => setF({ ...f, condition: e.target.value })} /></label>
        <label className="check"><input type="checkbox" checked={f.withdraw} onChange={(e) => setF({ ...f, withdraw: e.target.checked })} />{' '}{tx('Withdraw from use (damaged, needs repair or cleaning)')}</label>
        {f.withdraw && <label>{tx('Why')}<input value={f.withdrawReason} onChange={(e) => setF({ ...f, withdrawReason: e.target.value })} /></label>}
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Take back')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}

function WithdrawForm({ item, onClose, onSaved }: { item: any; onClose: () => void; onSaved: () => void }) {
  const [reason, setReason] = useState('');
  const [errors, setErrors] = useState<string[]>([]);
  const save = async (e: React.FormEvent) => {
    e.preventDefault(); setErrors([]);
    try { await api(`/api/nursing/loan-items/${item.id}/withdraw`, { method: 'POST', body: { reason } }); onSaved(); } catch (x) { setErrors(errs(x)); }
  };
  return (
    <Modal title={tx('Withdraw – {0} ({1})', item.name, item.assetTag)} onClose={onClose}>
      <form className="stack" onSubmit={save}>
        <label>{tx('Why is it being withdrawn from use?')}<input value={reason} onChange={(e) => setReason(e.target.value)} /></label>
        <Errors list={errors} />
        <div className="row"><button className="btn btn-primary">{tx('Withdraw item')}</button><button type="button" className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
      </form>
    </Modal>
  );
}
