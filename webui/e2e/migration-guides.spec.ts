import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The migration guides of the breaking changes of an API (EP-003-S08, #556, FR-304, FR-410, NFR-02), under its
// « Changements » page, against the Microcks mock of e2e/foundry-api.yaml: the review of payments-team for acme-payments
// holds the guide of « reason » now required in refunds.create, its calls before and after drawn from the verified example
// « remboursement partiel », and the guide of refunds.cancel removed, illustrated by no verified example; the compatible
// change of refunds.list gets no guide. The scenarios are tests/Foundry.UnitTest/MigrationGuides/migration-guides.feature;
// Foundry proposes the guides, writes their calls and keeps their review, so this journey checks that the page shows them
// as Foundry wrote them, sends the explanation as corrected, and shows the review Foundry answers. The mock is stateless:
// each decision answers its own example. It serves English labels only.
//
//   @AC-01 Scenario: S1_payments-team relit un guide avant / après en C# pour « reason » de refunds.create
//   @AC-03 Scenario: S3_Inès corrige l'explication puis accepte le guide : il est publié, relu par payments-team
//   @AC-04 Scenario: S4_Inès rejette le guide de refunds.cancel : guide de migration non publié

const changes = (page: Page) => page.locator('#changes');
const guides = (page: Page) => page.locator('#migration-guides');
const guide = (page: Page, operation: string) => guides(page).locator('article.guide', { has: page.locator('h3', { hasText: operation }) });

async function openChangesOfPayments(page: Page) {
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name: 'acme-payments', exact: true }).click();
  await page.getByRole('tab', { name: 'Changes', exact: true }).click();
  await expect(changes(page).locator('article.comparison h3')).toHaveText('v2.4.1 → v3.0.0');
  await expect(guides(page).locator('h2')).toHaveText('Migration guides to review');
}

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

test.describe('the migration guides of an API', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`S1_payments-team relit le guide avant / après en C# de refunds.create, aux seules valeurs de l'exemple vérifié (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openChangesOfPayments(page);

      await expect(guides(page).locator('article.guide')).toHaveCount(2);
      const refunds = guide(page, 'refunds.create');
      await expect(refunds.locator('.change')).toHaveText('body.reason now required breaking');
      await expect(refunds.locator('.origin')).toHaveText('proposed by Foundry, written by no AI');
      await expect(refunds.locator('.example')).toHaveText('drawn from the verified example "remboursement partiel"');
      await expect(refunds.locator('figcaption')).toHaveText(['Before (v2.4.1)', 'After (v3.0.0)']);
      await expect(refunds.locator('figure').nth(0).locator('code')).not.toContainText('Reason');
      await expect(refunds.locator('figure').nth(1).locator('code')).toContainText('Reason = "duplicate",');
      await expect(refunds.locator('figure').nth(1).locator('code')).toContainText('MerchantReference = "CHK-20931",');
      await expect(refunds.getByLabel('Explanation')).toHaveValue('body.reason now required: adapt each call of refunds.create as below.');
      await expect(guide(page, 'refunds.cancel').locator('.example')).toHaveText('no verified example to illustrate this change');
      await expect(guide(page, 'refunds.cancel').locator('figure')).toHaveCount(0);
      await expect(guides(page)).not.toContainText('refunds.list');
      await page.screenshot({ path: `e2e-captures/migration-guides-${name}.png`, fullPage: true });
    });
  }

  test('S3_Inès corrige l\'explication puis accepte le guide de refunds.create : il est publié, relu par payments-team', async ({ page }) => {
    await openChangesOfPayments(page);
    const refunds = guide(page, 'refunds.create');
    const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/migration-guides/3f9c2a71b04e8d15/accept'));

    await refunds.getByLabel('Explanation').fill('  The reason of a refund is now required.  ');
    await refunds.getByRole('button', { name: 'Accept and publish' }).click();

    expect((await sent).postDataJSON()).toEqual({ explanation: 'The reason of a refund is now required.' });
    await expect(refunds.locator('.review')).toHaveText('reviewed by payments-team on 2026-12-10 · published');
    await expect(refunds.locator('.explanation')).toContainText('The reason of a refund is now required');
    await expect(refunds.locator('textarea')).toHaveCount(0);
  });

  test('S4_Inès rejette le guide de refunds.cancel : guide de migration non publié', async ({ page }) => {
    await openChangesOfPayments(page);
    const cancel = guide(page, 'refunds.cancel');

    await cancel.getByRole('button', { name: 'Reject' }).click();

    await expect(cancel.locator('.review')).toHaveText('rejected by payments-team on 2026-12-10 · migration guide not published');
    await expect(cancel.locator('textarea, button')).toHaveCount(0);
  });
});
