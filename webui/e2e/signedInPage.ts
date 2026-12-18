import { spawn, type ChildProcess } from 'node:child_process';
import { cp, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import type { Page } from '@playwright/test';
import { GenericContainer, Wait, type StartedTestContainer } from 'testcontainers';

// The built page behind a real sign-in: Authorization Code with PKCE (S256) against a real Keycloak, from
// quay.io/keycloak/keycloak:26.2.5 (KEYCLOAK_IMAGE names another image). The realm (keycloak-realm.json) holds the public
// client microcks-foundry, whose redirect URIs are the origins of the pages below, and fictitious users.
//
// The built page has no OIDC meta tag. Rather than rewriting it in the browser (a page the test fulfils itself has no
// address space, and Chromium then refuses its calls to Keycloak on localhost), it serves a copy of dist/ whose
// index.html carries <meta name="foundry-oidc-authority">, with a second `vite preview` that proxies /api to the same
// Microcks mock as the first. dist/ itself stays untouched for the other specs.
export const REALM = 'acme-payments';

export type SignedInPage = {
  // The origin of the page, http://localhost:<port>.
  url: string;
  // The realm's address, the issuer of the tokens.
  authority: string;
  stop: () => Promise<void>;
};

export async function startSignedInPage(port: number): Promise<SignedInPage> {
  const keycloak: StartedTestContainer = await new GenericContainer(process.env.KEYCLOAK_IMAGE ?? 'quay.io/keycloak/keycloak:26.2.5')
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
  const url = `http://localhost:${port}`;

  const copy = await mkdtemp(path.join(os.tmpdir(), 'foundry-dist-'));
  await cp(path.resolve('dist'), copy, { recursive: true });
  const index = path.join(copy, 'index.html');
  await writeFile(
    index,
    (await readFile(index, 'utf8')).replace('<head>', `<head><meta name="foundry-oidc-authority" content="${authority}">`)
  );
  // A second preview beside the one of the global setup: Vite 8.4 refuses it unless the lock is bypassed.
  const preview: ChildProcess = spawn(
    process.execPath,
    [path.resolve('node_modules/vite/bin/vite.js'), 'preview', '--outDir', copy, '--port', String(port), '--strictPort', '--bypass-lock'],
    { env: { ...process.env, FOUNDRY_API_MOCK: process.env.FOUNDRY_MOCK_ENDPOINT ?? '' }, stdio: 'inherit' }
  );
  const stop = async () => {
    preview.kill();
    await keycloak.stop();
    await rm(copy, { recursive: true, force: true });
  };
  for (let tries = 0; tries < 60; tries += 1) {
    if (await fetch(`${url}/api/proposals/open`).then(response => response.ok, () => false)) {
      return { url, authority, stop };
    }
    await new Promise(resolve => setTimeout(resolve, 500));
  }
  await stop();
  throw new Error(`${url} did not answer`);
}

// Opens `start` on the signed-in page, signs in on Keycloak as `user` and waits for the return to the page.
export async function signIn(page: Page, signedIn: SignedInPage, start: string, user: string, password: string) {
  const port = new URL(signedIn.url).port;
  await page.goto(start);
  await page.waitForURL(url => url.port !== port);
  await page.locator('#username').fill(user);
  await page.locator('#password').fill(password);
  await page.locator('#kc-login').click();
  await page.waitForURL(url => url.origin === signedIn.url);
}
