import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The validation of a claim by another team (A4.6, A4.7), against the Microcks mock of e2e/foundry-api.yaml: Léa, of checkout-team, reads
// « To validate » beside the catalogue; Nadia decides whether another team validates. The mock is stateless and lists no claim: what waits is
// given by the test. The captures go to e2e-captures/.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 900 } });

type Waiting = { id: string; api: string; space: string; at: string; obstacle: string | null };
const stock: Waiting = { id: '5b0f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11', api: 'api-stock', space: 'payments-team', at: '2027-01-12T09:00:00Z', obstacle: null };
const devis: Waiting = { id: '6c1f0f0e-9d55-4b52-8a0e-3a5c2b0a7f11', api: 'api-devis', space: 'delivery-team', at: '2027-01-13T09:00:00Z', obstacle: null };

const toValidate = (page: Page) => page.getByRole('region', { name: 'To validate', exact: true });
const option = (page: Page) => page.getByRole('group', { name: 'Validation by another team' });
const open = async (page: Page, ...claims: Waiting[]) => {
  await page.route('**/api/api-claims', route => route.fulfill({ json: { claims } }));
  await page.goto('/#catalogue');
};

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`AC-01: Léa validates the claim of payments-team, and the catalogue is read again (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await open(page, stock);
    await expect(toValidate(page).getByRole('listitem')).toHaveText([/^api-stock payments-team · asked on 2027-01-12Validate$/]);
    await page.screenshot({ path: `e2e-captures/claims-to-validate-${name}.png` });
    const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith(`/api/api-claims/${stock.id}/validation`));
    const read = page.waitForRequest(request => request.method() === 'GET' && request.url().includes('/api/portal/catalogue?'));
    await toValidate(page).getByRole('button', { name: 'Validate the claim on api-stock by payments-team' }).click();
    await sent;
    await read;
    await expect(toValidate(page).getByRole('status')).toHaveText('api-stock belongs to payments-team.');
    await expect(toValidate(page).getByRole('heading')).toBeFocused();
    await expect(toValidate(page).getByRole('listitem')).toHaveCount(0);
  });

  test(`AC-04: Nadia disables the validation by another team, and reads the trace (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await page.goto('/#admin');
    await expect(option(page)).toContainText('Active: a Contributor or an Administrator of another team space validates the claim.');
    const sent = page.waitForRequest(request => request.method() === 'PATCH');
    await option(page).getByRole('button', { name: 'Disable validation by another team' }).click();
    expect((await sent).postDataJSON()).toEqual({ active: false });
    await expect(option(page).getByRole('status')).toHaveText('Validation by another team disabled');
    await expect(option(page).getByRole('listitem')).toHaveText([/^Disabled Nadia/]);
    await expect(option(page).getByRole('button', { name: 'Enable validation by another team' })).toBeFocused();
    await option(page).screenshot({ path: `e2e-captures/claims-by-another-team-${name}.png` });
  });
}

test('AC-02, AC-03: Léa reads why she does not validate, in place of the button', async ({ page }) => {
  await open(page, { ...stock, obstacle: 'MemberOfClaimingTeam' }, { ...devis, obstacle: 'SeveralTeamsClaim' });
  await expect(toValidate(page).getByRole('listitem').first()).toContainText('You are a member of the team that claims');
  await expect(toValidate(page).getByRole('listitem').last()).toContainText('Several teams claim it, an administrator decides');
  await expect(toValidate(page).getByRole('button')).toHaveCount(0);
});

test('Léa reads that she made the claim, or that validating would show the API outside the company again', async ({ page }) => {
  await open(page, { ...stock, obstacle: 'ClaimMadeByThemselves' }, { ...devis, obstacle: 'ClaimKeptForAdministrator' });
  await expect(toValidate(page).getByRole('listitem').first()).toContainText('You made this claim: somebody else validates it');
  await expect(toValidate(page).getByRole('listitem').last()).toContainText('An administrator of the instance decides: validating would show the API outside the company again');
  await expect(toValidate(page).getByRole('button')).toHaveCount(0);
});

test('AC-03: a second claim that came meanwhile is told once Léa validates', async ({ page }) => {
  await open(page, stock);
  await page.route('**/api/api-claims/*/validation', route => route.fulfill({
    status: 409, contentType: 'application/problem+json', json: { title: 'Conflict', status: 409, detail: 'x', reason: 'SeveralTeamsClaim', parameters: [] }
  }));
  await expect(toValidate(page).getByRole('listitem')).toHaveCount(1);
  await page.route('**/api/api-claims', route => route.fulfill({ json: { claims: [{ ...stock, obstacle: 'SeveralTeamsClaim' }] } }));
  await toValidate(page).getByRole('button', { name: 'Validate the claim on api-stock by payments-team' }).click();
  await expect(toValidate(page).getByRole('alert')).toHaveText('Several teams claim it, an administrator decides');
  await expect(toValidate(page).getByRole('button')).toHaveCount(0);
});

test('AC-04: nothing is listed to validate while no claim is given', async ({ page }) => {
  await page.goto('/#catalogue');
  await expect(page.getByRole('heading', { level: 2, name: 'API catalogue' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'acme-payments', exact: true }).first()).toBeVisible();
  await expect(toValidate(page)).toHaveCount(0);
});
