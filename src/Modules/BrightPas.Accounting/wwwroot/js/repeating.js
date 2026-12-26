// Repeating invoices and bills: the list, and the form.
import { h, api, post, put, del, state, accounts, select, field, btn, money, date, addMonths, table, openRow, td, num, confirm, toast, go } from './core.js';
import { lineEditor, includesGst } from './lines.js';
import { listTabs } from './documents.js';
const often = [['Weekly', 'Every week'], ['Fortnightly', 'Every two weeks'], ['Monthly', 'Every month'], ['TwoMonthly', 'Every two months'], ['Quarterly', 'Every three months'], ['Yearly', 'Every year']];
const words = { Invoice: { one: 'invoice', many: 'Invoices', page: 'sales', who: 'Customer', sale: true }, Bill: { one: 'bill', many: 'Bills', page: 'purchases', who: 'Supplier' } };

export async function repeatingList(p) {
  const type = p.type === 'Bill' ? 'Bill' : 'Invoice', w = words[type], list = await api(`repeating?type=${type}`); const does = { SaveDraft: 'Saves a draft', Approve: 'Approves it', ApproveAndEmail: 'Approves and emails it' };
  return [h('div', { class: 'head' }, h('h1', null, w.many), state.canEdit && h('div', { class: 'row' }, btn(`New repeating ${w.one}`, () => go(`#/repeat?type=${type}&from=${w.page}`), 'main'))),
    h('section', { class: 'card' }, h('div', { class: 'tabs' }, listTabs(type, 'repeating')), list.some(r => r.problem) && h('div', { class: 'error', role: 'alert' }, 'Some of these could not be made. Open each one to see why. They are tried again every few minutes.'),
      table([w.who, 'How often', 'Next', 'What happens', 'Status', { n: 'Amount' }], list.map(r => openRow(() => go(`#/repeat/${r.id}?type=${type}&from=${w.page}`), r.contact, td(often.find(o => o[0] === r.frequency)?.[1]), td(r.endDate && r.nextDate > r.endDate ? 'Finished' : date(r.nextDate), 'nowrap'), td(does[r.action]), td(h('span', { class: 'pill ' + (r.problem ? 'bad' : r.paused ? 'warn' : 'good') }, r.problem ? 'Problem' : r.paused ? 'Paused' : 'On')), num(r.amount))), `Nothing repeats yet. Use this for ${w.sale ? 'rent, retainers and anything else you bill' : 'rent, power, leases and anything else you pay'} on a regular day.`))];
}

/** A copied invoice repeats a month after the original, or from today. */
const next = from => { const d = from ? addMonths(from.date, 1) : state.today; return d > state.today ? d : state.today; };

export async function repeatingEdit(p) {
  const [saved, contacts, , from] = await Promise.all([p.id ? api(`repeating/${p.id}`) : null, api('contacts'), accounts(), p.copy ? api(`documents/${p.copy}`) : null]); const type = saved?.type ?? p.type, w = words[type], d = saved ?? from;
  const who = h('input', { list: 'people', value: saved?.contact.name ?? from?.contact ?? '', autocomplete: 'off' }), ref = h('input', { value: d?.reference ?? '' }), notes = h('textarea', { value: d?.notes ?? '' }), start = h('input', { type: 'date', value: saved?.nextDate ?? next(from) }), end = h('input', { type: 'date', value: saved?.endDate ?? '' }), every = select(often, saved?.frequency ?? 'Monthly'), incl = includesGst(d?.amountsIncludeGst);
  const rule = select([['DaysAfter', 'Days after its date'], ['DayOfNextMonth', 'Day of the next month']], saved?.dueRule ?? 'DaysAfter'), days = h('input', { class: 'num', type: 'number', min: 0, value: saved?.dueDays ?? 20 }), action = select([['SaveDraft', 'Save a draft for me to check'], ['Approve', 'Approve it'], ...(w.sale ? [['ApproveAndEmail', 'Approve it and email it']] : [])], saved?.action ?? 'SaveDraft'), paused = h('input', { type: 'checkbox', checked: saved?.paused });
  const editor = lineEditor({ lines: d?.lines?.map(l => ({ ...l, orderLineId: undefined })), sale: w.sale, includes: incl });
  const save = async () => {
    if (!start.value) throw new Error('Enter the date of the next one.'); const known = contacts.find(c => c.name.toLowerCase() === who.value.trim().toLowerCase()); const lines = editor.read().map(l => ({ ...l, orderLineId: null }));
    const b = { type, contactId: known?.id, contactName: who.value, reference: ref.value, notes: notes.value, amountsIncludeGst: incl.value === 'true', frequency: every.value, startDate: start.value, endDate: end.value || null, dueRule: rule.value, dueDays: Number(days.value) || 0, action: action.value, paused: paused.checked, lines }; await (saved ? put(`repeating/${saved.id}`, b) : post('repeating', b)); toast('Saved.'); go(`#/repeating?type=${type}&from=${w.page}`);
  };
  return [h('div', { class: 'head' }, h('h1', null, saved ? `Repeating ${w.one} for ${saved.contact.name}` : `New repeating ${w.one}`), saved && state.canEdit && btn('Delete', () => confirm(`Stop repeating this ${w.one}?`, `The ${w.one}s already made stay in the books.`, 'Delete', async () => { await del(`repeating/${saved.id}`); go(`#/repeating?type=${type}&from=${w.page}`); }), 'danger')), saved?.problem && h('p', { class: 'error', role: 'alert' }, saved.problem),
    h('section', { class: 'card' }, h('datalist', { id: 'people' }, contacts.filter(c => !c.archived).map(c => h('option', { value: c.name }))),
      h('div', { class: 'fields' }, field(w.who, who), field('How often', every), field(saved ? 'Next one' : 'First one', start), field('Stop after', end, 'Leave blank to keep going.'), field('When it comes round', action), field('Reference', ref), field('Due', rule), field('Which day, or how many days', days), state.company.gstRegistered && field('GST', incl)), editor.node, h('p', { class: 'muted small' }, 'Type {month} in a description to have the month filled in, such as October 2026.'), field('Notes', notes), h('label', { class: 'check' }, paused, 'Pause it. Ones missed while it is paused are not made later.'),
      h('div', { class: 'row end' }, btn('Cancel', () => history.back()), state.canEdit && btn('Save', save, 'main')))];
}
