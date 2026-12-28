import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The trial of an operation on its mock from its page (EP-001-S08, FR-104, FR-105, NFR-03), AC-01 to AC-04 on the page,
// against the mock of e2e/foundry-api.yaml: refunds.create of acme-payments, whose mock is at
// https://microcks.acme.internal/rest/acme-payments/2.3.0, lists five reviewed examples and offers three of them for the
// trial, those whose request Foundry kept; remboursement-partiel, of the team's rule, is never offered. The trial is
// dispatched on the name of the example: remboursement-nominal answers the refund rf_1042 (201), devise-inconnue the
// refusal unsupported_currency (422), remboursement-en-dollars a bare 502, the mock of the API not answering. The
// scenarios are tests/Foundry.UnitTest/Catalogue/operation-trial.feature; Foundry chooses the examples, keeps their
// requests and relays them to the mock, so this journey checks that its answer reaches the panel as it is, that the
// mock is the one target, shown as text. The values Karim writes (P1.5) are in own-values-trial.feature; here, the request that
// leaves is read, then answered by the example it now equals. The mock serves English labels only: the
// French wording « mock injoignable » is checked by tests/Foundry.IntegrationTest/Api/MessagesApiTest.cs and by the
// binding of S4.

const catalogue = (page: Page) => page.locator('#catalogue');
const row = (page: Page, name: string) => catalogue(page).locator('.api-card', { has: page.locator('h3', { hasText: new RegExp(`^${name}$`) }) });
const operations = (page: Page) => page.locator('#operations');
const trial = (page: Page) => operations(page).locator('section.trial');

// Karim opens the page of refunds.create, then the panel « Try » from the card of the mock.
async function openTrialOfRefunds(page: Page) {
  await page.goto('/#catalogue');
  await row(page, 'acme-payments').getByRole('heading').getByRole('button').click();
  await operations(page).locator('.sidebar').getByRole('button', { name: 'POST /refunds' }).click();
  const open = operations(page).locator('.mock').getByRole('button', { name: 'Try', exact: true });
  await expect(open).toHaveAttribute('aria-expanded', 'false');
  await open.click();
  await expect(open).toHaveAttribute('aria-expanded', 'true');
  await expect(trial(page).locator('h4')).toHaveText('Try on the mock');
}

test.describe('the trial of an operation on its mock', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S2_Karim ne voit proposer que les exemples relus de refunds.create et le mock d\'acme-payments pour seule cible, sans autre cible à saisir', async ({ page }) => {
    await openTrialOfRefunds(page);

    await expect(trial(page).locator('.target code')).toHaveText('https://microcks.acme.internal/rest/acme-payments/2.3.0');
    await expect(trial(page).locator('.target .note')).toHaveText('the mock of the API, the only target');
    await expect(trial(page).locator('.choices code')).toHaveText(['remboursement-nominal', 'devise-inconnue', 'remboursement-en-dollars']);
    await operations(page).locator('section.examples .example-tabs button.more').click();
    const reviewed = (await operations(page).locator('section.examples').getByRole('tab').allInnerTexts()).map(tab => tab.split(' · ')[0]);
    expect(reviewed).toEqual(expect.arrayContaining(['remboursement-nominal', 'devise-inconnue', 'remboursement-en-dollars']));
    await expect(trial(page)).not.toContainText('remboursement-partiel');
    await expect(trial(page).getByRole('textbox')).toHaveCount(3);
    await expect(trial(page).getByRole('group', { name: 'Body' }).getByRole('textbox')).toHaveCount(3);
    await expect(trial(page).locator('.choices button').first()).toHaveAttribute('aria-pressed', 'true');
    await expect(trial(page).locator('pre.request')).toHaveText('POST /refunds\nContent-Type: application/json\n\n{"paymentId":"pay_31Fz9c","amount":4990,"currency":"EUR"}');
  });

  test('S3_Karim essaie refunds.create pré-rempli par « remboursement-nominal » et voit le remboursement rf_1042 que le mock renvoie', async ({ page }) => {
    await openTrialOfRefunds(page);

    await trial(page).getByRole('button', { name: 'Try', exact: true }).click();

    const answer = trial(page).locator('section.answer');
    await expect(answer.locator('h5')).toHaveText('Answer of the mock');
    await expect(answer.locator('.status strong')).toHaveText('status 201');
    await expect(answer.locator('pre.body')).toHaveText('{"id":"rf_1042","status":"pending"}');
    await expect(trial(page).locator('.target code')).toHaveText('https://microcks.acme.internal/rest/acme-payments/2.3.0');
    await page.screenshot({ path: 'e2e-captures/operation-trial-light.png', fullPage: true });
  });

  test('S3_Karim essaie refunds.create pré-rempli par « devise-inconnue » et voit l\'erreur unsupported_currency que le mock renvoie', async ({ page }) => {
    await page.addInitScript(() => window.localStorage.setItem('foundry.theme', 'deep-ink'));
    await openTrialOfRefunds(page);

    await trial(page).locator('.choices').getByRole('button', { name: /devise-inconnue/ }).click();
    await expect(trial(page).locator('pre.request')).toContainText('"currency":"XYZ"');
    await trial(page).getByRole('button', { name: 'Try', exact: true }).click();

    const answer = trial(page).locator('section.answer');
    await expect(answer.locator('.status strong')).toHaveText('status 422');
    await expect(answer.locator('pre.body')).toHaveText('{"error":"unsupported_currency"}');
    await page.screenshot({ path: 'e2e-captures/operation-trial-dark.png', fullPage: true });
  });

  for (const { theme, name } of [{ theme: 'paper', name: 'light' }, { theme: 'deep-ink', name: 'dark' }]) {
    test(`Karim essaie refunds.create avec ses valeurs, lit ce que le contrat attend et revient à l'exemple (${name}, #1026 AC-01, AC-02, AC-03, AC-05)`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      const written: unknown[] = [];
      await page.route('**/examples/remboursement-nominal/try', route => {
        written.push(route.request().postDataJSON());
        return route.continue({ url: route.request().url().replace('remboursement-nominal', 'devise-inconnue') });
      });
      await openTrialOfRefunds(page);
      const panel = page.getByRole('region', { name: 'Try on the mock' });
      const back = panel.getByRole('button', { name: 'Back to the example' });
      await expect(back).toHaveCount(0);

      await panel.getByRole('textbox', { name: 'currency' }).fill('XYZ');
      await panel.getByRole('textbox', { name: 'amount' }).fill('abc');
      await expect(panel.getByRole('textbox', { name: 'amount' })).toHaveAccessibleDescription('amount: an integer is expected');
      await expect(panel.getByText('https://microcks.acme.internal/rest/acme-payments/2.3.0')).toBeVisible();
      await panel.getByRole('button', { name: 'Try', exact: true }).click();

      const answer = panel.getByRole('region', { name: 'Answer of the mock' });
      await expect(answer.getByText('status 422')).toBeVisible();
      await expect(answer.getByText('{"error":"unsupported_currency"}')).toBeVisible();
      expect(written).toEqual([{ body: '{"paymentId":"pay_31Fz9c","amount":"abc","currency":"XYZ"}' }]);
      await panel.scrollIntoViewIfNeeded();
      await page.screenshot({ path: `e2e-captures/own-values-trial-${name}.png`, fullPage: true });

      await back.click();
      await expect(panel.getByRole('textbox', { name: 'amount' })).toHaveValue('4990');
      await expect(panel.getByText('{"paymentId":"pay_31Fz9c","amount":4990,"currency":"EUR"}')).toBeVisible();
      await expect(answer).toHaveCount(0);
    });
  }

  test('S4_Karim voit « mock injoignable » et aucune réponse inventée quand le mock d\'acme-payments ne répond pas', async ({ page }) => {
    await openTrialOfRefunds(page);

    await trial(page).locator('.choices').getByRole('button', { name: /remboursement-en-dollars/ }).click();
    await trial(page).getByRole('button', { name: 'Try', exact: true }).click();

    await expect(trial(page).locator('.unreachable')).toHaveText('mock unreachable');
    await expect(trial(page).locator('section.answer')).toHaveCount(0);
    await expect(trial(page).locator('.refusal')).toHaveCount(0);
  });
});
