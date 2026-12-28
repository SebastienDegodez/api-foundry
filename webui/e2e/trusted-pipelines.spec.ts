import type { Locator, Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The trusted pipelines (EP-007) against the Microcks mock of e2e/foundry-api.yaml: Inès authorises the pipeline of a repository on the page of
// acme-payments, then revokes it; the repository of another team is refused; Thomas reads those of every API in the Administration. The mock is
// stateless: the list read again after a decision is what that decision answered.
test.use({ timezoneId: 'UTC', locale: 'en-US', viewport: { width: 1280, height: 1000 } });

const DOCS = 'payments-team/acme-payments-docs';
const SDK = 'payments-team/acme-payments-sdk-dotnet';
const LIST = '**/api/portal/apis/acme-payments/trusted-pipelines';
const zone = (page: Page) => page.getByRole('region', { name: 'Trusted pipelines', exact: true });
const trusted = (page: Page) => zone(page).getByRole('list', { name: 'Trusted pipelines', exact: true }).getByRole('listitem');
const journal = (page: Page) => zone(page).getByRole('list', { name: 'Journal of the trusted pipelines' }).getByRole('listitem');
const add = async (within: Locator, repository: string) => {
  await within.getByRole('textbox', { name: 'GitHub repository of the pipeline' }).fill(repository);
  await within.getByRole('button', { name: 'Add', exact: true }).click();
};

async function openSdkTab(page: Page) {
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name: 'acme-payments', exact: true }).click();
  await page.getByRole('tab', { name: 'SDK' }).click();
  await expect(zone(page)).toBeVisible();
}

// Whatever a decision answers is what the list then holds.
async function keepDecisions(page: Page) {
  let held: unknown = null;
  await page.route(LIST + '**', async route => {
    if (route.request().method() === 'GET' && held) {
      await route.fulfill({ json: held });
      return;
    }
    const answer = await route.fetch();
    if (route.request().method() !== 'GET' && answer.ok()) {
      held = await answer.json();
    }
    await route.fulfill({ response: answer });
  });
}

test('AC-01, AC-02, AC-05: Inès adds the documentation pipeline of acme-payments, reads the journal, then revokes it', async ({ page }) => {
  await keepDecisions(page);
  await openSdkTab(page);
  await expect(trusted(page)).toHaveText([new RegExp(`^GitHub · ${SDK} · may read acme-payments · added by Thomas · SDK repository`)]);
  const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/api/portal/apis/acme-payments/trusted-pipelines'));
  await add(zone(page), DOCS);
  expect((await sent).postDataJSON()).toEqual({ repository: DOCS });
  await expect(trusted(page).first()).toHaveText(new RegExp(`^GitHub · ${DOCS} · may read acme-payments · added by Inès`));
  await expect(journal(page)).toHaveText([`${DOCS} authorised for acme-payments Inès, 2026-12-26`]);
  await expect(zone(page).getByRole('status')).toHaveText(`${DOCS} may read the contract of acme-payments.`);

  await zone(page).getByRole('button', { name: `Revoke ${DOCS} for acme-payments` }).click();
  const asked = page.getByRole('dialog', { name: `Revoke ${DOCS}` });
  await expect(asked.getByRole('button', { name: 'Cancel' })).toBeFocused();
  await asked.getByRole('button', { name: `Revoke ${DOCS}` }).click();
  await expect(trusted(page)).toHaveCount(1);
  await expect(journal(page).first()).toHaveText(`${DOCS} revoked for acme-payments Inès, 2027-01-15`);
  await expect(zone(page).getByRole('heading', { name: 'Trusted pipelines', exact: true })).toBeFocused();
});

test('AC-04: the repository of another team is refused beside its field, and nothing is added', async ({ page }) => {
  await openSdkTab(page);
  await add(zone(page), 'checkout-team/order-web');
  await expect(zone(page).getByRole('alert')).toHaveText(/^checkout-team\/order-web is not a repository of the space that owns the API/);
  await expect(zone(page).getByRole('textbox', { name: 'GitHub repository of the pipeline' })).toBeFocused();
  await expect(trusted(page)).toHaveCount(1);
});

test('AC-03: Karim, who only reads acme-payments, sees the list and no way to change it', async ({ page }) => {
  await page.route(LIST, async route => {
    const answer = await route.fetch();
    await route.fulfill({ response: answer, json: { ...await answer.json(), manageable: false } });
  });
  await openSdkTab(page);
  await expect(trusted(page)).toHaveCount(1);
  await expect(zone(page).getByRole('button')).toHaveCount(0);
  await expect(zone(page).getByRole('form')).toHaveCount(0);
});

test('AC-01: Thomas reads the pipelines of every API in the Administration, a suspended one told as such', async ({ page }) => {
  await page.goto('/#admin');
  await expect(trusted(page)).toHaveText([/^GitHub · checkout-team\/order-web · may read acme-orders · added by Olga.*Suspended: it reads nothing/, new RegExp(SDK)]);
  await expect(zone(page).getByRole('combobox', { name: 'API' })).toBeVisible();
});
