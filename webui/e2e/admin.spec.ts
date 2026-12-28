import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The Administration screen of the AI providers, against the Microcks mock of e2e/foundry-api.yaml. Every endpoint has one
// example, served whatever the request: the instance enables OpenAI only (Copilot CLI is « Not configured »), and the
// usage holds two providers, two calls and one journal that could not be read. The screen is read only: the tests check
// what it writes, that no secret reaches the page, and how it opens (navigation, the Context link, « #admin »).

test.describe('standalone Administration', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  const nav = (page: Page) => page.getByRole('navigation', { name: 'Screens' });

  test('opens from its entry of the navigation, under « Administration »', async ({ page }) => {
    await page.goto('/');
    await expect(nav(page).getByRole('heading', { name: 'Administration' })).toBeVisible();
    await nav(page).getByRole('button', { name: 'Instance' }).click();
    await expect(page.locator('#admin-heading')).toHaveText('Administration of the instance');
    await expect(nav(page).getByRole('button', { name: 'Instance' })).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('#waiting-title')).toHaveCount(0);
    await expect(page.locator('.crumbs')).toHaveText('Administration / Foundry · back to space payments-team');
  });

  test('opens from the Administration link of the AI engines of the Context, and its link goes back to the Context', async ({ page }) => {
    await page.goto('/#context');
    await expect(page.locator('#context-heading')).toBeVisible();
    await page.locator('#ai-optional').getByRole('link', { name: 'Administration' }).click();
    await expect(page.locator('#admin-heading')).toBeVisible();
    await expect(page.locator('#context-heading')).toHaveCount(0);
    expect(new URL(page.url()).hash).toBe('#context');
    await page.locator('.crumbs a').click();
    await expect(page.locator('#context-heading')).toBeVisible();
    await expect(page.locator('#administration')).toHaveCount(0);
  });

  test('opens « #admin » alone, without the navigation', async ({ page }) => {
    await page.goto('/#admin');
    await page.reload();
    await expect(page.locator('#admin-heading')).toHaveText('Administration of the instance');
    await expect(nav(page)).toHaveCount(0);
    await expect(page.locator('.crumbs a')).toHaveText('back to space payments-team');
    await expect(page.locator('#waiting-title')).toHaveCount(0);
  });

  test('lists the provider enabled with its model, endpoint, spaces and where its key comes from, and the one not configured', async ({ page }) => {
    await page.goto('/#admin');
    const rows = page.locator('#ai-providers tbody tr');
    await expect(rows).toHaveCount(2);
    await expect(rows.nth(0)).not.toHaveClass(/configured/);
    await expect(rows.nth(0).locator('td').first()).toHaveText('GitHub Copilot CLI');
    await expect(rows.nth(0).locator('.secret')).toContainText('FOUNDRY_AI_COPILOT_CLI_COMMAND');
    await expect(rows.nth(0).locator('.status')).toHaveText('Not configured');
    await expect(rows.nth(0).locator('td').last()).toHaveText('—');
    await expect(rows.nth(1)).toHaveClass(/configured/);
    await expect(rows.nth(1).locator('td').first()).toContainText('OpenAI-compatible endpoint');
    await expect(rows.nth(1).locator('code.model')).toHaveText('acme-payments-tuned');
    await expect(rows.nth(1).locator('code.endpoint')).toHaveText('https://llm.acme-payments.test/v1');
    await expect(rows.nth(1).locator('.secret')).toHaveText('Key from file /var/run/secrets/openai/key');
    await expect(rows.nth(1).locator('.status.enabled')).toHaveText('✓ Enabled');
    await expect(rows.nth(1).locator('td').last()).toHaveText('payments-team, acme-payments');
    await expect(page.locator('#ai-providers + .hint')).toContainText('keys come from Secrets, never from this page');
  });

  test('writes the three data rules, disabled: two applied, one not available yet', async ({ page }) => {
    await page.goto('/#admin');
    const rules = page.locator('.rules input[type="checkbox"]');
    await expect(rules).toHaveCount(3);
    await expect(rules.nth(0)).toBeChecked();
    await expect(rules.nth(1)).toBeChecked();
    await expect(rules.nth(2)).not.toBeChecked();
    for (const rule of await rules.all()) {
      await expect(rule).toBeDisabled();
    }
    await expect(page.locator('.rules .hint')).toContainText('the last rule is not available yet');
  });

  test('counts the calls of the last thirty days per provider and says which journal could not be read', async ({ page }) => {
    await page.goto('/#admin');
    await expect(page.locator('#ai-usage thead th').last()).toHaveText('Calls · 30 days');
    await expect(page.locator('#ai-usage tbody tr')).toHaveCount(2);
    await expect(page.locator('#ai-usage tbody tr').nth(0)).toHaveText('GitHub Copilot CLI41');
    await expect(page.locator('#ai-usage tbody tr').nth(1)).toHaveText('OpenAI-compatible endpoint7');
    await expect(page.locator('.hint.unreadable')).toHaveCount(1);
    await expect(page.locator('.hint.unreadable')).toHaveAttribute('role', 'status');
    await expect(page.locator('.hint.unreadable')).toContainText('legacy-space');
    await expect(page.locator('#ai-usage ~ .hint').last()).toHaveText('Copilot CLI calls consume premium requests.');
  });

  test('lists the latest calls with their space, time, provider, model, skill, score and input', async ({ page }) => {
    await page.goto('/#admin');
    const calls = page.locator('#ai-calls tbody tr');
    await expect(calls).toHaveCount(2);
    await expect(calls.nth(0).locator('td').nth(0)).toHaveText('payments-team');
    await expect(calls.nth(0).locator('.when')).toHaveText('12/4/26, 9:15 AM');
    await expect(calls.nth(0).locator('td').nth(2)).toContainText('GitHub Copilot CLI');
    await expect(calls.nth(0).locator('code.model')).toHaveText('gpt-4.1');
    await expect(calls.nth(0).locator('td').nth(3)).toHaveText('example-values');
    await expect(calls.nth(0).locator('.count')).toHaveText('0.92');
    await expect(calls.nth(0).locator('pre.input')).toHaveText('POST /payments\namount: integer, currency: string');
    await expect(calls.nth(1).locator('td').nth(0)).toHaveText('acme-payments');
    await expect(calls.nth(1).locator('pre.input')).toHaveText('GET /payments/{id}');
  });

  test('shows where the key comes from and nothing that looks like a key or a token', async ({ page }) => {
    await page.goto('/#admin');
    // The providers and the usage are read independently: wait for both before reading the page.
    await expect(page.locator('#ai-calls')).toBeVisible();
    await expect(page.locator('#ai-providers')).toContainText('/var/run/secrets/openai/key');
    const text = await page.locator('#administration').innerText();
    expect(text).not.toMatch(/sk-|bearer|password/i);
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
      await page.goto('/#admin');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await expect(page.locator('#ai-calls tbody tr')).toHaveCount(2);
      await expect(page.locator('#ai-providers tbody tr')).toHaveCount(2);
      await page.screenshot({ path: `e2e-captures/admin-${theme}.png`, fullPage: true });
      await context.close();
    }
  });

  // EP-007: the SDK repositories. The mock gives none at first, and answers the gift of payments-team/acme-payments-sdk-dotnet
  // for acme-payments in .NET with that repository, to initialise.
  const sdkZone = (page: Page) => page.getByRole('region', { name: 'SDK repositories' });

  for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
    test(`Thomas gives Foundry the .NET SDK repository he created for acme-payments (${theme})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), picker);
      await page.goto('/#admin');
      const zone = sdkZone(page);
      await expect(zone.getByText('No SDK repository given to Foundry yet')).toBeVisible();
      await zone.getByRole('combobox', { name: 'API' }).selectOption('acme-payments');
      await zone.getByRole('textbox', { name: '.NET SDK repository' }).fill('payments-team/acme-payments-sdk-dotnet');
      await zone.getByRole('button', { name: 'Give to Foundry' }).click();
      await expect(zone.getByRole('row').nth(1)).toHaveText('acme-payments.NETpayments-team/acme-payments-sdk-dotnetto initialise');
      await expect(zone.getByRole('textbox', { name: '.NET SDK repository' })).toHaveValue('');
      await expect(zone.getByRole('alert')).toHaveCount(0);
      await zone.screenshot({ path: `e2e-captures/admin-sdk-repositories-${theme}.png` });
    });
  }

  for (const [theme, picker, title, language] of [['light', 'paper', 'Python', 'python'], ['dark', 'deep-ink', 'Python', 'python'], ['light', 'paper', 'Java', 'java'], ['dark', 'deep-ink', 'Java', 'java']] as const) {
    test(`Thomas chooses ${title} for the SDK repository he gives, on GitHub alone (${theme})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), picker);
      const repository = `payments-team/acme-payments-sdk-${language}`;
      let asked = '';
      await page.route('**/api/admin/sdk-repositories/**', route => {
        asked = new URL(route.request().url()).pathname;
        return route.fulfill({ json: { repositories: [{ api: 'acme-payments', language, forge: 'github', repository, state: 'toInitialize' }] } });
      });
      await page.goto('/#admin');
      const zone = sdkZone(page);
      await zone.getByRole('combobox', { name: 'API' }).selectOption('acme-payments');
      await zone.getByRole('combobox', { name: 'Language' }).selectOption(title);
      await expect(zone.getByRole('combobox', { name: 'Forge' }).getByRole('option')).toHaveText(['GitHub']);
      await zone.getByRole('textbox', { name: `${title} SDK repository` }).fill(repository);
      await zone.screenshot({ path: `e2e-captures/admin-sdk-repositories-${language}-${theme}.png` });
      await zone.getByRole('button', { name: 'Give to Foundry' }).click();
      await expect(zone.getByRole('row').nth(1)).toHaveText(`acme-payments${title}${repository}to initialise`);
      expect(asked).toBe(`/api/admin/sdk-repositories/acme-payments/${language}`);
    });
  }

  // EP-006-S04: the sandbox repository. The mock declares none at first, and answers the declaration of acme-org/sandbox.
  const sandboxZone = (page: Page) => page.getByRole('region', { name: 'Sandbox repository' });

  for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
    test(`Thomas declares the sandbox repository, whose workflow is then his to merge (${theme})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), picker);
      await page.goto('/#admin');
      const zone = sandboxZone(page);
      await expect(zone.getByText('No sandbox repository declared', { exact: false })).toBeVisible();
      await expect(zone.getByRole('button', { name: 'Declare the repository' })).toBeDisabled();
      await zone.getByRole('textbox', { name: 'GitHub repository' }).fill('acme-org/sandbox');
      const declared = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/api/admin/sandbox-repository'));
      await zone.getByRole('button', { name: 'Declare the repository' }).click();
      expect((await declared).postDataJSON()).toEqual({ forge: 'github', repository: 'acme-org/sandbox' });
      await expect(zone.getByText('acme-org/sandbox · declared by Thomas on 2026-12-10')).toBeVisible();
      await expect(zone.getByText('The pull request of the workflow opens within a minute.')).toBeVisible();
      await expect(zone.getByRole('status')).toHaveText('acme-org/sandbox is declared');
      await expect(zone.getByRole('alert')).toHaveCount(0);
      await zone.screenshot({ path: `e2e-captures/admin-sandbox-repository-${theme}.png` });
    });
  }

  test('Thomas opens the pull request of the workflow, or reads the right that is missing', async ({ page }) => {
    const repository = { forge: 'github', name: 'acme-org/sandbox', by: 'Thomas', at: '2026-12-10T10:00:00Z', workflow: 'toMerge', workflowPullRequest: 'https://github.com/acme-org/sandbox/pull/1', mocksPullRequests: [] };
    await page.route('**/api/admin/sandbox-repository', route => route.request().method() === 'GET' ? route.fulfill({ json: { repository, unreadable: false } }) : route.fulfill({
      status: 422, contentType: 'application/problem+json',
      json: { title: 'Unprocessable Entity', status: 422, detail: 'Right missing for the Foundry application on the sandbox repository: checks: read', reason: 'SandboxRightMissing', parameters: ['checks: read'] }
    }));
    await page.goto('/#admin');
    const zone = sandboxZone(page);
    await expect(zone.getByText('Workflow to merge', { exact: false })).toBeVisible();
    await expect(zone.getByRole('link', { name: 'Pull request of the workflow' })).toHaveAttribute('href', 'https://github.com/acme-org/sandbox/pull/1');
    await zone.getByRole('textbox', { name: 'GitHub repository' }).fill('acme-org/other');
    await zone.getByRole('button', { name: 'Declare another repository' }).click();
    await expect(zone.getByRole('alert')).toContainText('checks: read');
    await expect(zone.getByRole('textbox', { name: 'GitHub repository' })).toHaveValue('acme-org/other');
  });

  test('Thomas reads which pull request of the mocks waits for someone', async ({ page }) => {
    const mocksPullRequests = [{ number: 7, address: 'https://github.com/acme-org/sandbox/pull/7', pending: false }, { number: 8, address: 'https://github.com/acme-org/sandbox/pull/8', pending: true }];
    const repository = { forge: 'github', name: 'acme-org/sandbox', by: 'Thomas', at: '2026-12-10T10:00:00Z', workflow: 'inPlace', workflowPullRequest: null, mocksPullRequests };
    await page.route('**/api/admin/sandbox-repository', route => route.fulfill({ json: { repository, unreadable: false } }));
    await page.goto('/#admin');
    const zone = sandboxZone(page);
    await expect(zone.getByRole('link', { name: 'Pull request 7 of the mocks, which Foundry merges' })).toHaveAttribute('href', 'https://github.com/acme-org/sandbox/pull/7');
    await expect(zone.getByRole('link', { name: 'Pull request 8 of the mocks, to look at', exact: false })).toHaveAttribute('href', 'https://github.com/acme-org/sandbox/pull/8');
    await zone.screenshot({ path: 'e2e-captures/admin-sandbox-repository-pending.png' });
  });

  test('Thomas declares again a repository whose declaration can no longer be read', async ({ page }) => {
    await page.route('**/api/admin/sandbox-repository', route => route.request().method() === 'GET' ? route.fulfill({ json: { repository: null, unreadable: true } }) : route.fallback());
    await page.goto('/#admin');
    const zone = sandboxZone(page);
    await expect(zone.getByText('The last declaration can no longer be read', { exact: false })).toBeVisible();
    await zone.screenshot({ path: 'e2e-captures/admin-sandbox-repository-unreadable.png' });
    await zone.getByRole('textbox', { name: 'GitHub repository' }).fill('acme-org/sandbox');
    await zone.getByRole('button', { name: 'Declare the repository' }).click();
    await expect(zone.getByText('acme-org/sandbox · declared by Thomas on 2026-12-10')).toBeVisible();
  });

  test('Thomas gives Foundry a repository of Azure Repos, named by its organisation and its project', async ({ page }) => {
    const repository = 'contoso/Payments/acme-payments-sdk-dotnet';
    await page.route('**/api/admin/sdk-repositories/**', route => route.fulfill({
      json: { repositories: [{ api: 'acme-payments', language: 'csharp', forge: 'azure-devops', repository, state: 'toInitialize' }] }
    }));
    await page.goto('/#admin');
    const zone = sdkZone(page);
    await zone.getByRole('combobox', { name: 'API' }).selectOption('acme-payments');
    await zone.getByRole('combobox', { name: 'Forge' }).selectOption({ label: 'Azure DevOps' });
    await expect(zone.getByRole('textbox', { name: '.NET SDK repository' })).toHaveAttribute('placeholder', repository);
    await zone.getByRole('textbox', { name: '.NET SDK repository' }).fill(repository);
    const given = page.waitForRequest(request => request.method() === 'PUT');
    await zone.getByRole('button', { name: 'Give to Foundry' }).click();
    expect((await given).postDataJSON()).toEqual({ forge: 'azure-devops', repository });
    await expect(zone.getByRole('row').nth(1)).toHaveText(`acme-payments.NET${repository}to initialise`);
  });

  test('writes the refusal of a repository Foundry cannot take, naming the right missing', async ({ page }) => {
    await page.route('**/api/admin/sdk-repositories/**', route => route.fulfill({
      status: 422,
      contentType: 'application/problem+json',
      json: { title: 'Unprocessable Entity', status: 422, detail: 'Missing right for the Foundry application: workflows: write', reason: 'SdkRepositoryRightMissing', parameters: ['workflows: write'] }
    }));
    await page.goto('/#admin');
    const zone = sdkZone(page);
    await zone.getByRole('textbox', { name: '.NET SDK repository' }).fill('payments-team/acme-payments-sdk-java');
    await zone.getByRole('button', { name: 'Give to Foundry' }).click();
    await expect(zone.getByRole('alert')).toHaveText('Missing right for the Foundry application: workflows: write');
    await expect(zone.getByRole('textbox', { name: '.NET SDK repository' })).toHaveValue('payments-team/acme-payments-sdk-java');
  });

  test('#924 AC-04: Nadia reads every personal token and revokes the one Karim has in paiements, which then bears her name', async ({ page }) => {
    let revoked = false;
    await page.route('**/api/admin/personal-tokens', async route => {
      const answer = await route.fetch();
      const { tokens } = await answer.json();
      const bearing = revoked ? { person: 'Nadia', at: '2027-01-15T08:30:00Z' } : null;
      await route.fulfill({ response: answer, json: { tokens: tokens.map((one: { person: string; token: object }) => (one.person === 'karim' ? { ...one, token: { ...one.token, revoked: bearing } } : one)) } });
    });
    await page.goto('/#admin');
    const zone = page.getByRole('region', { name: 'Personal tokens' });
    const karim = zone.getByRole('row', { name: /^poste de Karim/ });
    await expect(karim.getByRole('cell')).toHaveText(['karim', 'paiements', 'Proposal', '2027-02-11', '2027-01-14 at 10:15', 'Revoke']);
    await expect(zone.getByRole('row', { name: /^portable de Paul/ })).toContainText('Revoked by Nadia on 2027-01-12');
    await karim.getByRole('button', { name: 'Revoke « poste de Karim » of karim, space paiements' }).click();
    revoked = true;
    await page.getByRole('dialog').getByRole('button', { name: 'Revoke « poste de Karim » of karim, space paiements' }).click();
    await expect(karim).toContainText('Revoked by Nadia on 2027-01-15');
  });

  for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
    test(`#925 AC-01, AC-03: Nadia limits the personal tokens to 30 days, then disables them (${name})`, async ({ page }) => {
      let policy = { open: true, longestDays: 90, permissions: ['reading', 'generation', 'proposal'] };
      const decisions: object[] = [];
      await page.route('**/api/admin/personal-token-policy', async route => {
        const answer = await route.fetch();
        if (route.request().method() === 'PATCH') {
          policy = { ...policy, ...route.request().postDataJSON() };
          decisions.unshift({ person: 'Nadia', at: '2027-01-15T08:30:00Z', policy });
        }
        await route.fulfill({ response: answer, json: { policy, decisions } });
      });
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.goto('/#admin');
      const zone = page.getByRole('region', { name: 'Personal tokens' });
      const limits = zone.getByRole('group', { name: 'What personal tokens may do' });
      await limits.getByRole('spinbutton', { name: 'Longest duration, in days' }).fill('30');
      const sent = page.waitForRequest(request => request.method() === 'PATCH');
      await limits.getByRole('button', { name: 'Save the limits' }).click();
      expect((await sent).postDataJSON()).toEqual({ longestDays: 30 });
      await expect(limits.getByRole('status')).toHaveText('Limits saved');
      await expect(limits.getByRole('heading', { name: 'What personal tokens may do' })).toBeFocused();

      const disable = limits.getByRole('button', { name: 'Disable personal tokens' });
      await disable.click();
      const dialog = page.getByRole('dialog', { name: 'Disable personal tokens' });
      await expect(dialog.getByRole('button', { name: 'Keep them enabled' })).toBeFocused();
      await page.keyboard.press('Escape');
      await expect(disable).toBeFocused();
      await disable.click();
      await dialog.getByRole('button', { name: 'Disable personal tokens' }).click();
      await expect(limits.getByRole('button', { name: 'Enable personal tokens' })).toBeFocused();
      await expect(limits.getByRole('list', { name: 'Decisions' }).getByRole('listitem')).toHaveText([/^Disabled, 30 days/, /^Enabled, 30 days/]);
      await zone.screenshot({ path: `e2e-captures/admin-tokens-policy-${name}.png` });
    });
  }

  test('offers the setting « .NET SDK repository » to no one who does not administer the instance', async ({ page }) => {
    await page.route('**/api/admin/sdk-repositories', route => route.fulfill({
      status: 403,
      contentType: 'application/problem+json',
      json: { title: 'Forbidden', status: 403, detail: 'only an administrator of the instance can do it', reason: 'NotAnAdministrator', parameters: [] }
    }));
    await page.goto('/#admin');
    await expect(page.locator('#ai-calls')).toBeVisible();
    await expect(sdkZone(page)).toHaveCount(0);
    await expect(page.getByLabel('.NET SDK repository')).toHaveCount(0);
  });
});

