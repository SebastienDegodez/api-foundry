import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The openings of an API to named partner companies (FR-601, #593, principle 7), against the mock of e2e/foundry-api.yaml:
// Inès of payments-team, the owner team of acme-payments, opens it to Lumen Bank under the « Partners » tab of its page,
// then closes it again; Léa of Lumen Bank, signed in through her company's issuer, sees it in the « Partner portal » in
// between, and no longer after. The scenarios are tests/Foundry.UnitTest/PartnerOpenings/partner-openings.feature, the
// issuer and the refusals tests/Foundry.IntegrationTest; Foundry decides who may open an API and what a partner sees, so
// this journey checks that the pages show what Foundry answers and send the move chosen. The mock is stateless and
// refuses the partner portal (403 NotAPartner) to the person signed in: what Léa reads, and the tab once opened, are
// Foundry's answers rewritten in the browser. The mock serves English labels only.
//
//   @AC-02 Scenario: S2_Inès ouvre acme-payments à Lumen Bank et Léa la voit dans le portail partenaires
//   @AC-04 Scenario: S4_Léa arrive au portail partenaires par l'adresse du catalogue interne
//   @AC-03 Scenario: S3_Une API non ouverte répond « Page introuvable » comme une API inexistante
//   @AC-05 Scenario: S5_Inès referme acme-payments à Lumen Bank et Léa ne la voit plus
//   @AC-02 @AC-05 the opening and the closing in the decision log of the team, on the Overview

const partners = (page: Page) => page.getByRole('region', { name: 'Partner openings' });

const OPENED = {
  api: 'acme-payments', changeable: true,
  companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open: true }, { company: 'orion-credit', name: 'Orion Credit', open: false }],
  decisions: [{ by: 'Inès', at: '2026-12-10T10:00:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'opening' }]
};
const PAYMENTS = { name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T10:01:00Z' };

async function openPartnersOfPayments(page: Page) {
  await page.goto('/#catalogue');
  await page.getByTitle('Operations of acme-payments', { exact: true }).click();
  await page.getByRole('tab', { name: 'Partners', exact: true }).click();
  await expect(partners(page).getByRole('heading', { name: 'Partner openings' })).toBeVisible();
}

// Léa of Lumen Bank: Foundry answers her the view of her company, an API not open « Page not found ».
async function signInAsLea(page: Page, apis: typeof PAYMENTS[]) {
  await page.route('**/api/partner/catalogue', route => route.fulfill({ json: { company: 'lumen-bank', name: 'Lumen Bank', apis } }));
  await page.route('**/api/partner/apis/acme-orders', route => route.fulfill({
    status: 404, contentType: 'application/problem+json',
    json: { title: 'Not Found', status: 404, detail: 'Page not found', reason: 'PageNotFound', parameters: [] }
  }));
}

const THEMES = [
  { theme: 'paper', name: 'light' },
  { theme: 'deep-ink', name: 'dark' }
];

test.describe('the openings of an API to partner companies', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  for (const { theme, name } of THEMES) {
    test(`S2_Inès ouvre acme-payments à Lumen Bank, la décision tracée (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openPartnersOfPayments(page);
      const lumen = partners(page).getByRole('row', { name: /Lumen Bank/ });
      await expect(lumen.getByRole('cell', { name: 'not open' })).toBeVisible();
      await expect(partners(page).getByText('No decision yet: the API is internal.')).toBeVisible();

      const opening = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/api/portal/apis/acme-payments/partners/lumen-bank'));
      await lumen.getByRole('button', { name: 'Open to Lumen Bank' }).click();
      await opening;
      await expect(lumen.getByRole('cell', { name: 'open', exact: true })).toBeVisible();
      await expect(lumen.getByRole('button', { name: 'Close to Lumen Bank' })).toBeVisible();
      await expect(partners(page).getByRole('list', { name: 'Decision journal' }).getByRole('listitem'))
        .toHaveText(['Inès · 2026-12-10 · Lumen Bank · opening']);
      await expect(partners(page).getByText('The partner portal shows the change within 5 minutes.')).toBeVisible();
      await page.screenshot({ path: `e2e-captures/partners-tab-${name}.png`, fullPage: true });
    });

    test(`S2_Léa voit acme-payments dans le portail partenaires de Lumen Bank, et rien d'autre (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await signInAsLea(page, [PAYMENTS]);
      await page.goto('/');
      const bar = page.getByRole('banner');
      await expect(bar.getByText('Partner portal', { exact: true })).toBeVisible();
      await expect(bar.getByText('Partner · Lumen Bank')).toBeVisible();
      // The shell keeps its « Preferences » (language and colours); no navigation of the portal nor of the workspace.
      await expect(page.getByRole('navigation', { name: 'Portal' })).toHaveCount(0);
      await expect(page.getByRole('navigation', { name: 'Screens' })).toHaveCount(0);
      await expect(page.getByRole('navigation')).toHaveCount(1);
      await expect(page.getByRole('search')).toHaveCount(0);
      const apis = page.getByRole('list', { name: 'APIs open to Lumen Bank' });
      await expect(apis.getByRole('listitem')).toHaveCount(1);
      await expect(apis.getByRole('listitem')).toContainText(['acme-paymentsversion 2.3.0verified on 2026-12-10']);
      await page.screenshot({ path: `e2e-captures/partners-portal-${name}.png`, fullPage: true });

      await apis.getByRole('link', { name: 'acme-payments' }).click();
      await expect(page.getByRole('heading', { name: 'acme-payments' })).toBeVisible();
      await page.screenshot({ path: `e2e-captures/partners-api-${name}.png`, fullPage: true });
    });

    test(`S2_S5_Inès voit l'ouverture puis la fermeture dans le journal de décisions de payments-team (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      // Foundry's answer once Inès opened acme-payments to Lumen Bank on 2026-12-10, then closed it on 2026-12-12.
      await page.route('**/api/partner-decisions', route => route.fulfill({ json: { decisions: [
        { api: 'acme-payments', by: 'Inès', at: '2026-12-12T10:00:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'closing' },
        { api: 'acme-payments', by: 'Inès', at: '2026-12-10T10:00:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'opening' }
      ] } }));
      await page.goto('/');
      const log = page.getByRole('region', { name: 'Decision log', exact: true });
      const lines = log.getByRole('listitem');
      await expect(lines).toHaveCount(4);
      await expect(lines.nth(0)).toHaveText('Inès closed acme-payments to Lumen Bank · 2026-12-12');
      await expect(lines.nth(1)).toHaveText('Inès opened acme-payments to Lumen Bank · 2026-12-10');
      await expect(lines.nth(2)).toContainText('auto-merged the pull request of 201 created');
      await log.screenshot({ path: `e2e-captures/partners-team-journal-${name}.png` });
      await page.screenshot({ path: `e2e-captures/partners-team-journal-page-${name}.png`, fullPage: true });
    });

    test(`S4_Léa, dont le compte porte aussi payments-team, arrive au portail partenaires par l'adresse du catalogue interne (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await signInAsLea(page, [PAYMENTS]);
      await page.goto('/#catalogue');
      await expect(page.getByRole('list', { name: 'APIs open to Lumen Bank' })).toBeVisible();
      await expect(page.getByRole('heading', { name: 'API catalogue' })).toHaveCount(0);
      await expect(page.getByText('My APIs', { exact: false })).toHaveCount(0);
      await page.goto('/#partners/acme-payments');
      await expect(page.getByRole('heading', { name: 'acme-payments' })).toBeVisible();
      await expect(page.getByText('version 2.3.0')).toBeVisible();
    });
  }

  // #594, tests/Foundry.UnitTest/PartnerContent/partner-content.feature: from the catalogue of her company, Léa reads the
  // open part of acme-payments, the operation refunds.create with its fields and its verified examples, each reviewed by
  // the owner team, never who.
  for (const { theme, name } of THEMES) {
    test(`S1_Léa lit refunds.create avec ses champs et ses exemples vérifiés, rien d'une équipe (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await signInAsLea(page, [PAYMENTS]);
      await page.goto('/');
      await page.getByRole('list', { name: 'APIs open to Lumen Bank' }).getByRole('link', { name: 'acme-payments' }).click();
      await expect(page.getByText('Payments and refunds of the cards of Acme.')).toBeVisible();
      const operations = page.getByRole('list', { name: 'Operations' });
      await expect(operations.getByRole('listitem')).toHaveCount(1);
      await page.screenshot({ path: `e2e-captures/partners-api-operations-${name}.png`, fullPage: true });

      await operations.getByRole('link', { name: 'refunds.create' }).click();
      await expect(page.getByRole('heading', { level: 2, name: 'refunds.create' })).toBeVisible();
      await expect(page.getByText('POST /refunds')).toBeVisible();
      const fields = page.getByRole('table', { name: 'Fields of the request' });
      await expect(fields.getByRole('row', { name: /amount/ }).getByRole('cell')).toHaveText(['integer in cents', /required · from 1 to 99,999,999/]);
      await expect(fields.getByRole('row', { name: /currency/ }).getByRole('cell')).toHaveText(['string', /one of EUR, USD/]);
      const examples = page.getByRole('list', { name: 'Verified examples' }).getByRole('listitem');
      await expect(examples).toHaveCount(2);
      await expect(examples.first()).toContainText('remboursement-partiel-25-eur');
      await expect(examples.first()).toContainText('technique: boundary values');
      await expect(examples.first()).toContainText('reviewed by the owner team on 2026-12-09');
      await expect(examples.nth(1)).toContainText('error 422');
      await expect(page.getByText(/payments-team|payments-contracts|Inès/)).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/partners-operation-${name}.png`, fullPage: true });

      // The Markdown for an agent, read with the session of the page (a plain link would carry neither the bearer nor X-CSRF).
      await page.route('**/api/partner/apis/acme-payments/operations/refunds.create.md', route => route.fulfill({
        contentType: 'text/markdown; charset=utf-8', body: '# refunds.create\n\n- remboursement-partiel-25-eur: technique: boundary values, reviewed by the owner team on 2026-12-09\n'
      }));
      await page.getByRole('button', { name: 'Markdown for an agent' }).click();
      const markdown = page.getByRole('region', { name: 'Markdown for an agent' });
      await expect(markdown).toContainText('reviewed by the owner team on 2026-12-09');
      await expect(markdown.getByRole('link', { name: 'Download refunds.create.md' })).toHaveAttribute('download', 'refunds.create.md');
      await page.screenshot({ path: `e2e-captures/partners-operation-markdown-${name}.png`, fullPage: true });

      await page.getByRole('link', { name: 'Back to acme-payments' }).click();
      await expect(page.getByRole('heading', { level: 2, name: 'acme-payments' })).toBeVisible();
    });
  }

  test('S9_Une opération inconnue ou d\'une API non ouverte répond « Page not found », sans son nom', async ({ page }) => {
    await signInAsLea(page, [PAYMENTS]);
    await page.route('**/api/partner/apis/acme-ledger/operations/entries.list', route => route.fulfill({
      status: 404, contentType: 'application/problem+json',
      json: { title: 'Not Found', status: 404, detail: 'Page not found', reason: 'PageNotFound', parameters: [] }
    }));
    await page.goto('/#partners/acme-ledger/entries.list');
    await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible();
    await expect(page.getByText(/acme-ledger|entries\.list/)).toHaveCount(0);
    await page.screenshot({ path: 'e2e-captures/partners-operation-not-found.png', fullPage: true });
    await page.getByRole('link', { name: 'Back to the partner portal' }).click();
    await expect(page.getByRole('list', { name: 'APIs open to Lumen Bank' })).toBeVisible();
  });

  test('S3_Une API non ouverte à Lumen Bank répond « Page not found »', async ({ page }) => {
    await signInAsLea(page, [PAYMENTS]);
    await page.goto('/#partners/acme-orders');
    await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible();
    await expect(page.getByText('acme-orders')).toHaveCount(0);
    await page.getByRole('link', { name: 'Back to the partner portal' }).click();
    await expect(page.getByRole('list', { name: 'APIs open to Lumen Bank' })).toBeVisible();
  });

  test('S5_Inès referme acme-payments à Lumen Bank, et Léa ne la voit plus', async ({ page }) => {
    await page.route('**/api/portal/apis/acme-payments/partners', route => route.fulfill({ json: OPENED }));
    await openPartnersOfPayments(page);
    const lumen = partners(page).getByRole('row', { name: /Lumen Bank/ });
    const closing = page.waitForRequest(request => request.method() === 'DELETE' && request.url().endsWith('/api/portal/apis/acme-payments/partners/lumen-bank'));
    await lumen.getByRole('button', { name: 'Close to Lumen Bank' }).click();
    await closing;
    await expect(lumen.getByRole('cell', { name: 'not open' })).toBeVisible();
    await expect(partners(page).getByRole('list', { name: 'Decision journal' }).getByRole('listitem'))
      .toHaveText(['Inès · 2026-12-10 · Lumen Bank · closing', 'Inès · 2026-12-10 · Lumen Bank · opening']);

    await page.unrouteAll({ behavior: 'ignoreErrors' });
    await signInAsLea(page, []);
    await page.goto('/');
    await expect(page.getByText('No API is open to Lumen Bank yet.')).toBeVisible();
    await expect(page.getByRole('link', { name: 'acme-payments' })).toHaveCount(0);
  });
});
