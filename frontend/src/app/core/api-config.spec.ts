import { apiBaseUrl } from './api-config';
import { environment } from '../../environments/environment';

describe('apiBaseUrl', () => {
  afterEach(() => {
    delete window.__RIP_CONFIG__;
  });

  it('falls back to the build-time default without runtime config', () => {
    delete window.__RIP_CONFIG__;
    expect(apiBaseUrl()).toBe(environment.apiBaseUrl);
  });

  it('prefers runtime config and trims the trailing slash', () => {
    window.__RIP_CONFIG__ = { apiBaseUrl: 'https://rip-api.example.com/api/' };
    expect(apiBaseUrl()).toBe('https://rip-api.example.com/api');
  });

  it('ignores blank runtime config', () => {
    window.__RIP_CONFIG__ = { apiBaseUrl: '  ' };
    expect(apiBaseUrl()).toBe(environment.apiBaseUrl);
  });
});
