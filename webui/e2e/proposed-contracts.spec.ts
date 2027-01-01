import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The proposed contracts of the team space on the Overview (FR-107, AC-01, AC-03, AC-04). Microcks serves one answer per
// resource: the list reads the same before and after a decision, so the journey hands the page the list Foundry would
// answer once the decision is kept (the refresh rule reads the list again after each decision). The FR wording is not
// checked here: the mock serves English labels only; the view model test and the Gherkin scenarios cover it.
const id = '5d0c3e2a9b8f41f7a6e2c4d1b0a9f8e7d6c5b4a3928170f6e5d4c3b2a1908f7e';

const zoneOf = (page: Page) => page.getByRole('region', { name: 'Proposed contracts', exact: true });
const rowOf = (page: Page, flow: string) => zoneOf(page).locator('#proposed-contracts > li').filter({ hasText: flow });

// Once the decision is kept, Foundry lists the contract with its new state.
async function listedAfterDecision(page: Page, decided: { state: string; decidedAt: string }) {
  await page.route('**/api/proposed-contracts', async route => {
    const response = await route.fetch();
    const listed = (await response.json()) as { contracts: { id: string }[] };
    const contracts = listed.contracts.map(contract => (contract.id === id ? { ...contract, ...decided, decidedBy: 'Inès' } : contract));
    await route.fulfill({ response, json: { contracts } });
  });
}

test.describe('the proposed contracts of the Overview', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('lists each proposed contract with the day it was proposed, its operations and its state (AC-01)', async ({ page }) => {
    await page.goto('/#overview');
    const zone = zoneOf(page);
    await expect(zone.locator('#proposed-contracts > li')).toHaveCount(2);
    await expect(rowOf(page, 'payment-webhooks').locator('.summary'))
      .toHaveText('payment-webhooks · proposed on 2026-12-09 at 10:00 · 3 operations · pending review');
    await expect(rowOf(page, 'refund-events').locator('.summary'))
      .toHaveText('refund-events · proposed on 2026-12-08 at 16:45 · 1 operation · rejected by Inès on 2026-12-08 at 17:05');
    // A decision is final: only the pending contract offers Accept and Reject.
    await expect(rowOf(page, 'payment-webhooks').getByRole('button')).toHaveText(['Read', 'Accept', 'Reject']);
    await expect(rowOf(page, 'refund-events').getByRole('button')).toHaveText(['Read']);
    // The zone comes right after what waits for the team: it may ask for a decision.
    await expect(page.locator('.columns .main > section').nth(2)).toHaveAttribute('aria-labelledby', 'proposed-contracts-title');
  });

  test('reads a proposed contract whole: its operations, their fields and types, and its document', async ({ page }) => {
    await page.goto('/#overview');
    const row = rowOf(page, 'payment-webhooks');
    await row.getByRole('button', { name: 'Read' }).click();
    const reading = row.locator('.reading');
    await expect(reading.locator('.operations > li > .mono')).toHaveText([
      'POST /webhooks/payments · 12 calls', 'POST /webhooks/refunds · 4 calls', 'GET /webhooks/health · 2 calls'
    ]);
    await expect(reading.locator('.fields li')).toHaveText([
      'request amount · required · integer', 'request currency · required · string', 'request reason · optional · string', 'no field'
    ]);
    await expect(reading.getByRole('heading', { name: 'OpenAPI document' })).toBeVisible();
    await expect(reading.locator('pre')).toContainText('title: payment-webhooks');
    await row.getByRole('button', { name: 'Close' }).click();
    await expect(row.locator('.reading')).toHaveCount(0);
  });

  test('accepts the pending contract: its state names who accepted it and when, and Accept and Reject go (AC-03)', async ({ page }) => {
    await page.goto('/#overview');
    const row = rowOf(page, 'payment-webhooks');
    await expect(row.getByRole('button', { name: 'Accept' })).toBeVisible();
    await listedAfterDecision(page, { state: 'accepted', decidedAt: '2026-12-11T14:20:00Z' });
    const accepted = page.waitForResponse(response => response.url().endsWith(`/api/proposed-contracts/${id}/accept`));
    await row.getByRole('button', { name: 'Accept' }).click();
    expect((await accepted).status()).toBe(200);
    await expect(row.locator('.summary')).toHaveText('payment-webhooks · proposed on 2026-12-09 at 10:00 · 3 operations · accepted by Inès on 2026-12-11 at 14:20');
    await expect(row.getByRole('button')).toHaveText(['Read']);
    await expect(zoneOf(page).getByRole('alert')).toHaveCount(0);
  });

  test('rejects the pending contract: its state names who rejected it and when (AC-04)', async ({ page }) => {
    await page.goto('/#overview');
    const row = rowOf(page, 'payment-webhooks');
    await expect(row.getByRole('button', { name: 'Reject' })).toBeVisible();
    await listedAfterDecision(page, { state: 'rejected', decidedAt: '2026-12-11T14:25:00Z' });
    const rejected = page.waitForResponse(response => response.url().endsWith(`/api/proposed-contracts/${id}/reject`));
    await row.getByRole('button', { name: 'Reject' }).click();
    expect((await rejected).status()).toBe(200);
    await expect(row.locator('.summary')).toHaveText('payment-webhooks · proposed on 2026-12-09 at 10:00 · 3 operations · rejected by Inès on 2026-12-11 at 14:25');
    await expect(row.getByRole('button')).toHaveText(['Read']);
  });

  test('captures the zone in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({
        viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 2, timezoneId: 'UTC', locale: 'en-US', colorScheme: theme
      });
      const page = await context.newPage();
      await page.goto('/#overview');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      const row = rowOf(page, 'payment-webhooks');
      await row.getByRole('button', { name: 'Read' }).click();
      await expect(row.locator('.reading pre')).toBeVisible();
      await zoneOf(page).screenshot({ path: `e2e-captures/proposed-contracts-${theme}.png` });
      await context.close();
    }
  });
});
