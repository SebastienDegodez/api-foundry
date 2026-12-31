import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { KARIM, signedInAs } from './signedInPage';

// « Connect an agent » of the top bar (#1163): the address and the command to copy without leaving the screen open. Every journey ends
// with the RGAA check of a11ylint.ts with the panel open, in the light and the dark colours, on a computer and on a phone.

const ADDRESS = 'https://foundry.acme.example/mcp/api-foundry/catalogue';
const opener = (page: Page) => page.getByRole('button', { name: 'Connect an agent', exact: true });
const panel = (page: Page) => page.getByRole('group', { name: 'Connect an agent' });
const publishing = (page: Page, address: string | null) =>
  page.route('**/api/portal/agents', async route => {
    const answer = await route.fetch();
    await route.fulfill({ response: answer, json: { ...await answer.json(), address } });
  });

test.use({ permissions: ['clipboard-read', 'clipboard-write'] });

for (const [device, width, height] of [['computer', 1440, 900], ['phone', 390, 844], ['narrow phone', 320, 640]] as const) {
  for (const colorScheme of ['light', 'dark'] as const) {
    test.describe(`on a ${device}, in ${colorScheme} colours`, () => {
      test.use({ viewport: { width, height }, colorScheme });

      test('AC-01, AC-02: Nadia copies the address, then the command, and stays on Quality', async ({ page }) => {
        await signedInAs(page, KARIM);
        await publishing(page, ADDRESS);
        await page.goto('/#audit');
        await expect(page.getByRole('heading', { level: 2, name: 'Quality', exact: true })).toBeVisible();
        await opener(page).click();
        const copied = () => page.evaluate(() => navigator.clipboard.readText());

        await panel(page).getByRole('button', { name: 'Copy the MCP address' }).click();
        await expect(panel(page).getByRole('status')).toHaveText('The MCP address is copied.');
        expect(await copied()).toBe(ADDRESS);
        await panel(page).getByRole('button', { name: 'Copy the command for Claude Code' }).click();
        await expect(panel(page).getByRole('status')).toHaveText('The command is copied.');
        expect(await copied()).toBe(`claude mcp add --transport http api-foundry ${ADDRESS}`);

        await expect(page.getByRole('heading', { level: 2, name: 'Quality', exact: true })).toBeVisible();
        const box = await panel(page).boundingBox();
        expect(box!.x).toBeGreaterThanOrEqual(0);
        expect(box!.x + box!.width).toBeLessThanOrEqual(width);
      });
    });
  }
}

test('AC-03: Lou, of no team, is led to the teams they may join', async ({ page }) => {
  await page.route('**/api/my-team-spaces', route => route.fulfill({ json: { spaces: [] } }));
  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto('/#catalogue');
  // The bar of a person of no team holds on one line too.
  const line = async (name: RegExp) => (await page.getByRole('button', { name }).first().boundingBox())!.y;
  expect(await line(/^My account/)).toBeLessThan(await line(/^Join a team/) + 22);
  await opener(page).click();
  await expect(panel(page)).toContainText('An agent works for a team');
  await panel(page).getByRole('button', { name: 'Join a team' }).click();
  await expect(page.getByRole('heading', { level: 2, name: 'You belong to no space' })).toBeVisible();
});

test('AC-04: an instance without an address says so, with nothing to copy', async ({ page }) => {
  await publishing(page, null);
  await page.goto('/#catalogue');
  await opener(page).click();
  await expect(panel(page)).toContainText('This instance publishes no address of API Foundry MCP yet.');
  await expect(panel(page).getByRole('button', { name: /^Copy/ })).toHaveCount(0);
});
