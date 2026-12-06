import React from 'react';
import ReactDOM from 'react-dom/client';
import { BrowserRouter } from 'react-router';
import App from './App';
import './styles.css';
import { applyPrefs, storedPrefs } from './prefs';
import { loadRegional, setLanguage, storedLanguage } from './i18n';

applyPrefs(storedPrefs()); // last look chosen in this browser, before anything draws

// 0.43.0: the words for this browser's language load first, so the first screen is already in that language.
Promise.all([setLanguage(storedLanguage()).catch(() => { /* English is built in */ }), loadRegional()]).finally(() => {
  ReactDOM.createRoot(document.getElementById('root')!).render(
    <React.StrictMode>
      <BrowserRouter>
        <App />
      </BrowserRouter>
    </React.StrictMode>,
  );
});

// 0.40.0: lets staff add BrightPAS to their phone's home screen. The service worker stores nothing (see public/sw.js).
const patientPage = ['/q/', '/c/', '/e/', '/pay/', '/my/'].some(p => window.location.pathname.startsWith(p)); // 0.42: the staff app only
if ('serviceWorker' in navigator && window.isSecureContext && import.meta.env.PROD && !patientPage) {
  window.addEventListener('load', () => { navigator.serviceWorker.register('/sw.js').catch(() => { /* not available – the site still works */ }); });
}
