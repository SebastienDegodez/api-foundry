import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { chooseTeam, teamButton } from './topBar';

// The team space a person works in and what a reader sees of it (A2.2), against the Microcks mock of e2e/foundry-api.yaml,
// whose one example is a person of payments-team alone: a test that needs other roles answers them itself.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 900 } });

const withRoles = (page: Page, ...spaces: { name: string; changeable: boolean; changeableApis: string[] }[]) =>
  page.route('**/api/my-team-spaces', route => route.fulfill({ json: { spaces } }));
const reader = { name: 'payments-team', changeable: false, changeableApis: [] as string[] };
const why = 'Missing rights: « API: Modify » and « Traffic: Modify ». An administrator can give them to you.';

test('AC-01: a contributor reviews without any notice, and has no space to choose', async ({ page }) => {
  await page.goto('/?proposal=prop-0042');
  await expect(page.getByRole('button', { name: 'Accept', exact: true }).first()).toBeEnabled();
  await expect(page.getByText(why)).toHaveCount(0);
  await teamButton(page).click();
  await expect(page.getByRole('group', { name: 'Team: payments-team' }).getByRole('button')).toHaveText(['payments-team', 'Join another team']);
});

test('AC-02: Karim, Reader, sees the proposal; its actions are disabled and say which right is missing', async ({ page }) => {
  await withRoles(page, reader);
  await page.goto('/?proposal=prop-0042');
  await expect(page.getByRole('list', { name: 'Examples' })).toBeVisible();
  for (const name of ['Accept', 'Edit', 'Reject']) {
    await expect(page.getByRole('button', { name, exact: true }).first()).toBeDisabled();
  }
  const approve = page.getByRole('button', { name: 'Approve', exact: true });
  await expect(approve).toBeDisabled();
  await expect(approve).toHaveAccessibleDescription(`You are a Reader of payments-team: you see everything, you change nothing. ${why}`);
});

test('#877: a Reader given one API reviews its proposal, and is told which API that is', async ({ page }) => {
  await withRoles(page, { ...reader, changeableApis: ['Acme Payments API'] });
  await page.goto('/?proposal=prop-0042');
  await expect(page.getByText('You are a Reader of payments-team: you see everything, you change only Acme Payments API.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Accept', exact: true }).first()).toBeEnabled();
  await expect(page.getByRole('button', { name: 'Approve', exact: true })).toBeEnabled();
});

test('#877: a Reader given another API still changes nothing in this proposal', async ({ page }) => {
  await withRoles(page, { ...reader, changeableApis: ['Another API'] });
  await page.goto('/?proposal=prop-0042');
  await expect(page.getByRole('button', { name: 'Accept', exact: true }).first()).toBeDisabled();
  await expect(page.getByRole('button', { name: 'Approve', exact: true })).toBeDisabled();
});

test('a person of two spaces chooses the one they work in, named in each request', async ({ page }) => {
  await withRoles(page, { name: 'checkout-team', changeable: true, changeableApis: [] }, reader);
  await page.goto('/#overview');
  const picker = teamButton(page);
  await expect(picker).toHaveText('checkout-team');
  await expect(page.getByText(why)).toHaveCount(0);
  // The page may still be reading the settings of the first space: only the request that names the new one counts.
  const read = page.waitForRequest(request =>
    request.url().endsWith('/api/team-space') && request.headers()['foundry-team-space'] === 'payments-team');
  await chooseTeam(page, 'payments-team');
  await read;
  await expect(page.getByText(why)).toBeVisible();
  await page.reload();
  await expect(picker).toHaveText('payments-team');
});

for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
  test(`captures the review of a reader (${theme})`, async ({ browser }) => {
    const context = await browser.newContext({ viewport: { width: 1280, height: 900 }, deviceScaleFactor: 2, timezoneId: 'UTC', locale: 'en-US' });
    const page = await context.newPage();
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), picker);
    await withRoles(page, { name: 'checkout-team', changeable: true, changeableApis: [] }, reader);
    await page.addInitScript(() => window.localStorage.setItem('foundry.team-space', 'payments-team'));
    await page.goto('/?proposal=prop-0042');
    await expect(page.getByText(why)).toBeVisible();
    await expect(page.getByRole('list', { name: 'Examples' })).toBeVisible();
    await page.screenshot({ path: `e2e-captures/reader-${theme}.png` });
    await context.close();
  });
}
