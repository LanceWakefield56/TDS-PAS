import { useEffect, useState } from 'react';
import { api, errText, nzDateTime } from '../api';
import Modal from '../components/Modal';
import { PageTip, Tip } from '../components/Tip';
import { tx } from '../i18n';

type Client = { id: string; name: string; clientId: string; scopes: string; isActive: boolean; createdAt: string; createdBy: string; lastUsedAt: string | null; auth: string };
type State = { enabled: boolean; baseUrl: string; resources: string[]; clients: Client[] };

/**
 * Administration › FHIR access (0.47.0): switch the read-only FHIR R4 API on, and register the other systems that may use it
 * (SMART Backend Services – a signed key is preferred; a client secret is allowed). Each system gets only the scopes ticked here.
 */
export default function FhirAccess() {
  const [s, setS] = useState<State | null>(null);
  const [adding, setAdding] = useState(false);
  const [name, setName] = useState('');
  const [scopes, setScopes] = useState<string[]>(['Patient']);
  const [useSecret, setUseSecret] = useState(false);
  const [pem, setPem] = useState('');
  const [made, setMade] = useState<{ clientId: string; secret: string | null } | null>(null);
  const [error, setError] = useState<string | null>(null);

  const load = () => api<State>('/api/admin/fhir').then(setS).catch((e) => setError(errText(e)));
  useEffect(() => { load(); }, []);
  if (!s) return <div className="stack-lg"><h1>{tx('FHIR access')}</h1>{error && <div className="error" role="alert">{error}</div>}</div>;

  const toggle = async (on: boolean) => { setError(null); try { await api('/api/admin/fhir/enabled', { method: 'PUT', body: { enabled: on } }); await load(); } catch (e) { setError(errText(e)); } };
  const add = async () => {
    setError(null);
    try {
      const r = await api<{ clientId: string; secret: string | null }>('/api/admin/fhir/clients', { body: { name, scopes: scopes.map((x) => `system/${x}.read`).join(' '), publicKeyPem: useSecret ? null : pem, useSecret } });
      setMade(r); setAdding(false); setName(''); setPem(''); await load();
    } catch (e) { setError(errText(e)); }
  };
  const off = async (c: Client) => { setError(null); try { await api(`/api/admin/fhir/clients/${c.id}/off`, { body: {} }); await load(); } catch (e) { setError(errText(e)); } };

  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('FHIR access')}</h1><p className="muted">{tx('Let other health systems read patients, clinicians, places, allergies and appointments in the FHIR R4 standard.')}</p></div>
      <PageTip id="admin-fhir">{tx('Read-only. Each system signs in with SMART Backend Services and gets only what is ticked for it. Every patient it reads is in the audit log under its name. Agree the use with your privacy officer first.')}</PageTip>
      <section className="card stack">
        <label htmlFor="fhir-on" className="switch-row narrow-row">
          <span>{tx('FHIR API switched on')}<Tip>{tx('Off by default. When off, every FHIR address answers "not found".')}</Tip></span>
          <input id="fhir-on" type="checkbox" role="switch" className="switch" checked={s.enabled} onChange={(e) => toggle(e.target.checked)} />
        </label>
        <dl className="facts">
          <dt>{tx('FHIR address')}</dt><dd><code>{s.baseUrl}</code></dd>
          <dt>{tx('Token address')}</dt><dd><code>{s.baseUrl}/auth/token</code></dd>
          <dt>{tx('Offered')}</dt><dd>{s.resources.join(', ')}</dd>
        </dl>
      </section>
      <section className="card stack">
        <div className="row-between"><h2>{tx('Systems allowed')}</h2><button type="button" className="btn btn-light" onClick={() => { setMade(null); setAdding(true); }}>{tx('Add a system')}</button></div>
        {made && <div className="ok-text" role="status">{tx('Added. Client ID: {0}', made.clientId)}{made.secret && <> · {tx('Secret (shown once – copy it now):')} <code>{made.secret}</code></>}</div>}
        <div tabIndex={0} role="region" aria-label={tx('Systems allowed to use the FHIR API')} className="table-wrap">
          <table>
            <thead><tr><th>{tx('System')}</th><th>{tx('Client ID')}</th><th>{tx('May read')}</th><th>{tx('Signs in with')}</th><th>{tx('Last used')}</th><th></th></tr></thead>
            <tbody>{s.clients.map((c) => (
              <tr key={c.id} className={c.isActive ? '' : 'muted'}><td>{c.name}</td><td><code>{c.clientId}</code></td><td>{c.scopes.replace(/system\//g, '').replace(/\.read/g, '')}</td>
                <td>{c.auth === 'key' ? tx('Signed key') : tx('Client secret')}</td><td>{c.lastUsedAt ? nzDateTime(c.lastUsedAt) : '—'}</td>
                <td>{c.isActive ? <button type="button" className="btn btn-light btn-small" onClick={() => off(c)}>{tx('Switch off')}</button> : tx('Off')}</td></tr>
            ))}</tbody>
          </table>
        </div>
        {error && !adding && <div className="error" role="alert">{error}</div>}
      </section>
      {adding && (
        <Modal title={tx('Add a system')} onClose={() => setAdding(false)}>
          <div className="stack">
            <label>{tx('Name')}<input value={name} onChange={(e) => setName(e.target.value)} placeholder={tx('e.g. Regional health record')} /></label>
            <fieldset><legend>{tx('May read')}</legend>
              <div className="chips">{s.resources.map((r) => (
                <button type="button" key={r} className={`chip ${scopes.includes(r) ? 'on' : ''}`} aria-pressed={scopes.includes(r)} onClick={() => setScopes(scopes.includes(r) ? scopes.filter((x) => x !== r) : [...scopes, r])}>{r}</button>
              ))}</div>
            </fieldset>
            <label htmlFor="fhir-secret" className="switch-row"><span>{tx('Use a client secret instead of a signed key')}<Tip>{tx('A signed key (private_key_jwt) is safer: the secret never leaves the other system. Use a client secret only if the system cannot sign.')}</Tip></span>
              <input id="fhir-secret" type="checkbox" role="switch" className="switch" checked={useSecret} onChange={(e) => setUseSecret(e.target.checked)} /></label>
            {!useSecret && <label>{tx('Public key (PEM)')}<textarea rows={6} value={pem} onChange={(e) => setPem(e.target.value)} placeholder="-----BEGIN PUBLIC KEY-----" /></label>}
            {error && <div className="error" role="alert">{error}</div>}
            <div className="row"><button type="button" className="btn btn-primary" onClick={add}>{tx('Add system')}</button><button type="button" className="btn btn-light" onClick={() => setAdding(false)}>{tx('Cancel')}</button></div>
          </div>
        </Modal>
      )}
    </div>
  );
}
