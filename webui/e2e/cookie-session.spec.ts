import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The session Foundry holds itself (PRD-access A1.5): the built page carries no OIDC meta tag, Foundry signs the person in
// on the server and keeps only an HttpOnly cookie. The page asks GET /bff/user who is signed in; here the browser answers
// for Foundry (page.route), the API calls still go to the Microcks mock of e2e/foundry-api.yaml.

const NADIA = { id: 'f1e2', name: 'Nadia Platform', email: 'nadia@example.org', groups: ['payments-team'], provider: 'oidc', logoutUrl: '/bff/logout?sid=42' };

async function signedInAs(page: Page, person: object | null) {
  await page.route('**/bff/user', route =>
    person
      ? route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(person) })
      : route.fulfill({ status: 401, body: '' }));
}

test.describe('standalone page signed in by Foundry', () => {
  test.use({ locale: 'en-US' });

  test('shows who is signed in and signs every API call in with X-CSRF, never with a token', async ({ page }) => {
    await signedInAs(page, NADIA);
    const asked = page.waitForRequest(request => request.url().endsWith('/bff/user'));
    const messages = page.waitForRequest(request => request.url().endsWith('/api/messages'));

    await page.goto('/');

    expect((await asked).headers()['x-csrf']).toBe('1');
    const call = await messages;
    expect(call.headers()['x-csrf']).toBe('1');
    expect(call.headers().authorization).toBeUndefined();
    await expect(page.getByRole('img', { name: 'Signed in as Nadia Platform' })).toHaveText('NP');
    await expect(page.getByRole('button', { name: 'Sign out' })).toBeVisible();
  });

  test('sends a person no one signed in to the sign-in, back to the page and the review they came for', async ({ page }) => {
    await signedInAs(page, null);
    await page.route('**/bff/login**', route => route.fulfill({ status: 200, contentType: 'text/html', body: '<!doctype html><html lang="en"><title>Sign in</title><main>Sign in</main>' }));

    await page.goto('/?proposal=prop-0042#overview');

    await expect(page).toHaveURL(url => url.pathname === '/bff/login' && url.searchParams.get('returnUrl') === '/?proposal=prop-0042#overview');
  });

  test('signs out with a form post that names the session', async ({ page }) => {
    await signedInAs(page, NADIA);
    await page.route('**/bff/logout**', route => route.fulfill({ status: 200, contentType: 'text/html', body: '<!doctype html><html lang="en"><title>Signed out</title><main>Signed out</main>' }));
    await page.goto('/');
    const signOut = page.waitForRequest(request => request.url().includes('/bff/logout'));

    await page.getByRole('button', { name: 'Sign out' }).click();

    const request = await signOut;
    expect([request.method(), new URL(request.url()).search]).toEqual(['POST', '?sid=42']);
  });

  test('captures the signed-in page in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 2, locale: 'en-US', colorScheme: theme });
      const page = await context.newPage();
      await signedInAs(page, NADIA);
      await page.goto('/?proposal=prop-0042');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await expect(page.getByRole('img', { name: 'Signed in as Nadia Platform' })).toBeVisible();
      // The labels and the review come from the API: wait for them so the capture shows the page as a person sees it.
      await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Overview' }).click();
      await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
      await expect(page.locator('#delivered-examples li')).toHaveCount(4);
      await page.screenshot({ path: `e2e-captures/cookie-session-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
