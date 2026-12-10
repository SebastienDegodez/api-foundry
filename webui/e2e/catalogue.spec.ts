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
