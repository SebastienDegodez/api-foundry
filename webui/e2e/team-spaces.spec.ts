import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The « Espaces » zone of the Administration (A2.2), against the Microcks mock of e2e/foundry-api.yaml: Nadia creates paiements,
// « Équipe Paiements », then renames it « Paiements Europe ». The mock is stateless, each decision has one answer.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 1000 } });

const zone = (page: Page) => page.getByRole('region', { name: 'Spaces', exact: true });
const journal = (page: Page) => page.getByRole('list', { name: 'Journal of the spaces' }).getByRole('listitem');

async function create(page: Page, space: string, name: string) {
  const form = page.getByRole('form', { name: 'Create a space' });
  await form.getByRole('textbox', { name: 'Identifier' }).fill(space);
  await form.getByRole('textbox', { name: 'Displayed name' }).fill(name);
  await form.getByRole('button', { name: 'Create the space' }).click();
}

test('AC-01: Nadia creates a space, reads it by its name, traced, then opens its members to name a group', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Instance' }).click();
  const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/api/admin/team-spaces'));
  await create(page, 'paiements', 'Équipe Paiements');
  expect((await sent).postDataJSON()).toEqual({ space: 'paiements', name: 'Équipe Paiements' });
  await expect(zone(page).getByText('Équipe Paiements · paiements is created. Name its members to open it to them.', { exact: false })).toBeVisible();
  await expect(journal(page).first()).toHaveText('paiements: created, « Équipe Paiements » Nadia, 2026-12-24');
  const roles = page.waitForRequest(request => request.url().includes('/api/admin/team-spaces/') && request.url().endsWith('/roles'));
  await zone(page).getByRole('listitem').filter({ hasText: 'Équipe Paiements · paiements' }).getByRole('button', { name: 'Members' }).click();
  await roles;
  await expect(page.getByRole('heading', { name: 'Rights in the space' })).toBeVisible();
  await page.getByRole('link', { name: 'back to the spaces' }).click();
  await expect(zone(page)).toBeVisible();
});

test('AC-02: Nadia renames the space, its identifier stays beside its new name', async ({ page }) => {
  await page.goto('/#admin');
  await create(page, 'paiements', 'Équipe Paiements');
  const row = zone(page).getByRole('list', { name: 'Spaces' }).getByRole('listitem').filter({ hasText: 'paiements' });
  await row.getByRole('button', { name: 'Rename' }).click();
  const form = page.getByRole('form', { name: 'Rename Équipe Paiements · paiements' });
  await expect(form.getByRole('textbox', { name: 'Displayed name' })).toBeFocused();
  await form.getByRole('textbox', { name: 'Displayed name' }).fill('Paiements Europe');
  await form.getByRole('button', { name: 'Save' }).click();
  await expect(row.getByText('Paiements Europe · paiements')).toBeVisible();
  await expect(journal(page).first()).toHaveText('paiements: Équipe Paiements → Paiements Europe Nadia, 2026-12-25');
});

test('AC-03: a taken identifier is refused under the form, and the spaces stay as they are', async ({ page }) => {
  await page.route('**/api/admin/team-spaces', route => (route.request().method() === 'POST'
    ? route.fulfill({ status: 409, contentType: 'application/problem+json', json: { title: 'Refused', status: 409, detail: 'taken', reason: 'SpaceIdentifierTaken', parameters: [] } })
    : route.fallback()));
  await page.goto('/#admin');
  await create(page, 'payments-team', 'Payments');
  await expect(zone(page).getByRole('alert')).toHaveText('This identifier is already taken');
  await expect(zone(page).getByRole('textbox', { name: 'Identifier' })).toBeFocused();
  await expect(page.getByRole('form', { name: 'Create a space' }).getByRole('textbox', { name: 'Identifier' })).toHaveValue('payments-team');
  await expect(zone(page).getByRole('list', { name: 'Spaces' }).getByRole('listitem')).toHaveCount(3);
});
