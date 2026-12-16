import { expect, test, type Browser, type Page } from '@playwright/test';

// The trial of an operation on the mock of its API from its page (EP-001-S08, FR-104, FR-105), against the Microcks mock
// of e2e/foundry-api.yaml: AC-01 to AC-04 in a real browser. The scenarios are
// tests/Foundry.UnitTest/Catalogue/operation-trial.feature; Foundry chooses the examples that pre-fill the trial and relays
// it to the mock (proven against a real Microcks by tests/Foundry.IntegrationTest/Containers/OperationTrialApiTest.cs), so
// this journey checks that its answers reach the panel: the mock answers the page of refunds.create with its two reviewed
// examples to try and the one of the team's rule apart, the trial of remboursement-total with 201, of
// montant-superieur-au-paiement with 422, and the trial of capture-totale, on the page of payments.capture, with 502. The
// mock serves English labels only: « mock injoignable » in French is checked by src/operations/ui/useTryOnMockViewModel.
//
//   @AC-04 S1_Karim ne voit proposer pour l'essai de refunds.create que l'exemple relu, jamais celui marqué « non relu »
//   @AC-02 S2_Karim ne se voit proposer que le mock d'acme-payments pour cible de l'essai de refunds.create
//   @AC-01 S3_Karim essaie refunds.create pré-rempli par un exemple relu et voit la réponse que le mock renvoie
//   @AC-03 S4_Karim voit « mock injoignable » et aucune réponse inventée quand le mock d'acme-payments ne répond pas

const MOCK = 'https://microcks.acme.internal/rest/acme-payments/2.3.0';

const catalogue = (page: Page) => page.locator('#catalogue');
const row = (page: Page, name: string) => catalogue(page).locator('.api-card', { has: page.locator('h3', { hasText: new RegExp(`^${name}$`) }) });
const operations = (page: Page) => page.locator('#operations');
const trial = (page: Page) => operations(page).locator('section.trial');

// The page of an operation of acme-payments, from the catalogue, the trial opened from the card of its mock.
async function openTrial(page: Page, operation: string) {
  await page.goto('/#catalogue');
  await row(page, 'acme-payments').locator('button.operations').click();
  await operations(page).locator('.sidebar').getByRole('button', { name: operation }).click();
  await expect(operations(page).locator('header.title h3')).toHaveText(operation);
  await operations(page).locator('aside .card.mock').getByRole('button', { name: 'Try' }).click();
  await expect(trial(page)).toBeVisible();
}

test.describe('the trial of an operation on the mock of its API', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S2_Karim essaie refunds.create sur le seul mock d\'acme-payments, pré-rempli par les seuls exemples relus', async ({ page }) => {
    await openTrial(page, 'POST /refunds');

    await expect(operations(page).locator('aside .card.mock').getByRole('button', { name: 'Close the trial' })).toHaveAttribute('aria-expanded', 'true');
    await expect(operations(page).locator('section.examples + section.trial')).toHaveCount(1);
    await expect(trial(page).locator('h4')).toHaveText('Try on the mock');
    await expect(trial(page).locator('.target code')).toHaveText(MOCK);
    await expect(trial(page).locator('input, textarea, select, [contenteditable]')).toHaveCount(0);
    await expect(trial(page).locator('.choices button code')).toHaveText(['remboursement-total', 'montant-superieur-au-paiement']);
    await expect(trial(page).locator('.choices')).not.toContainText('remboursement-partiel');
    await expect(trial(page).locator('.choices button').first()).toHaveAttribute('aria-pressed', 'true');
    await expect(trial(page).locator('pre.request')).toHaveText(
      'POST /refunds\nContent-Type: application/json\n\n{"paymentId":"pay_31Fz9c","amount":4990,"currency":"EUR"}');

    await operations(page).locator('aside .card.mock').getByRole('button', { name: 'Close the trial' }).click();
    await expect(trial(page)).toHaveCount(0);
  });

  test('S3_Karim essaie refunds.create pré-rempli par un exemple relu et voit la réponse que le mock renvoie, quel que soit son statut', async ({ page }) => {
    await openTrial(page, 'POST /refunds');

    await trial(page).getByRole('button', { name: 'Try', exact: true }).click();

    const answer = trial(page).locator('.answer');
    await expect(answer.locator('h5')).toHaveText('Answer of the mock');
    await expect(answer.locator('.status')).toHaveText('Status 201');
    await expect(answer.locator('.media')).toHaveText('application/json');
    await expect(answer.locator('pre.body')).toHaveText('{"id":"rf_1042","status":"pending"}');

    await trial(page).locator('.choices').getByRole('button', { name: /montant-superieur-au-paiement/ }).click();
    await expect(answer).toHaveCount(0);
    await expect(trial(page).locator('pre.request')).toContainText('"amount":999999');
    await trial(page).getByRole('button', { name: 'Try', exact: true }).click();

    await expect(answer.locator('.status')).toHaveText('Status 422');
    await expect(answer.locator('.status')).toHaveClass('status failed');
    await expect(answer.locator('pre.body')).toHaveText('{"error":"amount_above_payment"}');
    await expect(trial(page).locator('.unreachable')).toHaveCount(0);
  });

  test('S4_Karim voit « mock injoignable » et aucune réponse inventée quand le mock d\'acme-payments ne répond pas', async ({ page }) => {
    await openTrial(page, 'POST /payments/{paymentId}/capture');
    await expect(trial(page).locator('pre.request')).toHaveText(
      'POST /payments/pay_31Fz9c/capture?mode=full\nContent-Type: application/json\nX-Trace: trace-42\n\n{"fee":120}');

    await trial(page).getByRole('button', { name: 'Try', exact: true }).click();

    await expect(trial(page).locator('.unreachable')).toHaveText('mock unreachable');
    await expect(trial(page).locator('.answer')).toHaveCount(0);
    await expect(operations(page).locator('section.fields')).toBeVisible();
  });

  test('captures the trial in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      await captured(browser, theme, picker);
    }
  });
});

// The panel once refunds.create was tried, in the theme of the browser.
async function captured(browser: Browser, theme: 'light' | 'dark', picker: string) {
  const context = await browser.newContext({
    viewport: { width: 1440, height: 1000 },
    deviceScaleFactor: 2,
    timezoneId: 'UTC',
    locale: 'en-US',
    colorScheme: theme
  });
  const page = await context.newPage();
  await openTrial(page, 'POST /refunds');
  await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
  await trial(page).getByRole('button', { name: 'Try', exact: true }).click();
  await expect(trial(page).locator('.answer .status')).toHaveText('Status 201');
  await page.screenshot({ path: `e2e-captures/operation-trial-${theme}.png`, fullPage: true });
  await context.close();
}
