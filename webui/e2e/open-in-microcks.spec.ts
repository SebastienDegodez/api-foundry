import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// « Open in Microcks » on the page of an operation, against the Microcks mock of e2e/foundry-api.yaml. The scenarios are
// tests/Foundry.UnitTest/MicrocksConsole/open-in-microcks.feature; this journey checks that the link follows the example
// chosen. English labels only.

const console = 'https://microcks.acme.internal/#/services/acme-payments:2.3.0?operation=POST%20%2Frefunds';

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('an operation opened in Microcks', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });

  test('S1_S2_Karim ouvre refunds.create dans Microcks sur l\'exemple qu\'il a choisi', async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
    await page.goto('/#catalogue');
    await page.locator('#catalogue .api-card', { has: page.getByRole('heading', { name: 'acme-payments', exact: true }) }).getByRole('heading').getByRole('button').click();
    await page.getByRole('navigation', { name: /acme-payments/ }).getByRole('button', { name: 'POST /refunds' }).click();

    const link = page.getByRole('link', { name: 'Open in Microcks' });
    await expect(link).toHaveAttribute('href', `${console}&exchange=remboursement-total`);
    await expect(link).toHaveAttribute('target', '_blank');

    await page.getByRole('tab', { name: 'devise-inconnue · 422' }).click();
    await expect(link).toHaveAttribute('href', `${console}&exchange=devise-inconnue`);

    await capture(page, 'open-in-microcks');
  });
});
