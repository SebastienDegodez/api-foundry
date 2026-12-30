import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The traffic in « Quality », against the Microcks mock of e2e/foundry-api.yaml. Every endpoint has one example, served
// whatever the request: four divergences (three of POST /payments, one of GET /payments/{paymentId}), the follow-up of the
// first, the coverage and the bindings the Sources screen reads too, and one decision, one test proposal and one contract
// update whichever divergence is asked about. The requests are checked in the browser (page.waitForRequest): their
// addresses and bodies are the ones the HTTP API contract names.

const call = (page: Page, method: string, suffix: string) =>
  page.waitForRequest(request => request.method() === method && request.url().includes(suffix));
const contract = (page: Page) => page.getByRole('region', { name: 'Payments API 1.0.0' });
const traffic = (page: Page) => contract(page).getByRole('region', { name: 'Traffic 4' });
const review = (page: Page) => page.getByRole('region', { name: 'Payments API 1.0.0 POST /payments' });
const crumb = (page: Page) => page.getByRole('navigation', { name: 'Breadcrumb' }).getByRole('button', { name: 'Quality' });
// A piece of code has no role to ask for: what holds the focus is read instead.
const focused = (page: Page) => page.getByRole('tabpanel').locator(':focus');
const shipped = /^status returns SHIPPED, not in the enum/;
const header = /^header x-request-id/;

const examine = async (page: Page, finding: RegExp = shipped) => {
  await page.goto('/#audit');
  await traffic(page).getByRole('button', { name: finding }).click();
  await traffic(page).getByRole('button', { name: /^Examine/ }).click();
};
const coverage = async (page: Page) => {
  await page.goto('/#audit');
  await page.getByRole('tab', { name: 'Traffic coverage' }).click();
  return page.getByRole('tabpanel', { name: 'Traffic coverage' });
};

const statusReference = {
  apiName: 'Payments API', apiVersion: '1.0.0', operation: 'POST /payments', part: '201', location: 'body', field: 'status', rule: 'value-outside-enum'
};

test.describe('standalone Quality, the traffic', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('AC-01 counts the divergences with the findings of the audit, under the type « Traffic »', async ({ page }) => {
    await page.goto('/#audit');
    const types = page.getByRole('group', { name: 'Type of finding' });
    await expect(types.getByRole('button')).toHaveText(['All 11', 'Security 1', 'Design 3', 'Agents 3', 'Traffic 4']);
    await types.getByRole('button', { name: 'Traffic 4' }).click();
    await expect(contract(page).getByRole('heading', { level: 4 })).toHaveText(['Traffic 4']);
    const findings = traffic(page).getByRole('button');
    await expect(findings).toHaveCount(4);
    await expect(findings.nth(0)).toHaveAccessibleName('status returns SHIPPED, not in the enum POST /payments Error');
    await expect(findings.nth(1)).toHaveAccessibleName('customer.email absent in 37 of 40 calls POST /payments Error');
    await expect(findings.nth(3)).toHaveAccessibleName('status 404 answered in 3 of 16 calls, not declared GET /payments/{paymentId} Info');
    await findings.nth(0).click();
    for (const said of ['201 · status: also SHIPPED in 12 calls. ✕ Breaking for clients', 'Follow-up: Alert · PR with the alert', 'Rule value-outside-enum of diff.classifier v1']) {
      await expect(traffic(page).getByText(said)).toBeVisible();
    }
    await expect(page.getByText('Not reached: git. Its contracts are not compared.')).toBeVisible();
  });

  test('AC-02 compares the contract and the traffic of an operation, then gives the focus back to the finding', async ({ page }) => {
    await examine(page);
    await expect(review(page).getByRole('heading', { level: 2 })).toBeFocused();
    await expect(review(page).getByText('40 calls observed')).toBeVisible();
    const rows = review(page).getByRole('table').getByRole('row');
    await expect(rows).toHaveCount(4);
    await expect(rows.nth(1)).toContainText('201 · status');
    await expect(rows.nth(1)).toContainText('enum PENDING, PAID');
    await expect(rows.nth(1)).toContainText('also SHIPPED in 12 calls');
    await expect(rows.nth(2)).toContainText('required, string (email)');
    await expect(rows.nth(3)).toContainText('not declared');
    await expect(review(page).getByTitle('4bf92f3577b34da6a3ce929d0e0e4736')).toHaveText('4bf92f35…0e4736');
    await expect(review(page).getByText('and 11 more')).toBeVisible();
    await crumb(page).click();
    await expect(traffic(page).getByRole('button', { name: shipped })).toBeFocused();
  });

  test('AC-02 journals « the contract is outdated », previews the update of the contract and opens its pull request', async ({ page }) => {
    await examine(page);
    const divergence = review(page).getByRole('combobox');
    await expect(divergence.getByRole('option')).toHaveText(['201 · status', 'request · customer.email', '201 · header x-request-id']);
    const decision = call(page, 'POST', '/api/traffic/divergences/decisions');
    const update = call(page, 'GET', '/api/traffic/divergences/contract-update');
    await review(page).getByRole('button', { name: 'Create PR on git' }).click();
    expect((await decision).postDataJSON()).toEqual({ ...statusReference, choice: 'contract-outdated' });
    const asked = new URL((await update).url());
    expect([asked.searchParams.get('api'), asked.searchParams.get('version')]).toEqual(['Payments API', '1.0.0']);
    const correction = page.getByRole('region', { name: 'Review the changes before the pull request' });
    await expect(correction.getByText('+             - SHIPPED')).toBeVisible();
    await expect(correction.getByText('foundry/update-payments-api-1-0-0').first()).toBeVisible();
    const opening = call(page, 'POST', '/api/traffic/divergences/contract-update/pull-request');
    await correction.getByRole('button', { name: /^Open PR on/ }).click();
    const opened = new URL((await opening).url());
    expect([opened.searchParams.get('api'), opened.searchParams.get('version'), opened.searchParams.get('digest')]).toEqual(['Payments API', '1.0.0', 'a1b2c3d4']);
    await expect(correction.getByRole('link', { name: 'https://github.com/acme-payments/payments-api/pull/23' })).toBeVisible();
    await crumb(page).click();
    await expect(review(page).getByRole('heading', { level: 2 })).toBeFocused();
    await expect(review(page).getByText('Contract outdated · karim · 2026-04-02 10:02')).toBeVisible();
  });

  test('AC-02 asks about the divergence examined, and proposes the Microcks test when the implementation looks wrong', async ({ page }) => {
    await examine(page, header);
    await expect(review(page).getByRole('combobox')).toHaveValue('2');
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
    const proposed = page.getByRole('heading', { name: 'Microcks test of POST /payments' });
    await expect(proposed).toBeVisible();
    await expect(page.getByText('Foundry runs nothing')).toBeVisible();
    // Another divergence: the proposal was made for the first.
    await review(page).getByRole('combobox').selectOption({ index: 0 });
    await expect(proposed).toHaveCount(0);
  });

  test('AC-02 ignores the rule of a divergence for this API: one decision, nothing previewed or proposed', async ({ page }) => {
    await examine(page);
    const decision = call(page, 'POST', '/api/traffic/divergences/decisions');
    const ignore = page.getByRole('button', { name: 'Ignore this rule' });
    await ignore.click();
    expect((await decision).postDataJSON()).toEqual({ ...statusReference, choice: 'rule-ignored' });
    await expect(ignore).toBeEnabled();
    await expect(review(page)).toBeVisible();
    await expect(page.getByRole('heading', { name: /^Microcks test/ })).toHaveCount(0);
  });

  test('AC-03 reads the coverage of each contract in its tab, reached with the arrows, and the addition proposed for an operation nobody documented', async ({ page }) => {
    await page.goto('/#audit');
    await page.getByRole('tab', { name: 'Findings' }).focus();
    await page.keyboard.press('ArrowRight');
    await expect(page.getByRole('tab', { name: 'Traffic coverage' })).toBeFocused();
    await expect(page.getByRole('tab', { name: 'Traffic coverage' })).toHaveAttribute('aria-selected', 'true');
    const zone = page.getByRole('tabpanel', { name: 'Traffic coverage' }).getByRole('region', { name: 'Contract coverage' });
    await expect(zone).toContainText('(7 days)');
    const rows = zone.getByRole('row');
    await expect(rows).toHaveCount(5);
    await expect(rows.nth(1)).toContainText('GET /payments/{paymentId}/history');
    await expect(rows.nth(1)).toContainText('Pattern to confirm in Sources');
    await expect(rows.nth(4)).toContainText('No traffic');
    const propose = zone.getByRole('button', { name: 'Propose the addition of GET /payments/{paymentId}/history' });
    await propose.click();
    await expect(propose).toHaveAttribute('aria-expanded', 'true');
    await expect(focused(page)).toContainText('"/payments/{paymentId}/history":');
    await propose.click();
    await expect(zone.getByText('"/payments/{paymentId}/history":')).toHaveCount(0);
  });

  test('AC-03 compares each secondary source with its primary and shows the unmatched traffic with the mapping it would need', async ({ page }) => {
    const panel = await coverage(page);
    const secondary = panel.getByRole('region', { name: 'Secondary sources' });
    await expect(secondary.getByRole('columnheader')).toHaveText(['API', 'Secondary', 'Differs from primary on']);
    const row = secondary.getByRole('row').nth(1);
    await expect(row).toContainText('git · openapi/payments.yaml');
    await expect(row).toContainText('against Microcks · Acme Payments API-1.0.0.yaml');
    await expect(row).toContainText('2 operations');
    const unmatched = panel.getByRole('region', { name: 'Unmatched traffic' });
    await expect(unmatched.getByRole('row', { name: /acme-ledger-svc/ })).toContainText('ledger.acme.test');
    const add = unmatched.getByRole('button', { name: 'Add a mapping for acme-ledger-svc' });
    await add.click();
    await expect(add).toHaveAttribute('aria-expanded', 'true');
    await expect(unmatched.getByRole('option')).toHaveText(['Acme Payments API 1.0.0']);
    const snippet = unmatched.getByText('- service: "acme-ledger-svc"');
    await expect(focused(page)).toContainText('- service: "acme-ledger-svc"');
    await expect(snippet).toHaveText('traffic:\n  - service: "acme-ledger-svc"\n    api: "Acme Payments API"\n    version: "1.0.0"');
    await add.click();
    await expect(snippet).toHaveCount(0);
  });

  test('AC-04 leads to « Quality » from the old link, and from the old names in the search', async ({ page }) => {
    await page.goto('/#divergences');
    await expect(page.getByRole('heading', { level: 2, name: 'Quality' })).toBeVisible();
    for (const typed of ['audit', 'contract vs traffic']) {
      await page.getByRole('combobox', { name: 'Search' }).fill(typed);
      await expect(page.getByRole('listbox').getByRole('option').first()).toHaveText(/^Quality/);
    }
  });

  test('AC-05 shows the audit when the traffic does not answer, and says so', async ({ page }) => {
    await page.route('**/api/traffic/divergences', route => route.fulfill({ status: 503, json: { title: 'Unavailable', status: 503 } }));
    await page.goto('/#audit');
    await expect(contract(page).getByRole('region', { name: 'Security 1' })).toBeVisible();
    await expect(page.getByText('The traffic did not answer: its findings may be missing or out of date.')).toBeVisible();
    await expect(page.getByRole('group', { name: 'Type of finding' }).getByRole('button')).toHaveText(['All 7', 'Security 1', 'Design 3', 'Agents 3']);
  });

  for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
    for (const [device, width] of [['desktop', 1440], ['phone', 390]] as const) {
      test(`the tab of the traffic passes the RGAA check in ${theme}, on a ${device}`, async ({ page }) => {
        await page.emulateMedia({ colorScheme: theme });
        await page.setViewportSize({ width, height: 900 });
        const panel = await coverage(page);
        await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
        await expect(panel.getByRole('region', { name: 'Unmatched traffic' }).getByRole('row', { name: /acme-ledger-svc/ })).toBeVisible();
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
        await page.screenshot({ path: `e2e-captures/traffic-${device}-${theme}.png`, fullPage: true });
      });

      test(`the examination of a divergence passes the RGAA check in ${theme}, on a ${device}`, async ({ page }) => {
        await page.emulateMedia({ colorScheme: theme });
        await page.setViewportSize({ width, height: 900 });
        await page.goto('/#audit');
        await page.getByRole('region', { name: 'Contracts', exact: true }).getByRole('button').first().click();
        await traffic(page).getByRole('button', { name: shipped }).click();
        await page.screenshot({ path: `e2e-captures/traffic-finding-${device}-${theme}.png`, fullPage: true });
        await traffic(page).getByRole('button', { name: /^Examine/ }).click();
        await expect(review(page).getByRole('heading', { level: 2 })).toBeFocused();
        await page.screenshot({ path: `e2e-captures/traffic-examination-${device}-${theme}.png`, fullPage: true });
      });
    }
  }
});
