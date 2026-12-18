import { environment } from '../../environments/environment';

declare global {
  interface Window {
    __RIP_CONFIG__?: { apiBaseUrl?: string };
  }
}

/** Runtime config (public/config.js) wins over the build-time default. */
export function apiBaseUrl(): string {
  const runtime = typeof window !== 'undefined' ? window.__RIP_CONFIG__?.apiBaseUrl : undefined;
  return (runtime && runtime.trim() ? runtime : environment.apiBaseUrl).replace(/\/$/, '');
}
