import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The « Changements » page of a gRPC service (FR-301, FR-303, FR-304) in a real browser, against the Microcks mock of
// e2e/foundry-api.yaml: acme.payments.v1.RefundService. The scenarios are tests/Foundry.UnitTest/GrpcChanges/grpc-changes.feature; this
// journey checks that the answer of the mock reaches the page, in both themes. The mock serves English labels only.
//
//   @AC-01 each method and each message, its change, its classification, and what it does to the exchanges and to the code of a client
//   @AC-02 the next version, a service of another package, compared with this one and named
//   @AC-03 the published guide without code, the subscribed team, and no replay nor command for a REST client

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

async function openChangesOfRefunds(page: Page) {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: /^Filter and sort/ }).click();
  await page.getByRole('group', { name: 'Protocol', exact: true }).getByRole('button', { name: 'gRPC' }).click();
  await page.getByRole('button', { name: 'acme.payments.v1.RefundService', exact: true }).click();
  await page.getByRole('tab', { name: 'Changes', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'v1, same version' })).toBeVisible();
}

test.describe('the Changes page of a gRPC service', () => {
  for (const { theme, name } of THEMES) {
    test(`says apart what becomes of the exchanges and of the code, and compares the service of the next package (${name})`, async ({ page }) => {
      await page.setViewportSize({ width: 1440, height: 1000 });
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openChangesOfRefunds(page);

      await expect(page.getByText(/^Foundry compares the methods, their streams and their messages/)).toBeVisible();
      const uncompared = page.getByRole('region', { name: 'Foundry did not compare these parts of the contract, and cannot tell whether they change:' });
      await expect(uncompared.getByRole('listitem')).toHaveText(['acme.common.v1.Money: the contract does not tell what this type is']);

      const own = page.getByRole('article').filter({ hasText: 'v1, same version' });
      await expect(own.getByRole('columnheader')).toHaveText(['Method or message', 'Change', 'Classification', /./]);
      await expect(own.getByRole('rowheader', { name: /^RefundRequest/ })).toContainText('message · used by CreateRefund');
      const told = async (change: string, effects: string, verdict: string) => {
        const row = own.getByRole('row').filter({ hasText: change });
        await expect(row.getByText(effects, { exact: true })).toBeVisible();
        await expect(row.getByRole('cell', { name: verdict, exact: true })).toBeVisible();
      };
      await told('field amount: its number changes (2 → 9)', 'the exchanges break · the code of the client does not change', 'breaking');
      await told('field reasons renamed motives, same number', 'the binary exchanges go on · the code of the client must change', 'risky for clients');
      await told('field currency added', 'the exchanges go on · the code of the client does not change', 'compatible');
      await told('number 6 removed without being reserved', 'a value may be misread · the code of the client does not change', 'risky for clients');
      await told('the response becomes a stream', 'the exchanges break · the code of the client must change', 'breaking');

      const next = page.getByRole('article').filter({ hasText: 'v1 → v2' });
      await expect(next.getByText('v2 is another service, acme.payments.v2.RefundService: a client only moves to it by changing its code.')).toBeVisible();
      await expect(next.getByRole('cell', { name: /field units: its type changes \(int64 → string\)/ })).toBeVisible();

      await expect(page.getByText(/Send amount under its new number/)).toBeVisible();
      await expect(own.getByRole('cell', { name: /checkout-team/ })).toBeVisible();
      await expect(page.getByRole('region', { name: 'Migrate from your machine' })).toHaveCount(0);
      await expect(page.getByLabel('Explanation')).toHaveValue('field units: its type changes (int64 → string) (Money): adapt your code before this change is in service.');
      await expect(page.getByText('without a code example: Foundry writes none for a gRPC service')).toBeVisible();
      await expect(page.getByText('Bad Request')).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/grpc-changes-${name}.png`, fullPage: true });
    });
  }
});
