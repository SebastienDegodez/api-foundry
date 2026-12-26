import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// Asking to join a space (A2.10, A2.11), against the Microcks mock of e2e/foundry-api.yaml: Claire, whose request for Livraison was refused, asks for
// Équipe Paiements; the administrator reads her request and that of Karim, for a space without administrator. The mock's person
// belongs to payments-team: a test about someone of no space answers that itself. The captures go to e2e-captures/.
test.use({ deviceScaleFactor: 2, viewport: { width: 1280, height: 900 } });

const PAYMENTS = 'Équipe Paiements · paiements';
const ofNoSpace = async (page: Page, administrator = false) => {
  await page.route('**/api/my-team-spaces', route => route.fulfill({ json: { spaces: [] } }));
  await page.route('**/api/admin/team-spaces', route => route.fulfill({ json: { spaces: administrator ? ['paiements'] : [], manageable: administrator, names: [], decisions: [] } }));
};
const line = (page: Page, name: string) => page.getByRole('list', { name: 'Spaces' }).getByRole('listitem').filter({ hasText: name });

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`AC-01, AC-04: Claire, of no space, asks for one and only takes the request back (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await ofNoSpace(page);
    await page.goto('/');
    await expect(page.getByRole('heading', { level: 2, name: 'You belong to no space' })).toBeVisible();
    await expect(line(page, 'Livraison')).toContainText('Request refused');
    await expect(page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Generate' })).toBeDisabled();
    const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/api/my-join-requests'));
    await page.getByRole('button', { name: `Ask to join ${PAYMENTS}` }).click();
    expect((await sent).postDataJSON()).toEqual({ space: 'paiements' });
    await expect(line(page, PAYMENTS)).toContainText('Request pending');
    await expect(line(page, PAYMENTS).getByRole('button')).toHaveText(['Withdraw the request']);
    await page.screenshot({ path: `e2e-captures/join-${name}.png`, fullPage: true });
    await page.getByRole('button', { name: `Withdraw the request for ${PAYMENTS}` }).click();
    await expect(page.getByText(`Request withdrawn for ${PAYMENTS}`)).toBeVisible();
    await expect(line(page, PAYMENTS)).not.toContainText('Request pending');
  });

  test(`AC-02, AC-03: the administrator accepts Claire, and refuses Karim (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await page.goto('/');
    await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Rights' }).click();
    const requests = page.getByRole('region', { name: 'Requests to join' });
    await expect(requests.getByRole('row', { name: /^Karim/ })).toContainText('Space without administrator');
    await page.screenshot({ path: `e2e-captures/join-requests-${name}.png`, fullPage: true });
    await expect(requests.getByRole('combobox', { name: /claire@acme\.example/ })).toHaveValue('contributor');
    const sent = page.waitForRequest(request => request.method() === 'POST');
    await requests.getByRole('button', { name: /^Accept claire@acme\.example/ }).click();
    expect((await sent).postDataJSON()).toEqual({ role: 'contributor' });
    await expect(requests.getByText('claire@acme.example now has the role Contributor in Équipe Paiements · payments-team')).toBeVisible();
    await expect(requests.getByRole('row')).toHaveCount(2);
    await requests.getByRole('button', { name: /^Refuse karim@acme\.example/ }).click();
    await expect(requests.getByText('Request of karim@acme.example refused for Livraison · livraison')).toBeVisible();
  });
}

test('example 9: a role given directly to Claire takes her request out of the list', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Rights' }).click();
  const requests = page.getByRole('region', { name: 'Requests to join' });
  await expect(requests.getByRole('row', { name: /claire@acme\.example/ })).toBeVisible();
  // The mock keeps no role: what Foundry answers once Claire has one is given here.
  const { requests: waiting, ...rest } = await (await page.request.get('/api/admin/join-requests')).json();
  await page.route('**/api/admin/join-requests', route => route.fulfill({ json: { ...rest, requests: waiting.filter((one: { address: string }) => one.address !== 'claire@acme.example') } }));
  const direct = page.getByRole('form', { name: 'Give the role' });
  await direct.getByRole('textbox').fill('claire@acme.example');
  await direct.getByRole('button', { name: 'Give the role' }).click();
  await expect(requests.getByRole('row', { name: /claire@acme\.example/ })).toHaveCount(0);
  await expect(requests.getByRole('row', { name: /^Karim/ })).toBeVisible();
});

test('Nadia, administrator of the instance of no space, arrives on the Administration', async ({ page }) => {
  await ofNoSpace(page, true);
  await page.goto('/');
  await expect(page.getByRole('heading', { level: 2, name: 'Administration of the instance' })).toBeVisible();
  await page.screenshot({ path: 'e2e-captures/join-administrator-light.png', fullPage: true });
  await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Join a space' }).click();
  await expect(page.getByRole('heading', { level: 2, name: 'You belong to no space' })).toBeVisible();
});

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`inside Microcks, Claire of no space is sent to the page of Foundry (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await ofNoSpace(page);
    await page.goto('/');
    await page.locator('microcks-foundry').evaluate(element => element.setAttribute('host', 'microcks'));
    await expect(page.getByText('Open the page of Foundry in your browser to ask to join one.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Join a space' })).toHaveCount(0);
    await page.screenshot({ path: `e2e-captures/join-microcks-${name}.png`, fullPage: true });
  });
}

test('example 6: Marc, whose address is not verified, asks nothing', async ({ page }) => {
  await ofNoSpace(page);
  await page.route('**/api/my-join-requests', route => route.fulfill({ json: { address: null, spaces: [] } }));
  await page.goto('/');
  await expect(page.getByText('Your address is not verified, contact an administrator')).toBeVisible();
  await expect(page.getByRole('list', { name: 'Spaces' })).toHaveCount(0);
});

test('Claire works in the space once she is accepted, and a member asks for another one from the top bar', async ({ page }) => {
  await ofNoSpace(page);
  await page.route('**/api/my-join-requests', route => route.fulfill({ json: { address: 'claire@acme.example', spaces: [{ space: 'payments-team', displayName: null, request: { id: '5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11', standing: 'waiting' } }] } }));
  await page.goto('/');
  await expect(page.getByRole('button', { name: 'See whether I was answered' })).toBeVisible();
  await page.unroute('**/api/my-team-spaces');
  await page.unroute('**/api/admin/team-spaces');
  await page.getByRole('button', { name: 'See whether I was answered' }).click();
  await expect(page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Generate' })).toBeEnabled();
  await expect(page.getByRole('heading', { level: 2, name: 'You belong to no space' })).toHaveCount(0);
  await page.unroute('**/api/my-join-requests');
  await page.locator('header').getByRole('button', { name: 'Join a space' }).click();
  await expect(page.getByRole('heading', { level: 2, name: 'Join a space' })).toBeVisible();
  await expect(line(page, 'Livraison').getByRole('button', { name: 'Ask again to join Livraison · livraison' })).toBeVisible();
});
