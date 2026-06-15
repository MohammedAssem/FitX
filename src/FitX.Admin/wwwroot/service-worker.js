/*
 * FitX Admin service worker — KILL SWITCH variant.
 *
 * Same logic as FitX.Client/wwwroot/service-worker.js. Reinstate a
 * proper caching SW after the boot loader is confirmed healthy.
 */

self.addEventListener('install', event => {
    event.waitUntil(self.skipWaiting());
});

self.addEventListener('activate', event => {
    event.waitUntil((async () => {
        const keys = await caches.keys();
        await Promise.all(keys.map(k => caches.delete(k)));
        await self.registration.unregister();
        const clients = await self.clients.matchAll({ type: 'window' });
        for (const client of clients) {
            try { await client.navigate(client.url); }
            catch { /* ignore */ }
        }
    })());
});

self.addEventListener('fetch', event => {
    event.respondWith(fetch(event.request));
});
