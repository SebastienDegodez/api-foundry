import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The operations of a GraphQL API (FR-101, FR-103, FR-105) in a real browser, against the Microcks mock of e2e/foundry-api.yaml. The
// scenarios are tests/Foundry.UnitTest/GraphQlOperations/graphql-operation.feature; this journey checks that the answer of the mock
// reaches the page, in both themes. The mock serves English labels only.
//
//   @AC-01 @walking-skeleton
//   Scenario: S1_Les requêtes et les modifications sont dans deux groupes, avec leur description
//   @AC-02
//   Scenario: S3_Karim lit les arguments d'une requête, puis les champs de son résultat
//   @AC-02
//   Scenario: S5_Les champs d'un type d'entrée se lisent comme le corps d'une requête REST
//   @AC-03
//   Scenario: S7_Karim choisit le type à lire d'une union
//   @AC-04
//   Scenario: S9_Karim copie une requête valide, avec ses variables
//   @AC-06
//   Scenario: S16_Une opération que Microcks sert et que le schéma ne décrit pas se dit

const openApi = async (page: Page) => {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: /^Filter and sort/ }).click();
  await page.getByRole('group', { name: 'Protocol', exact: true }).getByRole('button', { name: 'GraphQL' }).click();
  await page.getByRole('button', { name: 'films-graph', exact: true }).click();
};

const open = async (page: Page, operation: string) => {
  await openApi(page);
  await page.getByRole('navigation', { name: /films-graph/ }).getByRole('button', { name: operation }).click();
  await expect(page.getByRole('heading', { name: operation })).toBeVisible();
};

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the operations of a GraphQL API', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_S2_Les requêtes et les modifications sont dans deux groupes, et les abonnements à part (AC-01)', async ({ page }) => {
    await openApi(page);

    const menu = page.getByRole('navigation', { name: /films-graph/ });
    await expect(menu.getByRole('heading', { level: 3 })).toHaveText(['Queries', 'Mutations']);
    await expect(page.getByRole('region', { name: 'Queries' }).getByRole('listitem')).toHaveText([
      /^allFilms\s*deprecated\s*Tous les films du catalogue$/, /^film\s*Un film, par son identifiant$/, 'search', 'node', 'legacyStats'
    ]);
    await expect(page.getByRole('region', { name: 'Mutations' }).getByRole('listitem')).toHaveText([/^addReview\s*Ajoute un avis à un film$/]);
    const subscriptions = page.getByRole('region', { name: 'Subscriptions' });
    await expect(subscriptions).toContainText('Microcks does not simulate them');
    await expect(subscriptions.getByRole('listitem')).toHaveText(['reviewAdded']);
    await expect(page.getByRole('link', { name: 'Download the contract' })).toHaveAttribute('href', /\/api\/portal\/apis\/films-graph\/contract$/);
    await capture(page, 'graphql-operations');

    await page.getByRole('region', { name: 'Queries' }).getByRole('button', { name: 'film', exact: true }).click();
    await expect(page.getByRole('heading', { name: 'QUERY film' })).toBeVisible();
  });

  test('S3_S6_Karim lit les arguments, puis les champs du résultat, arrêtés à la boucle (AC-02, AC-03)', async ({ page }) => {
    await open(page, 'QUERY film');

    await expect(page.getByText('Un film, par son identifiant')).toBeVisible();
    await expect(page.getByRole('table', { name: 'What you send' }).getByRole('row', { name: /^id/ })).toHaveText(/String\s*may be null/);
    const fields = page.getByRole('table', { name: 'Fields of Film' });
    await expect(fields.getByRole('rowheader')).toHaveText([
      'id', 'title', /^rating/, 'kind', 'director', 'director.id', 'director.name', 'director.films', 'reviews', 'reviews[].stars', 'reviews[].comment'
    ]);
    await expect(fields).toContainText('one of: FILM, DIRECTOR, SERIES (deprecated)');
    await expect(fields).toContainText('Kind: Le genre d\'une œuvre du catalogue');
    await expect(fields).toContainText('FILM: Un long métrage');
    await expect(fields).toContainText('Deprecated: lisez reviews');
    await expect(page.getByRole('region', { name: 'What you receive' }).getByRole('radio')).toHaveCount(0);
    await expect(page.getByRole('link', { name: 'Open in Microcks' })).toHaveAttribute('href', /films-graph:1\.0\.0\?operation=film$/);
    await capture(page, 'graphql-operation');
  });

  test('S5_Les champs d\'un type d\'entrée se lisent sous leur argument (AC-02)', async ({ page }) => {
    await open(page, 'MUTATION addReview');

    await expect(page.getByRole('table', { name: 'What you send' }).getByRole('rowheader')).toHaveText(['filmId', 'review', 'review.stars', 'review.comment', 'review.tags']);
  });

  test('S7_Karim choisit le type à lire d\'une union (AC-03)', async ({ page }) => {
    await open(page, 'QUERY search');

    const choice = page.getByRole('group', { name: 'Type to read' });
    await expect(choice.getByRole('radio', { name: 'Film' })).toBeChecked();
    await choice.getByRole('radio', { name: 'Film' }).press('ArrowRight');
    await expect(choice.getByRole('radio', { name: 'Director' })).toBeChecked();
    await expect(page.getByRole('table', { name: 'Fields of Director' })).toBeVisible();
    await capture(page, 'graphql-operation-union');
  });

  test('S9_S12_Karim copie la requête, ses variables et la commande (AC-04)', async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    await open(page, 'QUERY film');

    const copied = () => page.evaluate(() => navigator.clipboard.readText());
    await page.getByRole('button', { name: 'Copy the query' }).click();
    await expect(page.getByRole('figure', { name: 'Query', exact: true }).getByRole('status')).toHaveText('Copied');
    expect(await copied()).toMatch(/^query film\(\$id: String\) \{\n {2}film\(id: \$id\) \{\n {4}id\n/);
    await page.getByRole('button', { name: 'Copy the variables' }).click();
    await expect.poll(copied).toBe('{\n  "id": "string"\n}');
    await page.getByRole('button', { name: 'Copy the curl command' }).click();
    await expect.poll(copied).toMatch(/^curl -X POST 'https:\/\/microcks\.acme\.example\/graphql\/films-graph\/1\.0\.0' \\\n/);
  });

  test('S16_Une opération que le schéma ne décrit pas est dite telle, sans champ ni appel (AC-06)', async ({ page }) => {
    await open(page, 'QUERY legacyStats');

    await expect(page.getByText('Microcks serves this operation, but the schema in force does not describe it.')).toBeVisible();
    await expect(page.getByRole('table')).toHaveCount(0);
    await expect(page.getByRole('figure')).toHaveCount(0);
  });
});
