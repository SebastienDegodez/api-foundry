import { describe, expect, it } from 'vitest';
import { createLogin, oidcConfigOf } from './login';

const metadata = { authorization_endpoint: 'https://sso/auth', token_endpoint: 'https://sso/token', end_session_endpoint: 'https://sso/logout' };
const config = { authority: 'https://sso', clientId: 'microcks-foundry', redirectUri: 'https://app/' };

function setup(now = 0, tokenBody: unknown = { access_token: 'new', refresh_token: 'r2', expires_in: 300 }, search = '', hash = '') {
  const redirects: string[] = [];
  const posts: URLSearchParams[] = [];
  const fetcher = (async (url: string, init?: { body: string }) => {
    if (url.endsWith('openid-configuration')) {
      return { ok: true, json: async () => metadata };
    }
    posts.push(new URLSearchParams(init?.body));
    return { ok: true, status: 200, json: async () => tokenBody };
  }) as unknown as typeof fetch;
  const login = createLogin(config, { storage: window.localStorage, fetch: fetcher, now: () => now, redirect: url => redirects.push(url), search: () => search, hash: () => hash });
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

  it('gives back the query of the page where the sign-in started, such as a review link', async () => {
    window.localStorage.clear();
    const { login, redirects } = setup(0, undefined, '?proposal=prop-0042&code=x&state=y');
    await login.signIn();
    const state = new URL(redirects[0] ?? '').searchParams.get('state') ?? '';
    await login.complete(`?code=abc&state=${state}`);
    expect(login.returnedSearch()).toBe('?proposal=prop-0042');
  });

  it('gives back the hash of the page where the sign-in started, such as #sources', async () => {
    window.localStorage.clear();
    const { login, redirects } = setup(0, undefined, '', '#sources');
    await login.signIn();
    const state = new URL(redirects[0] ?? '').searchParams.get('state') ?? '';
    await login.complete(`?code=abc&state=${state}`);
    expect(login.returnedHash()).toBe('#sources');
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
  it('gives the access token kept, without sending the person to the provider, for the avatar of the shell', () => {
    window.localStorage.clear();
    const { login, redirects } = setup(0);
    expect(login.token()).toBeNull();
    window.localStorage.setItem('foundry.oidc.tokens', JSON.stringify({ accessToken: 'kept', expiresAt: 100_000 }));
    expect(login.token()).toBe('kept');
    expect(redirects).toHaveLength(0);
  });

  it('sends parallel calls without a token to the provider once, with one state', async () => {
    window.localStorage.clear();
    const { login, redirects } = setup(1000);
    expect(await Promise.all([login.session(), login.session(), login.session()])).toEqual([null, null, null]);
    expect(redirects).toHaveLength(1);
    const state = new URL(redirects[0] ?? '').searchParams.get('state');
    expect(JSON.parse(window.localStorage.getItem('foundry.oidc.pending') ?? '{}').state).toBe(state);
  });

  it('renews a token once for parallel calls, so a rotated refresh token is used once', async () => {
    window.localStorage.clear();
    window.localStorage.setItem('foundry.oidc.tokens', JSON.stringify({ accessToken: 'old', refreshToken: 'r', expiresAt: 10_000 }));
    const { login, posts } = setup(9_000);
    expect(await Promise.all([login.session(), login.session(), login.session()])).toEqual(['new', 'new', 'new']);
    expect(posts).toHaveLength(1);
  });

  it('reports a sign-in the provider refused instead of sending the person back to it', async () => {
    window.localStorage.clear();
    const { login, redirects } = setup(1000);
    await login.session();
    await expect(login.complete('?error=access_denied&state=x')).rejects.toThrow('access_denied');
    expect(window.localStorage.getItem('foundry.oidc.pending')).toBeNull();
    expect(redirects).toHaveLength(1);
  });

  it('refuses a return when the pending sign-in in storage is corrupt', async () => {
    window.localStorage.clear();
    window.localStorage.setItem('foundry.oidc.pending', '{not json');
    const { login } = setup(1000);
    await expect(login.complete('?code=abc&state=x')).rejects.toThrow('state mismatch');
  });

  it('forgets the tokens on sign out, then goes to the provider\'s end of session, which returns to the page', async () => {
    window.localStorage.setItem('foundry.oidc.tokens', JSON.stringify({ accessToken: 'a', expiresAt: 9e9 }));
    const { login, redirects } = setup(0);
    await login.signOut();
    expect(window.localStorage.getItem('foundry.oidc.tokens')).toBeNull();
    const url = new URL(redirects[0] ?? '');
    expect(`${url.origin}${url.pathname}`).toBe('https://sso/logout');
    expect(url.searchParams.get('client_id')).toBe('microcks-foundry');
    expect(url.searchParams.get('post_logout_redirect_uri')).toBe('https://app/');
  });
});
