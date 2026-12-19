import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { api, errText, ETHNICITY_QUICK, formatDate, nzDateTime, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { tx } from '../i18n';

// Equity, funding and workplace (0.82.0, ADR 0099): funding eligibility and non-resident accounts, whānau and equity,
// Australian private billing, ward audits, visitor sign-in and staff health.

function Tabs({ tabs, current, onPick }: { tabs: [string, string][]; current: string; onPick: (k: string) => void }) {
  return <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => onPick(k)}>{tx(t)}</button>)}</div>;
}

function Note({ error, msg }: { error: string | null; msg?: string | null }) {
  return <>{error && <div className="error" role="alert">{error}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}</>;
}

function Buttons({ ok, label, onClose, disabled }: { ok: () => void; label: string; onClose: () => void; disabled?: boolean }) {
  return <div className="row"><button className="btn btn-primary" onClick={ok} disabled={disabled}>{tx(label)}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>;
}

function Table({ label, heads, children, empty }: { label: string; heads: string[]; children: ReactNode; empty: boolean }) {
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx(label)}>
      <table className="results"><thead><tr>{heads.map((h) => <th key={h}>{tx(h)}</th>)}</tr></thead>
        <tbody>{empty ? <tr><td colSpan={heads.length} className="muted">{tx('None yet.')}</td></tr> : children}</tbody></table>
    </div>
  );
}

const money = (n: number | null | undefined) => (n ?? 0).toLocaleString('en-NZ', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

// ================================================================== eligibility
const bases: [string, string][] = [
  ['Citizen', 'NZ citizen'], ['ResidentVisa', 'Resident or permanent resident visa'], ['AustralianResident', 'Australian citizen or permanent resident'],
  ['WorkVisaTwoYears', 'Work visa'], ['InterimVisa', 'Interim visa'], ['RefugeeOrProtected', 'Refugee or protected person'], ['TraffickingVictim', 'Victim of people trafficking'],
  ['ChildOfEligible', 'Child under 18 of an eligible person'], ['ScholarshipStudent', 'Government-funded scholarship student'], ['ReciprocalUk', 'UK visitor (reciprocal agreement)'],
  ['ReciprocalAustralia', 'Australian visitor (reciprocal agreement)'], ['NotEligible', 'Not eligible (visitor, tourist, other)'], ['Unknown', 'Not known yet'],
];
const outcomeText: Record<string, string> = { Eligible: 'Eligible', ImmediatelyNecessaryOnly: 'Immediately necessary care only', NotEligible: 'Not eligible', NeedsEvidence: 'Needs evidence' };

export function Eligibility() {
  const { can } = useSession();
  const [tab, setTab] = useState('patient');
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Funding eligibility')}</h1><p className="muted">{tx('Is the patient eligible for publicly funded care? Record the category and the document you saw. Non-residents and tourists pay, usually through travel insurance. Accidents are covered by ACC whatever the residency.')}</p></div>
      <Tabs tabs={[['patient', 'Check a patient'], ['accounts', 'Non-resident accounts'], ['expiring', 'Running out']]} current={tab} onPick={setTab} />
      {tab === 'patient' && <EligibilityPatient canCheck={can(Perm.EligCheck)} />}
      {tab === 'accounts' && <Accounts canManage={can(Perm.EligManage)} />}
      {tab === 'expiring' && <Expiring />}
    </div>
  );
}

function EligibilityPatient({ canCheck }: { canCheck: boolean }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [d, setD] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const load = useCallback(() => { if (patient) api(`/api/eligibility/patients/${patient.id}`).then(setD).catch((e) => setError(errText(e))); else setD(null); }, [patient]);
  useEffect(load, [load]);
  return (
    <div className="stack">
      <PatientPicker value={patient} onChange={setPatient} />
      <Note error={error} />
      {d && <section className="card stack">
        <h2>{tx('Now')}: {d.current ? tx(outcomeText[d.current.outcome]) : tx('Needs checking')}</h2>
        {d.current && <p>{tx(bases.find(([k]) => k === d.current.basis)?.[1] ?? d.current.basis)} · {d.current.evidence}{d.current.validUntil ? ` · ${tx('until')} ${formatDate(d.current.validUntil)}` : ''}</p>}
        {d.current?.notes && <p className="small muted">{d.current.notes}</p>}
        {canCheck && <div><button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Record a check')}</button></div>}
        <Table label="Eligibility checks" heads={['Checked', 'Category', 'Outcome', 'Evidence', 'Until', 'By']} empty={d.history.length === 0}>
          {d.history.map((c: any) => <tr key={c.id}><td>{formatDate(c.checkedOn)}</td><td>{tx(bases.find(([k]) => k === c.basis)?.[1] ?? c.basis)}</td><td>{tx(outcomeText[c.outcome])}</td><td>{c.evidence}{c.documentNumber ? ` (${c.documentNumber})` : ''}</td><td>{c.validUntil ? formatDate(c.validUntil) : '—'}</td><td>{c.checkedBy}</td></tr>)}
        </Table>
      </section>}
      {adding && patient && <NewCheck patientId={patient.id} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
    </div>
  );
}

function NewCheck({ patientId, onClose, onDone }: { patientId: string; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ basis: 'Citizen', evidence: '', documentNumber: '', visaExpires: '', twoYears: false, previouslyEligible: false, notes: '' });
  const [hint, setHint] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    const q = new URLSearchParams({ basis: f.basis, evidence: f.evidence, twoYears: String(f.twoYears), previouslyEligible: String(f.previouslyEligible) });
    api(`/api/eligibility/decide?${q}`).then(setHint).catch(() => setHint(null));
  }, [f.basis, f.evidence, f.twoYears, f.previouslyEligible]);
  const save = async () => {
    setError(null);
    try { await api('/api/eligibility/checks', { body: { patientId, ...f, documentNumber: f.documentNumber || null, visaExpires: f.visaExpires || null, notes: f.notes || null } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Record a check')} onClose={onClose} wide>
      <div className="stack">
        <label>{tx('Category')}<select value={f.basis} onChange={(e) => setF({ ...f, basis: e.target.value })}>{bases.map(([k, v]) => <option key={k} value={k}>{tx(v)}</option>)}</select></label>
        <div className="row">
          <label>{tx('Document seen')}<input value={f.evidence} onChange={(e) => setF({ ...f, evidence: e.target.value })} maxLength={200} placeholder={tx('Passport, birth certificate, visa…')} /></label>
          <label>{tx('Document number')}<input value={f.documentNumber} onChange={(e) => setF({ ...f, documentNumber: e.target.value })} maxLength={40} /></label>
          <label>{tx('Visa expires')}<input type="date" value={f.visaExpires} onChange={(e) => setF({ ...f, visaExpires: e.target.value })} /></label>
        </div>
        {['WorkVisaTwoYears', 'AustralianResident'].includes(f.basis) && <label className="check"><input type="checkbox" checked={f.twoYears} onChange={(e) => setF({ ...f, twoYears: e.target.checked })} />{tx('Two years or more in New Zealand (time already here counts)')}</label>}
        {f.basis === 'InterimVisa' && <label className="check"><input type="checkbox" checked={f.previouslyEligible} onChange={(e) => setF({ ...f, previouslyEligible: e.target.checked })} />{tx('Was eligible on the visa before')}</label>}
        <label>{tx('Notes')}<input value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} maxLength={500} /></label>
        {hint && <p className="hint" role="status"><strong>{tx(outcomeText[hint.outcome])}</strong> – {hint.why}</p>}
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} />
      </div>
    </Modal>
  );
}

function Accounts({ canManage }: { canManage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [open, setOpen] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [stepping, setStepping] = useState<any>(null);
  const load = useCallback(() => { api<any[]>(`/api/eligibility/accounts?open=${open}`).then(setRows).catch((e) => setError(errText(e))); }, [open]);
  useEffect(load, [load]);
  return (
    <div className="stack">
      <div className="row">{canManage && <button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Open an account')}</button>}
        <label className="check"><input type="checkbox" checked={open} onChange={(e) => setOpen(e.target.checked)} />{tx('Open accounts only')}</label></div>
      <Note error={error} />
      {rows && <Table label="Non-resident accounts" heads={['Number', 'Patient', 'Treatment', 'Insurer', 'Estimate', 'Deposit paid', 'Status', 'Cleared to treat', 'Action']} empty={rows.length === 0}>
        {rows.map(({ account: a, patient, cleared }) => <tr key={a.id}><td>{a.number}</td><td>{patient}</td><td>{a.treatment}</td><td>{a.insurer ?? '—'}{a.guaranteeRef ? <div className="small muted">{a.guaranteeRef}</div> : null}</td>
          <td>{money(a.estimate)}</td><td>{money(a.depositPaid)} / {money(a.deposit)}</td><td>{tx(a.status)}</td><td>{cleared ? tx('Yes') : tx('No')}</td>
          <td>{canManage && !['Paid', 'Cancelled'].includes(a.status) && <button className="btn btn-light btn-small" onClick={() => setStepping(a)}>{tx('Update')}</button>}</td></tr>)}
      </Table>}
      {adding && <NewAccount onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {stepping && <AccountStepForm account={stepping} onClose={() => setStepping(null)} onDone={() => { setStepping(null); load(); }} />}
    </div>
  );
}

function NewAccount({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ treatment: '', country: '', insurer: '', policyNumber: '', insurerContact: '', estimate: '', deposit: '', accCovered: false, notes: '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      await api('/api/eligibility/accounts', { body: { patientId: patient?.id, ...f, estimate: Number(f.estimate || 0), deposit: f.deposit === '' ? null : Number(f.deposit), country: f.country || null, insurer: f.insurer || null, policyNumber: f.policyNumber || null, insurerContact: f.insurerContact || null, notes: f.notes || null } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Open an account')} onClose={onClose} wide>
      <div className="stack">
        <PatientPicker value={patient} onChange={setPatient} />
        <div className="row"><label>{tx('Treatment')}<input value={f.treatment} onChange={(e) => setF({ ...f, treatment: e.target.value })} maxLength={200} /></label>
          <label>{tx('Home country')}<input value={f.country} onChange={(e) => setF({ ...f, country: e.target.value })} maxLength={60} /></label></div>
        <div className="row"><label>{tx('Travel insurer')}<input value={f.insurer} onChange={(e) => setF({ ...f, insurer: e.target.value })} maxLength={120} /></label>
          <label>{tx('Policy number')}<input value={f.policyNumber} onChange={(e) => setF({ ...f, policyNumber: e.target.value })} maxLength={60} /></label>
          <label>{tx('Insurer contact')}<input value={f.insurerContact} onChange={(e) => setF({ ...f, insurerContact: e.target.value })} maxLength={200} /></label></div>
        <div className="row"><label>{tx('Estimate')}<input inputMode="decimal" value={f.estimate} onChange={(e) => setF({ ...f, estimate: e.target.value })} /></label>
          <label>{tx('Deposit (blank = the full estimate)')}<input inputMode="decimal" value={f.deposit} onChange={(e) => setF({ ...f, deposit: e.target.value })} /></label></div>
        <label className="check"><input type="checkbox" checked={f.accCovered} onChange={(e) => setF({ ...f, accCovered: e.target.checked })} />{tx('Accident injury covered by ACC')}</label>
        <Note error={error} />
        <Buttons ok={save} label="Create" onClose={onClose} disabled={!patient} />
      </div>
    </Modal>
  );
}

function AccountStepForm({ account, onClose, onDone }: { account: any; onClose: () => void; onDone: () => void }) {
  const [step, setStep] = useState(account.insurer && !account.guaranteeRef ? 'guarantee' : 'deposit');
  const [amount, setAmount] = useState('');
  const [reference, setReference] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api(`/api/eligibility/accounts/${account.id}/step`, { body: { step, amount: amount === '' ? null : Number(amount), reference: reference || null } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Update {0}', account.number)} onClose={onClose}>
      <div className="stack">
        <label>{tx('What happened')}<select value={step} onChange={(e) => setStep(e.target.value)}>
          <option value="guarantee">{tx('Insurer guaranteed payment')}</option><option value="deposit">{tx('Deposit paid')}</option><option value="invoice">{tx('Invoiced')}</option>
          <option value="payment">{tx('Payment received')}</option><option value="cancel">{tx('Cancel the account')}</option></select></label>
        {['deposit', 'invoice', 'payment'].includes(step) && <label>{tx('Amount')}<input inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)} /></label>}
        {['guarantee', 'cancel'].includes(step) && <label>{step === 'guarantee' ? tx('Guarantee reference') : tx('Reason')}<input value={reference} onChange={(e) => setReference(e.target.value)} maxLength={200} /></label>}
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} />
      </div>
    </Modal>
  );
}

function Expiring() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/eligibility/expiring?days=60').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <div className="stack">
      <p className="muted">{tx('Visa-based eligibility running out in the next 60 days: ask the patient for their new visa at their next visit.')}</p>
      <Note error={error} />
      {rows && <Table label="Eligibility running out" heads={['Patient', 'Category', 'Outcome', 'Until']} empty={rows.length === 0}>
        {rows.map((c) => <tr key={c.id}><td>{c.patient}</td><td>{tx(bases.find(([k]) => k === c.basis)?.[1] ?? c.basis)}</td><td>{tx(outcomeText[c.outcome])}</td><td>{formatDate(c.validUntil)}</td></tr>)}
      </Table>}
    </div>
  );
}

// ================================================================== equity
const whanauRoles: [string, string][] = [['SupportPerson', 'Support person'], ['DecisionMaker', 'Helps make decisions'], ['Kaumatua', 'Kaumātua'], ['Interpreter', 'Interpreter'], ['Emergency', 'Emergency contact'], ['Other', 'Other']];

export function EquityPage() {
  const { can } = useSession();
  const [tab, setTab] = useState('patient');
  const tabs: [string, string][] = [['patient', 'Whānau, iwi and ethnicity'], ...(can(Perm.EqReport) ? [['quality', 'Ethnicity data quality'], ['report', 'Equity report']] as [string, string][] : [])];
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Whānau and equity')}</h1><p className="muted">{tx('Whānau who support the patient and their role in care, iwi, and ethnicity as the patient identifies it (HISO 10001). Reports compare care by prioritised ethnicity.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'patient' && <EquityPatient canEdit={can(Perm.EqEdit)} />}
      {tab === 'quality' && <EthnicityQuality />}
      {tab === 'report' && <EquityReportView />}
    </div>
  );
}

function EquityPatient({ canEdit }: { canEdit: boolean }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [d, setD] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [iwi, setIwi] = useState<string | null>(null);
  const load = useCallback(() => { if (patient) api(`/api/equity/patients/${patient.id}`).then((x) => { setD(x); setIwi(null); }).catch((e) => setError(errText(e))); else setD(null); }, [patient]);
  useEffect(load, [load]);
  const remove = async (id: string) => { setError(null); try { await api(`/api/equity/whanau/${id}/remove`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  const confirm = async () => { setError(null); try { await api(`/api/equity/patients/${patient!.id}/review`, { body: { selfIdentified: true, method: 'In person' } }); setMsg(tx('Confirmed with the patient.')); load(); } catch (e) { setError(errText(e)); } };
  const saveIwi = async () => {
    setError(null);
    try { await api(`/api/equity/patients/${patient!.id}/iwi`, { method: 'PUT', body: { iwi: (iwi ?? '').split(',').map((s) => s.trim()).filter(Boolean).map((s) => ({ iwi: s, hapu: null, marae: null })) } }); load(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack">
      <PatientPicker value={patient} onChange={(p) => { setPatient(p); setMsg(null); }} />
      <Note error={error} msg={msg} />
      {d && <>
        <section className="card stack"><h2>{tx('Whānau')}</h2>
          {canEdit && <div><button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Add whānau')}</button></div>}
          <Table label="Whānau" heads={['Name', 'Relationship', 'Role', 'Contact', 'Iwi', 'Action']} empty={d.whanau.length === 0}>
            {d.whanau.map((w: any) => <tr key={w.id}><td>{w.name}{w.isPrimary && <span className="badge">{tx('Main contact')}</span>}</td><td>{w.relationship}</td><td>{tx(whanauRoles.find(([k]) => k === w.role)?.[1] ?? w.role)}</td>
              <td>{[w.phone, w.email].filter(Boolean).join(' · ')}</td><td>{w.iwi ?? '—'}</td><td>{canEdit && <button className="btn btn-light btn-small" onClick={() => remove(w.id)}>{tx('Remove')}</button>}</td></tr>)}
          </Table>
        </section>
        <section className="card stack"><h2>{tx('Iwi')}</h2>
          <p>{d.iwi.length === 0 ? tx('None recorded.') : d.iwi.map((i: any) => i.iwi).join(', ')}</p>
          {canEdit && (iwi === null ? <div><button className="btn btn-light" onClick={() => setIwi(d.iwi.map((i: any) => i.iwi).join(', '))}>{tx('Change iwi')}</button></div>
            : <div className="row"><label>{tx('Iwi (separate with commas, up to five)')}<input value={iwi} onChange={(e) => setIwi(e.target.value)} maxLength={500} /></label>
              <button className="btn btn-primary" onClick={saveIwi}>{tx('Save')}</button><button className="btn btn-light" onClick={() => setIwi(null)}>{tx('Cancel')}</button></div>)}
        </section>
        <section className="card stack"><h2>{tx('Ethnicity')}</h2>
          <p>{d.codes.length === 0 ? tx('None recorded.') : d.codes.map((c: any) => `${c.code} ${ETHNICITY_QUICK.find(([k]) => k === c.code)?.[1] ?? ''} (${c.group})`).join(' · ')}</p>
          <p>{tx('Prioritised ethnicity')}: <strong>{d.prioritised}</strong>{d.review ? ` · ${tx('confirmed')} ${formatDate(d.review.reviewedOn)}` : ''}</p>
          {d.problems.length > 0 && <ul className="small">{d.problems.map((p: string) => <li key={p}>{p}</li>)}</ul>}
          {canEdit && <div><button className="btn btn-light" onClick={confirm}>{tx('Confirmed with the patient today')}</button></div>}
          <p className="small muted">{tx('Change the ethnicity codes on the patient\'s details page.')}</p>
        </section>
      </>}
      {adding && patient && <AddWhanau patientId={patient.id} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
    </div>
  );
}

function AddWhanau({ patientId, onClose, onDone }: { patientId: string; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ name: '', relationship: '', role: 'SupportPerson', phone: '', email: '', iwi: '', isPrimary: false, notes: '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/equity/whanau', { body: { patientId, ...f, phone: f.phone || null, email: f.email || null, iwi: f.iwi || null, notes: f.notes || null } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Add whānau')} onClose={onClose} wide>
      <div className="stack">
        <div className="row"><label>{tx('Name')}<input value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} maxLength={150} /></label>
          <label>{tx('Relationship')}<input value={f.relationship} onChange={(e) => setF({ ...f, relationship: e.target.value })} maxLength={60} placeholder={tx('Mother, aunty, partner…')} /></label>
          <label>{tx('Role in care')}<select value={f.role} onChange={(e) => setF({ ...f, role: e.target.value })}>{whanauRoles.map(([k, v]) => <option key={k} value={k}>{tx(v)}</option>)}</select></label></div>
        <div className="row"><label>{tx('Phone')}<input value={f.phone} onChange={(e) => setF({ ...f, phone: e.target.value })} maxLength={40} /></label>
          <label>{tx('Email')}<input value={f.email} onChange={(e) => setF({ ...f, email: e.target.value })} maxLength={200} /></label>
          <label>{tx('Iwi')}<input value={f.iwi} onChange={(e) => setF({ ...f, iwi: e.target.value })} maxLength={100} /></label></div>
        <label className="check"><input type="checkbox" checked={f.isPrimary} onChange={(e) => setF({ ...f, isPrimary: e.target.checked })} />{tx('Main whānau contact')}</label>
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} />
      </div>
    </Modal>
  );
}

function EthnicityQuality() {
  const [d, setD] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api('/api/equity/quality').then(setD).catch((e) => setError(errText(e))); }, []);
  const pct = (n: number) => (d.patients ? Math.round((100 * n) / d.patients) : 0);
  return (
    <div className="stack">
      <Note error={error} />
      {d && <>
        <div className="stat-row"><div className="stat"><strong>{pct(d.recorded)}%</strong><span>{tx('have ethnicity recorded')}</span></div>
          <div className="stat"><strong>{pct(d.residual)}%</strong><span>{tx('residual codes (not stated, refused)')}</span></div>
          <div className="stat"><strong>{pct(d.reviewed)}%</strong><span>{tx('confirmed with the patient')}</span></div></div>
        <Table label="Ethnicity problems" heads={['Patient', 'NHI', 'Problems']} empty={d.rows.length === 0}>
          {d.rows.map((r: any) => <tr key={r.patientId}><td>{r.name}</td><td>{r.nhi ?? '—'}</td><td>{r.problems.join(' ')}</td></tr>)}
        </Table>
      </>}
    </div>
  );
}

function EquityReportView() {
  const [d, setD] = useState<any>(null);
  const [months, setMonths] = useState(12);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api(`/api/equity/report?months=${months}`).then(setD).catch((e) => setError(errText(e))); }, [months]);
  return (
    <div className="stack">
      <label>{tx('Months')}<select value={months} onChange={(e) => setMonths(Number(e.target.value))}>{[3, 6, 12, 24].map((m) => <option key={m} value={m}>{m}</option>)}</select></label>
      <Note error={error} />
      {d && <Table label="Equity report" heads={['Prioritised ethnicity', 'Patients', 'With whānau recorded', 'Clinic appointments', 'Did not attend', 'Did not attend %', 'Compared with European']} empty={false}>
        {d.rows.map((r: any) => <tr key={r.group}><td>{r.group}</td><td>{r.patients}</td><td>{r.withWhanau}</td><td>{r.appointments}</td><td>{r.didNotAttend}</td><td>{r.dnaPercent ?? '—'}</td><td>{r.dnaRatio != null ? `${r.dnaRatio}×` : '—'}</td></tr>)}
      </Table>}
      <p className="small muted">{tx('Test patients are left out. A missed appointment often means the service did not fit the whānau: look at transport, times and how the appointment was made.')}</p>
    </div>
  );
}

// ================================================================== Australian billing
export function AuBilling() {
  const { can } = useSession();
  const [tab, setTab] = useState('claims');
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Australian billing')}</h1><p className="muted">{tx('Health fund claims on HICAPS or Tyro, Prescribed List (prostheses) items used in theatre, and PBS dispensing. The terminal does the claim; record its answer here or import its export file.')}</p></div>
      <Tabs tabs={[['claims', 'Health fund claims'], ['pl', 'Prescribed List'], ['pbs', 'PBS'], ['settings', 'Settings']]} current={tab} onPick={setTab} />
      {tab === 'claims' && <FundClaims canClaim={can(Perm.AubClaim)} canManage={can(Perm.AubManage)} />}
      {tab === 'pl' && <PrescribedList canRecord={can(Perm.AubRecord)} canManage={can(Perm.AubManage)} />}
      {tab === 'pbs' && <Pbs canDispense={can(Perm.AubPbs)} />}
      {tab === 'settings' && <AubSettings canManage={can(Perm.AubManage)} />}
    </div>
  );
}

function ImportCsv({ title, path, help, onClose, onDone }: { title: string; path: string; help: string; onClose: () => void; onDone: (r: any) => void }) {
  const [csv, setCsv] = useState('');
  const [error, setError] = useState<string | null>(null);
  const pick = async (f: File | undefined) => { if (f) setCsv(await f.text()); };
  const save = async () => { setError(null); try { onDone(await api(path, { body: { csv } })); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={tx(title)} onClose={onClose} wide>
      <div className="stack">
        <p className="small muted">{tx(help)}</p>
        <label>{tx('File')}<input type="file" accept=".csv,text/csv" onChange={(e) => pick(e.target.files?.[0])} /></label>
        <label>{tx('Or paste')}<textarea rows={6} value={csv} onChange={(e) => setCsv(e.target.value)} /></label>
        <Note error={error} />
        <Buttons ok={save} label="Import" onClose={onClose} disabled={!csv} />
      </div>
    </Modal>
  );
}

function FundClaims({ canClaim, canManage }: { canClaim: boolean; canManage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [answering, setAnswering] = useState<any>(null);
  const [importing, setImporting] = useState(false);
  const load = useCallback(() => { api<any[]>('/api/aubilling/claims').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const cancel = async (id: string) => { setError(null); try { await api(`/api/aubilling/claims/${id}/cancel`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      <div className="row">{canClaim && <button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('New fund claim')}</button>}
        {canManage && <button className="btn btn-light" onClick={() => setImporting(true)}>{tx('Import terminal file')}</button>}</div>
      <Note error={error} msg={msg} />
      {rows && <Table label="Health fund claims" heads={['Number', 'Patient', 'Terminal', 'Fund', 'Items', 'Fee', 'Benefit', 'Gap', 'Status', 'Action']} empty={rows.length === 0}>
        {rows.map(({ claim: c, patient }) => <tr key={c.id}><td>{c.number}</td><td>{patient}</td><td>{c.terminal}</td><td>{c.fund}<div className="small muted">{c.memberNumber}{c.memberRef ? `/${c.memberRef}` : ''}</div></td><td>{c.items}</td>
          <td>{money(c.fee)}</td><td>{money(c.benefit)}</td><td>{money(c.gap)}</td><td>{tx(c.status)}{c.responseText ? <div className="small muted">{c.responseCode} {c.responseText}</div> : null}</td>
          <td>{canClaim && c.status === 'Pending' && <div className="row"><button className="btn btn-light btn-small" onClick={() => setAnswering(c)}>{tx('Record answer')}</button><button className="btn btn-light btn-small" onClick={() => cancel(c.id)}>{tx('Cancel claim')}</button></div>}</td></tr>)}
      </Table>}
      {adding && <NewFundClaim onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
      {answering && <AnswerClaim claim={answering} onClose={() => setAnswering(null)} onDone={() => { setAnswering(null); load(); }} />}
      {importing && <ImportCsv title="Import terminal file" path="/api/aubilling/claims/import" help="CSV: claim number, Approved or Declined, benefit, response code, response text, terminal reference."
        onClose={() => setImporting(false)} onDone={(r) => { setImporting(false); setMsg(tx('{0} answered. {1}', r.answered, r.errors.join(' '))); load(); }} />}
    </div>
  );
}

function NewFundClaim({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ terminal: 'Hicaps', fund: '', memberNumber: '', memberRef: '', items: '', fee: '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/aubilling/claims', { body: { patientId: patient?.id, ...f, memberRef: f.memberRef || null, fee: Number(f.fee || 0) } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('New fund claim')} onClose={onClose} wide>
      <div className="stack">
        <PatientPicker value={patient} onChange={setPatient} />
        <div className="row"><label>{tx('Terminal')}<select value={f.terminal} onChange={(e) => setF({ ...f, terminal: e.target.value })}><option value="Hicaps">HICAPS</option><option value="Tyro">Tyro</option><option value="MedicareEasyclaim">Medicare Easyclaim</option></select></label>
          <label>{tx('Health fund')}<input value={f.fund} onChange={(e) => setF({ ...f, fund: e.target.value })} maxLength={80} /></label>
          <label>{tx('Member number')}<input value={f.memberNumber} onChange={(e) => setF({ ...f, memberNumber: e.target.value })} maxLength={30} /></label>
          <label>{tx('Patient reference')}<input value={f.memberRef} onChange={(e) => setF({ ...f, memberRef: e.target.value })} maxLength={4} /></label></div>
        <div className="row"><label>{tx('Item numbers')}<input value={f.items} onChange={(e) => setF({ ...f, items: e.target.value })} maxLength={200} /></label>
          <label>{tx('Fee')}<input inputMode="decimal" value={f.fee} onChange={(e) => setF({ ...f, fee: e.target.value })} /></label></div>
        <Note error={error} />
        <Buttons ok={save} label="Create" onClose={onClose} disabled={!patient} />
      </div>
    </Modal>
  );
}

function AnswerClaim({ claim, onClose, onDone }: { claim: any; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ approved: true, benefit: '', responseCode: '', responseText: '', terminalRef: '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api(`/api/aubilling/claims/${claim.id}/answer`, { body: { ...f, benefit: Number(f.benefit || 0), responseCode: f.responseCode || null, responseText: f.responseText || null, terminalRef: f.terminalRef || null } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Record answer for {0}', claim.number)} onClose={onClose}>
      <div className="stack">
        <label>{tx('Answer')}<select value={f.approved ? 'y' : 'n'} onChange={(e) => setF({ ...f, approved: e.target.value === 'y' })}><option value="y">{tx('Approved')}</option><option value="n">{tx('Declined')}</option></select></label>
        <div className="row"><label>{tx('Benefit paid')}<input inputMode="decimal" value={f.benefit} onChange={(e) => setF({ ...f, benefit: e.target.value })} /></label>
          <label>{tx('Response code')}<input value={f.responseCode} onChange={(e) => setF({ ...f, responseCode: e.target.value })} maxLength={10} /></label>
          <label>{tx('Terminal reference')}<input value={f.terminalRef} onChange={(e) => setF({ ...f, terminalRef: e.target.value })} maxLength={40} /></label></div>
        <label>{tx('Response text')}<input value={f.responseText} onChange={(e) => setF({ ...f, responseText: e.target.value })} maxLength={200} /></label>
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} />
      </div>
    </Modal>
  );
}

function PrescribedList({ canRecord, canManage }: { canRecord: boolean; canManage: boolean }) {
  const [q, setQ] = useState('');
  const [items, setItems] = useState<any[] | null>(null);
  const [uses, setUses] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [using, setUsing] = useState<any>(null);
  const [importing, setImporting] = useState(false);
  const load = useCallback(() => {
    api<any[]>(`/api/aubilling/items?q=${encodeURIComponent(q)}`).then(setItems).catch((e) => setError(errText(e)));
    api<any[]>('/api/aubilling/uses').then(setUses).catch((e) => setError(errText(e)));
  }, [q]);
  useEffect(load, [load]);
  return (
    <div className="stack">
      <div className="row"><label>{tx('Search')}<input value={q} onChange={(e) => setQ(e.target.value)} maxLength={60} /></label>
        {canManage && <button className="btn btn-light" onClick={() => setImporting(true)}>{tx('Import Prescribed List')}</button>}</div>
      <Note error={error} msg={msg} />
      {items && <Table label="Prescribed List items" heads={['Billing code', 'Item', 'Sponsor', 'Group', 'Benefit', 'Action']} empty={items.length === 0}>
        {items.map((i) => <tr key={i.id}><td>{i.billingCode}{i.isDemo && <span className="badge">{tx('demo')}</span>}</td><td>{i.name}</td><td>{i.sponsor}</td><td>{i.group}</td><td>{money(i.benefit)}</td>
          <td>{canRecord && <button className="btn btn-light btn-small" onClick={() => setUsing(i)}>{tx('Record use')}</button>}</td></tr>)}
      </Table>}
      <h2>{tx('Used in theatre')}</h2>
      {uses && <Table label="Prescribed List items used" heads={['Date', 'Patient', 'Billing code', 'Quantity', 'Serial', 'Surgeon', 'Benefit']} empty={uses.length === 0}>
        {uses.map(({ use: u, patient }) => <tr key={u.id}><td>{formatDate(u.usedOn)}</td><td>{patient}</td><td>{u.billingCode}</td><td>{u.quantity}</td><td>{u.serial ?? '—'}</td><td>{u.surgeon ?? '—'}</td><td>{money(u.benefit)}</td></tr>)}
      </Table>}
      {using && <RecordUse item={using} onClose={() => setUsing(null)} onDone={() => { setUsing(null); load(); }} />}
      {importing && <ImportCsv title="Import Prescribed List" path="/api/aubilling/items/import" help="CSV: billing code, name, sponsor, group, benefit. Load each new Prescribed List (March, July, November)."
        onClose={() => setImporting(false)} onDone={(r) => { setImporting(false); setMsg(tx('{0} items loaded. {1}', r.added, r.errors.slice(0, 5).join(' '))); load(); }} />}
    </div>
  );
}

function RecordUse({ item, onClose, onDone }: { item: any; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ quantity: '1', serial: '', surgeon: '', usedOn: todayIso() });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/aubilling/uses', { body: { patientId: patient?.id, itemId: item.id, quantity: Number(f.quantity), serial: f.serial || null, surgeon: f.surgeon || null, usedOn: f.usedOn } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Record use of {0}', item.billingCode)} onClose={onClose} wide>
      <div className="stack">
        <p>{item.name}</p>
        <PatientPicker value={patient} onChange={setPatient} />
        <div className="row"><label>{tx('Quantity')}<input inputMode="numeric" value={f.quantity} onChange={(e) => setF({ ...f, quantity: e.target.value })} /></label>
          <label>{tx('Serial or lot')}<input value={f.serial} onChange={(e) => setF({ ...f, serial: e.target.value })} maxLength={60} /></label>
          <label>{tx('Surgeon')}<input value={f.surgeon} onChange={(e) => setF({ ...f, surgeon: e.target.value })} maxLength={120} /></label>
          <label>{tx('Date')}<input type="date" value={f.usedOn} onChange={(e) => setF({ ...f, usedOn: e.target.value })} /></label></div>
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} disabled={!patient} />
      </div>
    </Modal>
  );
}

function Pbs({ canDispense }: { canDispense: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const load = useCallback(() => { api<any[]>('/api/aubilling/pbs').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  return (
    <div className="stack">
      {canDispense && <div><button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('PBS dispense')}</button></div>}
      <Note error={error} />
      {rows && <Table label="PBS dispensing" heads={['Date', 'Patient', 'PBS code', 'Medicine', 'Quantity', 'Concession', 'Safety net', 'Patient pays', 'Government pays']} empty={rows.length === 0}>
        {rows.map(({ dispense: d, patient }) => <tr key={d.id}><td>{formatDate(d.dispensedOn)}</td><td>{patient}</td><td>{d.pbsCode}</td><td>{d.medicine}</td><td>{d.quantity}{d.repeats ? ` + ${d.repeats}` : ''}</td>
          <td>{d.concessional ? tx('Yes') : tx('No')}</td><td>{d.safetyNet ? tx('Yes') : tx('No')}</td><td>{money(d.patientCharge)}</td><td>{money(d.government)}</td></tr>)}
      </Table>}
      {adding && <PbsDispenseForm onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
    </div>
  );
}

function PbsDispenseForm({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ pbsCode: '', medicine: '', quantity: '', repeats: '0', concessional: false, safetyNet: false, dpmq: '' });
  const [tally, setTally] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { if (patient) api(`/api/aubilling/pbs/tally?patientId=${patient.id}&concessional=${f.concessional}`).then(setTally).catch(() => setTally(null)); }, [patient, f.concessional]);
  const save = async () => {
    setError(null);
    try { await api('/api/aubilling/pbs', { body: { patientId: patient?.id, ...f, quantity: Number(f.quantity || 0), repeats: Number(f.repeats || 0), dpmq: Number(f.dpmq || 0) } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('PBS dispense')} onClose={onClose} wide>
      <div className="stack">
        <PatientPicker value={patient} onChange={setPatient} />
        {tally && <p className="hint">{tx('Paid this year here')}: {money(tally.spent)} / {money(tally.threshold)}{tally.reached ? ` – ${tx('safety net reached')}` : ''}</p>}
        <div className="row"><label>{tx('PBS item code')}<input value={f.pbsCode} onChange={(e) => setF({ ...f, pbsCode: e.target.value })} maxLength={10} /></label>
          <label>{tx('Medicine')}<input value={f.medicine} onChange={(e) => setF({ ...f, medicine: e.target.value })} maxLength={120} /></label>
          <label>{tx('Quantity')}<input inputMode="numeric" value={f.quantity} onChange={(e) => setF({ ...f, quantity: e.target.value })} /></label>
          <label>{tx('Repeats')}<input inputMode="numeric" value={f.repeats} onChange={(e) => setF({ ...f, repeats: e.target.value })} /></label>
          <label>{tx('PBS price (DPMQ)')}<input inputMode="decimal" value={f.dpmq} onChange={(e) => setF({ ...f, dpmq: e.target.value })} /></label></div>
        <label className="check"><input type="checkbox" checked={f.concessional} onChange={(e) => setF({ ...f, concessional: e.target.checked })} />{tx('Concession card')}</label>
        <label className="check"><input type="checkbox" checked={f.safetyNet} onChange={(e) => setF({ ...f, safetyNet: e.target.checked })} />{tx('Safety net card')}</label>
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} disabled={!patient} />
      </div>
    </Modal>
  );
}

const aubSettingLabels: Record<string, string> = { 'pbs.general': 'PBS general co-payment', 'pbs.concessional': 'PBS concessional co-payment', 'pbs.safetynet.general': 'Safety net threshold (general)', 'pbs.safetynet.concessional': 'Safety net threshold (concessional)' };

function AubSettings({ canManage }: { canManage: boolean }) {
  const [s, setS] = useState<Record<string, string> | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  useEffect(() => { api<Record<string, number>>('/api/aubilling/settings').then((x) => setS(Object.fromEntries(Object.entries(x).map(([k, v]) => [k, String(v)])))).catch((e) => setError(errText(e))); }, []);
  const save = async () => { setError(null); try { await api('/api/aubilling/settings', { method: 'PUT', body: Object.fromEntries(Object.entries(s!).map(([k, v]) => [k, Number(v)])) }); setMsg(tx('Saved.')); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      <p className="muted">{tx('These change every 1 January. Check them against the PBS website.')}</p>
      {s && <div className="row">{Object.keys(aubSettingLabels).map((k) => <label key={k}>{tx(aubSettingLabels[k])}<input inputMode="decimal" value={s[k] ?? ''} disabled={!canManage} onChange={(e) => setS({ ...s, [k]: e.target.value })} /></label>)}</div>}
      <Note error={error} msg={msg} />
      {canManage && <div><button className="btn btn-primary" onClick={save}>{tx('Save')}</button></div>}
    </div>
  );
}

// ================================================================== ward audits
const hhActions: [string, string][] = [['Rub', 'Hand rub'], ['Wash', 'Hand wash'], ['Missed', 'Missed']];
const hhRoles: [string, string][] = [['Nurse', 'Nurse'], ['Doctor', 'Doctor'], ['AlliedHealth', 'Allied health'], ['HealthcareAssistant', 'Healthcare assistant'], ['Other', 'Other']];

export function WardAudits() {
  const { can } = useSession();
  const [tab, setTab] = useState('audit');
  const tabs: [string, string][] = [['audit', 'Do an audit'], ...(can(Perm.WaManage) ? [['results', 'Results'], ['actions', 'Actions']] as [string, string][] : [])];
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Ward audits')}</h1><p className="muted">{tx('Hand hygiene (5 moments), chart and ward environment audits, made for a tablet on the ward.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'audit' && <DoAudit canAudit={can(Perm.WaAudit)} />}
      {tab === 'results' && <AuditResults />}
      {tab === 'actions' && <AuditActions />}
    </div>
  );
}

function DoAudit({ canAudit }: { canAudit: boolean }) {
  const [t, setT] = useState<any>(null);
  const [runs, setRuns] = useState<any[] | null>(null);
  const [f, setF] = useState({ template: 'handhygiene', ward: '' });
  const [run, setRun] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/wardaudits/runs').then(setRuns).catch((e) => setError(errText(e))); }, []);
  useEffect(() => { api('/api/wardaudits/templates').then(setT).catch((e) => setError(errText(e))); load(); }, [load]);
  const start = async () => { setError(null); setMsg(null); try { setRun(await api('/api/wardaudits/runs', { body: f })); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      {canAudit && t && <div className="row">
        <label>{tx('Audit')}<select value={f.template} onChange={(e) => setF({ ...f, template: e.target.value })}>{t.templates.map((x: any) => <option key={x.key} value={x.key}>{tx(x.name)}</option>)}</select></label>
        <label>{tx('Ward')}<input value={f.ward} onChange={(e) => setF({ ...f, ward: e.target.value })} maxLength={100} placeholder={tx('Surgical ward')} /></label>
        <button className="btn btn-primary" onClick={start}>{tx('Start audit')}</button></div>}
      <Note error={error} msg={msg} />
      {runs && <Table label="Audits" heads={['Number', 'Audit', 'Ward', 'Started', 'Score', 'By']} empty={runs.length === 0}>
        {runs.map((r) => <tr key={r.id}><td>{r.number}</td><td>{tx(t?.templates.find((x: any) => x.key === r.templateKey)?.name ?? r.templateKey)}</td><td>{r.ward}</td><td>{nzDateTime(r.startedAt)}</td>
          <td>{r.finishedAt ? `${r.score}/${r.possible} (${r.possible ? Math.round((100 * r.score) / r.possible) : 0}%)` : tx('Not finished')}</td><td>{r.auditor}</td></tr>)}
      </Table>}
      {run && t && <AuditForm run={run} template={t.templates.find((x: any) => x.key === run.templateKey)} moments={t.moments} onClose={() => { setRun(null); load(); }} onDone={(m) => { setRun(null); setMsg(m); load(); }} />}
    </div>
  );
}

function AuditForm({ run, template, moments, onClose, onDone }: { run: any; template: any; moments: string[]; onClose: () => void; onDone: (msg: string) => void }) {
  const [answers, setAnswers] = useState<Record<string, string>>({});
  const [obs, setObs] = useState<{ moment: number; role: string; action: string; gloves: boolean }[]>([]);
  const [o, setO] = useState({ moment: 1, role: 'Nurse', action: 'Rub', gloves: false });
  const [action, setAction] = useState({ text: '', owner: '' });
  const [error, setError] = useState<string | null>(null);
  const finish = async () => {
    setError(null);
    try {
      await api(`/api/wardaudits/runs/${run.id}/finish`, { body: {
        responses: template.handHygiene ? null : template.questions.map((q: any) => ({ key: q.key, answer: answers[q.key] ?? '', comment: null })),
        observations: template.handHygiene ? obs : null,
        actions: action.text ? [{ text: action.text, owner: action.owner, dueOn: null }] : [], notes: null } });
      onDone(tx('{0} finished.', run.number));
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx(template.name)} – ${run.ward}`} onClose={onClose} wide>
      <div className="stack">
        <p className="small muted">{tx(template.description)}</p>
        {template.handHygiene ? <>
          <div className="row">
            <label>{tx('Moment')}<select value={o.moment} onChange={(e) => setO({ ...o, moment: Number(e.target.value) })}>{[1, 2, 3, 4, 5].map((m) => <option key={m} value={m}>{tx(moments[m])}</option>)}</select></label>
            <label>{tx('Role')}<select value={o.role} onChange={(e) => setO({ ...o, role: e.target.value })}>{hhRoles.map(([k, v]) => <option key={k} value={k}>{tx(v)}</option>)}</select></label>
            <label>{tx('What they did')}<select value={o.action} onChange={(e) => setO({ ...o, action: e.target.value })}>{hhActions.map(([k, v]) => <option key={k} value={k}>{tx(v)}</option>)}</select></label>
            <label className="check"><input type="checkbox" checked={o.gloves} onChange={(e) => setO({ ...o, gloves: e.target.checked })} />{tx('Gloves on')}</label>
            <button className="btn btn-light" onClick={() => setObs([...obs, o])}>{tx('Add moment')}</button>
          </div>
          <p>{tx('{0} moments recorded, {1} with hand hygiene.', obs.length, obs.filter((x) => x.action !== 'Missed').length)}</p>
        </> : template.questions.map((q: any) => <fieldset key={q.key} className="row"><legend>{tx(q.text)}</legend>
          {[['Yes', 'Yes'], ['No', 'No'], ['NotApplicable', 'Not applicable']].map(([k, v]) => <label key={k} className="check"><input type="radio" name={q.key} checked={answers[q.key] === k} onChange={() => setAnswers({ ...answers, [q.key]: k })} />{tx(v)}</label>)}
        </fieldset>)}
        <div className="row"><label>{tx('Action to follow up (optional)')}<input value={action.text} onChange={(e) => setAction({ ...action, text: e.target.value })} maxLength={300} /></label>
          <label>{tx('Who')}<input value={action.owner} onChange={(e) => setAction({ ...action, owner: e.target.value })} maxLength={100} /></label></div>
        <Note error={error} />
        <Buttons ok={finish} label="Finish audit" onClose={onClose} />
      </div>
    </Modal>
  );
}

function AuditResults() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [from, setFrom] = useState(todayIso().slice(0, 8) + '01');
  const [to, setTo] = useState(todayIso());
  useEffect(() => { api<any[]>('/api/wardaudits/summary?months=6').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <div className="stack">
      <Note error={error} />
      {rows && <Table label="Audit results" heads={['Month', 'Ward', 'Audit', 'Audits', 'Score', 'Percent']} empty={rows.length === 0}>
        {rows.map((r, i) => <tr key={i}><td>{r.month}</td><td>{r.ward}</td><td>{tx(r.audit)}</td><td>{r.audits}</td><td>{r.score}/{r.possible}</td><td>{r.percent}%</td></tr>)}
      </Table>}
      <div className="row"><label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label><label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
        <ExportButton label={tx('Hand hygiene export')} path="/api/wardaudits/export/handhygiene" body={{ from, to }} /></div>
    </div>
  );
}

function AuditActions() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/wardaudits/actions').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const done = async (id: string) => { setError(null); try { await api(`/api/wardaudits/actions/${id}/done`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack">
      <Note error={error} />
      {rows && <Table label="Audit actions" heads={['Due', 'Action', 'Who', 'Done']} empty={rows.length === 0}>
        {rows.map((a) => <tr key={a.id}><td>{formatDate(a.dueOn)}</td><td>{a.text}</td><td>{a.owner}</td><td><button className="btn btn-light btn-small" onClick={() => done(a.id)}>{tx('Mark done')}</button></td></tr>)}
      </Table>}
    </div>
  );
}

// ================================================================== visitors
export function Visitors() {
  const { can } = useSession();
  const [wards, setWards] = useState<any[] | null>(null);
  const [current, setCurrent] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [signing, setSigning] = useState(false);
  const [rule, setRule] = useState<any>(null);
  const [trace, setTrace] = useState({ ward: '', from: todayIso(), to: todayIso() });
  const load = useCallback(() => {
    api<any[]>('/api/visitors/wards').then(setWards).catch((e) => setError(errText(e)));
    api<any[]>('/api/visitors/current').then(setCurrent).catch((e) => setError(errText(e)));
  }, []);
  useEffect(load, [load]);
  const out = async (id: string) => { setError(null); try { await api(`/api/visitors/visits/${id}/out`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Visitors')}</h1><p className="muted">{tx('Sign visitors in and out. Each ward has visiting hours and limits; during an outbreak the limit per patient is lower. The list is kept for contact tracing.')}</p></div>
      <div className="row">{can(Perm.VisDesk) && <button className="btn btn-primary" onClick={() => setSigning(true)}>{tx('Sign a visitor in')}</button>}
        {can(Perm.VisManage) && <button className="btn btn-light" onClick={() => setRule({})}>{tx('Add ward rules')}</button>}</div>
      <Note error={error} msg={msg} />
      {wards && <Table label="Wards" heads={['Ward', 'Visiting hours', 'Per patient', 'Visitors now', 'Outbreak', 'Action']} empty={wards.length === 0}>
        {wards.map((w) => <tr key={w.rule.id}><td>{w.rule.ward}</td><td>{w.rule.openFrom.slice(0, 5)}–{w.rule.openTo.slice(0, 5)}</td><td>{w.limit}</td><td>{w.onWard} / {w.rule.maxOnWard}</td>
          <td>{w.outbreak ? <span className="badge warn">{w.outbreakFromInfectionControl ? tx('Outbreak (infection control)') : tx('Outbreak limits on')}</span> : tx('No')}</td>
          <td>{can(Perm.VisManage) && <button className="btn btn-light btn-small" onClick={() => setRule(w.rule)}>{tx('Change rules')}</button>}</td></tr>)}
      </Table>}
      <h2>{tx('Visitors now')}</h2>
      {current && <Table label="Visitors now" heads={['Visitor', 'Visiting', 'Ward', 'Since', 'Action']} empty={current.length === 0}>
        {current.map(({ visit: v, patient }) => <tr key={v.id}><td>{v.visitorName}{v.relationship ? <div className="small muted">{v.relationship}</div> : null}</td><td>{patient ?? '—'}</td><td>{v.ward}</td><td>{nzDateTime(v.in)}</td>
          <td>{can(Perm.VisDesk) && <button className="btn btn-light btn-small" onClick={() => out(v.id)}>{tx('Sign out')}</button>}</td></tr>)}
      </Table>}
      {can(Perm.VisManage) && <section className="card stack"><h2>{tx('Contact tracing')}</h2>
        <div className="row"><label>{tx('Ward')}<input value={trace.ward} onChange={(e) => setTrace({ ...trace, ward: e.target.value })} maxLength={100} /></label>
          <label>{tx('From')}<input type="date" value={trace.from} onChange={(e) => setTrace({ ...trace, from: e.target.value })} /></label>
          <label>{tx('To')}<input type="date" value={trace.to} onChange={(e) => setTrace({ ...trace, to: e.target.value })} /></label>
          <ExportButton label={tx('Visitor list')} path="/api/visitors/trace" body={trace} /></div></section>}
      {signing && <SignVisitorIn wards={wards ?? []} onClose={() => setSigning(false)} onDone={(m) => { setSigning(false); setMsg(m); load(); }} />}
      {rule && <WardRules rule={rule} onClose={() => setRule(null)} onDone={() => { setRule(null); load(); }} />}
    </div>
  );
}

function SignVisitorIn({ wards, onClose, onDone }: { wards: any[]; onClose: () => void; onDone: (msg: string) => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [f, setF] = useState({ ward: wards[0]?.rule.ward ?? '', visitorName: '', phone: '', relationship: '', unwell: false, closeContact: false, exceptionReason: '' });
  const [refused, setRefused] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null); setRefused(null);
    try {
      const r = await api('/api/visitors/visits', { body: { ...f, patientId: patient?.id ?? null, exceptionReason: f.exceptionReason || null } });
      if (r.refused) setRefused(r.refused); else onDone(tx('{0} signed in.', f.visitorName));
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Sign a visitor in')} onClose={onClose} wide>
      <div className="stack">
        <div className="row"><label>{tx('Ward')}<select value={f.ward} onChange={(e) => setF({ ...f, ward: e.target.value })}>{wards.map((w) => <option key={w.rule.id} value={w.rule.ward}>{w.rule.ward}</option>)}</select></label>
          <label>{tx('Visitor name')}<input value={f.visitorName} onChange={(e) => setF({ ...f, visitorName: e.target.value })} maxLength={150} /></label>
          <label>{tx('Phone')}<input value={f.phone} onChange={(e) => setF({ ...f, phone: e.target.value })} maxLength={40} /></label>
          <label>{tx('Relationship')}<input value={f.relationship} onChange={(e) => setF({ ...f, relationship: e.target.value })} maxLength={60} /></label></div>
        <PatientPicker value={patient} onChange={setPatient} label="Visiting (patient)" />
        <fieldset className="stack"><legend>{tx('Health questions')}</legend>
          <label className="check"><input type="checkbox" checked={f.unwell} onChange={(e) => setF({ ...f, unwell: e.target.checked })} />{tx('Fever, cough, sore throat, vomiting or diarrhoea in the last 48 hours')}</label>
          <label className="check"><input type="checkbox" checked={f.closeContact} onChange={(e) => setF({ ...f, closeContact: e.target.checked })} />{tx('Close contact of someone with an infection')}</label></fieldset>
        {refused && <div className="error" role="alert">{refused}</div>}
        {refused && <label>{tx('Allow anyway – reason (for example end of life)')}<input value={f.exceptionReason} onChange={(e) => setF({ ...f, exceptionReason: e.target.value })} maxLength={300} /></label>}
        <Note error={error} />
        <Buttons ok={save} label="Sign in" onClose={onClose} />
      </div>
    </Modal>
  );
}

function WardRules({ rule, onClose, onDone }: { rule: any; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState({ ward: rule.ward ?? '', openFrom: (rule.openFrom ?? '08:00').slice(0, 5), openTo: (rule.openTo ?? '20:00').slice(0, 5), maxPerPatient: String(rule.maxPerPatient ?? 2), maxOnWard: String(rule.maxOnWard ?? 30), outbreakMaxPerPatient: String(rule.outbreakMaxPerPatient ?? 1), outbreakOn: !!rule.outbreakOn, screening: rule.screening ?? true, note: rule.note ?? '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/visitors/rules', { method: 'PUT', body: { ...f, maxPerPatient: Number(f.maxPerPatient), maxOnWard: Number(f.maxOnWard), outbreakMaxPerPatient: Number(f.outbreakMaxPerPatient), note: f.note || null } }); onDone(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Ward visiting rules')} onClose={onClose} wide>
      <div className="stack">
        <div className="row"><label>{tx('Ward')}<input value={f.ward} onChange={(e) => setF({ ...f, ward: e.target.value })} maxLength={100} disabled={!!rule.id} /></label>
          <label>{tx('Visiting from')}<input type="time" value={f.openFrom} onChange={(e) => setF({ ...f, openFrom: e.target.value })} /></label>
          <label>{tx('Visiting until')}<input type="time" value={f.openTo} onChange={(e) => setF({ ...f, openTo: e.target.value })} /></label></div>
        <div className="row"><label>{tx('Visitors per patient')}<input inputMode="numeric" value={f.maxPerPatient} onChange={(e) => setF({ ...f, maxPerPatient: e.target.value })} /></label>
          <label>{tx('Visitors on the ward')}<input inputMode="numeric" value={f.maxOnWard} onChange={(e) => setF({ ...f, maxOnWard: e.target.value })} /></label>
          <label>{tx('Per patient during an outbreak')}<input inputMode="numeric" value={f.outbreakMaxPerPatient} onChange={(e) => setF({ ...f, outbreakMaxPerPatient: e.target.value })} /></label></div>
        <label className="check"><input type="checkbox" checked={f.outbreakOn} onChange={(e) => setF({ ...f, outbreakOn: e.target.checked })} />{tx('Outbreak limits on now')}</label>
        <label className="check"><input type="checkbox" checked={f.screening} onChange={(e) => setF({ ...f, screening: e.target.checked })} />{tx('Ask the health questions')}</label>
        <Note error={error} />
        <Buttons ok={save} label="Save" onClose={onClose} />
      </div>
    </Modal>
  );
}

// ================================================================== staff health
const vaccines: [string, string][] = [['Influenza', 'Influenza'], ['Mmr', 'MMR'], ['HepatitisB', 'Hepatitis B'], ['Pertussis', 'Pertussis'], ['Varicella', 'Varicella'], ['Covid19', 'COVID-19'], ['Other', 'Other']];
const exposureKinds: [string, string][] = [['Needlestick', 'Needlestick'], ['Sharps', 'Other sharps injury'], ['Splash', 'Splash to eyes, mouth or skin'], ['Bite', 'Bite'], ['Scratch', 'Scratch'], ['Other', 'Other']];

export function StaffHealth() {
  const { can } = useSession();
  const manage = can(Perm.ShManage);
  const [tab, setTab] = useState(manage ? 'due' : 'mine');
  const tabs: [string, string][] = [...(manage ? [['due', 'Due'], ['staff', 'Staff']] as [string, string][] : []), ['mine', 'My health record']];
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Staff health')}</h1><p className="muted">{tx('Vaccinations, needlestick and body fluid exposures, and mask fit tests. Only occupational health sees everyone\'s records; you see your own.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'due' && <StaffDue />}
      {tab === 'staff' && <StaffList />}
      {tab === 'mine' && <MyHealth />}
    </div>
  );
}

function DueTable({ rows }: { rows: any[] }) {
  return (
    <Table label="Due" heads={['Due', 'Staff member', 'What', 'Kind']} empty={rows.length === 0}>
      {rows.map((d) => <tr key={d.id}><td>{formatDate(d.dueOn)}{d.overdue && <span className="badge warn">{tx('Overdue')}</span>}</td><td>{d.staffName}</td><td>{d.what}</td><td>{tx(d.kind)}</td></tr>)}
    </Table>
  );
}

function StaffDue() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<any[]>('/api/staffhealth/due?days=30').then(setRows).catch((e) => setError(errText(e))); }, []);
  return <div className="stack"><Note error={error} />{rows && <DueTable rows={rows} />}</div>;
}

function StaffList() {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [open, setOpen] = useState<{ key: string; name: string } | null>(null);
  const [adding, setAdding] = useState(false);
  const load = useCallback(() => { api<any[]>('/api/staffhealth/staff').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  return (
    <div className="stack">
      <div><button className="btn btn-primary" onClick={() => setAdding(true)}>{tx('Find a staff member')}</button></div>
      <Note error={error} />
      {rows && <Table label="Staff" heads={['Staff member', 'Vaccinations', 'Open exposures', 'Fit test due', 'Action']} empty={rows.length === 0}>
        {rows.map((r) => <tr key={r.staffKey}><td>{r.staffName}<div className="small muted">{r.staffKey}</div></td><td>{r.vaccinations}</td><td>{r.openExposures}</td><td>{r.fitDue ? formatDate(r.fitDue) : '—'}</td>
          <td><button className="btn btn-light btn-small" onClick={() => setOpen({ key: r.staffKey, name: r.staffName })}>{tx('Open')}</button></td></tr>)}
      </Table>}
      {adding && <FindStaff onClose={() => setAdding(false)} onPick={(p) => { setAdding(false); setOpen(p); }} />}
      {open && <StaffRecord staff={open} onClose={() => { setOpen(null); load(); }} />}
    </div>
  );
}

function FindStaff({ onClose, onPick }: { onClose: () => void; onPick: (p: { key: string; name: string }) => void }) {
  const [q, setQ] = useState('');
  const [rows, setRows] = useState<any[]>([]);
  useEffect(() => { if (q.trim().length >= 2) api<any[]>(`/api/staffhealth/people?find=${encodeURIComponent(q)}`).then(setRows).catch(() => setRows([])); else setRows([]); }, [q]);
  return (
    <Modal title={tx('Find a staff member')} onClose={onClose}>
      <div className="stack">
        <label>{tx('Name or user name')}<input value={q} onChange={(e) => setQ(e.target.value)} maxLength={60} /></label>
        {rows.map((r) => <div key={r.userName} className="row"><span>{r.displayName} ({r.userName})</span><button className="btn btn-light btn-small" onClick={() => onPick({ key: r.userName, name: r.displayName })}>{tx('Open')}</button></div>)}
      </div>
    </Modal>
  );
}

function StaffRecord({ staff, onClose }: { staff: { key: string; name: string }; onClose: () => void }) {
  const [d, setD] = useState<any>(null);
  const [form, setForm] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api(`/api/staffhealth/staff/${encodeURIComponent(staff.key)}`).then(setD).catch((e) => setError(errText(e))); }, [staff.key]);
  useEffect(load, [load]);
  const followUp = async (id: string) => { setError(null); try { await api(`/api/staffhealth/followups/${id}/done`, { body: { result: 'Done – see the lab result' } }); load(); } catch (e) { setError(errText(e)); } };
  const close = async (id: string) => { setError(null); try { await api(`/api/staffhealth/exposures/${id}/close`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <Modal title={staff.name} onClose={onClose} wide>
      <div className="stack">
        <div className="row"><button className="btn btn-light" onClick={() => setForm('vaccination')}>{tx('Add vaccination')}</button><button className="btn btn-light" onClick={() => setForm('fittest')}>{tx('Add fit test')}</button>
          <button className="btn btn-light" onClick={() => setForm('exposure')}>{tx('Record an exposure')}</button></div>
        <Note error={error} />
        {form && <StaffForm kind={form} staff={staff} onClose={() => setForm(null)} onDone={() => { setForm(null); load(); }} />}
        {d && <StaffRecordView r={d.record} onFollowUp={followUp} onClose={close} />}
      </div>
    </Modal>
  );
}

function StaffRecordView({ r, onFollowUp, onClose }: { r: any; onFollowUp?: (id: string) => void; onClose?: (id: string) => void }) {
  return (
    <div className="stack">
      {r.due.length > 0 && <><h2>{tx('Due')}</h2><DueTable rows={r.due} /></>}
      <h2>{tx('Vaccinations')}</h2>
      <Table label="Vaccinations" heads={['Vaccine', 'Given', 'Immune', 'Declined', 'Next due']} empty={r.vaccinations.length === 0}>
        {r.vaccinations.map((v: any) => <tr key={v.id}><td>{tx(vaccines.find(([k]) => k === v.vaccine)?.[1] ?? v.vaccine)}{v.dose ? ` (${v.dose})` : ''}</td><td>{v.givenOn ? formatDate(v.givenOn) : '—'}</td><td>{v.immune ? tx('Yes') : tx('No')}</td><td>{v.declined ? `${tx('Yes')}: ${v.declineReason}` : tx('No')}</td><td>{v.nextDueOn ? formatDate(v.nextDueOn) : '—'}</td></tr>)}
      </Table>
      <h2>{tx('Exposures')}</h2>
      <Table label="Exposures" heads={['Number', 'When', 'What', 'Where', 'Follow-ups', 'Action']} empty={r.exposures.length === 0}>
        {r.exposures.map((x: any) => <tr key={x.id}><td>{x.number}{x.closed && <span className="badge">{tx('Closed')}</span>}</td><td>{nzDateTime(x.happenedAt)}</td><td>{tx(exposureKinds.find(([k]) => k === x.kind)?.[1] ?? x.kind)}</td><td>{x.location}</td>
          <td>{r.followUps.filter((f: any) => f.exposureId === x.id).map((f: any) => <div key={f.id} className="small">{f.step}: {f.doneOn ? `${formatDate(f.doneOn)} – ${f.result}` : <>{tx('due')} {formatDate(f.dueOn)} {onFollowUp && <button className="btn btn-light btn-small" onClick={() => onFollowUp(f.id)}>{tx('Done')}</button>}</>}</div>)}</td>
          <td>{onClose && !x.closed && <button className="btn btn-light btn-small" onClick={() => onClose(x.id)}>{tx('Close')}</button>}</td></tr>)}
      </Table>
      <h2>{tx('Mask fit tests')}</h2>
      <Table label="Mask fit tests" heads={['Tested', 'Mask', 'Method', 'Result', 'Due']} empty={r.fitTests.length === 0}>
        {r.fitTests.map((f: any) => <tr key={f.id}><td>{formatDate(f.testedOn)}</td><td>{f.mask}{f.size ? ` (${f.size})` : ''}</td><td>{tx(f.method)}{f.fitFactor ? ` · ${f.fitFactor}` : ''}</td><td>{tx(f.result)}</td><td>{formatDate(f.dueOn)}</td></tr>)}
      </Table>
    </div>
  );
}

function StaffForm({ kind, staff, onClose, onDone }: { kind: string; staff: { key: string; name: string }; onClose: () => void; onDone: () => void }) {
  const [v, setV] = useState({ vaccine: 'Influenza', dose: '', givenOn: todayIso(), immune: false, declined: false, declineReason: '', evidence: '' });
  const [ft, setFt] = useState({ mask: '', size: '', method: 'Qualitative', result: 'Pass', fitFactor: '', testedOn: todayIso() });
  const [x, setX] = useState({ kind: 'Needlestick', location: '', description: '', sourceKnown: false, firstAidDone: true, accClaim: '' });
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    const who = { staffKey: staff.key, staffName: staff.name };
    try {
      if (kind === 'vaccination') await api('/api/staffhealth/vaccinations', { body: { ...who, ...v, dose: v.dose || null, givenOn: v.declined || v.immune ? (v.givenOn || null) : v.givenOn, declineReason: v.declineReason || null, evidence: v.evidence || null, nextDueOn: null } });
      if (kind === 'fittest') await api('/api/staffhealth/fittests', { body: { ...who, ...ft, size: ft.size || null, fitFactor: ft.fitFactor ? Number(ft.fitFactor) : null } });
      if (kind === 'exposure') await api('/api/staffhealth/exposures', { body: { ...who, ...x, happenedAt: null, sourcePatientId: null, accClaim: x.accClaim || null } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      {kind === 'vaccination' && <div className="row">
        <label>{tx('Vaccine')}<select value={v.vaccine} onChange={(e) => setV({ ...v, vaccine: e.target.value })}>{vaccines.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
        <label>{tx('Dose')}<input value={v.dose} onChange={(e) => setV({ ...v, dose: e.target.value })} maxLength={40} /></label>
        <label>{tx('Given')}<input type="date" value={v.givenOn} onChange={(e) => setV({ ...v, givenOn: e.target.value })} /></label>
        <label className="check"><input type="checkbox" checked={v.immune} onChange={(e) => setV({ ...v, immune: e.target.checked })} />{tx('Immune (blood test or history)')}</label>
        <label className="check"><input type="checkbox" checked={v.declined} onChange={(e) => setV({ ...v, declined: e.target.checked })} />{tx('Declined')}</label>
        {v.declined && <label>{tx('Reason')}<input value={v.declineReason} onChange={(e) => setV({ ...v, declineReason: e.target.value })} maxLength={200} /></label>}
      </div>}
      {kind === 'fittest' && <div className="row">
        <label>{tx('Mask make and model')}<input value={ft.mask} onChange={(e) => setFt({ ...ft, mask: e.target.value })} maxLength={100} /></label>
        <label>{tx('Size')}<input value={ft.size} onChange={(e) => setFt({ ...ft, size: e.target.value })} maxLength={20} /></label>
        <label>{tx('Method')}<select value={ft.method} onChange={(e) => setFt({ ...ft, method: e.target.value })}><option value="Qualitative">{tx('Qualitative')}</option><option value="Quantitative">{tx('Quantitative')}</option></select></label>
        <label>{tx('Result')}<select value={ft.result} onChange={(e) => setFt({ ...ft, result: e.target.value })}><option value="Pass">{tx('Pass')}</option><option value="Fail">{tx('Fail')}</option></select></label>
        {ft.method === 'Quantitative' && <label>{tx('Fit factor')}<input inputMode="numeric" value={ft.fitFactor} onChange={(e) => setFt({ ...ft, fitFactor: e.target.value })} /></label>}
      </div>}
      {kind === 'exposure' && <ExposureFields x={x} setX={setX} />}
      <Note error={error} />
      <Buttons ok={save} label="Save" onClose={onClose} />
    </section>
  );
}

function ExposureFields({ x, setX }: { x: any; setX: (v: any) => void }) {
  return (
    <div className="stack">
      <div className="row"><label>{tx('What happened')}<select value={x.kind} onChange={(e) => setX({ ...x, kind: e.target.value })}>{exposureKinds.map(([k, t]) => <option key={k} value={k}>{tx(t)}</option>)}</select></label>
        <label>{tx('Where')}<input value={x.location} onChange={(e) => setX({ ...x, location: e.target.value })} maxLength={100} /></label></div>
      <label>{tx('Describe it')}<textarea rows={3} value={x.description} onChange={(e) => setX({ ...x, description: e.target.value })} maxLength={2000} /></label>
      <label className="check"><input type="checkbox" checked={x.sourceKnown} onChange={(e) => setX({ ...x, sourceKnown: e.target.checked })} />{tx('The source patient is known')}</label>
      <label className="check"><input type="checkbox" checked={x.firstAidDone} onChange={(e) => setX({ ...x, firstAidDone: e.target.checked })} />{tx('First aid done (washed, bled, rinsed)')}</label>
    </div>
  );
}

function MyHealth() {
  const [d, setD] = useState<any>(null);
  const [reporting, setReporting] = useState(false);
  const [x, setX] = useState({ kind: 'Needlestick', location: '', description: '', sourceKnown: false, firstAidDone: true });
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api('/api/staffhealth/me').then(setD).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const report = async () => {
    setError(null);
    try { const r = await api('/api/staffhealth/me/exposure', { body: { ...x, happenedAt: null } }); setReporting(false); setMsg(tx('Reported as {0}. Occupational health will contact you. If you have not already, wash the area and see the duty nurse now.', r.number)); load(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack">
      <div><button className="btn btn-primary" onClick={() => setReporting(true)}>{tx('Report a needlestick or exposure')}</button></div>
      <Note error={error} msg={msg} />
      {d && <StaffRecordView r={d} />}
      {reporting && <Modal title={tx('Report a needlestick or exposure')} onClose={() => setReporting(false)} wide>
        <div className="stack"><p className="hint">{tx('First: wash the area with soap and water (rinse eyes or mouth with water), then tell the person in charge.')}</p>
          <ExposureFields x={x} setX={setX} /><Note error={error} /><Buttons ok={report} label="Report" onClose={() => setReporting(false)} /></div>
      </Modal>}
    </div>
  );
}
