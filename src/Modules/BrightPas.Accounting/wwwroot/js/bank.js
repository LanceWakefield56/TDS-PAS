// Bank: matching statement lines, importing a statement, and money in, out and between accounts.
import { h, api, post, state, accounts, accountSelect, accountName, banks, taxes, select, options, btn, linkBtn, money, date, table, td, num, dialog, confirm, attempt, toast, pickFile, readText, field, go, dollars, del } from './core.js';
import { departmentField } from './lines.js';

const changed = () => window.dispatchEvent(new Event('books-changed'));

export default async function bank(p) {
  await accounts(true); const list = banks(); if (!list.length) return [h('h1', null, 'Bank'), h('p', { class: 'card' }, 'Add a bank account under Accounts first.')];
  const id = Number(p.account) || (list.find(a => a.waiting) ?? list[0]).id, status = p.show ?? 'New'; const account = list.find(a => a.id === id) ?? list[0]; const [lines, rules] = await Promise.all([api(`bank/${account.id}/lines?status=${status}`), api('rules')]);
  const body = h('div'), acceptBar = h('div', { class: 'between' }); const nav = (a, s) => go(`#/bank?account=${a}&show=${s}`);
  const done = (row, text) => { row.remove(); lines.splice(lines.findIndex(l => l.row === row), 1); bar(); if (text) toast(text); if (!lines.length) render(); changed(); };
  const bar = () => { const n = lines.filter(l => l.suggestion?.strong).length; acceptBar.replaceChildren(...(status === 'New' && lines.length ? [h('span', { class: 'muted' }, `${account.waiting > lines.length && lines.length === 200 ? account.waiting : lines.length} to match`), state.canEdit && n > 1 ? btn(`Accept all ${n} confident matches`, async () => { const r = await post(`bank/${account.id}/accept`); toast(`${r.done} matched${r.left ? `, ${r.left} left for you` : ''}.`); window.dispatchEvent(new Event('reload-page')); }, 'main') : ''] : [])); };
  const render = () => { bar(); body.replaceChildren(status === 'New' ? lines.length ? h('div', null, lines.map(l => l.row = newLine(l, account, done))) : h('p', { class: 'empty' }, 'All matched. Import a statement when you have a new one.')
    : table(['Date', 'Description', status === 'Matched' ? 'Matched to' : '', { n: 'Amount' }, ''], lines.map(l => h('tr', null, td(date(l.date), 'nowrap'), td(l.description), td(l.entryId ? h('a', { href: `#/entry/${l.entryId}?from=bank` }, l.matchedTo ?? 'View') : ''), num(l.amount), td(state.canEdit && linkBtn('Undo', async e => { if (await attempt(() => post(`bank/lines/${l.id}/undo`), 'Back in the list to match.')) window.dispatchEvent(new Event('reload-page')); })))))); };
  render();
  return [h('div', { class: 'head' }, h('div', { class: 'stack' }, h('h1', null, 'Bank'), h('div', { class: 'row' }, select(list.map(a => [a.id, a.name]), account.id, { 'aria-label': 'Bank account', class: 'w-m', onchange: e => nav(e.target.value, status) }), h('span', null, 'Balance in the books: ', h('b', null, money(account.balance))))),
    state.canEdit && h('div', { class: 'row' }, btn('Transfer', () => transfer(account.id)), btn('Spend or receive money', () => spend(account.id)), btn('Import a statement', () => importStatement(account), 'main'))),
  h('section', { class: 'card' }, h('div', { class: 'between' }, h('div', { class: 'tabs' }, [['New', 'To match'], ['Matched', 'Matched'], ['Ignored', 'Ignored']].map(([s, t]) => h('button', { type: 'button', 'aria-pressed': String(s === status), onclick: () => nav(account.id, s) }, t))), acceptBar), body),
  rules.length > 0 && h('details', { class: 'card' }, h('summary', { class: 'strong' }, `Rules you've saved (${rules.length})`), table(['When it contains', 'Use', ''], rules.map(r => h('tr', null, td(r.contains), td(accountName(r.accountId)), td(state.canEdit && linkBtn('Remove', async () => { if (await attempt(() => del(`rules/${r.id}`), 'Rule removed.')) window.dispatchEvent(new Event('reload-page')); }))))))];
}

function newLine(l, account, done) {
  const row = h('div', { class: 'line-row' }), s = l.suggestion; const actions = h('div');
  const accept = async kind => { const r = await attempt(kind); if (r) done(row); };
  const code = () => {
    const suggested = s?.kind === 'account' ? s : null; const acc = accountSelect(suggested?.id, { props: { 'aria-label': 'Account' }, first: l.amount > 0 ? ['Income'] : ['Expense', 'CostOfSales'] }), tax = select(taxes, suggested?.tax ?? 'Gst', { 'aria-label': 'GST', hidden: !state.company.gstRegistered });
    acc.addEventListener('change', () => { const a = state.accounts.find(x => x.id === Number(acc.value)); if (a) tax.value = a.defaultTax; });
    return h('div', { class: 'code-form' }, acc, tax, btn('OK', async () => { if (!acc.value) throw new Error('Choose an account first.'); await accept(() => post(`bank/lines/${l.id}/code`, { accountId: Number(acc.value), tax: tax.value, remember: false })); }, suggested ? 'main' : ''), btn('More', () => more(l, account, acc.value, tax.value, () => done(row))));
  };
  if (!state.canEdit) actions.append(s?.label ?? ''); else if (s && s.kind !== 'account') actions.append(h('div', { class: 'between' }, h('span', { class: 'grow' }, s.label, !s.strong && h('span', { class: 'pill warn' }, 'Check')), btn('Match', () => accept(() => post(`bank/lines/${l.id}/match`, { kind: s.kind, id: s.id })), 'main'), linkBtn('Something else', () => actions.replaceChildren(code())))); else actions.append(code());
  row.append(h('span', { class: 'muted nowrap' }, date(l.date).replace(/ \d{4}$/, '')), h('span', null, l.description, l.reference && h('span', { class: 'muted small' }, ` ${l.reference}`)), h('b', { class: 'n nowrap' + (l.amount > 0 ? ' good' : '') }, money(l.amount, { sign: true })), actions); return row;
}

async function more(l, account, accountId, tax, done) {
  const types = l.amount > 0 ? ['Invoice', 'SupplierCredit'] : ['Bill', 'CreditNote']; const docs = (await Promise.all(['Invoice', 'Bill'].map(t => api(`documents?type=${t}&show=open`)))).flat().filter(d => types.includes(d.type)); const credit = d => d.type === types[1]; const others = banks().filter(b => b.id !== account.id);
  const how = [['account', 'Code it to an account'], docs.length && ['document', l.amount > 0 ? 'Match to an invoice or supplier refund' : 'Match to a bill or customer refund'], others.length && ['transfer', 'Transfer between my accounts'], ['ignore', "Ignore it, it's not needed in the books"]].filter(Boolean);
  const r = await dialog({ title: `${l.description}, ${money(l.amount)}`, ok: 'Save', values: { how: 'account', account: accountId, tax, rememberText: l.description.replace(/\s*\d[\d/-]*\s*$/, '') }, fields: [
    { name: 'how', label: 'What is it?', type: 'select', options: how, wide: true }, { name: 'account', label: 'Account', type: 'select', blank: 'Choose an account', options: state.accounts.filter(a => a.type !== 'Bank' && !a.archived && a.systemKey !== 'AR' && a.systemKey !== 'AP').map(a => [a.id, `${a.code} ${a.name}`]), when: v => v.how === 'account' }, { name: 'tax', label: 'GST', type: 'select', options: taxes, when: v => v.how === 'account' && state.company.gstRegistered }, ...departmentField().map(f => ({ ...f, when: v => v.how === 'account' })),
    { name: 'remember', label: 'Do the same next time', type: 'check', when: v => v.how === 'account' }, { name: 'rememberText', label: 'When the description contains', wide: true, when: v => v.how === 'account' && v.remember }, { name: 'document', label: 'Match to', type: 'select', wide: true, options: docs.map(d => [d.id, `${d.number || 'No number'} ${d.contact}, ${money(d.total - d.paid)} ${credit(d) ? 'credit to refund' : 'owing'}`]), when: v => v.how === 'document' }, { name: 'bank', label: l.amount < 0 ? 'Moved to' : 'Came from', type: 'select', options: others.map(b => [b.id, b.name]), when: v => v.how === 'transfer' }],
  submit: v => v.how === 'ignore' ? post(`bank/lines/${l.id}/ignore`) : v.how === 'account' ? (v.account ? post(`bank/lines/${l.id}/code`, { accountId: Number(v.account), tax: v.tax, departmentId: Number(v.departmentId) || null, remember: v.remember, rememberText: v.rememberText }) : Promise.reject(new Error('Choose an account.'))) : post(`bank/lines/${l.id}/match`, { kind: v.how, id: Number(v.how === 'document' ? v.document : v.bank) }) });
  if (r) done();
}

async function importStatement(account) {
  const [file] = await pickFile('.csv,.ofx,.qfx,.qif,.txt'); if (!file) return; if (file.size > 15e6) throw new Error('That file is too large.'); const text = await readText(file); let map = null; const holder = h('div', { class: 'stack' });
  const preview = async () => {
    const f = await post(`bank/${account.id}/import`, { text, map, preview: true }); map = f.map; const parts = [];
    if (map) {
      const cols = [[-1, 'None'], ...f.columns.map((c, i) => [i, c])]; const pick = (label, key, multi) => field(label, select(cols, multi ? map.description[0] ?? -1 : map[key], { onchange: async e => { const v = Number(e.target.value); map = { ...map, [key]: multi ? (v < 0 ? [] : [v]) : v }; await attempt(preview); } }));
      parts.push(h('details', { open: f.count === 0 }, h('summary', null, 'Check the columns'), h('div', { class: 'fields' }, pick('Date', 'date'), field('Date style', select([['false', 'Day first (31/12/2026)'], ['true', 'Month first (12/31/2026)']], String(map.monthFirst), { onchange: async e => { map = { ...map, monthFirst: e.target.value === 'true' }; await attempt(preview); } })), pick('Amount', 'amount'), pick('Money out', 'debit'), pick('Money in', 'credit'), pick('Description', 'description', true)),
        h('label', { class: 'check' }, h('input', { type: 'checkbox', checked: map.flipSign, onchange: async e => { map = { ...map, flipSign: e.target.checked }; await attempt(preview); } }), 'Swap money in and out')));
    }
    holder.replaceChildren(h('p', null, f.count ? `${f.count} transactions from ${date(f.from)} to ${date(f.to)}. In ${money(f.in)}, out ${money(-f.out)}.` : 'No transactions found yet. Choose the columns below.'), table(['Date', 'Description', { n: 'Amount' }], f.first.map(l => h('tr', null, td(date(l.date), 'nowrap'), td(l.description), num(l.amount))), ''), ...parts, f.problems.length ? h('details', null, h('summary', null, `${f.problems.length} row${f.problems.length === 1 ? '' : 's'} skipped`), h('ul', { class: 'notes small' }, f.problems.map(x => h('li', null, x)))) : '');
  };
  await preview(); const r = await dialog({ title: `Import into ${account.name}`, wide: true, extra: holder, ok: 'Import', submit: () => post(`bank/${account.id}/import`, { text, map, preview: false }) });
  if (r) { toast(`${r.added} added${r.duplicates ? `, ${r.duplicates} already there` : ''}.`); go(`#/bank?account=${account.id}&show=New`); window.dispatchEvent(new Event('reload-page')); }
}

export async function spend(bankId, receipt) {
  const r = await dialog({ title: 'Spend or receive money', values: { way: 'out', date: state.today, bank: bankId, tax: 'Gst' }, fields: [{ name: 'way', label: 'Direction', type: 'select', options: [['out', 'Money out'], ['in', 'Money in']] }, { name: 'date', label: 'Date', type: 'date' }, { name: 'description', label: 'Who or what', wide: true }, { name: 'amount', label: 'Amount including GST', type: 'money' }, { name: 'bank', label: 'Bank account', type: 'select', options: banks().map(b => [b.id, b.name]) },
    { name: 'account', label: 'Account', type: 'account', blank: 'Choose an account', options: state.accounts.filter(a => a.type !== 'Bank' && !a.archived && a.systemKey !== 'AR' && a.systemKey !== 'AP').map(a => [a.id, `${a.code} ${a.name}`]) }, { name: 'tax', label: 'GST', type: 'select', options: taxes, when: () => state.company.gstRegistered }, ...departmentField()], intro: "Use this for things that won't come through on a bank statement import, or to record them early.",
  submit: v => { if (!v.amount || v.amount < 0) throw new Error('Enter an amount.'); if (!v.date) throw new Error('Enter a date.'); return post('money', { date: v.date, description: v.description ?? '', bankAccountId: Number(v.bank), amount: v.way === 'in' ? v.amount : -v.amount, accountId: v.account ?? 0, tax: v.tax, departmentId: Number(v.departmentId) || null }); } });
  if (r) { toast('Saved.'); window.dispatchEvent(new Event('reload-page')); }
}
async function transfer(from) {
  if (banks().length < 2) throw new Error('Add a second bank account under Accounts first.'); const list = banks().map(b => [b.id, b.name]);
  const r = await dialog({ title: 'Transfer between accounts', values: { date: state.today, from, to: list.find(b => b[0] !== from)[0] }, fields: [{ name: 'from', label: 'From', type: 'select', options: list }, { name: 'to', label: 'To', type: 'select', options: list }, { name: 'date', label: 'Date', type: 'date' }, { name: 'amount', label: 'Amount', type: 'money' }], submit: v => post('transfers', { date: v.date, fromAccountId: Number(v.from), toAccountId: Number(v.to), amount: v.amount ?? 0 }) });
  if (r) { toast('Saved.'); window.dispatchEvent(new Event('reload-page')); }
}
