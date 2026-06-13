/*
 * FitX Admin service worker.
 *
 * Structurally identical to the FitX.Client service worker — same fetch
 * strategies, same hashed-asset rules — but with its own cache version
 * key so the two portals' caches stay isolated. (Important when both
 * portals share a host header in dev.)
 */

const CACHE_VERSION = 'fitx-admin-v1';
const RUNTIME_CACHE = `${CACHE_VERSION}-runtime`;
const SHELL_CACHE   = `${CACHE_VERSION}-shell`;

const SHELL_URLS = [
    '/',
    '/index.html',
    '/manifest.webmanifest',
    '/_content/FitX.Client.Shared/css/app.css',
    '/_content/FitX.Client.Shared/icons/icon-192.svg',
    '/_content/FitX.Client.Shared/icons/icon-512.svg'
];

self.addEventListener('install', event => {
    event.waitUntil((async () => {
        const cache = await caches.open(SHELL_CACHE);
        await cache.addAll(SHELL_URLS);
        await self.skipWaiting();
    })());
});

self.addEventListener('activate', event => {
    event.waitUntil((async () => {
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
    if (req.method !== 'GET') return;
    if (url.pathname.startsWith('/api/')) return;

    if (req.mode === 'navigate') {
        event.respondWith((async () => {
            try {
                const fresh = await fetch(req);
                const cache = await caches.open(RUNTIME_CACHE);
                cache.put(req, fresh.clone());
                return fresh;
            } catch {
                return (await caches.match(req)) || (await caches.match('/index.html')) || Response.error();
            }
        })());
        return;
    }

    if (url.pathname === '/_framework/blazor.boot.json') {
        event.respondWith((async () => {
            try { return await fetch(req); }
            catch { return (await caches.match(req)) ?? Response.error(); }
        })());
        return;
    }

    if (url.pathname.startsWith('/_framework/') || url.pathname.startsWith('/_content/')) {
        event.respondWith(cacheFirst(req));
        return;
    }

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
    } catch {
        return cached || Response.error();
    }
}

self.addEventListener('message', event => {
    if (event.data === 'SKIP_WAITING') self.skipWaiting();
});
