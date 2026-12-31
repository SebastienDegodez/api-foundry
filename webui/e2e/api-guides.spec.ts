import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { inDarkColours } from './topBar';

// The tab « Guides » of the page of an API, against the mock of e2e/foundry-api.yaml: acme-payments has two guides and one too long,
// acme-orders has none. The scenarios are tests/Foundry.UnitTest/Guides/api-guides.feature; Foundry reads the repositories, so
// this journey checks what the page makes of what it answers. The mock serves English labels only.

async function openApi(page: Page, name: string) {
  await page.goto('/#catalogue');
  await page.locator('#catalogue').getByRole('button', { name, exact: true }).click();
  await expect(page.getByRole('tab', { name: 'Operations' })).toBeVisible();
}

test.describe('the guides of an API', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('S1_Karim lit un guide fusionné, avec la date de sa dernière modification (AC-01, AC-02, AC-03, AC-04)', async ({ page }) => {
    await openApi(page, 'acme-payments');
    await page.getByRole('tab', { name: 'Guides' }).click();

    await expect(page.getByRole('navigation', { name: 'Guides of acme-payments' }).getByRole('button')).toHaveText(['First refund', 'Partial refund']);
    const guide = page.getByRole('article', { name: 'First refund' });
    await expect(guide).toContainText('Written by payments-team. Not verified by Microcks or by traffic. Changed on 2026-12-20.');
    await expect(guide.getByRole('heading', { name: 'First refund', level: 3 })).toBeVisible();
    await expect(guide.getByRole('list').last().getByRole('listitem')).toHaveCount(3);
    await expect(guide.getByRole('cell', { name: 'settled' })).toBeVisible();
    await expect(guide).toContainText('<script>window.hacked = true</script>');
    expect(await page.evaluate(() => (window as { hacked?: boolean }).hacked)).toBeUndefined();
    await expect(page.getByRole('region', { name: 'Guides kept from other teams' })).toContainText('Another API of this folder is private: only people who see it read these guides.');
    await expect(page.getByRole('region', { name: 'Guides not shown' })).toContainText('Longer than 200 KB: 03-every-case.md.');
    await page.screenshot({ path: 'e2e-captures/api-guides-light.png', fullPage: true });
    await inDarkColours(page);
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'deep-ink');
    await page.screenshot({ path: 'e2e-captures/api-guides-dark.png', fullPage: true });

    await page.getByRole('button', { name: 'Partial refund' }).click();
    await expect(page.getByRole('article', { name: 'Partial refund' })).toContainText('The rest stays with the merchant.');
  });

  test("S4_Une API sans guide n'en montre aucun (AC-05)", async ({ page }) => {
    const answered = page.waitForResponse(response => response.url().endsWith('/api/portal/apis/acme-orders/guides'));
    await openApi(page, 'acme-orders');
    await answered;

    await expect(page.getByRole('tab', { name: 'Examples' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Guides' })).toHaveCount(0);
  });
});
