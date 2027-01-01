import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { entryOf, openScreen } from './menu';

// The Generate screen, against the Microcks mock of e2e/foundry-api.yaml. What the mock can answer:
//  - GET /api/microcks/apis/{name}/{version} answers per example, dispatched on the name and version of the path
//    (URI_PARTS), so each API of the list has its own contract;
//  - every other endpoint has one example, which Microcks serves whatever the request (a multipart body is not
//    dispatched on): a contract file, a feature file or a generation always answers the same Acme Payments data.
// The requests are checked in the browser (page.waitForRequest), not by the mock.

const PAYMENTS = 'Acme Payments API 1.0.0: 4 operations';

test.describe('standalone Generate', () => {
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  const open = async (page: Page) => {
    await page.goto('/#overview');
    await openScreen(page, 'Generate');
    await expect(page.locator('#generate-heading')).toHaveText('Generate');
      await expect(page.locator('#generate-heading')).toBeVisible();
  };

  const choose = async (page: Page, index: string) => {
    await page.locator('#microcks-api').selectOption(index);
    await expect(page.locator('#overview')).not.toBeEmpty();
  };

  test('is opened from the navigation or by its link, and the Overview comes back', async ({ page }) => {
    await page.goto('/#overview');
    await expect(entryOf(page, 'Overview')).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('#generate-heading')).toBeHidden();
    await openScreen(page, 'Generate');
    await expect(page.locator('#generate-heading')).toHaveText('Generate');
      await expect(page.locator('#generate-heading')).toBeVisible();
    await expect(entryOf(page, 'Generate')).toHaveAttribute('aria-current', 'page');
    await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeHidden();
    await openScreen(page, 'Overview');
    await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeVisible();
  });

  test('is opened by its link, #generate', async ({ page }) => {
    await page.goto('/#generate');
    await expect(page.locator('#generate-heading')).toHaveText('Generate');
      await expect(page.locator('#generate-heading')).toBeVisible();
    await expect(page.getByRole('region', { name: 'Overview', exact: true })).toBeHidden();
  });

  test('shows what each result needs, the protocols, the techniques and the seed of the team space', async ({ page }) => {
    await open(page);
    await expect(page.locator('#generation-needs tbody tr')).toHaveCount(8);
    await expect(page.locator('#generation-needs tr[data-result="contractExamples"]')).toContainText('Examples from a contract');
    // One row per API of the catalogue, every team's, with its protocol, REST first: never a name written in the page.
    await expect(page.locator('#protocols tbody tr')).toHaveCount(5);
    await expect(page.locator('#protocols tbody .api'))
      .toHaveText(['acme-geo 1.3.0', 'acme-legacy 1.0.0', 'acme-orders 1.2.0', 'acme-payments 2.3.0', 'catalog-graph 3.0.0']);
    await expect(page.locator('#protocols tbody .protocol')).toHaveText(['REST', 'REST', 'REST', 'REST', 'GRAPHQL']);
    await expect(page.locator('#protocols tr[data-api="acme-geo 1.3.0"] .workflow')).toHaveText('✓\u00a0Yes');
    await expect(page.locator('#protocols tr[data-api="catalog-graph 3.0.0"] .workflow')).toHaveText('No');
    // The queries and the mutations of a GraphQL API get examples from its schema and from its traffic (E1.11, E2.3).
    await expect(page.locator('#protocols tr[data-api="catalog-graph 3.0.0"] td').nth(3))
      .toHaveText(/Yes examples of queries and mutations, without scenario nor AI$/);
    await expect(page.locator('#protocols tr[data-api="catalog-graph 3.0.0"] td').nth(4)).toHaveText('✓ Yes bodies via http.*.body.content');
    await expect(page.locator('#protocols th')).toHaveText(['API', 'Protocol', 'Contract', 'From contract', 'From traffic', 'Workflow']);
    const pager = page.getByRole('group', { name: 'API pages' });
    await expect(pager).toContainText('1–5 of 7');
    await pager.getByRole('button', { name: 'More APIs' }).click();
    await expect(page.locator('#protocols tbody .api')).toHaveText(['orders-events 1.2.0', 'stock-events 0.9.0']);
    await expect(page.locator('#protocols tbody .protocol')).toHaveText(['EVENT', 'EVENT']);
    // The messages of an events API get examples from its contract, never from traffic (E1.11).
    await expect(page.locator('#protocols tr[data-api="orders-events 1.2.0"] td').nth(3)).toHaveText(/Yes examples of messages, without scenario nor AI$/);
    await expect(page.locator('#protocols tr[data-api="orders-events 1.2.0"] td').nth(4)).toHaveText('No messages are not in the traces');
    await expect(pager).toContainText('6–7 of 7');
    await expect(pager.getByRole('button', { name: 'More APIs' })).toBeDisabled();
    await expect(page.locator('#techniques input[type="checkbox"]')).toHaveCount(5);
    await expect(page.locator('#techniques input[type="checkbox"]:checked')).toHaveCount(2);
    await expect(page.locator('.seed')).toHaveText('acme-seed-2026');
    await expect(page.locator('pre.command')).toContainText('--contract <file>');
    await expect(page.locator('#generate')).toBeDisabled();
    await expect(page.locator('#regenerate-ai')).toBeDisabled();
  });

  test('lists the APIs of Microcks by ownership: the team’s own first, the others and those without owner on request', async ({ page }) => {
    await open(page);
    await expect(page.locator('#microcks-api option')).toHaveText(['Choose an API', 'Acme Payments API 1.0.0', 'Acme Refunds API 1.2.0', 'orders-events 1.2.0 · events', 'films-graph 1.0.0 · GraphQL', 'acme.payments.v1.RefundService v1 · gRPC']);
    await page.locator('#microcks-filter').selectOption('all');
    await expect(page.locator('#microcks-api option')).toHaveCount(8);
    await expect(page.locator('#microcks-api option').nth(3)).toContainText('Acme Ledger API 2.0.1 · belongs to ledger-team');
    await expect(page.locator('#microcks-api option').nth(4)).toHaveText('Acme Stock API 1.4.0 · no owner');
  });

  test('reads the contract of the API chosen and offers « Regenerate AI », which asks the AI again', async ({ page }) => {
    await open(page);
    await choose(page, '0');
    await expect(page.locator('#overview')).toHaveText(PAYMENTS);
    await expect(page.locator('pre.command')).toContainText('--contract microcks:"Acme Payments API:1.0.0"');
    await expect(page.locator('#generate')).toBeEnabled();
    await expect(page.locator('#regenerate-ai')).toBeEnabled();
    await expect(page.locator('#regenerate-ai')).toHaveAttribute('title', /Asks the AI again about every gap/);

    const request = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/proposals/microcks'));
    await page.locator('#regenerate-ai').click();
    const body = (await request).postData() ?? '';
    expect(body).toContain('name="name"');
    expect(body).toContain('Acme Payments API');
    expect(body).toMatch(/name="regenerateAi"\r\n\r\ntrue/);
    expect(body).toMatch(/name="technique"\r\n\r\nnominal/);
    // The proposal created opens on the Review; its coverage fills zone 7 of the Overview.
    await expect(page.locator('#review-heading')).toBeVisible();
    await openScreen(page, 'Overview');
    await expect(page.locator('#coverage-summary')).toHaveText('22/24 operations with a nominal, 17/24 with an error');
  });

  test('generates the examples of the messages of an events API, and says what they come from and what is left out', async ({ page }) => {
    await open(page);
    await choose(page, '2');
    await expect(page.locator('#overview')).toHaveText('orders-events 1.2.0: 2 operations');
    await expect(page.locator('#events-origin')).toHaveText('These examples come from the contract, not from traffic: messages are not in the traces Foundry reads.');
    const techniques = page.getByRole('group', { name: 'Techniques' });
    await expect(techniques.getByRole('checkbox')).toHaveCount(3);
    await expect(techniques.getByRole('checkbox', { name: 'Nominal' })).toBeChecked();
    await expect(techniques.getByRole('checkbox', { name: 'Boundary values' })).toBeChecked();
    await expect(page.getByRole('list', { name: 'What is not generated for messages' }).getByRole('listitem')).toHaveCount(2);
    await expect(page.locator('#features')).toBeDisabled();
    await expect(page.locator('#scenarios-unavailable')).toContainText('No scenario for this contract');
    await expect(page.locator('#regenerate-ai')).toBeDisabled();
    await expect(page.locator('#regenerate-ai')).toHaveAttribute('title', /The AI does not write messages/);
    await expect(page.locator('pre.command')).toContainText('--contract microcks:"orders-events:1.2.0"');

    const request = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/proposals/microcks'));
    await page.locator('#generate').click();
    const body = (await request).postData() ?? '';
    expect(body).toMatch(/name="technique"\r\n\r\nboundary-values/);
    expect(body).not.toContain('declared-error');
    await expect(page.locator('#review-heading')).toBeVisible();
  });

  test('generates the examples of a GraphQL API from its schema, and says how its mock answers', async ({ page }) => {
    await open(page);
    await choose(page, '3');
    await expect(page.locator('#overview')).toHaveText('films-graph 1.0.0: 3 operations');
    await expect(page.getByRole('note')).toHaveText('These examples come from the schema, not from traffic: each holds the query, its variables and a complete answer.');
    const techniques = page.getByRole('group', { name: 'Techniques' });
    await expect(techniques.getByRole('checkbox')).toHaveCount(3);
    await expect(techniques.getByRole('checkbox', { name: 'Equivalence partitions' })).toBeChecked();
    await expect(techniques.getByRole('checkbox', { name: 'Boundary values' })).not.toBeChecked();
    const told = page.getByRole('list', { name: 'What to know of the examples of a GraphQL API' });
    await expect(told.getByRole('listitem')).toHaveCount(5);
    await expect(told).toContainText('boundary values stay rare, and Foundry invents none');
    await expect(told).toContainText('always gets its first example from the Microcks mock');
    await expect(page.locator('#scenarios-unavailable')).toContainText('not GraphQL queries');
    await expect(page.locator('#regenerate-ai')).toBeDisabled();

    const request = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/proposals/microcks'));
    await page.locator('#generate').click();
    const body = (await request).postData() ?? '';
    expect(body).toMatch(/name="technique"\r\n\r\nequivalence-partitions/);
    expect(body).not.toContain('boundary-values');
    await expect(page.locator('#review-heading')).toBeVisible();
  });

  test('generates the examples of a gRPC service from its contract, not from traffic, and says what is left out', async ({ page }) => {
    await open(page);
    await choose(page, '4');
    await expect(page.locator('#overview')).toHaveText('acme.payments.v1.RefundService v1: 2 operations');
    await expect(page.getByRole('note')).toHaveText('These examples come from the contract, not from traffic: messages are not in the traces Foundry reads.');
    const techniques = page.getByRole('group', { name: 'Techniques' });
    await expect(techniques.getByRole('checkbox')).toHaveCount(2);
    await expect(techniques.getByRole('checkbox', { name: 'Nominal' })).toBeChecked();
    await expect(techniques.getByRole('checkbox', { name: 'Equivalence partitions' })).toBeChecked();
    const told = page.getByRole('list', { name: 'What to know of the examples of a gRPC service' });
    await expect(told.getByRole('listitem')).toHaveCount(4);
    await expect(told).toContainText('A method that sends or gives a stream has no example');
    await expect(told).toContainText('import both into Microcks');
    await expect(page.locator('#scenarios-unavailable')).toContainText('not gRPC messages');
    await expect(page.locator('#regenerate-ai')).toBeDisabled();

    const request = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/proposals/microcks'));
    await page.locator('#generate').click();
    const body = (await request).postData() ?? '';
    expect(body).toMatch(/name="technique"\r\n\r\nequivalence-partitions/);
    expect(body).not.toContain('declared-error');
    await expect(page.locator('#review-heading')).toBeVisible();
  });

  test('generates without asking the AI again from « Generate examples »', async ({ page }) => {
    await open(page);
    await choose(page, '1');
    await page.locator('#techniques input[value="boundary-values"]').check();
    const request = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/proposals/microcks'));
    await page.locator('#generate').click();
    const body = (await request).postData() ?? '';
    expect(body).not.toContain('regenerateAi');
    expect(body).toMatch(/name="technique"\r\n\r\nboundary-values/);
    await expect(page.locator('#review-heading')).toBeVisible();
  });

  test('reads another team’s API but never generates from it, and says whose it is', async ({ page }) => {
    await open(page);
    await page.locator('#microcks-filter').selectOption('all');
    await choose(page, '2');
    await expect(page.locator('#overview')).toHaveText('Acme Ledger API 2.0.1: 2 operations');
    await expect(page.locator('#api-ownership')).toContainText('ledger-team');
    await expect(page.locator('#api-ownership')).toHaveClass(/other/);
    await expect(page.locator('#generate')).toBeDisabled();
    await expect(page.locator('#regenerate-ai')).toBeDisabled();
    await expect(page.locator('#regenerate-ai')).toHaveAttribute('title', /ledger-team/);
  });

  test('neither reads nor generates from an API without owner, and says that it has none', async ({ page }) => {
    await open(page);
    await page.locator('#microcks-filter').selectOption('all');
    await page.locator('#microcks-api').selectOption('3');
    await expect(page.locator('#api-ownership')).toContainText('Acme Stock API 1.4.0 has no owner');
    await expect(page.locator('#overview')).toBeEmpty();
    await expect(page.locator('#generate')).toBeDisabled();
    await expect(page.locator('#regenerate-ai')).toBeDisabled();
  });

  test('reads an uploaded contract, then its Gherkin scenarios, which replace the AI again', async ({ page }) => {
    await open(page);
    await expect(page.locator('#features')).toBeDisabled();
    await page.locator('#contract').setInputFiles({ name: 'payments-openapi.yaml', mimeType: 'application/yaml', buffer: Buffer.from('openapi: 3.1.0\n') });
    await expect(page.locator('#overview')).toHaveText(PAYMENTS);
    await expect(page.locator('pre.command')).toContainText('--contract payments-openapi.yaml');
    await expect(page.locator('#regenerate-ai')).toBeEnabled();

    await page.locator('#features').setInputFiles({
      name: 'payments.feature', mimeType: 'text/plain', buffer: Buffer.from('Feature: Payments\n  Scenario: Create a payment\n')
    });
    const file = page.locator('#scenario-files li[data-feature="payments.feature"]');
    await expect(file.locator('.feature-summary')).toHaveText('3 scenarios · linked to 2 operations');
    await expect(file.getByRole('checkbox')).toBeChecked();
    await expect(page.locator('#scenarios-techniques')).toBeVisible();
    await expect(page.locator('#regenerate-ai')).toBeDisabled();

    await file.getByRole('checkbox').uncheck();
    await expect(page.locator('#regenerate-ai')).toBeEnabled();
    await file.getByRole('checkbox').check();

    const request = page.waitForRequest(call => call.method() === 'POST' && call.url().endsWith('/api/proposals/scenarios'));
    await page.locator('#generate').click();
    // Chromium does not give Playwright the body of a request that uploads files (postData is empty): the form of
    // this request is checked by the adapter's unit tests, here only that the generation was sent and its answer shown.
    await request;
    await expect(page.locator('#review-heading')).toBeVisible();
  });

  test('previews the contract consolidated from the traffic of a flow, and offers its file as previewed', async ({ page }) => {
    await open(page);
    await page.locator('input[name="kind"][value="traffic-contract"]').check();
    await expect(page.locator('#generate')).toHaveCount(0);
    await expect(page.locator('#traffic-flow option')).toHaveText(['Choose a flow', 'acme-ledger-svc']);
    await expect(page.locator('#traffic-preview')).toBeDisabled();
    await page.locator('#traffic-flow').selectOption('acme-ledger-svc');
    await page.locator('#traffic-preview').click();
    const preview = page.locator('#traffic-contract');
    await expect(preview.locator('[data-operation="POST /ledger/entries"] .calls')).toHaveText('43 calls');
    await expect(preview.locator('[data-field="request amount"] .conflict')).toContainText('integer 38 · string 2');
    await expect(preview.locator('#traffic-contract-to-confirm')).toContainText('GET /ledger/entries/{entryId}');
    await expect(preview.locator('#traffic-contract-checks li')).toHaveCount(2);
    await expect(preview.locator('#traffic-contract-document')).toContainText('openapi: 3.0.3');
    await expect(page.locator('#traffic-download')).toHaveAttribute(
      'href', /\/api\/traffic\/contracts\/file\?flow=acme-ledger-svc&previewed=9f2c1d7a$/);
    await page.locator('#traffic-flow').selectOption('');
    await expect(preview).toHaveCount(0);
    await expect(page.locator('#traffic-download')).toHaveCount(0);
  });

  // S3_Inès voit à l'ouverture de « Générer » si son équipe a désactivé « Valeurs limites »
  test('S3 @visual shows boundary values switched off by the team as soon as Generate opens', async ({ page }, testInfo) => {
    // The contract gives each endpoint one example, where boundary.values is on: Microcks answers, that one state flipped.
    await page.route('**/api/algorithms', async route => {
      const response = await route.fetch();
      const read: { algorithms: { algorithm: string; state: string }[] } = await response.json();
      const algorithms = read.algorithms.map(row => (row.algorithm === 'boundary.values' ? { ...row, state: 'OFF' } : row));
      await route.fulfill({ response, json: { ...read, algorithms } });
    });
    await open(page);

    const switchedOff = page.getByRole('checkbox', { name: 'Boundary values · turned off by your team, see Context' });
    await expect(switchedOff).toBeDisabled();
    await expect(switchedOff).not.toBeChecked();
    await expect(page.getByRole('checkbox', { name: 'Nominal' })).toBeChecked();

    const path = `skraft-visuals/generate-switched-off-${testInfo.project.name}.png`;
    await page.screenshot({ path, fullPage: true });
    testInfo.attachments.push({ name: 'Generate with boundary values switched off', path, contentType: 'image/png' });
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
      await page.goto('/#generate');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await expect(page.locator('#generate-heading')).toHaveText('Generate');
      await expect(page.locator('#generate-heading')).toBeVisible();
      await page.locator('#microcks-api').selectOption('0');
      await expect(page.locator('#overview')).toHaveText(PAYMENTS);
      await page.locator('#features').setInputFiles({
        name: 'payments.feature', mimeType: 'text/plain', buffer: Buffer.from('Feature: Payments\n  Scenario: Create a payment\n')
      });
      await page.locator('#scenario-files li[data-feature="payments.feature"]').getByRole('checkbox').uncheck();
      await expect(page.locator('#regenerate-ai')).toBeEnabled();
      await page.screenshot({ path: `e2e-captures/generate-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
