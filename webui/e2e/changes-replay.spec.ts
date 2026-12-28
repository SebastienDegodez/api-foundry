import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The column « Impact rejoué » of the « Changements » page (EP-003-S05, #559, FR-302, NFR-02, NFR-03), against the
// Microcks mock of e2e/foundry-api.yaml: the replay test « rejeu-2.4.1 » the CI of payments-team launched in Microcks on
// 2026-12-11 at 10:42 against the mock of acme-payments v3.0.0 found, for refunds.create, 17 of its 61 examples failing and
// 4 of its 12 traffic samples refused, representing 1 530 calls; everything refunds.list replayed passed; it replayed
// nothing of refunds.cancel. The scenarios are tests/Foundry.UnitTest/VersionReplay/replay-impact.feature; Foundry reads
// the test and decides when the page is old (@AC-05, checked there), so this journey checks that the page shows them as
// Foundry answers. The mock is stateless: the page verified later, on 2026-12-20, is Foundry's answer rewritten in the
// browser. It serves English labels only. Elements are found by role and text.
//
//   @AC-01 @AC-02 Scenario: the examples failing and the samples refused of refunds.create, dated by the test
//   @AC-03 Scenario: « compatible » for refunds.list, dated by the test
//   the result dated by its test, not by the later verification of the page

const CREATE = '17 examples out of 61 fail · 4 test traffic samples out of 12 refused (400), representing 1\u202F530 calls · 2026-12-11 10:42';

async function openChangesOfPayments(page: Page) {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: 'acme-payments', exact: true }).first().click();
  await page.getByRole('tab', { name: 'Changes', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'v2.4.1 → v3.0.0' })).toBeVisible();
}

// Foundry's answer verified on 2026-12-20, nine days after the replay test.
const verifiedLater = (page: Page) =>
  page.route('**/api/portal/apis/acme-payments/changes', async route => {
    const response = await route.fetch();
    const changes = await response.json();
    await route.fulfill({ response, json: { ...changes, verifiedAt: '2026-12-20T06:00:00Z' } });
  });

test.describe('the replayed impact on the Changes page', () => {
  test('shows beside each operation what the replay test launched in Microcks found, dated, counts only', async ({ page }) => {
    await openChangesOfPayments(page);

    await expect(page.getByRole('columnheader', { name: 'Replayed impact' })).toBeVisible();
    await expect(page.getByRole('cell', { name: CREATE })).toBeVisible();
    await expect(page.getByRole('cell', { name: 'compatible · 2026-12-11 10:42' })).toBeVisible();
    await expect(page.getByRole('cell', { name: 'not replayed yet · replay pull request of 2026-12-10' })).toBeVisible();
    await page.screenshot({ path: 'e2e-captures/changes-replay.png', fullPage: true });
  });

  test('dates the result by its replay test, not by the later verification of the page', async ({ page }) => {
    await verifiedLater(page);
    await openChangesOfPayments(page);

    await expect(page.getByText(/^verified on 2026-12-20 at 06:00/)).toBeVisible();
    await expect(page.getByRole('cell', { name: CREATE })).toBeVisible();
  });
});
