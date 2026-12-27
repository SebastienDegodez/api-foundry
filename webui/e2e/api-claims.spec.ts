import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// Claiming an API without owner (A4.4, A4.5), against the Microcks mock of e2e/foundry-api.yaml: Claire claims acme-geo for payments-team from its
// page and may take the claim back; Nadia reads the claims that wait, validates and refuses. The mock is stateless: how an answered claim reads is
// given by the test. The captures go to e2e-captures/.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 900 } });

const claim = (page: Page) => page.getByRole('region', { name: 'Claim', exact: true });
const claims = (page: Page) => page.getByRole('region', { name: 'API claims', exact: true });
const waiting = (page: Page) => claims(page).getByRole('listitem');
// What the last answer to a claim did, above what the last decision on who validates did.
const said = (page: Page) => claims(page).getByRole('status').first();
const openApi = async (page: Page, name: string) => {
  await page.goto('/#catalogue');
  await page.getByRole('button', { name, exact: true }).click();
};
const standing = (page: Page, outcome: string, claimable: boolean) => page.route('**/api/my-api-claims?**', route => route.fulfill({
  json: { claimable, withdrawable: false, claim: { id: 'c1', outcome, person: 'Nadia', at: '2027-01-14T09:00:00Z' } }
}));

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`AC-01, AC-05: Claire claims an API without owner, reads that the claim waits, then takes it back (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await openApi(page, 'acme-geo');
    const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/api/my-api-claims'));
    await claim(page).getByRole('button', { name: 'Claim', exact: true }).click();
    expect((await sent).postDataJSON()).toEqual({ api: 'acme-geo' });
    await expect(claim(page).getByText('A claim is already waiting')).toBeVisible();
    await expect(claim(page).getByText('Asked by Claire on 2027-01-12')).toBeVisible();
    await expect(claim(page).getByRole('button')).toHaveText(['Withdraw the claim']);
    await expect(claim(page).getByRole('button')).toBeFocused();
    await expect(page.getByRole('heading', { name: 'This API has no owner' })).toBeVisible();
    await page.screenshot({ path: `e2e-captures/api-claim-${name}.png` });
    await claim(page).getByRole('button', { name: 'Withdraw the claim' }).click();
    await expect(claim(page).getByRole('status')).toHaveText('Claim withdrawn');
    await expect(claim(page).getByRole('button', { name: 'Claim', exact: true })).toBeFocused();
  });

  test(`AC-01, AC-02: Nadia reads the claims that wait, validates one, and another once she read its partner (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await page.goto('/#admin');
    await expect(waiting(page)).toHaveText([/^api-stock · payments-team · asked by Claire on 2027-01-12/, /^api-paiement · checkout-team · asked by Paul on 2027-01-13/]);
    await claims(page).screenshot({ path: `e2e-captures/api-claims-${name}.png` });
    const read = page.waitForRequest(request => request.method() === 'GET' && request.url().endsWith('/api/admin/api-assignments'));
    await claims(page).getByRole('button', { name: 'Validate the claim on api-stock by payments-team' }).click();
    await read;
    await expect(said(page)).toHaveText('api-stock belongs to payments-team.');
    await expect(waiting(page)).toHaveText([/^api-paiement/]);

    await claims(page).getByRole('button', { name: 'Validate the claim on api-paiement by checkout-team' }).click();
    const asked = claims(page).getByRole('group', { name: 'Open to Lumen Bank: this access follows the API' });
    await expect(asked).toBeFocused();
    await expect(asked).toContainText('the partners it is open to see it again');
    const sent = page.waitForRequest(request => request.method() === 'POST');
    await asked.getByRole('button', { name: 'Validate anyway' }).click();
    expect((await sent).postDataJSON()).toEqual({ confirmed: ['lumen-bank'] });
    await expect(said(page)).toHaveText('api-paiement belongs to checkout-team.');
  });
}

test('AC-02: Claire reads on the page of her API that Nadia validated the claim', async ({ page }) => {
  await standing(page, 'validated', false);
  await openApi(page, 'acme-payments');
  await expect(claim(page).getByText('Validated by Nadia')).toBeVisible();
  await expect(claim(page).getByRole('button')).toHaveCount(0);
  await expect(page.getByRole('tablist')).toBeVisible();
});

test('AC-03: Nadia refuses a claim, and Claire reads it, with the button that claims again', async ({ page }) => {
  await page.goto('/#admin');
  await claims(page).getByRole('button', { name: 'Refuse the claim on api-stock by payments-team' }).click();
  await expect(said(page)).toHaveText('Claim on api-stock by payments-team refused.');
  await expect(claims(page).getByRole('heading', { name: 'API claims' })).toBeFocused();
  await standing(page, 'refused', true);
  await page.goto('about:blank');
  await openApi(page, 'acme-geo');
  await expect(claim(page).getByText('Refused by Nadia')).toBeVisible();
  await expect(claim(page).getByRole('button', { name: 'Claim', exact: true })).toBeEnabled();
});
