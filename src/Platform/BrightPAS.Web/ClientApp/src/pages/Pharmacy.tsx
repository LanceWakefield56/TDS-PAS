import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { addDays, api, errText, formatDate, PatientSummary, Perm, todayIso } from '../api';
import { useSession } from '../App';
import Modal from '../components/Modal';
import PatientPicker from '../components/PatientPicker';
import { orgZone, tx, uiLocale } from '../i18n';

type ItemMeta = { id: string; code: string; name: string; strength: string | null; form: string | null; unit: string; isControlled: boolean };
type LocMeta = { id: string; code: string; name: string; kind: string };
type Meta = { items: ItemMeta[]; locations: LocMeta[]; sources: string[]; kinds: string[]; requireCheck: boolean; expiryWarnDays: number };
type Req = { id: string; number: string; patientId: string; patient: string; nhi: string | null; itemId: string; item: string; isControlled: boolean; quantity: number; unit: string; directions: string | null; source: string; urgent: boolean; status: string; requestedAt: string; requestedBy: string; waitingMinutes: number; late: boolean; checkedBy: string | null; checkNote: string | null; dispensedBy: string | null; witness: string | null; inStock: number };
type Batch = { batchId: string; batchNumber: string; expiry: string; quantity: number; expired: boolean; expiringSoon: boolean };
type Stock = { itemId: string; code: string; name: string; strength: string | null; unit: string; isControlled: boolean; reorderLevel: number; locationId: string; location: string; quantity: number; belowReorder: boolean; hasExpired: boolean; hasExpiringSoon: boolean; batches: Batch[] };
type Alert = { kind: string; itemId: string; item: string; location: string; detail: string };
type Line = { at: string; kind: string; batchNumber: string; in: number; out: number; balance: number; by: string; witness: string | null; patient: string | null; reference: string | null; note: string | null };
type Stats = { requests: number; dispensed: number; rejected: number; cancelled: number; urgent: number; medianTurnaroundMinutes: number | null; lateCount: number; unitsWasted: number; unitsReceived: number; bySource: { key: string; value: number }[]; topItems: { key: string; value: number }[] };
type Item = { id: string; code: string; name: string; form: string | null; strength: string | null; unit: string; packSize: number; isControlled: boolean; reorderLevel: number; medicineId: string | null; isActive: boolean };
type Loc = { id: string; code: string; name: string; kind: string; siteId: string | null; isActive: boolean };

const sourceLabel: Record<string, string> = { Ward: 'Ward', Discharge: 'Discharge', Outpatient: 'Outpatient clinic', Emergency: 'Emergency department', Theatre: 'Theatre', Other: 'Other' };
const statusLabel: Record<string, string> = { Requested: 'Waiting for check', Checked: 'Checked – to dispense', Dispensed: 'Ready to collect', Collected: 'Collected', Rejected: 'Not approved', Cancelled: 'Cancelled' };
const kindLabel: Record<string, string> = { Pharmacy: 'Pharmacy store', Ward: 'Ward', Theatre: 'Theatre', Clinic: 'Clinic', Other: 'Other' };
const moveLabel: Record<string, string> = { Receive: 'Received', Transfer: 'Moved', Dispense: 'Dispensed', Waste: 'Wasted', AdjustUp: 'Count (more)', AdjustDown: 'Count (fewer)' };
const when = (iso: string) => new Date(iso).toLocaleString(uiLocale(), { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit', hour12: false, timeZone: orgZone() });
const label = (i: { name: string; strength: string | null }) => (i.strength ? `${i.name} ${i.strength}` : i.name);

/** Pharmacy (0.57.0, ADR 0074): dispensing requests, stock by location and batch, controlled drug register, figures, items, locations and settings. */
export default function Pharmacy() {
  const { can } = useSession();
  const [params, setParams] = useSearchParams();
  const pharmacyStaff = can(Perm.PharmDispense) || can(Perm.PharmCheck) || can(Perm.PharmManage);
  const tabs: [string, string][] = [['requests', 'Requests'], ['stock', 'Stock']];
  if (pharmacyStaff) tabs.push(['register', 'Controlled drug register']);
  tabs.push(['figures', 'Figures']);
  if (can(Perm.PharmManage)) tabs.push(['setup', 'Items and locations'], ['settings', 'Settings']);
  const tab = params.get('tab') ?? 'requests';
  const current = tabs.some(([k]) => k === tab) ? tab : 'requests';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const loadMeta = useCallback(() => { api<Meta>('/api/pharmacy/meta').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(loadMeta, [loadMeta]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Pharmacy')}</h1><p className="muted">{tx('Medicine requests, pharmacist checks and dispensing, stock by location and batch, expiry and the controlled drug register.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'requests' && <Requests meta={meta} />}
      {meta && current === 'stock' && <StockTab meta={meta} />}
      {meta && current === 'register' && <Register meta={meta} />}
      {current === 'figures' && <Figures />}
      {current === 'setup' && <Setup onSaved={loadMeta} />}
      {current === 'settings' && <Settings onSaved={loadMeta} />}
    </div>
  );
}

type ReqAct = { kind: 'check' | 'dispense' | 'cancel'; req: Req };

function Requests({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const canAsk = can(Perm.PharmRequest) || can(Perm.PharmDispense) || can(Perm.PharmCheck) || can(Perm.PharmManage);
  const canDispense = can(Perm.PharmDispense) || can(Perm.PharmManage);
  const canCheck = can(Perm.PharmCheck);
  const [rows, setRows] = useState<Req[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [asking, setAsking] = useState(false);
  const [act, setAct] = useState<ReqAct | null>(null);
  const load = useCallback(() => { setError(null); api<Req[]>('/api/pharmacy/queue').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const collect = async (r: Req) => {
    setError(null);
    try { await api(`/api/pharmacy/requests/${r.id}/collect`, { body: {} }); load(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <div className="row-between"><h2>{tx('Requests')}</h2>{canAsk && meta.items.length > 0 && <button className="btn" onClick={() => setAsking(true)}>{tx('Ask for a medicine')}</button>}</div>
      <p className="small muted">{meta.requireCheck ? tx('A pharmacist checks each request before it is dispensed.') : tx('Pharmacist check before dispensing is off (Settings).')} {tx('Urgent requests are at the top.')}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (rows.length === 0 ? <p className="muted">{tx('No open requests.')}</p> : (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Pharmacy requests')}>
          <table className="results">
            <thead><tr><th>{tx('Patient')}</th><th>{tx('Medicine')}</th><th>{tx('From')}</th><th>{tx('Status')}</th><th>{tx('Waiting')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>{rows.map((r) => (
              <tr key={r.id} className={r.late ? 'row-warn' : ''}>
                <td><strong>{r.patient}</strong><div className="small muted">{r.number} · {r.nhi ?? tx('no NHI')}</div></td>
                <td>{r.item}{r.isControlled && <span className="badge warn">{tx('Controlled')}</span>}<div className="small muted">{r.quantity} {r.unit}{r.directions ? ` · ${r.directions}` : ''}</div>{r.inStock < r.quantity && (r.status === 'Requested' || r.status === 'Checked') && <div className="small">{tx('Not enough in stock')}: {r.inStock}</div>}</td>
                <td>{tx(sourceLabel[r.source] ?? r.source)}{r.urgent && <div><span className="badge warn">{tx('Urgent')}</span></div>}<div className="small muted">{r.requestedBy}</div></td>
                <td>{tx(statusLabel[r.status] ?? r.status)}{r.checkedBy && <div className="small muted">{tx('Checked by')} {r.checkedBy}{r.checkNote ? `: ${r.checkNote}` : ''}</div>}{r.dispensedBy && <div className="small muted">{tx('Dispensed by')} {r.dispensedBy}{r.witness ? ` / ${r.witness}` : ''}</div>}</td>
                <td>{r.waitingMinutes} {tx('min')}<div className="small muted">{when(r.requestedAt)}</div></td>
                <td className="actions">
                  {canCheck && r.status === 'Requested' && <button className="btn btn-link" onClick={() => setAct({ kind: 'check', req: r })}>{tx('Check')}</button>}
                  {canDispense && (r.status === 'Checked' || (r.status === 'Requested' && !meta.requireCheck)) && <button className="btn btn-link" onClick={() => setAct({ kind: 'dispense', req: r })}>{tx('Dispense')}</button>}
                  {canAsk && r.status === 'Dispensed' && <button className="btn btn-link" onClick={() => collect(r)}>{tx('Collected')}</button>}
                  {canAsk && (r.status === 'Requested' || r.status === 'Checked') && <button className="btn btn-link" onClick={() => setAct({ kind: 'cancel', req: r })}>{tx('Cancel request')}</button>}
                </td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      ))}
      {asking && <Ask meta={meta} onClose={() => setAsking(false)} onDone={() => { setAsking(false); load(); }} />}
      {act && <ReqAction act={act} onClose={() => setAct(null)} onDone={() => { setAct(null); load(); }} />}
    </section>
  );
}

function Ask({ meta, onClose, onDone }: { meta: Meta; onClose: () => void; onDone: () => void }) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  const [item, setItem] = useState(meta.items[0]?.id ?? '');
  const [qty, setQty] = useState('1');
  const [directions, setDirections] = useState('');
  const [source, setSource] = useState('Ward');
  const [urgent, setUrgent] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    if (!patient) { setError(tx('Choose the patient.')); return; }
    try { await api('/api/pharmacy/requests', { body: { patientId: patient.id, itemId: item, quantity: Number(qty), directions, source, urgent, locationId: null } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={tx('Ask for a medicine')} onClose={onClose}>
      <PatientPicker value={patient} onChange={setPatient} />
      <label>{tx('Medicine')}<select value={item} onChange={(e) => setItem(e.target.value)}>{meta.items.map((i) => <option key={i.id} value={i.id}>{label(i)} ({i.unit}){i.isControlled ? ` – ${tx('controlled')}` : ''}</option>)}</select></label>
      <label>{tx('How many')}<input type="number" min={1} value={qty} onChange={(e) => setQty(e.target.value)} /></label>
      <label>{tx('Directions')}<input value={directions} onChange={(e) => setDirections(e.target.value)} maxLength={300} placeholder={tx('e.g. 1 tablet twice a day for 5 days')} /></label>
      <label>{tx('Comes from')}<select value={source} onChange={(e) => setSource(e.target.value)}>{meta.sources.map((s) => <option key={s} value={s}>{tx(sourceLabel[s] ?? s)}</option>)}</select></label>
      <label className="check"><input type="checkbox" checked={urgent} onChange={(e) => setUrgent(e.target.checked)} /> {tx('Urgent')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Send request')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function ReqAction({ act, onClose, onDone }: { act: ReqAct; onClose: () => void; onDone: () => void }) {
  const [approve, setApprove] = useState(true);
  const [note, setNote] = useState('');
  const [witness, setWitness] = useState('');
  const [error, setError] = useState<string | null>(null);
  const r = act.req;
  const save = async () => {
    setError(null);
    try {
      if (act.kind === 'check') await api(`/api/pharmacy/requests/${r.id}/check`, { body: { approve, note } });
      if (act.kind === 'dispense') await api(`/api/pharmacy/requests/${r.id}/dispense`, { body: { witness: witness || null } });
      if (act.kind === 'cancel') await api(`/api/pharmacy/requests/${r.id}/cancel`, { body: { reason: note } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  const title = act.kind === 'check' ? tx('Check') : act.kind === 'dispense' ? tx('Dispense') : tx('Cancel request');
  return (
    <Modal title={`${title} – ${r.patient}`} onClose={onClose}>
      <p><strong>{r.item}</strong> · {r.quantity} {r.unit}{r.directions ? ` · ${r.directions}` : ''}</p>
      {act.kind === 'check' && <>
        <label className="check"><input type="radio" name="approve" checked={approve} onChange={() => setApprove(true)} /> {tx('Approve')}</label>
        <label className="check"><input type="radio" name="approve" checked={!approve} onChange={() => setApprove(false)} /> {tx('Do not approve')}</label>
        <label>{approve ? tx('Note (optional)') : tx('Reason')}<input value={note} onChange={(e) => setNote(e.target.value)} maxLength={300} /></label>
      </>}
      {act.kind === 'dispense' && <>
        <p className="small muted">{tx('Stock is taken from the batch that expires first.')}</p>
        {r.isControlled && <label>{tx('Witness (second person)')}<input value={witness} onChange={(e) => setWitness(e.target.value)} maxLength={100} /></label>}
      </>}
      {act.kind === 'cancel' && <label>{tx('Reason')}<input value={note} onChange={(e) => setNote(e.target.value)} maxLength={300} /></label>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

type StockAct = { kind: 'receive' } | { kind: 'transfer'; row?: Stock } | { kind: 'waste' | 'count'; row: Stock };

function StockTab({ meta }: { meta: Meta }) {
  const { can } = useSession();
  const staff = can(Perm.PharmDispense) || can(Perm.PharmManage);
  const [location, setLocation] = useState('');
  const [rows, setRows] = useState<Stock[] | null>(null);
  const [alerts, setAlerts] = useState<Alert[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [act, setAct] = useState<StockAct | null>(null);
  const load = useCallback(() => {
    setError(null);
    api<Stock[]>(`/api/pharmacy/stock${location ? `?location=${location}` : ''}`).then(setRows).catch((e) => setError(errText(e)));
    api<Alert[]>('/api/pharmacy/alerts').then(setAlerts).catch((e) => setError(errText(e)));
  }, [location]);
  useEffect(load, [load]);
  return (
    <div className="stack-lg">
      {alerts && alerts.length > 0 && (
        <section className="card stack">
          <h2>{tx('Stock alerts')}</h2>
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Stock alerts')}>
            <table className="results">
              <thead><tr><th>{tx('Alert')}</th><th>{tx('Medicine')}</th><th>{tx('Location')}</th><th>{tx('Detail')}</th></tr></thead>
              <tbody>{alerts.map((a, i) => <tr key={i} className={a.kind === 'Expired' ? 'row-warn' : ''}><td>{tx(a.kind === 'Reorder' ? 'Reorder' : a.kind === 'Expired' ? 'Expired' : 'Expiring soon')}</td><td>{a.item}</td><td>{a.location}</td><td>{a.detail}</td></tr>)}</tbody>
            </table>
          </div>
        </section>
      )}
      <section className="card stack">
        <div className="row-between">
          <h2>{tx('Stock on hand')}</h2>
          {staff && <div className="row"><button className="btn" onClick={() => setAct({ kind: 'receive' })}>{tx('Receive stock')}</button><button className="btn btn-light" onClick={() => setAct({ kind: 'transfer' })}>{tx('Move stock')}</button></div>}
        </div>
        <label>{tx('Location')}<select value={location} onChange={(e) => setLocation(e.target.value)}><option value="">{tx('All locations')}</option>{meta.locations.map((l) => <option key={l.id} value={l.id}>{l.name}</option>)}</select></label>
        {error && <div className="error" role="alert">{error}</div>}
        {rows && (rows.length === 0 ? <p className="muted">{tx('No stock recorded.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Stock on hand')}>
            <table className="results">
              <thead><tr><th>{tx('Medicine')}</th><th>{tx('Location')}</th><th>{tx('On hand')}</th><th>{tx('Batches')}</th>{staff && <th>{tx('Actions')}</th>}</tr></thead>
              <tbody>{rows.map((r) => (
                <tr key={`${r.itemId}-${r.locationId}`} className={r.belowReorder || r.hasExpired ? 'row-warn' : ''}>
                  <td><strong>{label(r)}</strong>{r.isControlled && <span className="badge warn">{tx('Controlled')}</span>}<div className="small muted">{r.code}</div></td>
                  <td>{r.location}</td>
                  <td>{r.quantity} {r.unit}{r.belowReorder && <div className="small">{tx('Reorder at')} {r.reorderLevel}</div>}</td>
                  <td>{r.batches.map((b) => <div key={b.batchId} className="small">{b.batchNumber} · {tx('exp.')} {formatDate(b.expiry)} · {b.quantity}{b.expired ? ` – ${tx('expired')}` : b.expiringSoon ? ` – ${tx('expiring soon')}` : ''}</div>)}</td>
                  {staff && <td className="actions">{r.quantity > 0 && <>
                    <button className="btn btn-link" onClick={() => setAct({ kind: 'transfer', row: r })}>{tx('Move')}</button>
                    <button className="btn btn-link" onClick={() => setAct({ kind: 'waste', row: r })}>{tx('Waste')}</button>
                    <button className="btn btn-link" onClick={() => setAct({ kind: 'count', row: r })}>{tx('Count')}</button>
                  </>}</td>}
                </tr>
              ))}</tbody>
            </table>
          </div>
        ))}
      </section>
      {act && <StockAction meta={meta} act={act} onClose={() => setAct(null)} onDone={() => { setAct(null); load(); }} />}
    </div>
  );
}

function StockAction({ meta, act, onClose, onDone }: { meta: Meta; act: StockAct; onClose: () => void; onDone: () => void }) {
  const row = act.kind === 'receive' ? undefined : act.row;
  const store = meta.locations.find((l) => l.kind === 'Pharmacy');
  const [item, setItem] = useState(row?.itemId ?? meta.items[0]?.id ?? '');
  const [loc, setLoc] = useState(row?.locationId ?? store?.id ?? meta.locations[0]?.id ?? '');
  const [to, setTo] = useState(meta.locations.find((l) => l.id !== (row?.locationId ?? store?.id))?.id ?? '');
  const [batch, setBatch] = useState(row?.batches[0]?.batchId ?? '');
  const [batchNo, setBatchNo] = useState('');
  const [expiry, setExpiry] = useState(addDays(todayIso(), 365));
  const [qty, setQty] = useState('');
  const [supplier, setSupplier] = useState('');
  const [reason, setReason] = useState('');
  const [witness, setWitness] = useState('');
  const [error, setError] = useState<string | null>(null);
  const controlled = meta.items.find((i) => i.id === item)?.isControlled ?? row?.isControlled ?? false;
  const save = async () => {
    setError(null);
    try {
      const w = witness || null;
      if (act.kind === 'receive') await api('/api/pharmacy/stock/receive', { body: { itemId: item, locationId: loc, batchNumber: batchNo, expiry, quantity: Number(qty), supplier, witness: w } });
      if (act.kind === 'transfer') await api('/api/pharmacy/stock/transfer', { body: { itemId: item, fromLocationId: loc, toLocationId: to, quantity: Number(qty), batchId: null, witness: w, note: reason } });
      if (act.kind === 'waste') await api('/api/pharmacy/stock/waste', { body: { locationId: loc, batchId: batch, quantity: Number(qty), reason, witness: w } });
      if (act.kind === 'count') await api('/api/pharmacy/stock/count', { body: { locationId: loc, batchId: batch, counted: Number(qty), reason, witness: w } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  const title = act.kind === 'receive' ? tx('Receive stock') : act.kind === 'transfer' ? tx('Move stock') : act.kind === 'waste' ? tx('Waste') : tx('Count');
  return (
    <Modal title={row ? `${title} – ${label(row)}` : title} onClose={onClose}>
      {!row && <label>{tx('Medicine')}<select value={item} onChange={(e) => setItem(e.target.value)}>{meta.items.map((i) => <option key={i.id} value={i.id}>{label(i)} ({i.unit})</option>)}</select></label>}
      {!row && <label>{act.kind === 'receive' ? tx('Into') : tx('From')}<select value={loc} onChange={(e) => setLoc(e.target.value)}>{meta.locations.map((l) => <option key={l.id} value={l.id}>{l.name}</option>)}</select></label>}
      {act.kind === 'transfer' && <label>{tx('To')}<select value={to} onChange={(e) => setTo(e.target.value)}>{meta.locations.filter((l) => l.id !== loc).map((l) => <option key={l.id} value={l.id}>{l.name}</option>)}</select></label>}
      {act.kind === 'receive' && <>
        <label>{tx('Batch number')}<input value={batchNo} onChange={(e) => setBatchNo(e.target.value)} maxLength={50} /></label>
        <label>{tx('Expiry date')}<input type="date" value={expiry} onChange={(e) => setExpiry(e.target.value)} /></label>
        <label>{tx('Supplier or order number')}<input value={supplier} onChange={(e) => setSupplier(e.target.value)} maxLength={100} /></label>
      </>}
      {(act.kind === 'waste' || act.kind === 'count') && row && <label>{tx('Batch')}<select value={batch} onChange={(e) => setBatch(e.target.value)}>{row.batches.map((b) => <option key={b.batchId} value={b.batchId}>{b.batchNumber} · {formatDate(b.expiry)} · {b.quantity}</option>)}</select></label>}
      <label>{act.kind === 'count' ? tx('Number counted') : tx('How many')}<input type="number" min={0} value={qty} onChange={(e) => setQty(e.target.value)} /></label>
      {(act.kind === 'waste' || act.kind === 'count' || act.kind === 'transfer') && <label>{act.kind === 'transfer' ? tx('Note') : tx('Reason')}<input value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></label>}
      {controlled && <label>{tx('Witness (second person)')}<input value={witness} onChange={(e) => setWitness(e.target.value)} maxLength={100} /></label>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save')}</button><button className="btn btn-light" onClick={onClose}>{tx('Close')}</button></div>
    </Modal>
  );
}

function Register({ meta }: { meta: Meta }) {
  const cds = meta.items.filter((i) => i.isControlled);
  const [item, setItem] = useState(cds[0]?.id ?? '');
  const [loc, setLoc] = useState(meta.locations[0]?.id ?? '');
  const [from, setFrom] = useState(addDays(todayIso(), -29));
  const [to, setTo] = useState(todayIso());
  const [rows, setRows] = useState<Line[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    if (!item || !loc) return;
    setError(null);
    api<Line[]>(`/api/pharmacy/register?item=${item}&location=${loc}&from=${from}&to=${to}`).then(setRows).catch((e) => setError(errText(e)));
  }, [item, loc, from, to]);
  return (
    <section className="card stack">
      <h2>{tx('Controlled drug register')}</h2>
      {cds.length === 0 ? <p className="muted">{tx('No controlled drugs in the stock list.')}</p> : <>
        <div className="row">
          <label>{tx('Medicine')}<select value={item} onChange={(e) => setItem(e.target.value)}>{cds.map((i) => <option key={i.id} value={i.id}>{label(i)}</option>)}</select></label>
          <label>{tx('Location')}<select value={loc} onChange={(e) => setLoc(e.target.value)}>{meta.locations.map((l) => <option key={l.id} value={l.id}>{l.name}</option>)}</select></label>
          <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
          <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
        </div>
        {error && <div className="error" role="alert">{error}</div>}
        {rows && (rows.length === 0 ? <p className="muted">{tx('No entries in this period.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Controlled drug register')}>
            <table className="results">
              <thead><tr><th>{tx('When')}</th><th>{tx('What')}</th><th>{tx('Batch')}</th><th>{tx('In')}</th><th>{tx('Out')}</th><th>{tx('Balance')}</th><th>{tx('By / witness')}</th><th>{tx('Patient or note')}</th></tr></thead>
              <tbody>{rows.map((l, i) => (
                <tr key={i}><td>{when(l.at)}</td><td>{tx(moveLabel[l.kind] ?? l.kind)}</td><td>{l.batchNumber}</td><td>{l.in || ''}</td><td>{l.out || ''}</td><td><strong>{l.balance}</strong></td><td>{l.by}{l.witness ? ` / ${l.witness}` : ''}</td><td>{l.patient ?? ''}{l.reference ? ` ${l.reference}` : ''}{l.note ? ` ${l.note}` : ''}</td></tr>
              ))}</tbody>
            </table>
          </div>
        ))}
      </>}
    </section>
  );
}

function Figures() {
  const [from, setFrom] = useState(addDays(todayIso(), -29));
  const [to, setTo] = useState(todayIso());
  const [stats, setStats] = useState<Stats | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { setError(null); api<Stats>(`/api/pharmacy/stats?from=${from}&to=${to}`).then(setStats).catch((e) => setError(errText(e))); }, [from, to]);
  return (
    <section className="card stack">
      <h2>{tx('Figures')}</h2>
      <div className="row">
        <label>{tx('From')}<input type="date" value={from} onChange={(e) => setFrom(e.target.value)} /></label>
        <label>{tx('To')}<input type="date" value={to} onChange={(e) => setTo(e.target.value)} /></label>
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      {stats && <>
        <p>{stats.requests}{' '}{tx('requests')} · {stats.dispensed}{' '}{tx('dispensed')} · {stats.rejected}{' '}{tx('not approved')} · {stats.cancelled}{' '}{tx('cancelled')} · {stats.urgent}{' '}{tx('urgent')}</p>
        <p>{stats.medianTurnaroundMinutes !== null ? `${tx('Median time to dispense')} ${stats.medianTurnaroundMinutes} ${tx('min')} · ` : ''}{stats.lateCount}{' '}{tx('over the target')} · {stats.unitsReceived}{' '}{tx('units received')} · {stats.unitsWasted}{' '}{tx('units wasted')}</p>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Most dispensed')}>
          <table className="results">
            <thead><tr><th>{tx('Most dispensed')}</th><th>{tx('Requests')}</th></tr></thead>
            <tbody>{stats.topItems.map((o) => <tr key={o.key}><td>{o.key}</td><td>{o.value}</td></tr>)}</tbody>
          </table>
        </div>
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Requests by where they came from')}>
          <table className="results">
            <thead><tr><th>{tx('Came from')}</th><th>{tx('Requests')}</th></tr></thead>
            <tbody>{stats.bySource.map((o) => <tr key={o.key}><td>{tx(sourceLabel[o.key] ?? o.key)}</td><td>{o.value}</td></tr>)}</tbody>
          </table>
        </div>
      </>}
    </section>
  );
}

function Setup({ onSaved }: { onSaved: () => void }) {
  const [items, setItems] = useState<Item[] | null>(null);
  const [locs, setLocs] = useState<Loc[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [editItem, setEditItem] = useState<Partial<Item> | null>(null);
  const [editLoc, setEditLoc] = useState<Partial<Loc> | null>(null);
  const load = useCallback(() => {
    api<Item[]>('/api/pharmacy/items').then(setItems).catch((e) => setError(errText(e)));
    api<Loc[]>('/api/pharmacy/locations').then(setLocs).catch((e) => setError(errText(e)));
  }, []);
  useEffect(load, [load]);
  const done = () => { setEditItem(null); setEditLoc(null); load(); onSaved(); };
  return (
    <div className="stack-lg">
      {error && <div className="error" role="alert">{error}</div>}
      <section className="card stack">
        <div className="row-between"><h2>{tx('Locations')}</h2><button className="btn" onClick={() => setEditLoc({ kind: 'Ward', isActive: true })}>{tx('Add location')}</button></div>
        {locs && (locs.length === 0 ? <p className="muted">{tx('No locations yet. Add the pharmacy store first.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Locations')}>
            <table className="results">
              <thead><tr><th>{tx('Location')}</th><th>{tx('Kind')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{locs.map((l) => <tr key={l.id}><td><strong>{l.code}</strong> {l.name}{!l.isActive && <span className="badge off">{tx('Closed')}</span>}</td><td>{tx(kindLabel[l.kind] ?? l.kind)}</td><td className="actions"><button className="btn btn-link" onClick={() => setEditLoc(l)}>{tx('Edit location')}</button></td></tr>)}</tbody>
            </table>
          </div>
        ))}
      </section>
      <section className="card stack">
        <div className="row-between"><h2>{tx('Stock items')}</h2><button className="btn" onClick={() => setEditItem({ unit: 'tablet', packSize: 1, reorderLevel: 0, isControlled: false, isActive: true })}>{tx('Add item')}</button></div>
        {items && (items.length === 0 ? <p className="muted">{tx('No items yet.')}</p> : (
          <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Stock items')}>
            <table className="results">
              <thead><tr><th>{tx('Medicine')}</th><th>{tx('Unit')}</th><th>{tx('Reorder at')}</th><th>{tx('Actions')}</th></tr></thead>
              <tbody>{items.map((i) => <tr key={i.id}><td><strong>{i.code}</strong> {label(i)}{i.form ? ` (${i.form})` : ''}{i.isControlled && <span className="badge warn">{tx('Controlled')}</span>}{!i.isActive && <span className="badge off">{tx('Not in use')}</span>}</td><td>{i.unit} · {tx('pack of')} {i.packSize}</td><td>{i.reorderLevel || '—'}</td><td className="actions"><button className="btn btn-link" onClick={() => setEditItem(i)}>{tx('Edit item')}</button></td></tr>)}</tbody>
            </table>
          </div>
        ))}
      </section>
      {editItem && <ItemForm item={editItem} onClose={() => setEditItem(null)} onDone={done} />}
      {editLoc && <LocForm loc={editLoc} onClose={() => setEditLoc(null)} onDone={done} />}
    </div>
  );
}

function ItemForm({ item, onClose, onDone }: { item: Partial<Item>; onClose: () => void; onDone: () => void }) {
  const [i, setI] = useState(item);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try {
      await api('/api/pharmacy/items', { body: { id: i.id ?? null, code: i.code ?? '', name: i.name ?? '', form: i.form ?? null, strength: i.strength ?? null, unit: i.unit ?? '', packSize: Number(i.packSize ?? 1), isControlled: i.isControlled ?? false, reorderLevel: Number(i.reorderLevel ?? 0), medicineId: i.medicineId ?? null, isActive: i.isActive ?? true } });
      onDone();
    } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={i.id ? tx('Edit item') : tx('Add item')} onClose={onClose}>
      <label>{tx('Code')}<input value={i.code ?? ''} onChange={(e) => setI((x) => ({ ...x, code: e.target.value }))} maxLength={30} /></label>
      <label>{tx('Name')}<input value={i.name ?? ''} onChange={(e) => setI((x) => ({ ...x, name: e.target.value }))} maxLength={150} /></label>
      <div className="row">
        <label>{tx('Form')}<input value={i.form ?? ''} onChange={(e) => setI((x) => ({ ...x, form: e.target.value }))} maxLength={50} placeholder={tx('e.g. tablet, injection')} /></label>
        <label>{tx('Strength')}<input value={i.strength ?? ''} onChange={(e) => setI((x) => ({ ...x, strength: e.target.value }))} maxLength={50} placeholder="500 mg" /></label>
      </div>
      <div className="row">
        <label>{tx('One unit is')}<input value={i.unit ?? ''} onChange={(e) => setI((x) => ({ ...x, unit: e.target.value }))} maxLength={30} /></label>
        <label>{tx('Pack size')}<input type="number" min={1} value={i.packSize ?? 1} onChange={(e) => setI((x) => ({ ...x, packSize: Number(e.target.value) }))} /></label>
        <label>{tx('Reorder at (units)')}<input type="number" min={0} value={i.reorderLevel ?? 0} onChange={(e) => setI((x) => ({ ...x, reorderLevel: Number(e.target.value) }))} /></label>
      </div>
      <label className="check"><input type="checkbox" checked={i.isControlled ?? false} onChange={(e) => setI((x) => ({ ...x, isControlled: e.target.checked }))} /> {tx('Controlled drug (needs a witness and is in the register)')}</label>
      <label className="check"><input type="checkbox" checked={i.isActive ?? true} onChange={(e) => setI((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('In use')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save item')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function LocForm({ loc, onClose, onDone }: { loc: Partial<Loc>; onClose: () => void; onDone: () => void }) {
  const [l, setL] = useState(loc);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/pharmacy/locations', { body: { id: l.id ?? null, code: l.code ?? '', name: l.name ?? '', kind: l.kind ?? 'Ward', siteId: l.siteId ?? null, isActive: l.isActive ?? true } }); onDone(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={l.id ? tx('Edit location') : tx('Add location')} onClose={onClose}>
      <label>{tx('Code')}<input value={l.code ?? ''} onChange={(e) => setL((x) => ({ ...x, code: e.target.value }))} maxLength={20} /></label>
      <label>{tx('Name')}<input value={l.name ?? ''} onChange={(e) => setL((x) => ({ ...x, name: e.target.value }))} maxLength={100} /></label>
      <label>{tx('Kind')}<select value={l.kind ?? 'Ward'} onChange={(e) => setL((x) => ({ ...x, kind: e.target.value }))}>{Object.keys(kindLabel).map((k) => <option key={k} value={k}>{tx(kindLabel[k])}</option>)}</select></label>
      <label className="check"><input type="checkbox" checked={l.isActive ?? true} onChange={(e) => setL((x) => ({ ...x, isActive: e.target.checked }))} /> {tx('Open')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save location')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function Settings({ onSaved }: { onSaved: () => void }) {
  const [days, setDays] = useState('90');
  const [check, setCheck] = useState(true);
  const [target, setTarget] = useState('120');
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<{ expiryWarnDays: number; requireCheck: boolean; turnaroundMinutes: number }>('/api/pharmacy/settings').then((s) => { setDays(String(s.expiryWarnDays)); setCheck(s.requireCheck); setTarget(String(s.turnaroundMinutes)); }).catch((e) => setError(errText(e))); }, []);
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/pharmacy/settings', { method: 'PUT', body: { expiryWarnDays: Number(days), requireCheck: check, turnaroundMinutes: Number(target) } }); setMsg(tx('Saved.')); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Settings')}</h2>
      <label className="check"><input type="checkbox" checked={check} onChange={(e) => setCheck(e.target.checked)} /> {tx('A pharmacist must check each request before it is dispensed')}</label>
      <label>{tx('Flag batches expiring within (days)')}<input type="number" min={1} max={730} value={days} onChange={(e) => setDays(e.target.value)} /></label>
      <label>{tx('Dispense within (minutes) – urgent requests within a quarter of this')}<input type="number" min={10} max={2880} value={target} onChange={(e) => setTarget(e.target.value)} /></label>
      {error && <div className="error" role="alert">{error}</div>}
      {msg && <p className="ok">{msg}</p>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save pharmacy settings')}</button></div>
    </section>
  );
}
