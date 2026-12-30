import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The tutorial, against the Microcks mock of e2e/foundry-api.yaml: the menu of the top bar (the tour of the page open,
// then the main journeys), the page blurred around the zone of a step with its text in a large panel, the numbers of a
// page tour that lead straight to a zone, and the interactive steps.

const card = (page: Page) => page.getByRole('dialog');
const open = async (page: Page, choice: RegExp) => {
  await page.getByRole('button', { name: 'Tutorial', exact: true }).click();
  await page.locator('#tutorial-menu').getByRole('button', { name: choice }).click();
};

test.describe('standalone tutorial', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('offers the tour of the page open, then the main journeys', async ({ page }) => {
    await page.goto('/#audit');
    await page.getByRole('button', { name: 'Tutorial', exact: true }).click();
    const menu = page.locator('#tutorial-menu');
    await expect(menu.getByRole('region', { name: 'This page' })).toContainText('Tour of Quality');
    await expect(menu.getByRole('region', { name: 'Main journeys' }).getByRole('button')).toHaveCount(8);
    await page.keyboard.press('Escape');
    await expect(menu).toHaveCount(0);
  });

  test('blurs the page around the zone of the step and tells a newcomer what it is for', async ({ page }) => {
    await page.goto('/#audit');
    await expect(page.getByRole('region', { name: 'Contracts', exact: true }).getByRole('button')).toHaveCount(4);
    await open(page, /Tour of Quality/);
    await expect(card(page).getByRole('heading')).toHaveText('Quality');
    await expect(page.locator('.tutorial-blur.whole')).toHaveCount(1);
    await expect(card(page).locator('.text')).not.toBeEmpty();
    await expect(card(page).getByRole('term')).toHaveCount(0);
    await page.getByRole('button', { name: 'Next' }).click();
    await page.getByRole('button', { name: 'Next' }).click();
    await expect(card(page).getByRole('heading')).toHaveText('Contracts');
    await expect(page.locator('.tutorial-blur:not(.whole)')).toHaveCount(4);
    await expect(page.locator('.tutorial-halo')).toBeVisible();
    await expect(card(page)).toContainText('Your turn: click the highlighted element');
  });

  test('numbers every zone of the page tour and goes straight to the one picked', async ({ page }) => {
    await page.goto('/#audit');
    await expect(page.getByRole('region', { name: 'Payments API 1.0.0' })).toBeVisible();
    await open(page, /Tour of Quality/);
    await page.getByRole('button', { name: 'Next' }).click();
    await page.getByRole('button', { name: 'Next' }).click();
    const marks = page.locator('.tutorial-mark');
    await expect(marks.first()).toBeVisible();
    expect(await marks.count()).toBeGreaterThanOrEqual(3);
    const zones = card(page).getByRole('navigation', { name: 'Zones of this screen' });
    await expect(zones.getByRole('button', { name: '3 Contracts' })).toHaveAttribute('aria-current', 'step');
    await zones.getByRole('button', { name: '4 Findings' }).click();
    await expect(card(page).getByRole('heading')).toHaveText('Findings');
    await expect(card(page)).toContainText('Step 4 of 16');
    await page.locator('.tutorial-mark[title="The fix"]').click();
    await expect(card(page).getByRole('heading')).toHaveText('The fix');
  });

  test('goes on by itself once the person does what an interactive step asks', async ({ page }) => {
    await page.goto('/#audit');
    await expect(page.getByRole('region', { name: 'Contracts', exact: true }).getByRole('button')).toHaveCount(4);
    await open(page, /Tour of Quality/);
    await page.getByRole('button', { name: 'Next' }).click();
    await page.getByRole('button', { name: 'Next' }).click();
    await expect(card(page)).toContainText('Step 3 of 16');
    await page.getByRole('region', { name: 'Contracts', exact: true }).getByRole('button').nth(1).click();
    await expect(card(page)).toContainText('Step 4 of 16');
    await expect(card(page).getByRole('heading')).toHaveText('Findings');
  });

  test('walks a journey across its screens, and closes on Escape', async ({ page }) => {
    await page.goto('/');
    await open(page, /Discover Foundry/);
    await expect(card(page).getByRole('heading')).toHaveText('Overview');
    await page.getByRole('button', { name: 'Next' }).click();
    await page.getByRole('button', { name: 'Next' }).click();
    await expect(card(page).getByRole('heading')).toHaveText('Generate');
    await expect(page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Generate' })).toHaveAttribute('aria-current', 'page');
    await page.keyboard.press('Escape');
    await expect(card(page)).toHaveCount(0);
  });

  test('captures the tour of a page and a journey in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({
        viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 2, timezoneId: 'UTC', locale: 'en-US', colorScheme: theme
      });
      const page = await context.newPage();
      await page.goto('/#audit');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await expect(page.getByRole('region', { name: 'Payments API 1.0.0' })).toBeVisible();
      await open(page, /Tour of Quality/);
      await page.getByRole('button', { name: 'Next' }).click();
      await page.getByRole('button', { name: 'Next' }).click();
      await page.getByRole('button', { name: 'Skip' }).click();
      await expect(page.locator('.tutorial-halo')).toBeVisible();
      await page.waitForTimeout(400);
      await page.screenshot({ path: `e2e-captures/tutorial-tour-${theme}.png` });
      await page.keyboard.press('Escape');
      await page.goto('/');
      await open(page, /Discover Foundry/);
      await expect(card(page).getByRole('heading')).toHaveText('Overview');
      await page.screenshot({ path: `e2e-captures/tutorial-journey-${theme}.png` });
      await page.keyboard.press('Escape');
      await page.setViewportSize({ width: 1650, height: 866 });
      await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Settings' }).click();
      await expect(page.locator('#microcks')).toBeVisible();
      await open(page, /Tour of the Settings/);
      await page.getByRole('button', { name: 'Next' }).click();
      await expect(card(page).getByRole('heading')).toHaveText('Microcks');
      await page.waitForTimeout(600);
      await page.screenshot({ path: `e2e-captures/tutorial-settings-${theme}.png` });
      await page.keyboard.press('Escape');
      await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: /^Quality/ }).click();
      await expect(page.getByRole('region', { name: 'Payments API 1.0.0' })).toBeVisible();
      await open(page, /Tour of Quality/);
      await page.getByRole('button', { name: 'Next' }).click();
      await page.getByRole('button', { name: 'Next' }).click();
      await page.getByRole('button', { name: 'Skip' }).click();
      await expect(card(page).getByRole('heading')).toHaveText('Findings');
      await page.waitForTimeout(600);
      await page.screenshot({ path: `e2e-captures/tutorial-findings-${theme}.png` });
      await page.keyboard.press('Escape');
      await page.setViewportSize({ width: 1116, height: 660 });
      await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Generate' }).click();
      await expect(page.locator('#microcks-api')).toBeVisible();
      await open(page, /Deliver examples/);
      await page.getByRole('button', { name: 'Next' }).click();
      await expect(page.locator('.tutorial-halo.act')).toBeVisible();
      await page.waitForTimeout(600);
      await page.screenshot({ path: `e2e-captures/tutorial-control-${theme}.png` });
      for (let step = 0; step < 5; step++) {
        await card(page).getByRole('button', { name: /^(Next|Skip)$/ }).click();
      }
      await expect(card(page).getByRole('heading')).toHaveText('Generate');
      await expect(page.locator('.tutorial-halo.act')).toBeInViewport();
      await page.waitForTimeout(800);
      await page.screenshot({ path: `e2e-captures/tutorial-button-${theme}.png` });
      await context.close();
    }
  });
});
