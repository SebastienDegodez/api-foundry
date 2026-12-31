import { readFile } from 'node:fs/promises';
import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The contract in force of an API, downloaded from its card, against the Microcks mock of e2e/foundry-api.yaml. The scenarios are
// tests/Foundry.UnitTest/DownloadedContracts/contract-download.feature; this journey checks that the card of acme-payments offers the
// file, and that of orders-events the AsyncAPI one. English labels only.

const openOperations = async (page: Page, name: string) => {
  await page.goto('/#catalogue');
  await page.getByRole('article', { name, exact: true }).getByRole('heading').getByRole('button').click();
  await expect(page.getByRole('navigation', { name: new RegExp(name) })).toBeVisible();
};

const capture = async (page: Page, name: string) => {
  await page.screenshot({ path: `e2e-captures/${name}-light.png`, fullPage: true });
  await inDarkColours(page);
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
  await page.screenshot({ path: `e2e-captures/${name}-dark.png`, fullPage: true });
};

test.describe('the contract in force of an API as a file', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(({ page }) => page.setViewportSize({ width: 1440, height: 1000 }));

  test('S1_Karim télécharge le contrat depuis la fiche d\'acme-payments', async ({ page }) => {
    await openOperations(page, 'acme-payments');

    const link = page.getByRole('link', { name: 'Download the contract' });
    await expect(link).toHaveAttribute('href', /\/api\/portal\/apis\/acme-payments\/contract$/);
    await capture(page, 'contract-download');
    const saved = page.waitForEvent('download');
    await link.click();
    expect(await readFile(await (await saved).path(), 'utf8')).toContain('openapi: 3.0.3');
  });

  test('S5_La fiche d\'une API Événements propose son contrat AsyncAPI', async ({ page }) => {
    await openOperations(page, 'orders-events');

    await expect(page.getByRole('link', { name: 'Download the contract' })).toHaveAttribute('href', /\/api\/portal\/apis\/orders-events\/contract$/);
  });
});
