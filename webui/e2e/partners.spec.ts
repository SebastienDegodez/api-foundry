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
//   #607, partner-changes.feature: the notice Léa Martin reads, the published guide it leads to, and nothing for Ana Silva
//   #595, partner-masks.feature: S1, S3, S5, S10 and S11, what Inès masks from the partners and what Léa no longer finds

const partners = (page: Page) => page.getByRole('region', { name: 'Partner openings' });

const OPENED = {
  api: 'acme-payments', changeable: true, missingRightIn: null,
  companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open: true }, { company: 'orion-credit', name: 'Orion Credit', open: false }],
  decisions: [{ by: 'Inès', at: '2026-12-10T10:00:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'opening' }],
  masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0
};
const PAYMENTS = { name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T10:01:00Z' };

async function openPartnersOfPayments(page: Page) {
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name: 'acme-payments', exact: true }).click();
  await page.getByRole('tab', { name: 'Partners', exact: true }).click();
  await expect(partners(page).getByRole('heading', { name: 'Partner openings' })).toBeVisible();
}

// Léa of Lumen Bank: Foundry answers her the view of her company, an API not open « Page not found ».
async function signInAsLea(page: Page, apis: typeof PAYMENTS[], notices: { api: string; operation: string; publishedOn: string }[] = []) {
  await page.route('**/api/partner/catalogue', route => route.fulfill({ json: { company: 'lumen-bank', name: 'Lumen Bank', apis, notices } }));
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
    test(`A2.2: Lucas, Contributor of payments-team, sees the openings and which right is missing (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.route('**/api/portal/apis/acme-payments/partners', route => route.fulfill({ json: { ...OPENED, changeable: false, missingRightIn: 'payments-team' } }));
      await openPartnersOfPayments(page);
      const close = partners(page).getByRole('button', { name: 'Close to Lumen Bank' });
      await expect(close).toBeDisabled();
      await expect(close).toHaveAccessibleDescription(/« Partners: Manage » is missing in payments-team/);
      await expect(partners(page).getByRole('form')).toHaveCount(0);
      await partners(page).screenshot({ path: `e2e-captures/partners-missing-right-${name}.png` });
    });
  }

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
      await expect(bar.getByRole('search')).toHaveCount(0);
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
      ], masks: [] } }));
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
      await expect(fields.getByRole('row', { name: /^amount/ }).getByRole('cell')).toHaveText(['integer in cents', /required · from 1 to 99,999,999/]);
      await expect(fields.getByRole('row', { name: /^currency/ }).getByRole('cell')).toHaveText(['string', /one of EUR, USD/]);
      await expect(page.getByRole('table', { name: 'Fields of the response 201' }).getByRole('rowheader')).toHaveText(['id', 'status']);
      // What the contract says of a field, under its line (explained-fields.feature).
      await expect(fields.getByText('The amount to refund, never more than the payment.')).toBeVisible();
      await expect(fields.getByRole('rowheader', { name: /^currency.*Deprecated/ })).toBeVisible();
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

  // #607, tests/Foundry.UnitTest/PartnerChanges/partner-changes.feature: the owner team published the migration guide of a
  // breaking change of acme-payments; Léa Martin of Lumen Bank is warned, Ana Silva of Norda Bank, to whom the API is not
  // open, reads nothing of it.
  for (const { theme, name } of THEMES) {
    test(`Léa Martin de Lumen Bank suit l'avis de changement cassant jusqu'au guide publié (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await signInAsLea(page, [PAYMENTS], [{ api: 'acme-payments', operation: 'refunds.create', publishedOn: '2026-12-15' }]);
      await page.goto('/');
      const notices = page.getByRole('list', { name: 'Change notices' });
      await expect(notices.getByRole('listitem')).toHaveText(['Breaking change on acme-payments · refunds.create · 2026-12-15']);
      await page.screenshot({ path: `e2e-captures/partners-notices-${name}.png`, fullPage: true });

      await notices.getByRole('link', { name: 'Breaking change on acme-payments · refunds.create · 2026-12-15' }).click();
      await expect(page.getByRole('heading', { level: 2, name: 'acme-payments · Changes' })).toBeVisible();
      const version = page.getByRole('region', { name: 'v2.3.0 → v3.0.0 (proposed)' });
      await expect(version.getByText('v2.3.0 served until 2027-03-31')).toBeVisible();
      await expect(version.getByRole('article')).toHaveCount(1);
      const change = version.getByRole('article', { name: 'reason becomes required in refunds.create' });
      await expect(change.getByRole('figure', { name: 'Before (v2.3.0)' })).not.toContainText('Reason');
      await expect(change.getByRole('figure', { name: 'After (v3.0.0)' })).toContainText('Reason = RefundReason.CustomerRequest');
      await expect(change.getByText('reviewed by the owner team on 2026-12-15')).toBeVisible();
      await expect(page.getByText(/payments-team|payments-contracts|checkout-service|internalRiskScore|calls/i)).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/partners-changes-${name}.png`, fullPage: true });

      await page.getByRole('link', { name: 'Back to acme-payments' }).click();
      await expect(page.getByRole('heading', { level: 2, name: 'acme-payments' })).toBeVisible();
      await page.getByRole('link', { name: 'Changes', exact: true }).click();
      await expect(page.getByRole('region', { name: 'v2.3.0 → v3.0.0 (proposed)' })).toBeVisible();
    });

    test(`Ana Silva de Norda Bank ne lit aucun avis, et « Page not found » à l'adresse des changements d'acme-payments (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await page.route('**/api/partner/catalogue', route => route.fulfill({ json: { company: 'norda-bank', name: 'Norda Bank', apis: [], notices: [] } }));
      await page.route('**/api/partner/apis/acme-payments/changes', route => route.fulfill({
        status: 404, contentType: 'application/problem+json',
        json: { title: 'Not Found', status: 404, detail: 'Page not found', reason: 'PageNotFound', parameters: [] }
      }));
      await page.goto('/');
      await expect(page.getByText('No API is open to Norda Bank yet.')).toBeVisible();
      await expect(page.getByRole('list', { name: 'Change notices' })).toHaveCount(0);
      await expect(page.getByText(/acme-payments/)).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/partners-notices-none-${name}.png`, fullPage: true });
      await page.goto('/#partner-changes/acme-payments');
      await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible();
      await expect(page.getByText(/acme-payments/)).toHaveCount(0);
      await page.getByRole('link', { name: 'Back to the partner portal' }).click();
      await expect(page.getByText('No API is open to Norda Bank yet.')).toBeVisible();
    });
  }

  // EP-006-S04, tests/Foundry.UnitTest/PartnerMocks/partner-mocks.feature: from the opening to the import, then the closing,
  // Inès reads where the mock of Lumen Bank stands, each answer being Foundry's.
  const mocks = (page: Page) => partners(page).getByRole('region', { name: 'Mocks of the partners' });
  const lumenMock = { company: 'lumen-bank', companyName: 'Lumen Bank', mock: 'acme-payments--lumen-bank' };
  const standing = (page: Page, ...lines: object[]) => page.route('**/api/portal/apis/acme-payments/partner-mocks', route => route.fulfill({
    json: { api: 'acme-payments', microcksRead: true, mocks: lines }
  }));

  for (const { theme, name } of THEMES) {
    test(`S1_S5_Inès suit le mock de Lumen Bank, de l'ouverture à la fermeture (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openPartnersOfPayments(page);
      await expect(mocks(page).getByText('The API is open to no partner company: there is no mock.')).toBeVisible();

      await standing(page, { ...lumenMock, standing: 'preparing', at: '2026-12-09T14:00:00Z', served: null });
      await partners(page).getByRole('button', { name: 'Open to Lumen Bank' }).click();
      await expect(mocks(page).getByRole('listitem')).toHaveText([/^mock Lumen Bank in preparation · requested on 2026-12-09 \d\d:00$/]);

      await standing(page, { ...lumenMock, standing: 'imported', at: '2026-12-09T14:06:00Z', served: { version: '2.3.0', operations: 14, examples: 12 } });
      await page.goto('about:blank');
      await openPartnersOfPayments(page);
      await expect(mocks(page).getByRole('listitem')).toHaveText(['mock Lumen Bank imported · v2.3.0 · 2026-12-09 · 14 operations · 12 verified examples']);
      await page.screenshot({ path: `e2e-captures/partners-mocks-${name}.png`, fullPage: true });

      await standing(page, { ...lumenMock, standing: 'withdrawing', at: '2026-12-16T11:00:00Z', served: null });
      await page.goto('about:blank');
      await openPartnersOfPayments(page);
      await expect(mocks(page).getByRole('listitem')).toHaveText([/^mock Lumen Bank being removed · requested on 2026-12-16 \d\d:00$/]);
    });
  }

  // #595, tests/Foundry.UnitTest/PartnerMasks/partner-masks.feature: Inès masks a part of acme-payments from every partner,
  // the journal keeps the decision; Léa finds and reads nothing of it, as of what exists nowhere.
  const masks = (page: Page) => partners(page).getByRole('region', { name: 'Masked from the partners' });

  for (const { theme, name } of THEMES) {
    test(`S1_Inès masque methods.delete au clavier, la décision tracée (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await openPartnersOfPayments(page);
      await expect(masks(page).getByText('Nothing is masked: a partner sees the whole open part of the API.')).toBeVisible();
      const operation = masks(page).getByRole('combobox', { name: 'Operation' });
      const part = masks(page).getByRole('combobox', { name: 'Part to mask' });
      // A field a request requires is named, and cannot be chosen.
      await operation.selectOption({ label: 'refunds.create · POST /refunds' });
      await expect(part.getByRole('option', { name: 'amount, required: cannot be masked' })).toBeDisabled();
      await part.selectOption({ label: 'internalNote' });
      await page.screenshot({ path: `e2e-captures/partners-masks-choice-${name}.png`, fullPage: true });

      await operation.focus();
      await page.keyboard.type('methods.delete');
      await expect(operation).toHaveValue('DELETE /methods/{id}');
      await expect(part).toHaveValue('operation');
      const masking = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/api/portal/apis/acme-payments/partner-masks'));
      await page.keyboard.press('Tab');
      await page.keyboard.press('Tab');
      await page.keyboard.press('Enter');
      expect((await masking).postDataJSON()).toEqual({ operation: 'DELETE /methods/{id}', masked: true });
      // What was done is said, and the focus stays where the next mask is put.
      await expect(masks(page).getByRole('status')).toHaveText('Masked from the partners: methods.delete');
      await expect(masks(page).getByRole('button', { name: 'Mask from the partners' })).toBeFocused();
      await expect(masks(page).getByText('Texts of the contract at least one partner company does not read, because they name what is masked or inside the company: 1')).toBeVisible();
      await expect(masks(page).getByText(/^Published breaking changes at least one company the API is open to does not read in full, .+: 1$/)).toBeVisible();
      await expect(masks(page).getByRole('listitem')).toHaveText(['methods.deleteLift the mask of methods.delete']);
      await expect(operation.getByRole('option', { name: /methods\.delete/ })).toHaveCount(0);
      await expect(partners(page).getByRole('list', { name: 'Decision journal' }).getByRole('listitem'))
        .toHaveText(['Inès · masks methods.delete · 2026-12-14 10:05', 'Inès · 2026-12-10 · Lumen Bank · opening']);
      // The parts of the operation now chosen are read, and nothing was refused.
      await expect(part.getByRole('option', { name: 'id (path), required: cannot be masked' })).toBeAttached();
      await expect(page.getByText('Bad Request')).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/partners-masks-${name}.png`, fullPage: true });
    });

    test(`S3_S5_Léa ne trouve rien de ce qui est masqué, et « Page not found » à son adresse (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      await signInAsLea(page, [PAYMENTS]);
      await page.route('**/api/partner/search?q=*', route => route.fulfill({ json: route.request().url().endsWith('q=refunds')
        ? { results: [{ kind: 'operation', ...PAYMENTS, operation: 'refunds.create', field: null }], total: 1 } : { results: [], total: 0 } }));
      await page.route('**/api/partner/apis/acme-payments/operations/methods.delete', route => route.fulfill({
        status: 404, contentType: 'application/problem+json',
        json: { title: 'Not Found', status: 404, detail: 'Page not found', reason: 'PageNotFound', parameters: [] }
      }));
      await page.goto('/');
      const field = page.getByRole('searchbox', { name: 'Search an API, an operation or a field' });
      await field.fill('refunds');
      await expect(page.getByRole('list', { name: 'Search results' }).getByRole('listitem')).toHaveText(['refunds.createOperationacme-payments']);
      await expect(page.getByRole('search').getByRole('status')).toHaveText('Results: 1');
      await page.screenshot({ path: `e2e-captures/partners-search-${name}.png`, fullPage: true });
      await field.fill('methods.delete');
      await expect(page.getByRole('search').getByRole('status')).toHaveText('No result for "methods.delete"');
      await expect(page.getByRole('list', { name: 'Search results' })).toHaveCount(0);
      await page.screenshot({ path: `e2e-captures/partners-search-none-${name}.png`, fullPage: true });
      await page.goto('/#partners/acme-payments/methods.delete');
      await expect(page.getByRole('heading', { name: 'Page not found' })).toBeVisible();
      await expect(page.getByText('methods.delete')).toHaveCount(0);
    });

    test(`S10_S11_Inès lit le masque d'un champ désormais requis et celui d'une opération disparue, et lève un masque (${name})`, async ({ page }) => {
      await page.addInitScript(chosen => window.localStorage.setItem('foundry.theme', chosen), theme);
      const note = { operation: 'POST /refunds', name: 'refunds.create', field: { place: 'body', status: null, path: 'internalNote' }, example: null };
      const gone = { operation: 'DELETE /methods/{id}', name: 'methods.delete', field: null, example: null };
      const score = { operation: 'GET /payments/{id}', name: 'payments.get', field: { place: 'response', status: '200', path: 'internalRiskScore' }, example: null };
      const traced = [note, gone, score].map(mask => ({ api: 'acme-payments', by: 'Inès', at: '2026-12-14T10:05:00Z', kind: 'masking', mask }));
      const tab = { ...OPENED, masks: [{ mask: note, standing: 'required' }, { mask: gone, standing: 'absent' }, { mask: score, standing: 'hiding' }], maskDecisions: traced };
      await page.route('**/api/portal/apis/acme-payments/partners', route => route.fulfill({ json: tab }));
      await page.route('**/api/portal/apis/acme-payments/partner-masks', route => route.fulfill({ json: {
        ...tab, masks: [tab.masks[0], tab.masks[2]], maskDecisions: [{ api: 'acme-payments', by: 'Inès', at: '2026-12-15T09:00:00Z', kind: 'lifting', mask: gone }, ...traced]
      } }));
      await openPartnersOfPayments(page);
      await expect(masks(page).getByRole('listitem').nth(0)).toContainText('now required in the request');
      await expect(masks(page).getByRole('listitem').nth(1)).toContainText('absent from the contract in force');
      await expect(masks(page).getByText('internalRiskScore of payments.get (response 200)', { exact: true })).toBeVisible();
      await expect(masks(page).getByText(/^No operation to mask/)).toBeVisible();
      await page.screenshot({ path: `e2e-captures/partners-masks-standings-${name}.png`, fullPage: true });
      const lifting = page.waitForRequest(request => request.method() === 'PUT' && request.url().endsWith('/partner-masks'));
      await masks(page).getByRole('button', { name: 'Lift the mask of methods.delete' }).click();
      expect((await lifting).postDataJSON()).toEqual({ operation: 'DELETE /methods/{id}', masked: false });
      await expect(masks(page).getByRole('listitem')).toHaveCount(2);
      // The button pressed is gone: the focus goes to the heading, and what was done is said.
      await expect(masks(page).getByRole('heading', { name: 'Masked from the partners' })).toBeFocused();
      await expect(masks(page).getByRole('status')).toHaveText('Mask lifted: methods.delete');
      await expect(partners(page).getByRole('list', { name: 'Decision journal' }).getByRole('listitem').first())
        .toHaveText('Inès · lifts the mask of methods.delete · 2026-12-15 09:00');
    });
  }
});
