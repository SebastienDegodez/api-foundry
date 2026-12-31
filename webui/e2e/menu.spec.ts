import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { entryOf, menu, openScreen } from './menu';
import { KARIM, signedInAs } from './signedInPage';

// The menu of the team (#1164), the same beside the catalogue as beside the screens of the team, over the page on a phone. Every journey
// ends with the RGAA check of a11ylint.ts, here in the light and the dark colours, on a computer and on a phone.

const TEAM = ['Overview', 'Quality', 'Examples', 'Workflows', 'Settings'];
const opener = (page: Page) => page.getByRole('banner').getByRole('button', { name: 'Menu', exact: true });
const dialog = (page: Page) => page.getByRole('dialog', { name: 'Menu' });
const title = (page: Page, name: string) => page.getByRole('heading', { level: 2, name, exact: true });
const tabs = (page: Page, gathering: string) => page.getByRole('main').getByRole('navigation', { name: gathering, exact: true }).getByRole('button');
const administering = (page: Page, manageable: boolean) =>
  page.route('**/api/admin/team-spaces', route => route.fulfill({ json: { spaces: [], manageable, names: [], decisions: [] } }));
// The names of the entries, without the figure of what waits there.
const entries = async (page: Page) => (await menu(page).getByRole('button').allTextContents()).map(text => text.replace(/\d+$/, ''));
const overflow = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);

for (const colorScheme of ['light', 'dark'] as const) {
  test.describe(`on a computer, in ${colorScheme} colours`, () => {
    test.use({ viewport: { width: 1440, height: 900 }, colorScheme });

    test('AC-01, AC-02: Nadia arrives on the catalogue, beside the menu of the team, the same on every page', async ({ page }) => {
      await signedInAs(page, KARIM);
      await administering(page, false);
      await page.goto('/');
      await expect(title(page, 'API catalogue')).toBeVisible();
      await expect(page).toHaveTitle('Catalogue · API Foundry');
      for (const address of ['/', '/#audit', '/#workflows', '/#agents', '/#tokens']) {
        await page.goto('about:blank');
        await page.goto(address);
        await expect.poll(() => entries(page)).toEqual(TEAM);
      }
      await openScreen(page, 'Quality');
      await expect(entryOf(page, 'Quality')).toHaveAttribute('aria-current', 'page');
      await expect(page).toHaveTitle('Quality · API Foundry');
    });

    test('AC-05: the recent changes of every API are a tab of the catalogue', async ({ page }) => {
      await page.goto('/');
      await expect(tabs(page, 'Catalogue')).toHaveText(['APIs', 'Changes']);
      await tabs(page, 'Catalogue').last().click();
      await expect(title(page, 'Changes')).toBeVisible();
      await expect(tabs(page, 'Catalogue').last()).toHaveAttribute('aria-current', 'page');
      await expect(page).toHaveTitle('Changes · API Foundry');
    });
  });

  for (const [device, width, height] of [['phone', 390, 844], ['narrow phone', 320, 640]] as const) {
    test.describe(`on a ${device}, in ${colorScheme} colours`, () => {
      test.use({ viewport: { width, height }, colorScheme });

      test('AC-04: the menu opens over the page, keeps the focus and gives it back', async ({ page }) => {
        await signedInAs(page, KARIM);
        await administering(page, false);
        await page.goto('/#workflows');
        await expect(menu(page)).toHaveCount(0);
        await opener(page).click();
        await expect.poll(() => entries(page)).toEqual(['Catalogue', 'Connect an agent', ...TEAM]);
        for (let press = 0; press < 12; press += 1) {
          await page.keyboard.press('Tab');
          expect(await dialog(page).evaluate(opened => {
            const focused = (opened.getRootNode() as ShadowRoot).activeElement;
            // Past the last entry, the browser may offer its own bar, never the page behind.
            return focused === null || opened.contains(focused);
          })).toBe(true);
        }
        await page.keyboard.press('Escape');
        await expect(dialog(page)).toHaveCount(0);
        await expect(opener(page)).toBeFocused();

        await opener(page).click();
        await entryOf(page, 'Quality').click();
        await expect(dialog(page)).toHaveCount(0);
        await expect(title(page, 'Quality')).toBeVisible();
        expect(await overflow(page)).toBe(0);
        // The RGAA check reads the page with its menu open.
        await opener(page).click();
        await expect(dialog(page)).toBeVisible();
      });
    });
  }
}

test('AC-01: Lou, of no team, arrives on the catalogue without a menu', async ({ page }) => {
  await page.route('**/api/my-team-spaces', route => route.fulfill({ json: { spaces: [] } }));
  await administering(page, false);
  await page.goto('/');
  await expect(title(page, 'API catalogue')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Join a team' })).toBeVisible();
  await expect(menu(page)).toHaveCount(0);
});

test('AC-02: the Administration is offered to who administers the instance only', async ({ page }) => {
  await administering(page, true);
  await page.goto('/');
  await expect.poll(() => entries(page)).toEqual([...TEAM, 'Administration']);
});

for (const [link, gathering, tab] of [['#generate', 'Examples', 'Generate'], ['#sources', 'Settings', 'Sources'], ['#context', 'Settings', 'Context'],
  ['#rights', 'Settings', 'Rights'], ['#settings', 'Settings', 'General'], ['#changes', 'Catalogue', 'Changes']] as const) {
  test(`AC-03: the link ${link} opens the tab « ${tab} » of ${gathering}`, async ({ page }) => {
    await page.goto(`/${link}`);
    await expect(tabs(page, gathering).filter({ hasText: tab })).toHaveAttribute('aria-current', 'page');
  });
}

test('AC-03: the links of the screens gone open the ones that took them over', async ({ page }) => {
  for (const [link, heading] of [['#divergences', 'Quality'], ['#quality', 'API catalogue'], ['#review', 'API catalogue']] as const) {
    await page.goto('about:blank');
    await page.goto(`/${link}`);
    await expect(title(page, heading)).toBeVisible();
  }
});

test('RGAA 9.2, 12.6: one header and one main, and each navigation has its own name', async ({ page }) => {
  await page.goto('/#sources');
  await expect(page.getByRole('main')).toHaveCount(1);
  await expect(menu(page)).toBeVisible();
  await expect(page.getByRole('navigation', { name: 'Company' })).toHaveCount(1);
  await expect(page.getByRole('navigation', { name: 'Settings', exact: true })).toHaveCount(1);
  await expect(page.getByRole('navigation')).toHaveCount(3);
});
