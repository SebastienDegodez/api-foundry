#!/usr/bin/env node
// Visual diff of the standalone page between a git ref (default origin/main) and the working tree.
//
//   node scripts/visual-diff.mjs [--base origin/main] [--out .visual] [--only overview,review]
//
// Builds both pages, serves them with `vite preview` behind the same Microcks mock as the e2e run
// (e2e/foundry-api.yaml), captures every screen in Paper and Deep ink at 1280 and 1440 pixels wide, and compares
// the two captures pixel by pixel. Writes <out>/report.md, the working tree's captures in <out>/head/ (for a pull
// request), and <out>/diff/*.png for each capture that differs.
// Exit code 1 when a capture differs: a refactoring of the components must leave every pixel where it was.
import { execFileSync, spawn } from 'node:child_process';
import { existsSync, mkdirSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

import { MicrocksContainer } from '@microcks/microcks-testcontainers';
import { chromium } from '@playwright/test';

const WEBUI = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const VITE = path.join(WEBUI, 'node_modules/vite/bin/vite.js');

// What a page shows before its capture: a path, then the clicks that open the state shown.
export const VIEWS = [
  { name: 'overview', path: '/' },
  { name: 'generate', path: '/#generate' },
  { name: 'generate-traffic', path: '/#generate', clicks: ['input[value="traffic-contract"]'] },
  { name: 'review', path: '/?proposal=prop-0042' },
  { name: 'preview', path: '/?proposal=prop-0042', clicks: ['#preview-open'] },
  { name: 'workflows', path: '/#workflows' },
  { name: 'divergences', path: '/#divergences' },
  { name: 'audit', path: '/#audit' },
  { name: 'sources', path: '/#sources' },
  { name: 'context', path: '/#context' },
  { name: 'settings', path: '/#settings' },
  { name: 'admin', path: '/#admin' }
];
const THEMES = ['paper', 'deep-ink'];
const WIDTHS = [1280, 1440];

const options = parse(process.argv.slice(2));
const out = path.resolve(WEBUI, options.out ?? '.visual');
const only = options.only ? options.only.split(',') : null;

rmSync(out, { recursive: true, force: true });
mkdirSync(path.join(out, 'diff'), { recursive: true });
mkdirSync(path.join(out, 'head'), { recursive: true });

const headDist = path.join(out, 'dist-head');
const baseDist = path.join(out, 'dist-base');
build(WEBUI, headDist);
build(extract(options.base ?? 'origin/main', path.join(out, 'base-src')), baseDist);

const microcks = await new MicrocksContainer('quay.io/microcks/microcks-uber:1.16.0-native')
  .withTmpFs({ '/tmp': 'rw' })
  .withMainArtifacts([path.join(WEBUI, 'e2e/foundry-api.yaml')])
  .start();
const mock = microcks.getRestMockEndpoint('FoundryApi', '1.0.0');
const servers = [serve(headDist, 4183, mock), serve(baseDist, 4184, mock)];
// CHROMIUM_PATH: a Chrome binary other than the one this Playwright downloaded (a cloud sandbox, for example).
const browser = await chromium.launch({
  ...(process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {}),
  // Software rendering, one colour profile: the same page then gives the same pixels from one capture to the next.
  args: ['--disable-gpu', '--force-color-profile=srgb', '--font-render-hinting=none', '--disable-partial-raster', '--disable-skia-runtime-opts']
});
const rows = [];
try {
  await Promise.all([ready('http://localhost:4183/'), ready('http://localhost:4184/')]);
  for (const view of VIEWS.filter(entry => !only || only.includes(entry.name))) {
    for (const theme of THEMES) {
      for (const width of WIDTHS) {
        const name = `${view.name}-${theme}-${width}`;
        const head = await capture(browser, 'http://localhost:4183', view, theme, width);
        const base = await capture(browser, 'http://localhost:4184', view, theme, width);
        writeFileSync(path.join(out, 'head', `${name}.png`), Buffer.from(head, 'base64'));
        let result = await compare(browser, base, head);
        if (result.differing !== 0) {
          // A second capture of both pages tells a real change from a pixel of anti-aliasing that moved.
          const again = await compare(browser, await capture(browser, 'http://localhost:4184', view, theme, width),
            await capture(browser, 'http://localhost:4183', view, theme, width));
          if (again.differing < result.differing) result = again;
        }
        if (result.diff) writeFileSync(path.join(out, 'diff', `${name}.png`), Buffer.from(result.diff, 'base64'));
        rows.push({ name, ...result });
        console.log(`${result.differing === 0 ? 'same' : 'DIFF'} ${name} ${result.detail}`);
      }
    }
  }
} finally {
  await browser.close();
  servers.forEach(server => server.kill());
  await microcks.stop();
}

const differing = rows.filter(row => row.differing !== 0);
writeFileSync(path.join(out, 'report.md'), [
  `# Visual diff: ${options.base ?? 'origin/main'} → working tree`,
  '',
  `${rows.length - differing.length} of ${rows.length} captures identical.`,
  '',
  '| Capture | Result |',
  '| --- | --- |',
  ...rows.map(row => `| ${row.name} | ${row.differing === 0 ? 'identical' : row.detail} |`)
].join('\n') + '\n');
process.exit(differing.length === 0 ? 0 : 1);

function parse(args) {
  const parsed = {};
  for (let index = 0; index < args.length; index += 2) parsed[args[index].replace(/^--/, '')] = args[index + 1];
  return parsed;
}

// The webui/ of a ref, with this tree's node_modules (a refactoring changes no dependency).
function extract(ref, into) {
  mkdirSync(into, { recursive: true });
  const archive = execFileSync('git', ['archive', ref, 'webui'], { cwd: path.dirname(WEBUI), maxBuffer: 1 << 30 });
  execFileSync('tar', ['-x', '-C', into], { input: archive });
  const webui = path.join(into, 'webui');
  if (!existsSync(path.join(webui, 'node_modules'))) symlinkSync(path.join(WEBUI, 'node_modules'), path.join(webui, 'node_modules'));
  return webui;
}

function build(root, outDir) {
  execFileSync(process.execPath, [VITE, 'build', '--outDir', outDir, '--emptyOutDir'], { cwd: root, stdio: 'inherit' });
}

function serve(dist, port, mock) {
  return spawn(process.execPath, [VITE, 'preview', '--outDir', dist, '--port', String(port), '--strictPort', '--bypass-lock'],
    { cwd: WEBUI, env: { ...process.env, FOUNDRY_API_MOCK: mock }, stdio: 'ignore' });
}

async function ready(url) {
  for (let tries = 0; tries < 120; tries += 1) {
    if (await fetch(url).then(response => response.ok, () => false)) return;
    await new Promise(resolve => setTimeout(resolve, 500));
  }
  throw new Error(`${url} did not answer`);
}

async function capture(browser, origin, view, theme, width) {
  const context = await browser.newContext({ viewport: { width, height: 900 }, locale: 'en-US', timezoneId: 'UTC',
    reducedMotion: 'reduce' });
  await context.addInitScript(chosen => {
    window.localStorage.setItem('foundry.theme', chosen);
    window.localStorage.setItem('foundry.language', 'en');
  }, theme);
  const page = await context.newPage();
  await page.goto(`${origin}${view.path}`);
  await page.waitForLoadState('networkidle');
  for (const selector of view.clicks ?? []) {
    await page.locator(selector).first().click();
    await page.waitForLoadState('networkidle');
  }
  await page.evaluate(() => document.fonts.ready);
  await page.waitForTimeout(300);
  const png = await page.screenshot({ fullPage: true, animations: 'disabled', caret: 'hide' });
  await context.close();
  return png.toString('base64');
}

// Pixel comparison in a canvas: the differing pixels in red over a faded copy of the base capture.
async function compare(browser, base, head) {
  if (base === head) return { differing: 0, detail: 'identical' };
  const page = await browser.newPage();
  const result = await page.evaluate(async ([one, other]) => {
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
      const canvas = new OffscreenCanvas(width, height);
      const context = canvas.getContext('2d');
      context.drawImage(image, 0, 0);
      return context.getImageData(0, 0, width, height).data;
    };
    const a = pixels(before);
    const b = pixels(after);
    const canvas = new OffscreenCanvas(width, height);
    const context = canvas.getContext('2d');
    const diff = context.createImageData(width, height);
    let differing = 0;
    for (let index = 0; index < a.length; index += 4) {
      const same = a[index] === b[index] && a[index + 1] === b[index + 1] && a[index + 2] === b[index + 2] && a[index + 3] === b[index + 3];
      if (!same) differing += 1;
      diff.data[index] = same ? 255 - (255 - a[index]) / 4 : 255;
      diff.data[index + 1] = same ? 255 - (255 - a[index + 1]) / 4 : 0;
      diff.data[index + 2] = same ? 255 - (255 - a[index + 2]) / 4 : 0;
      diff.data[index + 3] = 255;
    }
    context.putImageData(diff, 0, 0);
    const blob = await canvas.convertToBlob({ type: 'image/png' });
    const bytes = new Uint8Array(await blob.arrayBuffer());
    let binary = '';
    for (let index = 0; index < bytes.length; index += 0x8000) binary += String.fromCharCode(...bytes.subarray(index, index + 0x8000));
    const size = before.width === after.width && before.height === after.height ? '' : `, size ${before.width}×${before.height} → ${after.width}×${after.height}`;
    return { differing, total: width * height, size, diff: btoa(binary) };
  }, [base, head]);
  await page.close();
  const percent = ((100 * result.differing) / result.total).toFixed(3);
  return { differing: result.differing, detail: `${result.differing} px (${percent} %)${result.size}`, diff: result.differing ? result.diff : null };
}
