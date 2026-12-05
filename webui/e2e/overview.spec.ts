import { expect, test } from '@playwright/test';

test.describe('standalone Overview', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('shows the counts and the decision log served by the contract', async ({ page }) => {
    await page.goto('/');
    const overview = page.getByRole('region', { name: 'Overview', exact: true });
    await expect(overview).toBeVisible();
    await expect(page.getByText('Waiting for your decision')).toBeVisible();
    await expect(page.getByText('examples to review')).toBeVisible();
    await expect(page.locator('#built-by-figure')).toHaveText('85%');
    await expect(page.getByText('3 from Microcks')).toBeVisible();

    const pullRequests = page.locator('#delivered-pull-requests li');
    await expect(pullRequests).toHaveCount(3);
    await expect(pullRequests.first()).toContainText('Merged automatically');
    await expect(page.getByRole('link', { name: 'acme-payments-examples-0041.zip' })).toBeVisible();

    const log = page.locator('#decision-log');
    await expect(log.getByText('auto-merged the pull request of 201 created')).toBeVisible();
    await expect(log.getByText('opened the pull request of 201 created')).toBeVisible();
    await expect(log.locator('ul.log li')).toHaveCount(4);
    await expect(page.locator('#team-rule')).toContainText('auto-accepted 1 examples');
    await expect(page.locator('#team-rule')).toContainText('on for this space');
    await expect(page.locator('#merge-rule')).toContainText('auto-merged 1 pull requests');
    await expect(page.locator('#merge-rule')).toContainText('auto-merge on for this space');
  });

  // The mock serves English labels only (it does not choose a language from Accept-Language): the switch is
  // checked on the lang attribute reaching the element and the page.
  test('switches the language to French', async ({ page }) => {
    await page.goto('/');
    await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
    await page.locator('#language').selectOption('fr');
    await expect(page.locator('html')).toHaveAttribute('lang', 'fr');
    await expect(page.locator('microcks-foundry')).toHaveAttribute('lang', 'fr');
    await expect(page.locator('#language-label')).toHaveText('Langue');
  });

  test('switches the theme to dark', async ({ page }) => {
    await page.goto('/');
    await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
    await page.locator('#theme').selectOption('deep-ink');
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await expect(page.locator('microcks-foundry')).toHaveAttribute('theme', 'deep-ink');
  });

  test('captures the page in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({
        viewport: { width: 1440, height: 1000 },
        deviceScaleFactor: 2,
        timezoneId: 'UTC',
        locale: 'en-US',
        colorScheme: theme
      });
      const page = await context.newPage();
      await page.goto('/');
      await page.locator('#theme').selectOption(picker);
      await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
      await expect(page.locator('#decision-log ul.log li')).toHaveCount(4);
      await page.screenshot({ path: `e2e-captures/standalone-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
