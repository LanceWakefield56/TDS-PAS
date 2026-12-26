import { h, svg, money, dollars, date, monthName } from './core.js';

function ticks(min, max, count = 5) {
  const raw = (max - min || 1) / count, p = 10 ** Math.floor(Math.log10(raw)), step = [1, 2, 2.5, 5, 10].map(m => m * p).find(s => s >= raw) ?? raw; const out = [];
  for (let v = Math.floor(min / step) * step; v <= max + step * .999; v += step) out.push(Math.round(v)); return out;
}
const compact = c => { const v = Math.abs(c / 100), s = c < 0 ? '\u2212' : ''; return v >= 1e6 ? `${s}$${+(v / 1e6).toFixed(2)}M` : v >= 1e3 ? `${s}$${+(v / 1e3).toFixed(1)}K` : `${s}$${Math.round(v)}`; };

/** Cash over time: past month-ends, the expected line and its likely range, and optionally a what-if beside it. */
export function cashChart({ history = [], base, what, whatName, buffer = 0, height = 330 }) {
  const box = h('div', { class: 'chart' }); let width = 0;
  const draw = () => {
    const w = box.clientWidth; if (!w || w === width) return; width = w; box.replaceChildren();
    const days = base.days, first = Date.parse(days[0].date), day = 864e5;
    const past = history.slice(0, -1).map(m => { const [y, mo] = m.month.split('-').map(Number); return { t: Date.UTC(y, mo, 0), v: m.closing }; }).filter(p => p.t < first).slice(-6);
    const pts = days.map((d, i) => ({ t: Date.parse(d.date), ...d, what: what?.days[i] })); const shade = what ?? base;
    const t0 = past[0]?.t ?? first, t1 = pts.at(-1).t; const all = [...past.map(p => p.v), ...days.map(d => d.expected), ...shade.days.flatMap(d => [d.low, d.high, d.expected]), buffer, 0];
    const yt = ticks(Math.min(...all), Math.max(...all)), lo = yt[0], hi = yt.at(-1); const L = 62, R = 14, T = 14, B = 28; const x = t => L + (t - t0) / (t1 - t0) * (w - L - R), y = v => T + (hi - v) / (hi - lo) * (height - T - B);
    const path = l => l.map((p, i) => `${i ? 'L' : 'M'}${x(p[0]).toFixed(1)} ${y(p[1]).toFixed(1)}`).join('');
    const s = svg('svg', { viewBox: `0 0 ${w} ${height}`, height, role: 'img', 'aria-label': `Cash forecast. Expected to end at ${dollars(base.closing)}${what ? `, or ${dollars(what.closing)} with ${whatName}` : ''}. The table below has the figures.` });
    for (const v of yt) s.append(svg('line', { x1: L, x2: w - R, y1: y(v), y2: y(v), class: v === 0 ? 'zero' : 'grid-line' }), svg('text', { x: L - 8, y: y(v) + 4, 'text-anchor': 'end' }, compact(v)));
    const months = []; for (let d = new Date(t0), m = new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth() + 1, 1)); m.getTime() <= t1; m.setUTCMonth(m.getUTCMonth() + 1)) months.push(new Date(m)); const every = Math.ceil(months.length / Math.max(2, (w - L) / 62));
    months.forEach((m, i) => { if (i % every === 0 && x(+m) < w - 24) s.append(svg('text', { x: x(+m), y: height - 8, 'text-anchor': 'middle' }, monthName(m.toISOString().slice(0, 7)))); });
    s.append(svg('path', { d: path(shade.days.map((d, i) => [pts[i].t, d.high])) + shade.days.map((d, i) => [pts[i].t, d.low]).reverse().map(p => `L${x(p[0]).toFixed(1)} ${y(p[1]).toFixed(1)}`).join('') + 'Z', class: what ? 'a-what' : 'a-base' }));
    if (buffer > 0) s.append(svg('line', { x1: L, x2: w - R, y1: y(buffer), y2: y(buffer), class: 'ref' }), svg('text', { x: L + 4, y: y(buffer) + 16, class: 'halo' }, `Cash buffer ${dollars(buffer)}`));
    if (past.length) s.append(svg('path', { d: path([...past.map(p => [p.t, p.v]), [first, base.opening]]), class: 'line c-hist' }));
    s.append(svg('path', { d: path(pts.map(p => [p.t, p.expected])), class: 'line c-base' })); if (what) s.append(svg('path', { d: path(pts.map(p => [p.t, p.what.expected])), class: 'line c-what' }));
    const end = pts.at(-1); s.append(svg('circle', { cx: x(end.t), cy: y(end.expected), r: 4.5, class: 'f-base ring' })); if (what) s.append(svg('circle', { cx: x(end.t), cy: y(end.what.expected), r: 4.5, class: 'f-what ring' }));
    const label = s.querySelector('.halo'); if (label) s.append(label);
    const cross = svg('line', { y1: T, y2: height - B, class: 'cross', visibility: 'hidden' }); s.append(cross); const tip = h('div', { class: 'tip', hidden: true }); box.append(s, tip); let at = -1;
    const show = i => {
      at = Math.max(0, Math.min(pts.length - 1, i)); const p = pts[at], px = x(p.t); cross.setAttribute('x1', px); cross.setAttribute('x2', px); cross.setAttribute('visibility', 'visible'); const k = (l, v) => h('div', { class: 'k' }, h('span', null, l), h('b', null, dollars(v)));
      tip.replaceChildren(h('div', { class: 'strong' }, date(p.date)), k(what ? 'As things stand' : 'Expected', p.expected), ...(what ? [k('With the what-if', p.what.expected)] : []), k('Likely low', (p.what ?? p).low), k('Likely high', (p.what ?? p).high)); tip.hidden = false; tip.style.left = `${px > w - 215 ? px - tip.offsetWidth - 12 : px + 12}px`;
    };
    const hide = () => { tip.hidden = true; cross.setAttribute('visibility', 'hidden'); }; s.addEventListener('pointermove', e => { const t = t0 + (e.clientX - s.getBoundingClientRect().left - L) / (w - L - R) * (t1 - t0); if (t < first - 3 * day) hide(); else show(Math.round((t - first) / day)); }); s.addEventListener('pointerleave', hide);
    s.setAttribute('tabindex', 0); s.addEventListener('keydown', e => { const step = { ArrowRight: 7, ArrowLeft: -7 }[e.key]; if (step) { e.preventDefault(); show(at + step); } }); s.addEventListener('blur', hide);
  };
  new ResizeObserver(draw).observe(box);
  return h('div', { class: 'stack' }, h('div', { class: 'legend' }, history.length > 1 && h('span', null, h('i', { class: 'key hist' }), 'Past'), h('span', null, h('i', { class: 'key' }), what ? 'As things stand' : 'Expected'), what && h('span', null, h('i', { class: 'key what' }), whatName), h('span', null, h('i', { class: 'key band' + (what ? ' what' : '') }), 'Likely range (8 times in 10)')), box);
}

/** For each uncertain item: where cash ends if it does and doesn't happen. */
export function impactChart(impacts) {
  const box = h('div', { class: 'chart' }); let width = 0;
  const draw = () => {
    const w = box.clientWidth; if (!w || w === width) return; width = w; box.replaceChildren(); const row = 54, L = 8, R = 8, height = impacts.length * row + 26; const all = impacts.flatMap(i => [i.closingIfNot, i.closingIfSo]); let lo = Math.min(...all), hi = Math.max(...all); const pad = (hi - lo || 1e5) * .14; lo -= pad; hi += pad; const x = v => L + 34 + (v - lo) / (hi - lo) * (w - L - R - 68);
    const s = svg('svg', { viewBox: `0 0 ${w} ${height}`, height, role: 'img', 'aria-label': impacts.map(i => `${i.name}: ends at ${dollars(i.closingIfSo)} if it happens, ${dollars(i.closingIfNot)} if not`).join('. ') });
    impacts.forEach((i, n) => {
      const cy = n * row + 32, a = x(i.closingIfNot), b = x(i.closingIfSo), left = a < b; s.append(svg('text', { x: L, y: n * row + 13, class: 'on' }, i.name), svg('line', { x1: a, x2: b, y1: cy, y2: cy, class: 'span' }), svg('circle', { cx: a, cy, r: 5, class: 'f-hist ring' }), svg('circle', { cx: b, cy, r: 5, class: 'f-what ring' }));
      s.append(svg('text', { x: a, y: cy + 17, 'text-anchor': Math.abs(a - b) < 80 ? (left ? 'end' : 'start') : 'middle' }, compact(i.closingIfNot)), svg('text', { x: b, y: cy + 17, 'text-anchor': Math.abs(a - b) < 80 ? (left ? 'start' : 'end') : 'middle' }, compact(i.closingIfSo)));
    }); box.append(s);
  };
  new ResizeObserver(draw).observe(box);
  return h('div', { class: 'stack' }, h('div', { class: 'legend' }, h('span', null, h('i', { class: 'key what' }), 'Cash at the end if it happens'), h('span', null, h('i', { class: 'key hist' }), "If it doesn't")), box);
}
