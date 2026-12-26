import { h, apiUrl, api, post, del, state, accounts, accountSelect, banks, select, field, btn, money, plain, toCents, date, addDays, toast, attempt, pickFile, go, confirm, taxes } from './core.js';
import { departmentSelect } from './lines.js';
import { readText, preview } from './ocr.js';
const kinds = 'image/jpeg,image/png,image/webp,application/pdf';

export default async function receipts(p) {
  await accounts(); let list = await api('receipts'), current = p.id ? list.find(r => r.id === p.id) : list[0]; const contacts = await api('contacts'); const status = h('p', { class: 'muted', role: 'status' }), side = h('div', { class: 'tabs' }), panel = h('div');
  const drop = h('div', { class: 'drop' }, h('b', null, 'Drop receipts or bills here'), h('span', { class: 'muted' }, 'JPG, PNG, WebP or PDF. They are read on this computer and not sent to any outside service.'), btn('Choose files', async () => take(await pickFile(kinds, true)), 'main'), status);
  drop.addEventListener('dragover', e => { e.preventDefault(); drop.classList.add('over'); }); drop.addEventListener('dragleave', () => drop.classList.remove('over')); drop.addEventListener('drop', e => { e.preventDefault(); drop.classList.remove('over'); take([...e.dataTransfer.files]); });
  async function read(r, blob) { status.textContent = `Reading ${r.fileName}. The first one takes a little longer.`; r.fields = await post(`receipts/${r.id}/text`, { text: await readText(blob) }); r.read = true; }
  async function take(files) {
    for (const f of files) {
      try { status.textContent = `Adding ${f.name}`; const id = await post(`receipts?name=${encodeURIComponent(f.name)}`, f); list = await api('receipts'); const r = list.find(x => x.id === id); if (!current) current = r; tabs(); await read(r, new Blob([f], { type: r.contentType })); if (files.length === 1) current = r; if (current === r || current?.id === r.id) { current = r; await show(); } tabs(); }
      catch (e) { toast(`${f.name}: ${e.message}`, true); await show(); }
    }
    status.textContent = '';
  }
  const tabs = () => side.replaceChildren(...(list.length > 1 ? list.map(r => h('button', { type: 'button', 'aria-pressed': String(r.id === current?.id), onclick: () => { current = r; tabs(); show(); } }, r.fields?.supplier ?? r.fileName)) : []));
  const next = text => { toast(text); list = list.filter(r => r.id !== current.id); current = list[0]; tabs(); show(); window.dispatchEvent(new Event('books-changed')); };

  async function show() {
    if (!current) { panel.replaceChildren(h('p', { class: 'empty' }, state.canEdit ? 'No receipts waiting.' : 'Nothing waiting.')); return; }
    const r = current, f = r.fields ?? { check: ['supplier', 'date', 'total', 'gst'] }, pic = h('div', { class: 'preview', tabindex: 0, role: 'region', 'aria-label': 'The receipt' }, 'Loading'); fetch(apiUrl(`receipts/${r.id}/file`)).then(x => x.blob()).then(preview).then(x => pic.replaceChildren(...x)).catch(() => pic.replaceChildren('This file can\'t be shown.'));
    const who = h('input', { value: f.supplier ?? '', list: 'suppliers', autocomplete: 'off' }), day = h('input', { type: 'date', value: f.date ?? '' }), total = h('input', { class: 'num', inputmode: 'decimal', value: plain(f.total) }), gst = h('input', { class: 'num', inputmode: 'decimal', value: plain(f.gst) }), number = h('input', { value: f.invoiceNumber ?? '' }), acc = accountSelect(null, { first: ['Expense', 'CostOfSales', 'FixedAsset'] }), due = h('input', { type: 'date', value: f.dueDate ?? '' }), from = select(banks().map(b => [b.id, b.name]), banks()[0]?.id), what = h('input'), dept = departmentSelect();
    const how = select([['bill', 'A bill to pay later'], ['paid', 'Already paid, not on a bank statement yet']], f.dueDate || f.invoiceNumber ? 'bill' : 'paid'); const billOnly = [field('Bill number', number), field('Due', due)], paidOnly = [field('Paid from', from, 'When the bank line arrives, it is matched to this.')]; const swap = () => { billOnly.forEach(x => { x.hidden = how.value !== 'bill'; }); paidOnly.forEach(x => { x.hidden = how.value === 'bill'; }); }; how.addEventListener('change', swap); swap();
    const flag = (name, label, control, hint) => field(label, control, f.check.includes(name) ? hint : null, f.check.includes(name) ? 'flag' : ''); const work = Math.round((f.total ?? 0) * state.company.gstRate / (10000 + state.company.gstRate));
    const save = async () => {
      const t = toCents(total.value), g = gst.value.trim() ? toCents(gst.value) : 0; if (!t || t < 0) throw new Error('Enter the total.'); if (g === null || g < 0 || g >= t) throw new Error('Check the GST.'); if (!day.value) throw new Error('Enter the date.'); if (!who.value.trim()) throw new Error('Enter the supplier.'); if (!acc.value) throw new Error('Choose an account.'); const known = contacts.find(c => c.name.toLowerCase() === who.value.trim().toLowerCase());
      if (how.value === 'paid') await post('money', { date: day.value, description: who.value.trim() + (what.value.trim() ? `, ${what.value.trim()}` : ''), reference: number.value, bankAccountId: Number(from.value), amount: -t, accountId: Number(acc.value), tax: g ? 'Gst' : 'None', gst: g ? -g : null, contactId: known?.id, receiptId: r.id, departmentId: Number(dept?.value) || null });
      else await post('documents', { type: 'Bill', number: number.value, contactId: known?.id, contactName: who.value, date: day.value, dueDate: due.value || addDays(day.value, 20), amountsIncludeGst: true, lines: [{ description: what.value.trim() || r.fileName, quantity: 1, unitPrice: t / 100, accountId: Number(acc.value), tax: g ? 'Gst' : 'None', departmentId: Number(dept?.value) || null }], approve: true, receiptId: r.id, gst: g || null });
      next(how.value === 'paid' ? 'Expense saved.' : state.company.billApproval ? 'Bill saved. Larger ones wait for someone else to approve them.' : 'Bill saved.');
    };
    panel.replaceChildren(h('div', { class: 'review' }, pic, h('div', { class: 'stack' }, h('h2', null, r.fileName), !r.read ? h('div', { class: 'note between' }, "This one hasn't been read yet.", btn('Read it now', async () => { const b = await (await fetch(apiUrl(`receipts/${r.id}/file`))).blob(); await read(r, b); status.textContent = ''; show(); }, 'slim')) : f.check.length ? h('p', { class: 'note' }, 'Check the highlighted boxes against the picture.') : h('p', { class: 'note' }, 'Everything was found. Give it a quick look.'),
      h('div', { class: 'fields' }, h('datalist', { id: 'suppliers' }, contacts.map(c => h('option', { value: c.name }))), flag('supplier', 'Supplier', who, 'Not in your contacts yet.'), flag('date', 'Date', day, "Couldn't find it."), flag('total', 'Total including GST', total, 'Not certain about this.'), state.company.gstRegistered && flag('gst', 'GST', gst, f.gst === null || f.gst === undefined ? (f.total ? `Not found. ${money(work)} would be the full GST.` : 'Not found.') : "Isn't the usual share of the total."), field('What was it for', what), field('Account', acc), dept && field('Department', dept), field('This is', how), billOnly, paidOnly),
      state.canEdit && h('div', { class: 'row end' }, btn('Delete', () => confirm('Delete this receipt?', 'The picture is removed for good.', 'Delete', async () => { await del(`receipts/${r.id}`); next('Deleted.'); }), 'danger'), btn('Save', save, 'main')))));
  }
  tabs(); await show();
  return [h('h1', null, 'Receipts'), state.canEdit && drop, h('section', { class: 'card' }, side, panel)];
}
