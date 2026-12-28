import { readFile } from 'node:fs/promises';
import type { Page, Route } from '@playwright/test';
import { expect, test } from './a11ylint';

// A partner company exported to a file, imported again, its openings confirmed one by one by the owner teams (FR-601, FR-603, #884),
// against the mock of e2e/foundry-api.yaml: Nadia exports Lumen Bank in the Administration, withdraws it, imports the file and reads
// what it became of each API; Inès confirms or dismisses in the « Partners » tab of acme-payments. The scenarios are
// tests/Foundry.UnitTest/DeclaredPartners/partner-company-export.feature, the routes and the two storages
// tests/Foundry.IntegrationTest/Api/PartnerCompanyExportTest.cs. The mock is stateless: what Foundry holds is kept by the test, in
// the browser. The mock serves English labels only.

const LUMEN = {
  company: 'lumen-bank', name: 'Lumen Bank', address: 'lumen-bank', issuer: 'https://login.lumenbank.example', administrator: 'marc.roy@lumenbank.example',
  declaredBy: 'Nadia', declaredAt: '2027-01-06T10:00:00Z', changedBy: null, changedAt: null, revision: 'd1', openApis: 2
};
const NORDA = {
  company: 'norda-bank', name: 'Norda Bank', address: 'norda-bank', issuer: 'https://id.nordabank.example', administrator: null,
  declaredBy: null, declaredAt: null, changedBy: null, changedAt: null, revision: null, openApis: 0
};
const line = (at: string, kind: string) => ({ by: 'Nadia', at, company: 'Lumen Bank', kind, changes: [] });
const FILE = JSON.stringify({
  schemaVersion: 1,
  company: { id: 'lumen-bank', name: 'Lumen Bank', address: 'lumen-bank', issuer: 'https://login.lumenbank.example', administrator: 'marc.roy@lumenbank.example' },
  openings: ['acme-orders', 'acme-payments'], unnamedOpenings: 1
});

const companies = (page: Page) => page.getByRole('region', { name: 'Partner companies' });
const row = (page: Page, name: RegExp) => companies(page).getByRole('row', { name });
const importing = (page: Page) => companies(page).getByRole('form', { name: 'Import an exported company' });
const partners = (page: Page) => page.getByRole('region', { name: 'Partner openings' });

type Held = { companies: object[]; decisions: object[] };

// What Foundry holds: Lumen Bank, declared, then withdrawn, then imported.
async function foundryHolding(page: Page, start: Held, refused?: (route: Route) => Promise<void>) {
  let held = start;
  await page.route('**/api/admin/partner-companies/lumen-bank/export', route => route.fulfill({
    contentType: 'application/json', headers: { 'content-disposition': 'attachment; filename="partner-lumen-bank.json"', 'cache-control': 'no-store' }, body: FILE
  }));
  await page.route('**/api/admin/partner-companies/import', route => {
    if (refused) {
      return refused(route);
    }
    held = { companies: [{ ...LUMEN, declaredAt: '2027-03-01T10:00:00Z', revision: 'd3', openApis: 0 }, NORDA], decisions: [line('2027-03-01T10:00:00Z', 'declaration'), ...held.decisions] };
    return route.fulfill({ json: { imported: { name: 'Lumen Bank', awaiting: ['acme-payments'], decided: [], withoutOwner: [], notFound: ['acme-orders'], unnamed: 1 } } });
  });
  await page.route(/\/api\/admin\/partner-companies(\/lumen-bank\?.*)?$/, route => {
    if (route.request().method() === 'DELETE') {
      held = { companies: [NORDA], decisions: [line('2027-02-10T10:00:00Z', 'withdrawal'), ...held.decisions] };
    }
    return route.fulfill({ json: held });
  });
}

const DECLARED: Held = { companies: [LUMEN, NORDA], decisions: [line('2027-01-06T10:00:00Z', 'declaration')] };
const WITHDRAWN: Held = { companies: [NORDA], decisions: [line('2027-02-10T10:00:00Z', 'withdrawal'), ...DECLARED.decisions] };
const file = { name: 'partner-lumen-bank.json', mimeType: 'application/json', buffer: Buffer.from(FILE) };

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

test.describe('a partner company exported and imported again', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1100 });
  });

  for (const { theme, name } of THEMES) {
    test(`S1_S3_S12_S14_Nadia exporte Lumen Bank, la retire, l'importe et lit ce que devient chaque API (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await foundryHolding(page, DECLARED);
      await page.goto('/#admin');
      const saved = page.waitForEvent('download');
      await row(page, /Lumen Bank/).getByRole('button', { name: 'Export' }).click();
      const download = await saved;
      expect(download.suggestedFilename()).toBe('partner-lumen-bank.json');
      expect(await readFile(await download.path(), 'utf8')).toBe(FILE);
      await expect(companies(page).getByRole('status')).toHaveText(/^Lumen Bank is exported to partner-lumen-bank\.json\. This file holds the e-mail.* It counts 1 other API without naming it/);
      await expect(row(page, /Lumen Bank/).getByRole('button', { name: 'Export' })).toBeFocused();
      await companies(page).screenshot({ path: `e2e-captures/partner-export-${name}.png` });

      await row(page, /Lumen Bank/).getByRole('button', { name: 'Withdraw' }).click();
      const confirmation = page.getByRole('dialog', { name: 'Withdraw Lumen Bank' });
      await expect(confirmation).toContainText('export it first if it may come back');
      await confirmation.getByRole('button', { name: 'Withdraw Lumen Bank' }).click();
      await expect(row(page, /Lumen Bank/)).toHaveCount(0);

      await expect(importing(page).getByRole('button', { name: 'Import' })).toBeDisabled();
      await importing(page).getByLabel('File of the company').setInputFiles(file);
      const sent = page.waitForRequest(request => request.method() === 'POST' && request.url().endsWith('/import'));
      await importing(page).getByRole('button', { name: 'Import' }).focus();
      await page.keyboard.press('Enter');
      expect((await sent).postData()).toBe(FILE);

      const result = companies(page).getByRole('region', { name: 'Lumen Bank is imported' });
      await expect(result.getByRole('heading')).toBeFocused();
      await expect(result.getByRole('listitem')).toHaveText([
        'acme-payments: to be confirmed by its team',
        'acme-orders: not found in the catalogue, not taken',
        '1 API, which the file counts without naming it, is not taken: private or absent from the catalogue at the export, its team opens it again itself'
      ]);
      await expect(row(page, /Lumen Bank/)).toContainText('declared by Nadia on 2027-03-01');
      await expect(importing(page)).toContainText('No file chosen');
      await companies(page).screenshot({ path: `e2e-captures/partner-import-${name}.png` });
    });

    test(`S5_S6_Inès confirme ou écarte dans l'onglet « Partenaires » de son API (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await tabAwaiting(page);
      const lumen = partners(page).getByRole('row', { name: /Lumen Bank/ });
      await expect(lumen.getByRole('cell', { name: 'to confirm' })).toBeVisible();
      await expect(partners(page).getByText(/^To confirm: the company came back by an import/)).toBeVisible();
      await expect(lumen.getByRole('button')).toHaveText(['Confirm', 'Dismiss']);
      await partners(page).screenshot({ path: `e2e-captures/partner-awaiting-${name}.png` });
      const sent = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/api/portal/apis/acme-payments/partners/lumen-bank/proposal'));
      await lumen.getByRole('button', { name: 'Confirm' }).focus();
      await page.keyboard.press('Enter');
      await sent;
      await expect(lumen.getByRole('cell', { name: 'open', exact: true })).toBeVisible();
      await expect(partners(page).getByRole('status').first()).toHaveText('Lumen Bank: opening confirmed');
      await expect(partners(page).getByRole('heading', { name: 'Partner openings' })).toBeFocused();
      await expect(partners(page).getByRole('list', { name: 'Decision journal' }).getByRole('listitem')).toHaveText(['Inès · 2027-03-02 · Lumen Bank · opening']);
    });
  }

  test('S6_écartée, l\'API reste fermée et le journal le dit', async ({ page }) => {
    await tabAwaiting(page);
    const lumen = partners(page).getByRole('row', { name: /Lumen Bank/ });
    await lumen.getByRole('button', { name: 'Dismiss' }).click();
    await expect(lumen.getByRole('cell', { name: 'not open' })).toBeVisible();
    await expect(partners(page).getByRole('status').first()).toHaveText('Lumen Bank: opening dismissed');
    await expect(partners(page).getByRole('list', { name: 'Decision journal' }).getByRole('listitem')).toHaveText(['Inès · 2027-03-02 · Lumen Bank · opening dismissed']);
  });

  test('S15_un fichier refusé se lit au pied du fichier, que Nadia peut changer', async ({ page }) => {
    await foundryHolding(page, WITHDRAWN, route => route.fulfill({
      status: 422, contentType: 'application/problem+json',
      json: { title: 'Unprocessable Content', status: 422, detail: 'version', reason: 'PartnerFileVersionUnknown', parameters: ['7'] }
    }));
    await page.goto('/#admin');
    const input = importing(page).getByLabel('File of the company');
    await input.setInputFiles(file);
    await importing(page).getByRole('button', { name: 'Import' }).click();
    await expect(importing(page).getByRole('alert')).toHaveText('This file is of version 7, which this instance does not read: it reads version 1');
    await expect(input).toHaveAccessibleDescription(/This file is of version 7/);
    await expect(input).toHaveAttribute('aria-invalid', 'true');
    await expect(input).toBeFocused();
    await expect(row(page, /Lumen Bank/)).toHaveCount(0);
    await importing(page).screenshot({ path: 'e2e-captures/partner-import-refused.png' });
    await input.setInputFiles({ ...file, name: 'other.json' });
    await expect(importing(page).getByRole('alert')).toHaveCount(0);
  });

  test('S18_Norda Bank, amorcée par les réglages, n\'offre pas « Exporter »', async ({ page }) => {
    await foundryHolding(page, DECLARED);
    await page.goto('/#admin');
    await expect(row(page, /Lumen Bank/).getByRole('button')).toHaveText(['Change', 'Export', 'Withdraw']);
    await expect(row(page, /Norda Bank/).getByRole('button')).toHaveCount(0);
  });
});

// The tab of acme-payments once Lumen Bank is imported: Foundry keeps the answer of Inès.
async function tabAwaiting(page: Page) {
  const tab = (open: boolean, awaiting: boolean, decisions: object[]) => ({
    api: 'acme-payments', changeable: true, missingRightIn: null, companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open, awaiting }],
    decisions, masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0
  });
  const decision = (kind: string) => ({ by: 'Inès', at: '2027-03-02T10:00:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind });
  await page.route('**/api/portal/apis/acme-payments/partners', route => route.fulfill({ json: tab(false, true, []) }));
  await page.route('**/api/portal/apis/acme-payments/partners/lumen-bank/proposal', route => {
    const confirmed = route.request().method() === 'PUT';
    return route.fulfill({ json: tab(confirmed, false, [decision(confirmed ? 'opening' : 'dismissal')]) });
  });
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name: 'acme-payments', exact: true }).click();
  await page.getByRole('tab', { name: 'Partners', exact: true }).click();
}
