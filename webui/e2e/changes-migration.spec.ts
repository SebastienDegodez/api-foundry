import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The panel « Migrer depuis votre poste » of the « Changements » page (EP-005-S10, EP-005-S09, #591, #592, FR-505), against the Microcks mock
// of e2e/foundry-api.yaml: acme-payments v2.4.1 → v3.0.0, two breaking changes, only proposed. The mock is stateless: the
// page once the version is merged, and one without a breaking change, are Foundry's answer rewritten in the browser. It
// serves English labels only. Elements are found by role and text.
//
//   @AC-03 Scenario: the command shown, copied as it is, from the keyboard too
//   @AC-04 Scenario: what the command does, and what it needs
//   @AC-04 Scenario: the variant with --apply, and the shape of the result: the fixes as a diff, their count, nothing applied without it
//   a version only proposed, which foundry migrate refuses: no command, and why
//   a change of version without a breaking change: no panel

const COMMAND = 'foundry migrate acme-payments --to 3.0.0';

type Comparison = { state: string; mergedAt: string | null; operations: Array<{ changes: Array<{ verdict: string }> }> };

// Foundry's answer, its comparison changed so.
const answered = (page: Page, changed: (comparison: Comparison) => Comparison) =>
  page.route('**/api/portal/apis/acme-payments/changes', async route => {
    const response = await route.fetch();
    const changes = await response.json();
    await route.fulfill({ response, json: { ...changes, comparisons: changes.comparisons.map(changed) } });
  });

const merged = (page: Page) => answered(page, comparison => ({ ...comparison, state: 'merged', mergedAt: '2026-12-12T14:05:00Z' }));

async function openChangesOfPayments(page: Page) {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: 'acme-payments', exact: true }).first().click();
  await page.getByRole('tab', { name: 'Changes', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'v2.4.1 → v3.0.0' })).toBeVisible();
}

const panel = (page: Page) => page.getByRole('region', { name: 'Migrate from your machine' });

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

test.describe('the panel « Migrate from your machine » of the Changes page', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`gives the command to copy, what it does and what it needs (${name})`, async ({ page, context }) => {
      await context.grantPermissions(['clipboard-read', 'clipboard-write']);
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await merged(page);
      await openChangesOfPayments(page);

      await expect(panel(page).getByText(COMMAND, { exact: true })).toBeVisible();
      await expect(panel(page).getByText('This command lists the calls of your .NET code that the breaking changes touch, with a fix when a published migration guide gives one, and changes nothing in your repository.')).toBeVisible();
      const needs = panel(page).getByRole('list', { name: 'It needs:' }).getByRole('listitem');
      await expect(needs).toHaveText([
        'at the root of your repository, the code already generated at v2.4.1 by foundry client generate acme-payments --lang csharp' +
          'Without a lock (kiota-lock.json), foundry client generate starts from the version in force: code generated now has nothing to migrate to it.',
        'the .NET SDK'
      ]);

      const copy = panel(page).getByRole('button', { name: 'Copy the command', exact: true });
      await copy.focus();
      await page.keyboard.press('Enter');
      await expect(panel(page).getByRole('status')).toHaveText(['Command copied', '']);
      await expect(copy).toBeFocused();
      expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(COMMAND);
      await page.screenshot({ path: `e2e-captures/changes-migration-${name}.png`, fullPage: true });
    });
  }

  for (const { theme, name } of THEMES) {
    test(`gives the variant that writes the fixes, and the shape of the result (${name})`, async ({ page, context }) => {
      await context.grantPermissions(['clipboard-read', 'clipboard-write']);
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await merged(page);
      await openChangesOfPayments(page);

      await expect(panel(page).getByText(`${COMMAND} --apply`, { exact: true })).toBeVisible();
      const result = panel(page).getByRole('figure', { name: 'What the result looks like, on an example repository' });
      await expect(result).toContainText('+ new OrderRequest { Amount = amount, CustomerId = customerId }');
      await expect(result).toContainText('no fix: no migration guide published');
      await expect(result).toContainText('1 fix proposed, nothing is applied without --apply');

      const copy = panel(page).getByRole('button', { name: 'Copy the command with --apply' });
      await copy.focus();
      await page.keyboard.press('Enter');
      await expect(panel(page).getByRole('status')).toHaveText(['', 'Command with --apply copied']);
      await expect(copy).toBeFocused();
      expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(`${COMMAND} --apply`);
    });
  }

  test('says why it gives no command while the version is only proposed', async ({ page }) => {
    await openChangesOfPayments(page);

    await expect(panel(page).getByText('The command will be here once v3.0.0 is merged: foundry migrate refuses a version that is only proposed, as it may still change.')).toBeVisible();
    await expect(panel(page).getByText(COMMAND)).toHaveCount(0);
    await expect(panel(page).getByRole('button')).toHaveCount(0);
  });

  test('is not shown when nothing breaks', async ({ page }) => {
    await answered(page, comparison => ({
      ...comparison, state: 'merged', mergedAt: '2026-12-12T14:05:00Z',
      operations: comparison.operations.map(operation => ({ ...operation, changes: operation.changes.map(change => ({ ...change, verdict: 'compatible' })) }))
    }));
    await openChangesOfPayments(page);

    await expect(page.getByRole('columnheader', { name: 'Classification' })).toBeVisible();
    await expect(panel(page)).toHaveCount(0);
  });
});
