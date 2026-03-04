// Minimal Service Worker for PWA Installation
self.addEventListener('install', (e) => {
    console.log('InviERP Service Worker Installed');
});

self.addEventListener('fetch', (e) => {
    // Direct fetch for Local IIS speed
    e.respondWith(fetch(e.request));
});