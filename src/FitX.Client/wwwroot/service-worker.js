/*
 * FitX service worker — KILL SWITCH (fitx-killswitch-1).
 *
 * The previous v3/v4/v5 SWs left a stale boot manifest in cache that
 * intercepts /_framework/blazor.boot.json after the RCL refactor and
 * returns Response.error(). Manual "Unregister" from DevTools is the
 * canonical fix, but it isn't working for everyone — so this SW
 * replaces all of the previous logic with a one-shot self-removal.
 *
 * Lifecycle:
 *   1. Browser polls the SW URL on each navigation (the byte-diff check
 *      that Chrome/Edge/Firefox do).
 *   2. Diff finds this file is new, downloads it, calls install.
 *   3. install: skipWaiting → take over immediately.
 *   4. activate: delete every cache bucket, unregister this SW,
 *      navigate every open client tab back to its URL so the page
 *      re-loads with no SW intercepting.
 *   5. From this point forward, fetches go straight to the API.
 *
 * After confirming the page boots, the proper SW can be reinstated.
 */

self.addEventListener('install', event => {
    event.waitUntil(self.skipWaiting());
});

self.addEventListener('activate', event => {
    event.waitUntil((async () => {
        // 1. Wipe every cache bucket left behind by v3/v4/v5.
        const keys = await caches.keys();
        await Promise.all(keys.map(k => caches.delete(k)));

        // 2. Detach this SW from its scope. Future page loads have no SW.
        await self.registration.unregister();

        // 3. Force every currently-open FitX tab to re-navigate. The new
        //    load happens with no SW in control, so blazor.boot.json
        //    fetches go straight to the API.
        const clients = await self.clients.matchAll({ type: 'window' });
        for (const client of clients) {
            try { await client.navigate(client.url); }
            catch { /* some browsers reject navigate() across origins — fine */ }
        }
    })());
});

// While this SW is briefly active (between install and activate), forward
// every fetch directly to the network. No caching, no interception.
self.addEventListener('fetch', event => {
    event.respondWith(fetch(event.request));
});
