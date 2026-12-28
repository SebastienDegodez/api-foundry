import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The tutorial on the pages of the portal, against the Microcks mock of e2e/foundry-api.yaml: the launcher stays in the
// top bar of the portal, the tour of the catalogue walks its zones, the tour of the page of an API opens each tab for
// the zones it holds (the « Replayed impact » column of « Changes », the migrations of the teams under its calendar),
// and the journey of the portal follows a consumer from the catalogue to the page for agents. The mock serves English
// labels only. Elements are found by role, label and text.

const card = (page: Page) => page.getByRole('dialog');
const heading = (page: Page) => card(page).getByRole('heading', { level: 2 });
const zones = (page: Page) => card(page).getByRole('navigation', { name: 'Zones of this screen' });
const next = (page: Page) => card(page).getByRole('button', { name: /^(Next|Skip)$/ });

const launch = async (page: Page, region: 'This page' | 'Main journeys', choice: RegExp) => {
  await page.getByRole('banner').getByRole('button', { name: 'Tutorial', exact: true }).click();
  await page.getByRole('region', { name: region }).getByRole('button', { name: choice }).click();
};

const openPayments = async (page: Page) => {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: 'acme-payments', exact: true }).first().click();
  await page.getByRole('tab', { name: 'Changes', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'v2.4.1 → v3.0.0' })).toBeVisible();
};

test.describe('the tutorial on the pages of the portal', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('walks the catalogue from the launcher of the top bar of the portal', async ({ page }) => {
    await page.goto('/#catalogue');
    await expect(page.getByRole('heading', { level: 2, name: 'API catalogue' })).toBeVisible();
    await expect(page.getByRole('navigation', { name: 'Screens' })).toHaveCount(0);
    await launch(page, 'This page', /Tour of the Catalogue/);
    await expect(heading(page)).toHaveText('Catalogue');
    await next(page).click();
    await expect(heading(page)).toHaveText('Search');
    await zones(page).getByRole('button', { name: /Filters$/ }).click();
    await expect(heading(page)).toHaveText('Filters');
    await expect(card(page)).toContainText('Step 4 of 6');
    await zones(page).getByRole('button', { name: /API cards$/ }).click();
    await expect(heading(page)).toHaveText('API cards');
    await page.keyboard.press('Escape');
    await expect(card(page)).toHaveCount(0);
  });

  test('walks « Quality » from the launcher of the top bar of the portal', async ({ page }) => {
    await page.goto('/#quality');
    await expect(page.getByRole('heading', { level: 2, name: 'Quality of the APIs' })).toBeVisible();
    await launch(page, 'This page', /Tour of Quality/);
    await zones(page).getByRole('button', { name: /Catalogue reliability$/ }).click();
    await expect(heading(page)).toHaveText('Catalogue reliability');
    await next(page).click();
    await expect(heading(page)).toHaveText('Compare the APIs');
    await page.keyboard.press('Escape');
  });

  test('opens on the page of an API the tab that holds the zone of the step', async ({ page }) => {
    await openPayments(page);
    await launch(page, 'This page', /Tour of the page of an API/);
    await expect(heading(page)).toHaveText('The page of an API');
    await zones(page).getByRole('button', { name: /Audit summary$/ }).click();
    await expect(heading(page)).toHaveText('Audit summary');
    await expect(page.getByRole('tab', { name: 'Quality' })).toHaveAttribute('aria-selected', 'true');
    await zones(page).getByRole('button', { name: /The Changes tab$/ }).click();
    await expect(card(page)).toContainText('Your turn: click the highlighted element');
    await page.getByRole('tab', { name: 'Changes' }).click();
    await expect(heading(page)).toHaveText('Your subscription');
    await zones(page).getByRole('button', { name: /Replayed impact$/ }).click();
    await expect(heading(page)).toHaveText('Replayed impact');
    await expect(page.getByRole('columnheader', { name: 'Replayed impact' })).toBeInViewport();
    await zones(page).getByRole('button', { name: /Team migrations$/ }).click();
    await expect(heading(page)).toHaveText('Team migrations');
    await expect(page.getByText('2 / 5 teams migrated · verified on 2026-12-09 at 10:20')).toBeInViewport();
  });

  test('follows a consumer from the catalogue to the page for agents', async ({ page }) => {
    await page.goto('/#catalogue');
    await launch(page, 'Main journeys', /Discover an API/);
    await expect(heading(page)).toHaveText('Catalogue');
    for (let step = 0; step < 4; step += 1) await next(page).click();
    await expect(heading(page)).toHaveText('The page of an API');
    await expect(card(page)).toContainText('Open one from the catalogue');
    await page.getByRole('button', { name: 'acme-payments', exact: true }).first().click();
    await expect(card(page)).not.toContainText('Open one from the catalogue');
    while (!(await heading(page).textContent())?.startsWith('For agents')) await next(page).click();
    await expect(page.getByRole('navigation', { name: 'Portal' }).getByRole('button', { name: 'For agents' })).toHaveAttribute('aria-current', 'page');
    await page.keyboard.press('Escape');
  });

  test('captures the tutorial on the catalogue, the page of an API and the page for agents in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({
        viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 2, timezoneId: 'UTC', locale: 'en-US', colorScheme: theme
      });
      const page = await context.newPage();
      await page.goto('/#catalogue');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await expect(page.getByRole('heading', { level: 2, name: 'API catalogue' })).toBeVisible();
      await launch(page, 'This page', /Tour of the Catalogue/);
      await zones(page).getByRole('button', { name: /Filters$/ }).click();
      await page.waitForTimeout(600);
      await page.screenshot({ path: `e2e-captures/tutorial-portal-catalogue-${theme}.png` });
      await page.keyboard.press('Escape');
      await page.getByRole('button', { name: 'acme-payments', exact: true }).first().click();
      await page.getByRole('tab', { name: 'Changes', exact: true }).click();
      await expect(page.getByRole('heading', { name: 'v2.4.1 → v3.0.0' })).toBeVisible();
      await launch(page, 'This page', /Tour of the page of an API/);
      await zones(page).getByRole('button', { name: /Replayed impact$/ }).click();
      await page.waitForTimeout(800);
      await page.screenshot({ path: `e2e-captures/tutorial-portal-api-impact-${theme}.png` });
      await zones(page).getByRole('button', { name: /Team migrations$/ }).click();
      await page.waitForTimeout(800);
      await page.screenshot({ path: `e2e-captures/tutorial-portal-api-migrations-${theme}.png` });
      await page.keyboard.press('Escape');
      await page.getByRole('navigation', { name: 'Portal' }).getByRole('button', { name: 'For agents' }).click();
      await expect(page.getByRole('heading', { level: 2, name: 'Connect an AI agent' })).toBeVisible();
      await launch(page, 'This page', /Tour of For agents/);
      await zones(page).getByRole('button', { name: /Connect your agent$/ }).click();
      await page.waitForTimeout(600);
      await page.screenshot({ path: `e2e-captures/tutorial-portal-agents-${theme}.png` });
      await context.close();
    }
  });
});
