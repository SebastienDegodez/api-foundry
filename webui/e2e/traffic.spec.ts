import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The Contract vs traffic screen, against the Microcks mock of e2e/foundry-api.yaml. Every endpoint has one example, served
// whatever the request: four divergences (three of POST /payments, one of GET /payments/{paymentId}), the follow-up of the
// first, the coverage and the bindings the Sources screen reads too, and one decision, one test proposal and one contract
// update whichever divergence is asked about. The requests are checked in the browser (page.waitForRequest): their
// addresses and bodies are the ones the HTTP API contract names.

const call = (page: Page, method: string, suffix: string) =>
  page.waitForRequest(request => request.method() === method && request.url().includes(suffix));
const nav = (page: Page) => page.getByRole('navigation', { name: 'Screens' });
const list = (page: Page) => page.locator('#divergence-list tbody tr');

const statusReference = {
  apiName: 'Payments API', apiVersion: '1.0.0', operation: 'POST /payments', part: '201', location: 'body', field: 'status', rule: 'value-outside-enum'
};

test.describe('standalone Contract vs traffic', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('is an entry of the navigation under « Check » that counts the divergences, and opens from its link', async ({ page }) => {
    await page.goto('/');
    await expect(nav(page).getByRole('heading', { name: 'Check' })).toBeVisible();
    const entry = nav(page).getByRole('button', { name: /^Contract vs traffic/ });
    await expect(entry.locator('.count')).toHaveText('4');
    await entry.click();
    await expect(entry).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('#divergences h2')).toHaveText('Contract vs traffic');
    await expect(page.locator('#waiting-title')).toHaveCount(0);
    await expect(page).toHaveURL(/\/$/);
    await page.goto('/#divergences');
    await page.reload();
    await expect(page.locator('#divergences')).toBeVisible();
    await nav(page).getByRole('button', { name: 'Overview' }).click();
    await expect(page.locator('#divergences')).toHaveCount(0);
  });

  test('lists each divergence with its finding, impact, level and follow-up, and counts the filters', async ({ page }) => {
    await page.goto('/#divergences');
    await expect(list(page)).toHaveCount(4);
    await expect(page.locator('#field-divergences .intro')).toContainText('diff.classifier v1');
    await expect(page.locator('#divergence-filters .filter')).toHaveText(['All 4', 'Breaking 2', 'Non-breaking 2']);
    const status = list(page).nth(0);
    await expect(status.locator('.api')).toHaveText('Payments API 1.0.0');
    await expect(status.locator('.operation')).toHaveText('POST /payments');
    await expect(status.locator('.unread')).toHaveText('2 calls not read');
    await expect(status.locator('.finding')).toHaveText('status returns SHIPPED, not in the enum');
    await expect(status.locator('.impact')).toHaveText('✕ Breaking for clients');
    await expect(status.locator('.level')).toHaveText('Error');
    await expect(status.locator('.follow-up')).toHaveText('Alert · PR with the alert');
    await expect(list(page).nth(1).locator('.finding')).toHaveText('customer.email absent in 37 of 40 calls');
    await expect(list(page).nth(1).locator('.impact')).toHaveText('✕ Breaking');
    await expect(list(page).nth(3).locator('.finding')).toHaveText('status 404 answered in 3 of 16 calls, not declared');
    await expect(page.locator('#field-divergences .unreached')).toHaveText('Not reached: git. Its contracts are not compared.');
  });

  test('keeps the divergences of the filter pressed, breaking or not', async ({ page }) => {
    await page.goto('/#divergences');
    await expect(list(page)).toHaveCount(4);
    await page.getByRole('button', { name: /^Non-breaking/ }).click();
    await expect(page.getByRole('button', { name: /^Non-breaking/ })).toHaveAttribute('aria-pressed', 'true');
    await expect(page.getByRole('button', { name: /^All/ })).toHaveAttribute('aria-pressed', 'false');
    await expect(list(page)).toHaveCount(2);
    await expect(list(page).locator('.impact.non-breaking')).toHaveCount(2);
    await page.getByRole('button', { name: /^Breaking/ }).click();
    await expect(list(page)).toHaveCount(2);
    await expect(list(page).locator('.impact.breaking')).toHaveCount(2);
  });

  test('reviews an operation: the field-level differences, what the contract declares, what the traffic shows and its traces', async ({ page }) => {
    await page.goto('/#divergences');
    await page.getByRole('button', { name: 'Review POST /payments of Payments API 1.0.0' }).first().click();
    const detail = page.locator('#divergence-detail');
    await expect(detail).toBeVisible();
    await expect(page.locator('#divergence-list')).toHaveCount(0);
    await expect(detail.locator('#divergence-detail-title')).toBeFocused();
    await expect(detail.locator('#divergence-detail-title')).toContainText('Payments API 1.0.0');
    await expect(detail.locator('#divergence-detail-title .operation')).toHaveText('POST /payments');
    await expect(page.locator('#divergences > header')).toHaveCount(0);
    await expect(detail.locator('nav.crumbs')).toHaveText('Contract vs traffic / Payments API 1.0.0');
    await expect(detail.locator('#divergence-detail-title .api-chip .api')).toHaveText('Payments API 1.0.0');
    await expect(detail.locator('.chips .chip')).toHaveText(['microcks', '40 calls observed', '2 calls not read']);
    const rows = detail.locator('#field-differences tbody tr');
    await expect(rows).toHaveCount(3);
    await expect(rows.nth(0).locator('.field')).toHaveText('201 · status');
    await expect(rows.nth(0).locator('.declared')).toHaveText('enum PENDING, PAID');
    await expect(rows.nth(0).locator('.observed')).toHaveText('also SHIPPED in 12 calls');
    await expect(rows.nth(0).locator('.follow-up')).toHaveText('Alert · PR with the alert');
    await expect(rows.nth(1).locator('.declared')).toHaveText('required, string (email)');
    await expect(rows.nth(2).locator('.declared')).toHaveText('not declared');
    await expect(detail.locator('#declared-contract pre.code .line')).toHaveCount(3);
    await expect(detail.locator('#observed-traffic pre.code .line')).toHaveCount(3);
    const status = detail.locator('#observed-traffic li[data-field="status"]');
    await expect(status.locator('.trace')).toHaveText('4bf92f35…0e4736');
    await expect(status.locator('.trace')).toHaveAttribute('title', '4bf92f3577b34da6a3ce929d0e0e4736');
    await expect(status.locator('.traces .muted')).toHaveText('and 11 more');
    await expect(detail.locator('#observed-traffic li[data-field="customer.email"] .muted')).toHaveText('no trace');
    await detail.locator('nav.crumbs').getByRole('button', { name: 'Contract vs traffic' }).click();
    await expect(page.locator('#divergence-detail')).toHaveCount(0);
    await expect(list(page)).toHaveCount(4);
  });

  test('journals « the contract is outdated », previews the update of the contract and opens its pull request', async ({ page }) => {
    await page.goto('/#divergences');
    await page.getByRole('button', { name: 'Review POST /payments of Payments API 1.0.0' }).first().click();
    await expect(page.locator('#who-is-right h3')).toHaveText('Who is right?');
    await expect(page.locator('#follow-up-divergence option')).toHaveText(['201 · status', 'request · customer.email', '201 · header x-request-id']);
    const decision = call(page, 'POST', '/api/traffic/divergences/decisions');
    const update = call(page, 'GET', '/api/traffic/divergences/contract-update');
    await page.getByRole('button', { name: 'Create PR on git' }).click();
    const sent = await decision;
    expect(sent.postDataJSON()).toEqual({ ...statusReference, choice: 'contract-outdated' });
    const asked = new URL((await update).url());
    expect([asked.searchParams.get('api'), asked.searchParams.get('version')]).toEqual(['Payments API', '1.0.0']);
    const correction = page.locator('#correction');
    await expect(correction).toBeVisible();
    await expect(page.locator('#divergences > header h2')).toHaveText('Contract vs traffic');
    await expect(page.locator('#divergence-detail')).toHaveCount(0);
    await expect(correction.locator('.crumbs .link')).toHaveText('Contract vs traffic');
    await expect(page.locator('#correction-diff .added')).toHaveText('+             - SHIPPED');
    await expect(correction.locator('.chip code').filter({ hasText: 'foundry/update-payments-api-1-0-0' })).toBeVisible();
    const opening = call(page, 'POST', '/api/traffic/divergences/contract-update/pull-request');
    await correction.getByRole('button', { name: /^Open PR on/ }).click();
    const opened = new URL((await opening).url());
    expect([opened.searchParams.get('api'), opened.searchParams.get('version'), opened.searchParams.get('digest')]).toEqual(['Payments API', '1.0.0', 'a1b2c3d4']);
    await expect(correction.locator('.opened a')).toHaveAttribute('href', 'https://github.com/acme-payments/payments-api/pull/23');
    await correction.locator('.zone-header').getByRole('button', { name: 'Back' }).click();
    await expect(page.locator('#correction')).toHaveCount(0);
    await expect(page.locator('#divergence-detail h2 .operation')).toHaveText('POST /payments');
    await expect(page.locator('#who-is-right .decided')).toHaveText('Contract outdated · karim · 2026-04-02 10:02');
  });

  test('journals « the implementation looks wrong » for the divergence chosen and proposes the Microcks test, previewing nothing', async ({ page }) => {
    await page.goto('/#divergences');
    await page.getByRole('button', { name: 'Review POST /payments of Payments API 1.0.0' }).first().click();
    await page.locator('#follow-up-divergence').selectOption({ index: 2 });
    await page.getByLabel('The implementation looks wrong').check();
    const decision = call(page, 'POST', '/api/traffic/divergences/decisions');
    const proposal = call(page, 'GET', '/api/traffic/divergences/test-proposal');
    await page.getByRole('button', { name: 'Propose the Microcks test' }).click();
    expect((await decision).postDataJSON()).toEqual({
      apiName: 'Payments API', apiVersion: '1.0.0', operation: 'POST /payments', part: '201', location: 'header', field: 'x-request-id', rule: 'header-not-declared',
      choice: 'implementation-suspect'
    });
    const asked = new URL((await proposal).url());
    expect([asked.searchParams.get('api'), asked.searchParams.get('version'), asked.searchParams.get('operation')]).toEqual(['Payments API', '1.0.0', 'POST /payments']);
    const test = page.locator('#microcks-test');
    await expect(test.locator('h4')).toHaveText('Microcks test of POST /payments');
    await expect(test.locator('.chip')).toHaveText('Microcks service Payments API:1.0.0');
    await expect(test.getByRole('link')).toHaveAttribute('href', 'https://microcks.acme.test/#/tests/new?service=payments-api-1-0-0');
    await expect(test.getByRole('link')).toHaveAttribute('target', '_blank');
    await expect(test.locator('.hint')).toContainText('Foundry runs nothing');
    await expect(page.locator('#correction')).toHaveCount(0);
    // Another divergence: the proposal was made for the first.
    await page.locator('#follow-up-divergence').selectOption({ index: 0 });
    await expect(page.locator('#microcks-test')).toHaveCount(0);
  });

  test('ignores the rule of a divergence for this API: one decision, nothing previewed or proposed', async ({ page }) => {
    await page.goto('/#divergences');
    await page.getByRole('button', { name: 'Review POST /payments of Payments API 1.0.0' }).first().click();
    const decision = call(page, 'POST', '/api/traffic/divergences/decisions');
    await page.getByRole('button', { name: 'Ignore this rule' }).click();
    expect((await decision).postDataJSON()).toEqual({ ...statusReference, choice: 'rule-ignored' });
    await expect(page.locator('#who-is-right .decided')).toBeVisible();
    await expect(page.locator('#correction')).toHaveCount(0);
    await expect(page.locator('#microcks-test')).toHaveCount(0);
    await expect(page.getByRole('button', { name: 'Ignore this rule' })).toBeEnabled();
  });

  test('shows the coverage of each contract by its traffic and the addition proposed for an operation nobody documented', async ({ page }) => {
    await page.goto('/#divergences');
    const coverage = page.locator('#contract-coverage');
    await expect(coverage.locator('.intro')).toContainText('(7 days)');
    const rows = coverage.locator('tbody tr[data-kind]');
    await expect(rows).toHaveCount(4);
    await expect(rows.nth(0)).toHaveAttribute('data-kind', 'undocumented');
    await expect(rows.nth(0).locator('.operation')).toHaveText('GET /payments/{paymentId}/history');
    await expect(rows.nth(0).locator('.status')).toHaveText('Pattern to confirm in Sources');
    await expect(rows.nth(3).locator('.status')).toHaveText('No traffic');
    const propose = coverage.getByRole('button', { name: 'Propose the addition of GET /payments/{paymentId}/history' });
    await expect(propose).toHaveAttribute('aria-expanded', 'false');
    await propose.click();
    await expect(propose).toHaveAttribute('aria-expanded', 'true');
    await expect(coverage.locator('#addition-snippet')).toBeFocused();
    await expect(coverage.locator('#addition-snippet')).toContainText('"/payments/{paymentId}/history":');
    await expect(coverage.locator('#addition-snippet')).toContainText('"200":');
    await expect(coverage.locator('tr.addition .hint')).toContainText('Acme Payments API 1.0.0');
    await propose.click();
    await expect(coverage.locator('#addition-snippet')).toHaveCount(0);
  });

  test('compares each secondary source with its primary and shows the unmatched traffic with the mapping it would need', async ({ page }) => {
    await page.goto('/#divergences');
    await expect(page.locator('#secondary-sources thead th')).toHaveText(['API', 'Secondary', 'Differs from primary on']);
    const secondary = page.locator('#secondary-sources tbody tr[data-api="Acme Payments API 1.0.0"]');
    await expect(secondary.locator('.source')).toHaveText('git · openapi/payments.yaml');
    await expect(secondary.locator('.against')).toHaveText('against Microcks · Acme Payments API-1.0.0.yaml');
    await expect(secondary.locator('.comparison.differs')).toHaveText('2 operations');
    await expect(page.locator('#secondary-sources tbody tr')).toHaveCount(1);
    const flow = page.locator('#unmatched-traffic tr.flow[data-service="acme-ledger-svc"]');
    await expect(flow.locator('.host')).toHaveText('ledger.acme.test');
    await expect(flow.locator('.number')).toHaveText('57');
    const add = flow.getByRole('button', { name: 'Add a mapping for acme-ledger-svc' });
    await add.click();
    await expect(add).toHaveAttribute('aria-expanded', 'true');
    await expect(page.locator('#mapping-api option')).toHaveText(['Acme Payments API 1.0.0']);
    await expect(page.locator('#mapping-snippet')).toBeFocused();
    await expect(page.locator('#mapping-snippet')).toHaveText('traffic:\n  - service: "acme-ledger-svc"\n    api: "Acme Payments API"\n    version: "1.0.0"');
    await add.click();
    await expect(page.locator('#mapping-snippet')).toHaveCount(0);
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
      await page.goto('/#divergences');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await expect(list(page)).toHaveCount(4);
      await expect(page.locator('#contract-coverage tbody tr[data-kind]')).toHaveCount(4);
      await expect(page.locator('#unmatched-traffic tr.flow')).toHaveCount(1);
      await page.screenshot({ path: `e2e-captures/traffic-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
