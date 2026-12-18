import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The Audit screen, against the Microcks mock of e2e/foundry-api.yaml. What the mock can answer: every endpoint has one
// example, served whatever the request. So the audits read are always the three Acme Payments contracts (the first one
// has three findings, the others are read with the same findings), the correction is always the Payments one, and the
// run answers two contracts with a newer ruleset. The requests are checked in the browser (page.waitForRequest): their
// addresses are the ones the HTTP API contract names.

const KEY = 'git:contracts/payments.yaml';
const nav = (page: Page) => page.getByRole('navigation', { name: 'Screens' });
const rows = (page: Page) => page.locator('#audited-contracts tbody tr');

test.describe('standalone Audit', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('is an entry of the navigation that counts the findings of the audited contracts', async ({ page }) => {
    await page.goto('/');
    const entry = nav(page).getByRole('button', { name: /^Audit/ });
    await expect(entry.locator('.count')).toHaveText('4');
    await entry.click();
    await expect(entry).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('#audit')).toBeVisible();
    await expect(page.locator('#audit h2')).toHaveText('Audit contracts');
  });

  test('lists the audited contracts with their ruleset, tallies, source, owner and what could not be audited', async ({ page }) => {
    await page.goto('/#audit');
    await expect(rows(page)).toHaveCount(3);
    await expect(page.locator('#ruleset')).toHaveText('Ruleset: acme-payments v2');
    await expect(page.locator('#disabled-rules')).toHaveText('1 rule disabled');
    await expect(page.locator('#disabled-rules')).toHaveAttribute('title', /audit\.examples v2/);
    const payments = rows(page).nth(0);
    await expect(payments.locator('.api')).toHaveText('Payments API 1.0.0');
    await expect(payments.locator('.errors .tally')).toHaveText('✕ 1');
    await expect(payments.locator('.errors .tally')).toHaveClass(/error/);
    await expect(payments.locator('.warnings .tally')).toHaveText(/2$/);
    await expect(payments.locator('.source')).toHaveText('git · primary');
    await expect(payments.locator('.source')).toHaveAttribute('title', 'Read from contracts/payments.yaml');
    await expect(rows(page).nth(1).locator('.errors .tally')).toHaveText(/0$/);
    await expect(rows(page).nth(1).locator('.common')).toHaveCount(0);
    await expect(rows(page).nth(2).locator('.common')).toHaveCount(1);
    await expect(page.locator('.common-note')).toBeVisible();
    await expect(page.locator('p.unreached')).toHaveCount(2);
    await expect(page.locator('#unreadable')).toContainText('contracts/legacy.yaml');
  });

  test('opens the findings of the first contract, each with its rule, its place and its level', async ({ page }) => {
    const request = page.waitForRequest(call => call.method() === 'GET' && call.url().includes('/api/audits/findings'));
    await page.goto('/#audit');
    expect(new URL((await request).url()).searchParams.get('contract')).toBe(KEY);
    const findings = page.locator('#findings');
    await expect(findings).toBeVisible();
    await expect(findings.locator('tbody tr')).toHaveCount(3);
    await expect(findings.locator('tbody tr').nth(0)).toContainText('audit.references');
    await expect(findings.locator('tbody tr').nth(0).locator('.level .tally')).toHaveClass(/error/);
    await expect(findings.locator('tbody tr').nth(1).locator('.level .tally')).toHaveClass(/warning/);
    await expect(findings.locator('tbody tr').nth(0).locator('.where')).toContainText('POST /payments');
    await expect(rows(page).nth(0)).toHaveClass(/selected/);
  });

  test('reads the findings of another contract when its link is followed, without leaving the page', async ({ page }) => {
    await page.goto('/#audit');
    await expect(page.locator('#findings')).toBeVisible();
    const request = page.waitForRequest(call => call.url().includes('/api/audits/findings') && call.url().includes('Refunds'));
    await rows(page).nth(1).getByRole('link').click();
    await request;
    await expect(rows(page).nth(1)).toHaveClass(/selected/);
    await expect(page).toHaveURL(/#audit$/);
  });

  test('offers the SARIF report of the contract as a download that the session fetches', async ({ page }) => {
    await page.goto('/#audit');
    const link = page.locator('#findings a.sarif');
    await expect(link).toHaveText('Download SARIF');
    await expect(link).toHaveAttribute('data-download');
    await expect(link).toHaveAttribute('href', new RegExp(`/api/audits/sarif\\?contract=${encodeURIComponent(KEY)}`));
    const download = page.waitForEvent('download');
    await link.click();
    expect((await download).suggestedFilename()).toBe('sarif');
  });

  test('runs the audit and shows the contracts as the run left them, with the new count beside the entry', async ({ page }) => {
    await page.goto('/#audit');
    await expect(rows(page)).toHaveCount(3);
    const request = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/audits'));
    await page.getByRole('button', { name: 'Run audit' }).click();
    await request;
    await expect(rows(page)).toHaveCount(2);
    await expect(page.locator('#ruleset')).toHaveText('Ruleset: acme-payments v3');
    await expect(page.locator('#disabled-rules')).toHaveCount(0);
    await expect(page.locator('p.unreached')).toHaveCount(0);
    await expect(nav(page).getByRole('button', { name: /^Audit/ }).locator('.count')).toHaveText('3');
    await expect(page.getByRole('button', { name: 'Run audit' })).toBeEnabled();
  });

  test('previews the correction: the diff, why each line changes, the compatibility and the checks', async ({ page }) => {
    await page.goto('/#audit');
    await expect(page.locator('#fix')).toBeVisible();
    await page.getByRole('button', { name: 'Preview diff and open PR' }).click();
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
    await page.getByRole('button', { name: 'Preview diff and open PR' }).click();
    await page.locator('#correction').getByRole('button', { name: 'Field-level differences' }).first().click();
    await expect(page.locator('#differences')).toBeVisible();
    await expect(page.locator('#correction')).toHaveCount(0);
    await page.locator('#differences').getByRole('button', { name: 'Back' }).first().click();
    await expect(page.locator('#correction')).toBeVisible();
  });

  test('opens the pull request of the previewed patch and links to it', async ({ page }) => {
    await page.goto('/#audit');
    await page.getByRole('button', { name: 'Preview diff and open PR' }).click();
    const request = page.waitForRequest(call => call.method() === 'POST' && call.url().includes('/api/audits/correction/pull-request'));
    await page.getByRole('button', { name: /^Open PR on/ }).click();
    const sent = new URL((await request).url());
    expect(sent.searchParams.get('contract')).toBe(KEY);
    expect(sent.searchParams.get('digest')).toBe('3bf0c1d2');
    const opened = page.locator('#correction .opened a');
    await expect(opened).toHaveText('https://github.com/acme-payments/payments-api/pull/17');
    await expect(opened).toHaveAttribute('href', 'https://github.com/acme-payments/payments-api/pull/17');
  });

  test('goes back from the preview to the audit, findings still shown', async ({ page }) => {
    await page.goto('/#audit');
    await page.getByRole('button', { name: 'Preview diff and open PR' }).click();
    await page.locator('#correction .zone-header').getByRole('button', { name: 'Back' }).click();
    await expect(page.locator('#correction')).toHaveCount(0);
    await expect(page.locator('#findings')).toBeVisible();
  });

  test('captures the screen in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({
        viewport: { width: 1440, height: 1000 },
        deviceScaleFactor: 2,
        timezoneId: 'UTC',
        locale: 'en-US',
        colorScheme: theme
      });
      const page = await context.newPage();
      await page.goto('/#audit');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await expect(rows(page)).toHaveCount(3);
      await expect(page.locator('#findings tbody tr')).toHaveCount(3);
      await page.screenshot({ path: `e2e-captures/audit-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
