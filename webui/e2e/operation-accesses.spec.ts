import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The authentication an operation asks for, on its page, against the Microcks mock of e2e/foundry-api.yaml. The scenarios are
// tests/Foundry.UnitTest/OperationAccesses/operation-accesses.feature; this journey checks that what the mock answers reaches the
// page as a choice, and that the card of the mock says it checks none. English labels only.

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the authentication of an operation', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });

  test('S1_S3_Karim lit les deux accès reliés par « or », et que le mock n\'en vérifie aucun', async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
    await page.goto('/#catalogue');
    await page.locator('#catalogue .api-card', { has: page.getByRole('heading', { name: 'acme-payments', exact: true }) }).getByRole('heading').getByRole('button').click();
    await page.getByRole('navigation', { name: /acme-payments/ }).getByRole('button', { name: 'POST /refunds' }).click();

    await expect(page.getByRole('term').filter({ hasText: 'Authentication' })).toBeVisible();
    await expect(page.getByRole('definition').filter({ hasText: 'Key in the X-Api-Key header or Bearer token (Authorization header)' })).toBeVisible();
    await expect(page.getByText('The mock does not check the value of the authentication.')).toBeVisible();

    await capture(page, 'operation-accesses');
  });
});
