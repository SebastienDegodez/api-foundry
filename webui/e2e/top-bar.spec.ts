import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { KARIM, signedInAs } from './signedInPage';
import { accountButton, accountMenu, chooseTeam, inLanguage, openAccount, teamButton } from './topBar';
import { entryOf } from './menu';

// The top bar (#1162), the same on every page: the team, what the company shares, the search and the account of the person.
// Every journey ends with the RGAA check of a11ylint.ts, here in the light and the dark colours, on a computer and on a phone.

const contributor = (name: string) => ({ name, displayName: null, changeable: true, changeableApis: [] as string[] });
const ofTwoTeams = (page: Page) =>
  page.route('**/api/my-team-spaces', route => route.fulfill({ json: { spaces: [contributor('payments-team'), contributor('checkout-team')] } }));
const company = (page: Page) => page.getByRole('navigation', { name: 'Company' });

for (const [device, width, height] of [['computer', 1440, 900], ['phone', 390, 844]] as const) {
  for (const colorScheme of ['light', 'dark'] as const) {
    test.describe(`on a ${device}, in ${colorScheme} colours`, () => {
      test.use({ viewport: { width, height }, colorScheme });

      test('AC-01: the bar is the same on every page', async ({ page }) => {
        await signedInAs(page, KARIM);
        for (const address of ['/', '/#catalogue', '/#audit', '/#agents', '/#cli', '/#settings', '/#rights']) {
          await page.goto('about:blank');
          await page.goto(address);
          await expect(teamButton(page)).toHaveText('payments-team');
          // On a phone, the menu holds the catalogue.
          await expect(company(page).getByRole('button')).toHaveText(device === 'phone' ? ['Connect an agent'] : ['Catalogue', 'Connect an agent']);
          await expect(page.getByRole('combobox', { name: 'Search' })).toBeVisible();
          await expect(accountButton(page)).toHaveAccessibleName('My account: Karim Alaoui');
        }
      });

      test('AC-03: the account holds the tutorial, the language, the colours, the screens of the person and the sign-out', async ({ page }) => {
        await signedInAs(page, KARIM);
        await page.goto('/');
        const menu = await openAccount(page);
        await expect(menu).toContainText('Member of payments-team');
        await expect(menu.getByRole('button')).toHaveText([/Tutorial/, 'Français', 'English', 'Light', 'Dark', 'My agents', 'My tokens', 'Sign out']);
        const other = colorScheme === 'light' ? 'Dark' : 'Light';
        await menu.getByRole('button', { name: other, exact: true }).click();
        await expect(page.locator('html')).toHaveAttribute('data-theme', other === 'Dark' ? 'deep-ink' : 'paper');
        await page.reload();
        await expect((await openAccount(page)).getByRole('button', { name: other, exact: true })).toHaveAttribute('aria-pressed', 'true');
      });
    });
  }
}

test('AC-02: another team keeps the screen open, read again for it', async ({ page }) => {
  await ofTwoTeams(page);
  await page.goto('/#audit');
  const quality = entryOf(page, 'Quality');
  await expect(quality).toHaveAttribute('aria-current', 'page');
  const read = page.waitForRequest(request => request.url().endsWith('/api/audits') && request.headers()['foundry-team-space'] === 'checkout-team');
  await chooseTeam(page, 'checkout-team');
  await read;
  await expect(teamButton(page)).toHaveText('checkout-team');
  await expect(quality).toHaveAttribute('aria-current', 'page');
});

test('AC-04: inside Microcks, language, colours and sign-out stay those of the host', async ({ page }) => {
  await signedInAs(page, KARIM);
  await page.goto('/');
  await page.locator('microcks-foundry').evaluate(element => element.setAttribute('host', 'microcks'));
  await expect(page.getByRole('button', { name: 'Tutorial', exact: true })).toBeVisible();
  await expect(accountButton(page)).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Sign out' })).toHaveCount(0);
});

test('RGAA 8.3, 8.7: each language is read in its own tongue, and the page follows the one chosen', async ({ page }) => {
  await page.goto('/');
  await expect((await openAccount(page)).getByRole('button', { name: 'Français' })).toHaveAttribute('lang', 'fr');
  await page.keyboard.press('Escape');
  await inLanguage(page, 'Français');
  await expect(page.locator('html')).toHaveAttribute('lang', 'fr');
});

test('RGAA 12.8, 12.13: the keyboard walks the bar and its menus, and Escape gives the focus back', async ({ page }) => {
  await signedInAs(page, KARIM);
  await ofTwoTeams(page);
  await page.goto('/#catalogue');
  await expect(teamButton(page)).toBeVisible();
  const reached: string[] = [];
  for (let press = 0; press < 7; press += 1) {
    await page.keyboard.press('Tab');
    reached.push(await page.evaluate(() => {
      const focused = document.activeElement?.shadowRoot?.activeElement ?? document.activeElement;
      return focused?.getAttribute('aria-label') ?? focused?.getAttribute('role') ?? focused?.textContent ?? '';
    }));
  }
  expect(reached).toEqual(['Go to the content', 'API Foundry', 'Team: payments-team', 'Catalogue', 'Connect an agent', 'combobox', 'My account: Karim Alaoui']);

  await page.keyboard.press('Enter');
  await page.keyboard.press('Tab');
  await expect(accountMenu(page).getByRole('button', { name: 'Tutorial', exact: true })).toBeFocused();
  await page.keyboard.press('Escape');
  await expect(accountMenu(page)).toHaveCount(0);
  await expect(accountButton(page)).toBeFocused();
});

test('RGAA 12.7: the first link leads past the bar to the content', async ({ page }) => {
  await page.goto('/#catalogue');
  await expect(page.getByRole('heading', { name: 'API catalogue' })).toBeVisible();
  await page.keyboard.press('Tab');
  const skip = page.getByRole('link', { name: 'Go to the content' });
  await expect(skip).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('main')).toBeFocused();
  expect(new URL(page.url()).hash).toBe('#catalogue');
});

test('RGAA 10.4, 10.11: nothing scrolls sideways at 320 px, and every target of the bar is 44 px high', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await signedInAs(page, KARIM);
  for (const address of ['/#audit', '/#catalogue']) {
    await page.goto('about:blank');
    await page.goto(address);
    await expect(teamButton(page)).toHaveText('payments-team');
    const menu = await openAccount(page);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
    for (const target of [teamButton(page), accountButton(page), ...await company(page).getByRole('button').all(), ...await menu.getByRole('button').all()]) {
      const box = await target.boundingBox();
      expect(box!.height, await target.innerText()).toBeGreaterThanOrEqual(44);
      expect(box!.x + box!.width).toBeLessThanOrEqual(320);
    }
  }
});
