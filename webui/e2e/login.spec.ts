import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { signIn as signInAs, startSignedInPage, REALM, type SignedInPage } from './signedInPage';

// Authorization Code with PKCE (S256) against a real Keycloak (signedInPage.ts): the page carries the OIDC meta tag, the
// realm one fictitious user, nadia.
const PORT = 4174;
const PAGE = `http://localhost:${PORT}`;

test.describe.configure({ mode: 'serial' });

let signedIn: SignedInPage;
let authority: string;

test.beforeAll(async () => {
  test.setTimeout(240_000);
  signedIn = await startSignedInPage(PORT);
  authority = signedIn.authority;
});

test.afterAll(async () => {
  await signedIn?.stop();
});

const claimsOf = (authorization: string): Record<string, unknown> =>
  JSON.parse(Buffer.from(authorization.split('.')[1] ?? '', 'base64url').toString('utf8')) as Record<string, unknown>;

async function signIn(page: Page, start: string) {
  await signInAs(page, signedIn, start, 'nadia', 'nadia-password');
}

test('keeps the review link through the sign-in and shows its coverage', async ({ page }) => {
  await signIn(page, `${PAGE}/?proposal=prop-0042`);
  await expect(page.locator('#review-heading')).toBeVisible();
  await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Overview' }).click();
  await expect(page.locator('#coverage-summary')).toBeVisible();
  const back = new URL(page.url());
  expect(back.searchParams.get('proposal')).toBe('prop-0042');
  expect(back.searchParams.has('code')).toBe(false);
});

test('keeps the screen of a #sources link through the sign-in', async ({ page }) => {
  await signIn(page, `${PAGE}/#sources`);
  await expect(page.locator('#sources h2')).toHaveText('Sources');
  await expect(page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Sources' })).toHaveAttribute('aria-current', 'page');
  expect(new URL(page.url()).hash).toBe('#sources');
});

test('signs in on Keycloak with PKCE and sends the bearer token to the API', async ({ page }) => {
  const calls: { path: string; authorization: string | undefined }[] = [];
  page.on('request', request => {
    const { pathname } = new URL(request.url());
    if (pathname.startsWith('/api/')) {
      calls.push({ path: pathname, authorization: request.headers()['authorization'] });
    }
  });
  await page.goto(`${PAGE}/`);
  await page.waitForURL(url => url.port !== String(PORT));
  const authorize = new URL(page.url());
  expect(authorize.pathname).toContain(`/realms/${REALM}/`);
  expect(authorize.searchParams.get('code_challenge_method')).toBe('S256');
  expect(authorize.searchParams.get('code_challenge')).toBeTruthy();
  expect(authorize.searchParams.get('client_id')).toBe('microcks-foundry');

  await page.locator('#username').fill('nadia');
  await page.locator('#password').fill('nadia-password');
  const beforeLogin = calls.length;
  await page.locator('#kc-login').click();

  await page.waitForURL(url => url.origin === PAGE);
  // The code and the state leave the address once exchanged; the Overview then reads with the token.
  await expect(page).toHaveURL(`${PAGE}/`);
  const back = new URL(page.url());
  expect(back.searchParams.has('code')).toBe(false);
  expect(back.searchParams.has('state')).toBe(false);
  await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
  await expect(page.getByText('3 from Microcks')).toBeVisible();

  const signedIn = calls.filter(call => call.authorization);
  expect(signedIn.map(call => call.path)).toContain('/api/messages');
  expect(signedIn.map(call => call.path)).toContain('/api/decisions');
  for (const call of signedIn) {
    expect(call.authorization).toMatch(/^Bearer [\w-]+\.[\w-]+\.[\w-]+$/);
  }
  // From the return of Keycloak on, no call goes without the token.
  // Every call after the return from Keycloak carries the token, the very first one included.
  const afterReturn = calls.slice(beforeLogin);
  expect(afterReturn.length).toBeGreaterThan(0);
  expect(afterReturn.every(call => call.authorization)).toBe(true);
  const claims = claimsOf(signedIn[0]?.authorization?.replace('Bearer ', '') ?? '');
  expect(claims['iss']).toBe(authority);
  expect(claims['azp']).toBe('microcks-foundry');
  await expect(page.locator('microcks-foundry')).not.toHaveAttribute('data-login-error', /.*/);
});

test('shows a refused sign-in and does not send the person back to Keycloak', async ({ page }) => {
  const toKeycloak: string[] = [];
  page.on('request', request => {
    if (new URL(request.url()).origin === new URL(authority).origin) {
      toKeycloak.push(request.url());
    }
  });
  await page.goto(`${PAGE}/?error=access_denied`);
  await expect(page.locator('microcks-foundry')).toHaveAttribute('data-login-error', /access_denied/);
  // Without a loop: still on the page, the refusal removed from its address.
  await page.waitForLoadState('networkidle');
  expect(toKeycloak).toEqual([]);
  const url = new URL(page.url());
  expect(url.origin).toBe(PAGE);
  expect(url.searchParams.has('error')).toBe(false);
});
