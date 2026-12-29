import { expect, test } from './a11ylint';

// The page « My agents » (A6.10), against the Microcks mock of e2e/foundry-api.yaml: Karim takes back from Claude Code the right to propose, then
// disconnects it; Nadia sees every agent in the Administration. Captures go to e2e-captures/.
test.use({ deviceScaleFactor: 2, viewport: { width: 1280, height: 900 } });

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`AC-01, AC-02, AC-03: Karim keeps control of his agents (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await page.route('**/api/agents/*', route => route.fulfill({ status: 204 }));
    await page.goto('/#my-agents');
    const agent = page.getByRole('article', { name: 'claude-code' });
    await expect(agent.getByText(/rights given on 2027-01-12/)).toBeVisible();
    await page.screenshot({ path: `e2e-captures/my-agents-${name}.png`, fullPage: true });

    await agent.getByRole('button', { name: 'What claude-code did' }).click();
    const history = agent.getByRole('table', { name: 'What claude-code did' });
    await expect(history.getByRole('row', { name: /payments-team None Refused/ })).toBeVisible();
    await page.screenshot({ path: `e2e-captures/my-agents-history-${name}.png`, fullPage: true });
    await agent.getByRole('button', { name: 'What claude-code did' }).click();
    await expect(history).toBeHidden();

    const changed = page.waitForRequest(request => request.method() === 'PATCH');
    await agent.getByRole('button', { name: 'Withdraw from claude-code the right to propose' }).click();
    expect((await changed).postDataJSON()).toEqual({ mayPropose: false });
    await expect(page.getByText('claude-code can no longer propose.')).toBeVisible();

    await agent.getByRole('button', { name: 'Disconnect claude-code' }).click();
    const confirmation = page.getByRole('dialog', { name: 'Disconnect claude-code' });
    await expect(confirmation.getByRole('button', { name: 'Keep this agent' })).toBeFocused();
    await page.screenshot({ path: `e2e-captures/my-agents-disconnect-${name}.png` });
    const disconnected = page.waitForRequest(request => request.method() === 'DELETE');
    await confirmation.getByRole('button', { name: 'Disconnect claude-code' }).click();
    await disconnected;
    await expect(page.getByRole('heading', { level: 3, name: 'Connected agents' })).toBeFocused();
  });
}

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`A6.8: Karim takes back what an agent administers, and gives it to another (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await page.route('**/api/agents/*/administration', route => route.fulfill({ status: 204 }));
    const agent = (client: string, administration: object | null) => ({
      id: client, client, person: 'Karim', lastUsedAt: null, rights: { space: 'payments-team', mayPropose: false, givenAt: '2027-01-12T09:00:00Z', administration }
    });
    await page.route('**/api/my-agents', route => route.fulfill({ json: { agents: [agent('claude-code', { api: 'cart-api', lastDay: '2027-01-19' }), agent('recette', null)] } }));
    await page.goto('/#my-agents');
    await expect(page.getByRole('article', { name: 'claude-code' }).getByText('Manage cart-api, until 2027-01-19')).toBeVisible();
    await page.getByRole('button', { name: 'Give recette something to administer' }).click();
    const form = page.getByRole('form', { name: 'Give recette something to administer' });
    await expect(form.getByRole('button', { name: 'Give this right' })).toBeDisabled();
    await form.getByRole('radio', { name: 'Manage the roles of the space' }).check();
    await page.screenshot({ path: `e2e-captures/my-agents-administer-${name}.png`, fullPage: true });
    const given = page.waitForRequest(request => request.method() === 'PUT');
    await form.getByRole('button', { name: 'Give this right' }).click();
    expect((await given).postDataJSON()).toEqual({ charge: 'roles', days: 7 });
    await expect(form).toBeHidden();
    const withdrawn = page.waitForRequest(request => request.method() === 'DELETE');
    await page.getByRole('button', { name: 'Withdraw what claude-code administers' }).click();
    await withdrawn;
    await expect(page.getByText('claude-code administers nothing any more.')).toBeVisible();
  });
}

test('AC-03: Nadia sees whose each agent is', async ({ page }) => {
  await page.goto('/#admin');
  const zone = page.getByRole('region', { name: 'Connected agents' });
  await expect(zone.getByRole('button', { name: 'Disconnect recette, agent of Omar' })).toBeVisible();
  await zone.getByRole('button', { name: 'What claude-code, agent of Karim, did' }).click();
  await expect(zone.getByRole('table', { name: 'What claude-code, agent of Karim, did' })).toBeVisible();
  await zone.screenshot({ path: 'e2e-captures/instance-agents.png' });
});
