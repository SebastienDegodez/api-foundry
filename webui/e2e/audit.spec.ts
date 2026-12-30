import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// « Quality », the findings of the audit (those for the agents are in quality-agents.spec.ts, those of the traffic in traffic.spec.ts), against the Microcks mock of e2e/foundry-api.yaml. What the mock can answer: every endpoint has one
// example, served whatever the request. So the audits read are always the three Acme Payments contracts (the first one
// has three findings, the others are read with the same findings), the correction is always the Payments one, and the
// run answers two contracts with a newer ruleset. The requests are checked in the browser (page.waitForRequest): their
// addresses are the ones the HTTP API contract names.

const KEY = 'git:contracts/payments.yaml';
const nav = (page: Page) => page.getByRole('navigation', { name: 'Screens' });
const screenOf = (page: Page) => page.getByRole('tabpanel', { name: 'Findings' });
const contracts = (page: Page) => page.getByRole('region', { name: 'Contracts', exact: true });
const rows = (page: Page) => contracts(page).getByRole('button');
const contract = (page: Page) => page.getByRole('region', { name: 'Payments API 1.0.0' });
const types = (page: Page) => page.getByRole('group', { name: 'Type of finding' });
const fix = (page: Page) => page.getByRole('button', { name: 'Fix 1 finding' });

test.describe('standalone Quality, the audit', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('is an entry of the navigation that counts the findings of the audit, for the agents and of the traffic', async ({ page }) => {
    await page.goto('/');
    const entry = nav(page).getByRole('button', { name: /^Quality/ });
    await expect(entry).toHaveText(/11$/);
    await entry.click();
    await expect(entry).toHaveAttribute('aria-current', 'page');
    await expect(page.getByRole('heading', { level: 2, name: 'Quality' })).toBeVisible();
    await expect(page.getByRole('tab', { selected: true })).toHaveText('Findings');
  });

  test('lists the audited contracts with their findings by type, the ruleset and what could not be audited', async ({ page }) => {
    await page.goto('/#audit');
    await expect(rows(page)).toHaveCount(4);
    await expect(rows(page).nth(0)).toHaveAccessibleName('Payments API 1.0.0 3 errors · 4 warnings · 2 infos Security 1 · Design 2 · Agents 2 · Traffic 4');
    await expect(rows(page).nth(1)).toHaveAccessibleName('Refunds API 2.0.0 No finding');
    await expect(screenOf(page)).toContainText('Last audit: 2026-03-30 · Ruleset: acme-payments v2');
    await expect(screenOf(page)).toContainText('Disabled in .foundry/rules/audit.yaml: audit.examples v2');
    await expect(screenOf(page)).toContainText('The repository of your contracts did not answer');
    await expect(screenOf(page)).toContainText('contracts/legacy.yaml');
  });

  test('S23_AC-01 reads the findings of the first contract under their type, each with its number', async ({ page }) => {
    const request = page.waitForRequest(call => call.method() === 'GET' && call.url().includes('/api/audits/findings'));
    await page.goto('/#audit');
    expect(new URL((await request).url()).searchParams.get('contract')).toBe(KEY);
    await expect(contract(page)).toContainText('git · primary · contracts/payments.yaml');
    const security = contract(page).getByRole('region', { name: 'Security 1' });
    await expect(security.getByRole('button')).toHaveAccessibleName(/^No 429 response declared.*POST \/payments Warning$/);
    const design = contract(page).getByRole('region', { name: 'Design 2' });
    await expect(design.getByRole('button').nth(0)).toHaveAccessibleName(/^Unresolved reference.*POST \/payments Error$/);
    await expect(design.getByRole('button').nth(1)).toHaveAccessibleName(/^Inconsistent naming.*2 operations Warning$/);
    await expect(rows(page).nth(0)).toHaveAttribute('aria-current', 'true');
  });

  test('AC-02 keeps the contracts and the findings of one type, and says what is left', async ({ page }) => {
    await page.goto('/#audit');
    await expect(types(page).getByRole('button')).toHaveText(['All 11', 'Security 1', 'Design 3', 'Agents 3', 'Traffic 4']);
    await types(page).getByRole('button', { name: 'Security 1' }).click();
    await expect(types(page).getByRole('button', { pressed: true })).toHaveText('Security 1');
    await expect(rows(page)).toHaveCount(1);
    await expect(screenOf(page).getByRole('status').filter({ hasText: '1 contract, 1 finding' })).toBeVisible();
    await expect(contract(page).getByRole('heading', { level: 4 })).toHaveText(['Security 1']);
  });

  test('AC-03 opens a finding in place, from the keyboard: why it matters, where, and its rule', async ({ page }) => {
    await page.goto('/#audit');
    const finding = contract(page).getByRole('button', { name: /^Inconsistent naming/ });
    await expect(finding).toHaveAttribute('aria-expanded', 'false');
    await finding.focus();
    await page.keyboard.press('Enter');
    await expect(finding).toHaveAttribute('aria-expanded', 'true');
    await expect(contract(page)).toContainText('One name spelt two ways');
    await expect(contract(page).getByRole('listitem').filter({ hasText: /^POST \/refunds$/ })).toBeVisible();
    await expect(contract(page)).toContainText('Rule audit.naming v1');
  });

  test('reads the findings of another contract without leaving the page', async ({ page }) => {
    await page.goto('/#audit');
    await expect(contract(page)).toBeVisible();
    const request = page.waitForRequest(call => call.url().includes('/api/audits/findings') && call.url().includes('Refunds'));
    await rows(page).nth(1).click();
    await request;
    await expect(rows(page).nth(1)).toHaveAttribute('aria-current', 'true');
    await expect(page).toHaveURL(/#audit$/);
  });

  test('AC-05 offers the SARIF report of the whole contract, whatever the filter, as a download the session fetches', async ({ page }) => {
    await page.goto('/#audit');
    await types(page).getByRole('button', { name: 'Security 1' }).click();
    const link = contract(page).getByRole('link', { name: 'Audit report (SARIF)' });
    await expect(contract(page)).toContainText('The report holds the findings of the audit only, not those for the agents nor those of the traffic.');
    await expect(link).toHaveAttribute('data-download');
    await expect(link).toHaveAttribute('href', new RegExp(`/api/audits/sarif\\?contract=${encodeURIComponent(KEY)}$`));
    const download = page.waitForEvent('download');
    await link.click();
    expect((await download).suggestedFilename()).toBe('sarif');
  });

  test('runs the audit and shows the contracts as the run left them, with the new count beside the entry', async ({ page }) => {
    await page.goto('/#audit');
    await expect(rows(page)).toHaveCount(4);
    const request = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/audits'));
    await page.getByRole('button', { name: 'Run audit' }).click();
    await request;
    await expect(rows(page)).toHaveCount(3);
    await expect(screenOf(page)).toContainText('Ruleset: acme-payments v3');
    await expect(screenOf(page)).not.toContainText('Disabled in');
    await expect(screenOf(page)).not.toContainText('did not answer');
    await expect(nav(page).getByRole('button', { name: /^Quality/ })).toHaveText(/10$/);
    await expect(page.getByRole('button', { name: 'Run audit' })).toBeEnabled();
  });

  test('shows the list then the contract on a phone, the focus on what is shown', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/#audit');
    await expect(rows(page)).toHaveCount(4);
    await expect(contract(page)).toBeHidden();
    await rows(page).nth(0).click();
    await expect(contract(page).getByRole('heading', { name: 'Payments API 1.0.0' })).toBeFocused();
    await expect(contracts(page)).toBeHidden();
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);
    await page.getByRole('button', { name: 'All contracts' }).click();
    await expect(rows(page).nth(0)).toBeFocused();
  });

  for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
    for (const [device, width] of [['desktop', 1440], ['phone', 390]] as const) {
      test(`is legible and passes the RGAA check in ${theme}, on a ${device}`, async ({ page }) => {
        await page.emulateMedia({ colorScheme: theme });
        await page.setViewportSize({ width, height: 900 });
        await page.goto('/#audit');
        await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
        await expect(rows(page)).toHaveCount(4);
        await page.screenshot({ path: `e2e-captures/audit-${device}-${theme}.png`, fullPage: true });
        await rows(page).nth(0).click();
        await contract(page).getByRole('button', { name: /^Unresolved reference/ }).click();
        await page.screenshot({ path: `e2e-captures/audit-${device}-${theme}-contract.png`, fullPage: true });
      });
    }
  }

  test('previews the correction: the diff, why each line changes, the compatibility and the checks', async ({ page }) => {
    await page.goto('/#audit');
    await fix(page).click();
    await expect(page.locator('#correction')).toBeVisible();
    await expect(page.locator('#correction-heading')).toHaveText('Review the changes before the pull request');
    await expect(page.locator('#correction .chip code').filter({ hasText: 'acme-payments/payments-api' })).toBeVisible();
    await expect(page.locator('#correction .chip code').filter({ hasText: 'foundry/fix-payments-api-1-0-0' })).toBeVisible();
    await expect(page.locator('#correction-diff .removed')).toHaveText("-               $ref: '#/components/schemas/Paymant'");
    await expect(page.locator('#correction-diff .added')).toHaveText("+               $ref: '#/components/schemas/Payment'");
    await expect(page.locator('#correction-reasons li')).toHaveCount(3);
    await expect(page.locator('#compatibility-verdict')).toBeVisible();
    await expect(page.locator('#compatibility-alert')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Download fixed contract' })).toBeVisible();
  });

  test('shows the field-level differences of the correction and comes back to it', async ({ page }) => {
    await page.goto('/#audit');
    await fix(page).click();
    await page.locator('#correction').getByRole('button', { name: 'Field-level differences' }).first().click();
    await expect(page.locator('#differences')).toBeVisible();
    await expect(page.locator('#correction')).toHaveCount(0);
    await page.locator('#differences').getByRole('button', { name: 'Back' }).first().click();
    await expect(page.locator('#correction')).toBeVisible();
  });

  test('opens the pull request of the previewed patch and links to it', async ({ page }) => {
    await page.goto('/#audit');
    await fix(page).click();
    const request = page.waitForRequest(call => call.method() === 'POST' && call.url().includes('/api/audits/correction/pull-request'));
    await page.getByRole('button', { name: /^Open PR on/ }).click();
    const sent = new URL((await request).url());
    expect(sent.searchParams.get('contract')).toBe(KEY);
    expect(sent.searchParams.get('digest')).toBe('3bf0c1d2');
    const opened = page.locator('#correction .opened a');
    await expect(opened).toHaveText('https://github.com/acme-payments/payments-api/pull/17');
    await expect(opened).toHaveAttribute('href', 'https://github.com/acme-payments/payments-api/pull/17');
  });

  test('goes back from the preview to « Quality », findings still shown', async ({ page }) => {
    await page.goto('/#audit');
    await fix(page).click();
    await page.locator('#correction .zone-header').getByRole('button', { name: 'Back' }).click();
    await expect(page.locator('#correction')).toHaveCount(0);
    await expect(contract(page)).toBeVisible();
    await expect(fix(page)).toBeFocused();
  });
});
