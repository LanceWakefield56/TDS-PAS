import { useEffect, useState } from 'react';
import { api, errText } from '../api';
import { PageTip, Tip } from '../components/Tip';
import { setRegional, tx } from '../i18n';

type Settings = { country: string; currency: string; timeZone: string; taxName: string; patientDocuments?: boolean; mrnPrefix?: string | null };
type Pack = { country: string; idName: string; idExample: string; postcodeName: string; postcodeExample: string; emergency: string; dialCode: string };
type Country = { code: string; name: string; culture: string; currency: string; timeZone: string; taxName: string; taxPercent: number };

/**
 * Administration › Regional settings (0.44.0): the organisation's country, money, tax name and time zone. New Zealand is the
 * default and nothing changes until someone saves here. Picking a country fills in its usual values; each can be changed.
 */
export default function Regional() {
  const [s, setS] = useState<Settings | null>(null);
  const [countries, setCountries] = useState<Country[]>([]);
  const [currencies, setCurrencies] = useState<string[]>([]);
  const [zones, setZones] = useState<string[]>([]);
  const [packs, setPacks] = useState<Pack[]>([]);
  const [msg, setMsg] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api<any>('/api/admin/regional').then((r) => {
      setS(r.settings); setCountries(r.countries ?? []); setCurrencies(r.currencies ?? []); setZones(r.timeZones ?? []); setPacks(r.packs ?? []);
    }).catch((e) => setError(errText(e)));
  }, []);

  if (!s) return <div className="stack-lg"><h1>{tx('Regional settings')}</h1>{error && <div className="error" role="alert">{error}</div>}</div>;

  const pickCountry = (code: string) => {
    const c = countries.find((x) => x.code === code);
    setS(c ? { ...s, country: c.code, currency: c.currency, timeZone: c.timeZone, taxName: c.taxName } : { ...s, country: code });
  };
  const save = async () => {
    setError(null); setMsg(null);
    try {
      const r = await api<any>('/api/admin/regional', { method: 'PUT', body: s });
      setRegional(r);
      setMsg(tx('Saved. Everyone sees the new settings when their page next loads.'));
    } catch (e) { setError(errText(e)); }
  };
  const pack = packs.find((p) => p.country === s.country);
  const zoneList = zones.includes(s.timeZone) ? zones : [s.timeZone, ...zones];

  return (
    <div className="stack-lg">
      <div className="page-head"><h1>{tx('Regional settings')}</h1><p className="muted">{tx('Country, money, tax and time zone for the whole organisation.')}</p></div>
      <PageTip id="admin-regional">{tx('New Zealand is the default. Change these only when setting up BrightPAS in another country. Amounts already saved keep their value; only how they are shown changes.')}</PageTip>
      <section className="card stack">
        <label className="narrow-row">{tx('Country')}
          <select value={s.country} onChange={(e) => pickCountry(e.target.value)}>
            {countries.map((c) => <option key={c.code} value={c.code}>{tx(c.name)}</option>)}
          </select>
        </label>
        <label htmlFor="reg-currency" className="narrow-row">{tx('Currency')}<Tip>{tx('Money on screens, letters, statements and estimates.')}</Tip>
          <select id="reg-currency" value={s.currency} onChange={(e) => setS({ ...s, currency: e.target.value })}>
            {currencies.map((c) => <option key={c} value={c}>{c}</option>)}
          </select>
        </label>
        <label htmlFor="reg-tax" className="narrow-row">{tx('Name of the sales tax')}<Tip>{tx('For example GST, VAT or Sales tax. Shown on invoices and estimates.')}</Tip>
          <input id="reg-tax" value={s.taxName} maxLength={20} onChange={(e) => setS({ ...s, taxName: e.target.value })} />
        </label>
        <label htmlFor="reg-zone" className="narrow-row">{tx('Time zone')}<Tip>{tx('Dates and times everywhere, including daylight saving.')}</Tip>
          <select id="reg-zone" value={s.timeZone} onChange={(e) => setS({ ...s, timeZone: e.target.value })}>
            {zoneList.map((z) => <option key={z} value={z}>{z}</option>)}
          </select>
        </label>
        <label htmlFor="reg-mrn" className="narrow-row">{tx('Hospital number prefix')}<Tip>{tx('Letters at the start of new hospital numbers, e.g. TDS0000123. Existing numbers do not change.')}</Tip>
          <input id="reg-mrn" value={s.mrnPrefix ?? ''} maxLength={6} onChange={(e) => setS({ ...s, mrnPrefix: e.target.value.toUpperCase() })} />
        </label>
        <label htmlFor="reg-docs" className="switch-row narrow-row">
          <span>{tx("Patient documents in the patient's language")}<Tip>{tx('Consent forms and statements print in the language recorded for the patient, where the translation is ready (Latin-alphabet languages for now). Clinical text written by staff is printed as written.')}</Tip></span>
          <input id="reg-docs" type="checkbox" role="switch" className="switch" checked={!!s.patientDocuments} onChange={(e) => setS({ ...s, patientDocuments: e.target.checked })} />
        </label>
        {pack && (
          <div className="stack">
            <h2>{tx('Country pack')}<Tip>{tx('Rules that come with the country (0.45). New Zealand works exactly as before.')}</Tip></h2>
            <dl className="facts">
              <dt>{tx('Health number')}</dt><dd>{pack.idName} ({tx('e.g. {0}', pack.idExample)})</dd>
              <dt>{tx('Postcode')}</dt><dd>{pack.postcodeName} ({tx('e.g. {0}', pack.postcodeExample)})</dd>
              <dt>{tx('Phone numbers')}</dt><dd>+{pack.dialCode}</dd>
              <dt>{tx('Emergency number')}</dt><dd>{pack.emergency}</dd>
            </dl>
          </div>
        )}
        {error && <div className="error" role="alert">{error}</div>}
        {msg && <p className="ok-text" role="status">{msg}</p>}
        <div className="row"><button type="button" className="btn" onClick={save}>{tx('Save regional settings')}</button></div>
      </section>
    </div>
  );
}
