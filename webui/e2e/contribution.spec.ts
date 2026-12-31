import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// What Foundry and Microcks add to an API, in the tab « Qualité » of its page under the points of its contract, against the mock
// of e2e/foundry-api.yaml: acme-orders is read by another team, acme-payments by its owner team, orders-events is an API of
// events. The scenarios are tests/Foundry.UnitTest/ContractScores/contribution.feature and
// contribution-followed.feature; Foundry counts, so this journey checks
// that the page shows what it answers. The mock serves English labels only.
//
//   @AC-01 Scenario: S1_Nadia lit l'apport d'une API qui a une équipe et aucun exemple

const added = (page: Page) => page.getByRole('region', { name: /^With Foundry and Microcks/ });
const points = (page: Page) => page.getByRole('region', { name: 'Contract points' });

async function openQualityOf(page: Page, name: string) {
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name, exact: true }).click();
  await page.getByRole('tab', { name: 'Quality' }).click();
  await expect(page.getByRole('region', { name: 'Audit' })).toBeVisible();
}

test.describe('what Foundry and Microcks add', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test("S1_Nadia lit l'apport d'une API qui a une équipe et aucun exemple (AC-01)", async ({ page }) => {
    await openQualityOf(page, 'acme-orders');

    await expect(page.getByRole('heading', { name: 'With Foundry and Microcks: +5', exact: true })).toBeVisible();
    await expect(added(page)).toContainText('it changes neither the points of the contract nor its status');
    await expect(added(page)).toContainText('Out of 40 possible points.');
    await expect(added(page)).not.toContainText('Traffic last compared');
    await expect(added(page)).toContainText('The points of each need stay with the owner team.');
    await expect(added(page).getByRole('table')).toHaveCount(0);
    await expect(points(page)).toContainText('60% · 72 / 120');
    await expect(points(page)).toContainText('72% · 76 / 105');
    await expect(added(page).getByRole('list')).toHaveCount(0);
    await page.screenshot({ path: 'e2e-captures/contribution-total-light.png', fullPage: true });
    await inDarkColours(page);
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/contribution-total-dark.png', fullPage: true });
  });

  test("Lina, de l'équipe propriétaire, lit les points de chaque besoin et pourquoi l'apport a bougé (#980 AC-02)", async ({ page }) => {
    await openQualityOf(page, 'acme-payments');

    await expect(page.getByRole('heading', { name: 'With Foundry and Microcks: +23', exact: true })).toBeVisible();
    await expect(added(page).getByRole('table', { name: 'Points of each need' }).getByRole('row')).toHaveText([
      /Need\s*Points/,
      /A mock answers for each operation\s*10 \/ 10/,
      /Examples reviewed by a person for each operation\s*3 \/ 10/,
      /Contract compared with observed traffic, every divergence accepted or corrected\s*0 \/ 10/,
      /Changes since the previous version told\s*5 \/ 5/,
      /Owner team known\s*5 \/ 5/,
      /Typed client: an SDK repository is linked\s*0 \/ 5/
    ]);
    await expect(added(page)).toContainText('Out of 45 possible points. Traffic last compared with the contract on 2026-12-09 at 09:00.');
    await added(page).getByText('Why this total moved').click();
    await expect(added(page).getByRole('list', { name: 'Why this total moved' }).getByRole('listitem'))
      .toHaveText(['2026-12-09 at 10:20 · Foundry or Microcks +20 → +23Examples reviewed by a person for each operation: +3']);
    await page.screenshot({ path: 'e2e-captures/contribution-needs-light.png', fullPage: true });
    await inDarkColours(page);
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/contribution-needs-dark.png', fullPage: true });
  });

  test("Une API d'événements n'a pas d'apport", async ({ page }) => {
    const answered = page.waitForResponse(response => response.url().endsWith('/api/portal/apis/orders-events/contribution'));
    await openQualityOf(page, 'orders-events');

    expect((await answered).status()).toBe(204);
    await expect(added(page)).toHaveCount(0);
  });
});
