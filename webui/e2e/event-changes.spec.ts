import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The « Changements » page of an Events API (#1135, FR-301, FR-303, FR-304) in a real browser, against the Microcks mock of
// e2e/foundry-api.yaml: orders-events v1.2.0 → v2.0.0. The scenarios are tests/Foundry.UnitTest/EventChanges/event-changes.feature;
// this journey checks that the answer of the mock reaches the page, in both themes. The mock serves English labels only.
//
//   @AC-01 the channel and its direction, the change of each message, its classification
//   @AC-01 what Foundry compares, and what it did not compare, never told as unchanged
//   @AC-03 the published guide without code, the subscribed team, and no replay nor command for a REST client

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

async function openChangesOfOrders(page: Page) {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: 'orders-events', exact: true }).click();
  await page.getByRole('tab', { name: 'Changes', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'v1.2.0 → v2.0.0' })).toBeVisible();
}

test.describe('the Changes page of an Events API', () => {
  for (const { theme, name } of THEMES) {
    test(`says what breaks by the direction of each message, and what was not compared (${name})`, async ({ page }) => {
      await page.setViewportSize({ width: 1440, height: 1000 });
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openChangesOfOrders(page);

      await expect(page.getByText(/^Foundry compares the channels, their direction, the messages, their fields and their headers\./)).toBeVisible();
      const uncompared = page.getByRole('region', { name: 'Foundry did not compare these parts of the contract, and cannot tell whether they change:' });
      await expect(uncompared.getByRole('listitem')).toHaveText(['orders/stock (the API sends) · StockMoved · content: written in Avro']);

      await expect(page.getByRole('columnheader')).toHaveText(['Channel', 'Change', 'Classification', /./]);
      await expect(page.getByRole('rowheader', { name: /orders\/created/ })).toContainText('the API sends');
      await expect(page.getByRole('rowheader', { name: /orders\/cancel/ })).toContainText('the API receives');
      await expect(page.getByRole('row', { name: /OrderCreated · field amount removed/ }).getByRole('cell', { name: 'breaking', exact: true })).toBeVisible();
      await expect(page.getByRole('row', { name: /OrderCreated · field loyaltyId added/ }).getByRole('cell', { name: 'compatible', exact: true })).toBeVisible();
      await expect(page.getByRole('row', { name: /CancelOrder · field reason becomes required/ }).getByRole('cell', { name: 'breaking', exact: true })).toBeVisible();

      await expect(page.getByText('Read total.amount instead of amount.')).toBeVisible();
      await expect(page.getByRole('cell', { name: /facturation/ })).toBeVisible();
      await expect(page.getByRole('region', { name: 'Migrate from your machine' })).toHaveCount(0);
      await expect(page.getByLabel('Explanation')).toHaveValue('CancelOrder · field reason becomes required (PUBLISH orders/cancel): adapt your code before moving to v2.0.0.');
      await expect(page.getByText('without a code example: Foundry writes none for a channel')).toBeVisible();
      await expect(page.getByText('Bad Request')).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/event-changes-${name}.png`, fullPage: true });
    });
  }
});
