/* BrightPAS service worker (0.40.0, ADR 0057).
   Its only job is to let BrightPAS be added to a phone's home screen. It deliberately stores NOTHING: no pages, no API replies,
   no patient information. Every request goes to the server as normal; when the phone is offline a plain message is shown. */
const OFFLINE = '<!doctype html><html lang="en-NZ"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">' +
  '<title>BrightPAS – offline</title><body style="font-family:system-ui,sans-serif;padding:2rem;max-width:30rem">' +
  '<h1>No connection</h1><p>BrightPAS needs a connection to the hospital. Nothing is kept on this phone, so there is nothing to show offline.</p>' +
  '<p>Check your Wi-Fi or mobile data and try again.</p></body></html>';

self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', (event) => {
  // Remove any cache an older version might have made, so no data stays on the device.
  event.waitUntil(caches.keys().then((keys) => Promise.all(keys.map((k) => caches.delete(k)))).then(() => self.clients.claim()));
});
self.addEventListener('fetch', (event) => {
  if (event.request.mode !== 'navigate') return; // everything else (API, scripts) goes straight to the network, never cached
  event.respondWith(fetch(event.request).catch(() => new Response(OFFLINE, { headers: { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store' } })));
});
