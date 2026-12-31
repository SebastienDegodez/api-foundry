import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The request and the response of each example of an operation (EP-001-S22, FR-104, NFR-02), AC-01 to AC-03 in a real
// browser, against the Microcks mock of e2e/foundry-api.yaml. The scenarios are
// tests/Foundry.UnitTest/Catalogue/operation-example-exchanges.feature; this journey checks that the answer of the mock
// reaches the tabs of the examples of refunds.create, their request and response side by side and their facts in chips,
// in both themes. The mock answers refunds.create with five reviewed examples, the fifth behind « +1 ». English labels only.
//
//   @AC-01 @walking-skeleton
//   Scenario: S1_Claire lit la requête et la réponse 201 d'un exemple de refunds.create
//   @AC-01
//   Scenario: S2_Claire lit la réponse 422 d'un exemple d'erreur, nommé par son statut
//   @AC-02 @AC-03
//   Scenario: S3_Claire lit les faits de l'exemple en pastilles, jamais une valeur du trafic

const catalogue = (page: Page) => page.locator('#catalogue');
const card = (page: Page, name: string) =>
  catalogue(page).locator('.api-card', { has: page.locator('h3', { hasText: new RegExp(`^${name}$`) }) });

async function openRefunds(page: Page) {
  await page.goto('/#catalogue');
  await card(page, 'acme-payments').getByRole('heading').getByRole('button').click();
  await page.getByRole('navigation', { name: /acme-payments/ }).getByRole('button', { name: 'POST /refunds' }).click();
  return page.getByRole('tablist', { name: 'Examples of refunds.create' });
}

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the request and the response of each example of an operation', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Claire lit la requête et la réponse 201 d\'un exemple de refunds.create (AC-01)', async ({ page }) => {
    const tabs = await openRefunds(page);

    await expect(tabs.getByRole('tab')).toHaveText(['remboursement-total', 'montant-superieur-au-paiement · 422', 'remboursement-nominal', 'devise-inconnue · 422']);
    await expect(page.getByRole('button', { name: 'Show 1 more examples' })).toHaveText('+1');
    const panel = page.getByRole('tabpanel', { name: 'remboursement-total' });
    await expect(panel.getByRole('figure')).toHaveText([/Request\s*\{\s*"paymentId": "pay_31Fz9c",\s*"amount": 12990,\s*"currency": "EUR"\s*\}/,
      /Response · 201\s*\{\s*"id": "rf_1041",\s*"amount": 12990,\s*"status": "pending"\s*\}/]);
    await capture(page, 'operation-examples');
  });

  test('S2_Claire lit la réponse 422 d\'un exemple d\'erreur, nommé par son statut (AC-01)', async ({ page }) => {
    const tabs = await openRefunds(page);
    await tabs.getByRole('tab', { name: 'remboursement-total' }).focus();
    await page.keyboard.press('ArrowRight');

    const tooHigh = tabs.getByRole('tab', { name: 'montant-superieur-au-paiement · 422' });
    await expect(tooHigh).toBeFocused();
    await expect(tooHigh).toHaveAttribute('aria-selected', 'true');
    await expect(page.getByRole('tabpanel', { name: 'montant-superieur-au-paiement · 422' }).getByRole('figure').nth(1))
      .toHaveText(/Response · 422\s*\{\s*"error": "amount_too_high"\s*\}/);
    await page.getByRole('button', { name: 'Show 1 more examples' }).click();
    await expect(tabs.getByRole('tab')).toHaveCount(5);
    await tabs.getByRole('tab', { name: 'remboursement-en-dollars' }).click();
    await expect(page.getByRole('tabpanel', { name: 'remboursement-en-dollars' })).toContainText('"currency": "USD"');
  });

  test('S3_Claire lit les faits de l\'exemple en pastilles, jamais une valeur du trafic (AC-02, AC-03)', async ({ page }) => {
    await openRefunds(page);

    const facts = page.getByRole('list', { name: 'Facts of remboursement-total' });
    await expect(facts.getByRole('listitem')).toHaveText(['✓ Replayed in Microcks', 'nominal', 'technique: Nominal', 'provenance: dictionary', 'verified',
      'Replayed in Microcks on 2026-12-09', 'reviewed by Inès Garnier on 2026-12-08']);
    // The traffic of the operation is counted on the page, never one of its values: no example shows a value the counts carry.
    await expect(page.getByRole('tabpanel', { name: 'remboursement-total' })).not.toContainText('1,284');
    await capture(page, 'operation-examples-facts');
  });
});
