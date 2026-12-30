import { execFileSync, spawn, type ChildProcess } from 'node:child_process';
import fs from 'node:fs';
import { createRequire } from 'node:module';
import net from 'node:net';
import path from 'node:path';

import { expect, test, type Page } from '@playwright/test';
import { GenericContainer, Wait, type StartedTestContainer } from 'testcontainers';

// Foundry's element inside the Microcks v2 web UI (a SvelteKit app), for a capture only. Needs:
//  - MICROCKS_V2_UI: the folder of that app (web-ui/app of the Microcks checkout; only read and run, never changed);
//  - the local image microcks-uber:v2-arazzo, its backend (the image serves no UI).
// CI has neither: the spec skips.
const IMAGE = 'microcks-uber:v2-arazzo';
const APP = process.env.MICROCKS_V2_UI;

const imagePresent = () => {
  try {
    return execFileSync('docker', ['images', '-q', IMAGE]).toString().trim() !== '';
  } catch {
    return false;
  }
};

const freePort = () =>
  new Promise<number>((resolve, reject) => {
    const server = net.createServer();
    server.listen(0, '127.0.0.1', () => {
      const { port } = server.address() as net.AddressInfo;
      server.close(() => resolve(port));
    });
    server.on('error', reject);
  });

async function until(url: string) {
  for (let tries = 0; tries < 240; tries += 1) {
    if (await fetch(url).then(response => response.ok, () => false)) return;
    await new Promise(resolve => setTimeout(resolve, 500));
  }
  throw new Error(`${url} did not answer`);
}

// Stands in for Microcks, which cannot load the component yet, on the navigation and the content area of the v2 shell
// (deep-ink AppShell: <nav class="sidenav"> and <main id="main">): a « Foundry » entry, and on a click the element
// takes the place of the page, with Foundry's address and host="microcks".
async function mountFoundry(page: Page, foundry: string) {
  await page.addScriptTag({ type: 'module', url: `${foundry}/component/microcks-foundry.js` });
  await page.evaluate(base => {
    const list = document.querySelector('nav.sidenav ul')!;
    const link = document.createElement('a');
    link.className = 'sidenav-link';
    link.href = '#/foundry';
    link.innerHTML = '<span>Foundry</span>';
    const entry = document.createElement('li');
    entry.id = 'microcks-foundry-entry';
    entry.append(link);
    list.append(entry);
    link.addEventListener('click', event => {
      event.preventDefault();
      list.querySelectorAll('a.sidenav-link').forEach(item => item.removeAttribute('aria-current'));
      link.setAttribute('aria-current', 'page');
      const area = document.querySelector('main#main')!;
      [...area.children].forEach(child => {
        if (child.tagName !== 'FOOTER') (child as HTMLElement).style.display = 'none';
      });
      const element = document.createElement('microcks-foundry');
      element.setAttribute('base', base);
      element.setAttribute('host', 'microcks');
      area.insertBefore(element, area.querySelector('footer'));
    });
  }, foundry);
  await page.locator('#microcks-foundry-entry a').click();
}

test.describe('Foundry inside Microcks v2', () => {
  test.skip(!APP, 'MICROCKS_V2_UI (the folder of the Microcks v2 web app) is not set');
  test.skip(!!APP && !fs.existsSync(path.join(APP, 'node_modules')), `${APP} has no node_modules`);
  test.skip(!imagePresent(), `the local image ${IMAGE} is not present`);
  test.use({ deviceScaleFactor: 2 });

  let backend: StartedTestContainer | undefined;
  let ui: ChildProcess | undefined;
  let uiUrl = '';

  test.beforeAll(async () => {
    backend = await new GenericContainer(IMAGE)
      .withExposedPorts(8080)
      .withEnvironment({ JDK_JAVA_OPTIONS: '-Xms64m -Xmx512m' })
      // The Docker VM's disk may be full: the temp dir then lives in memory.
      .withTmpFs({ '/tmp': 'rw' })
      .withWaitStrategy(Wait.forHttp('/api/health', 8080))
      .start();
    const port = await freePort();
    uiUrl = `http://127.0.0.1:${port}`;
    ui = spawn(
      process.execPath,
      [path.join(path.dirname(createRequire(path.join(APP!, 'package.json')).resolve('vite/package.json')), 'bin/vite.js'), 'dev', '--host', '127.0.0.1', '--port', String(port), '--strictPort'],
      {
        cwd: APP,
        env: { ...process.env, MICROCKS_API_URL: `http://${backend.getHost()}:${backend.getMappedPort(8080)}` },
        stdio: 'inherit'
      }
    );
    await until(`${uiUrl}/`);
  });

  test.afterAll(async () => {
    ui?.kill();
    await backend?.stop();
  });

  for (const theme of ['light', 'dark'] as const) {
    test(`shows the Overview in the content area of the Microcks page, ${theme}`, async ({ page, baseURL }) => {
      await page.setViewportSize({ width: 1440, height: 1000 });
      // The v2 UI keeps its theme in localStorage (microcks-theme) and wears it as <html data-theme>.
      await page.addInitScript(value => localStorage.setItem('microcks-theme', value), theme);
      await page.goto(uiUrl);
      await expect(page.locator('html')).toHaveAttribute('data-theme', theme);
      await expect(page.locator('nav.sidenav')).toBeVisible();
      await mountFoundry(page, baseURL!);
      const element = page.locator('main#main > microcks-foundry');
      await expect(element.getByRole('heading', { name: /findings to handle$/ })).toBeVisible();
      await expect(page.locator('nav.sidenav')).toContainText('Foundry');
      await page.waitForTimeout(500);
      fs.mkdirSync('e2e-captures', { recursive: true });
      await page.screenshot({ path: `e2e-captures/microcks-integrated${theme === 'dark' ? '-dark' : ''}.png` });
    });
  }
});
