import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The page of an API by tabs (EP-001-S24, FR-102, FR-104), AC-01 to AC-04 in a real browser, against the Microcks mock of
// e2e/foundry-api.yaml. The scenarios are tests/Foundry.UnitTest/Catalogue/api-page-tabs.feature; this journey checks that
// the answer of the mock reaches the header, the tabs « Exemples » and « Qualité », and the menu of an Events API, in both
// themes of the standalone page. The mock serves English labels only.
//
//   @AC-01 @walking-skeleton
//   Scenario: S1_Karim ouvre la page d'acme-payments, son en-tête et ses onglets
//   @AC-02
//   Scenario: S2_Karim lit les exemples de chaque opération dans l'onglet « Exemples »
//   @AC-03
//   Scenario: S3_Karim lit le résumé daté de l'audit et les écarts par opération dans l'onglet « Qualité »
//   @AC-04
//   Scenario: S4_Karim voit les opérations Événements d'orders-events par leur sens

const catalogue = (page: Page) => page.locator('#catalogue');
const card = (page: Page, name: string) =>
  catalogue(page).locator('.api-card', { has: page.locator('h3', { hasText: new RegExp(`^${name}$`) }) });
const apiPage = (page: Page) => page.getByRole('region', { name: 'acme-payments' });

const open = async (page: Page, name: string) => {
  await page.goto('/#catalogue');
  await card(page, name).getByRole('heading').getByRole('button').click();
};

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the page of an API by tabs', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim ouvre la page d\'acme-payments, son en-tête et ses onglets (AC-01)', async ({ page }) => {
    await open(page, 'acme-payments');

    await expect(page.getByRole('heading', { level: 2, name: 'acme-payments' })).toBeVisible();
    for (const chip of ['REST', 'payments-team', 'v2.3.0']) {
      await expect(apiPage(page).getByText(chip, { exact: true }).first()).toBeVisible();
    }
    const tabs = page.getByRole('tablist', { name: 'Tabs of acme-payments' });
    await expect(tabs.getByRole('tab')).toHaveText(['Operations', 'Guides', 'Agent', 'Examples', 'SDK', 'Changes', 'Quality', 'Partners']);
    await expect(tabs.getByRole('tab', { name: 'Operations' })).toHaveAttribute('aria-selected', 'true');
    await expect(page.getByRole('tabpanel', { name: 'Operations' }).getByRole('navigation', { name: /acme-payments/ })).toBeVisible();
    await capture(page, 'api-page-operations');
  });

  test('S2_Karim lit les exemples de chaque opération dans l\'onglet « Exemples » (AC-02)', async ({ page }) => {
    await open(page, 'acme-payments');
    await page.getByRole('tab', { name: 'Examples' }).click();

    const panel = page.getByRole('tabpanel', { name: 'Examples' });
    await expect(panel.getByRole('heading', { level: 3 })).toHaveText([/POST \/payments\/\{paymentId\}\/capture/, /POST \/refunds/]);
    const refunds = panel.getByRole('region', { name: /\/refunds/ });
    await expect(refunds.getByRole('listitem')).toHaveCount(2);
    await expect(refunds.getByRole('listitem').first()).toContainText('refund-25-eur');
    await expect(refunds.getByRole('listitem').nth(1)).toContainText('refund-too-high');
    await capture(page, 'api-page-examples');
  });

  test('S3_Karim lit le résumé daté de l\'audit et les écarts par opération dans l\'onglet « Qualité » (AC-03)', async ({ page }) => {
    await open(page, 'acme-payments');
    const tab = page.getByRole('tab', { name: 'Examples' });
    await tab.focus();
    await page.keyboard.press('ArrowRight');
    await expect(page.getByRole('tab', { name: 'SDK' })).toBeFocused();
    await page.keyboard.press('End');
    await expect(page.getByRole('tab', { name: 'Partners' })).toHaveAttribute('aria-selected', 'true');
    await page.keyboard.press('ArrowLeft');
    await expect(page.getByRole('tab', { name: 'Quality' })).toHaveAttribute('aria-selected', 'true');

    const panel = page.getByRole('tabpanel', { name: 'Quality' });
    await expect(panel.getByRole('region', { name: 'Audit' })).toContainText('audit: 2 errors, 5 warnings · audited on 2026-12-09 at 10:20');
    await expect(panel.getByRole('region', { name: 'Audit' })).toContainText('The detail of the audit stays with the owner team');
    const rows = panel.getByRole('region', { name: 'Contract / traffic divergences' }).getByRole('table').getByRole('row');
    await expect(rows).toHaveText([
      /Operation\s*Breaking\s*Non-breaking\s*Accepted/,
      /POST \/payments\/\{paymentId\}\/capture\s*0\s*2\s*1/,
      /POST \/refunds\s*1\s*0\s*0/
    ]);
    await expect(panel).not.toContainText(/compliant/i);
    await capture(page, 'api-page-quality');
  });

  test('S4_Karim voit les opérations Événements d\'orders-events par leur sens (AC-04)', async ({ page }) => {
    await open(page, 'orders-events');

    const menu = page.getByRole('navigation', { name: /orders-events/ });
    await expect(menu.getByRole('heading', { level: 3 })).toHaveText(['Events']);
    await expect(menu.getByRole('listitem')).toHaveText([/PUB\s*orders\/cancel/, /SUB\s*orders\/created/, /SUB\s*orders\/payments/, /SUB\s*orders\/stock/]);
    await expect(menu.getByRole('button')).toHaveCount(4);
    await capture(page, 'api-page-events');
  });
});
