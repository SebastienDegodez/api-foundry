import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { signIn, startSignedInPage, type SignedInPage } from './signedInPage';

// The top bar of the standalone portal (EP-001-S17, #668, FR-106, FR-206), against the Microcks mock of
// e2e/foundry-api.yaml: AC-01 to AC-03 in a real browser. The web UI has no Gherkin runner: these journeys are the
// acceptance tests of the scenarios below.
//
//   @AC-01 @visual @happy-path
//   Scenario: S1_Karim ouvre le catalogue sous la barre du haut du portail, avec son avatar
//     Given Karim connecté au portail autonome
//     When il ouvre le catalogue
//     Then la barre du haut montre le logo API Foundry, « Portail », « Catalogue » surligné, « Changements », « Pour les agents », la recherche et son avatar
//     And le menu latéral des écrans d'outillage n'est pas affiché sur les pages du portail
//
//   @AC-02 @happy-path
//   Scenario: S2_Karim tape « / » sur une page du portail et le curseur va dans la recherche du catalogue
//     Given une page du portail, le curseur hors d'un champ
//     When Karim tape « / »
//     Then le curseur est dans la recherche du catalogue
//
//   @AC-03 @visual @happy-path
//   Scenario: S3_Karim ouvre la page d'une opération depuis le catalogue et « Catalogue » reste surligné
//     Given la page d'une opération ouverte depuis le catalogue
//     When Karim regarde la barre du haut
//     Then « Catalogue » est surligné
//
// « Pour les agents » leads to the page of EP-002 (#548), which does not exist yet: the story lets the entry stay out until
// then, so the bar shows « Catalogue » and « Changements » alone. The mock serves English labels only: « Portal »,
// « Catalogue », « Changes ». Karim signs in on a real Keycloak (signedInPage.ts) as the fictitious user karim, Karim
// Alaoui: his avatar shows his initials, « KA ». The captures go to e2e-captures/, in Paper and Deep Ink.

const PORT = 4175;
const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

const chooseTheme = (page: Page, theme: string) =>
  page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);

const topBar = (page: Page) => page.locator('microcks-foundry header.top-bar');
const portalEntries = (page: Page) => topBar(page).getByRole('navigation', { name: 'Portal' }).getByRole('button');
const toolingMenu = (page: Page) => page.getByRole('navigation', { name: 'Screens' });
const catalogue = (page: Page) => page.locator('#catalogue');
const operations = (page: Page) => page.locator('#operations');
const card = (page: Page, name: string) =>
  catalogue(page).locator('.api-card', { has: page.locator('h3', { hasText: new RegExp(`^${name}$`) }) });

test.describe('the top bar of the portal, signed in', () => {
  test.describe.configure({ mode: 'serial' });
  let signedIn: SignedInPage;

  test.beforeAll(async () => {
    test.setTimeout(240_000);
    signedIn = await startSignedInPage(PORT);
  });

  test.afterAll(async () => {
    await signedIn?.stop();
  });

  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`S1_Karim ouvre le catalogue sous la barre du haut du portail, avec son avatar (${name})`, async ({ page }) => {
      await chooseTheme(page, theme);

      await signIn(page, signedIn, `${signedIn.url}/#catalogue`, 'karim', 'karim-password');

      await expect(catalogue(page)).toBeVisible();
      await expect(topBar(page).getByRole('img', { name: 'API Foundry' })).toBeVisible();
      await expect(topBar(page).locator('.portal-name')).toHaveText('Portal');
      await expect(portalEntries(page)).toHaveText(['Catalogue', 'Changes']);
      await expect(portalEntries(page).filter({ hasText: 'Catalogue' })).toHaveAttribute('aria-current', 'page');
      await expect(portalEntries(page).filter({ hasText: 'Changes' })).not.toHaveAttribute('aria-current', /.*/);
      await expect(topBar(page).getByRole('combobox', { name: 'Search' })).toBeVisible();
      await expect(topBar(page).locator('.search kbd')).toHaveText('/');
      await expect(page.locator('#avatar')).toHaveText('KA');
      await expect(page.locator('#avatar')).toHaveAttribute('title', 'Karim Alaoui');
      await expect(page.locator('#language')).toBeVisible();
      await expect(page.locator('#theme')).toBeVisible();
      await expect(page.locator('html')).toHaveAttribute('data-theme', theme);
      await expect(toolingMenu(page)).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/portal-catalogue-${name}.png`, fullPage: true });
    });
  }
});

test.describe('the top bar of the portal', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S2_Karim tape « / » sur une page du portail et le curseur va dans la recherche du catalogue', async ({ page }) => {
    await page.goto('/#catalogue');
    await expect(catalogue(page)).toBeVisible();
    await page.locator('#catalogue-title').click();

    await page.keyboard.press('/');

    const search = topBar(page).getByRole('combobox', { name: 'Search' });
    await expect(search).toBeFocused();
    await expect(search).toHaveValue('');
    // He types « refund » and opens refunds.create.
    await page.keyboard.type('refund');
    await page.getByRole('option', { name: /refunds\.create · acme-payments/ }).first().click();
    await expect(operations(page).locator('header.title .name')).toHaveText('refunds.create');
  });

  for (const { theme, name } of THEMES) {
    test(`S3_Karim ouvre la page d'une opération depuis le catalogue et « Catalogue » reste surligné (${name})`, async ({ page }) => {
      await chooseTheme(page, theme);
      await page.goto('/#catalogue');
      await card(page, 'acme-payments').locator('button.operations').click();
      await operations(page).locator('.sidebar').getByRole('button', { name: 'POST /refunds' }).click();
      await expect(operations(page).locator('header.title .name')).toHaveText('refunds.create');

      await expect(portalEntries(page).filter({ hasText: 'Catalogue' })).toHaveAttribute('aria-current', 'page');
      await expect(portalEntries(page).filter({ hasText: 'Changes' })).not.toHaveAttribute('aria-current', /.*/);
      await expect(toolingMenu(page)).toHaveCount(0);
      await expect(page.locator('html')).toHaveAttribute('data-theme', theme);
      await page.screenshot({ path: `e2e-captures/portal-operation-${name}.png`, fullPage: true });
    });
  }
});
