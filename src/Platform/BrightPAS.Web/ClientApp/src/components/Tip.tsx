import { ReactNode, useEffect, useId, useRef, useState } from 'react';
import { useSession } from '../App';
import { dismissTip, dismissedTips } from '../prefs';
import { tx } from '../i18n';

/**
 * A small "?" beside a heading, field or button. Click, tap or focus it and press Enter to read a short explanation;
 * Esc or clicking elsewhere closes it. Hidden completely when the person has switched tips off (Display & help).
 */
export function Tip({ children, label = 'Tip', align }: { children: ReactNode; label?: string; align?: 'right' }) {
  const { me } = useSession();
  const [open, setOpen] = useState(false);
  const id = useId();
  const ref = useRef<HTMLSpanElement>(null);
  useEffect(() => {
    if (!open) return;
    const away = (e: MouseEvent) => { if (!ref.current?.contains(e.target as Node)) setOpen(false); };
    const esc = (e: KeyboardEvent) => { if (e.key === 'Escape') setOpen(false); };
    document.addEventListener('mousedown', away); document.addEventListener('keydown', esc);
    return () => { document.removeEventListener('mousedown', away); document.removeEventListener('keydown', esc); };
  }, [open]);
  if (me && me.ui && !me.ui.tips) return null;
  return (
    <span className="tip" ref={ref}>
      <button type="button" className="tip-btn" aria-label={label} aria-expanded={open} aria-describedby={open ? id : undefined}
        onClick={(e) => { e.preventDefault(); e.stopPropagation(); setOpen(!open); }}>?</button>
      {open && <span role="tooltip" id={id} className={`tip-bubble${align === 'right' ? ' right' : ''}`}>{children}</span>}
    </span>
  );
}

/** A tip at the top of a page. "Got it" hides it for this person on this computer; Display & help can bring them all back. */
export function PageTip({ id, children }: { id: string; children: ReactNode }) {
  const { me } = useSession();
  const user = me?.userName ?? '';
  const [hidden, setHidden] = useState(() => dismissedTips(user).includes(id));
  useEffect(() => {
    const again = () => setHidden(false);
    window.addEventListener('pas:tips-reset', again);
    return () => window.removeEventListener('pas:tips-reset', again);
  }, []);
  if (hidden || (me?.ui && !me.ui.tips)) return null;
  return (
    <aside className="page-tip" aria-label={tx('Tip')}>
      <span className="page-tip-icon" aria-hidden="true">i</span>
      <p>{children}</p>
      <button type="button" className="btn btn-light" onClick={() => { dismissTip(user, id); setHidden(true); }}>{tx('Got it')}</button>
    </aside>
  );
}
