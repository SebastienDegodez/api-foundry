import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The « Droits » screen of the Administration (A2.2), against the Microcks mock of e2e/foundry-api.yaml: payments-team, where
// Thomas named the group GRP-SEC-AUDIT Reader and Inès Space administrator; a role given names Karim, a role withdrawn is
// that of GRP-SEC-AUDIT.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 1000 } });

const holders = (page: Page) => page.getByRole('table', { name: 'Who has a role' });
const journal = (page: Page) => page.getByRole('list', { name: 'Journal of the roles' }).getByRole('listitem');

test('opens from its entry of the navigation, on the team space the person works in', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Rights' }).click();
  await expect(page.getByRole('heading', { name: 'Rights in the space' })).toBeVisible();
  await expect(page.getByRole('combobox', { name: 'Space', exact: true })).toHaveValue('payments-team');
  await expect(holders(page).getByRole('row', { name: /^payments-team/ })).toContainText('From the start');
  await expect(holders(page).getByRole('row', { name: /^ines@acme\.example/ })).toContainText('Thomas, 2026-12-22');
});

test('Thomas names Karim Reader by their address before they sign in, and the journal keeps it', async ({ page }) => {
  await page.goto('/#rights');
  await page.getByRole('textbox', { name: 'Group, or e-mail of a person' }).fill('karim@acme.example');
  const sent = page.waitForRequest(request => request.method() === 'PUT');
  await page.getByRole('button', { name: 'Give the role' }).click();
  expect((await sent).postDataJSON()).toEqual({ kind: 'person', name: 'karim@acme.example', role: 'reader' });
  await expect(page.getByRole('combobox', { name: 'Role of karim@acme.example' })).toHaveValue('reader');
  await expect(journal(page).first()).toContainText('karim@acme.example: none → Reader');
});

test('Thomas withdraws the role of a group', async ({ page }) => {
  await page.goto('/#rights');
  await page.getByRole('button', { name: 'Withdraw the role of GRP-SEC-AUDIT' }).click();
  await expect(journal(page).first()).toContainText('GRP-SEC-AUDIT: Reader → none');
  await expect(page.getByRole('combobox', { name: 'Role of GRP-SEC-AUDIT' })).toHaveCount(0);
});

test('a person who does not administer the instance reads why nothing is shown', async ({ page }) => {
  await page.route('**/api/admin/team-spaces', route => route.fulfill({
    status: 403,
    contentType: 'application/problem+json',
    json: { title: 'Forbidden', status: 403, detail: 'Reserved for the administrators', reason: 'NotAnAdministrator', parameters: [] }
  }));
  await page.goto('/#rights');
  await expect(page.getByRole('alert')).toContainText(/administrator/i);
  await expect(holders(page)).toHaveCount(0);
});

for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
  test(`captures the screen (${theme})`, async ({ browser }) => {
    const context = await browser.newContext({ viewport: { width: 1280, height: 900 }, deviceScaleFactor: 2, timezoneId: 'UTC', locale: 'fr-FR' });
    const page = await context.newPage();
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), picker);
    await page.goto('/#rights');
    await expect(holders(page)).toBeVisible();
    await page.screenshot({ path: `e2e-captures/rights-${theme}.png`, fullPage: true });
    await context.close();
  });
}
