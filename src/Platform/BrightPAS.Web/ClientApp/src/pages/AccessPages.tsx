import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { api, errText, nzDateTime, Perm } from '../api';
import { useSession } from '../App';
import CardCheck from '../components/CardCheck';
import Modal from '../components/Modal';
import { makePasskey, passkeysSupported } from '../components/passkeys';
import { tx } from '../i18n';

// Security and access (0.86.0, ADR 0103): sign-in options (passkeys, smart cards, badge tap), cards and badges, privileged accounts,
// access reviews, auto-lock of unused accounts, user sync (SCIM) and encryption keys. Plus "My sign-in" for each person's passkeys.

function Tabs({ tabs, current, onPick }: { tabs: [string, string][]; current: string; onPick: (k: string) => void }) {
  return <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => onPick(k)}>{tx(t)}</button>)}</div>;
}

function Note({ error, msg }: { error: string | null; msg?: string | null }) {
  return <>{error && <div className="error" role="alert">{error}</div>}{msg && <p className="ok-text" role="status">{msg}</p>}</>;
}

function Table({ label, heads, children, empty }: { label: string; heads: string[]; children: ReactNode; empty: boolean }) {
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx(label)}>
      <table className="results"><thead><tr>{heads.map((h) => <th key={h}>{tx(h)}</th>)}</tr></thead>
        <tbody>{empty ? <tr><td colSpan={heads.length} className="muted">{tx('None yet.')}</td></tr> : children}</tbody></table>
    </div>
  );
}

const when = (d: string | null | undefined) => (d ? nzDateTime(d) : tx('never'));

export default function Access() {
  const { can } = useSession();
  const [tab, setTab] = useState('options');
  const manage = can(Perm.AccessManage);
  const review = manage || can(Perm.AccessReview);
  const tabs: [string, string][] = [['options', 'Sign-in options'], ['cards', 'Cards and badges'], ['privileged', 'Privileged accounts'], ['reviews', 'Access reviews'],
    ['unused', 'Unused accounts'], ['sync', 'User sync'], ['keys', 'Encryption keys']];
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Security and access')}</h1>
        <p className="muted">{tx('How staff sign in, who holds powerful access, regular checks that everyone still needs their access, and the keys that protect stored data.')}</p></div>
      <Tabs tabs={tabs} current={tab} onPick={setTab} />
      {tab === 'options' && <Options manage={manage} />}
      {tab === 'cards' && <Cards manage={manage} />}
      {tab === 'privileged' && <Privileged manage={manage} />}
      {tab === 'reviews' && <Reviews manage={manage} review={review} />}
      {tab === 'unused' && <Unused manage={manage} />}
      {tab === 'sync' && <Sync manage={manage} />}
      {tab === 'keys' && <Keys manage={manage} />}
    </div>
  );
}

// ================================================================== sign-in options
function Options({ manage }: { manage: boolean }) {
  const [s, setS] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  useEffect(() => { api('/api/access/settings').then(setS).catch((e) => setError(errText(e))); }, []);
  const save = async () => {
    setError(null); setMsg(null);
    try {
      await api('/api/access/settings', { method: 'PUT', body: { ...s, badgeShiftHours: Number(s.badgeShiftHours), autoLockDays: Number(s.autoLockDays), keyRotationDays: Number(s.keyRotationDays) } });
      setMsg(tx('Saved.'));
    } catch (e) { setError(errText(e)); }
  };
  if (!s) return <Note error={error} />;
  const tick = (k: string, label: string, hint: string) => (
    <label className="check"><input type="checkbox" disabled={!manage} checked={!!s[k]} onChange={(e) => setS({ ...s, [k]: e.target.checked })} /> {tx(label)}<span className="hint">{tx(hint)}</span></label>
  );
  return (
    <section className="card stack">
      <h2>{tx('Sign-in options')}</h2>
      <p className="muted">{tx('Password plus authenticator code always works. These extra ways are off until you turn them on.')}</p>
      {tick('passkeys', 'Passkeys', 'Sign in with a fingerprint, face or PIN on the phone or computer – nothing to type and nothing to phish. Each person adds their own under My sign-in.')}
      {tick('smartCard', 'Smart cards', 'Sign in with a staff smart card (certificate). The web server must ask for client certificates – see the installation guide.')}
      {tick('cardRevocationCheck', 'Check cards are not revoked', 'Recommended. Needs the server to reach your certificate authority\u2019s revocation list.')}
      {tick('badge', 'Badge tap-and-go', 'On site only: after a full sign-in once a shift, staff can tap their badge and type a short PIN to get back in quickly.')}
      <div className="row">
        <label>{tx('Badge works for (hours after a full sign-in)')}<input type="number" min={1} max={16} disabled={!manage} value={s.badgeShiftHours} onChange={(e) => setS({ ...s, badgeShiftHours: e.target.value })} /></label>
        <label>{tx('Lock accounts not used for (days, 0 = off)')}<input type="number" min={0} max={730} disabled={!manage} value={s.autoLockDays} onChange={(e) => setS({ ...s, autoLockDays: e.target.value })} /></label>
        <label>{tx('Change encryption keys every (days)')}<input type="number" min={7} max={365} disabled={!manage} value={s.keyRotationDays} onChange={(e) => setS({ ...s, keyRotationDays: e.target.value })} /></label>
      </div>
      <Note error={error} msg={msg} />
      {manage && <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save sign-in options')}</button></div>}
    </section>
  );
}

// ================================================================== cards and badges
function Cards({ manage }: { manage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [edit, setEdit] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/access/credentials').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const save = async () => {
    setError(null);
    try { await api('/api/access/credentials', { method: 'POST', body: edit }); setEdit(null); load(); } catch (e) { setError(errText(e)); }
  };
  const remove = async (id: string) => { try { await api(`/api/access/credentials/${id}`, { method: 'DELETE' }); load(); } catch (e) { setError(errText(e)); } };
  return (
    <section className="card stack">
      <h2>{tx('Smart cards and badges')}</h2>
      <p className="muted">{tx('Only a scrambled fingerprint of each card or badge is stored, never the number itself.')}</p>
      {manage && <div className="row"><button className="btn btn-primary" onClick={() => { setError(null); setEdit({ kind: 'badge', userName: '', value: '', pin: '', label: '' }); }}>{tx('Register a card or badge')}</button><CardCheck /></div>}
      {!edit && <Note error={error} />}
      <Table label="Cards and badges" heads={['Person', 'Kind', 'Ends in', 'Label', 'Added', 'Last used', '']} empty={!rows?.length}>
        {rows?.map((r) => (
          <tr key={r.id}><td>{r.displayName}<div className="muted small">{r.userName}</div></td><td>{tx(r.kind === 'card' ? 'Smart card' : 'Badge')}</td><td>…{r.hint}</td><td>{r.label}</td>
            <td>{nzDateTime(r.createdAt)}</td><td>{when(r.lastUsedAt)}</td>
            <td>{manage && <button className="btn btn-light btn-small" onClick={() => remove(r.id)}>{tx('Remove')}</button>}</td></tr>
        ))}
      </Table>
      {edit && (
        <Modal title={tx('Register a card or badge')} onClose={() => setEdit(null)}>
          <div className="stack">
            <label>{tx('Kind')}<select value={edit.kind} onChange={(e) => setEdit({ ...edit, kind: e.target.value })}><option value="badge">{tx('Badge')}</option><option value="card">{tx('Smart card')}</option></select></label>
            <label>{tx('Username')}<input value={edit.userName} onChange={(e) => setEdit({ ...edit, userName: e.target.value })} /></label>
            <label>{tx(edit.kind === 'card' ? 'Certificate thumbprint' : 'Badge number (tap the badge on the reader)')}<input type="password" autoComplete="off" value={edit.value} onChange={(e) => setEdit({ ...edit, value: e.target.value })} /></label>
            {edit.kind === 'badge' && <label>{tx('PIN (4 to 8 digits)')}<input type="password" inputMode="numeric" autoComplete="off" value={edit.pin} onChange={(e) => setEdit({ ...edit, pin: e.target.value })} /></label>}
            <label>{tx('Label (optional)')}<input value={edit.label} onChange={(e) => setEdit({ ...edit, label: e.target.value })} /></label>
            <Note error={error} />
            <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Register')}</button><button className="btn btn-light" onClick={() => setEdit(null)}>{tx('Cancel')}</button></div>
          </div>
        </Modal>
      )}
      <CardRoots manage={manage} />
    </section>
  );
}

/** 0.90: the card authorities (CA certificates) staff smart cards must be issued by. */
function CardRoots({ manage }: { manage: boolean }) {
  const [names, setNames] = useState<string[]>([]);
  const [pem, setPem] = useState('');
  const [editing, setEditing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api<{ names: string[] }>('/api/access/card-roots').then((r) => setNames(r.names)).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const save = async () => {
    setError(null); setMsg(null);
    try { const r = await api<{ names: string[] }>('/api/access/card-roots', { method: 'PUT', body: { pem } }); setNames(r.names); setEditing(false); setPem(''); setMsg(tx('Card authorities saved.')); } catch (e) { setError(errText(e)); }
  };
  return (
    <div className="stack">
      <h3>{tx('Card authority')}</h3>
      <p className="muted small">{names.length > 0 ? `${tx('Smart cards must be issued by:')} ${names.join(', ')}` : tx('Not set: cards must chain to a root this server already trusts.')}</p>
      {manage && <div className="row"><button className="btn btn-light" onClick={() => { setEditing(true); setError(null); }}>{tx('Set card authority')}</button></div>}
      {!editing && <Note error={error} msg={msg} />}
      {editing && (
        <Modal title={tx('Set card authority')} onClose={() => setEditing(false)}>
          <div className="stack">
            <label>{tx('The certificate authority that issues your staff cards (PEM text, -----BEGIN CERTIFICATE-----). Leave empty to use the server\'s own trusted roots.')}<textarea rows={8} value={pem} onChange={(e) => setPem(e.target.value)} /></label>
            <Note error={error} />
            <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save card authority')}</button><button className="btn btn-light" onClick={() => setEditing(false)}>{tx('Cancel')}</button></div>
          </div>
        </Modal>
      )}
    </div>
  );
}

// ================================================================== privileged accounts
function Privileged({ manage }: { manage: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/access/privileged').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const clear = async (u: string) => {
    try { const r = await api<{ removed: number }>(`/api/access/passkeys/${encodeURIComponent(u)}/clear`, { method: 'POST', body: {} }); setMsg(`${r.removed} ${tx('passkey(s) removed.')}`); load(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Privileged accounts')}</h2>
      <p className="muted">{tx('People who can change who can do what, switch modules, move the database or reach every hospital. Keep this list short and check it often.')}</p>
      <Note error={error} msg={msg} />
      <Table label="Privileged accounts" heads={['Person', 'Roles', 'Powers', 'Two-step', 'Passkeys', 'Last sign-in', '']} empty={!rows?.length}>
        {rows?.map((r) => (
          <tr key={r.userName}><td>{r.displayName}<div className="muted small">{r.userName}{!r.isActive && ` · ${tx('inactive')}`}</div></td>
            <td>{r.roles.join(', ')}</td><td className="small">{r.powers.join(', ')}</td>
            <td><span className={r.mfa ? 'pill green' : 'pill red'}>{tx(r.mfa ? 'Yes' : 'No')}</span></td><td>{r.passkeys}</td><td>{when(r.lastSignInAt)}</td>
            <td>{manage && r.passkeys > 0 && <button className="btn btn-light btn-small" onClick={() => clear(r.userName)}>{tx('Remove passkeys')}</button>}</td></tr>
        ))}
      </Table>
    </section>
  );
}

// ================================================================== access reviews
function Reviews({ manage, review }: { manage: boolean; review: boolean }) {
  const [rows, setRows] = useState<any[] | null>(null);
  const [open, setOpen] = useState<any>(null);
  const [items, setItems] = useState<any[] | null>(null);
  const [start, setStart] = useState<any>(null);
  const [decide, setDecide] = useState<any>(null);
  const [result, setResult] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>('/api/access/reviews').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const show = useCallback((r: any) => { setOpen(r); api<any[]>(`/api/access/reviews/${r.id}`).then(setItems).catch((e) => setError(errText(e))); }, []);
  const begin = async () => {
    setError(null);
    try { await api('/api/access/reviews', { method: 'POST', body: start }); setStart(null); load(); } catch (e) { setError(errText(e)); }
  };
  const save = async () => {
    setError(null);
    try { await api(`/api/access/reviews/${open.id}/decide`, { method: 'POST', body: decide }); setDecide(null); show(open); load(); } catch (e) { setError(errText(e)); }
  };
  const close = async () => {
    setError(null);
    try { setResult(await api(`/api/access/reviews/${open.id}/close`, { method: 'POST', body: {} })); load(); show({ ...open, status: 'Closed' }); } catch (e) { setError(errText(e)); }
  };
  const today = new Date(Date.now() + 14 * 86400000).toISOString().slice(0, 10);
  return (
    <section className="card stack">
      <h2>{tx('Access reviews')}</h2>
      <p className="muted">{tx('Every few months, managers confirm each person still needs their access. Closing a review carries out the decisions.')}</p>
      {manage && <div className="row"><button className="btn btn-primary" onClick={() => { setError(null); setStart({ name: '', scope: 'all', dueDate: today }); }}>{tx('Start a review')}</button></div>}
      {!start && !decide && <Note error={error} />}
      <Table label="Access reviews" heads={['Review', 'Name', 'Who', 'Due', 'Decided', 'Status', '']} empty={!rows?.length}>
        {rows?.map((r) => (
          <tr key={r.id}><td>{r.number}</td><td>{r.name}</td><td>{tx(r.scope === 'privileged' ? 'Privileged only' : 'Everyone')}</td><td>{r.dueDate}</td>
            <td>{r.decided} / {r.items}</td><td><span className={r.status === 'Open' ? 'pill amber' : 'pill green'}>{tx(r.status)}</span></td>
            <td><button className="btn btn-light btn-small" onClick={() => { setResult(null); show(r); }}>{tx('Open')}</button></td></tr>
        ))}
      </Table>
      {open && items && (
        <div className="stack">
          <h3>{open.number} · {open.name}</h3>
          {result && <div className="stack"><p className="ok-text" role="status">{result.done.length} {tx('changes made.')}</p>{result.problems.map((p: string) => <p key={p} className="muted small">{p}</p>)}</div>}
          <Table label="People in the review" heads={['Person', 'Roles', 'Last sign-in', 'Decision', '']} empty={!items.length}>
            {items.map((i) => (
              <tr key={i.id}><td>{i.displayName}{i.privileged && <> <span className="pill amber">{tx('Privileged')}</span></>}<div className="muted small">{i.userName}</div></td>
                <td>{i.roles}</td><td>{when(i.lastSignInAt)}</td>
                <td>{i.decision ? <>{tx(i.decision === 'RemoveRoles' ? 'Remove roles' : i.decision)}{i.removeRoles && `: ${i.removeRoles}`}<div className="muted small">{i.decidedBy}</div></> : <span className="muted">{tx('Not decided')}</span>}</td>
                <td>{review && open.status === 'Open' && <button className="btn btn-light btn-small" onClick={() => { setError(null); setDecide({ itemId: i.id, decision: i.decision ?? 'Keep', removeRoles: i.removeRoles ?? '', note: i.note ?? '', who: i.displayName, roles: i.roles }); }}>{tx('Decide')}</button>}</td></tr>
            ))}
          </Table>
          {manage && open.status === 'Open' && <div className="row"><button className="btn btn-primary" onClick={close}>{tx('Close review and apply decisions')}</button></div>}
        </div>
      )}
      {start && (
        <Modal title={tx('Start a review')} onClose={() => setStart(null)}>
          <div className="stack">
            <label>{tx('Name')}<input value={start.name} onChange={(e) => setStart({ ...start, name: e.target.value })} /></label>
            <label>{tx('Who to review')}<select value={start.scope} onChange={(e) => setStart({ ...start, scope: e.target.value })}><option value="all">{tx('Everyone')}</option><option value="privileged">{tx('Privileged accounts only')}</option></select></label>
            <label>{tx('Due date')}<input type="date" value={start.dueDate} onChange={(e) => setStart({ ...start, dueDate: e.target.value })} /></label>
            <Note error={error} />
            <div className="row"><button className="btn btn-primary" onClick={begin}>{tx('Start review')}</button><button className="btn btn-light" onClick={() => setStart(null)}>{tx('Cancel')}</button></div>
          </div>
        </Modal>
      )}
      {decide && (
        <Modal title={`${tx('Decide')}: ${decide.who}`} onClose={() => setDecide(null)}>
          <div className="stack">
            <p className="muted">{tx('Roles now')}: {decide.roles}</p>
            <label>{tx('Decision')}<select value={decide.decision} onChange={(e) => setDecide({ ...decide, decision: e.target.value })}>
              <option value="Keep">{tx('Keep – still needs this access')}</option><option value="RemoveRoles">{tx('Remove some roles')}</option><option value="Deactivate">{tx('Deactivate the account')}</option></select></label>
            {decide.decision === 'RemoveRoles' && <label>{tx('Roles to remove (comma separated)')}<input value={decide.removeRoles} onChange={(e) => setDecide({ ...decide, removeRoles: e.target.value })} /></label>}
            <label>{tx('Note (optional)')}<input value={decide.note} onChange={(e) => setDecide({ ...decide, note: e.target.value })} /></label>
            <Note error={error} />
            <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save decision')}</button><button className="btn btn-light" onClick={() => setDecide(null)}>{tx('Cancel')}</button></div>
          </div>
        </Modal>
      )}
    </section>
  );
}

// ================================================================== unused accounts
function Unused({ manage }: { manage: boolean }) {
  const [days, setDays] = useState('90');
  const [rows, setRows] = useState<any[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api<any[]>(`/api/access/unused?days=${Number(days) || 90}`).then(setRows).catch((e) => setError(errText(e))); }, [days]);
  useEffect(load, [load]);
  const lockNow = async () => {
    setError(null);
    try { const r = await api<{ locked: string[] }>('/api/access/unused/lock', { method: 'POST', body: {} }); setMsg(`${r.locked.length} ${tx('account(s) locked (uses the saved auto-lock days; nothing happens when auto-lock is off).')}`); load(); }
    catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <h2>{tx('Unused accounts')}</h2>
      <p className="muted">{tx('Accounts nobody has used for a while are an easy way in. Auto-lock (Sign-in options) deactivates them every day; an administrator can turn them back on.')}</p>
      <div className="row"><label>{tx('Not used for more than (days)')}<input type="number" min={1} value={days} onChange={(e) => setDays(e.target.value)} /></label></div>
      <Note error={error} msg={msg} />
      <Table label="Unused accounts" heads={['Person', 'Last sign-in', 'Days']} empty={!rows?.length}>
        {rows?.map((r) => <tr key={r.userName}><td>{r.displayName}<div className="muted small">{r.userName}</div></td><td>{when(r.lastSignInAt)}</td><td>{r.days}</td></tr>)}
      </Table>
      {manage && <div className="row"><button className="btn btn-light" onClick={lockNow}>{tx('Run auto-lock now')}</button></div>}
    </section>
  );
}

// ================================================================== user sync (SCIM)
function Sync({ manage }: { manage: boolean }) {
  const [v, setV] = useState<any>(null);
  const [token, setToken] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api('/api/access/sync').then(setV).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const save = async () => {
    setError(null); setMsg(null);
    try { await api('/api/access/sync', { method: 'PUT', body: { on: v.status.on, startRole: v.status.startRole } }); setMsg(tx('Saved.')); load(); } catch (e) { setError(errText(e)); }
  };
  const newToken = async () => { try { setToken((await api<{ token: string }>('/api/access/sync/token', { method: 'POST', body: {} })).token); load(); } catch (e) { setError(errText(e)); } };
  if (!v) return <Note error={error} />;
  const set = (k: string, val: unknown) => setV({ ...v, status: { ...v.status, [k]: val } });
  return (
    <section className="card stack">
      <h2>{tx('User sync (SCIM)')}</h2>
      <p className="muted">{tx('Let Microsoft Entra ID, Okta or another staff directory create accounts, update names, add people to roles and switch accounts off when staff leave. Accounts are never deleted.')}</p>
      <p>{tx('Address for your directory')}: <code>{v.url}</code></p>
      <label className="check"><input type="checkbox" disabled={!manage} checked={!!v.status.on} onChange={(e) => set('on', e.target.checked)} /> {tx('User sync on')}</label>
      <label>{tx('Starting role for new people')}<select disabled={!manage} value={v.status.startRole ?? ''} onChange={(e) => set('startRole', e.target.value)}>
        <option value="">{tx('Choose…')}</option>{v.status.syncable.map((r: string) => <option key={r} value={r}>{r}</option>)}</select></label>
      <p className="hint">{tx('Roles that can change who can do what (like System Administrator) are never given by user sync.')}</p>
      <p>{tx('Secret token')}: {v.status.tokenSet ? <span className="pill green">{tx('Set')}</span> : <span className="pill amber">{tx('Not set')}</span>}</p>
      {token && <div className="stack"><p className="ok-text" role="status">{tx('Copy this token into your directory now – it is not shown again:')}</p><code>{token}</code></div>}
      <Note error={error} msg={msg} />
      {manage && <div className="row"><button className="btn btn-primary" onClick={save}>{tx('Save user sync')}</button><button className="btn btn-light" onClick={newToken}>{tx('Make a new token')}</button></div>}
    </section>
  );
}

// ================================================================== encryption keys
function Keys({ manage }: { manage: boolean }) {
  const [v, setV] = useState<any>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const load = useCallback(() => { api('/api/access/keys').then(setV).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const rotate = async () => { setError(null); try { await api('/api/access/keys/rotate', { method: 'POST', body: {} }); setMsg(tx('New key made. Older keys stay so existing data still opens.')); load(); } catch (e) { setError(errText(e)); } };
  if (!v) return <Note error={error} />;
  return (
    <section className="card stack">
      <h2>{tx('Encryption keys')}</h2>
      <p className="muted">{tx('These keys protect sign-in cookies, stored passwords for other systems and encrypted documents. A new key is made automatically on the schedule in Sign-in options.')}</p>
      <p>{tx('Keys protected by Azure Key Vault')}: <span className={v.keyVault ? 'pill green' : 'pill amber'}>{tx(v.keyVault ? 'Yes' : 'No – protected on this server')}</span>{' '}
        {tx('Secrets from Azure Key Vault')}: <span className={v.secretsVault ? 'pill green' : 'pill amber'}>{tx(v.secretsVault ? 'Yes' : 'No')}</span></p>
      <Note error={error} msg={msg} />
      <Table label="Encryption keys" heads={['Made', 'Used from', 'Expires', 'State']} empty={!v.keys.length}>
        {v.keys.map((k: any) => (
          <tr key={k.id}><td>{nzDateTime(k.created)}</td><td>{nzDateTime(k.activation)}</td><td>{nzDateTime(k.expiration)}</td>
            <td>{k.revoked ? <span className="pill red">{tx('Revoked')}</span> : k.current ? <span className="pill green">{tx('In use')}</span> : <span className="muted">{tx('Kept for older data')}</span>}</td></tr>
        ))}
      </Table>
      {manage && <div className="row"><button className="btn btn-light" onClick={rotate}>{tx('Change key now')}</button></div>}
    </section>
  );
}

// ================================================================== my sign-in (every signed-in person)
export function MySignIn() {
  const [v, setV] = useState<any>(null);
  const [name, setName] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const load = useCallback(() => { api('/api/access/me').then(setV).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const add = async () => {
    setError(null); setMsg(null); setBusy(true);
    try {
      const o = await api<{ options: string; state: string }>('/api/access/me/passkeys/begin', { method: 'POST', body: {} });
      let credential: string;
      try { credential = await makePasskey(o.options); } catch { setError(tx('Adding the passkey was cancelled.')); return; }
      await api('/api/access/me/passkeys/complete', { method: 'POST', body: { state: o.state, credential, name: name || null } });
      setName(''); setMsg(tx('Passkey added. Next time, choose "Sign in with a passkey".')); load();
    } catch (e) { setError(errText(e)); } finally { setBusy(false); }
  };
  const remove = async (id: string) => { try { await api(`/api/access/me/passkeys/${id}`, { method: 'DELETE' }); load(); } catch (e) { setError(errText(e)); } };
  if (!v) return <Note error={error} />;
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('My sign-in')}</h1><p className="muted">{tx('Passkeys let you sign in with your fingerprint, face or device PIN instead of a password and code.')}</p></div>
      <section className="card stack">
        <h2>{tx('My passkeys')}</h2>
        {!v.passkeysOn && <p className="muted">{tx('Passkeys are not turned on for this hospital yet.')}</p>}
        <Note error={error} msg={msg} />
        <Table label="My passkeys" heads={['Name', 'Added', '']} empty={!v.passkeys.length}>
          {v.passkeys.map((k: any) => <tr key={k.id}><td>{k.name ?? tx('Passkey')}</td><td>{nzDateTime(k.createdAt)}</td><td><button className="btn btn-light btn-small" onClick={() => remove(k.id)}>{tx('Remove')}</button></td></tr>)}
        </Table>
        {v.passkeysOn && passkeysSupported() && (
          <div className="row">
            <label>{tx('Name it (e.g. "Work laptop")')}<input value={name} onChange={(e) => setName(e.target.value)} /></label>
            <button className="btn btn-primary" disabled={busy} onClick={add}>{tx('Add a passkey')}</button>
          </div>
        )}
      </section>
    </div>
  );
}
