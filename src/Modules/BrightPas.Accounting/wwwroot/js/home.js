import { h, api, dollars, date, state, banks, table, openRow, td, num, go, money, accounts } from './core.js';
import { cashChart } from './charts.js';

export const figure = (label, value, detail, bad) => h('div', { class: 'figure' }, h('span', { class: 'l' }, label), h('span', { class: 'v' + (bad ? ' bad' : '') }, value), detail && h('span', { class: 'small muted' }, detail));

export default async function home() {
  const [d, f] = await Promise.all([api('home'), api('forecast?months=6'), accounts(true)]); const list = banks(), cash = list.reduce((t, a) => t + a.balance, 0), waiting = list.reduce((t, a) => t + a.waiting, 0);
  const todo = [waiting && [`#/bank`, `Match ${waiting} bank transaction${waiting === 1 ? '' : 's'}`], d.receipts && ['#/receipts', `File ${d.receipts} receipt${d.receipts === 1 ? '' : 's'}`], d.drafts && ['#/sales?show=draft', `Finish ${d.drafts} draft${d.drafts === 1 ? '' : 's'}`], d.owed.overdueCount && ['#/sales?show=open', `Chase ${d.owed.overdueCount} overdue invoice${d.owed.overdueCount === 1 ? '' : 's'}, ${dollars(d.owed.overdue)}`], d.owing.overdueCount && ['#/purchases?show=open', `Pay ${d.owing.overdueCount} overdue bill${d.owing.overdueCount === 1 ? '' : 's'}, ${dollars(d.owing.overdue)}`]].filter(Boolean);
  const b = f.base; const risk = b.chanceBelowBuffer;
  return [h('div', { class: 'head' }, h('h1', null, 'Home'), h('span', { class: 'muted' }, date(state.today))),
    h('div', { class: 'figures' }, figure('Cash in the bank', dollars(cash), `${list.length} account${list.length === 1 ? '' : 's'}`, cash < 0), figure('Owed to you', dollars(d.owed.total), `${d.owed.count} invoices`), figure('You owe', dollars(d.owing.total), `${d.owing.count} bills`), figure('Profit last month', dollars(d.profitLastMonth), `${dollars(d.profitThisMonth)} so far this month`, d.profitLastMonth < 0)),
    todo.length > 0 && h('section', { class: 'card' }, h('h2', null, 'To do'), h('div', { class: 'row' }, todo.map(([href, text]) => h('a', { class: 'btn', href }, text)))),
    h('section', { class: 'card' }, h('div', { class: 'between' }, h('h2', null, 'Cash over the next six months'), h('a', { href: '#/forecast' }, 'Open the forecast')),
      h('p', null, risk < 0.05 ? `Cash looks comfortable. The low point is around ${dollars(b.lowest)} on ${date(b.lowestDate)}.` : `${risk > .95 ? 'Cash is almost certain to drop' : `There's about a ${Math.round(risk * 100)}% chance of cash dropping`} below ${f.buffer > 0 ? `your ${dollars(f.buffer)} buffer` : 'zero'} in this time${b.firstRisk ? `, first around ${date(b.firstRisk)}` : ''}.`), cashChart({ history: f.history, base: b, buffer: f.buffer, height: 280 })),
    h('section', { class: 'card' }, h('div', { class: 'between' }, h('h2', null, 'Bank accounts'), d.gst && h('span', { class: 'muted small' }, `GST so far this period: ${dollars(d.gst.amount)}, due ${date(d.gst.due)}`)), table(['Account', { n: 'To match' }, { n: 'Balance' }], list.map(a => openRow(() => go(`#/bank?account=${a.id}`), a.name, td(a.waiting || '', 'n'), num(a.balance))), 'Add a bank account under Accounts.'))];
}
