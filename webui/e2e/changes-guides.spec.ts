import { expect, test, type Page } from '@playwright/test';

// The migration guide reviewed under each breaking change of the « Changements » page (EP-003-S09, #557, FR-304, NFR-03),
// against the Microcks mock of e2e/foundry-api.yaml: acme-payments v2.4.1 → v3.0.0, « reason » now required in
// refunds.create and refunds.cancel removed, both breaking, their guides not published yet; refunds.list given a compatible
// parameter. The scenarios are tests/Foundry.UnitTest/ChangesPageGuides/changes-page-guides.feature; Foundry decides which
// guide is published and when it is old, so this journey checks that the page shows the guide as Foundry answers it. The
// mock is stateless: the page once payments-team published the guide of refunds.create, and later beyond the threshold, is
// Foundry's answer rewritten in the browser. It serves English labels only. Elements are found by role and text.
//
//   @AC-01 Scenario: S1_the guide published under its breaking change, its calls before and after and its dated review
//   @AC-02 Scenario: S2_« migration guide not published » under a breaking change whose guide is in review
//   @AC-03 Scenario: S3_nothing under a compatible change
//   @AC-04 Scenario: S4_the guide reviewed beyond the threshold, « old »

const BEFORE = 'await client.Payments["pay-7731"].Refunds.PostAsync(new() { Amount = 1250 });';
const AFTER = 'await client.Payments["pay-7731"].Refunds.PostAsync(new() { Amount = 1250, Reason = "duplicate" });';

// Foundry's answer once payments-team published the guide of refunds.create, reviewed on that day.
const published = (page: Page, reviewedAt: string, stale: boolean) =>
  page.route('**/api/portal/apis/acme-payments/changes', async route => {
    const response = await route.fetch();
    const changes = await response.json();
    changes.comparisons[0].operations[0].changes[0].guide = {
      published: true, explanation: 'Send the reason of each refund.', calls: { example: 'remboursement partiel', before: BEFORE, after: AFTER },
      reviewedBy: 'payments-team', reviewedAt, stale
    };
    await route.fulfill({ response, json: changes });
  });

async function openChangesOfPayments(page: Page) {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: 'acme-payments', exact: true }).first().click();
  await page.getByRole('tab', { name: 'Changes', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'v2.4.1 → v3.0.0' })).toBeVisible();
}

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

test.describe('the migration guide under each breaking change of the Changes page', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`S1_the guide published under « reason » of refunds.create, its calls and « reviewed by payments-team » (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await published(page, '2026-12-08T10:00:00Z', false);
      await openChangesOfPayments(page);

      const guide = page.getByRole('region', { name: 'Migration guide: Send the reason of each refund.' });
      await expect(guide.getByRole('figure', { name: 'Before (v2.4.1)' })).toContainText(BEFORE);
      await expect(guide.getByRole('figure', { name: 'After (v3.0.0)' })).toContainText(AFTER);
      await expect(guide.getByText('reviewed by payments-team on 2026-12-08')).toBeVisible();
      await expect(guide.getByText('old', { exact: true })).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/changes-guides-${name}.png`, fullPage: true });
    });
  }

  test('S2_S3_« migration guide not published » under a breaking change in review, nothing under a compatible one', async ({ page }) => {
    await openChangesOfPayments(page);

    await expect(page.getByText('migration guide not published')).toHaveCount(2);
    await expect(page.getByRole('region', { name: /^Migration guide:/ })).toHaveCount(0);
    await expect(page.getByRole('link', { name: 'Read this page in Markdown for an agent' }))
      .toHaveAttribute('href', /\/api\/portal\/apis\/acme-payments\/changes\.md$/);
  });

  test('S4_the guide reviewed beyond the threshold shows its date and « old »', async ({ page }) => {
    await published(page, '2026-10-01T10:00:00Z', true);
    await openChangesOfPayments(page);

    const guide = page.getByRole('region', { name: 'Migration guide: Send the reason of each refund.' });
    await expect(guide.getByText(/reviewed by payments-team on 2026-10-01/)).toHaveText('reviewed by payments-team on 2026-10-01 · old');
    await expect(page.getByText('migration guide not published')).toHaveCount(1);
  });
});
