#!/usr/bin/env node
// Visual diff of the standalone page between a git ref (default origin/main) and the working tree.
//
//   node scripts/visual-diff.mjs [--base origin/main] [--only overview,review]
//
// Builds both pages, serves them with `vite preview` behind the same Microcks mock as the e2e run
// (e2e/foundry-api.yaml), captures every screen in Paper and Deep ink at 1280 and 1440 pixels wide, and compares
// the two captures pixel by pixel. Writes .visual/report.md, the working tree's captures in .visual/head/ (for a pull
// request), and .visual/diff/*.png for each capture that differs.
// Exit code 0: every capture identical; 1: a capture differs (a refactoring must leave every pixel where it was);
// 2: the run itself failed.
import { execFileSync, spawn } from 'node:child_process';
import { existsSync, mkdirSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:net';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';

import { MicrocksContainer } from '@microcks/microcks-testcontainers';
import { chromium } from '@playwright/test';

const WEBUI = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const VITE = path.join(WEBUI, 'node_modules/vite/bin/vite.js');
const OUT = path.join(WEBUI, '.visual');
// The clock of both pages: a relative time (« 3 minutes ago ») then reads the same in both captures.
const NOW = new Date('2026-06-01T12:00:00Z');

// Opens the first divergence of the traffic from « Quality ».
const EXAMINE = ['section[aria-labelledby="findings-traffic"] button.line', 'section[aria-labelledby="findings-traffic"] button.secondary'];

// What a page shows before its capture: a path, then the clicks that open the state shown, then a text typed in a field.
const VIEWS = [
  { name: 'overview', path: '/' },
  { name: 'generate', path: '/#generate' },
  { name: 'generate-traffic', path: '/#generate', clicks: ['input[value="traffic-contract"]'] },
  { name: 'review', path: '/?proposal=prop-0042' },
  { name: 'preview', path: '/?proposal=prop-0042', clicks: ['#preview-open'] },
  { name: 'workflows', path: '/#workflows' },
  { name: 'traffic-coverage', path: '/#audit', clicks: ['#quality-tab-coverage'] },
  { name: 'audit', path: '/#audit' },
  { name: 'correction', path: '/#audit', clicks: ['#audit-fix'] },
  { name: 'differences', path: '/#audit', clicks: ['#audit-fix', '#differences-link'] },
  { name: 'sources', path: '/#sources' },
  { name: 'context', path: '/#context' },
  { name: 'context-dictionary', path: '/#context', clicks: ['#dictionaries button[aria-label="Edit currencies.yaml"]'] },
  { name: 'context-preview', path: '/#context', clicks: ['#dictionaries button[aria-label="Edit currencies.yaml"]', '.editor button.primary'] },
  { name: 'settings', path: '/#settings' },
  { name: 'admin', path: '/#admin' },
  { name: 'rights', path: '/#rights' },
  { name: 'review-editor', path: '/?proposal=prop-0042', clicks: ['#items .decision button:text-is("Edit")'] },
  { name: 'review-reject', path: '/?proposal=prop-0042', clicks: ['#items .decision button:text-is("Reject")'] },
  { name: 'divergence-detail', path: '/#audit', clicks: [...EXAMINE] },
  { name: 'divergence-test', path: '/#audit',
    clicks: [...EXAMINE, 'input[value="implementation-suspect"]', '#who-is-right button.primary'] },
  { name: 'divergence-correction', path: '/#audit', clicks: [...EXAMINE, '#who-is-right button.primary'] },
  { name: 'divergence-mapping', path: '/#audit', clicks: ['#quality-tab-coverage', '#unmatched-traffic tr.flow button.link'] },
  { name: 'coverage-addition', path: '/#audit', clicks: ['#quality-tab-coverage', '#contract-coverage button.link'] },
  { name: 'sources-correction', path: '/#sources', clicks: ['#path-patterns tr.pattern button.link'] },
  { name: 'search', path: '/', type: { into: '#search', text: 'a' } }
];
const THEMES = ['paper', 'deep-ink'];
const WIDTHS = [1280, 1440];

try {
  process.exit(await main(parseArgs({ options: { base: { type: 'string', default: 'origin/main' }, only: { type: 'string' } } }).values));
} catch (error) {
  console.error(error);
  process.exit(2);
}

async function main({ base: baseRef, only }) {
  const views = chosen(only);
  for (const folder of ['head', 'diff', 'dist-head', 'dist-base', 'base-src']) rmSync(path.join(OUT, folder), { recursive: true, force: true });
  mkdirSync(path.join(OUT, 'diff'), { recursive: true });
  mkdirSync(path.join(OUT, 'head'), { recursive: true });

  build(WEBUI, path.join(OUT, 'dist-head'));
  build(extract(baseRef, path.join(OUT, 'base-src')), path.join(OUT, 'dist-base'));

  const microcks = await new MicrocksContainer('quay.io/microcks/microcks-uber:1.16.0-native')
    .withTmpFs({ '/tmp': 'rw' })
    .withMainArtifacts([path.join(WEBUI, 'e2e/foundry-api.yaml')])
    .start();
  const servers = [];
  let browser;
  try {
    const mock = microcks.getRestMockEndpoint('FoundryApi', '1.0.0');
    const pages = { head: serve('dist-head', await freePort(), mock, servers), base: serve('dist-base', await freePort(), mock, servers) };
    await Promise.all(Object.values(pages).map(ready));
    browser = await chromium.launch({
      // CHROMIUM_PATH: a Chrome binary other than the one this Playwright downloaded (a cloud sandbox, for example).
      ...(process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {}),
      // Software rendering, one colour profile: the same page then gives the same pixels from one capture to the next.
      args: ['--disable-gpu', '--force-color-profile=srgb', '--font-render-hinting=none', '--disable-partial-raster', '--disable-skia-runtime-opts']
    });
    const rows = [];
    for (const view of views) {
      for (const theme of THEMES) {
        for (const width of WIDTHS) rows.push(await compareView(browser, pages, { view, theme, width }));
      }
    }
    report(baseRef, rows);
    return rows.every(row => row.differing === 0) ? 0 : 1;
  } finally {
    servers.forEach(server => server.process.kill());
    await browser?.close().catch(() => {});
    await microcks.stop();
  }
}

function chosen(only) {
  if (!only) return VIEWS;
  const names = only.split(',');
  const unknown = names.filter(name => !VIEWS.some(view => view.name === name));
  if (unknown.length) throw new Error(`Unknown view ${unknown.join(', ')}; known: ${VIEWS.map(view => view.name).join(', ')}`);
  return VIEWS.filter(view => names.includes(view.name));
}

// One view in one theme at one width. A capture that differs is taken again on both sides: the pair with the fewer
// differing pixels is kept, which tells a real change from a pixel of anti-aliasing that moved.
async function compareView(browser, pages, shot) {
  const name = `${shot.view.name}-${shot.theme}-${shot.width}`;
  const take = async () => {
    const head = await capture(browser, pages.head, shot);
    const base = await capture(browser, pages.base, shot);
    return { head, ...(await compare(browser, base, head)) };
  };
  let result = await take();
  if (result.differing !== 0) {
    const again = await take();
    if (again.differing < result.differing) result = again;
  }
  writeFileSync(path.join(OUT, 'head', `${name}.png`), Buffer.from(result.head, 'base64'));
  if (result.diff) writeFileSync(path.join(OUT, 'diff', `${name}.png`), Buffer.from(result.diff, 'base64'));
  console.log(`${result.differing === 0 ? 'same' : 'DIFF'} ${name} ${result.detail}`);
  return { name, differing: result.differing, detail: result.detail };
}

function report(baseRef, rows) {
  const differing = rows.filter(row => row.differing !== 0);
  writeFileSync(path.join(OUT, 'report.md'), [
    `# Visual diff: ${baseRef} → working tree`,
    '',
    `${rows.length - differing.length} of ${rows.length} captures identical.`,
    '',
    '| Capture | Result |',
    '| --- | --- |',
    ...rows.map(row => `| ${row.name} | ${row.detail} |`)
  ].join('\n') + '\n');
}

// git and tar of the system, by their absolute path: a folder of the user's PATH never stands in for them.
const GIT = '/usr/bin/git';
const TAR = '/usr/bin/tar';

// The commit a ref names (origin/main, a branch, a sha); anything else, an option such as --output=… included, is refused.
function commitOf(ref) {
  if (!/^\w[\w./~^@{}-]*$/.test(ref)) throw new Error(`Not a git ref: ${ref}`);
  const commit = execFileSync(GIT, ['rev-parse', '--verify', '--end-of-options', `${ref}^{commit}`],
    { cwd: path.dirname(WEBUI), encoding: 'utf8' }).trim();
  if (!/^[0-9a-f]{40,64}$/.test(commit)) throw new Error(`Not a commit: ${ref}`);
  return commit;
}

// The webui/ of a ref, with this tree's node_modules (a refactoring changes no dependency).
function extract(ref, into) {
  mkdirSync(into, { recursive: true });
  const archive = execFileSync(GIT, ['archive', commitOf(ref), 'webui'], { cwd: path.dirname(WEBUI), maxBuffer: 1 << 30 });
  execFileSync(TAR, ['-x', '-C', into], { input: archive });
  const webui = path.join(into, 'webui');
  if (!existsSync(path.join(webui, 'node_modules'))) symlinkSync(path.join(WEBUI, 'node_modules'), path.join(webui, 'node_modules'));
  return webui;
}

function build(root, outDir) {
  execFileSync(process.execPath, [VITE, 'build', '--outDir', outDir, '--emptyOutDir'], { cwd: root, stdio: ['ignore', 'ignore', 'inherit'] });
}

function serve(dist, port, mock, servers) {
  const server = {
    url: `http://localhost:${port}`,
    process: spawn(process.execPath, [VITE, 'preview', '--outDir', path.join(OUT, dist), '--port', String(port), '--strictPort', '--bypass-lock'],
      { cwd: WEBUI, env: { ...process.env, FOUNDRY_API_MOCK: mock }, stdio: ['ignore', 'ignore', 'inherit'] }),
    exited: false
  };
  server.process.on('exit', () => { server.exited = true; });
  servers.push(server);
  return server;
}

// A port nobody listens on, so that two runs (two worktrees) go side by side.
function freePort() {
  return new Promise((resolve, reject) => {
    const probe = createServer().once('error', reject).listen(0, () => {
      const { port } = probe.address();
      probe.close(() => resolve(port));
    });
  });
}

// Ready once the page answers through its own proxy to the mock: a server already on the port would not.
async function ready(server) {
  for (let tries = 0; tries < 120; tries += 1) {
    if (server.exited) throw new Error(`vite preview on ${server.url} stopped (port taken?)`);
    if (await fetch(`${server.url}/api/proposals/open`).then(response => response.ok, () => false)) return;
    await new Promise(resolve => setTimeout(resolve, 500));
  }
  throw new Error(`${server.url} did not answer`);
}

async function capture(browser, server, { view, theme, width }) {
  const context = await browser.newContext({ viewport: { width, height: 900 }, locale: 'en-US', timezoneId: 'UTC',
    reducedMotion: 'reduce' });
  await context.addInitScript(chosenTheme => {
    window.localStorage.setItem('foundry.theme', chosenTheme);
    window.localStorage.setItem('foundry.language', 'en');
  }, theme);
  const page = await context.newPage();
  await page.clock.setFixedTime(NOW);
  await page.goto(`${server.url}${view.path}`);
  await page.waitForLoadState('networkidle');
  for (const selector of view.clicks ?? []) {
    await page.locator(selector).first().click();
    await page.waitForLoadState('networkidle');
  }
  if (view.type) {
    await page.locator(view.type.into).fill(view.type.text);
    await page.waitForLoadState('networkidle');
  }
  await page.evaluate(() => document.fonts.ready);
  await page.waitForTimeout(300);
  const png = await page.screenshot({ fullPage: true, animations: 'disabled', caret: 'hide' });
  await context.close();
  return png.toString('base64');
}

// Pixel comparison in a canvas of the larger size: the differing pixels in red over a faded copy of the base capture.
async function compare(browser, base, head) {
  if (base === head) return { differing: 0, detail: 'identical', diff: null };
  const page = await browser.newPage();
  try {
    const result = await page.evaluate(diffInPage, [base, head]);
    const percent = ((100 * result.differing) / result.total).toFixed(3);
    return { differing: result.differing, detail: `${result.differing} px (${percent} %)${result.size}`, diff: result.differing ? result.diff : null };
  } finally {
    await page.close();
  }
}

// Runs in the browser page: Image, OffscreenCanvas and btoa are the page's.
async function diffInPage([one, other]) {
  const load = source => new Promise((resolve, reject) => {
    const image = new Image();
    image.onload = () => resolve(image);
    image.onerror = reject;
    image.src = `data:image/png;base64,${source}`;
  });
  const [before, after] = await Promise.all([load(one), load(other)]);
  const width = Math.max(before.width, after.width);
  const height = Math.max(before.height, after.height);
  const pixels = image => {
    const context = new OffscreenCanvas(width, height).getContext('2d');
    context.drawImage(image, 0, 0);
    return context.getImageData(0, 0, width, height).data;
  };
  const a = pixels(before);
  const b = pixels(after);
  const canvas = new OffscreenCanvas(width, height);
  const context = canvas.getContext('2d');
  const diff = context.createImageData(width, height);
  const faded = value => 255 - (255 - value) / 4;
  let differing = 0;
  for (let index = 0; index < a.length; index += 4) {
    const same = a[index] === b[index] && a[index + 1] === b[index + 1] && a[index + 2] === b[index + 2] && a[index + 3] === b[index + 3];
    if (!same) differing += 1;
    diff.data.set(same ? [faded(a[index]), faded(a[index + 1]), faded(a[index + 2]), 255] : [255, 0, 0, 255], index);
  }
  context.putImageData(diff, 0, 0);
  const bytes = new Uint8Array(await (await canvas.convertToBlob({ type: 'image/png' })).arrayBuffer());
  let binary = '';
  for (let index = 0; index < bytes.length; index += 0x8000) binary += String.fromCharCode(...bytes.subarray(index, index + 0x8000));
  const size = before.width === after.width && before.height === after.height ? '' : `, size ${before.width}×${before.height} → ${after.width}×${after.height}`;
  return { differing, total: width * height, size, diff: btoa(binary) };
}
