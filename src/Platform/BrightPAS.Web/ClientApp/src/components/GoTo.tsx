import { useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { tx } from '../i18n';

interface Item { label: string; group: string; href: string }

/**
 * Quick "Go to" (Ctrl+K, or the button in the top bar): type a few letters of any screen in your menu and press Enter.
 * The list is read from the menu itself, so it only ever offers screens this person can use.
 */
export default function GoTo() {
  const [open, setOpen] = useState(false);
  const [q, setQ] = useState('');
  const [items, setItems] = useState<Item[]>([]);
  const [sel, setSel] = useState(0);
  const ref = useRef<HTMLDialogElement>(null);
  const navigate = useNavigate();

  const show = () => {
    const links = Array.from(document.querySelectorAll<HTMLAnchorElement>('#mainnav a[href]'));
    const seen = new Set<string>();
    setItems(links.map((a) => ({
      label: (a.firstChild?.textContent ?? a.textContent ?? '').trim(),
      group: a.closest('details')?.querySelector('summary')?.firstChild?.textContent?.trim() ?? 'Main',
      href: a.getAttribute('href') ?? '/',
    })).filter((i) => i.label && !seen.has(i.href) && seen.add(i.href)));
    setQ(''); setSel(0); setOpen(true);
  };

  useEffect(() => {
    const key = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); show(); }
    };
    window.addEventListener('keydown', key);
    return () => window.removeEventListener('keydown', key);
  }, []);

  useEffect(() => {
    const d = ref.current;
    if (!d) return;
    if (open && !d.open) d.showModal();
    if (!open && d.open) d.close();
    const cancel = (e: Event) => { e.preventDefault(); setOpen(false); };
    d.addEventListener('cancel', cancel);
    return () => d.removeEventListener('cancel', cancel);
  }, [open]);

  const matches = useMemo(() => {
    const words = q.toLowerCase().split(/\s+/).filter(Boolean);
    return items.filter((i) => words.every((w) => `${i.label} ${i.group}`.toLowerCase().includes(w))).slice(0, 12);
  }, [q, items]);

  const go = (i: Item | undefined) => { if (!i) return; setOpen(false); navigate(i.href); };

  return (
    <>
      <button type="button" className="top-btn" onClick={show} aria-haspopup="dialog">
        <span aria-hidden="true">⌕</span><span className="lbl">{tx('Go to…')}</span><kbd>{tx('Ctrl K')}</kbd>
      </button>
      <dialog ref={ref} className="palette" aria-label={tx('Go to a screen')}>
        {open && (
          <>
            <input className="palette-input" autoFocus placeholder={tx('Type a screen, e.g. theatre, invoices, users')} value={q}
              role="combobox" aria-expanded="true" aria-controls="goto-list" aria-activedescendant={matches[sel] ? `goto-${sel}` : undefined} aria-label={tx('Screen name')}
              onChange={(e) => { setQ(e.target.value); setSel(0); }}
              onKeyDown={(e) => {
                if (e.key === 'ArrowDown') { e.preventDefault(); setSel((s) => Math.min(s + 1, matches.length - 1)); }
                else if (e.key === 'ArrowUp') { e.preventDefault(); setSel((s) => Math.max(s - 1, 0)); }
                else if (e.key === 'Enter') { e.preventDefault(); go(matches[sel]); }
              }} />
            <ul className="palette-list" id="goto-list" role="listbox" aria-label={tx('Screens')}>
              {matches.map((m, i) => (
                <li key={m.href} id={`goto-${i}`} role="option" aria-selected={i === sel} onMouseEnter={() => setSel(i)} onClick={() => go(m)}>
                  <span>{m.label}</span><span className="grp">{m.group}</span>
                </li>
              ))}
              {matches.length === 0 && <li aria-disabled="true">{tx('No screen called that in your menu.')}</li>}
            </ul>
            <div className="palette-foot">{tx('↑ ↓ to choose · Enter to open · Esc to close')}</div>
          </>
        )}
      </dialog>
    </>
  );
}
