import { describe, expect, it, vi } from 'vitest';
import { readCookieSession, signOutOf, startCookieSession } from './cookieSession';

const where = { pathname: '/', search: '?proposal=prop-0042', hash: '#review' };

function answering(status: number, body: unknown, type = 'application/json') {
  return vi.fn(async () => new Response(typeof body === 'string' ? body : JSON.stringify(body), { status, headers: { 'Content-Type': type } }));
}

describe('readCookieSession', () => {
  it('asks Foundry who is signed in, with X-CSRF and the cookie of the same origin', async () => {
    const fetch = answering(200, { name: 'Nadia Platform', logoutUrl: '/bff/logout?sid=42' });

    await readCookieSession({ fetch, redirect: vi.fn(), location: where });

    expect(fetch).toHaveBeenCalledWith('/bff/user', { headers: { 'X-CSRF': '1', Accept: 'application/json' }, credentials: 'same-origin' });
  });

  it('gives the name of the person signed in and the address that ends the session', async () => {
    const person = await readCookieSession({
      fetch: answering(200, { id: 'f1', name: 'Nadia Platform', logoutUrl: '/bff/logout?sid=42' }),
      redirect: vi.fn(),
      location: where
    });

    expect(person).toEqual({ name: 'Nadia Platform', logoutUrl: '/bff/logout?sid=42' });
  });

  it('sends the person to sign in on the server, back to the page and the review they came for, when no one is signed in', async () => {
    const redirect = vi.fn();

    const person = await readCookieSession({ fetch: answering(401, ''), redirect, location: where });

    expect(person).toBeNull();
    expect(redirect).toHaveBeenCalledWith(`/bff/login?returnUrl=${encodeURIComponent('/?proposal=prop-0042#review')}`);
  });

  it('leaves the page as it is when Foundry serves no session (a development server answers its page instead)', async () => {
    const redirect = vi.fn();

    const page = await readCookieSession({ fetch: answering(200, '<!doctype html>', 'text/html'), redirect, location: where });
    const missing = await readCookieSession({ fetch: answering(404, ''), redirect, location: where });
    const unreachable = await readCookieSession({ fetch: vi.fn(async () => { throw new TypeError('offline'); }), redirect, location: where });

    expect([page, missing, unreachable]).toEqual([null, null, null]);
    expect(redirect).not.toHaveBeenCalled();
  });
});

describe('signOutOf', () => {
  it('posts a form to the address of the session, which a page of another origin cannot name', () => {
    document.body.innerHTML = '';
    const submit = vi.spyOn(HTMLFormElement.prototype, 'submit').mockImplementation(() => undefined);

    signOutOf(document, '/bff/logout?sid=42');

    const form = document.querySelector('form')!;
    expect([form.method, new URL(form.action).pathname + new URL(form.action).search]).toEqual(['post', '/bff/logout?sid=42']);
    expect(submit).toHaveBeenCalledOnce();
  });
});

describe('startCookieSession', () => {
  function page() {
    document.body.innerHTML = '<button id="sign-out" hidden>Sign out</button>';
    return document.getElementById('sign-out') as HTMLButtonElement;
  }

  it('shows the person signed in and a sign-out that posts to the address Foundry gave', async () => {
    const button = page();
    const show = vi.fn();
    const submit = vi.spyOn(HTMLFormElement.prototype, 'submit').mockImplementation(() => {});

    await startCookieSession({
      fetch: answering(200, { name: 'Nadia Platform', logoutUrl: '/bff/logout?sid=42' }),
      redirect: vi.fn(),
      location: where,
      document,
      show
    });
    button.click();

    expect([show.mock.calls, button.hidden, document.querySelector('form')?.getAttribute('action'), submit.mock.calls.length])
      .toEqual([[['Nadia Platform']], false, '/bff/logout?sid=42', 1]);
    submit.mockRestore();
  });

  // FR-603: a person of a partner company signs in at their own provider, from the address of their portal.
  it('sends no one to the sign-in of the company from the address of a partner\'s portal, until they leave it', async () => {
    page();
    const redirect = vi.fn();
    const location = { pathname: '/', search: '', hash: '#portal/lumen-bank' };

    await startCookieSession({ fetch: answering(401, ''), redirect, location, document, show: vi.fn() });
    location.hash = '#portal/norda-bank';
    window.dispatchEvent(new HashChangeEvent('hashchange'));
    expect(redirect).not.toHaveBeenCalled();

    location.hash = '#catalogue';
    window.dispatchEvent(new HashChangeEvent('hashchange'));
    window.dispatchEvent(new HashChangeEvent('hashchange'));
    expect(redirect.mock.calls).toEqual([[`/bff/login?returnUrl=${encodeURIComponent('/#catalogue')}`]]);
  });

  it('leaves the page as it is when no one is signed in', async () => {
    const button = page();
    const show = vi.fn();

    await startCookieSession({ fetch: answering(500, ''), redirect: vi.fn(), location: where, document, show });

    expect([show.mock.calls.length, button.hidden]).toEqual([0, true]);
  });
});
