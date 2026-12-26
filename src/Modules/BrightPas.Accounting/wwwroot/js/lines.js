// The table of lines used by invoices, bills, repeating ones and purchase orders.
import { state, h, accountSelect, select, taxes, linkBtn, btn, money } from './core.js';

/** A department picker. Null when no departments are set up, so nobody sees a box they don't use. */
export function departmentSelect(value, props = {}) {
  const list = (state.departments ?? []).filter(d => !d.archived || d.id === value);
  return list.length ? select(list.map(d => [d.id, d.name]), value, { 'aria-label': 'Department', ...props }, 'No department') : null;
}
export const departmentName = id => (state.departments ?? []).find(d => d.id === id)?.name ?? '';
/** Department as a dialog field, or nothing when there are none. */
export const departmentField = value => (state.departments ?? []).some(d => !d.archived || d.id === value) ? [{ name: 'departmentId', label: 'Department', type: 'select', blank: 'No department', options: state.departments.filter(d => !d.archived || d.id === value).map(d => [d.id, d.name]) }] : [];

const amountIn = input => { const v = Number(input.value.replace(/[$,\s]/g, '')); return Number.isFinite(v) ? v : NaN; };

/** sale: income accounts come first. includes: the "amounts include GST" picker. read() gives the lines as the API wants them, or throws with the reason. */
export function lineEditor({ lines: start, sale, includes }) {
  const c = state.company, usual = sale ? state.accounts.find(a => a.type === 'Income' && !a.archived) : null; const body = h('tbody'), totals = h('tbody'), lines = [], byDepartment = !!departmentSelect() || (start ?? []).some(l => l?.departmentId);
  const sum = () => {
    let net = 0, gst = 0; const inclusive = includes.value === 'true';
    for (const l of lines) { const a = Math.round(amountIn(l.qty) * amountIn(l.price) * 100) || 0, t = c.gstRegistered && l.tax.value === 'Gst' ? Math.round(inclusive ? a * c.gstRate / (10000 + c.gstRate) : a * c.gstRate / 10000) : 0; l.amount.textContent = money(a); net += inclusive ? a - t : a; gst += t; }
    totals.replaceChildren(...[c.gstRegistered && ['Subtotal', net], c.gstRegistered && ['GST', gst], ['Total', net + gst, 'total']].filter(Boolean).map(([a, b, k]) => h('tr', { class: k }, h('td', null, a), h('td', { class: 'n' }, money(b)))));
  };
  const addLine = l => {
    const desc = h('input', { value: l?.description ?? '', 'aria-label': 'Description' }), qty = h('input', { value: l?.quantity ?? 1, class: 'num', inputmode: 'decimal', 'aria-label': 'Quantity' }), price = h('input', { value: l?.unitPrice ?? '', class: 'num', inputmode: 'decimal', 'aria-label': 'Price' }), acc = accountSelect(l?.accountId ?? usual?.id, { props: { 'aria-label': 'Account' }, first: sale ? ['Income'] : ['Expense', 'CostOfSales', 'FixedAsset'] }), dept = departmentSelect(l?.departmentId), tax = select(taxes, l?.tax ?? usual?.defaultTax ?? 'Gst', { 'aria-label': 'GST' }), amount = h('td', { class: 'n' });
    acc.addEventListener('change', () => { const a = state.accounts.find(x => x.id === Number(acc.value)); if (a) tax.value = a.defaultTax; sum(); });
    const line = { desc, qty, price, acc, dept, tax, amount, orderLineId: l?.orderLineId }; line.row = h('tr', null, h('td', { class: 'edit grow' }, desc), h('td', { class: 'edit w-q' }, qty), h('td', { class: 'edit w-s' }, price), h('td', { class: 'edit w-m' }, acc), byDepartment && h('td', { class: 'edit w-m' }, dept), c.gstRegistered && h('td', { class: 'edit w-s' }, tax), amount, h('td', null, linkBtn('Remove', () => { if (lines.length < 2) return; lines.splice(lines.indexOf(line), 1); line.row.remove(); sum(); }))); lines.push(line); body.append(line.row);
  };
  for (const l of start?.length ? start : [null]) addLine(l); sum(); body.addEventListener('input', sum); includes.addEventListener('change', sum);
  const read = () => lines.filter(l => l.desc.value.trim() || l.price.value.trim()).map(l => {
    if (Number.isNaN(amountIn(l.qty)) || Number.isNaN(amountIn(l.price)) || !l.price.value.trim()) throw new Error('Check the quantities and prices.');
    return { description: l.desc.value, quantity: amountIn(l.qty), unitPrice: amountIn(l.price), accountId: Number(l.acc.value) || 0, departmentId: Number(l.dept?.value) || null, tax: l.tax.value, orderLineId: l.orderLineId };
  });
  const node = h('div', { class: 'stack' }, h('div', { class: 'scroll', tabindex: 0, role: 'region', 'aria-label': 'Lines' }, h('table', null, h('thead', null, h('tr', null, h('th', null, 'Description'), h('th', { class: 'n' }, 'Quantity'), h('th', { class: 'n' }, 'Price'), h('th', null, 'Account'), byDepartment && h('th', null, 'Department'), c.gstRegistered && h('th', null, 'GST'), h('th', { class: 'n' }, 'Amount'), h('th', null, h('span', { class: 'muted' }, '')))), body)),
    h('div', { class: 'between' }, btn('Add a line', () => { addLine(); sum(); lines.at(-1).desc.focus(); }), h('table', { class: 'totals' }, totals)));
  return { node, read };
}
export const includesGst = value => select([['false', 'Amounts exclude GST'], ['true', 'Amounts include GST']], String(value ?? false), { 'aria-label': 'GST in amounts', class: 'w-m' });
