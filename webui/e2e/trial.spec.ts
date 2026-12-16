import { expect, test, type Page } from '@playwright/test';

// The trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105), AC-01 … AC-04 on the page of
// refunds.create, against the Microcks mock of e2e/foundry-api.yaml. The scenarios are
// tests/Foundry.UnitTest/Catalogue/operation-trial.feature; the relay to the real mock of acme-payments, and a mock that does
// not answer, are proven by the .NET host against Testcontainers Microcks (OperationTrialApiTest). Here the page reads the
// trial Foundry serves: POST …/try is dispatched on the example (remboursement-total → 201 rf_1042 « pending »,
// montant-superieur-au-paiement → 422), and the journey fulfils the 502 of a mock that does not answer itself, since one
// Microcks cannot be both up and down. English labels only: the French wording, « mock injoignable » included, is checked
// by MessagesApiTest and the tests of src/operations.

const TARGET = 'https://microcks.acme.internal/rest/acme-payments/2.3.0';
const TRY = '**/api/portal/apis/acme-payments/operations/refunds.create/examples/*/try';

const operations = (page: Page) => page.locator('#operations');
const panel = (page: Page) => operations(page).getByRole('region', { name: 'Try', exact: true });
const choices = (page: Page) => panel(page).getByRole('list', { name: 'Reviewed examples that pre-fill the trial' }).getByRole('button');

async function openTrial(page: Page) {
  await page.goto('/#catalogue');
  await page.locator('#catalogue .api-card', { has: page.locator('h3', { hasText: /^acme-payments$/ }) }).locator('button.operations').click();
  await operations(page).locator('.sidebar').getByRole('button', { name: 'POST /refunds' }).click();
  await expect(operations(page).locator('section.examples')).toBeVisible();
  await operations(page).locator('aside .card.mock').getByRole('button', { name: 'Try on the mock' }).click();
  await expect(panel(page)).toBeVisible();
}

test.describe('the trial of an operation on the mock of its API', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S2_S4_Karim ouvre le panneau « Essayer » : le mock pour seule cible, seuls les exemples relus proposés', async ({ page }) => {
    await openTrial(page);

    await expect(panel(page).locator('.target code')).toHaveText(TARGET);
    await expect(panel(page).locator('input, select, textarea, [contenteditable]')).toHaveCount(0);
    await expect(panel(page)).not.toContainText(/recette|production|staging/i);
    await expect(choices(page)).toHaveText(['remboursement-total · nominal', 'montant-superieur-au-paiement · error 422']);
    await expect(panel(page)).not.toContainText('remboursement-partiel');
    await expect(choices(page).first()).toHaveAttribute('aria-pressed', 'true');
    await expect(panel(page).locator('pre.request')).toHaveText('POST /refunds\nContent-Type: application/json\n\n{"paymentId":"pay_31Fz9c","amount":4990,"currency":"EUR"}');
  });

  test('S3_Karim essaie refunds.create pré-rempli par un exemple relu et lit la réponse du mock telle quelle', async ({ page }) => {
    await openTrial(page);
    const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/examples/remboursement-total/try'));

    await panel(page).getByRole('button', { name: 'Try', exact: true }).click();

    expect((await sent).postData()).toBeNull();
    const outcome = panel(page).getByRole('status');
    await expect(outcome.locator('.status')).toHaveText('Answer of the mock · 201 · application/json');
    await expect(outcome.locator('pre.answer')).toHaveText('{"id":"rf_1042","paymentId":"pay_31Fz9c","amount":4990,"status":"pending"}');
    await page.screenshot({ path: 'e2e-captures/operation-trial-light.png', fullPage: true });

    await choices(page).nth(1).click();
    await expect(outcome).toBeEmpty();
    await panel(page).getByRole('button', { name: 'Try', exact: true }).click();
    await expect(outcome.locator('.status')).toHaveText('Answer of the mock · 422 · application/json');
    await expect(outcome.locator('pre.answer')).toHaveText('{"code":"amount_exceeds_payment"}');
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/operation-trial-dark.png', fullPage: true });
  });

  test('S4_Karim voit « mock injoignable » et aucune réponse quand le mock d\'acme-payments ne répond pas', async ({ page }) => {
    await page.route(TRY, route => route.fulfill({ status: 502 }));
    await openTrial(page);

    await panel(page).getByRole('button', { name: 'Try', exact: true }).click();

    const outcome = panel(page).getByRole('status');
    await expect(outcome).toHaveText('mock unreachable');
    await expect(outcome.locator('pre')).toHaveCount(0);
    await page.screenshot({ path: 'e2e-captures/operation-trial-unreachable-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/operation-trial-unreachable-dark.png', fullPage: true });
  });
});
