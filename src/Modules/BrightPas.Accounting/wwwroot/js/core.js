// Shared helpers. Elements are built with h(), which only ever sets text, so nothing imported can run as markup.
export const state = {};

export function h(tag, props, ...kids) {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(props ?? {})) {
    if (v === undefined || v === null || v === false) continue;
    if (k.startsWith('on')) el.addEventListener(k.slice(2), v);
    else if (k === 'class') el.className = v;
    else if (k === 'value') el.value = v;
    else if (k === 'checked' || k === 'disabled' || k === 'hidden' || k === 'open' || k === 'multiple') el[k] = !!v;
    else el.setAttribute(k, v === true ? '' : v);
  }
  add(el, kids); return el;
}
export function add(el, kids) { for (const k of [kids].flat(9)) if (k !== null && k !== undefined && k !== false) el.append(k); return el; }
export function svg(tag, attrs, ...kids) { const el = document.createElementNS('http://www.w3.org/2000/svg', tag); for (const [k, v] of Object.entries(attrs ?? {})) if (v !== undefined && v !== null) el.setAttribute(k, v); add(el, kids); return el; }

/** The full address of an API path. Another application can keep the API somewhere other than under the screens (see index.html). */
export const apiUrl = path => document.querySelector('meta[name=api]').content + path;
/** Another website can't add these. The second is the one BrightPAS looks for. */
const SENT_BY_US = { 'X-BrightPas': '1', 'X-BrightPAS-Request': '1' };
/** The reason in an error reply: ours is "error"; BrightPAS sends "message" or a list called "errors". */
const reason = data => data?.message ?? data?.errors?.join(' ') ?? data?.error;

export async function api(path, method = 'GET', body) {
  const opts = { method, headers: { ...SENT_BY_US } };
  if (body instanceof Blob) opts.body = body;
  else if (body !== undefined) { opts.body = JSON.stringify(body); opts.headers['Content-Type'] = 'application/json'; }
  let r;
  try { r = await fetch(apiUrl(path), opts); } catch { throw new Error("Can't reach the app. Check that it is still running."); }
  if (r.status === 401) { location.reload(); throw new Error('Please sign in again.'); }
  const text = await r.text(); let data; try { data = text ? JSON.parse(text) : null; } catch { data = null; }
  if (!r.ok) throw new Error(reason(data) ?? (r.status === 403 ? "You don't have permission to do that." : r.status === 404 ? 'That no longer exists.' : 'Something went wrong. Nothing was saved.'));
  return data;
}
export const post = (p, b) => api(p, 'POST', b ?? {});
export const put = (p, b) => api(p, 'PUT', b);
export const del = p => api(p, 'DELETE');

const culture = () => state.company?.culture || 'en-NZ';
const memo = new Map();
function fmt(key, make) { const k = key + culture(); if (!memo.has(k)) memo.set(k, make()); return memo.get(k); }
export function money(c, { whole = false, sign = false } = {}) {
  const f = fmt(`m${whole}${sign}`, () => new Intl.NumberFormat(culture(), { minimumFractionDigits: whole ? 0 : 2, maximumFractionDigits: whole ? 0 : 2, signDisplay: sign ? 'exceptZero' : 'negative' }));
  return f.format((c ?? 0) / 100).replace('-', '\u2212');
}
export const dollars = c => { const s = money(Math.abs(c), { whole: true }); return (c < 0 && s !== '0' ? '\u2212$' : '$') + s; };
export function toCents(s) { const t = String(s ?? '').replace(/[$,\s]/g, '').replace('\u2212', '-'); if (t === '' || !/^-?\d*\.?\d*$/.test(t) || !/\d/.test(t)) return null; return Math.round(Number(t) * 100 + (Number(t) < 0 ? -1e-7 : 1e-7)); }
export const plain = c => c === null || c === undefined ? '' : (c / 100).toFixed(2);

const parse = d => new Date(d + 'T00:00:00Z');
export const iso = d => d.toISOString().slice(0, 10);
export const date = d => d ? fmt('d', () => new Intl.DateTimeFormat(culture(), { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' })).format(parse(d)) : '';
export const shortDate = d => fmt('sd', () => new Intl.DateTimeFormat(culture(), { day: 'numeric', month: 'short', timeZone: 'UTC' })).format(parse(d));
export const monthName = (m, long) => fmt('mo' + !!long, () => new Intl.DateTimeFormat(culture(), long ? { month: 'long', year: 'numeric', timeZone: 'UTC' } : { month: 'short', timeZone: 'UTC' })).format(parse(m.length === 7 ? m + '-01' : m));
export const addDays = (d, n) => { const x = parse(d); x.setUTCDate(x.getUTCDate() + n); return iso(x); };
export const addMonths = (d, n) => { const x = parse(d), day = x.getUTCDate(); x.setUTCDate(1); x.setUTCMonth(x.getUTCMonth() + n); const last = new Date(Date.UTC(x.getUTCFullYear(), x.getUTCMonth() + 1, 0)).getUTCDate(); x.setUTCDate(Math.min(day, last)); return iso(x); };
export const monthStart = d => d.slice(0, 7) + '-01';
export const monthEnd = d => addDays(addMonths(monthStart(d), 1), -1);
export const yearStart = d => { let s = addMonths(`${d.slice(0, 4)}-${String(state.company.yearEndMonth).padStart(2, '0')}-01`, 1); return s > d ? addMonths(s, -12) : s; };

export function toast(text, bad) { const t = h('div', { class: 'toast' + (bad ? ' bad' : '') }, text); document.getElementById('toasts').append(t); setTimeout(() => t.remove(), bad ? 7000 : 3500); }
/** Runs something that may fail, showing the reason if it does. Returns undefined on failure. */
export async function attempt(work, done) { try { const r = await work(); if (done) toast(done); return r ?? true; } catch (e) { toast(e.message, true); return undefined; } }

export const btn = (text, onclick, cls = '') => h('button', { type: 'button', class: 'btn ' + cls, onclick: async e => { const b = e.currentTarget; if (b.disabled) return; b.disabled = true; try { await onclick(e); } catch (x) { toast(x.message, true); } finally { b.disabled = false; } } }, text);
export const linkBtn = (text, onclick) => h('button', { type: 'button', class: 'link', onclick }, text);
export const options = (list, value, blank) => [blank !== undefined && h('option', { value: '' }, blank), ...list.map(([v, t]) => { const o = h('option', { value: v }, t); if (String(v) === String(value ?? '')) o.selected = true; return o; })];
export const select = (list, value, props = {}, blank) => h('select', props, options(list, value, blank));
export const field = (label, control, hint, cls = '') => h('label', { class: 'f ' + cls }, label, control, hint && h('span', { class: 'hint' }, hint));
export const table = (heads, rows, empty = 'Nothing here yet.', cls) => rows.length ? h('div', { class: 'scroll', tabindex: 0, role: 'region', 'aria-label': 'Table' }, h('table', { class: cls }, h('thead', null, h('tr', null, heads.map(x => typeof x === 'string' ? h('th', null, x) : h('th', { class: 'n' }, x.n)))), h('tbody', null, rows))) : h('p', { class: 'empty' }, empty);
export const go = (hash) => { location.hash = hash; };
/** A table row that opens something, by mouse or keyboard. */
export const openRow = (open, first, ...cells) => h('tr', { class: 'click', onclick: e => { if (!e.target.closest('a,button,input,select')) open(); } }, h('td', null, h('button', { type: 'button', class: 'link', onclick: open }, first)), cells);
export const td = (v, cls) => h('td', { class: cls }, v);
export const num = (c, o) => h('td', { class: 'n' + (c < 0 ? ' bad' : '') }, money(c, o));

/** A dialog with a form. Fields: { name, label, type, options, hint, wide, when }. submit gets the values and may throw. */
export function dialog({ title, intro, fields = [], values = {}, submit, ok = 'Save', danger, wide, extra }) {
  return new Promise(resolve => {
    const controls = {}, rows = {};
    const error = h('div', { class: 'error', role: 'alert', hidden: true });
    const read = () => { const v = {}; for (const f of fields) { const c = controls[f.name]; if (!c) continue; v[f.name] = f.type === 'check' ? c.checked : f.type === 'money' ? toCents(c.value) : f.type === 'number' ? (c.value === '' ? null : Number(c.value)) : f.type === 'account' ? (c.value ? Number(c.value) : null) : c.value === '' ? null : c.value; } return v; };
    const refresh = () => { const v = read(); for (const f of fields) if (f.when) rows[f.name].hidden = !f.when(v); };
    for (const f of fields) {
      const v = values[f.name]; let c;
      if (f.type === 'check') { c = h('input', { type: 'checkbox', checked: v }); rows[f.name] = h('label', { class: 'check wide' }, c, f.label); }
      else {
        c = f.type === 'select' || f.type === 'account' ? select(f.options, v, {}, f.blank) : f.type === 'area' ? h('textarea', { value: v ?? '', rows: f.rows })
          : h('input', { type: { date: 'date', number: 'number', password: 'password', email: 'email' }[f.type] ?? 'text', value: f.type === 'money' ? plain(v) : v ?? '', inputmode: f.type === 'money' ? 'decimal' : undefined, class: f.type === 'money' || f.type === 'number' ? 'num' : undefined, step: f.type === 'number' ? 'any' : undefined, list: f.list, autocomplete: f.auto ?? 'off', placeholder: f.placeholder });
        rows[f.name] = field(f.label, c, f.hint, f.wide ? 'wide' : '');
      }
      controls[f.name] = c;
    }
    const save = h('button', { class: 'btn ' + (danger ? 'danger' : 'main'), type: 'submit' }, ok); let result;
    const d = h('dialog', { class: wide ? 'wide' : '', 'aria-label': title }, h('form', { method: 'dialog', novalidate: true, onsubmit: async e => {
      e.preventDefault(); if (save.disabled) return; error.hidden = true;
      for (const f of fields) if (f.type === 'money' && !rows[f.name].hidden && controls[f.name].value.trim() && toCents(controls[f.name].value) === null) { error.textContent = `${f.label}: enter an amount such as 125.50.`; error.hidden = false; return; }
      save.disabled = true;
      try { result = (await submit?.(read())) ?? true; d.close(); } catch (x) { error.textContent = x.message; error.hidden = false; } finally { save.disabled = false; }
    } }, h('h2', null, title), intro && (typeof intro === 'string' ? h('p', null, intro) : intro), fields.length > 0 && h('div', { class: 'fields' }, Object.values(rows)), extra, error, h('div', { class: 'row end' }, h('button', { class: 'btn', type: 'button', onclick: () => d.close() }, 'Cancel'), save)));
    d.addEventListener('close', () => { d.remove(); resolve(result); }); d.addEventListener('input', refresh); document.body.append(d); refresh(); d.showModal();
  });
}
export const confirm = (title, intro, ok, work) => dialog({ title, intro, ok, danger: true, submit: work });

// Accounts are used on nearly every page, so they are fetched once and refreshed after changes.
export async function accounts(fresh) { if (fresh || !state.accounts) state.accounts = await api('accounts'); return state.accounts; }
export const accountName = id => state.accounts?.find(a => a.id === id)?.name ?? '';
const groups = { Income: 'Income', CostOfSales: 'Cost of sales', Expense: 'Expense', CurrentAsset: 'Current asset', FixedAsset: 'Fixed asset', CurrentLiability: 'Current liability', LongTermLiability: 'Long-term liability', Equity: 'Equity', Bank: 'Bank' };
export const accountTypes = Object.entries(groups);
export function accountSelect(value, { props = {}, first = [], only, blank = 'Choose an account' } = {}) {
  const list = state.accounts.filter(a => (!a.archived || a.id === value) && (only ? only(a) : a.type !== 'Bank' && a.systemKey !== 'AR' && a.systemKey !== 'AP')); const order = [...first, ...Object.keys(groups).filter(g => !first.includes(g))];
  return h('select', props, h('option', { value: '' }, blank), order.map(g => { const l = list.filter(a => a.type === g); return l.length ? h('optgroup', { label: groups[g] }, options(l.map(a => [a.id, `${a.code} ${a.name}`]), value)) : null; }));
}
export const banks = () => state.accounts.filter(a => a.type === 'Bank' && !a.archived);
export const taxes = [['Gst', 'GST'], ['ZeroRated', 'Zero-rated'], ['None', 'No GST']];
export const csv = rows => rows.map(r => r.map(c => { let s = String(c ?? ''); if (typeof c !== 'number' && /^[=+\-@\t]/.test(s)) s = "'" + s; return /[",\n]/.test(s) ? `"${s.replaceAll('"', '""')}"` : s; }).join(',')).join('\r\n');
/** Asks the server for a file and saves it under the name the server gives. */
export async function saveFrom(path, body) {
  const r = await fetch(apiUrl(path), { method: 'POST', headers: { ...SENT_BY_US, 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  if (!r.ok) { let m; try { m = reason(await r.json()); } catch { m = null; } throw new Error(m ?? 'Something went wrong.'); }
  const name = /filename\*=UTF-8''([^;]+)/.exec(r.headers.get('Content-Disposition') ?? ''); const a = h('a', { href: URL.createObjectURL(await r.blob()), download: name ? decodeURIComponent(name[1]) : 'download' }); a.click(); setTimeout(() => URL.revokeObjectURL(a.href), 5000);
}
/** Reads a text file whatever encoding the bank used. */
export async function readText(file) { const b = await file.arrayBuffer(); const u = new Uint8Array(b); if (u[0] === 0xFF && u[1] === 0xFE) return new TextDecoder('utf-16le').decode(b); try { return new TextDecoder('utf-8', { fatal: true }).decode(b); } catch { return new TextDecoder('windows-1252').decode(b); } }
export function pickFile(accept, multiple) { return new Promise(r => { const i = h('input', { type: 'file', accept, multiple }); i.addEventListener('change', () => r([...i.files])); i.addEventListener('cancel', () => r([])); i.click(); }); }
/** Asks whether the file should have a password, then downloads it. A hospital can insist on one. */
export async function download(path, body) {
  const { required, minLength } = state.exports;
  return dialog({ title: 'Download', ok: 'Download', intro: required ? 'Files taken out of here need a password. Tell it to the person who opens the file, but not in the same email.' : 'Add a password if anyone else might see the file. Leave it blank if not.', fields: [{ name: 'password', label: required ? 'Password' : 'Password (optional)', wide: true, hint: `At least ${minLength} characters. A PDF asks for it when opened. Other files come in a locked zip, which needs a program such as 7-Zip to open.` }], submit: v => saveFrom(path, { ...body, password: v.password }) });
}
/** Downloads a table that is on the screen as a CSV file. */
export const downloadCsv = (name, rows) => download('export', { name, text: csv(rows) });
