import { expect, test } from './a11ylint';

// The page an agent sends its person to (A6.5), against the Microcks mock of e2e/foundry-api.yaml: Karim gives Claude Code one space and what they
// tick, then the browser goes on to the identity provider. The address of the provider is that of the page's own server. Captures go to e2e-captures/.
test.use({ deviceScaleFactor: 2, viewport: { width: 1280, height: 800 } });

const ASKED = '/?client_id=foundry-mcp&redirect_uri=https%3A%2F%2Fmcp.acme.example%2Fback&response_type=code&state=7f#connect-agent';
const PROVIDER = '<!doctype html><html lang="en"><head><title>Sign in</title></head><body><main><h1>Sign in</h1></main></body></html>';

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`AC-01, AC-03: Karim lets Claude Code read and propose in one space (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await page.route('**/api/my-agents/sign-in?*', (route, request) => {
      const asked = new URL(request.url());
      return route.fulfill({ json: { address: `${asked.origin}/sso?state=${new URLSearchParams(asked.searchParams.get('request')!).get('state')}` } });
    });
    await page.route('**/sso?*', route => route.fulfill({ contentType: 'text/html', body: PROVIDER }));
    await page.goto(ASKED);
    await expect(page.getByRole('heading', { level: 2, name: 'Connect an agent' })).toBeVisible();
    await expect(page.getByRole('navigation', { name: 'Screens' })).toHaveCount(0);
    await expect(page.getByRole('checkbox', { name: 'Read the APIs' })).toBeChecked();
    const propose = page.getByRole('checkbox', { name: 'Propose examples and contract changes' });
    await expect(propose).not.toBeChecked();
    await page.screenshot({ path: `e2e-captures/connect-agent-${name}.png`, fullPage: true });
    const space = page.getByRole('combobox', { name: 'Space' });
    await space.selectOption('loyalty');
    await expect(propose).toBeDisabled();
    await page.screenshot({ path: `e2e-captures/connect-agent-reader-${name}.png`, fullPage: true });
    await space.selectOption('payments-team');
    await propose.check();
    const sent = page.waitForRequest(request => request.method() === 'POST');
    await page.getByRole('button', { name: 'Connect with 2 rights' }).click();
    expect((await sent).postDataJSON()).toEqual({ client: 'claude-code', space: 'payments-team', mayPropose: true });
    await page.waitForURL('**/sso?state=7f');
  });
}

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`A6.8: Karim has it manage one API for two weeks (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await page.goto(ASKED);
    await page.getByRole('combobox', { name: 'Space' }).selectOption('payments-team');
    const administer = page.getByRole('group', { name: 'Administer' });
    await expect(administer.getByRole('radio', { name: 'Administer nothing' })).toBeChecked();
    await administer.getByRole('radio', { name: 'Manage an API' }).check();
    await administer.getByRole('combobox', { name: 'API' }).selectOption('refunds-api');
    await expect(administer.getByRole('combobox', { name: 'For' })).toHaveValue('7');
    await administer.getByRole('combobox', { name: 'For' }).selectOption('14');
    await page.screenshot({ path: `e2e-captures/connect-agent-administers-${name}.png`, fullPage: true });
    const sent = page.waitForRequest(request => request.method() === 'POST');
    await page.getByRole('button', { name: 'Connect with 2 rights' }).click();
    expect((await sent).postDataJSON()).toEqual({
      client: 'claude-code', space: 'payments-team', mayPropose: false, administration: { charge: 'api', api: 'refunds-api', days: 14 }
    });
  });
}

test('AC-04: Karim refuses, and the browser stays', async ({ page }) => {
  await page.goto(ASKED);
  await page.getByRole('button', { name: 'Refuse' }).click();
  await expect(page.getByRole('heading', { level: 2, name: 'Connection refused' })).toBeVisible();
  await page.screenshot({ path: 'e2e-captures/connect-agent-refused.png', fullPage: true });
});

test('the link of somebody else connects nothing', async ({ page }) => {
  await page.route('**/api/my-agents/waiting', route => route.fulfill({ json: { agents: [], spaces: [{ id: 'payments-team', mayPropose: true, managesRoles: false, managedApis: [] }], hasConnected: false } }));
  await page.goto(ASKED);
  await expect(page.getByRole('heading', { level: 2, name: 'No agent waits for you' })).toBeVisible();
  await expect(page.getByRole('main').getByRole('button')).toHaveCount(0);
  await page.screenshot({ path: 'e2e-captures/connect-agent-nobody.png', fullPage: true });
});
