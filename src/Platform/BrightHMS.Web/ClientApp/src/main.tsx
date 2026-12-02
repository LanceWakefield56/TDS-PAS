import React from 'react';
import ReactDOM from 'react-dom/client';
import { BrowserRouter } from 'react-router';
import App from './App';
import './styles.css';
import { applyPrefs, storedPrefs } from './prefs';

applyPrefs(storedPrefs()); // last look chosen in this browser, before anything draws

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <BrowserRouter>
      <App />
    </BrowserRouter>
  </React.StrictMode>,
);

// 0.40.0: lets staff add BrightHMS to their phone's home screen. The service worker stores nothing (see public/sw.js).
if ('serviceWorker' in navigator && window.isSecureContext && import.meta.env.PROD) {
  window.addEventListener('load', () => { navigator.serviceWorker.register('/sw.js').catch(() => { /* not available – the site still works */ }); });
}
