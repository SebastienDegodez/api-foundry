import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// « Your tools » of the partner portal (EP-006-S10, #606), against the mock of e2e/foundry-api.yaml: Léa Martin of Lumen Bank goes from
// the page of refunds.create to the commands that generate its client. The scenarios are
// tests/Foundry.UnitTest/ClientGeneration/partner-client-generation.feature; the command itself, run with the token of her
// company, is proven by tests/Foundry.IntegrationTest. The mock refuses the partner portal to the person signed in: the
// catalogue Léa reads is Foundry's answer rewritten in the browser. The mock serves English labels only.
//
//   @AC-04 the command of refunds.create ready to copy, the packages of Kiota, the licence, what Kiota and Foundry say of each language

const PAYMENTS = { name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T10:01:00Z' };
const COMMAND = 'foundry client generate acme-payments --ops refunds.create --lang csharp';

async function signInAsLea(page: Page) {
  await page.route('**/api/partner/catalogue', route => route.fulfill({ json: { company: 'lumen-bank', name: 'Lumen Bank', apis: [PAYMENTS], notices: [] } }));
}

test.describe('the tools of a partner developer', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of [{ theme: 'paper', name: 'light' }, { theme: 'deep-ink', name: 'dark' }]) {
    test(`AC-04: from refunds.create, Léa copies the .NET command, reads the packages and the licence (${name})`, async ({ page, context }) => {
      await context.grantPermissions(['clipboard-read', 'clipboard-write']);
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await signInAsLea(page);
      await page.goto('/#partners/acme-payments/refunds.create');
      await page.getByRole('link', { name: 'Your tools' }).click();

      await expect(page.getByRole('heading', { level: 2, name: 'Your tools · refunds.create' })).toBeVisible();
      const dotnet = page.getByRole('region', { name: 'C#' });
      await expect(dotnet.getByRole('group', { name: 'Generation command (C#)' })).toContainText(COMMAND);
      await expect(dotnet.getByRole('list').getByRole('listitem').filter({ hasText: 'Microsoft.Kiota.Bundle 2.2.0' })).toHaveCount(1);
      await expect(page.getByRole('link', { name: 'Licence: Conditions partenaires Acme' })).toHaveAttribute('href', 'https://acme.example/conditions-partenaires');
      await expect(page.getByRole('region', { name: 'Python' })).toContainText('--ops refunds.create --lang python');
      await expect(dotnet.getByText('Proved by Foundry', { exact: true })).toBeVisible();
      const typescript = page.getByRole('region', { name: 'TypeScript' });
      await expect(typescript.getByText('Preview in Kiota')).toBeVisible();
      await expect(typescript.getByText('Not proved by Foundry yet')).toBeVisible();
      await expect(typescript).toContainText('--ops refunds.create --lang typescript');
      await expect(page.getByText(/payments-team|payments-platform/)).toHaveCount(0);

      await dotnet.getByRole('button', { name: 'Copy the command (C#)' }).click();
      await expect(page.getByRole('status')).toHaveText('Command copied');
      expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(COMMAND);
      await page.screenshot({ path: `e2e-captures/partner-tools-${name}.png`, fullPage: true });

      await page.getByRole('link', { name: 'Back to refunds.create' }).click();
      await expect(page.getByRole('heading', { level: 2, name: 'refunds.create' })).toBeVisible();
    });
  }

  test('AC-02: an operation that is not open is « Page not found », without its name', async ({ page }) => {
    await signInAsLea(page);
    await page.goto('/#partner-tools/acme-payments/methods.delete');
    await expect(page.getByRole('heading', { level: 2, name: 'Page not found' })).toBeVisible();
    await expect(page.getByText('methods.delete')).toHaveCount(0);
  });
});
