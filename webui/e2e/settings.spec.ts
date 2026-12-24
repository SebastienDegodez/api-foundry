import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The Settings screen, against the Microcks mock of e2e/foundry-api.yaml. Every endpoint has one example, served whatever
// the request: the settings read are French pull requests kept 7 days, the preview and the pull request answer the change
// of language and retention the tests make. The JSON bodies sent are checked in the browser (page.waitForRequest), they
// are the ones the HTTP API contract names.

const call = (page: Page, method: string, suffix: string) =>
  page.waitForRequest(request => request.method() === method && request.url().endsWith(suffix));

test.describe('standalone Settings', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  const nav = (page: Page) => page.getByRole('navigation', { name: 'Screens' });
  // Both settings changed: the pull request language and the retention.
  const change = async (page: Page) => {
    await page.locator('#space-language-choice').selectOption('en');
    await page.locator('#retention-days').fill('14');
  };

  test('opens from the navigation, under « Configure », and from its link', async ({ page }) => {
    await page.goto('/');
    await expect(nav(page).getByRole('heading', { name: 'Configure' })).toBeVisible();
    await nav(page).getByRole('button', { name: 'Settings' }).click();
    await expect(page.locator('#settings-title')).toHaveText('Settings');
    await expect(nav(page).getByRole('button', { name: 'Settings' })).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('.heading p')).toContainText('Space payments-team.');
    await page.goto('/#settings');
    await page.reload();
    await expect(page.locator('#settings-title')).toHaveText('Settings');
    await expect(page.locator('#waiting-title')).toHaveCount(0);
  });

  test('reads the divergence handling: the mode of the space, the APIs that override it, the update and the rules', async ({ page }) => {
    await page.goto('/#settings');
    const modes = page.locator('#divergence-handling input[type="radio"]');
    await expect(modes).toHaveCount(3);
    await expect(page.locator('input[value="alert-and-pr"]')).toBeChecked();
    await expect(page.locator('input[value="pr-only"]')).not.toBeChecked();
    await expect(modes.first()).toBeDisabled();
    await expect(page.locator('#mode-alert-and-pr-hint')).toHaveText('The PR is proposed with the alert; a person opens it.');
    await expect(page.locator('#divergence-overrides tbody tr')).toHaveCount(1);
    await expect(page.locator('#divergence-overrides tbody tr').first()).toContainText('Payments API 1.0.0');
    await expect(page.locator('#divergence-overrides tbody tr').first()).toContainText('PR only');
    await expect(page.locator('#divergence-update')).toHaveText('Contract update Documented operations only');
    await expect(page.locator('#divergence-rules tbody tr')).toHaveCount(3);
    await expect(page.locator('#divergence-rules tr.require-decision')).toContainText('required-field-absent');
    await expect(page.locator('#divergence-rules tr.require-decision')).toContainText('Require a decision');
    await expect(page.locator('#divergence-rules tr.ignore td').last()).toHaveText('Ignore');
    await expect(page.locator('#divergence-handling .read-only')).toContainText('change it there, by a pull request');
  });

  test('reads the outputs, the language, the retention and the Microcks of the space', async ({ page }) => {
    await page.goto('/#settings');
    await expect(page.locator('#outputs input[type="checkbox"]')).toHaveCount(3);
    for (const box of await page.locator('#outputs input[type="checkbox"]').all()) {
      await expect(box).toBeChecked();
      await expect(box).toBeDisabled();
    }
    await expect(page.locator('#outputs label.option.off')).toHaveCount(0);
    await expect(page.locator('#output-target')).toHaveValue('acme-payments/payments-api');
    await expect(page.locator('#space-language-choice')).toHaveValue('fr');
    await expect(page.locator('#space-language-choice option')).toHaveText(['Français', 'English']);
    await expect(page.locator('#space-language .refused')).toHaveCount(0);
    await expect(page.locator('#retention-days')).toHaveValue('7');
    await expect(page.locator('#retention-hint')).toHaveText('From 1 to 30 days. Raw traffic is never committed.');
    await expect(page.locator('#retention .refused')).toHaveCount(0);
    await expect(page.locator('#settings #microcks-status')).toHaveText('Reachable');
    await expect(page.locator('#settings #microcks-status')).toHaveClass(/reachable/);
    await expect(page.locator('#settings #microcks-url')).toHaveValue('https://microcks.acme-payments.test');
    await expect(page.locator('#settings #microcks-account')).toHaveValue('foundry-reader');
    await expect(page.locator('#settings #microcks p.warning')).toHaveCount(0);
  });

  test('reads the database of the instance, read only (#618 AC-04)', async ({ page }) => {
    await page.goto('/#settings');
    await expect(page.locator('#settings #database-status')).toHaveText('Reachable');
    await expect(page.locator('#settings #database-status')).toHaveClass(/reachable/);
    await expect(page.locator('#settings #database-mode')).toHaveValue('PostgreSQL');
    await expect(page.locator('#settings #database-mode')).toHaveAttribute('readonly', '');
    await expect(page.locator('#settings #database p.warning')).toHaveCount(0);
  });

  test('says nothing changed, and sends nothing, when Save is pressed on the settings as they were read', async ({ page }) => {
    await page.goto('/#settings');
    await expect(page.locator('#retention-days')).toHaveValue('7');
    let previewed = false;
    page.on('request', request => {
      previewed ||= request.url().endsWith('/api/team-folder/settings/preview');
    });
    await page.locator('.save button').click();
    await expect(page.locator('.save .hint')).toHaveText('Nothing changed: no pull request to propose.');
    await page.locator('#retention-days').fill('8');
    await expect(page.locator('.save .hint')).toHaveCount(0);
    expect(previewed).toBe(false);
  });

  test('previews the changed language and retention as the pull request on config.yaml, then opens it', async ({ page }) => {
    await page.goto('/#settings');
    await expect(page.locator('#retention-days')).toHaveValue('7');
    await change(page);
    const previewing = call(page, 'POST', '/api/team-folder/settings/preview');
    await page.locator('.save button').click();
    expect((await previewing).postDataJSON()).toEqual({ language: 'en', retentionDays: '14' });
    await expect(page.locator('#settings-change-heading')).toHaveText('Pull request preview');
    await expect(page.locator('.change .chips .chip')).toHaveText([
      'Target repository acme-payments/payments-api', 'Base branch main', 'Branch foundry/settings']);
    await expect(page.locator('#settings-files-heading')).toHaveText('Files · 1');
    await expect(page.locator('#settings-diff-heading code')).toHaveText('.foundry/config.yaml');
    await expect(page.locator('#settings-diff div')).toHaveText([
      '- prLanguage: fr', '+ prLanguage: en', '  traffic:', '-   retentionDays: 7', '+   retentionDays: 14']);
    await expect(page.locator('#settings-diff .added')).toHaveCount(2);
    await expect(page.locator('#settings-diff .removed')).toHaveCount(2);
    await expect(page.locator('.file .added-count')).toHaveText('+2');
    await expect(page.locator('.file .removed-count')).toHaveText('−2');
    await expect(page.locator('#settings-change-title')).toHaveValue('foundry: update the settings of the team space');
    await expect(page.locator('#settings-body')).toHaveValue(/Opened from the Settings screen/);
    await page.locator('#settings-target').selectOption('azure-devops:contoso/Payments/order-api');
    await page.locator('#settings-base').fill('develop');
    await expect(page.locator('.change .chips .chip').first()).toHaveText('Target repository contoso/Payments/order-api');
    const button = page.locator('.target button.primary');
    await expect(button).toHaveText('Open PR on Azure DevOps');
    const opening = call(page, 'POST', '/api/team-folder/settings/pull-request');
    await button.click();
    expect((await opening).postDataJSON()).toEqual({
      language: 'en', retentionDays: '14', forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'develop'
    });
    await expect(page.locator('p.opened')).toHaveText('Pull request opened: https://github.com/acme-payments/payments-api/pull/16');
    await expect(page.locator('p.opened a')).toHaveAttribute('href', 'https://github.com/acme-payments/payments-api/pull/16');
    await expect(button).toBeDisabled();
  });

  test('sends only the setting that changed', async ({ page }) => {
    await page.goto('/#settings');
    await expect(page.locator('#retention-days')).toHaveValue('7');
    await page.locator('#retention-days').fill(' 21 ');
    const previewing = call(page, 'POST', '/api/team-folder/settings/preview');
    await page.locator('.save button').click();
    expect((await previewing).postDataJSON()).toEqual({ retentionDays: '21' });
    const opening = call(page, 'POST', '/api/team-folder/settings/pull-request');
    await page.locator('.target button.primary').click();
    expect((await opening).postDataJSON()).toEqual({ retentionDays: '21', forge: 'github', repository: 'acme-payments/payments-api', base: 'main' });
  });

  test('drops the preview when the language or the retention it was made from is changed again', async ({ page }) => {
    await page.goto('/#settings');
    await expect(page.locator('#retention-days')).toHaveValue('7');
    await change(page);
    await page.locator('.save button').click();
    await expect(page.locator('#settings-change-heading')).toBeVisible();
    await page.locator('#retention-days').fill('15');
    await expect(page.locator('#settings-change-heading')).toHaveCount(0);
    await page.locator('.save button').click();
    await expect(page.locator('#settings-change-heading')).toBeVisible();
    await page.locator('#space-language-choice').selectOption('fr');
    await expect(page.locator('#settings-change-heading')).toHaveCount(0);
  });

  for (const [name, theme] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
    test(`A2.2: Lucas, Contributor, reads the settings and which right is missing to change them (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.route('**/api/team-folder/settings', route => route.fulfill({ json: {
        language: 'fr', languageValid: true, retentionDays: '7', retentionValid: true, retentionMinimum: 1, retentionMaximum: 30, manageable: false
      } }));
      await page.goto('/#settings');
      const save = page.getByRole('button', { name: 'Save' });
      await expect(save).toHaveAccessibleDescription(/« Team context: Manage »/);
      await expect(save).toBeDisabled();
      const retention = page.getByLabel('Keep received traffic for');
      await expect(retention).toHaveValue('7');
      await expect(retention).toBeDisabled();
      await expect(page.getByLabel('Pull requests and reports for this space')).toBeDisabled();
      await expect(page.getByRole('region', { name: 'Microcks' }).getByText('Reachable')).toBeVisible();
      await page.screenshot({ path: `e2e-captures/settings-missing-right-${name}.png`, fullPage: true });
    });
  }

  test('captures the screen in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({
        viewport: { width: 1440, height: 1000 },
        deviceScaleFactor: 2,
        timezoneId: 'UTC',
        locale: 'en-US',
        colorScheme: theme
      });
      const page = await context.newPage();
      await page.goto('/#settings');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await expect(page.locator('#divergence-rules tbody tr')).toHaveCount(3);
      await expect(page.locator('#settings #microcks-status')).toHaveText('Reachable');
      await expect(page.locator('#retention-days')).toHaveValue('7');
      await change(page);
      await page.locator('.save button').click();
      await expect(page.locator('#settings-diff div')).toHaveCount(5);
      await page.screenshot({ path: `e2e-captures/settings-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
