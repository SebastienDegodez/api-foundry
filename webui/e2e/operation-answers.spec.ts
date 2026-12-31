import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The responses of an operation on its page, against the Microcks mock of e2e/foundry-api.yaml. The scenarios are
// tests/Foundry.UnitTest/OperationAnswers/operation-answers.feature; this journey checks that what the mock answers reaches the
// page: the first successful response open on its fields, another one takes its place in one click, a response without content that says so.
// English labels only.

const responses = (page: Page) => page.getByRole('region', { name: 'Responses' });

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the responses of an operation', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });

  test('S1_S3_Karim lit les champs de la réponse 201, ouvre la 422, et lit que la 204 n\'a pas de contenu', async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
    await page.goto('/#catalogue');
    await page.locator('#catalogue .api-card', { has: page.getByRole('heading', { name: 'acme-payments', exact: true }) }).getByRole('heading').getByRole('button').click();
    await page.getByRole('navigation', { name: /acme-payments/ }).getByRole('button', { name: 'POST /refunds' }).click();

    const created = responses(page).getByRole('table', { name: 'Fields of the response 201' });
    await expect(created.getByRole('row', { name: /^status/ }).getByRole('cell')).toHaveText(['string', 'required · one of pending, succeeded, failed']);
    await expect(responses(page).getByText('No content')).toBeVisible();

    await capture(page, 'operation-answers');

    const refused = responses(page).getByRole('table', { name: 'Fields of the response 422' });
    await expect(refused).toBeHidden();
    await responses(page).getByText('Le remboursement est refusé.').click();
    await expect(refused.getByRole('rowheader')).toHaveText(['code', 'message']);
    await expect(created).toBeHidden();
  });
});
