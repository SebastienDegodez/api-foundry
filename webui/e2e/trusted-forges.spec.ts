import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The « Trusted forges » zone of the Administration (EP-007), against the Microcks mock of e2e/foundry-api.yaml: Thomas declares contoso, whose issuer
// answers, then withdraws it; an identifier no issuer answers for is refused. The mock is stateless, each answer is that of its request.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 1000 } });

const CONTOSO = '7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913';
const UNKNOWN = '7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b914';
const zone = (page: Page) => page.getByRole('region', { name: 'Trusted forges', exact: true });
const form = (page: Page) => zone(page).getByRole('form', { name: 'Declare an Azure DevOps organisation' });
const declared = (page: Page) => zone(page).getByRole('list', { name: 'Declared organisations' }).getByRole('listitem');
const journal = (page: Page) => zone(page).getByRole('list', { name: 'Journal of the trusted forges' }).getByRole('listitem');
const declare = async (page: Page, identifier: string) => {
  await form(page).getByRole('textbox', { name: 'Name of the organisation' }).fill('contoso');
  await form(page).getByRole('textbox', { name: 'Identifier of the organisation' }).fill(identifier);
  await form(page).getByRole('button', { name: 'Declare' }).click();
};

test('AC-01, AC-04: Thomas declares contoso, reads its issuer and the journal, then withdraws it', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Instance' }).click();
  await expect(zone(page)).toContainText('Declaring an organisation opens no contract by itself');
  const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/api/admin/trusted-forges'));
  await declare(page, CONTOSO);
  expect((await sent).postDataJSON()).toEqual({ name: 'contoso', organisation: CONTOSO });
  await expect(declared(page)).toHaveText([new RegExp(`^Azure DevOps · contoso · https://vstoken\\.dev\\.azure\\.com/${CONTOSO} · declared by Thomas`)]);
  await expect(zone(page).getByRole('status')).toHaveText('contoso is declared.');
  await expect(journal(page)).toHaveText([`contoso (${CONTOSO}) declared Thomas, 2026-12-25`]);

  await declared(page).getByRole('button', { name: 'Withdraw' }).click();
  const asked = page.getByRole('dialog', { name: 'Withdraw contoso' });
  await expect(asked.getByRole('button', { name: 'Cancel' })).toBeFocused();
  await expect(asked).toContainText(`the pipelines of contoso (${CONTOSO})`);
  await asked.getByRole('button', { name: 'Withdraw contoso' }).click();
  await expect(declared(page)).toHaveCount(0);
  await expect(journal(page).first()).toHaveText(`contoso (${CONTOSO}) withdrawn Thomas, 2027-01-15`);
  await expect(zone(page).getByRole('heading', { name: 'Trusted forges', exact: true })).toBeFocused();
});

test('AC-03: an identifier no issuer answers for is refused beside its field, and nothing is listed', async ({ page }) => {
  await page.goto('/#admin');
  await declare(page, UNKNOWN);
  await expect(zone(page).getByRole('alert')).toHaveText(/^Organisation not found/);
  await expect(form(page).getByRole('textbox', { name: 'Identifier of the organisation' })).toBeFocused();
  await expect(declared(page)).toHaveCount(0);
});

test('AC-02: Inès, who does not administer the instance, reads nothing of the trusted forges', async ({ page }) => {
  await page.route('**/api/admin/trusted-forges', route => route.fulfill({
    status: 403, contentType: 'application/problem+json', json: { title: 'Forbidden', status: 403, detail: 'only an administrator', reason: 'NotAnAdministrator', parameters: [] }
  }));
  const refused = page.waitForResponse('**/api/admin/trusted-forges');
  await page.goto('/#admin');
  expect((await refused).status()).toBe(403);
  await expect(page.getByRole('region', { name: 'API assignments', exact: true })).toBeVisible();
  await expect(zone(page)).toHaveCount(0);
});
