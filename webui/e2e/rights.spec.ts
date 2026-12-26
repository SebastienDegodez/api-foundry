import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The « Droits » screen of the Administration (A2.2), against the Microcks mock of e2e/foundry-api.yaml: payments-team, where
// Thomas named the group GRP-SEC-AUDIT Reader and Inès Space administrator; a role given names Karim, a role withdrawn is
// that of GRP-SEC-AUDIT; the same group was given acme-payments alone to manage.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 1000 } });

const holders = (page: Page) => page.getByRole('table', { name: 'Who has a role' });
const journal = (page: Page) => page.getByRole('list', { name: 'Journal of the rights' }).getByRole('listitem');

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
  await page.getByRole('form', { name: 'Give the role' }).getByRole('textbox', { name: 'Group, or e-mail of a person' }).fill('karim@acme.example');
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

test('Thomas reads why each one has their right on an API, and gives this API alone to Karim', async ({ page }) => {
  await page.goto('/#rights');
  const rights = page.getByRole('table', { name: 'Rights on acme-payments' });
  await expect(rights.getByRole('row', { name: /^GRP-SEC-AUDIT/ })).toContainText('Exception by Thomas, 2026-12-23');
  await expect(rights.getByRole('row', { name: /^payments-team/ })).toContainText('Their role in the space');
  const form = page.getByRole('form', { name: 'Add the exception' });
  await form.getByRole('textbox', { name: 'Group, or e-mail of a person' }).fill('karim@acme.example');
  const sent = page.waitForRequest(request => request.method() === 'PUT');
  await form.getByRole('button', { name: 'Add the exception' }).click();
  expect((await sent).postDataJSON()).toEqual({ kind: 'person', name: 'karim@acme.example', api: 'acme-payments', right: 'modify' });
  await expect(holders(page).getByRole('row', { name: /^GRP-SEC-AUDIT/ })).toContainText('acme-payments: Manage');
  await expect(journal(page).first()).toContainText('karim@acme.example, acme-payments: none → Modify');
});

test('Thomas withdraws the exception of a group', async ({ page }) => {
  await page.goto('/#rights');
  await page.getByRole('button', { name: 'Withdraw the exception of GRP-SEC-AUDIT on acme-payments' }).click();
  await expect(journal(page).first()).toContainText('GRP-SEC-AUDIT, acme-payments: Manage → none');
});

// What a member who does not administer the space is answered: the same roles, « manageable » false.
const asMember = (page: Page) => page.route('**/api/admin/team-spaces/*/roles', async route => {
  const answer = await route.fetch();
  await route.fulfill({ response: answer, json: { ...await answer.json(), manageable: false } });
});

test('Lucas, Contributor, sees who has which right without changing it, and reads which right is missing', async ({ page }) => {
  await asMember(page);
  await page.goto('/#rights');
  await expect(page.getByText('Missing right: « Members: Manage »')).toBeVisible();
  await expect(page.getByRole('combobox', { name: 'Role of GRP-SEC-AUDIT' })).toBeDisabled();
  const withdraw = page.getByRole('button', { name: 'Withdraw the exception of GRP-SEC-AUDIT on acme-payments' });
  await expect(withdraw).toBeDisabled();
  await expect(withdraw).toHaveAccessibleDescription(/An administrator of the space or of the instance can give it to you/);
  await expect(page.getByRole('form')).toHaveCount(0);
});

// An administrator of the space answers for it alone (A6.4): Foundry gives them the tokens of this space only.
const tokens = (page: Page) => page.getByRole('table', { name: 'Tokens of the space' });

test('#924 AC-03: Paul, administrator of the space, reads its tokens and whose each is, and revokes one', async ({ page }) => {
  await page.goto('/#rights');
  await expect(tokens(page).getByRole('row', { name: /^poste de Karim/ }).getByRole('cell')).toHaveText(['karim', 'Reading', '2027-02-11', '2027-01-14 at 10:15', 'Revoke']);
  await expect(tokens(page).getByRole('row', { name: /^intégration de nuit/ }).getByRole('cell')).toHaveText(['lina', 'Generation', '2027-01-05, expired', '2027-01-05 at 02:10', '']);
  await tokens(page).getByRole('button', { name: 'Revoke « poste de Karim » of karim, space payments-team' }).click();
  const asked = page.waitForRequest(request => request.method() === 'DELETE');
  const again = page.waitForRequest(request => request.method() === 'GET' && request.url().endsWith('/api/admin/team-spaces/payments-team/personal-tokens'));
  await page.getByRole('dialog').getByRole('button', { name: 'Revoke « poste de Karim » of karim, space payments-team' }).click();
  expect((await asked).url()).toMatch(/\/api\/personal-tokens\/5b0f0f0e-/);
  await again;
  await expect(page.getByText('Token « poste de Karim » revoked')).toBeVisible();
});

test('#924: a member who does not administer the space is shown none of its tokens', async ({ page }) => {
  await asMember(page);
  await page.goto('/#rights');
  await expect(holders(page)).toBeVisible();
  await expect(tokens(page)).toHaveCount(0);
});

for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
  test(`captures the screen (${theme})`, async ({ browser }) => {
    const context = await browser.newContext({ viewport: { width: 1280, height: 900 }, deviceScaleFactor: 2, timezoneId: 'UTC', locale: 'fr-FR' });
    const page = await context.newPage();
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), picker);
    await page.goto('/#rights');
    await expect(page.getByRole('table', { name: 'Rights on acme-payments' })).toBeVisible();
    await page.screenshot({ path: `e2e-captures/rights-${theme}.png`, fullPage: true });
    await asMember(page);
    await page.reload();
    await expect(page.getByText('Missing right: « Members: Manage »')).toBeVisible();
    await page.screenshot({ path: `e2e-captures/rights-member-${theme}.png`, fullPage: true });
    await context.close();
  });
}
