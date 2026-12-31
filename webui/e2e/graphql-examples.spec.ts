import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The examples of an operation of a GraphQL API and its call to the mock (FR-104, FR-105) in a real browser, against the Microcks mock of
// e2e/foundry-api.yaml. The scenarios are tests/Foundry.UnitTest/GraphQlMocks/graphql-mock.feature; this journey checks that the answer of
// the mock reaches the page, in both themes. The mock serves English labels only.
//
//   @AC-01 @walking-skeleton
//   Scenario: S1_Karim lit la requête, les variables et la réponse de chaque exemple, et sait lequel est relu
//   @AC-02
//   Scenario: S2_Karim copie l'appel d'un exemple, que le mock reconnaît
//   @AC-02
//   Scenario Outline: S4_Quand le mock ne rend pas un exemple à son propre appel, la page le dit et ne donne pas de commande
//   @AC-03
//   Scenario: S7_Une opération sans exemple dit que le mock n'a rien à répondre

const open = async (page: Page, operation: string) => {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: /^Filter and sort/ }).click();
  await page.getByRole('group', { name: 'Protocol', exact: true }).getByRole('button', { name: 'GraphQL' }).click();
  await page.getByRole('button', { name: 'films-graph', exact: true }).click();
  await page.getByRole('navigation', { name: /films-graph/ }).getByRole('button', { name: operation }).click();
  await expect(page.getByRole('heading', { name: operation })).toBeVisible();
  return page.getByRole('region', { name: 'Examples of the mock' });
};

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the examples of an operation of a GraphQL API', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim lit chaque exemple, et sait lequel est relu (AC-01)', async ({ page }) => {
    const examples = await open(page, 'QUERY film');

    await expect(examples).toContainText('The mock chooses the example by the values of the arguments');
    await expect(examples).toContainText('Its answer holds only the fields your query asks for.');
    await expect(examples.getByText('reviewed', { exact: true })).toBeVisible();
    await expect(examples.getByRole('figure', { name: 'Variables of the example' })).toContainText('"id": "4"');
    await expect(examples.getByRole('figure', { name: 'Response of the example' })).toContainText('"title": "Un nouvel espoir"');
    await expect(examples.getByRole('link', { name: 'Open the example in Microcks' })).toHaveAttribute('href', /operation=film&exchange=Un%20nouvel%20espoir$/);
    await capture(page, 'graphql-examples');

    await examples.getByRole('radio', { name: 'Un nouvel espoir' }).press('ArrowRight');
    await expect(examples.getByRole('radio', { name: 'Un film inconnu' })).toBeChecked();
    await expect(examples.getByText('not reviewed in Foundry')).toBeVisible();
    await expect(examples.getByRole('figure', { name: 'Response of the example' })).toContainText('"film": null');
  });

  test('S2_Karim copie l\'appel d\'un exemple (AC-02)', async ({ page, context }) => {
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    const examples = await open(page, 'QUERY film');

    await expect(examples).toContainText('The mock answers this call with this example.');
    await examples.getByRole('button', { name: 'Copy the example command' }).click();
    await expect(examples.getByRole('figure', { name: 'curl command of the example' }).getByRole('status')).toHaveText('Copied');
    const copied = await page.evaluate(() => navigator.clipboard.readText());
    expect(copied).toMatch(/^curl -X POST 'https:\/\/microcks\.acme\.example\/graphql\/films-graph\/1\.0\.0' \\\n/);
    expect(copied).toContain('"variables":{"id":"4"}');
    await expect(page.getByRole('region', { name: 'The call to copy' })).toContainText('The mock knows only those of its own examples');
  });

  test('S4_Un appel que le mock ne reconnaît pas est dit tel, sans commande (AC-02)', async ({ page }) => {
    const examples = await open(page, 'QUERY film');

    await examples.getByRole('radio', { name: 'L\'identifiant dans la requête' }).check({ force: true });
    await expect(examples).toContainText('The mock does not recognise this call');
    await expect(examples.getByRole('figure', { name: 'Query of the example' })).toContainText('film(id: 5)');
    await expect(examples.getByRole('figure', { name: 'curl command of the example' })).toHaveCount(0);
    await capture(page, 'graphql-examples-unanswered');
  });

  test('S7_Une opération sans exemple dit que le mock n\'a rien à répondre (AC-03)', async ({ page }) => {
    const examples = await open(page, 'QUERY search');

    await expect(examples).toContainText('Microcks holds no example of this operation: its mock has nothing to answer.');
    await expect(examples.getByRole('figure')).toHaveCount(0);
    await expect(page.getByRole('figure', { name: 'curl command' })).toHaveCount(0);
    await capture(page, 'graphql-examples-none');
  });
});
