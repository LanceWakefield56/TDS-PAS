import { useEffect, useState } from 'react';
import { api, errText } from '../api';
import ExportButton from '../components/ExportButton';
import { PageTip } from '../components/Tip';
import { tx } from '../i18n';

type Row = { id: string; title: string; how: string; owner: string; iso27001: string; nzism: string; ism: string; dspt: string; hipaa: string; status: 'ok' | 'warn' | 'fail' | 'info'; detail: string };
const frameworks: [keyof Row, string][] = [['iso27001', 'ISO/IEC 27001:2022'], ['nzism', 'NZISM'], ['ism', 'Australian ISM'], ['dspt', 'NHS DSPT'], ['hipaa', 'HIPAA']];

/** Administration › Compliance (0.50.0, ADR 0067): BrightPAS's controls mapped to the main security frameworks, with live status. */
export default function Compliance() {
  const [rows, setRows] = useState<Row[] | null>(null);
  const [country, setCountry] = useState('NZ');
  const [fw, setFw] = useState<keyof Row>('iso27001');
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    api<{ controls: Row[]; country: string }>('/api/admin/compliance').then((r) => {
      setRows(r.controls); setCountry(r.country);
      setFw(r.country === 'NZ' ? 'nzism' : r.country === 'AU' ? 'ism' : r.country === 'GB' ? 'dspt' : r.country === 'US' ? 'hipaa' : 'iso27001');
    }).catch((e) => setError(errText(e)));
  }, []);
  const label = (s: Row['status']) => s === 'ok' ? tx('In place') : s === 'warn' ? tx('Needs attention') : s === 'fail' ? tx('Not met') : tx('Check');
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Compliance')}</h1><p className="muted">{tx('How BrightPAS meets the security and privacy controls assessors ask about, and their state on this system now.')}</p></div>
      <PageTip id="admin-compliance">{tx('A starting point for your assessor, not a certificate. References are to areas of each framework; check them against the current versions. "Both" means BrightPAS provides it and your organisation must run it.')}</PageTip>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (
        <section className="card stack">
          <div className="row-between">
            <label htmlFor="fw" className="narrow-row">{tx('Framework')}
              <select id="fw" value={fw} onChange={(e) => setFw(e.target.value as keyof Row)}>
                {frameworks.map(([k, n]) => <option key={k} value={k}>{n}</option>)}
              </select>
            </label>
            <ExportButton label={tx('Download the controls map')} path="/api/admin/compliance/export" body={{}} />
          </div>
          <p className="muted">{tx('{0} controls; country {1}.', rows.length, country)} {tx('{0} in place, {1} need attention.', rows.filter((r) => r.status === 'ok').length, rows.filter((r) => r.status === 'warn' || r.status === 'fail').length)}</p>
          <div tabIndex={0} role="region" aria-label={tx('Controls map')} className="table-wrap">
            <table>
              <thead><tr><th>{tx('Control')}</th><th>{tx('How BrightPAS meets it')}</th><th>{tx('Who')}</th><th>{frameworks.find(([k]) => k === fw)?.[1]}</th><th>{tx('State now')}</th></tr></thead>
              <tbody>{rows.map((r) => (
                <tr key={r.id}>
                  <td><strong>{r.id}</strong> {tx(r.title)}</td><td>{tx(r.how)}</td><td>{tx(r.owner)}</td><td>{r[fw] as string}</td>
                  <td><span className={`badge ${r.status === 'ok' ? 'ok' : r.status === 'info' ? '' : 'warn'}`}>{label(r.status)}</span> {tx(r.detail)}</td>
                </tr>
              ))}</tbody>
            </table>
          </div>
        </section>
      )}
    </div>
  );
}
