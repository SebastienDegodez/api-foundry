import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The changes of contracts agents propose to the team, on the Overview (FR-204, #550 AC-01). The rules are in contract-evolutions.feature.
const zoneOf = (page: Page) => page.getByRole('region', { name: 'Changes agents propose', exact: true });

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
      await context.close();
    }
  });
});
