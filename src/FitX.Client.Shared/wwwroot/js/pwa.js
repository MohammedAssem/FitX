/*
 * FitX PWA bootstrap — registers the service worker, captures the
 * `beforeinstallprompt` event so we can render our own install button,
 * and shows a small banner when a newer service-worker version is ready.
 *
 * Exposes one global, `window.fitxPwa`, for the rare case where Blazor
 * components want to read state via JS interop. Everything else is wired
 * via the DOM elements we drop into the page (`#fitx-install-btn`,
 * `#fitx-update-banner`).
 */
(function () {
    'use strict';
    if (!('serviceWorker' in navigator)) return;

    const state = {
        deferredPrompt: null,
        registration: null,
        installed: false,
        updateAvailable: false
    };
    window.fitxPwa = state;

    // ---- Register the SW once the document settles. ----
    window.addEventListener('load', async () => {
        try {
            state.registration = await navigator.serviceWorker.register('/service-worker.js', { scope: '/' });

            state.registration.addEventListener('updatefound', () => {
                const sw = state.registration.installing;
                if (!sw) return;
                sw.addEventListener('statechange', () => {
                    if (sw.state === 'installed' && navigator.serviceWorker.controller) {
                        // A new version was just installed AND an old one is still controlling the page.
                        state.updateAvailable = true;
                        showUpdateBanner();
                    }
                });
            });
        } catch (err) {
            console.warn('[FitX PWA] service worker registration failed', err);
        }
    });

    // ---- "Install" prompt capture (Chromium / Edge / Opera). Safari has no event,
    // so the user installs via Share → Add to Home Screen — we leave a hint for that. ----
    window.addEventListener('beforeinstallprompt', e => {
        e.preventDefault();
        state.deferredPrompt = e;
        showInstallButton();
    });

    window.addEventListener('appinstalled', () => {
        state.installed = true;
        state.deferredPrompt = null;
        hideInstallButton();
    });

    function showInstallButton() {
        const btn = document.getElementById('fitx-install-btn');
        if (btn) btn.hidden = false;
    }
    function hideInstallButton() {
        const btn = document.getElementById('fitx-install-btn');
        if (btn) btn.hidden = true;
    }

    // Called by the inline button (see index.html).
    window.fitxInstall = async function () {
        if (!state.deferredPrompt) return;
        state.deferredPrompt.prompt();
        const choice = await state.deferredPrompt.userChoice;
        if (choice && choice.outcome === 'accepted') hideInstallButton();
        state.deferredPrompt = null;
    };

    // ---- "New version available" banner. ----
    function showUpdateBanner() {
        const banner = document.getElementById('fitx-update-banner');
        if (banner) banner.hidden = false;
    }
    window.fitxApplyUpdate = function () {
        if (!state.registration || !state.registration.waiting) {
            location.reload();
            return;
        }
        state.registration.waiting.postMessage('SKIP_WAITING');
        navigator.serviceWorker.addEventListener('controllerchange', () => location.reload(), { once: true });
    };
})();
