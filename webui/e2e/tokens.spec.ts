import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The page « Mes jetons » (A6.1, A6.3), against the Microcks mock of e2e/foundry-api.yaml: Karim creates « poste de Karim » to read
// payments-team. The token of the mock is a made-up one. The captures go to e2e-captures/, in Paper and Deep Ink.
const TOKEN = `foundry_pat_${'0'.repeat(64)}`;

const form = (page: Page) => page.getByRole('form', { name: 'Create a token' });
const list = (page: Page) => page.getByRole('table', { name: 'Tokens created' });

test.describe('My tokens', () => {
  test.use({ permissions: ['clipboard-read', 'clipboard-write'], deviceScaleFactor: 2, viewport: { width: 1280, height: 1000 } });

  for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
    test(`AC-01: Karim creates a token, copies it, and never sees it again (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.goto('/');
      await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'My tokens' }).click();
      await expect(list(page).getByRole('row', { name: /^intégration de nuit/ })).toContainText('2027-01-05, expired');

      await form(page).getByRole('textbox', { name: 'Name' }).fill('poste de Karim');
      await expect(form(page).getByRole('combobox', { name: 'Space' })).toHaveValue('payments-team');
      const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/api/my-tokens'));
      await form(page).getByRole('button', { name: 'Create the token' }).click();
      expect((await sent).postDataJSON()).toEqual({ name: 'poste de Karim', space: 'payments-team', permission: 'reading', days: 30 });

      const created = page.getByRole('region', { name: 'Your token « poste de Karim »' });
      await expect(created.getByRole('heading')).toBeFocused();
      await expect(created.getByText(TOKEN, { exact: true })).toBeVisible();
      await created.getByRole('button', { name: 'Copy the token' }).click();
      await expect(created.getByRole('status')).toHaveText('Token copied');
      expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(TOKEN);
      expect(await page.evaluate(() => JSON.stringify([{ ...localStorage }, { ...sessionStorage }, document.cookie, location.href]))).not.toContain('foundry_pat_');
      await page.screenshot({ path: `e2e-captures/tokens-${name}.png`, fullPage: true });

      await created.getByRole('button', { name: 'Hide the token' }).click();
      await expect(page.getByText(TOKEN)).toHaveCount(0);
      const row = list(page).getByRole('row', { name: /^poste de Karim/ });
      await expect(row.getByRole('cell')).toHaveText(['payments-team', 'Reading', '2027-02-11']);
      await page.reload();
      await expect(page.getByText(TOKEN)).toHaveCount(0);
    });
  }

  test('the page of the command line leads there', async ({ page }) => {
    await page.goto('/#cli');
    await page.getByRole('region', { name: 'Your token' }).getByRole('button', { name: 'Open My tokens' }).click();
    await expect(page.getByRole('heading', { level: 2, name: 'My tokens' })).toBeVisible();
    await expect(form(page)).toBeVisible();
  });
});
