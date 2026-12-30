import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The « Changements » page of a GraphQL API (FR-301, FR-303, FR-304) in a real browser, against the Microcks mock of
// e2e/foundry-api.yaml: films-graph, which keeps its version 1.0.0. The scenarios are
// tests/Foundry.UnitTest/GraphQlChanges/graphql-changes.feature; this journey checks that the answer of the mock reaches the page, in
// both themes. The mock serves English labels only.
//
//   @AC-01 each operation and each type, its change by whether the client sends or receives the data, and its classification
//   @AC-01 what Foundry compares, and what it did not compare, never told as unchanged
//   @AC-02 the published guide without code, the subscribed team, and no replay nor command for a REST client

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

async function openChangesOfFilms(page: Page) {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: /^Filter and sort/ }).click();
  await page.getByRole('group', { name: 'Protocol', exact: true }).getByRole('button', { name: 'GraphQL' }).click();
  await page.getByRole('button', { name: 'films-graph', exact: true }).click();
  await page.getByRole('tab', { name: 'Changes', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'v1.0.0, same version' })).toBeVisible();
}

test.describe('the Changes page of a GraphQL API', () => {
  for (const { theme, name } of THEMES) {
    test(`says what breaks by whether the client sends or receives it, and what was not compared (${name})`, async ({ page }) => {
      await page.setViewportSize({ width: 1440, height: 1000 });
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openChangesOfFilms(page);

      await expect(page.getByText(/^Foundry compares the queries, the mutations and the subscriptions, then the types they use/)).toBeVisible();
      const uncompared = page.getByRole('region', { name: 'Foundry did not compare these parts of the contract, and cannot tell whether they change:' });
      await expect(uncompared.getByRole('listitem')).toHaveText(['Place: the contract does not tell what this type is']);

      await expect(page.getByRole('columnheader')).toHaveText(['Operation or type', 'Change', 'Classification', /./]);
      await expect(page.getByRole('rowheader', { name: /^Film/ })).toContainText('type · used by QUERY allFilms, QUERY film, QUERY node, QUERY search');
      const classified = async (change: string, verdict: string) =>
        await expect(page.getByRole('row').filter({ hasText: change }).getByRole('cell', { name: verdict, exact: true })).toBeVisible();
      await classified('argument locale added', 'compatible');
      await classified('operation removed', 'breaking');
      await classified('field rating removed', 'breaking');
      await classified('field kind: announced as deprecated (@deprecated)', 'compatible');
      await classified('argument first of reviews becomes required', 'breaking');
      await classified('value EPISODE added to those the client receives', 'risky for clients');
      await classified('value EPISODE added to those the client sends', 'compatible');

      await expect(page.getByText('Read the average of reviews instead of rating.')).toBeVisible();
      await expect(page.getByRole('row', { name: /argument locale added/ }).getByRole('cell', { name: /cinema-team/ })).toBeVisible();
      await expect(page.getByRole('region', { name: 'Migrate from your machine' })).toHaveCount(0);
      await expect(page.getByLabel('Explanation')).toHaveValue('field comment becomes required (ReviewInput): adapt your code before this change is in service.');
      await expect(page.getByText('without a code example: Foundry writes none for a GraphQL API')).toBeVisible();
      await expect(page.getByText('Bad Request')).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/graphql-changes-${name}.png`, fullPage: true });
    });
  }
});
