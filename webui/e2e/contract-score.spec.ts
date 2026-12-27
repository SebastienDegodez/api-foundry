import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The points of the contract of an API in the tab « Qualité » of its page, against the mock of e2e/foundry-api.yaml:
// acme-payments is read by its owner team, acme-orders by another team, and orders-events is an API of events. The
// scenarios are tests/Foundry.UnitTest/ContractScores/contract-score.feature; Foundry counts the points and keeps the
// detail to the owner team, so this journey checks that the page shows what it answers. The mock serves English labels only.
//
//   @AC-01 Scenario: S1_Karim lit les points pour les agents et pour les humains, sans leur détail
//   @AC-02 Scenario: S2_Lina, de l'équipe propriétaire, lit les points de chaque critère
//   @AC-01 @AC-02 @AC-03 Scenario: S24_Lina lit quoi corriger pour gagner des points, le plus rentable d'abord
//   @AC-01 @AC-04 Scenario: S31_, S34_ of the moves of the points
//   @AC-01 Scenario: S35_Une grille plus exigeante laisse 30 jours avant de retirer un statut
//   @AC-04 Scenario: S6_Une API d'événements n'a pas de note

const points = (page: Page) => page.getByRole('region', { name: 'Contract points' });

async function openQualityOf(page: Page, name: string) {
  await page.goto('/#catalogue');
  await page.getByTitle(`Operations of ${name}`, { exact: true }).click();
  await page.getByRole('tab', { name: 'Quality' }).click();
  await expect(page.getByRole('region', { name: 'Audit' })).toBeVisible();
}

test.describe('the points of a contract', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim lit les points pour les agents et pour les humains, sans leur détail (AC-01)', async ({ page }) => {
    await openQualityOf(page, 'acme-orders');

    await expect(points(page).getByRole('listitem').filter({ hasText: /^(Agents|Humans): / })).toHaveText([
      'Agents: 72 / 120Basic · 60%A server is in clear http: “Basic” at best.',
      'Humans: 76 / 105Basic · 72%A server is in clear http: “Basic” at best.'
    ]);
    await expect(points(page)).toContainText('Version 1.4.0, scored on 2026-12-09 at 10:20');
    await expect(points(page)).toContainText('The points of each criterion stay with the owner team.');
    await expect(points(page).getByRole('table')).toHaveCount(0);
    await expect(points(page).getByRole('list', { name: 'How to earn points' })).toHaveCount(0);
    await page.screenshot({ path: 'e2e-captures/contract-score-totals-light.png', fullPage: true });
  });

  test("S2_Lina, de l'équipe propriétaire, lit les points de chaque critère (AC-02)", async ({ page }) => {
    await openQualityOf(page, 'acme-payments');

    await expect(points(page).getByRole('listitem').filter({ hasText: /^(Agents|Humans): / })).toHaveText(['Agents: 62 / 120Basic · 51%', 'Humans: 60 / 105Basic · 57%']);
    await expect(points(page).getByRole('table', { name: 'Points of each criterion' }).getByRole('row')).toHaveText([
      /Criterion\s*Agents\s*Humans/,
      'Understand',
      /Permitted values stated\s*11 \/ 15\s*not counted/,
      /Fields and parameters described\s*0 \/ 15\s*0 \/ 15/,
      /Operations described\s*10 \/ 10\s*15 \/ 15/,
      /Examples that match the contract\s*0 \/ 10\s*0 \/ 20/,
      /Operations with a unique identifier\s*5 \/ 5\s*not counted/,
      /API presented\s*not counted\s*10 \/ 10/,
      'Call without surprise',
      /Success response described\s*10 \/ 10\s*10 \/ 10/,
      /Complete server address\s*5 \/ 5\s*not counted/,
      /HTTP methods used as defined\s*5 \/ 5\s*5 \/ 5/,
      /Paths without a verb\s*not counted\s*10 \/ 10/,
      'Recover after an error',
      /Expected errors declared\s*6 \/ 10\s*6 \/ 10/,
      /Stable errors\s*5 \/ 10\s*not counted/,
      /Idempotency\s*0 \/ 5\s*not counted/,
      /Call limit announced\s*0 \/ 5\s*not counted/,
      'Act safely',
      /Authentication declared\s*0 \/ 10\s*0 \/ 10/,
      /Encrypted connection\s*5 \/ 5\s*not counted/,
      'Bonuses',
      /Contact\s*not counted\s*\+2/,
      /Consistent names\s*not counted\s*\+2/
    ]);
    await page.screenshot({ path: 'e2e-captures/contract-score-criteria-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/contract-score-criteria-dark.png', fullPage: true });
  });

  test("S24_Lina lit quoi corriger pour gagner des points, le plus rentable d'abord (AC-01, AC-02, AC-03)", async ({ page }) => {
    await openQualityOf(page, 'acme-payments');
    const improvements = points(page).getByRole('list', { name: 'How to earn points' });

    await expect(improvements.getByRole('listitem')).toContainText([
      'Add 8 examples that match the contract Agents +10 · Humans +20',
      'Describe 22 fields or parameters Agents +15 · Humans +15',
      'Declare the authentication of 3 operations Agents +10 · Humans +10'
    ]);
    await expect(improvements).toContainText('GET /payments/{paymentId} › 404 and 3 more');
    await expect(improvements).toContainText('Examples generated here count in what Foundry brings, not in these points.');
    await points(page).getByText('See the 3 others').click();
    await expect(points(page).getByRole('list', { name: 'See the 3 others' }).getByRole('listitem').last()).toHaveText('Add a link to a guide Humans +2');
    await page.screenshot({ path: 'e2e-captures/contract-score-improvements-light.png', fullPage: true });

    await points(page).getByRole('button', { name: 'See the audit finding' }).click();
    await expect(page.getByRole('heading', { name: 'Audit', exact: false }).first()).toBeVisible();

    await page.goto('about:blank');
    await openQualityOf(page, 'acme-payments');
    await points(page).getByRole('button', { name: 'Generate the examples' }).click();
    await expect(page.getByRole('heading', { name: /Generate/ }).first()).toBeVisible();
  });

  test('S31_S34_Lina lit pourquoi la note a bougé, avec les critères ; Karim lit la cause et les totaux (AC-01, AC-04)', async ({ page }) => {
    const moves = points(page).getByRole('list', { name: 'Why the points moved' }).getByRole('listitem');
    await openQualityOf(page, 'acme-payments');

    await expect(moves).toHaveText(['2026-12-09 at 10:20 · Contract changed · version 2.3.0'
      + 'Agents: 56 / 120 (Basic · 46%) → 62 / 120 (Basic · 51%)Humans: 69 / 105 (Almost ready · 65%) → 60 / 105 (Basic · 57%)'
      + 'Expected errors declared: agents +6 · humans +6Fields and parameters described: humans −15']);
    await page.screenshot({ path: 'e2e-captures/contract-score-moves-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/contract-score-moves-dark.png', fullPage: true });

    await page.goto('about:blank');
    await openQualityOf(page, 'acme-orders');
    await expect(moves).toHaveText(['2026-12-09 at 10:20 · Contract changed · version 1.4.0Agents: 62 / 120 (Basic · 51%) → 72 / 120 (Basic · 60%)']);
  });

  test('S35_Karim lit jusqu’à quand un statut est gardé et les points qui manquent, depuis que la grille a changé (AC-01)', async ({ page }) => {
    await openQualityOf(page, 'acme-legacy');

    await expect(points(page).getByRole('listitem').filter({ hasText: /^(Agents|Humans): \d+ \/ \d+(?! \()/ })).toHaveText([
      'Agents: 113 / 130Agentic native, to confirm · 86%The grid changed: “Agentic native” is kept until 2027-01-08. 4 points are missing to keep it after that.',
      'Humans: 89 / 105Ready · 84%'
    ]);
    await expect(points(page).getByRole('list', { name: 'Why the points moved' })).toContainText('Grid changed');
    await page.screenshot({ path: 'e2e-captures/contract-score-grace-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/contract-score-grace-dark.png', fullPage: true });
  });

  test("S6_Une API d'événements n'a pas de note (AC-04)", async ({ page }) => {
    const answered = page.waitForResponse(response => response.url().endsWith('/api/portal/apis/orders-events/score'));
    await openQualityOf(page, 'orders-events');

    expect((await answered).status()).toBe(204);
    await expect(points(page)).toHaveCount(0);
  });
});
