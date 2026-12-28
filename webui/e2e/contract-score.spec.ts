import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The points of the contract of an API in the tab « Qualité » of its page, against the mock of e2e/foundry-api.yaml:
// acme-payments is read by its owner team, acme-orders by another team, and orders-events is an API of events. The
// scenarios are tests/Foundry.UnitTest/ContractScores/contract-score.feature; Foundry counts the points and keeps the
// detail to the owner team, so this journey checks that the page shows what it answers. The mock serves English labels only.
//
//   @AC-01 Scenario: S1_Karim lit les points pour les agents et pour les humains, sans le détail des critères
//   @AC-02 Scenario: S2_Lina, de l'équipe propriétaire, lit les points de chaque critère
//   @AC-01 @AC-02 @AC-03 Scenario: S24_Lina lit quoi corriger pour gagner des points, le plus rentable d'abord
//   #998, the detail on the screen alone: both audiences side by side, each family, its criteria, the correction to start with
//   @AC-01 @AC-04 Scenario: S31_, S34_ of the moves of the points
//   @AC-01 Scenario: S35_Une grille plus exigeante laisse 30 jours avant de retirer un statut
//   @AC-04 Scenario: S6_Une API d'événements n'a pas de note

const points = (page: Page) => page.getByRole('region', { name: 'Contract points' });
const standings = (page: Page) => points(page).getByRole('list', { name: 'Contract points' }).getByRole('listitem');
const familiesOf = (page: Page) => points(page).getByRole('list', { name: 'Where the points are' });

async function openQualityOf(page: Page, name: string) {
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name, exact: true }).click();
  await page.getByRole('tab', { name: 'Quality' }).click();
  await expect(page.getByRole('region', { name: 'Audit' })).toBeVisible();
}

test.describe('the points of a contract', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim lit les points pour les agents et pour les humains, sans le détail des critères (AC-01, #998 AC-01)', async ({ page }) => {
    await openQualityOf(page, 'acme-orders');

    await expect(standings(page)).toHaveText([/Agents Machine-readable 60% · 72 \/ 120/, /Humans Basic 72% · 76 \/ 105/]);
    await expect(points(page).getByText('A server is in clear http: “Machine-readable” at best for the agents, “Basic” for the humans.').getByRole('img')).toHaveCount(2);
    await expect(familiesOf(page).getByRole('listitem')).toHaveText([/Understand.*30 \/ 55.*35 \/ 60/, /Call without surprise.*20 \/ 20.*25 \/ 25/, /Recover after an error.*17 \/ 30.*6 \/ 10/, /Act safely.*5 \/ 15.*10 \/ 10/]);
    await expect(points(page)).toContainText('Version 1.4.0, scored on 2026-12-09 at 10:20');
    await expect(points(page)).toContainText('The points of each criterion and what to correct stay with the owner team.');
    await expect(points(page).getByRole('heading', { name: 'Correct first' })).toHaveCount(0);
    await page.screenshot({ path: 'e2e-captures/contract-score-totals-light.png', fullPage: true });
  });

  test("S2_Lina, de l'équipe propriétaire, lit les points de chaque famille, puis de chaque critère (AC-02, #998 AC-02, AC-03)", async ({ page }) => {
    await openQualityOf(page, 'acme-payments');
    const families = familiesOf(page);

    await expect(standings(page)).toHaveText([/Agents Machine-readable 43% · 62 \/ 144/, /Humans Basic 47% · 60 \/ 127/]);
    for (const [family, line] of [['Understand', /7 to correct.*26 \/ 65/], ['Call without surprise', /2 to correct.*20 \/ 25/], ['Recover after an error', /5 to correct.*11 \/ 35/], ['Act safely', /3 to correct.*5 \/ 19/], ['Follow the changes', /1 to correct.*2 \/ 4/]] as const) {
      await expect(families.getByText(family, { exact: true }).locator('..')).toHaveText(line);
    }
    const criteria = points(page).getByRole('list', { name: 'Understand' }).getByRole('listitem');
    await expect(criteria).toHaveCount(0);
    await families.getByText('Understand', { exact: true }).click();
    await expect(criteria).toHaveText([
      /^Examples that match the contract To do .*0 \/ 10.*0 \/ 20/, /^Fields and parameters described To do .*0 \/ 15.*0 \/ 15/, /^Summary and description To do .*0 \/ 5.*0 \/ 5/,
      /^OpenAPI 3.1 or later To do .*0 \/ 5/, /^Permitted values stated Partial .*11 \/ 15/, /^Link to a guide To do .*0 \/ 2/, /^Operations in groups To do .*0 \/ 2/,
      /^Operations described Earned .*10 \/ 10/, /^Operations with a unique identifier Earned .*5 \/ 5/, /^API presented Earned .*10 \/ 10/, /^Consistent names Earned .*2 \/ 2/
    ]);
    await page.screenshot({ path: 'e2e-captures/contract-score-criteria-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/contract-score-criteria-dark.png', fullPage: true });

    await families.getByText('Follow the changes', { exact: true }).click();
    await expect(points(page).getByRole('list', { name: 'Follow the changes' }).getByRole('listitem')).toHaveText([/^Licence or terms of use To do .*0 \/ 2/, /^Contact Earned .*2 \/ 2/]);
  });

  test("S24_Lina lit quoi corriger pour gagner des points, le plus rentable d'abord (AC-01, AC-02, AC-03, #998 AC-04)", async ({ page }) => {
    await openQualityOf(page, 'acme-payments');
    const first = points(page).getByRole('button', { name: 'Add 8 examples that match the contract Agents +10 Humans +20' });
    await first.click();
    const examples = points(page).getByRole('list', { name: 'Understand' }).getByRole('listitem').filter({ hasText: /^Examples that match the contract/ });
    await expect(examples.getByText('Examples that match the contract', { exact: true }).locator('..')).toBeFocused();
    await expect(examples.getByText('Examples that match the contract', { exact: true })).toBeInViewport();
    await expect(examples).toContainText('An example shows the exact shape of a call.');
    await expect(examples).toContainText('Measured by a study · See the source');
    await expect(examples.getByRole('link', { name: 'See the source (new window)' })).toHaveAttribute('href', /contract-points-proofs#added-examples$/);
    await expect(examples).toContainText('Add 8 examples that match the contract🤖 +10 👤 +20');
    await expect(examples).toContainText('GET /payments/{paymentId} › 404and 3 more');
    await expect(examples).toContainText('Examples generated here count in what Foundry brings, not in these points.');
    await page.screenshot({ path: 'e2e-captures/contract-score-improvements-light.png', fullPage: true });

    await points(page).getByText('Recover after an error', { exact: true }).click();
    await expect(examples).toBeHidden();
    await points(page).getByRole('list', { name: 'Recover after an error' }).getByText('Expected errors declared', { exact: true }).click();
    await points(page).getByRole('button', { name: 'See the audit finding' }).click();
    await expect(page.getByRole('heading', { name: 'Audit', exact: false }).first()).toBeVisible();

    await page.goto('about:blank');
    await openQualityOf(page, 'acme-payments');
    await first.click();
    await points(page).getByRole('button', { name: 'Generate the examples' }).click();
    await expect(page.getByRole('heading', { name: /Generate/ }).first()).toBeVisible();
  });

  test("S57_Lina apprend ce que son API fait lire et écrire de trop à un agent ; Karim ne le lit pas (#1021 AC-01, AC-04, AC-05, AC-09)", async ({ page }) => {
    await openQualityOf(page, 'acme-payments');
    const corrections = points(page).getByRole('list', { name: 'Too heavy for an agent' });

    await expect(points(page).getByText('No effect on the points.')).toBeVisible();
    await expect(corrections.locator('summary')).toHaveText([/Lighten what is too large to send 1 operation/, /Write the maximum of each list 3 operations/]);
    await expect(corrections.getByText('GET /payments', { exact: true })).toBeHidden();
    await corrections.getByText('Write the maximum of each list', { exact: true }).click();
    await expect(points(page).getByRole('list', { name: 'Write the maximum of each list' }).getByRole('listitem')).toHaveText([
      'GET /paymentsAbout 490 tokens per row: 21 rows exceed 10,000 tokens.Write a maximum per page, 20 for instance.',
      'GET /payments/{paymentId}/refundsAbout 130 tokens per row: 77 rows exceed 10,000 tokens.Write a maximum per page, 50 for instance.',
      'GET /currenciesAbout 20 tokens per row: 501 rows exceed 10,000 tokens.Write a maximum per page, 100 for instance.'
    ]);
    await corrections.getByText('Lighten what is too large to send', { exact: true }).click();
    await expect(points(page).getByRole('list', { name: 'Lighten what is too large to send' })).toHaveText('POST /payments124 fields, 6 levels');
    await page.screenshot({ path: 'e2e-captures/contract-score-too-heavy-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/contract-score-too-heavy-dark.png', fullPage: true });

    await page.goto('about:blank');
    await openQualityOf(page, 'acme-orders');
    await expect(points(page).getByRole('heading', { name: 'Too heavy for an agent' })).toHaveCount(0);
  });

  test('S31_S34_Lina lit pourquoi la note a bougé, avec les critères ; Karim lit la cause et les totaux (AC-01, AC-04)', async ({ page }) => {
    const moves = points(page).getByRole('list', { name: 'Why the points moved', includeHidden: true }).getByRole('listitem', { includeHidden: true });
    await openQualityOf(page, 'acme-payments');

    await expect(moves).toHaveText(['2026-12-09 at 10:20 · Contract changed · version 2.3.0 🤖 38% → 43% 👤 54% → 47%'
      + '🤖 56 / 144 (Human-only · 38%) → 62 / 144 (Machine-readable · 43%)Expected errors declared: +6'
      + '👤 69 / 127 (Basic · 54%) → 60 / 127 (Basic · 47%)Fields and parameters described: −15Expected errors declared: +6']);
    await expect(moves.getByText('Fields and parameters described: −15')).toBeHidden();
    await points(page).getByText('Why the points moved').click();
    await moves.getByText('Contract changed').click();
    await expect(moves.getByText('Fields and parameters described: −15')).toBeVisible();
    await page.screenshot({ path: 'e2e-captures/contract-score-moves-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/contract-score-moves-dark.png', fullPage: true });

    await page.goto('about:blank');
    await openQualityOf(page, 'acme-orders');
    await expect(moves).toHaveText(['2026-12-09 at 10:20 · Contract changed · version 1.4.0 🤖 51% → 60%🤖 62 / 120 (Machine-readable · 51%) → 72 / 120 (Machine-readable · 60%)']);
  });

  test('S35_Karim lit jusqu’à quand un statut est gardé et les points qui manquent, depuis que la grille a changé (AC-01)', async ({ page }) => {
    await openQualityOf(page, 'acme-legacy');

    await expect(standings(page).first()).toHaveText(/Agent-native, to confirm 86% · 113 \/ 130/);
    await expect(points(page).getByText('The grid changed: “Agent-native” is kept until 2027-01-08. 4 points are missing to keep it after that.').getByRole('img', { name: 'Agents' })).toBeVisible();
    await expect(points(page).getByRole('list', { name: 'Why the points moved', includeHidden: true })).toContainText('Grid changed');
    await page.screenshot({ path: 'e2e-captures/contract-score-grace-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/contract-score-grace-dark.png', fullPage: true });
  });

  test("S3_S4_Lina lit que la carte d'agent est à corriger, et que c'est elle qui a fait baisser la note (#1083 AC-03, AC-04)", async ({ page }) => {
    await page.route('**/api/portal/apis/acme-payments/score', async route => {
      const response = await route.fetch();
      const score = await response.json();
      const { agents, humans } = score;
      const standing = ({ earned, possible, percent, status }: typeof agents) => ({ earned, possible, percent, status });
      agents.families[0].possible += 2;
      agents.possible += 2;
      agents.percent = Math.floor(100 * agents.earned / agents.possible);
      agents.criteria.push({ criterion: 'agent-card', family: 'understand', earned: 0, possible: 2 });
      score.improvements.push({ criterion: 'agent-card', agents: 2, humans: 0, count: 1, places: [] });
      const before = { ...standing(agents), earned: agents.earned + 2, percent: Math.floor(100 * (agents.earned + 2) / agents.possible) };
      const lost = { criterion: 'agent-card', from: { earned: 2, possible: 2 }, to: { earned: 0, possible: 2 } };
      score.moves.unshift({
        at: '2026-12-20T09:00:00Z', version: score.version, cause: 'agent-card',
        agents: { from: before, to: standing(agents), criteria: [lost] }, humans: { from: standing(humans), to: standing(humans), criteria: [] }
      });
      await route.fulfill({ response, json: score });
    });
    await openQualityOf(page, 'acme-payments');

    await familiesOf(page).getByText('Understand', { exact: true }).click();
    const card = points(page).getByRole('list', { name: 'Understand' }).getByRole('listitem').filter({ hasText: 'Agent card' });
    await expect(card).toContainText(/Agent card To do .*0 \/ 2/);
    await card.getByText('Agent card', { exact: true }).click();
    await expect(card).toContainText('Correct the agent card: the Agent tab says what to correct');
    await points(page).getByText('Why the points moved').click();
    const move = points(page).getByRole('list', { name: 'Why the points moved' }).getByRole('listitem').filter({ hasText: 'Agent card changed' });
    await move.getByText('Agent card changed').click();
    await expect(move.getByText('Agent card: −2')).toBeVisible();
    await page.screenshot({ path: 'e2e-captures/agent-score-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/agent-score-dark.png', fullPage: true });
  });

  test("En échec, la page dit que la note n'est pas à jour, et l'équipe propriétaire relance (#1014 AC-04)", async ({ page }) => {
    let state = 'failed';
    await page.route('**/api/portal/apis/acme-payments/scoring', route => route.fulfill({ json: { version: '2.3.1', state, canRestart: state === 'failed' } }));
    await page.route('**/api/portal/apis/acme-payments/scoring/restart', route => {
      state = 'to-do';
      return route.fulfill({ status: 204 });
    });
    await openQualityOf(page, 'acme-payments');

    const note = points(page).getByRole('status');
    await expect(note.getByRole('heading', { name: 'These points are not up to date' })).toBeVisible();
    await expect(note).toContainText('Foundry tried 5 times to score the last contract, version 2.3.1, without success.');
    await expect(note).toContainText('Last points known: Version 2.3.0, scored on 2026-12-09 at 10:20');
    await page.screenshot({ path: 'e2e-captures/contract-score-failed-light.png', fullPage: true });
    await points(page).getByRole('button', { name: 'Try again' }).click();
    await expect(note).toContainText('The last contract, version 2.3.1, was seen: its points are being counted.');
    await expect(note).toBeFocused();
    await expect(points(page).getByRole('button', { name: 'Try again' })).toHaveCount(0);

    await page.goto('about:blank');
    await openQualityOf(page, 'acme-orders');
    await expect(note).toContainText('The owner team can have it tried again.');
    await expect(points(page).getByRole('button', { name: 'Try again' })).toHaveCount(0);
  });

  test("S6_Une API d'événements n'a pas de note (AC-04)", async ({ page }) => {
    const answered = page.waitForResponse(response => response.url().endsWith('/api/portal/apis/orders-events/score'));
    await openQualityOf(page, 'orders-events');

    expect((await answered).status()).toBe(204);
    await expect(points(page)).toHaveCount(0);
  });
});
