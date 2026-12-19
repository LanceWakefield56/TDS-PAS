import { useEffect, useState } from 'react';
import { api, printLocation, setPrintLocation } from '../api';
import { tx } from '../i18n';

// 0.87.0 (ADR 0104): top-bar print location picker. Shown only when the hospital has set up print locations.
export default function PrintPlace() {
  const [data, setData] = useState<any>(null);
  const [picked, setPicked] = useState<string>(printLocation() ?? '');
  const load = () => api<any>('/api/patients/print-location').then(setData).catch(() => setData(null));
  useEffect(() => { load(); }, []);
  if (!data || data.locations.length === 0) return null;
  const change = (code: string) => { setPicked(code); setPrintLocation(code || null); load(); };
  const found = data.current && data.current.how === 'address' ? data.current.name : null;
  return (
    <label className="print-place small" title={data.current?.documentPrinter ? tx('Documents: {0}', data.current.documentPrinter) : undefined}>
      <span className="sr-only">{tx('Print location')}</span>
      <span aria-hidden="true">🖨</span>{' '}
      <select value={picked} onChange={(e) => change(e.target.value)} aria-label={tx('Print location')}>
        <option value="">{found ? tx('Here: {0}', found) : tx('Printers: automatic')}</option>
        {data.locations.map((l: any) => <option key={l.code} value={l.code}>{l.name}</option>)}
      </select>
    </label>
  );
}
