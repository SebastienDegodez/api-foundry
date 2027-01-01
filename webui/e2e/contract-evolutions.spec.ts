import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The changes of contracts agents propose to the team, on the Overview (FR-204, #550 AC-01, #551 AC-01, AC-02, AC-04). The rules are in contract-evolutions.feature.
const zoneOf = (page: Page) => page.getByRole('region', { name: 'Changes agents propose', exact: true });

// Microcks serves one answer per resource: once the decision is taken, the page reads the list Foundry would then answer.
async function listedOnceDecided(page: Page, decision: Record<string, unknown>) {
  await page.route('**/api/contract-evolutions', async route => {
    const response = await route.fetch();
    const { evolutions } = (await response.json()) as { evolutions: object[] };
    await route.fulfill({ response, json: { evolutions: evolutions.map(evolution => ({ ...evolution, ...decision, decidedBy: 'Inès', decidedByTeamSpace: 'payments-team' })) } });
  });
}

test.describe('the changes of contracts agents propose, on the Overview', () => {
  test('says who asks for what and why, then shows the exact lines', async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
    await page.goto('/#overview');
    const row = zoneOf(page).getByRole('listitem');
    await expect(row).toHaveCount(1);
    await expect(row).toContainText('acme-payments 2.3.0');
    await expect(row).toContainText('Karim, of checkout-team, with claude-code · proposed on 2027-01-12 at 09:00');
    await expect(row).toContainText('checkout has to refund the double debits');
    const added = row.getByText('+           enum: [CUSTOMER_REQUEST, FRAUD, DUPLICATE]');
    await expect(added).toBeHidden();
    await row.getByText('Read the change').click();
    await expect(row.getByText('From line 11')).toBeVisible();
    await expect(added).toBeVisible();
    await expect(page.getByText('1 change of a contract proposed by an agent')).toBeVisible();
  });

  test('accepts a change: the page links the pull request opened, and nothing is left to decide', async ({ page }) => {
    await page.goto('/#overview');
    const zone = zoneOf(page);
    await expect(zone.getByRole('button', { name: 'Accept and open the pull request' })).toBeVisible();
    await listedOnceDecided(page, { state: 'pullRequestOpened', decidedAt: '2027-01-12T14:20:00Z', pullRequest: 'https://github.com/acme-payments/payments-api-contracts/pull/42' });
    await zone.getByRole('button', { name: 'Accept and open the pull request' }).click();
    const said = zone.getByRole('status');
    await expect(said).toContainText('Accepted by Inès, of payments-team, on 2027-01-12 at 14:20');
    await expect(said.getByRole('link', { name: 'Read the pull request' })).toHaveAttribute('href', 'https://github.com/acme-payments/payments-api-contracts/pull/42');
    await expect(zone.getByRole('button')).toHaveCount(0);
    await zone.getByText('1 change already decided').click();
    await expect(zone.getByRole('listitem')).toContainText('acme-payments 2.3.0');
    await expect(page.getByText('1 change of a contract proposed by an agent')).toHaveCount(0);
  });

  test('rejects a change with a reason, which the team alone reads', async ({ page }) => {
    await page.goto('/#overview');
    const zone = zoneOf(page);
    await zone.getByText('Reject', { exact: true }).click();
    await zone.getByRole('textbox', { name: 'Why, for your team only' }).fill('another API does it');
    await listedOnceDecided(page, { state: 'rejected', decidedAt: '2027-01-12T14:25:00Z', rejectionReason: 'another API does it' });
    const sent = page.waitForRequest(request => request.url().endsWith('/reject'));
    await zone.getByRole('button', { name: 'Reject this change' }).click();
    expect((await sent).postDataJSON()).toEqual({ reason: 'another API does it' });
    await expect(zone.getByRole('status')).toContainText('Rejected by Inès, of payments-team, on 2027-01-12 at 14:25');
    await zone.getByText('1 change already decided').click();
    await expect(zone.getByRole('listitem')).toContainText('Reason: another API does it');
  });

  test('tells the team whose agents asked for changes what became of each', async ({ page }) => {
    await page.goto('/#overview');
    const rows = page.getByRole('region', { name: 'Changes your agents asked for' }).getByRole('listitem');
    await expect(rows).toHaveCount(2);
    await expect(rows.nth(0)).toContainText('acme-shipping 1.4.0');
    await expect(rows.nth(0)).toContainText('In review');
    await expect(rows.nth(1)).toContainText('Accepted: the contract changes once the pull request is merged');
    await expect(rows.nth(1).getByRole('link', { name: 'Read the pull request' })).toHaveAttribute('href', 'https://github.com/acme-orders/orders-api-contracts/pull/12');
  });

  test('captures the zone in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({
        viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 2, timezoneId: 'UTC', locale: 'en-US', colorScheme: theme
      });
      const page = await context.newPage();
      await page.goto('/#overview');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await zoneOf(page).getByText('Read the change').click();
      await zoneOf(page).screenshot({ path: `e2e-captures/contract-evolutions-${theme}.png` });
      await zoneOf(page).getByText('Reject', { exact: true }).click();
      await zoneOf(page).screenshot({ path: `e2e-captures/contract-evolutions-reject-${theme}.png` });
      await page.getByRole('region', { name: 'Changes your agents asked for' }).screenshot({ path: `e2e-captures/contract-evolutions-sent-${theme}.png` });
      await context.close();
    }
  });
});
