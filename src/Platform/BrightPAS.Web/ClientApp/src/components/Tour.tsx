import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { useLocation, useNavigate } from 'react-router';
import { api, errText } from '../api';
import { tx } from '../i18n';

/**
 * In-screen tutorials (0.80.0, ADR 0097). One tutorial runs at a time, across screens, kept in this tab's session storage.
 * Modes: Watch (a demo that moves through the steps itself – it opens screens and windows but never saves anything),
 * Guided (the trainee does each step, the thing to use is highlighted), Practice (guided, on the practice patient),
 * Test (an ability-test task: no hints and no highlight; each step counts when the trainee gets there).
 */

export type TourMode = 'Watch' | 'Guided' | 'Practice' | 'Test';
type Step = { route?: string | null; sel: string; text?: string | null; say: string; act: 'look' | 'click' | 'type'; example?: string | null; optional?: boolean };
type Def = { key: string; title: string; summary: string; steps: Step[]; practice: { name: string; nhi: string } | null };
type Run = { key: string; mode: TourMode; attemptId?: string; step: number; done: number };

const STORE = 'bp.tour';
const read = (): Run | null => { try { return JSON.parse(sessionStorage.getItem(STORE) ?? 'null'); } catch { return null; } };
const write = (r: Run | null) => { if (r) sessionStorage.setItem(STORE, JSON.stringify(r)); else sessionStorage.removeItem(STORE); };

/** Start a tutorial from anywhere (the Training screen). */
export function startTour(key: string, mode: TourMode, attemptId?: string) {
  write({ key, mode, attemptId, step: 0, done: 0 });
  window.dispatchEvent(new Event('bp-tour'));
}

const visible = (el: Element) => { const r = el.getBoundingClientRect(); return r.width > 0 && r.height > 0; };
function find(s: Step): HTMLElement | null {
  let els: Element[] = [];
  try { els = Array.from(document.querySelectorAll(s.sel)); } catch { return null; }
  const want = s.text ? tx(s.text) : null;
  return (els.find((e) => visible(e) && !e.closest('.tour-panel') && (!want || (e.textContent ?? '').includes(want))) as HTMLElement | undefined) ?? null;
}
const fill = (text: string, def: Def | null) => text.replace('{practiceNhi}', def?.practice?.nhi ?? '');

/** Types into a React-controlled box the way a person would, so the page sees it. */
function typeInto(el: HTMLElement, value: string) {
  if (!(el instanceof HTMLInputElement || el instanceof HTMLTextAreaElement)) return;
  const setter = Object.getOwnPropertyDescriptor(Object.getPrototypeOf(el), 'value')?.set;
  el.focus();
  setter?.call(el, value);
  el.dispatchEvent(new Event('input', { bubbles: true }));
}

export default function Tour() {
  const [run, setRun] = useState<Run | null>(read);
  const [def, setDef] = useState<Def | null>(null);
  const [found, setFound] = useState(false);
  const [finished, setFinished] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [dialog, setDialog] = useState<HTMLDialogElement | null>(null);
  const navigate = useNavigate();
  const location = useLocation();
  const routed = useRef(-1);
  const since = useRef(Date.now());

  useEffect(() => {
    const on = () => { setRun(read()); setFinished(null); setError(null); routed.current = -1; };
    window.addEventListener('bp-tour', on);
    return () => window.removeEventListener('bp-tour', on);
  }, []);
  useEffect(() => {
    if (!run) { setDef(null); return; }
    if (def?.key === run.key) return;
    api<Def>(`/api/training/tutorials/${encodeURIComponent(run.key)}`).then(setDef).catch((e) => { setError(errText(e)); });
  }, [run, def]);

  const step = run && def ? def.steps[run.step] : null;
  const save = (r: Run | null) => { write(r); setRun(r); };

  const finish = async (r: Run) => {
    write(null);
    setRun(null);
    try {
      await api(`/api/training/tutorials/${encodeURIComponent(r.key)}/runs`, { body: { mode: r.mode, stepsDone: r.done, attemptId: r.attemptId ?? null } });
      setFinished(r.done === def!.steps.length ? tx('Tutorial finished – well done.') : tx('Tutorial ended – {0} of {1} steps done.', String(r.done), String(def!.steps.length)));
    } catch (e) { setFinished(errText(e)); }
    window.dispatchEvent(new Event('bp-tour-done'));
    if (r.mode === 'Test') navigate(`/training?tab=tests&attempt=${r.attemptId}`);
  };
  const next = (counted: boolean) => {
    const cur = read();
    if (!cur || !def) return;
    const r = { ...cur, step: cur.step + 1, done: cur.done + (counted ? 1 : 0) };
    since.current = Date.now();
    if (r.step >= def.steps.length) void finish(r); else save(r);
  };

  // Go to the step's screen once.
  useEffect(() => {
    if (!run || !step || routed.current === run.step) return;
    routed.current = run.step;
    since.current = Date.now();
    if (step.route && location.pathname !== step.route) navigate(step.route);
  }, [run, step, location.pathname, navigate]);

  // Find and highlight the target; follow clicks and typing; play the demo.
  useEffect(() => {
    if (!run || !step) return;
    let last: HTMLElement | null = null;
    let acted = false;
    let typed: number | undefined;
    const mark = (el: HTMLElement | null) => {
      if (last && last !== el) last.classList.remove('tour-target');
      if (el && run.mode !== 'Test') el.classList.add('tour-target');
      if (el && el !== last) el.scrollIntoView({ block: 'center', behavior: 'smooth' });
      last = el;
    };
    const tick = window.setInterval(() => {
      const el = find(step);
      mark(el);
      setFound(!!el);
      setDialog(document.querySelector('dialog[open]') as HTMLDialogElement | null);
      const waited = Date.now() - since.current;
      if (!el) {
        if ((step.optional && waited > 4000) || (run.mode === 'Watch' && waited > 8000)) next(!!step.optional);
        return;
      }
      if (run.mode === 'Watch' && !acted && waited > 2800) {
        acted = true;
        if (step.act === 'click') el.click();
        if (step.act === 'type') typeInto(el, fill(step.example ?? '', def));
        window.setTimeout(() => next(true), step.act === 'look' ? 1200 : 600);
      }
      if (run.mode === 'Test' && step.act === 'look' && !acted && waited > 800) { acted = true; next(true); }
    }, 300);
    const onClick = (e: Event) => {
      if (run.mode === 'Watch' || step.act !== 'click' || acted) return;
      const el = find(step);
      if (el && e.target instanceof Node && el.contains(e.target)) { acted = true; window.setTimeout(() => next(true), 50); }
    };
    const onInput = (e: Event) => {
      if (run.mode === 'Watch' || step.act !== 'type' || acted) return;
      const el = find(step);
      if (el && e.target instanceof Node && el.contains(e.target)) { window.clearTimeout(typed); typed = window.setTimeout(() => { acted = true; next(true); }, 1200); }
    };
    document.addEventListener('click', onClick, true);
    document.addEventListener('input', onInput, true);
    return () => { window.clearInterval(tick); window.clearTimeout(typed); document.removeEventListener('click', onClick, true); document.removeEventListener('input', onInput, true); mark(null); };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [run?.key, run?.step, run?.mode, step, def]);

  if (!run && !finished && !error) return null;
  const stop = () => { save(null); setFinished(null); setError(null); };
  const test = run?.mode === 'Test';
  const panel = (
    <aside className={`tour-panel ${test ? 'test' : ''}`} aria-live="polite" aria-label={tx('Tutorial')}>
      {error && <><div className="error" role="alert">{error}</div><button className="btn btn-light btn-small" onClick={stop}>{tx('Close')}</button></>}
      {!error && finished && !run && <><p><strong>{finished}</strong></p><button className="btn btn-small" onClick={() => setFinished(null)}>{tx('Close')}</button></>}
      {run && def && step && <>
        <div className="tour-head"><strong>{tx(def.title)}</strong><span className="small muted">{tx(run.mode === 'Watch' ? 'Watch me' : run.mode === 'Practice' ? 'Practice' : test ? 'Ability test' : 'Guide me')} · {tx('Step {0} of {1}', String(run.step + 1), String(def.steps.length))}</span></div>
        {run.mode === 'Practice' && <p className="tour-practice">{def.practice ? tx('Practice mode – use the practice patient {0} ({1}) only. Never a real patient.', def.practice.name, def.practice.nhi) : tx('Practice mode – there is no practice patient yet. Ask your administrator to add a test patient (NHI starting with Z).')}</p>}
        {test ? <p>{tx('Do it yourself – no hints: {0}', tx(def.summary))}</p> : <p>{tx(fill(step.say, def))}</p>}
        {!found && !test && <p className="small muted">{tx('Looking for it on the screen…')}</p>}
        <div className="row">
          {!test && run.mode !== 'Watch' && step.act === 'look' && <button className="btn btn-small" disabled={!found} onClick={() => next(true)}>{tx('Next')}</button>}
          {run.mode !== 'Watch' && <button className="btn btn-light btn-small" onClick={() => next(false)}>{tx('Skip this step')}</button>}
          <button className="btn btn-light btn-small" onClick={() => (test ? void finish(run) : stop())}>{tx(test ? 'End this task' : 'Stop')}</button>
        </div>
      </>}
    </aside>
  );
  return dialog ? createPortal(panel, dialog) : panel;
}
