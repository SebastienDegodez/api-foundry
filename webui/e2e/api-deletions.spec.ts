import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// Deleting an API from the catalogue, then restoring it (A2.9), against the Microcks mock of e2e/foundry-api.yaml: Nadia reads which partner
// loses api-legacy, deletes it, and restores it from the list. The mock is stateless: what is deleted when the page opens is given by the test.
// The captures go to e2e-captures/.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 900 } });

const LUMEN = [{ company: 'lumen-bank', name: 'Lumen Bank' }];

const deletions = (page: Page) => page.getByRole('region', { name: 'Deleted APIs', exact: true });
const deleted = (page: Page) => deletions(page).getByRole('list', { name: 'Deleted APIs' }).getByRole('listitem');

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`AC-05, AC-01: Nadia reads that Lumen Bank loses the API and that its mock stays, then deletes it (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await page.goto('/#admin');
    await expect(deletions(page).getByText('No API is deleted.')).toBeVisible();
    await deletions(page).getByRole('combobox', { name: 'API to delete' }).selectOption('api-legacy');
    await deletions(page).getByRole('button', { name: 'Delete', exact: true }).click();
    const asked = deletions(page).getByRole('group', { name: 'Lumen Bank will no longer have access to it. Microcks goes on serving its mock.', exact: true });
    await expect(asked).toBeFocused();
    await expect(asked).toContainText('Its SDK repositories stay on their forge');
    await expect(asked).toContainText('no trusted pipeline reads its contract');
    await deletions(page).screenshot({ path: `e2e-captures/api-deletions-${name}.png` });
    const sent = page.waitForRequest(request => request.method() === 'POST');
    await asked.getByRole('button', { name: 'Delete api-legacy' }).click();
    expect((await sent).postDataJSON()).toEqual({ api: 'api-legacy', confirmed: ['lumen-bank'] });
    await expect(deletions(page).getByRole('status')).toHaveText('api-legacy is deleted from the catalogue.');
    await expect(deletions(page).getByRole('heading', { name: 'Deleted APIs' })).toBeFocused();
    await expect(deleted(page)).toHaveText([/^api-legacy · 2\.0\.0 · payments-team · deleted by Nadia on 2027-02-03/]);
    await expect(deletions(page).getByRole('option', { name: /^api-legacy/ })).toHaveCount(0);
  });
}

test('AC-03, example 6: Nadia restores api-legacy, whose version 2.1.0 was imported meanwhile, once she read who will see it again', async ({ page }) => {
  await page.route('**/api/admin/deleted-apis', async route => (route.request().method() === 'GET' ? route.fulfill({
    json: { apis: [], deleted: [{ api: 'api-legacy', version: '2.1.0', teams: ['payments-team'], person: 'Nadia', at: '2027-02-03T09:00:00Z', partners: LUMEN }], decisions: [] }
  }) : route.continue()));
  await page.goto('/#admin');
  await expect(deleted(page)).toHaveText([/^api-legacy · 2\.1\.0/]);
  const restore = deletions(page).getByRole('button', { name: 'Restore api-legacy' });
  await expect(restore).toHaveAccessibleDescription('Lumen Bank will see it again.');
  const sent = page.waitForRequest(request => request.method() === 'DELETE');
  await restore.click();
  expect((await sent).postDataJSON()).toEqual({ confirmed: ['lumen-bank'] });
  await expect(deletions(page).getByRole('status')).toHaveText('api-legacy is back in the catalogue.');
  await expect(deletions(page).getByText('No API is deleted.')).toBeVisible();
  await expect(deletions(page).getByRole('option', { name: 'api-legacy · 2.0.0' })).toBeAttached();
});

test('EP-007: the pipelines of a deleted API leave the Administration at once, and come back once it is restored', async ({ page }) => {
  const pipelines = page.getByRole('region', { name: 'Trusted pipelines', exact: true });
  const trusted = pipelines.getByRole('list', { name: 'Trusted pipelines', exact: true }).getByRole('listitem');
  const docs = { api: 'api-legacy', forge: 'GitHub', repository: 'payments-team/legacy-docs', person: 'Inès', at: '2027-01-02T09:00:00Z', sdk: false, suspended: false };
  let gone = false;
  page.on('response', response => {
    gone = response.url().includes('/api/admin/deleted-apis') && response.request().method() !== 'GET' ? response.request().method() === 'POST' : gone;
  });
  await page.route('**/api/admin/trusted-pipelines', route => route.fulfill({ json: { readable: true, manageable: true, pipelines: gone ? [] : [docs], decisions: [] } }));
  await page.goto('/#admin');
  await expect(trusted).toHaveText([/^GitHub · payments-team\/legacy-docs · may read api-legacy/]);
  await deletions(page).getByRole('combobox', { name: 'API to delete' }).selectOption('api-legacy');
  await deletions(page).getByRole('button', { name: 'Delete', exact: true }).click();
  await deletions(page).getByRole('button', { name: 'Delete api-legacy' }).click();
  await expect(trusted).toHaveCount(0);
  await expect(pipelines.getByText('Those of an API deleted from the catalogue read nothing and are not shown')).toBeVisible();
  await deletions(page).getByRole('button', { name: 'Restore api-legacy' }).click();
  await expect(trusted).toHaveCount(1);
});
