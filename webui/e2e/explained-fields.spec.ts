import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// What the contract says of each field, on the page of an operation, against the Microcks mock of e2e/foundry-api.yaml. The
// scenarios are tests/Foundry.UnitTest/ExplainedFields/explained-fields.feature; this journey
// checks that what the mock answers reaches the page, and that a long description opens; the
// partner reads it in partners.spec.ts. English labels only.

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('what the contract says of a field', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });

  test('Karim lit la description, la valeur par défaut et l\'exemple du contrat sous chaque champ, et ouvre une longue description', async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
    await page.goto('/#catalogue');
    await page.getByRole('article', { name: 'acme-payments', exact: true }).getByRole('heading').getByRole('button').click();
    await page.getByRole('navigation', { name: /acme-payments/ }).getByRole('button', { name: 'POST /refunds' }).click();

    const fields = page.getByRole('region', { name: 'Request fields' });
    await expect(fields.getByText('Montant à rembourser, jamais plus que le paiement.')).toBeVisible();
    await expect(fields.getByText('Example of the contract: 4990')).toBeVisible();
    await expect(fields.getByText('Default: EUR')).toBeVisible();
    await expect(fields.getByRole('rowheader', { name: /reason.*Deprecated/ })).toBeVisible();

    await capture(page, 'explained-fields');

    await expect(fields.getByRole('button')).toHaveCount(1);
    await fields.getByRole('button', { name: 'Read more' }).click();
    await expect(fields.getByRole('button', { name: 'Fold' })).toHaveAttribute('aria-expanded', 'true');
  });
});
