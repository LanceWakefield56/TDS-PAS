import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { api, errText } from '../api';
import Modal from '../components/Modal';
import { orgZone, tx, uiLocale } from '../i18n';

type Hospital = { id: string; name: string; code: string | null; timeZone: string | null; currency: string | null; hpiFacilityId: string | null; addressLine1: string | null; city: string | null; postcode: string | null; phone: string | null; isActive: boolean; zoneInUse: string; currencyInUse: string; localTime: string; offset: string; staff: number };
type Meta = { hospitals: Hospital[]; separated: boolean; currencies: string[]; zones: string[] };
type Staff = { userName: string; displayName: string; lastSignInAt: string | null; siteIds: string[]; homeSiteId: string | null };
type UsageRow = { siteId: string; name: string; code: string | null; staffAssigned: number; staffActive: number; theatreLists: number; bookings: number; edVisits: number; theatres: number };
type Usage = { from: string; to: string; hospitals: UsageRow[]; staffEverywhere: number; licence: { customer: string | null; site: string | null; maxUsers: number | null; activeUsers: number; signedInLast30Days: number; modules: string[]; expiresOn: string | null } };

const blank = { id: null as string | null, name: '', code: '', timeZone: '', currency: '', hpiFacilityId: '', addressLine1: '', city: '', postcode: '', phone: '', isActive: true };
const when = (iso: string | null) => (iso ? new Date(iso).toLocaleDateString(uiLocale(), { day: '2-digit', month: '2-digit', year: 'numeric', timeZone: orgZone() }) : '–');
const day = (d: string | null) => (d ? d.split('-').reverse().join('/') : '–');

/** Hospitals: each hospital's time zone and currency, which staff work where, separated lists and use per hospital (0.68.0, ADR 0085). */
export default function Hospitals() {
  const [params, setParams] = useSearchParams();
  const tabs: [string, string][] = [['hospitals', 'Hospitals'], ['staff', 'Staff'], ['usage', 'Use and licence']];
  const tab = params.get('tab') ?? 'hospitals';
  const current = tabs.some(([k]) => k === tab) ? tab : 'hospitals';
  const [meta, setMeta] = useState<Meta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Meta>('/api/admin/hospitals').then(setMeta).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Hospitals')}</h1><p className="muted">{tx('Each hospital can keep its own time zone and currency. Choose which staff work where and whether lists are kept separate.')}</p></div>
      <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>
      {error && <div className="error" role="alert">{error}</div>}
      {meta && current === 'hospitals' && <HospitalList meta={meta} onChanged={load} />}
      {meta && current === 'staff' && <StaffTab hospitals={meta.hospitals} />}
      {current === 'usage' && <UsageTab />}
    </div>
  );
}

function HospitalList({ meta, onChanged }: { meta: Meta; onChanged: () => void }) {
  const [edit, setEdit] = useState<typeof blank | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const separate = async (on: boolean) => {
    setError(null); setMsg(null);
    try { await api('/api/admin/hospitals/separate', { method: 'PUT', body: { separate: on } }); setMsg(on ? tx('Lists are now separated by hospital.') : tx('Lists now show every hospital.')); onChanged(); } catch (e) { setError(errText(e)); }
  };
  return (
    <section className="card stack">
      <div className="row">
        <button className="btn" onClick={() => setEdit({ ...blank })}>{tx('Add hospital')}</button>
        {meta.separated
          ? <button className="btn btn-light" onClick={() => separate(false)}>{tx('Show every hospital on lists')}</button>
          : <button className="btn btn-light" onClick={() => separate(true)}>{tx('Separate lists by hospital')}</button>}
      </div>
      <p className="muted">{meta.separated
        ? tx('Separated: staff see the theatre lists and ED board of the hospitals they work at. Staff with no hospital set, and administrators, see every hospital.')
        : tx('Not separated: everyone sees every hospital (the usual set-up for one hospital).')}</p>
      {msg && <div className="ok" role="status">{msg}</div>}
      {error && <div className="error" role="alert">{error}</div>}
      <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Hospitals')}>
        <table className="results">
          <thead><tr><th>{tx('Hospital')}</th><th>{tx('Code')}</th><th>{tx('Time zone')}</th><th>{tx('Local time')}</th><th>{tx('Currency')}</th><th>{tx('Staff')}</th><th>{tx('Status')}</th><th>{tx('Actions')}</th></tr></thead>
          <tbody>
            {meta.hospitals.map((h) => (
              <tr key={h.id}>
                <td>{h.name}</td><td>{h.code ?? '–'}</td>
                <td>{h.zoneInUse}{!h.timeZone && <span className="muted"> ({tx('organisation')})</span>}</td>
                <td>{h.localTime} <span className="muted">UTC{h.offset}</span></td>
                <td>{h.currencyInUse}{!h.currency && <span className="muted"> ({tx('organisation')})</span>}</td>
                <td>{h.staff}</td>
                <td>{h.isActive ? tx('Open') : tx('Closed')}</td>
                <td><button className="btn btn-light btn-small" onClick={() => setEdit({ id: h.id, name: h.name, code: h.code ?? '', timeZone: h.timeZone ?? '', currency: h.currency ?? '', hpiFacilityId: h.hpiFacilityId ?? '', addressLine1: h.addressLine1 ?? '', city: h.city ?? '', postcode: h.postcode ?? '', phone: h.phone ?? '', isActive: h.isActive })}>{tx('Edit')}</button></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {edit && <HospitalForm value={edit} meta={meta} onClose={() => setEdit(null)} onSaved={() => { setEdit(null); onChanged(); }} />}
    </section>
  );
}

function HospitalForm({ value, meta, onClose, onSaved }: { value: typeof blank; meta: Meta; onClose: () => void; onSaved: () => void }) {
  const [f, setF] = useState(value);
  const [error, setError] = useState<string | null>(null);
  const save = async () => {
    setError(null);
    try { await api('/api/admin/hospitals', { body: { ...f, code: f.code || null, timeZone: f.timeZone || null, currency: f.currency || null } }); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={f.id ? tx('Edit hospital') : tx('Add hospital')} onClose={onClose}>
      <label>{tx('Name')}<input value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} maxLength={200} /></label>
      <label>{tx('Short code')}<input value={f.code} onChange={(e) => setF({ ...f, code: e.target.value.toUpperCase() })} maxLength={12} /></label>
      <label>{tx('Time zone')}<input list="hospital-zones" value={f.timeZone} placeholder={tx('Same as the organisation')} onChange={(e) => setF({ ...f, timeZone: e.target.value })} maxLength={64} /></label>
      <datalist id="hospital-zones">{meta.zones.map((z) => <option key={z} value={z} />)}</datalist>
      <label>{tx('Currency')}<select value={f.currency} onChange={(e) => setF({ ...f, currency: e.target.value })}><option value="">{tx('Same as the organisation')}</option>{meta.currencies.map((c) => <option key={c} value={c}>{c}</option>)}</select></label>
      <label>{tx('HPI facility ID')}<input value={f.hpiFacilityId} onChange={(e) => setF({ ...f, hpiFacilityId: e.target.value })} maxLength={20} /></label>
      <label>{tx('Address')}<input value={f.addressLine1} onChange={(e) => setF({ ...f, addressLine1: e.target.value })} maxLength={150} /></label>
      <label>{tx('Town or city')}<input value={f.city} onChange={(e) => setF({ ...f, city: e.target.value })} maxLength={100} /></label>
      <label>{tx('Postcode')}<input value={f.postcode} onChange={(e) => setF({ ...f, postcode: e.target.value })} maxLength={10} /></label>
      <label>{tx('Phone')}<input value={f.phone} onChange={(e) => setF({ ...f, phone: e.target.value })} maxLength={30} /></label>
      <label className="check"><input type="checkbox" checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} />{tx('Open')}</label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save hospital')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function StaffTab({ hospitals }: { hospitals: Hospital[] }) {
  const [rows, setRows] = useState<Staff[] | null>(null);
  const [edit, setEdit] = useState<Staff | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { api<Staff[]>('/api/admin/hospitals/staff').then(setRows).catch((e) => setError(errText(e))); }, []);
  useEffect(load, [load]);
  const name = (id: string) => hospitals.find((h) => h.id === id)?.code ?? hospitals.find((h) => h.id === id)?.name ?? id;
  return (
    <section className="card stack">
      <p className="muted">{tx('Staff with no hospital set work at every hospital. The home hospital is where their lists open.')}</p>
      {error && <div className="error" role="alert">{error}</div>}
      {rows && (
        <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Staff and hospitals')}>
          <table className="results">
            <thead><tr><th>{tx('Staff member')}</th><th>{tx('User name')}</th><th>{tx('Works at')}</th><th>{tx('Home hospital')}</th><th>{tx('Last signed in')}</th><th>{tx('Actions')}</th></tr></thead>
            <tbody>
              {rows.map((s) => (
                <tr key={s.userName}>
                  <td>{s.displayName}</td><td>{s.userName}</td>
                  <td>{s.siteIds.length === 0 ? tx('Every hospital') : s.siteIds.map(name).join(', ')}</td>
                  <td>{s.homeSiteId ? name(s.homeSiteId) : '–'}</td>
                  <td>{when(s.lastSignInAt)}</td>
                  <td><button className="btn btn-light btn-small" onClick={() => setEdit(s)}>{tx('Change hospitals')}</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {edit && <StaffForm value={edit} hospitals={hospitals} onClose={() => setEdit(null)} onSaved={() => { setEdit(null); load(); }} />}
    </section>
  );
}

function StaffForm({ value, hospitals, onClose, onSaved }: { value: Staff; hospitals: Hospital[]; onClose: () => void; onSaved: () => void }) {
  const [ids, setIds] = useState<string[]>(value.siteIds);
  const [home, setHome] = useState<string>(value.homeSiteId ?? '');
  const [error, setError] = useState<string | null>(null);
  const toggle = (id: string, on: boolean) => setIds(on ? [...ids, id] : ids.filter((x) => x !== id));
  const save = async () => {
    setError(null);
    try { await api('/api/admin/hospitals/staff', { method: 'PUT', body: { userName: value.userName, siteIds: ids, homeSiteId: home && ids.includes(home) ? home : null } }); onSaved(); } catch (e) { setError(errText(e)); }
  };
  return (
    <Modal title={`${tx('Hospitals for')} ${value.displayName}`} onClose={onClose}>
      <fieldset><legend>{tx('Works at')}</legend>
        {hospitals.filter((h) => h.isActive || ids.includes(h.id)).map((h) => <label key={h.id} className="check"><input type="checkbox" checked={ids.includes(h.id)} onChange={(e) => toggle(h.id, e.target.checked)} />{h.name}</label>)}
      </fieldset>
      <label>{tx('Home hospital')}<select value={home} onChange={(e) => setHome(e.target.value)}><option value="">{tx('First one ticked')}</option>{hospitals.filter((h) => ids.includes(h.id)).map((h) => <option key={h.id} value={h.id}>{h.name}</option>)}</select></label>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" onClick={save}>{tx('Save hospitals')}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

function UsageTab() {
  const [u, setU] = useState<Usage | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => { api<Usage>('/api/admin/hospitals/usage').then(setU).catch((e) => setError(errText(e))); }, []);
  if (error) return <div className="error" role="alert">{error}</div>;
  if (!u) return null;
  return (
    <section className="card stack">
      <h2>{tx('Use per hospital')} <span className="muted">{day(u.from)} – {day(u.to)}</span></h2>
      <div className="table-scroll" tabIndex={0} role="region" aria-label={tx('Use per hospital')}>
        <table className="results">
          <thead><tr><th>{tx('Hospital')}</th><th>{tx('Staff')}</th><th>{tx('Signed in (30 days)')}</th><th>{tx('Theatres and rooms')}</th><th>{tx('Theatre lists')}</th><th>{tx('Bookings')}</th><th>{tx('ED visits')}</th></tr></thead>
          <tbody>
            {u.hospitals.map((h) => <tr key={h.siteId}><td>{h.name}</td><td>{h.staffAssigned}</td><td>{h.staffActive}</td><td>{h.theatres}</td><td>{h.theatreLists}</td><td>{h.bookings}</td><td>{h.edVisits}</td></tr>)}
          </tbody>
        </table>
      </div>
      <p className="muted">{tx('Staff who work at every hospital')}: {u.staffEverywhere}</p>
      <h2>{tx('Licence')}</h2>
      <dl className="facts">
        <dt>{tx('Customer')}</dt><dd>{u.licence.customer ?? '–'}</dd>
        <dt>{tx('Active users')}</dt><dd>{u.licence.activeUsers}{u.licence.maxUsers ? ` / ${u.licence.maxUsers}` : ''}</dd>
        <dt>{tx('Signed in (30 days)')}</dt><dd>{u.licence.signedInLast30Days}</dd>
        <dt>{tx('Modules')}</dt><dd>{u.licence.modules.join(', ') || '–'}</dd>
        <dt>{tx('Expires')}</dt><dd>{day(u.licence.expiresOn)}</dd>
      </dl>
    </section>
  );
}
