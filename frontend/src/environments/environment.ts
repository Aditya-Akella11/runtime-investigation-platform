// Build-time default for local development. Hosted deployments override at
// runtime via public/config.js (window.__RIP_CONFIG__.apiBaseUrl), so the same
// bundle can point at any API without a rebuild. See README "Frontend API URL".
export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5000/api'
};
