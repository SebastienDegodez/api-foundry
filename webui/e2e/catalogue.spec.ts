import { expect, test, type Page } from '@playwright/test';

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
const EVERY_API = ['acme-geo', 'acme-legacy', 'acme-orders', 'acme-payments'];

const listed = (page: Page) => catalogue(page).locator('tbody th');
const scope = (page: Page, name: string) => catalogue(page).getByRole('radio', { name, exact: true });
const protocol = (page: Page) => catalogue(page).getByRole('combobox', { name: 'Protocol' });
const verification = (page: Page) => catalogue(page).locator('.zone-header .verified');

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

  test('S2_Karim cumule « Communes » et le filtre protocole, qui ne propose que REST (AC-02)', async ({ page }) => {
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);
    await expect(protocol(page).locator('option')).toHaveText(['Every protocol', 'REST']);

    await scope(page, 'Common').check();
    await expect(listed(page)).toHaveText(['acme-geo']);
    await protocol(page).selectOption('REST');
    await expect(listed(page)).toHaveText(['acme-geo']);
    await scope(page, 'All').check();
    await expect(listed(page)).toHaveText(EVERY_API);
    await expect(protocol(page)).toHaveValue('REST');
    await expect(protocol(page).locator('option')).toHaveText(['Every protocol', 'REST']);
    await page.screenshot({ path: 'e2e-captures/catalogue-filters-light.png', fullPage: true });
  });

  test('S3_Karim voit sur la page de quand date la dernière vérification du catalogue (AC-03)', async ({ page }) => {
    await page.goto('/#catalogue');

    await expect(verification(page)).toHaveText('verified 8 min ago');
    await expect(verification(page)).not.toHaveClass(/stale/);
  });

  test('S4_Karim garde les dernières API vérifiées, Microcks arrêté, ancienne au-delà de 7 jours seulement (AC-04)', async ({ page }) => {
    await openedLater(page, 7 * MINUTES_A_DAY, false);
    await page.goto('/#catalogue');
    await expect(listed(page)).toHaveText(EVERY_API);
    await expect(verification(page)).toHaveText('verified 7 d ago');
    await expect(verification(page)).not.toHaveClass(/stale/);

    await page.unrouteAll();
    await openedLater(page, 7 * MINUTES_A_DAY + 60, true);
    await page.reload();

    await expect(listed(page)).toHaveText(EVERY_API);
    await expect(verification(page)).toHaveText('stale · verified 7 d 1 h ago');
    await expect(verification(page)).toHaveClass(/stale/);
    await page.screenshot({ path: 'e2e-captures/catalogue-stale-light.png', fullPage: true });
    await page.locator('#theme').click();
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/catalogue-stale-dark.png', fullPage: true });
  });
});
