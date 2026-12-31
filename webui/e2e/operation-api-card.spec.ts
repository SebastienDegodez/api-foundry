import type { Locator, Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The card of an API on the page of one of its operations (EP-001-S23, FR-102, FR-301, NFR-03), AC-01 to AC-03 in a real
// browser, against the Microcks mock of e2e/foundry-api.yaml. The scenarios are
// tests/Foundry.UnitTest/Catalogue/operation-api-card.feature; this journey checks that the answer of the mock reaches the
// card of acme-payments term by term, the dated divergences of refunds.create over its fields, never « compliant », and
// the version on the field the version in force added, in both themes. English labels only.
//
//   @AC-01 @walking-skeleton
//   Scenario: S1_Karim lit sur la fiche d'acme-payments son propriétaire et son contrat, le dépôt lié et la version en vigueur
//   @AC-02
//   La carte des champs porte l'état des écarts de l'opération, jamais un verdict inventé
//   @AC-03
//   Scenario: S3_Karim voit la version sur le champ que la version en vigueur a ajouté à la requête de refunds.create

const catalogue = (page: Page) => page.locator('#catalogue');
const card = (page: Page, name: string) =>
  catalogue(page).locator('.api-card', { has: page.locator('h3', { hasText: new RegExp(`^${name}$`) }) });

async function openRefunds(page: Page) {
  await page.goto('/#catalogue');
  await card(page, 'acme-payments').getByRole('heading').getByRole('button').click();
  await page.getByRole('navigation', { name: /acme-payments/ }).getByRole('button', { name: 'POST /refunds' }).click();
  await expect(page.getByRole('region', { name: 'Request fields' })).toBeVisible();
}

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the card of an API on the page of one of its operations', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim lit la fiche d\'acme-payments : propriétaire, contrat, trafic, audit et mise à jour (AC-01)', async ({ page }) => {
    await openRefunds(page);

    const apiCard = page.getByRole('region', { name: 'API card' });
    await expect(apiCard.getByRole('term')).toHaveText(['Owner', 'Contract', 'Traffic', 'Audit', 'Updated']);
    await expect(apiCard.getByRole('definition')).toHaveText([
      'payments-team',
      'acme/payments-contracts · v2.3.0',
      '1 operation observed of 2 · counts of 2026-12-09 08:30 · seen 2 h ago',
      'audit: 0 errors, 2 warnings · audited on 2026-12-09 at 10:20',
      'verified on 2026-12-09 10:40'
    ]);
    await capture(page, 'operation-api-card');
  });

  test('S2_S3_Karim lit les écarts datés de refunds.create, jamais « conforme », et la version du champ ajouté (AC-02, AC-03)', async ({ page }) => {
    await openRefunds(page);

    const fields = page.getByRole('region', { name: 'Request fields' });
    await expect(fields.getByText('0 contract / traffic divergences · verified 40 min ago', { exact: true })).toBeVisible();
    await expect(fields).not.toContainText(/compliant|conforme/i);
    await expect(fields.getByRole('rowheader', { name: /^reason/ }).getByText('v2.3.0', { exact: true })).toBeVisible();
    await expect(fields.getByText('v2.3.0', { exact: true })).toHaveCount(1);
    await capture(page, 'operation-api-card-fields');
  });

  // Beside the menu of the team, the page has less room than its window (#1164): its three columns become two in time.
  for (const width of [1210, 1280, 1366, 1440]) {
    test(`the table of the fields stays in its card on a window of ${width} pixels`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await openRefunds(page);

      const fields = page.getByRole('region', { name: 'Request fields' });
      const rightOf = async (part: Locator) => part.boundingBox().then(box => (box ? box.x + box.width : NaN));
      expect(await rightOf(fields.getByRole('table'))).toBeLessThanOrEqual(await rightOf(fields));
    });
  }
});
