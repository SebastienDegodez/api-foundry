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

// The repositories of a space (A2.8): Nadia opens those of one, attaches acme/payments-api, reads those the settings attach, and
// confirms before a repository is shared.
async function repositoriesOf(page: Page, space: string) {
  await page.goto('/#admin');
  await zone(page).getByRole('list', { name: 'Spaces' }).getByRole('listitem').filter({ hasText: space }).getByRole('button', { name: 'Repositories' }).click();
  const repositories = page.getByRole('region', { name: `Repositories of ${space}` });
  await expect(repositories.getByRole('heading', { name: `Repositories of ${space}` })).toBeFocused();
  return { repositories, held: repositories.getByRole('list', { name: `Repositories of ${space}` }).getByRole('listitem') };
}

test('A2.8 AC-01: Nadia attaches a repository to a space, reads it traced, then detaches it', async ({ page }) => {
  const { repositories, held } = await repositoriesOf(page, 'payments-team');
  await expect(repositories.getByText('No repository yet')).toBeVisible();
  const sent = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/api/admin/team-spaces/payments-team/repositories'));
  await repositories.getByRole('textbox', { name: 'Repository' }).fill('acme/payments-api');
  await repositories.getByRole('button', { name: 'Attach' }).click();
  expect((await sent).postDataJSON()).toEqual({ forge: 'github', repository: 'acme/payments-api', confirmed: [] });
  await expect(held).toHaveText([/^acme\/payments-api/]);
  const decisions = repositories.getByRole('list', { name: 'Journal of the repositories' }).getByRole('listitem');
  await expect(decisions.first()).toHaveText('acme/payments-api attached Nadia, 2026-12-25');
  await expect(repositories.getByText('An API that no space owns any more has no owner')).toBeVisible();
  await held.getByRole('button', { name: 'Detach' }).click();
  await expect(repositories.getByText('No repository yet')).toBeVisible();
  await expect(repositories.getByRole('status').filter({ hasText: 'is detached' })).toHaveText(
    'acme/payments-api is detached. Its APIs leave the space, except those a wider setting, another repository or an assignment still gives it.');
  await expect(decisions.first()).toHaveText('acme/payments-api detached Nadia, 2026-12-26');
});

test('A2.8 AC-03: a repository the settings of the instance attach is read as such, with no button to detach it', async ({ page }) => {
  const { repositories, held } = await repositoriesOf(page, 'checkout-team');
  await expect(held).toHaveText(['acme/checkout-api · setting of the instance']);
  await expect(repositories.getByRole('button', { name: 'Detach' })).toHaveCount(0);
});

test('A4.2: a detachment that takes an API away from Lumen Bank is done once Nadia read its name and confirmed', async ({ page }) => {
  const url = '**/api/admin/team-spaces/payments-team/repositories**';
  const attached = { space: 'payments-team', repositories: [{ forge: 'github', repository: 'acme/invoices', configured: false }], decisions: [] };
  await page.route(url, route => {
    if (route.request().method() !== 'DELETE') {
      return route.fulfill({ json: attached });
    }
    return new URL(route.request().url()).searchParams.has('confirmed') ? route.fulfill({ json: { ...attached, repositories: [] } }) : route.fulfill({
      status: 409, contentType: 'application/problem+json',
      json: { title: 'Refused', status: 409, detail: 'asked', reason: 'PartnersLoseAccess', parameters: ['api-facture (Lumen Bank)', 'lumen-bank:api-facture'] }
    });
  });
  const { repositories, held } = await repositoriesOf(page, 'payments-team');
  await held.getByRole('button', { name: 'Detach' }).click();
  const asked = repositories.getByRole('group', { name: 'Partners lose access: api-facture (Lumen Bank)' });
  await expect(asked).toBeFocused();
  await expect(asked).toContainText('Once acme/invoices is detached, no space owns these APIs');
  const sent = page.waitForRequest(request => request.method() === 'DELETE' && request.url().includes('confirmed='));
  await asked.getByRole('button', { name: 'Detach anyway' }).click();
  expect(new URL((await sent).url()).searchParams.getAll('confirmed')).toEqual(['lumen-bank:api-facture']);
  await expect(asked).toHaveCount(0);
  await expect(repositories.getByText('No repository yet')).toBeVisible();
});

test('A2.8 AC-05: a repository of another space is shared once Nadia read its name and confirmed', async ({ page }) => {
  await page.route('**/api/admin/team-spaces/orders-team/repositories', route => (route.request().postDataJSON()?.confirmed.length === 0
    ? route.fulfill({ status: 409, contentType: 'application/problem+json', json: { title: 'Refused', status: 409, detail: 'asked', reason: 'RepositoryAttachedElsewhere', parameters: ['checkout-team'] } })
    : route.fallback()));
  const { repositories, held } = await repositoriesOf(page, 'orders-team');
  await repositories.getByRole('textbox', { name: 'Repository' }).fill('acme/shared-api');
  await repositories.getByRole('button', { name: 'Attach' }).click();
  const asked = repositories.getByRole('group', { name: 'Already attached to checkout-team' });
  await expect(asked).toBeFocused();
  await expect(asked).toContainText('Once confirmed, the APIs of acme/shared-api belong to checkout-team and to orders-team, except those assigned to one space.');
  await expect(held).toHaveCount(0);
  const sent = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/orders-team/repositories'));
  await asked.getByRole('button', { name: 'Attach anyway' }).click();
  expect((await sent).postDataJSON()).toEqual({ forge: 'github', repository: 'acme/shared-api', confirmed: ['checkout-team'] });
  await expect(held).toHaveText([/^acme\/shared-api/]);
});
