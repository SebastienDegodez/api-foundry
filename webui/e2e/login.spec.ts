import { spawn, type ChildProcess } from 'node:child_process';
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import { expect, test, type Page } from '@playwright/test';
import { GenericContainer, Wait, type StartedTestContainer } from 'testcontainers';

// Authorization Code with PKCE (S256) against a real Keycloak, from quay.io/keycloak/keycloak:26.2.5 (KEYCLOAK_IMAGE names another image). The
// realm (keycloak-realm.json) holds the public client microcks-foundry, whose redirect URI is the origin of the page
// below, and one fictitious user.
//
// The built page has no OIDC meta tag. Rather than rewriting it in the browser (a page the test fulfils itself has no
// address space, and Chromium then refuses its calls to Keycloak on localhost), the test serves a copy of dist/ whose
// index.html carries <meta name="foundry-oidc-authority">, with a second `vite preview` that proxies /api to the same
// Microcks mock as the first. dist/ itself stays untouched for the other specs.
const REALM = 'acme-payments';
const PORT = 4174;
const PAGE = `http://localhost:${PORT}`;

test.describe.configure({ mode: 'serial' });

let keycloak: StartedTestContainer;
let preview: ChildProcess;
let authority: string;
let copy: string;

test.beforeAll(async () => {
  test.setTimeout(240_000);
  keycloak = await new GenericContainer(process.env.KEYCLOAK_IMAGE ?? 'quay.io/keycloak/keycloak:26.2.5')
    // The Docker VM's disk may be full: the temp dir lives in memory.
    .withTmpFs({ '/tmp': 'rw' })
    // In-memory database: the data folder of the image is not writable once the realm file is copied into it.
    .withEnvironment({ KC_DB: 'dev-mem', JAVA_OPTS_KC_HEAP: '-Xms64m -Xmx512m' })
    .withCopyFilesToContainer([
      {
        source: path.resolve('e2e/keycloak-realm.json'),
        // Keycloak wants the file named after its realm.
        target: `/opt/keycloak/data/import/${REALM}-realm.json`
      }
    ])
    .withCommand(['start-dev', '--import-realm'])
    .withExposedPorts(8080)
    .withWaitStrategy(Wait.forHttp(`/realms/${REALM}`, 8080).forStatusCode(200).withStartupTimeout(180_000))
    .start();
  authority = `http://${keycloak.getHost()}:${keycloak.getMappedPort(8080)}/realms/${REALM}`;

  copy = await mkdtemp(path.join(os.tmpdir(), 'foundry-dist-'));
  await cp(path.resolve('dist'), copy, { recursive: true });
  const index = path.join(copy, 'index.html');
  await writeFile(
    index,
    (await readFile(index, 'utf8')).replace('<head>', `<head><meta name="foundry-oidc-authority" content="${authority}">`)
  );
  // A second preview beside the one of the global setup: Vite 8.4 refuses it unless the lock is bypassed.
  preview = spawn(
    process.execPath,
    [path.resolve('node_modules/vite/bin/vite.js'), 'preview', '--outDir', copy, '--port', String(PORT), '--strictPort', '--bypass-lock'],
    { env: { ...process.env, FOUNDRY_API_MOCK: process.env.FOUNDRY_MOCK_ENDPOINT ?? '' }, stdio: 'inherit' }
  );
  for (let tries = 0; tries < 60; tries += 1) {
    if (await fetch(`${PAGE}/api/proposals/open`).then(response => response.ok, () => false)) return;
    await new Promise(resolve => setTimeout(resolve, 500));
  }
  throw new Error(`${PAGE} did not answer`);
});

test.afterAll(async () => {
  preview?.kill();
  await keycloak?.stop();
  if (copy) {
    await rm(copy, { recursive: true, force: true });
  }
});

const claimsOf = (authorization: string): Record<string, unknown> =>
  JSON.parse(Buffer.from(authorization.split('.')[1] ?? '', 'base64url').toString('utf8')) as Record<string, unknown>;

async function signIn(page: Page, calls: { path: string; authorization: string | undefined }[], start: string) {
  page.on('request', request => {
    const { pathname } = new URL(request.url());
    if (pathname.startsWith('/api/')) {
      calls.push({ path: pathname, authorization: request.headers()['authorization'] });
    }
  });
  await page.goto(start);
  await page.waitForURL(url => url.port !== String(PORT));
  await page.locator('#username').fill('nadia');
  await page.locator('#password').fill('nadia-password');
  await page.locator('#kc-login').click();
  await page.waitForURL(url => url.origin === PAGE);
}

test('keeps the review link through the sign-in and shows its coverage', async ({ page }) => {
  await signIn(page, [], `${PAGE}/?proposal=prop-0042`);
  await expect(page.locator('#review-heading')).toBeVisible();
  await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Overview' }).click();
  await expect(page.locator('#coverage-summary')).toBeVisible();
  const back = new URL(page.url());
  expect(back.searchParams.get('proposal')).toBe('prop-0042');
  expect(back.searchParams.has('code')).toBe(false);
});

test('keeps the screen of a #sources link through the sign-in', async ({ page }) => {
  await signIn(page, [], `${PAGE}/#sources`);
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
