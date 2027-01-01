import type { Page } from '@playwright/test';
import { expect, test } from './a11ylint';
import { entryOf, openScreen } from './menu';

// The Sources screen, against the Microcks mock of e2e/foundry-api.yaml. Every endpoint has one example, served whatever
// the request: the contracts, the path patterns (a confirmation and a correction answer the list as it then reads), the
// listener, the candidates (three APIs: two of the team, another team's) and a HAR import that always
// reports 18 exchanges. The requests are checked in the browser (page.waitForRequest): their bodies are the ones the
// HTTP API contract names.

const call = (page: Page, method: string, suffix: string) =>
  page.waitForRequest(request => request.method() === method && request.url().endsWith(suffix));

test.describe('standalone Sources', () => {
  test.use({ timezoneId: 'UTC', locale: 'en-US' });
  test.beforeEach(async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 1000 });
  });

  test('opens from its tab of the Settings, and from its link, without changing the address of another screen', async ({ page }) => {
    await page.goto('/#overview');
    await openScreen(page, 'Sources');
    await expect(page.locator('#sources h2')).toHaveText('Sources');
    await expect(entryOf(page, 'Sources')).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('#waiting-title')).toHaveCount(0);
    await expect(page).toHaveURL(/\/#overview$/);
    await page.goto('/#sources');
    await page.reload();
    await expect(page.locator('#sources h2')).toHaveText('Sources');
    await openScreen(page, 'Overview');
    await expect(page.locator('#sources')).toHaveCount(0);
  });

  test('lists the contracts with their primary and secondary source, their comparison and the names that bind flows', async ({ page }) => {
    await page.goto('/#sources');
    await expect(page.locator('#source-contracts tbody tr')).toHaveCount(2);
    const payments = page.locator('#source-contracts tr[data-api="Acme Payments API 1.0.0"]');
    await expect(payments.locator('.primary-source .chip.primary')).toHaveText('Microcks · Acme Payments API-1.0.0.yaml');
    await expect(payments.locator('.secondary-source .chip')).toHaveText('git · openapi/payments.yaml');
    await expect(payments.locator('.secondary-source .comparison.differs')).toHaveText('Differs from primary on 2 operations');
    await expect(payments.locator('.mapping li code')).toHaveText('service.name = acme-payments');
    await expect(payments.locator('.mapping ul.bound li')).toHaveText('acme-payments · 412 exchanges');
    const reference = page.locator('#source-contracts tr[data-api="Acme Reference Data API 1.2.0"]');
    await expect(reference.locator('.primary-source .chip')).toHaveText('git · openapi/reference-data.yaml');
    await expect(reference.locator('.secondary-source .muted')).toHaveText('—');
  });

  test('shows the traffic listener: reception, protocols, masked token, body attributes and report', async ({ page }) => {
    await page.goto('/#sources');
    await expect(page.locator('#reception-status')).toHaveText('Receiving');
    await expect(page.locator('#reception-status')).toHaveClass(/receiving/);
    await expect(page.locator('ul.protocols li')).toHaveCount(3);
    await expect(page.locator('ul.protocols li').nth(1).locator('.protocol-name')).toHaveText('OTLP HTTP/protobuf');
    await expect(page.locator('ul.protocols li').nth(1).locator('code.address')).toHaveText(':4318 /v1/traces');
    await expect(page.locator('ul.protocols input[type="checkbox"]:checked')).toHaveCount(3);
    await expect(page.locator('ul.protocols input[type="checkbox"]').first()).toBeDisabled();
    await expect(page.locator('#team-token')).toHaveText('fnd_acme_••••••3f9a');
    await expect(page.locator('p.token button')).toBeDisabled();
    await expect(page.locator('#aliases')).toContainText('app.request_payload');
    await expect(page.locator('#reception-report')).toHaveText('412 exchanges · 30 spans ignored · 1 incomplete · kept 7 days');
  });

  test('gives the Collector its configuration, the endpoint of the listener and the token read from its environment', async ({ page }) => {
    await page.goto('/#sources');
    const configuration = page.locator('#collector-configuration pre.configuration');
    await expect(configuration).toContainText('endpoint: https://foundry.acme.test:4318');
    await expect(configuration).toContainText('x-foundry-token: ${env:FOUNDRY_TOKEN}');
    await expect(configuration).toContainText('send_batch_max_size: 2048');
    await expect(page.locator('label.guardrail input')).toBeChecked();
    await expect(page.locator('label.guardrail input')).toBeDisabled();
  });

  test('lists the repositories of the team space with their forge', async ({ page }) => {
    await page.goto('/#sources');
    await expect(page.locator('#repositories tr.repository')).toHaveCount(2);
    await expect(page.locator('#repositories tr.repository').first().locator('.provider')).toHaveText('GitHub');
    await expect(page.locator('#repositories tr.repository').first().locator('code')).toHaveText('acme-payments/payments-api');
    await expect(page.locator('#repositories tr.repository').nth(1).locator('.provider')).toHaveText('Azure DevOps');
    await expect(page.locator('#repositories .access .granted').first()).toContainText('Read contracts, open PRs');
  });

  test('filters the candidates by ownership: the team\'s own by default, another team\'s read only', async ({ page }) => {
    await page.goto('/#sources');
    await expect(page.locator('#traffic-candidates li.candidate')).toHaveCount(3);
    const payments = page.locator('#traffic-candidates li.candidate').first();
    await expect(payments.locator('.api')).toHaveText('Acme Payments API 1.0.0');
    await expect(payments.locator('.count')).toHaveText('12 candidates on 1 operation');
    await expect(payments.locator('.ownership')).toHaveCount(0);
    const reference = page.locator('#traffic-candidates li.candidate').nth(1);
    await expect(reference.locator('.count')).toHaveText('5 candidates on 2 operations · 3 calls left out: a contract keeps at most 100 classes');
    await expect(reference.locator('.ownership')).toHaveCount(0);
    await page.locator('#candidates-filter').selectOption('all');
    await expect(page.locator('#traffic-candidates li.candidate')).toHaveCount(4);
    const other = page.locator('#traffic-candidates li.candidate').nth(3);
    await expect(other.locator('.ownership.other')).toHaveText('belongs to acme-ledger');
    await expect(other.getByRole('button', { name: 'Open the candidates of Acme Ledger API 2.0.0' })).toBeDisabled();
    await page.locator('#candidates-filter').selectOption('common');
    await expect(page.locator('#traffic-candidates li.candidate')).toHaveCount(0);
  });

  test('says how many calls of a GraphQL API were not read and why, and leads to what the service must send by keyboard', async ({ page }) => {
    await page.goto('/#sources');
    const reasons = page.getByRole('list', { name: 'Calls of Acme Claims Graph 1.0.0 not read' });
    await expect(reasons.getByRole('listitem')).toHaveText(['200 calls without the body of the request', '1 call outside the schema']);
    await expect(page.getByRole('button', { name: 'Open the candidates of Acme Claims Graph 1.0.0' })).toHaveCount(0);
    await page.getByRole('button', { name: 'Open the candidates of Acme Reference Data API 1.2.0' }).focus();
    await page.keyboard.press('Tab');
    await expect(page.getByRole('link', { name: 'Send the traffic of a service (new window)' })).toBeFocused();
  });

  test('opens the candidates of an API as a proposal on the Review', async ({ page }) => {
    await page.goto('/#sources');
    const posted = call(page, 'POST', '/api/traffic/candidates');
    await page.getByRole('button', { name: 'Open the candidates of Acme Payments API 1.0.0' }).click();
    expect((await posted).postDataJSON()).toEqual({ apiName: 'Acme Payments API', apiVersion: '1.0.0' });
    await expect(page.locator('#review-heading')).toHaveText('Your review · Foundry proposes, you decide');
    await expect(entryOf(page, 'Review')).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('#sources')).toHaveCount(0);
  });

  test('imports a HAR file as it is and reports what it added', async ({ page }) => {
    await page.goto('/#sources');
    await expect(page.locator('#har-masking')).toContainText('Mask or remove Authorization');
    await expect(page.locator('#har-name')).toHaveText('no file chosen');
    await expect(page.locator('#har-import button[type="submit"]')).toBeDisabled();
    const har = '{"log":{"version":"1.2","entries":[]}}';
    await page.locator('#har-file').setInputFiles({ name: 'checkout.har', mimeType: 'application/json', buffer: Buffer.from(har) });
    await expect(page.locator('#har-name')).toHaveText('checkout.har');
    const posted = call(page, 'POST', '/api/traffic/har');
    await page.locator('#har-import button[type="submit"]').click();
    const request = await posted;
    // The file travels as a stream: Playwright reports no body for it, the adapter test checks the bytes sent.
    expect(request.headers()['content-type']).toBe('application/octet-stream');
    await expect(page.locator('#har-report')).toHaveText('18 exchanges added · 6 requests ignored · 0 incomplete');
    await expect(page.locator('#har-import button[type="submit"]')).toBeEnabled();
    await page.locator('#har-file').setInputFiles({ name: 'other.har', mimeType: 'application/json', buffer: Buffer.from(har) });
    await expect(page.locator('#har-report')).toHaveCount(0);
  });

  test('lists the path patterns with the origin of each name, their status and the journal of the decisions', async ({ page }) => {
    await page.goto('/#sources');
    await expect(page.locator('#path-patterns .algorithm')).toHaveText('Named by path.naming v2');
    await expect(page.locator('#path-patterns p.unreached')).toContainText('did not answer');
    await expect(page.locator('#path-patterns tr.pattern')).toHaveCount(4);
    const payments = page.locator('tr.pattern[data-pattern="/payments/{paymentId}"]');
    await expect(payments.locator('.origin')).toHaveText('{paymentId} contract Acme Payments API 1.0.0');
    await expect(payments.locator('.calls')).toHaveText('312');
    await expect(payments.locator('.status')).toHaveText('To confirm');
    await expect(page.locator('tr.pattern[data-pattern="/customers/{customerId}/cards"] .origin')).toHaveText('{customerId} dictionary customers.csv');
    await expect(page.locator('tr.pattern[data-pattern="/refunds/{id}"] .origin')).toHaveText('{id} no segment before');
    const health = page.locator('tr.pattern[data-pattern="/health"]');
    await expect(health.locator('.origin')).toHaveText('fixed path');
    await expect(health.locator('button')).toHaveCount(0);
    await expect(page.locator('#patterns-hidden')).toHaveText('2 more patterns are not listed: the first 500 are.');
    await expect(page.locator('#path-decisions li')).toHaveCount(2);
    await expect(page.locator('#path-decisions li').first()).toContainText('karim corrected /orders/{orderId} into /orders/history');
    await expect(page.locator('#path-decisions li time').first()).toHaveText('2026-04-02 09:30:15 UTC');
  });

  test('confirms a pattern and shows the patterns and the journal as they then read', async ({ page }) => {
    await page.goto('/#sources');
    const posted = call(page, 'POST', '/api/traffic/path-patterns/confirmation');
    await page.getByRole('button', { name: 'Confirm /payments/{paymentId}' }).click();
    expect((await posted).postDataJSON()).toEqual({ pattern: '/payments/{paymentId}' });
    await expect(page.locator('tr.pattern[data-pattern="/payments/{paymentId}"] .status')).toHaveText('Confirmed');
    await expect(page.getByRole('button', { name: 'Confirm /payments/{paymentId}' })).toHaveCount(0);
    await expect(page.locator('#path-decisions li')).toHaveCount(3);
    await expect(page.locator('#path-decisions li').first()).toContainText('karim confirmed /payments/{paymentId}');
  });

  test('corrects a pattern: the input takes the focus, the correction is sent as typed and the focus goes to the title once the row has no button', async ({ page }) => {
    await page.goto('/#sources');
    await page.getByRole('button', { name: 'Correct /refunds/{id}' }).click();
    const input = page.locator('#corrected-pattern');
    await expect(input).toBeFocused();
    await expect(input).toHaveValue('/refunds/{id}');
    await expect(page.locator('tr.correction .hint')).toBeVisible();
    await input.fill(' /refunds/history ');
    const posted = call(page, 'POST', '/api/traffic/path-patterns/correction');
    await page.locator('tr.correction').getByRole('button', { name: 'Save' }).click();
    expect((await posted).postDataJSON()).toEqual({ pattern: '/refunds/{id}', corrected: ' /refunds/history ' });
    await expect(page.locator('tr.correction')).toHaveCount(0);
    await expect(page.locator('tr.pattern[data-pattern="/refunds/history"] .status')).toHaveText('Corrected');
    await expect(page.locator('#path-patterns-title')).toBeFocused();
    await expect(page.locator('#path-decisions li').first()).toContainText('karim corrected /refunds/{id} into /refunds/history');
    await expect(page.getByRole('button', { name: 'Correct /customers/{customerId}/cards' })).toBeEnabled();
  });

  test('cancels a correction and gives the focus back to the button that opened it', async ({ page }) => {
    await page.goto('/#sources');
    const opener = page.getByRole('button', { name: 'Correct /payments/{paymentId}' });
    await opener.click();
    await expect(page.locator('tr.correction')).toHaveCount(1);
    await page.locator('tr.correction').getByRole('button', { name: 'Cancel' }).click();
    await expect(page.locator('tr.correction')).toHaveCount(0);
    await expect(opener).toBeFocused();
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
      await page.goto('/#sources');
      await expect(page.locator('html')).toHaveAttribute('data-theme', picker);
      await expect(page.locator('#source-contracts tbody tr')).toHaveCount(2);
      await expect(page.locator('#path-patterns tr.pattern')).toHaveCount(4);
      await expect(page.locator('#traffic-candidates li.candidate')).toHaveCount(3);
      await expect(page.locator('#repositories tr.repository')).toHaveCount(2);
      await page.getByRole('button', { name: 'Correct /refunds/{id}' }).click();
      await page.locator('#har-file').setInputFiles({ name: 'checkout.har', mimeType: 'application/json', buffer: Buffer.from('{}') });
      await page.locator('#har-import button[type="submit"]').click();
      await expect(page.locator('#har-report')).toBeVisible();
      await page.screenshot({ path: `e2e-captures/sources-${theme}.png`, fullPage: true });
      await context.close();
    }
  });
});
