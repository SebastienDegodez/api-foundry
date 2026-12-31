import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { openAccount } from './topBar';

// The page « Mes jetons » (A6.1, A6.2, A6.3), against the Microcks mock of e2e/foundry-api.yaml: Karim creates « poste de Karim » to read
// payments-team. The token of the mock is a made-up one. The captures go to e2e-captures/, in Paper and Deep Ink.
const TOKEN = `foundry_pat_${'0'.repeat(64)}`;

const form = (page: Page) => page.getByRole('form', { name: 'Create a token' });
const list = (page: Page) => page.getByRole('table', { name: 'Tokens created' });

// What Foundry answers Karim, a member of checkout, about « poste de Karim »: revoked by this person once asked to be, by nobody yet.
type Revocation = { person: string; at: string } | null;
async function laptopOfKarim(page: Page, revoked: Revocation = null, asleep = false) {
  let revocation = revoked;
  await page.route('**/api/my-tokens', async route => {
    const answer = await route.fetch();
    const laptop = { id: '5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11', name: 'poste de Karim', space: 'checkout', permission: 'reading', expiresOn: '2027-02-11', expired: false, asleep, lastUsedAt: '2027-01-14T10:15:00Z', lastUseUnknown: false, revoked: revocation };
    await route.fulfill({ response: answer, json: { ...await answer.json(), tokens: [laptop] } });
  });
  return (by: Revocation) => { revocation = by; };
}

test.describe('My tokens', () => {
  test.use({ timezoneId: 'UTC', permissions: ['clipboard-read', 'clipboard-write'], deviceScaleFactor: 2, viewport: { width: 1280, height: 1000 } });

  for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
    test(`AC-01: Karim creates a token, copies it, and never sees it again (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.goto('/#overview');
      await (await openAccount(page)).getByRole('button', { name: 'My tokens' }).click();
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
      await expect(row.getByRole('cell')).toHaveText(['payments-team', 'Reading', '2027-02-11', 'No use recorded', 'Revoke']);
      await page.reload();
      await expect(page.getByText(TOKEN)).toHaveCount(0);
    });
  }

  test('#924 AC-01: Karim reads what each token is for, its last day and its last use', async ({ page }) => {
    await laptopOfKarim(page);
    await page.goto('/#tokens');
    await expect(list(page).getByRole('row', { name: /^poste de Karim/ }).getByRole('cell')).toHaveText(['checkout', 'Reading', '2027-02-11', '2027-01-14 at 10:15', 'Revoke']);
    await expect(page.getByText('The last use is noted once an hour at most, so it may be up to an hour late', { exact: false })).toBeVisible();
  });

  test('#924 AC-02: Karim revokes his token once told what stops, by the keyboard, and it stays listed as revoked', async ({ page }) => {
    const revokedBy = await laptopOfKarim(page);
    await page.goto('/#tokens');
    const button = list(page).getByRole('button', { name: 'Revoke « poste de Karim », space checkout' });
    const dialog = page.getByRole('dialog', { name: 'Revoke « poste de Karim », space checkout' });
    await button.focus();
    await page.keyboard.press('Enter');
    await expect(dialog).toContainText('refused from its next call on');
    await expect(dialog.getByRole('button', { name: 'Keep the token' })).toBeFocused();
    await page.keyboard.press('Escape');
    await expect(dialog).toHaveCount(0);
    await expect(button).toBeFocused();

    await button.click();
    revokedBy({ person: 'Karim', at: '2027-01-15T08:30:00Z' });
    const sent = page.waitForResponse(response => response.request().method() === 'DELETE');
    await dialog.getByRole('button', { name: 'Revoke « poste de Karim », space checkout' }).click();
    expect((await sent).status()).toBe(204);
    expect((await sent).url()).toMatch(/\/api\/personal-tokens\/5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11$/);
    await expect(list(page).getByRole('row', { name: /^poste de Karim/ })).toContainText('Revoked by Karim on 2027-01-15');
    await expect(page.getByRole('heading', { name: 'Tokens created' })).toBeFocused();
    await expect(page.getByText('Token « poste de Karim » revoked')).toBeVisible();
  });

  test('#924 AC-04: Karim reads « Revoked by Nadia » beside the token an administrator revoked', async ({ page }) => {
    await laptopOfKarim(page, { person: 'Nadia', at: '2027-01-15T08:30:00Z' });
    await page.goto('/#tokens');
    await expect(list(page).getByRole('row', { name: /^poste de Karim/ }).getByRole('cell').last()).toHaveText('Revoked by Nadia on 2027-01-15');
    await expect(list(page).getByRole('button')).toHaveCount(0);
  });

  test('#929 AC-02: Karim reads that his token sleeps and how to wake it, and may still revoke it', async ({ page }) => {
    await laptopOfKarim(page, null, true);
    await page.goto('/#tokens');
    await expect(list(page).getByRole('row', { name: /^poste de Karim/ }).getByRole('cell')).toHaveText(['checkout', 'Reading', '2027-02-11, asleep', '2027-01-14 at 10:15', 'Revoke']);
    await expect(page.getByText('Sign in again to wake them', { exact: false })).toBeVisible();
  });

  test('#929 AC-01: the form offers no more than 90 days, and says so', async ({ page }) => {
    await page.goto('/#tokens');
    const duration = form(page).getByRole('combobox', { name: 'Duration' });
    await expect(duration).toHaveAccessibleDescription('90 days at most. Create another token when it ends.');
    await expect(duration.getByRole('option')).toHaveText(['7 days', '30 days', '60 days', '90 days']);
  });

  // What an administrator decided for every token of the instance (A6.2).
  const underPolicy = (page: Page, changes: object) => page.route('**/api/my-tokens', async route => {
    const answer = await route.fetch();
    const body = await answer.json();
    await route.fulfill({ response: answer, json: { ...body, policy: { ...body.policy, ...changes } } });
  });

  test('#925 AC-01, AC-02: Karim is offered no more than the administrator allows', async ({ page }) => {
    await underPolicy(page, { longestDays: 30, permissions: ['reading', 'generation'] });
    await page.goto('/#tokens');
    await expect(page.getByText('The administrator limits personal tokens to: Reading, Generation.', { exact: false })).toBeVisible();
    const duration = form(page).getByRole('combobox', { name: 'Duration' });
    await expect(duration).toHaveAccessibleDescription(/^30 days at most/);
    await expect(duration.getByRole('option')).toHaveText(['7 days', '30 days']);
    await expect(form(page).getByRole('combobox', { name: 'Permission' }).getByRole('option')).toHaveText(['Reading', 'Generation']);
    await page.screenshot({ path: 'e2e-captures/tokens-limited-light.png', fullPage: true });
  });

  test('#1108 AC-01: Karim is not offered the administration while the instance decided nothing', async ({ page }) => {
    await page.goto('/#tokens');
    await expect(form(page).getByRole('combobox', { name: 'Permission' }).getByRole('option')).toHaveText(['Reading', 'Generation', 'Proposal']);
  });

  for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
    test(`#1108 AC-02, AC-05: an administrator of the space reads why the administration is discouraged, for 7 days and 30 at most (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await underPolicy(page, { permissions: ['reading', 'generation', 'proposal', 'administration'] });
      await page.goto('/#tokens');
      const permission = form(page).getByRole('combobox', { name: 'Permission' });
      await permission.selectOption('Administration');

      await expect(permission).toHaveAccessibleDescription(/Discouraged Whoever holds this token administers the space in your name/);
      const duration = form(page).getByRole('combobox', { name: 'Duration' });
      await expect(duration).toHaveValue('7');
      await expect(duration.getByRole('option')).toHaveText(['7 days', '30 days']);
      await page.screenshot({ path: `e2e-captures/tokens-administration-${name}.png`, fullPage: true });
    });
  }

  for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
    test(`#925 AC-03: Karim reads that the administrator disabled the tokens, and keeps those he has (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await underPolicy(page, { open: false });
      await page.goto('/#tokens');
      await expect(page.getByRole('heading', { name: 'Disabled by the administrator' })).toBeVisible();
      await expect(form(page)).toHaveCount(0);
      await expect(list(page).getByRole('row', { name: /^intégration de nuit/ })).toBeVisible();
      await page.screenshot({ path: `e2e-captures/tokens-disabled-${name}.png`, fullPage: true });
    });
  }

  test('the page of the command line leads there', async ({ page }) => {
    await page.goto('/#cli');
    await page.getByRole('region', { name: 'Your token' }).getByRole('button', { name: 'Open My tokens' }).click();
    await expect(page.getByRole('heading', { level: 2, name: 'My tokens' })).toBeVisible();
    await expect(form(page)).toBeVisible();
  });
});
