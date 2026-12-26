import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The « API assignments » zone of the Administration (A4.1), against the Microcks mock of e2e/foundry-api.yaml: Nadia gives api-paiement,
// which no team space owns, to payments-team, then transfers api-facture, which Lumen Bank reads. The mock is stateless, each
// answer is that of the API it is about.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 1000 } });

const zone = (page: Page) => page.getByRole('region', { name: 'API assignments', exact: true });
const form = (page: Page) => zone(page).getByRole('form', { name: 'Assign or transfer an API' });
const ownerless = (page: Page) => zone(page).getByRole('list', { name: 'APIs without owner' }).getByRole('listitem');
const assigned = (page: Page) => zone(page).getByRole('list', { name: 'APIs assigned' }).getByRole('listitem');
const journal = (page: Page) => zone(page).getByRole('list', { name: 'Journal of the assignments' }).getByRole('listitem');

test('AC-01: Nadia assigns an API without owner, which leaves the list, reads it traced, then withdraws it', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('navigation', { name: 'Screens' }).getByRole('button', { name: 'Instance' }).click();
  await expect(ownerless(page)).toHaveText([/^api-paiement/]);
  await ownerless(page).getByRole('button', { name: 'Assign' }).click();
  await expect(form(page).getByRole('combobox', { name: 'API' })).toHaveValue('api-paiement');
  await expect(form(page).getByRole('combobox', { name: 'Space' })).toBeFocused();
  await form(page).getByRole('combobox', { name: 'Space' }).selectOption('payments-team');
  const sent = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/api/admin/api-assignments'));
  await form(page).getByRole('button', { name: 'Assign' }).click();
  expect((await sent).postDataJSON()).toEqual({ api: 'api-paiement', space: 'payments-team', confirmed: [] });
  await expect(ownerless(page)).toHaveCount(0);
  await expect(zone(page).getByRole('status')).toHaveText('api-paiement belongs to payments-team.');
  await expect(assigned(page)).toHaveText([/^api-paiement · payments-team/]);
  await expect(journal(page).first()).toHaveText('api-paiement assigned to payments-team Nadia, 2026-12-25');
  await assigned(page).getByRole('button', { name: 'Withdraw the assignment' }).click();
  await expect(zone(page).getByRole('status')).toHaveText('api-paiement is no longer assigned: it has no owner.');
  await expect(ownerless(page)).toHaveText([/^api-paiement/]);
  await expect(journal(page).first()).toHaveText('api-paiement withdrawn from payments-team Nadia, 2026-12-26');
});

test('AC-02: Nadia reads which partner an API is open to, confirms, and transfers it to another space', async ({ page }) => {
  await page.goto('/#admin');
  await expect(form(page).getByRole('listitem')).toHaveText([
    /^The rights given on this API alone/, /The recette address another space declared does not/, /nobody opens a pull request about this API/, /give yourself a role in that space/
  ]);
  await form(page).getByRole('combobox', { name: 'API' }).selectOption({ label: 'api-facture · checkout-team' });
  await form(page).getByRole('combobox', { name: 'Space' }).selectOption('payments-team');
  await form(page).getByRole('button', { name: 'Transfer' }).click();
  const asked = form(page).getByRole('group', { name: 'Open to Lumen Bank: this access follows the API' });
  await expect(asked).toBeFocused();
  await expect(asked).toContainText('Once confirmed, api-facture belongs to payments-team alone.');
  const sent = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/api/admin/api-assignments'));
  await asked.getByRole('button', { name: 'Transfer anyway' }).click();
  expect((await sent).postDataJSON()).toEqual({ api: 'api-facture', space: 'payments-team', confirmed: ['lumen-bank'] });
  await expect(zone(page).getByRole('status')).toHaveText('api-facture belongs to payments-team.');
  await expect(assigned(page)).toHaveText([/^api-facture · payments-team/]);
  await expect(asked).toHaveCount(0);
});

test('A4.2 AC-01: Nadia reads that Lumen Bank loses the API that its assignment alone gives to a space, then withdraws it', async ({ page }) => {
  const facture = {
    api: 'api-facture', version: '2.0.0', teams: ['checkout-team'], ownerless: false, assignedTo: 'checkout-team', lostOnceWithdrawn: true,
    partners: [{ company: 'lumen-bank', name: 'Lumen Bank' }]
  };
  await page.route('**/api/admin/api-assignments**', route => route.fulfill({
    json: route.request().method() === 'DELETE'
      ? {
        apis: [{ ...facture, teams: [], ownerless: true, assignedTo: null, lostOnceWithdrawn: false }],
        decisions: [{ person: 'Nadia', at: '2026-12-26T09:00:00Z', api: 'api-facture', space: 'checkout-team', assigned: false }]
      }
      : { apis: [facture], decisions: [] }
  }));
  await page.goto('/#admin');
  const withdraw = assigned(page).getByRole('button', { name: 'Withdraw the assignment' });
  await withdraw.click();
  const asked = zone(page).getByRole('group', { name: 'Lumen Bank will no longer have access to it' });
  await expect(asked).toBeFocused();
  await expect(asked).toContainText('api-facture is no longer assigned to checkout-team and has no owner');
  await asked.getByRole('button', { name: 'Cancel' }).click();
  await expect(asked).toHaveCount(0);
  await expect(withdraw).toBeFocused();
  await withdraw.click();
  const sent = page.waitForRequest(request => request.method() === 'DELETE');
  await asked.getByRole('button', { name: 'Withdraw anyway' }).click();
  expect(new URL((await sent).url()).search).toBe('?api=api-facture');
  expect((await sent).postDataJSON()).toEqual({ confirmed: ['lumen-bank:api-facture'] });
  await expect(ownerless(page)).toHaveText([/^api-facture/]);
  await expect(zone(page).getByRole('status')).toHaveText('api-facture is no longer assigned: it has no owner.');
});
