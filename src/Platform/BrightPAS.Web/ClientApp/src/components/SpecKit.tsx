import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { api, errText, formatDate, PatientSummary, todayIso, Perm } from '../api';
import Modal from './Modal';
import { tx } from '../i18n';
import { useSession } from '../App';

// Shared pieces for the specialty pages (0.70.0 and 0.71.0): a field-list pop-up form, tabs frame, patient loading and tables.

export type Field = { k: string; label: string; type?: 'text' | 'number' | 'date' | 'datetime' | 'select' | 'check' | 'textarea'; options?: [string, string][]; initial?: string };
export type Values = Record<string, string>;
export const num = (v: string) => (v.trim() === '' ? null : Number(v));
export const when = (v: string) => new Date(v).toISOString();
export const localNow = () => { const d = new Date(); d.setMinutes(d.getMinutes() - d.getTimezoneOffset()); return d.toISOString().slice(0, 16); };
export const day = (iso: string | null | undefined) => (iso ? formatDate(iso) : '–');

/** One pop-up form built from a field list; send() turns the values into the request. */
export function FormModal({ title, fields, button, send, onClose, onSaved }: { title: string; fields: Field[]; button: string; send: (v: Values) => Promise<unknown>; onClose: () => void; onSaved: (r: unknown) => void }) {
  const [v, setV] = useState<Values>(() => Object.fromEntries(fields.map((f) => [f.k, f.initial ?? (f.type === 'datetime' ? localNow() : f.type === 'date' ? todayIso() : f.type === 'select' ? (f.options?.[0]?.[0] ?? '') : '')])));
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const set = (k: string, x: string) => setV((o) => ({ ...o, [k]: x }));
  const save = async () => { setError(null); setBusy(true); try { onSaved(await send(v)); } catch (e) { setError(errText(e)); } finally { setBusy(false); } };
  return (
    <Modal title={title} onClose={onClose}>
      <div className="form-grid">
        {fields.map((f) => {
          const t = f.type ?? 'text';
          if (t === 'check') return <label key={f.k} className="check"><input type="checkbox" checked={v[f.k] === 'true'} onChange={(e) => set(f.k, String(e.target.checked))} />{tx(f.label)}</label>;
          if (t === 'select') return <label key={f.k}>{tx(f.label)}<select value={v[f.k]} onChange={(e) => set(f.k, e.target.value)}>{f.options!.map(([o, l]) => <option key={o} value={o}>{tx(l)}</option>)}</select></label>;
          if (t === 'textarea') return <label key={f.k}>{tx(f.label)}<textarea value={v[f.k]} maxLength={500} onChange={(e) => set(f.k, e.target.value)} /></label>;
          return <label key={f.k}>{tx(f.label)}<input type={t === 'datetime' ? 'datetime-local' : t} value={v[f.k]} onChange={(e) => set(f.k, e.target.value)} /></label>;
        })}
      </div>
      {error && <div className="error" role="alert">{error}</div>}
      <div className="row"><button className="btn" disabled={busy} onClick={save}>{tx(button)}</button><button className="btn btn-light" onClick={onClose}>{tx('Cancel')}</button></div>
    </Modal>
  );
}

export type Form = { title: string; fields: Field[]; button: string; send: (v: Values) => Promise<unknown> } | null;

/** The shared page frame: tabs, a patient tab with a picker, and the open form. */
export function useFrame(defaultTab: string, tabs: [string, string][]) {
  const [params, setParams] = useSearchParams();
  const tab = params.get('tab') ?? defaultTab;
  const current = tabs.some(([k]) => k === tab) ? tab : defaultTab;
  const [form, setForm] = useState<Form>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [tick, setTick] = useState(0);
  const head = <div className="tabs" role="tablist">{tabs.map(([k, t]) => <button key={k} role="tab" aria-selected={current === k} className={current === k ? 'on' : ''} onClick={() => setParams({ tab: k })}>{tx(t)}</button>)}</div>;
  const modal = form && <FormModal {...form} onClose={() => setForm(null)} onSaved={(r) => { setForm(null); setTick((n) => n + 1); const x = (r ?? {}) as { warnings?: string; advice?: string; result?: string; score?: number }; setMessage(x.warnings ? `${tx('Saved. Warning signs:')} ${x.warnings}` : x.advice ? `${tx('Saved.')} ${x.result ?? x.score ?? ''} – ${x.advice}` : tx('Saved.')); }} />;
  const note = message && <div className="notice" role="status">{message}</div>;
  return { current, params, setParams, setForm, modal, note, tick, head };
}

export function usePatient(id: string | null) {
  const [patient, setPatient] = useState<PatientSummary | null>(null);
  useEffect(() => { if (id && patient?.id !== id) api<PatientSummary>(`/api/patients/${id}`).then(setPatient).catch(() => undefined); }, [id, patient]);
  return [patient, setPatient] as const;
}

export function useLoad<T>(url: string | null, tick: number) {
  const [data, setData] = useState<T | null>(null);
  const [error, setError] = useState<string | null>(null);
  const load = useCallback(() => { if (url) api<T>(url).then(setData).catch((e) => setError(errText(e))); else setData(null); }, [url]);
  useEffect(load, [load, tick]);
  return { data, error };
}

export function Table({ label, heads, children }: { label: string; heads: string[]; children: React.ReactNode }) {
  return (
    <div className="table-scroll" tabIndex={0} role="region" aria-label={tx(label)}>
      <table className="results"><thead><tr>{heads.map((h) => <th key={h}>{tx(h)}</th>)}</tr></thead><tbody>{children}</tbody></table>
    </div>
  );
}

export const warn = (w: string | null | undefined) => (w ? <span className="pill amber">{w}</span> : '–');
export const post = (url: string, body: unknown) => api(url, { body });


/** 0.78.0: "Open patient" only for staff who may open patient records (the GUI robot found the button gave "no access" otherwise). */
export function OpenPatient({ id, onOpen }: { id: string; onOpen: (id: string) => void }) {
  const { can } = useSession();
  if (!can(Perm.PatientView)) return null;
  return <button className="btn btn-light btn-small" onClick={() => onOpen(id)}>{tx('Open patient')}</button>;
}
