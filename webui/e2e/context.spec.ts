import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The Context screen, against the Microcks mock of e2e/foundry-api.yaml. Every endpoint has one example, served whatever
// the request; the dictionaries are previewed and opened through POST /api/team-folder/dictionaries/{name}/…, whose path
// parameter is dispatched on currencies.yaml. The JSON bodies sent are checked in the browser (page.waitForRequest),
// they are the ones the HTTP API contract names. The discards answer the list as it then reads (one value less).

const call = (page: Page, method: string, suffix: string) =>
  page.waitForRequest(request => request.method() === method && request.url().endsWith(suffix));

test.describe('standalone Context', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  const nav = (page: Page) => page.getByRole('navigation', { name: 'Screens' });

  test('opens from the navigation, under « Configure », and from its link', async ({ page }) => {
    await page.goto('/');
    await expect(nav(page).getByRole('heading', { name: 'Configure' })).toBeVisible();
    await nav(page).getByRole('button', { name: 'Context' }).click();
    await expect(page.locator('#context-heading')).toHaveText('Context');
    await expect(nav(page).getByRole('button', { name: 'Context' })).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('#dictionaries tbody tr')).toHaveCount(2);
    await page.goto('/#context');
    await page.reload();
    await expect(page.locator('#context-heading')).toHaveText('Context');
    await expect(page.locator('#waiting-title')).toHaveCount(0);
  });

  test('lists the algorithms, with their state and what their switch names that changes nothing', async ({ page }) => {
    await page.goto('/#context');
    await expect(page.locator('#algorithms tbody tr')).toHaveCount(3);
    const boundary = page.locator('#algorithms tbody tr').nth(1);
    await expect(boundary.locator('code')).toHaveText('boundary.values');
    await expect(boundary.locator('.version')).toHaveText('v1');
    await expect(boundary.locator('td').nth(1)).toHaveText('Min, max and just outside, from minimum, maximum, lengths');
    await expect(boundary.locator('input[type="checkbox"]')).toBeChecked();
    await expect(boundary.locator('input[type="checkbox"]')).toBeDisabled();
    await expect(boundary.locator('.state')).toHaveText('On');
    const off = page.locator('#algorithms tbody tr').nth(2);
    await expect(off).toHaveClass(/disabled/);
    await expect(off.locator('input[type="checkbox"]')).not.toBeChecked();
    await expect(page.locator('#algorithms tbody tr').first().locator('.state')).toHaveText('Always on');
    await expect(page.locator('#algorithm-warnings li')).toHaveText([
      'disabledAlgorithms names made.up, which is no algorithm of the catalogue: nothing is switched off.',
      'disabledAlgorithms names schema.example, which no technique selects: it cannot be switched off and stays on.'
    ]);
  });

  test('lists the audit rules of the team with their level and the OWASP category of a security rule', async ({ page }) => {
    await page.goto('/#context');
    await expect(page.locator('#audit-rules .ruleset')).toHaveText('Ruleset acme-payments v2');
    await expect(page.locator('#audit-rules tbody tr')).toHaveCount(3);
    await expect(page.locator('#audit-rules tr.rule.warning .setting')).toContainText('Warning');
    await expect(page.locator('#audit-rules tr.rule.disabled .setting')).toContainText('Disabled');
    const security = page.locator('#audit-rules tr.rule.error');
    await expect(security.locator('code')).toHaveText('security.authentication');
    await expect(security.locator('td').nth(1)).toHaveText('Authentication missing · API2:2023');
    await expect(security.locator('.setting')).toHaveText('✕ Error');
  });

  test('shows the memory, the values seen in traffic, the skills and agents with the refused files, and the engines', async ({ page }) => {
    await page.goto('/#context');
    await expect(page.locator('#memory-values tbody tr')).toHaveCount(2);
    await expect(page.locator('#memory-values tbody tr').first().locator('.learned code')).toHaveText('CHF');
    await expect(page.locator('#memory-values tbody tr').first().locator('.seen')).toHaveText('4×');
    await expect(page.locator('#memory .promoted')).toHaveText('Promoted: currency.yaml (currency)');
    await expect(page.locator('#traffic-values tbody tr')).toHaveCount(2);
    await expect(page.locator('#traffic-values tbody tr').first().locator('.dictionary code')).toHaveText('currencies.yaml');
    await expect(page.locator('#traffic-values tbody tr').first().locator('.seen')).toHaveText('12×');
    await expect(page.locator('#team-skills tbody tr')).toHaveCount(2);
    const agent = page.locator('#team-skills tbody tr').nth(1);
    await expect(agent.locator('.kind')).toHaveText('agent');
    await expect(agent.locator('code.commit')).toHaveText('commit a41f9c2');
    await expect(agent.locator('code.commit')).toHaveAttribute('title', 'a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4');
    await expect(page.locator('#team-skills tbody tr').first().locator('td').nth(1)).toHaveText('Company');
    await expect(page.locator('#refused-skills li')).toHaveText('Team · .foundry/skills/ .foundry/skills/Broken Skill.md name not in lower-case words joined by -');
    await expect(page.locator('#skills strong')).toHaveCount(0);
    const engines = page.locator('#ai-engines tbody tr');
    await expect(engines).toHaveCount(3);
    await expect(engines.first()).toHaveClass(/used/);
    await expect(engines.first().locator('td').first()).toContainText('GitHub Copilot CLI');
    await expect(engines.first().locator('td').first().locator('.model')).toHaveText('gpt-4.1');
    await expect(engines.first().locator('input[type="radio"]')).toBeChecked();
    await expect(engines.nth(1).locator('td').first()).toContainText('OpenAI-compatible endpoint');
    await expect(engines.nth(2).locator('.hint')).toHaveText('Contract, Gherkin, dictionaries and generators only');
    // A range input normalises its value: 0.80 is 0.8, the output keeps two decimals.
    await expect(page.locator('#threshold')).toHaveValue('0.8');
    await expect(page.locator('section.threshold output')).toHaveText('0.80');
  });

  test('previews a rewritten dictionary as the pull request it would open, with its flag, then opens it', async ({ page }) => {
    await page.goto('/#context');
    await page.getByRole('button', { name: 'Edit currencies.yaml' }).click();
    await expect(page.getByRole('button', { name: 'Edit currencies.yaml' })).toHaveAttribute('aria-pressed', 'true');
    await expect(page.locator('#dictionaries tr.selected code').first()).toHaveText('currencies.yaml');
    await expect(page.locator('#dictionary-text')).toHaveValue('field: currency\nvalues:\n  - EUR\n  - USD\n  - GBP\n');
    await page.locator('#dictionary-text').fill('field: currency\nvalues:\n  - EUR\n  - CHF\n  - password\n');
    const previewing = call(page, 'POST', '/api/team-folder/dictionaries/currencies.yaml/preview');
    await page.locator('.editor').getByRole('button', { name: 'Preview the pull request' }).click();
    expect((await previewing).postDataJSON()).toEqual({ text: 'field: currency\nvalues:\n  - EUR\n  - CHF\n  - password\n' });
    await expect(page.locator('#change-heading')).toHaveText('Pull request preview');
    await expect(page.locator('.chips .chip')).toHaveText([
      'Target repository acme-payments/payments-api', 'Base branch main', 'Branch foundry/dictionary-currencies']);
    await expect(page.locator('#change-diff-heading code')).toHaveText('.foundry/dictionaries/currencies.yaml');
    await expect(page.locator('#change-diff div')).toHaveText([
      '  field: currency', '  values:', '    - EUR', '+   - CHF', '-   - GBP']);
    await expect(page.locator('#change-diff .added')).toHaveCount(1);
    await expect(page.locator('#change-diff .removed')).toHaveCount(1);
    await expect(page.locator('.file .added-count')).toHaveText('+1');
    await expect(page.locator('.file .removed-count')).toHaveText('−1');
    await expect(page.locator('#change-title')).toHaveValue('foundry: update dictionary currencies.yaml');
    await expect(page.locator('#change-body')).toHaveValue(/Opened from the Context screen/);
    await expect(page.locator('#change-flags li')).toContainText('looks like a credential (password)');
    await expect(page.locator('.editor .flags li')).toContainText('looks like a credential (password)');
    await page.locator('#change-target').selectOption('azure-devops:contoso/Payments/order-api');
    await page.locator('#change-base').fill('develop');
    const button = page.locator('.target button.primary');
    await expect(button).toHaveText('Open PR on Azure DevOps');
    const opening = call(page, 'POST', '/api/team-folder/dictionaries/currencies.yaml/pull-request');
    await button.click();
    expect((await opening).postDataJSON()).toEqual({
      text: 'field: currency\nvalues:\n  - EUR\n  - CHF\n  - password\n', forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'develop'
    });
    await expect(page.locator('p.opened')).toHaveText('Pull request opened: https://github.com/acme-payments/payments-api/pull/12');
    await expect(page.locator('p.opened a')).toHaveAttribute('href', 'https://github.com/acme-payments/payments-api/pull/12');
    await expect(button).toBeDisabled();
  });

  test('drops the preview when the editor is cancelled or the text typed over', async ({ page }) => {
    await page.goto('/#context');
    await page.getByRole('button', { name: 'Edit currencies.yaml' }).click();
    await page.locator('.editor').getByRole('button', { name: 'Preview the pull request' }).click();
    await expect(page.locator('#change-heading')).toBeVisible();
    await page.locator('#dictionary-text').fill('field: currency\nvalues:\n  - EUR\n');
    await expect(page.locator('#change-heading')).toHaveCount(0);
    await page.locator('.editor').getByRole('button', { name: 'Preview the pull request' }).click();
    await expect(page.locator('#change-heading')).toBeVisible();
    await page.locator('.editor').getByRole('button', { name: 'Cancel' }).click();
    await expect(page.locator('.editor')).toHaveCount(0);
    await expect(page.locator('#change-heading')).toHaveCount(0);
  });

  test('previews the confidence threshold with two decimals, as the pull request on .foundry/config.yaml', async ({ page }) => {
    await page.goto('/#context');
    await page.locator('#threshold').fill('0.9');
    await expect(page.locator('section.threshold output')).toHaveText('0.90');
    const previewing = call(page, 'POST', '/api/team-folder/confidence-threshold/preview');
    await page.locator('section.threshold').getByRole('button', { name: 'Preview the pull request' }).click();
    expect((await previewing).postDataJSON()).toEqual({ threshold: '0.90' });
    await expect(page.locator('#change-diff-heading code')).toHaveText('.foundry/config.yaml');
    await expect(page.locator('#change-diff .removed')).toHaveText('-   confidenceThreshold: 0.80');
    await expect(page.locator('#change-diff .added')).toHaveText('+   confidenceThreshold: 0.90');
    await expect(page.locator('#change-flags')).toHaveCount(0);
    const opening = call(page, 'POST', '/api/team-folder/confidence-threshold/pull-request');
    await page.locator('.target button.primary').click();
    expect((await opening).postDataJSON()).toEqual({ threshold: '0.90', forge: 'github', repository: 'acme-payments/payments-api', base: 'main' });
    await expect(page.locator('p.opened a')).toHaveAttribute('href', 'https://github.com/acme-payments/payments-api/pull/13');
  });

  test('promotes a learned value and a value seen in traffic, each as the pull request that would carry it', async ({ page }) => {
    await page.goto('/#context');
    const learned = call(page, 'POST', '/api/team-folder/memory/preview');
    await page.getByRole('button', { name: 'Promote CHF of currency' }).click();
    expect((await learned).postDataJSON()).toEqual({ field: 'currency', value: 'CHF' });
    await expect(page.locator('#change-diff-heading code')).toHaveText('.foundry/memory/currency.yaml');
    const opening = call(page, 'POST', '/api/team-folder/memory/pull-request');
    await page.locator('.target button.primary').click();
    expect((await opening).postDataJSON()).toEqual({ field: 'currency', value: 'CHF', forge: 'github', repository: 'acme-payments/payments-api', base: 'main' });
    await expect(page.locator('p.opened a')).toHaveAttribute('href', 'https://github.com/acme-payments/payments-api/pull/14');
    const seen = call(page, 'POST', '/api/team-folder/dictionary-value/preview');
    await page.getByRole('button', { name: 'Promote SHIPPED of status to order-status.yaml' }).click();
    expect((await seen).postDataJSON()).toEqual({ field: 'status', value: 'SHIPPED' });
    await expect(page.locator('#change-diff-heading code')).toHaveText('.foundry/dictionaries/order-status.yaml');
    await expect(page.locator('p.opened')).toHaveCount(0);
    const sending = call(page, 'POST', '/api/team-folder/dictionary-value/pull-request');
    await page.locator('.target button.primary').click();
    expect((await sending).postDataJSON()).toEqual({ field: 'status', value: 'SHIPPED', forge: 'github', repository: 'acme-payments/payments-api', base: 'main' });
    await expect(page.locator('p.opened a')).toHaveAttribute('href', 'https://github.com/acme-payments/payments-api/pull/15');
  });

  test('discards a learned value and a value seen in traffic for good, and says so', async ({ page }) => {
    await page.goto('/#context');
    const memory = call(page, 'POST', '/api/team-memory/discard');
    await page.getByRole('button', { name: 'Discard CHF of currency' }).click();
    expect((await memory).postDataJSON()).toEqual({ field: 'currency', value: 'CHF' });
    await expect(page.locator('#memory-values tbody tr')).toHaveCount(1);
    await expect(page.locator('#memory-values .learned code')).toHaveText('REFUNDED');
    await expect(page.locator('p.noted')).toHaveText('Discarded: CHF of currency will not be proposed again.');
    const traffic = call(page, 'POST', '/api/dictionary-proposals/discard');
    await page.getByRole('button', { name: 'Discard SEK of currency' }).click();
    expect((await traffic).postDataJSON()).toEqual({ field: 'currency', value: 'SEK' });
    await expect(page.locator('#traffic-values tbody tr')).toHaveCount(1);
    await expect(page.locator('#traffic-values .learned code')).toHaveText('SHIPPED');
    await expect(page.locator('p.noted')).toHaveText('Discarded: SEK of currency will not be proposed again.');
  });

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
      await page.goto('/#context');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await expect(page.locator('#dictionaries tbody tr')).toHaveCount(2);
      await expect(page.locator('#team-skills tbody tr')).toHaveCount(2);
      await expect(page.locator('#ai-engines tbody tr')).toHaveCount(3);
      await page.getByRole('button', { name: 'Edit currencies.yaml' }).click();
      await page.locator('.editor').getByRole('button', { name: 'Preview the pull request' }).click();
      await expect(page.locator('#change-diff div')).toHaveCount(5);
      await page.screenshot({ path: `e2e-captures/context-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
