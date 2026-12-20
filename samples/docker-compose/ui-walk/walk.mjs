import { chromium } from 'playwright-core';
const out = process.argv[2];
const contract = process.argv[3];
// CHROMIUM names an installed browser; without it Playwright resolves its own.
const browser = await chromium.launch({ ...(process.env.CHROMIUM ? { executablePath: process.env.CHROMIUM } : {}), headless: true });
const base = process.env.FOUNDRY_WEB || 'http://localhost:8084';
let failed = [];
const results = [];
let current = 'login';
const note = (screen, ok, detail) => { results.push({ screen, ok, detail }); console.log(`${ok ? 'OK ' : 'KO '} ${screen}: ${detail}`); };

async function session(user, password) {
  const ctx = await browser.newContext({ viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 2, locale: 'en-US', timezoneId: 'UTC' });
  const page = await ctx.newPage();
  page.on('response', r => { if (r.status() >= 400 && r.url().includes('/api/')) failed.push(`${r.status()} ${new URL(r.url()).pathname}`);
    if (r.status() >= 400 && r.url().includes('/api/')) console.log(`   HTTP ${r.status()} ${r.request().method()} ${new URL(r.url()).pathname}  [${current}]`); });
  page.on('pageerror', e => console.log(`   pageerror [${current}]`, String(e).slice(0, 200)));
  await page.goto(`${base}/`);
  await page.waitForURL(/realms\/foundry/, { timeout: 15000 });
  await page.fill('#username', user); await page.fill('#password', password); await page.click('#kc-login');
  await page.waitForURL(`${base}/**`, { timeout: 15000 });
  await page.waitForTimeout(2500);
  return { ctx, page };
}
const shot = async (page, name) => { await page.waitForTimeout(1500); await page.screenshot({ path: `${out}/${name}.png`, fullPage: true }); };
const nav = (page, name) => page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: new RegExp(`^${name}`) });

{
  const { ctx, page } = await session('nadia', 'nadia-password');
  // Foundry signs in on the server: the browser keeps its session cookie and no token at all.
  const cookie = (await ctx.cookies()).some(c => c.name === '__Host-foundry' && c.httpOnly);
  const token = await page.evaluate(() => Object.keys({ ...localStorage, ...sessionStorage }).some(key => /token/i.test(key)));
  note('login (Foundry, Keycloak)', cookie && !token, cookie && !token ? 'back on the page with a session cookie, no token stored' : `cookie ${cookie}, token stored ${token}`);
  for (const [name, file] of [['Overview', '01-overview'], ['Generate', '02-generate']]) {
    current = name; failed = []; await nav(page, name).click(); await shot(page, `nadia-${file}`);
    const text = await page.locator('main, body').first().innerText();
    const shown = text.match(/not found|unavailable|could not|error|refus|failed/i);
    note(name, failed.length === 0 && !shown, shown ? `the page says "${shown[0]}"` : 'shown');
  }
  current = 'Generate (upload)';
  await page.getByLabel('Contract', { exact: true }).setInputFiles(contract);
  await shot(page, 'nadia-02b-generate-with-contract');
  await page.getByRole('button', { name: 'Generate examples' }).click();
  await page.waitForTimeout(4000);
  await shot(page, 'nadia-03-review-after-generate');
  const items = await page.locator('#items > li').count();
  note('Generate then Review', items > 0, `${items} item(s) on the Review after "Generate examples"`);
  for (const [name, file] of [['Review', '03b-review'], ['Contract vs traffic', '04-traffic'], ['Audit', '05-audit'], ['Sources', '06-sources'], ['Context', '07-context'], ['Settings', '08-settings']]) {
    current = name; failed = []; await nav(page, name).click(); await shot(page, `nadia-${file}`);
    const text = (await page.locator('main, body').first().innerText()).slice(0, 6000);
    const shown = text.match(/not found|unavailable|could not|error|refus|failed/i);
    note(name, failed.length === 0 && !shown, failed.length || shown ? `API refusals: ${failed.join(', ') || 'none'}; page says "${shown ? shown[0] : ''}"` : 'shown');
  }
  const adminButton = nav(page, 'AI providers');
  current = 'AI providers (as nadia)';
  if (await adminButton.count()) { await adminButton.click(); await shot(page, 'nadia-09-ai-providers-as-member'); }
  await ctx.close();
}
{
  const { ctx, page } = await session('ada', 'ada-password');
  current = 'Administration';
  await page.goto(`${base}/#admin`); await page.reload(); await page.waitForTimeout(2000);
  await shot(page, 'ada-10-administration');
  const heading = await page.locator('#admin-heading').count() ? await page.locator('#admin-heading').innerText() : '(no heading)';
  const rows = await page.locator('#ai-providers tbody tr').count();
  note('Administration (ada)', rows > 0, `heading "${heading}", ${rows} provider row(s)`);
  await ctx.close();
}
await browser.close();
process.exit(results.every(r => r.ok) ? 0 : 1);
