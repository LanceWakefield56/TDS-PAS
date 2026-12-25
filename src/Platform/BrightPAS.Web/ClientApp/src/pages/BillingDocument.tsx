// One estimate or invoice: lines, payments, printing and status.
import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { api, errText, formatDate, money, PatientDetail, Perm, todayIso } from '../api';
import { useSession } from '../App';
import { docStatusClass, payerText, Totals } from './Billing';
import { InvoiceClaim, TakePayment } from './Claims';
import { InvoicePayOnline } from './Payments';
import Modal from '../components/Modal';
import { tx } from '../i18n';

interface Doc {
  id: string; kind: string; number: string | null; patientId: string; sourceEstimateId: string | null; payer: string; payerName: string | null; payerReference: string | null;
  surgeon: string | null; anaesthetist: string | null; status: string; gstPercent: number; createdAt: string; createdBy: string; issuedOn: string | null; dueOn: string | null;
  notes: string | null; voidReason: string | null; totals: Totals;
  lines: { sequence: number; code: string; description: string; quantity: number; unitPrice: number; gstApplicable: boolean; net: number }[];
  payments: { paidOn: string; amount: number; method: string; reference: string | null; recordedBy: string }[];
}

export default function BillingDocument() {
  const { id } = useParams();
  const navigate = useNavigate();
  const { can, writable, mod } = useSession();
  const [d, setD] = useState<Doc | null>(null);
  const [p, setP] = useState<PatientDetail | null>(null);
  const [settings, setSettings] = useState<{ gstNumber: string | null; bankAccount: string | null } | null>(null);
  const [pay, setPay] = useState({ paidOn: todayIso(), amount: '', method: 'Eftpos', reference: '' });
  const [error, setError] = useState<string | null>(null);
  const [credit, setCredit] = useState<{ amount: string; reason: string } | null>(null);
  const load = async () => {
    try { const x = await api<Doc>(`/api/billing/documents/${id}`); setD(x); setP(await api<PatientDetail>(`/api/patients/${x.patientId}`)); } catch (e) { setError(errText(e)); }
  };
  useEffect(() => { load(); api('/api/billing/settings').then(setSettings).catch(() => undefined); }, [id]); // eslint-disable-line react-hooks/exhaustive-deps
  const act = async (fn: () => Promise<unknown>) => { setError(null); try { await fn(); await load(); } catch (e) { setError(errText(e)); } };
  const status = (s: string, needReason = false) => act(async () => {
    const reason = needReason ? window.prompt('Reason?') : null;
    if (needReason && !reason) return;
    await api(`/api/billing/documents/${id}/status`, { body: { status: s, reason } });
  });
  if (!d) return error ? <p className="error">{error}</p> : <p>{tx('Loading…')}</p>;
  const manage = can(Perm.BillingManage) && writable('billing');
  const isInv = d.kind === 'Invoice';
  const address = p ? [p.addressLine1, p.addressLine2, p.suburb, p.city, p.postcode].filter(Boolean).join(', ') : '';
  return (
    <div className="stack-lg">
      <p className="no-print"><Link to="/billing">{tx('← Estimates & invoices')}</Link></p>
      {error && <p className="error" role="alert">{error}</p>}
      <section className="card stack">
        <div className="doc-head">
          <div><h1>{isInv ? (d.status === 'Draft' ? 'Draft invoice' : 'Tax invoice') : tx('Estimate')} {d.number ?? ''}</h1>
            <p className="muted">{tx('Tasman Day Surgery')}{settings?.gstNumber ? tx(' · GST number {0}', settings.gstNumber) : ''}</p>
            <span className={`pill ${docStatusClass(d.status)}`}>{d.status === 'PartPaid' ? tx('Part paid') : d.status}</span></div>
          <dl className="facts">
            <dt>{isInv ? tx('Invoice date') : tx('Date')}</dt><dd>{d.issuedOn ? formatDate(d.issuedOn) : '—'}</dd>
            <dt>{isInv ? tx('Due') : tx('Valid until')}</dt><dd>{d.dueOn ? formatDate(d.dueOn) : '—'}</dd>
            <dt>{tx('Payer')}</dt><dd>{payerText(d.payer, d.payerName)}{d.payerReference ? ` (${d.payerReference})` : ''}</dd>
          </dl>
        </div>
        {p && <div><strong>{p.givenNames} {p.familyName}</strong><div className="muted">{address || tx('No address recorded')}</div><div className="muted small">{tx('NHI')}{' '}{p.nhi ?? '—'} · {p.mrn}</div></div>}
        {(d.surgeon || d.anaesthetist) && <p className="muted">{d.surgeon && <>{tx('Surgeon:')}{' '}{d.surgeon}. </>}{d.anaesthetist && <>{tx('Anaesthetist:')}{' '}{d.anaesthetist}.</>}</p>}
        <table className="results compact">
          <thead><tr><th>{tx('Item')}</th><th className="money">{tx('Qty')}</th><th className="money">{tx('Price')}</th><th className="money">{tx('Amount excl GST')}</th></tr></thead>
          <tbody>{d.lines.map((l) => (
            <tr key={l.sequence}><td data-label="Item">{l.description}{!l.gstApplicable && <span className="muted small">{' '}{tx('(no GST)')}</span>}</td><td data-label="Qty" className="money">{l.quantity}</td>
              <td data-label="Price" className="money">{money(l.unitPrice)}</td><td data-label="Amount" className="money">{money(l.net)}</td></tr>
          ))}</tbody>
        </table>
        <table className="totals"><tbody>
          <tr><th scope="row">{tx('Subtotal')}</th><td className="money">{money(d.totals.subtotal)}</td></tr>
          <tr><th scope="row">{tx('GST')}{' '}{d.gstPercent}%</th><td className="money">{money(d.totals.gst)}</td></tr>
          <tr className="grand"><th scope="row">{tx('Total')}{isInv ? '' : tx(' (estimate)')}</th><td className="money">{money(d.totals.total)}</td></tr>
          {isInv && <tr><th scope="row">{tx('Paid')}</th><td className="money">{money(d.totals.paid)}</td></tr>}
          {isInv && <tr className="grand"><th scope="row">{tx('Balance owing')}</th><td className="money">{money(d.totals.balance)}</td></tr>}
        </tbody></table>
        {d.notes && <p>{d.notes}</p>}
        {isInv && settings?.bankAccount && <p className="small">{tx('Pay by internet banking to')}{' '}{settings.bankAccount}{tx(', reference')}{' '}{d.number ?? ''}.</p>}
        {!isInv && <p className="small muted">{tx('This is an estimate only. The final account may differ if the procedure changes.')}</p>}
        {d.voidReason && <p className="error">{tx('Void:')}{' '}{d.voidReason}</p>}
      </section>

      <section className="card no-print">
        <h2>{tx('Fee split (internal)')}</h2>
        <dl className="facts"><dt>{tx('Surgeon')}</dt><dd>{money(d.totals.surgeonShare)}</dd><dt>{tx('Anaesthetist')}</dt><dd>{money(d.totals.anaesthetistShare)}</dd><dt>{tx('Facility')}</dt><dd>{money(d.totals.facilityShare)}</dd></dl>
        <p className="hint">{tx('Excluding GST. Procedure fees only; facility fees and consumables go to the facility.')}</p>
      </section>

      {isInv && mod('claims') && <InvoiceClaim invoiceId={d.id} payer={d.payer} payerName={d.payerName} status={d.status} />}
      {isInv && mod('payments') && [Perm.OnlinePayView, Perm.OnlinePayManage].some(can) && d.payer === 'SelfFunded' && d.status !== 'Draft' && d.status !== 'Void' && <InvoicePayOnline invoiceId={d.id} status={d.status} onChange={() => void load()} />}
      {isInv && mod('claims') && can(Perm.PaymentsTake) && ['Issued', 'PartPaid', 'Paid'].includes(d.status) && <TakePayment invoiceId={d.id} balance={d.totals.balance} onPaid={() => void load()} />}

      {isInv && d.payments.length > 0 && (
        <section className="card"><h2>{tx('Payments')}</h2>
          <ul className="plain">{d.payments.map((x, i) => <li key={i}>{formatDate(x.paidOn)} · {money(x.amount)} · {x.method === 'CreditNote' ? tx('Credit note') : x.amount < 0 ? `Refund (${x.method})` : x.method}{x.reference ? ` · ${x.reference}` : ''} <span className="muted small">{tx('(recorded by')}{' '}{x.recordedBy})</span></li>)}</ul></section>
      )}

      {manage && (
        <section className="card no-print stack">
          <h2>{tx('Actions')}</h2>
          <div className="row">
            {d.status === 'Draft' && <button className="btn btn-primary" onClick={() => status('Issued')}>{isInv ? tx('Issue invoice') : tx('Issue estimate')}</button>}
            {!isInv && d.status === 'Issued' && <><button className="btn btn-light" onClick={() => status('Accepted')}>{tx('Patient accepted')}</button><button className="btn btn-light" onClick={() => status('Declined')}>{tx('Patient declined')}</button></>}
            {!isInv && ['Draft', 'Issued', 'Accepted'].includes(d.status) && <button className="btn btn-primary" onClick={() => act(async () => { const r = await api<{ id: string }>(`/api/billing/estimates/${id}/invoice`, { body: {} }); navigate(`/billing/${r.id}`); })}>{tx('Create invoice from estimate')}</button>}
            {(isInv ? ['Draft', 'Issued'] : ['Draft', 'Issued', 'Accepted']).includes(d.status) && d.payments.length === 0 && <button className="btn btn-link danger" onClick={() => status('Void', true)}>{tx('Void')}</button>}
            {isInv && ['Issued', 'PartPaid'].includes(d.status) && <button className="btn btn-light" onClick={() => setCredit({ amount: '', reason: '' })}>{tx('Credit note')}</button>}
            <button className="btn btn-light" onClick={() => window.print()}>{tx('Print')}</button>
          </div>
          {credit && (
            <Modal title={tx('Credit note')} onClose={() => setCredit(null)}>
              <div className="stack">
                <p className="hint">{tx('Takes money off this invoice without a payment (for example a goodwill discount or a fee charged in error). It is numbered and goes to Xero as a credit note.')}</p>
                <label>{tx('Amount (including GST)')}<input type="number" step="0.01" value={credit.amount} placeholder={String(d.totals.balance)} onChange={(e) => setCredit({ ...credit, amount: e.target.value })} /></label>
                <label>{tx('Why')}<input value={credit.reason} onChange={(e) => setCredit({ ...credit, reason: e.target.value })} /></label>
                <div className="row"><button className="btn btn-primary" onClick={() => { const c = credit; setCredit(null); void act(async () => { await api(`/api/billing/invoices/${id}/credit-note`, { body: { amount: Number(c.amount || d.totals.balance), reason: c.reason } }); }); }}>{tx('Make credit note')}</button><button className="btn btn-link" onClick={() => setCredit(null)}>{tx('Cancel')}</button></div>
              </div>
            </Modal>)}
          {isInv && ['Issued', 'PartPaid'].includes(d.status) && (
            <div className="form-grid">
              <label>{tx('Date paid')}<input type="date" value={pay.paidOn} onChange={(e) => setPay({ ...pay, paidOn: e.target.value })} /></label>
              <label>{tx('Amount')}<input type="number" step="0.01" value={pay.amount} onChange={(e) => setPay({ ...pay, amount: e.target.value })} placeholder={String(d.totals.balance)} /></label>
              <label>{tx('Method')}<select value={pay.method} onChange={(e) => setPay({ ...pay, method: e.target.value })}>{[['Eftpos', 'EFTPOS'], ['CreditCard', 'Credit card'], ['BankTransfer', 'Bank transfer'], ['Insurer', 'Insurer'], ['Acc', 'ACC'], ['Cash', 'Cash'], ['Other', 'Other']].map(([v, t]) => <option key={v} value={v}>{t}</option>)}</select></label>
              <label>{tx('Reference')}<input value={pay.reference} onChange={(e) => setPay({ ...pay, reference: e.target.value })} /></label>
              <div className="row"><button className="btn btn-primary" onClick={() => act(async () => { await api(`/api/billing/invoices/${id}/payments`, { body: { ...pay, amount: Number(pay.amount || d.totals.balance) } }); setPay({ ...pay, amount: '', reference: '' }); })}>{tx('Record payment')}</button></div>
            </div>
          )}
        </section>
      )}
    </div>
  );
}
