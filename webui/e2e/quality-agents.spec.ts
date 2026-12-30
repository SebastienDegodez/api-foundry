import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// What the contracts lack for an agent, in « Quality », against the Microcks mock of e2e/foundry-api.yaml: two criteria of
// Payments API 1.0.0, audited, and one of acme-payments 2.3.0, never audited.

const contract = (page: Page, name = 'Payments API 1.0.0') => page.getByRole('region', { name });
const agents = (page: Page) => contract(page).getByRole('region', { name: 'Agents 2' });
const rows = (page: Page) => page.getByRole('region', { name: 'Contracts', exact: true }).getByRole('button');
const types = (page: Page) => page.getByRole('group', { name: 'Type of finding' }).getByRole('button');
const fields = /^Describe 7 fields or parameters/;

test.describe('standalone Quality, for the agents', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('AC-01 lists a criterion not met under the type « Agents », opened from the keyboard on why it matters and where', async ({ page }) => {
    await page.goto('/#audit');
    await expect(types(page)).toHaveText(['All 11', 'Security 1', 'Design 3', 'Agents 3', 'Traffic 4']);
    await page.getByRole('button', { name: 'Agents 3' }).click();
    await expect(contract(page).getByRole('heading', { level: 4 })).toHaveText(['Agents 2']);
    await expect(rows(page)).toHaveCount(2);
    const finding = agents(page).getByRole('button', { name: fields });
    await finding.focus();
    await page.keyboard.press('Enter');
    await expect(finding).toHaveAttribute('aria-expanded', 'true');
    await expect(agents(page).getByRole('listitem').filter({ hasText: /^Payment › status$/ })).toBeVisible();
    await expect(agents(page)).toContainText('and 4 more');
    await expect(agents(page)).toContainText('Criterion: Fields and parameters described');
  });

  test('AC-02 gives no points there, and opens them on the page of the API', async ({ page }) => {
    await page.goto('/#audit');
    await rows(page).filter({ hasText: 'acme-payments 2.3.0' }).click();
    const never = contract(page, 'acme-payments 2.3.0');
    await expect(never).toContainText('Not audited');
    await expect(never).not.toContainText(/\d ?(%|points?)/i);
    await never.getByRole('button', { name: /^Move the contract to OpenAPI 3.1/ }).click();
    await never.getByRole('button', { name: 'See the points: Move the contract to OpenAPI 3.1 or later' }).click();
    await expect(page.getByRole('heading', { name: 'acme-payments' }).first()).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Quality', selected: true })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Contract points' })).toBeVisible();
  });

  test('shows the audit and the traffic when they cannot be read, and says so', async ({ page }) => {
    await page.route('**/api/agent-findings', route => route.fulfill({ status: 503, json: { title: 'Unavailable', status: 503 } }));
    await page.goto('/#audit');
    await expect(types(page)).toHaveText(['All 8', 'Security 1', 'Design 3', 'Traffic 4']);
    await expect(page.getByText('What the contracts lack for an agent could not be read')).toBeVisible();
  });

  for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
    for (const [device, width] of [['desktop', 1440], ['phone', 390]] as const) {
      test(`a finding for the agents passes the RGAA check in ${theme}, on a ${device}`, async ({ page }) => {
        await page.emulateMedia({ colorScheme: theme });
        await page.setViewportSize({ width, height: 900 });
        await page.goto('/#audit');
        await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
        await rows(page).first().click();
        await agents(page).getByRole('button', { name: fields }).click();
        await expect(agents(page).getByRole('button', { name: /^See the points/ })).toBeVisible();
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
        await page.screenshot({ path: `e2e-captures/agents-${device}-${theme}.png`, fullPage: true });
      });

      test(`the score a finding leads to passes the RGAA check in ${theme}, on a ${device}`, async ({ page }) => {
        await page.emulateMedia({ colorScheme: theme });
        await page.setViewportSize({ width, height: 900 });
        await page.goto('/#audit');
        await rows(page).filter({ hasText: 'acme-payments 2.3.0' }).click();
        const never = contract(page, 'acme-payments 2.3.0');
        await never.getByRole('button', { name: /^Move the contract to OpenAPI 3.1/ }).click();
        await never.getByRole('button', { name: /^See the points/ }).click();
        await expect(page.getByRole('heading', { name: 'Contract points' })).toBeVisible();
        await expect(page.getByRole('cell', { name: '2', exact: true }).first()).toBeVisible();
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
        await page.screenshot({ path: `e2e-captures/agents-score-${device}-${theme}.png`, fullPage: true });
      });
    }
  }
});
