import { useEffect, useState } from 'react';
import { api, errText } from '../api';
import { PageTip, Tip } from '../components/Tip';
import { tx } from '../i18n';

type Conn = { name: string; where: string; whatIsSent: string; location: string; on: boolean };
type State = { strict: boolean; country: string; connections: Conn[] };

/**
 * Administration › Data residency (0.48.0, ADR 0065): every outside connection that is switched on – what it sends and where –
 * and the "keep patient information in this country" switch, which turns cloud AI and cloud speech services off.
 */
export default function DataResidency() {
  const [s, setS] = useState<State | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = () => api<State>('/api/admin/residency').then(setS).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);
  if (!s) return <div className="stack-lg"><h1>{tx('Data residency')}</h1>{error && <div className="error" role="alert">{error}</div>}</div>;
  const toggle = async (on: boolean) => { setError(null); try { await api('/api/admin/residency', { method: 'PUT', body: { strict: on } }); await load(); } catch (e) { setError(errText(e)); } };
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Data residency')}</h1><p className="muted">{tx('Where information leaves BrightPAS, what is sent and where it goes.')}</p></div>
      <PageTip id="admin-residency">{tx('Use this list for privacy impact assessments and government security reviews. Check each supplier\'s region in your contract.')}</PageTip>
      {error && <div className="error" role="alert">{error}</div>}
      <section className="card stack">
        <label htmlFor="residency-strict" className="switch-row narrow-row">
          <span>{tx('Keep patient information in {0}', s.country)}<Tip>{tx('When on, cloud AI and cloud speech services cannot be switched on or used. Your own servers still work.')}</Tip></span>
          <input id="residency-strict" type="checkbox" role="switch" className="switch" checked={s.strict} onChange={(e) => toggle(e.target.checked)} />
        </label>
      </section>
      <section className="card stack">
        <h2>{tx('Outside connections')}</h2>
        <div tabIndex={0} role="region" aria-label={tx('Outside connections')} className="table-wrap">
          <table>
            <thead><tr><th>{tx('Connection')}</th><th>{tx('Goes to')}</th><th>{tx('What is sent')}</th><th>{tx('Where it is kept')}</th></tr></thead>
            <tbody>{s.connections.map((c) => (
              <tr key={c.name}><td>{tx(c.name)}</td><td><code>{c.where}</code></td><td>{tx(c.whatIsSent)}</td><td>{tx(c.location)}</td></tr>
            ))}</tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
