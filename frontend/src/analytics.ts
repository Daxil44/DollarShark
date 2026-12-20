// Cloudflare Web Analytics: privacy-friendly visit counts (pages, countries, devices). No cookies and no
// cross-site tracking, so no consent banner is needed. Runs only in production builds that have a site token
// (frontend/.env.production), never on a developer's machine.
export function startAnalytics() {
  const token = import.meta.env.VITE_CF_BEACON_TOKEN?.trim();
  if (!import.meta.env.PROD || !token) return;
  // Same as Cloudflare's snippet: <script type='module' src='…/beacon.min.js' data-cf-beacon='{"token": "…"}'>
  const script = document.createElement('script');
  script.type = 'module';
  script.src = 'https://static.cloudflareinsights.com/beacon.min.js';
  script.setAttribute('data-cf-beacon', JSON.stringify({ token }));
  document.head.appendChild(script);
}
