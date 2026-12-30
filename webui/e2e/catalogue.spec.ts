import type { Locator, Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The catalogue page of the standalone Foundry (EP-001-S01, NFR-01), against the Microcks mock of e2e/foundry-api.yaml:
// AC-04 and AC-05 in a real browser. The web UI has no Gherkin runner: these are the acceptance tests of the scenarios
// below, S5 and S6 of the story (S1 to S4 are tests/Foundry.UnitTest/Catalogue/api-catalogue.feature).
//
//   @AC-04 @visual @happy-path
//   Scenario: S5_Karim ouvre la page catalogue en français et en thème sombre, sous l'en-tête d'API Foundry
//     Given Karim a choisi le français et le thème sombre dans API Foundry
//     When il ouvre la page catalogue dans Foundry autonome
//     Then la page s'affiche en français et en thème sombre
//     And son en-tête montre le nom et le logo d'API Foundry
//
//   @AC-05 @visual @happy-path
//   Scenario: S6_Karim passe la page catalogue du thème sombre au thème clair
//     Given la page catalogue affichée en thème sombre
//     When Karim choisit le thème clair
//     Then la page s'affiche en thème clair
//
// The mock serves English labels only (it does not choose a language from Accept-Language): French is checked on the
// lang attribute reaching the page and the element, and on the shell's own label. The colours are measured on the page
// (getComputedStyle), as the brand tokens give them: Deep Ink #0a192f, Paper #f4f6f9.

const DEEP_INK_PAGE = 'rgb(10, 25, 47)';
const PAPER_PAGE = 'rgb(244, 246, 249)';

// Karim's choices, kept by the standalone shell in the browser (src/shell/preferences.ts).
const chooseFrenchAndDark = (page: Page) =>
  page.addInitScript(() => {
    window.localStorage.setItem('foundry.language', 'fr');
    window.localStorage.setItem('foundry.theme', 'deep-ink');
  });

const catalogue = (page: Page) => page.locator('#catalogue');
const pageColour = (page: Page) => page.evaluate(() => getComputedStyle(document.body).backgroundColor);

test.describe('standalone catalogue', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S5_Karim ouvre la page catalogue en français et en thème sombre, sous l\'en-tête d\'API Foundry', async ({ page }) => {
    await chooseFrenchAndDark(page);

    await page.goto('/#catalogue');

    await expect(catalogue(page)).toBeVisible();
    await expect(page.locator('#catalogue-title')).toBeVisible();
    await expect(page.locator('html')).toHaveAttribute('lang', 'fr');
    await expect(page.locator('microcks-foundry')).toHaveAttribute('lang', 'fr');
    await expect(page.locator('#language-label')).toHaveText('Langue');
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await expect(page.locator('microcks-foundry')).toHaveAttribute('theme', 'deep-ink');
    await expect.poll(() => pageColour(page)).toBe(DEEP_INK_PAGE);
    await expect(page.locator('microcks-foundry .top-bar').getByRole('img', { name: 'API Foundry' })).toBeVisible();
    await page.screenshot({ path: 'e2e-captures/catalogue-dark.png', fullPage: true });
  });

  test('S6_Karim passe la page catalogue du thème sombre au thème clair', async ({ page }) => {
    await chooseFrenchAndDark(page);
    await page.goto('/#catalogue');
    await expect(catalogue(page)).toBeVisible();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');

    await page.locator('#theme').click();

    await expect(page.locator('html')).toHaveAttribute('data-theme', 'paper');
    await expect(page.locator('microcks-foundry')).toHaveAttribute('theme', 'paper');
    await expect.poll(() => pageColour(page)).toBe(PAPER_PAGE);
    await expect(catalogue(page)).toBeVisible();
    await page.screenshot({ path: 'e2e-captures/catalogue-light.png', fullPage: true });
  });
});

// The filters of the catalogue and the date of its last verification (EP-001-S02, FR-101, NFR-03), AC-01 to AC-04 on the
// page. The scenarios are tests/Foundry.UnitTest/Catalogue/catalogue-filters.feature; the page lets Foundry filter and
// date the catalogue, so these journeys check that each choice reaches Foundry and that its answer is shown. The mock
// answers one example per filter (Lucas of checkout-team and payments-team under « My APIs »), verified 8 minutes ago;
// Microcks serves one date, so the journey of AC-04 hands the page the age Foundry answers 7 days, then 7 days and
// 1 hour, after the last verification.
const MINUTES_A_DAY = 24 * 60;
const EVERY_API = ['acme-geo', 'acme-legacy', 'acme-orders', 'acme-payments', 'catalog-graph', 'orders-events', 'stock-events'];
const EVERY_REST_API = ['acme-geo', 'acme-legacy', 'acme-orders', 'acme-payments'];
const EVERY_PROTOCOL = ['REST', 'Events', 'GraphQL', 'gRPC'];

const listed = (page: Page) => catalogue(page).locator('.api-card h3');
// The card of an API, by its name.
const row = (page: Page, name: string) => catalogue(page).locator('.api-card', { has: page.locator('h3', { hasText: new RegExp(`^${name}$`) }) });

// The reviewed examples of an operation by tabs (EP-001-S22): « +N » opened, then each tab chosen in turn, its name and the
// chips of its facts, by their class.
type ShownExample = { tab: string; facts: Record<string, string> };
async function reviewedExamples(examples: Locator): Promise<ShownExample[]> {
  const more = examples.locator('.example-tabs button.more');
  if (await more.count() > 0) {
    await more.click();
  }
  const shown: ShownExample[] = [];
  for (const tab of await examples.getByRole('tab').all()) {
    await tab.click();
    await expect(tab).toHaveAttribute('aria-selected', 'true');
    const chips = await examples.locator('.example-tabs ul.facts li').evaluateAll(items => items.map(item => [item.className, item.textContent ?? '']));
    shown.push({ tab: await tab.innerText(), facts: Object.fromEntries(chips) });
  }
  return shown;
}
const scope = (page: Page, name: string) => catalogue(page).getByRole('radio', { name, exact: true });
// The protocols, the states and the order of the APIs, put away until they are asked for.
const refine = (page: Page) => catalogue(page).getByRole('button', { name: /^Filter and sort/ });
const protocols = (page: Page) => catalogue(page).getByRole('group', { name: 'Protocol', exact: true }).getByRole('button');
const protocol = (page: Page, name: string) => protocols(page).filter({ hasText: new RegExp(`^${name}$`) });
const verification = (page: Page) => page.getByText(/^verified .* ago$/);
const staleness = (page: Page) => catalogue(page).getByText(/^stale · /);
// « Qualité », the APIs side by side: the row of an API, by its name.
const quality = (page: Page) => page.getByRole('region', { name: 'Quality of the APIs' });
const compared = (page: Page, name: string) => quality(page).getByRole('row', { name: new RegExp(`^${name} `) }).getByRole('cell');

// Foundry's answer later after the last verification, Microcks stopped: the same APIs, older.
const openedLater = (page: Page, ageMinutes: number, stale: boolean) =>
  page.route('**/api/portal/catalogue?*', async route => {
    const response = await route.fetch();
    await route.fulfill({ response, json: { ...(await response.json()), ageMinutes, stale } });
  });

test.describe('the filters of the catalogue and its last verification', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Une personne trouve sous « Mes API » les API de ses équipes (AC-01)', async ({ page }) => {
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);
    await expect(scope(page, 'All')).toBeChecked();

    await scope(page, 'My APIs').check();

    await expect(listed(page)).toHaveText(['acme-payments']);
    await scope(page, 'All').check();
    await expect(listed(page)).toHaveText(EVERY_API);
  });

  test('S2_Karim cumule « Sans propriétaire » et le filtre protocole, qui propose REST, Événements, GraphQL et gRPC (AC-02)', async ({ page }) => {
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);
    await expect(protocols(page).first()).toBeHidden();
    await refine(page).click();
    await expect(protocols(page)).toHaveText(EVERY_PROTOCOL);

    await scope(page, 'No owner').check();
    await expect(listed(page)).toHaveText(['acme-geo', 'catalog-graph']);
    await protocol(page, 'REST').click();
    await expect(listed(page)).toHaveText(['acme-geo']);
    await scope(page, 'All').check();
    await expect(listed(page)).toHaveText(EVERY_REST_API);
    await expect(protocol(page, 'REST')).toHaveAttribute('aria-pressed', 'true');
    await expect(refine(page)).toHaveText('Filter and sort · 1');
    await expect(protocols(page)).toHaveText(EVERY_PROTOCOL);
    await page.screenshot({ path: 'e2e-captures/catalogue-filters-light.png', fullPage: true });
  });

  test('S3_Karim voit sous « Qualité » de quand date la dernière vérification, que le catalogue tait tant qu\'elle est récente (AC-03)', async ({ page }) => {
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);
    await expect(verification(page)).toHaveCount(0);

    await page.goto('/#quality');
    await page.reload();

    await expect(verification(page)).toHaveText('verified 8 min ago');
  });

  test('S4_Karim garde les dernières API vérifiées, Microcks arrêté, ancienne au-delà de 7 jours seulement (AC-04)', async ({ page }) => {
    await openedLater(page, 7 * MINUTES_A_DAY, false);
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);
    await expect(staleness(page)).toHaveCount(0);

    // The Generate screen, mounted hidden, reads the catalogue too: let a read still on its way end before the route goes.
    await page.unrouteAll({ behavior: 'wait' });
    await openedLater(page, 7 * MINUTES_A_DAY + 60, true);
    await page.reload();

    await expect(listed(page)).toHaveText(EVERY_API);
    await expect(staleness(page)).toHaveText('stale · verified 7 d 1 h ago');
    await page.screenshot({ path: 'e2e-captures/catalogue-stale-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/catalogue-stale-dark.png', fullPage: true });
  });
});

// On a phone and on a tablet, the pages of the portal hold in the width of the screen; on a wide one, the cards of a row have the same width.
test.describe('the width of the pages of the portal', () => {
  const overflow = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

  const TITLES = { '#catalogue': 'API catalogue', '#changes': 'Changes', '#quality': 'Quality of the APIs' };

  for (const [hash, title] of Object.entries(TITLES)) {
    test(`${hash} holds in the width of a phone and of a tablet`, async ({ page }) => {
      await page.goto(`/${hash}`);
      // Until Foundry gives its labels, a page shows their keys, wider than what it says: measure it once it speaks.
      await expect(page.getByRole('heading', { level: 2, name: title, exact: true })).toBeVisible();
      await expect(page.getByRole('button', { name: /acme-orders/ }).first()).toBeVisible();
      for (const width of [390, 768, 900, 1010]) {
        await page.setViewportSize({ width, height: 844 });
        expect(await overflow(page), `at ${width} px`).toBe(0);
      }
    });
  }

  test('the cards of the catalogue have the same width, whatever they say', async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);
    const widths = await catalogue(page).getByRole('article').evaluateAll(cards => cards.map(card => Math.round(card.getBoundingClientRect().width)));
    expect(new Set(widths).size).toBe(1);
  });
});

// The counts of the catalogue and its order (EP-001-S19, FR-101, NFR-03), AC-01 to AC-03 on the page. The scenarios are
// tests/Foundry.UnitTest/Catalogue/catalogue-counts.feature; Foundry counts and sorts, so these journeys check that its
// counts are shown in the header, and that the order chosen reaches it. The mock answers 7 APIs
// of 3 teams, Lucas of checkout-team and payments-team owning one; it leaves the order out of its dispatch.
const counts = (page: Page) => catalogue(page).locator('.zone-header .counts');
const sorting = (page: Page) => catalogue(page).getByRole('combobox', { name: 'Sort' });

test.describe('the counts of the catalogue and its order', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S2_Lucas voit combien d\'API et d\'équipes le catalogue tient sous les filtres choisis (AC-01, AC-02)', async ({ page }) => {
    await page.goto('/#catalogue');

    await expect(counts(page)).toHaveText('7 APIs · 3 teams');
    await page.screenshot({ path: 'e2e-captures/catalogue-counts-light.png', fullPage: true });

    await refine(page).click();
    await protocol(page, 'REST').click();

    await expect(counts(page)).toHaveText('4 APIs · 2 teams');
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/catalogue-counts-dark.png', fullPage: true });
  });

  test('S3_Karim trie le catalogue par dernière vérification ou par nom (AC-03)', async ({ page }) => {
    const askedByLastVerification = page.waitForRequest(request => request.url().includes('/api/portal/catalogue?scope=all&sort=verified'));
    await page.goto('/#catalogue');
    await askedByLastVerification;
    await refine(page).click();
    await expect(sorting(page)).toHaveValue('verified');
    await expect(sorting(page).locator('option')).toHaveText(['last verification', 'name']);

    const askedByName = page.waitForRequest(request => request.url().includes('/api/portal/catalogue?scope=all&sort=name'));
    await sorting(page).selectOption('name');

    await askedByName;
    await expect(sorting(page)).toHaveValue('name');
    await expect(listed(page)).toHaveText(EVERY_API);
  });
});

// The status of the contracts side by side and the order by points, under « Qualité ». The scenarios S27 to S30 and S41 are
// tests/Foundry.UnitTest/ContractScores/contract-score.feature; Foundry gives the statuses, the page sorts by them: acme-legacy
// has the best points for the agents, then acme-orders, then acme-payments; the Events APIs have no points, and an API
// without owner is not compared.
test.describe('the status of the contracts under « Qualité »', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test("Karim compare les deux statuts et trie par note pour les agents, les API sans note à la fin (AC-01, AC-02, AC-03)", async ({ page }) => {
    await page.goto('/#quality');

    await expect(compared(page, 'acme-legacy').nth(0)).toHaveText('Agent-native, to confirm · 86%');
    await expect(compared(page, 'acme-legacy').nth(1)).toHaveText('Ready · 84%');
    await expect(quality(page).getByRole('rowheader')).toHaveText(['acme-legacy', 'acme-orders', 'acme-payments', 'orders-events', 'stock-events']);

    await quality(page).getByRole('combobox', { name: 'Sort' }).selectOption('agents');

    await expect(quality(page).getByRole('rowheader')).toHaveText(['acme-legacy', 'acme-orders', 'acme-payments', 'orders-events', 'stock-events']);
    await expect(compared(page, 'orders-events').nth(0)).toHaveText('–');
    await page.screenshot({ path: 'e2e-captures/quality-scores-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/quality-scores-dark.png', fullPage: true });
  });

  test('Karim ouvre depuis une ligne la qualité de cette API, puis revient à la comparaison', async ({ page }) => {
    await page.goto('/#quality');

    await quality(page).getByRole('button', { name: 'acme-payments' }).click();

    await expect(page.getByRole('tab', { name: 'Quality' })).toHaveAttribute('aria-selected', 'true');
    await expect(page.getByText('audit: 2 errors, 5 warnings · audited on 2026-12-09 at 10:20').last()).toBeVisible();
  });
});

// The reliability of the catalogue, under « Qualité » (EP-001-S20, FR-102, FR-104), AC-01 to AC-05 on the page. The scenarios S1, S2, S3
// and S5 are tests/Foundry.UnitTest/Catalogue/catalogue-reliability.feature; Foundry counts the whole catalogue, so this
// journey checks that its counts are shown. The mock answers 2 of the 4 REST
// contracts confronted with traffic, 15 examples replayed, 3 of the 7 APIs with an owner. The acceptance test of S4:
//
//   @AC-04 @edge-case
//   Scenario: S4_Karim ne voit pas la ligne « Agents connectés cette semaine » tant que Foundry ne compte pas les agents
//     Given Foundry ne compte pas les agents qui appellent le serveur MCP du portail
//     When Karim ouvre « Qualité »
//     Then la page ne montre pas la ligne « Agents connectés cette semaine »

test.describe('the reliability of the catalogue', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S2_S3_S4_Karim voit sous « Qualité » jusqu\'où le catalogue est confronté au réel (AC-01 à AC-05)', async ({ page }) => {
    await page.goto('/#quality');

    await expect(quality(page).getByRole('term')).toHaveText(['Contracts confronted with traffic', 'Examples replayed in Microcks', 'APIs with an owner']);
    await expect(quality(page).getByRole('definition')).toHaveText(['2 / 4', '15', '3 / 7']);
    await page.screenshot({ path: 'e2e-captures/catalogue-reliability-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/catalogue-reliability-dark.png', fullPage: true });
  });
});

// The breaking changes and the recent divergences of the catalogue (EP-001-S21, FR-301, FR-102), AC-01 to AC-03 on the page.
// The scenarios are tests/Foundry.UnitTest/Catalogue/catalogue-breaking-changes.feature and catalogue-recent-divergences.feature;
// The card alerts of the breaking change, « Changements » says the rest. Foundry decides which API breaks, which change the line says and which divergences enter the panel, so this journey
// checks that its answer is shown. The mock answers acme-payments v3.0.0 proposed with « reason » now required and 2 other
// changes, and a value of status outside its enum in the answers of GET /orders/{id} of acme-orders, first seen on 2026-12-10.
const recent = (page: Page) => page.locator('#recent-changes');

test.describe('the breaking changes and the recent divergences of the catalogue', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S3_Karim repère dès le catalogue l\'API qui va casser, ce qui change et l\'écart récent (AC-01 à AC-03)', async ({ page }) => {
    await page.goto('/#catalogue');

    await expect(row(page, 'acme-payments').getByRole('button', { name: 'breaking change' })).toBeVisible();
    await expect(row(page, 'acme-orders').getByRole('button')).toHaveCount(1);
    await page.screenshot({ path: 'e2e-captures/catalogue-breaking-changes-light.png', fullPage: true });

    await page.getByRole('navigation', { name: 'Portal' }).getByRole('button', { name: 'Changes' }).click();

    await expect(recent(page).getByRole('listitem')).toHaveText([
      'breakingacme-payments v2.4.1 → v3.0.0 · 1 breaking · 2026-12-09required field reason added to the request, and 2 other changes',
      'divergenceacme-orders · GET /orders/{id} · status: a value outside its enum · 2026-12-10']);
    await page.screenshot({ path: 'e2e-captures/recent-changes-light.png', fullPage: true });

    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await expect(recent(page).getByRole('listitem')).toHaveCount(2);
    await page.screenshot({ path: 'e2e-captures/recent-changes-dark.png', fullPage: true });
  });

  test('Karim va de l\'alerte de la carte aux changements de cette API', async ({ page }) => {
    await page.goto('/#catalogue');

    await row(page, 'acme-payments').getByRole('button', { name: 'breaking change' }).click();

    await expect(page.getByRole('tab', { name: 'Changes', exact: true })).toHaveAttribute('aria-selected', 'true');
    await expect(page.getByRole('heading', { name: 'v2.4.1 → v3.0.0' })).toBeVisible();
  });
});

// The last audit of each API (EP-001-S03, FR-102, NFR-03), AC-01, AC-03, AC-05, AC-06: short under « Qualité », dated on the
// page of its API. The scenarios are tests/Foundry.UnitTest/Catalogue/catalogue-audit-summary.feature; the page writes what
// Foundry kept of each audit and links to no detail. The mock answers acme-payments audited (2 errors, 5 warnings),
// acme-orders failed after a successful audit, acme-legacy never audited, with its English labels only (see above): the
// French wording is checked by src/catalogue/application/quality.test.ts and src/operations/application/operations.test.ts.
test.describe('the last audit of each API', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim voit sous « Qualité » le dernier audit de chaque API, et rien sur les cartes', async ({ page }) => {
    await chooseFrenchAndDark(page);
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);
    await expect(catalogue(page)).not.toContainText(/audit/i);

    await page.goto('/#quality');
    await page.reload();

    await expect(compared(page, 'acme-payments').nth(4)).toHaveText('2 errors');
    await expect(compared(page, 'acme-orders').nth(4)).toHaveText('1 error, last audit failed');
    await expect(compared(page, 'acme-legacy').nth(4)).toHaveText('not audited yet');
    await expect(quality(page).getByRole('link')).toHaveCount(0);
  });
});

// The page of an operation (EP-001-S04, FR-103, FR-105, NFR-03), AC-01 to AC-03 on the page, against the mock of
// e2e/foundry-api.yaml: acme-payments, last verified on 2026-12-09 at 10:40, refunds.create and its four fields. The
// scenarios are tests/Foundry.UnitTest/Catalogue/api-operation-page.feature; the page lets Foundry read the contract, so
// this journey checks that the fields, their types and rules reach the page as Foundry gives them, and that the address
// of the mock is copied whole. The mock serves English labels only (see above): the French types and rules are checked by
// src/operations/application/operations.test.ts.
test.describe('the page of an operation', () => {
  test.use({ timezoneId: 'UTC', permissions: ['clipboard-read', 'clipboard-write'] });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim lit les champs de refunds.create, leur type et les règles du contrat, et copie l\'adresse du mock', async ({ page }) => {
    await page.goto('/#catalogue');
    await row(page, 'acme-payments').getByRole('heading').getByRole('button').click();

    const operations = page.locator('#operations');
    await expect(operations.locator('.sidebar h3')).toHaveText(['paiements', 'remboursements']);
    await expect(operations.locator('.sidebar .line')).toHaveText('payments-team · version 2.3.0');
    await expect(operations.locator('aside .card.api .updated dd')).toHaveText('verified on 2026-12-09 10:40');
    await expect(operations.locator('.sidebar li button')).toHaveText(['POST /payments/{paymentId}/capture', 'POST /refunds']);
    await operations.locator('.sidebar').getByRole('button', { name: 'POST /refunds' }).click();

    await expect(operations.locator('nav.crumbs')).toHaveText('Catalogue › acme-payments › remboursements');
    await expect(operations.locator('header.title h3')).toHaveText('POST /refunds');
    await expect(operations.locator('header.title .name')).toHaveText('refunds.create');
    await expect(operations.locator('.operation .fields tbody tr')).toHaveText([
      /paymentId\s*string\s*required/,
      /amount\s*integer in centimes\s*required · from 1 to 99,999,999/,
      /^Montant à rembourser/,
      /currency\s*string\s*required · one of EUR, USD, GBP/,
      'Default: EUR',
      /reason\s*Deprecated\s*v2.3.0\s*string\s*optional · at most 140 characters/,
      /^Raison du remboursement/
    ]);
    // FR-103: the fields of the request carry no value of an example; the examples show theirs in their tabs (EP-001-S22).
    await expect(operations.locator('.operation .fields')).not.toContainText('pay_31Fz9c');

    await operations.locator('.mock').getByRole('button', { name: 'Copy' }).click();
    await expect(operations.locator('.mock .copied')).toHaveText('Copied');
    expect(await page.evaluate(() => navigator.clipboard.readText())).toBe('https://microcks.acme.internal/rest/acme-payments/2.3.0');
    await page.screenshot({ path: 'e2e-captures/operation-page-light.png', fullPage: true });
  });

  // EP-002-S01 (FR-206, AC-01, AC-maquette): « Copy the context for an agent », in the dark card « For your AI agent » of the
  // right column, puts in the clipboard the Markdown Foundry writes for the
  // operation, as its address answers it (here the mock of e2e/foundry-api.yaml), then says so.
  test('S6_Karim copie d\'un clic le contexte de refunds.create pour son agent', async ({ page }) => {
    await page.goto('/#catalogue');
    await row(page, 'acme-payments').getByRole('heading').getByRole('button').click();
    const operations = page.locator('#operations');
    await operations.locator('.sidebar').getByRole('button', { name: 'POST /refunds' }).click();

    const agent = operations.locator('aside .card.agent');
    await expect(agent.locator('h4')).toHaveText('For your AI agent');
    await expect(agent.locator('.what')).toHaveText('This operation, its rules, its verified examples and the address of the mock, in a format your agent reads directly');
    await agent.getByRole('button', { name: 'Copy the context for an agent' }).click();

    await expect(agent.locator('.copied')).toHaveText('Context copied');
    const answered = await (await page.request.get(`${process.env.FOUNDRY_MOCK_ENDPOINT}/api/portal/apis/acme-payments/operations/refunds.create/context.md`)).text();
    const copied = await page.evaluate(() => navigator.clipboard.readText());
    expect(copied).toBe(answered);
    expect(copied).toContain('Type: integer in centimes');
  });
});

// What a contract says of an API and of an operation (EP-001-S18, FR-102, FR-103), AC-01 to AC-03 in a real browser. The
// scenarios are tests/Foundry.UnitTest/Catalogue/api-descriptions.feature; this journey checks that the mock's answer
// reaches the card of the catalogue and the page of an operation, as text, and that an API whose contract says nothing
// shows no line, in both themes of the standalone page.
test.describe('the description of an API and of an operation', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const theme of ['paper', 'deep-ink'] as const) {
    test(`S1_S2_S4_Karim lit la description d'acme-payments et de refunds.create, et rien sur acme-legacy (${theme})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.goto('/#catalogue');
      await expect(row(page, 'acme-payments').locator('.description')).toHaveText('Paiements, remboursements et moyens de paiement des clients.');
      await expect(row(page, 'acme-legacy').locator('.description')).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/descriptions-catalogue-${theme}.png`, fullPage: true });

      await row(page, 'acme-payments').getByRole('heading').getByRole('button').click();
      const operations = page.locator('#operations');
      await operations.locator('.sidebar').getByRole('button', { name: 'POST /refunds' }).click();
      await expect(operations.locator('header.title + p.description')).toHaveText(
        'Rembourse tout ou partie d\'un paiement capturé. Le montant cumulé des remboursements ne peut pas dépasser le montant du paiement.');
      await page.screenshot({ path: `e2e-captures/descriptions-operation-${theme}.png`, fullPage: true });
    });
  }
});

// The calls of recette traffic of each field on the page of an operation (EP-001-S11, FR-103, NFR-02, NFR-03), AC-01
// and AC-03 on the page. The scenarios are tests/Foundry.UnitTest/Catalogue/operation-traffic.feature; Foundry counts the
// calls and dates them, so this journey checks that its answer reaches the card and the column « Seen in traffic »: the
// mock answers acme-payments with one of its two operations observed, and refunds.create called 1,284 times, counted on
// 2026-12-09 at 08:30, two hours ago, with its English labels only: the French wording, the singular and « ancienne »
// are checked by src/operations/application/operations.test.ts.
test.describe('the calls of recette traffic of each field of an operation', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S3_Karim voit pour chaque champ de refunds.create le nombre d\'appels de recette où il apparaît, sur le total, daté', async ({ page }) => {
    await page.goto('/#catalogue');
    await row(page, 'acme-payments').getByRole('heading').getByRole('button').click();

    const operations = page.locator('#operations');
    await expect(operations.locator('aside .card.api .traffic dd')).toHaveText('1 operation observed of 2 · counts of 2026-12-09 08:30 · seen 2 h ago');
    await operations.locator('.sidebar').getByRole('button', { name: 'POST /refunds' }).click();

    const operation = operations.locator('.operation');
    await expect(operation.locator('p.traffic')).toHaveText('1,284 calls observed · counts of 2026-12-09 08:30 · seen 2 h ago');
    await expect(operation.locator('.fields thead th').last()).toHaveText('Seen in traffic');
    await expect(operation.locator('tbody td.seen')).toHaveText(['1,284 of 1,284 calls', '1,284 of 1,284 calls', '0 of 1,284 calls', '1,102 of 1,284 calls']);
  });
});

// The services seen calling an operation in the recette traffic (EP-003-S01, FR-303, NFR-02, NFR-03), AC-01 and AC-03 on
// the page. The scenarios are tests/Foundry.UnitTest/Catalogue/operation-consumers.feature; Foundry names the callers,
// counts their calls and dates them, so this journey checks that its answer reaches the card « Consumers seen in traffic »:
// the mock answers refunds.create called by checkout-service 972 times and orders-service 272 times, 40 calls of no named
// caller, counted on 2026-12-09 at 08:30, with its English labels only: the French wording, « aucun consommateur vu dans le
// trafic » and « ancienne » are checked by src/operations/application/operations.test.ts.
test.describe('the services seen calling an operation in the recette traffic', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S3_Inès voit les services consommateurs de refunds.create, puis les appels sans appelant nommé, datés', async ({ page }) => {
    await page.goto('/#catalogue');
    await row(page, 'acme-payments').getByRole('heading').getByRole('button').click();
    const operations = page.locator('#operations');
    await operations.locator('.sidebar').getByRole('button', { name: 'POST /refunds' }).click();

    const consumers = operations.locator('.operation .consumers');
    await expect(consumers.locator('h4')).toHaveText('Consumers seen in traffic');
    await expect(consumers.locator('li')).toHaveText(['checkout-service · 972 calls', 'orders-service · 272 calls', 'unidentified caller · 40 calls']);
    await expect(consumers.locator('p.seen')).toHaveText('seen on 2026-12-09 at 08:30');
  });
});

// The examples reviewed and delivered of an operation and their count by API (EP-001-S07, FR-102, FR-104, NFR-02), AC-01,
// AC-03 and AC-04 on the page. The scenarios are tests/Foundry.UnitTest/Catalogue/catalogue-reviewed-examples.feature;
// Foundry counts and sorts the examples, so this journey checks that its answer reaches the page: the mock
// answers acme-orders with 5 examples reviewed and delivered, none replayed in Microcks, the last delivered on 2026-12-07,
// and orders.create with those five reviewed examples and one the team's rule accepted, with its English labels only: the
// French wording is checked by src/catalogue/application/catalogue.test.ts and src/operations/application/operations.test.ts.
test.describe('the reviewed and delivered examples of an operation and their count by API', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S3_S4_Claire voit les exemples relus de orders.create, à part celui de la règle automatique, jamais « vérifié »', async ({ page }) => {
    await page.goto('/#catalogue');
    await row(page, 'acme-orders').getByRole('heading').getByRole('button').click();

    const operations = page.locator('#operations');
    await operations.locator('.sidebar').getByRole('button', { name: 'POST /orders' }).click();

    const examples = operations.locator('section.examples');
    await expect(examples.getByRole('tab').first()).toBeVisible();
    const reviewed = await reviewedExamples(examples);
    expect(reviewed.map(example => example.tab)).toEqual(['commande-standard', 'quantite-nulle · 422', 'commande-express', 'article-inconnu · 422', 'commande-multiple']);
    expect(reviewed.map(example => example.facts.kind)).toEqual(['nominal', 'error 422', 'nominal', 'error 422', 'nominal']);
    expect(reviewed.map(example => example.facts.provenance)).toEqual(
      ['provenance: dictionary', 'provenance: technique', 'provenance: dictionary', 'provenance: technique', 'provenance: dictionary']);
    expect(reviewed.map(example => example.facts.standing)).toEqual(Array(5).fill('reviewed and delivered'));
    expect(reviewed.map(example => example.facts.by)).toEqual(Array(5).fill('reviewed by Inès Garnier on 2026-12-07'));
    await expect(examples.locator('ul.automatic li .name')).toHaveText(['commande-partielle']);
    await expect(examples.locator('ul.automatic li .standing')).toHaveText(['accepted by the automatic rule, not reviewed']);
    await expect(examples.locator('ul.automatic li')).not.toContainText('reviewed by');
    await expect(examples).not.toContainText(/verified/i);
  });
});

// The examples verified in Microcks (EP-001-S13, FR-102, FR-104): counted under « Qualité », then on the page of its operations.
// The scenarios are tests/Foundry.UnitTest/Catalogue/catalogue-verified-examples.feature; Foundry decides which example is
// verified, reviewed by a person and its last test in Microcks passed, and counts them: this journey checks that its answer
// reaches « Qualité », then the page. The mock answers acme-payments with 3 verified examples, the most recent tested on
// 2026-12-08, and orders-events, an Events API, with 12; refunds.create with 3 of its 5 reviewed examples verified, one whose
// last test failed and one never replayed, and its example of the team's rule replayed; payments.capture with its 2 reviewed
// examples verified. English labels only: the French wording is checked by src/catalogue/application/catalogue.test.ts and
// src/operations/application/operations.test.ts.
test.describe('the examples verified in Microcks, under « Qualité » then on the page of its operations', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S2_S3_S4_S5_S6_S7_Claire lit le compte des exemples vérifiés sous « Qualité », puis chaque exemple rejoué dans Microcks sur la page de ses opérations', async ({ page }) => {
    // AC-02: under « Qualité », the count of the verified examples, else of those only reviewed.
    await page.goto('/#quality');
    await expect(compared(page, 'acme-payments').nth(3)).toHaveText('3 verified');
    await expect(compared(page, 'orders-events').nth(3)).toHaveText('12 verified');
    await expect(compared(page, 'acme-orders').nth(3)).toHaveText('5 reviewed');
    await page.goto('/#catalogue');
    await page.reload();
    await row(page, 'acme-payments').getByRole('heading').getByRole('button').click();

    const operations = page.locator('#operations');
    await operations.locator('.sidebar').getByRole('button', { name: 'POST /refunds' }).click();
    const examples = operations.locator('section.examples');
    // Not every reviewed example is verified: the title stays, with how many are.
    await expect(examples.locator('h4')).toHaveText('Reviewed and delivered examples');
    await expect(examples.locator('.subtitle')).toHaveText('3 of 5 verified in Microcks');
    // AC-01, AC-03, AC-04: verified with its badge and the day of its last test; reviewed, its last test failed; never replayed.
    await expect(examples.getByRole('tab').first()).toBeVisible();
    const reviewed = await reviewedExamples(examples);
    expect(reviewed.map(example => example.facts.standing)).toEqual(
      ['verified', 'reviewed and delivered · last test failed on 2026-12-09', 'verified', 'reviewed and delivered', 'verified']);
    const verified = reviewed.filter(example => example.facts.standing === 'verified');
    expect(verified.map(example => example.tab)).toEqual(['remboursement-total', 'remboursement-nominal', 'remboursement-en-dollars']);
    expect(verified.map(example => example.facts.badge)).toEqual(Array(3).fill('✓ Replayed in Microcks'));
    expect(verified.map(example => example.facts.replayed)).toEqual(Array(3).fill('Replayed in Microcks on 2026-12-09'));
    expect(reviewed.filter(example => example.facts.standing !== 'verified').flatMap(example => [example.facts.badge, example.facts.replayed]))
      .toEqual([undefined, undefined, undefined, undefined]);
    // AC-05: the example of the team's rule replayed with success, never verified.
    await expect(examples.locator('ul.automatic li .standing')).toHaveText(['accepted by the automatic rule, not reviewed · replayed in Microcks']);
    await expect(examples.locator('ul.automatic li .badge')).toHaveCount(0);

    // AC-maquette-2: every reviewed example of payments.capture verified, the card titled « Verified examples ».
    await operations.locator('.sidebar').getByRole('button', { name: 'POST /payments/{paymentId}/capture' }).click();
    await expect(examples.locator('h4')).toHaveText('Verified examples');
    await expect(examples.locator('.subtitle')).toHaveText('2 examples · each replayed in Microcks');
    await expect(examples.getByRole('tab').first()).toBeVisible();
    const capture = await reviewedExamples(examples);
    expect(capture.map(example => example.facts.badge)).toEqual(['✓ Replayed in Microcks', '✓ Replayed in Microcks']);
    expect(capture.map(example => example.facts.replayed)).toEqual(['Replayed in Microcks on 2026-12-08', 'Replayed in Microcks on 2026-12-07']);
    await page.screenshot({ path: 'e2e-captures/verified-examples-light.png', fullPage: true });
  });
});

// The APIs without contract of the catalogue and their proposed contract (EP-001-S15, FR-101, FR-107, NFR-02), AC-01 to
// AC-04 on the page. The scenarios are tests/Foundry.UnitTest/Catalogue/catalogue-without-contract.feature; the state
// filter is Foundry's, so these journeys check that the state chosen reaches it and that its answer is shown. The mock
// answers « Sans contrat » with label-printer (rejected), loyalty-points (in review) and stock-sync (accepted), « Contrat
// proposé » with the last two, and the proposed contract of loyalty-points, with its English labels only: the French
// wording is checked by src/catalogue/application/catalogue.test.ts and useCatalogueViewModel.test.ts.
const states = (page: Page) => catalogue(page).getByRole('group', { name: 'State', exact: true }).getByRole('button');
const stateFilter = (page: Page, name: string) => states(page).filter({ hasText: new RegExp(`^${name}$`) });
const proposal = (page: Page, name: string) => row(page, name).getByRole('heading').getByRole('button');
const proposedContract = (page: Page) => page.locator('#proposed-contract');

test.describe('the APIs without contract and their proposed contract', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('Karim retrouve sous « Contrat proposé » les API en revue ou acceptées, et ouvre le contrat proposé non vérifié de loyalty-points (AC-01, AC-03)', async ({ page }) => {
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);
    await refine(page).click();
    await expect(states(page)).toHaveText(['Without contract', 'Proposed contract', 'With divergences']);

    await stateFilter(page, 'Proposed contract').click();

    await expect(listed(page)).toHaveText(['loyalty-points', 'stock-sync']);
    await expect(row(page, 'loyalty-points').locator('.owner')).toHaveText('loyalty-team');
    await expect(row(page, 'loyalty-points').locator('.version')).toHaveText('without contract');
    await expect(proposal(page, 'loyalty-points')).toHaveAttribute('title', 'Proposed contract of loyalty-points');
    await page.screenshot({ path: 'e2e-captures/catalogue-proposed-light.png', fullPage: true });

    await proposal(page, 'loyalty-points').click();

    await expect(catalogue(page)).toHaveCount(0);
    await expect(proposedContract(page).locator('h2')).toHaveText('loyalty-points');
    await expect(proposedContract(page).locator('.unverified')).toHaveText('proposed · not verified');
    await expect(proposedContract(page).locator('dl.facts dd')).toHaveText(['v0.1.0', 'loyalty-team', 'proposed contract: in review since 2026-12-04']);
    await expect(proposedContract(page).locator('article h3')).toHaveText(['POST /points']);
    await expect(proposedContract(page).locator('tbody th')).toHaveText(['customerId', 'points', 'balance']);
    await expect(proposedContract(page).locator('tbody td.types')).toHaveText(['string', 'integer', 'integer']);
    await page.screenshot({ path: 'e2e-captures/proposed-contract-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/proposed-contract-dark.png', fullPage: true });

    await proposedContract(page).locator('nav.crumbs button').click();
    await expect(catalogue(page)).toBeVisible();
  });

  test('Karim retrouve sous « Sans contrat » les trois API sans contrat, sans la raison du rejet de label-printer (AC-02, AC-04)', async ({ page }) => {
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);

    await refine(page).click();
    await stateFilter(page, 'Without contract').click();

    await expect(listed(page)).toHaveText(['label-printer', 'loyalty-points', 'stock-sync']);
    await expect(row(page, 'label-printer')).not.toContainText('dépôt interne');
    await stateFilter(page, 'Without contract').click();
    await expect(listed(page)).toHaveText(EVERY_API);
  });
});

// The contract / traffic divergences of each API under « Qualité » and the state filter of the catalogue « avec écarts »
// (EP-001-S10, FR-101, FR-102, NFR-02, NFR-03), AC-01 to AC-05, AC-07 and AC-08 on the page. The scenarios are
// tests/Foundry.UnitTest/Catalogue/catalogue-traffic-divergences.feature; Foundry counts, dates and filters, the page
// writes its answer and hands it the state chosen. The mock answers acme-payments without divergence checked 2 hours ago,
// acme-orders with 1 breaking and 3 non-breaking, 1 of them accepted, 40 minutes ago, acme-geo
// without owner, so not compared, acme-legacy without traffic observed, and under « avec écarts » acme-orders alone, with its English
// labels only (see above): the French wording is checked by src/catalogue/application/quality.test.ts.
test.describe('the contract / traffic divergences of each API', () => {
  test.use({ timezoneId: 'UTC' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S2_S3_S5_Karim compare sous « Qualité » les écarts comptés, jamais un verdict ni une valeur observée', async ({ page }) => {
    await page.goto('/#quality');

    await expect(compared(page, 'acme-payments').nth(2)).toHaveText('0');
    await expect(compared(page, 'acme-orders').nth(2)).toHaveText('4, 1 of them accepted');
    await expect(compared(page, 'acme-legacy').nth(2)).toHaveText('no traffic observed');
    await expect(quality(page)).not.toContainText(/conform/i);
  });

  test('S6_S7_S8_Karim ne garde sous « avec écarts » que les API qui ont un écart non accepté, et cumule les filtres', async ({ page }) => {
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);
    await refine(page).click();
    await expect(states(page)).toHaveText(['Without contract', 'Proposed contract', 'With divergences']);

    await stateFilter(page, 'With divergences').click();

    await expect(listed(page)).toHaveText(['acme-orders']);
    await scope(page, 'No owner').check();
    await expect(catalogue(page).locator('.empty')).toHaveText('No API matches these filters.');
    await scope(page, 'All').check();
    await expect(listed(page)).toHaveText(['acme-orders']);
    await stateFilter(page, 'With divergences').click();
    await expect(listed(page)).toHaveText(EVERY_API);
  });
});

// The search of an API, an operation or a field in the catalogue (EP-001-S05, FR-106), AC-02 on the page. The scenarios
// are tests/Foundry.UnitTest/Catalogue/catalogue-search.feature; Foundry finds, ranks and counts, the page writes what it
// answered, before the APIs of Microcks, and opens the page of the name chosen. The mock answers « refund » with
// a skill of the agent of acme-payments, refunds.create and its field reason, with its English labels only (see above).
test.describe('the search of the catalogue', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S2_Karim cherche « refund » dans la barre du haut et va droit à la page de refunds.create (AC-02)', async ({ page }) => {
    await page.goto('/');
    const search = page.getByRole('search').getByRole('combobox');

    await search.fill('refund');

    const results = page.locator('#search-results').getByRole('option');
    await expect(results).toHaveText([
      'Refund a payment · acme-payments Skill', 'refunds.create · acme-payments Operation', 'reason in refunds.create · acme-payments Field', 'Acme Refunds API 1.2.0 API in Microcks'
    ]);
    await results.nth(1).click();

    const operations = page.locator('#operations');
    await expect(operations.locator('nav.crumbs')).toHaveText('Catalogue › acme-payments › remboursements');
    await expect(operations.getByRole('region', { name: 'Request fields' }).getByRole('row', { name: /required|optional/ })).toHaveCount(4);
  });
});

// The Events (AsyncAPI) and GraphQL APIs of the catalogue (EP-001-S16, FR-101, FR-102), AC-01 to AC-04 and Q1 on the page.
// The scenarios are tests/Foundry.UnitTest/Catalogue/catalogue-protocols.feature; the page writes the protocol Foundry
// gives each API under its label, and the audit and the divergences of a REST API only. The mock answers
// orders-events (Events, logistics-team), catalog-graph (GraphQL, without owner) and stock-events (Events, unknown owner) beside
// the REST APIs, with its English labels only (see above): « Événements » is checked by
// src/catalogue/application/catalogue.test.ts and useCatalogueViewModel.test.ts.
const cardText = (page: Page, name: string) =>
  row(page, name).locator('h3, .protocol, .owner, .version').allInnerTexts().then(cells => cells.join(' · '));

test.describe('the Events and GraphQL APIs of the catalogue', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim trouve les API Événements et GraphQL avec leur protocole, leur équipe et leur version (AC-01, AC-02, AC-04)', async ({ page }) => {
    await page.goto('/#catalogue');

    await expect(listed(page)).toHaveText(EVERY_API);
    await expect.poll(() => cardText(page, 'orders-events')).toBe('orders-events · Events · logistics-team · v1.2.0');
    await expect.poll(() => cardText(page, 'catalog-graph')).toBe('catalog-graph · GraphQL · No owner · v3.0.0');
    await expect.poll(() => cardText(page, 'stock-events')).toBe('stock-events · Events · Unknown owner · v0.9.0');
    await expect.poll(() => cardText(page, 'acme-payments')).toBe('acme-payments · REST · payments-team · v2.3.0');
    await page.screenshot({ path: 'e2e-captures/catalogue-protocols-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/catalogue-protocols-dark.png', fullPage: true });
  });

  test('S3_Karim filtre le catalogue sur GraphQL, le filtre protocole proposant Événements, GraphQL et gRPC à côté de REST (AC-03)', async ({ page }) => {
    await page.goto('/#catalogue');
    await refine(page).click();
    await expect(protocols(page)).toHaveText(EVERY_PROTOCOL);

    await protocol(page, 'GraphQL').click();

    await expect(listed(page)).toHaveText(['catalog-graph', 'films-graph']);
    await expect(protocol(page, 'GraphQL')).toHaveAttribute('aria-pressed', 'true');
    await expect(protocols(page)).toHaveText(EVERY_PROTOCOL);
  });
});

// An API without owner is seen by four facts (A4.2, FR-102), AC-01 and AC-02 on the page. The scenarios are
// tests/Foundry.UnitTest/ApisWithoutOwner/apis-without-owner.feature; Foundry keeps the detail for itself, so these journeys
// check that the card and the page write the four facts and offer nothing else. The mock answers acme-geo without owner.
test.describe('an API without owner', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('AC-01: the card of an API without owner says its name, protocol, version and that no team owns it', async ({ page }) => {
    await page.goto('/#catalogue');

    const card = row(page, 'acme-geo');
    await expect.poll(() => cardText(page, 'acme-geo')).toBe('acme-geo · REST · No owner · v1.3.0');
    await expect(card.locator('p.description')).toHaveCount(0);
    await expect(card.getByRole('button')).toHaveCount(1);
  });

  test('AC-02: Karim opens an API without owner and reads that it has none, with no tab and only the claim to make', async ({ page }) => {
    await page.goto('/#catalogue');
    await catalogue(page).getByRole('button', { name: 'acme-geo', exact: true }).click();

    const opened = page.getByRole('region', { name: 'acme-geo' });
    await expect(opened.getByRole('heading', { name: 'This API has no owner' })).toBeVisible();
    await expect(opened.locator('#api-header .chip')).toHaveText(['REST', 'No owner', 'v1.3.0']);
    await expect(opened).toContainText('imported on 2026-12-09');
    await expect(opened.getByRole('tab')).toHaveCount(0);
    await expect(opened.getByRole('button')).toHaveText(['Catalogue', 'Claim']);
  });
});
