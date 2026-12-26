// Starts the app: sign-in, set-up, the menu, and which page to show.
import { state, h, api, post, del, attempt, btn, linkBtn, accounts, field, select, confirm, toast, go } from './core.js';
import home, { approvals } from './home.js';
import bank from './bank.js';
import { documentList, documentPage, documentEdit } from './documents.js';
import receipts from './receipts.js';
import forecast from './forecast.js';
import { repeatingList, repeatingEdit } from './repeating.js';
import { overdue, statement } from './owed.js';
import pay from './pay.js';
import { orders, orderPage, orderEdit } from './orders.js';
import assets from './assets.js';
import budgets from './budgets.js';
import { reports, entryPage } from './reports.js';
import { contacts, chart, settings } from './setup.js';

const pages = { home, approvals, bank, sales: p => documentList('Invoice', p), purchases: p => documentList('Bill', p), document: documentPage, edit: documentEdit, receipts, forecast, reports, entry: entryPage, repeating: repeatingList, repeat: repeatingEdit, overdue, statement, pay, orders, order: orderPage, orderedit: orderEdit, assets, budgets, contacts, accounts: chart, settings };
const menu = [['home', 'Home'], ['bank', 'Bank'], ['sales', 'Invoices'], ['purchases', 'Bills'], ['orders', 'Orders'], ['receipts', 'Receipts'], ['assets', 'Assets'], ['forecast', 'Forecast'], ['budgets', 'Budget'], ['reports', 'Reports'], ['contacts', 'Contacts'], ['accounts', 'Accounts'], ['settings', 'Settings']];
const parents = { approvals: 'home', document: null, edit: null, entry: 'reports', overdue: 'sales', pay: 'purchases', order: 'orders', orderedit: 'orders' };
const shell = document.getElementById('shell'); let main, nav, turn = 0;

export async function refreshState() { Object.assign(state, await api('state')); }

async function start() {
  try { await refreshState(); } catch (e) { shell.replaceChildren(h('main', { class: 'solo', id: 'main' }, h('h1', null, 'BrightPas Accounting'), h('p', { class: 'error', role: 'alert' }, e.message), btn('Try again', start))); return; }
  if (state.needsOwner || state.needsSignIn) return signIn();
  if (state.needsSetup) return setUp();
  await accounts(true); frame(); route();
}

function frame() {
  document.title = `${state.company.name} | BrightPas Accounting`;
  nav = h('nav', { class: 'side', 'aria-label': 'Main' }, h('div', { class: 'brand' }, 'BrightPas Accounting', h('small', null, state.company.name)), menu.map(([id, text]) => h('a', { href: `#/${id}`, 'data-page': id }, text)), h('div', { class: 'gap' }),
    state.hostUrl && h('a', { href: state.hostUrl, target: '_top' }, `Back to ${state.hostName ?? 'BrightPAS'}`),
    state.mode === 'Accounts' && h('div', { class: 'foot' }, `${state.user} `, h('button', { type: 'button', onclick: async () => { await attempt(() => post('sign-out')); location.reload(); } }, 'Sign out')));
  main = h('main', { id: 'main', tabindex: -1 }); shell.className = 'app'; shell.replaceChildren(nav, main);
}

function demoBar() {
  return state.company.isDemo && h('div', { class: 'demo' }, h('span', null, "You're looking at made-up demo books."), state.canManage && btn('Clear the demo and start my own', () => confirm('Clear the demo books?', 'Everything in the demo is deleted, including anything you added to it.', 'Clear the demo', async () => { await del('demo'); state.accounts = null; location.hash = ''; setTimeout(start); }), 'slim'));
}

async function route() {
  if (!main || !state.company) return;
  const mine = ++turn; const [path, query] = location.hash.replace(/^#\/?/, '').split('?'); const [page = 'home', id] = (path || 'home').split('/'); const params = Object.fromEntries(new URLSearchParams(query ?? '')); if (id) params.id = Number(id);
  for (const a of nav.querySelectorAll('[data-page]')) { if (a.dataset.page === (params.from ?? parents[page] ?? page)) a.setAttribute('aria-current', 'page'); else a.removeAttribute('aria-current'); }
  try { const content = await (pages[page] ?? home)(params); if (mine !== turn) return; main.replaceChildren(...[demoBar(), content].flat().filter(Boolean)); }
  catch (e) { if (mine !== turn) return; main.replaceChildren(h('p', { class: 'error', role: 'alert' }, e.message), btn('Try again', route)); }
  waiting(); if (main.dataset.path !== path) { window.scrollTo(0, 0); if (main.dataset.path !== undefined) main.focus({ preventScroll: true }); main.dataset.path = path; }
}
export { route };

function waiting() {
  const n = (state.accounts ?? []).reduce((t, a) => t + a.waiting, 0); const link = nav.querySelector('[data-page=bank]'); link.replaceChildren('Bank', ...(n ? [h('span', { class: 'badge', 'aria-label': `${n} to match` }, n)] : []));
}
window.addEventListener('hashchange', route); window.addEventListener('books-changed', async () => { await accounts(true); waiting(); }); window.addEventListener('reload-page', route); window.addEventListener('company-changed', async () => { await refreshState(); frame(); route(); });

function signIn() {
  const first = state.needsOwner; shell.className = ''; const err = h('div', { class: 'error', role: 'alert', hidden: true }); const name = h('input', { autocomplete: 'username', autofocus: true }), pass = h('input', { type: 'password', autocomplete: first ? 'new-password' : 'current-password' }), code = h('input', { autocomplete: 'off' });
  shell.replaceChildren(h('main', { class: 'solo', id: 'main' }, h('h1', null, 'BrightPas Accounting'), h('form', { class: 'card', onsubmit: async e => {
    e.preventDefault(); err.hidden = true; try { await post(first ? 'first-owner' : 'sign-in', { userName: name.value, password: pass.value, setupCode: code.value }); await start(); } catch (x) { err.textContent = x.message; err.hidden = false; }
  } }, h('h2', null, first ? 'Create the owner' : 'Sign in'), first && h('p', { class: 'muted' }, 'The owner can change settings and add other people.'), field('User name', name), field('Password', pass, first && 'At least 12 characters. A few random words works well.'), state.needsSetupCode && field('Set-up code', code, 'Shown when the app was installed.'), err, h('button', { class: 'btn main', type: 'submit' }, first ? 'Create and sign in' : 'Sign in')))); name.focus();
}

function setUp() {
  shell.className = ''; if (!state.canManage) { shell.replaceChildren(h('main', { class: 'solo', id: 'main' }, h('h1', null, 'Not set up yet'), h('p', null, 'Ask the owner to set up the books first.'))); return; }
  const own = () => {
    const err = h('div', { class: 'error', role: 'alert', hidden: true }); const name = h('input'), reg = h('input', { type: 'checkbox', checked: true }), basis = select([['Payments', 'Payments (when money moves)'], ['Invoice', 'Invoice (when it is billed)'], ['Hybrid', 'Hybrid']], 'Payments'), period = select([[1, 'Every month'], [2, 'Every two months'], [6, 'Every six months']], 2), year = select(['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'].map((m, i) => [i + 1, m]), 3);
    const gst = h('div', { class: 'fields' }, field('GST basis', basis), field('GST returns', period)); reg.addEventListener('change', () => { gst.hidden = !reg.checked; });
    shell.replaceChildren(h('main', { class: 'solo', id: 'main' }, h('h1', null, 'Set up your books'), h('form', { class: 'card', onsubmit: async e => { e.preventDefault(); err.hidden = true; try { await post('setup', { companyName: name.value, demo: false, gstRegistered: reg.checked, gstBasis: basis.value, gstPeriodMonths: Number(period.value), yearEndMonth: Number(year.value) }); location.hash = '#/settings'; await start(); toast('Books created. Add your bank balance under Accounts next.'); } catch (x) { err.textContent = x.message; err.hidden = false; } } },
      field('Business name', name), h('label', { class: 'check' }, reg, 'Registered for GST'), gst, field('Financial year ends in', year), h('p', { class: 'muted small' }, 'You can change all of this later in Settings.'), err, h('div', { class: 'row end' }, btn('Back', setUp), h('button', { class: 'btn main', type: 'submit' }, 'Create my books'))))); name.focus();
  };
  const wait = h('p', { class: 'muted', role: 'status' });
  shell.replaceChildren(h('main', { class: 'solo', id: 'main' }, h('h1', null, 'BrightPas Accounting'), h('p', null, 'How would you like to start?'),
    h('button', { class: 'choice', type: 'button', onclick: async e => { const b = e.currentTarget; b.disabled = true; wait.textContent = 'Making two years of demo books. This takes a few seconds.'; try { await post('setup', { demo: true, gstRegistered: true, gstBasis: 'Payments', gstPeriodMonths: 2, yearEndMonth: 3 }); location.hash = ''; await start(); } catch (x) { wait.textContent = x.message; b.disabled = false; } } }, h('b', null, 'Look around with demo books'), h('span', null, 'Two years of a made-up joinery business. Clear it whenever you like.')),
    h('button', { class: 'choice', type: 'button', onclick: own }, h('b', null, 'Set up my business'), h('span', null, 'Start with a standard New Zealand chart of accounts.')), wait));
}
start();
