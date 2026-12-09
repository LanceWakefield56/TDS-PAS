import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { addDays, api, errText, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import ExportButton from '../components/ExportButton';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { orgZone, tx, uiLocale } from '../i18n';

type PayerMeta = { id: string; code: string; name: string; country: string; kind: string; format: string; timelyFilingDays: number; memberIsNationalId: boolean };
type FeeMeta = { id: string; country: string; codeSystem: string; code: string; description: string; amount: number; currency: string };
type Meta = { payers: PayerMeta[]; fees: FeeMeta[]; countries: string[]; codeSystems: string[]; kinds: string[]; formats: string[]; currencies: string[]; country: string };
type Charge = { id: string; patientId: string; patient: string; payer: string; country: string; code: string; description: string; serviceDate: string; units: number; amount: number; currency: string; diagnoses: string | null; clinician: string | null; providerNumber: string | null; status: string; claim: string | null; filingDaysLeft: number; filingWarning: boolean };
type Claim = { id: string; number: string; patientId: string; patient: string; payerId: string; payer: string; country: string; format: string; status: string; total: number; paid: number; adjusted: number; outstanding: number; currency: string; memberNumber: string | null; createdAt: string; submittedAt: string | null; denialCode: string | null; denialText: string | null; notes: string | null; submissions: number; problems: string[]; lines: string[] };
type Batch = { id: string; number: string; payer: string; format: string; claims: number; total: number; fileName: string; createdAt: string; createdBy: string };
type Ageing = { payer: string; currency: string; days0To30: number; days31To60: number; days61To90: number; over90: number; total: number };
type Stats = { charges: number; claimsSubmitted: number; billed: number; collected: number; outstanding: number; denied: number; denialRate: number | null; medianDaysToPay: number | null; topDenials: { key: string; value: number }[]; ageing: Ageing[] };
type Payer = { id: string; code: string; name: string; country: string; kind: string; format: string; payerNumber: string | null; timelyFilingDays: number; memberIsNationalId: boolean; isActive: boolean };
type Fee = { id: string; country: string; codeSystem: string; code: string; description: string; amount: number; currency: string; isActive: boolean };

const countryLabel: Record<string, string> = { NZ: 'New Zealand', AU: 'Australia', GB: 'United Kingdom', US: 'United States' };
const formatLabel: Record<string, string> = { Csv: 'Insurer file (CSV)', AuMedicare: 'Medicare claim file (Australia)', UsX12837P: 'X12 837P (United States)' };
const kindLabel: Record<string, string> = { Government: 'Government', Insurer: 'Insurer', Accident: 'Accident scheme', Employer: 'Employer', Other: 'Other' };
const statusLabel: Record<string, string> = { Draft: 'Draft', Submitted: 'Sent', Paid: 'Paid', PartPaid: 'Part paid', Denied: 'Denied', Appealed: 'Appealed', WrittenOff: 'Written off', PatientPays: 'Patient pays', Open: 'Not claimed', Claimed: 'On a claim' };
const views: [string, string][] = [['draft', 'Drafts'], ['submitted', 'Waiting for payment'], ['denied', 'Denied'], ['closed', 'Closed'], ['all', 'All']];
const money = (v: number, c: string) => `${c} ${v.toFixed(2)}`;
const when = (iso: string) => new Date(iso).toLocaleString(uiLocale(), { day: '2-digit', month: '2-digit', year: 'numeric', timeZone: orgZone() });
const day = (d: string) => d.split('-').reverse().join('/');

/** Revenue cycle (0.60.0, ADR 0077): charges, claims and claim files by country, remittances, denials, ageing, payers, fees and settings. */
export default function Revenue() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['charges', 'Charges'], ['claims', 'Claims']];
  if (can(Perm.RcmClaim)) tabs.push(['files', 'Claim files']);
  tabs.push(['figures', 'Figures']);
  if (can(Perm.RcmManage)) tabs.push(['setup', 'Payers and fees'], ['settings', 'Settings']);
  const tab = params.get('tab') ?? 'charges';
  const current = tabs.some(([k]) => k === tab) ? tab : 'charges';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/revenue/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Revenue cycle')}</h1><p className="muted">{tx('Charges, claims to insurers and government payers by country, remittances and denials.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'charges' && <Charges meta={meta} />}
      {meta && current === 'claims' && <Claims meta={meta} />}
      {current === 'files' && <Files />}
      {current === 'figures' && <Figures />}
      {meta && current === 'setup' && <Setup meta={meta} onSaved={loadMeta} />}
      {current === 'settings' && <Settings />}
    </div>
  );
}

function Charges({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canCharge = can(Perm.RcmCharge) || can(Perm.RcmClaim);
  const [rows, setRows] = useState<Charge[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const load = useCallback(() => { setError(null); api<Charge[]>('/api/revenue/charges?open=true').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const remove = async (c: Charge) => { setError(null); try { await api(`/api/revenue/charges/${c.id}/remove`, { body: {} }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Charges not yet claimed')}</h2>{canCharge && meta.payers.length > 0 && <button className="btn" onClick={() => setAdding(true)}>{tx('Add charge')}</button>}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No charges waiting.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Charges')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Service')}</th><th>{tx('Payer')}</th><th>{tx('Amount')}</th><th>{tx('Filing limit')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((c) => (
              <tr key={c.id} className={c.filingWarning ? 'row-warn' : ''}>
                <td><strong>{c.patient}</strong></td>
                <td>{c.code} {c.description}<div className="small muted">{day(c.serviceDate)} · ×{c.units}{c.diagnoses ? ` · ${c.diagnoses}` : ''}{c.clinician ? ` · ${c.clinician}` : ''}</div></td>
                <td>{c.payer}<div className="small muted">{tx(countryLabel[c.country] ?? c.country)}</div></td>
                <td>{money(c.amount, c.currency)}</td>
                <td>{c.filingDaysLeft < 0 ? <span className="badge warn">{tx('Past the limit')}</span> : `${c.filingDaysLeft} ${tx('days left')}`}</td>
                <td className="actions">{canCharge && <button className="btn btn-link" onClick={() => remove(c)}>{tx('Remove charge')}</button>}</td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      ))}
      {adding && <ChargeForm meta={meta} onClose={() => setAdding(false)} onDone={() => { setAdding(false); load(); }} />}
    </section>
  );
}

function ChargeForm({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [payer, setPayer] = useState(meta.payers.find((p) => p.country === meta.country)?.id ?? meta.payers[0]?.id ?? '');
  const country = meta.payers.find((p) => p.id === payer)?.country ?? meta.country;
  const fees = meta.fees.filter((f) => f.country === country);
  const [fee, setFee] = useState('');
  const [date, setDate] = useState(todayIso());
  const [units, setUnits] = useState('1');
  const [dx, setDx] = useState('');
  const [clinician, setClinician] = useState('');
  const [provider, setProvider] = useState('');
  const [member, setMember] = useState('');
  const [error, setError] = useState<string | null>(null);
  const feeId = fees.some((f) => f.id === fee) ? fee : fees[0]?.id ?? '';
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    try { await api('/api/revenue/charges', { body: { patientId: patient.id, payerId: payer, feeId, serviceDate: date, units: Number(units), diagnoses: dx, clinician, providerNumber: provider, memberNumber: member } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Add charge')} onClose={onClose} wide>
      <PatientPicker value={patient} onChange={setPatient} />
      <div className="row">
        <label>{tx('Payer')}<select value={payer} onChange={(e) => setPayer(e.target.value)}>{meta.payers.map((p) => <option key={p.id} value={p.id}>{p.name} ({p.country})</option>)}</select></label>
        <label>{tx('Member number')}<input value={member} onChange={(e) => setMember(e.target.value)} maxLength={40} /></label>
      </div>
      <div className="row">
        <label>{tx('Item')}<select value={feeId} onChange={(e) => setFee(e.target.value)}>{fees.map((f) => <option key={f.id} value={f.id}>{f.codeSystem} {f.code} – {f.description} ({money(f.amount, f.currency)})</option>)}</select></label>
        <label>{tx('Units')}<input type="number" min={1} max={99} value={units} onChange={(e) => setUnits(e.target.value)} /></label>
        <label>{tx('Service date')}<input type="date" value={date} onChange={(e) => setDate(e.target.value)} /></label>
      </div>
      <label>{tx('Diagnosis codes (ICD-10, up to 4)')}<input value={dx} onChange={(e) => setDx(e.target.value)} maxLength={60} placeholder="K80.20, R10.1" /></label>
      <div className="row">
        <label>{tx('Clinician')}<input value={clinician} onChange={(e) => setClinician(e.target.value)} maxLength={150} /></label>
        <label>{tx('Provider number (NPI, Medicare provider number)')}<input value={provider} onChange={(e) => setProvider(e.target.value)} maxLength={20} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save charge')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

type Act = { kind: 'resubmit' | 'appeal' | 'writeoff' | 'patient' | 'view'; claim: Claim };

function Claims({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canClaim = can(Perm.RcmClaim);
  const [view, setView] = useState('draft');
  const [rows, setRows] = useState<Claim[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [sendPayer, setSendPayer] = useState(meta.payers[0]?.id ?? '');
  const [sent, setSent] = useState<{ batch: Batch | null; held: number; problems: string[] } | null>(null);
  const [remitting, setRemitting] = useState(false);
  const [act, setAct] = useState<Act | null>(null);
  const load = useCallback(() => { setError(null); api<Claim[]>(`/api/revenue/claims?view=${view}`).then(setRows).catch((e) => setError(errText(e))); }, [view]);
  useEffect(load, [load]);
  const make = async () => {
    setError(null); setMsg(null);
    try { const r = await api<{ made: number }>('/api/revenue/claims/make', { body: { payerId: null } }); setMsg(`${r.made} ${tx('claim(s) made from the waiting charges.')}`); setView('draft'); load(); } catch (e) { setError(errText(e)); }
  };
  const send = async () => {
    setError(null); setMsg(null); setSent(null);
    try { const r = await api<{ batch: Batch | null; held: number; problems: string[] }>(`/api/revenue/payers/${sendPayer}/submit`, { body: {} }); setSent(r); load(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <div className="row-between">
        <div className="row">{views.map(([k, t]) => <button key={k} className={`btn btn-small ${view === k ? '' : 'btn-light'}`} aria-pressed={view === k} onClick={() => setView(k)}>{tx(t)}</button>)}</div>
        {canClaim && <div className="row"><button className="btn btn-light" onClick={make}>{tx('Make claims')}</button><button className="btn btn-light" onClick={() => setRemitting(true)}>{tx('Read remittance')}</button></div>}
      </div>
      {canClaim && meta.payers.length > 0 && <div className="row">
        <label>{tx('Send drafts to')}<select aria-label={tx('Send drafts to')} value={sendPayer} onChange={(e) => setSendPayer(e.target.value)}>{meta.payers.map((p) => <option key={p.id} value={p.id}>{p.name} – {tx(formatLabel[p.format] ?? p.format)}</option>)}</select></label>
        <button className="btn" onClick={send}>{tx('Make claim file')}</button>
      </div>}
      {msg && <p className="ok">{msg}</p>}
      {sent && <div className="stack">
        {sent.batch && <div className="row"><p className="ok">{tx('Claim file')} {sent.batch.number}: {sent.batch.claims} {tx('claim(s)')}</p><ExportButton label={tx('Download claim file')} path={`/api/revenue/batches/${sent.batch.id}/download`} body={{}} /></div>}
        {sent.problems.length > 0 && <div className="error" role="alert">{sent.held > 0 ? `${sent.held} ${tx('claim(s) held back:')}` : tx('Not sent:')}<ul>{sent.problems.map((p) => <li key={p}>{p}</li>)}</ul></div>}
      </div>}
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No claims here.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Claims')}>
          <table className="results">
            <thead><tr><th>{tx('Claim')}</th><th>{tx('Payer')}</th><th>{tx('Status')}</th><th>{tx('Total')}</th><th>{tx('Outstanding')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((c) => (
              <tr key={c.id} className={c.problems.length > 0 || c.status === 'Denied' ? 'row-warn' : ''}>
                <td><strong>{c.number}</strong> {c.patient}<div className="small muted">{c.lines.join(' · ')}</div>{c.problems.length > 0 && <div className="small warn-text">{c.problems.join(' ')}</div>}</td>
                <td>{c.payer}<div className="small muted">{tx(countryLabel[c.country] ?? c.country)}{c.memberNumber ? ` · ${c.memberNumber}` : ''}</div></td>
                <td>{tx(statusLabel[c.status] ?? c.status)}{c.submittedAt && <div className="small muted">{when(c.submittedAt)}</div>}{c.denialCode && <div className="small"><span className="badge warn">{c.denialCode}</span> {c.denialText}</div>}</td>
                <td>{money(c.total, c.currency)}{c.paid > 0 && <div className="small muted">{tx('paid')} {money(c.paid, c.currency)}</div>}</td>
                <td>{money(c.outstanding, c.currency)}</td>
                <td className="actions">
                  <button className="btn btn-link" onClick={() => setAct({ kind: 'view', claim: c })}>{tx('Details')}</button>
                  {canClaim && c.status === 'Denied' && <button className="btn btn-link" onClick={() => setAct({ kind: 'resubmit', claim: c })}>{tx('Correct and resend')}</button>}
                  {canClaim && (c.status === 'Denied' || c.status === 'PartPaid') && <button className="btn btn-link" onClick={() => setAct({ kind: 'appeal', claim: c })}>{tx('Appeal')}</button>}
                  {canClaim && ['Denied', 'PartPaid', 'Appealed'].includes(c.status) && <><button className="btn btn-link" onClick={() => setAct({ kind: 'writeoff', claim: c })}>{tx('Write off')}</button><button className="btn btn-link" onClick={() => setAct({ kind: 'patient', claim: c })}>{tx('Patient pays')}</button></>}
                </td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      ))}
      {remitting && <RemitForm onClose={() => setRemitting(false)} onDone={load} />}
      {act && <ClaimAction act={act} onClose={() => setAct(null)} onDone={() => { setAct(null); load(); }} />}
    </section>
  );
}

function RemitForm({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [text, setText] = useState('');
  const [result, setResult] = useState<{ paid: number; partPaid: number; denied: number; problems: string[] } | null>(null);
  const [error, setError] = useState<string | null>(null);
  const pick = async (f: File | undefined) => { if (f) setText(await f.text()); };
  const save = async () => {
    setError(null);
    try { setResult(await api('/api/revenue/remittance', { body: { text } })); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Read remittance')} onClose={onClose}>
      <p className="small muted">{tx('An X12 835 file, or CSV lines: claim number, amount paid, denial code (e.g. CL000012,0,CO-50).')}</p>
      <label>{tx('File')}<input type="file" accept=".835,.txt,.csv,.edi" onChange={(e) => pick(e.target.files?.[0])} /></label>
      <label>{tx('Or paste it')}<textarea value={text} onChange={(e) => setText(e.target.value)} rows={6} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      {result && <div className="stack"><p className="ok">{result.paid} {tx('paid')} · {result.partPaid} {tx('part paid')} · {result.denied} {tx('denied')}</p>{result.problems.length > 0 && <ul className="small">{result.problems.map((p) => <li key={p}>{p}</li>)}</ul>}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Read remittance')}</button><button className="btn btn-light" onClick={onClose}>{tx('Done')}</button></div>
    </Modal>
  );
}

function ClaimAction({ act, onClose, onDone }: { act: Act; onClose: () => void; onDone: () => void }) {
  const c = act.claim;
  const [member, setMember] = useState(c.memberNumber ?? '');
  const [dx, setDx] = useState('');
  const [text, setText] = useState('');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      const base = `/api/revenue/claims/${c.id}`;
      if (act.kind === 'resubmit') await api(`${base}/resubmit`, { body: { memberNumber: member, diagnoses: dx, note: text } });
      if (act.kind === 'appeal') await api(`${base}/appeal`, { body: { text } });
      if (act.kind === 'writeoff' || act.kind === 'patient') await api(`${base}/close`, { body: { patientPays: act.kind === 'patient', reason: text } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  const titles: Record<string, string> = { resubmit: 'Correct and resend', appeal: 'Appeal', writeoff: 'Write off', patient: 'Patient pays', view: 'Claim' };
  return (
    <Modal title={`${tx(titles[act.kind])} – ${c.number}`} onClose={onClose}>
      <p><strong>{c.patient}</strong> · {c.payer} · {money(c.total, c.currency)}{c.denialCode ? <><br /><span className="badge warn">{c.denialCode}</span> {c.denialText}</> : null}</p>
      {act.kind === 'view' && <div className="stack small"><ul>{c.lines.map((l) => <li key={l}>{l}</li>)}</ul>{c.notes && <p className="pre">{c.notes}</p>}<p className="muted">{tx('Sent')} {c.submissions} {tx('time(s)')}</p></div>}
      {act.kind === 'resubmit' && <>
        <label>{tx('Member number')}<input value={member} onChange={(e) => setMember(e.target.value)} maxLength={40} /></label>
        <label>{tx('Diagnosis codes (leave blank to keep)')}<input value={dx} onChange={(e) => setDx(e.target.value)} maxLength={60} /></label>
        <label>{tx('What was corrected')}<input value={text} onChange={(e) => setText(e.target.value)} maxLength={500} /></label>
      </>}
      {(act.kind === 'appeal' || act.kind === 'writeoff' || act.kind === 'patient') && <label>{act.kind === 'appeal' ? tx('Why the decision is wrong') : tx('Reason')}<textarea value={text} onChange={(e) => setText(e.target.value)} maxLength={act.kind === 'appeal' ? 1000 : 300} /></label>}
      {error && <div className="error" role="alert">{error}</div>}
      {act.kind !== 'view' && <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button></div>}
    </Modal>
  );
}

function Files() {
  const [rows, setRows] = useState<Batch[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Batch[]>('/api/revenue/batches').then(setRows).catch((e) => setError(errText(e))); }, []);
  return (
    <section className="card stack">
      <h2>{tx('Claim files')}</h2>
      <p className="small muted">{tx('Send each file through the payer\'s portal or your clearing house. Every download can be password-protected.')}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No claim files yet.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Claim files')}>
          <table className="results">
            <thead><tr><th>{tx('File')}</th><th>{tx('Payer')}</th><th>{tx('Claims')}</th><th>{tx('Total')}</th><th>{tx('Made')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((b) => <tr key={b.id}><td><strong>{b.number}</strong> <span className="small muted">{b.fileName}</span></td><td>{b.payer}<div className="small muted">{tx(formatLabel[b.format] ?? b.format)}</div></td><td>{b.claims}</td><td>{b.total.toFixed(2)}</td><td>{when(b.createdAt)}<div className="small muted">{b.createdBy}</div></td>
              <td className="actions"><ExportButton className="btn btn-link" label={tx('Download')} path={`/api/revenue/batches/${b.id}/download`} body={{}} /></td></tr>)}</tbody>
          </table>
        </div>
      ))}
    </section>
  );
}

function Figures() {
  const [from, setFrom] = useState(addDays(todayIso(), -89));
  const [to, setTo] = useState(todayIso());
  const [stats, setStats] = useState<Stats | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setError(null); api<Stats>(`/api/revenue/stats?from=${from}&to=${to}`).then(setStats).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <h2>{tx('Figures')}</h2>
      <div className="row">
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {stats && <>
        <p>{stats.charges}{' '}{tx('charges')} · {stats.claimsSubmitted}{' '}{tx('claims sent')} · {tx('billed')} {stats.billed.toFixed(2)} · {tx('collected')} {stats.collected.toFixed(2)} · {tx('outstanding now')} {stats.outstanding.toFixed(2)}</p>
        <p>{stats.denied}{' '}{tx('denied')}{stats.denialRate !== null ? ` (${stats.denialRate}%)` : ''}{stats.medianDaysToPay !== null ? ` · ${tx('median days to pay')} ${stats.medianDaysToPay}` : ''}</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Money owed by age')}>
          <table className="results">
            <thead><tr><th>{tx('Payer')}</th><th>{tx('0–30 days')}</th><th>{tx('31–60 days')}</th><th>{tx('61–90 days')}</th><th>{tx('Over 90 days')}</th><th>{tx('Total')}</th></tr></thead>
            <tbody>{stats.ageing.map((a) => <tr key={a.payer}><td>{a.payer} <span className="small muted">{a.currency}</span></td><td>{a.days0To30.toFixed(2)}</td><td>{a.days31To60.toFixed(2)}</td><td>{a.days61To90.toFixed(2)}</td><td>{a.over90.toFixed(2)}</td><td><strong>{a.total.toFixed(2)}</strong></td></tr>)}</tbody>
          </table>
        </div>
        {stats.topDenials.length > 0 && <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Denial reasons')}>
          <table className="results">
            <thead><tr><th>{tx('Denial code')}</th><th>{tx('Claims')}</th></tr></thead>
            <tbody>{stats.topDenials.map((d) => <tr key={d.key}><td>{d.key}</td><td>{d.value}</td></tr>)}</tbody>
          </table>
        </div>}
      </>}
    </section>
  );
}

function Setup({ meta, onSaved }: { meta: Meta; onSaved: () => void }) {
  const [payers, setPayers] = useState<Payer[] | null>(null);
  const [fees, setFees] = useState<Fee[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [editPayer, setEditPayer] = useState<Partial<Payer> | null>(null);
  const [editFee, setEditFee] = useState<Partial<Fee> | null>(null);
  const load = useCallback(() => {
    api<Payer[]>('/api/revenue/payers').then(setPayers).catch((e) => setError(errText(e)));
    api<Fee[]>('/api/revenue/fees').then(setFees).catch((e) => setError(errText(e)));
  }, []);
  useEffect(load, [load]);
  const done = () => { setEditPayer(null); setEditFee(null); load(); onSaved(); };
  return (
    <div className="stack-lg">
      {error && <div className="error" role="alert">{error}</div>}
      <section className="card stack">
        <div className="row-between"><h2>{tx('Payers')}</h2><button className="btn" onClick={() => setEditPayer({ country: meta.country, kind: 'Insurer', format: 'Csv', timelyFilingDays: 90, memberIsNationalId: false, isActive: true })}>{tx('Add payer')}</button></div>
        {payers && (payers.length === 0 ? <p className="muted">{tx('No payers yet.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Payers')}>
            <table className="results">
              <thead><tr><th>{tx('Payer')}</th><th>{tx('Country')}</th><th>{tx('Claim file')}</th><th>{tx('Filing limit')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{payers.map((p) => <tr key={p.id}><td><strong>{p.code}</strong> {p.name}{!p.isActive && <span className="badge off">{tx('Not in use')}</span>}<div className="small muted">{tx(kindLabel[p.kind] ?? p.kind)}{p.payerNumber ? ` · ${p.payerNumber}` : ''}</div></td><td>{tx(countryLabel[p.country] ?? p.country)}</td><td>{tx(formatLabel[p.format] ?? p.format)}</td><td>{p.timelyFilingDays} {tx('days')}</td><td className="actions"><button className="btn btn-link" onClick={() => setEditPayer(p)}>{tx('Edit payer')}</button></td></tr>)}</tbody>
            </table>
          </div>
        ))}
      </section>
      <section className="card stack">
        <div className="row-between"><h2>{tx('Fee schedules')}</h2><button className="btn" onClick={() => setEditFee({ country: meta.country, codeSystem: meta.country === 'AU' ? 'MBS' : meta.country === 'US' ? 'CPT' : meta.country, currency: meta.country === 'AU' ? 'AUD' : meta.country === 'US' ? 'USD' : meta.country === 'GB' ? 'GBP' : 'NZD', isActive: true })}>{tx('Add fee')}</button></div>
        {fees && (fees.length === 0 ? <p className="muted">{tx('No fees yet.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Fee schedules')}>
            <table className="results">
              <thead><tr><th>{tx('Item')}</th><th>{tx('Country')}</th><th>{tx('Amount')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{fees.map((f) => <tr key={f.id}><td><strong>{f.codeSystem} {f.code}</strong> {f.description}{!f.isActive && <span className="badge off">{tx('Not in use')}</span>}</td><td>{tx(countryLabel[f.country] ?? f.country)}</td><td>{money(f.amount, f.currency)}</td><td className="actions"><button className="btn btn-link" onClick={() => setEditFee(f)}>{tx('Edit fee')}</button></td></tr>)}</tbody>
            </table>
          </div>
        ))}
      </section>
      {editPayer && <PayerForm meta={meta} payer={editPayer} onClose={() => setEditPayer(null)} onDone={done} />}
      {editFee && <FeeForm meta={meta} fee={editFee} onClose={() => setEditFee(null)} onDone={done} />}
    </div>
  );
}

function PayerForm({ meta, payer, onClose, onDone }: { meta: Meta; payer: Partial<Payer>; onClose: () => void; onDone: () => void }) {
  const [p, setP] = useState(payer);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/revenue/payers', { body: { id: p.id ?? null, code: p.code ?? '', name: p.name ?? '', country: p.country ?? meta.country, kind: p.kind ?? 'Insurer', format: p.format ?? 'Csv', payerNumber: p.payerNumber ?? null, timelyFilingDays: Number(p.timelyFilingDays ?? 90), memberIsNationalId: p.memberIsNationalId ?? false, isActive: p.isActive ?? true } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={p.id ? tx('Edit payer') : tx('Add payer')} onClose={onClose}>
      <div className="row">
        <label>{tx('Code')}<input value={p.code ?? ''} onChange={(e) => setP((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
        <label>{tx('Name')}<input value={p.name ?? ''} onChange={(e) => setP((x) => ({ ...x, name: e.target.value }))} maxLength={150} /></label>
      </div>
      <div className="row">
        <label>{tx('Country')}<select value={p.country ?? meta.country} onChange={(e) => setP((x) => ({ ...x, country: e.target.value }))}>{meta.countries.map((c) => <option key={c} value={c}>{tx(countryLabel[c] ?? c)}</option>)}</select></label>
        <label>{tx('Kind')}<select value={p.kind ?? 'Insurer'} onChange={(e) => setP((x) => ({ ...x, kind: e.target.value }))}>{meta.kinds.map((k) => <option key={k} value={k}>{tx(kindLabel[k] ?? k)}</option>)}</select></label>
        <label>{tx('Claim file')}<select value={p.format ?? 'Csv'} onChange={(e) => setP((x) => ({ ...x, format: e.target.value }))}>{meta.formats.map((f) => <option key={f} value={f}>{tx(formatLabel[f] ?? f)}</option>)}</select></label>
      </div>
      <div className="row">
        <label>{tx('Payer ID (in claim files)')}<input value={p.payerNumber ?? ''} onChange={(e) => setP((x) => ({ ...x, payerNumber: e.target.value }))} maxLength={40} /></label>
        <label>{tx('Filing limit (days)')}<input type="number" min={7} max={730} value={p.timelyFilingDays ?? 90} onChange={(e) => setP((x) => ({ ...x, timelyFilingDays: Number(e.target.value) }))} /></label>
      </div>
      <label className="check"><input type="checkbox" checked={p.memberIsNationalId ?? false} onChange={(e) => setP((x) => ({ ...x, memberIsNationalId: e.target.checked }))} /> {tx('Member number is the national health number (checked)')}</label>
      <label className="check"><input type="checkbox" checked={p.isActive ?? true} onChange={(e) => setP((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save payer')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function FeeForm({ meta, fee, onClose, onDone }: { meta: Meta; fee: Partial<Fee>; onClose: () => void; onDone: () => void }) {
  const [f, setF] = useState(fee);
  const [amount, setAmount] = useState(fee.amount !== undefined ? String(fee.amount) : '');
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/revenue/fees', { body: { id: f.id ?? null, country: f.country ?? meta.country, codeSystem: f.codeSystem ?? 'LOCAL', code: f.code ?? '', description: f.description ?? '', amount: Number(amount), currency: f.currency ?? 'NZD', isActive: f.isActive ?? true } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={f.id ? tx('Edit fee') : tx('Add fee')} onClose={onClose}>
      <div className="row">
        <label>{tx('Country')}<select value={f.country ?? meta.country} onChange={(e) => setF((x) => ({ ...x, country: e.target.value }))}>{meta.countries.map((c) => <option key={c} value={c}>{tx(countryLabel[c] ?? c)}</option>)}</select></label>
        <label>{tx('Code system')}<select value={f.codeSystem ?? 'LOCAL'} onChange={(e) => setF((x) => ({ ...x, codeSystem: e.target.value }))}>{meta.codeSystems.map((c) => <option key={c} value={c}>{c}</option>)}</select></label>
        <label>{tx('Code')}<input value={f.code ?? ''} onChange={(e) => setF((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
      </div>
      <label>{tx('Description')}<input value={f.description ?? ''} onChange={(e) => setF((x) => ({ ...x, description: e.target.value }))} maxLength={200} /></label>
      <div className="row">
        <label>{tx('Amount')}<input type="number" min={0} step="0.01" value={amount} onChange={(e) => setAmount(e.target.value)} /></label>
        <label>{tx('Currency')}<select value={f.currency ?? 'NZD'} onChange={(e) => setF((x) => ({ ...x, currency: e.target.value }))}>{meta.currencies.map((c) => <option key={c} value={c}>{c}</option>)}</select></label>
      </div>
      <label className="check"><input type="checkbox" checked={f.isActive ?? true} onChange={(e) => setF((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save fee')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Settings() {
  const [name, setName] = useState('');
  const [number, setNumber] = useState('');
  const [taxId, setTaxId] = useState('');
  const [warn, setWarn] = useState('14');
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    api<{ billingName: string | null; billingNumber: string | null; taxId: string | null; filingWarnDays: number }>('/api/revenue/settings')
      .then((s) => { setName(s.billingName ?? ''); setNumber(s.billingNumber ?? ''); setTaxId(s.taxId ?? ''); setWarn(String(s.filingWarnDays)); })
      .catch((e) => setError(errText(e)));
  }, []);
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/revenue/settings', { method: 'PUT', body: { billingName: name, billingNumber: number, taxId, filingWarnDays: Number(warn) } }); setMsg(tx('Saved.')); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Settings')}</h2>
      <div className="row">
        <label>{tx('Billing name')}<input value={name} onChange={(e) => setName(e.target.value)} maxLength={150} /></label>
        <label>{tx('Billing number (US NPI, AU provider number)')}<input value={number} onChange={(e) => setNumber(e.target.value)} maxLength={20} /></label>
        <label>{tx('Tax ID (US EIN)')}<input value={taxId} onChange={(e) => setTaxId(e.target.value)} maxLength={20} /></label>
      </div>
      <label>{tx('Warn this many days before the filing limit')}<input type="number" min={1} max={90} value={warn} onChange={(e) => setWarn(e.target.value)} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok">{msg}</p>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save revenue settings')}</button></div>
    </section>
  );
}
