import { describe, expect, it } from 'vitest';
import { createLogin, oidcConfigOf } from './login';

const metadata = { authorization_endpoint: 'https://sso/auth', token_endpoint: 'https://sso/token' };
const config = { authority: 'https://sso', clientId: 'microcks-foundry', redirectUri: 'https://app/' };

function setup(now = 0, tokenBody: unknown = { access_token: 'new', refresh_token: 'r2', expires_in: 300 }) {
  const redirects: string[] = [];
  const posts: URLSearchParams[] = [];
  const fetcher = (async (url: string, init?: { body: string }) => {
    if (url.endsWith('openid-configuration')) {
      return { ok: true, json: async () => metadata };
    }
    posts.push(new URLSearchParams(init?.body));
    return { ok: true, status: 200, json: async () => tokenBody };
  }) as unknown as typeof fetch;
  const login = createLogin(config, { storage: window.localStorage, fetch: fetcher, now: () => now, redirect: url => redirects.push(url) });
  return { login, redirects, posts };
}

describe('the OIDC login of the shell', () => {
  it('reads the authority and the client id from the page, with microcks-foundry as default client', () => {
    document.head.innerHTML = '<meta name="foundry-oidc-authority" content="https://sso/realms/x">';
    expect(oidcConfigOf(document, 'https://app/')).toEqual({
      authority: 'https://sso/realms/x', clientId: 'microcks-foundry', redirectUri: 'https://app/'
    });
    document.head.innerHTML = '';
    expect(oidcConfigOf(document, 'https://app/')).toBeNull();
  });

  it('sends the person to the provider when there is no token, then exchanges the code it brings back', async () => {
    window.localStorage.clear();
    const { login, redirects, posts } = setup(1000);
    expect(await login.session()).toBeNull();
    const url = new URL(redirects[0] ?? '');
    expect(url.searchParams.get('code_challenge_method')).toBe('S256');
    const state = url.searchParams.get('state') ?? '';
    expect(await login.complete(`?code=abc&state=${state}`)).toBe(true);
    expect(posts[0]?.get('code')).toBe('abc');
    expect(await login.session()).toBe('new');
  });

  it('refuses a return whose state is not the one it sent', async () => {
    window.localStorage.clear();
    const { login, redirects } = setup();
    await login.signIn();
    expect(redirects).toHaveLength(1);
    await expect(login.complete('?code=abc&state=forged')).rejects.toThrow('state');
  });

  it('does nothing on a page that is not a return from the provider', async () => {
    expect(await setup().login.complete('')).toBe(false);
  });

  it('renews an access token about to expire with the refresh token', async () => {
    window.localStorage.clear();
    window.localStorage.setItem('foundry.oidc.tokens', JSON.stringify({ accessToken: 'old', refreshToken: 'r', expiresAt: 10_000 }));
    const { login, posts } = setup(9_000);
    expect(await login.session()).toBe('new');
    expect(posts[0]?.get('grant_type')).toBe('refresh_token');
  });

  it('keeps a token that is still valid', async () => {
    window.localStorage.clear();
    window.localStorage.setItem('foundry.oidc.tokens', JSON.stringify({ accessToken: 'ok', expiresAt: 100_000 }));
    const { login, posts } = setup(0);
    expect(await login.session()).toBe('ok');
    expect(posts).toHaveLength(0);
  });
});
