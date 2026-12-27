import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// Archiving a team space, then restoring it (A2.2), against the Microcks mock of e2e/foundry-api.yaml: Nadia archives livraison, reads which APIs
// paiements must transfer first, and restores livraison. The mock is stateless: which spaces there are is given by the test. The captures go
// to e2e-captures/.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 1000 } });

const LIVRAISON = 'Livraison · livraison';
const TRACE = { person: 'Nadia', at: '2027-02-03T09:00:00Z' };
const zone = (page: Page) => page.getByRole('region', { name: 'Spaces', exact: true });
const spaces = (page: Page) => zone(page).getByRole('list', { name: 'Spaces', exact: true }).getByRole('listitem');
const archived = (page: Page) => zone(page).getByRole('list', { name: 'Archived spaces' }).getByRole('listitem');

// The spaces Foundry answers follow what was archived and restored; so do those the person works in: paiements, then livraison.
async function foundry(page: Page, gone = false) {
  let without = gone;
  page.on('response', response => {
    const method = response.request().method();
    without = response.ok() && response.url().includes('/api/admin/archived-team-spaces') && method !== 'GET' ? method === 'POST' : without;
  });
  await page.route('**/api/admin/team-spaces', route => route.fulfill({
    json: { spaces: without ? ['paiements'] : ['livraison', 'paiements'], manageable: true, names: without ? [] : [{ space: 'livraison', name: 'Livraison' }], decisions: [] }
  }));
  await page.route('**/api/my-team-spaces', route => route.fulfill({
    json: { spaces: ['paiements', 'livraison'].filter(name => !without || name !== 'livraison').map(name => ({ name, displayName: null, changeable: true, changeableApis: [] })) }
  }));
}

for (const [theme, name] of [['paper', 'light'], ['deep-ink', 'dark']] as const) {
  test(`AC-01: Nadia archives livraison, which leaves the spaces of its members, traced (${name})`, async ({ page }) => {
    await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
    await foundry(page);
    await page.goto('/#admin');
    await expect(zone(page).getByText('No space is archived')).toBeVisible();
    await zone(page).getByRole('button', { name: `Archive ${LIVRAISON}` }).click();
    const asked = zone(page).getByRole('group', { name: `Once ${LIVRAISON} is archived, its members no longer see it nor work in it.` });
    await expect(asked).toBeFocused();
    await expect(asked).toContainText('Nothing is erased');
    await zone(page).screenshot({ path: `e2e-captures/archived-spaces-${name}.png` });
    const sent = page.waitForRequest(request => request.method() === 'POST');
    await expect(page.getByRole('option', { name: 'livraison', exact: true })).toBeAttached();
    await asked.getByRole('button', { name: `Archive ${LIVRAISON}` }).click();
    expect((await sent).postDataJSON()).toEqual({ space: 'livraison' });
    await expect(zone(page).getByText(`${LIVRAISON} is archived.`)).toBeVisible();
    await expect(zone(page).getByRole('heading', { name: 'Archived spaces' })).toBeFocused();
    await expect(archived(page)).toHaveText([/^Livraison · livraison · archived by Nadia on 2027-02-03/]);
    await expect(spaces(page)).toHaveText([/^paiements/]);
    await expect(zone(page).getByRole('list', { name: 'Journal of the archivings' }).getByRole('listitem')).toHaveText([/^livraison archived .*Nadia, 2027-02-03/]);
    await expect(page.getByRole('option', { name: 'livraison' })).toHaveCount(0);
  });
}

test('AC-02: paiements owns two APIs: their names are read under the confirmation, and it stays open to its members', async ({ page }) => {
  await foundry(page);
  await page.route('**/api/admin/archived-team-spaces', route => (route.request().method() === 'POST'
    ? route.fulfill({ status: 409, contentType: 'application/problem+json', json: { title: 'Conflict', status: 409, detail: 'x', reason: 'SpaceOwnsApis', parameters: ['2', 'api-facture, api-paiement', '0'] } })
    : route.continue()));
  await page.goto('/#admin');
  await zone(page).getByRole('button', { name: 'Archive paiements' }).click();
  await zone(page).getByRole('group').getByRole('button', { name: 'Archive paiements' }).click();
  await expect(zone(page).getByRole('group').getByRole('alert')).toHaveText('2 APIs to transfer first: api-facture, api-paiement');
  await expect(spaces(page)).toHaveCount(2);
  await expect(zone(page).getByText('No space is archived')).toBeVisible();
});

test('AC-03: Nadia restores livraison, which comes back among the spaces', async ({ page }) => {
  await foundry(page, true);
  await page.route('**/api/admin/archived-team-spaces', route => (route.request().method() === 'GET'
    ? route.fulfill({ json: { spaces: [{ space: 'livraison', name: 'Livraison', ...TRACE }], decisions: [{ ...TRACE, space: 'livraison', archived: true }] } }) : route.continue()));
  await page.goto('/#admin');
  await expect(spaces(page)).toHaveCount(1);
  const sent = page.waitForRequest(request => request.method() === 'DELETE');
  await zone(page).getByRole('button', { name: `Restore ${LIVRAISON}` }).click();
  expect((await sent).url()).toContain('?space=livraison');
  await expect(zone(page).getByText(`${LIVRAISON} is restored: its members work in it again.`)).toBeVisible();
  await expect(spaces(page)).toHaveText([/^Livraison · livraison/, /^paiements/]);
  await expect(zone(page).getByText('No space is archived')).toBeVisible();
});

test('livraison restored says which repository it now shares with paiements', async ({ page }) => {
  await foundry(page, true);
  await page.route('**/api/admin/archived-team-spaces**', route => route.fulfill({
    json: route.request().method() === 'GET' ? { spaces: [{ space: 'livraison', name: 'Livraison', ...TRACE }], decisions: [] }
      : { spaces: [], decisions: [], shared: [{ forge: 'github', repository: 'acme/livraison-api', spaces: ['paiements'] }] }
  }));
  await page.goto('/#admin');
  await zone(page).getByRole('button', { name: `Restore ${LIVRAISON}` }).click();
  await expect(zone(page).getByRole('status').filter({ hasText: 'restored' })).toContainText('Repository acme/livraison-api is now shared with paiements');
});

test('paiements takes a repository livraison, archived, still notes, once Nadia read what its restoration will do', async ({ page }) => {
  await foundry(page, true);
  await page.route('**/api/admin/team-spaces/paiements/repositories', route => {
    const method = route.request().method();
    const confirmed: string[] = method === 'PUT' ? route.request().postDataJSON().confirmed : [];
    const attached = confirmed.includes('livraison');
    return method === 'PUT' && !attached
      ? route.fulfill({ status: 409, contentType: 'application/problem+json', json: { title: 'Conflict', status: 409, detail: 'x', reason: 'RepositoryNotedByArchived', parameters: ['livraison'] } })
      : route.fulfill({ json: { space: 'paiements', repositories: attached ? [{ forge: 'github', repository: 'acme/livraison-api', configured: false }] : [], decisions: [] } });
  });
  await page.goto('/#admin');
  await spaces(page).getByRole('button', { name: 'Repositories' }).click();
  await zone(page).getByRole('textbox', { name: 'Repository' }).fill('acme/livraison-api');
  await zone(page).getByRole('button', { name: 'Attach', exact: true }).click();
  const asked = zone(page).getByRole('group', { name: 'Also noted for livraison, archived, which will share it once restored' });
  await expect(asked).toBeFocused();
  await expect(asked).toContainText('If livraison is restored, they will belong to it too');
  await asked.getByRole('button', { name: 'Attach anyway' }).click();
  await expect(zone(page).getByRole('list', { name: 'Repositories of paiements' }).getByRole('listitem')).toHaveText([/^acme\/livraison-api/]);
});

test('Karim, whose request and claim closed with livraison, reads it where he made them', async ({ page }) => {
  await page.route('**/api/my-join-requests', route => route.fulfill({
    json: { address: 'karim@acme.example', spaces: [{ space: 'livraison', displayName: 'Livraison', request: { id: 'r1', standing: 'closed' } }] }
  }));
  await page.route('**/api/my-team-spaces', route => route.fulfill({ json: { spaces: [] } }));
  await page.route('**/api/admin/team-spaces', route => route.fulfill({ json: { spaces: [], manageable: false, names: [], decisions: [] } }));
  await page.route('**/api/my-api-claims/closed?**', route => route.fulfill({ json: { claims: [{ space: 'livraison', person: 'Karim', at: '2027-01-12T09:00:00Z' }] } }));
  await page.goto('/');
  const line = page.getByRole('list', { name: 'Spaces' }).getByRole('listitem');
  await expect(line).toHaveText('Livraison · livraisonRequest closed: space archived');
  await expect(line.getByRole('button')).toHaveCount(0);
  await page.goto('about:blank');
  await page.goto('/#catalogue');
  await page.getByRole('button', { name: 'acme-geo', exact: true }).click();
  await expect(page.getByRole('region', { name: 'Request closed: space archived' })).toContainText('livraison, asked by Karim on 2027-01-12');
});
