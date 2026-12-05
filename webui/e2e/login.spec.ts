import { spawn, type ChildProcess } from 'node:child_process';
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import { expect, test } from '@playwright/test';
import { GenericContainer, Wait, type StartedTestContainer } from 'testcontainers';

// Authorization Code with PKCE (S256) against a real Keycloak, from the local image keycloak/keycloak:26.2.5. The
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
let copy: string;

test.beforeAll(async () => {
  test.setTimeout(240_000);
  keycloak = await new GenericContainer('keycloak/keycloak:26.2.5')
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
  const authority = `http://${keycloak.getHost()}:${keycloak.getMappedPort(8080)}/realms/${REALM}`;

  copy = await mkdtemp(path.join(os.tmpdir(), 'foundry-dist-'));
  await cp(path.resolve('dist'), copy, { recursive: true });
  const index = path.join(copy, 'index.html');
  await writeFile(
    index,
    (await readFile(index, 'utf8')).replace('<head>', `<head><meta name="foundry-oidc-authority" content="${authority}">`)
  );
  preview = spawn(
    process.execPath,
    [path.resolve('node_modules/vite/bin/vite.js'), 'preview', '--outDir', copy, '--port', String(PORT), '--strictPort'],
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
  const firstSigned = calls.findIndex(call => call.authorization);
  expect(calls.slice(firstSigned).every(call => call.authorization)).toBe(true);
  await expect(page.locator('microcks-foundry')).not.toHaveAttribute('data-login-error', /.*/);
});

test('shows a refused sign-in and does not send the person back to Keycloak', async ({ page }) => {
  await page.goto(`${PAGE}/?error=access_denied`);
  await expect(page.locator('microcks-foundry')).toHaveAttribute('data-login-error', /access_denied/);
  // Without a loop: still on the page, the refusal removed from its address.
  await page.waitForTimeout(1_500);
  const url = new URL(page.url());
  expect(url.origin).toBe(PAGE);
  expect(url.searchParams.has('error')).toBe(false);
});
