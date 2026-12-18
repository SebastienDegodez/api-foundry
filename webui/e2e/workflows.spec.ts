import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';

// The Workflows screen, against the Microcks mock of e2e/foundry-api.yaml. What the mock can answer: every endpoint has one
// example, served whatever the request. So the workflows built from the Gherkin scenarios are always « Pay an invoice »
// (built, with the links deduced from traffic) and « Cancel a payment » (a step flagged), the journeys of the traffic are
// always the two of Acme Payments (the second one correlated by trace_id only), and the Arazzo document always gets the
// workflow « place-and-pay ». The uploads are multipart bodies, which Playwright does not report: the requests are checked
// by their address and method here, their forms by the adapter tests. The mock sends no Content-Disposition, so a download
// is named from the last segment of its address (« file », « contract »).

const nav = (page: Page) => page.getByRole('navigation', { name: 'Screens' });
const rows = (page: Page) => page.locator('#workflow-documents tbody tr');
const contractFile = { name: 'payments-api-1.0.0.yaml', mimeType: 'application/yaml', buffer: Buffer.from('openapi: 3.0.3') };
const featureFile = { name: 'payments.feature', mimeType: 'text/plain', buffer: Buffer.from('Feature: Payments') };
const arazzoFile = { name: 'place-and-pay.arazzo.yaml', mimeType: 'application/yaml', buffer: Buffer.from('arazzo: 1.0.1') };

async function buildFromGherkin(page: Page) {
  await page.locator('#build-from-gherkin').click();
  await page.locator('#workflow-contract').setInputFiles(contractFile);
  await page.locator('#workflow-features').setInputFiles(featureFile);
  const asked = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/workflows/scenarios'));
  await page.locator('#build-workflows').click();
  await asked;
  await expect(rows(page)).toHaveCount(2);
}

async function buildFromTraffic(page: Page) {
  await page.locator('#build-from-traffic').click();
  await page.locator('#traffic-contract').setInputFiles(contractFile);
  const asked = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/workflows/traffic'));
  await page.locator('#build-traffic-workflows').click();
  await asked;
  await expect(rows(page)).toHaveCount(2);
}

test.describe('standalone Workflows', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('is an entry of the navigation under « Build » that opens the screen, empty until a way is chosen', async ({ page }) => {
    await page.goto('/');
    await expect(nav(page).getByRole('heading', { name: 'Build' })).toBeVisible();
    const entry = nav(page).getByRole('button', { name: /^Workflows/ });
    await entry.click();
    await expect(entry).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('#workflows h2')).toHaveText('Workflows');
    await expect(page.locator('#waiting-title')).toHaveCount(0);
    await expect(page.locator('#workflow-documents .intro')).toHaveText('No workflow yet: build them from your Gherkin scenarios.');
    await expect(page.locator('#workflow-detail')).toHaveCount(0);
    await expect(page.locator('.ways button')).toHaveText(['Build from Gherkin', 'Complete an Arazzo', 'Build from traffic']);
    await expect(page.locator('.ways button[aria-expanded="true"]')).toHaveCount(0);
    await nav(page).getByRole('button', { name: 'Overview' }).click();
    await expect(page.locator('#workflows')).toHaveCount(0);
  });

  test('opens from its link standalone', async ({ page }) => {
    await page.goto('/#workflows');
    await expect(page.locator('#workflows')).toBeVisible();
    await expect(nav(page).getByRole('button', { name: /^Workflows/ })).toHaveAttribute('aria-current', 'page');
  });

  test('proposes the correlation of the traffic as Foundry reads it, to decide', async ({ page }) => {
    await page.goto('/#workflows');
    await expect(page.locator('#workflow-correlation .chip.warning')).toHaveText('Proposed · to decide');
    await expect(page.locator('#correlation-header')).toHaveValue('x-correlation-id');
    await expect(page.locator('#trace-fallback')).toBeChecked();
    await expect(page.locator('#workflow-correlation .hint')).toHaveText('Shorter workflows, marked Needs review');
  });

  test('builds from Gherkin only with a contract, then lists each scenario with what it is built from and its status', async ({ page }) => {
    await page.goto('/#workflows');
    await page.locator('#build-from-gherkin').click();
    await expect(page.locator('#build-from-gherkin')).toHaveAttribute('aria-expanded', 'true');
    await expect(page.locator('#build-workflows')).toBeDisabled();
    await page.locator('#workflow-contract').setInputFiles(contractFile);
    await expect(page.locator('#build-workflows')).toBeEnabled();
    await page.locator('#workflow-features').setInputFiles(featureFile);
    const asked = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/workflows/scenarios'));
    await page.locator('#build-workflows').click();
    await asked;
    await expect(page.locator('#gherkin-sources')).toHaveCount(0);
    await expect(rows(page)).toHaveCount(2);
    const pay = rows(page).nth(0);
    await expect(pay).toHaveAttribute('data-workflow', 'pay-an-invoice');
    await expect(pay).toHaveAttribute('aria-current', 'true');
    await expect(pay.locator('.name')).toHaveText('Pay an invoice');
    await expect(pay.locator('.selected')).toHaveText('Selected');
    await expect(pay.locator('.built-from')).toHaveText('Gherkin · features/payments.feature');
    await expect(pay.locator('td.number')).toHaveText('2');
    await expect(pay.locator('td.status')).toHaveText('✓ Valid');
    await expect(rows(page).nth(1).locator('td.status')).toHaveText('! Not built');
    await expect(rows(page).nth(1).locator('td.status')).toHaveClass(/not-built/);
    await expect(page.locator('#workflow-documents .unread')).toContainText('1 step pattern not read');
  });

  test('shows the workflow chosen with each step, its identifiers and criteria, or why a step is flagged', async ({ page }) => {
    await page.goto('/#workflows');
    await buildFromGherkin(page);
    await expect(page.locator('#workflow-detail h3')).toHaveText('Pay an invoice');
    await expect(page.locator('#structure-validated')).toHaveText('Structure validated by Foundry');
    await expect(page.locator('#workflow-detail .chip.warning')).toHaveText('Microcks does not import Arazzo');
    const steps = page.locator('ol.steps li');
    await expect(steps).toHaveCount(2);
    await expect(steps.nth(0).locator('code.operation')).toHaveText('POST /payments');
    await expect(steps.nth(0).locator('.example')).toHaveText('createPayment · example: 201 created');
    await expect(steps.nth(0).locator('code.output')).toHaveText('$response.body#/id → paymentId · via the Location header');
    await expect(steps.nth(0).locator('.criteria')).toHaveText('Success criteria: $statusCode == 201');
    await expect(steps.nth(1).locator('code.operation')).toHaveText('GET /payments/{paymentId}');
    await expect(steps.nth(1).locator('.input')).toHaveText('uses paymentId from createPayment · via links.yaml');
    await expect(steps.nth(1).locator('.criteria')).toHaveText("Success criteria: $statusCode == 200 && $response.body#/status == 'PAID'");
    await rows(page).nth(1).locator('button.document').click();
    await expect(rows(page).nth(1)).toHaveAttribute('aria-current', 'true');
    await expect(page.locator('#workflow-detail h3')).toHaveText('Cancel a payment');
    await expect(page.locator('#structure-validated')).toHaveCount(0);
    await expect(page.locator('li.step.flagged .flag')).toHaveText('! No operation of the contract for this step DELETE /payments/{paymentId}');
    await expect(page.locator('li.step.flagged .flag')).toHaveAttribute('data-flag', 'NoOperation');
    await expect(page.locator('#workflow-detail p.status.not-built')).toHaveText('No workflow is proposed while a step is flagged.');
    await expect(page.locator('#preview-workflow')).toHaveCount(0);
  });

  test('previews the file with its checks and its document, and downloads it only once previewed', async ({ page }) => {
    await page.goto('/#workflows');
    await buildFromGherkin(page);
    await expect(page.locator('#download-workflow')).toBeDisabled();
    await expect(page.locator('#workflow-preview')).toHaveCount(0);
    await page.locator('#preview-workflow').click();
    await expect(page.locator('#preview-workflow')).toHaveAttribute('aria-expanded', 'true');
    await expect(page.locator('#workflow-preview-title')).toHaveText('Proposed file · arazzo/pay-an-invoice.arazzo.yaml');
    await expect(page.locator('#workflow-checks tr')).toHaveCount(2);
    await expect(page.locator('#workflow-checks tr[data-check="arazzo-1.1"] .outcome')).toHaveText('Passed');
    await expect(page.locator('#workflow-checks tr[data-check="arazzo-1.1"] .outcome')).toHaveClass(/passed/);
    await expect(page.locator('#workflow-checks tr[data-check="operation-keys"] .outcome')).toHaveText('Not applicable');
    await expect(page.locator('#workflow-document')).toContainText('workflowId: pay-an-invoice');
    await expect(page.locator('#download-workflow')).toBeEnabled();
    const asked = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/workflows/scenarios/file'));
    const download = page.waitForEvent('download');
    await page.locator('#download-workflow').click();
    await asked;
    expect((await download).suggestedFilename()).toBe('file');
  });

  test('closes the preview when another workflow is chosen', async ({ page }) => {
    await page.goto('/#workflows');
    await buildFromGherkin(page);
    await page.locator('#preview-workflow').click();
    await expect(page.locator('#workflow-preview')).toBeVisible();
    await rows(page).nth(1).locator('button.document').click();
    await rows(page).nth(0).locator('button.document').click();
    await expect(page.locator('#workflow-preview')).toHaveCount(0);
    await expect(page.locator('#download-workflow')).toBeDisabled();
  });

  test('proposes the links deduced from traffic to the contract with their diff, those refused, and downloads the patched contract', async ({ page }) => {
    await page.goto('/#workflows');
    await buildFromGherkin(page);
    await page.locator('#preview-workflow').click();
    await expect(page.locator('#contract-links-title')).toContainText('Add links to the contract · contracts/payments-api-1.0.0.yaml');
    await expect(page.locator('#contract-links .added-count')).toHaveText('+3');
    await expect(page.locator('#contract-links .removed-count')).toHaveText('−0');
    await expect(page.locator('#contract-links-added li')).toHaveText('POST /payments 201 → getPayment: paymentId = $response.body#/id, deduced from 18 Location headers');
    await expect(page.locator('#contract-links-refused li')).toHaveText('POST /refunds 201 → GET /refunds/{refundId}: refundId = $response.body#/id, deduced from 2 Location headers');
    await expect(page.locator('#contract-links-diff .added')).toHaveCount(3);
    await expect(page.locator('#contract-links-diff .added').first()).toHaveText('+           links:');
    await expect(page.locator('#contract-links-diff .hunk')).toHaveText('@@ -1,2 +1,5 @@');
    const asked = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/workflows/scenarios/contract'));
    const download = page.waitForEvent('download');
    await page.locator('#download-contract-links').click();
    await asked;
    expect((await download).suggestedFilename()).toBe('contract');
  });

  test('shows the refusal of a document that changed since it was previewed, and keeps the preview', async ({ page }) => {
    await page.route('**/api/workflows/scenarios/file', route => route.fulfill({
      status: 409, contentType: 'application/problem+json',
      body: JSON.stringify({ title: 'Conflict', status: 409, detail: 'the workflow pay-an-invoice changed since you previewed it', reason: 'ScenarioWorkflowOutdated', parameters: ['pay-an-invoice'] })
    }));
    await page.goto('/#workflows');
    await buildFromGherkin(page);
    await page.locator('#preview-workflow').click();
    await page.locator('#download-workflow').click();
    await expect(page.locator('#refusal')).toHaveText('the workflow pay-an-invoice changed since you previewed it');
    await expect(page.locator('#workflow-preview')).toBeVisible();
    await expect(page.locator('#download-workflow')).toBeEnabled();
  });

  test('builds from traffic: journeys with their sessions, variants and « Needs review » when trace_id alone correlates them', async ({ page }) => {
    await page.goto('/#workflows');
    await page.locator('#correlation-header').fill('x-request-id');
    await page.locator('#trace-fallback').uncheck();
    await buildFromTraffic(page);
    await expect(page.locator('#traffic-sources')).toHaveCount(0);
    await expect(rows(page).nth(0).locator('.built-from')).toHaveText('Traffic · x-correlation-id · 14 sessions');
    await expect(rows(page).nth(0).locator('td.status')).toHaveText('✓ Valid');
    await expect(rows(page).nth(1).locator('.built-from')).toHaveText('Traffic · trace_id only · 2 sessions');
    await expect(rows(page).nth(1).locator('td.status')).toHaveText('! Needs review');
    await expect(page.locator('#workflow-documents .unread')).toHaveText('3 calls correlated by neither the header nor trace_id');
    await expect(page.locator('#needs-review')).toHaveCount(0);
    await expect(page.locator('#workflow-variants li')).toHaveText('POST /payments → GET /payments/{paymentId} · 4 sessions');
    await rows(page).nth(1).locator('button.document').click();
    await expect(page.locator('#needs-review')).toHaveText('Needs review: correlated by trace_id only');
    await expect(page.locator('#workflow-variants')).toHaveCount(0);
    await expect(page.locator('#contract-links')).toHaveCount(0);
  });

  test('previews the file of a journey without links for the contract, and downloads it as previewed', async ({ page }) => {
    await page.goto('/#workflows');
    await buildFromTraffic(page);
    await page.locator('#preview-workflow').click();
    await expect(page.locator('#workflow-preview-title')).toHaveText('Proposed file · arazzo/traffic-create-payment.arazzo.yaml');
    await expect(page.locator('#contract-links')).toHaveCount(0);
    const asked = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/workflows/traffic/file'));
    const download = page.waitForEvent('download');
    await page.locator('#download-workflow').click();
    await asked;
    expect((await download).suggestedFilename()).toBe('file');
  });

  test('lists the journeys beside the scenarios in the same table', async ({ page }) => {
    await page.goto('/#workflows');
    await buildFromTraffic(page);
    await page.locator('#build-from-gherkin').click();
    await page.locator('#workflow-contract').setInputFiles(contractFile);
    await page.locator('#build-workflows').click();
    await expect(rows(page)).toHaveCount(4);
    await expect(rows(page).locator('.selected')).toHaveCount(1);
    await expect(rows(page).nth(0)).toHaveAttribute('aria-current', 'true');
  });

  test('completes an Arazzo: its workflows with the new and reused examples, the values taken from earlier steps and a flagged step', async ({ page }) => {
    await page.goto('/#workflows');
    await page.locator('#complete-arazzo').click();
    await expect(page.locator('#complete-examples')).toBeDisabled();
    await page.locator('#arazzo-contract').setInputFiles(contractFile);
    await expect(page.locator('#complete-examples')).toBeDisabled();
    await page.locator('#arazzo-document').setInputFiles(arazzoFile);
    const asked = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/workflows/arazzo-examples'));
    await page.locator('#complete-examples').click();
    await asked;
    await expect(page.locator('#arazzo-sources')).toHaveCount(0);
    await expect(rows(page)).toHaveCount(1);
    await expect(rows(page).nth(0).locator('.built-from')).toHaveText('Arazzo · place-and-pay.arazzo.yaml');
    await expect(rows(page).nth(0).locator('td.status')).toHaveText('! 1 flagged');
    await expect(page.locator('#workflow-documents .unread')).toHaveText('1 workflow not read: past 20');
    await expect(page.locator('#structure-validated')).toHaveCount(0);
    const steps = page.locator('ol.steps li');
    await expect(steps).toHaveCount(3);
    await expect(steps.nth(0).locator('.chip.reuse')).toHaveText('Reused');
    await expect(steps.nth(0).locator('.chip.reuse')).toHaveClass(/reused/);
    await expect(steps.nth(1).locator('.chip.reuse')).toHaveText('New');
    await expect(steps.nth(1).locator('.value')).toHaveText('paymentId = PAY-104233 from createPayment');
    await expect(steps.nth(2).locator('.flag')).toHaveText('! No operation of the contract for this step cancelPayment');
  });

  test('opens the proposal of the new examples of an Arazzo on the Review', async ({ page }) => {
    await page.goto('/#workflows');
    await page.locator('#complete-arazzo').click();
    await page.locator('#arazzo-contract').setInputFiles(contractFile);
    await page.locator('#arazzo-document').setInputFiles(arazzoFile);
    await page.locator('#complete-examples').click();
    await page.locator('#review-arazzo-examples').click();
    await expect(nav(page).getByRole('button', { name: /^Review/ })).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('#workflows')).toHaveCount(0);
    await expect(page.getByText('Your review · Foundry proposes, you decide')).toBeVisible();
  });

  test('keeps the ways, the files and the correlation disabled while an Arazzo is completed, and always shows its answer', async ({ page }) => {
    let release: () => void = () => {};
    const held = new Promise<void>(resolve => { release = resolve; });
    await page.route('**/api/workflows/arazzo-examples', async route => {
      await held;
      await route.continue();
    });
    await page.goto('/#workflows');
    await page.locator('#complete-arazzo').click();
    await page.locator('#arazzo-contract').setInputFiles(contractFile);
    await page.locator('#arazzo-document').setInputFiles(arazzoFile);
    await page.locator('#complete-examples').click();
    await expect(page.locator('.ways button').first()).toBeDisabled();
    await expect(page.locator('#build-from-traffic')).toBeDisabled();
    await expect(page.locator('#complete-examples')).toBeDisabled();
    await expect(page.locator('#arazzo-contract')).toBeDisabled();
    await expect(page.locator('#arazzo-document')).toBeDisabled();
    await expect(page.locator('#correlation-header')).toBeDisabled();
    await expect(page.locator('#trace-fallback')).toBeDisabled();
    release();
    await expect(rows(page)).toHaveCount(1);
    await expect(page.locator('#build-from-traffic')).toBeEnabled();
    await expect(page.locator('#correlation-header')).toBeEnabled();
  });

  test('captures the screen in both themes', async ({ browser }) => {
    for (const [theme, picker] of [['light', 'paper'], ['dark', 'deep-ink']] as const) {
      const context = await browser.newContext({
        viewport: { width: 1440, height: 1000 },
        deviceScaleFactor: 2,
        timezoneId: 'UTC',
        locale: 'en-US',
        colorScheme: theme
      });
      const page = await context.newPage();
      await page.goto('/#workflows');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await buildFromTraffic(page);
      await page.locator('#build-from-gherkin').click();
      await page.locator('#workflow-contract').setInputFiles(contractFile);
      await page.locator('#workflow-features').setInputFiles(featureFile);
      await page.locator('#build-workflows').click();
      await expect(rows(page)).toHaveCount(4);
      await page.locator('#preview-workflow').click();
      await expect(page.locator('#contract-links-diff')).toBeVisible();
      await page.screenshot({ path: `e2e-captures/workflows-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
