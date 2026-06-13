/*
 * FitX service worker.
 *
 * Strategies (kept deliberately simple — no Workbox dependency):
 *   1. /api/*                   → network-only, never cached.
 *      (Authenticated data; stale responses would be confusing.)
 *   2. _framework/*  + _content → cache-first, then network.
 *      Blazor WASM ships immutable hashed files; once cached they stay good.
 *   3. /css, /icons, fonts      → stale-while-revalidate.
 *   4. Navigation (HTML)        → network-first with cache fallback,
 *                                 final fallback = /offline.html.
 *   5. Everything else          → cache-first.
 *
 * Bump CACHE_VERSION whenever you change this file or want to invalidate
 * old caches; the activate handler will sweep the old ones away.
 */

// Bump this whenever a Blazor DLL change must invalidate older caches.
// On activate the SW sweeps every cache bucket keyed off the previous version.
// fitx-v5: RCL split — static shell assets now live under
// /_content/FitX.Client.Shared/. Bumping the version invalidates v4 caches
// that still point to the old root paths.
const CACHE_VERSION = 'fitx-v5';
const RUNTIME_CACHE = `${CACHE_VERSION}-runtime`;
const SHELL_CACHE   = `${CACHE_VERSION}-shell`;

const SHELL_URLS = [
    '/',
    '/index.html',
    '/offline.html',
    '/manifest.webmanifest',
    '/_content/FitX.Client.Shared/css/app.css',
    '/_content/FitX.Client.Shared/icons/icon-192.svg',
    '/_content/FitX.Client.Shared/icons/icon-512.svg'
];

self.addEventListener('install', event => {
    event.waitUntil((async () => {
        const cache = await caches.open(SHELL_CACHE);
        // addAll is atomic — if any single fetch fails the whole install fails,
        // which is the right behaviour here: don't activate a half-broken cache.
        await cache.addAll(SHELL_URLS);
        await self.skipWaiting();
    })());
});

self.addEventListener('activate', event => {
    event.waitUntil((async () => {
        // Sweep stale cache buckets from older versions.
        const keys = await caches.keys();
        await Promise.all(
            keys
                .filter(k => k !== SHELL_CACHE && k !== RUNTIME_CACHE)
                .map(k => caches.delete(k))
        );
        await self.clients.claim();
    })());
});

self.addEventListener('fetch', event => {
    const req = event.request;
    const url = new URL(req.url);

    // Only handle GET — POST/PUT/PATCH/DELETE must always hit the network.
    if (req.method !== 'GET') return;

    // 1) API → network-only. Don't cache user data.
    if (url.pathname.startsWith('/api/')) {
        return;     // default browser handling
    }

    // 4) Navigation requests → network-first, fall back to cache, then offline.html.
    if (req.mode === 'navigate') {
        event.respondWith((async () => {
            try {
                const fresh = await fetch(req);
                const cache = await caches.open(RUNTIME_CACHE);
                cache.put(req, fresh.clone());
                return fresh;
            } catch (e) {
                const cached = await caches.match(req);
                if (cached) return cached;
                const shell = await caches.match('/index.html');
                if (shell) return shell;
                return caches.match('/offline.html');
            }
        })());
        return;
    }

    // 2a) Blazor's manifest must be network-first. Caching it cache-first
    //     pins the app to whatever .dll hashes existed at the moment the SW
    //     installed — meaning a new deploy never reaches the user until the
    //     SW version is bumped. The boot.json file is tiny; always go to network.
    if (url.pathname === '/_framework/blazor.boot.json') {
        event.respondWith((async () => {
            try { return await fetch(req); }
            catch { return (await caches.match(req)) ?? Response.error(); }
        })());
        return;
    }

    // 2b) Hashed Blazor framework + content assets → cache-first.
    //     These URLs include a content hash so a new deploy gets new URLs,
    //     which naturally miss the cache and re-fetch.
    if (url.pathname.startsWith('/_framework/') || url.pathname.startsWith('/_content/')) {
        event.respondWith(cacheFirst(req));
        return;
    }

    // 3) Static assets → stale-while-revalidate.
    if (url.pathname.startsWith('/css/') ||
        url.pathname.startsWith('/icons/') ||
        url.pathname.startsWith('/uploads/') ||
        url.hostname === 'fonts.googleapis.com' ||
        url.hostname === 'fonts.gstatic.com') {
        event.respondWith(staleWhileRevalidate(req));
        return;
    }

    // 5) Default: cache-first.
    event.respondWith(cacheFirst(req));
});

async function cacheFirst(req) {
    const cache  = await caches.open(RUNTIME_CACHE);
    const cached = await cache.match(req);
    if (cached) return cached;
    try {
        const fresh = await fetch(req);
        if (fresh && fresh.status === 200 && fresh.type !== 'opaque') {
            cache.put(req, fresh.clone());
        }
        return fresh;
    } catch (e) {
        return cached || Response.error();
    }
}

async function staleWhileRevalidate(req) {
    const cache  = await caches.open(RUNTIME_CACHE);
    const cached = await cache.match(req);
    const network = fetch(req).then(resp => {
        if (resp && resp.status === 200) cache.put(req, resp.clone());
        return resp;
    }).catch(() => cached);
    return cached || network;
}

// Allow the page to trigger an immediate update — fired from the "new version" banner.
self.addEventListener('message', event => {
    if (event.data === 'SKIP_WAITING') self.skipWaiting();
});
